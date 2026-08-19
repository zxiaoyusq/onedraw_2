using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>从统一触点流收集一个完整并发组，并在全部参与手指释放后执行一次识别。</summary>
    public sealed class MultiTouchGestureCollector : IDisposable
    {
        private const ulong MultiTouchTraceIdBit = 1UL << 63;

        private readonly IPointerInput pointerInput;
        private readonly MultiTouchGestureRecognizer recognizer;
        private readonly StrokeSamplingSettings traceSettings;
        private readonly List<FingerState> fingers = new List<FingerState>(4);
        private readonly Vector2[] tracePointBuffer;
        private int tracePointCount;
        private float traceLengthReferencePixels;
        private ulong nextTraceSequence = 1UL;
        private ulong traceId;
        private bool tracePreviewStarted;
        private bool groupCanceled;
        private bool disposed;

        /// <summary>订阅统一输入，并使用指定纯规则识别器处理完整触点组。</summary>
        public MultiTouchGestureCollector(
            IPointerInput pointerInput,
            MultiTouchGestureRecognizer recognizer,
            StrokeSamplingSettings configuredTraceSettings)
        {
            this.pointerInput = pointerInput ?? throw new ArgumentNullException(nameof(pointerInput));
            this.recognizer = recognizer ?? throw new ArgumentNullException(nameof(recognizer));
            traceSettings = configuredTraceSettings;
            tracePointBuffer = new Vector2[configuredTraceSettings.MaximumPointCount];
            pointerInput.PointerChanged += OnPointerChanged;
        }

        /// <summary>完整并发组成功匹配时发布一次不可变结果。</summary>
        public event Action<MultiTouchGestureMatchResult> GestureMatched;

        /// <summary>双指同向竖滑形成有效可见位移后，发布一条中点轨迹的初始点集。</summary>
        public event Action<ulong, IReadOnlyList<Vector2>> TraceStarted;

        /// <summary>活动双指中点轨迹接受新采样点时发布；不会为两根手指分别发布轨迹。</summary>
        public event Action<ulong, Vector2> TracePointAdded;

        /// <summary>多指组取消、无效或转为非竖滑语义时，要求表现立即回收当前轨迹。</summary>
        public event Action<ulong> TraceCanceled;

        /// <summary>获取当前是否仍持有至少一个未终止触点。</summary>
        public bool IsTracking => ActiveFingerCount() > 0;

        /// <summary>幂等解除输入订阅并丢弃未完成触点组。</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            pointerInput.PointerChanged -= OnPointerChanged;
            fingers.Clear();
            ResetTrace();
            groupCanceled = false;
            disposed = true;
        }

        private void OnPointerChanged(PointerInputEvent pointerEvent)
        {
            if (disposed || pointerEvent.Source != PointerSource.Touch)
            {
                return;
            }

            switch (pointerEvent.Phase)
            {
                case PointerPhase.Began:
                    Begin(pointerEvent);
                    break;
                case PointerPhase.Moved:
                    Move(pointerEvent);
                    break;
                case PointerPhase.Ended:
                    End(pointerEvent, canceled: false);
                    break;
                case PointerPhase.Canceled:
                    End(pointerEvent, canceled: true);
                    break;
            }
        }

        private void Begin(PointerInputEvent pointerEvent)
        {
            if (FindFinger(pointerEvent.PointerId) != null)
            {
                groupCanceled = true;
                return;
            }

            fingers.Add(new FingerState(
                pointerEvent.PointerId,
                pointerEvent.ReferencePosition,
                pointerEvent.Timestamp));

            if (fingers.Count == 2)
            {
                BeginTrace();
            }
            else if (fingers.Count > 2)
            {
                CancelTracePreview();
                ResetTrace();
            }
        }

        private void Move(PointerInputEvent pointerEvent)
        {
            FingerState finger = FindFinger(pointerEvent.PointerId);
            if (finger != null && !finger.IsTerminal)
            {
                finger.Update(pointerEvent.ReferencePosition);
                SampleTraceCenter();
            }
        }

        private void End(PointerInputEvent pointerEvent, bool canceled)
        {
            FingerState finger = FindFinger(pointerEvent.PointerId);
            if (finger == null || finger.IsTerminal)
            {
                return;
            }

            finger.Update(pointerEvent.ReferencePosition);
            SampleTraceCenter();
            finger.End(pointerEvent.Timestamp);
            groupCanceled |= canceled;
            if (ActiveFingerCount() == 0)
            {
                CompleteGroup();
            }
        }

        private void CompleteGroup()
        {
            bool matched = false;
            if (!groupCanceled && fingers.Count >= 2)
            {
                var samples = new MultiTouchGestureSample[fingers.Count];
                for (int index = 0; index < fingers.Count; index += 1)
                {
                    samples[index] = fingers[index].ToSample();
                }

                Vector2[] frozenTrace = FreezeTrace();
                if (recognizer.TryMatch(
                        samples,
                        traceId,
                        frozenTrace,
                        out MultiTouchGestureMatchResult result))
                {
                    matched = true;
                    if (result.Direction == MultiTouchGestureDirection.PinchIn)
                    {
                        CancelTracePreview();
                    }

                    GestureMatched?.Invoke(result);
                }
            }

            if (!matched)
            {
                CancelTracePreview();
            }

            fingers.Clear();
            ResetTrace();
            groupCanceled = false;
        }

        /// <summary>
        /// 第二根手指加入时建立唯一技术轨迹ID并记录两指中点；高位命名空间避免与普通笔迹ID冲突。
        /// </summary>
        private void BeginTrace()
        {
            traceId = MultiTouchTraceIdBit | nextTraceSequence;
            nextTraceSequence += 1UL;
            if (nextTraceSequence == 0UL || (nextTraceSequence & MultiTouchTraceIdBit) != 0UL)
            {
                nextTraceSequence = 1UL;
            }

            tracePointCount = 1;
            tracePointBuffer[0] = CalculateTwoFingerCenter();
            traceLengthReferencePixels = 0f;
            tracePreviewStarted = false;
        }

        /// <summary>按普通笔迹同一配置点距、长度和点数上限采样两指中点，避免另建第二套数值。</summary>
        private void SampleTraceCenter()
        {
            if (traceId == 0UL || fingers.Count != 2 || tracePointCount == 0)
            {
                return;
            }

            Vector2 center = CalculateTwoFingerCenter();
            Vector2 previous = tracePointBuffer[tracePointCount - 1];
            Vector2 segment = center - previous;
            float segmentLengthSquared = segment.sqrMagnitude;
            float minimumDistance = traceSettings.MinimumPointDistanceReferencePixels;
            if (segmentLengthSquared < minimumDistance * minimumDistance ||
                tracePointCount >= tracePointBuffer.Length ||
                traceLengthReferencePixels >= traceSettings.MaximumStrokeLengthReferencePixels)
            {
                TryStartTracePreview();
                return;
            }

            float segmentLength = Mathf.Sqrt(segmentLengthSquared);
            float remainingLength =
                traceSettings.MaximumStrokeLengthReferencePixels - traceLengthReferencePixels;
            Vector2 accepted = segmentLength >= remainingLength
                ? previous + segment * (remainingLength / segmentLength)
                : center;
            tracePointBuffer[tracePointCount] = accepted;
            tracePointCount += 1;
            traceLengthReferencePixels += Mathf.Min(segmentLength, remainingLength);

            if (tracePreviewStarted)
            {
                TracePointAdded?.Invoke(traceId, accepted);
            }
            else
            {
                TryStartTracePreview();
            }
        }

        /// <summary>
        /// 两根手指都出现同向竖直有效位移后才显示预览；合拢手势的中心抖动不会伪装成攻击轨迹。
        /// </summary>
        private void TryStartTracePreview()
        {
            if (tracePreviewStarted || tracePointCount < 2 || fingers.Count != 2)
            {
                return;
            }

            float directionSign = 0f;
            for (int index = 0; index < fingers.Count; index += 1)
            {
                Vector2 travel = fingers[index].CurrentPosition - fingers[index].StartPosition;
                if (Mathf.Abs(travel.y) < traceSettings.MinimumPointDistanceReferencePixels ||
                    Mathf.Abs(travel.y) <= Mathf.Abs(travel.x))
                {
                    return;
                }

                float currentSign = Mathf.Sign(travel.y);
                if (directionSign != 0f && currentSign != directionSign)
                {
                    return;
                }

                directionSign = currentSign;
            }

            tracePreviewStarted = true;
            TraceStarted?.Invoke(traceId, Array.AsReadOnly(FreezeTrace()));
        }

        private Vector2 CalculateTwoFingerCenter()
        {
            if (fingers.Count != 2)
            {
                throw new InvalidOperationException("A representative trace requires exactly two fingers.");
            }

            return (fingers[0].CurrentPosition + fingers[1].CurrentPosition) * 0.5f;
        }

        private Vector2[] FreezeTrace()
        {
            var frozen = new Vector2[tracePointCount];
            Array.Copy(tracePointBuffer, frozen, tracePointCount);
            return frozen;
        }

        private void CancelTracePreview()
        {
            if (tracePreviewStarted)
            {
                TraceCanceled?.Invoke(traceId);
                tracePreviewStarted = false;
            }
        }

        private void ResetTrace()
        {
            traceId = 0UL;
            tracePointCount = 0;
            traceLengthReferencePixels = 0f;
            tracePreviewStarted = false;
        }

        private FingerState FindFinger(int pointerId)
        {
            for (int index = 0; index < fingers.Count; index += 1)
            {
                if (fingers[index].PointerId == pointerId)
                {
                    return fingers[index];
                }
            }

            return null;
        }

        private int ActiveFingerCount()
        {
            int count = 0;
            for (int index = 0; index < fingers.Count; index += 1)
            {
                if (!fingers[index].IsTerminal)
                {
                    count += 1;
                }
            }

            return count;
        }

        /// <summary>只在输入事件到达时更新，避免逐帧为每根手指建立轨迹集合。</summary>
        private sealed class FingerState
        {
            private readonly Vector2 startPosition;
            private readonly double startedAt;
            private Vector2 endPosition;
            private double endedAt;
            private float maximumHorizontalDeviation;

            public FingerState(int pointerId, Vector2 startPosition, double startedAt)
            {
                PointerId = pointerId;
                this.startPosition = startPosition;
                this.startedAt = startedAt;
                endPosition = startPosition;
                endedAt = startedAt;
            }

            public int PointerId { get; }
            public Vector2 StartPosition => startPosition;
            public Vector2 CurrentPosition => endPosition;
            public bool IsTerminal { get; private set; }

            public void Update(Vector2 position)
            {
                endPosition = position;
                maximumHorizontalDeviation = Mathf.Max(
                    maximumHorizontalDeviation,
                    Mathf.Abs(position.x - startPosition.x));
            }

            public void End(double timestamp)
            {
                endedAt = timestamp;
                IsTerminal = true;
            }

            public MultiTouchGestureSample ToSample()
            {
                return new MultiTouchGestureSample(
                    PointerId,
                    startPosition,
                    endPosition,
                    startedAt,
                    endedAt,
                    maximumHorizontalDeviation);
            }
        }
    }
}

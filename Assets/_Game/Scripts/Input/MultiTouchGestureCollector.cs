using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>从统一触点流收集一个完整并发组，并在全部参与手指释放后执行一次识别。</summary>
    public sealed class MultiTouchGestureCollector : IDisposable
    {
        private readonly IPointerInput pointerInput;
        private readonly MultiTouchGestureRecognizer recognizer;
        private readonly List<FingerState> fingers = new List<FingerState>(4);
        private bool groupCanceled;
        private bool disposed;

        /// <summary>订阅统一输入，并使用指定纯规则识别器处理完整触点组。</summary>
        public MultiTouchGestureCollector(
            IPointerInput pointerInput,
            MultiTouchGestureRecognizer recognizer)
        {
            this.pointerInput = pointerInput ?? throw new ArgumentNullException(nameof(pointerInput));
            this.recognizer = recognizer ?? throw new ArgumentNullException(nameof(recognizer));
            pointerInput.PointerChanged += OnPointerChanged;
        }

        /// <summary>完整并发组成功匹配时发布一次不可变结果。</summary>
        public event Action<MultiTouchGestureMatchResult> GestureMatched;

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
        }

        private void Move(PointerInputEvent pointerEvent)
        {
            FingerState finger = FindFinger(pointerEvent.PointerId);
            if (finger != null && !finger.IsTerminal)
            {
                finger.Update(pointerEvent.ReferencePosition);
            }
        }

        private void End(PointerInputEvent pointerEvent, bool canceled)
        {
            FingerState finger = FindFinger(pointerEvent.PointerId);
            if (finger == null || finger.IsTerminal)
            {
                return;
            }

            finger.End(pointerEvent.ReferencePosition, pointerEvent.Timestamp);
            groupCanceled |= canceled;
            if (ActiveFingerCount() == 0)
            {
                CompleteGroup();
            }
        }

        private void CompleteGroup()
        {
            if (!groupCanceled && fingers.Count >= 2)
            {
                var samples = new MultiTouchGestureSample[fingers.Count];
                for (int index = 0; index < fingers.Count; index += 1)
                {
                    samples[index] = fingers[index].ToSample();
                }

                if (recognizer.TryMatch(samples, out MultiTouchGestureMatchResult result))
                {
                    GestureMatched?.Invoke(result);
                }
            }

            fingers.Clear();
            groupCanceled = false;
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
            public bool IsTerminal { get; private set; }

            public void Update(Vector2 position)
            {
                endPosition = position;
                maximumHorizontalDeviation = Mathf.Max(
                    maximumHorizontalDeviation,
                    Mathf.Abs(position.x - startPosition.x));
            }

            public void End(Vector2 position, double timestamp)
            {
                Update(position);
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

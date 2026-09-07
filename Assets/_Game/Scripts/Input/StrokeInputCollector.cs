using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>表示一笔实时预览中的起点或新增有效采样点。</summary>
    public readonly struct StrokePreviewPointEvent
    {
        /// <summary>创建带非零笔迹 ID 的预览点事件。</summary>
        public StrokePreviewPointEvent(ulong strokeId, Vector2 referencePosition,
            double timestamp = 0d, PointerSource source = PointerSource.Mouse)
        {
            if (strokeId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(strokeId));
            }

            StrokeId = strokeId;
            ReferencePosition = referencePosition;
            Timestamp = timestamp;
            Source = source;
        }

        /// <summary>获取预览所属笔迹 ID。</summary>
        public ulong StrokeId { get; }

        /// <summary>获取预览点的参考像素坐标。</summary>
        public Vector2 ReferencePosition { get; }

        /// <summary>原始非缩放输入时间与来源，用于实时命中的双指仲裁。</summary>
        public double Timestamp { get; }
        public PointerSource Source { get; }
    }

    /// <summary>表示活动指针尚未产生有效位移时的起笔停留进度。</summary>
    public readonly struct StrokeHoldProgressEvent
    {
        /// <summary>创建一条可由表现层映射为蓄力反馈的停留事实。</summary>
        public StrokeHoldProgressEvent(
            ulong strokeId,
            Vector2 referencePosition,
            double elapsedSeconds)
        {
            if (strokeId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(strokeId));
            }

            if (double.IsNaN(elapsedSeconds) ||
                double.IsInfinity(elapsedSeconds) ||
                elapsedSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            }

            StrokeId = strokeId;
            ReferencePosition = referencePosition;
            ElapsedSeconds = elapsedSeconds;
        }

        /// <summary>获取停留所属的活动笔迹 ID。</summary>
        public ulong StrokeId { get; }

        /// <summary>获取起笔触点的参考像素坐标。</summary>
        public Vector2 ReferencePosition { get; }

        /// <summary>获取从合法起笔到当前推进时刻的非负秒数。</summary>
        public double ElapsedSeconds { get; }
    }

    /// <summary>表示一笔因输入生命周期中断而被丢弃。</summary>
    public readonly struct StrokeCanceledEvent
    {
        /// <summary>创建带明确取消原因的笔迹取消事件。</summary>
        public StrokeCanceledEvent(
            ulong strokeId,
            double timestamp,
            PointerCancelReason reason)
        {
            if (reason == PointerCancelReason.None)
            {
                throw new ArgumentException("A canceled stroke requires a cancellation reason.", nameof(reason));
            }

            StrokeId = strokeId;
            Timestamp = timestamp;
            Reason = reason;
        }

        /// <summary>获取被取消的笔迹 ID。</summary>
        public ulong StrokeId { get; }

        /// <summary>获取取消时间戳。</summary>
        public double Timestamp { get; }

        /// <summary>获取取消原因。</summary>
        public PointerCancelReason Reason { get; }
    }

    /// <summary>把统一指针事件桥接为采样器生命周期、实时预览和不可变完成笔迹。</summary>
    public sealed class StrokeInputCollector : IDisposable
    {
        private readonly IPointerInput pointerInput;
        private readonly StrokeSampler sampler;
        private readonly HashSet<int> activeTouchPointers = new HashSet<int>();
        private ulong nextStrokeId;
        private int activePointerId;
        private PointerSource activeSource;
        private Vector2 activeStartPosition;
        private double activeStartedAt;
        private int previewPointCount;
        private bool holdEligible;
        private bool awaitingPointerTerminal;
        private bool suppressingMultiTouchGroup;
        private bool disposed;
        private Vector2 streamingLastPoint;

        /// <summary>由生产入口在StrokeStarted时按本笔架势选择；连续模式只保存最后采样点，不冻结整条历史。</summary>
        public bool StreamContinuously { get; set; }

        /// <summary>连续模式仅发布物理抬手身份，不伪造截断的StrokeData或中途重置蓄力。</summary>
        public event Action<ulong> StreamingStrokeEnded;

        /// <summary>创建采集器并订阅统一指针输入。</summary>
        public StrokeInputCollector(
            IPointerInput pointerInput,
            StrokeSamplingSettings settings,
            ulong initialStrokeId = 0)
        {
            this.pointerInput = pointerInput ?? throw new ArgumentNullException(nameof(pointerInput));
            sampler = new StrokeSampler(settings);
            nextStrokeId = initialStrokeId;
            pointerInput.PointerChanged += OnPointerChanged;
        }

        /// <summary>一笔成功完成时发布冻结数据。</summary>
        public event Action<StrokeData> StrokeCompleted;

        /// <summary>一笔被生命周期取消时发布取消事实。</summary>
        public event Action<StrokeCanceledEvent> StrokeCanceled;

        /// <summary>合法起笔时立即发布第一个预览点。</summary>
        public event Action<StrokePreviewPointEvent> StrokeStarted;

        /// <summary>采样器接受新点或补齐裁剪终点时发布预览点。</summary>
        public event Action<StrokePreviewPointEvent> StrokePointAdded;

        /// <summary>活动指针仍停留在起笔最小点距内时，由显式时钟推进发布蓄力候选进度。</summary>
        public event Action<StrokeHoldProgressEvent> StrokeHoldProgressed;

        /// <summary>获取当前是否正在采样。</summary>
        public bool IsCollecting => sampler.IsSampling;

        /// <summary>
        /// 用调用方的单调时钟推进静止按住状态；一旦接受首个有效移动点就停止发布。
        /// </summary>
        public bool Advance(double timestamp)
        {
            if (disposed || !sampler.IsSampling || !holdEligible)
            {
                return false;
            }

            if (double.IsNaN(timestamp) || double.IsInfinity(timestamp))
            {
                throw new ArgumentOutOfRangeException(nameof(timestamp));
            }

            double elapsedSeconds = Math.Max(0d, timestamp - activeStartedAt);
            StrokeHoldProgressed?.Invoke(new StrokeHoldProgressEvent(
                nextStrokeId,
                activeStartPosition,
                elapsedSeconds));
            return true;
        }

        /// <summary>幂等解除输入订阅并丢弃尚未完成的笔迹。</summary>
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            pointerInput.PointerChanged -= OnPointerChanged;
            sampler.Cancel();
            activeTouchPointers.Clear();
            previewPointCount = 0;
            holdEligible = false;
            awaitingPointerTerminal = false;
            suppressingMultiTouchGroup = false;
            disposed = true;
        }

        /// <summary>按统一指针阶段分派采样生命周期操作。</summary>
        private void OnPointerChanged(PointerInputEvent pointerEvent)
        {
            if (disposed)
            {
                return;
            }

            if (pointerEvent.Source == PointerSource.Touch && UpdateTouchArbitration(pointerEvent))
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
                    End(pointerEvent);
                    break;
                case PointerPhase.Canceled:
                    Cancel(pointerEvent);
                    break;
            }
        }

        /// <summary>
        /// 第二指加入后取消当前普通笔迹，并在整组触点全部终止前抑制任何单指补算。
        /// </summary>
        private bool UpdateTouchArbitration(PointerInputEvent pointerEvent)
        {
            if (pointerEvent.Phase == PointerPhase.Began)
            {
                activeTouchPointers.Add(pointerEvent.PointerId);
                if (activeTouchPointers.Count > 1)
                {
                    if (!suppressingMultiTouchGroup)
                    {
                        suppressingMultiTouchGroup = true;
                        CancelActiveStroke(pointerEvent.Timestamp, PointerCancelReason.MultiTouchGesture);
                    }

                    return true;
                }

                return suppressingMultiTouchGroup;
            }

            bool suppressCurrentEvent = suppressingMultiTouchGroup;
            if (pointerEvent.IsTerminal)
            {
                activeTouchPointers.Remove(pointerEvent.PointerId);
                if (suppressingMultiTouchGroup && activeTouchPointers.Count == 0)
                {
                    suppressingMultiTouchGroup = false;
                }
            }

            return suppressCurrentEvent;
        }

        /// <summary>丢弃当前普通笔迹并至多发布一次带原因的取消事实。</summary>
        private void CancelActiveStroke(double timestamp, PointerCancelReason reason)
        {
            if (sampler.IsSampling || awaitingPointerTerminal)
            {
                ulong canceledStrokeId = nextStrokeId;
                sampler.Cancel();
                StrokeCanceled?.Invoke(new StrokeCanceledEvent(canceledStrokeId, timestamp, reason));
            }

            previewPointCount = 0;
            holdEligible = false;
            awaitingPointerTerminal = false;
        }

        /// <summary>为新的活动物理指针分配单调笔迹 ID 并启动采样与预览。</summary>
        private void Begin(PointerInputEvent pointerEvent)
        {
            if (sampler.IsSampling || awaitingPointerTerminal)
            {
                return;
            }

            if (nextStrokeId == ulong.MaxValue)
            {
                throw new InvalidOperationException("Stroke ID space was exhausted.");
            }

            activePointerId = pointerEvent.PointerId;
            activeSource = pointerEvent.Source;
            activeStartPosition = pointerEvent.ReferencePosition;
            activeStartedAt = pointerEvent.Timestamp;
            streamingLastPoint = pointerEvent.ReferencePosition;
            StreamContinuously = false;
            nextStrokeId++;
            sampler.Begin(nextStrokeId, pointerEvent.ReferencePosition, pointerEvent.Timestamp);
            previewPointCount = 1;
            holdEligible = true;
            StrokeStarted?.Invoke(new StrokePreviewPointEvent(
                nextStrokeId,
                pointerEvent.ReferencePosition, pointerEvent.Timestamp, pointerEvent.Source));
        }

        /// <summary>把当前物理指针移动交给采样器，并同步接受点或自动完成结果。</summary>
        private void Move(PointerInputEvent pointerEvent)
        {
            if (!MatchesActivePointer(pointerEvent) || !sampler.IsSampling)
            {
                return;
            }

            if (StreamContinuously)
            {
                float spacing = sampler.Settings.MinimumPointDistanceReferencePixels;
                if ((pointerEvent.ReferencePosition - streamingLastPoint).sqrMagnitude < spacing * spacing) return;
                holdEligible = false;
                streamingLastPoint = pointerEvent.ReferencePosition;
                StrokePointAdded?.Invoke(new StrokePreviewPointEvent(nextStrokeId, streamingLastPoint,
                    pointerEvent.Timestamp, activeSource));
                return;
            }
            StrokeSampleResult result = sampler.AddPoint(
                pointerEvent.ReferencePosition,
                pointerEvent.Timestamp);
            if (result == StrokeSampleResult.Accepted)
            {
                holdEligible = false;
                PublishPreviewPoint(pointerEvent.ReferencePosition, pointerEvent.Timestamp);
            }
            else if (result == StrokeSampleResult.CompletedMaximumLength ||
                result == StrokeSampleResult.CompletedMaximumPointCount)
            {
                holdEligible = false;
                // 达到长度或点数上限后笔迹已经冻结，但仍等待原物理指针终止，禁止接管新笔。
                awaitingPointerTerminal = true;
                PublishMissingPreviewPoints(sampler.CompletedStroke);
                StrokeCompleted?.Invoke(sampler.CompletedStroke);
            }
        }

        /// <summary>在物理指针抬起时完成仍在采样的笔迹，并释放接管门。</summary>
        private void End(PointerInputEvent pointerEvent)
        {
            if (!MatchesActivePointer(pointerEvent))
            {
                return;
            }

            if (StreamContinuously && sampler.IsSampling)
            {
                Move(pointerEvent);
                sampler.Cancel();
                holdEligible = false;
                awaitingPointerTerminal = false;
                StreamingStrokeEnded?.Invoke(nextStrokeId);
                return;
            }
            if (sampler.IsSampling)
            {
                StrokeData stroke = sampler.End(
                    pointerEvent.ReferencePosition,
                    pointerEvent.Timestamp);
                PublishMissingPreviewPoints(stroke);
                StrokeCompleted?.Invoke(stroke);
            }

            previewPointCount = 0;
            holdEligible = false;
            awaitingPointerTerminal = false;
        }

        /// <summary>取消当前笔迹且不生成 StrokeData，再释放终止等待门。</summary>
        private void Cancel(PointerInputEvent pointerEvent)
        {
            if (!MatchesActivePointer(pointerEvent))
            {
                return;
            }

            if (sampler.IsSampling || awaitingPointerTerminal)
            {
                ulong canceledStrokeId = nextStrokeId;
                sampler.Cancel();
                previewPointCount = 0;
                holdEligible = false;
                StrokeCanceled?.Invoke(new StrokeCanceledEvent(
                    canceledStrokeId,
                    pointerEvent.Timestamp,
                    pointerEvent.CancelReason));
            }

            awaitingPointerTerminal = false;
        }

        /// <summary>补发自动裁剪产生、但原始指针事件中不存在的最终预览点。</summary>
        private void PublishMissingPreviewPoints(StrokeData stroke)
        {
            while (previewPointCount < stroke.PointCount)
            {
                PublishPreviewPoint(stroke.Points[previewPointCount], stroke.EndedAt);
            }
        }

        /// <summary>递增预览计数并发布一个新增参考像素点。</summary>
        private void PublishPreviewPoint(Vector2 referencePosition, double timestamp)
        {
            previewPointCount += 1;
            StrokePointAdded?.Invoke(new StrokePreviewPointEvent(
                nextStrokeId,
                referencePosition, timestamp, activeSource));
        }

        /// <summary>判断事件是否属于当前采样或等待终止的物理指针。</summary>
        private bool MatchesActivePointer(PointerInputEvent pointerEvent)
        {
            return (sampler.IsSampling || awaitingPointerTerminal) &&
                   pointerEvent.PointerId == activePointerId &&
                   pointerEvent.Source == activeSource;
        }
    }
}

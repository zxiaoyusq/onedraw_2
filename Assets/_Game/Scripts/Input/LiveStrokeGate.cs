using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>有界保存刀笔待处理段，隔离双指加入窗口、有效长度、物理笔去重和终止规则。</summary>
    public sealed class LiveStrokeGate
    {
        private readonly List<Vector2> points;
        private readonly HashSet<int> hitTargets;
        private readonly int capacity;
        private double joinWindow;
        private int totalHits;

        public LiveStrokeGate(int pointCapacity, int targetCapacity)
        {
            if (pointCapacity < 2 || targetCapacity < 1) throw new ArgumentOutOfRangeException();
            capacity = pointCapacity;
            points = new List<Vector2>(pointCapacity);
            hitTargets = new HashSet<int>(targetCapacity);
        }

        public ulong StrokeId { get; private set; }
        public double StartedAt { get; private set; }
        public double InitialHoldSeconds { get; private set; }
        public float Length { get; private set; }
        public bool IsStopped { get; private set; }
        public int NextSegment { get; private set; }
        public int HitCount => totalHits;
        public IReadOnlyList<Vector2> Points => points;
        public bool IsInJoinWindow(double timestamp) => timestamp - StartedAt <= joinWindow;

        /// <summary>鼠标不需要等待另一根手指；触屏窗口由现有多指配置提供。</summary>
        public void Begin(ulong id, Vector2 start, double timestamp, double touchJoinWindow)
        {
            if (id == 0 || touchJoinWindow < 0d || double.IsNaN(touchJoinWindow))
                throw new ArgumentOutOfRangeException();
            Reset();
            StrokeId = id;
            StartedAt = timestamp;
            joinWindow = touchJoinWindow;
            points.Add(start);
        }

        public void Append(Vector2 point, double timestamp, bool rolling = false)
        {
            if (StrokeId == 0 || IsStopped) return;
            if (points.Count >= capacity)
            {
                if (!rolling) throw new InvalidOperationException("Live stroke point capacity exceeded.");
                points.RemoveAt(0);
                NextSegment = Math.Max(0, NextSegment - 1);
            }
            if (Length == 0f) InitialHoldSeconds = Math.Max(0d, timestamp - StartedAt);
            Length += Vector2.Distance(points[points.Count - 1], point);
            points.Add(point);
        }

        /// <summary>释放可提前确认短单指；窗口内持续按住不能提交不可撤销的伤害。</summary>
        public bool CanResolve(double timestamp, float minimumLength, bool released = false) =>
            StrokeId != 0 && !IsStopped && points.Count > NextSegment + 1 &&
            Length >= minimumLength && (released || timestamp - StartedAt > joinWindow);

        /// <summary>只查询新划过的段。旧刀光和停住的指尖不成为持续伤害场。</summary>
        public void ConsumeSegments() => NextSegment = Math.Max(0, points.Count - 1);

        public bool TryHit(int targetId)
        {
            if (IsStopped || !hitTargets.Add(targetId)) return false;
            totalHits++;
            return true;
        }

        /// <summary>连续笔只留连接下一段的末点，已回池目标也不必占用本笔去重集合。</summary>
        public void DiscardConsumedPoints()
        {
            Vector2 last = points[points.Count - 1];
            points.Clear(); points.Add(last); NextSegment = 0;
        }
        public void ForgetReleasedTarget(int targetId) => hitTargets.Remove(targetId);

        /// <summary>炸弹截断或生命周期取消后，不得继续或在抬手时回补本笔。</summary>
        public void Stop() => IsStopped = true;

        public void Reset()
        {
            points.Clear();
            hitTargets.Clear();
            totalHits = 0;
            StrokeId = 0;
            Length = 0f;
            InitialHoldSeconds = 0d;
            NextSegment = 0;
            IsStopped = false;
        }
    }
}

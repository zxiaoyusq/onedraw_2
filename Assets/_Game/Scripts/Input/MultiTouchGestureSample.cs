using System;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>保存一根参与多指手势的触点起终事实及轨迹最大横向漂移。</summary>
    public readonly struct MultiTouchGestureSample
    {
        /// <summary>创建一根触点的完整采样事实。</summary>
        public MultiTouchGestureSample(
            int pointerId,
            Vector2 startPosition,
            Vector2 endPosition,
            double startedAt,
            double endedAt,
            float maximumHorizontalDeviationReferencePixels)
        {
            if (!IsFinite(startPosition) || !IsFinite(endPosition))
            {
                throw new ArgumentException("Gesture sample positions must be finite.");
            }

            if (double.IsNaN(startedAt) || double.IsInfinity(startedAt) ||
                double.IsNaN(endedAt) || double.IsInfinity(endedAt) ||
                endedAt < startedAt)
            {
                throw new ArgumentOutOfRangeException(nameof(endedAt));
            }

            if (float.IsNaN(maximumHorizontalDeviationReferencePixels) ||
                float.IsInfinity(maximumHorizontalDeviationReferencePixels) ||
                maximumHorizontalDeviationReferencePixels < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumHorizontalDeviationReferencePixels));
            }

            PointerId = pointerId;
            StartPosition = startPosition;
            EndPosition = endPosition;
            StartedAt = startedAt;
            EndedAt = endedAt;
            MaximumHorizontalDeviationReferencePixels =
                maximumHorizontalDeviationReferencePixels;
        }

        /// <summary>获取物理触点ID。</summary>
        public int PointerId { get; }

        /// <summary>获取触点合法起始参考像素坐标。</summary>
        public Vector2 StartPosition { get; }

        /// <summary>获取触点终止参考像素坐标。</summary>
        public Vector2 EndPosition { get; }

        /// <summary>获取触点开始的未缩放单调时间。</summary>
        public double StartedAt { get; }

        /// <summary>获取触点终止的未缩放单调时间。</summary>
        public double EndedAt { get; }

        /// <summary>获取整段轨迹相对起点曾达到的最大横向偏移。</summary>
        public float MaximumHorizontalDeviationReferencePixels { get; }

        private static bool IsFinite(Vector2 value)
        {
            return !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
                   !float.IsNaN(value.y) && !float.IsInfinity(value.y);
        }
    }
}

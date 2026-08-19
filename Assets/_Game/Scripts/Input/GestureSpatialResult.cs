using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>
    /// 保存一次形状识别直接产出的中心、包围盒、半径和候选顶点。全部值来自分类所消费的
    /// 同一份处理后点集，后续命中、表现和场域不得重新分析原始笔迹。
    /// </summary>
    public readonly struct GestureSpatialResult
    {
        private readonly Vector2 vertex0;
        private readonly Vector2 vertex1;
        private readonly Vector2 vertex2;
        private readonly Vector2 vertex3;

        private GestureSpatialResult(
            GestureType gestureType,
            Vector2 centerReferencePixels,
            Vector2 minimumReferencePixels,
            Vector2 maximumReferencePixels,
            float radiusReferencePixels,
            int vertexCount,
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Vector2 fourth)
        {
            GestureType = gestureType;
            CenterReferencePixels = centerReferencePixels;
            MinimumReferencePixels = minimumReferencePixels;
            MaximumReferencePixels = maximumReferencePixels;
            RadiusReferencePixels = radiusReferencePixels;
            VertexCount = vertexCount;
            vertex0 = first;
            vertex1 = second;
            vertex2 = third;
            vertex3 = fourth;
            IsValid = true;
        }

        /// <summary>获取空间结果是否有效。</summary>
        public bool IsValid { get; }

        /// <summary>获取该空间结果所属的识别类型。</summary>
        public GestureType GestureType { get; }

        /// <summary>获取处理后点集轴对齐包围盒的中心，单位为参考像素。</summary>
        public Vector2 CenterReferencePixels { get; }

        /// <summary>获取处理后点集轴对齐包围盒的最小坐标。</summary>
        public Vector2 MinimumReferencePixels { get; }

        /// <summary>获取处理后点集轴对齐包围盒的最大坐标。</summary>
        public Vector2 MaximumReferencePixels { get; }

        /// <summary>获取从中心到处理后点集中最远点的距离，单位为参考像素。</summary>
        public float RadiusReferencePixels { get; }

        /// <summary>获取形状识别确认的候选顶点数；圆形为零。</summary>
        public int VertexCount { get; }

        /// <summary>按识别顺序获取候选顶点，索引必须落在零到VertexCount减一之间。</summary>
        public Vector2 GetVertex(int index)
        {
            if (index < 0 || index >= VertexCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            switch (index)
            {
                case 0:
                    return vertex0;
                case 1:
                    return vertex1;
                case 2:
                    return vertex2;
                default:
                    return vertex3;
            }
        }

        internal static GestureSpatialResult FromCircle(IReadOnlyList<Vector2> processedPoints)
        {
            CalculateBounds(processedPoints, out Vector2 minimum, out Vector2 maximum, out float radius);
            return new GestureSpatialResult(
                GestureType.Circle,
                (minimum + maximum) * 0.5f,
                minimum,
                maximum,
                radius,
                0,
                default,
                default,
                default,
                default);
        }

        internal static GestureSpatialResult FromTriangle(
            IReadOnlyList<Vector2> processedPoints,
            in TriangleGestureMatch match)
        {
            CalculateBounds(processedPoints, out Vector2 minimum, out Vector2 maximum, out float radius);
            return new GestureSpatialResult(
                GestureType.Triangle,
                (minimum + maximum) * 0.5f,
                minimum,
                maximum,
                radius,
                3,
                match.First,
                match.Second,
                match.Third,
                default);
        }

        internal static GestureSpatialResult FromSquare(
            IReadOnlyList<Vector2> processedPoints,
            in SquareGestureMatch match)
        {
            CalculateBounds(processedPoints, out Vector2 minimum, out Vector2 maximum, out float radius);
            return new GestureSpatialResult(
                GestureType.Square,
                (minimum + maximum) * 0.5f,
                minimum,
                maximum,
                radius,
                4,
                match.First,
                match.Second,
                match.Third,
                match.Fourth);
        }

        /// <summary>
        /// 把同一多指识别结果冻结为技能空间上下文：Square/Circle使用覆盖全部指轨的四边带；
        /// Triangle竖滑使用滑动包围三角，PinchIn则用两指起点与合拢收缩量派生非退化三角表现。
        /// </summary>
        public static GestureSpatialResult FromMultiTouchGesture(
            MultiTouchGestureMatchResult match,
            GestureType gestureType)
        {
            if (match == null)
            {
                throw new ArgumentNullException(nameof(match));
            }

            if (gestureType != GestureType.Square &&
                gestureType != GestureType.Circle &&
                gestureType != GestureType.Triangle)
            {
                throw new ArgumentOutOfRangeException(nameof(gestureType));
            }

            if (gestureType == GestureType.Triangle &&
                match.Direction == MultiTouchGestureDirection.PinchIn)
            {
                return FromPinchInTriangle(match);
            }

            Rect bounds = match.SwipeBounds;
            if (bounds.width <= 0f || bounds.height <= 0f)
            {
                throw new ArgumentException(
                    "Multi-touch spatial results require a non-empty swipe band.",
                    nameof(match));
            }

            Vector2 minimum = bounds.min;
            Vector2 maximum = bounds.max;
            Vector2 center = bounds.center;
            float radius = Vector2.Distance(center, maximum);
            if (gestureType == GestureType.Triangle)
            {
                bool down = match.Direction == MultiTouchGestureDirection.Down;
                Vector2 apex = down ? match.StartCenter : match.EndCenter;
                float baseY = down ? minimum.y : maximum.y;
                return new GestureSpatialResult(
                    gestureType,
                    center,
                    minimum,
                    maximum,
                    radius,
                    3,
                    apex,
                    new Vector2(maximum.x, baseY),
                    new Vector2(minimum.x, baseY),
                    default);
            }

            return new GestureSpatialResult(
                gestureType,
                center,
                minimum,
                maximum,
                radius,
                4,
                new Vector2(minimum.x, maximum.y),
                new Vector2(maximum.x, maximum.y),
                new Vector2(maximum.x, minimum.y),
                new Vector2(minimum.x, minimum.y));
        }

        private static GestureSpatialResult FromPinchInTriangle(
            MultiTouchGestureMatchResult match)
        {
            if (match.Samples.Count != 2)
            {
                throw new ArgumentException(
                    "PinchIn triangle spatial results require exactly two samples.",
                    nameof(match));
            }

            Vector2 first = match.Samples[0].StartPosition;
            Vector2 second = match.Samples[1].StartPosition;
            Vector2 axis = second - first;
            float startSpacing = axis.magnitude;
            float endSpacing = Vector2.Distance(
                match.Samples[0].EndPosition,
                match.Samples[1].EndPosition);
            float contraction = startSpacing - endSpacing;
            if (startSpacing <= Mathf.Epsilon || contraction <= Mathf.Epsilon)
            {
                throw new ArgumentException(
                    "PinchIn triangle spatial results require a contracting finger pair.",
                    nameof(match));
            }

            Vector2 normal = new Vector2(-axis.y, axis.x) / startSpacing;
            if (normal.y < 0f || (Mathf.Approximately(normal.y, 0f) && normal.x < 0f))
            {
                normal = -normal;
            }

            Vector2 third = match.EndCenter + normal * (contraction * 0.5f);
            Vector2 minimum = Vector2.Min(Vector2.Min(first, second), third);
            Vector2 maximum = Vector2.Max(Vector2.Max(first, second), third);
            Vector2 center = (minimum + maximum) * 0.5f;
            float radius = Mathf.Max(
                Vector2.Distance(center, first),
                Mathf.Max(Vector2.Distance(center, second), Vector2.Distance(center, third)));
            return new GestureSpatialResult(
                GestureType.Triangle,
                center,
                minimum,
                maximum,
                radius,
                3,
                first,
                second,
                third,
                default);
        }

        private static void CalculateBounds(
            IReadOnlyList<Vector2> points,
            out Vector2 minimum,
            out Vector2 maximum,
            out float radius)
        {
            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            if (points.Count == 0)
            {
                throw new ArgumentException("Spatial results require at least one processed point.", nameof(points));
            }

            minimum = points[0];
            maximum = points[0];
            for (int index = 1; index < points.Count; index++)
            {
                minimum = Vector2.Min(minimum, points[index]);
                maximum = Vector2.Max(maximum, points[index]);
            }

            Vector2 center = (minimum + maximum) * 0.5f;
            float radiusSquared = 0f;
            for (int index = 0; index < points.Count; index++)
            {
                radiusSquared = Math.Max(radiusSquared, (points[index] - center).sqrMagnitude);
            }

            radius = Mathf.Sqrt(radiusSquared);
        }
    }
}

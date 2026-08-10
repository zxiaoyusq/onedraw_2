using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>以无分配几何规则判断处理后笔迹是否接近一个三角形。</summary>
    public static class TriangleGestureMatcher
    {
        private const float MinimumSegmentSquared = 0.000001f;

        /// <summary>
        /// 从闭合环中选择最远两点作为一条候选边，再选择离该边最远的第三点；随后验证面积、
        /// 三个内角以及处理路径到三条候选边的最大偏差。该入口只识别形状，不拥有任何战斗效果。
        /// </summary>
        public static bool TryMatch(
            IReadOnlyList<Vector2> points,
            float maximumClosureDistanceReferencePixels,
            float minimumAreaReferencePixelsSquared,
            float maximumEdgeDeviationReferencePixels,
            float minimumCornerAngleDegrees,
            out float confidence)
        {
            bool isMatch = TryMatch(
                points,
                maximumClosureDistanceReferencePixels,
                minimumAreaReferencePixelsSquared,
                maximumEdgeDeviationReferencePixels,
                minimumCornerAngleDegrees,
                out TriangleGestureMatch match);
            confidence = match.Confidence;
            return isMatch;
        }

        /// <summary>识别成功时同时返回分类所采用的三个候选顶点，避免表现层重新猜测形状。</summary>
        public static bool TryMatch(
            IReadOnlyList<Vector2> points,
            float maximumClosureDistanceReferencePixels,
            float minimumAreaReferencePixelsSquared,
            float maximumEdgeDeviationReferencePixels,
            float minimumCornerAngleDegrees,
            out TriangleGestureMatch match)
        {
            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            ValidatePositive(maximumClosureDistanceReferencePixels, nameof(maximumClosureDistanceReferencePixels));
            ValidatePositive(minimumAreaReferencePixelsSquared, nameof(minimumAreaReferencePixelsSquared));
            ValidatePositive(maximumEdgeDeviationReferencePixels, nameof(maximumEdgeDeviationReferencePixels));
            ValidatePositive(minimumCornerAngleDegrees, nameof(minimumCornerAngleDegrees));
            if (minimumCornerAngleDegrees > 90f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minimumCornerAngleDegrees),
                    "Minimum corner angle cannot exceed 90 degrees.");
            }

            // 闭合路径至少需要起点、三个角点中的另外两点和回到起点附近的终点。
            if (points.Count < 4)
            {
                match = default;
                return false;
            }

            if (!TryCreateClosedPath(
                    points,
                    maximumClosureDistanceReferencePixels,
                    out TrianglePath path,
                    out float closureDistance))
            {
                match = default;
                return false;
            }

            FindFarthestPair(path, out int firstIndex, out int secondIndex, out float baselineSquared);
            if (baselineSquared <= MinimumSegmentSquared)
            {
                match = default;
                return false;
            }

            Vector2 first = path[firstIndex];
            Vector2 second = path[secondIndex];
            int thirdIndex = FindFarthestFromLine(path, first, second, out float thirdDistance);
            if (thirdIndex < 0)
            {
                match = default;
                return false;
            }

            Vector2 third = path[thirdIndex];
            float area = 0.5f * Mathf.Sqrt(baselineSquared) * thirdDistance;
            if (area < minimumAreaReferencePixelsSquared)
            {
                match = default;
                return false;
            }

            float minimumActualAngle = Math.Min(
                InteriorAngle(first, second, third),
                Math.Min(
                    InteriorAngle(second, first, third),
                    InteriorAngle(third, first, second)));
            if (minimumActualAngle < minimumCornerAngleDegrees)
            {
                match = default;
                return false;
            }

            float maximumDeviation = 0f;
            for (int index = 0; index < path.Count; index++)
            {
                maximumDeviation = Math.Max(
                    maximumDeviation,
                    DistanceToTriangle(path[index], first, second, third));
                if (maximumDeviation > maximumEdgeDeviationReferencePixels)
                {
                    match = default;
                    return false;
                }
            }

            // 每项在刚达到阈值时给0.5分，明显优于阈值时逐步接近1；最弱项决定结果。
            float confidence = Math.Min(
                ScoreUpperBound(closureDistance, maximumClosureDistanceReferencePixels),
                Math.Min(
                    ScoreLowerBound(area, minimumAreaReferencePixelsSquared),
                    Math.Min(
                        ScoreUpperBound(maximumDeviation, maximumEdgeDeviationReferencePixels),
                        ScoreLowerBound(minimumActualAngle, minimumCornerAngleDegrees))));
            match = new TriangleGestureMatch(first, second, third, confidence);
            return true;
        }

        /// <summary>
        /// 接受端点直接接近的闭合路径；若用户在闭合顶点略微画过头，则在首尾各一个闭合容差长度内
        /// 寻找相交线段并裁掉外侧短尾巴。开放路径不会因单纯放宽端点距离而被误收。
        /// </summary>
        private static bool TryCreateClosedPath(
            IReadOnlyList<Vector2> points,
            float maximumClosureDistanceReferencePixels,
            out TrianglePath path,
            out float closureDistance)
        {
            closureDistance = Vector2.Distance(points[0], points[points.Count - 1]);
            float headDistance = 0f;
            for (int headSegment = 0; headSegment < points.Count - 2; headSegment++)
            {
                if (headDistance > maximumClosureDistanceReferencePixels)
                {
                    break;
                }

                float tailDistance = 0f;
                for (int tailSegment = points.Count - 2;
                     tailSegment > headSegment + 1;
                     tailSegment--)
                {
                    if (tailDistance > maximumClosureDistanceReferencePixels)
                    {
                        break;
                    }

                    if (TryIntersectSegments(
                            points[headSegment],
                            points[headSegment + 1],
                            points[tailSegment],
                            points[tailSegment + 1],
                            out Vector2 intersection))
                    {
                        float headIntersectionDistance = headDistance +
                            Vector2.Distance(points[headSegment], intersection);
                        float tailIntersectionDistance = tailDistance +
                            Vector2.Distance(points[tailSegment + 1], intersection);
                        if (headIntersectionDistance <= maximumClosureDistanceReferencePixels &&
                            tailIntersectionDistance <= maximumClosureDistanceReferencePixels)
                        {
                            path = new TrianglePath(
                                points,
                                headSegment + 1,
                                tailSegment,
                                intersection);
                            closureDistance = 0f;
                            return path.Count >= 4;
                        }
                    }

                    tailDistance += Vector2.Distance(
                        points[tailSegment],
                        points[tailSegment + 1]);
                }

                headDistance += Vector2.Distance(
                    points[headSegment],
                    points[headSegment + 1]);
            }

            if (closureDistance <= maximumClosureDistanceReferencePixels)
            {
                path = new TrianglePath(points);
                return true;
            }

            path = default;
            return false;
        }

        /// <summary>寻找欧氏距离最大的两个处理点，稳定保留最先出现的同距组合。</summary>
        private static void FindFarthestPair(
            TrianglePath points,
            out int firstIndex,
            out int secondIndex,
            out float distanceSquared)
        {
            firstIndex = 0;
            secondIndex = 0;
            distanceSquared = 0f;
            for (int first = 0; first < points.Count - 1; first++)
            {
                for (int second = first + 1; second < points.Count; second++)
                {
                    float candidate = (points[second] - points[first]).sqrMagnitude;
                    if (candidate > distanceSquared)
                    {
                        firstIndex = first;
                        secondIndex = second;
                        distanceSquared = candidate;
                    }
                }
            }
        }

        /// <summary>返回离无限基线最远的点索引及其垂距，作为第三个角点候选。</summary>
        private static int FindFarthestFromLine(
            TrianglePath points,
            Vector2 start,
            Vector2 end,
            out float distance)
        {
            Vector2 baseline = end - start;
            float baselineLength = baseline.magnitude;
            int farthestIndex = -1;
            distance = 0f;
            for (int index = 0; index < points.Count; index++)
            {
                Vector2 offset = points[index] - start;
                float candidate = Math.Abs(baseline.x * offset.y - baseline.y * offset.x) /
                                  baselineLength;
                if (candidate > distance)
                {
                    distance = candidate;
                    farthestIndex = index;
                }
            }

            return farthestIndex;
        }

        /// <summary>返回点到三条候选边的最近距离。</summary>
        private static float DistanceToTriangle(
            Vector2 point,
            Vector2 first,
            Vector2 second,
            Vector2 third)
        {
            return Mathf.Sqrt(Math.Min(
                DistanceToSegmentSquared(point, first, second),
                Math.Min(
                    DistanceToSegmentSquared(point, second, third),
                    DistanceToSegmentSquared(point, third, first))));
        }

        /// <summary>判断两条非退化、非相邻路径线段是否相交，并返回交点。</summary>
        private static bool TryIntersectSegments(
            Vector2 firstStart,
            Vector2 firstEnd,
            Vector2 secondStart,
            Vector2 secondEnd,
            out Vector2 intersection)
        {
            Vector2 firstDirection = firstEnd - firstStart;
            Vector2 secondDirection = secondEnd - secondStart;
            if (firstDirection.sqrMagnitude <= MinimumSegmentSquared ||
                secondDirection.sqrMagnitude <= MinimumSegmentSquared)
            {
                intersection = default;
                return false;
            }

            float denominator = Cross(firstDirection, secondDirection);
            if (Math.Abs(denominator) <= MinimumSegmentSquared)
            {
                intersection = default;
                return false;
            }

            Vector2 offset = secondStart - firstStart;
            float firstRatio = Cross(offset, secondDirection) / denominator;
            float secondRatio = Cross(offset, firstDirection) / denominator;
            if (firstRatio < 0f || firstRatio > 1f || secondRatio < 0f || secondRatio > 1f)
            {
                intersection = default;
                return false;
            }

            intersection = firstStart + firstDirection * firstRatio;
            return true;
        }

        /// <summary>计算二维向量叉积的标量值。</summary>
        private static float Cross(Vector2 first, Vector2 second)
        {
            return first.x * second.y - first.y * second.x;
        }

        /// <summary>计算顶点处由另外两点构成的内角，结果为0到180度。</summary>
        private static float InteriorAngle(Vector2 vertex, Vector2 first, Vector2 second)
        {
            Vector2 firstDirection = first - vertex;
            Vector2 secondDirection = second - vertex;
            float denominator = Mathf.Sqrt(firstDirection.sqrMagnitude * secondDirection.sqrMagnitude);
            if (denominator <= MinimumSegmentSquared)
            {
                return 0f;
            }

            double cosine = Math.Max(-1d, Math.Min(1d, Vector2.Dot(firstDirection, secondDirection) / denominator));
            return (float)(Math.Acos(cosine) * 180d / Math.PI);
        }

        /// <summary>计算点到线段的平方距离，避免匹配循环产生临时分配。</summary>
        private static float DistanceToSegmentSquared(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            float segmentSquared = segment.sqrMagnitude;
            if (segmentSquared <= MinimumSegmentSquared)
            {
                return (point - start).sqrMagnitude;
            }

            float projection = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segmentSquared);
            Vector2 closest = start + segment * projection;
            return (point - closest).sqrMagnitude;
        }

        /// <summary>把达到下界的程度转换为0到1置信度。</summary>
        private static float ScoreLowerBound(float value, float minimum)
        {
            return Mathf.Clamp01(0.5f + 0.5f * (value - minimum) / minimum);
        }

        /// <summary>把低于上界的裕量转换为0到1置信度。</summary>
        private static float ScoreUpperBound(float value, float maximum)
        {
            return Mathf.Clamp01(1f - 0.5f * value / maximum);
        }

        /// <summary>验证形状阈值是有限正数。</summary>
        private static void ValidatePositive(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Triangle shape thresholds must be finite and positive.");
            }
        }

        /// <summary>以只读索引包装原路径，或无分配地表示裁掉首尾越界短尾后的闭合环。</summary>
        private readonly struct TrianglePath
        {
            private readonly IReadOnlyList<Vector2> points;
            private readonly int firstInteriorIndex;
            private readonly int lastInteriorIndex;
            private readonly Vector2 intersection;
            private readonly bool usesIntersection;

            public TrianglePath(IReadOnlyList<Vector2> sourcePoints)
            {
                points = sourcePoints;
                firstInteriorIndex = 0;
                lastInteriorIndex = 0;
                intersection = default;
                usesIntersection = false;
                Count = sourcePoints.Count;
            }

            public TrianglePath(
                IReadOnlyList<Vector2> sourcePoints,
                int configuredFirstInteriorIndex,
                int configuredLastInteriorIndex,
                Vector2 configuredIntersection)
            {
                points = sourcePoints;
                firstInteriorIndex = configuredFirstInteriorIndex;
                lastInteriorIndex = configuredLastInteriorIndex;
                intersection = configuredIntersection;
                usesIntersection = true;
                Count = configuredLastInteriorIndex - configuredFirstInteriorIndex + 3;
            }

            public int Count { get; }

            public Vector2 this[int index]
            {
                get
                {
                    if (!usesIntersection)
                    {
                        return points[index];
                    }

                    if (index == 0 || index == Count - 1)
                    {
                        return intersection;
                    }

                    return points[firstInteriorIndex + index - 1];
                }
            }
        }
    }
}

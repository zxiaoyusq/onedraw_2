using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>以无分配几何规则识别矩形和倾斜四边形，不要求边与屏幕坐标轴对齐。</summary>
    public static class SquareGestureMatcher
    {
        private const float MinimumSegmentSquared = 0.000001f;

        /// <summary>
        /// 选择最远点对作为候选四边形对角线，再从对角线两侧各取最远点组成四个顶点，
        /// 最后统一验证闭合、面积、内角以及全部处理点到四条候选边的最大偏差。
        /// </summary>
        public static bool TryMatch(
            IReadOnlyList<Vector2> points,
            float maximumClosureDistanceReferencePixels,
            float minimumAreaReferencePixelsSquared,
            float maximumEdgeDeviationReferencePixels,
            float minimumCornerAngleDegrees,
            out SquareGestureMatch match)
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
                throw new ArgumentOutOfRangeException(nameof(minimumCornerAngleDegrees));
            }

            if (points.Count < 5)
            {
                match = default;
                return false;
            }

            float closureDistance = Vector2.Distance(points[0], points[points.Count - 1]);
            if (closureDistance > maximumClosureDistanceReferencePixels)
            {
                match = default;
                return false;
            }

            FindFarthestPair(points, out int firstIndex, out int thirdIndex, out float diagonalSquared);
            if (diagonalSquared <= MinimumSegmentSquared)
            {
                match = default;
                return false;
            }

            Vector2 first = points[firstIndex];
            Vector2 third = points[thirdIndex];
            Vector2 diagonal = third - first;
            float diagonalLength = Mathf.Sqrt(diagonalSquared);
            int positiveIndex = -1;
            int negativeIndex = -1;
            float maximumPositiveDistance = 0f;
            float minimumNegativeDistance = 0f;
            for (int index = 0; index < points.Count; index++)
            {
                float signedDistance = Cross(diagonal, points[index] - first) / diagonalLength;
                if (signedDistance > maximumPositiveDistance)
                {
                    maximumPositiveDistance = signedDistance;
                    positiveIndex = index;
                }
                else if (signedDistance < minimumNegativeDistance)
                {
                    minimumNegativeDistance = signedDistance;
                    negativeIndex = index;
                }
            }

            if (positiveIndex < 0 || negativeIndex < 0)
            {
                match = default;
                return false;
            }

            Vector2 second = points[positiveIndex];
            Vector2 fourth = points[negativeIndex];
            float area = PolygonArea(first, second, third, fourth);
            if (area < minimumAreaReferencePixelsSquared ||
                !HasFourNonDegenerateEdges(first, second, third, fourth))
            {
                match = default;
                return false;
            }

            float minimumActualAngle = Math.Min(
                InteriorAngle(first, fourth, second),
                Math.Min(
                    InteriorAngle(second, first, third),
                    Math.Min(
                        InteriorAngle(third, second, fourth),
                        InteriorAngle(fourth, third, first))));
            if (minimumActualAngle < minimumCornerAngleDegrees)
            {
                match = default;
                return false;
            }

            float maximumDeviation = 0f;
            for (int index = 0; index < points.Count; index++)
            {
                maximumDeviation = Math.Max(
                    maximumDeviation,
                    DistanceToQuadrilateral(points[index], first, second, third, fourth));
                if (maximumDeviation > maximumEdgeDeviationReferencePixels)
                {
                    match = default;
                    return false;
                }
            }

            float confidence = Math.Min(
                ScoreUpperBound(closureDistance, maximumClosureDistanceReferencePixels),
                Math.Min(
                    ScoreLowerBound(area, minimumAreaReferencePixelsSquared),
                    Math.Min(
                        ScoreUpperBound(maximumDeviation, maximumEdgeDeviationReferencePixels),
                        ScoreLowerBound(minimumActualAngle, minimumCornerAngleDegrees))));
            match = new SquareGestureMatch(first, second, third, fourth, confidence);
            return true;
        }

        private static void FindFarthestPair(
            IReadOnlyList<Vector2> points,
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

        private static bool HasFourNonDegenerateEdges(
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Vector2 fourth)
        {
            return (second - first).sqrMagnitude > MinimumSegmentSquared &&
                   (third - second).sqrMagnitude > MinimumSegmentSquared &&
                   (fourth - third).sqrMagnitude > MinimumSegmentSquared &&
                   (first - fourth).sqrMagnitude > MinimumSegmentSquared;
        }

        private static float PolygonArea(
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Vector2 fourth)
        {
            return 0.5f * Math.Abs(
                Cross(first, second) + Cross(second, third) +
                Cross(third, fourth) + Cross(fourth, first));
        }

        private static float DistanceToQuadrilateral(
            Vector2 point,
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Vector2 fourth)
        {
            return Mathf.Sqrt(Math.Min(
                Math.Min(
                    DistanceToSegmentSquared(point, first, second),
                    DistanceToSegmentSquared(point, second, third)),
                Math.Min(
                    DistanceToSegmentSquared(point, third, fourth),
                    DistanceToSegmentSquared(point, fourth, first))));
        }

        private static float InteriorAngle(Vector2 vertex, Vector2 previous, Vector2 next)
        {
            Vector2 firstDirection = previous - vertex;
            Vector2 secondDirection = next - vertex;
            float denominator = Mathf.Sqrt(firstDirection.sqrMagnitude * secondDirection.sqrMagnitude);
            if (denominator <= MinimumSegmentSquared)
            {
                return 0f;
            }

            double cosine = Math.Max(-1d, Math.Min(1d, Vector2.Dot(firstDirection, secondDirection) / denominator));
            return (float)(Math.Acos(cosine) * 180d / Math.PI);
        }

        private static float DistanceToSegmentSquared(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            float segmentSquared = segment.sqrMagnitude;
            if (segmentSquared <= MinimumSegmentSquared)
            {
                return (point - start).sqrMagnitude;
            }

            float projection = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segmentSquared);
            return (point - (start + segment * projection)).sqrMagnitude;
        }

        private static float Cross(Vector2 first, Vector2 second) =>
            first.x * second.y - first.y * second.x;

        private static float ScoreLowerBound(float value, float minimum) =>
            Mathf.Clamp01(0.5f + 0.5f * (value - minimum) / minimum);

        private static float ScoreUpperBound(float value, float maximum) =>
            Mathf.Clamp01(1f - 0.5f * value / maximum);

        private static void ValidatePositive(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    "Square shape thresholds must be finite and positive.");
            }
        }
    }
}

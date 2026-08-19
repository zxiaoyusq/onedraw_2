using System;
using OneStrokeDemon.Input;
using UnityEngine;

namespace OneStrokeDemon.Fields
{
    /// <summary>提供开放轨迹墙或既有闭合方墙的有限厚边连续拦截规则，不依赖物理帧或MonoBehaviour。</summary>
    public static class SquareWallGeometry
    {
        private const float Epsilon = 0.0001f;

        /// <summary>
        /// 检查圆形实体从上一位置到期望位置的整段运动；任何墙边穿越或扫掠接触都会保留上一安全位置，
        /// 因而同一规则既阻止墙外实体进入，也阻止激活时已在墙内的实体穿出。
        /// </summary>
        public static bool TryBlockMotion(
            in GestureSpatialResult wall,
            Vector2 previousReferencePosition,
            Vector2 desiredReferencePosition,
            float bodyRadiusReferencePixels,
            float boundaryThicknessReferencePixels,
            out Vector2 resolvedReferencePosition)
        {
            ValidateWall(wall);
            ValidateNonNegative(bodyRadiusReferencePixels, nameof(bodyRadiusReferencePixels));
            ValidatePositive(boundaryThicknessReferencePixels, nameof(boundaryThicknessReferencePixels));
            ValidateVector(previousReferencePosition, nameof(previousReferencePosition));
            ValidateVector(desiredReferencePosition, nameof(desiredReferencePosition));
            resolvedReferencePosition = desiredReferencePosition;
            if ((desiredReferencePosition - previousReferencePosition).sqrMagnitude <= Epsilon * Epsilon)
            {
                return false;
            }

            float clearance = bodyRadiusReferencePixels + boundaryThicknessReferencePixels * 0.5f;
            if (wall.IsClosedPath &&
                IsPointInside(wall, previousReferencePosition) !=
                IsPointInside(wall, desiredReferencePosition))
            {
                resolvedReferencePosition = previousReferencePosition;
                return true;
            }

            int segmentCount = GetSegmentCount(wall);
            for (int edgeIndex = 0; edgeIndex < segmentCount; edgeIndex++)
            {
                Vector2 edgeStart = wall.GetVertex(edgeIndex);
                Vector2 edgeEnd = wall.GetVertex(
                    wall.IsClosedPath ? (edgeIndex + 1) % wall.VertexCount : edgeIndex + 1);
                float sweptDistance = SegmentDistanceSquared(
                    previousReferencePosition,
                    desiredReferencePosition,
                    edgeStart,
                    edgeEnd);
                if (sweptDistance > clearance * clearance)
                {
                    continue;
                }

                float previousDistance = DistanceToSegmentSquared(
                    previousReferencePosition,
                    edgeStart,
                    edgeEnd);
                float desiredDistance = DistanceToSegmentSquared(
                    desiredReferencePosition,
                    edgeStart,
                    edgeEnd);
                float previousSide = Cross(edgeEnd - edgeStart, previousReferencePosition - edgeStart);
                float desiredSide = Cross(edgeEnd - edgeStart, desiredReferencePosition - edgeStart);
                bool movesAwayOnSameSide = previousDistance <= clearance * clearance &&
                                           desiredDistance > previousDistance + Epsilon &&
                                           previousSide * desiredSide >= 0f;
                if (movesAwayOnSameSide)
                {
                    continue;
                }

                resolvedReferencePosition = previousReferencePosition;
                return true;
            }

            return false;
        }

        /// <summary>判断方墙边界是否位于攻击者与目标的直线路径之间。</summary>
        public static bool Separates(
            in GestureSpatialResult wall,
            Vector2 firstReferencePosition,
            Vector2 secondReferencePosition)
        {
            ValidateWall(wall);
            ValidateVector(firstReferencePosition, nameof(firstReferencePosition));
            ValidateVector(secondReferencePosition, nameof(secondReferencePosition));
            if (wall.IsClosedPath &&
                IsPointInside(wall, firstReferencePosition) !=
                IsPointInside(wall, secondReferencePosition))
            {
                return true;
            }

            int segmentCount = GetSegmentCount(wall);
            for (int edgeIndex = 0; edgeIndex < segmentCount; edgeIndex++)
            {
                if (SegmentsIntersect(
                        firstReferencePosition,
                        secondReferencePosition,
                        wall.GetVertex(edgeIndex),
                        wall.GetVertex(
                            wall.IsClosedPath ? (edgeIndex + 1) % wall.VertexCount : edgeIndex + 1)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>使用奇偶射线规则判断点是否位于识别产生的闭合方形轮廓内部。</summary>
        public static bool IsPointInside(in GestureSpatialResult wall, Vector2 point)
        {
            ValidateWall(wall);
            if (!wall.IsClosedPath)
            {
                throw new ArgumentException(
                    "An open trajectory wall has no inside region.",
                    nameof(wall));
            }

            bool inside = false;
            int previous = wall.VertexCount - 1;
            for (int current = 0; current < wall.VertexCount; current++)
            {
                Vector2 a = wall.GetVertex(current);
                Vector2 b = wall.GetVertex(previous);
                bool straddles = (a.y > point.y) != (b.y > point.y);
                if (straddles &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }

                previous = current;
            }

            return inside;
        }

        private static float SegmentDistanceSquared(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1)
        {
            if (SegmentsIntersect(a0, a1, b0, b1))
            {
                return 0f;
            }

            return Mathf.Min(
                Mathf.Min(DistanceToSegmentSquared(a0, b0, b1), DistanceToSegmentSquared(a1, b0, b1)),
                Mathf.Min(DistanceToSegmentSquared(b0, a0, a1), DistanceToSegmentSquared(b1, a0, a1)));
        }

        private static float DistanceToSegmentSquared(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared <= Epsilon * Epsilon)
            {
                return (point - start).sqrMagnitude;
            }

            float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared);
            return (point - (start + segment * t)).sqrMagnitude;
        }

        private static bool SegmentsIntersect(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1)
        {
            float a = Cross(a1 - a0, b0 - a0);
            float b = Cross(a1 - a0, b1 - a0);
            float c = Cross(b1 - b0, a0 - b0);
            float d = Cross(b1 - b0, a1 - b0);
            if (((a > Epsilon && b < -Epsilon) || (a < -Epsilon && b > Epsilon)) &&
                ((c > Epsilon && d < -Epsilon) || (c < -Epsilon && d > Epsilon)))
            {
                return true;
            }

            return Mathf.Abs(a) <= Epsilon && IsOnSegment(b0, a0, a1) ||
                   Mathf.Abs(b) <= Epsilon && IsOnSegment(b1, a0, a1) ||
                   Mathf.Abs(c) <= Epsilon && IsOnSegment(a0, b0, b1) ||
                   Mathf.Abs(d) <= Epsilon && IsOnSegment(a1, b0, b1);
        }

        private static bool IsOnSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            return point.x >= Mathf.Min(start.x, end.x) - Epsilon &&
                   point.x <= Mathf.Max(start.x, end.x) + Epsilon &&
                   point.y >= Mathf.Min(start.y, end.y) - Epsilon &&
                   point.y <= Mathf.Max(start.y, end.y) + Epsilon;
        }

        private static float Cross(Vector2 first, Vector2 second) =>
            first.x * second.y - first.y * second.x;

        private static void ValidateWall(in GestureSpatialResult wall)
        {
            bool hasValidTopology = wall.IsClosedPath
                ? wall.VertexCount >= 3
                : wall.VertexCount >= 2;
            if (!wall.IsValid || wall.GestureType != GestureType.Square || !hasValidTopology)
            {
                throw new ArgumentException(
                    "Square wall geometry requires a valid closed outline or open trajectory.",
                    nameof(wall));
            }
        }

        private static int GetSegmentCount(in GestureSpatialResult wall) =>
            wall.IsClosedPath ? wall.VertexCount : wall.VertexCount - 1;

        private static void ValidateVector(Vector2 value, string parameterName)
        {
            if (float.IsNaN(value.x) || float.IsInfinity(value.x) ||
                float.IsNaN(value.y) || float.IsInfinity(value.y))
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static void ValidatePositive(float value, string parameterName)
        {
            ValidateNonNegative(value, parameterName);
            if (value <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static void ValidateNonNegative(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }
}

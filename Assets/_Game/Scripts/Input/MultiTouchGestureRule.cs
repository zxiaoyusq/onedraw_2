using System;

namespace OneStrokeDemon.Input
{
    /// <summary>描述一种由调用方注入的多指运动识别规则，不携带技能效果语义。</summary>
    public sealed class MultiTouchGestureRule
    {
        /// <summary>创建一条完整规则；所有距离使用1920×1080参考像素。</summary>
        public MultiTouchGestureRule(
            string gestureId,
            int fingerCount,
            MultiTouchGestureDirection direction,
            double joinWindowSeconds,
            double releaseSkewSeconds,
            float minimumTravelReferencePixels,
            float maximumOffAxisDriftReferencePixels,
            float directionToleranceDegrees,
            float minimumFingerSpacingReferencePixels,
            float maximumFingerSpacingReferencePixels)
        {
            if (string.IsNullOrWhiteSpace(gestureId))
            {
                throw new ArgumentException("Gesture ID must not be empty.", nameof(gestureId));
            }

            if (fingerCount < 2 || fingerCount > 10)
            {
                throw new ArgumentOutOfRangeException(nameof(fingerCount));
            }

            if (!Enum.IsDefined(typeof(MultiTouchGestureDirection), direction))
            {
                throw new ArgumentOutOfRangeException(nameof(direction));
            }

            if (direction == MultiTouchGestureDirection.PinchIn && fingerCount != 2)
            {
                throw new ArgumentException(
                    "PinchIn currently requires exactly two fingers.",
                    nameof(fingerCount));
            }

            ValidateFiniteNonNegative(joinWindowSeconds, nameof(joinWindowSeconds));
            ValidateFiniteNonNegative(releaseSkewSeconds, nameof(releaseSkewSeconds));
            ValidateFinitePositive(minimumTravelReferencePixels, nameof(minimumTravelReferencePixels));
            ValidateFiniteNonNegative(
                maximumOffAxisDriftReferencePixels,
                nameof(maximumOffAxisDriftReferencePixels));
            if (!IsFinite(directionToleranceDegrees) ||
                directionToleranceDegrees < 0f ||
                directionToleranceDegrees >= 90f)
            {
                throw new ArgumentOutOfRangeException(nameof(directionToleranceDegrees));
            }

            ValidateFiniteNonNegative(
                minimumFingerSpacingReferencePixels,
                nameof(minimumFingerSpacingReferencePixels));
            ValidateFinitePositive(
                maximumFingerSpacingReferencePixels,
                nameof(maximumFingerSpacingReferencePixels));
            if (maximumFingerSpacingReferencePixels <= minimumFingerSpacingReferencePixels)
            {
                throw new ArgumentException(
                    "Maximum finger spacing must be greater than minimum finger spacing.",
                    nameof(maximumFingerSpacingReferencePixels));
            }

            GestureId = gestureId;
            FingerCount = fingerCount;
            Direction = direction;
            JoinWindowSeconds = joinWindowSeconds;
            ReleaseSkewSeconds = releaseSkewSeconds;
            MinimumTravelReferencePixels = minimumTravelReferencePixels;
            MaximumOffAxisDriftReferencePixels = maximumOffAxisDriftReferencePixels;
            DirectionToleranceDegrees = directionToleranceDegrees;
            MinimumFingerSpacingReferencePixels = minimumFingerSpacingReferencePixels;
            MaximumFingerSpacingReferencePixels = maximumFingerSpacingReferencePixels;
        }

        /// <summary>获取由配置层提供的稳定手势ID。</summary>
        public string GestureId { get; }

        /// <summary>获取必须精确匹配的参与手指数。</summary>
        public int FingerCount { get; }

        /// <summary>获取所有手指必须共同满足的主运动模式。</summary>
        public MultiTouchGestureDirection Direction { get; }

        /// <summary>获取最早与最晚起指允许的最大秒差。</summary>
        public double JoinWindowSeconds { get; }

        /// <summary>获取最早与最晚抬指允许的最大秒差。</summary>
        public double ReleaseSkewSeconds { get; }

        /// <summary>获取竖滑单指位移或合拢总收缩量必须达到的最小值。</summary>
        public float MinimumTravelReferencePixels { get; }

        /// <summary>获取竖滑的横向漂移或合拢手势中心/轨迹偏轴移动上限。</summary>
        public float MaximumOffAxisDriftReferencePixels { get; }

        /// <summary>获取净位移相对竖滑方向或向心方向允许的最大夹角。</summary>
        public float DirectionToleranceDegrees { get; }

        /// <summary>获取相邻手指起终点允许的最小间距。</summary>
        public float MinimumFingerSpacingReferencePixels { get; }

        /// <summary>获取相邻手指起终点允许的最大间距。</summary>
        public float MaximumFingerSpacingReferencePixels { get; }

        private static void ValidateFiniteNonNegative(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static void ValidateFinitePositive(float value, string parameterName)
        {
            if (!IsFinite(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static void ValidateFiniteNonNegative(float value, string parameterName)
        {
            if (!IsFinite(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}

using System;
using UnityEngine;

namespace OneStrokeDemon.Fields
{
    /// <summary>保存配置映射后的方墙耐久、边界厚度和表现参数。</summary>
    public readonly struct SquareWallDefinition
    {
        public SquareWallDefinition(
            long maximumDurability,
            float boundaryThicknessReferencePixels,
            Color32 edgeColor,
            Color32 fillColor,
            Color32 hitColor,
            float hitFlashSeconds)
        {
            if (maximumDurability <= 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumDurability));
            }

            ValidatePositive(boundaryThicknessReferencePixels, nameof(boundaryThicknessReferencePixels));
            ValidatePositive(hitFlashSeconds, nameof(hitFlashSeconds));
            MaximumDurability = maximumDurability;
            BoundaryThicknessReferencePixels = boundaryThicknessReferencePixels;
            EdgeColor = edgeColor;
            FillColor = fillColor;
            HitColor = hitColor;
            HitFlashSeconds = hitFlashSeconds;
            IsConfigured = true;
        }

        public bool IsConfigured { get; }
        public long MaximumDurability { get; }
        public float BoundaryThicknessReferencePixels { get; }
        public Color32 EdgeColor { get; }
        public Color32 FillColor { get; }
        public Color32 HitColor { get; }
        public float HitFlashSeconds { get; }

        private static void ValidatePositive(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }
}

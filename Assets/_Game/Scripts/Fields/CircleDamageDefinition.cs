using System;
using UnityEngine;

namespace OneStrokeDemon.Fields
{
    /// <summary>保存配置映射后的圆形法阵伤害节拍与表现参数。</summary>
    public readonly struct CircleDamageDefinition
    {
        public CircleDamageDefinition(
            long tickDamage,
            float tickIntervalSeconds,
            float lineWidthReferencePixels,
            Color32 edgeColor,
            Color32 fillColor,
            Color32 pulseColor,
            float pulseSeconds)
        {
            if (tickDamage <= 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(tickDamage));
            }

            ValidatePositive(tickIntervalSeconds, nameof(tickIntervalSeconds));
            ValidatePositive(lineWidthReferencePixels, nameof(lineWidthReferencePixels));
            ValidatePositive(pulseSeconds, nameof(pulseSeconds));
            TickDamage = tickDamage;
            TickIntervalSeconds = tickIntervalSeconds;
            LineWidthReferencePixels = lineWidthReferencePixels;
            EdgeColor = edgeColor;
            FillColor = fillColor;
            PulseColor = pulseColor;
            PulseSeconds = pulseSeconds;
            IsConfigured = true;
        }

        public bool IsConfigured { get; }
        public long TickDamage { get; }
        public float TickIntervalSeconds { get; }
        public float LineWidthReferencePixels { get; }
        public Color32 EdgeColor { get; }
        public Color32 FillColor { get; }
        public Color32 PulseColor { get; }
        public float PulseSeconds { get; }

        private static void ValidatePositive(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }
}

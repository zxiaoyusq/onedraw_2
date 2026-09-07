using System;
using OneStrokeDemon.Config;

namespace OneStrokeDemon.Fields
{
    /// <summary>留墨的唯一数值定义；容量限制同时约束规则缓冲和视图顶点预算。</summary>
    public readonly struct InkTrailSettings
    {
        public InkTrailSettings(float lifetime, float interval, long damage, int capacity, int maxStacks, float radius)
        {
            if (!float.IsFinite(lifetime) || !float.IsFinite(interval) || !float.IsFinite(radius) ||
                lifetime <= interval || interval <= 0f || damage <= 0 || capacity < 4 || capacity > 512 ||
                maxStacks < 1 || maxStacks > 4 || radius <= 0f) throw new ArgumentOutOfRangeException();
            Lifetime = lifetime; Interval = interval; Damage = damage;
            Capacity = capacity; MaxStacks = maxStacks; Radius = radius;
        }
        public float Lifetime { get; }
        public float Interval { get; }
        public long Damage { get; }
        public int Capacity { get; }
        public int MaxStacks { get; }
        public float Radius { get; }

        /// <summary>只读Global数值与笔架势线宽，不增加Inspector兜底。</summary>
        public static InkTrailSettings FromConfig(IConfigProvider config) => new InkTrailSettings(
            config.GetGlobal(ConfigIds.GlobalKeys.InkLifetimeSec).FloatValue.Value,
            config.GetGlobal(ConfigIds.GlobalKeys.InkTickIntervalSec).FloatValue.Value,
            config.GetGlobal(ConfigIds.GlobalKeys.InkTickDamage).IntValue.Value,
            (int)config.GetGlobal(ConfigIds.GlobalKeys.InkMaxSegments).IntValue.Value,
            (int)config.GetGlobal(ConfigIds.GlobalKeys.InkMaxStacks).IntValue.Value,
            config.GetStance(ConfigIds.Stances.StanceTalisman).StrokeWidthRefPx * 0.5f);
    }
}

using System;

namespace OneStrokeDemon.Skills
{
    /// <summary>描述某技能在指定玩法时间的只读冷却投影；读取不会推进或重置冷却。</summary>
    public readonly struct SkillCooldownSnapshot
    {
        internal SkillCooldownSnapshot(
            string skillId,
            double timestamp,
            double cooldownUntil,
            float configuredDurationSeconds)
        {
            SkillId = skillId ?? string.Empty;
            Timestamp = timestamp;
            CooldownUntil = cooldownUntil;
            ConfiguredDurationSeconds = configuredDurationSeconds;
            RemainingSeconds = Math.Max(0d, cooldownUntil - timestamp);
            NormalizedRemaining = configuredDurationSeconds <= 0f
                ? 0f
                : (float)Math.Min(1d, RemainingSeconds / configuredDurationSeconds);
            IsReady = RemainingSeconds <= 0d;
            IsValid = true;
        }

        public string SkillId { get; }
        public double Timestamp { get; }
        public double CooldownUntil { get; }
        public float ConfiguredDurationSeconds { get; }
        public double RemainingSeconds { get; }
        public float NormalizedRemaining { get; }
        public bool IsReady { get; }
        public bool IsValid { get; }
    }
}

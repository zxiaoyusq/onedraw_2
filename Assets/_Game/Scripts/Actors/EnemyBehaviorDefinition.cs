using System;
using OneStrokeDemon.Config;

namespace OneStrokeDemon.Actors
{
    /// <summary>敌人可组合特殊行为的稳定类型；具体数值全部来自 EnemyBehaviors 配置表。</summary>
    public enum EnemyBehaviorType
    {
        None = 0,
        StealthGhost = 1,
        BombHazard = 2,
    }

    /// <summary>隐身幽灵在一个显隐周期中的当前阶段。</summary>
    public enum EnemyVisibilityPhase
    {
        Visible = 0,
        Warning = 1,
        Hidden = 2,
    }

    /// <summary>让隐身幽灵提前显形的玩法来源，用于保留可测试的反制语义。</summary>
    public enum EnemyRevealReason
    {
        None = 0,
        PlayerProximity = 1,
        SquareWall = 2,
        CircleField = 3,
    }

    /// <summary>特殊行为请求从关卡活动集合移除实体的原因。</summary>
    public enum EnemyBehaviorRemovalReason
    {
        None = 0,
        NaturalExpiry = 1,
        BombTriggered = 2,
    }

    /// <summary>从配置冻结出的敌人特殊行为定义；不依赖 MonoBehaviour，供运行时和测试共享。</summary>
    public readonly struct EnemyBehaviorDefinition
    {
        internal EnemyBehaviorDefinition(EnemyBehaviorConfig row, EnemyBehaviorType type)
        {
            BehaviorId = row.BehaviorId;
            Type = type;
            VisibleSeconds = row.VisibleSec;
            WarningSeconds = row.WarningSec;
            HiddenSeconds = row.HiddenSec;
            RevealDistanceReferencePixels = row.RevealDistanceRefPx;
            RevealStunSeconds = row.RevealStunSec;
            LifetimeSeconds = row.LifetimeSec;
            BacklashDamage = row.BacklashDamage;
            VisibleAlpha = row.VisibleAlpha;
            WarningMinimumAlpha = row.WarningMinAlpha;
            HiddenAlpha = row.HiddenAlpha;
            IndicatorRadiusReferencePixels = row.IndicatorRadiusRefPx;
            IndicatorLineWidthReferencePixels = row.IndicatorLineWidthRefPx;
            IndicatorColorHex = row.IndicatorColorHex;
            IndicatorPulseSeconds = row.IndicatorPulseSec;
            IsConfigured = true;
        }

        public string BehaviorId { get; }
        public EnemyBehaviorType Type { get; }
        public double VisibleSeconds { get; }
        public double WarningSeconds { get; }
        public double HiddenSeconds { get; }
        public double RevealDistanceReferencePixels { get; }
        public double RevealStunSeconds { get; }
        public double LifetimeSeconds { get; }
        public long BacklashDamage { get; }
        public float VisibleAlpha { get; }
        public float WarningMinimumAlpha { get; }
        public float HiddenAlpha { get; }
        public float IndicatorRadiusReferencePixels { get; }
        public float IndicatorLineWidthReferencePixels { get; }
        public string IndicatorColorHex { get; }
        public float IndicatorPulseSeconds { get; }
        public bool IsConfigured { get; }

        /// <summary>按行为 ID 读取配置并冻结为领域定义，不以 enemyId 推断行为。</summary>
        public static EnemyBehaviorDefinition Create(
            IConfigProvider configProvider,
            string behaviorId)
        {
            if (configProvider == null)
            {
                throw new ArgumentNullException(nameof(configProvider));
            }

            if (string.IsNullOrWhiteSpace(behaviorId))
            {
                throw new ArgumentException("Enemy behavior id must be non-empty.", nameof(behaviorId));
            }

            EnemyBehaviorConfig row = configProvider.GetEnemyBehavior(behaviorId);
            return new EnemyBehaviorDefinition(row, ParseType(row));
        }

        private static EnemyBehaviorType ParseType(EnemyBehaviorConfig row)
        {
            switch (row.BehaviorType)
            {
                case "None": return EnemyBehaviorType.None;
                case "StealthGhost": return EnemyBehaviorType.StealthGhost;
                case "BombHazard": return EnemyBehaviorType.BombHazard;
                default:
                    throw new ArgumentException(
                        $"Enemy behavior '{row.BehaviorId}' has unsupported type '{row.BehaviorType}'.",
                        nameof(row));
            }
        }
    }
}

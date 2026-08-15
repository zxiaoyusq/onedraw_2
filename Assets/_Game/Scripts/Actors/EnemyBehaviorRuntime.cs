using System;

namespace OneStrokeDemon.Actors
{
    /// <summary>用玩法时间推进显隐与危险生命周期；暂停时相同时间戳不会改变状态。</summary>
    public sealed class EnemyBehaviorRuntime
    {
        private readonly EnemyBehaviorDefinition definition;
        private readonly double spawnedAt;
        private double cycleStartedAt;
        private double stunnedUntil;
        private double lastTimestamp;
        private EnemyRevealReason lastRevealReason;
        private EnemyBehaviorRemovalReason removalReason;

        public EnemyBehaviorRuntime(in EnemyBehaviorDefinition configuredDefinition, double gameplayTimestamp)
        {
            if (!configuredDefinition.IsConfigured)
            {
                throw new ArgumentException("Enemy behavior definition must be configured.", nameof(configuredDefinition));
            }

            ValidateTimestamp(gameplayTimestamp, nameof(gameplayTimestamp));
            definition = configuredDefinition;
            spawnedAt = gameplayTimestamp;
            cycleStartedAt = gameplayTimestamp;
            stunnedUntil = gameplayTimestamp;
            lastTimestamp = gameplayTimestamp;
        }

        public EnemyBehaviorDefinition Definition => definition;

        /// <summary>推进到指定玩法时间并返回行为投影；时间戳必须单调不减。</summary>
        public EnemyBehaviorSnapshot Advance(double gameplayTimestamp)
        {
            ValidateMonotonic(gameplayTimestamp);
            lastTimestamp = gameplayTimestamp;
            if (definition.Type == EnemyBehaviorType.BombHazard &&
                removalReason == EnemyBehaviorRemovalReason.None &&
                gameplayTimestamp - spawnedAt >= definition.LifetimeSeconds)
            {
                removalReason = EnemyBehaviorRemovalReason.NaturalExpiry;
            }

            return CreateSnapshot(gameplayTimestamp);
        }

        /// <summary>仅在隐身阶段接受反制显形；方墙显形同时启用配置化僵直。</summary>
        public bool TryReveal(EnemyRevealReason reason, double gameplayTimestamp)
        {
            if (reason == EnemyRevealReason.None)
            {
                throw new ArgumentOutOfRangeException(nameof(reason));
            }

            EnemyBehaviorSnapshot current = Advance(gameplayTimestamp);
            if (definition.Type != EnemyBehaviorType.StealthGhost ||
                current.VisibilityPhase != EnemyVisibilityPhase.Hidden ||
                current.RemovalRequested)
            {
                return false;
            }

            cycleStartedAt = gameplayTimestamp;
            lastRevealReason = reason;
            if (reason == EnemyRevealReason.SquareWall)
            {
                stunnedUntil = gameplayTimestamp + definition.RevealStunSeconds;
            }

            return true;
        }

        /// <summary>隐身幽灵的下一位置进入配置距离时提前显形，避免不可见接触伤害。</summary>
        public bool TryRevealByProximity(
            double enemyX,
            double enemyY,
            double playerX,
            double playerY,
            double gameplayTimestamp)
        {
            EnemyBehaviorSnapshot current = Advance(gameplayTimestamp);
            if (definition.Type != EnemyBehaviorType.StealthGhost ||
                current.VisibilityPhase != EnemyVisibilityPhase.Hidden)
            {
                return false;
            }

            double dx = enemyX - playerX;
            double dy = enemyY - playerY;
            double distance = definition.RevealDistanceReferencePixels;
            if ((dx * dx) + (dy * dy) > distance * distance)
            {
                return false;
            }

            return TryReveal(EnemyRevealReason.PlayerProximity, gameplayTimestamp);
        }

        /// <summary>炸弹第一次受到玩家伤害时冻结为反噬移除；到期后不能再次触发伤害。</summary>
        public bool TryTriggerBomb(double gameplayTimestamp)
        {
            EnemyBehaviorSnapshot current = Advance(gameplayTimestamp);
            if (definition.Type != EnemyBehaviorType.BombHazard || current.RemovalRequested)
            {
                return false;
            }

            removalReason = EnemyBehaviorRemovalReason.BombTriggered;
            return true;
        }

        private EnemyBehaviorSnapshot CreateSnapshot(double gameplayTimestamp)
        {
            EnemyVisibilityPhase phase = ResolveVisibilityPhase(gameplayTimestamp, out double phaseProgress);
            bool removed = removalReason != EnemyBehaviorRemovalReason.None;
            bool stunned = gameplayTimestamp < stunnedUntil;
            bool hidden = definition.Type == EnemyBehaviorType.StealthGhost &&
                          phase == EnemyVisibilityPhase.Hidden;
            float bodyAlpha = ResolveBodyAlpha(phase, phaseProgress);
            float indicatorAlpha = ResolveIndicatorAlpha(gameplayTimestamp);
            bool stationaryBomb = definition.Type == EnemyBehaviorType.BombHazard;
            return new EnemyBehaviorSnapshot(
                definition.Type,
                phase,
                lastRevealReason,
                removalReason,
                directStrokeTargetable: !removed && !hidden,
                canMove: !removed && !stationaryBomb && !stunned,
                canAttack: !removed && !stationaryBomb && !hidden && !stunned,
                bodyAlpha,
                indicatorAlpha);
        }

        private EnemyVisibilityPhase ResolveVisibilityPhase(
            double gameplayTimestamp,
            out double phaseProgress)
        {
            phaseProgress = 0d;
            if (definition.Type != EnemyBehaviorType.StealthGhost)
            {
                return EnemyVisibilityPhase.Visible;
            }

            double cycle = definition.VisibleSeconds + definition.WarningSeconds + definition.HiddenSeconds;
            double elapsed = (gameplayTimestamp - cycleStartedAt) % cycle;
            if (elapsed < definition.VisibleSeconds)
            {
                phaseProgress = elapsed / definition.VisibleSeconds;
                return EnemyVisibilityPhase.Visible;
            }

            elapsed -= definition.VisibleSeconds;
            if (elapsed < definition.WarningSeconds)
            {
                phaseProgress = elapsed / definition.WarningSeconds;
                return EnemyVisibilityPhase.Warning;
            }

            elapsed -= definition.WarningSeconds;
            phaseProgress = elapsed / definition.HiddenSeconds;
            return EnemyVisibilityPhase.Hidden;
        }

        private float ResolveBodyAlpha(EnemyVisibilityPhase phase, double phaseProgress)
        {
            switch (phase)
            {
                case EnemyVisibilityPhase.Warning:
                    double triangle = 1d - Math.Abs((phaseProgress * 2d) - 1d);
                    return (float)(definition.VisibleAlpha +
                        ((definition.WarningMinimumAlpha - definition.VisibleAlpha) * triangle));
                case EnemyVisibilityPhase.Hidden:
                    return definition.HiddenAlpha;
                default:
                    return definition.VisibleAlpha;
            }
        }

        private float ResolveIndicatorAlpha(double gameplayTimestamp)
        {
            if (definition.Type == EnemyBehaviorType.None || definition.IndicatorPulseSeconds <= 0f)
            {
                return 0f;
            }

            double phase = ((gameplayTimestamp - spawnedAt) / definition.IndicatorPulseSeconds) * Math.PI * 2d;
            return (float)(0.55d + (0.45d * ((Math.Sin(phase) + 1d) * 0.5d)));
        }

        private void ValidateMonotonic(double gameplayTimestamp)
        {
            ValidateTimestamp(gameplayTimestamp, nameof(gameplayTimestamp));
            if (gameplayTimestamp < lastTimestamp)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(gameplayTimestamp),
                    "Enemy behavior gameplay timestamp must be monotonic.");
            }
        }

        private static void ValidateTimestamp(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }
}

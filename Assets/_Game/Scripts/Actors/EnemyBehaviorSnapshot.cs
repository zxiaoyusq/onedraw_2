namespace OneStrokeDemon.Actors
{
    /// <summary>敌人特殊行为在某一玩法时间点的只读投影，供碰撞、命中与表现共同消费。</summary>
    public readonly struct EnemyBehaviorSnapshot
    {
        internal EnemyBehaviorSnapshot(
            EnemyBehaviorType type,
            EnemyVisibilityPhase visibilityPhase,
            EnemyRevealReason lastRevealReason,
            EnemyBehaviorRemovalReason removalReason,
            bool directStrokeTargetable,
            bool canMove,
            bool canAttack,
            float bodyAlpha,
            float indicatorAlpha)
        {
            Type = type;
            VisibilityPhase = visibilityPhase;
            LastRevealReason = lastRevealReason;
            RemovalReason = removalReason;
            DirectStrokeTargetable = directStrokeTargetable;
            CanMove = canMove;
            CanAttack = canAttack;
            BodyAlpha = bodyAlpha;
            IndicatorAlpha = indicatorAlpha;
            IsValid = true;
        }

        public EnemyBehaviorType Type { get; }
        public EnemyVisibilityPhase VisibilityPhase { get; }
        public EnemyRevealReason LastRevealReason { get; }
        public EnemyBehaviorRemovalReason RemovalReason { get; }
        public bool DirectStrokeTargetable { get; }
        public bool CanMove { get; }
        public bool CanAttack { get; }
        public float BodyAlpha { get; }
        public float IndicatorAlpha { get; }
        public bool IsValid { get; }
        public bool RemovalRequested => RemovalReason != EnemyBehaviorRemovalReason.None;
        public bool IsBombHazard => Type == EnemyBehaviorType.BombHazard;
    }
}

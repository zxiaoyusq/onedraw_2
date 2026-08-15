namespace OneStrokeDemon.Fields
{
    /// <summary>冻结一次方墙承伤前后耐久以及是否击破，供投射物回收和表现反馈共享。</summary>
    public readonly struct SquareWallImpactResult
    {
        internal SquareWallImpactResult(
            string fieldId,
            long durabilityBefore,
            long durabilityAfter,
            long appliedDamage,
            bool destroyed)
        {
            FieldId = fieldId;
            DurabilityBefore = durabilityBefore;
            DurabilityAfter = durabilityAfter;
            AppliedDamage = appliedDamage;
            Destroyed = destroyed;
            IsValid = true;
        }

        public bool IsValid { get; }
        public string FieldId { get; }
        public long DurabilityBefore { get; }
        public long DurabilityAfter { get; }
        public long AppliedDamage { get; }
        public bool Destroyed { get; }
    }
}

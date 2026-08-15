using System;
using OneStrokeDemon.Input;

namespace OneStrokeDemon.Fields
{
    /// <summary>同类持续场域已经存在时允许采用的替换策略。</summary>
    public enum PersistentFieldReplacementPolicy
    {
        /// <summary>先回收旧场域租约，再以新空间结果和完整寿命激活。</summary>
        ReplaceSameType = 0
    }

    /// <summary>保存配置映射后的不可变持续场域生命周期定义。</summary>
    public readonly struct PersistentFieldDefinition
    {
        public PersistentFieldDefinition(
            string fieldId,
            GestureType gestureType,
            float durationSeconds,
            int poolPrewarm,
            PersistentFieldReplacementPolicy replacementPolicy)
        {
            if (string.IsNullOrWhiteSpace(fieldId))
            {
                throw new ArgumentException("Persistent field ID must be non-empty.", nameof(fieldId));
            }

            if (gestureType != GestureType.Square && gestureType != GestureType.Circle)
            {
                throw new ArgumentOutOfRangeException(nameof(gestureType));
            }

            if (float.IsNaN(durationSeconds) || float.IsInfinity(durationSeconds) || durationSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            }

            if (poolPrewarm < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(poolPrewarm));
            }

            if (!Enum.IsDefined(typeof(PersistentFieldReplacementPolicy), replacementPolicy))
            {
                throw new ArgumentOutOfRangeException(nameof(replacementPolicy));
            }

            FieldId = fieldId;
            GestureType = gestureType;
            DurationSeconds = durationSeconds;
            PoolPrewarm = poolPrewarm;
            ReplacementPolicy = replacementPolicy;
        }

        public string FieldId { get; }
        public GestureType GestureType { get; }
        public float DurationSeconds { get; }
        public int PoolPrewarm { get; }
        public PersistentFieldReplacementPolicy ReplacementPolicy { get; }
    }
}

using System;

namespace OneStrokeDemon.Fields
{
    /// <summary>按玩法时间为单个圆形法阵生成确定性Tick，暂停传入0时不推进。</summary>
    public sealed class CircleFieldTickScheduler
    {
        private long activationId;
        private float elapsedSeconds;

        /// <summary>推进当前激活实例；替换场域会重置节拍，不继承旧法阵的剩余时间。</summary>
        public int Advance(long currentActivationId, float gameplayDeltaSeconds, float intervalSeconds)
        {
            if (currentActivationId <= 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(currentActivationId));
            }

            ValidateFiniteNonNegative(gameplayDeltaSeconds, nameof(gameplayDeltaSeconds));
            if (float.IsNaN(intervalSeconds) || float.IsInfinity(intervalSeconds) || intervalSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(intervalSeconds));
            }

            if (activationId != currentActivationId)
            {
                activationId = currentActivationId;
                elapsedSeconds = 0f;
            }

            elapsedSeconds += gameplayDeltaSeconds;
            int tickCount = 0;
            while (elapsedSeconds + 0.000001f >= intervalSeconds)
            {
                elapsedSeconds -= intervalSeconds;
                tickCount++;
            }

            return tickCount;
        }

        /// <summary>场域消失或会话重开时清除旧激活实例的节拍。</summary>
        public void Reset()
        {
            activationId = 0L;
            elapsedSeconds = 0f;
        }

        private static void ValidateFiniteNonNegative(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }
}

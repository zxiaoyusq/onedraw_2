using System;
using System.Collections.Generic;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Config;
using OneStrokeDemon.Skills;

namespace OneStrokeDemon.Bootstrap
{
    /// <summary>
    /// 保存由配置中`ApplyBuff/AllEnemies`产生的短期全局光环，使激活后才出生的敌人获得同一Buff的剩余时长。
    /// 当前敌人仍由SkillService原有效果链处理，本类型不复制倍率、持续时间或目标筛选数值。
    /// </summary>
    internal sealed class ProductionGlobalBuffAuraRuntime
    {
        private readonly IConfigProvider config;
        private BuffConfig activeBuff;
        private string sourceId = string.Empty;
        private double expiresAt;

        public ProductionGlobalBuffAuraRuntime(IConfigProvider configProvider)
        {
            config = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
        }

        /// <summary>从已成功激活的技能效果组提取唯一全敌Buff，并以配置持续时间刷新光环。</summary>
        public bool ActivateFromSkill(string skillId, double gameplayTimestamp)
        {
            ValidateTimestamp(gameplayTimestamp);
            SkillConfig skill = config.GetSkill(skillId);
            IReadOnlyList<SkillEffectConfig> effects = config.GetSkillEffects(skill.EffectGroupId);
            SkillEffectConfig auraEffect = null;
            for (int index = 0; index < effects.Count; index++)
            {
                SkillEffectConfig effect = effects[index];
                if (string.Equals(effect.EffectType, SkillEffectTypes.ApplyBuff, StringComparison.Ordinal) &&
                    string.Equals(effect.TargetType, SkillTargetTypes.AllEnemies, StringComparison.Ordinal))
                {
                    if (auraEffect != null)
                    {
                        throw new InvalidOperationException(
                            $"Multi-touch skill '{skillId}' cannot define multiple AllEnemies buff auras.");
                    }

                    auraEffect = effect;
                }
            }

            if (auraEffect == null)
            {
                return false;
            }

            BuffConfig buff = config.GetBuff(auraEffect.BuffId);
            double duration = auraEffect.DurationSec > 0f ? auraEffect.DurationSec : buff.DurationSec;
            if (double.IsNaN(duration) || double.IsInfinity(duration) || duration <= 0d)
            {
                throw new InvalidOperationException(
                    $"Multi-touch skill '{skillId}' aura requires a positive configured duration.");
            }

            activeBuff = buff;
            sourceId = skill.SkillId;
            expiresAt = gameplayTimestamp + duration;
            return true;
        }

        /// <summary>若光环仍有效，则以剩余玩法时长把同一配置Buff应用到新出生敌人。</summary>
        public bool TryApplyToSpawnedEnemy(
            EnemyController enemy,
            double gameplayTimestamp,
            double actorTimestamp)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            ValidateTimestamp(gameplayTimestamp);
            ValidateTimestamp(actorTimestamp);
            if (activeBuff == null || gameplayTimestamp >= expiresAt)
            {
                Clear();
                return false;
            }

            double remaining = expiresAt - gameplayTimestamp;
            return enemy.ApplyBuff(
                activeBuff,
                remaining,
                sourceId,
                Math.Max(actorTimestamp, enemy.State.LastTimestamp)).Changed;
        }

        public void Clear()
        {
            activeBuff = null;
            sourceId = string.Empty;
            expiresAt = 0d;
        }

        private static void ValidateTimestamp(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
        }
    }
}

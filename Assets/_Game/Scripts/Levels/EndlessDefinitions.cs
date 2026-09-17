using System;
using System.Collections.Generic;
using OneStrokeDemon.Config;

namespace OneStrokeDemon.Levels
{
    /// <summary>决定关卡使用固定波次时间轴还是无尽遭遇导演。</summary>
    public enum LevelMode
    {
        None = 0,
        Timeline = 1,
        Endless = 2,
    }

    /// <summary>遭遇模板的流程用途；休整模板不生成实体，Boss压力可由配置关闭。</summary>
    public enum EncounterTemplateType
    {
        None = 0,
        Combat = 1,
        Rest = 2,
        BossPressure = 3,
    }

    /// <summary>敌人池候选的玩法角色，用于危险数量、公平门和测试解释。</summary>
    public enum EncounterEnemyRole
    {
        None = 0,
        Fodder = 1,
        Armored = 2,
        Ranged = 3,
        Support = 4,
        Stealth = 5,
        Bomb = 6,
        Elite = 7,
        Boss = 8,
    }

    /// <summary>无尽难度的一个离散阶段；增长曲线完全来自配置。</summary>
    public sealed class EndlessStageDefinition
    {
        internal EndlessStageDefinition(EndlessStageConfig row)
        {
            StageId = row.StageId;
            Order = checked((int)row.Order);
            StartSeconds = row.StartSec;
            ThreatBudget = checked((int)row.ThreatBudget);
            MaxActive = checked((int)row.MaxActive);
            EncounterGapSeconds = row.EncounterGapSec;
            MinimumReactionSeconds = row.MinReactionSec;
            MaxDangerousActive = checked((int)row.MaxDangerousActive);
            MaxBombActive = checked((int)row.MaxBombActive);
            MaxEliteActive = checked((int)row.MaxEliteActive);
            MaxDangerousStreak = checked((int)row.MaxDangerousStreak);
            BombClearanceReferencePixels = row.BombClearanceRefPx;
            HpMultiplier = row.HpMultiplier;
            SpeedMultiplier = row.SpeedMultiplier;
        }

        public string StageId { get; }
        public int Order { get; }
        public double StartSeconds { get; }
        public int ThreatBudget { get; }
        public int MaxActive { get; }
        public double EncounterGapSeconds { get; }
        public double MinimumReactionSeconds { get; }
        public int MaxDangerousActive { get; }
        public int MaxBombActive { get; }
        public int MaxEliteActive { get; }
        public int MaxDangerousStreak { get; }
        public double BombClearanceReferencePixels { get; }
        public double HpMultiplier { get; }
        public double SpeedMultiplier { get; }
    }

    /// <summary>敌人池中的一个确定候选。</summary>
    public sealed class EnemyPoolEntryDefinition
    {
        internal EnemyPoolEntryDefinition(
            EnemyPoolConfig row,
            EnemyConfig enemy,
            EnemyModifierDefinition modifier,
            EncounterEnemyRole role)
        {
            EnemyId = row.EnemyId;
            Modifier = modifier;
            Weight = checked((int)row.Weight);
            ThreatCost = checked((int)row.ThreatCost);
            Role = role;
            MoveSpeedReferencePixelsPerSecond = enemy.MoveSpeedRefPxSec;
            IsBoss = string.Equals(enemy.Tier, "Boss", StringComparison.Ordinal);
        }

        public string EnemyId { get; }
        public EnemyModifierDefinition Modifier { get; }
        public int Weight { get; }
        public int ThreatCost { get; }
        public EncounterEnemyRole Role { get; }
        public double MoveSpeedReferencePixelsPerSecond { get; }
        public bool IsBoss { get; }
        public bool IsDangerous => Role == EncounterEnemyRole.Stealth || Role == EncounterEnemyRole.Bomb || Role == EncounterEnemyRole.Elite || Role == EncounterEnemyRole.Boss;
    }

    /// <summary>遭遇模板的单个有序空间槽位。</summary>
    public sealed class EncounterSlotDefinition
    {
        internal EncounterSlotDefinition(
            EncounterSlotConfig row,
            in SpawnPointDefinition spawnPoint,
            SpawnPattern pattern,
            IReadOnlyList<EnemyPoolEntryDefinition> pool)
        {
            Order = checked((int)row.Order);
            PoolId = row.PoolId;
            SpawnPoint = spawnPoint;
            OffsetXNormalized = row.OffsetXNormalized;
            OffsetYNormalized = row.OffsetYNormalized;
            DelaySeconds = row.DelaySec;
            Count = checked((int)row.Count);
            IntervalSeconds = row.IntervalSec;
            Pattern = pattern;
            Pool = pool;
        }

        public int Order { get; }
        public string PoolId { get; }
        public SpawnPointDefinition SpawnPoint { get; }
        public double OffsetXNormalized { get; }
        public double OffsetYNormalized { get; }
        public double DelaySeconds { get; }
        public int Count { get; }
        public double IntervalSeconds { get; }
        public SpawnPattern Pattern { get; }
        public IReadOnlyList<EnemyPoolEntryDefinition> Pool { get; }
    }

    /// <summary>无尽导演可选择的一组作者化阵型。</summary>
    public sealed class EncounterTemplateDefinition
    {
        internal EncounterTemplateDefinition(
            EncounterTemplateConfig row,
            EncounterTemplateType type,
            IReadOnlyList<EncounterSlotDefinition> slots,
            EncounterRouteDefinition route)
        {
            TemplateId = row.TemplateId;
            MinimumStageOrder = checked((int)row.MinStageOrder);
            Weight = checked((int)row.Weight);
            CooldownSeconds = row.CooldownSec;
            Type = type;
            IsDangerous = row.IsDangerous;
            IsHighPressure = row.IsHighPressure;
            RestAfterSeconds = row.RestAfterSec;
            Enabled = row.Enabled;
            Slots = slots;
            Route = route;
            OpeningAtSeconds = row.OpeningAtSec;
        }

        public string TemplateId { get; }
        public int MinimumStageOrder { get; }
        public int Weight { get; }
        public double CooldownSeconds { get; }
        public EncounterTemplateType Type { get; }
        public bool IsDangerous { get; }
        public bool IsHighPressure { get; }
        public double RestAfterSeconds { get; }
        public bool Enabled { get; }
        public IReadOnlyList<EncounterSlotDefinition> Slots { get; }
        public EncounterRouteDefinition Route { get; }
        /// <summary>非负时按玩法时钟排序，只在开局执行一次；-1留给原有随机阶段。</summary>
        public double OpeningAtSeconds { get; }
    }

    /// <summary>无尽关所有配置的不可变聚合。</summary>
    public sealed class EndlessDefinition
    {
        internal EndlessDefinition(
            string levelId,
            int seed,
            double referenceWidth,
            double referenceHeight,
            double playerAnchorXNormalized,
            IReadOnlyList<EndlessStageDefinition> stages,
            IReadOnlyList<EncounterTemplateDefinition> templates)
        {
            LevelId = levelId;
            Seed = seed;
            ReferenceWidth = referenceWidth;
            ReferenceHeight = referenceHeight;
            PlayerAnchorXNormalized = playerAnchorXNormalized;
            Stages = stages;
            Templates = templates;
        }

        public string LevelId { get; }
        public int Seed { get; }
        public double ReferenceWidth { get; }
        public double ReferenceHeight { get; }
        public double PlayerAnchorXNormalized { get; }
        public IReadOnlyList<EndlessStageDefinition> Stages { get; }
        public IReadOnlyList<EncounterTemplateDefinition> Templates { get; }
    }

    /// <summary>把强类型配置转换成导演器唯一消费的不可变领域定义。</summary>
    public static class EndlessCatalog
    {
        public static LevelMode ParseLevelMode(string value)
        {
            return Enum.TryParse(value, false, out LevelMode result) && result != LevelMode.None
                ? result
                : throw new InvalidOperationException($"Unsupported level mode '{value}'.");
        }

        public static EndlessDefinition Create(IConfigProvider config, string levelId)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            LevelConfig level = config.GetLevel(levelId);
            if (ParseLevelMode(level.Mode) != LevelMode.Endless)
                throw new InvalidOperationException($"Level '{levelId}' is not Endless.");
            if (level.DirectorSeed <= 0L || level.DirectorSeed > int.MaxValue)
                throw new InvalidOperationException($"Level '{levelId}' requires a positive Int32 directorSeed.");

            IReadOnlyList<EndlessStageConfig> stageRows = config.GetEndlessStages(levelId);
            var stages = new EndlessStageDefinition[stageRows.Count];
            for (int index = 0; index < stages.Length; index++)
            {
                if (stageRows[index].Order != index + 1)
                    throw new InvalidOperationException($"Endless stages for '{levelId}' must be contiguous from 1.");
                stages[index] = new EndlessStageDefinition(stageRows[index]);
            }

            IReadOnlyList<EncounterTemplateConfig> templateRows = config.GetEncounterTemplates(levelId);
            var templates = new EncounterTemplateDefinition[templateRows.Count];
            for (int templateIndex = 0; templateIndex < templates.Length; templateIndex++)
            {
                EncounterTemplateConfig template = templateRows[templateIndex];
                EncounterTemplateType type = ParseEnum<EncounterTemplateType>(template.TemplateType, template.TemplateId);
                IReadOnlyList<EncounterSlotConfig> slotRows = config.GetEncounterSlots(template.TemplateId);
                var slots = new EncounterSlotDefinition[slotRows.Count];
                for (int slotIndex = 0; slotIndex < slots.Length; slotIndex++)
                {
                    EncounterSlotConfig slot = slotRows[slotIndex];
                    SpawnPointConfig point = config.GetSpawnPoint(slot.SpawnPointId);
                    var pointDefinition = new SpawnPointDefinition(
                        point.SpawnPointId,
                        point.LevelId,
                        point.NormalizedX,
                        point.NormalizedY,
                        ParseEnum<SpawnLane>(point.Lane, point.SpawnPointId),
                        point.JitterX,
                        point.JitterY,
                        ParseEnum<SpawnFacing>(point.Facing, point.SpawnPointId));
                    IReadOnlyList<EnemyPoolConfig> poolRows = config.GetEnemyPool(slot.PoolId);
                    var pool = new EnemyPoolEntryDefinition[poolRows.Count];
                    for (int poolIndex = 0; poolIndex < pool.Length; poolIndex++)
                    {
                        EnemyPoolConfig candidate = poolRows[poolIndex];
                        EnemyModifierConfig modifier = config.GetEnemyModifier(candidate.ModifierId);
                        pool[poolIndex] = new EnemyPoolEntryDefinition(
                            candidate,
                            config.GetEnemy(candidate.EnemyId),
                            new EnemyModifierDefinition(
                                modifier.ModifierId,
                                modifier.DisplayNameKey,
                                modifier.HpMultiplier,
                                modifier.DamageMultiplier,
                                modifier.SpeedMultiplier,
                                modifier.ScoreMultiplier,
                                modifier.TintHex,
                                modifier.ExtraBuffId),
                            ParseEnum<EncounterEnemyRole>(candidate.Role, candidate.EnemyId));
                    }

                    slots[slotIndex] = new EncounterSlotDefinition(
                        slot,
                        pointDefinition,
                        ParseEnum<SpawnPattern>(slot.SpawnPattern, template.TemplateId),
                        Array.AsReadOnly(pool));
                }

                templates[templateIndex] = new EncounterTemplateDefinition(
                    template,
                    type,
                    Array.AsReadOnly(slots),
                    new EncounterRouteDefinition(template, config));
            }

            return new EndlessDefinition(
                levelId,
                checked((int)level.DirectorSeed),
                ReadPositiveGlobal(config, "reference_width"),
                ReadPositiveGlobal(config, "reference_height"),
                ReadUnitGlobal(config, "player_anchor_x_normalized"),
                Array.AsReadOnly(stages),
                Array.AsReadOnly(templates));
        }

        private static T ParseEnum<T>(string value, string owner) where T : struct
        {
            if (!Enum.TryParse(value, false, out T parsed) || EqualityComparer<T>.Default.Equals(parsed, default))
                throw new InvalidOperationException($"'{owner}' contains unsupported {typeof(T).Name} '{value}'.");
            return parsed;
        }

        private static double ReadPositiveGlobal(IConfigProvider config, string key)
        {
            GlobalConfig row = config.GetGlobal(key);
            if (!row.IntValue.HasValue || row.IntValue.Value <= 0L)
                throw new InvalidOperationException($"Global '{key}' must be a positive integer.");
            return row.IntValue.Value;
        }

        private static double ReadUnitGlobal(IConfigProvider config, string key)
        {
            GlobalConfig row = config.GetGlobal(key);
            if (!row.FloatValue.HasValue || row.FloatValue.Value < 0f || row.FloatValue.Value > 1f)
                throw new InvalidOperationException($"Global '{key}' must be inside [0,1].");
            return row.FloatValue.Value;
        }
    }
}

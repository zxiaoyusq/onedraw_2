using System;
using System.Collections.Generic;

namespace OneStrokeDemon.Levels
{
    /// <summary>描述一个已活动目标的参考空间占位，用于炸弹生成公平门。</summary>
    public readonly struct EndlessOccupiedTarget
    {
        public EndlessOccupiedTarget(double xReferencePixels, double yReferencePixels, bool isBomb)
        {
            XReferencePixels = xReferencePixels;
            YReferencePixels = yReferencePixels;
            IsBomb = isBomb;
        }

        public double XReferencePixels { get; }
        public double YReferencePixels { get; }
        public bool IsBomb { get; }
    }

    /// <summary>由场景在一次遭遇决策边界提供的只读外部事实。</summary>
    public readonly struct EndlessDirectorFacts
    {
        public EndlessDirectorFacts(
            int activeCount,
            int dangerousActiveCount,
            int bombActiveCount,
            int eliteActiveCount,
            IReadOnlyList<EndlessOccupiedTarget> occupiedTargets,
            bool hasActiveCircle,
            double circleCenterXReferencePixels,
            double circleCenterYReferencePixels,
            double circleRadiusReferencePixels)
        {
            ActiveCount = activeCount;
            DangerousActiveCount = dangerousActiveCount;
            BombActiveCount = bombActiveCount;
            EliteActiveCount = eliteActiveCount;
            OccupiedTargets = occupiedTargets ?? Array.AsReadOnly(Array.Empty<EndlessOccupiedTarget>());
            HasActiveCircle = hasActiveCircle;
            CircleCenterXReferencePixels = circleCenterXReferencePixels;
            CircleCenterYReferencePixels = circleCenterYReferencePixels;
            CircleRadiusReferencePixels = circleRadiusReferencePixels;
        }

        public int ActiveCount { get; }
        public int DangerousActiveCount { get; }
        public int BombActiveCount { get; }
        public int EliteActiveCount { get; }
        public IReadOnlyList<EndlessOccupiedTarget> OccupiedTargets { get; }
        public bool HasActiveCircle { get; }
        public double CircleCenterXReferencePixels { get; }
        public double CircleCenterYReferencePixels { get; }
        public double CircleRadiusReferencePixels { get; }
    }

    /// <summary>在遭遇边界向无尽导演提供活动摘要；逐帧移动仍由既有世界负责。</summary>
    public interface IEndlessDirectorWorld : ILevelSpawnWorld
    {
        EndlessDirectorFacts CaptureEndlessFacts();
    }

    /// <summary>为无尽遭遇选择提供可替换随机源，便于固定种子回放与纯规则测试。</summary>
    public interface IEndlessRandomSource
    {
        /// <summary>返回有限且位于半开区间 [0,1) 的随机值。</summary>
        double NextUnitInterval();
    }

    /// <summary>用于回放、HUD和测试的无尽导演只读快照。</summary>
    public readonly struct EndlessDirectorSnapshot
    {
        internal EndlessDirectorSnapshot(
            double elapsedSeconds,
            string stageId,
            int stageOrder,
            string lastTemplateId,
            int encounterCount,
            int activeTrackedCount,
            int dangerousStreak,
            int pendingSpawnCount)
        {
            ElapsedSeconds = elapsedSeconds;
            StageId = stageId;
            StageOrder = stageOrder;
            LastTemplateId = lastTemplateId;
            EncounterCount = encounterCount;
            ActiveTrackedCount = activeTrackedCount;
            DangerousStreak = dangerousStreak;
            PendingSpawnCount = pendingSpawnCount;
        }

        public double ElapsedSeconds { get; }
        public string StageId { get; }
        public int StageOrder { get; }
        public string LastTemplateId { get; }
        public int EncounterCount { get; }
        public int ActiveTrackedCount { get; }
        public int DangerousStreak { get; }
        public int PendingSpawnCount { get; }
    }

    /// <summary>
    /// 以作者化模板为随机单位的纯C#无尽导演；相同配置、种子和外部事实产生相同序列。
    /// </summary>
    public sealed class EndlessDirector
    {
        private const double Epsilon = 0.000001d;
        private static readonly IReadOnlyList<LevelRuntimeEvent> NoEvents =
            Array.AsReadOnly(Array.Empty<LevelRuntimeEvent>());

        private readonly EndlessDefinition definition;
        private readonly IEndlessDirectorWorld world;
        private readonly IEndlessRandomSource random;
        private readonly Dictionary<string, double> cooldownUntil = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly Dictionary<long, EncounterEnemyRole> activeRoles = new Dictionary<long, EncounterEnemyRole>();
        private readonly List<PlannedSpawn> pending = new List<PlannedSpawn>();
        private readonly List<EncounterTemplateDefinition> opening = new List<EncounterTemplateDefinition>();
        private int openingIndex;
        private long nextScheduleSequence = 1L;
        private int pendingIndex;
        private int encounterCount;
        private int dangerousStreak;
        private double nextEncounterAt;
        private string lastTemplateId = string.Empty;
        private bool forceRest;

        public EndlessDirector(EndlessDefinition configuredDefinition, IEndlessDirectorWorld configuredWorld)
            : this(configuredDefinition, configuredWorld, new SeededDirectorRandom(configuredDefinition?.Seed ?? 0))
        {
        }

        public EndlessDirector(
            EndlessDefinition configuredDefinition,
            IEndlessDirectorWorld configuredWorld,
            IEndlessRandomSource randomSource)
        {
            definition = configuredDefinition ?? throw new ArgumentNullException(nameof(configuredDefinition));
            world = configuredWorld ?? throw new ArgumentNullException(nameof(configuredWorld));
            random = randomSource ?? throw new ArgumentNullException(nameof(randomSource));
            if (definition.Stages.Count == 0 || definition.Templates.Count == 0)
                throw new ArgumentException("Endless definition requires stages and templates.", nameof(configuredDefinition));
            foreach (EncounterTemplateDefinition template in definition.Templates)
                if (template.Enabled && template.OpeningAtSeconds >= 0d) opening.Add(template);
            opening.Sort((a, b) => a.OpeningAtSeconds.CompareTo(b.OpeningAtSeconds));
        }

        public double ElapsedSeconds { get; private set; }
        public bool IsPaused { get; private set; }

        public EndlessDirectorSnapshot Snapshot
        {
            get
            {
                EndlessStageDefinition stage = CurrentStage();
                return new EndlessDirectorSnapshot(
                    ElapsedSeconds,
                    stage.StageId,
                    stage.Order,
                    lastTemplateId,
                    encounterCount,
                    activeRoles.Count,
                    dangerousStreak,
                    pending.Count - pendingIndex);
            }
        }

        public void SetPaused(bool paused) => IsPaused = paused;

        public bool NotifyEnemyDefeated(long entityId) => activeRoles.Remove(entityId);

        public bool NotifyEnemyRemoved(long entityId) => activeRoles.Remove(entityId);

        public LevelAdvanceReport Advance(double deltaSeconds)
        {
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds < 0d)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (IsPaused)
                return new LevelAdvanceReport(NoEvents);

            ElapsedSeconds += deltaSeconds;
            List<LevelRuntimeEvent> events = null;
            EndlessStageDefinition stage = CurrentStage();
            EmitPending(stage, ref events);
            if (pendingIndex >= pending.Count && ElapsedSeconds + Epsilon >= nextEncounterAt)
            {
                pending.Clear();
                pendingIndex = 0;
                EndlessDirectorFacts facts = world.CaptureEndlessFacts();
                if (TryPlanEncounter(stage, facts, out EncounterTemplateDefinition template))
                {
                    CommitTemplate(template, stage);
                    EmitPending(stage, ref events);
                }
                else
                {
                    // 使用本阶段已配置的间隔退避，活动上限解除前不在逐帧热路径重复分配候选集合。
                    nextEncounterAt = openingIndex < opening.Count && opening[openingIndex].OpeningAtSeconds > ElapsedSeconds
                        ? opening[openingIndex].OpeningAtSeconds
                        : ElapsedSeconds + stage.EncounterGapSeconds;
                }
            }

            return new LevelAdvanceReport(
                events == null
                    ? NoEvents
                    : Array.AsReadOnly(events.ToArray()));
        }

        private void EmitPending(
            EndlessStageDefinition stage,
            ref List<LevelRuntimeEvent> events)
        {
            while (pendingIndex < pending.Count && pending[pendingIndex].DueSeconds <= ElapsedSeconds + Epsilon)
            {
                EndlessDirectorFacts facts = world.CaptureEndlessFacts();
                if (facts.ActiveCount >= stage.MaxActive)
                    return;
                PlannedSpawn item = pending[pendingIndex];
                LevelSpawnRequest request = item.Request;
                if (!world.TrySpawn(request, out long entityId))
                    return;
                activeRoles[entityId] = item.Role;
                if (events == null)
                    events = new List<LevelRuntimeEvent>();
                events.Add(LevelRuntimeEvent.EnemySpawned(request, entityId, ElapsedSeconds));
                pendingIndex++;
            }
        }

        private bool TryPlanEncounter(
            EndlessStageDefinition stage,
            in EndlessDirectorFacts facts,
            out EncounterTemplateDefinition selected)
        {
            selected = null;
            // 开局样板优先于随机池；仍经过相同预算、容量、危险角色和炸弹空间公平门。
            // 只在成功提交后前进一次，暂停/压力顺延不会跳段或在一帧追赶历史遭遇。
            if (openingIndex < opening.Count)
            {
                EncounterTemplateDefinition next = opening[openingIndex];
                if (ElapsedSeconds + Epsilon < next.OpeningAtSeconds || next.MinimumStageOrder > stage.Order ||
                    !CanPlan(next, stage, facts)) return false;
                selected = next;
                BuildPlan(selected, stage, facts);
                return true;
            }
            int totalWeight = 0;
            var candidates = new List<EncounterTemplateDefinition>();
            for (int index = 0; index < definition.Templates.Count; index++)
            {
                EncounterTemplateDefinition template = definition.Templates[index];
                if (!IsTemplateEligible(template, stage, facts) || !CanPlan(template, stage, facts))
                    continue;
                candidates.Add(template);
                totalWeight = checked(totalWeight + template.Weight);
            }

            if (candidates.Count == 0)
                return false;
            int roll = WeightedRoll(totalWeight);
            for (int index = 0; index < candidates.Count; index++)
            {
                roll -= candidates[index].Weight;
                if (roll < 0)
                {
                    selected = candidates[index];
                    BuildPlan(selected, stage, facts);
                    return true;
                }
            }

            throw new InvalidOperationException("Weighted encounter selection failed.");
        }

        private bool IsTemplateEligible(
            EncounterTemplateDefinition template,
            EndlessStageDefinition stage,
            in EndlessDirectorFacts facts)
        {
            if (!template.Enabled || template.OpeningAtSeconds >= 0d || template.MinimumStageOrder > stage.Order || template.Weight <= 0)
                return false;
            if (forceRest && template.Type != EncounterTemplateType.Rest)
                return false;
            if (!forceRest && template.Type == EncounterTemplateType.Rest && facts.ActiveCount == 0)
                return false;
            if (cooldownUntil.TryGetValue(template.TemplateId, out double cooldown) && cooldown > ElapsedSeconds + Epsilon)
                return false;
            if (template.IsDangerous &&
                (dangerousStreak >= stage.MaxDangerousStreak || string.Equals(lastTemplateId, template.TemplateId, StringComparison.Ordinal)))
                return false;
            return true;
        }

        private bool CanPlan(
            EncounterTemplateDefinition template,
            EndlessStageDefinition stage,
            in EndlessDirectorFacts facts)
        {
            if (template.Type == EncounterTemplateType.Rest)
                return template.Slots.Count == 0;
            int capacity = stage.MaxActive - facts.ActiveCount;
            int count = 0;
            int budget = stage.ThreatBudget;
            int dangerous = facts.DangerousActiveCount;
            int bombs = facts.BombActiveCount;
            int elites = facts.EliteActiveCount;
            var plannedPositions = new List<NormalizedSpawnPosition>();
            for (int slotIndex = 0; slotIndex < template.Slots.Count; slotIndex++)
            {
                EncounterSlotDefinition slot = template.Slots[slotIndex];
                for (int occurrence = 0; occurrence < slot.Count; occurrence++)
                {
                    NormalizedSpawnPosition position = ResolvePosition(slot, template.TemplateId, occurrence);
                    EnemyPoolEntryDefinition candidate = FirstEligiblePoolEntry(
                        slot.Pool,
                        stage,
                        facts,
                        plannedPositions,
                        position,
                        budget,
                        dangerous,
                        bombs,
                        elites);
                    if (candidate == null)
                        return false;
                    count++;
                    budget -= candidate.ThreatCost;
                    if (candidate.IsDangerous) dangerous++;
                    if (candidate.Role == EncounterEnemyRole.Bomb) bombs++;
                    if (candidate.Role == EncounterEnemyRole.Elite) elites++;
                    plannedPositions.Add(position);
                }
            }

            return count > 0 && count <= capacity;
        }

        private void BuildPlan(
            EncounterTemplateDefinition template,
            EndlessStageDefinition stage,
            in EndlessDirectorFacts facts)
        {
            int budget = stage.ThreatBudget;
            int dangerous = facts.DangerousActiveCount;
            int bombs = facts.BombActiveCount;
            int elites = facts.EliteActiveCount;
            var positions = new List<NormalizedSpawnPosition>();
            double minimumX = 1d;
            for (int s = 0; s < template.Slots.Count; s++)
                for (int n = 0; n < template.Slots[s].Count; n++)
                    minimumX = Math.Min(minimumX, ResolvePosition(template.Slots[s], template.TemplateId, n).X);
            for (int slotIndex = 0; slotIndex < template.Slots.Count; slotIndex++)
            {
                EncounterSlotDefinition slot = template.Slots[slotIndex];
                for (int occurrence = 0; occurrence < slot.Count; occurrence++)
                {
                    NormalizedSpawnPosition position = ResolvePosition(slot, template.TemplateId, occurrence);
                    EnemyPoolEntryDefinition entry = ChoosePoolEntry(
                        slot.Pool,
                        stage,
                        facts,
                        positions,
                        position,
                        budget,
                        dangerous,
                        bombs,
                        elites);
                    budget -= entry.ThreatCost;
                    if (entry.IsDangerous) dangerous++;
                    if (entry.Role == EncounterEnemyRole.Bomb) bombs++;
                    if (entry.Role == EncounterEnemyRole.Elite) elites++;
                    positions.Add(position);
                    EnemyModifierDefinition modifier = ComposeModifier(entry.Modifier, stage);
                    double delay = slot.DelaySeconds + (occurrence * slot.IntervalSeconds);
                    // 浮点累计可能比整秒小一个ulp；计划时间不能早于作者声明的开场下界。
                    double due = Math.Max(ElapsedSeconds, template.OpeningAtSeconds) + delay;
                    // 同队只采用模板速度与阶段倍率。延迟出生补入共享相位，成员保留由槽位/时间形成的相对偏移。
                    var route = entry.Role == EncounterEnemyRole.Bomb || entry.IsBoss ? null :
                        new EncounterRouteSpawn(template.Route, delay, minimumX, stage.SpeedMultiplier,
                            stage.MinimumReactionSeconds, entry.Role == EncounterEnemyRole.Ranged || entry.Role == EncounterEnemyRole.Support);
                    string spawnId = $"{template.TemplateId}_{encounterCount + 1}_{slot.Order}_{occurrence + 1}";
                    var request = new LevelSpawnRequest(
                        nextScheduleSequence++,
                        definition.LevelId,
                        template.TemplateId,
                        spawnId,
                        occurrence,
                        due,
                        entry.EnemyId,
                        entry.IsBoss,
                        position,
                        slot.SpawnPoint.Lane,
                        slot.SpawnPoint.Facing,
                        slot.Pattern,
                        modifier,
                        route);
                    pending.Add(new PlannedSpawn(request, entry.Role, due));
                }
            }
            pending.Sort(PlannedSpawnComparer.Instance);
        }

        private void CommitTemplate(EncounterTemplateDefinition template, EndlessStageDefinition stage)
        {
            if (template.OpeningAtSeconds >= 0d) openingIndex++;
            encounterCount++;
            lastTemplateId = template.TemplateId;
            cooldownUntil[template.TemplateId] = ElapsedSeconds + template.CooldownSeconds;
            if (template.Type == EncounterTemplateType.Rest)
            {
                forceRest = false;
                dangerousStreak = 0;
            }
            else
            {
                dangerousStreak = template.IsDangerous ? dangerousStreak + 1 : 0;
                forceRest = template.IsHighPressure;
            }

            double lastDue = ElapsedSeconds;
            if (pending.Count > 0)
                lastDue = pending[pending.Count - 1].DueSeconds;
            nextEncounterAt = lastDue + stage.EncounterGapSeconds + template.RestAfterSeconds;
        }

        private EnemyPoolEntryDefinition ChoosePoolEntry(
            IReadOnlyList<EnemyPoolEntryDefinition> pool,
            EndlessStageDefinition stage,
            in EndlessDirectorFacts facts,
            IReadOnlyList<NormalizedSpawnPosition> planned,
            in NormalizedSpawnPosition position,
            int budget,
            int dangerous,
            int bombs,
            int elites)
        {
            int totalWeight = 0;
            for (int index = 0; index < pool.Count; index++)
                if (IsPoolEntryEligible(pool[index], stage, facts, planned, position, budget, dangerous, bombs, elites))
                    totalWeight = checked(totalWeight + pool[index].Weight);
            int roll = WeightedRoll(totalWeight);
            for (int index = 0; index < pool.Count; index++)
            {
                EnemyPoolEntryDefinition entry = pool[index];
                if (!IsPoolEntryEligible(entry, stage, facts, planned, position, budget, dangerous, bombs, elites))
                    continue;
                roll -= entry.Weight;
                if (roll < 0) return entry;
            }
            throw new InvalidOperationException("Eligible pool entry disappeared during planning.");
        }

        private EnemyPoolEntryDefinition FirstEligiblePoolEntry(
            IReadOnlyList<EnemyPoolEntryDefinition> pool,
            EndlessStageDefinition stage,
            in EndlessDirectorFacts facts,
            IReadOnlyList<NormalizedSpawnPosition> planned,
            in NormalizedSpawnPosition position,
            int budget,
            int dangerous,
            int bombs,
            int elites)
        {
            for (int index = 0; index < pool.Count; index++)
                if (IsPoolEntryEligible(pool[index], stage, facts, planned, position, budget, dangerous, bombs, elites))
                    return pool[index];
            return null;
        }

        private bool IsPoolEntryEligible(
            EnemyPoolEntryDefinition entry,
            EndlessStageDefinition stage,
            in EndlessDirectorFacts facts,
            IReadOnlyList<NormalizedSpawnPosition> planned,
            in NormalizedSpawnPosition position,
            int budget,
            int dangerous,
            int bombs,
            int elites)
        {
            if (entry.Weight <= 0 || entry.ThreatCost > budget)
                return false;
            if (entry.IsDangerous && dangerous >= stage.MaxDangerousActive)
                return false;
            if (entry.Role == EncounterEnemyRole.Bomb && bombs >= stage.MaxBombActive)
                return false;
            if (entry.Role == EncounterEnemyRole.Elite && elites >= stage.MaxEliteActive)
                return false;
            // 实际可见窗口由生产路线按主体/玩家几何求解并兜底限制攻击，不再用槽位横距÷原型速度冒充公平性。
            return entry.Role != EncounterEnemyRole.Bomb || IsBombPlacementSafe(stage, facts, planned, position);
        }

        private bool IsBombPlacementSafe(
            EndlessStageDefinition stage,
            in EndlessDirectorFacts facts,
            IReadOnlyList<NormalizedSpawnPosition> planned,
            in NormalizedSpawnPosition position)
        {
            double x = position.X * definition.ReferenceWidth;
            double clearanceSquared = stage.BombClearanceReferencePixels * stage.BombClearanceReferencePixels;
            if (facts.HasActiveCircle)
            {
                double dx = x - facts.CircleCenterXReferencePixels;
                double y = position.Y * definition.ReferenceHeight;
                double dy = y - facts.CircleCenterYReferencePixels;
                double radius = facts.CircleRadiusReferencePixels + stage.BombClearanceReferencePixels;
                if ((dx * dx) + (dy * dy) < radius * radius) return false;
            }
            double py = position.Y * definition.ReferenceHeight;
            for (int index = 0; index < facts.OccupiedTargets.Count; index++)
            {
                EndlessOccupiedTarget target = facts.OccupiedTargets[index];
                double dx = x - target.XReferencePixels;
                double dy = py - target.YReferencePixels;
                if ((dx * dx) + (dy * dy) < clearanceSquared) return false;
            }
            for (int index = 0; index < planned.Count; index++)
            {
                double dx = (position.X - planned[index].X) * definition.ReferenceWidth;
                double dy = (position.Y - planned[index].Y) * definition.ReferenceHeight;
                if ((dx * dx) + (dy * dy) < clearanceSquared) return false;
            }
            return true;
        }

        private static NormalizedSpawnPosition ResolvePosition(
            EncounterSlotDefinition slot,
            string templateId,
            int occurrence)
        {
            NormalizedSpawnPosition sampled = SpawnRegionSampler.Sample(
                slot.SpawnPoint,
                slot.Pattern,
                templateId + "_" + slot.Order,
                occurrence,
                slot.Count);
            return new NormalizedSpawnPosition(
                sampled.X + slot.OffsetXNormalized,
                sampled.Y + slot.OffsetYNormalized);
        }

        private static EnemyModifierDefinition ComposeModifier(
            in EnemyModifierDefinition modifier,
            EndlessStageDefinition stage)
        {
            return new EnemyModifierDefinition(
                modifier.ModifierId,
                modifier.DisplayNameKey,
                modifier.HpMultiplier * stage.HpMultiplier,
                modifier.DamageMultiplier,
                modifier.SpeedMultiplier * stage.SpeedMultiplier,
                modifier.ScoreMultiplier,
                modifier.TintHex,
                modifier.ExtraBuffId);
        }

        private EndlessStageDefinition CurrentStage()
        {
            EndlessStageDefinition current = definition.Stages[0];
            for (int index = 1; index < definition.Stages.Count; index++)
            {
                if (definition.Stages[index].StartSeconds > ElapsedSeconds + Epsilon) break;
                current = definition.Stages[index];
            }
            return current;
        }

        private int WeightedRoll(int totalWeight)
        {
            if (totalWeight <= 0) throw new InvalidOperationException("Weighted selection requires positive total weight.");
            double unit = random.NextUnitInterval();
            if (double.IsNaN(unit) || double.IsInfinity(unit) || unit < 0d || unit >= 1d)
                throw new InvalidOperationException("Random source must return a finite value in [0,1).");
            return Math.Min(totalWeight - 1, (int)(unit * totalWeight));
        }

        private readonly struct PlannedSpawn
        {
            public PlannedSpawn(in LevelSpawnRequest request, EncounterEnemyRole role, double dueSeconds)
            {
                Request = request;
                Role = role;
                DueSeconds = dueSeconds;
            }
            public LevelSpawnRequest Request { get; }
            public EncounterEnemyRole Role { get; }
            public double DueSeconds { get; }
        }

        private sealed class PlannedSpawnComparer : IComparer<PlannedSpawn>
        {
            public static readonly PlannedSpawnComparer Instance = new PlannedSpawnComparer();
            public int Compare(PlannedSpawn left, PlannedSpawn right)
            {
                int time = left.DueSeconds.CompareTo(right.DueSeconds);
                return time != 0 ? time : left.Request.ScheduleSequence.CompareTo(right.Request.ScheduleSequence);
            }
        }

        private sealed class SeededDirectorRandom : IEndlessRandomSource
        {
            private uint state;
            public SeededDirectorRandom(int seed)
            {
                if (seed <= 0) throw new ArgumentOutOfRangeException(nameof(seed));
                state = (uint)seed;
            }
            public double NextUnitInterval()
            {
                uint value = state;
                value ^= value << 13;
                value ^= value >> 17;
                value ^= value << 5;
                state = value;
                return (value & 0x00FFFFFFu) / 16777216d;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode.T699S
{
    [Category("T699S")]
    public sealed class EndlessDirectorTests
    {
        private GameplayConfigService config;
        private EndlessDefinition definition;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T699S");
            definition = EndlessCatalog.Create(config, ConfigIds.Levels.Lv002Endless);
        }

        [Test]
        public void SameConfigurationSeedAndFactsProduceIdenticalSequence()
        {
            SimulationResult first = Simulate(180d, 0.1d);
            SimulationResult second = Simulate(180d, 0.1d);

            Assert.That(second.SpawnSequence, Is.EqualTo(first.SpawnSequence));
            Assert.That(second.TemplateSequence, Is.EqualTo(first.TemplateSequence));
            Assert.That(first.SpawnSequence.Count, Is.GreaterThan(20));
            Assert.That(first.TemplateSequence.Count, Is.GreaterThan(8));
        }

        [Test]
        public void TenMinuteSimulationRespectsCapsSafetyAndKeepsProgressing()
        {
            SimulationResult result = Simulate(600d, 0.1d);

            Assert.That(result.FinalSnapshot.ElapsedSeconds, Is.EqualTo(600d).Within(0.001d));
            Assert.That(result.FinalSnapshot.StageId, Is.EqualTo(ConfigIds.EndlessStages.EndlessStage04));
            Assert.That(result.FinalSnapshot.EncounterCount, Is.GreaterThan(40));
            Assert.That(result.MaximumActive, Is.LessThanOrEqualTo(18));
            Assert.That(result.MaximumBombs, Is.LessThanOrEqualTo(1));
            Assert.That(result.BombOverlapViolationCount, Is.Zero);
            Assert.That(result.CircleOverlapViolationCount, Is.Zero);
            Assert.That(result.ReactionViolationCount, Is.Zero);
            Assert.That(result.DangerousRepeatViolationCount, Is.Zero);
            Assert.That(result.SpawnsByStage[3], Is.GreaterThan(result.SpawnsByStage[0]),
                "后期阶段应通过预算、组合和更短间隔产生更多出生。 ");
        }

        [Test]
        public void ActiveCapAndCircleFactsDelayUnsafeBombWithoutDeadlock()
        {
            var world = new SimulatedWorld(config, definition.ReferenceWidth, definition.ReferenceHeight, definition.PlayerAnchorXNormalized)
            {
                HoldAllEntities = true,
                ForceCircleOverEverySpawn = true,
            };
            var director = new EndlessDirector(definition, world);

            for (int index = 0; index < 1200; index++)
            {
                director.Advance(0.1d);
            }

            Assert.That(world.MaximumActive, Is.LessThanOrEqualTo(definition.Stages[1].MaxActive));
            Assert.That(world.SpawnedBombCount, Is.Zero);
            Assert.That(director.Snapshot.EncounterCount, Is.GreaterThan(0));
            Assert.That(director.Snapshot.ElapsedSeconds, Is.EqualTo(120d).Within(0.001d));
        }

        private SimulationResult Simulate(double duration, double step)
        {
            var world = new SimulatedWorld(config, definition.ReferenceWidth, definition.ReferenceHeight, definition.PlayerAnchorXNormalized);
            var director = new EndlessDirector(definition, world);
            var templates = new List<string>();
            int previousEncounterCount = 0;
            int steps = (int)Math.Round(duration / step, MidpointRounding.AwayFromZero);
            for (int index = 0; index < steps; index++)
            {
                world.Advance(step, director);
                director.Advance(step);
                EndlessDirectorSnapshot snapshot = director.Snapshot;
                if (snapshot.EncounterCount != previousEncounterCount)
                {
                    templates.Add(snapshot.LastTemplateId);
                    previousEncounterCount = snapshot.EncounterCount;
                }
                world.CommitStepCount(StageIndex(snapshot.StageId));
            }

            return new SimulationResult(
                world.SpawnSequence,
                templates,
                director.Snapshot,
                world.MaximumActive,
                world.MaximumBombs,
                world.BombOverlapViolationCount,
                world.CircleOverlapViolationCount,
                world.ReactionViolationCount,
                CountDangerousRepeats(templates),
                world.SpawnTotalsByStage);
        }

        private static int StageIndex(string stageId)
        {
            if (stageId == ConfigIds.EndlessStages.EndlessStage01) return 0;
            if (stageId == ConfigIds.EndlessStages.EndlessStage02) return 1;
            if (stageId == ConfigIds.EndlessStages.EndlessStage03) return 2;
            return 3;
        }

        private static int CountDangerousRepeats(IReadOnlyList<string> templates)
        {
            int violations = 0;
            for (int index = 1; index < templates.Count; index++)
            {
                if (templates[index] == templates[index - 1] &&
                    (templates[index] == ConfigIds.EncounterTemplates.EncGhostMix ||
                     templates[index] == ConfigIds.EncounterTemplates.EncBombBreak ||
                     templates[index] == ConfigIds.EncounterTemplates.EncEliteSupport ||
                     templates[index] == ConfigIds.EncounterTemplates.EncBossPressure))
                    violations++;
            }
            return violations;
        }

        private sealed class SimulatedWorld : IEndlessDirectorWorld
        {
            private readonly IConfigProvider config;
            private readonly double width;
            private readonly double height;
            private readonly double playerAnchorX;
            private readonly Dictionary<long, Entity> active = new Dictionary<long, Entity>();
            private readonly List<long> expired = new List<long>();
            private long nextId = 1L;

            public SimulatedWorld(
                IConfigProvider configuredConfig,
                double referenceWidth,
                double referenceHeight,
                double configuredPlayerAnchorX)
            {
                config = configuredConfig;
                width = referenceWidth;
                height = referenceHeight;
                playerAnchorX = configuredPlayerAnchorX;
            }

            public bool HoldAllEntities { get; set; }
            public bool ForceCircleOverEverySpawn { get; set; }
            public int MaximumActive { get; private set; }
            public int MaximumBombs { get; private set; }
            public int SpawnedBombCount { get; private set; }
            public int BombOverlapViolationCount { get; private set; }
            public int CircleOverlapViolationCount { get; private set; }
            public int ReactionViolationCount { get; private set; }
            public int SpawnCountInCurrentStep { get; private set; }
            public int[] SpawnTotalsByStage { get; } = new int[4];
            public List<string> SpawnSequence { get; } = new List<string>();

            public void Advance(double delta, EndlessDirector director)
            {
                SpawnCountInCurrentStep = 0;
                if (HoldAllEntities) return;
                expired.Clear();
                long[] entityIds = new long[active.Count];
                active.Keys.CopyTo(entityIds, 0);
                for (int index = 0; index < entityIds.Length; index++)
                {
                    long entityId = entityIds[index];
                    Entity value = active[entityId];
                    value.RemainingSeconds -= delta;
                    active[entityId] = value;
                    if (value.RemainingSeconds <= 0d) expired.Add(entityId);
                }
                for (int index = 0; index < expired.Count; index++)
                {
                    active.Remove(expired[index]);
                    director.NotifyEnemyRemoved(expired[index]);
                }
            }

            public void CommitStepCount(int stageIndex)
            {
                SpawnTotalsByStage[stageIndex] += SpawnCountInCurrentStep;
            }

            public bool TrySpawn(in LevelSpawnRequest request, out long entityId)
            {
                entityId = nextId++;
                bool bomb = request.EnemyId == ConfigIds.Enemies.EnemyBombHazard;
                bool elite = request.Modifier.ModifierId == ConfigIds.EnemyModifiers.ModifierElite;
                bool stealth = request.EnemyId == ConfigIds.Enemies.EnemySkeletonGhost;
                double x = request.Position.X * width;
                double y = request.Position.Y * height;
                if (bomb)
                {
                    SpawnedBombCount++;
                    foreach (Entity other in active.Values)
                    {
                        double dx = x - other.X;
                        double dy = y - other.Y;
                        if ((dx * dx) + (dy * dy) < 180d * 180d) BombOverlapViolationCount++;
                    }
                    if (ForceCircleOverEverySpawn) CircleOverlapViolationCount++;
                }
                EnemyConfig enemy = config.GetEnemy(request.EnemyId);
                if (request.Route != null)
                {
                    // 无尽改用实例路线的几何预测，不能再用已不参与生产移动的原型速度估算。
                    var r = request.Route.Route;
                    var route = new EncounterRouteRuntime(request.Route, request.Position.X, request.Position.Y,
                        width, 0, width, r.BottomNormalized * height, r.TopNormalized * height,
                        60, 60, 45, 45, playerAnchorX * width, .34 * height, 120, 120);
                    if (route.EarliestContactAge - route.FirstVisibleAge < request.Route.MinimumReactionSeconds - .0001)
                        ReactionViolationCount++;
                }
                active.Add(entityId, new Entity(x, y, bomb, elite, stealth, 7d));
                SpawnSequence.Add($"{request.WaveId}|{request.EnemyId}|{request.Modifier.ModifierId}|{request.Position.X:F3}|{request.Position.Y:F3}");
                SpawnCountInCurrentStep++;
                MaximumActive = Math.Max(MaximumActive, active.Count);
                int bombs = 0;
                foreach (Entity item in active.Values) if (item.IsBomb) bombs++;
                MaximumBombs = Math.Max(MaximumBombs, bombs);
                return true;
            }

            public EndlessDirectorFacts CaptureEndlessFacts()
            {
                var positions = new EndlessOccupiedTarget[active.Count];
                int index = 0;
                int dangerous = 0;
                int bombs = 0;
                int elites = 0;
                foreach (Entity item in active.Values)
                {
                    positions[index++] = new EndlessOccupiedTarget(item.X, item.Y, item.IsBomb);
                    if (item.IsBomb) bombs++;
                    if (item.IsElite) elites++;
                    if (item.IsBomb || item.IsElite || item.IsStealth) dangerous++;
                }
                return new EndlessDirectorFacts(
                    active.Count,
                    dangerous,
                    bombs,
                    elites,
                    Array.AsReadOnly(positions),
                    ForceCircleOverEverySpawn,
                    width * 0.92d,
                    height * 0.58d,
                    Math.Max(width, height));
            }

            private struct Entity
            {
                public Entity(double x, double y, bool isBomb, bool isElite, bool isStealth, double remainingSeconds)
                {
                    X = x;
                    Y = y;
                    IsBomb = isBomb;
                    IsElite = isElite;
                    IsStealth = isStealth;
                    RemainingSeconds = remainingSeconds;
                }
                public double X;
                public double Y;
                public bool IsBomb;
                public bool IsElite;
                public bool IsStealth;
                public double RemainingSeconds;
            }
        }

        private sealed class SimulationResult
        {
            public SimulationResult(
                IReadOnlyList<string> spawnSequence,
                IReadOnlyList<string> templateSequence,
                EndlessDirectorSnapshot finalSnapshot,
                int maximumActive,
                int maximumBombs,
                int bombOverlapViolationCount,
                int circleOverlapViolationCount,
                int reactionViolationCount,
                int dangerousRepeatViolationCount,
                int[] spawnsByStage)
            {
                SpawnSequence = spawnSequence;
                TemplateSequence = templateSequence;
                FinalSnapshot = finalSnapshot;
                MaximumActive = maximumActive;
                MaximumBombs = maximumBombs;
                BombOverlapViolationCount = bombOverlapViolationCount;
                CircleOverlapViolationCount = circleOverlapViolationCount;
                ReactionViolationCount = reactionViolationCount;
                DangerousRepeatViolationCount = dangerousRepeatViolationCount;
                SpawnsByStage = spawnsByStage;
            }
            public IReadOnlyList<string> SpawnSequence { get; }
            public IReadOnlyList<string> TemplateSequence { get; }
            public EndlessDirectorSnapshot FinalSnapshot { get; }
            public int MaximumActive { get; }
            public int MaximumBombs { get; }
            public int BombOverlapViolationCount { get; }
            public int CircleOverlapViolationCount { get; }
            public int ReactionViolationCount { get; }
            public int DangerousRepeatViolationCount { get; }
            public int[] SpawnsByStage { get; }
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Config;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode.T699R
{
    [Category("T699R")]
    public sealed class EnemyBehaviorRuntimeTests
    {
        private GameplayConfigService config;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T699R");
        }

        [Test]
        public void EnemyProfilesResolveThroughBehaviorIdsInsteadOfEnemyIds()
        {
            EnemyDefinition ghost = EnemyDefinitionFactory.Create(
                config,
                ConfigIds.Enemies.EnemySkeletonGhost);
            EnemyDefinition bomb = EnemyDefinitionFactory.Create(
                config,
                ConfigIds.Enemies.EnemyBombHazard);
            EnemyBehaviorDefinition ghostBehavior = EnemyBehaviorDefinition.Create(
                config,
                ghost.BehaviorId);
            EnemyBehaviorDefinition bombBehavior = EnemyBehaviorDefinition.Create(
                config,
                bomb.BehaviorId);

            Assert.That(ghostBehavior.Type, Is.EqualTo(EnemyBehaviorType.StealthGhost));
            Assert.That(ghostBehavior.VisibleSeconds, Is.EqualTo(2.8d).Within(0.0001d));
            Assert.That(ghostBehavior.HiddenSeconds, Is.EqualTo(2.2d).Within(0.0001d));
            Assert.That(bombBehavior.Type, Is.EqualTo(EnemyBehaviorType.BombHazard));
            Assert.That(bombBehavior.LifetimeSeconds, Is.EqualTo(7.5d).Within(0.0001d));
            Assert.That(bombBehavior.BacklashDamage, Is.EqualTo(22L));
            Assert.That(bomb.MoveSpeedReferencePixelsPerSecond, Is.Zero);
            Assert.That(bomb.ContactDamage, Is.Zero);
            Assert.That(bomb.ScoreValue, Is.Zero);
        }

        [Test]
        public void GhostCyclesOnGameplayTimeAndEveryCountermeasureRevealsIt()
        {
            EnemyBehaviorDefinition definition = EnemyBehaviorDefinition.Create(
                config,
                ConfigIds.EnemyBehaviors.BehaviorStealthGhost);
            var circleRuntime = new EnemyBehaviorRuntime(definition, 10d);

            Assert.That(circleRuntime.Advance(12.7d).VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Visible));
            Assert.That(circleRuntime.Advance(13d).VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Warning));
            EnemyBehaviorSnapshot hidden = circleRuntime.Advance(13.7d);
            Assert.That(hidden.VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Hidden));
            Assert.That(hidden.DirectStrokeTargetable, Is.False);
            Assert.That(circleRuntime.Advance(13.7d).VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Hidden));
            Assert.That(circleRuntime.TryReveal(EnemyRevealReason.CircleField, 13.7d), Is.True);
            Assert.That(circleRuntime.Advance(13.7d).VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Visible));
            Assert.That(circleRuntime.Advance(13.7d).CanMove, Is.True);

            var wallRuntime = new EnemyBehaviorRuntime(definition, 0d);
            wallRuntime.Advance(3.7d);
            Assert.That(wallRuntime.TryReveal(EnemyRevealReason.SquareWall, 3.7d), Is.True);
            Assert.That(wallRuntime.Advance(3.7d).CanMove, Is.False);
            Assert.That(wallRuntime.Advance(4.36d).CanMove, Is.True);

            var proximityRuntime = new EnemyBehaviorRuntime(definition, 0d);
            proximityRuntime.Advance(3.7d);
            Assert.That(
                proximityRuntime.TryRevealByProximity(200d, 0d, 0d, 0d, 3.7d),
                Is.True);
            Assert.That(
                proximityRuntime.Advance(3.7d).LastRevealReason,
                Is.EqualTo(EnemyRevealReason.PlayerProximity));
        }

        [Test]
        public void BombEitherExpiresHarmlesslyOrTriggersExactlyOnce()
        {
            EnemyBehaviorDefinition definition = EnemyBehaviorDefinition.Create(
                config,
                ConfigIds.EnemyBehaviors.BehaviorBombHazard);
            var triggered = new EnemyBehaviorRuntime(definition, 0d);
            Assert.That(triggered.Advance(7.49d).RemovalRequested, Is.False);
            Assert.That(triggered.TryTriggerBomb(7.49d), Is.True);
            Assert.That(
                triggered.Advance(7.49d).RemovalReason,
                Is.EqualTo(EnemyBehaviorRemovalReason.BombTriggered));
            Assert.That(triggered.TryTriggerBomb(7.49d), Is.False);

            var expired = new EnemyBehaviorRuntime(definition, 0d);
            Assert.That(
                expired.Advance(7.5d).RemovalReason,
                Is.EqualTo(EnemyBehaviorRemovalReason.NaturalExpiry));
            Assert.That(expired.TryTriggerBomb(7.5d), Is.False);
        }

        [Test]
        public void NonKillRemovalReleasesWaveCapacity()
        {
            var world = new RecordingWorld();
            var director = new EndlessDirector(
                EndlessCatalog.Create(config, ConfigIds.Levels.Lv002Endless),
                world);
            long bombEntity = 0L;
            for (int step = 0; step < 2400 && bombEntity == 0L; step++)
            {
                director.Advance(0.1d);
                IReadOnlyList<long> harmless = world.GetNonBombEntityIds();
                for (int index = 0; index < harmless.Count; index++)
                {
                    Assert.That(director.NotifyEnemyRemoved(harmless[index]), Is.True);
                    world.Remove(harmless[index]);
                }
                bombEntity = world.FindEntity(ConfigIds.Enemies.EnemyBombHazard);
            }
            int before = director.Snapshot.ActiveTrackedCount;

            Assert.That(bombEntity, Is.GreaterThan(0L));
            Assert.That(director.NotifyEnemyRemoved(bombEntity), Is.True);
            world.Remove(bombEntity);
            Assert.That(director.Snapshot.ActiveTrackedCount, Is.EqualTo(before - 1));
            Assert.That(director.NotifyEnemyRemoved(bombEntity), Is.False);
        }

        private sealed class RecordingWorld : IEndlessDirectorWorld
        {
            private readonly Dictionary<long, LevelSpawnRequest> requests =
                new Dictionary<long, LevelSpawnRequest>();
            private long nextEntityId = 1L;

            public bool TrySpawn(in LevelSpawnRequest request, out long entityId)
            {
                entityId = nextEntityId++;
                requests.Add(entityId, request);
                return true;
            }

            public long FindEntity(string enemyId)
            {
                foreach (KeyValuePair<long, LevelSpawnRequest> pair in requests)
                {
                    if (pair.Value.EnemyId == enemyId)
                    {
                        return pair.Key;
                    }
                }

                return 0L;
            }

            public IReadOnlyList<long> GetNonBombEntityIds()
            {
                var result = new List<long>();
                foreach (KeyValuePair<long, LevelSpawnRequest> pair in requests)
                {
                    if (pair.Value.EnemyId != ConfigIds.Enemies.EnemyBombHazard)
                        result.Add(pair.Key);
                }
                return result;
            }

            public void Remove(long entityId) => requests.Remove(entityId);

            public EndlessDirectorFacts CaptureEndlessFacts()
            {
                int bombs = FindEntity(ConfigIds.Enemies.EnemyBombHazard) > 0L ? 1 : 0;
                return new EndlessDirectorFacts(
                    requests.Count,
                    bombs,
                    bombs,
                    0,
                    System.Array.Empty<EndlessOccupiedTarget>(),
                    false,
                    0d,
                    0d,
                    0d);
            }
        }
    }
}

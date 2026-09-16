using System;
using NUnit.Framework;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Config;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode
{
    /// <summary>出生坐标重定向只改变实例几何，不修改共享配置、策略类型或移动数值。</summary>
    [Category("T699AA1")]
    public sealed class EnemySpawnMovementTests
    {
        private GameplayConfigService config;
        private MovementStrategyRegistry registry;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T699AA1");
            registry = MovementStrategyRegistry.CreateDefault();
        }

        [TestCase("enemy_wheel_zombie")]
        [TestCase("enemy_fire_fish")]
        [TestCase("enemy_talisman_bat")]
        [TestCase("enemy_soul_puppet")]
        [TestCase("enemy_bomb_hazard")]
        public void EveryPatternStartsAtItsInstanceSlotWithoutChangingTuning(string enemyId)
        {
            EnemyMovementDefinition original = EnemyMovementDefinitionFactory.Create(config, enemyId);
            EnemyMovementDefinition placed = original.WithSpawnPosition(1730d, 620d);
            EnemyMovementSample start = registry.Sample(placed, 0d);
            Assert.That(start.XReferencePixels, Is.EqualTo(1730d));
            Assert.That(start.YReferencePixels, Is.EqualTo(620d));
            Assert.That(placed.MovePatternId, Is.EqualTo(original.MovePatternId));
            Assert.That(placed.PatternType, Is.EqualTo(original.PatternType));
            Assert.That(placed.SpeedReferencePixelsPerSecond, Is.EqualTo(original.SpeedReferencePixelsPerSecond));
            Assert.That(placed.AmplitudeReferencePixels, Is.EqualTo(original.AmplitudeReferencePixels));
            Assert.That(placed.Frequency, Is.EqualTo(original.Frequency));
            Assert.That(placed.Loop, Is.EqualTo(original.Loop));
            Assert.That(EnemyMovementDefinitionFactory.Create(config, enemyId).StartXReferencePixels,
                Is.EqualTo(original.StartXReferencePixels), "共享配置不能被实例出生位置污染。");
        }

        [Test]
        public void NonLoopSlotsRemainDistinctDuringApproachAndKeepOriginalDestination()
        {
            EnemyMovementDefinition original = EnemyMovementDefinitionFactory.Create(config, "enemy_wheel_zombie");
            EnemyMovementDefinition high = original.WithSpawnPosition(1810d, 670d);
            EnemyMovementDefinition low = original.WithSpawnPosition(1760d, 370d);
            EnemyMovementSample a = registry.Sample(high, 2d);
            EnemyMovementSample b = registry.Sample(low, 2d);
            Assert.That(a.YReferencePixels - b.YReferencePixels, Is.GreaterThan(200d));
            Assert.That(a.XReferencePixels, Is.LessThan(1810d));
            Assert.That(b.XReferencePixels, Is.LessThan(1760d));
            foreach (EnemyMovementDefinition placed in new[] { high, low })
            {
                double arrival = placed.DirectDistanceReferencePixels / placed.SpeedReferencePixelsPerSecond;
                EnemyMovementSample end = registry.Sample(placed, arrival + 1d);
                Assert.That(end.Completed, Is.True);
                Assert.That(end.XReferencePixels, Is.EqualTo(original.EndXReferencePixels).Within(1e-8));
                Assert.That(end.YReferencePixels, Is.EqualTo(original.EndYReferencePixels).Within(1e-8));
            }
        }

        [Test]
        public void LoopTranslationPreservesDisplacementOverSeveralCycles()
        {
            EnemyMovementDefinition original = EnemyMovementDefinitionFactory.Create(config, "enemy_soul_puppet");
            Assert.That(original.Loop, Is.True);
            EnemyMovementDefinition placed = original.WithSpawnPosition(
                original.StartXReferencePixels + 100d, original.StartYReferencePixels - 80d);
            Assert.That(placed.DirectDistanceReferencePixels, Is.EqualTo(original.DirectDistanceReferencePixels).Within(1e-8));
            foreach (double age in new[] { 0d, 1d, 4d, 100d })
            {
                EnemyMovementSample a = registry.Sample(original, age);
                EnemyMovementSample b = registry.Sample(placed, age);
                Assert.That(b.XReferencePixels - a.XReferencePixels, Is.EqualTo(100d).Within(1e-8));
                Assert.That(b.YReferencePixels - a.YReferencePixels, Is.EqualTo(-80d).Within(1e-8));
                Assert.That(b.Progress, Is.EqualTo(a.Progress));
            }
        }

        [Test]
        public void SpawnClockAndSlowKeepPositionContinuousAtLateLevelTime()
        {
            EnemyMovementDefinition placed = EnemyMovementDefinitionFactory.Create(config, "enemy_wheel_zombie")
                .WithSpawnPosition(1800d, 600d);
            var clock = new EnemyMovementAgeClock();
            Assert.That(registry.Sample(placed, clock.GetScaledElapsedSeconds(210d, 1d)).XReferencePixels,
                Is.EqualTo(1800d));
            double before = clock.GetScaledElapsedSeconds(212d, 1d);
            Assert.That(clock.GetScaledElapsedSeconds(212d, 0.7d), Is.EqualTo(before));
            Assert.That(clock.GetScaledElapsedSeconds(213d, 0.7d), Is.EqualTo(before + 0.7d).Within(1e-8));
            Assert.That(clock.GetScaledElapsedSeconds(214d, 0d), Is.EqualTo(before + 0.7d).Within(1e-8));
        }

        [Test]
        public void InvalidOriginOrDefinitionFailsInsteadOfPoisoningTransforms()
        {
            EnemyMovementDefinition original = EnemyMovementDefinitionFactory.Create(config, "enemy_wheel_zombie");
            Assert.Throws<InvalidOperationException>(() => default(EnemyMovementDefinition).WithSpawnPosition(1d, 2d));
            foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => original.WithSpawnPosition(invalid, 1d));
                Assert.Throws<ArgumentOutOfRangeException>(() => original.WithSpawnPosition(1d, invalid));
            }
        }
    }
}

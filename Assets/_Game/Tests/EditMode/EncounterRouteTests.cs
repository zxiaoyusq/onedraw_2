using System;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode
{
    /// <summary>队伍共相位、可见窗口、加速接触、投射物预测与阻挡时钟的纯规则回归。</summary>
    [Category("T699AA3")]
    public sealed class EncounterRouteTests
    {
        private GameplayConfigService config;
        [SetUp] public void SetUp()
        { config = new GameplayConfigService(); config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T699AA3"); }

        [TestCase("enc_basic_line")]
        [TestCase("enc_diagonal")]
        [TestCase("enc_dual_lane")]
        public void SharedFormationSurvivesDelayedEntryWithoutPrototypeMovement(string id)
        {
            EncounterRouteRuntime a = Create(id, 0, .9, .3), b = Create(id, .7, .94, .7);
            Assert.That(a.Current.X - 60, Is.GreaterThan(1920));
            Assert.That(a.Sample(a.FirstVisibleAge).X - 60, Is.EqualTo(1920).Within(.0001));
            EncounterRouteSample a1 = a.Sample(2), b1 = b.Sample(1.3);
            EncounterRouteSample a2 = a.Sample(4), b2 = b.Sample(3.3);
            Assert.That(b1.X - a1.X, Is.EqualTo(b2.X - a2.X).Within(.0001));
            Assert.That(b1.Y - a1.Y, Is.EqualTo(b2.Y - a2.Y).Within(.0001));
            Assert.That(a.Sample(100).X, Is.EqualTo(307).Within(.0001));
            Assert.That(a.Sample(100).Y, Is.EqualTo(450).Within(.0001));
            Assert.That(a.CanAttack(a.Current.X, a.Current.Y), Is.False);
        }

        [TestCase("enc_basic_line", 5)]
        [TestCase("enc_diagonal", 5)]
        [TestCase("enc_dual_lane", 20)]
        public void FirstContactUsesActualBodyAndAcceleratedPathAndCannotBeatReactionWindow(string id, double minimum)
        {
            var route = Create(id, reaction: minimum);
            Assert.That(route.EarliestContactAge - route.FirstVisibleAge, Is.GreaterThanOrEqualTo(minimum - .00001));
            var p = route.Sample(route.EarliestContactAge);
            Assert.That(Math.Abs(p.X - 307) <= 120 + 45 + .001 && Math.Abs(p.Y - 450) <= 120 + 45 + .001, Is.True);
            p = route.Sample(route.EarliestContactAge - .0001);
            Assert.That(Math.Abs(p.X - 307) > 165 || Math.Abs(p.Y - 450) > 165, Is.True);
        }

        [Test]
        public void ChargeHasStationaryPreparationBeforeContinuousAcceleration()
        {
            var route = Create("enc_dual_lane");
            var definition = Template("enc_dual_lane");
            EncounterRouteSample before = route.Sample(definition.FormationSec), preparing = route.Sample(definition.FormationSec + definition.ChargeWindupSec / 2);
            Assert.That(preparing.Preparing, Is.True);
            Assert.That(preparing.X, Is.EqualTo(before.X));
            Assert.That(preparing.Y, Is.EqualTo(before.Y));
            var start = route.Sample(definition.FormationSec + definition.ChargeWindupSec);
            Assert.That(start.X, Is.EqualTo(before.X));
            Assert.That(route.Sample(definition.FormationSec + definition.ChargeWindupSec + .1).X, Is.LessThan(start.X));
        }

        [Test]
        public void RangedStopsThenExitsAndFlightPredictionIncludesWindupAndRadius()
        {
            var route = Create("enc_basic_line", retreat: true);
            Assert.That(double.IsPositiveInfinity(route.EarliestContactAge), Is.True);
            double small = route.PredictProjectileImpact(.55, 180, 22);
            double large = route.PredictProjectileImpact(.55, 180, 34);
            Assert.That(small, Is.GreaterThan(route.AttackReadyAge + .55));
            Assert.That(large, Is.LessThan(small));
            Assert.That(route.Sample(60).Exited, Is.True);
            route.Commit(60);
            Assert.That(route.CanAttack(1000, 500), Is.False);
        }

        [Test]
        public void WallRejectedTimeAndSlowNeverCatchUpOnRelease()
        {
            var route = Create("enc_basic_line"); route.Commit(2);
            var before = route.Current;
            for (int i = 0; i < 100; i++) { route.Sample(route.Age + .02); route.Commit(0); }
            Assert.That(route.Current.X, Is.EqualTo(before.X));
            route.Commit(.02 * .7);
            Assert.That(before.X - route.Current.X, Is.EqualTo(170 * .02 * .7).Within(.001));
            var slowed = route.Current; route.Commit(.02);
            Assert.That(slowed.X - route.Current.X, Is.EqualTo(170 * .02).Within(.001));
            Assert.Throws<ArgumentOutOfRangeException>(() => route.Commit(double.NaN));
        }

        [Test]
        public void IncompatibleSafetyGeometryIsRejectedInsteadOfSpawningInsideHud()
        {
            var spawn = new EncounterRouteSpawn(new EncounterRouteDefinition(Template("enc_basic_line"), config), 0, .9, 1, 5, false);
            Assert.Throws<ArgumentException>(() => new EncounterRouteRuntime(spawn, .9, .5, 1920, 0, 1920, 400, 500, 60, 60, 45, 45, 307, 450, 120, 120));
        }

        private EncounterTemplateConfig Template(string id)
        {
            foreach (var row in config.GetEncounterTemplates(ConfigIds.Levels.Lv002Endless)) if (row.TemplateId == id) return row;
            throw new InvalidOperationException(id);
        }
        private EncounterRouteRuntime Create(string id, double delay = 0, double x = .9, double y = .5, bool retreat = false, double reaction = 5)
        {
            var spawn = new EncounterRouteSpawn(new EncounterRouteDefinition(Template(id), config), delay, .9, 1, reaction, retreat);
            return new EncounterRouteRuntime(spawn, x, y, 1920, 0, 1920, 237.6, 885.6, 60, 60, 45, 45, 307, 450, 120, 120);
        }
    }
}

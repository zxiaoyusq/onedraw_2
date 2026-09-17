using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode
{
    /// <summary>直接使用权威配置、伤害计算器和护甲模型，冻结固定样板的顺序与基础操作成本。</summary>
    [Category("T699AA4")]
    public sealed class OpeningEncounterTests
    {
        private GameplayConfigService config;
        [SetUp] public void SetUp()
        { config = new GameplayConfigService(); config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T699AA4"); }

        [TestCase("enemy_wheel_zombie", GestureType.Horizontal, 12, 1)]
        [TestCase("enemy_talisman_bat", GestureType.Horizontal, 12, 1)]
        [TestCase("enemy_fire_fish", GestureType.Horizontal, 12, 2)]
        [TestCase("enemy_skeleton_ghost", GestureType.Horizontal, 12, 2)]
        [TestCase("enemy_stone_turtle", GestureType.Charged, 18, 2)]
        [TestCase("enemy_soul_puppet", GestureType.Horizontal, 16, 3)]
        public void BaselineCostUsesActualNonCriticalBodyDamageAndArmor(string enemyId, GestureType gesture, long expectedDamage, int actions)
        {
            var model = new EnemyDamageModel(); model.Spawn(EnemyDefinitionFactory.Create(config, enemyId), 1);
            var rules = DamageRuleSetFactory.CreateForEnemy(config, ConfigIds.Stances.StanceBlade, enemyId);
            var context = new DamageContext(1, 1, gesture, ConfigIds.Stances.StanceBlade, false, 1, 0);
            var damage = DamageCalculator.Calculate(context, rules, new NonCritical());
            Assert.That(damage.Damage, Is.EqualTo(expectedDamage));
            for (int i = 0; i < actions; i++)
            {
                var result = model.ApplyDamage(damage.Damage);
                Assert.That(result.DeathTriggered, Is.EqualTo(i == actions - 1));
                if (i == 0 && enemyId == "enemy_stone_turtle") Assert.That(result.ArmorBroken, Is.True);
            }
        }

        [Test]
        public void OpeningIsOrderedOncePausesAndThenReturnsToRandom()
        {
            var world = new EmptyWorld(); var director = Director(world);
            director.Advance(0);
            director.SetPaused(true); director.Advance(40); director.SetPaused(false);
            Assert.That(director.ElapsedSeconds, Is.Zero);
            for (int i = 0; i < 930; i++) director.Advance(.1);
            var expected = new[] { "enc_open_blade", "enc_open_ink", "enc_open_ghost", "enc_open_frontback", "enc_open_clear", "enc_open_bomb" };
            var times = new[] { 0d, 14, 30, 48, 67, 90 };
            Assert.That(world.Templates, Is.EqualTo(expected));
            for (int i = 0; i < times.Length; i++) Assert.That(world.FirstDue[i], Is.EqualTo(times[i]).Within(.001));
            foreach (var request in world.Requests)
                if (request.EnemyId == "enemy_bomb_hazard") Assert.That(request.ScheduledWaveSeconds, Is.GreaterThanOrEqualTo(90));
            var replay = new EmptyWorld(); var restarted = Director(replay); restarted.Advance(0);
            for (int i = 0; i < 930; i++) restarted.Advance(.1);
            Assert.That(replay.Templates, Is.EqualTo(world.Templates));
            for (int i = 0; i < 500; i++) director.Advance(.1);
            Assert.That(world.Templates.Count, Is.GreaterThan(6));
            Assert.That(world.Templates.FindAll(x => x.StartsWith("enc_open_", StringComparison.Ordinal)).Count, Is.EqualTo(6));
        }

        [Test]
        public void CapacityAndUnsafeBombDelayWithoutSkippingOrBursting()
        {
            var world = new EmptyWorld { BlockCapacity = true }; var director = Director(world);
            director.Advance(80); Assert.That(world.Requests, Is.Empty);
            world.BlockCapacity = false; director.Advance(4);
            Assert.That(world.Templates, Is.EqualTo(new[] { "enc_open_blade" }));
            director.Advance(0); Assert.That(world.Templates.Count, Is.EqualTo(1));
            world.BlockBomb = true;
            for (int i = 0; i < 800; i++) director.Advance(.1);
            Assert.That(world.Templates.Count, Is.EqualTo(5));
            world.BlockBomb = false;
            for (int i = 0; i < 35; i++) director.Advance(.1);
            Assert.That(world.Templates[5], Is.EqualTo("enc_open_bomb"));
        }

        [Test]
        public void InkQueueAndBladeDiagonalHaveUsefulSpacingWithoutSpawnJitter()
        {
            var world = new EmptyWorld(); var director = Director(world); director.Advance(0);
            Assert.That(world.Requests.Count, Is.EqualTo(3));
            for (int i = 1; i < 3; i++)
            {
                var a = world.Requests[i - 1]; var b = world.Requests[i];
                Assert.That((b.Position.X - a.Position.X) * 1920, Is.EqualTo(172.8).Within(.01));
                Assert.That(b.Position.Y - a.Position.Y, Is.EqualTo(.18).Within(.001));
            }
            director.Advance(14); director.Advance(.7); director.Advance(.7);
            Assert.That(world.Requests.Count, Is.EqualTo(6));
            for (int i = 4; i < 6; i++)
            {
                Assert.That(world.Requests[i].Position, Is.EqualTo(world.Requests[3].Position));
                Assert.That(world.Requests[i].ScheduledWaveSeconds - world.Requests[i-1].ScheduledWaveSeconds, Is.EqualTo(.7).Within(.001));
            }
            Assert.That(2 * .7, Is.LessThan(config.GetGlobal("ink_lifetime_sec").FloatValue));
        }

        private EndlessDirector Director(EmptyWorld world) => new EndlessDirector(EndlessCatalog.Create(config, ConfigIds.Levels.Lv002Endless), world);
        private sealed class NonCritical : IRandomSource { public double NextUnitInterval() => .99; }
        private sealed class EmptyWorld : IEndlessDirectorWorld
        {
            public readonly List<LevelSpawnRequest> Requests = new List<LevelSpawnRequest>();
            public readonly List<string> Templates = new List<string>();
            public readonly List<double> FirstDue = new List<double>();
            public bool BlockCapacity; public bool BlockBomb;
            public bool TrySpawn(in LevelSpawnRequest request, out long entityId)
            {
                if (Templates.Count == 0 || Templates[Templates.Count-1] != request.WaveId)
                { Templates.Add(request.WaveId); FirstDue.Add(request.ScheduledWaveSeconds); }
                Requests.Add(request); entityId = Requests.Count; return true;
            }
            public EndlessDirectorFacts CaptureEndlessFacts() => new EndlessDirectorFacts(BlockCapacity ? 99 : 0, 0, 0, 0,
                Array.Empty<EndlessOccupiedTarget>(), BlockBomb, 960, 540, 4000);
        }
    }
}

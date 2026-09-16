using System;
using NUnit.Framework;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Config;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode
{
    /// <summary>验证主体归一化、锚点换算与非法配置拒绝；与实际动画和碰撞集成测试互补。</summary>
    [Category("T699AA2")]
    public sealed class EnemyBodyLayoutTests
    {
        private GameplayConfigService config;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T699AA2");
        }

        [TestCase("enemy_fire_fish")]
        [TestCase("enemy_wheel_zombie")]
        [TestCase("enemy_stone_turtle")]
        [TestCase("enemy_talisman_bat")]
        [TestCase("enemy_skeleton_ghost")]
        [TestCase("enemy_soul_puppet")]
        [TestCase("enemy_bomb_hazard")]
        [TestCase("boss_tomb_king")]
        public void DifferentTextureResolutionAndPpuProduceSameBodySize(string id)
        {
            EnemyConfig row = config.GetEnemy(id);
            EnemyBodyLayout a = EnemyBodyLayout.Create(row, -1.5, -.32, 3, 4);
            EnemyBodyLayout b = EnemyBodyLayout.Create(row, -.75, -.16, 1.5, 2);
            Assert.That(a.ReferenceHeight, Is.EqualTo(row.BodyHeightRefPx).Within(1e-6));
            Assert.That(b.ReferenceHeight, Is.EqualTo(a.ReferenceHeight).Within(1e-6));
            Assert.That(b.ReferenceWidth, Is.EqualTo(a.ReferenceWidth).Within(1e-6));
            Assert.That(a.CenterX * a.Scale, Is.EqualTo(b.CenterX * b.Scale).Within(1e-6));
            Assert.That(a.CenterY * a.Scale, Is.EqualTo(b.CenterY * b.Scale).Within(1e-6));
            Assert.That(a.ContactScale, Is.InRange(.01d, 1d));
        }

        [Test]
        public void BottomPivotMovesHitboxUpToBodyRatherThanLeavingItAtFeet()
        {
            var row = config.GetEnemy("enemy_wheel_zombie");
            var layout = EnemyBodyLayout.Create(row, -1.485, -.2592, 2.97, 3.24);
            Assert.That(layout.CenterY, Is.GreaterThan(0));
            Assert.That(layout.CenterX, Is.EqualTo(-1.485 + 2.97 * row.BodyCenterXNorm));
            Assert.That(layout.ContactScale, Is.LessThan(1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => EnemyBodyLayout.Create(row, 0, 0, 0, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => EnemyBodyLayout.Create(row, 0, 0, 3, double.NaN));
        }

        [TestCase("bodyHeightRefPx", 0)]
        [TestCase("bodyCenterXNorm", 1)]
        [TestCase("bodyCenterYNorm", 0)]
        [TestCase("contactScale", 1.5)]
        public void InvalidBodyIsRejectedBeforeRuntimeSnapshotPublication(string field, double value)
        {
            string json = RuntimeConfigTestFixture.MutateAndRehash(root => root["enemies"][0][field] = value);
            var service = new GameplayConfigService();
            var error = Assert.Throws<GameplayConfigException>(() => service.Load(json, "test:invalid body"));
            Assert.That(error.Code, Is.EqualTo("CFGRT017"));
            Assert.That(service.State, Is.EqualTo(GameplayConfigServiceState.Failed));
        }
    }
}

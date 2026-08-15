using NUnit.Framework;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Tests.EditMode.T230;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699P
{
    /// <summary>验证方墙的连续几何、配置映射、耐久和对象池生命周期。</summary>
    [Category("T699P")]
    public sealed class SquareWallRulesTests
    {
        private GameplayConfigService config;
        private GestureSpatialResult wall;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), RuntimeConfigTestFixture.Source);
            var classifier = new GestureClassifier(GestureRuleSetFactory.FromConfig(config));
            wall = classifier.Classify(CreateGeometry(new[]
            {
                new Vector2(100f, 100f),
                new Vector2(420f, 100f),
                new Vector2(420f, 300f),
                new Vector2(100f, 300f),
                new Vector2(102f, 102f),
            })).SpatialResult;
            Assert.That(wall.GestureType, Is.EqualTo(GestureType.Square));
        }

        [Test]
        public void ContinuousBoundaryBlocksEveryEnemyTierInBothDirectionsAndPreventsTunneling()
        {
            string[] enemyTiers = { "normal", "elite", "boss" };
            for (int index = 0; index < enemyTiers.Length; index++)
            {
                AssertBlocked(
                    new Vector2(520f, 200f),
                    new Vector2(300f, 200f),
                    24f,
                    enemyTiers[index] + " must not enter the wall");
                AssertBlocked(
                    new Vector2(260f, 200f),
                    new Vector2(40f, 200f),
                    24f,
                    enemyTiers[index] + " must not leave the wall");
                AssertBlocked(
                    new Vector2(520f, 200f),
                    new Vector2(20f, 200f),
                    24f,
                    enemyTiers[index] + " must not tunnel across the complete wall");
            }

            bool blocked = SquareWallGeometry.TryBlockMotion(
                wall,
                new Vector2(520f, 350f),
                new Vector2(470f, 350f),
                24f,
                18f,
                out Vector2 resolved);
            Assert.That(blocked, Is.False, "同侧且未扫到有限墙边的移动不能被隐藏碰撞拦截。");
            Assert.That(resolved, Is.EqualTo(new Vector2(470f, 350f)));

            blocked = SquareWallGeometry.TryBlockMotion(
                wall,
                new Vector2(450f, 200f),
                new Vector2(430f, 200f),
                24f,
                18f,
                out resolved);
            Assert.That(blocked, Is.True, "实体半径必须扩张可见墙边，避免身体穿模。");
            Assert.That(resolved, Is.EqualTo(new Vector2(450f, 200f)));
        }

        [Test]
        public void ConfigDrivesVisualsDurabilityPauseReplacementBreakExpiryAndRestart()
        {
            using var runtime = new PersistentFieldRuntime(config);

            Assert.That(runtime.TryActivate(GestureType.Square, wall), Is.True);
            Assert.That(runtime.TryGetActive(GestureType.Square, out PersistentFieldSnapshot initial), Is.True);
            Assert.That(initial.RemainingSeconds, Is.EqualTo(6f));
            Assert.That(initial.CurrentDurability, Is.EqualTo(180L));
            Assert.That(initial.SquareWall.MaximumDurability, Is.EqualTo(180L));
            Assert.That(initial.SquareWall.BoundaryThicknessReferencePixels, Is.EqualTo(18f));
            Assert.That(initial.SquareWall.EdgeColor, Is.EqualTo(new Color32(0x79, 0xF6, 0xFF, 0xFF)));
            Assert.That(initial.SquareWall.FillColor, Is.EqualTo(new Color32(0x1E, 0x8B, 0xB3, 0x4D)));
            Assert.That(initial.SquareWall.HitColor, Is.EqualTo(new Color32(0xFF, 0xFF, 0xFF, 0xFF)));
            Assert.That(initial.SquareWall.HitFlashSeconds, Is.EqualTo(0.12f));

            Assert.That(runtime.TryApplySquareWallImpact(37L, out SquareWallImpactResult impact), Is.True);
            Assert.That(impact.DurabilityBefore, Is.EqualTo(180L));
            Assert.That(impact.AppliedDamage, Is.EqualTo(37L));
            Assert.That(impact.DurabilityAfter, Is.EqualTo(143L));
            Assert.That(impact.Destroyed, Is.False);
            runtime.Advance(0f);
            Assert.That(runtime.TryGetActive(GestureType.Square, out PersistentFieldSnapshot paused), Is.True);
            Assert.That(paused.RemainingSeconds, Is.EqualTo(6f));
            Assert.That(paused.CurrentDurability, Is.EqualTo(143L));

            Assert.That(runtime.TryActivate(GestureType.Square, wall), Is.True);
            Assert.That(runtime.ActiveCount, Is.EqualTo(1));
            Assert.That(runtime.TryGetActive(GestureType.Square, out PersistentFieldSnapshot replaced), Is.True);
            Assert.That(replaced.CurrentDurability, Is.EqualTo(180L));
            Assert.That(replaced.RemainingSeconds, Is.EqualTo(6f));
            Assert.That(runtime.TryApplySquareWallImpact(999L, out impact), Is.True);
            Assert.That(impact.AppliedDamage, Is.EqualTo(180L));
            Assert.That(impact.Destroyed, Is.True);
            Assert.That(runtime.ActiveCount, Is.Zero);
            Assert.That(runtime.GetPoolSnapshot().ActiveCount, Is.Zero);

            runtime.TryActivate(GestureType.Square, wall);
            runtime.Advance(6f);
            Assert.That(runtime.ActiveCount, Is.Zero);
            runtime.TryActivate(GestureType.Square, wall);
            uint generation = runtime.GetPoolSnapshot().Generation;
            Assert.That(runtime.Restart().ReleasedCount, Is.EqualTo(1));
            Assert.That(runtime.GetPoolSnapshot().ActiveCount, Is.Zero);
            Assert.That(runtime.GetPoolSnapshot().Generation, Is.Not.EqualTo(generation));
        }

        [Test]
        public void BoundarySeparationOnlyBlocksPhysicalPathsAcrossTheWall()
        {
            Assert.That(
                SquareWallGeometry.Separates(wall, new Vector2(520f, 200f), new Vector2(40f, 200f)),
                Is.True);
            Assert.That(
                SquareWallGeometry.Separates(wall, new Vector2(520f, 360f), new Vector2(40f, 360f)),
                Is.False,
                "墙外同侧或从有限边界外绕行的直接效果不能被误判为穿墙。");
            Assert.That(
                SquareWallGeometry.Separates(wall, new Vector2(260f, 200f), new Vector2(40f, 200f)),
                Is.True,
                "墙内目标也不得被跨边界攻击穿透。");
        }

        private void AssertBlocked(
            Vector2 previous,
            Vector2 desired,
            float radius,
            string message)
        {
            bool blocked = SquareWallGeometry.TryBlockMotion(
                wall,
                previous,
                desired,
                radius,
                18f,
                out Vector2 resolved);
            Assert.That(blocked, Is.True, message);
            Assert.That(resolved, Is.EqualTo(previous), message);
        }

        private static StrokeGeometryData CreateGeometry(Vector2[] points)
        {
            var sampler = new StrokeSampler(new StrokeSamplingSettings(0.001f, 100000f, 256));
            sampler.Begin(6992, points[0], 0d);
            for (int index = 1; index < points.Length - 1; index++)
            {
                sampler.AddPoint(points[index], index * 0.05d);
            }

            StrokeData stroke = sampler.End(points[points.Length - 1], (points.Length - 1) * 0.05d);
            return StrokeGeometry.Process(stroke, new StrokeGeometrySettings(0f, 256));
        }
    }
}

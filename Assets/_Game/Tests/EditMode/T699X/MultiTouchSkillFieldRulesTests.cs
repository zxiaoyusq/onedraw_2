using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Tests.EditMode.T230;
using UnityEngine;

namespace OneStrokeDemon.Tests.EditMode.T699X
{
    /// <summary>验证权威多指规则、稳定技能映射和防御/伤害带纯几何。</summary>
    [Category("T699X")]
    [Category("T699X1")]
    [Category("T699X2")]
    public sealed class MultiTouchSkillFieldRulesTests
    {
        private GameplayConfigService config;
        private MultiTouchGestureRecognizer recognizer;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), RuntimeConfigTestFixture.Source);
            recognizer = new MultiTouchGestureRecognizer(
                MultiTouchGestureRuleSetFactory.FromConfig(config));
        }

        [Test]
        public void AuthorityMapsOnlyThreeExactSignaturesToExistingSkills()
        {
            AssertGesture(
                ConfigIds.MultiTouchGestures.GestureTwoDownDefense,
                2,
                "Down",
                ConfigIds.Skills.SkillSquareWall);
            AssertGesture(
                ConfigIds.MultiTouchGestures.GestureTwoPinchInSlow,
                2,
                "PinchIn",
                ConfigIds.Skills.SkillTriangleSlow);
            AssertGesture(
                ConfigIds.MultiTouchGestures.GestureTwoUpDamage,
                2,
                "Up",
                ConfigIds.Skills.SkillCircleField);
            Assert.That(config.GetMultiTouchGestures(), Has.Count.EqualTo(3));

            Assert.That(
                config.GetStrokeRule(ConfigIds.StrokeRules.StrokeTriangle).OnMatchSkillId,
                Is.Empty);
            Assert.That(
                config.GetStrokeRule(ConfigIds.StrokeRules.StrokeSquare).OnMatchSkillId,
                Is.Empty);
            Assert.That(
                config.GetStrokeRule(ConfigIds.StrokeRules.StrokeCircle).OnMatchSkillId,
                Is.Empty);
        }

        [Test]
        public void DownDefenseUsesMidpointPathWhileUpDamageKeepsTheSwipeBand()
        {
            MultiTouchGestureMatchResult defense = Match(new[]
            {
                Sample(1, 300f, 700f, 300f, 400f, 1d, 1.5d),
                Sample(2, 500f, 700f, 500f, 400f, 1.04d, 1.54d),
            });
            GestureSpatialResult wall = GestureSpatialResult.FromMultiTouchGesture(
                defense,
                GestureType.Square);

            Assert.That(wall.MinimumReferencePixels, Is.EqualTo(new Vector2(400f, 400f)));
            Assert.That(wall.MaximumReferencePixels, Is.EqualTo(new Vector2(400f, 700f)));
            Assert.That(wall.VertexCount, Is.EqualTo(2));
            Assert.That(wall.IsClosedPath, Is.False);
            Assert.That(wall.GetVertex(0), Is.EqualTo(new Vector2(400f, 700f)));
            Assert.That(wall.GetVertex(1), Is.EqualTo(new Vector2(400f, 400f)));
            Assert.That(SquareWallGeometry.TryBlockMotion(
                wall,
                new Vector2(620f, 550f),
                new Vector2(200f, 550f),
                20f,
                18f,
                out Vector2 blockedPosition), Is.True);
            Assert.That(blockedPosition, Is.EqualTo(new Vector2(620f, 550f)));

            MultiTouchGestureMatchResult damage = Match(new[]
            {
                Sample(11, 320f, 300f, 320f, 620f, 2d, 2.5d),
                Sample(12, 520f, 300f, 520f, 620f, 2.04d, 2.54d),
            });
            GestureSpatialResult band = GestureSpatialResult.FromMultiTouchGesture(
                damage,
                GestureType.Circle);
            Assert.That(band.VertexCount, Is.EqualTo(4));
            Assert.That(band.IsClosedPath, Is.True);
            Assert.That(CircleFieldGeometry.ContainsTarget(band, new Vector2(420f, 500f), 0f), Is.True);
            Assert.That(CircleFieldGeometry.ContainsTarget(band, new Vector2(700f, 500f), 0f), Is.False);
            Assert.That(CircleFieldGeometry.ContainsTarget(band, new Vector2(700f, 500f), 180f), Is.True);

            using var fields = new PersistentFieldRuntime(config);
            Assert.That(fields.TryActivate(ConfigIds.PersistentFields.FieldSquareWall, wall), Is.True);
            Assert.That(fields.TryActivate(ConfigIds.PersistentFields.FieldCircleDamage, band), Is.True);
            Assert.That(fields.ActiveCount, Is.EqualTo(2));
        }

        [Test]
        public void TwoFingerPinchInProducesTriangleSemanticWithoutCreatingAField()
        {
            MultiTouchGestureMatchResult slow = Match(new[]
            {
                Sample(21, 260f, 500f, 350f, 500f, 3d, 3.5d),
                Sample(22, 540f, 500f, 450f, 500f, 3.03d, 3.53d),
            });
            GestureSpatialResult triangle = GestureSpatialResult.FromMultiTouchGesture(
                slow,
                GestureType.Triangle);

            Assert.That(slow.GestureId,
                Is.EqualTo(ConfigIds.MultiTouchGestures.GestureTwoPinchInSlow));
            Assert.That(slow.DurationSeconds, Is.EqualTo(0.53d).Within(0.000001d));
            Assert.That(triangle.VertexCount, Is.EqualTo(3));
            Assert.That(triangle.GetVertex(0), Is.EqualTo(new Vector2(260f, 500f)));
            Assert.That(triangle.GetVertex(1), Is.EqualTo(new Vector2(540f, 500f)));
            Assert.That(triangle.GetVertex(2), Is.EqualTo(new Vector2(400f, 590f)));
        }

        [Test]
        public void CapturedMidpointPolylineIsAnOpenWallWithoutAHiddenClosingEdge()
        {
            MultiTouchGestureSample[] samples =
            {
                Sample(31, 300f, 700f, 300f, 400f, 4d, 4.5d),
                Sample(32, 500f, 700f, 500f, 400f, 4.03d, 4.53d),
            };
            Vector2[] midpointPath =
            {
                new Vector2(400f, 700f),
                new Vector2(460f, 620f),
                new Vector2(460f, 480f),
                new Vector2(400f, 400f),
            };
            Assert.That(
                recognizer.TryMatch(samples, 99UL, midpointPath, out MultiTouchGestureMatchResult match),
                Is.True);
            GestureSpatialResult wall = GestureSpatialResult.FromMultiTouchGesture(
                match,
                GestureType.Square);

            Assert.That(wall.VertexCount, Is.EqualTo(midpointPath.Length));
            Assert.That(wall.IsClosedPath, Is.False);
            for (int index = 0; index < midpointPath.Length; index += 1)
            {
                Assert.That(wall.GetVertex(index), Is.EqualTo(midpointPath[index]));
            }

            Assert.That(SquareWallGeometry.TryBlockMotion(
                wall,
                new Vector2(500f, 550f),
                new Vector2(420f, 550f),
                0f,
                18f,
                out _), Is.True, "穿过玩家实际画出的竖直轨迹段必须被阻挡。");
            Assert.That(SquareWallGeometry.TryBlockMotion(
                wall,
                new Vector2(430f, 550f),
                new Vector2(370f, 550f),
                0f,
                18f,
                out _), Is.False, "开放轨迹的终点与起点之间不得补出隐藏闭合墙边。");
            Assert.Throws<ArgumentException>(() =>
                SquareWallGeometry.IsPointInside(wall, new Vector2(430f, 550f)));
        }

        private void AssertGesture(
            string gestureId,
            long fingerCount,
            string direction,
            string skillId)
        {
            MultiTouchGestureConfig gesture = config.GetMultiTouchGesture(gestureId);
            Assert.That(gesture.FingerCount, Is.EqualTo(fingerCount));
            Assert.That(gesture.Direction, Is.EqualTo(direction));
            Assert.That(gesture.SkillId, Is.EqualTo(skillId));
            Assert.That(gesture.JoinWindowSec, Is.EqualTo(0.12f));
            Assert.That(gesture.ReleaseSkewSec, Is.EqualTo(0.12f));
            Assert.That(gesture.MinTravelRefPx, Is.EqualTo(180L));
            Assert.That(gesture.MaxOffAxisDriftRefPx, Is.EqualTo(80L));
            Assert.That(gesture.DirectionToleranceDeg, Is.EqualTo(20L));
            Assert.That(gesture.MinFingerSpacingRefPx, Is.EqualTo(80L));
            Assert.That(gesture.MaxFingerSpacingRefPx, Is.EqualTo(360L));
        }

        private MultiTouchGestureMatchResult Match(
            IReadOnlyList<MultiTouchGestureSample> samples)
        {
            Assert.That(recognizer.TryMatch(samples, out MultiTouchGestureMatchResult match), Is.True);
            return match;
        }

        private static MultiTouchGestureSample Sample(
            int pointerId,
            float startX,
            float startY,
            float endX,
            float endY,
            double startTime,
            double endTime)
        {
            return new MultiTouchGestureSample(
                pointerId,
                new Vector2(startX, startY),
                new Vector2(endX, endY),
                startTime,
                endTime,
                0f);
        }
    }
}

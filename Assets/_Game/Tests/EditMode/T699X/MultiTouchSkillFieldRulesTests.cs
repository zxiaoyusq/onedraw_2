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
                ConfigIds.MultiTouchGestures.GestureThreeDownSlow,
                3,
                "Down",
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
        public void DownDefenseAndUpDamageUseTheRecognizedSwipeBand()
        {
            MultiTouchGestureMatchResult defense = Match(new[]
            {
                Sample(1, 300f, 700f, 300f, 400f, 1d, 1.5d),
                Sample(2, 500f, 700f, 500f, 400f, 1.04d, 1.54d),
            });
            GestureSpatialResult wall = GestureSpatialResult.FromMultiTouchSwipe(
                defense,
                GestureType.Square);

            Assert.That(wall.MinimumReferencePixels, Is.EqualTo(new Vector2(300f, 400f)));
            Assert.That(wall.MaximumReferencePixels, Is.EqualTo(new Vector2(500f, 700f)));
            Assert.That(wall.VertexCount, Is.EqualTo(4));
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
            GestureSpatialResult band = GestureSpatialResult.FromMultiTouchSwipe(
                damage,
                GestureType.Circle);
            Assert.That(band.VertexCount, Is.EqualTo(4));
            Assert.That(CircleFieldGeometry.ContainsTarget(band, new Vector2(420f, 500f), 0f), Is.True);
            Assert.That(CircleFieldGeometry.ContainsTarget(band, new Vector2(700f, 500f), 0f), Is.False);
            Assert.That(CircleFieldGeometry.ContainsTarget(band, new Vector2(700f, 500f), 180f), Is.True);

            using var fields = new PersistentFieldRuntime(config);
            Assert.That(fields.TryActivate(ConfigIds.PersistentFields.FieldSquareWall, wall), Is.True);
            Assert.That(fields.TryActivate(ConfigIds.PersistentFields.FieldCircleDamage, band), Is.True);
            Assert.That(fields.ActiveCount, Is.EqualTo(2));
        }

        [Test]
        public void ThreeFingerDownProducesTriangleSemanticWithoutCreatingAField()
        {
            MultiTouchGestureMatchResult slow = Match(new[]
            {
                Sample(21, 260f, 700f, 260f, 400f, 3d, 3.5d),
                Sample(22, 400f, 700f, 400f, 400f, 3.03d, 3.53d),
                Sample(23, 540f, 700f, 540f, 400f, 3.06d, 3.56d),
            });
            GestureSpatialResult triangle = GestureSpatialResult.FromMultiTouchSwipe(
                slow,
                GestureType.Triangle);

            Assert.That(slow.GestureId,
                Is.EqualTo(ConfigIds.MultiTouchGestures.GestureThreeDownSlow));
            Assert.That(slow.DurationSeconds, Is.EqualTo(0.56d).Within(0.000001d));
            Assert.That(triangle.VertexCount, Is.EqualTo(3));
            Assert.That(triangle.GetVertex(0), Is.EqualTo(new Vector2(400f, 700f)));
            Assert.That(triangle.GetVertex(1), Is.EqualTo(new Vector2(540f, 400f)));
            Assert.That(triangle.GetVertex(2), Is.EqualTo(new Vector2(260f, 400f)));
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
            Assert.That(gesture.MaxHorizontalDriftRefPx, Is.EqualTo(80L));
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

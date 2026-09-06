using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Presentation;
using OneStrokeDemon.Skills;
using OneStrokeDemon.Tests.EditMode.T230;
using UnityEngine;
using UnityEngine.UI;

namespace OneStrokeDemon.Tests.EditMode.T699Q
{
    /// <summary>验证圆阵查询/Tick、三技能独立CD和只读非阻塞HUD。</summary>
    [Category("T699Q")]
    public sealed class CircleFieldCooldownHudTests
    {
        private readonly List<GameObject> roots = new List<GameObject>();
        private GameplayConfigService config;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), RuntimeConfigTestFixture.Source);
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = 0; index < roots.Count; index++)
            {
                UnityEngine.Object.DestroyImmediate(roots[index]);
            }

            roots.Clear();
        }

        [Test]
        public void CircleQueryAndSchedulerHandleEnterLeavePauseAndReplacement()
        {
            GestureSpatialResult circle = CreateCircleSpatial(new Vector2(400f, 300f), 120f);
            Assert.That(CircleFieldGeometry.ContainsTarget(circle, new Vector2(530f, 300f), 12f), Is.True);
            Assert.That(CircleFieldGeometry.ContainsTarget(circle, new Vector2(540f, 300f), 12f), Is.False);

            var scheduler = new CircleFieldTickScheduler();
            Assert.That(scheduler.Advance(1L, 0f, 0.5f), Is.Zero, "暂停增量不得Tick");
            Assert.That(scheduler.Advance(1L, 0.49f, 0.5f), Is.Zero);
            Assert.That(scheduler.Advance(1L, 0.01f, 0.5f), Is.EqualTo(1));
            Assert.That(scheduler.Advance(1L, 1.1f, 0.5f), Is.EqualTo(2));
            Assert.That(scheduler.Advance(2L, 0.49f, 0.5f), Is.Zero, "同类替换必须重置旧节拍");
            Assert.That(scheduler.Advance(2L, 0.01f, 0.5f), Is.EqualTo(1));

            using var fields = new PersistentFieldRuntime(config);
            Assert.That(fields.TryActivate(ConfigIds.PersistentFields.FieldCircleDamage, circle), Is.True);
            Assert.That(fields.TryGetActive(GestureType.Circle, out PersistentFieldSnapshot snapshot), Is.True);
            Assert.That(snapshot.CircleDamage.TickDamage, Is.EqualTo(10L));
            Assert.That(snapshot.CircleDamage.TickIntervalSeconds, Is.EqualTo(0.5f));
            Assert.That(snapshot.CircleDamage.LineWidthReferencePixels, Is.EqualTo(12f));
            Assert.That(snapshot.ActivationId, Is.GreaterThan(0L));
        }

        [Test]
        public void ThreeGestureSkillsHaveIndependentCooldownsAndRejectedRetryDoesNotReset()
        {
            PlayerCombatController player = CreatePlayer();
            var world = new FakeFieldWorld();
            var skills = new SkillService(config, player);

            SkillActivationResult square = Activate(skills, world, ConfigIds.Skills.SkillSquareWall, GestureType.Square, 1d);
            SkillActivationResult circle = Activate(skills, world, ConfigIds.Skills.SkillCircleField, GestureType.Circle, 1.5d);
            SkillActivationResult triangle = Activate(skills, world, ConfigIds.Skills.SkillTriangleSlow, GestureType.Triangle, 2d);
            double squareUntil = square.CooldownUntil;
            SkillActivationResult rejected = Activate(skills, world, ConfigIds.Skills.SkillSquareWall, GestureType.Square, 3d);

            Assert.That(square.Succeeded, Is.True);
            Assert.That(circle.Succeeded, Is.True);
            Assert.That(triangle.Succeeded, Is.True);
            Assert.That(square.CooldownUntil, Is.EqualTo(11d));
            Assert.That(circle.CooldownUntil, Is.EqualTo(8.5d));
            Assert.That(triangle.CooldownUntil, Is.EqualTo(10d));
            Assert.That(rejected.Status, Is.EqualTo(SkillActivationStatus.CooldownActive));
            Assert.That(skills.GetCooldownUntil(ConfigIds.Skills.SkillSquareWall), Is.EqualTo(squareUntil));
            Assert.That(world.ActivatedFieldIds, Is.EqualTo(new[]
            {
                ConfigIds.PersistentFields.FieldSquareWall,
                ConfigIds.PersistentFields.FieldCircleDamage,
            }));
            Assert.That(player.Current.CurrentEnergy, Is.Zero);

            SkillCooldownSnapshot squareAtFive = skills.GetCooldownSnapshot(
                ConfigIds.Skills.SkillSquareWall,
                5d);
            SkillCooldownSnapshot circleAtFive = skills.GetCooldownSnapshot(
                ConfigIds.Skills.SkillCircleField,
                5d);
            Assert.That(squareAtFive.RemainingSeconds, Is.EqualTo(6d));
            Assert.That(circleAtFive.RemainingSeconds, Is.EqualTo(3.5d));
            Assert.That(skills.GetCooldownSnapshot(ConfigIds.Skills.SkillSquareWall, 11d).IsReady, Is.True);

            world.ShouldActivateField = false;
            SkillActivationResult failed = Activate(
                skills,
                world,
                ConfigIds.Skills.SkillCircleField,
                GestureType.Circle,
                8.5d);
            Assert.That(failed.Status, Is.EqualTo(SkillActivationStatus.EffectFailed));
            Assert.That(skills.GetCooldownUntil(ConfigIds.Skills.SkillCircleField), Is.EqualTo(8.5d),
                "场域效果未成功落地时不得开始新一轮冷却");
        }

        [Test]
        public void HudShowsReadyCoolingRejectedAndCompletedWithoutRaycastTargets()
        {
            PlayerCombatController player = CreatePlayer();
            var world = new FakeFieldWorld();
            var skills = new SkillService(config, player);
            var canvasRoot = new GameObject("T699Q HUD Root", typeof(RectTransform));
            roots.Add(canvasRoot);
            using GestureCooldownHudRuntime hud = GestureCooldownHudRuntime.Create(
                config,
                skills,
                BattleHudLanguage.ZhCN,
                canvasRoot.transform);
            hud.Advance(0d);

            Assert.That(hud.Cards.Count, Is.EqualTo(3));
            Assert.That(hud.Snapshots.Count, Is.EqualTo(3));
            Assert.That(hud.Snapshots[0].GestureType, Is.EqualTo(GestureType.Triangle));
            Assert.That(hud.Snapshots[1].GestureType, Is.EqualTo(GestureType.Square));
            Assert.That(hud.Snapshots[2].GestureType, Is.EqualTo(GestureType.Circle));
            Assert.That(hud.Cards[0].Shape.GestureType, Is.EqualTo(OneStrokeDemon.Levels.TutorialGestureType.TwoFingerPinchIn));
            Assert.That(hud.Cards[1].Shape.GestureType, Is.EqualTo(OneStrokeDemon.Levels.TutorialGestureType.TwoFingerDown));
            Assert.That(hud.Cards[2].Shape.GestureType, Is.EqualTo(OneStrokeDemon.Levels.TutorialGestureType.TwoFingerUp));
            Assert.That(hud.Snapshots[0].DisplayName, Is.EqualTo("双指合拢减速"));
            Assert.That(hud.Snapshots[1].DisplayName, Is.EqualTo("双指下滑防御"));
            Assert.That(hud.Snapshots[2].DisplayName, Is.EqualTo("双指上滑伤害"));
            Assert.That(hud.Snapshots[0].Status, Is.EqualTo(GestureCooldownCardStatus.Ready));
            Assert.That(hud.Root.GetComponentsInChildren<Button>(true), Is.Empty);
            foreach (Graphic graphic in hud.Root.GetComponentsInChildren<Graphic>(true))
            {
                Assert.That(graphic.raycastTarget, Is.False, graphic.name);
            }

            SkillActivationResult activated = Activate(
                skills,
                world,
                ConfigIds.Skills.SkillCircleField,
                GestureType.Circle,
                1d);
            hud.NotifyActivation(activated, 1d);
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Cooling));
            Assert.That(hud.Snapshots[2].Cooldown.RemainingSeconds, Is.EqualTo(7d));

            SkillActivationResult rejected = Activate(
                skills,
                world,
                ConfigIds.Skills.SkillCircleField,
                GestureType.Circle,
                2d);
            hud.NotifyActivation(rejected, 2d);
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Rejected));
            hud.Advance(2d);
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Rejected),
                "玩法时间冻结时拒绝反馈不得消耗");

            hud.Advance(8d);
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Completed));
            hud.Advance(8.5d);
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Ready));
        }

        private PlayerCombatController CreatePlayer()
        {
            var root = new GameObject("T699Q Player");
            roots.Add(root);
            PlayerCombatController player = root.AddComponent<PlayerCombatController>();
            player.Initialize(config, ConfigIds.Players.PlayerMoyan);
            return player;
        }

        private static SkillActivationResult Activate(
            SkillService skills,
            FakeFieldWorld world,
            string skillId,
            GestureType gestureType,
            double timestamp)
        {
            return skills.TryActivate(
                new SkillActivationRequest(
                    skillId,
                    SkillTriggerTypes.Gesture,
                    gestureType.ToString(),
                    gestureIsValid: true,
                    inputElapsedSeconds: 1d,
                    timestamp),
                new SkillEffectContext(world, timestamp));
        }

        private GestureSpatialResult CreateCircleSpatial(Vector2 center, float radius)
        {
            const int segments = 32;
            var points = new Vector2[segments + 1];
            for (int index = 0; index <= segments; index++)
            {
                float angle = index * Mathf.PI * 2f / segments;
                points[index] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }

            points[segments] = points[0];
            var sampler = new StrokeSampler(new StrokeSamplingSettings(0.001f, 100000f, 256));
            sampler.Begin(69901, points[0], 0d);
            for (int index = 1; index < points.Length - 1; index++)
            {
                sampler.AddPoint(points[index], index * 0.02d);
            }

            StrokeData stroke = sampler.End(points[points.Length - 1], segments * 0.02d);
            StrokeGeometryData geometry = StrokeGeometry.Process(stroke, new StrokeGeometrySettings(0f, 256));
            var classifier = new GestureClassifier(GestureRuleSetFactory.FromConfig(config));
            GestureMatchResult match = classifier.Classify(geometry);
            Assert.That(match.GestureType, Is.EqualTo(GestureType.Circle));
            return match.SpatialResult;
        }

        private sealed class FakeFieldWorld : ISkillEffectWorld, IPersistentFieldEffectWorld
        {
            private static readonly IReadOnlyList<ISkillEffectTarget> NoTargets =
                Array.Empty<ISkillEffectTarget>();

            public List<string> ActivatedFieldIds { get; } = new List<string>();
            public bool ShouldActivateField { get; set; } = true;
            public IReadOnlyList<ISkillEffectTarget> Targets => NoTargets;
            public ISkillEffectTarget PrimaryTarget => null;
            public int RepeatLastStroke(float damageMultiplier, float delaySeconds, string sourceId, double timestamp) => 0;
            public int SetTimeScale(float scale, float durationSeconds, string sourceId, double timestamp) => 1;
            public int SetNextStrokeDamageMultiplier(float multiplier, string sourceId, double timestamp) => 1;
            public int ClearHostileProjectiles(string sourceId, double timestamp) => 0;
            public void PlayVfx(string vfxKey, IReadOnlyList<ISkillEffectTarget> targets, string sourceId, double timestamp) { }
            public void PlayAudio(string audioKey, string sourceId, double timestamp) { }

            public int ActivatePersistentField(string fieldId, string sourceId, double timestamp)
            {
                if (ShouldActivateField)
                {
                    ActivatedFieldIds.Add(fieldId);
                    return 1;
                }

                return 0;
            }
        }
    }
}

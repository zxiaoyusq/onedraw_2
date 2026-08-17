using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using OneStrokeDemon.Bootstrap;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699O
{
    [Category("T699O")]
    public sealed class PersistentFieldLifecyclePlayModeTests : InputTestFixture
    {
        [SetUp]
        public override void Setup()
        {
            GameplayConfigRuntime.ResetForTests();
            AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests();
            BattleLaunchContext.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
            base.Setup();
        }

        [TearDown]
        public override void TearDown()
        {
            BattleLaunchContext.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
            PointerInputRuntime.ResetForTests();
            AssetRegistryRuntime.ResetForTests();
            GameplayConfigRuntime.ResetForTests();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator ReplacementPauseRecycleAndRestartRemainLeakFreeAcrossFrames()
        {
            var config = new GameplayConfigService();
            config.Load(
                File.ReadAllText(Path.Combine(
                    Application.dataPath,
                    "_Game/Config/Generated/gameplay_config.json")),
                "test:T699O-playmode");
            var classifier = new GestureClassifier(GestureRuleSetFactory.FromConfig(config));
            GestureMatchResult square = classifier.Classify(CreateGeometry(new[]
            {
                new Vector2(100f, 100f),
                new Vector2(420f, 100f),
                new Vector2(420f, 300f),
                new Vector2(100f, 300f),
                new Vector2(102f, 102f),
            }));
            using var runtime = new PersistentFieldRuntime(config);

            Assert.That(runtime.TryActivate(GestureType.Square, square.SpatialResult), Is.True);
            yield return null;
            runtime.Advance(0f);
            Assert.That(runtime.ActiveCount, Is.EqualTo(1));

            Assert.That(runtime.TryActivate(GestureType.Square, square.SpatialResult), Is.True);
            Assert.That(runtime.ActiveCount, Is.EqualTo(1));
            yield return null;
            runtime.Advance(6f);
            Assert.That(runtime.GetPoolSnapshot().ActiveCount, Is.Zero);

            runtime.TryActivate(GestureType.Square, square.SpatialResult);
            yield return null;
            Assert.That(runtime.Restart().ReleasedCount, Is.EqualTo(1));
            Assert.That(runtime.GetPoolSnapshot().ActiveCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ProductionTwoFingerUpSwipeCreatesConfiguredDamageField()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            IConfigProvider config = GameplayConfigRuntime.Current;
            var results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);

            MainMenuCompositionRoot menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(menu, Is.Not.Null);
            menu.View.StartButton.onClick.Invoke();
            FindChoice(menu.View, ConfigIds.Levels.Lv001Tutorial).Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);

            BattleCompositionRoot battleRoot = Object.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(battleRoot, Is.Not.Null);
            ProductionBattleSession session = battleRoot.CurrentSession;
            yield return WaitForPlaying(session);

            int strokesBefore = session.CompletedStrokeCount;
            Vector2 center = new Vector2(Screen.width * 0.55f, Screen.height * 0.52f);
            float radius = Mathf.Min(Screen.width, Screen.height) * 0.18f;
            yield return SwipeTwoUp(center, radius);

            Assert.That(session.CompletedStrokeCount, Is.EqualTo(strokesBefore),
                "多指技能输入不得计入普通单笔笔迹。");
            Assert.That(
                session.TryGetPersistentField(
                    GestureType.Circle,
                    out PersistentFieldSnapshot field),
                Is.True,
                "生产普通战斗必须把双指上滑识别为持续伤害带。");
            Assert.That(field.FieldId, Is.EqualTo(ConfigIds.PersistentFields.FieldCircleDamage));
            Assert.That(field.SpatialResult.GestureType, Is.EqualTo(GestureType.Circle));
            Assert.That(field.SpatialResult.VertexCount, Is.EqualTo(4));
            Assert.That(field.SpatialResult.RadiusReferencePixels, Is.GreaterThan(100f));
            Assert.That(field.RemainingSeconds, Is.GreaterThan(0f));
        }

        private IEnumerator SwipeTwoUp(Vector2 center, float radius)
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            float halfSpacing = radius * 0.4f;
            var starts = new[]
            {
                center + new Vector2(-halfSpacing, -radius),
                center + new Vector2(halfSpacing, -radius),
            };
            var ends = new[]
            {
                center + new Vector2(-halfSpacing, radius),
                center + new Vector2(halfSpacing, radius),
            };
            BeginTouch(6990, starts[0], queueEventOnly: true, screen: touchscreen);
            BeginTouch(6991, starts[1], queueEventOnly: true, screen: touchscreen);
            yield return null;
            for (int sample = 1; sample <= 4; sample++)
            {
                MoveTouch(6990, Vector2.Lerp(starts[0], ends[0], sample / 4f),
                    queueEventOnly: true, screen: touchscreen);
                MoveTouch(6991, Vector2.Lerp(starts[1], ends[1], sample / 4f),
                    queueEventOnly: true, screen: touchscreen);
                yield return null;
            }

            EndTouch(6990, ends[0], queueEventOnly: true, screen: touchscreen);
            EndTouch(6991, ends[1], queueEventOnly: true, screen: touchscreen);
            yield return null;
            InputSystem.RemoveDevice(touchscreen);
        }

        private static StrokeGeometryData CreateGeometry(Vector2[] points)
        {
            var sampler = new StrokeSampler(new StrokeSamplingSettings(0.001f, 100000f, 256));
            sampler.Begin(6991, points[0], 0d);
            for (int index = 1; index < points.Length - 1; index++)
            {
                sampler.AddPoint(points[index], index * 0.05d);
            }

            StrokeData stroke = sampler.End(points[points.Length - 1], (points.Length - 1) * 0.05d);
            return StrokeGeometry.Process(stroke, new StrokeGeometrySettings(0f, 256));
        }

        private static MainMenuLevelChoice FindChoice(MainMenuView view, string levelId)
        {
            for (int index = 0; index < view.LevelChoices.Count; index++)
            {
                MainMenuLevelChoice choice = view.LevelChoices[index];
                if (string.Equals(choice.LevelId, levelId, StringComparison.Ordinal))
                {
                    return choice;
                }
            }

            Assert.Fail($"Missing configured level choice '{levelId}'.");
            return null;
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (!string.Equals(
                       SceneManager.GetActiveScene().name,
                       sceneName,
                       StringComparison.Ordinal) &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName));
        }

        private static IEnumerator WaitForPlaying(ProductionBattleSession session)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (session.FlowState != BattleFlowState.Playing &&
                   Time.realtimeSinceStartup < deadline)
            {
                session.SetApplicationPaused(false);
                session.SetApplicationFocus(true);
                yield return null;
            }

            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
        }
    }
}

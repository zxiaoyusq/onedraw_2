using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Bootstrap;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699U
{
    /// <summary>从Bootstrap生产入口验证三种特殊形状教学均显示对应画线并在完成后隐藏。</summary>
    [Category("T699U")]
    public sealed class TutorialShapeGuideProductionPlayModeTests
    {
        [SetUp]
        public void SetUp()
        {
            GameplayConfigRuntime.ResetForTests();
            AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests();
            BattleLaunchContext.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
        }

        [TearDown]
        public void TearDown()
        {
            BattleLaunchContext.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
            PointerInputRuntime.ResetForTests();
            AssetRegistryRuntime.ResetForTests();
            GameplayConfigRuntime.ResetForTests();
        }

        [UnityTest]
        public IEnumerator BootstrapTutorialShowsTriangleSquareAndCircleGuides()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            MainMenuCompositionRoot menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(menu, Is.Not.Null);
            menu.View.StartButton.onClick.Invoke();
            FindChoice(menu.View, ConfigIds.Levels.Lv001Tutorial).Button.onClick.Invoke();

            yield return WaitForScene(SceneNames.Battle);
            BattleCompositionRoot battle = Object.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(battle, Is.Not.Null);
            ProductionBattleSession session = battle.CurrentSession;
            Assert.That(session, Is.Not.Null);
            yield return WaitForPlaying(session);
            TutorialLevelCoordinator tutorial = GetPrivateField<TutorialLevelCoordinator>(
                session,
                "tutorial");

            yield return CompleteCurrentStep(
                session,
                tutorial,
                1,
                new TutorialGameplayEvent(TutorialEventType.ValidStroke));
            yield return CompleteCurrentStep(
                session,
                tutorial,
                2,
                new TutorialGameplayEvent(
                    TutorialEventType.ValidStroke,
                    1L,
                    TutorialGestureType.Charged));

            yield return VerifyAndCompleteShapeStep(
                session,
                tutorial,
                3,
                TutorialGestureType.Triangle,
                new TutorialGameplayEvent(
                    TutorialEventType.SkillActivated,
                    1L,
                    TutorialGestureType.Triangle),
                "tutorial-triangle.png");
            yield return VerifyAndCompleteShapeStep(
                session,
                tutorial,
                4,
                TutorialGestureType.Square,
                new TutorialGameplayEvent(
                    TutorialEventType.SquareWallBlocked,
                    1L,
                    TutorialGestureType.Square),
                "tutorial-square.png");
            yield return VerifyAndCompleteShapeStep(
                session,
                tutorial,
                5,
                TutorialGestureType.Circle,
                new TutorialGameplayEvent(
                    TutorialEventType.SkillActivated,
                    1L,
                    TutorialGestureType.Circle),
                "tutorial-circle.png");

            Assert.That(session.TutorialView.OverlayVisible, Is.False);
            Assert.That(
                session.TutorialView.GestureGraphic.GestureType,
                Is.EqualTo(TutorialGestureType.None));
        }

        private static IEnumerator VerifyAndCompleteShapeStep(
            ProductionBattleSession session,
            TutorialLevelCoordinator tutorial,
            int order,
            TutorialGestureType expectedGesture,
            TutorialGameplayEvent completion,
            string screenshotName)
        {
            yield return WaitForStep(session, tutorial, order);
            TutorialOverlayView view = session.TutorialView;
            Assert.That(view, Is.Not.Null);
            Assert.That(view.OverlayVisible, Is.True);
            Assert.That(view.GestureGraphic.GestureType, Is.EqualTo(expectedGesture));
            Canvas.ForceUpdateCanvases();
            Assert.That(view.GestureGraphic.canvasRenderer.absoluteDepth, Is.GreaterThanOrEqualTo(0));

            string screenshotDirectory = Environment.GetEnvironmentVariable(
                "ONEDRAW_T699U_SCREENSHOT_DIR");
            if (!string.IsNullOrWhiteSpace(screenshotDirectory))
            {
                Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null));
                CaptureHud(session.HudView, Path.Combine(screenshotDirectory, screenshotName));
            }

            session.Advance(0.6f);
            TutorialUpdateReport report = tutorial.NotifyGameplayEvent(completion);
            Assert.That(report.EventAccepted, Is.True, $"tutorial step {order}");
            ReleaseEveryEnemy(session);
            session.Advance(0.6f);
            yield return null;
            Assert.That(view.OverlayVisible, Is.False);
            Assert.That(view.GestureGraphic.GestureType, Is.EqualTo(TutorialGestureType.None));
        }

        private static IEnumerator CompleteCurrentStep(
            ProductionBattleSession session,
            TutorialLevelCoordinator tutorial,
            int order,
            TutorialGameplayEvent completion)
        {
            yield return WaitForStep(session, tutorial, order);
            session.Advance(0.6f);
            TutorialUpdateReport report = tutorial.NotifyGameplayEvent(completion);
            Assert.That(report.EventAccepted, Is.True, $"tutorial step {order}");
            ReleaseEveryEnemy(session);
            session.Advance(0.6f);
            yield return null;
        }

        private static IEnumerator WaitForStep(
            ProductionBattleSession session,
            TutorialLevelCoordinator tutorial,
            int order)
        {
            float deadline = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < deadline &&
                   (tutorial.Tutorial.State != TutorialSequenceState.Active ||
                    tutorial.Tutorial.CurrentStep.Order != order))
            {
                session.Advance(0.1f);
                yield return null;
            }

            Assert.That(tutorial.Tutorial.State, Is.EqualTo(TutorialSequenceState.Active));
            Assert.That(tutorial.Tutorial.CurrentStep.Order, Is.EqualTo(order));
        }

        private static void ReleaseEveryEnemy(ProductionBattleSession session)
        {
            object world = GetPrivateField<object>(session, "world");
            var active = GetPrivateField<IDictionary>(world, "active");
            var ids = new List<long>(active.Count);
            foreach (object key in active.Keys)
            {
                ids.Add((long)key);
            }

            MethodInfo release = typeof(ProductionBattleSession).GetMethod(
                "NotifyEnemyDefeated",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(release, Is.Not.Null);
            for (int index = 0; index < ids.Count; index += 1)
            {
                release.Invoke(session, new object[] { ids[index] });
            }
        }

        private static void CaptureHud(BattleHudView view, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Canvas canvas = view.GetComponent<Canvas>();
            var cameraObject = new GameObject("T699U Screenshot Camera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(8, 16, 29, 255);
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            target.Create();
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0f, 0f, 1920f, 1080f), 0, 0);
            image.Apply(false);
            File.WriteAllBytes(path, image.EncodeToPNG());
            RenderTexture.active = previous;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(cameraObject);
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(10_000));
        }

        private static MainMenuLevelChoice FindChoice(MainMenuView view, string levelId)
        {
            for (int index = 0; index < view.LevelChoices.Count; index += 1)
            {
                if (string.Equals(view.LevelChoices[index].LevelId, levelId, StringComparison.Ordinal))
                {
                    return view.LevelChoices[index];
                }
            }

            Assert.Fail($"Missing menu level choice '{levelId}'.");
            return null;
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != sceneName &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName));
            yield return null;
        }

        private static IEnumerator WaitForPlaying(ProductionBattleSession session)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (session.FlowState != BattleFlowState.Playing &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
        }

        private static T GetPrivateField<T>(object owner, string fieldName)
        {
            FieldInfo field = owner.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            object value = field.GetValue(owner);
            Assert.That(value, Is.Not.Null, fieldName);
            return (T)value;
        }
    }
}

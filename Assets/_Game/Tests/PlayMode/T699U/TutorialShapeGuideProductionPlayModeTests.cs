using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Bootstrap;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699U
{
    /// <summary>从Bootstrap验证双指教学由实际Touch完成，图标、文案和生命周期一致。</summary>
    [Category("T699U")]
    [Category("T699Y")]
    public sealed class TutorialShapeGuideProductionPlayModeTests : InputTestFixture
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
        public IEnumerator BootstrapTutorialTeachesRealTwoFingerGesturesAndCleansGuides()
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
            GetPrivateField<MonoBehaviour>(session, "driver").enabled = false;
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
                TutorialGestureType.TwoFingerPinchIn,
                new TutorialGameplayEvent(
                    TutorialEventType.SkillActivated,
                    1L,
                    TutorialGestureType.TwoFingerPinchIn),
                "tutorial-pinch-in.png");
            yield return VerifyAndCompleteShapeStep(
                session,
                tutorial,
                4,
                TutorialGestureType.TwoFingerDown,
                new TutorialGameplayEvent(
                    TutorialEventType.SquareWallBlocked,
                    1L,
                    TutorialGestureType.TwoFingerDown),
                "tutorial-two-down.png");
            yield return VerifyAndCompleteShapeStep(
                session,
                tutorial,
                5,
                TutorialGestureType.TwoFingerUp,
                new TutorialGameplayEvent(
                    TutorialEventType.SkillActivated,
                    1L,
                    TutorialGestureType.TwoFingerUp),
                "tutorial-two-up.png");

            Assert.That(session.TutorialView.OverlayVisible, Is.False);
            Assert.That(
                session.TutorialView.GestureGraphic.GestureType,
                Is.EqualTo(TutorialGestureType.None));
        }

        private IEnumerator VerifyAndCompleteShapeStep(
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
                "ONEDRAW_T699Y_SCREENSHOT_DIR");
            if (!string.IsNullOrWhiteSpace(screenshotDirectory))
            {
                Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null));
                CaptureHud(session.HudView, Path.Combine(screenshotDirectory, screenshotName));
            }

            session.Advance(0.6f);
            Assert.That(view.LastRendered.Prompt, Does.Contain("两根手指"));
            // 旧形状事件不能完成新教学；成功必须来自生产输入链路。
            TutorialGestureType legacy = order == 3 ? TutorialGestureType.Triangle :
                order == 4 ? TutorialGestureType.Square : TutorialGestureType.Circle;
            Assert.That(tutorial.NotifyGameplayEvent(new TutorialGameplayEvent(
                completion.EventType, gestureType: legacy)).EventAccepted, Is.False);
            yield return PerformMultiTouch(session, expectedGesture);
            for (int step = 0; step < 100 && tutorial.Tutorial.State == TutorialSequenceState.Active; step++)
            {
                session.Advance(0.05f);
                yield return null;
            }
            Assert.That(tutorial.Tutorial.State, Is.EqualTo(TutorialSequenceState.WaitingForTrigger),
                $"Actual multi-touch must complete tutorial step {order}.");
            ReleaseEveryEnemy(session);
            session.Advance(0.6f);
            yield return null;
            Assert.That(view.OverlayVisible, Is.False);
            Assert.That(view.GestureGraphic.GestureType, Is.EqualTo(TutorialGestureType.None));

            view.ReviewButton.onClick.Invoke();
            Assert.That(view.GestureGraphic.GestureType, Is.EqualTo(expectedGesture));
            view.ReviewButton.onClick.Invoke();
            Assert.That(view.GestureGraphic.GestureType, Is.EqualTo(TutorialGestureType.None));
        }

        private IEnumerator PerformMultiTouch(ProductionBattleSession session, TutorialGestureType gesture)
        {
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            Vector2 center = new Vector2(Screen.width * 0.62f, Screen.height * 0.55f);
            bool pinch = gesture == TutorialGestureType.TwoFingerPinchIn;
            bool down = gesture == TutorialGestureType.TwoFingerDown;
            if (down)
            {
                // 教学在幽灵出生时触发，但出生点允许在屏外。先等它进入可操作区域再在其前方画墙。
                foreach (EnemyController enemy in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                {
                    for (int step = 0; step < 100 &&
                        Camera.main.WorldToScreenPoint(enemy.transform.position).x > Screen.width * 0.78f; step++)
                    {
                        session.Advance(0.1f);
                        yield return null;
                    }
                    Vector3 world = enemy.transform.parent.TransformPoint(enemy.transform.localPosition + Vector3.left * 80f);
                    center = Camera.main.WorldToScreenPoint(world);
                    break;
                }
                center.y = Mathf.Clamp(center.y, Screen.height * 0.4f, Screen.height * 0.65f);
            }
            Vector2[] starts = new Vector2[2];
            Vector2[] ends = new Vector2[2];
            for (int finger = 0; finger < 2; finger++)
            {
                float side = finger == 0 ? -1f : 1f;
                starts[finger] = center + (pinch
                    ? Vector2.right * (side * Screen.width * 0.18f)
                    : new Vector2(side * Screen.width * 0.06f, (down ? 1f : -1f) * Screen.height * 0.20f));
                ends[finger] = center + (pinch
                    ? Vector2.right * (side * Screen.width * 0.005f)
                    : new Vector2(side * Screen.width * 0.06f, (down ? -1f : 1f) * Screen.height * 0.20f));
                BeginTouch(301 + finger, starts[finger], queueEventOnly: true, screen: screen);
            }
            yield return null;
            for (int step = 1; step <= 5; step++)
            {
                for (int finger = 0; finger < 2; finger++)
                    MoveTouch(301 + finger, Vector2.Lerp(starts[finger], ends[finger], step / 5f), queueEventOnly: true, screen: screen);
                yield return null;
            }
            for (int finger = 0; finger < 2; finger++)
                EndTouch(301 + finger, ends[finger], queueEventOnly: true, screen: screen);
            yield return null;
            if (down) Assert.That(session.SquareWallView.IsVisible, Is.True, "Actual tutorial swipe must create a wall.");
            InputSystem.RemoveDevice(screen);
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

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Bootstrap;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699T
{
    /// <summary>验证Bootstrap开始的最终两关路径、七步教学、无尽死亡纪录和三次真实重开。</summary>
    [Category("T699T")]
    public sealed class TutorialEndlessProductionPlayModeTests : InputTestFixture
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
        public IEnumerator BootstrapTutorialUnlocksEndlessDeathRecordsAndThreeRestartsDoNotLeak()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            MainMenuCompositionRoot menu = FindMenu();
            menu.View.StartButton.onClick.Invoke();
            Assert.That(menu.View.LevelChoices, Has.Count.EqualTo(2));
            Assert.That(FindChoice(menu.View, ConfigIds.Levels.Lv001Tutorial).Button.interactable, Is.True);
            Assert.That(FindChoice(menu.View, ConfigIds.Levels.Lv002Endless).Button.interactable, Is.False);

            FindChoice(menu.View, ConfigIds.Levels.Lv001Tutorial).Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            BattleCompositionRoot battleRoot = FindBattle();
            ProductionBattleSession tutorialSession = battleRoot.CurrentSession;
            yield return WaitForPlaying(tutorialSession);
            TutorialLevelCoordinator tutorial = GetPrivateField<TutorialLevelCoordinator>(
                tutorialSession,
                "tutorial");

            yield return CompleteStep(tutorialSession, tutorial, 1,
                new TutorialGameplayEvent(TutorialEventType.ValidStroke));
            yield return CompleteStep(tutorialSession, tutorial, 2,
                new TutorialGameplayEvent(
                    TutorialEventType.ValidStroke,
                    1L,
                    TutorialGestureType.Charged));
            yield return CompleteStep(tutorialSession, tutorial, 3,
                new TutorialGameplayEvent(
                    TutorialEventType.SkillActivated,
                    1L,
                    TutorialGestureType.TwoFingerPinchIn));
            yield return CompleteStep(tutorialSession, tutorial, 4,
                new TutorialGameplayEvent(
                    TutorialEventType.SquareWallBlocked,
                    1L,
                    TutorialGestureType.TwoFingerDown));
            yield return CompleteStep(tutorialSession, tutorial, 5,
                new TutorialGameplayEvent(
                    TutorialEventType.SkillActivated,
                    1L,
                    TutorialGestureType.TwoFingerUp));
            yield return CompleteStep(tutorialSession, tutorial, 6,
                new TutorialGameplayEvent(TutorialEventType.BombExpired),
                removeWithoutDefeat: true);
            yield return CompleteStep(tutorialSession, tutorial, 7,
                new TutorialGameplayEvent(TutorialEventType.StrokeHitCount, 3L));

            float tutorialDeadline = Time.realtimeSinceStartup + 5f;
            while (tutorialSession.Receipt == null && Time.realtimeSinceStartup < tutorialDeadline)
            {
                tutorialSession.Advance(0.25f);
                yield return null;
            }

            Assert.That(tutorial.Tutorial.State, Is.EqualTo(TutorialSequenceState.Completed));
            Assert.That(tutorialSession.Receipt, Is.Not.Null);
            Assert.That(tutorialSession.Receipt.Settlement, Is.EqualTo(BattleSettlement.Victory));
            Assert.That(tutorialSession.Receipt.CanGoNext, Is.True);
            Assert.That(tutorialSession.Receipt.Progress.IsLevelUnlocked(
                ConfigIds.Levels.Lv002Endless), Is.True);
            tutorialSession.HudView.MainMenuButton.onClick.Invoke();

            yield return WaitForScene(SceneNames.MainMenu);
            menu = FindMenu();
            menu.View.StartButton.onClick.Invoke();
            MainMenuLevelChoice endlessChoice = FindChoice(
                menu.View,
                ConfigIds.Levels.Lv002Endless);
            Assert.That(endlessChoice.Button.interactable, Is.True);
            Assert.That(endlessChoice.Button.GetComponentInChildren<TMP_Text>().text,
                Does.Contain("最佳 0.0 秒"));
            endlessChoice.Button.onClick.Invoke();

            yield return WaitForScene(SceneNames.Battle);
            battleRoot = FindBattle();
            ProductionBattleSession endless = battleRoot.CurrentSession;
            yield return WaitForPlaying(endless);
            Assert.That(endless.LevelMode, Is.EqualTo(LevelMode.Endless));

            yield return SwipeTwoDown();
            Assert.That(endless.TryGetPersistentField(
                GestureType.Square,
                out PersistentFieldSnapshot wall), Is.True);
            Assert.That(wall.CurrentDurability, Is.GreaterThan(0L));
            string screenshotPath = Environment.GetEnvironmentVariable("ONEDRAW_T699T_SCREENSHOT");
            if (!string.IsNullOrWhiteSpace(screenshotPath))
            {
                Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null));
                CaptureHud(endless.HudView, GestureScreenshotPath(screenshotPath));
            }

            endless.Advance(12.35f);
            // 固定开场近战可能刚造成接触伤害；等待真实无敌窗口结束后再注入本项所需的结算事件。
            ReleaseEveryEnemy(endless, removeWithoutDefeat: true);
            double damageReadyAt = endless.GameplayTimestamp + GameplayConfigRuntime.Current.GetPlayer(ConfigIds.Players.PlayerMoyan).HitInvulnSec + .01;
            // 受击顿帧消耗未缩放时间，不能把Advance参数直接当成已推进的玩法时间。
            for(int step=0;step<100&&endless.GameplayTimestamp<damageReadyAt;step++)endless.Advance(.05f);
            var fatal = endless.Player.ApplyDamage(
                endless.Player.Current.CurrentHp,
                endless.GameplayTimestamp,
                "T699T_forced_endless_death");
            Assert.That(fatal.DeathTriggered, Is.True, fatal.Status.ToString());
            endless.Advance(0f);
            Assert.That(endless.Receipt, Is.Not.Null);
            Assert.That(endless.Receipt.Settlement, Is.EqualTo(BattleSettlement.Defeat));
            Assert.That(endless.Receipt.EndlessRun.IsValid, Is.True);
            Assert.That(endless.Receipt.EndlessRun.BestSurvivalMilliseconds, Is.GreaterThan(12000L));
            Assert.That(endless.Receipt.EndlessRun.HighestStageOrder, Is.EqualTo(1));
            Assert.That(endless.HudView.LastRendered.ResultTitle, Is.EqualTo("本局结束"));
            Assert.That(endless.HudView.LastRendered.StarsLabel, Is.EqualTo("生存时间"));
            Assert.That(endless.HudView.LastRendered.RewardsLabel, Is.EqualTo("最佳纪录"));
            Assert.That(endless.HudView.LastRendered.NextLevelVisible, Is.False);
            Assert.That(endless.GestureCooldownHud.Root.gameObject.activeSelf, Is.False);
            if (!string.IsNullOrWhiteSpace(screenshotPath))
            {
                // 让本帧中回收的世界场域完成Destroy，再截取真实结算层。
                yield return null;
                CaptureHud(endless.HudView, screenshotPath, includeWorld: false);
                Assert.That(new FileInfo(screenshotPath).Length, Is.GreaterThan(10000));
            }

            uint generation = battleRoot.SessionGeneration;
            for (int restart = 0; restart < 3; restart += 1)
            {
                ProductionBattleSession previous = battleRoot.CurrentSession;
                previous.Restart();
                yield return null;
                ProductionBattleSession restarted = battleRoot.CurrentSession;
                Assert.That(previous.IsDisposed, Is.True, $"restart {restart + 1}");
                Assert.That(restarted, Is.Not.SameAs(previous));
                Assert.That(restarted.EnemyPoolSnapshot.ActiveCount, Is.Zero);
                Assert.That(restarted.ProjectilePoolSnapshot.ActiveCount, Is.Zero);
                Assert.That(restarted.ActivePersistentFieldCount, Is.Zero);
            }

            Assert.That(battleRoot.SessionGeneration, Is.EqualTo(generation + 3U));
            battleRoot.CurrentSession.ReturnToMainMenu();
            yield return WaitForScene(SceneNames.MainMenu);
            menu = FindMenu();
            menu.View.StartButton.onClick.Invoke();
            string recordLabel = FindChoice(menu.View, ConfigIds.Levels.Lv002Endless)
                .Button.GetComponentInChildren<TMP_Text>().text;
            Assert.That(recordLabel, Does.Contain("最佳 "));
            Assert.That(recordLabel, Does.Contain("第 1 阶"));
        }

        private static IEnumerator CompleteStep(
            ProductionBattleSession session,
            TutorialLevelCoordinator tutorial,
            int order,
            TutorialGameplayEvent completion,
            bool removeWithoutDefeat = false)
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
            session.Advance(0.6f);
            TutorialUpdateReport update = tutorial.NotifyGameplayEvent(completion);
            Assert.That(update.EventAccepted, Is.True, $"tutorial step {order}");
            ReleaseEveryEnemy(session, removeWithoutDefeat);
            session.Advance(0.6f);
            yield return null;
        }

        private static void ReleaseEveryEnemy(
            ProductionBattleSession session,
            bool removeWithoutDefeat)
        {
            object world = GetPrivateField<object>(session, "world");
            var active = GetPrivateField<IDictionary>(world, "active");
            var ids = new List<long>(active.Count);
            foreach (object key in active.Keys)
            {
                ids.Add((long)key);
            }

            MethodInfo release = typeof(ProductionBattleSession).GetMethod(
                removeWithoutDefeat ? "NotifyEnemyRemoved" : "NotifyEnemyDefeated",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(release, Is.Not.Null);
            for (int index = 0; index < ids.Count; index += 1)
            {
                release.Invoke(session, new object[] { ids[index] });
            }
        }

        private IEnumerator SwipeTwoDown()
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            Vector2[] starts =
            {
                new Vector2(Screen.width * 0.54f, Screen.height * 0.64f),
                new Vector2(Screen.width * 0.70f, Screen.height * 0.64f),
            };
            Vector2[] ends =
            {
                new Vector2(Screen.width * 0.54f, Screen.height * 0.30f),
                new Vector2(Screen.width * 0.70f, Screen.height * 0.30f),
            };
            BeginTouch(6990, starts[0], queueEventOnly: true, screen: touchscreen);
            BeginTouch(6991, starts[1], queueEventOnly: true, screen: touchscreen);
            yield return null;
            for (int sample = 1; sample <= 4; sample += 1)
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

        private static string GestureScreenshotPath(string resultPath)
        {
            string directory = Path.GetDirectoryName(resultPath);
            string name = Path.GetFileNameWithoutExtension(resultPath);
            return Path.Combine(directory, name + "-gesture.png");
        }

        private static void CaptureHud(
            OneStrokeDemon.Presentation.BattleHudView view,
            string path,
            bool includeWorld = true)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Canvas canvas = view.GetComponent<Canvas>();
            var cameraObject = new GameObject("T699T Screenshot Camera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(8, 16, 29, 255);
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            Transform[] hudTransforms = view.GetComponentsInChildren<Transform>(includeInactive: true);
            var originalLayers = new int[hudTransforms.Length];
            if (!includeWorld)
            {
                const int screenshotLayer = 31;
                camera.cullingMask = 1 << screenshotLayer;
                for (int index = 0; index < hudTransforms.Length; index += 1)
                {
                    originalLayers[index] = hudTransforms[index].gameObject.layer;
                    hudTransforms[index].gameObject.layer = screenshotLayer;
                }
            }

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
            if (!includeWorld)
            {
                for (int index = 0; index < hudTransforms.Length; index += 1)
                {
                    hudTransforms[index].gameObject.layer = originalLayers[index];
                }
            }

            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(cameraObject);
        }

        private static MainMenuCompositionRoot FindMenu()
        {
            MainMenuCompositionRoot root = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(root, Is.Not.Null);
            Assert.That(root.View, Is.Not.Null);
            return root;
        }

        private static BattleCompositionRoot FindBattle()
        {
            BattleCompositionRoot root = Object.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(root, Is.Not.Null);
            Assert.That(root.CurrentSession, Is.Not.Null);
            return root;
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

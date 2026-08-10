using System;
using System.Collections;
using System.IO;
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
using UnityObject = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699K
{
    /// <summary>从生产Bootstrap进入Battle，验证配置开启的背景持续移动并可生成真实相机证据。</summary>
    [Category("T699K")]
    public sealed class ScrollingBackgroundProductionPlayModeTests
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
        public IEnumerator ProductionBattleUsesConfiguredScrollingBackground()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            IConfigProvider config = GameplayConfigRuntime.Current;
            var results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);

            MainMenuCompositionRoot menu = UnityObject.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(menu, Is.Not.Null);
            menu.View.StartButton.onClick.Invoke();
            FindChoice(menu.View, ConfigIds.Levels.Lv001Tutorial).Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);

            BattleCompositionRoot battleRoot = UnityObject.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(battleRoot, Is.Not.Null);
            yield return WaitForPlaying(battleRoot.CurrentSession);
            BattleBackgroundView view = UnityObject.FindAnyObjectByType<BattleBackgroundView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.IsScrolling, Is.True);
            Assert.That(view.TileCount, Is.EqualTo(3));
            Assert.That(view.ScrollSpeedRefPxPerSec, Is.EqualTo(56f));

            float beforeX = view.GetTile(1).transform.localPosition.x;
            yield return null;
            Assert.That(view.GetTile(1).transform.localPosition.x, Is.LessThan(beforeX));

            Camera camera = Camera.main;
            Assert.That(camera, Is.Not.Null);
            string beforePath = Environment.GetEnvironmentVariable("ONEDRAW_T699K_SCREENSHOT_BEFORE");
            string afterPath = Environment.GetEnvironmentVariable("ONEDRAW_T699K_SCREENSHOT_AFTER");
            if (File.Exists("artifacts/evals/T699K/capture.flag"))
            {
                beforePath = "artifacts/evals/T699K/scroll-before.png";
                afterPath = "artifacts/evals/T699K/scroll-after.png";
            }

            if (!string.IsNullOrWhiteSpace(beforePath) && !string.IsNullOrWhiteSpace(afterPath))
            {
                Assert.That(
                    SystemInfo.graphicsDeviceType,
                    Is.Not.EqualTo(GraphicsDeviceType.Null),
                    "T699K视觉证据需要图形设备；不要使用-nographics。");
                yield return new WaitForEndOfFrame();
                Capture(camera, beforePath);
                view.Advance(20f);
                yield return new WaitForEndOfFrame();
                Capture(camera, afterPath);
                Assert.That(new FileInfo(beforePath).Length, Is.GreaterThan(10_000));
                Assert.That(new FileInfo(afterPath).Length, Is.GreaterThan(10_000));
            }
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
            Assert.That(session, Is.Not.Null);
            float deadline = Time.realtimeSinceStartup + 8f;
            while (session.FlowState != BattleFlowState.Playing &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
        }

        private static MainMenuLevelChoice FindChoice(MainMenuView view, string levelId)
        {
            foreach (MainMenuLevelChoice choice in view.LevelChoices)
            {
                if (choice.LevelId == levelId)
                {
                    return choice;
                }
            }

            Assert.Fail($"Main menu choice '{levelId}' is missing.");
            return null;
        }

        private static void Capture(Camera camera, string path)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            const int width = 1920;
            const int height = 1080;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply(false);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                UnityObject.DestroyImmediate(texture);
                target.Release();
                UnityObject.DestroyImmediate(target);
            }
        }
    }
}

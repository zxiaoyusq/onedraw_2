using System;
using System.Collections;
using NUnit.Framework;
using OneStrokeDemon.Bootstrap;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T530
{
    /// <summary>验证原第二关入口已由固定八波完整切换到生产无尽导演。</summary>
    [Category("T530")]
    [Category("T699S")]
    public sealed class NormalLevelE2EPlayModeTests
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
        public IEnumerator ProductionSecondLevelRunsEndlesslyAndPauseFreezesDirector()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            IConfigProvider config = GameplayConfigRuntime.Current;
            var results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest(
                "T699S_unlock_endless",
                ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory,
                new BattleResultMetrics(100000L, 0, 0L, 0d)));

            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            MainMenuCompositionRoot menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(menu, Is.Not.Null);
            menu.View.StartButton.onClick.Invoke();
            FindChoice(menu.View, ConfigIds.Levels.Lv002Endless).Button.onClick.Invoke();

            yield return WaitForScene(SceneNames.Battle);
            BattleCompositionRoot root = Object.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(root, Is.Not.Null);
            yield return WaitForPlaying(root.CurrentSession);
            ProductionBattleSession session = root.CurrentSession;
            Assert.That(session.LevelMode, Is.EqualTo(LevelMode.Endless));
            Assert.That(session.EndlessSnapshot.StageId,
                Is.EqualTo(ConfigIds.EndlessStages.EndlessStage01));
            Assert.That(session.EndlessSnapshot.EncounterCount, Is.GreaterThan(0));
            Assert.That(session.ActiveEnemyCount, Is.GreaterThan(0));
            Assert.That(session.Receipt, Is.Null, "无尽关不能因波次清空或时长到达自动胜利。 ");

            session.SetPlayerPaused(true);
            double pausedAt = session.EndlessSnapshot.ElapsedSeconds;
            session.Advance(5f);
            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Paused));
            Assert.That(session.EndlessSnapshot.ElapsedSeconds, Is.EqualTo(pausedAt));
            session.SetPlayerPaused(false);
            session.SetApplicationFocus(true);
            session.Advance(0.25f);
            Assert.That(session.EndlessSnapshot.ElapsedSeconds, Is.GreaterThan(pausedAt));

            uint generation = root.SessionGeneration;
            session.Restart();
            yield return null;
            Assert.That(root.SessionGeneration, Is.Not.EqualTo(generation));
            Assert.That(root.CurrentSession.LevelMode, Is.EqualTo(LevelMode.Endless));
            Assert.That(root.CurrentSession.Receipt, Is.Null);
        }

        private static MainMenuLevelChoice FindChoice(MainMenuView view, string levelId)
        {
            for (int index = 0; index < view.LevelChoices.Count; index++)
            {
                if (string.Equals(view.LevelChoices[index].LevelId, levelId, StringComparison.Ordinal))
                    return view.LevelChoices[index];
            }
            Assert.Fail($"Missing menu level choice '{levelId}'.");
            return null;
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == sceneName)
                {
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail($"Timed out waiting for scene '{sceneName}'.");
        }

        private static IEnumerator WaitForPlaying(ProductionBattleSession session)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (session != null && session.FlowState == BattleFlowState.Playing)
                    yield break;
                yield return null;
            }
            Assert.Fail("Timed out waiting for production endless battle.");
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OneStrokeDemon.Tests.PlayMode.T510
{
    [Category("T510")]
    public sealed class NoAdvanceBeforePlayerActionTests
    {
        [SetUp]
        public void SetUp()
        {
            GameplayConfigRuntime.ResetForTests();
            AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            GameplayConfigRuntime.ResetForTests();
            AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests();
        }

        [UnityTest]
        public IEnumerator FocusAndApplicationPauseCancelStrokeOnceFreezeAndRequireFullResume()
        {
            yield return LoadRuntimeConfiguration();
            var coordinator = CreateCoordinator(new RuntimeSpawnWorld());
            var events = new List<BattleFlowEvent>();
            coordinator.Flow.EventPublished += events.Add;
            coordinator.Advance(coordinator.Flow.Settings.CountdownDurationSeconds);
            coordinator.Advance(1d);
            BattleTimeSnapshot beforePause = coordinator.Flow.Time.Current;
            double levelBeforePause = coordinator.Level.ElapsedSeconds;

            Assert.That(coordinator.SetApplicationFocus(false), Is.True);
            Assert.That(coordinator.Flow.State, Is.EqualTo(BattleFlowState.Paused));
            Assert.That(coordinator.SetApplicationPaused(true), Is.True);
            BattleFlowAdvanceReport frozen = coordinator.Advance(30d);
            Assert.That(frozen.Time.FlowDeltaSeconds, Is.Zero);
            Assert.That(frozen.Time.GameplayDeltaSeconds, Is.Zero);
            Assert.That(coordinator.Level.ElapsedSeconds, Is.EqualTo(levelBeforePause));
            Assert.That(
                coordinator.Flow.Time.Current.FlowElapsedSeconds,
                Is.EqualTo(beforePause.FlowElapsedSeconds));
            Assert.That(Count(events, BattleFlowEventType.StrokeCancellationRequested), Is.EqualTo(1));

            Assert.That(coordinator.SetApplicationFocus(true), Is.True);
            Assert.That(coordinator.Flow.State, Is.EqualTo(BattleFlowState.Paused));
            Assert.That(coordinator.SetApplicationPaused(false), Is.True);
            Assert.That(coordinator.Flow.State, Is.EqualTo(BattleFlowState.Playing));
            Assert.That(coordinator.Flow.ActivePauseReasons, Is.EqualTo(BattlePauseReason.None));
            yield return null;
        }

        private static BattleFlowCoordinator CreateCoordinator(ILevelSpawnWorld world)
        {
            return new BattleFlowCoordinator(
                GameplayConfigRuntime.Current,
                ConfigIds.Levels.Lv001Tutorial,
                world);
        }

        private static int Count(
            IReadOnlyList<BattleFlowEvent> events,
            BattleFlowEventType eventType)
        {
            int count = 0;
            for (int index = 0; index < events.Count; index++)
            {
                if (events[index].EventType == eventType)
                {
                    count++;
                }
            }

            return count;
        }

        private static IEnumerator LoadRuntimeConfiguration()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            float deadline = UnityEngine.Time.realtimeSinceStartup + 5f;
            while (SceneManager.GetActiveScene().name != SceneNames.MainMenu &&
                   UnityEngine.Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.MainMenu));
            Assert.That(GameplayConfigRuntime.IsReady, Is.True);
        }

        private sealed class RuntimeSpawnWorld : ILevelSpawnWorld
        {
            private long nextEntityId = 1L;

            public bool TrySpawn(in LevelSpawnRequest request, out long entityId)
            {
                entityId = nextEntityId++;
                return true;
            }
        }
    }
}

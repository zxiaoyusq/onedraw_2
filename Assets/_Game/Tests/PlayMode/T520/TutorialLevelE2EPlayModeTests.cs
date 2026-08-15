using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OneStrokeDemon.Tests.PlayMode.T520
{
    [Category("T520")]
    public sealed class TutorialLevelE2EPlayModeTests
    {
        private GameObject root;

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
            if (root != null)
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            GameplayConfigRuntime.ResetForTests();
            AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests();
        }

        [UnityTest]
        public IEnumerator FiveConfiguredActionsDriveTutorialToVictoryWithoutTimerShortcuts()
        {
            yield return LoadRuntimeConfiguration();
            root = new GameObject("T520 Tutorial Runtime");
            var world = new GameObjectSpawnWorld(root.transform);
            var coordinator = new TutorialLevelCoordinator(
                GameplayConfigRuntime.Current,
                ConfigIds.Levels.Lv001Tutorial,
                world);
            var tutorialEvents = new List<TutorialRuntimeEvent>();
            coordinator.Tutorial.EventPublished += tutorialEvents.Add;

            coordinator.Advance(coordinator.Battle.Flow.Settings.CountdownDurationSeconds);
            coordinator.Advance(0.9d);
            DefeatAll(coordinator, world);
            coordinator.Advance(5d);
            Assert.That(coordinator.Tutorial.State, Is.EqualTo(TutorialSequenceState.Active));
            CompleteAction(coordinator, TutorialEventType.ValidStroke);
            EnterNextWave(coordinator, 2);

            StartStep(coordinator, TutorialEventType.EnemyWeakpointShown, 2);
            DefeatAll(coordinator, world);
            coordinator.Advance(0.5d);
            CompleteAction(coordinator, TutorialEventType.WeakpointHit);
            EnterNextWave(coordinator, 3);

            StartStep(coordinator, TutorialEventType.WaveMultiTarget, 3);
            coordinator.Advance(0.5d);
            DefeatAll(coordinator, world);
            Assert.That(coordinator.NotifyGameplayEvent(new TutorialGameplayEvent(
                TutorialEventType.StrokeHitCount,
                value: 3L)).StepCompleted, Is.True);
            EnterNextWave(coordinator, 4);
            coordinator.Advance(0.65d);

            StartStep(coordinator, TutorialEventType.ProjectileSpawned, 4);
            DefeatAll(coordinator, world);
            coordinator.Advance(coordinator.Tutorial.CurrentStep.MinimumDisplaySeconds);
            CompleteAction(coordinator, TutorialEventType.ProjectileCut);
            EnterNextWave(coordinator, 5);
            coordinator.Advance(1.4d);

            StartStep(coordinator, TutorialEventType.GhostSpawned, 5);
            coordinator.Advance(0.5d);
            DefeatAll(coordinator, world);
            CompleteAction(coordinator, TutorialEventType.StanceChanged);
            Assert.That(coordinator.Tutorial.State, Is.EqualTo(TutorialSequenceState.Completed));
            EnterNextWave(coordinator, 6, expectTutorialCompleted: true);
            DefeatAll(coordinator, world);

            BattleFlowAdvanceReport settled = coordinator.Advance(0.2d);
            Assert.That(settled.State, Is.EqualTo(BattleFlowState.Victory));
            Assert.That(world.TotalSpawned, Is.EqualTo(15));
            Assert.That(Count(tutorialEvents, TutorialRuntimeEventType.StepStarted), Is.EqualTo(5));
            Assert.That(Count(tutorialEvents, TutorialRuntimeEventType.StepCompleted), Is.EqualTo(5));
            Assert.That(Count(tutorialEvents, TutorialRuntimeEventType.TutorialCompleted), Is.EqualTo(1));
            yield return null;
        }

        private static void StartStep(
            TutorialLevelCoordinator coordinator,
            TutorialEventType eventType,
            int expectedOrder)
        {
            Assert.That(coordinator.Tutorial.CurrentStep.Order, Is.EqualTo(expectedOrder));
            Assert.That(coordinator.NotifyGameplayEvent(
                new TutorialGameplayEvent(eventType)).StepStarted, Is.True);
        }

        private static void CompleteAction(
            TutorialLevelCoordinator coordinator,
            TutorialEventType eventType)
        {
            Assert.That(coordinator.NotifyGameplayEvent(
                new TutorialGameplayEvent(eventType)).StepCompleted, Is.True);
        }

        private static void EnterNextWave(
            TutorialLevelCoordinator coordinator,
            int expectedOrder,
            bool expectTutorialCompleted = false)
        {
            coordinator.Advance(0d);
            coordinator.Advance(0.5d);
            coordinator.Advance(0.7d);
            Assert.That(coordinator.Battle.Level.CurrentWave.Definition.Order, Is.EqualTo(expectedOrder));
            Assert.That(
                coordinator.Tutorial.State,
                Is.EqualTo(expectTutorialCompleted
                    ? TutorialSequenceState.Completed
                    : TutorialSequenceState.WaitingForTrigger));
        }

        private static void DefeatAll(
            TutorialLevelCoordinator coordinator,
            GameObjectSpawnWorld world)
        {
            long[] ids = world.ActiveEntityIds;
            for (int index = 0; index < ids.Length; index++)
            {
                Assert.That(coordinator.NotifyEnemyDefeated(ids[index]), Is.True);
                world.Release(ids[index]);
            }
        }

        private static int Count(
            IReadOnlyList<TutorialRuntimeEvent> events,
            TutorialRuntimeEventType eventType)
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
            float deadline = Time.realtimeSinceStartup + 5f;
            while (SceneManager.GetActiveScene().name != SceneNames.MainMenu &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(GameplayConfigRuntime.IsReady, Is.True);
        }

        private sealed class GameObjectSpawnWorld : ILevelSpawnWorld
        {
            private readonly Transform parent;
            private readonly Dictionary<long, GameObject> active =
                new Dictionary<long, GameObject>();
            private long nextEntityId = 1L;

            public GameObjectSpawnWorld(Transform configuredParent)
            {
                parent = configuredParent;
            }

            public int TotalSpawned { get; private set; }

            public long[] ActiveEntityIds
            {
                get
                {
                    var ids = new long[active.Count];
                    active.Keys.CopyTo(ids, 0);
                    Array.Sort(ids);
                    return ids;
                }
            }

            public bool TrySpawn(in LevelSpawnRequest request, out long entityId)
            {
                entityId = nextEntityId++;
                var instance = new GameObject(
                    request.EnemyId + " #" + entityId.ToString(CultureInfo.InvariantCulture));
                instance.transform.SetParent(parent, false);
                active.Add(entityId, instance);
                TotalSpawned++;
                return true;
            }

            public void Release(long entityId)
            {
                GameObject instance = active[entityId];
                active.Remove(entityId);
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
    }
}

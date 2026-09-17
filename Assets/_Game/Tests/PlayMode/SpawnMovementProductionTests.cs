using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Actors;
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

namespace OneStrokeDemon.Tests.PlayMode
{
    /// <summary>使用真实生产菜单/导演/对象池验证槽位绑定，不用测试脚本代替移动实现。</summary>
    [Category("T699AA1")]
    public sealed class SpawnMovementProductionTests
    {
        private ProductionBattleSession session;
        private ProductionBattleWorld world;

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
            session = null;
            world = null;
        }

        [UnityTest]
        public IEnumerator EndlessSlotsAreBoundAtBirthAndPauseKeepsTheirPositions()
        {
            yield return LoadBattle();
            int observed = 0;
            var bornAt = new Dictionary<int, Vector3>();
            void OnSpawn(long id, EnemyController controller, SpriteRenderer[] renderers)
            {
                EnemyArchetypeActor actor = controller.GetComponent<EnemyArchetypeActor>();
                Vector3 before = actor.transform.localPosition;
                object item = Private<IDictionary>(world, "active")[id];
                var route = Property<EncounterRouteRuntime>(item, "Route");
                if (route == null) AssertPosition(actor.AdvanceMovement(0d), before);
                else
                {
                    // T699AA3显式无尽路线接管主体中心，不能再调用已退出生产采样的原型移动覆盖Transform。
                    var body = controller.GetComponent<EnemyBodyView>();
                    Vector2 center = controller.transform.parent.InverseTransformPoint(body.Center);
                    Assert.That(center.x, Is.EqualTo(route.Current.X).Within(.001));
                    Assert.That(center.y, Is.EqualTo(route.Current.Y).Within(.001));
                    Assert.That(center.x, Is.GreaterThan(1920));
                }
                bornAt[controller.Damage.HitTargetId] = before;
                observed++;
            }
            world.EnemySpawned += OnSpawn;
            try
            {
                // 固定开场整队同帧出现；LoadBattle返回时已有的租约也要检查，不能只统计后续回调。
                foreach(DictionaryEntry entry in Private<IDictionary>(world,"active"))
                    OnSpawn((long)entry.Key,Property<EnemyController>(entry.Value,"Controller"),null);
                for (int step = 0; step < 100; step++) session.Advance(0.05f);
                Assert.That(observed, Is.GreaterThanOrEqualTo(2), "应实际检查多个导演出生实例。");
                IDictionary active = Private<IDictionary>(world, "active");
                Assert.That(active.Count, Is.GreaterThanOrEqualTo(3));
                int moved = 0;
                var positions = new Dictionary<EnemyArchetypeActor, Vector3>();
                foreach (DictionaryEntry entry in active)
                {
                    var request = Property<LevelSpawnRequest>(entry.Value, "Request");
                    var pooled = Property<EnemyArchetypeSpawnResult>(entry.Value, "Pooled");
                    EnemyArchetypeActor actor = pooled.Actor;
                    Assert.That(actor.Strategy.Movement.StartXReferencePixels,
                        Is.EqualTo(request.Position.X * 1920d).Within(0.001d));
                    Assert.That(actor.Strategy.Movement.StartYReferencePixels,
                        Is.EqualTo(request.Position.Y * 1080d).Within(0.001d));
                    if (bornAt.TryGetValue(actor.Controller.Damage.HitTargetId, out Vector3 birth) &&
                        actor.transform.localPosition.x < birth.x) moved++;
                    positions[actor] = actor.transform.localPosition;
                }
                Assert.That(moved, Is.GreaterThan(0));
                session.SetPlayerPaused(true);
                session.Advance(2f);
                foreach (var pair in positions) Assert.That(pair.Key.transform.localPosition, Is.EqualTo(pair.Value));

                // 教学时间轴输出同样走真实ProductionBattleWorld，不另外伪造请求坐标。
                LevelDefinition tutorial = LevelCatalog.Create(GameplayConfigRuntime.Current, ConfigIds.Levels.Lv001Tutorial);
                var scheduler = new SpawnScheduler(tutorial.Waves[0]);
                Assert.That(scheduler.TryGetNextDue(100d, out LevelSpawnRequest timelineRequest), Is.True);
                Assert.That(world.TrySpawn(timelineRequest, out long timelineId), Is.True);
                Assert.That(world.TryGetEnemyController(timelineId, out EnemyController timelineEnemy), Is.True);
                EnemyArchetypeActor timelineActor = timelineEnemy.GetComponent<EnemyArchetypeActor>();
                Vector3 expected = new Vector3((float)(timelineRequest.Position.X * 1920d),
                    (float)(timelineRequest.Position.Y * 1080d), 0f);
                Assert.That(timelineActor.transform.localPosition, Is.EqualTo(expected));
                AssertPosition(timelineActor.AdvanceMovement(0d), expected);
                Assert.That(timelineActor.AdvanceMovement(1d).XReferencePixels, Is.LessThan(expected.x));
                world.Release(timelineId, PoolReleaseReason.Manual);
            }
            finally { world.EnemySpawned -= OnSpawn; }
        }

        [UnityTest]
        public IEnumerator ReusedPoolActorGetsFreshOriginAndRejectsMidFlightRebinding()
        {
            yield return LoadBattle();
            var holder = new GameObject("T699AA1 pool lifecycle");
            try
            {
                using var pool = new EnemyArchetypePool(GameplayConfigRuntime.Current, AssetRegistryRuntime.Current, holder.transform);
                var enemy = GameplayConfigRuntime.Current.GetEnemy(ConfigIds.Enemies.EnemyWheelZombie);
                var acquired = new List<EnemyArchetypeSpawnResult>();
                var attackWorld = new NoAttackWorld();
                for (int index = 0; index < Math.Max(1, enemy.PoolPrewarm); index++)
                    acquired.Add(pool.Spawn(enemy.EnemyId, 699100 + index, Time.timeAsDouble, attackWorld));
                var first = acquired[0];
                first.Actor.PlaceAtSpawn(1750d, 650d);
                AssertPosition(first.Actor.AdvanceMovement(0d), new Vector3(1750f, 650f, 0f));
                Assert.Throws<InvalidOperationException>(() => first.Actor.PlaceAtSpawn(1700d, 400d));
                first.Actor.AdvanceMovement(2d);
                EnemyStrategyRuntime oldStrategy = first.Actor.Strategy;
                pool.Release(first, PoolReleaseReason.Manual);
                Assert.Throws<ObjectDisposedException>(() => oldStrategy.BindSpawnPosition(1700d, 400d));
                var reused = pool.Spawn(enemy.EnemyId, 699199, Time.timeAsDouble, attackWorld);
                Assert.That(reused.Actor, Is.SameAs(first.Actor));
                Assert.That(reused.Actor.Strategy, Is.Not.SameAs(oldStrategy));
                reused.Actor.PlaceAtSpawn(1830d, 380d);
                AssertPosition(reused.Actor.AdvanceMovement(0d), new Vector3(1830f, 380f, 0f));

                // 未绑定但已经前进的实例也不能在半途重新设出生点。
                var unbound = pool.Spawn(enemy.EnemyId, 699200, Time.timeAsDouble, attackWorld);
                unbound.Actor.AdvanceMovement(1d);
                Assert.Throws<InvalidOperationException>(() => unbound.Actor.PlaceAtSpawn(1700d, 500d));
                pool.Restart();
                Assert.That(pool.DetectLeaks().Count, Is.Zero);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        private IEnumerator LoadBattle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap);
            yield return WaitForScene(SceneNames.MainMenu);
            var results = new ResultService(GameplayConfigRuntime.Current, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest("T699AA1_unlock", ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory, new BattleResultMetrics(100000L, 0, 0L, 0d)));
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu);
            yield return null;
            var menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            menu.View.StartButton.onClick.Invoke();
            foreach (var choice in menu.View.LevelChoices)
                if (choice.LevelId == ConfigIds.Levels.Lv002Endless) choice.Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            session = Object.FindAnyObjectByType<BattleCompositionRoot>().CurrentSession;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (session.FlowState != BattleFlowState.Playing && Time.realtimeSinceStartup < deadline)
            { session.SetApplicationPaused(false); session.SetApplicationFocus(true); yield return null; }
            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
            session.SetApplicationPaused(false); session.SetApplicationFocus(true);
            Private<MonoBehaviour>(session, "driver").enabled = false;
            world = Private<ProductionBattleWorld>(session, "world");
        }

        private static void AssertPosition(EnemyMovementSample sample, Vector3 expected)
        {
            Assert.That(sample.XReferencePixels, Is.EqualTo(expected.x).Within(0.001d));
            Assert.That(sample.YReferencePixels, Is.EqualTo(expected.y).Within(0.001d));
        }

        private static T Private<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        private static T Property<T>(object owner, string name) =>
            (T)owner.GetType().GetProperty(name).GetValue(owner);
        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
            yield return null;
        }

        private sealed class NoAttackWorld : IEnemyAttackWorld
        {
            public void ExecuteAttack(EnemyController source, in EnemyAttackAction action, double timestamp) { }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Bootstrap;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode
{
    /// <summary>真实菜单/导演请求/素材几何/生产世界接线验证；手动时钟只用于确定性推进，不替代路线或伤害实现。</summary>
    [Category("T699AA3")]
    public sealed class EncounterRouteProductionTests
    {
        private ProductionBattleSession session;
        private ProductionBattleWorld world;
        private double movementTime;
        private double gameplayTime;

        [SetUp] public void SetUp()
        {
            GameplayConfigRuntime.ResetForTests(); AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests(); BattleLaunchContext.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
        }
        [TearDown] public void TearDown()
        {
            BattleLaunchContext.Clear(); PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
            PointerInputRuntime.ResetForTests(); AssetRegistryRuntime.ResetForTests(); GameplayConfigRuntime.ResetForTests();
        }

        [UnityTest]
        public IEnumerator RealDirectorEntersOffscreenPreservesFormationAndPausesWithoutDamage()
        {
            yield return LoadBattle();
            long hp = session.Player.Current.CurrentHp;
            // 固定开场整队同帧出生，LoadBattle等待Playing时可能已经装配；一并审计已有租约。
            int births = 0;
            void OnSpawn(long id, EnemyController actor, SpriteRenderer[] renderers)
            {
                object item = Active[id];
                var route = Property<EncounterRouteRuntime>(item, "Route");
                Assert.That(route, Is.Not.Null);
                var body = actor.GetComponent<EnemyBodyView>();
                Assert.That(Center(body).x - body.Layout.ReferenceWidth / 2, Is.GreaterThan(1920));
                Assert.That(route.Age, Is.Zero);
                births++;
            }
            world.EnemySpawned += OnSpawn;
            try
            {
                foreach (DictionaryEntry pair in Active)
                {
                    object item = pair.Value;
                    var route = Property<EncounterRouteRuntime>(item, "Route");
                    var body = Property<EnemyBodyView>(item, "BodyView");
                    Assert.That(route, Is.Not.Null);
                    Assert.That(route.Sample(0).X - body.Layout.ReferenceWidth / 2, Is.GreaterThan(1920));
                    births++;
                }
                for (int i = 0; i < 60; i++) session.Advance(.05f);
                Assert.That(births, Is.GreaterThanOrEqualTo(2));
                var before = new Dictionary<long, Vector2>();
                foreach (DictionaryEntry pair in Active)
                    before[(long)pair.Key] = Center(Property<EnemyBodyView>(pair.Value, "BodyView"));
                session.SetPlayerPaused(true); session.Advance(2);
                foreach (var pair in before)
                    Assert.That(Center(Property<EnemyBodyView>(Active[pair.Key], "BodyView")), Is.EqualTo(pair.Value));
                session.SetPlayerPaused(false);
                session.Advance(.1f);
                foreach (var pair in before)
                {
                    object item = Active[pair.Key];
                    var request = Property<LevelSpawnRequest>(item, "Request");
                    Vector2 now = Center(Property<EnemyBodyView>(item, "BodyView"));
                    Assert.That(pair.Value.x - now.x, Is.EqualTo(request.Route.Route.Speed * request.Route.SpeedMultiplier * .1).Within(.02));
                }
                Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(hp));
                Assert.That(world.PendingProjectileCount, Is.Zero);
                yield return Capture("entry-formation.png");
            }
            finally { world.EnemySpawned -= OnSpawn; }
        }

        [UnityTest]
        public IEnumerator ChargeWallSlowAndPreparationUseAcceptedRouteTimeAndReleaseCue()
        {
            yield return LoadBattle();
            ClearEnemies();
            LevelSpawnRequest request = PlannedRequest("enc_dual_lane", "enemy_wheel_zombie", 0);
            Assert.That(world.TrySpawn(request, out long id), Is.True);
            object item = Active[id];
            var route = Property<EncounterRouteRuntime>(item, "Route");
            var body = Property<EnemyBodyView>(item, "BodyView");
            var controller = Property<EnemyController>(item, "Controller");
            for (int i = 0; i < 60; i++) Step(.05);
            Vector2 center = Center(body);
            float wallX = center.x - body.ContactRadiusReferencePixels - 20;
            var path = new[] { new Vector2(wallX, center.y + 180), new Vector2(wallX, center.y - 180) };
            // 空间上下文使用正式开放墙工厂；多指识别本身由T699P/T699X2生产输入测试覆盖。
            var spatial = (GestureSpatialResult)typeof(GestureSpatialResult).GetMethod("FromOpenSquarePath",
                BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { path });
            var fields = Private<PersistentFieldRuntime>(world, "persistentFields");
            Assert.That(fields.TryActivate(GestureType.Square, spatial), Is.True);
            world.SynchronizePersistentFields(gameplayTime);
            int blocked = 0; world.SquareWallBlocked += () => blocked++;
            for (int i = 0; i < 20; i++) Step(.05);
            double heldAge = route.Age; Vector2 held = Center(body);
            for (int i = 0; i < 20; i++) Step(.05);
            Assert.That(blocked, Is.GreaterThan(0));
            Assert.That(route.Age, Is.EqualTo(heldAge));
            Assert.That(Center(body), Is.EqualTo(held));
            fields.Restart(); world.SynchronizePersistentFields(gameplayTime);
            Step(.05);
            Assert.That(held.x - Center(body).x, Is.EqualTo(request.Route.Route.Speed * request.Route.SpeedMultiplier * .05).Within(.02));
            var slow = GameplayConfigRuntime.Current.GetBuff(ConfigIds.Buffs.BuffSlow30);
            controller.ApplyBuff(slow, .03, "T699AA3 slow", Time.timeAsDouble);
            double multiplier = controller.MovementMultiplier;
            double age = route.Age; Step(.05);
            Assert.That(multiplier, Is.LessThan(1));
            Assert.That(route.Age - age, Is.EqualTo(.05 * multiplier).Within(.001));
            yield return new WaitForSeconds(.05f);
            age = route.Age; Step(.05);
            Assert.That(route.Age - age, Is.EqualTo(.05).Within(.001));
            while (route.Age < request.Route.Route.FormationSeconds + .2) Step(.02);
            var cue = controller.GetComponent<EnemyRouteCueView>();
            Assert.That(route.Current.Preparing, Is.True);
            Assert.That(cue.IsVisible, Is.True);
            yield return Capture("charge-preparation.png");
            double firstContact = double.NaN;
            long hp = session.Player.Current.CurrentHp;
            while (route.Age < route.EarliestContactAge + .15)
            {
                Step(.01);
                if (session.Player.Current.CurrentHp < hp && double.IsNaN(firstContact)) firstContact = route.Age;
            }
            Assert.That(firstContact, Is.InRange(route.EarliestContactAge - .001, route.EarliestContactAge + .03));
            Assert.That(cue.IsVisible, Is.False);
            world.Release(id, PoolReleaseReason.Manual);
            Assert.That(cue.IsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator RangedAttackGateUsesBodyOriginAndRetreatRemovesWithoutKill()
        {
            yield return LoadBattle();
            long id = 0;
            for (int step = 0; step < 1100 && id == 0; step++)
            {
                session.Advance(.05f);
                foreach (DictionaryEntry pair in Active)
                    if (Property<LevelSpawnRequest>(pair.Value, "Request").EnemyId == ConfigIds.Enemies.EnemyFireFish)
                    { id = (long)pair.Key; break; }
                if (id == 0) ClearEnemies();
            }
            Assert.That(id, Is.GreaterThan(0), "必须由会话导演登记真实远程怪，才能验证退场释放活动名额。");
            object item = Active[id];
            var route = Property<EncounterRouteRuntime>(item, "Route");
            var controller = Property<EnemyController>(item, "Controller");
            var body = Property<EnemyBodyView>(item, "BodyView");
            var attacks = EnemyAttackDefinitionFactory.Create(GameplayConfigRuntime.Current, "attackset_fire_fish");
            var action = attacks[0].CreateAction(new EnemyAttackTriggerContext(true, true, true, string.Empty));
            world.ExecuteAttack(controller, action, Time.timeAsDouble);
            Assert.That(world.PendingProjectileCount, Is.Zero, "前摇提前结束也不能画外射击。");
            while (route.Age < route.AttackReadyAge + .1) StepSessionKeeping(id);
            session.SetPlayerPaused(true);
            world.ExecuteAttack(controller, action, Time.timeAsDouble);
            Assert.That(world.PendingProjectileCount, Is.Zero);
            session.SetPlayerPaused(false);
            world.ExecuteAttack(controller, action, Time.timeAsDouble);
            Assert.That(world.PendingProjectileCount, Is.EqualTo(1));
            var projectile = world.GetActiveProjectile(0);
            Assert.That(Vector2.Distance(projectile.ReferencePosition, Center(body)), Is.LessThan(.01));
            Assert.That(projectile.GetComponentInChildren<SpriteRenderer>().enabled, Is.True);
            while (!route.Current.Retreating) StepSessionKeeping(id);
            int count = world.PendingProjectileCount;
            world.ExecuteAttack(controller, action, Time.timeAsDouble);
            Assert.That(world.PendingProjectileCount, Is.EqualTo(count), "退场期间不能释放新弹体。");
            int expired = 0; world.EnemyExpiredNaturally += entity => { if (entity == id) expired++; };
            for (int i = 0; i < 500 && Active.Contains(id); i++) StepSessionKeeping(id);
            Assert.That(expired, Is.EqualTo(1));
            Assert.That(Active.Contains(id), Is.False);
            Assert.That(controller.gameObject.activeSelf, Is.False);
        }

        private IDictionary Active => Private<IDictionary>(world, "active");
        private Vector2 Center(EnemyBodyView body) => Private<Transform>(world, "root").InverseTransformPoint(body.Center);
        private void Step(double delta) { movementTime += delta; gameplayTime += delta; world.Advance(movementTime, gameplayTime); }
        private void StepSessionKeeping(long keep)
        {
            // 弹体释放读取会话Gameplay时钟，必须与推进时钟一致；隔离其他导演成员而非跳过生产投射物逻辑。
            session.Advance(.05f);
            var ids = new List<long>(); foreach (DictionaryEntry pair in Active) if ((long)pair.Key != keep) ids.Add((long)pair.Key);
            foreach (long id in ids) world.Release(id, PoolReleaseReason.Manual);
        }
        private void ClearEnemies()
        {
            var ids = new List<long>(); foreach (DictionaryEntry pair in Active) ids.Add((long)pair.Key);
            foreach (long id in ids) world.Release(id, PoolReleaseReason.Manual);
        }
        private LevelSpawnRequest PlannedRequest(string template, string enemy, double poolRoll)
        {
            // 遍历固定随机边界，获得正式导演输出；不另造出生位置/路线/速度或修改配置来满足断言。
            for (int n = 0; n < 100; n++)
            {
                var recorder = new RecordingWorld();
                var random = new FixedRandom(n / 100d, poolRoll);
                var director = new EndlessDirector(EndlessCatalog.Create(GameplayConfigRuntime.Current, ConfigIds.Levels.Lv002Endless),
                    recorder, random);
                director.Advance(0);
                // 固定开场后才进入随机模板；不再假定Charge会在第一个遭遇出现。
                for (int step = 0; step < 930; step++) director.Advance(.1);
                recorder.Requests.Clear(); random.Reset(); director.Advance(1);
                foreach (var request in recorder.Requests)
                    if (request.WaveId == template && request.EnemyId == enemy) return request;
            }
            throw new InvalidOperationException($"No configured first-spawn route for {template}/{enemy}.");
        }
        private IEnumerator LoadBattle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap); yield return WaitForScene(SceneNames.MainMenu);
            var results = new ResultService(GameplayConfigRuntime.Current, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest("T699AA3_unlock", ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory, new BattleResultMetrics(100000L, 0, 0L, 0d)));
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu); yield return null;
            var menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            menu.View.StartButton.onClick.Invoke();
            foreach (var choice in menu.View.LevelChoices)
                if (choice.LevelId == ConfigIds.Levels.Lv002Endless) choice.Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            session = Object.FindAnyObjectByType<BattleCompositionRoot>().CurrentSession;
            float deadline = Time.realtimeSinceStartup + 10;
            while (session.FlowState != BattleFlowState.Playing && Time.realtimeSinceStartup < deadline)
            { session.SetApplicationPaused(false); session.SetApplicationFocus(true); yield return null; }
            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
            session.SetApplicationPaused(false); session.SetApplicationFocus(true);
            Private<MonoBehaviour>(session, "driver").enabled = false;
            world = Private<ProductionBattleWorld>(session, "world");
            movementTime = Private<BattleFlowCoordinator>(world, "flow").ElapsedSeconds;
            gameplayTime = session.GameplayTimestamp;
        }
        private static IEnumerator Capture(string name)
        {
            yield return null;
            string path = Path.GetFullPath("artifacts/evals/T699AA3/" + name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)); ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForEndOfFrame();
        }
        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 10;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name)); yield return null;
        }
        private static T Private<T>(object owner, string name) => (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        private static T Property<T>(object owner, string name) => (T)owner.GetType().GetProperty(name).GetValue(owner);
        private sealed class FixedRandom : IEndlessRandomSource
        {
            private readonly double first, pool; private bool selected;
            public FixedRandom(double first, double pool) { this.first = first; this.pool = pool; }
            public void Reset() { selected = false; }
            public double NextUnitInterval() { if (selected) return pool; selected = true; return first; }
        }
        private sealed class RecordingWorld : IEndlessDirectorWorld
        {
            public readonly List<LevelSpawnRequest> Requests = new List<LevelSpawnRequest>();
            public bool TrySpawn(in LevelSpawnRequest request, out long id) { Requests.Add(request); id = Requests.Count; return true; }
            public EndlessDirectorFacts CaptureEndlessFacts() => new EndlessDirectorFacts(0, 0, 0, 0,
                Array.Empty<EndlessOccupiedTarget>(), false, 0, 0, 0);
        }
    }
}

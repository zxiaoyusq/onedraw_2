using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Actors;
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

namespace OneStrokeDemon.Tests.PlayMode.T699Z2
{
    /// <summary>通过真实菜单、Battle与Touch输入验证连续笔，不以临时伤害组件替代生产入口。</summary>
    [Category("T699Z2")]
    public sealed class PersistentBrushProductionTests : InputTestFixture
    {
        private ProductionBattleSession session;
        private ProductionBattleWorld world;
        private EnemyController target;

        [SetUp]
        public override void Setup()
        {
            GameplayConfigRuntime.ResetForTests(); AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests(); BattleLaunchContext.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
            base.Setup();
        }

        [TearDown]
        public override void TearDown()
        {
            BattleLaunchContext.Clear(); PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
            PointerInputRuntime.ResetForTests(); AssetRegistryRuntime.ResetForTests();
            GameplayConfigRuntime.ResetForTests(); base.TearDown();
        }

        [UnityTest]
        public IEnumerator LongTouchStaysOneStrokeAndInkFreezesOnPauseThenExpiresAfterSwitch()
        {
            yield return LoadBattle();
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            Vector2 point = Curve(0);
            BeginTouch(1, point, queueEventOnly: true, screen: screen); yield return null;
            yield return new WaitForSecondsRealtime(0.28f);
            // 固定玩法时钟隔离输入压力测试，确认超过旧长度/点数上限仍是同一物理笔。
            for (int i = 1; i <= 700; i++)
            {
                point = Curve(i);
                MoveTouch(1, point, queueEventOnly: true, screen: screen); yield return null;
            }
            Assert.That(session.CompletedStrokeCount, Is.Zero);
            Assert.That(session.ActiveInkSegmentCount, Is.EqualTo(world.Ink.Settings.Capacity));
            Assert.That(session.InkView.VisibleSegmentCount, Is.EqualTo(session.ActiveInkSegmentCount));
            Mesh mesh = session.InkView.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.EqualTo(session.ActiveInkSegmentCount * 66));
            Assert.That(session.InkView.GetComponentsInChildren<Collider2D>().Length, Is.Zero);
            EndTouch(1, point, queueEventOnly: true, screen: screen); yield return null;
            // Test Runner与EnhancedTouch的Update顺序不同，全量运行需等终止事件实际被适配器消费。
            float endDeadline = Time.realtimeSinceStartup + 1f;
            while (session.CompletedStrokeCount == 0 && Time.realtimeSinceStartup < endDeadline) yield return null;
            Assert.That(session.CompletedStrokeCount, Is.EqualTo(1));
            yield return Capture("continuous-ink.png");
            double before = world.Ink.Time;
            session.SetPlayerPaused(true); session.Advance(10f);
            Assert.That(world.Ink.Time, Is.EqualTo(before));
            session.SetPlayerPaused(false);
            session.Advance(GameplayConfigRuntime.Current.GetStance(ConfigIds.Stances.StanceTalisman).SwitchCooldownSec + 0.01f);
            session.SwitchStance();
            Assert.That(session.Player.Current.StanceId, Is.EqualTo(ConfigIds.Stances.StanceBlade));
            Assert.That(session.ActiveInkSegmentCount, Is.GreaterThan(0), "切刀不应抹掉已经画出的墨。");
            float opacity = world.Ink.GetOpacity(0);
            Assert.That(opacity, Is.InRange(0.01f, 0.99f));
            yield return Capture("fading-ink.png");
            session.Advance(world.Ink.Settings.Lifetime);
            Assert.That(session.ActiveInkSegmentCount, Is.Zero);
            Assert.That(mesh.vertexCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator EnemyEnteringOldOverlappingInkTakesOneTickWithoutComboRewards()
        {
            yield return LoadBattle();
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            Vector2 a = ScreenPoint(0.43f, 0.5f), b = ScreenPoint(0.78f, 0.5f);
            yield return Draw(screen, 1, a, b);
            yield return Draw(screen, 2, b, a);
            long before = Health(target);
            PutTarget(ScreenPoint(0.62f, 0.5f));
            world.AdvanceInk(world.Ink.Time + 0.1);
            Assert.That(Health(target), Is.EqualTo(before));
            int combo = Private<ComboService>(session, "combo").Current.Count;
            world.AdvanceInk(world.Ink.Time + 0.5);
            Assert.That(Health(target), Is.EqualTo(before - world.Ink.Settings.Damage));
            Assert.That(Private<ComboService>(session, "combo").Current.Count, Is.EqualTo(combo));
            Assert.That(session.LastResolvedHitCount, Is.Zero, "后来接触旧墨不是新的一次划击。");
            world.AdvanceInk(world.Ink.Time + 0.01);
            Assert.That(Health(target), Is.EqualTo(before - world.Ink.Settings.Damage), "不能按渲染帧扣血。");
            session.InkView.Synchronize();
            yield return Capture("late-ink-contact.png");
            target.transform.localPosition = new Vector3(4000, 4000, 0);
            world.AdvanceInk(world.Ink.Time + world.Ink.Settings.Lifetime);
            Assert.That(world.Ink.Count, Is.Zero);
        }

        [UnityTest]
        public IEnumerator PendingSecondFingerCancelsInkButCommittedBacktrackKeepsSingleDirectHit()
        {
            yield return LoadBattle();
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            Vector2 a = ScreenPoint(0.43f, 0.5f), b = ScreenPoint(0.78f, 0.5f);
            PutTarget(ScreenPoint(0.62f, 0.5f));
            long before = Health(target);
            BeginTouch(1, a, queueEventOnly: true, screen: screen); yield return null;
            MoveTouch(1, b, queueEventOnly: true, screen: screen); yield return null;
            BeginTouch(2, ScreenPoint(0.7f, 0.7f), queueEventOnly: true, screen: screen); yield return null;
            Assert.That(world.Ink.Count, Is.Zero);
            EndTouch(1, b, queueEventOnly: true, screen: screen);
            EndTouch(2, ScreenPoint(0.7f, 0.7f), queueEventOnly: true, screen: screen); yield return null;
            Assert.That(Health(target), Is.EqualTo(before));
            BeginTouch(3, a, queueEventOnly: true, screen: screen); yield return null;
            yield return new WaitForSecondsRealtime(0.28f);
            MoveTouch(3, b, queueEventOnly: true, screen: screen); yield return null;
            long after = Health(target);
            Assert.That(after, Is.LessThan(before));
            MoveTouch(3, a, queueEventOnly: true, screen: screen); yield return null;
            EndTouch(3, a, queueEventOnly: true, screen: screen); yield return null;
            Assert.That(Health(target), Is.EqualTo(after));
            Assert.That(session.LastResolvedHitCount, Is.EqualTo(1));
            Assert.That(world.Ink.Count, Is.GreaterThan(0));
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu);
            Assert.That(Object.FindAnyObjectByType<InkTrailView>(), Is.Null, "离开会话必须销毁墨网格。");
        }

        [UnityTest]
        public IEnumerator BombIgnoresOlderInkButNewInkConsumesStrokeAndBacklashesOnce()
        {
            yield return LoadBattle();
            // 用真实随机导演推进到炸弹，保持所有生成、生命周期及反噬回调仍来自生产世界。
            long bombId = SpawnBomb();
            Assert.That(world.TryGetEnemyController(bombId, out EnemyController bomb), Is.True);
            Vector2 center = bomb.transform.localPosition;
            long before = session.Player.Current.CurrentHp;
            double born = world.Ink.Time;
            world.Ink.Add(900, center + Vector2.left * 100, center + Vector2.right * 100, true);
            world.AdvanceInk(born + 0.6);
            Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(before), "出生时已有的墨不能被动惩罚玩家。");
            world.Ink.Add(901, center + Vector2.left * 100, center + Vector2.right * 100, true);
            world.AdvanceInk(born + 1.6);
            Assert.That(session.Player.Current.CurrentHp, Is.LessThan(before));
            Assert.That(world.TryGetEnemyController(bombId, out _), Is.False);
            for (int i = 0; i < world.Ink.Count; i++) Assert.That(world.Ink.GetSegment(i).StrokeId, Is.Not.EqualTo(901));
            long after = session.Player.Current.CurrentHp;
            world.AdvanceInk(born + 2.2);
            Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(after));
        }

        private IEnumerator LoadBattle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap);
            yield return WaitForScene(SceneNames.MainMenu);
            var results = new ResultService(GameplayConfigRuntime.Current, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest("T699Z2_" + Guid.NewGuid().ToString("N"), ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory, new BattleResultMetrics(100000L, 0, 0L, 0d)));
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu); yield return null;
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
            while (target == null && Time.realtimeSinceStartup < deadline)
            {
                foreach (var enemy in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                    if (enemy.IsAlive) { target = enemy; break; }
                if (target == null) yield return null;
            }
            Assert.That(target, Is.Not.Null);
            Private<MonoBehaviour>(session, "driver").enabled = false;
            world = Private<ProductionBattleWorld>(session, "world");
            foreach (var enemy in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                enemy.transform.localPosition = new Vector3(4000, 4000, 0);
            session.SwitchStance();
            Assert.That(session.Player.Current.StanceId, Is.EqualTo(ConfigIds.Stances.StanceTalisman));
        }

        private long SpawnBomb()
        {
            var battle = Private<BattleFlowCoordinator>(session, "battle");
            for (int step = 0; step < 3000; step++)
            {
                session.Advance(0.1f);
                foreach (var enemy in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                {
                    if (!enemy.IsAlive || !world.TryGetByHitTarget(enemy.Damage.HitTargetId, out long id, out _)) continue;
                    if (enemy.Definition.EnemyId == ConfigIds.Enemies.EnemyBombHazard) return id;
                    battle.NotifyEnemyRemoved(id); world.Release(id, PoolReleaseReason.Manual);
                }
            }
            Assert.Fail("真实无尽导演未生成配置炸弹。"); return 0;
        }
        private IEnumerator Draw(Touchscreen screen, int id, Vector2 a, Vector2 b)
        {
            BeginTouch(id, a, queueEventOnly: true, screen: screen); yield return null;
            MoveTouch(id, b, queueEventOnly: true, screen: screen); yield return null;
            EndTouch(id, b, queueEventOnly: true, screen: screen); yield return null;
        }
        private void PutTarget(Vector2 point)
        {
            target.transform.position = Camera.main.ScreenToWorldPoint(new Vector3(point.x, point.y, -Camera.main.transform.position.z));
            Physics2D.SyncTransforms();
        }
        private static long Health(EnemyController enemy) => enemy.Damage.CurrentHp + enemy.Damage.CurrentArmor;
        private static T Private<T>(object owner, string name) => (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        private static Vector2 ScreenPoint(float x, float y) => new Vector2(Screen.width * x, Screen.height * y);
        private static Vector2 Curve(int i)
        {
            float angle = i * Mathf.PI * 10 / 420f;
            float radius = 0.16f + i / 700f * 0.1f;
            return ScreenPoint(0.60f + Mathf.Cos(angle) * radius, 0.51f + Mathf.Sin(angle) * radius * Screen.width / Screen.height);
        }
        private static IEnumerator Capture(string name)
        {
            string path = Path.GetFullPath("artifacts/evals/T699Z2"); Directory.CreateDirectory(path);
            ScreenCapture.CaptureScreenshot(Path.Combine(path, name)); yield return new WaitForEndOfFrame();
        }
        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name)); yield return null;
        }
    }
}

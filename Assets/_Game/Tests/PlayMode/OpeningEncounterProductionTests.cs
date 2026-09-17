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
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode
{
    /// <summary>真实菜单/导演/路线/触屏/刀笔伤害端到端验证，不传送样板敌人或直接注入伤害代替操作。</summary>
    [Category("T699AA4")]
    public sealed class OpeningEncounterProductionTests : InputTestFixture
    {
        private ProductionBattleSession session;
        private ProductionBattleWorld world;
        private Transform root;
        private Touchscreen screen;
        private int touchId;

        [SetUp] public override void Setup()
        {
            // 前一非输入测试可能留下真实设备上的UI；必须在SaveAndReset前销毁其订阅。
            var battle = Object.FindAnyObjectByType<BattleCompositionRoot>();
            battle?.CurrentSession?.Dispose();
            foreach (var system in Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None))
                Object.DestroyImmediate(system.gameObject);
            session = null;
            GameplayConfigRuntime.ResetForTests(); AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests(); BattleLaunchContext.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey); base.Setup();
        }
        [TearDown] public override void TearDown()
        {
            // 输入沙箱恢复前先卸载绑定到沙箱设备的生产UI和会话，避免InputAction跨测试持有旧索引。
            session?.Dispose(); session = null;
            foreach (var system in Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None))
                Object.DestroyImmediate(system.gameObject);
            BattleLaunchContext.Clear(); PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
            PointerInputRuntime.ResetForTests(); AssetRegistryRuntime.ResetForTests(); GameplayConfigRuntime.ResetForTests(); base.TearDown();
        }

        [UnityTest]
        public IEnumerator OnePhysicalBladeStrokeClearsNaturalThreeEnemyDiagonal()
        {
            yield return LoadBattle(); AdvanceTo(4.6);
            var enemies = Targets(); Assert.That(enemies.Count, Is.EqualTo(3));
            enemies.Sort((a,b) => Center(a).x.CompareTo(Center(b).x));
            Vector2 a = Center(enemies[0]), b = Center(enemies[2]);
            Vector2 direction = (b-a).normalized;
            yield return Capture("blade-before.png");
            yield return Draw(a-direction*100, b+direction*100);
            foreach (var enemy in enemies) Assert.That(enemy.IsAlive, Is.False, "自然斜列应一刀三杀，不要求暴击/弱点/高连击。");
            Assert.That(session.CompletedStrokeCount, Is.EqualTo(1));
            Assert.That(session.LastResolvedHitCount, Is.EqualTo(3));
            yield return Capture("blade-after.png");
        }

        [UnityTest]
        public IEnumerator LaterQueueMembersWalkIntoReleasedInkAndDieBeforeItsExpiry()
        {
            yield return LoadBattle(); AdvanceClearingTo(14);
            session.SwitchStance(); Assert.That(session.Player.Current.StanceId, Is.EqualTo(ConfigIds.Stances.StanceTalisman));
            AdvanceTo(16.8);
            var enemies = Targets(); Assert.That(enemies.Count, Is.EqualTo(3));
            enemies.Sort((a,b) => Center(a).x.CompareTo(Center(b).x));
            Vector2 first = Center(enemies[0]);
            var later = enemies[2]; long hp = later.Damage.CurrentHp;
            Assert.That(Center(enemies[1]).x - first.x, Is.EqualTo(140).Within(.2));
            yield return Draw(first + Vector2.left*150, first + Vector2.right*30);
            Assert.That(later.Damage.CurrentHp, Is.EqualTo(hp), "末只尚未触及画线，不能提前算划击命中。");
            Assert.That(session.ActiveInkSegmentCount, Is.GreaterThan(0));
            yield return Capture("ink-queue-before.png");
            double releasedAt = session.GameplayTimestamp;
            float timeout = Time.realtimeSinceStartup + 10;
            while (session.GameplayTimestamp < releasedAt + 2.9 && later.IsAlive && Time.realtimeSinceStartup < timeout)
            { session.Advance(.05f); yield return null; }
            Assert.That(later.IsAlive, Is.False, "无新输入、无传送，后续成员应沿生产路线进入旧墨并被收割。");
            Assert.That(session.CompletedStrokeCount, Is.EqualTo(1));
            yield return Capture("ink-queue-after.png");
            AdvanceTo(releasedAt + 3.1); Assert.That(session.ActiveInkSegmentCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator BombAppearsAfterNinetyAndCanBeAvoidedWhileSlashingItsCompanion()
        {
            yield return LoadBattle(); AdvanceClearingTo(89.9);
            Assert.That(Targets().Find(x=>x.Definition.EnemyId==ConfigIds.Enemies.EnemyBombHazard), Is.Null);
            AdvanceTo(90.1);
            var bomb = Targets().Find(x=>x.Definition.EnemyId==ConfigIds.Enemies.EnemyBombHazard);
            Assert.That(bomb, Is.Not.Null);
            long hp = session.Player.Current.CurrentHp; AdvanceTo(93.1);
            var target = Targets().Find(x=>x.Definition.EnemyId==ConfigIds.Enemies.EnemyWheelZombie);
            Assert.That(target, Is.Not.Null);
            Vector2 point = Center(target);
            Assert.That(Vector2.Distance(Center(bomb),point), Is.GreaterThan(200));
            yield return Capture("bomb-safe-route.png");
            yield return Draw(point+Vector2.left*100,point+Vector2.right*100);
            Assert.That(target.IsAlive, Is.False);
            Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(hp));
            // 忽略炸弹即可自然消失；后续随机段不属于本测试，隔离它的成员而不跳过炸弹生命周期。
            double deadline = session.GameplayTimestamp + 12;
            for (int step=0;step<500&&bomb.IsAlive&&session.GameplayTimestamp<deadline;step++)
            { ClearExcept(bomb); session.Advance(.05f); }
            Assert.That(bomb.IsAlive, Is.False); Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(hp));
        }

        private IEnumerator Draw(Vector2 a, Vector2 b)
        {
            Physics2D.SyncTransforms(); int id = ++touchId;
            BeginTouch(id, ScreenPoint(a), queueEventOnly:true, screen:screen); yield return null;
            yield return new WaitForSecondsRealtime(.28f);
            for (int i=1;i<=10;i++) { MoveTouch(id,ScreenPoint(Vector2.Lerp(a,b,i/10f)),queueEventOnly:true,screen:screen);yield return null; }
            EndTouch(id,ScreenPoint(b),queueEventOnly:true,screen:screen); yield return null;
        }
        private Vector2 ScreenPoint(Vector2 p) => Camera.main.WorldToScreenPoint(root.TransformPoint(p));
        private Vector2 Center(EnemyController e) => root.InverseTransformPoint(e.GetComponent<EnemyBodyView>().Center);
        private List<EnemyController> Targets()
        {
            var result=new List<EnemyController>();
            foreach(var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) if(e.IsAlive)result.Add(e);
            return result;
        }
        private void AdvanceTo(double time)
        {
            for(int step=0;step<10000&&session.GameplayTimestamp+.00001<time;step++)session.Advance((float)Math.Min(.05,time-session.GameplayTimestamp));
            Assert.That(session.GameplayTimestamp,Is.EqualTo(time).Within(.01),"玩法时钟停滞，不能让测试在暂停或结算后死循环。");
        }
        private void AdvanceClearingTo(double time)
        {
            for(int step=0;step<10000&&session.GameplayTimestamp+.00001<time;step++){ClearExcept(null);session.Advance((float)Math.Min(.05,time-session.GameplayTimestamp));}
            Assert.That(session.GameplayTimestamp,Is.EqualTo(time).Within(.01));
        }
        private void ClearExcept(EnemyController keep)
        {
            foreach(var e in Targets()) if(e!=keep&&world.TryGetByHitTarget(e.Damage.HitTargetId,out long id,out _))
            { Private<BattleFlowCoordinator>(session,"battle").NotifyEnemyRemoved(id);world.Release(id,PoolReleaseReason.Manual); }
        }
        private IEnumerator LoadBattle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap);yield return WaitForScene(SceneNames.MainMenu);
            var results=new ResultService(GameplayConfigRuntime.Current,new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest("T699AA4_unlock",ConfigIds.Levels.Lv001Tutorial,BattleSettlement.Victory,new BattleResultMetrics(100000L,0,0L,0d)));
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu);yield return null;
            var menu=Object.FindAnyObjectByType<MainMenuCompositionRoot>();menu.View.StartButton.onClick.Invoke();
            foreach(var choice in menu.View.LevelChoices)if(choice.LevelId==ConfigIds.Levels.Lv002Endless)choice.Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            session=Object.FindAnyObjectByType<BattleCompositionRoot>().CurrentSession;
            float deadline=Time.realtimeSinceStartup+10;
            while(session.FlowState!=BattleFlowState.Playing&&Time.realtimeSinceStartup<deadline)
            {session.SetApplicationPaused(false);session.SetApplicationFocus(true);yield return null;}
            Assert.That(session.FlowState,Is.EqualTo(BattleFlowState.Playing));
            Private<MonoBehaviour>(session,"driver").enabled=false;
            world=Private<ProductionBattleWorld>(session,"world");root=Private<Transform>(world,"root");
            screen=InputSystem.AddDevice<Touchscreen>();
        }
        private static IEnumerator WaitForScene(string name)
        {float deadline=Time.realtimeSinceStartup+10;while(SceneManager.GetActiveScene().name!=name&&Time.realtimeSinceStartup<deadline)yield return null;Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo(name));yield return null;}
        private static IEnumerator Capture(string name)
        {yield return null;string p=Path.GetFullPath("artifacts/evals/T699AA4/"+name);Directory.CreateDirectory(Path.GetDirectoryName(p));ScreenCapture.CaptureScreenshot(p);yield return new WaitForEndOfFrame();}
        private static T Private<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    }
}

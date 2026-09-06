using System;
using System.Collections;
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

namespace OneStrokeDemon.Tests.PlayMode.T699Z1
{
    /// <summary>在真实Battle中验证触屏仲裁、抬手前命中、回划去重、短刀光与暂停清理。</summary>
    [Category("T699Z1")]
    public sealed class LiveBladeProductionTests : InputTestFixture
    {
        private ProductionBattleSession session;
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
        public IEnumerator TouchCommitsBeforeReleaseAndBacktrackingDoesNotRepeatDamage()
        {
            yield return LoadBattle();
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            Vector2 start = ScreenPoint(0.48f, 0.5f), end = ScreenPoint(0.73f, 0.5f);
            long before = target.Damage.CurrentHp;
            BeginTouch(1, start, queueEventOnly:true, screen:screen); yield return null;
            // 先在目标之外等加入窗口结束；之后逐段跨过敌人，命中不能等到抬手。
            yield return new WaitForSecondsRealtime(0.28f);
            for (int i=1;i<=8;i++)
            {
                MoveTouch(1, Vector2.Lerp(start,end,i/8f),queueEventOnly:true,screen:screen);
                yield return null;
            }
            Assert.That(target.Damage.CurrentHp, Is.LessThan(before), "触点仍按住时必须已经受伤。");
            long after=target.Damage.CurrentHp;
            Assert.That(session.CompletedStrokeCount, Is.Zero);
            Assert.That(session.LastResolvedHitCount, Is.EqualTo(1));
            StrokeTrailView view=ActiveBlade();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.ActiveBranchCount, Is.Zero);
            Assert.That(view.LineRenderer.widthCurve.Evaluate(0f), Is.LessThan(view.LineRenderer.widthCurve.Evaluate(0.5f)));
            string evidence=Path.GetFullPath("artifacts/evals/T699Z1"); Directory.CreateDirectory(evidence);
            ScreenCapture.CaptureScreenshot(Path.Combine(evidence,"live-blade.png"));
            yield return new WaitForEndOfFrame();
            MoveTouch(1,start,queueEventOnly:true,screen:screen);yield return null;
            EndTouch(1,start,queueEventOnly:true,screen:screen);yield return null;
            Assert.That(target.Damage.CurrentHp,Is.EqualTo(after),"回划和抬手不得再伤害同一目标。");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(ActiveBlade(),Is.Null,"刀光到期应完全回池。");
        }

        [UnityTest]
        public IEnumerator SecondFingerCancelsPendingSlashAndQuickSingleReleaseStillHits()
        {
            yield return LoadBattle();
            Touchscreen screen=InputSystem.AddDevice<Touchscreen>();
            Vector2 start=ScreenPoint(0.48f,0.5f),end=ScreenPoint(0.73f,0.5f);
            long before=target.Damage.CurrentHp;
            BeginTouch(1,start,queueEventOnly:true,screen:screen);yield return null;
            MoveTouch(1,end,queueEventOnly:true,screen:screen);yield return null;
            Assert.That(target.Damage.CurrentHp,Is.EqualTo(before));
            BeginTouch(2,ScreenPoint(0.72f,0.7f),queueEventOnly:true,screen:screen);yield return null;
            yield return new WaitForSecondsRealtime(0.28f);
            EndTouch(1,end,queueEventOnly:true,screen:screen);
            EndTouch(2,ScreenPoint(0.72f,0.7f),queueEventOnly:true,screen:screen);yield return null;
            Assert.That(target.Damage.CurrentHp,Is.EqualTo(before),"多指失败也不能退回普通攻击。");
            BeginTouch(3,start,queueEventOnly:true,screen:screen);yield return null;
            MoveTouch(3,end,queueEventOnly:true,screen:screen);yield return null;
            EndTouch(3,end,queueEventOnly:true,screen:screen);yield return null;
            Assert.That(target.Damage.CurrentHp,Is.LessThan(before),"短单指抬手应立即提交。");
        }

        [UnityTest]
        public IEnumerator FastLengthLimitDoesNotBypassMultiTouchArbitration()
        {
            yield return LoadBattle();
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            Vector2 start = ScreenPoint(0.48f, 0.5f);
            long before = target.Damage.CurrentHp;
            BeginTouch(1, start, queueEventOnly: true, screen: screen); yield return null;
            MoveTouch(1, ScreenPoint(0.73f, 0.5f), queueEventOnly: true, screen: screen); yield return null;
            MoveTouch(1, ScreenPoint(0.18f, 0.65f), queueEventOnly: true, screen: screen); yield return null;
            MoveTouch(1, ScreenPoint(0.88f, 0.65f), queueEventOnly: true, screen: screen); yield return null;
            Assert.That(session.CompletedStrokeCount, Is.EqualTo(1), "足够长的快速轨迹应达到采样上限。");
            Assert.That(target.Damage.CurrentHp, Is.EqualTo(before));
            BeginTouch(2, ScreenPoint(0.8f, 0.7f), queueEventOnly: true, screen: screen); yield return null;
            yield return new WaitForSecondsRealtime(0.28f);
            session.Advance(0.001f);
            EndTouch(1, ScreenPoint(0.88f, 0.65f), queueEventOnly: true, screen: screen);
            EndTouch(2, ScreenPoint(0.8f, 0.7f), queueEventOnly: true, screen: screen); yield return null;
            Assert.That(target.Damage.CurrentHp, Is.EqualTo(before), "自动完成的候选也必须可被第二指取消。");
            Assert.That(ActiveBlade(), Is.Null);
        }

        [UnityTest]
        public IEnumerator PauseCancelsPendingDamageAndNextStrokeCanAttack()
        {
            yield return LoadBattle();
            Touchscreen screen=InputSystem.AddDevice<Touchscreen>();
            Vector2 start=ScreenPoint(0.48f,0.5f),end=ScreenPoint(0.73f,0.5f);
            long before=target.Damage.CurrentHp;
            BeginTouch(1,start,queueEventOnly:true,screen:screen);yield return null;
            MoveTouch(1,end,queueEventOnly:true,screen:screen);yield return null;
            session.SetPlayerPaused(true);yield return new WaitForSecondsRealtime(0.28f);
            session.SetPlayerPaused(false);
            EndTouch(1,end,queueEventOnly:true,screen:screen);yield return null;
            Assert.That(target.Damage.CurrentHp,Is.EqualTo(before));
            BeginTouch(2,start,queueEventOnly:true,screen:screen);yield return null;
            MoveTouch(2,end,queueEventOnly:true,screen:screen);yield return null;
            EndTouch(2,end,queueEventOnly:true,screen:screen);yield return null;
            Assert.That(target.Damage.CurrentHp,Is.LessThan(before));
        }

        private IEnumerator LoadBattle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap);
            yield return WaitForScene(SceneNames.MainMenu);
            var config=GameplayConfigRuntime.Current;
            var results=new ResultService(config,new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest("T699Z1_"+Guid.NewGuid().ToString("N"),ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory,new BattleResultMetrics(100000L,0,0L,0d)));
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu);
            yield return null;
            var menu=Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            menu.View.StartButton.onClick.Invoke();
            foreach(var choice in menu.View.LevelChoices)
                if(choice.LevelId==ConfigIds.Levels.Lv002Endless)choice.Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            session=Object.FindAnyObjectByType<BattleCompositionRoot>().CurrentSession;
            float deadline=Time.realtimeSinceStartup+10f;
            while(session.FlowState!=BattleFlowState.Playing&&Time.realtimeSinceStartup<deadline)
            {session.SetApplicationPaused(false);session.SetApplicationFocus(true);yield return null;}
            Assert.That(session.FlowState,Is.EqualTo(BattleFlowState.Playing));
            while(target==null&&Time.realtimeSinceStartup<deadline)
            {
                foreach(var enemy in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                    if(enemy.IsAlive) {target=enemy;break;}
                if(target==null)yield return null;
            }
            Assert.That(target,Is.Not.Null);
            ((MonoBehaviour)typeof(ProductionBattleSession).GetField("driver",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(session)).enabled=false;
            foreach(var enemy in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                enemy.transform.localPosition=new Vector3(4000f,4000f,0f);
            Vector2 center=ScreenPoint(0.62f,0.5f);
            target.transform.position=Camera.main.ScreenToWorldPoint(new Vector3(center.x,center.y,-Camera.main.transform.position.z));
            Physics2D.SyncTransforms();
        }

        private static Vector2 ScreenPoint(float x,float y)=>new Vector2(Screen.width*x,Screen.height*y);
        private static StrokeTrailView ActiveBlade()
        {
            foreach(var view in Object.FindObjectsByType<StrokeTrailView>(FindObjectsSortMode.None))
                if(view.IsActive&&view.StanceId==ConfigIds.Stances.StanceBlade)return view;
            return null;
        }
        private static IEnumerator WaitForScene(string name)
        {
            float deadline=Time.realtimeSinceStartup+10f;
            while(SceneManager.GetActiveScene().name!=name&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo(name));
            yield return null;
        }
    }
}

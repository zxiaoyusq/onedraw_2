using System;
using System.Collections;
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
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699Q
{
    /// <summary>从生产入口验证圆阵Tick、CD中普通命中与三张非阻塞状态卡。</summary>
    [Category("T699Q")]
    public sealed class ProductionCircleCooldownPlayModeTests : InputTestFixture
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
        public IEnumerator RealTwoFingerUpDamageBandTicksRejectsReplacementAndHudNeverBlocksInput()
        {
            BattleCompositionRoot root = null;
            ProductionBattleSession session = null;
            yield return LoadLevel(ConfigIds.Levels.Lv002Endless, found =>
            {
                root = found;
                session = found.CurrentSession;
            });
            EnemyController enemy = null;
            yield return WaitForEnemy(ConfigIds.Enemies.EnemyFireFish, found => enemy = found);

            GestureCooldownHudRuntime hud = session.GestureCooldownHud;
            Assert.That(hud.Cards.Count, Is.EqualTo(3));
            Assert.That(hud.Snapshots[0].Status, Is.EqualTo(GestureCooldownCardStatus.Ready));
            Assert.That(hud.Snapshots[1].Status, Is.EqualTo(GestureCooldownCardStatus.Ready));
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Ready));
            Assert.That(hud.Root.GetComponentsInChildren<Button>(true), Is.Empty);
            foreach (Graphic graphic in hud.Root.GetComponentsInChildren<Graphic>(true))
            {
                Assert.That(graphic.raycastTarget, Is.False, graphic.name);
            }

            Vector2 cardScreen = RectTransformUtility.WorldToScreenPoint(
                null,
                hud.Cards[1].RectTransform.TransformPoint(hud.Cards[1].RectTransform.rect.center));
            Assert.That(
                new EventSystemPointerUiBlocker().IsBlocked(
                    cardScreen,
                    InputSystemPointerAdapter.MousePointerId),
                Is.False,
                "CD卡不得被UGUI射线视为画笔输入阻挡。");

            MonoBehaviour driver = GetPrivateField<MonoBehaviour>(session, "driver");
            driver.enabled = false;
            yield return DrawCircle(
                new Vector2(Screen.width * 0.68f, Screen.height * 0.56f),
                Mathf.Min(Screen.width, Screen.height) * 0.13f,
                session);
            Assert.That(session.TryGetPersistentField(GestureType.Circle, out PersistentFieldSnapshot field), Is.True);
            Assert.That(field.FieldId, Is.EqualTo(ConfigIds.PersistentFields.FieldCircleDamage));
            Assert.That(session.CircleDamageFieldView.IsVisible, Is.True);
            Assert.That(session.CircleDamageFieldView.EdgeRenderer.positionCount, Is.EqualTo(4));
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Cooling));
            double cooldownUntil = session.GetSkillCooldown(ConfigIds.Skills.SkillCircleField).CooldownUntil;
            long activationId = field.ActivationId;

            enemy.transform.localPosition = field.SpatialResult.CenterReferencePixels;
            Physics2D.SyncTransforms();
            long hpBeforeTick = enemy.Damage.CurrentHp;
            session.Advance(0.49f);
            Assert.That(enemy.Damage.CurrentHp, Is.EqualTo(hpBeforeTick));
            enemy.transform.localPosition = field.SpatialResult.CenterReferencePixels;
            Physics2D.SyncTransforms();
            session.Advance(0.01f);
            Assert.That(enemy.Damage.CurrentHp, Is.EqualTo(hpBeforeTick - field.CircleDamage.TickDamage));

            enemy.transform.localPosition = field.SpatialResult.CenterReferencePixels +
                                            Vector2.right * (field.SpatialResult.RadiusReferencePixels + 300f);
            Physics2D.SyncTransforms();
            long hpOutside = enemy.Damage.CurrentHp;
            session.Advance(0.5f);
            Assert.That(enemy.Damage.CurrentHp, Is.EqualTo(hpOutside), "离开圆阵后必须立即停止Tick");

            session.SetPlayerPaused(true);
            enemy.transform.localPosition = field.SpatialResult.CenterReferencePixels;
            Physics2D.SyncTransforms();
            session.Advance(1f);
            Assert.That(enemy.Damage.CurrentHp, Is.EqualTo(hpOutside), "暂停不推进玩法Tick");
            session.SetPlayerPaused(false);
            session.SetApplicationFocus(true);

            // 在旧伤害带外侧再次双指上滑：技能CD拒绝替换旧场域，且不产生普通笔迹。
            enemy.transform.localPosition = field.SpatialResult.CenterReferencePixels +
                                            Vector2.left * (field.SpatialResult.RadiusReferencePixels + 420f);
            Physics2D.SyncTransforms();
            Vector2 enemyScreen = Camera.main.WorldToScreenPoint(enemy.transform.position);
            float redrawRadius = Mathf.Min(Screen.width, Screen.height) * 0.12f;
            Vector2 redrawCenter = enemyScreen - Vector2.right * redrawRadius;
            int completedBeforeRedraw = session.CompletedStrokeCount;
            yield return DrawCircle(redrawCenter, redrawRadius, session);

            Assert.That(session.CompletedStrokeCount, Is.EqualTo(completedBeforeRedraw),
                "多指技能输入不得进入普通单笔笔迹流水线。");
            Assert.That(session.TryGetPersistentField(GestureType.Circle, out PersistentFieldSnapshot afterReject), Is.True);
            Assert.That(afterReject.ActivationId, Is.EqualTo(activationId));
            Assert.That(session.GetSkillCooldown(ConfigIds.Skills.SkillCircleField).CooldownUntil,
                Is.EqualTo(cooldownUntil));
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Rejected));

            hud.Advance(cooldownUntil);
            Assert.That(hud.Snapshots[2].Status, Is.EqualTo(GestureCooldownCardStatus.Completed));

            uint generation = root.SessionGeneration;
            session.Restart();
            yield return null;
            Assert.That(root.SessionGeneration, Is.Not.EqualTo(generation));
            Assert.That(root.CurrentSession.GestureCooldownHud.Snapshots[0].Status,
                Is.EqualTo(GestureCooldownCardStatus.Ready));
            Assert.That(root.CurrentSession.GestureCooldownHud.Snapshots[1].Status,
                Is.EqualTo(GestureCooldownCardStatus.Ready));
            Assert.That(root.CurrentSession.GestureCooldownHud.Snapshots[2].Status,
                Is.EqualTo(GestureCooldownCardStatus.Ready));
        }

        private IEnumerator DrawCircle(
            Vector2 center,
            float radius,
            ProductionBattleSession manuallyAdvancedSession = null)
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            var starts = new[]
            {
                center + new Vector2(-radius * 0.5f, -radius),
                center + new Vector2(radius * 0.5f, -radius),
            };
            var ends = new[]
            {
                center + new Vector2(-radius * 0.5f, radius),
                center + new Vector2(radius * 0.5f, radius),
            };
            BeginTouch(6990, starts[0], queueEventOnly: true, screen: touchscreen);
            BeginTouch(6991, starts[1], queueEventOnly: true, screen: touchscreen);
            yield return null;
            manuallyAdvancedSession?.Advance(0f);
            for (int sample = 1; sample <= 4; sample++)
            {
                MoveTouch(6990, Vector2.Lerp(starts[0], ends[0], sample / 4f),
                    queueEventOnly: true, screen: touchscreen);
                MoveTouch(6991, Vector2.Lerp(starts[1], ends[1], sample / 4f),
                    queueEventOnly: true, screen: touchscreen);
                yield return null;
                manuallyAdvancedSession?.Advance(0f);
            }

            EndTouch(6990, ends[0], queueEventOnly: true, screen: touchscreen);
            EndTouch(6991, ends[1], queueEventOnly: true, screen: touchscreen);
            yield return null;
            manuallyAdvancedSession?.Advance(0f);
            InputSystem.RemoveDevice(touchscreen);
        }

        private static IEnumerator LoadLevel(
            string levelId,
            Action<BattleCompositionRoot> assign)
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            IConfigProvider config = GameplayConfigRuntime.Current;
            var results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest(
                $"T699Q_unlock_{levelId}",
                ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory,
                new BattleResultMetrics(100000L, 0, 0L, 0d)));

            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            MainMenuCompositionRoot menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(menu, Is.Not.Null);
            menu.View.StartButton.onClick.Invoke();
            FindChoice(menu.View, levelId).Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            BattleCompositionRoot root = Object.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(root, Is.Not.Null);
            assign(root);
            yield return WaitForPlaying(root.CurrentSession);
            EndlessProductionTestSetup.AdvanceToTemplate(root.CurrentSession, ConfigIds.EncounterTemplates.EncOpenFrontback);
        }

        private static IEnumerator WaitForEnemy(string enemyId, Action<EnemyController> assign)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline)
            {
                EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
                for (int index = 0; index < enemies.Length; index++)
                {
                    if (enemies[index].IsAlive &&
                        string.Equals(enemies[index].Definition.EnemyId, enemyId, StringComparison.Ordinal))
                    {
                        assign(enemies[index]);
                        yield break;
                    }
                }

                yield return null;
            }

            Assert.Fail($"Timed out waiting for enemy '{enemyId}'.");
        }

        private static MainMenuLevelChoice FindChoice(MainMenuView view, string levelId)
        {
            for (int index = 0; index < view.LevelChoices.Count; index++)
            {
                if (string.Equals(view.LevelChoices[index].LevelId, levelId, StringComparison.Ordinal))
                {
                    return view.LevelChoices[index];
                }
            }

            Assert.Fail($"Missing configured level choice '{levelId}'.");
            return null;
        }

        private static IEnumerator WaitForPlaying(ProductionBattleSession session)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (session.FlowState != BattleFlowState.Playing && Time.realtimeSinceStartup < deadline)
            {
                session.SetApplicationPaused(false);
                session.SetApplicationFocus(true);
                yield return null;
            }

            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (!string.Equals(SceneManager.GetActiveScene().name, sceneName, StringComparison.Ordinal) &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName));
        }

        private static T GetPrivateField<T>(object owner, string fieldName)
        {
            FieldInfo field = owner.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            return (T)field.GetValue(owner);
        }
    }
}

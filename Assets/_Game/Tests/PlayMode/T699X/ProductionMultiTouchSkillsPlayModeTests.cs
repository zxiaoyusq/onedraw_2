using System;
using System.Collections;
using System.Collections.Generic;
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
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699X
{
    /// <summary>从Bootstrap生产入口验证三种真实Touch手势、持续减速与冷却拒绝。</summary>
    [Category("T699X")]
    [Category("T699X1")]
    [Category("T699X2")]
    public sealed class ProductionMultiTouchSkillsPlayModeTests : InputTestFixture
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
        public IEnumerator RealTouchesCreateDefenseSlowAndDamageWhileRejectingInvalidAndCooldownInputs()
        {
            ProductionBattleSession session = null;
            yield return LoadEndless(root => session = root.CurrentSession);
            MonoBehaviour driver = GetPrivateField<MonoBehaviour>(session, "driver");
            driver.enabled = false;
            ProductionBattleWorld world = GetPrivateField<ProductionBattleWorld>(session, "world");
            EnemyController current = FindAliveEnemy();
            Assert.That(current, Is.Not.Null);
            LevelSpawnRequest entrantRequest = ReadAnySpawnRequest(world);

            yield return Swipe(
                2,
                MultiTouchGestureDirection.Down,
                travelScreenRatio: 0.08f);
            Assert.That(session.ActivePersistentFieldCount, Is.Zero,
                "位移不足的双指轨迹不得创建防御场域。");
            Assert.That(session.GetSkillCooldown(ConfigIds.Skills.SkillSquareWall).IsReady, Is.True);

            yield return Swipe(2, MultiTouchGestureDirection.Down);
            Assert.That(session.TryGetPersistentField(
                GestureType.Square,
                out PersistentFieldSnapshot wall), Is.True);
            Assert.That(wall.FieldId, Is.EqualTo(ConfigIds.PersistentFields.FieldSquareWall));
            Assert.That(wall.SpatialResult.VertexCount, Is.GreaterThan(2));
            Assert.That(wall.SpatialResult.IsClosedPath, Is.False);
            Assert.That(session.SquareWallView.IsVisible, Is.True);
            Assert.That(session.SquareWallView.EdgeRenderer.loop, Is.False);
            Assert.That(session.SquareWallView.EdgeRenderer.positionCount,
                Is.EqualTo(wall.SpatialResult.VertexCount));
            StrokeTrailView defenseTrace = FindLatestActiveMultiTouchTrail();
            Assert.That(defenseTrace, Is.Not.Null, "双指下滑松手后必须保留一条完成轨迹用于淡出。");
            Assert.That(defenseTrace.SourcePoints, Has.Count.EqualTo(wall.SpatialResult.VertexCount));
            for (int index = 0; index < wall.SpatialResult.VertexCount; index += 1)
            {
                Assert.That(defenseTrace.SourcePoints[index],
                    Is.EqualTo(wall.SpatialResult.GetVertex(index)));
            }

            yield return PinchIn();
            Assert.That(current.Buffs.TryGet(
                ConfigIds.Buffs.BuffSlow30,
                out EnemyBuffSnapshot currentSlow), Is.True);
            Assert.That(currentSlow.Magnitude, Is.EqualTo(0.3f));
            Assert.That(current.MovementMultiplier, Is.EqualTo(0.7d).Within(0.000001d));

            Assert.That(world.TrySpawn(entrantRequest, out long entrantId), Is.True);
            Assert.That(world.TryGetEnemyController(entrantId, out EnemyController entrant), Is.True);
            Assert.That(entrant.Buffs.TryGet(
                ConfigIds.Buffs.BuffSlow30,
                out EnemyBuffSnapshot entrantSlow), Is.True,
                "减速窗口内新出生的敌人必须获得同一配置Buff的剩余时长。");
            Assert.That(entrantSlow.ExpiresAt, Is.LessThanOrEqualTo(currentSlow.ExpiresAt + 0.05d));
            Assert.That(entrant.MovementMultiplier, Is.EqualTo(0.7d).Within(0.000001d));

            yield return Swipe(2, MultiTouchGestureDirection.Up);
            Assert.That(session.TryGetPersistentField(
                GestureType.Circle,
                out PersistentFieldSnapshot damage), Is.True);
            Assert.That(damage.FieldId, Is.EqualTo(ConfigIds.PersistentFields.FieldCircleDamage));
            Assert.That(damage.SpatialResult.VertexCount, Is.EqualTo(4));
            Assert.That(session.CircleDamageFieldView.IsVisible, Is.True);
            Assert.That(session.CircleDamageFieldView.EdgeRenderer.positionCount, Is.EqualTo(4));
            StrokeTrailView damageTrace = FindLatestActiveMultiTouchTrail();
            Assert.That(damageTrace, Is.Not.Null, "双指上滑松手后必须保留一条完成轨迹用于淡出。");
            Assert.That(damageTrace.SourcePoints, Has.Count.GreaterThan(2));
            long activationId = damage.ActivationId;
            double cooldownUntil = session.GetSkillCooldown(
                ConfigIds.Skills.SkillCircleField).CooldownUntil;

            current.transform.localPosition = damage.SpatialResult.CenterReferencePixels;
            Physics2D.SyncTransforms();
            long hpBefore = current.Damage.CurrentHp;
            session.Advance(damage.CircleDamage.TickIntervalSeconds);
            Assert.That(current.Damage.CurrentHp,
                Is.EqualTo(hpBefore - damage.CircleDamage.TickDamage));

            yield return Swipe(2, MultiTouchGestureDirection.Up);
            Assert.That(session.TryGetPersistentField(
                GestureType.Circle,
                out PersistentFieldSnapshot afterReject), Is.True);
            Assert.That(afterReject.ActivationId, Is.EqualTo(activationId));
            Assert.That(session.GetSkillCooldown(ConfigIds.Skills.SkillCircleField).CooldownUntil,
                Is.EqualTo(cooldownUntil));
            Assert.That(session.ActivePersistentFieldCount, Is.EqualTo(2));
        }

        private IEnumerator Swipe(
            int fingerCount,
            MultiTouchGestureDirection direction,
            float travelScreenRatio = 0.32f)
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            float centerX = Screen.width * 0.62f;
            float spacing = Screen.width * 0.09f;
            float startY = Screen.height * (direction == MultiTouchGestureDirection.Down ? 0.72f : 0.30f);
            float sign = direction == MultiTouchGestureDirection.Down ? -1f : 1f;
            float endY = startY + (Screen.height * travelScreenRatio * sign);
            var starts = new Vector2[fingerCount];
            var ends = new Vector2[fingerCount];
            float firstX = centerX - ((fingerCount - 1) * spacing * 0.5f);
            for (int index = 0; index < fingerCount; index++)
            {
                starts[index] = new Vector2(firstX + (index * spacing), startY);
                ends[index] = new Vector2(firstX + (index * spacing), endY);
                BeginTouch(100 + index, starts[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            for (int sample = 1; sample <= 4; sample++)
            {
                for (int index = 0; index < fingerCount; index++)
                {
                    MoveTouch(
                        100 + index,
                        Vector2.Lerp(starts[index], ends[index], sample / 4f) +
                        Vector2.right * (Screen.width * 0.09f * Mathf.Sin(sample / 4f * Mathf.PI)),
                        queueEventOnly: true,
                        screen: touchscreen);
                }

                yield return null;
            }

            for (int index = 0; index < fingerCount; index++)
            {
                EndTouch(100 + index, ends[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            InputSystem.RemoveDevice(touchscreen);
        }

        private IEnumerator PinchIn()
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            Vector2 center = new Vector2(Screen.width * 0.62f, Screen.height * 0.52f);
            float startSpacing = Screen.height * 0.45f;
            float endSpacing = Screen.height * 0.02f;
            var starts = new[]
            {
                center + Vector2.down * (startSpacing * 0.5f),
                center + Vector2.up * (startSpacing * 0.5f),
            };
            var ends = new[]
            {
                center + Vector2.down * (endSpacing * 0.5f),
                center + Vector2.up * (endSpacing * 0.5f),
            };
            for (int index = 0; index < starts.Length; index++)
            {
                BeginTouch(200 + index, starts[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            for (int sample = 1; sample <= 4; sample++)
            {
                for (int index = 0; index < starts.Length; index++)
                {
                    MoveTouch(
                        200 + index,
                        Vector2.Lerp(starts[index], ends[index], sample / 4f),
                        queueEventOnly: true,
                        screen: touchscreen);
                }

                yield return null;
            }

            for (int index = 0; index < starts.Length; index++)
            {
                EndTouch(200 + index, ends[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            InputSystem.RemoveDevice(touchscreen);
        }

        private static IEnumerator LoadEndless(Action<BattleCompositionRoot> assign)
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            IConfigProvider config = GameplayConfigRuntime.Current;
            var results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest(
                $"T699X_unlock_{Guid.NewGuid():N}",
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
            assign(root);
            yield return WaitForPlaying(root.CurrentSession);
            yield return WaitForEnemy();
        }

        private static LevelSpawnRequest ReadAnySpawnRequest(ProductionBattleWorld world)
        {
            var active = GetPrivateField<IDictionary>(world, "active");
            foreach (object item in active.Values)
            {
                PropertyInfo request = item.GetType().GetProperty(
                    "Request",
                    BindingFlags.Instance | BindingFlags.Public);
                Assert.That(request, Is.Not.Null);
                return (LevelSpawnRequest)request.GetValue(item);
            }

            Assert.Fail("Production world must contain an active spawn request.");
            return default;
        }

        private static EnemyController FindAliveEnemy()
        {
            EnemyController[] enemies = Object.FindObjectsByType<EnemyController>();
            for (int index = 0; index < enemies.Length; index++)
            {
                if (enemies[index].IsAlive)
                {
                    return enemies[index];
                }
            }

            return null;
        }

        private static StrokeTrailView FindLatestActiveMultiTouchTrail()
        {
            StrokeTrailView latest = null;
            StrokeTrailView[] views = Object.FindObjectsByType<StrokeTrailView>(
                FindObjectsSortMode.None);
            for (int index = 0; index < views.Length; index += 1)
            {
                StrokeTrailView candidate = views[index];
                if (!candidate.IsActive || (candidate.StrokeId & (1UL << 63)) == 0UL)
                {
                    continue;
                }

                if (latest == null || candidate.ActivationSequence > latest.ActivationSequence)
                {
                    latest = candidate;
                }
            }

            return latest;
        }

        private static IEnumerator WaitForEnemy()
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (FindAliveEnemy() == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(FindAliveEnemy(), Is.Not.Null);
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

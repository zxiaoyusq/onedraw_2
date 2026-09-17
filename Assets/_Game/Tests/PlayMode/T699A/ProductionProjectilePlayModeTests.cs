using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Bootstrap;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699A
{
    // 验证生产Battle中的弹体可见移动、碰撞扣血与真实画笔击落闭环。
    [Category("T699A")]
    public sealed class ProductionProjectilePlayModeTests : InputTestFixture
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
        public IEnumerator VisibleSlowProjectileDamagesPlayerOnlyOnImpact()
        {
            ProductionBattleSession session = null;
            yield return LoadLevel(
                ConfigIds.Levels.Lv002Endless,
                found => session = found);
            ProjectileController projectile = null;
            yield return WaitForProjectile(
                session,
                ConfigIds.Projectiles.ProjGhostFire,
                found => projectile = found);
            GetPrivateField<MonoBehaviour>(session, "driver").enabled = false;
            ReleaseOtherProjectiles(session, projectile);
            ReleaseAllEnemies(session);

            Assert.That(
                projectile.Rules.ProjectileId,
                Is.EqualTo(ConfigIds.Projectiles.ProjGhostFire));
            Assert.That(projectile.Rules.SpeedReferencePixelsPerSecond, Is.EqualTo(180f));
            Assert.That(projectile.Ownership.CurrentOwner.Faction, Is.EqualTo(ProjectileFaction.Enemy));
            SpriteRenderer renderer = projectile.GetComponentInChildren<SpriteRenderer>(true);
            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.sprite, Is.Not.Null);
            Assert.That(renderer.enabled, Is.True);
            Assert.That(renderer.sortingLayerName, Is.EqualTo("Projectiles"));

            Vector2 initialScreen = Camera.main.WorldToScreenPoint(projectile.transform.position);
            Assert.That(initialScreen.x, Is.GreaterThan(Screen.width * 0.5f));
            Assert.That(initialScreen.x, Is.LessThanOrEqualTo(Screen.width));
            Assert.That(initialScreen.y, Is.InRange(0f, (float)Screen.height));
            float initialX = projectile.ReferencePosition.x;
            long configuredDamage = projectile.Rules.Damage;
            long hpBefore = session.Player.Current.CurrentHp;
            string damageSource = string.Empty;
            session.Player.CombatEventPublished += combatEvent =>
            {
                if (combatEvent.EventType == PlayerCombatEventType.HpChanged &&
                    combatEvent.SignedAmount < 0L)
                {
                    damageSource = combatEvent.SourceId;
                }
            };

            session.Advance(0.25f);
            ReleaseAllEnemies(session);
            yield return null;

            Assert.That(projectile.ReferencePosition.x, Is.LessThan(initialX));
            Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(hpBefore));
            Assert.That(
                projectile.HitCollider.bounds.Intersects(
                    session.Player.GetComponent<Collider2D>().bounds),
                Is.False);

            for (int step = 0; step < 220 && session.Player.Current.CurrentHp == hpBefore; step++)
            {
                session.Advance(0.05f);
                ReleaseAllEnemies(session);
            }

            Assert.That(
                session.Player.Current.CurrentHp,
                Is.EqualTo(hpBefore - configuredDamage));
            Assert.That(damageSource, Is.EqualTo(ConfigIds.Projectiles.ProjGhostFire));
            Assert.That(projectile.IsActive, Is.False);
            Assert.That(projectile.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator RealHorizontalStrokeCutsNonReflectableSoulShardProjectile()
        {
            ProductionBattleSession session = null;
            yield return LoadLevel(
                ConfigIds.Levels.Lv002Endless,
                found => session = found);
            yield return WaitForEnemyAndSpawnProjectile(
                session,
                ConfigIds.Enemies.EnemyFireFish,
                ConfigIds.Projectiles.ProjSoulShard);
            ProjectileController projectile = null;
            yield return WaitForProjectile(
                session,
                ConfigIds.Projectiles.ProjSoulShard,
                found => projectile = found);
            session.SwitchStance();
            Assert.That(
                session.Player.Current.StanceId,
                Is.EqualTo(ConfigIds.Stances.StanceTalisman));

            Assert.That(
                projectile.Rules.ProjectileId,
                Is.EqualTo(ConfigIds.Projectiles.ProjSoulShard));
            Assert.That(projectile.Rules.Cuttable, Is.True);
            Assert.That(projectile.Rules.Reflectable, Is.False);
            int countBefore = session.ActiveProjectileCount;
            int strokesBefore = session.CompletedStrokeCount;

            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Vector2 screenPoint = Camera.main.WorldToScreenPoint(projectile.transform.position);
            Vector2 start = new Vector2(
                Mathf.Max(1f, screenPoint.x - 100f),
                screenPoint.y);
            Vector2 end = new Vector2(
                Mathf.Min(Screen.width - 1f, screenPoint.x + 100f),
                screenPoint.y);
            Assert.That(start.x, Is.GreaterThan(0f));
            Assert.That(end.x, Is.LessThan(Screen.width));
            Assert.That(screenPoint.y, Is.InRange(0f, (float)Screen.height));

            Set(mouse.position, start, queueEventOnly: true);
            Press(mouse.leftButton, queueEventOnly: true);
            yield return null;
            Set(mouse.position, screenPoint, queueEventOnly: true);
            yield return null;
            Set(mouse.position, end, queueEventOnly: true);
            Release(mouse.leftButton, queueEventOnly: true);
            yield return null;

            Assert.That(session.CompletedStrokeCount, Is.EqualTo(strokesBefore + 1));
            Assert.That(session.LastResolvedHitCount, Is.GreaterThan(0));
            Assert.That(projectile.IsActive, Is.False);
            Assert.That(projectile.gameObject.activeSelf, Is.False);
            Assert.That(session.ActiveProjectileCount, Is.LessThan(countBefore));
        }

        private static IEnumerator LoadLevel(
            string levelId,
            Action<ProductionBattleSession> assign)
        {
            yield return SceneManager.LoadSceneAsync(
                SceneNames.Bootstrap,
                LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            IConfigProvider config = GameplayConfigRuntime.Current;
            var results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest(
                $"T699A_unlock_normal_{levelId}",
                ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory,
                new BattleResultMetrics(100000L, 0, 0L, 0d)));
            string tutorialId = config.GetLevel(levelId).TutorialId;
            if (!string.IsNullOrEmpty(tutorialId))
            {
                results.MarkTutorialCompleted(tutorialId);
            }

            Assert.That(results.Current.IsLevelUnlocked(levelId), Is.True);
            yield return SceneManager.LoadSceneAsync(
                SceneNames.MainMenu,
                LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            MainMenuCompositionRoot menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(menu, Is.Not.Null);
            menu.View.StartButton.onClick.Invoke();
            MainMenuLevelChoice choice = FindChoice(menu.View, levelId);
            Assert.That(choice.Button.interactable, Is.True);
            choice.Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            BattleCompositionRoot root = Object.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(root, Is.Not.Null);
            Assert.That(root.CurrentSession, Is.Not.Null);
            Assert.That(root.CurrentSession.LevelId, Is.EqualTo(levelId));
            assign(root.CurrentSession);
            yield return WaitForPlaying(root.CurrentSession);
            EndlessProductionTestSetup.AdvanceToTemplate(root.CurrentSession, ConfigIds.EncounterTemplates.EncOpenFrontback);
        }

        private static MainMenuLevelChoice FindChoice(MainMenuView view, string levelId)
        {
            for (int index = 0; index < view.LevelChoices.Count; index++)
            {
                if (string.Equals(
                        view.LevelChoices[index].LevelId,
                        levelId,
                        StringComparison.Ordinal))
                {
                    return view.LevelChoices[index];
                }
            }

            Assert.Fail($"Missing configured level choice '{levelId}'.");
            return null;
        }

        private static IEnumerator WaitForPlaying(ProductionBattleSession session)
        {
            // Test Runner 窗口失焦不代表被测玩家主动离开游戏，等待期间持续模拟前台状态。
            session.SetApplicationPaused(false);
            session.SetApplicationFocus(true);
            float deadline = Time.realtimeSinceStartup + 6f;
            while (session.FlowState != BattleFlowState.Playing &&
                   Time.realtimeSinceStartup < deadline)
            {
                session.SetApplicationPaused(false);
                session.SetApplicationFocus(true);
                yield return null;
            }

            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
        }

        private static IEnumerator WaitForProjectile(
            ProductionBattleSession session,
            string projectileId,
            Action<ProjectileController> assign)
        {
            float deadline = Time.realtimeSinceStartup + 9f;
            while (Time.realtimeSinceStartup < deadline)
            {
                session.SetApplicationPaused(false);
                session.SetApplicationFocus(true);
                for (int index = 0; index < session.ActiveProjectileCount; index++)
                {
                    ProjectileController projectile = session.GetActiveProjectile(index);
                    if (string.Equals(
                            projectile.Rules.ProjectileId,
                            projectileId,
                            StringComparison.Ordinal))
                    {
                        assign(projectile);
                        yield break;
                    }
                }

                yield return null;
            }

            Assert.Fail($"Timed out waiting for configured projectile '{projectileId}'.");
        }

        private static IEnumerator WaitForEnemyAndSpawnProjectile(
            ProductionBattleSession session,
            string enemyId,
            string projectileId)
        {
            EnemyController source = null;
            float deadline = Time.realtimeSinceStartup + 8f;
            while (source == null && Time.realtimeSinceStartup < deadline)
            {
                EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(
                    FindObjectsSortMode.None);
                for (int index = 0; index < enemies.Length; index++)
                {
                    if (enemies[index].IsAlive &&
                        string.Equals(
                            enemies[index].Definition.EnemyId,
                            enemyId,
                            StringComparison.Ordinal) &&
                        Camera.main.WorldToViewportPoint(enemies[index].transform.position).x < .85f)
                    {
                        source = enemies[index];
                        break;
                    }
                }

                yield return null;
            }

            Assert.That(source, Is.Not.Null, $"Missing projectile source enemy '{enemyId}'.");
            object world = typeof(ProductionBattleSession)
                .GetField("world", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(session);
            Assert.That(world, Is.Not.Null);
            object projectiles = world.GetType()
                .GetField("projectiles", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(world);
            Assert.That(projectiles, Is.Not.Null);
            MethodInfo trySpawn = projectiles.GetType().GetMethod(
                "TrySpawn",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.That(trySpawn, Is.Not.Null);
            bool spawned = (bool)trySpawn.Invoke(
                projectiles,
                new object[] { projectileId, source, session.GameplayTimestamp, null, null });
            Assert.That(spawned, Is.True);
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (!string.Equals(
                       SceneManager.GetActiveScene().name,
                       sceneName,
                       StringComparison.Ordinal) &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName));
        }

        private static void ReleaseOtherProjectiles(
            ProductionBattleSession session,
            ProjectileController retained)
        {
            for (int index = session.ActiveProjectileCount - 1; index >= 0; index--)
            {
                ProjectileController candidate = session.GetActiveProjectile(index);
                if (!ReferenceEquals(candidate, retained))
                    candidate.Release(ProjectileReleaseReason.Manual);
            }
            session.Advance(0f);
        }

        private static void ReleaseAllEnemies(ProductionBattleSession session)
        {
            ProductionBattleWorld world = GetPrivateField<ProductionBattleWorld>(session, "world");
            BattleFlowCoordinator battle = GetPrivateField<BattleFlowCoordinator>(session, "battle");
            EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(
                FindObjectsSortMode.None);
            for (int index = 0; index < enemies.Length; index++)
            {
                if (!enemies[index].IsAlive ||
                    !world.TryGetByHitTarget(
                        enemies[index].Damage.HitTargetId,
                        out long entityId,
                        out _))
                    continue;
                battle.NotifyEnemyRemoved(entityId);
                world.Release(entityId, PoolReleaseReason.Manual);
            }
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

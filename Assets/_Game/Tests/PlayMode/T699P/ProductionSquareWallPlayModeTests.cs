using System;
using System.Collections;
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

namespace OneStrokeDemon.Tests.PlayMode.T699P
{
    /// <summary>从生产入口验证双指下滑方墙、敌人阻挡、敌方弹体拦截、玩家弹体放行和重开清理。</summary>
    [Category("T699P")]
    [Category("T699X2")]
    public sealed class ProductionSquareWallPlayModeTests : InputTestFixture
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
        public IEnumerator RealTwoFingerDownSwipeCreatesVisibleWallBlocksNormalEnemyAndRestartClearsState()
        {
            BattleCompositionRoot root = null;
            ProductionBattleSession session = null;
            yield return LoadLevel(ConfigIds.Levels.Lv002Endless, foundRoot =>
            {
                root = foundRoot;
                session = foundRoot.CurrentSession;
            });
            EnemyController enemy = null;
            yield return WaitForEnemy(ConfigIds.Enemies.EnemyFireFish, found => enemy = found);

            int strokesBefore = session.CompletedStrokeCount;
            yield return DrawSquare(0.54f, 0.68f, 0.29f, 0.71f);

            Assert.That(session.CompletedStrokeCount, Is.EqualTo(strokesBefore),
                "多指技能输入不得计入普通单笔笔迹。");
            Assert.That(session.TryGetPersistentField(GestureType.Square, out PersistentFieldSnapshot wall), Is.True);
            Assert.That(wall.FieldId, Is.EqualTo(ConfigIds.PersistentFields.FieldSquareWall));
            Assert.That(wall.CurrentDurability, Is.EqualTo(180L));
            Assert.That(wall.RemainingSeconds, Is.GreaterThan(5.8f));
            SquareWallView view = session.SquareWallView;
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.CurrentDurability, Is.EqualTo(180L));
            Assert.That(view.MaximumDurability, Is.EqualTo(180L));
            Assert.That(view.EdgeRenderer.enabled, Is.True);
            Assert.That(wall.SpatialResult.IsClosedPath, Is.False);
            Assert.That(view.EdgeRenderer.positionCount,
                Is.EqualTo(wall.SpatialResult.VertexCount));
            Assert.That(view.EdgeRenderer.positionCount, Is.GreaterThan(2));
            Assert.That(view.EdgeRenderer.loop, Is.False);
            Assert.That(view.EdgeRenderer.startWidth, Is.EqualTo(18f));
            Assert.That(view.EdgeRenderer.startColor, Is.EqualTo((Color)wall.SquareWall.EdgeColor));

            float remainingBeforePause = wall.RemainingSeconds;
            session.SetApplicationPaused(true);
            session.Advance(1f);
            Assert.That(session.TryGetPersistentField(GestureType.Square, out PersistentFieldSnapshot paused), Is.True);
            Assert.That(paused.RemainingSeconds, Is.EqualTo(remainingBeforePause).Within(0.001f));
            Assert.That(view.IsVisible, Is.True);
            session.SetApplicationPaused(false);
            session.SetApplicationFocus(true);

            float wallRight = wall.SpatialResult.MaximumReferencePixels.x;
            Assert.That(enemy.transform.localPosition.x, Is.GreaterThan(wallRight));
            for (int step = 0; step < 110; step++)
            {
                session.SetApplicationPaused(false);
                session.SetApplicationFocus(true);
                session.Advance(0.05f);
                Assert.That(enemy.transform.localPosition.x, Is.GreaterThanOrEqualTo(wallRight),
                    "生产普通敌人不得穿过玩家实际画出的开放轨迹墙。");
            }

            Assert.That(enemy.transform.localPosition.x, Is.GreaterThanOrEqualTo(wallRight));
            object world = GetPrivateField<object>(session, "world");
            object squareWall = GetPrivateField<object>(world, "squareWall");
            MethodInfo absorbAttack = squareWall.GetType().GetMethod(
                "TryAbsorbEnemyAttack",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.That(absorbAttack, Is.Not.Null);
            long hpBeforeAttacks = session.Player.Current.CurrentHp;
            EnemyAttackAction charge = CreateAttackAction(
                "attackset_wheel_zombie",
                EnemyAttackActionKind.Charge);
            EnemyAttackAction melee = CreateAttackAction(
                "attackset_stone_turtle",
                EnemyAttackActionKind.Melee);
            Vector2 playerPosition = session.Player.transform.localPosition;
            Assert.That(
                (bool)absorbAttack.Invoke(squareWall, new object[] { enemy, charge, playerPosition }),
                Is.True);
            Assert.That(
                (bool)absorbAttack.Invoke(squareWall, new object[] { enemy, melee, playerPosition }),
                Is.True);
            Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(hpBeforeAttacks));
            Assert.That(session.TryGetPersistentField(GestureType.Square, out PersistentFieldSnapshot beforeBreak), Is.True);
            Assert.That(beforeBreak.CurrentDurability, Is.EqualTo(150L));
            Assert.That(view.CurrentDurability, Is.EqualTo(150L));
            PersistentFieldRuntime fields = GetPrivateField<PersistentFieldRuntime>(session, "persistentFields");
            Assert.That(fields.TryApplySquareWallImpact(beforeBreak.CurrentDurability, out SquareWallImpactResult impact), Is.True);
            Assert.That(impact.Destroyed, Is.True);
            session.Advance(0f);
            Assert.That(session.ActivePersistentFieldCount, Is.Zero);
            Assert.That(view.IsVisible, Is.False);
            Assert.That(view.EdgeRenderer.positionCount, Is.Zero);

            session.Advance(10f);
            yield return DrawSquare(0.50f, 0.64f, 0.29f, 0.71f);
            Assert.That(session.ActivePersistentFieldCount, Is.EqualTo(1));
            uint generation = root.SessionGeneration;
            session.Restart();
            yield return null;
            Assert.That(root.SessionGeneration, Is.Not.EqualTo(generation));
            Assert.That(root.CurrentSession, Is.Not.SameAs(session));
            Assert.That(root.CurrentSession.ActivePersistentFieldCount, Is.Zero);
            Assert.That(root.CurrentSession.SquareWallView.IsVisible, Is.False);
            Assert.That(root.CurrentSession.ProjectilePoolSnapshot.ActiveCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FiveHostileProjectileTypesHitWallReturnToPoolAndPlayerProjectilePasses()
        {
            ProductionBattleSession session = null;
            yield return LoadLevel(
                ConfigIds.Levels.Lv002Endless,
                root => session = root.CurrentSession);
            EnemyController source = null;
            yield return WaitForEnemy(ConfigIds.Enemies.EnemyFireFish, found => source = found);
            yield return DrawSquare(0.54f, 0.68f, 0.29f, 0.71f);
            Assert.That(session.TryGetPersistentField(GestureType.Square, out PersistentFieldSnapshot wall), Is.True);

            object world = GetPrivateField<object>(session, "world");
            object projectiles = GetPrivateField<object>(world, "projectiles");
            object squareWall = GetPrivateField<object>(world, "squareWall");
            MonoBehaviour sessionDriver = GetPrivateField<MonoBehaviour>(session, "driver");
            sessionDriver.enabled = false;
            MethodInfo clearHostile = projectiles.GetType().GetMethod(
                "ClearHostileProjectiles",
                BindingFlags.Instance | BindingFlags.Public);
            MethodInfo trySpawn = projectiles.GetType().GetMethod(
                "TrySpawn",
                BindingFlags.Instance | BindingFlags.Public);
            MethodInfo advance = projectiles.GetType().GetMethod(
                "Advance",
                BindingFlags.Instance | BindingFlags.Public);
            MethodInfo absorb = squareWall.GetType().GetMethod(
                "TryAbsorbHostileProjectile",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.That(clearHostile, Is.Not.Null);
            Assert.That(trySpawn, Is.Not.Null);
            Assert.That(advance, Is.Not.Null);
            Assert.That(absorb, Is.Not.Null);
            clearHostile.Invoke(projectiles, Array.Empty<object>());

            string[] projectileIds =
            {
                ConfigIds.Projectiles.ProjGhostFire,
                ConfigIds.Projectiles.ProjRockfall,
                ConfigIds.Projectiles.ProjSealBolt,
                ConfigIds.Projectiles.ProjSealWave,
                ConfigIds.Projectiles.ProjSoulShard,
            };
            var spawned = new ProjectileController[projectileIds.Length];
            double timestamp = session.GameplayTimestamp;
            for (int index = 0; index < projectileIds.Length; index++)
            {
                bool didSpawn = (bool)trySpawn.Invoke(
                    projectiles,
                    new object[] { projectileIds[index], source, timestamp, null, null });
                Assert.That(didSpawn, Is.True, projectileIds[index]);
                spawned[index] = session.GetActiveProjectile(index);
                Assert.That(spawned[index].Rules.ProjectileId, Is.EqualTo(projectileIds[index]));
                Assert.That(spawned[index].Ownership.CurrentOwner.Faction, Is.EqualTo(ProjectileFaction.Enemy));
            }

            Assert.That(session.ActiveProjectileCount, Is.EqualTo(5));
            Assert.That(session.ProjectilePoolSnapshot.ActiveCount, Is.EqualTo(5));
            long hpBefore = session.Player.Current.CurrentHp;
            Func<ProjectileController, double, bool> noReflectedHit = (_, _) => false;
            Func<ProjectileController, Vector2, Vector2, bool> wallResolver =
                (projectile, previous, desired) => (bool)absorb.Invoke(
                    squareWall,
                    new object[] { projectile, previous, desired });
            for (int step = 1; step <= 100 && session.ActiveProjectileCount > 0; step++)
            {
                timestamp += 0.05d;
                advance.Invoke(
                    projectiles,
                    new object[] { timestamp, noReflectedHit, wallResolver });
            }

            Assert.That(session.ActiveProjectileCount, Is.Zero);
            Assert.That(session.ProjectilePoolSnapshot.ActiveCount, Is.Zero);
            Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(hpBefore));
            for (int index = 0; index < spawned.Length; index++)
            {
                Assert.That(spawned[index].IsActive, Is.False, projectileIds[index]);
                Assert.That(spawned[index].gameObject.activeSelf, Is.False, projectileIds[index]);
            }

            Assert.That(session.TryGetPersistentField(GestureType.Square, out PersistentFieldSnapshot afterHits), Is.True);
            Assert.That(afterHits.CurrentDurability, Is.EqualTo(106L));
            Assert.That(session.SquareWallView.CurrentDurability, Is.EqualTo(106L));

            ProjectileRuleSet rule = ProjectileRuleSetFactory.Create(
                GameplayConfigRuntime.Current,
                ConfigIds.Projectiles.ProjGhostFire);
            var playerProjectileObject = new GameObject("T699P Player Reflected Projectile");
            var playerProjectile = playerProjectileObject.AddComponent<ProjectileController>();
            playerProjectile.enabled = false;
            Transform referenceRoot = session.Player.transform.parent;
            Vector2 start = new Vector2(
                afterHits.SpatialResult.MaximumReferencePixels.x + 100f,
                afterHits.SpatialResult.CenterReferencePixels.y);
            playerProjectile.Spawn(
                rule,
                -6992,
                new ProjectileOwner(ProjectileFaction.Player, -6992),
                referenceRoot,
                start,
                Vector2.left);
            Vector2 previousPosition = playerProjectile.ReferencePosition;
            float travelSeconds =
                (afterHits.SpatialResult.MaximumReferencePixels.x -
                 afterHits.SpatialResult.MinimumReferencePixels.x + 200f) /
                rule.SpeedReferencePixelsPerSecond;
            ProjectileReleaseSnapshot release = playerProjectile.Tick(travelSeconds);
            Assert.That(release.IsValid, Is.False);
            bool playerBlocked = (bool)absorb.Invoke(
                squareWall,
                new object[]
                {
                    playerProjectile,
                    previousPosition,
                    playerProjectile.ReferencePosition,
                });
            Assert.That(playerBlocked, Is.False, "玩家归属的反弹弹体必须穿过方墙。");
            Assert.That(playerProjectile.IsActive, Is.True);
            Assert.That(session.TryGetPersistentField(GestureType.Square, out PersistentFieldSnapshot afterPlayer), Is.True);
            Assert.That(afterPlayer.CurrentDurability, Is.EqualTo(106L));
            Object.Destroy(playerProjectileObject);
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
                $"T699P_unlock_{levelId}",
                ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory,
                new BattleResultMetrics(100000L, 0, 0L, 0d)));
            string tutorialId = config.GetLevel(levelId).TutorialId;
            if (!string.IsNullOrEmpty(tutorialId))
            {
                results.MarkTutorialCompleted(tutorialId);
            }

            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            MainMenuCompositionRoot menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(menu, Is.Not.Null);
            menu.View.StartButton.onClick.Invoke();
            FindChoice(menu.View, levelId).Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            BattleCompositionRoot root = Object.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(root, Is.Not.Null);
            Assert.That(root.CurrentSession, Is.Not.Null);
            assign(root);
            yield return WaitForPlaying(root.CurrentSession);
            EndlessProductionTestSetup.AdvanceToTemplate(root.CurrentSession, ConfigIds.EncounterTemplates.EncOpenFrontback);
        }

        private IEnumerator DrawSquare(float left, float right, float bottom, float top)
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            Vector2[] starts =
            {
                new Vector2(Screen.width * left, Screen.height * top),
                new Vector2(Screen.width * right, Screen.height * top),
            };
            Vector2[] ends =
            {
                new Vector2(Screen.width * left, Screen.height * bottom),
                new Vector2(Screen.width * right, Screen.height * bottom),
            };
            BeginTouch(6990, starts[0], queueEventOnly: true, screen: touchscreen);
            BeginTouch(6991, starts[1], queueEventOnly: true, screen: touchscreen);
            yield return null;
            for (int sample = 1; sample <= 4; sample++)
            {
                MoveTouch(6990, Vector2.Lerp(starts[0], ends[0], sample / 4f),
                    queueEventOnly: true, screen: touchscreen);
                MoveTouch(6991, Vector2.Lerp(starts[1], ends[1], sample / 4f),
                    queueEventOnly: true, screen: touchscreen);
                yield return null;
            }

            EndTouch(6990, ends[0], queueEventOnly: true, screen: touchscreen);
            EndTouch(6991, ends[1], queueEventOnly: true, screen: touchscreen);
            yield return null;
            InputSystem.RemoveDevice(touchscreen);
        }

        private static T GetPrivateField<T>(object owner, string fieldName)
        {
            FieldInfo field = owner.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            object value = field.GetValue(owner);
            Assert.That(value, Is.Not.Null, fieldName);
            return (T)value;
        }

        private static EnemyAttackAction CreateAttackAction(
            string attackSetId,
            EnemyAttackActionKind expectedKind)
        {
            var definitions = EnemyAttackDefinitionFactory.Create(
                GameplayConfigRuntime.Current,
                attackSetId);
            var context = new EnemyAttackTriggerContext(true, true, true, "test-support");
            for (int index = 0; index < definitions.Count; index++)
            {
                if (definitions[index].ActionKind == expectedKind)
                {
                    return definitions[index].CreateAction(context);
                }
            }

            Assert.Fail($"Missing configured {expectedKind} action in '{attackSetId}'.");
            return default;
        }

        private static IEnumerator WaitForEnemy(
            string enemyId,
            Action<EnemyController> assign)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline)
            {
                EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(
                    FindObjectsSortMode.None);
                for (int index = 0; index < enemies.Length; index++)
                {
                    // T699AA3出生在画外，挡弹测试需等待发射源实际进入画面，而不是假设出生即在墙边。
                    if (enemies[index].IsAlive &&
                        string.Equals(enemies[index].Definition.EnemyId, enemyId, StringComparison.Ordinal) &&
                        Camera.main.WorldToViewportPoint(enemies[index].transform.position).x < .85f)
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
    }
}

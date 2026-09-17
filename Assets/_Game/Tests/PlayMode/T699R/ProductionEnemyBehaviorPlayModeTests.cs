using System;
using System.Collections;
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
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699R
{
    /// <summary>从生产入口验证幽灵反制、炸弹危险优先级、非击杀回收和池化视觉复位。</summary>
    [Category("T699R")]
    public sealed class ProductionEnemyBehaviorPlayModeTests : InputTestFixture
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
        public IEnumerator RealSquareTouchingBombCancelsDamageAndShapeThenNaturalExpiryIsHarmless()
        {
            BattleCompositionRoot root = null;
            yield return LoadLevel(found => root = found);
            ProductionBattleSession session = root.CurrentSession;
            ProductionBattleWorld world = GetPrivateField<ProductionBattleWorld>(session, "world");
            long bombEntityId = SpawnConfiguredEnemy(
                session,
                ConfigIds.Enemies.EnemyBombHazard);
            Assert.That(world.TryGetEnemyController(bombEntityId, out EnemyController bomb), Is.True);
            EnemyController normal = FindActiveEnemyExcept(ConfigIds.Enemies.EnemyBombHazard);
            Assert.That(normal, Is.Not.Null, "炸弹遭遇应保留至少一个同组普通目标供危险优先级验证。");
            Assert.That(
                world.TryGetByHitTarget(bomb.Damage.HitTargetId, out long mappedBombEntityId, out _),
                Is.True);
            Assert.That(mappedBombEntityId, Is.EqualTo(bombEntityId));
            Assert.That(session.TryGetEnemyBehavior(bombEntityId, out EnemyBehaviorSnapshot bombState), Is.True);
            Assert.That(bombState.IsBombHazard, Is.True);
            EnemyBehaviorView bombView = bomb.GetComponent<EnemyBehaviorView>();
            Assert.That(bombView, Is.Not.Null);
            Assert.That(bombView.IsIndicatorVisible, Is.True);

            Vector3 stationaryPosition = bomb.transform.position;
            session.Advance(0.5f);
            Assert.That(bomb.transform.position, Is.EqualTo(stationaryPosition));
            long playerHpBefore = session.Player.Current.CurrentHp;
            long normalHpBefore = normal.Damage.CurrentHp;
            Color[] pooledColors = ReadColors(bomb);
            MoveToScreen(bomb.transform, new Vector2(Screen.width * 0.62f, Screen.height * 0.36f));
            MoveToScreen(normal.transform, new Vector2(Screen.width * 0.62f, Screen.height * 0.66f));
            MoveOtherEnemiesOffscreen(bomb, normal);
            Physics2D.SyncTransforms();

            yield return DrawPolygon(
                session,
                new[]
                {
                    new Vector2(Screen.width * 0.52f, Screen.height * 0.36f),
                    new Vector2(Screen.width * 0.72f, Screen.height * 0.36f),
                    new Vector2(Screen.width * 0.72f, Screen.height * 0.66f),
                    new Vector2(Screen.width * 0.52f, Screen.height * 0.66f),
                });

            Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(playerHpBefore - 22L));
            Assert.That(normal.Damage.CurrentHp, Is.EqualTo(normalHpBefore));
            Assert.That(bomb.IsSpawned, Is.False);
            Assert.That(bomb.gameObject.activeSelf, Is.False);
            Assert.That(bombView.IsIndicatorVisible, Is.False);
            Assert.That(ReadColors(bomb), Is.EqualTo(pooledColors));
            Assert.That(session.ActivePersistentFieldCount, Is.Zero);
            Assert.That(session.GetSkillCooldown(ConfigIds.Skills.SkillSquareWall).IsReady, Is.True);

            uint generation = root.SessionGeneration;
            session.Restart();
            yield return null;
            Assert.That(root.SessionGeneration, Is.Not.EqualTo(generation));
            session = root.CurrentSession;
            yield return WaitForPlaying(session);
            world = GetPrivateField<ProductionBattleWorld>(session, "world");
            bombEntityId = SpawnConfiguredEnemy(
                session,
                ConfigIds.Enemies.EnemyBombHazard);
            Assert.That(world.TryGetEnemyController(bombEntityId, out bomb), Is.True);
            long hpBeforeExpiry = session.Player.Current.CurrentHp;
            session.Advance(7.6f);
            Assert.That(bomb.IsSpawned, Is.False);
            Assert.That(session.Player.Current.CurrentHp, Is.EqualTo(hpBeforeExpiry));
            Assert.That(bomb.GetComponent<EnemyBehaviorView>().IsIndicatorVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator HiddenGhostIgnoresDirectStrokeMultiTouchSlowAndDamageBandRevealIt()
        {
            ProductionBattleSession session = null;
            yield return LoadLevel(root => session = root.CurrentSession);
            MonoBehaviour driver = GetPrivateField<MonoBehaviour>(session, "driver");
            driver.enabled = false;
            long ghostEntityId = SpawnConfiguredEnemy(session, ConfigIds.Enemies.EnemySkeletonGhost);
            ProductionBattleWorld world = GetPrivateField<ProductionBattleWorld>(session, "world");
            Assert.That(world.TryGetEnemyController(ghostEntityId, out EnemyController ghost), Is.True);

            session.Advance(3.7f);
            Assert.That(session.TryGetEnemyBehavior(ghostEntityId, out EnemyBehaviorSnapshot hidden), Is.True);
            Assert.That(hidden.VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Hidden));
            Assert.That(hidden.DirectStrokeTargetable, Is.False);
            MoveToScreen(
                ghost.transform,
                new Vector2(Screen.width * 0.64f, Screen.height * 0.56f));
            MoveOtherEnemiesOffscreen(ghost);
            session.Advance(0f);
            EnemyBehaviorView view = ghost.GetComponent<EnemyBehaviorView>();
            Assert.That(view.IsIndicatorVisible, Is.True);
            Assert.That(view.IndicatorRenderer.positionCount, Is.EqualTo(64));
            EnemyBehaviorDefinition ghostBehavior = EnemyBehaviorDefinition.Create(
                GameplayConfigRuntime.Current,
                ghost.Definition.BehaviorId);
            float expectedWorldLineWidth = view.IndicatorRenderer.transform.parent
                .TransformVector(Vector3.right * ghostBehavior.IndicatorLineWidthReferencePixels)
                .magnitude;
            Assert.That(
                view.IndicatorRenderer.startWidth,
                Is.EqualTo(expectedWorldLineWidth).Within(0.0001f));

            string screenshot = Path.GetFullPath(Path.Combine(
                Application.dataPath,
                "../artifacts/evals/T699R/stealth-bomb-visibility.png"));
            Directory.CreateDirectory(Path.GetDirectoryName(screenshot));
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                ScreenCapture.CaptureScreenshot(screenshot);
                yield return null;
                Assert.That(File.Exists(screenshot), Is.True);
            }

            MoveOtherEnemiesOffscreen(ghost);
            session.Advance(0f);
            Vector2 ghostScreen = Camera.main.WorldToScreenPoint(ghost.transform.position);
            long hpBeforeDirect = ghost.Damage.CurrentHp;
            yield return DrawOpenLine(
                session,
                ghostScreen + Vector2.left * 160f,
                ghostScreen + Vector2.right * 160f);
            Assert.That(ghost.Damage.CurrentHp, Is.EqualTo(hpBeforeDirect));

            yield return PinchInMultiTouch(
                new Vector2(0.42f, 0.515f),
                startSpacingRatio: 0.18f,
                endSpacingRatio: 0.05f);
            Assert.That(ghost.Buffs.HasType("Slow"), Is.True);
            Assert.That(session.TryGetEnemyBehavior(ghostEntityId, out EnemyBehaviorSnapshot afterPinch), Is.True);
            Assert.That(afterPinch.VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Hidden));

            driver.enabled = true;
            yield return SwipeMultiTouch(
                2,
                MultiTouchGestureDirection.Up,
                new Vector2(0.68f, 0.56f),
                horizontalSpacingRatio: 0.08f,
                verticalTravelRatio: 0.26f);
            driver.enabled = false;
            Assert.That(session.TryGetPersistentField(GestureType.Circle, out PersistentFieldSnapshot field), Is.True);
            ghost.transform.localPosition = field.SpatialResult.CenterReferencePixels;
            Physics2D.SyncTransforms();
            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
            Assert.That(field.RemainingSeconds, Is.GreaterThan(field.CircleDamage.TickIntervalSeconds));
            Assert.That(CircleFieldGeometry.ContainsTarget(
                field.SpatialResult,
                ghost.transform.localPosition,
                0f), Is.True);
            long hpBeforeCircle = ghost.Damage.CurrentHp;
            for (int step = 0; step < 4 && ghost.Damage.CurrentHp == hpBeforeCircle; step++)
            {
                // 场域Tick先于路线移动；每个观察步重新放入场域，不能把首步摆位当作冻结了路线。
                ghost.transform.localPosition = field.SpatialResult.CenterReferencePixels;
                Physics2D.SyncTransforms();
                session.Advance(field.CircleDamage.TickIntervalSeconds * 0.5f + 0.01f);
            }
            Assert.That(ghost.Damage.CurrentHp, Is.EqualTo(hpBeforeCircle - field.CircleDamage.TickDamage));
            Assert.That(session.TryGetEnemyBehavior(ghostEntityId, out EnemyBehaviorSnapshot revealed), Is.True);
            Assert.That(revealed.VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Visible));
            Assert.That(revealed.LastRevealReason, Is.EqualTo(EnemyRevealReason.CircleField));
            Assert.That(view.IsIndicatorVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator HiddenGhostCrossingRealSquareWallRevealsAndStuns()
        {
            ProductionBattleSession session = null;
            yield return LoadLevel(root => session = root.CurrentSession);
            GetPrivateField<MonoBehaviour>(session, "driver").enabled = false;
            long ghostEntityId = SpawnConfiguredEnemy(session, ConfigIds.Enemies.EnemySkeletonGhost);
            ProductionBattleWorld world = GetPrivateField<ProductionBattleWorld>(session, "world");
            Assert.That(world.TryGetEnemyController(ghostEntityId, out EnemyController ghost), Is.True);
            session.Advance(3.7f);
            Assert.That(session.TryGetEnemyBehavior(ghostEntityId, out EnemyBehaviorSnapshot hidden), Is.True);
            Assert.That(hidden.VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Hidden));
            MoveOtherEnemiesOffscreen(ghost);

            // 开放轨迹墙不再拥有“两指间矩形右边界”；把真实中点轨迹画在幽灵当前路径前方。
            Transform referenceRoot = ghost.transform.parent;
            Vector3 wallWorldPosition = referenceRoot.TransformPoint(
                ghost.transform.localPosition + Vector3.left * 80f);
            Vector3 wallScreenPosition = Camera.main.WorldToScreenPoint(wallWorldPosition);
            var wallCenterRatio = new Vector2(
                wallScreenPosition.x / Screen.width,
                wallScreenPosition.y / Screen.height);

            yield return SwipeMultiTouch(
                2,
                MultiTouchGestureDirection.Down,
                wallCenterRatio,
                horizontalSpacingRatio: 0.14f,
                verticalTravelRatio: 0.42f);
            Assert.That(session.TryGetPersistentField(
                GestureType.Square,
                out PersistentFieldSnapshot wall), Is.True);
            Assert.That(wall.SpatialResult.IsClosedPath, Is.False);
            Assert.That(ghost.transform.localPosition.x,
                Is.GreaterThan(wall.SpatialResult.CenterReferencePixels.x));

            for (int step = 0; step < 60; step++)
            {
                session.Advance(0.05f);
                session.TryGetEnemyBehavior(ghostEntityId, out EnemyBehaviorSnapshot snapshot);
                if (snapshot.LastRevealReason == EnemyRevealReason.SquareWall)
                {
                    break;
                }
            }

            Assert.That(session.TryGetEnemyBehavior(ghostEntityId, out EnemyBehaviorSnapshot revealed), Is.True);
            Assert.That(revealed.LastRevealReason, Is.EqualTo(EnemyRevealReason.SquareWall));
            Assert.That(revealed.VisibilityPhase, Is.EqualTo(EnemyVisibilityPhase.Visible));
            Assert.That(revealed.CanMove, Is.False);
            Assert.That(ghost.Buffs.HasType("Stun"), Is.True);
        }

        private IEnumerator DrawOpenLine(
            ProductionBattleSession session,
            Vector2 start,
            Vector2 end)
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Set(mouse.position, start, queueEventOnly: true);
            Press(mouse.leftButton, queueEventOnly: true);
            yield return null;
            AdvanceInput(session);
            for (int index = 1; index <= 8; index++)
            {
                Set(mouse.position, Vector2.Lerp(start, end, index / 8f), queueEventOnly: true);
                yield return null;
                AdvanceInput(session);
            }

            Release(mouse.leftButton, queueEventOnly: true);
            yield return null;
            AdvanceInput(session);
            InputSystem.RemoveDevice(mouse);
        }

        private IEnumerator SwipeMultiTouch(
            int fingerCount,
            MultiTouchGestureDirection direction,
            Vector2 centerRatio,
            float horizontalSpacingRatio,
            float verticalTravelRatio)
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            float centerX = Screen.width * centerRatio.x;
            float centerY = Screen.height * centerRatio.y;
            float spacing = Screen.width * horizontalSpacingRatio;
            float travel = Screen.height * verticalTravelRatio;
            float sign = direction == MultiTouchGestureDirection.Down ? -1f : 1f;
            float startY = centerY - (travel * sign * 0.5f);
            float endY = centerY + (travel * sign * 0.5f);
            float firstX = centerX - ((fingerCount - 1) * spacing * 0.5f);
            var starts = new Vector2[fingerCount];
            var ends = new Vector2[fingerCount];
            for (int index = 0; index < fingerCount; index++)
            {
                starts[index] = new Vector2(firstX + (index * spacing), startY);
                ends[index] = new Vector2(firstX + (index * spacing), endY);
                BeginTouch(6990 + index, starts[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            for (int sample = 1; sample <= 4; sample++)
            {
                for (int index = 0; index < fingerCount; index++)
                {
                    MoveTouch(
                        6990 + index,
                        Vector2.Lerp(starts[index], ends[index], sample / 4f),
                        queueEventOnly: true,
                        screen: touchscreen);
                }

                yield return null;
            }

            for (int index = 0; index < fingerCount; index++)
            {
                EndTouch(6990 + index, ends[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            InputSystem.RemoveDevice(touchscreen);
        }

        private IEnumerator PinchInMultiTouch(
            Vector2 centerRatio,
            float startSpacingRatio,
            float endSpacingRatio)
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            Vector2 center = new Vector2(
                Screen.width * centerRatio.x,
                Screen.height * centerRatio.y);
            float startSpacing = Screen.width * startSpacingRatio;
            float endSpacing = Screen.width * endSpacingRatio;
            var starts = new[]
            {
                center + Vector2.left * (startSpacing * 0.5f),
                center + Vector2.right * (startSpacing * 0.5f),
            };
            var ends = new[]
            {
                center + Vector2.left * (endSpacing * 0.5f),
                center + Vector2.right * (endSpacing * 0.5f),
            };
            for (int index = 0; index < starts.Length; index++)
            {
                BeginTouch(7090 + index, starts[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            for (int sample = 1; sample <= 4; sample++)
            {
                for (int index = 0; index < starts.Length; index++)
                {
                    MoveTouch(
                        7090 + index,
                        Vector2.Lerp(starts[index], ends[index], sample / 4f),
                        queueEventOnly: true,
                        screen: touchscreen);
                }

                yield return null;
            }

            for (int index = 0; index < starts.Length; index++)
            {
                EndTouch(7090 + index, ends[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            InputSystem.RemoveDevice(touchscreen);
        }

        private IEnumerator DrawPolygon(ProductionBattleSession session, Vector2[] vertices)
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Set(mouse.position, vertices[0], queueEventOnly: true);
            Press(mouse.leftButton, queueEventOnly: true);
            yield return null;
            AdvanceInput(session);
            const int samplesPerEdge = 6;
            for (int edge = 0; edge < vertices.Length; edge++)
            {
                Vector2 next = vertices[(edge + 1) % vertices.Length];
                for (int sample = 1; sample <= samplesPerEdge; sample++)
                {
                    Set(
                        mouse.position,
                        Vector2.Lerp(vertices[edge], next, sample / (float)samplesPerEdge),
                        queueEventOnly: true);
                    yield return null;
                    AdvanceInput(session);
                }
            }

            Release(mouse.leftButton, queueEventOnly: true);
            yield return null;
            AdvanceInput(session);
            InputSystem.RemoveDevice(mouse);
        }

        private static void AdvanceInput(ProductionBattleSession session)
        {
            GetPrivateField<StrokeInputCollector>(session, "strokeCollector")
                .Advance(Time.unscaledTimeAsDouble);
        }

        private static long SpawnConfiguredEnemy(ProductionBattleSession session, string enemyId)
        {
            GetPrivateField<MonoBehaviour>(session, "driver").enabled = false;
            ProductionBattleWorld world = GetPrivateField<ProductionBattleWorld>(session, "world");
            BattleFlowCoordinator battle = GetPrivateField<BattleFlowCoordinator>(session, "battle");
            for (int step = 0; step < 3000; step++)
            {
                session.Advance(0.1f);
                EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(
                    FindObjectsSortMode.None);
                EnemyController target = null;
                long targetEntityId = 0L;
                for (int index = 0; index < enemies.Length; index++)
                {
                    if (!enemies[index].IsAlive ||
                        !world.TryGetByHitTarget(
                            enemies[index].Damage.HitTargetId,
                            out long entityId,
                            out _))
                    {
                        continue;
                    }
                    if (target == null &&
                        string.Equals(enemies[index].Definition.EnemyId, enemyId, StringComparison.Ordinal))
                    {
                        target = enemies[index];
                        targetEntityId = entityId;
                    }
                }

                bool keepBombEncounterCompanions =
                    string.Equals(enemyId, ConfigIds.Enemies.EnemyBombHazard, StringComparison.Ordinal) &&
                    string.Equals(
                        session.EndlessSnapshot.LastTemplateId,
                        ConfigIds.EncounterTemplates.EncOpenBomb,
                        StringComparison.Ordinal);
                for (int index = 0; index < enemies.Length; index++)
                {
                    if (!enemies[index].IsAlive || ReferenceEquals(enemies[index], target) ||
                        keepBombEncounterCompanions)
                        continue;
                    if (world.TryGetByHitTarget(
                            enemies[index].Damage.HitTargetId,
                            out long entityId,
                            out _))
                    {
                        battle.NotifyEnemyRemoved(entityId);
                        world.Release(entityId, PoolReleaseReason.Manual);
                    }
                }

                if (target != null)
                    return targetEntityId;
            }

            Assert.Fail($"Endless director did not produce configured enemy '{enemyId}'.");
            return 0L;
        }

        private static void MoveOtherEnemiesOffscreen(params EnemyController[] exceptions)
        {
            EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
            for (int index = 0; index < enemies.Length; index++)
            {
                bool isException = false;
                for (int exceptionIndex = 0; exceptionIndex < exceptions.Length; exceptionIndex++)
                {
                    if (enemies[index] == exceptions[exceptionIndex])
                    {
                        isException = true;
                        break;
                    }
                }

                if (!isException && enemies[index].IsAlive)
                {
                    enemies[index].transform.localPosition = new Vector3(3000f, -1000f - (index * 200f), 0f);
                }
            }

            Physics2D.SyncTransforms();
        }

        private static EnemyController FindActiveEnemy(string enemyId)
        {
            EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
            for (int index = 0; index < enemies.Length; index++)
            {
                if (enemies[index].IsAlive && enemies[index].Definition.EnemyId == enemyId)
                {
                    return enemies[index];
                }
            }

            return null;
        }

        private static EnemyController FindActiveEnemyExcept(string enemyId)
        {
            EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
            for (int index = 0; index < enemies.Length; index++)
            {
                if (enemies[index].IsAlive &&
                    !string.Equals(enemies[index].Definition.EnemyId, enemyId, StringComparison.Ordinal))
                {
                    return enemies[index];
                }
            }

            return null;
        }

        private static void MoveToScreen(Transform target, Vector2 screenPosition)
        {
            float depth = -Camera.main.transform.position.z;
            target.position = Camera.main.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
        }

        private static Color[] ReadColors(EnemyController enemy)
        {
            SpriteRenderer[] renderers = enemy.GetComponentsInChildren<SpriteRenderer>(true);
            var colors = new Color[renderers.Length];
            for (int index = 0; index < renderers.Length; index++)
            {
                colors[index] = renderers[index].color;
            }

            return colors;
        }

        private static IEnumerator LoadLevel(Action<BattleCompositionRoot> assign)
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            IConfigProvider config = GameplayConfigRuntime.Current;
            var results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest(
                $"T699R_unlock_{Guid.NewGuid():N}",
                ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory,
                new BattleResultMetrics(100000L, 0, 0L, 0d)));
            yield return SceneManager.LoadSceneAsync(SceneNames.MainMenu, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            MainMenuCompositionRoot menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            menu.View.StartButton.onClick.Invoke();
            FindChoice(menu.View, ConfigIds.Levels.Lv002Endless).Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);
            BattleCompositionRoot root = Object.FindAnyObjectByType<BattleCompositionRoot>();
            assign(root);
            yield return WaitForPlaying(root.CurrentSession);
        }

        private static IEnumerator WaitForEnemy(
            Func<EnemyController, bool> predicate,
            Action<EnemyController> assign)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline)
            {
                EnemyController[] enemies = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
                for (int index = 0; index < enemies.Length; index++)
                {
                    if (enemies[index].IsAlive && predicate(enemies[index]))
                    {
                        assign(enemies[index]);
                        yield break;
                    }
                }

                yield return null;
            }

            Assert.Fail("Timed out waiting for configured enemy.");
        }

        private static MainMenuLevelChoice FindChoice(MainMenuView view, string levelId)
        {
            for (int index = 0; index < view.LevelChoices.Count; index++)
            {
                if (view.LevelChoices[index].LevelId == levelId)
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
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(sceneName));
        }

        private static T GetPrivateField<T>(object owner, string fieldName)
        {
            FieldInfo field = owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            return (T)field.GetValue(owner);
        }
    }
}

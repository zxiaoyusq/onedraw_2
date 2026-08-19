using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode.T699H
{
    /// <summary>验证玩家从生产Battle双指向内合拢后，当前全部存活敌人获得配置减速。</summary>
    [Category("T699H")]
    [Category("T699X1")]
    public sealed class TriangleSlowProductionPlayModeTests : InputTestFixture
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
        [Category("T699I")]
        [Category("T699J")]
        public IEnumerator RealTwoFingerPinchInAppliesConfiguredSlowToAllActiveEnemies()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap, LoadSceneMode.Single);
            yield return WaitForScene(SceneNames.MainMenu);
            IConfigProvider config = GameplayConfigRuntime.Current;
            var results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);

            MainMenuCompositionRoot menu = Object.FindAnyObjectByType<MainMenuCompositionRoot>();
            Assert.That(menu, Is.Not.Null);
            menu.View.StartButton.onClick.Invoke();
            FindChoice(menu.View, ConfigIds.Levels.Lv001Tutorial).Button.onClick.Invoke();
            yield return WaitForScene(SceneNames.Battle);

            BattleCompositionRoot battleRoot = Object.FindAnyObjectByType<BattleCompositionRoot>();
            Assert.That(battleRoot, Is.Not.Null);
            ProductionBattleSession session = battleRoot.CurrentSession;
            yield return WaitForPlaying(session);
            List<EnemyController> enemies = null;
            yield return WaitForEnemies(found => enemies = found);

            StrokeRuleConfig triangleRule = config.GetStrokeRule(
                ConfigIds.StrokeRules.StrokeTriangle);
            Assert.That(
                triangleRule.OnMatchSkillId,
                Is.Empty,
                "旧三角形识别不得再触发特殊技能。");
            int strokesBefore = session.CompletedStrokeCount;
            Vector2 leftStart = new Vector2(Screen.width * 0.41f, Screen.height * 0.48f);
            Vector2 rightStart = new Vector2(Screen.width * 0.59f, Screen.height * 0.48f);
            Vector2 leftEnd = new Vector2(Screen.width * 0.475f, Screen.height * 0.48f);
            Vector2 rightEnd = new Vector2(Screen.width * 0.525f, Screen.height * 0.48f);
            yield return PinchIn(leftStart, rightStart, leftEnd, rightEnd);

            Assert.That(session.CompletedStrokeCount, Is.EqualTo(strokesBefore),
                "多指技能输入不得计入普通单笔笔迹。");
            for (int index = 0; index < enemies.Count; index++)
            {
                EnemyController enemy = enemies[index];
                Assert.That(enemy.IsAlive, Is.True, enemy.Definition.EnemyId);
                Assert.That(
                    enemy.Buffs.TryGet(ConfigIds.Buffs.BuffSlow30, out EnemyBuffSnapshot slow),
                    Is.True,
                    enemy.Definition.EnemyId);
                Assert.That(slow.Magnitude, Is.EqualTo(0.3f));
                Assert.That(enemy.MovementMultiplier, Is.EqualTo(0.7d).Within(0.000001d));
            }

            yield return null;
            SlowStatusVfxView[] slowViews = Object.FindObjectsByType<SlowStatusVfxView>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.InstanceID);
            Assert.That(slowViews.Length, Is.EqualTo(enemies.Count));
            for (int index = 0; index < slowViews.Length; index++)
            {
                SlowStatusVfxView view = slowViews[index];
                VfxPoolItem item = view.GetComponent<VfxPoolItem>();
                Assert.That(item, Is.Not.Null);
                Assert.That(item.VfxKey, Is.EqualTo(ConfigIds.VfxCues.VfxSlow));
                Assert.That(item.FollowsTarget, Is.True);
                Assert.That(item.FollowTarget, Is.Not.Null);
                Assert.That(view.TriangleRenderer.enabled, Is.True);
                Assert.That(view.MistRenderer.color.a, Is.GreaterThan(0f));
                SpriteRenderer targetRenderer = item.FollowTarget
                    .GetComponentsInChildren<SpriteRenderer>(true)
                    .First(renderer => renderer.sprite != null && renderer.enabled);
                float targetSize = Mathf.Max(
                    targetRenderer.bounds.size.x,
                    targetRenderer.bounds.size.y);
                float triangleSize = Mathf.Max(
                    view.TriangleRenderer.bounds.size.x,
                    view.TriangleRenderer.bounds.size.y);
                Assert.That(
                    triangleSize,
                    Is.InRange(targetSize * 0.7f, targetSize * 1.8f),
                    "减速三角应包围敌人本体，不能退化为屏幕级实心块或不可见小点。");
                Assert.That(
                    view.WispParticleSystems.Count(system => system.IsAlive(true)),
                    Is.GreaterThan(0));
                Assert.That(view.TalismanParticleSystem.IsAlive(true), Is.True);
            }

            TriangleSlowFieldVfxView[] fieldViews =
                Object.FindObjectsByType<TriangleSlowFieldVfxView>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.InstanceID);
            Assert.That(fieldViews.Length, Is.EqualTo(1));
            TriangleSlowFieldVfxView fieldView = fieldViews[0];
            VfxPoolItem fieldItem = fieldView.GetComponent<VfxPoolItem>();
            Assert.That(fieldItem, Is.Not.Null);
            Assert.That(
                fieldItem.VfxKey,
                Is.EqualTo(ConfigIds.VfxCues.VfxTriangleSlowField));
            Assert.That(fieldItem.FollowsTarget, Is.False);
            Assert.That(fieldView.OuterTriangleRenderer.enabled, Is.True);
            Assert.That(fieldView.InnerTriangleRenderer.enabled, Is.True);
            Assert.That(
                fieldView.CenterMarkRenderers.All(renderer => renderer.enabled),
                Is.True);
            Assert.That(
                fieldView.VertexRingRenderers.All(renderer => renderer.enabled),
                Is.True);
            Assert.That(
                fieldView.VertexSplashParticleSystems.Count(system => system.IsAlive(true)),
                Is.GreaterThan(0));
            Assert.That(fieldView.CenterFleckParticleSystem.IsAlive(true), Is.True);
            Camera battleCamera = Camera.main;
            Assert.That(battleCamera, Is.Not.Null);
            Vector2 axis = rightStart - leftStart;
            Vector2 normal = new Vector2(-axis.y, axis.x).normalized;
            float contraction = axis.magnitude - Vector2.Distance(leftEnd, rightEnd);
            Vector2 apex = (leftEnd + rightEnd) * 0.5f + normal * (contraction * 0.5f);
            AssertTriangleAlignsWithInput(
                battleCamera,
                fieldView.OuterTriangleRenderer,
                leftStart,
                rightStart,
                apex);
            AssertReferencePixelLineWidth(
                battleCamera,
                fieldView.OuterTriangleRenderer);

            string screenshotPath = Environment.GetEnvironmentVariable(
                "ONEDRAW_T699J_SCREENSHOT");
            if (string.IsNullOrWhiteSpace(screenshotPath))
            {
                screenshotPath = Environment.GetEnvironmentVariable("ONEDRAW_T699I_SCREENSHOT");
            }

            if (!string.IsNullOrWhiteSpace(screenshotPath))
            {
                yield return new WaitForSeconds(0.25f);
                Assert.That(
                    SystemInfo.graphicsDeviceType,
                    Is.Not.EqualTo(GraphicsDeviceType.Null),
                    "T699I视觉证据需要图形设备；不要使用-nographics。");
                Capture(battleCamera, screenshotPath);
                Assert.That(new FileInfo(screenshotPath).Length, Is.GreaterThan(10_000));
            }

            float vfxDeadline = Time.realtimeSinceStartup + 2f;
            while ((Object.FindObjectsByType<SlowStatusVfxView>(
                        FindObjectsInactive.Exclude,
                        FindObjectsSortMode.None).Length > 0 ||
                    Object.FindObjectsByType<TriangleSlowFieldVfxView>(
                        FindObjectsInactive.Exclude,
                        FindObjectsSortMode.None).Length > 0) &&
                   Time.realtimeSinceStartup < vfxDeadline)
            {
                yield return null;
            }

            Assert.That(
                Object.FindObjectsByType<SlowStatusVfxView>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.None),
                Is.Empty,
                "Configured slow VFX lifetime must return every active instance to its pool.");
            Assert.That(
                Object.FindObjectsByType<TriangleSlowFieldVfxView>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.None),
                Is.Empty,
                "Configured triangle field VFX lifetime must return its instance to the pool.");
        }

        private IEnumerator PinchIn(
            Vector2 leftStart,
            Vector2 rightStart,
            Vector2 leftEnd,
            Vector2 rightEnd)
        {
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>();
            var starts = new[]
            {
                leftStart,
                rightStart,
            };
            var ends = new[]
            {
                leftEnd,
                rightEnd,
            };
            for (int index = 0; index < starts.Length; index++)
            {
                BeginTouch(6990 + index, starts[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            for (int sample = 1; sample <= 4; sample++)
            {
                for (int index = 0; index < starts.Length; index++)
                {
                    MoveTouch(
                        6990 + index,
                        Vector2.Lerp(starts[index], ends[index], sample / 4f),
                        queueEventOnly: true,
                        screen: touchscreen);
                }

                yield return null;
            }

            for (int index = 0; index < starts.Length; index++)
            {
                EndTouch(6990 + index, ends[index], queueEventOnly: true, screen: touchscreen);
            }

            yield return null;
            InputSystem.RemoveDevice(touchscreen);
        }

        /// <summary>确认LineRenderer参考像素宽度已换算到世界空间，避免再次形成遮屏实心块。</summary>
        private static void AssertReferencePixelLineWidth(
            Camera camera,
            LineRenderer renderer)
        {
            float distance = Vector3.Dot(
                renderer.transform.position - camera.transform.position,
                camera.transform.forward);
            Vector3 left = camera.ViewportToWorldPoint(new Vector3(0f, 0.5f, distance));
            Vector3 right = camera.ViewportToWorldPoint(new Vector3(1f, 0.5f, distance));
            float worldUnitsPerPixel = Vector3.Distance(left, right) / Screen.width;
            float screenWidth = renderer.startWidth / worldUnitsPerPixel;
            long referenceWidth = GameplayConfigRuntime.Current
                .GetGlobal(ConfigIds.GlobalKeys.ReferenceWidth).IntValue.Value;
            float referencePixelWidth = screenWidth * referenceWidth / Screen.width;
            Assert.That(
                referencePixelWidth,
                Is.InRange(3f, 12f),
                "Triangle field outer stroke must remain a thin 3-12px ink line.");
        }

        /// <summary>将Prefab外三角回投到屏幕，证明区域特效使用玩家本次画出的三个顶点。</summary>
        private static void AssertTriangleAlignsWithInput(
            Camera camera,
            LineRenderer renderer,
            params Vector2[] expectedScreenVertices)
        {
            Assert.That(renderer.positionCount, Is.EqualTo(3));
            var actual = new Vector2[renderer.positionCount];
            for (int index = 0; index < actual.Length; index++)
            {
                Vector3 world = renderer.transform.TransformPoint(renderer.GetPosition(index));
                actual[index] = camera.WorldToScreenPoint(world);
            }

            for (int expectedIndex = 0;
                 expectedIndex < expectedScreenVertices.Length;
                 expectedIndex++)
            {
                float nearest = float.PositiveInfinity;
                for (int actualIndex = 0; actualIndex < actual.Length; actualIndex++)
                {
                    nearest = Mathf.Min(
                        nearest,
                        Vector2.Distance(expectedScreenVertices[expectedIndex], actual[actualIndex]));
                }

                Assert.That(
                    nearest,
                    Is.LessThanOrEqualTo(40f),
                    $"Triangle field vertex {expectedIndex} must align with the completed stroke.");
            }
        }

        /// <summary>使用生产相机同步输出战斗画面，避免异步截图越过0.8秒特效生命周期。</summary>
        private static void Capture(Camera camera, string outputPath)
        {
            var renderTexture = new RenderTexture(
                1920,
                1080,
                24,
                RenderTextureFormat.ARGB32);
            renderTexture.Create();
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            camera.targetTexture = renderTexture;
            camera.Render();
            RenderTexture.active = renderTexture;
            var image = new Texture2D(
                1920,
                1080,
                TextureFormat.RGB24,
                mipChain: false);
            image.ReadPixels(new Rect(0f, 0f, 1920f, 1080f), 0, 0);
            image.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            string directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(outputPath, image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            renderTexture.Release();
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(renderTexture);
        }

        /// <summary>等待生产流程进入可接受普通笔画的Playing状态。</summary>
        private static IEnumerator WaitForPlaying(ProductionBattleSession session)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (session.FlowState != BattleFlowState.Playing &&
                   Time.realtimeSinceStartup < deadline)
            {
                session.SetApplicationPaused(false);
                session.SetApplicationFocus(true);
                yield return null;
            }

            Assert.That(session.FlowState, Is.EqualTo(BattleFlowState.Playing));
        }

        /// <summary>等待至少一个活动敌人，并冻结本次笔画应影响的目标集合。</summary>
        private static IEnumerator WaitForEnemies(Action<List<EnemyController>> assign)
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < deadline)
            {
                EnemyController[] found = Object.FindObjectsByType<EnemyController>(
                    FindObjectsInactive.Exclude,
                    FindObjectsSortMode.InstanceID);
                var alive = new List<EnemyController>();
                for (int index = 0; index < found.Length; index++)
                {
                    if (found[index].IsAlive)
                    {
                        alive.Add(found[index]);
                    }
                }

                if (alive.Count > 0)
                {
                    assign(alive);
                    yield break;
                }

                yield return null;
            }

            Assert.Fail("Timed out waiting for an active production enemy.");
        }

        /// <summary>按稳定关卡ID取得主菜单选择项。</summary>
        private static MainMenuLevelChoice FindChoice(MainMenuView view, string levelId)
        {
            for (int index = 0; index < view.LevelChoices.Count; index++)
            {
                MainMenuLevelChoice choice = view.LevelChoices[index];
                if (string.Equals(choice.LevelId, levelId, StringComparison.Ordinal))
                {
                    return choice;
                }
            }

            Assert.Fail($"Missing configured level choice '{levelId}'.");
            return null;
        }

        /// <summary>等待异步场景加载完成。</summary>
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
    }
}

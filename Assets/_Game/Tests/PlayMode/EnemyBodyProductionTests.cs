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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace OneStrokeDemon.Tests.PlayMode
{
    /// <summary>真实生产尺寸、固定动画边界、接触内缩与炸弹红圈几何回归。</summary>
    [Category("T699AA2")]
    public sealed class EnemyBodyProductionTests
    {
        private ProductionBattleSession session;
        private ProductionBattleWorld world;
        private GameObject gallery;

        [SetUp]
        public void SetUp()
        {
            GameplayConfigRuntime.ResetForTests(); AssetRegistryRuntime.ResetForTests();
            PointerInputRuntime.ResetForTests(); BattleLaunchContext.Clear();
            PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
        }

        [TearDown]
        public void TearDown()
        {
            if (gallery != null) Object.DestroyImmediate(gallery);
            BattleLaunchContext.Clear(); PlayerPrefs.DeleteKey(PlayerPrefsProgressSaveStore.StorageKey);
            PointerInputRuntime.ResetForTests(); AssetRegistryRuntime.ResetForTests(); GameplayConfigRuntime.ResetForTests();
        }

        [UnityTest]
        public IEnumerator EveryRealAssetHasConfiguredBodySizeAndStableAnimationGeometry()
        {
            yield return LoadBattle();
            session.SetPlayerPaused(true);
            foreach (var enemy in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                enemy.transform.localPosition = new Vector3(4000, 4000, 0);
            Transform reference = Private<Transform>(world, "root");
            gallery = new GameObject("T699AA2 configured body lineup");
            gallery.transform.SetParent(reference, false);
            using var pool = new EnemyArchetypePool(GameplayConfigRuntime.Current, AssetRegistryRuntime.Current, gallery.transform);
            int index = 0;
            foreach (var archetype in pool.Archetypes)
            {
                var spawn = pool.Spawn(archetype.Enemy.EnemyId, 992000 + index, Time.timeAsDouble, new NoAttackWorld());
                var actor = spawn.Actor;
                var renderer = actor.GetComponentInChildren<SpriteRenderer>();
                var row = GameplayConfigRuntime.Current.GetEnemy(archetype.Enemy.EnemyId);
                var behavior = EnemyBehaviorDefinition.Create(GameplayConfigRuntime.Current, row.BehaviorId);
                var body = actor.gameObject.AddComponent<EnemyBodyView>();
                body.Configure(row, renderer, behavior);
                actor.transform.localPosition = new Vector3(650 + index % 4 * 310, index < 4 ? 640 : 300, 0);
                Assert.That(body.Layout.ReferenceHeight, Is.EqualTo(row.BodyHeightRefPx).Within(.001));
                Vector3 scale = actor.transform.localScale;
                var circle = body.HitCollider as CircleCollider2D;
                var box = body.HitCollider as BoxCollider2D;
                Vector2 offset = body.HitCollider.offset;
                Vector2 size = box != null ? box.size : Vector2.one * circle.radius * 2f;
                Animator animator = actor.GetComponentInChildren<Animator>();
                if (animator != null)
                {
                    for (int frame = 0; frame < 12; frame++) animator.Update(.1f);
                    body.Configure(row, renderer, behavior);
                    Assert.That(actor.transform.localScale, Is.EqualTo(scale));
                    Assert.That(body.HitCollider.offset, Is.EqualTo(offset));
                    Assert.That(((BoxCollider2D)body.HitCollider).size, Is.EqualTo(size));
                }
                var weakpoint = actor.GetComponentInChildren<WeakpointController>();
                if (weakpoint != null)
                {
                    float radius = reference.InverseTransformVector(weakpoint.transform.TransformVector(Vector3.right * weakpoint.HitCollider.radius)).magnitude;
                    Assert.That(radius, Is.EqualTo(weakpoint.Definition.RadiusReferencePixels).Within(.001), "弱点不得随素材PPU放大。");
                }
                if (behavior.Type == EnemyBehaviorType.BombHazard)
                {
                    var view = actor.gameObject.AddComponent<EnemyBehaviorView>();
                    view.Configure(behavior, new[] { renderer }, reference, body.HitCollider);
                    var runtime = new EnemyBehaviorRuntime(behavior, 0);
                    view.Show(runtime.Advance(0));
                    Assert.That(circle.radius * scale.x, Is.EqualTo(behavior.IndicatorRadiusReferencePixels).Within(.001));
                    Assert.That(Vector3.Distance(view.IndicatorRenderer.transform.position, body.Center), Is.LessThan(.001));
                    Assert.That(view.IndicatorRenderer.GetPosition(0).magnitude, Is.EqualTo(body.HitRadiusReferencePixels).Within(.001));
                    // 位于圆的AABB角落不应算碰撞：生产反弹弹体采用同一Collider.Distance精确检查。
                    var probe = new GameObject("T699AA2 circle corner probe");
                    try
                    {
                        probe.transform.SetParent(reference, false);
                        probe.transform.position = body.Center + reference.TransformVector(new Vector3(body.HitRadiusReferencePixels * .9f, body.HitRadiusReferencePixels * .9f));
                        var probeCollider = probe.AddComponent<CircleCollider2D>(); probeCollider.radius = 1f;
                        Physics2D.SyncTransforms();
                        Assert.That(probeCollider.bounds.Intersects(circle.bounds), Is.True);
                        Assert.That(probeCollider.Distance(circle).isOverlapped, Is.False);
                    }
                    finally { Object.DestroyImmediate(probe); }
                }
                index++;
            }
            Assert.That(index, Is.EqualTo(7));
            // 手动时钟已停用驱动；移除暂停遮罩以便截图完整检查真实主体。
            session.SetPlayerPaused(false);
            yield return null;
            string path = Path.GetFullPath("artifacts/evals/T699AA2/body-lineup.png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForEndOfFrame();
            pool.Restart();
            Assert.That(pool.DetectLeaks().Count, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ProductionHitboxFollowsBodyAndContactRequiresCloserOverlap()
        {
            yield return LoadBattle();
            for (int step = 0; step < 20; step++) session.Advance(.05f);
            IDictionary active = Private<IDictionary>(world, "active");
            Assert.That(active.Count, Is.GreaterThan(0));
            object item = null;
            foreach (DictionaryEntry entry in active) { item = entry.Value; break; }
            var body = (EnemyBodyView)item.GetType().GetProperty("BodyView").GetValue(item);
            Assert.That(body.Layout.ContactScale, Is.LessThan(1));
            Collider2D player = session.Player.GetComponent<Collider2D>();
            Physics2D.SyncTransforms();
            float hitHalf = body.HitCollider.bounds.extents.x;
            float contactHalf = body.ContactBounds.extents.x;
            float margin = (hitHalf - contactHalf) / 4f;
            Vector3 target = new Vector3(player.bounds.max.x + hitHalf - margin, player.bounds.center.y, body.Center.z);
            body.transform.position += target - body.Center;
            Physics2D.SyncTransforms();
            Assert.That(body.HitCollider.bounds.Intersects(player.bounds), Is.True);
            var contact = world.GetType().GetMethod("IsTouchingPlayer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That((bool)contact.Invoke(world, new[] { item }), Is.False, "划中范围与玩家相交不能直接视为身体接触。");
            body.transform.position -= Vector3.right * (hitHalf - contactHalf + margin);
            Physics2D.SyncTransforms();
            Assert.That((bool)contact.Invoke(world, new[] { item }), Is.True);
            Vector3 center = body.Center;
            session.SetPlayerPaused(true); session.Advance(3f);
            Assert.That(body.Center, Is.EqualTo(center));
        }

        private IEnumerator LoadBattle()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Bootstrap);
            yield return WaitForScene(SceneNames.MainMenu);
            var results = new ResultService(GameplayConfigRuntime.Current, new PlayerPrefsProgressSaveStore());
            results.MarkTutorialCompleted(ConfigIds.Tutorials.TutorialLevel001);
            results.Settle(new ResultRequest("T699AA2_unlock", ConfigIds.Levels.Lv001Tutorial,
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
            session.SetApplicationPaused(false); session.SetApplicationFocus(true);
            Private<MonoBehaviour>(session, "driver").enabled = false;
            world = Private<ProductionBattleWorld>(session, "world");
        }
        private static T Private<T>(object owner, string name) => (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name)); yield return null;
        }
        private sealed class NoAttackWorld : IEnemyAttackWorld
        {
            public void ExecuteAttack(EnemyController source, in EnemyAttackAction action, double timestamp) { }
        }
    }
}

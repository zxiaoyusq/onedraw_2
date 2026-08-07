using System;
using System.Collections.Generic;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Presentation;
using OneStrokeDemon.Skills;
using UnityEngine;
using UnityObject = UnityEngine.Object;

namespace OneStrokeDemon.Bootstrap
{
    /// <summary>
    /// 为生产三角减速预热、播放并回收配置中的vfx_slow；Buff和技能仍独占玩法真相。
    /// </summary>
    public sealed class ProductionSlowVfxRuntime : IDisposable
    {
        private readonly struct ActiveVfx
        {
            internal ActiveVfx(VfxPoolItem item, in PoolLease lease, Transform target)
            {
                Item = item;
                Lease = lease;
                Target = target;
            }

            internal VfxPoolItem Item { get; }

            internal PoolLease Lease { get; }

            internal Transform Target { get; }
        }

        private readonly IConfigProvider config;
        private readonly IAssetRegistry assets;
        private readonly Transform root;
        private readonly ObjectPoolService pools = new ObjectPoolService();
        private readonly List<ActiveVfx> active = new List<ActiveVfx>();
        private double previousTimestamp;
        private bool hasPreviousTimestamp;
        private bool disposed;

        public ProductionSlowVfxRuntime(
            IConfigProvider configProvider,
            IAssetRegistry assetRegistry,
            Transform configuredRoot)
        {
            config = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
            assets = assetRegistry ?? throw new ArgumentNullException(nameof(assetRegistry));
            root = configuredRoot ?? throw new ArgumentNullException(nameof(configuredRoot));

            pools.RegisterFamily(ObjectPoolConfiguration.CreateVfxFamily(config));
            pools.RegisterPool(ObjectPoolConfiguration.CreateVfxPool(
                config,
                ConfigIds.VfxCues.VfxSlow,
                CreatePoolItem));
        }

        public int ActiveCount => active.Count;

        /// <summary>对全部配置目标播放一次跟随式减速VFX；同一目标刷新时替换旧租约。</summary>
        public void Play(IReadOnlyList<ISkillEffectTarget> targets)
        {
            ThrowIfDisposed();
            if (targets == null || targets.Count == 0)
            {
                return;
            }

            for (int index = 0; index < targets.Count; index++)
            {
                if (!(targets[index] is EnemySkillEffectTarget enemyTarget) ||
                    !enemyTarget.IsAlive)
                {
                    continue;
                }

                Transform target = enemyTarget.Enemy.transform;
                ReleaseTarget(target, PoolReleaseReason.ReusedOldest);
                PoolAcquireResult result = pools.Acquire(
                    ObjectPoolConfiguration.GetVfxPoolId(ConfigIds.VfxCues.VfxSlow));
                if (!result.IsAcquired)
                {
                    continue;
                }

                RemovePreviousLease(result.Item);
                var item = (VfxPoolItem)result.Item;
                item.Play(
                    target,
                    target.position,
                    Color.white,
                    MeasureTargetVisualSize(enemyTarget.Enemy));
                active.Add(new ActiveVfx(item, result.Lease, target));
            }
        }

        /// <summary>按玩法时钟推进配置寿命，并在完成后精确回收租约。</summary>
        public void Advance(double gameplayTimestamp)
        {
            ThrowIfDisposed();
            if (double.IsNaN(gameplayTimestamp) ||
                double.IsInfinity(gameplayTimestamp) ||
                gameplayTimestamp < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(gameplayTimestamp));
            }

            if (!hasPreviousTimestamp)
            {
                previousTimestamp = gameplayTimestamp;
                hasPreviousTimestamp = true;
                return;
            }

            float deltaSeconds = (float)Math.Max(0d, gameplayTimestamp - previousTimestamp);
            previousTimestamp = gameplayTimestamp;
            for (int index = active.Count - 1; index >= 0; index--)
            {
                ActiveVfx entry = active[index];
                if (!entry.Item.Advance(deltaSeconds))
                {
                    continue;
                }

                pools.Release(entry.Item, entry.Lease, PoolReleaseReason.Completed);
                active.RemoveAt(index);
            }
        }

        /// <summary>敌人回池前移除跟随它的VFX，避免租约跳到复用后的新角色位置。</summary>
        public void ReleaseTarget(Transform target)
        {
            ReleaseTarget(target, PoolReleaseReason.Manual);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            for (int index = active.Count - 1; index >= 0; index--)
            {
                ActiveVfx entry = active[index];
                pools.Release(entry.Item, entry.Lease, PoolReleaseReason.ServiceDisposed);
            }

            active.Clear();
            pools.Dispose();
            disposed = true;
        }

        private VfxPoolItem CreatePoolItem()
        {
            VfxCueConfig cue = config.GetVfxCue(ConfigIds.VfxCues.VfxSlow);
            GameObject prefab = assets.GetPrefab(cue.AssetKey);
            GameObject instance = UnityObject.Instantiate(prefab, root, false);
            instance.name = "Production Slow VFX";
            SetLayerRecursively(instance, root.gameObject.layer);
            VfxPoolItem item = instance.GetComponent<VfxPoolItem>();
            if (item == null)
            {
                item = instance.AddComponent<VfxPoolItem>();
            }

            item.Configure(config, cue.VfxKey);
            instance.SetActive(false);
            return item;
        }

        private void ReleaseTarget(Transform target, PoolReleaseReason reason)
        {
            if (target == null)
            {
                return;
            }

            for (int index = active.Count - 1; index >= 0; index--)
            {
                ActiveVfx entry = active[index];
                if (entry.Target != target)
                {
                    continue;
                }

                pools.Release(entry.Item, entry.Lease, reason);
                active.RemoveAt(index);
            }
        }

        private void RemovePreviousLease(IPoolable item)
        {
            for (int index = active.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(active[index].Item, item))
                {
                    active.RemoveAt(index);
                }
            }
        }

        private static float MeasureTargetVisualSize(Component target)
        {
            SpriteRenderer[] renderers = target.GetComponentsInChildren<SpriteRenderer>(true);
            bool hasBounds = false;
            Bounds combined = default;
            for (int index = 0; index < renderers.Length; index++)
            {
                SpriteRenderer renderer = renderers[index];
                if (renderer == null || renderer.sprite == null || !renderer.enabled)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    combined = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(renderer.bounds);
                }
            }

            return hasBounds
                ? Mathf.Max(combined.size.x, combined.size.y)
                : 1f;
        }

        private static void SetLayerRecursively(GameObject value, int layer)
        {
            value.layer = layer;
            Transform transform = value.transform;
            for (int index = 0; index < transform.childCount; index++)
            {
                SetLayerRecursively(transform.GetChild(index).gameObject, layer);
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(ProductionSlowVfxRuntime));
            }
        }
    }
}

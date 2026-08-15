using System;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Input;
using OneStrokeDemon.Presentation;
using UnityEngine;
using UnityObject = UnityEngine.Object;

namespace OneStrokeDemon.Bootstrap
{
    /// <summary>在玩家刚画出的三角区域播放配置绑定的冰墨封阵，并按VFX配置精确回池。</summary>
    public sealed class ProductionTriangleSlowFieldVfxRuntime : IDisposable
    {
        private readonly IConfigProvider config;
        private readonly IAssetRegistry assets;
        private readonly Transform root;
        private readonly ObjectPoolService pools = new ObjectPoolService();
        private VfxPoolItem activeItem;
        private PoolLease activeLease;
        private double previousTimestamp;
        private bool hasPreviousTimestamp;
        private bool disposed;

        public ProductionTriangleSlowFieldVfxRuntime(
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
                ConfigIds.VfxCues.VfxTriangleSlowField,
                CreatePoolItem));
        }

        public int ActiveCount => activeLease.IsValid ? 1 : 0;

        /// <summary>用识别器确认的同一组三角顶点播放一次区域特效；刷新时替换旧实例。</summary>
        public void Play(in GestureSpatialResult spatialResult)
        {
            ThrowIfDisposed();
            if (!spatialResult.IsValid ||
                spatialResult.GestureType != GestureType.Triangle ||
                spatialResult.VertexCount != 3)
            {
                throw new ArgumentException(
                    "Triangle field VFX requires a valid triangle spatial result.",
                    nameof(spatialResult));
            }

            ReleaseActive(PoolReleaseReason.ReusedOldest);
            PoolAcquireResult result = pools.Acquire(ObjectPoolConfiguration.GetVfxPoolId(
                ConfigIds.VfxCues.VfxTriangleSlowField));
            if (!result.IsAcquired)
            {
                return;
            }

            var item = (VfxPoolItem)result.Item;
            TriangleSlowFieldVfxView view = item.GetComponent<TriangleSlowFieldVfxView>();
            if (view == null)
            {
                pools.Release(item, result.Lease, PoolReleaseReason.Manual);
                throw new InvalidOperationException(
                    "Triangle slow field Prefab must contain TriangleSlowFieldVfxView.");
            }

            Vector2 first = spatialResult.GetVertex(0);
            Vector2 second = spatialResult.GetVertex(1);
            Vector2 third = spatialResult.GetVertex(2);
            Vector2 center = (first + second + third) / 3f;
            view.ConfigureTriangle(
                first - center,
                second - center,
                third - center);
            Vector3 worldPosition = root.TransformPoint(new Vector3(center.x, center.y, 0f));
            item.Play(null, worldPosition, Color.white, 1f);
            activeItem = item;
            activeLease = result.Lease;
        }

        /// <summary>按玩法时钟推进配置寿命，并在完成后释放唯一活动租约。</summary>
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
            if (activeLease.IsValid && activeItem.Advance(deltaSeconds))
            {
                ReleaseActive(PoolReleaseReason.Completed);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            ReleaseActive(PoolReleaseReason.ServiceDisposed);
            pools.Dispose();
            disposed = true;
        }

        private VfxPoolItem CreatePoolItem()
        {
            VfxCueConfig cue = config.GetVfxCue(ConfigIds.VfxCues.VfxTriangleSlowField);
            GameObject prefab = assets.GetPrefab(cue.AssetKey);
            GameObject instance = UnityObject.Instantiate(prefab, root, false);
            instance.name = "Production Triangle Slow Field VFX";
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

        private void ReleaseActive(PoolReleaseReason reason)
        {
            if (!activeLease.IsValid)
            {
                activeItem = null;
                return;
            }

            pools.Release(activeItem, activeLease, reason);
            activeItem = null;
            activeLease = default;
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
                throw new ObjectDisposedException(nameof(ProductionTriangleSlowFieldVfxRuntime));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Input;

namespace OneStrokeDemon.Fields
{
    /// <summary>
    /// 管理配置驱动的持续场域租约、同类替换、玩法时间寿命、方墙耐久、重开和释放边界；几何阻挡由生产消费者执行。
    /// </summary>
    public sealed class PersistentFieldRuntime : IDisposable
    {
        private const string FamilyId = "persistent-fields";
        private const string PoolPrefix = "persistent-field:";

        private readonly ObjectPoolService pools = new ObjectPoolService();
        private readonly ActiveSlot[] slots;
        private long nextActivationId = 1L;
        private bool disposed;

        public PersistentFieldRuntime(IConfigProvider config)
            : this(PersistentFieldDefinitionFactory.FromConfig(config))
        {
        }

        public PersistentFieldRuntime(IReadOnlyList<PersistentFieldDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            if (definitions.Count == 0)
            {
                throw new ArgumentException("At least one persistent field definition is required.", nameof(definitions));
            }

            slots = new ActiveSlot[definitions.Count];
            pools.RegisterFamily(new PoolFamilyDefinition(
                FamilyId,
                definitions.Count,
                PoolExhaustionPolicy.Reject));
            for (int index = 0; index < definitions.Count; index++)
            {
                PersistentFieldDefinition definition = definitions[index];
                for (int previous = 0; previous < index; previous++)
                {
                    if (slots[previous].Definition.GestureType == definition.GestureType)
                    {
                        throw new ArgumentException(
                            $"Persistent field gestureType '{definition.GestureType}' must be unique.",
                            nameof(definitions));
                    }
                }

                slots[index] = new ActiveSlot(definition);
                pools.RegisterPool(new PoolDefinition(
                    GetPoolId(definition.FieldId),
                    FamilyId,
                    definition.PoolPrewarm,
                    () => new PersistentFieldPoolItem()));
            }
        }

        /// <summary>获取当前活动租约数，最多等于已配置的不同笔势类型数。</summary>
        public int ActiveCount
        {
            get
            {
                ThrowIfDisposed();
                return pools.GetSnapshot().ActiveCount;
            }
        }

        /// <summary>按识别类型激活场域；未配置的类型返回false而不创建隐藏兜底。</summary>
        public bool TryActivate(GestureType gestureType, in GestureSpatialResult spatialResult)
        {
            ThrowIfDisposed();
            int slotIndex = FindSlot(gestureType);
            if (slotIndex < 0)
            {
                return false;
            }

            if (!spatialResult.IsValid || spatialResult.GestureType != gestureType)
            {
                throw new ArgumentException(
                    "Persistent field activation requires a valid spatial result of the same gesture type.",
                    nameof(spatialResult));
            }

            return TryActivateSlot(slotIndex, spatialResult);
        }

        /// <summary>按稳定场域ID激活配置实例，使技能效果不会依赖重复的笔势到场域映射。</summary>
        public bool TryActivate(string fieldId, in GestureSpatialResult spatialResult)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(fieldId))
            {
                throw new ArgumentException("Persistent field ID must be non-empty.", nameof(fieldId));
            }

            int slotIndex = FindSlot(fieldId);
            if (slotIndex < 0)
            {
                return false;
            }

            if (!spatialResult.IsValid ||
                spatialResult.GestureType != slots[slotIndex].Definition.GestureType)
            {
                throw new ArgumentException(
                    "Persistent field activation requires a valid spatial result matching the configured field.",
                    nameof(spatialResult));
            }

            return TryActivateSlot(slotIndex, spatialResult);
        }

        private bool TryActivateSlot(int slotIndex, in GestureSpatialResult spatialResult)
        {
            ActiveSlot slot = slots[slotIndex];
            ReleaseSlot(ref slot, PoolReleaseReason.ReusedOldest);
            PoolAcquireResult result = pools.Acquire(GetPoolId(slot.Definition.FieldId));
            if (!result.IsAcquired)
            {
                slots[slotIndex] = slot;
                return false;
            }

            var item = (PersistentFieldPoolItem)result.Item;
            try
            {
                item.Configure(slot.Definition, spatialResult, nextActivationId++);
                slot.Item = item;
                slot.Lease = result.Lease;
                slots[slotIndex] = slot;
                return true;
            }
            catch
            {
                pools.Release(item, result.Lease, PoolReleaseReason.AcquireRollback);
                slots[slotIndex] = slot;
                throw;
            }
        }

        /// <summary>按玩法时间增量推进；传入0代表暂停，不消耗场域寿命。</summary>
        public void Advance(float gameplayDeltaSeconds)
        {
            ThrowIfDisposed();
            if (float.IsNaN(gameplayDeltaSeconds) ||
                float.IsInfinity(gameplayDeltaSeconds) ||
                gameplayDeltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(gameplayDeltaSeconds));
            }

            for (int index = 0; index < slots.Length; index++)
            {
                ActiveSlot slot = slots[index];
                if (slot.Lease.IsValid && slot.Item.Advance(gameplayDeltaSeconds))
                {
                    ReleaseSlot(ref slot, PoolReleaseReason.Completed);
                    slots[index] = slot;
                }
            }
        }

        /// <summary>读取指定笔势类型的当前场域快照。</summary>
        public bool TryGetActive(GestureType gestureType, out PersistentFieldSnapshot snapshot)
        {
            ThrowIfDisposed();
            int slotIndex = FindSlot(gestureType);
            if (slotIndex >= 0 && slots[slotIndex].Lease.IsValid)
            {
                snapshot = slots[slotIndex].Item.CreateSnapshot();
                return true;
            }

            snapshot = default;
            return false;
        }

        /// <summary>让当前方墙承受一次正伤害；耐久归零时立即精确回收对应池租约。</summary>
        public bool TryApplySquareWallImpact(long damage, out SquareWallImpactResult result)
        {
            ThrowIfDisposed();
            if (damage <= 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            int slotIndex = FindSlot(GestureType.Square);
            if (slotIndex < 0 || !slots[slotIndex].Lease.IsValid)
            {
                result = default;
                return false;
            }

            ActiveSlot slot = slots[slotIndex];
            result = slot.Item.ApplyImpact(damage);
            if (result.Destroyed)
            {
                ReleaseSlot(ref slot, PoolReleaseReason.Completed);
                slots[slotIndex] = slot;
            }

            return true;
        }

        /// <summary>回收全部活动场域并推进池世代，使重开前的租约全部失效。</summary>
        public PoolRestartReport Restart()
        {
            ThrowIfDisposed();
            PoolRestartReport report = pools.Restart();
            for (int index = 0; index < slots.Length; index++)
            {
                slots[index].Item = null;
                slots[index].Lease = default;
            }

            return report;
        }

        /// <summary>返回对象池计数，供生命周期边界验证是否遗留活动租约。</summary>
        public PoolServiceSnapshot GetPoolSnapshot()
        {
            ThrowIfDisposed();
            return pools.GetSnapshot();
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            pools.Dispose();
            for (int index = 0; index < slots.Length; index++)
            {
                slots[index].Item = null;
                slots[index].Lease = default;
            }

            disposed = true;
        }

        private int FindSlot(GestureType gestureType)
        {
            for (int index = 0; index < slots.Length; index++)
            {
                if (slots[index].Definition.GestureType == gestureType)
                {
                    return index;
                }
            }

            return -1;
        }

        private int FindSlot(string fieldId)
        {
            for (int index = 0; index < slots.Length; index++)
            {
                if (string.Equals(slots[index].Definition.FieldId, fieldId, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return -1;
        }

        private void ReleaseSlot(ref ActiveSlot slot, PoolReleaseReason reason)
        {
            if (!slot.Lease.IsValid)
            {
                slot.Item = null;
                return;
            }

            pools.Release(slot.Item, slot.Lease, reason);
            slot.Item = null;
            slot.Lease = default;
        }

        private static string GetPoolId(string fieldId) => PoolPrefix + fieldId;

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(PersistentFieldRuntime));
            }
        }

        private struct ActiveSlot
        {
            public ActiveSlot(in PersistentFieldDefinition definition)
            {
                Definition = definition;
                Item = null;
                Lease = default;
            }

            public PersistentFieldDefinition Definition;
            public PersistentFieldPoolItem Item;
            public PoolLease Lease;
        }

        private sealed class PersistentFieldPoolItem : IPoolable
        {
            private PersistentFieldDefinition definition;
            private GestureSpatialResult spatialResult;
            private float remainingSeconds;
            private long currentDurability;
            private long activationId;

            public bool IsPoolActive { get; private set; }

            public void AcquireFromPool(in PoolLease lease)
            {
                if (IsPoolActive)
                {
                    throw new InvalidOperationException("Persistent field item is already active.");
                }

                definition = default;
                spatialResult = default;
                remainingSeconds = 0f;
                currentDurability = 0L;
                activationId = 0L;
                IsPoolActive = true;
            }

            public void Configure(
                in PersistentFieldDefinition configuredDefinition,
                in GestureSpatialResult configuredSpatialResult,
                long configuredActivationId)
            {
                if (!IsPoolActive)
                {
                    throw new InvalidOperationException("Persistent field item must be acquired before configuration.");
                }

                definition = configuredDefinition;
                activationId = configuredActivationId;
                spatialResult = configuredSpatialResult;
                remainingSeconds = configuredDefinition.DurationSeconds;
                currentDurability = configuredDefinition.SquareWall.IsConfigured
                    ? configuredDefinition.SquareWall.MaximumDurability
                    : 0L;
            }

            public bool Advance(float gameplayDeltaSeconds)
            {
                if (!IsPoolActive)
                {
                    throw new InvalidOperationException("Inactive persistent fields cannot advance.");
                }

                remainingSeconds = Math.Max(0f, remainingSeconds - gameplayDeltaSeconds);
                return remainingSeconds <= 0f;
            }

            public PersistentFieldSnapshot CreateSnapshot()
            {
                if (!IsPoolActive || !spatialResult.IsValid)
                {
                    throw new InvalidOperationException("Only configured active fields expose snapshots.");
                }

                return new PersistentFieldSnapshot(
                    definition.FieldId,
                    activationId,
                    definition.GestureType,
                    remainingSeconds,
                    currentDurability,
                    definition.SquareWall,
                    definition.CircleDamage,
                    spatialResult);
            }

            public SquareWallImpactResult ApplyImpact(long damage)
            {
                if (!IsPoolActive || !definition.SquareWall.IsConfigured || currentDurability <= 0L)
                {
                    throw new InvalidOperationException("Only an active configured square wall can receive damage.");
                }

                long before = currentDurability;
                long applied = Math.Min(before, damage);
                currentDurability = before - applied;
                return new SquareWallImpactResult(
                    definition.FieldId,
                    before,
                    currentDurability,
                    applied,
                    currentDurability == 0L);
            }

            public void ReleaseToPool(in PoolReleaseContext context)
            {
                definition = default;
                spatialResult = default;
                remainingSeconds = 0f;
                currentDurability = 0L;
                activationId = 0L;
                IsPoolActive = false;
            }
        }
    }
}

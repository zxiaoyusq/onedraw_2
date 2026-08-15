using System;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Presentation;
using UnityEngine;

namespace OneStrokeDemon.Bootstrap
{
    /// <summary>把圆形场域生命周期投影为可见法阵，并按玩法时间生成伤害Tick。</summary>
    internal sealed class ProductionCircleDamageFieldRuntime : IDisposable
    {
        private readonly PersistentFieldRuntime fields;
        private readonly CircleFieldTickScheduler scheduler = new CircleFieldTickScheduler();
        private readonly CircleDamageFieldView view;
        private bool disposed;

        public ProductionCircleDamageFieldRuntime(
            PersistentFieldRuntime persistentFields,
            Transform parent)
        {
            fields = persistentFields ?? throw new ArgumentNullException(nameof(persistentFields));
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var fieldObject = new GameObject(
                "Production Circle Damage Field",
                typeof(CircleDamageFieldView));
            fieldObject.transform.SetParent(parent, false);
            view = fieldObject.GetComponent<CircleDamageFieldView>();
        }

        public CircleDamageFieldView View => view;

        /// <summary>同步当前实例并为每个到期节拍调用一次伤害查询；玩法增量为0时不会生成Tick。</summary>
        public void Advance(
            float gameplayDeltaSeconds,
            Action<PersistentFieldSnapshot> applyTick)
        {
            ThrowIfDisposed();
            if (applyTick == null)
            {
                throw new ArgumentNullException(nameof(applyTick));
            }

            if (!fields.TryGetActive(GestureType.Circle, out PersistentFieldSnapshot snapshot))
            {
                scheduler.Reset();
                view.Hide();
                return;
            }

            view.Show(snapshot);
            // 场域会在本帧末由 PersistentFieldRuntime 扣减剩余时长；这里只消费尚未过期的玩法时间，
            // 避免一次较大的时间步长在生命周期之外补发伤害 Tick。
            float activeDeltaSeconds = Mathf.Min(gameplayDeltaSeconds, snapshot.RemainingSeconds);
            int tickCount = scheduler.Advance(
                snapshot.ActivationId,
                activeDeltaSeconds,
                snapshot.CircleDamage.TickIntervalSeconds);
            for (int index = 0; index < tickCount; index++)
            {
                applyTick(snapshot);
                view.PlayTick(snapshot.CircleDamage.PulseSeconds);
            }

            view.Advance(gameplayDeltaSeconds);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            scheduler.Reset();
            view.Dispose();
            if (view != null)
            {
                UnityEngine.Object.Destroy(view.gameObject);
            }

            disposed = true;
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(ProductionCircleDamageFieldRuntime));
            }
        }
    }
}

using System;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Presentation;
using UnityEngine;

namespace OneStrokeDemon.Bootstrap
{
    /// <summary>把纯方墙几何与耐久接入生产敌人、投射物和单实例表现，不创建物理碰撞真相源。</summary>
    internal sealed class ProductionSquareWallRuntime : IDisposable
    {
        private readonly PersistentFieldRuntime fields;
        private readonly Transform referenceRoot;
        private readonly SquareWallView view;
        private bool disposed;

        public ProductionSquareWallRuntime(
            PersistentFieldRuntime persistentFields,
            Transform configuredReferenceRoot)
        {
            fields = persistentFields ?? throw new ArgumentNullException(nameof(persistentFields));
            referenceRoot = configuredReferenceRoot ?? throw new ArgumentNullException(nameof(configuredReferenceRoot));
            var wallObject = new GameObject("Production Square Wall", typeof(SquareWallView));
            wallObject.transform.SetParent(referenceRoot, false);
            view = wallObject.GetComponent<SquareWallView>();
        }

        public SquareWallView View => view;

        /// <summary>在场域寿命推进后同步唯一方墙表现；场域结束、替换或重开会立即清空旧几何。</summary>
        public void Synchronize(float gameplayDeltaSeconds)
        {
            ThrowIfDisposed();
            view.Advance(gameplayDeltaSeconds);
            if (fields.TryGetActive(GestureType.Square, out PersistentFieldSnapshot snapshot))
            {
                view.Show(snapshot);
            }
            else
            {
                view.Hide();
            }
        }

        /// <summary>用当前活动墙约束实体中心的整段运动，实体半径会扩张墙边界。</summary>
        public bool TryConstrainMovement(
            Vector2 previousReferencePosition,
            Vector2 desiredReferencePosition,
            float bodyRadiusReferencePixels,
            out Vector2 resolvedReferencePosition)
        {
            ThrowIfDisposed();
            if (!fields.TryGetActive(GestureType.Square, out PersistentFieldSnapshot snapshot))
            {
                resolvedReferencePosition = desiredReferencePosition;
                return false;
            }

            return SquareWallGeometry.TryBlockMotion(
                snapshot.SpatialResult,
                previousReferencePosition,
                desiredReferencePosition,
                bodyRadiusReferencePixels,
                snapshot.SquareWall.BoundaryThicknessReferencePixels,
                out resolvedReferencePosition);
        }

        /// <summary>敌人近战或冲锋路径被墙分隔时让墙承受该攻击伤害，并阻止攻击效果继续穿透。</summary>
        public bool TryAbsorbEnemyAttack(
            EnemyController source,
            in EnemyAttackAction action,
            Vector2 playerReferencePosition)
        {
            ThrowIfDisposed();
            if (source == null ||
                (action.Kind != EnemyAttackActionKind.Melee && action.Kind != EnemyAttackActionKind.Charge) ||
                action.Damage <= 0L ||
                !fields.TryGetActive(GestureType.Square, out PersistentFieldSnapshot snapshot))
            {
                return false;
            }

            Vector2 sourcePosition = referenceRoot.InverseTransformPoint(source.transform.position);
            if (!SquareWallGeometry.Separates(
                    snapshot.SpatialResult,
                    sourcePosition,
                    playerReferencePosition))
            {
                return false;
            }

            ApplyImpact(action.Damage, snapshot.SquareWall.HitFlashSeconds);
            return true;
        }

        /// <summary>敌方投射物整段运动触墙时结算投射物伤害并要求调用方精确回池。</summary>
        public bool TryAbsorbHostileProjectile(
            ProjectileController projectile,
            Vector2 previousReferencePosition,
            Vector2 desiredReferencePosition)
        {
            ThrowIfDisposed();
            if (projectile == null ||
                projectile.Ownership.CurrentOwner.Faction != ProjectileFaction.Enemy ||
                !fields.TryGetActive(GestureType.Square, out PersistentFieldSnapshot snapshot))
            {
                return false;
            }

            if (!SquareWallGeometry.TryBlockMotion(
                    snapshot.SpatialResult,
                    previousReferencePosition,
                    desiredReferencePosition,
                    projectile.Rules.HitRadiusReferencePixels,
                    snapshot.SquareWall.BoundaryThicknessReferencePixels,
                    out _))
            {
                return false;
            }

            ApplyImpact(Math.Max(1L, projectile.Rules.Damage), snapshot.SquareWall.HitFlashSeconds);
            return true;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            view.Dispose();
            disposed = true;
        }

        private void ApplyImpact(long damage, float hitFlashSeconds)
        {
            if (!fields.TryApplySquareWallImpact(damage, out SquareWallImpactResult impact))
            {
                return;
            }

            if (impact.Destroyed)
            {
                view.Hide();
                return;
            }

            if (fields.TryGetActive(GestureType.Square, out PersistentFieldSnapshot remaining))
            {
                view.Show(remaining);
                view.PlayImpact(hitFlashSeconds);
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(ProductionSquareWallRuntime));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>
    /// 投影D方案水墨寒雾减速表现；只消费VFX生命周期，不拥有Buff、移动倍率或持续时间真相。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SlowStatusVfxView : MonoBehaviour, IVfxPoolVisual
    {
        public const int WispParticleSystemCount = 3;

        [SerializeField] private Transform triangleRoot;
        [SerializeField] private LineRenderer triangleRenderer;
        [SerializeField] private SpriteRenderer mistRenderer;
        [SerializeField] private ParticleSystem[] wispParticleSystems = Array.Empty<ParticleSystem>();
        [SerializeField] private ParticleSystem talismanParticleSystem;

        private readonly ParticleSystemRenderer[] wispRenderers =
            new ParticleSystemRenderer[WispParticleSystemCount];
        private ParticleSystemRenderer talismanRenderer;
        private Color mistBaseColor = Color.white;
        private Color triangleBaseColor = Color.white;
        private float triangleBaseWidth;
        private bool initialized;

        public Transform TriangleRoot => triangleRoot;

        public LineRenderer TriangleRenderer => triangleRenderer;

        public SpriteRenderer MistRenderer => mistRenderer;

        public IReadOnlyList<ParticleSystem> WispParticleSystems => wispParticleSystems;

        public ParticleSystem TalismanParticleSystem => talismanParticleSystem;

        /// <summary>由幂等作者工具写入固定组件引用，不写玩法数值。</summary>
        public void ConfigureForAuthoring(
            Transform configuredTriangleRoot,
            LineRenderer configuredTriangleRenderer,
            SpriteRenderer configuredMistRenderer,
            ParticleSystem[] configuredWispParticleSystems,
            ParticleSystem configuredTalismanParticleSystem)
        {
            triangleRoot = configuredTriangleRoot;
            triangleRenderer = configuredTriangleRenderer;
            mistRenderer = configuredMistRenderer;
            wispParticleSystems = configuredWispParticleSystems == null
                ? Array.Empty<ParticleSystem>()
                : (ParticleSystem[])configuredWispParticleSystems.Clone();
            talismanParticleSystem = configuredTalismanParticleSystem;
            initialized = false;
        }

        /// <summary>重新开始粒子、三角笔触和地面寒雾，并应用配置排序。</summary>
        public void PlayVfx(string sortingLayer, int sortingOrder, float lifetimeSeconds)
        {
            EnsureInitialized();
            if (string.IsNullOrWhiteSpace(sortingLayer))
            {
                throw new ArgumentException("Sorting layer must be non-empty.", nameof(sortingLayer));
            }

            if (!IsFinitePositive(lifetimeSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(lifetimeSeconds));
            }

            triangleRenderer.sortingLayerName = sortingLayer;
            triangleRenderer.sortingOrder = sortingOrder;
            mistRenderer.sortingLayerName = sortingLayer;
            mistRenderer.sortingOrder = sortingOrder + 1;
            for (int index = 0; index < wispRenderers.Length; index++)
            {
                wispRenderers[index].sortingLayerName = sortingLayer;
                wispRenderers[index].sortingOrder = sortingOrder + 2;
                Restart(wispParticleSystems[index]);
            }

            talismanRenderer.sortingLayerName = sortingLayer;
            talismanRenderer.sortingOrder = sortingOrder + 3;
            Restart(talismanParticleSystem);
            triangleRoot.localRotation = Quaternion.identity;
            triangleRoot.localScale = Vector3.one;
            mistRenderer.transform.localScale = Vector3.one;
            triangleRenderer.enabled = true;
            AdvanceVfx(0f);
        }

        /// <summary>以生命周期进度完成淡入、稳定和淡出，动画不改变目标角色状态。</summary>
        public void AdvanceVfx(float normalizedProgress)
        {
            EnsureInitialized();
            if (float.IsNaN(normalizedProgress) || float.IsInfinity(normalizedProgress))
            {
                throw new ArgumentOutOfRangeException(nameof(normalizedProgress));
            }

            float progress = Mathf.Clamp01(normalizedProgress);
            float fadeIn = Mathf.Clamp01(progress / 0.16f);
            float fadeOut = 1f - Mathf.Clamp01((progress - 0.72f) / 0.28f);
            float alpha = Mathf.Min(fadeIn, fadeOut);
            float pulse = 1f + Mathf.Sin(progress * Mathf.PI * 4f) * 0.035f;

            triangleRoot.localRotation = Quaternion.Euler(0f, 0f, progress * 8f - 4f);
            triangleRoot.localScale = Vector3.one * pulse;
            Color triangleColor = triangleBaseColor;
            triangleColor.a *= alpha;
            triangleRenderer.startColor = triangleColor;
            triangleRenderer.endColor = triangleColor;
            triangleRenderer.startWidth = triangleBaseWidth * Mathf.Lerp(0.75f, 1f, fadeIn);
            triangleRenderer.endWidth = triangleRenderer.startWidth;

            Color mistColor = mistBaseColor;
            mistColor.a *= alpha * 0.82f;
            mistRenderer.color = mistColor;
            mistRenderer.transform.localScale = new Vector3(
                Mathf.Lerp(0.88f, 1.05f, progress),
                Mathf.Lerp(0.82f, 0.96f, progress),
                1f);
        }

        /// <summary>清空粒子并隐藏线与寒雾，支持预热、完成、复用和战斗释放。</summary>
        public void ResetVfx()
        {
            if (!TryInitialize())
            {
                return;
            }

            for (int index = 0; index < wispParticleSystems.Length; index++)
            {
                Stop(wispParticleSystems[index]);
            }

            Stop(talismanParticleSystem);
            triangleRenderer.enabled = false;
            triangleRoot.localRotation = Quaternion.identity;
            triangleRoot.localScale = Vector3.one;
            mistRenderer.transform.localScale = Vector3.one;
            Color hidden = mistBaseColor;
            hidden.a = 0f;
            mistRenderer.color = hidden;
        }

        private bool TryInitialize()
        {
            if (initialized)
            {
                return true;
            }

            if (triangleRoot == null || triangleRenderer == null || mistRenderer == null ||
                talismanParticleSystem == null ||
                wispParticleSystems == null ||
                wispParticleSystems.Length != WispParticleSystemCount)
            {
                return false;
            }

            for (int index = 0; index < wispParticleSystems.Length; index++)
            {
                if (wispParticleSystems[index] == null)
                {
                    return false;
                }

                wispRenderers[index] = wispParticleSystems[index]
                    .GetComponent<ParticleSystemRenderer>();
                if (wispRenderers[index] == null)
                {
                    return false;
                }
            }

            talismanRenderer = talismanParticleSystem.GetComponent<ParticleSystemRenderer>();
            if (talismanRenderer == null)
            {
                return false;
            }

            mistBaseColor = mistRenderer.color;
            triangleBaseColor = triangleRenderer.startColor;
            triangleBaseWidth = triangleRenderer.startWidth;
            initialized = true;
            return true;
        }

        private void EnsureInitialized()
        {
            if (!TryInitialize())
            {
                throw new InvalidOperationException(
                    "Slow status VFX requires one triangle, one mist sprite, three wisp systems, and one talisman system.");
            }
        }

        private static void Restart(ParticleSystem system)
        {
            Stop(system);
            system.Play(withChildren: false);
        }

        private static void Stop(ParticleSystem system)
        {
            system.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
            system.Clear(withChildren: false);
        }

        private static bool IsFinitePositive(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
    }
}

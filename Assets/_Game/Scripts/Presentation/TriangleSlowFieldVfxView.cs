using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>
    /// 把C方案冰墨封阵投影到本次识别出的三角顶点；只消费VFX生命周期，不拥有减速规则。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TriangleSlowFieldVfxView : MonoBehaviour, IVfxPoolVisual
    {
        public const int CenterMarkRendererCount = 4;
        public const int VertexCount = 3;

        [SerializeField] private LineRenderer outerTriangleRenderer;
        [SerializeField] private LineRenderer innerTriangleRenderer;
        [SerializeField] private Transform centerSealRoot;
        [SerializeField] private LineRenderer[] centerMarkRenderers = Array.Empty<LineRenderer>();
        [SerializeField] private LineRenderer[] vertexRingRenderers = Array.Empty<LineRenderer>();
        [SerializeField] private ParticleSystem[] vertexSplashParticleSystems = Array.Empty<ParticleSystem>();
        [SerializeField] private ParticleSystem centerFleckParticleSystem;

        private LineRenderer[] allRenderers = Array.Empty<LineRenderer>();
        private ParticleSystemRenderer[] vertexSplashRenderers = Array.Empty<ParticleSystemRenderer>();
        private ParticleSystemRenderer centerFleckRenderer;
        private Color[] baseColors = Array.Empty<Color>();
        private float[] baseWidths = Array.Empty<float>();
        private float referencePixelWorldScale = 1f;
        private bool geometryConfigured;
        private bool initialized;

        public LineRenderer OuterTriangleRenderer => outerTriangleRenderer;

        public LineRenderer InnerTriangleRenderer => innerTriangleRenderer;

        public Transform CenterSealRoot => centerSealRoot;

        public IReadOnlyList<LineRenderer> CenterMarkRenderers => centerMarkRenderers;

        public IReadOnlyList<LineRenderer> VertexRingRenderers => vertexRingRenderers;

        public IReadOnlyList<ParticleSystem> VertexSplashParticleSystems =>
            vertexSplashParticleSystems;

        public ParticleSystem CenterFleckParticleSystem => centerFleckParticleSystem;

        /// <summary>由幂等作者工具写入组件引用，不写减速倍率、Buff持续时间或三角阈值。</summary>
        public void ConfigureForAuthoring(
            LineRenderer configuredOuterTriangleRenderer,
            LineRenderer configuredInnerTriangleRenderer,
            Transform configuredCenterSealRoot,
            LineRenderer[] configuredCenterMarkRenderers,
            LineRenderer[] configuredVertexRingRenderers,
            ParticleSystem[] configuredVertexSplashParticleSystems,
            ParticleSystem configuredCenterFleckParticleSystem)
        {
            outerTriangleRenderer = configuredOuterTriangleRenderer;
            innerTriangleRenderer = configuredInnerTriangleRenderer;
            centerSealRoot = configuredCenterSealRoot;
            centerMarkRenderers = Clone(configuredCenterMarkRenderers);
            vertexRingRenderers = Clone(configuredVertexRingRenderers);
            vertexSplashParticleSystems = Clone(configuredVertexSplashParticleSystems);
            centerFleckParticleSystem = configuredCenterFleckParticleSystem;
            initialized = false;
            geometryConfigured = false;
        }

        /// <summary>把参考像素空间的三个局部顶点写入可复用Prefab拓扑。</summary>
        public void ConfigureTriangle(Vector2 first, Vector2 second, Vector2 third)
        {
            EnsureInitialized();
            ValidateVertex(first, nameof(first));
            ValidateVertex(second, nameof(second));
            ValidateVertex(third, nameof(third));
            float signedDoubleArea = Cross(second - first, third - first);
            if (Mathf.Abs(signedDoubleArea) <= 1f)
            {
                throw new ArgumentException("Triangle VFX vertices must form a non-degenerate area.");
            }

            Vector3[] vertices =
            {
                new Vector3(first.x, first.y, 0f),
                new Vector3(second.x, second.y, 0f),
                new Vector3(third.x, third.y, 0f),
            };
            outerTriangleRenderer.SetPositions(vertices);
            for (int index = 0; index < vertices.Length; index++)
            {
                vertices[index] *= 0.7f;
            }

            innerTriangleRenderer.SetPositions(vertices);
            Vector2[] points = { first, second, third };
            for (int index = 0; index < VertexCount; index++)
            {
                Vector3 position = new Vector3(points[index].x, points[index].y, 0f);
                vertexRingRenderers[index].transform.localPosition = position;
                vertexSplashParticleSystems[index].transform.localPosition = position;
            }

            float minimumEdge = Mathf.Min(
                Vector2.Distance(first, second),
                Mathf.Min(
                    Vector2.Distance(second, third),
                    Vector2.Distance(third, first)));
            ConfigureCenterSeal(Mathf.Clamp(minimumEdge * 0.11f, 24f, 72f));
            geometryConfigured = true;
        }

        /// <summary>按配置排序播放外三角、内三角、中心冰墨印与三处顶点墨印。</summary>
        public void PlayVfx(string sortingLayer, int sortingOrder, float lifetimeSeconds)
        {
            EnsureInitialized();
            if (!geometryConfigured)
            {
                throw new InvalidOperationException(
                    "Triangle field VFX requires recognized vertices before playback.");
            }

            if (string.IsNullOrWhiteSpace(sortingLayer))
            {
                throw new ArgumentException("Sorting layer must be non-empty.", nameof(sortingLayer));
            }

            if (!IsFinitePositive(lifetimeSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(lifetimeSeconds));
            }

            outerTriangleRenderer.sortingLayerName = sortingLayer;
            outerTriangleRenderer.sortingOrder = sortingOrder;
            innerTriangleRenderer.sortingLayerName = sortingLayer;
            innerTriangleRenderer.sortingOrder = sortingOrder + 1;
            for (int index = 0; index < vertexRingRenderers.Length; index++)
            {
                vertexRingRenderers[index].sortingLayerName = sortingLayer;
                vertexRingRenderers[index].sortingOrder = sortingOrder + 2;
                vertexSplashRenderers[index].sortingLayerName = sortingLayer;
                vertexSplashRenderers[index].sortingOrder = sortingOrder + 4;
                Restart(vertexSplashParticleSystems[index]);
            }

            for (int index = 0; index < centerMarkRenderers.Length; index++)
            {
                centerMarkRenderers[index].sortingLayerName = sortingLayer;
                centerMarkRenderers[index].sortingOrder = sortingOrder + 3;
            }

            centerFleckRenderer.sortingLayerName = sortingLayer;
            centerFleckRenderer.sortingOrder = sortingOrder + 4;
            Restart(centerFleckParticleSystem);
            centerSealRoot.localRotation = Quaternion.identity;
            // LineRenderer宽度使用世界单位，不会像局部顶点那样自动按Reference Pixel World缩放。
            // 这里把Prefab中的“参考像素宽度”统一换算为世界宽度，避免区域线条膨胀成遮屏色块。
            Vector3 worldScale = transform.lossyScale;
            referencePixelWorldScale = Mathf.Max(
                Mathf.Abs(worldScale.x),
                Mathf.Abs(worldScale.y));
            if (referencePixelWorldScale <= Mathf.Epsilon)
            {
                throw new InvalidOperationException(
                    "Triangle field VFX requires a non-zero reference-space scale.");
            }

            SetRenderersEnabled(true);
            AdvanceVfx(0f);
        }

        /// <summary>以统一VFX进度驱动淡入、冰墨脉冲和淡出，不改变任何战斗状态。</summary>
        public void AdvanceVfx(float normalizedProgress)
        {
            EnsureInitialized();
            if (float.IsNaN(normalizedProgress) || float.IsInfinity(normalizedProgress))
            {
                throw new ArgumentOutOfRangeException(nameof(normalizedProgress));
            }

            float progress = Mathf.Clamp01(normalizedProgress);
            float fadeIn = Mathf.Clamp01(progress / 0.14f);
            float fadeOut = 1f - Mathf.Clamp01((progress - 0.68f) / 0.32f);
            float alpha = Mathf.Min(fadeIn, fadeOut);
            float pulse = 1f + Mathf.Sin(progress * Mathf.PI * 5f) * 0.045f;
            for (int index = 0; index < allRenderers.Length; index++)
            {
                LineRenderer renderer = allRenderers[index];
                Color color = baseColors[index];
                color.a *= alpha;
                renderer.startColor = color;
                renderer.endColor = color;
                renderer.startWidth = baseWidths[index] * referencePixelWorldScale *
                    Mathf.Lerp(0.7f, pulse, fadeIn);
                renderer.endWidth = renderer.startWidth;
            }

            centerSealRoot.localRotation = Quaternion.Euler(0f, 0f, progress * 18f);
            for (int index = 0; index < vertexRingRenderers.Length; index++)
            {
                vertexRingRenderers[index].transform.localScale = Vector3.one * pulse;
            }
        }

        /// <summary>清空粒子和三角几何的可见状态，支持池化复用。</summary>
        public void ResetVfx()
        {
            if (!TryInitialize())
            {
                return;
            }

            for (int index = 0; index < vertexSplashParticleSystems.Length; index++)
            {
                Stop(vertexSplashParticleSystems[index]);
                vertexRingRenderers[index].transform.localScale = Vector3.one;
            }

            Stop(centerFleckParticleSystem);
            centerSealRoot.localRotation = Quaternion.identity;
            SetRenderersEnabled(false);
            referencePixelWorldScale = 1f;
            geometryConfigured = false;
        }

        private void ConfigureCenterSeal(float radius)
        {
            LineRenderer ring = centerMarkRenderers[0];
            int pointCount = ring.positionCount;
            for (int index = 0; index < pointCount; index++)
            {
                float angle = Mathf.PI * 2f * index / pointCount;
                ring.SetPosition(index, new Vector3(
                    Mathf.Cos(angle) * radius * 0.56f,
                    Mathf.Sin(angle) * radius * 0.56f,
                    0f));
            }

            for (int index = 1; index < centerMarkRenderers.Length; index++)
            {
                float angle = (index - 1) * Mathf.PI / 3f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                centerMarkRenderers[index].SetPosition(0, -direction * radius);
                centerMarkRenderers[index].SetPosition(1, direction * radius);
            }
        }

        private bool TryInitialize()
        {
            if (initialized)
            {
                return true;
            }

            if (outerTriangleRenderer == null || innerTriangleRenderer == null ||
                centerSealRoot == null || centerFleckParticleSystem == null ||
                centerMarkRenderers == null ||
                centerMarkRenderers.Length != CenterMarkRendererCount ||
                vertexRingRenderers == null || vertexRingRenderers.Length != VertexCount ||
                vertexSplashParticleSystems == null ||
                vertexSplashParticleSystems.Length != VertexCount)
            {
                return false;
            }

            allRenderers = new LineRenderer[2 + CenterMarkRendererCount + VertexCount];
            allRenderers[0] = outerTriangleRenderer;
            allRenderers[1] = innerTriangleRenderer;
            Array.Copy(centerMarkRenderers, 0, allRenderers, 2, CenterMarkRendererCount);
            Array.Copy(
                vertexRingRenderers,
                0,
                allRenderers,
                2 + CenterMarkRendererCount,
                VertexCount);
            baseColors = new Color[allRenderers.Length];
            baseWidths = new float[allRenderers.Length];
            for (int index = 0; index < allRenderers.Length; index++)
            {
                if (allRenderers[index] == null)
                {
                    return false;
                }

                baseColors[index] = allRenderers[index].startColor;
                baseWidths[index] = allRenderers[index].startWidth;
            }

            vertexSplashRenderers = new ParticleSystemRenderer[VertexCount];
            for (int index = 0; index < VertexCount; index++)
            {
                if (vertexSplashParticleSystems[index] == null)
                {
                    return false;
                }

                vertexSplashRenderers[index] = vertexSplashParticleSystems[index]
                    .GetComponent<ParticleSystemRenderer>();
                if (vertexSplashRenderers[index] == null)
                {
                    return false;
                }
            }

            centerFleckRenderer = centerFleckParticleSystem
                .GetComponent<ParticleSystemRenderer>();
            if (centerFleckRenderer == null)
            {
                return false;
            }

            initialized = true;
            return true;
        }

        private void EnsureInitialized()
        {
            if (!TryInitialize())
            {
                throw new InvalidOperationException(
                    "Triangle field VFX requires outer/inner triangles, four center marks, three vertex rings, and four particle systems.");
            }
        }

        private void SetRenderersEnabled(bool value)
        {
            for (int index = 0; index < allRenderers.Length; index++)
            {
                allRenderers[index].enabled = value;
            }
        }

        private static T[] Clone<T>(T[] values) =>
            values == null ? Array.Empty<T>() : (T[])values.Clone();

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

        private static float Cross(Vector2 first, Vector2 second) =>
            first.x * second.y - first.y * second.x;

        private static void ValidateVertex(Vector2 value, string parameterName)
        {
            if (float.IsNaN(value.x) || float.IsInfinity(value.x) ||
                float.IsNaN(value.y) || float.IsInfinity(value.y))
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static bool IsFinitePositive(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
    }
}

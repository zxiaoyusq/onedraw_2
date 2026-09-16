using System;
using OneStrokeDemon.Actors;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>把特殊行为快照投影为主体透明度和可复用提示圆环，不参与命中或生命周期判定。</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyBehaviorView : MonoBehaviour
    {
        private const int IndicatorSegments = 64;
        private EnemyBehaviorDefinition definition;
        private SpriteRenderer[] renderers = Array.Empty<SpriteRenderer>();
        private Color[] baseColors = Array.Empty<Color>();
        private Transform referenceRoot;
        private GameObject indicatorObject;
        private LineRenderer indicator;
        private Material indicatorMaterial;
        private Color indicatorBaseColor;
        private Collider2D bodyCollider;

        public bool IsIndicatorVisible => indicatorObject != null && indicatorObject.activeSelf;

        public LineRenderer IndicatorRenderer => indicator;

        /// <summary>为当前池租约重新绑定配置与染色后的 Sprite，避免复用残留上一次显隐状态。</summary>
        public void Configure(
            in EnemyBehaviorDefinition configuredDefinition,
            SpriteRenderer[] configuredRenderers,
            Transform configuredReferenceRoot,
            Collider2D configuredBodyCollider = null)
        {
            if (!configuredDefinition.IsConfigured)
            {
                throw new ArgumentException("Enemy behavior view requires a configured definition.", nameof(configuredDefinition));
            }

            definition = configuredDefinition;
            renderers = configuredRenderers ?? throw new ArgumentNullException(nameof(configuredRenderers));
            referenceRoot = configuredReferenceRoot ?? throw new ArgumentNullException(nameof(configuredReferenceRoot));
            bodyCollider = configuredBodyCollider;
            baseColors = new Color[renderers.Length];
            for (int index = 0; index < renderers.Length; index++)
            {
                baseColors[index] = renderers[index] != null ? renderers[index].color : Color.white;
            }

            if (definition.Type == EnemyBehaviorType.None)
            {
                HideIndicator();
                return;
            }

            EnsureIndicator();
            if (!ColorUtility.TryParseHtmlString(definition.IndicatorColorHex, out indicatorBaseColor))
            {
                throw new ArgumentException(
                    $"Enemy behavior '{definition.BehaviorId}' has invalid indicator color '{definition.IndicatorColorHex}'.",
                    nameof(configuredDefinition));
            }

            // LineRenderer 的宽度单位是世界单位，不会像局部顶点一样自动按参考像素根缩放。
            // 显式换算可避免 5px 提示线被当成 5 个世界单位而覆盖大半屏幕。
            float worldLineWidth = referenceRoot
                .TransformVector(Vector3.right * definition.IndicatorLineWidthReferencePixels)
                .magnitude;
            indicator.startWidth = worldLineWidth;
            indicator.endWidth = worldLineWidth;
            for (int index = 0; index < IndicatorSegments; index++)
            {
                float angle = (index / (float)IndicatorSegments) * Mathf.PI * 2f;
                indicator.SetPosition(index, new Vector3(
                    Mathf.Cos(angle) * definition.IndicatorRadiusReferencePixels,
                    Mathf.Sin(angle) * definition.IndicatorRadiusReferencePixels,
                    0f));
            }

            HideIndicator();
        }

        /// <summary>按玩法时间快照刷新透明度与提示脉冲；圆环始终在参考像素空间跟随敌人。</summary>
        public void Show(in EnemyBehaviorSnapshot snapshot)
        {
            if (!snapshot.IsValid || !definition.IsConfigured)
            {
                return;
            }

            for (int index = 0; index < renderers.Length; index++)
            {
                SpriteRenderer renderer = renderers[index];
                if (renderer == null)
                {
                    continue;
                }

                Color color = renderer.color;
                color.a = baseColors[index].a * snapshot.BodyAlpha;
                renderer.color = color;
            }

            bool showIndicator = snapshot.Type == EnemyBehaviorType.BombHazard ||
                                 (snapshot.Type == EnemyBehaviorType.StealthGhost &&
                                  snapshot.VisibilityPhase == EnemyVisibilityPhase.Hidden);
            if (!showIndicator || indicator == null || snapshot.RemovalRequested)
            {
                HideIndicator();
                return;
            }

            indicatorObject.SetActive(true);
            Vector3 center = bodyCollider != null
                ? bodyCollider.transform.TransformPoint(bodyCollider.offset)
                : transform.position;
            indicatorObject.transform.localPosition = referenceRoot.InverseTransformPoint(center);
            Color colorWithPulse = indicatorBaseColor;
            colorWithPulse.a *= snapshot.IndicatorAlpha;
            indicator.startColor = colorWithPulse;
            indicator.endColor = colorWithPulse;
        }

        /// <summary>回池前恢复主体颜色并关闭独立圆环，确保下一租约没有视觉残留。</summary>
        public void ResetForPool()
        {
            for (int index = 0; index < renderers.Length && index < baseColors.Length; index++)
            {
                if (renderers[index] != null)
                {
                    renderers[index].color = baseColors[index];
                }
            }

            HideIndicator();
            definition = default;
            renderers = Array.Empty<SpriteRenderer>();
            baseColors = Array.Empty<Color>();
            referenceRoot = null;
            bodyCollider = null;
        }

        private void OnDestroy()
        {
            if (indicatorObject != null)
            {
                DestroyObject(indicatorObject);
            }

            if (indicatorMaterial != null)
            {
                DestroyObject(indicatorMaterial);
            }
        }

        private void EnsureIndicator()
        {
            if (indicator != null)
            {
                indicatorObject.transform.SetParent(referenceRoot, false);
                return;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                throw new InvalidOperationException("Sprites/Default shader is required for enemy behavior indicators.");
            }

            indicatorMaterial = new Material(shader)
            {
                name = "Runtime Enemy Behavior Indicator",
            };
            indicatorObject = new GameObject("Enemy Behavior Indicator", typeof(LineRenderer));
            indicatorObject.transform.SetParent(referenceRoot, false);
            indicator = indicatorObject.GetComponent<LineRenderer>();
            indicator.useWorldSpace = false;
            indicator.loop = true;
            indicator.positionCount = IndicatorSegments;
            indicator.numCornerVertices = 2;
            indicator.numCapVertices = 2;
            indicator.sortingOrder = 24;
            indicator.sharedMaterial = indicatorMaterial;
        }

        private void HideIndicator()
        {
            if (indicatorObject != null)
            {
                indicatorObject.SetActive(false);
            }
        }

        private static void DestroyObject(UnityEngine.Object value)
        {
            if (Application.isPlaying)
            {
                Destroy(value);
            }
            else
            {
                DestroyImmediate(value);
            }
        }
    }
}

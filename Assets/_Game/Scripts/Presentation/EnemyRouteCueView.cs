using System;
using OneStrokeDemon.Config;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>突进准备段显示锁定方向箭头；独立参考空间避免被角色素材缩放，离场/回池隐藏。</summary>
    public sealed class EnemyRouteCueView : MonoBehaviour
    {
        private LineRenderer line;
        private Material material;
        private float length;
        public bool IsVisible => line != null && line.enabled;

        public void Configure(IConfigProvider config, Transform referenceRoot)
        {
            if (line == null)
            {
                var go = new GameObject("Charge direction");
                go.transform.SetParent(referenceRoot, false);
                line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = false; line.positionCount = 5; line.sortingOrder = 24;
                material = new Material(Shader.Find("Sprites/Default"));
                line.sharedMaterial = material;
            }
            length = config.GetGlobal("endless_charge_cue_length_ref_px").FloatValue.Value;
            float width = config.GetGlobal("endless_charge_cue_width_ref_px").FloatValue.Value;
            if (!ColorUtility.TryParseHtmlString(config.GetGlobal("endless_charge_cue_color").StringValue, out Color color))
                throw new InvalidOperationException("Invalid endless_charge_cue_color.");
            line.startColor = line.endColor = color;
            line.widthMultiplier = referenceRoot.TransformVector(Vector3.right * width).magnitude;
            line.enabled = false;
        }

        public void Show(Vector2 center, Vector2 target, bool preparing)
        {
            line.enabled = preparing;
            if (!preparing) return;
            Vector2 direction = (target - center).normalized;
            Vector2 tip = center + direction * length;
            Vector2 side = new Vector2(-direction.y, direction.x) * length / 4f;
            Vector2 back = tip - direction * length / 3f;
            line.SetPosition(0, center); line.SetPosition(1, tip); line.SetPosition(2, back + side);
            line.SetPosition(3, tip); line.SetPosition(4, back - side);
        }
        public void ResetForPool() { if (line != null) line.enabled = false; }
        private void OnDestroy()
        {
            if (line != null) Destroy(line.gameObject);
            if (material != null) Destroy(material);
        }
    }
}

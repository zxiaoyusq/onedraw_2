using OneStrokeDemon.Input;
using UnityEngine;
using UnityEngine.UI;

namespace OneStrokeDemon.Presentation
{
    /// <summary>用UGUI顶点绘制三角、方形或圆形轮廓，避免为CD卡引入字体符号或贴图资产。</summary>
    [DisallowMultipleComponent]
    public sealed class GestureCooldownShapeGraphic : MaskableGraphic
    {
        private const int CircleSegments = 32;
        private GestureType gestureType;

        public GestureType GestureType => gestureType;

        public void Configure(GestureType configuredGestureType)
        {
            gestureType = configuredGestureType;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(rect.width, rect.height) * 0.34f;
            Vector2 center = rect.center;
            float thickness = Mathf.Max(2f, radius * 0.13f);
            switch (gestureType)
            {
                case GestureType.Triangle:
                    AddPolygon(helper, center, radius, thickness, 3, Mathf.PI * 0.5f);
                    break;
                case GestureType.Square:
                    AddPolygon(helper, center, radius, thickness, 4, Mathf.PI * 0.25f);
                    break;
                case GestureType.Circle:
                    AddPolygon(helper, center, radius, thickness, CircleSegments, 0f);
                    break;
            }
        }

        private void AddPolygon(
            VertexHelper helper,
            Vector2 center,
            float outerRadius,
            float thickness,
            int sides,
            float startAngle)
        {
            float innerRadius = Mathf.Max(0f, outerRadius - thickness);
            for (int index = 0; index < sides; index++)
            {
                float angle = startAngle + index * Mathf.PI * 2f / sides;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                helper.AddVert(center + direction * outerRadius, color, Vector2.zero);
                helper.AddVert(center + direction * innerRadius, color, Vector2.zero);
            }

            for (int index = 0; index < sides; index++)
            {
                int next = (index + 1) % sides;
                int outer = index * 2;
                int inner = outer + 1;
                int nextOuter = next * 2;
                int nextInner = nextOuter + 1;
                helper.AddTriangle(outer, nextOuter, nextInner);
                helper.AddTriangle(outer, nextInner, inner);
            }
        }
    }
}

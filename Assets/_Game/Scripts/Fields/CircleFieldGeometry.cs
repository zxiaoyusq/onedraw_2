using System;
using OneStrokeDemon.Input;
using UnityEngine;

namespace OneStrokeDemon.Fields
{
    /// <summary>提供圆形或多指矩形伤害带的目标覆盖查询，不依赖物理帧或MonoBehaviour。</summary>
    public static class CircleFieldGeometry
    {
        /// <summary>目标身体圆与圆阵或四边伤害带相交即视为进入，避免大型敌人刚过边缘时漏伤害。</summary>
        public static bool ContainsTarget(
            in GestureSpatialResult circle,
            Vector2 targetReferencePosition,
            float targetRadiusReferencePixels)
        {
            if (!circle.IsValid || circle.GestureType != GestureType.Circle ||
                circle.RadiusReferencePixels <= 0f ||
                (circle.VertexCount != 0 && circle.VertexCount != 4))
            {
                throw new ArgumentException(
                    "Damage field queries require a valid Circle semantic result with circle or band geometry.",
                    nameof(circle));
            }

            if (float.IsNaN(targetRadiusReferencePixels) ||
                float.IsInfinity(targetRadiusReferencePixels) ||
                targetRadiusReferencePixels < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(targetRadiusReferencePixels));
            }

            if (circle.VertexCount == 4)
            {
                Vector2 closest = new Vector2(
                    Mathf.Clamp(
                        targetReferencePosition.x,
                        circle.MinimumReferencePixels.x,
                        circle.MaximumReferencePixels.x),
                    Mathf.Clamp(
                        targetReferencePosition.y,
                        circle.MinimumReferencePixels.y,
                        circle.MaximumReferencePixels.y));
                return (targetReferencePosition - closest).sqrMagnitude <=
                       targetRadiusReferencePixels * targetRadiusReferencePixels;
            }

            float combinedRadius = circle.RadiusReferencePixels + targetRadiusReferencePixels;
            return (targetReferencePosition - circle.CenterReferencePixels).sqrMagnitude <=
                   combinedRadius * combinedRadius;
        }
    }
}

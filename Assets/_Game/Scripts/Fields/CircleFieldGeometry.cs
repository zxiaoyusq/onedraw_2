using System;
using OneStrokeDemon.Input;
using UnityEngine;

namespace OneStrokeDemon.Fields
{
    /// <summary>提供圆形法阵的目标覆盖查询，不依赖物理帧或MonoBehaviour。</summary>
    public static class CircleFieldGeometry
    {
        /// <summary>目标身体圆与法阵相交即视为进入，避免大型敌人中心刚过边缘时漏伤害。</summary>
        public static bool ContainsTarget(
            in GestureSpatialResult circle,
            Vector2 targetReferencePosition,
            float targetRadiusReferencePixels)
        {
            if (!circle.IsValid || circle.GestureType != GestureType.Circle ||
                circle.RadiusReferencePixels <= 0f)
            {
                throw new ArgumentException(
                    "Circle field queries require a valid circle spatial result.",
                    nameof(circle));
            }

            if (float.IsNaN(targetRadiusReferencePixels) ||
                float.IsInfinity(targetRadiusReferencePixels) ||
                targetRadiusReferencePixels < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(targetRadiusReferencePixels));
            }

            float combinedRadius = circle.RadiusReferencePixels + targetRadiusReferencePixels;
            return (targetReferencePosition - circle.CenterReferencePixels).sqrMagnitude <=
                   combinedRadius * combinedRadius;
        }
    }
}

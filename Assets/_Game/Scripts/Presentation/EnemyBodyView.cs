using System;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Config;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>缓存首帧主体几何；缩放、可划中区域和较小接触区域由配置统一装配，动画换帧不重算。</summary>
    [DisallowMultipleComponent]
    public sealed class EnemyBodyView : MonoBehaviour
    {
        private bool captured;
        private Bounds nativeBounds;
        private Vector3 localCenter;
        private Vector3 contactLocalSize;
        private WeakpointController weakpoint;

        public Collider2D HitCollider { get; private set; }
        public EnemyBodyLayout Layout { get; private set; }
        public Vector3 Center => transform.TransformPoint(localCenter);
        public Vector3 LocalCenter => localCenter;
        public float ContactRadiusReferencePixels => (float)(Math.Max(Layout.ReferenceWidth, Layout.ReferenceHeight) * Layout.ContactScale / 2d);
        public float HitRadiusReferencePixels { get; private set; }

        /// <summary>接触区域是实际主体内缩后的轴对齐盒，独立于可划中区域，不新增物理Collider污染笔迹查询。</summary>
        public Bounds ContactBounds => new Bounds(Center, transform.TransformVector(contactLocalSize));

        public void Configure(EnemyConfig config, SpriteRenderer primary, EnemyBehaviorDefinition behavior)
        {
            if (!captured)
            {
                Bounds bounds = primary.sprite.bounds;
                Vector3 minimum = transform.InverseTransformPoint(primary.transform.TransformPoint(bounds.min));
                Vector3 maximum = transform.InverseTransformPoint(primary.transform.TransformPoint(bounds.max));
                nativeBounds = new Bounds((minimum + maximum) * 0.5f, maximum - minimum);
                weakpoint = GetComponentInChildren<WeakpointController>(true);
                captured = true;
            }
            Layout = EnemyBodyLayout.Create(config, nativeBounds.min.x, nativeBounds.min.y, nativeBounds.size.x, nativeBounds.size.y);
            transform.localScale = Vector3.one * (float)Layout.Scale;
            localCenter = new Vector3((float)Layout.CenterX, (float)Layout.CenterY, 0f);
            contactLocalSize = new Vector3((float)(Layout.Width * Layout.ContactScale), (float)(Layout.Height * Layout.ContactScale), 0f);
            if (behavior.Type == EnemyBehaviorType.BombHazard)
            {
                // 红圈自身就是危险范围，不能再用矩形角落或另一个隐藏半径提前引爆。
                var circle = HitCollider as CircleCollider2D;
                if (circle == null) circle = gameObject.AddComponent<CircleCollider2D>();
                circle.offset = localCenter;
                circle.radius = behavior.IndicatorRadiusReferencePixels / (float)Layout.Scale;
                HitCollider = circle;
                HitRadiusReferencePixels = behavior.IndicatorRadiusReferencePixels;
            }
            else
            {
                var box = HitCollider as BoxCollider2D;
                // Unity原生组件缺失时可能是“假null”；不能用??跳过其重载的空值判定。
                if (box == null) box = GetComponent<BoxCollider2D>();
                if (box == null) box = gameObject.AddComponent<BoxCollider2D>();
                box.offset = localCenter;
                box.size = new Vector2((float)Layout.Width, (float)Layout.Height);
                HitCollider = box;
                HitRadiusReferencePixels = (float)(Math.Max(Layout.ReferenceWidth, Layout.ReferenceHeight) / 2d);
            }
            HitCollider.isTrigger = true;
            HitCollider.enabled = true;
            if (weakpoint != null)
            {
                // 弱点配置本来就是参考像素；抵消演员素材缩放，避免20px弱点膨胀成上千像素。
                weakpoint.transform.localPosition = localCenter;
                weakpoint.transform.localScale = Vector3.one / (float)Layout.Scale;
            }
        }
    }
}

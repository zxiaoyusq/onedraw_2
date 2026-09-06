using OneStrokeDemon.Levels;
using UnityEngine;

namespace OneStrokeDemon.Presentation
{
    /// <summary>CD卡复用教学的双触点方向示意；类型名保留以维护既有Unity脚本资源身份。</summary>
    [DisallowMultipleComponent]
    public sealed class GestureCooldownShapeGraphic : TutorialGestureGraphic
    {
        /// <summary>使用权威多指配置绘制图标，不从旧形状技能标识猜测操作。</summary>
        public void Configure(long fingerCount, string direction)
        {
            raycastTarget = false;
            SetGesture(TutorialProtocol.FromMultiTouch(fingerCount, direction));
        }
    }
}

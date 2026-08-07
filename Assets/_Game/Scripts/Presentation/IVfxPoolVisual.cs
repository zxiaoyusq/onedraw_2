namespace OneStrokeDemon.Presentation
{
    /// <summary>
    /// 允许组件型VFX参与通用池的播放、进度和复位，而不让对象池依赖具体特效类型。
    /// </summary>
    public interface IVfxPoolVisual
    {
        /// <summary>按配置生命周期和排序开始一次新的播放。</summary>
        void PlayVfx(string sortingLayer, int sortingOrder, float lifetimeSeconds);

        /// <summary>按0到1的生命周期进度刷新表现。</summary>
        void AdvanceVfx(float normalizedProgress);

        /// <summary>停止并清空全部可见状态，保证下一租约没有残影。</summary>
        void ResetVfx();
    }
}

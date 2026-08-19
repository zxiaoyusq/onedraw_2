namespace OneStrokeDemon.Input
{
    /// <summary>多指手势在参考像素空间中的主运动模式。</summary>
    public enum MultiTouchGestureDirection
    {
        /// <summary>所有参与手指的参考像素Y坐标总体增加。</summary>
        Up,

        /// <summary>所有参与手指的参考像素Y坐标总体减少。</summary>
        Down,

        /// <summary>两根手指分别朝它们的起始中点移动并缩短指间距离。</summary>
        PinchIn,
    }
}

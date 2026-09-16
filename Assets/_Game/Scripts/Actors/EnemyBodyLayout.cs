using System;
using OneStrokeDemon.Config;

namespace OneStrokeDemon.Actors
{
    /// <summary>按首帧原始矩形与配置主体区域计算等比缩放；纯数值规则，不依赖Unity生命周期。</summary>
    public readonly struct EnemyBodyLayout
    {
        private EnemyBodyLayout(double scale, double x, double y, double width, double height, double contactScale)
        { Scale = scale; CenterX = x; CenterY = y; Width = width; Height = height; ContactScale = contactScale; }

        public double Scale { get; }
        public double CenterX { get; }
        public double CenterY { get; }
        public double Width { get; }
        public double Height { get; }
        public double ContactScale { get; }
        public double ReferenceWidth => Width * Scale;
        public double ReferenceHeight => Height * Scale;

        /// <summary>输入矩形必须是演员根局部空间中的原始Sprite矩形，不能每帧读取变形后的世界包围盒。</summary>
        public static EnemyBodyLayout Create(EnemyConfig config, double left, double bottom, double width, double height)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (config.BodyHeightRefPx <= 0f || config.BodyHeightNorm <= 0f || config.BodyWidthNorm <= 0f)
                throw new ArgumentException("Enemy body configuration must be validated before layout.", nameof(config));
            if (!Finite(left) || !Finite(bottom) || !Finite(width) || !Finite(height) || width <= 0d || height <= 0d)
                throw new ArgumentOutOfRangeException(nameof(width), "Native sprite bounds must be finite and non-degenerate.");
            double bodyWidth = width * config.BodyWidthNorm, bodyHeight = height * config.BodyHeightNorm;
            return new EnemyBodyLayout(config.BodyHeightRefPx / bodyHeight,
                left + width * config.BodyCenterXNorm, bottom + height * config.BodyCenterYNorm,
                bodyWidth, bodyHeight, config.ContactScale);
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}

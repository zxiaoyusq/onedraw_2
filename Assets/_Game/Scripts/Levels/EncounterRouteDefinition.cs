using System;
using OneStrokeDemon.Config;

namespace OneStrokeDemon.Levels
{
    /// <summary>无尽队伍共用的路线参数；不消费单个怪物的Sine/Dive原型或精英速度倍率。</summary>
    public sealed class EncounterRouteDefinition
    {
        public EncounterRouteDefinition(EncounterTemplateConfig row, IConfigProvider config)
        {
            Type = row.RouteType;
            Speed = row.RouteSpeedRefPxSec;
            FormationSeconds = row.FormationSec;
            ArcHeight = row.ArcHeightRefPx;
            ChargeWindup = row.ChargeWindupSec;
            ChargeSpeed = row.ChargeSpeedRefPxSec;
            RangedHoldSeconds = row.RangedHoldSec;
            EntryPadding = Float(config, "endless_entry_padding_ref_px");
            BodyMargin = Float(config, "endless_body_margin_ref_px");
            BottomNormalized = Float(config, "endless_combat_bottom_normalized");
            TopNormalized = Float(config, "endless_combat_top_normalized");
            if ((Type != "Straight" && Type != "Arc" && Type != "Charge") ||
                !Positive(Speed) || !Positive(FormationSeconds) || !Positive(ChargeSpeed) ||
                !Positive(ChargeWindup) || !Positive(RangedHoldSeconds) || !Positive(EntryPadding) ||
                !Positive(BodyMargin) || !Finite(ArcHeight) || BottomNormalized < 0 ||
                TopNormalized > 1 || !Finite(BottomNormalized) || !Finite(TopNormalized) || BottomNormalized >= TopNormalized)
                throw new InvalidOperationException($"Invalid encounter route '{row.TemplateId}'.");
        }

        public string Type { get; }
        public double Speed { get; }
        public double FormationSeconds { get; }
        public double ArcHeight { get; }
        public double ChargeWindup { get; }
        public double ChargeSpeed { get; }
        public double RangedHoldSeconds { get; }
        public double EntryPadding { get; }
        public double BodyMargin { get; }
        public double BottomNormalized { get; }
        public double TopNormalized { get; }
        private static double Float(IConfigProvider c, string key) => c.GetGlobal(key).FloatValue ?? throw new InvalidOperationException($"Missing route Global '{key}'.");
        private static bool Positive(double v) => Finite(v) && v > 0;
        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }
}

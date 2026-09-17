using System;

namespace OneStrokeDemon.Levels
{
    /// <summary>出生请求携带的实例路线契约。Position仍是作者槽位，画外实际位置由本契约显式计算，不放宽教学归一化坐标。</summary>
    public sealed class EncounterRouteSpawn
    {
        public EncounterRouteSpawn(EncounterRouteDefinition route, double delay, double minimumLayoutX,
            double speedMultiplier, double minimumReactionSeconds, bool retreat)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            if (!Finite(delay) || delay < 0 || delay >= route.FormationSeconds ||
                !Finite(minimumLayoutX) || minimumLayoutX < 0 || minimumLayoutX > 1 ||
                !Finite(speedMultiplier) || speedMultiplier <= 0 ||
                !Finite(minimumReactionSeconds) || minimumReactionSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(delay), "Invalid encounter instance timing or layout.");
            Route = route; Delay = delay; MinimumLayoutX = minimumLayoutX;
            SpeedMultiplier = speedMultiplier; MinimumReactionSeconds = minimumReactionSeconds; Retreat = retreat;
        }
        public EncounterRouteDefinition Route { get; }
        public double Delay { get; }
        public double MinimumLayoutX { get; }
        public double SpeedMultiplier { get; }
        public double MinimumReactionSeconds { get; }
        public bool Retreat { get; }
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}

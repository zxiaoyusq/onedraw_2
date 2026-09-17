using System;

namespace OneStrokeDemon.Levels
{
    /// <summary>有界分段路线：队伍平移/缓弧、准备锁向、接近或停留退场。墙阻挡不提交时间，解除后不追赶历史位置。</summary>
    public sealed class EncounterRouteRuntime
    {
        private readonly EncounterRouteSpawn spawn;
        private readonly double startX, laneY, speed, endX, endY, formationEnd, windup, approachDuration;
        private readonly double playerX, playerY, playerHalfWidth, playerHalfHeight;
        private readonly double left, right, bottom, top, bodyHalfWidth, bodyHalfHeight;

        public EncounterRouteRuntime(EncounterRouteSpawn spawn, double layoutX, double layoutY,
            double referenceWidth, double left, double right, double bottom, double top,
            double bodyHalfWidth, double bodyHalfHeight, double contactHalfWidth, double contactHalfHeight,
            double playerX, double playerY, double playerHalfWidth, double playerHalfHeight)
        {
            this.spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
            this.left = left; this.right = right; this.bottom = bottom; this.top = top;
            this.bodyHalfWidth = bodyHalfWidth; this.bodyHalfHeight = bodyHalfHeight;
            this.playerX = playerX; this.playerY = playerY;
            this.playerHalfWidth = playerHalfWidth; this.playerHalfHeight = playerHalfHeight;
            var route = spawn.Route;
            speed = route.Speed * spawn.SpeedMultiplier;
            if (!Finite(layoutX) || !Finite(layoutY) || layoutX < spawn.MinimumLayoutX || layoutX > 1 || layoutY < 0 || layoutY > 1 ||
                !Finite(referenceWidth) || referenceWidth <= 0 || !Finite(left) || !Finite(right) || !Finite(bottom) || !Finite(top) ||
                !Finite(playerX) || !Finite(playerY) || !Positive(playerHalfWidth) || !Positive(playerHalfHeight) ||
                !Positive(bodyHalfWidth) || !Positive(bodyHalfHeight) || !Positive(contactHalfWidth) || !Positive(contactHalfHeight) ||
                route.EntryPadding <= bodyHalfWidth || speed <= 0 || spawn.Delay < 0 || spawn.Delay >= route.FormationSeconds ||
                spawn.MinimumReactionSeconds < 0 || bodyHalfWidth <= 0 || bodyHalfHeight <= 0 ||
                route.BodyMargin < Math.Max(bodyHalfWidth, bodyHalfHeight) ||
                top - bottom <= 2 * (route.BodyMargin + Math.Abs(route.ArcHeight)) || right <= left)
                throw new ArgumentException("Route geometry cannot fit configured combat area.");
            startX = right + route.EntryPadding + (layoutX - spawn.MinimumLayoutX) * referenceWidth;
            double margin = route.BodyMargin + Math.Abs(route.ArcHeight);
            laneY = bottom + margin + layoutY * (top - bottom - 2 * margin);
            formationEnd = route.FormationSeconds - spawn.Delay;
            endX = startX - speed * formationEnd;
            endY = laneY;
            FirstVisibleAge = Math.Max(0, (startX - bodyHalfWidth - right) / speed);
            // 队形结束前不可碰到玩家；配置错误必须暴露，不能用隐形无敌掩盖。
            double contactFraction = EntryFraction(endX, endY, playerX, playerY,
                playerHalfWidth + contactHalfWidth, playerHalfHeight + contactHalfHeight);
            if (contactFraction <= 0 || endX <= playerX + playerHalfWidth + contactHalfWidth ||
                FirstVisibleAge >= formationEnd)
                throw new ArgumentException("Formation ends before visible entry or inside player contact bounds.");
            windup = route.Type == "Charge" && !spawn.Retreat ? route.ChargeWindup : 0;
            double distance = Distance(endX, endY, playerX, playerY);
            double approachSpeed = route.Type == "Charge" ? route.ChargeSpeed * spawn.SpeedMultiplier : speed;
            double contactProgress = route.Type == "Charge" ? Math.Sqrt(contactFraction) : contactFraction;
            approachDuration = Math.Max(distance / approachSpeed,
                Math.Max(0, FirstVisibleAge + spawn.MinimumReactionSeconds - formationEnd - windup) / contactProgress);
            EarliestContactAge = spawn.Retreat ? double.PositiveInfinity : formationEnd + windup + approachDuration * contactProgress;
            AttackReadyAge = FirstVisibleAge + spawn.MinimumReactionSeconds;
        }

        public double Age { get; private set; }
        public double FirstVisibleAge { get; }
        public double EarliestContactAge { get; }
        public double AttackReadyAge { get; }
        public EncounterRouteSample Current => Sample(Age);

        /// <summary>只提交已通过墙体约束的时间；delta来自Gameplay时钟并按本体Buff缩放。</summary>
        public void Commit(double delta)
        {
            if (double.IsNaN(delta) || double.IsInfinity(delta) || delta < 0) throw new ArgumentOutOfRangeException(nameof(delta));
            Age += delta;
        }

        public EncounterRouteSample Sample(double age)
        {
            if (double.IsNaN(age) || double.IsInfinity(age) || age < 0) throw new ArgumentOutOfRangeException(nameof(age));
            var route = spawn.Route;
            if (age <= formationEnd)
            {
                double arc = route.Type == "Arc" ? route.ArcHeight * Math.Sin(Math.PI * (age + spawn.Delay) / route.FormationSeconds) : 0;
                return new EncounterRouteSample(startX - speed * age, laneY + arc, false, false, false);
            }
            double after = age - formationEnd;
            if (spawn.Retreat)
            {
                double retreatTime = Math.Max(0, after - route.RangedHoldSeconds);
                double x = endX + speed * retreatTime;
                return new EncounterRouteSample(x, endY, false, retreatTime > 0, x - bodyHalfWidth > right + route.EntryPadding);
            }
            if (after < windup) return new EncounterRouteSample(endX, endY, true, false, false);
            double progress = Math.Min(1, (after - windup) / approachDuration);
            if (route.Type == "Charge") progress *= progress;
            return new EncounterRouteSample(endX + (playerX - endX) * progress, endY + (playerY - endY) * progress, false, false, false);
        }

        /// <summary>位置必须实际在安全战斗区内，且已经留足可见反应窗口。退场不再发起或释放攻击。</summary>
        public bool CanAttack(double x, double y) => Age >= AttackReadyAge && !Current.Retreating &&
            x - bodyHalfWidth >= left && x + bodyHalfWidth <= right &&
            y - bodyHalfHeight >= bottom && y + bodyHalfHeight <= top;

        /// <summary>无墙/无减速的首次投射物命中预测：同一路线采样发射点，再解射线与膨胀玩家盒的交点。</summary>
        public double PredictProjectileImpact(double attackWindup, double projectileSpeed, double projectileRadius)
        {
            if (!Finite(attackWindup) || attackWindup < 0 || !Positive(projectileSpeed) || !Finite(projectileRadius) || projectileRadius < 0)
                throw new ArgumentOutOfRangeException(nameof(projectileSpeed));
            double release = AttackReadyAge + attackWindup;
            var p = Sample(release);
            if (p.Retreating || p.X - bodyHalfWidth < left || p.X + bodyHalfWidth > right || p.Y + bodyHalfHeight > top || p.Y - bodyHalfHeight < bottom)
                return double.PositiveInfinity;
            double fraction = EntryFraction(p.X, p.Y, playerX, playerY, playerHalfWidth + projectileRadius, playerHalfHeight + projectileRadius);
            return release + Distance(p.X, p.Y, playerX, playerY) * fraction / projectileSpeed;
        }

        private static double EntryFraction(double x, double y, double targetX, double targetY, double halfWidth, double halfHeight)
        {
            // 线段终点位于目标中心，两个轴的入盒比例最大值就是精确首次接触比例。
            double dx = Math.Abs(x - targetX), dy = Math.Abs(y - targetY);
            return Math.Max(dx <= halfWidth ? 0 : 1 - halfWidth / dx, dy <= halfHeight ? 0 : 1 - halfHeight / dy);
        }
        private static double Distance(double x, double y, double tx, double ty) => Math.Sqrt((x - tx) * (x - tx) + (y - ty) * (y - ty));
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        private static bool Positive(double value) => Finite(value) && value > 0;
    }
}

namespace OneStrokeDemon.Levels
{
    /// <summary>参考像素主体中心与阶段事实，表现与物理集成读取同一快照。</summary>
    public readonly struct EncounterRouteSample
    {
        internal EncounterRouteSample(double x, double y, bool preparing, bool retreating, bool exited)
        { X = x; Y = y; Preparing = preparing; Retreating = retreating; Exited = exited; }
        public double X { get; }
        public double Y { get; }
        public bool Preparing { get; }
        public bool Retreating { get; }
        public bool Exited { get; }
    }
}

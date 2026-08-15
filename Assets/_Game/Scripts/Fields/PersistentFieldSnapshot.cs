using OneStrokeDemon.Input;

namespace OneStrokeDemon.Fields
{
    /// <summary>供表现、后续玩法消费者和测试读取的单个活动场域不可变快照。</summary>
    public readonly struct PersistentFieldSnapshot
    {
        internal PersistentFieldSnapshot(
            string fieldId,
            GestureType gestureType,
            float remainingSeconds,
            long currentDurability,
            in SquareWallDefinition squareWall,
            in GestureSpatialResult spatialResult)
        {
            FieldId = fieldId;
            GestureType = gestureType;
            RemainingSeconds = remainingSeconds;
            CurrentDurability = currentDurability;
            SquareWall = squareWall;
            SpatialResult = spatialResult;
            IsActive = true;
        }

        public bool IsActive { get; }
        public string FieldId { get; }
        public GestureType GestureType { get; }
        public float RemainingSeconds { get; }
        public long CurrentDurability { get; }
        public SquareWallDefinition SquareWall { get; }
        public GestureSpatialResult SpatialResult { get; }
    }
}

using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>保存一次有效方形识别所采用的四个候选顶点及置信度。</summary>
    public readonly struct SquareGestureMatch
    {
        internal SquareGestureMatch(
            Vector2 first,
            Vector2 second,
            Vector2 third,
            Vector2 fourth,
            float confidence)
        {
            First = first;
            Second = second;
            Third = third;
            Fourth = fourth;
            Confidence = confidence;
            IsMatch = true;
        }

        public bool IsMatch { get; }
        public Vector2 First { get; }
        public Vector2 Second { get; }
        public Vector2 Third { get; }
        public Vector2 Fourth { get; }
        public float Confidence { get; }
    }
}

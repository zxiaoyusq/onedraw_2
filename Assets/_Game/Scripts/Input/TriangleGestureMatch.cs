using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>保存一次有效三角识别使用的三个候选顶点和置信度，供同一笔势的表现层复用。</summary>
    public readonly struct TriangleGestureMatch
    {
        internal TriangleGestureMatch(
            Vector2 first,
            Vector2 second,
            Vector2 third,
            float confidence)
        {
            First = first;
            Second = second;
            Third = third;
            Confidence = confidence;
            IsMatch = true;
        }

        public bool IsMatch { get; }

        public Vector2 First { get; }

        public Vector2 Second { get; }

        public Vector2 Third { get; }

        public float Confidence { get; }
    }
}

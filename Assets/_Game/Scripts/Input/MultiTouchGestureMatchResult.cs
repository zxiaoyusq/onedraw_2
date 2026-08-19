using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>保存已匹配多指规则及按起点横坐标排序的不可变触点空间结果。</summary>
    public sealed class MultiTouchGestureMatchResult
    {
        private readonly IReadOnlyList<MultiTouchGestureSample> samples;
        private readonly IReadOnlyList<Vector2> representativePath;

        internal MultiTouchGestureMatchResult(
            MultiTouchGestureRule rule,
            MultiTouchGestureSample[] sortedSamples,
            ulong traceId,
            IReadOnlyList<Vector2> capturedRepresentativePath)
        {
            Rule = rule ?? throw new ArgumentNullException(nameof(rule));
            if (sortedSamples == null || sortedSamples.Length != rule.FingerCount)
            {
                throw new ArgumentException("Matched samples must have the configured finger count.", nameof(sortedSamples));
            }

            var frozenSamples = (MultiTouchGestureSample[])sortedSamples.Clone();
            samples = Array.AsReadOnly(frozenSamples);

            Vector2 startCenter = Vector2.zero;
            Vector2 endCenter = Vector2.zero;
            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;
            double earliestStart = double.PositiveInfinity;
            double latestEnd = double.NegativeInfinity;
            for (int index = 0; index < frozenSamples.Length; index += 1)
            {
                MultiTouchGestureSample sample = frozenSamples[index];
                startCenter += sample.StartPosition;
                endCenter += sample.EndPosition;
                Include(sample.StartPosition, ref minX, ref minY, ref maxX, ref maxY);
                Include(sample.EndPosition, ref minX, ref minY, ref maxX, ref maxY);
                earliestStart = Math.Min(earliestStart, sample.StartedAt);
                latestEnd = Math.Max(latestEnd, sample.EndedAt);
            }

            StartCenter = startCenter / frozenSamples.Length;
            EndCenter = endCenter / frozenSamples.Length;
            SwipeBounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
            DurationSeconds = latestEnd - earliestStart;
            TraceId = traceId;
            representativePath = FreezeRepresentativePath(
                capturedRepresentativePath,
                StartCenter,
                EndCenter);
        }

        /// <summary>获取本次匹配的注入规则。</summary>
        public MultiTouchGestureRule Rule { get; }

        /// <summary>获取匹配规则的稳定ID。</summary>
        public string GestureId => Rule.GestureId;

        /// <summary>获取实际且精确匹配的手指数。</summary>
        public int FingerCount => Rule.FingerCount;

        /// <summary>获取已匹配的主运动模式。</summary>
        public MultiTouchGestureDirection Direction => Rule.Direction;

        /// <summary>获取按起点横坐标排序的不可变触点采样。</summary>
        public IReadOnlyList<MultiTouchGestureSample> Samples => samples;

        /// <summary>获取生产输入为本组分配的高位命名空间轨迹ID；纯识别调用返回零。</summary>
        public ulong TraceId { get; }

        /// <summary>
        /// 获取双指位置中点形成的唯一不可变路径；没有逐点采样的纯规则调用退化为起终中心连线。
        /// </summary>
        public IReadOnlyList<Vector2> RepresentativePath => representativePath;

        /// <summary>获取全部手指起点的平均中心。</summary>
        public Vector2 StartCenter { get; }

        /// <summary>获取全部手指终点的平均中心。</summary>
        public Vector2 EndCenter { get; }

        /// <summary>获取覆盖全部起终点的参考像素包围框。</summary>
        public Rect SwipeBounds { get; }

        /// <summary>获取从最早起指到最晚抬指的完整输入时长。</summary>
        public double DurationSeconds { get; }

        private static IReadOnlyList<Vector2> FreezeRepresentativePath(
            IReadOnlyList<Vector2> capturedPath,
            Vector2 startCenter,
            Vector2 endCenter)
        {
            if (capturedPath != null && capturedPath.Count >= 2)
            {
                var frozen = new Vector2[capturedPath.Count];
                for (int index = 0; index < capturedPath.Count; index += 1)
                {
                    Vector2 point = capturedPath[index];
                    if (float.IsNaN(point.x) || float.IsInfinity(point.x) ||
                        float.IsNaN(point.y) || float.IsInfinity(point.y))
                    {
                        throw new ArgumentException(
                            "Representative path points must be finite.",
                            nameof(capturedPath));
                    }

                    frozen[index] = point;
                }

                return Array.AsReadOnly(frozen);
            }

            return Array.AsReadOnly(new[] { startCenter, endCenter });
        }

        private static void Include(
            Vector2 point,
            ref float minX,
            ref float minY,
            ref float maxX,
            ref float maxY)
        {
            minX = Mathf.Min(minX, point.x);
            minY = Mathf.Min(minY, point.y);
            maxX = Mathf.Max(maxX, point.x);
            maxY = Mathf.Max(maxY, point.y);
        }
    }
}

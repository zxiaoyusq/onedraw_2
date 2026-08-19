using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>保存已匹配多指规则及按起点横坐标排序的不可变触点空间结果。</summary>
    public sealed class MultiTouchGestureMatchResult
    {
        private readonly IReadOnlyList<MultiTouchGestureSample> samples;

        internal MultiTouchGestureMatchResult(
            MultiTouchGestureRule rule,
            MultiTouchGestureSample[] sortedSamples)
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

        /// <summary>获取全部手指起点的平均中心。</summary>
        public Vector2 StartCenter { get; }

        /// <summary>获取全部手指终点的平均中心。</summary>
        public Vector2 EndCenter { get; }

        /// <summary>获取覆盖全部起终点的参考像素包围框。</summary>
        public Rect SwipeBounds { get; }

        /// <summary>获取从最早起指到最晚抬指的完整输入时长。</summary>
        public double DurationSeconds { get; }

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

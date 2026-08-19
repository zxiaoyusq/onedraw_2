using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace OneStrokeDemon.Input
{
    /// <summary>按注入规则识别同时存在的多指竖滑或双指向内合拢，不依赖Unity生命周期与技能系统。</summary>
    public sealed class MultiTouchGestureRecognizer
    {
        private readonly IReadOnlyList<MultiTouchGestureRule> rules;

        /// <summary>复制并验证调用方注入的非空、无歧义规则集合。</summary>
        public MultiTouchGestureRecognizer(IReadOnlyList<MultiTouchGestureRule> rules)
        {
            if (rules == null || rules.Count == 0)
            {
                throw new ArgumentException("At least one multi-touch rule is required.", nameof(rules));
            }

            var copiedRules = new MultiTouchGestureRule[rules.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var signatures = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < rules.Count; index += 1)
            {
                MultiTouchGestureRule rule = rules[index]
                    ?? throw new ArgumentException("Multi-touch rules must not contain null.", nameof(rules));
                if (!ids.Add(rule.GestureId))
                {
                    throw new ArgumentException($"Duplicate multi-touch gesture ID '{rule.GestureId}'.", nameof(rules));
                }

                string signature = $"{rule.FingerCount}:{rule.Direction}";
                if (!signatures.Add(signature))
                {
                    throw new ArgumentException(
                        $"Duplicate multi-touch signature '{signature}' would be ambiguous.",
                        nameof(rules));
                }

                copiedRules[index] = rule;
            }

            this.rules = new ReadOnlyCollection<MultiTouchGestureRule>(copiedRules);
        }

        /// <summary>获取构造时冻结的识别规则。</summary>
        public IReadOnlyList<MultiTouchGestureRule> Rules => rules;

        /// <summary>尝试按精确手指数匹配一条规则；多出的手指不会降级匹配较少手指的规则。</summary>
        public bool TryMatch(
            IReadOnlyList<MultiTouchGestureSample> samples,
            out MultiTouchGestureMatchResult result)
        {
            return TryMatch(samples, 0UL, null, out result);
        }

        /// <summary>供输入收集器在不改变识别规则的前提下附带同组双指中点轨迹。</summary>
        internal bool TryMatch(
            IReadOnlyList<MultiTouchGestureSample> samples,
            ulong traceId,
            IReadOnlyList<Vector2> representativePath,
            out MultiTouchGestureMatchResult result)
        {
            result = null;
            if (samples == null || samples.Count < 2)
            {
                return false;
            }

            var sortedSamples = new MultiTouchGestureSample[samples.Count];
            var pointerIds = new HashSet<int>();
            for (int index = 0; index < samples.Count; index += 1)
            {
                MultiTouchGestureSample sample = samples[index];
                if (!pointerIds.Add(sample.PointerId))
                {
                    return false;
                }

                sortedSamples[index] = sample;
            }

            Array.Sort(sortedSamples, SampleStartComparer.Instance);
            for (int index = 0; index < rules.Count; index += 1)
            {
                MultiTouchGestureRule rule = rules[index];
                if (rule.FingerCount == sortedSamples.Length && Matches(rule, sortedSamples))
                {
                    result = new MultiTouchGestureMatchResult(
                        rule,
                        sortedSamples,
                        traceId,
                        representativePath);
                    return true;
                }
            }

            return false;
        }

        private static bool Matches(
            MultiTouchGestureRule rule,
            IReadOnlyList<MultiTouchGestureSample> samples)
        {
            double earliestStart = double.PositiveInfinity;
            double latestStart = double.NegativeInfinity;
            double earliestEnd = double.PositiveInfinity;
            double latestEnd = double.NegativeInfinity;
            for (int index = 0; index < samples.Count; index += 1)
            {
                MultiTouchGestureSample sample = samples[index];
                earliestStart = Math.Min(earliestStart, sample.StartedAt);
                latestStart = Math.Max(latestStart, sample.StartedAt);
                earliestEnd = Math.Min(earliestEnd, sample.EndedAt);
                latestEnd = Math.Max(latestEnd, sample.EndedAt);
            }

            if (latestStart - earliestStart > rule.JoinWindowSeconds ||
                latestEnd - earliestEnd > rule.ReleaseSkewSeconds ||
                latestStart > earliestEnd)
            {
                return false;
            }

            return rule.Direction == MultiTouchGestureDirection.PinchIn
                ? MatchesPinchIn(rule, samples)
                : MatchesVerticalSwipe(rule, samples);
        }

        private static bool MatchesVerticalSwipe(
            MultiTouchGestureRule rule,
            IReadOnlyList<MultiTouchGestureSample> samples)
        {
            float directionSign = rule.Direction == MultiTouchGestureDirection.Up ? 1f : -1f;
            for (int index = 0; index < samples.Count; index += 1)
            {
                MultiTouchGestureSample sample = samples[index];
                Vector2 travel = sample.EndPosition - sample.StartPosition;
                float directionalTravel = travel.y * directionSign;
                float horizontalTravel = Mathf.Abs(travel.x);
                float maximumOffAxisDeviation = Mathf.Max(
                    horizontalTravel,
                    sample.MaximumHorizontalDeviationReferencePixels);
                if (directionalTravel < rule.MinimumTravelReferencePixels ||
                    maximumOffAxisDeviation > rule.MaximumOffAxisDriftReferencePixels)
                {
                    return false;
                }

                float deviationDegrees = Mathf.Atan2(horizontalTravel, directionalTravel) * Mathf.Rad2Deg;
                if (deviationDegrees > rule.DirectionToleranceDegrees)
                {
                    return false;
                }
            }

            return FingerOrderAndSpacingAreValid(rule, samples);
        }

        /// <summary>
        /// PinchIn以两指起始中点为共同目标：两指都必须向内移动至少总收缩阈值的一半，
        /// 起止指距还必须整体缩短到配置值，避免单指横划或两指平移误触。
        /// </summary>
        private static bool MatchesPinchIn(
            MultiTouchGestureRule rule,
            IReadOnlyList<MultiTouchGestureSample> samples)
        {
            if (samples.Count != 2 || !FingerOrderAndSpacingAreValid(rule, samples))
            {
                return false;
            }

            MultiTouchGestureSample left = samples[0];
            MultiTouchGestureSample right = samples[1];
            float startSpacing = Vector2.Distance(left.StartPosition, right.StartPosition);
            float endSpacing = Vector2.Distance(left.EndPosition, right.EndPosition);
            if (startSpacing - endSpacing < rule.MinimumTravelReferencePixels)
            {
                return false;
            }

            Vector2 startCenter = (left.StartPosition + right.StartPosition) * 0.5f;
            Vector2 endCenter = (left.EndPosition + right.EndPosition) * 0.5f;
            if (Vector2.Distance(startCenter, endCenter) > rule.MaximumOffAxisDriftReferencePixels)
            {
                return false;
            }

            float minimumPerFingerTravel = rule.MinimumTravelReferencePixels * 0.5f;
            for (int index = 0; index < samples.Count; index += 1)
            {
                MultiTouchGestureSample sample = samples[index];
                Vector2 target = startCenter - sample.StartPosition;
                Vector2 travel = sample.EndPosition - sample.StartPosition;
                float targetLength = target.magnitude;
                if (targetLength <= Mathf.Epsilon)
                {
                    return false;
                }

                Vector2 targetDirection = target / targetLength;
                float inwardTravel = Vector2.Dot(travel, targetDirection);
                float offAxisTravel = Mathf.Abs(Cross(travel, targetDirection));
                if (inwardTravel < minimumPerFingerTravel ||
                    offAxisTravel > rule.MaximumOffAxisDriftReferencePixels)
                {
                    return false;
                }

                float deviationDegrees = Mathf.Atan2(offAxisTravel, inwardTravel) * Mathf.Rad2Deg;
                if (deviationDegrees > rule.DirectionToleranceDegrees)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool FingerOrderAndSpacingAreValid(
            MultiTouchGestureRule rule,
            IReadOnlyList<MultiTouchGestureSample> samples)
        {
            for (int index = 1; index < samples.Count; index += 1)
            {
                MultiTouchGestureSample previous = samples[index - 1];
                MultiTouchGestureSample current = samples[index];
                if (current.EndPosition.x <= previous.EndPosition.x ||
                    !SpacingIsValid(
                        Vector2.Distance(previous.StartPosition, current.StartPosition),
                        rule) ||
                    !SpacingIsValid(
                        Vector2.Distance(previous.EndPosition, current.EndPosition),
                        rule))
                {
                    return false;
                }
            }

            return true;
        }

        private static float Cross(Vector2 left, Vector2 right)
        {
            return left.x * right.y - left.y * right.x;
        }

        private static bool SpacingIsValid(float spacing, MultiTouchGestureRule rule)
        {
            return spacing >= rule.MinimumFingerSpacingReferencePixels &&
                   spacing <= rule.MaximumFingerSpacingReferencePixels;
        }

        private sealed class SampleStartComparer : IComparer<MultiTouchGestureSample>
        {
            public static readonly SampleStartComparer Instance = new SampleStartComparer();

            public int Compare(MultiTouchGestureSample left, MultiTouchGestureSample right)
            {
                int horizontal = left.StartPosition.x.CompareTo(right.StartPosition.x);
                return horizontal != 0 ? horizontal : left.PointerId.CompareTo(right.PointerId);
            }
        }
    }
}

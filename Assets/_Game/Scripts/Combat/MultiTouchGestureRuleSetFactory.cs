using System;
using System.Collections.Generic;
using OneStrokeDemon.Config;
using OneStrokeDemon.Input;

namespace OneStrokeDemon.Combat
{
    /// <summary>把权威多指配置映射为Input程序集可消费的不可变纯规则。</summary>
    public static class MultiTouchGestureRuleSetFactory
    {
        /// <summary>读取全部配置行并保留权威表顺序；识别器自身会按精确手指数匹配。</summary>
        public static IReadOnlyList<MultiTouchGestureRule> FromConfig(IConfigProvider config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            IReadOnlyList<MultiTouchGestureConfig> rows = config.GetMultiTouchGestures();
            if (rows == null || rows.Count == 0)
            {
                throw new ArgumentException("MultiTouchGestures must not be empty.", nameof(config));
            }

            var rules = new MultiTouchGestureRule[rows.Count];
            for (int index = 0; index < rows.Count; index++)
            {
                MultiTouchGestureConfig row = rows[index] ?? throw new ArgumentException(
                    $"MultiTouchGestures row at index {index} is null.",
                    nameof(config));
                rules[index] = new MultiTouchGestureRule(
                    row.GestureId,
                    checked((int)row.FingerCount),
                    ParseDirection(row),
                    row.JoinWindowSec,
                    row.ReleaseSkewSec,
                    row.MinTravelRefPx,
                    row.MaxOffAxisDriftRefPx,
                    row.DirectionToleranceDeg,
                    row.MinFingerSpacingRefPx,
                    row.MaxFingerSpacingRefPx);
            }

            return Array.AsReadOnly(rules);
        }

        private static MultiTouchGestureDirection ParseDirection(MultiTouchGestureConfig row)
        {
            switch (row.Direction)
            {
                case "Down":
                    return MultiTouchGestureDirection.Down;
                case "Up":
                    return MultiTouchGestureDirection.Up;
                case "PinchIn":
                    return MultiTouchGestureDirection.PinchIn;
                default:
                    throw new ArgumentException(
                        $"Multi-touch gesture '{row.GestureId}' has unsupported direction '{row.Direction}'.");
            }
        }
    }
}

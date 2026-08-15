using System;
using System.Collections.Generic;
using OneStrokeDemon.Config;
using OneStrokeDemon.Input;
using UnityEngine;

namespace OneStrokeDemon.Fields
{
    /// <summary>把受管配置中的场域行转换为运行时不可变定义。</summary>
    public static class PersistentFieldDefinitionFactory
    {
        public static IReadOnlyList<PersistentFieldDefinition> FromConfig(IConfigProvider config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            IReadOnlyList<PersistentFieldConfig> rows = config.GetPersistentFields();
            if (rows == null || rows.Count == 0)
            {
                throw new ArgumentException("PersistentFields must not be empty.", nameof(config));
            }

            var definitions = new PersistentFieldDefinition[rows.Count];
            for (int index = 0; index < rows.Count; index++)
            {
                PersistentFieldConfig row = rows[index] ?? throw new ArgumentException(
                    $"PersistentFields row at index {index} is null.",
                    nameof(config));
                definitions[index] = new PersistentFieldDefinition(
                    row.FieldId,
                    ParseGestureType(row),
                    row.DurationSec,
                    checked((int)row.PoolPrewarm),
                    ParseReplacementPolicy(row),
                    CreateSquareWall(row),
                    CreateCircleDamage(row));
            }

            return Array.AsReadOnly(definitions);
        }

        private static GestureType ParseGestureType(PersistentFieldConfig row)
        {
            switch (row.GestureType)
            {
                case "Square":
                    return GestureType.Square;
                case "Circle":
                    return GestureType.Circle;
                default:
                    throw new ArgumentException(
                        $"Persistent field '{row.FieldId}' has unsupported gestureType '{row.GestureType}'.");
            }
        }

        private static PersistentFieldReplacementPolicy ParseReplacementPolicy(PersistentFieldConfig row)
        {
            if (string.Equals(row.ReplacementPolicy, "ReplaceSameType", StringComparison.Ordinal))
            {
                return PersistentFieldReplacementPolicy.ReplaceSameType;
            }

            throw new ArgumentException(
                $"Persistent field '{row.FieldId}' has unsupported replacementPolicy '{row.ReplacementPolicy}'.");
        }

        private static SquareWallDefinition CreateSquareWall(PersistentFieldConfig row)
        {
            if (!string.Equals(row.GestureType, "Square", StringComparison.Ordinal))
            {
                return default;
            }

            return new SquareWallDefinition(
                row.MaxDurability,
                row.BoundaryThicknessRefPx,
                ParseColor(row, nameof(row.EdgeColorHex), row.EdgeColorHex),
                ParseColor(row, nameof(row.FillColorHex), row.FillColorHex),
                ParseColor(row, nameof(row.HitColorHex), row.HitColorHex),
                row.HitFlashSec);
        }

        private static CircleDamageDefinition CreateCircleDamage(PersistentFieldConfig row)
        {
            if (!string.Equals(row.GestureType, "Circle", StringComparison.Ordinal))
            {
                return default;
            }

            return new CircleDamageDefinition(
                row.TickDamage,
                row.TickIntervalSec,
                row.CircleLineWidthRefPx,
                ParseColor(row, nameof(row.CircleEdgeColorHex), row.CircleEdgeColorHex),
                ParseColor(row, nameof(row.CircleFillColorHex), row.CircleFillColorHex),
                ParseColor(row, nameof(row.CirclePulseColorHex), row.CirclePulseColorHex),
                row.CirclePulseSec);
        }

        private static Color32 ParseColor(PersistentFieldConfig row, string fieldName, string value)
        {
            if (!ColorUtility.TryParseHtmlString(value, out Color color))
            {
                throw new ArgumentException(
                    $"Persistent field '{row.FieldId}' has invalid {fieldName} '{value}'.");
            }

            return color;
        }
    }
}

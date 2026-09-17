using System.Globalization;
using System.Text.RegularExpressions;
using OneStrokeDemon.ConfigExporter.Diagnostics;
using OneStrokeDemon.ConfigExporter.Model;

namespace OneStrokeDemon.ConfigExporter.Validation;

internal static partial class SemanticValidator
{
    public static void Validate(ConfigValidationContext context)
    {
        ValidateContentVersion(context);
        ValidateFeedbackColors(context);
        ValidateStrokeTrailColors(context);
        ValidateStrokeChargeVfxAssets(context);
        ValidateMultiTouchGestures(context);
        ValidatePersistentFields(context);
        ValidateFieldActivationEffects(context);
        ValidateEnemyBehaviors(context);
        ValidateEnemyBodyBounds(context);
        ValidateEncounterRoutes(context);
        ValidateGlobalTypedUnion(context);
        ValidateBladeTrail(context);
        ValidateInkTrail(context);
        ValidateOrderedPairs(context);
        ValidateGroupOrders(context);
        ValidateLevelStarThresholds(context);
        ValidateRewardConditions(context);
        ValidateLevelWaveSpawnGraph(context);
        ValidateBossPhases(context);
        ValidateEndlessConfiguration(context);
    }

    // 主体矩形必须位于精灵首帧矩形内；各字段单独合法并不代表组合后没有越界。
    private static void ValidateEnemyBodyBounds(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("Enemies");
        foreach (var row in table.Rows)
        {
            decimal x = ConfigValues.Number(row, "bodyCenterXNorm"), y = ConfigValues.Number(row, "bodyCenterYNorm");
            decimal width = ConfigValues.Number(row, "bodyWidthNorm"), height = ConfigValues.Number(row, "bodyHeightNorm");
            if (x - width / 2m < 0m || x + width / 2m > 1m)
                throw Failure("CFG009", "Enemy body horizontal bounds must fit inside the reference sprite.", table, row, "bodyCenterXNorm");
            if (y - height / 2m < 0m || y + height / 2m > 1m)
                throw Failure("CFG009", "Enemy body vertical bounds must fit inside the reference sprite.", table, row, "bodyCenterYNorm");
        }
    }

    // 路线必须完整入场并容纳主体/缓弧；参数由权威表提供，不允许在生产世界补隐形兜底值。
    private static void ValidateEncounterRoutes(ConfigValidationContext context)
    {
        var global = context.Document.GetRequiredTable("Global");
        decimal Read(string key)
        {
            var row = global.Rows.FirstOrDefault(x => ConfigValues.String(x, "key") == key);
            if (row is null || ConfigValues.String(row, "valueType") != "float")
                throw new ConfigExportException("CFG009", $"Missing float route setting '{key}'.", "Global", 5, "key");
            return ConfigValues.Number(row, "floatValue");
        }
        decimal padding = Read("endless_entry_padding_ref_px"), margin = Read("endless_body_margin_ref_px");
        decimal bottom = Read("endless_combat_bottom_normalized"), top = Read("endless_combat_top_normalized");
        if (bottom < 0 || top > 1 || bottom >= top || padding <= margin || margin <= 0 ||
            Read("endless_charge_cue_length_ref_px") <= 0 || Read("endless_charge_cue_width_ref_px") <= 0)
            throw new ConfigExportException("CFG009", "Invalid route area, padding or cue size.", "Global", 5, "floatValue");
        var color = global.Rows.FirstOrDefault(x => ConfigValues.String(x, "key") == "endless_charge_cue_color");
        if (color is null || ConfigValues.String(color, "valueType") != "string" ||
            !System.Text.RegularExpressions.Regex.IsMatch(ConfigValues.String(color, "stringValue"), "^#[0-9a-fA-F]{8}$"))
            throw new ConfigExportException("CFG009", "Route cue requires RGBA hex color.", "Global", 5, "stringValue");
        decimal height = ReadGlobalNumber(global, "reference_height");
        var table = context.Document.GetRequiredTable("EncounterTemplates");
        var slots = context.Document.GetRequiredTable("EncounterSlots");
        foreach (var template in table.Rows)
        {
            decimal formation = ConfigValues.Number(template, "formationSec");
            if ((top - bottom) * height <= 2 * (margin + Math.Abs(ConfigValues.Number(template, "arcHeightRefPx"))))
                throw Failure("CFG009", "Route arc and body margin exceed combat height.", table, template, "arcHeightRefPx");
            foreach (var slot in slots.Rows.Where(x => ConfigValues.String(x, "templateId") == ConfigValues.String(template, "templateId")))
            {
                decimal lastDelay = ConfigValues.Number(slot, "delaySec") + (ConfigValues.Integer(slot, "count") - 1) * ConfigValues.Number(slot, "intervalSec");
                if (lastDelay + (padding + margin) / ConfigValues.Number(template, "routeSpeedRefPxSec") >= formation)
                    throw Failure("CFG009", "Formation must outlast delayed visible entry.", table, template, "formationSec");
            }
        }
    }

    // 墨段寿命/节拍和几何容量在配置导出时阻断非法输入，不能让长划把手机缓冲撑爆。
    private static void ValidateInkTrail(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("Global");
        decimal Read(string key, string type)
        {
            var row = table.Rows.FirstOrDefault(value => ConfigValues.String(value, "key") == key);
            if (row is null) throw new ConfigExportException("CFG009", $"Missing ink setting '{key}'.", "Global", 5, "key");
            string field = type == "float" ? "floatValue" : "intValue";
            if (ConfigValues.String(row, "valueType") != type || ConfigValues.Number(row, field) <= 0)
                throw Failure("CFG009", $"Ink setting '{key}' must be a positive {type}.", table, row, field);
            return ConfigValues.Number(row, field);
        }
        decimal life = Read("ink_lifetime_sec", "float"), interval = Read("ink_tick_interval_sec", "float");
        decimal capacity = Read("ink_max_segments", "int"), stacks = Read("ink_max_stacks", "int");
        Read("ink_tick_damage", "int");
        if (life <= interval || capacity < 4 || capacity > 512 || stacks > 4)
            throw new ConfigExportException("CFG009", "Ink requires life > interval, capacity 4..512 and stacks 1..4.", "Global", 5, "key");
    }

    // 刀光三个Global参数属于本次明确合同，必须在导出期而不是手机运行时拒绝错误类型和范围。
    private static void ValidateBladeTrail(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("Global");
        foreach (string key in new[] { "blade_trail_lifetime_sec", "blade_trail_tail_length_ref_px", "blade_trail_tip_width_ratio" })
        {
            var row = table.Rows.FirstOrDefault(value => ConfigValues.String(value, "key") == key);
            if (row is null)
                throw new ConfigExportException("CFG009", $"Required blade trail setting '{key}' is missing.", "Global", 5, "key");
            if (ConfigValues.String(row, "valueType") != "float" || ConfigValues.Number(row, "floatValue") <= 0m ||
                (key == "blade_trail_tip_width_ratio" && ConfigValues.Number(row, "floatValue") > 1m))
                throw Failure("CFG009", $"Blade trail setting '{key}' must be a positive float; tip ratio cannot exceed 1.", table, row, "floatValue");
        }
    }

    // 首版只允许三种明确签名；识别阈值和技能绑定必须全部来自表内，旧闭合形状不能继续暗中触发技能。
    private static void ValidateMultiTouchGestures(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("MultiTouchGestures");
        var skills = context.Document.GetRequiredTable("Skills").Rows.ToDictionary(
            row => ConfigValues.String(row, "skillId"),
            StringComparer.Ordinal);
        var expectedMappings = new Dictionary<string, (string GestureId, string SkillId)>(StringComparer.Ordinal)
        {
            ["2:Down"] = ("gesture_two_down_defense", "skill_square_wall"),
            ["2:PinchIn"] = ("gesture_two_pinch_in_slow", "skill_triangle_slow"),
            ["2:Up"] = ("gesture_two_up_damage", "skill_circle_field"),
        };
        var signatures = new HashSet<string>(StringComparer.Ordinal);
        var skillIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in table.Rows)
        {
            long fingerCount = ConfigValues.Integer(row, "fingerCount");
            string direction = ConfigValues.String(row, "direction");
            string signature = $"{fingerCount}:{direction}";
            if (!signatures.Add(signature))
            {
                throw Failure(
                    "CFG009",
                    $"Multi-touch signature '{signature}' must be unique.",
                    table,
                    row,
                    "direction");
            }

            decimal minimumSpacing = ConfigValues.Number(row, "minFingerSpacingRefPx");
            decimal maximumSpacing = ConfigValues.Number(row, "maxFingerSpacingRefPx");
            if (maximumSpacing <= minimumSpacing)
            {
                throw Failure(
                    "CFG009",
                    "Multi-touch maximum finger spacing must be greater than its minimum spacing.",
                    table,
                    row,
                    "maxFingerSpacingRefPx");
            }

            string skillId = ConfigValues.String(row, "skillId");
            if (!skillIds.Add(skillId) || !skills.TryGetValue(skillId, out ConfigRow? skill) ||
                !string.Equals(ConfigValues.String(skill, "triggerType"), "Gesture", StringComparison.Ordinal) ||
                ConfigValues.Integer(skill, "energyCost") != 0L ||
                ConfigValues.Number(skill, "cooldownSec") <= 0m)
            {
                throw Failure(
                    "CFG009",
                    "Each multi-touch gesture must reference a different zero-energy Gesture skill with a positive cooldown.",
                    table,
                    row,
                    "skillId");
            }

            string gestureId = ConfigValues.String(row, "gestureId");
            if (!expectedMappings.TryGetValue(signature, out var expectedMapping) ||
                !string.Equals(gestureId, expectedMapping.GestureId, StringComparison.Ordinal) ||
                !string.Equals(skillId, expectedMapping.SkillId, StringComparison.Ordinal))
            {
                throw Failure(
                    "CFG009",
                    $"Multi-touch signature '{signature}' must use its frozen gesture and skill mapping.",
                    table,
                    row,
                    "skillId");
            }
        }

        var expected = new HashSet<string>(expectedMappings.Keys, StringComparer.Ordinal);
        if (!signatures.SetEquals(expected))
        {
            throw new ConfigExportException(
                "CFG009",
                "MultiTouchGestures must define exactly 2:Down, 2:PinchIn and 2:Up in the first version.",
                "MultiTouchGestures");
        }

        var strokeRules = context.Document.GetRequiredTable("StrokeRules");
        foreach (var row in strokeRules.Rows)
        {
            string gestureType = ConfigValues.String(row, "gestureType");
            if ((gestureType == "Triangle" || gestureType == "Square" || gestureType == "Circle") &&
                ConfigValues.String(row, "onMatchSkillId").Length != 0)
            {
                throw Failure(
                    "CFG009",
                    "Triangle, Square and Circle stroke rules are legacy geometry only and cannot trigger production skills.",
                    strokeRules,
                    row,
                    "onMatchSkillId");
            }
        }
    }

    // 特殊行为按类型消费互斥字段组，避免普通敌人意外继承危险数值或危险目标带入接触伤害、得分。
    private static void ValidateEnemyBehaviors(ConfigValidationContext context)
    {
        var behaviors = context.Document.GetRequiredTable("EnemyBehaviors");
        var behaviorRows = behaviors.Rows.ToDictionary(
            row => ConfigValues.String(row, "behaviorId"),
            StringComparer.Ordinal);
        var referencedTypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in behaviors.Rows)
        {
            string type = ConfigValues.String(row, "behaviorType");
            decimal visible = ConfigValues.Number(row, "visibleSec");
            decimal warning = ConfigValues.Number(row, "warningSec");
            decimal hidden = ConfigValues.Number(row, "hiddenSec");
            decimal revealDistance = ConfigValues.Number(row, "revealDistanceRefPx");
            decimal revealStun = ConfigValues.Number(row, "revealStunSec");
            decimal lifetime = ConfigValues.Number(row, "lifetimeSec");
            long backlashDamage = ConfigValues.Integer(row, "backlashDamage");
            decimal visibleAlpha = ConfigValues.Number(row, "visibleAlpha");
            decimal warningAlpha = ConfigValues.Number(row, "warningMinAlpha");
            decimal hiddenAlpha = ConfigValues.Number(row, "hiddenAlpha");
            decimal indicatorRadius = ConfigValues.Number(row, "indicatorRadiusRefPx");
            decimal indicatorLineWidth = ConfigValues.Number(row, "indicatorLineWidthRefPx");
            string indicatorColor = ConfigValues.String(row, "indicatorColorHex");
            decimal indicatorPulse = ConfigValues.Number(row, "indicatorPulseSec");
            if (visibleAlpha is < 0m or > 1m ||
                warningAlpha is < 0m or > 1m ||
                hiddenAlpha is < 0m or > 1m)
            {
                throw Failure(
                    "CFG009",
                    "Enemy behavior alpha values must remain inside [0,1].",
                    behaviors,
                    row,
                    "visibleAlpha");
            }

            switch (type)
            {
                case "None":
                    if (visible != 0m || warning != 0m || hidden != 0m || revealDistance != 0m ||
                        revealStun != 0m || lifetime != 0m || backlashDamage != 0L ||
                        visibleAlpha != 1m || warningAlpha != 1m || hiddenAlpha != 1m ||
                        indicatorRadius != 0m || indicatorLineWidth != 0m ||
                        !string.Equals(indicatorColor, "#00000000", StringComparison.OrdinalIgnoreCase) ||
                        indicatorPulse != 0m)
                    {
                        throw Failure(
                            "CFG009",
                            "None enemy behavior must leave all cycle, hazard and indicator parameters disabled.",
                            behaviors,
                            row,
                            "behaviorType");
                    }
                    break;
                case "StealthGhost":
                    if (visible <= 0m || warning <= 0m || hidden <= 0m ||
                        revealDistance <= 0m || revealStun <= 0m ||
                        lifetime != 0m || backlashDamage != 0L ||
                        visibleAlpha <= 0m || warningAlpha <= 0m || hiddenAlpha <= 0m ||
                        indicatorRadius <= 0m || indicatorLineWidth <= 0m || indicatorPulse <= 0m ||
                        !ColorHexRegex().IsMatch(indicatorColor))
                    {
                        throw Failure(
                            "CFG009",
                            "StealthGhost requires positive visibility cycle, reveal, non-zero hint alpha and indicator values, with hazard values disabled.",
                            behaviors,
                            row,
                            "behaviorType");
                    }
                    break;
                case "BombHazard":
                    if (visible != 0m || warning != 0m || hidden != 0m ||
                        revealDistance != 0m || revealStun != 0m ||
                        lifetime <= 0m || backlashDamage <= 0L ||
                        visibleAlpha != 1m || warningAlpha != 1m || hiddenAlpha != 1m ||
                        indicatorRadius <= 0m || indicatorLineWidth <= 0m || indicatorPulse <= 0m ||
                        !ColorHexRegex().IsMatch(indicatorColor))
                    {
                        throw Failure(
                            "CFG009",
                            "BombHazard requires positive lifetime, backlash and indicator values, with stealth values disabled.",
                            behaviors,
                            row,
                            "behaviorType");
                    }
                    break;
                default:
                    throw Failure(
                        "CFG009",
                        $"Unsupported enemy behavior type '{type}'.",
                        behaviors,
                        row,
                        "behaviorType");
            }
        }

        var enemies = context.Document.GetRequiredTable("Enemies");
        var attacksBySet = context.Document.GetRequiredTable("EnemyAttacks").Rows
            .GroupBy(row => ConfigValues.String(row, "attackSetId"), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);
        foreach (var enemy in enemies.Rows)
        {
            string behaviorId = ConfigValues.String(enemy, "behaviorId");
            if (!behaviorRows.TryGetValue(behaviorId, out ConfigRow? behavior))
            {
                continue;
            }

            string type = ConfigValues.String(behavior, "behaviorType");
            referencedTypes.Add(type);
            if (type == "BombHazard" &&
                (ConfigValues.Integer(enemy, "contactDamage") != 0L ||
                 ConfigValues.Integer(enemy, "scoreValue") != 0L ||
                 ConfigValues.Integer(enemy, "moveSpeedRefPxSec") != 0L ||
                 string.Equals(ConfigValues.String(enemy, "tier"), "Boss", StringComparison.Ordinal)))
            {
                throw Failure(
                    "CFG009",
                    "BombHazard enemies must be non-Boss, stationary, contact-safe and reward-free.",
                    enemies,
                    enemy,
                    "behaviorId");
            }

            if (type == "BombHazard")
            {
                string attackSetId = ConfigValues.String(enemy, "attackSetId");
                if (!attacksBySet.TryGetValue(attackSetId, out ConfigRow[]? attackRows) ||
                    attackRows.Any(attack =>
                        !string.Equals(
                            ConfigValues.String(attack, "triggerType"),
                            "Support",
                            StringComparison.Ordinal) ||
                        ConfigValues.Integer(attack, "damage") != 0L ||
                        ConfigValues.String(attack, "projectileId").Length != 0))
                {
                    throw Failure(
                        "CFG009",
                        "BombHazard attack sets must remain harmless Support actions without damage or projectiles.",
                        enemies,
                        enemy,
                        "attackSetId");
                }
            }
        }

        if (!referencedTypes.Contains("None") ||
            !referencedTypes.Contains("StealthGhost") ||
            !referencedTypes.Contains("BombHazard"))
        {
            throw new ConfigExportException(
                "CFG009",
                "Enemies must reference at least one None, StealthGhost and BombHazard behavior profile.",
                "Enemies");
        }
    }

    // 持续场域只允许方形和圆形；两类场域必须只携带各自会被运行时消费的参数。
    private static void ValidatePersistentFields(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("PersistentFields");
        var configuredTypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in table.Rows)
        {
            string gestureType = ConfigValues.String(row, "gestureType");
            if (gestureType != "Square" && gestureType != "Circle")
            {
                throw Failure(
                    "CFG009",
                    $"Persistent field gestureType '{gestureType}' is not supported; expected Square or Circle.",
                    table,
                    row,
                    "gestureType");
            }

            if (!configuredTypes.Add(gestureType))
            {
                throw Failure(
                    "CFG009",
                    $"Persistent field gestureType '{gestureType}' must be unique.",
                    table,
                    row,
                    "gestureType");
            }

            long maximumDurability = ConfigValues.Integer(row, "maxDurability");
            decimal boundaryThickness = ConfigValues.Number(row, "boundaryThicknessRefPx");
            decimal hitFlashSeconds = ConfigValues.Number(row, "hitFlashSec");
            string edgeColor = ConfigValues.String(row, "edgeColorHex");
            string fillColor = ConfigValues.String(row, "fillColorHex");
            string hitColor = ConfigValues.String(row, "hitColorHex");
            long tickDamage = ConfigValues.Integer(row, "tickDamage");
            decimal tickInterval = ConfigValues.Number(row, "tickIntervalSec");
            decimal circleLineWidth = ConfigValues.Number(row, "circleLineWidthRefPx");
            decimal circlePulseSeconds = ConfigValues.Number(row, "circlePulseSec");
            string circleEdgeColor = ConfigValues.String(row, "circleEdgeColorHex");
            string circleFillColor = ConfigValues.String(row, "circleFillColorHex");
            string circlePulseColor = ConfigValues.String(row, "circlePulseColorHex");
            if (gestureType == "Square")
            {
                if (maximumDurability <= 0L || boundaryThickness <= 0m || hitFlashSeconds <= 0m)
                {
                    throw Failure(
                        "CFG009",
                        "Square persistent fields require positive durability, boundary thickness and hit flash time.",
                        table,
                        row,
                        "maxDurability");
                }

                foreach (var (fieldName, color) in new[]
                         {
                             ("edgeColorHex", edgeColor),
                             ("fillColorHex", fillColor),
                             ("hitColorHex", hitColor),
                         })
                {
                    if (!ColorHexRegex().IsMatch(color))
                    {
                        throw Failure(
                            "CFG009",
                            $"Square persistent field color '{color}' must use #RRGGBBAA.",
                            table,
                            row,
                            fieldName);
                    }
                }

                if (tickDamage != 0L || tickInterval != 0m || circleLineWidth != 0m ||
                    circlePulseSeconds != 0m || circleEdgeColor.Length != 0 ||
                    circleFillColor.Length != 0 || circlePulseColor.Length != 0)
                {
                    throw Failure(
                        "CFG009",
                        "Square persistent fields must leave circle damage and visual parameters disabled.",
                        table,
                        row,
                        "tickDamage");
                }
            }
            else
            {
                if (maximumDurability != 0L || boundaryThickness != 0m ||
                    hitFlashSeconds != 0m || edgeColor.Length != 0 ||
                    fillColor.Length != 0 || hitColor.Length != 0)
                {
                    throw Failure(
                        "CFG009",
                        "Circle persistent fields must leave square-wall durability and visual parameters disabled.",
                        table,
                        row,
                        "maxDurability");
                }

                if (tickDamage <= 0L || tickInterval <= 0m || circleLineWidth <= 0m ||
                    circlePulseSeconds <= 0m)
                {
                    throw Failure(
                        "CFG009",
                        "Circle persistent fields require positive damage, tick interval, line width and pulse time.",
                        table,
                        row,
                        "tickDamage");
                }

                foreach (var (fieldName, color) in new[]
                         {
                             ("circleEdgeColorHex", circleEdgeColor),
                             ("circleFillColorHex", circleFillColor),
                             ("circlePulseColorHex", circlePulseColor),
                         })
                {
                    if (!ColorHexRegex().IsMatch(color))
                    {
                        throw Failure(
                            "CFG009",
                            $"Circle persistent field color '{color}' must use #RRGGBBAA.",
                            table,
                            row,
                            fieldName);
                    }
                }
            }
        }

        if (!configuredTypes.SetEquals(new[] { "Square", "Circle" }))
        {
            throw new ConfigExportException(
                "CFG009",
                "PersistentFields must define exactly one Square and one Circle entry.",
                "PersistentFields");
        }
    }

    // 场域效果通过稳定fieldId绑定空间场域；其他效果必须留空，避免未消费配置误导策划。
    private static void ValidateFieldActivationEffects(ConfigValidationContext context)
    {
        var fieldIds = context.Document.GetRequiredTable("PersistentFields").Rows
            .Select(row => ConfigValues.String(row, "fieldId"))
            .ToHashSet(StringComparer.Ordinal);
        var table = context.Document.GetRequiredTable("SkillEffects");
        foreach (var row in table.Rows)
        {
            string effectType = ConfigValues.String(row, "effectType");
            string targetType = ConfigValues.String(row, "targetType");
            string fieldId = ConfigValues.String(row, "fieldId");
            if (effectType == "ActivateField")
            {
                if (targetType != "Battle" || !fieldIds.Contains(fieldId))
                {
                    throw Failure(
                        "CFG009",
                        "ActivateField requires targetType Battle and an existing PersistentFields.fieldId.",
                        table,
                        row,
                        "fieldId");
                }
            }
            else if (fieldId.Length != 0)
            {
                throw Failure(
                    "CFG009",
                    "Only ActivateField may populate fieldId.",
                    table,
                    row,
                    "fieldId");
            }
        }
    }

    // 蓄力效果键不仅要存在，还必须指向Prefab，避免运行时拿到Sprite或音频后才失败。
    private static void ValidateStrokeChargeVfxAssets(ConfigValidationContext context)
    {
        var assets = context.Document.GetRequiredTable("AssetManifest").Rows
            .ToDictionary(
                row => ConfigValues.String(row, "assetKey"),
                row => ConfigValues.String(row, "assetType"),
                StringComparer.Ordinal);
        var styles = context.Document.GetRequiredTable("StrokeTrailStyles");
        foreach (var row in styles.Rows)
        {
            var assetKey = ConfigValues.String(row, "chargeVfxAssetKey");
            if (assets.TryGetValue(assetKey, out var assetType) &&
                string.Equals(assetType, "Prefab", StringComparison.Ordinal))
            {
                continue;
            }

            throw Failure(
                "CFG009",
                $"Charge VFX asset '{assetKey}' must reference an AssetManifest Prefab.",
                styles,
                row,
                "chargeVfxAssetKey");
        }
    }

    private static void ValidateFeedbackColors(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("FeedbackCues");
        foreach (var row in table.Rows)
        {
            foreach (var fieldName in new[] { "damageNumberColorHex", "vfxTintColorHex" })
            {
                var value = ConfigValues.String(row, fieldName);
                if (ColorHexRegex().IsMatch(value))
                {
                    continue;
                }

                throw Failure(
                    "CFG009",
                    $"Color '{value}' must use #RRGGBBAA hexadecimal format.",
                    table,
                    row,
                    fieldName);
            }
        }
    }

    // 画笔颜色与其他表现色共用#RRGGBBAA合同，避免运行时静默回退到错误颜色。
    private static void ValidateStrokeTrailColors(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("StrokeTrailStyles");
        foreach (var row in table.Rows)
        {
            foreach (var fieldName in new[]
                     {
                         "outerColorHex",
                         "bodyColorHex",
                         "coreColorHex",
                         "branchColorHex",
                     })
            {
                var value = ConfigValues.String(row, fieldName);
                if (ColorHexRegex().IsMatch(value))
                {
                    continue;
                }

                throw Failure(
                    "CFG009",
                    $"Color '{value}' must use #RRGGBBAA hexadecimal format.",
                    table,
                    row,
                    fieldName);
            }
        }
    }

    private static void ValidateContentVersion(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("Global");
        var row = table.Rows.Single(candidate => string.Equals(
            ConfigValues.String(candidate, "key"),
            "content_version",
            StringComparison.Ordinal));
        if (!ContentVersionRegex().IsMatch(context.Document.ContentVersion))
        {
            throw Failure(
                "CFG009",
                $"Content version '{context.Document.ContentVersion}' must be semantic version text.",
                table,
                row,
                "stringValue");
        }
    }

    private static void ValidateGlobalTypedUnion(ConfigValidationContext context)
    {
        var valueFields = new[] { "intValue", "floatValue", "stringValue", "boolValue" };
        foreach (var row in context.Document.GetRequiredTable("Global").Rows)
        {
            var valueType = ConfigValues.String(row, "valueType");
            var expectedField = valueType switch
            {
                "int" => "intValue",
                "float" => "floatValue",
                "string" => "stringValue",
                "bool" => "boolValue",
                _ => throw new ConfigExportException(
                    "CFG009",
                    $"Global valueType '{valueType}' has no matching value field.",
                    "Global",
                    row.ExcelRowNumber,
                    "valueType"),
            };
            var populatedFields = valueFields
                .Where(field => !ConfigValues.IsEmpty(row.GetValue(field)))
                .ToArray();
            if (populatedFields.Length != 1 || !string.Equals(
                    populatedFields[0],
                    expectedField,
                    StringComparison.Ordinal))
            {
                throw new ConfigExportException(
                    "CFG009",
                    $"Global valueType '{valueType}' requires only '{expectedField}' to be populated; " +
                    $"actual [{string.Join(", ", populatedFields)}].",
                    "Global",
                    row.ExcelRowNumber,
                    expectedField);
            }
        }
    }

    private static void ValidateOrderedPairs(ConfigValidationContext context)
    {
        var contracts = new[]
        {
            new OrderedPair("WeakpointRules", "windowStartSec", "windowEndSec"),
            new OrderedPair("EnemyAttacks", "interruptStartSec", "interruptEndSec"),
            new OrderedPair("AudioCues", "pitchMin", "pitchMax"),
        };
        foreach (var contract in contracts)
        {
            var table = context.Document.GetRequiredTable(contract.SheetName);
            foreach (var row in table.Rows)
            {
                var minimum = ConfigValues.Number(row, contract.MinimumField);
                var maximum = ConfigValues.Number(row, contract.MaximumField);
                if (minimum > maximum)
                {
                    throw Failure(
                        "CFG009",
                        $"{contract.MinimumField} ({minimum}) must not exceed " +
                        $"{contract.MaximumField} ({maximum}).",
                        table,
                        row,
                        contract.MaximumField);
                }
            }
        }
    }

    private static void ValidateGroupOrders(ConfigValidationContext context)
    {
        foreach (var contract in ConfigContract.GroupOrders)
        {
            var table = context.Document.GetRequiredTable(contract.SheetName);
            foreach (var group in table.Rows.GroupBy(
                         row => ConfigValues.String(row, contract.GroupField),
                         StringComparer.Ordinal))
            {
                var orderedRows = group
                    .OrderBy(row => ConfigValues.Integer(row, contract.OrderField))
                    .ThenBy(row => row.ExcelRowNumber)
                    .ToArray();
                for (var index = 0; index < orderedRows.Length; index += 1)
                {
                    var expectedOrder = index + 1L;
                    var actualOrder = ConfigValues.Integer(orderedRows[index], contract.OrderField);
                    if (actualOrder != expectedOrder)
                    {
                        throw Failure(
                            "CFG009",
                            $"Group '{group.Key}' order must be continuous from 1; " +
                            $"expected {expectedOrder}, actual {actualOrder}.",
                            table,
                            orderedRows[index],
                            contract.OrderField);
                    }
                }
            }
        }
    }

    private static void ValidateLevelStarThresholds(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("Levels");
        foreach (var row in table.Rows)
        {
            var first = ConfigValues.Integer(row, "starScore1");
            var second = ConfigValues.Integer(row, "starScore2");
            var third = ConfigValues.Integer(row, "starScore3");
            if (first < second && second < third)
            {
                continue;
            }

            throw Failure(
                "CFG009",
                $"Star score thresholds must be strictly increasing, actual {first}, {second}, {third}.",
                table,
                row,
                first >= second ? "starScore2" : "starScore3");
        }
    }

    private static void ValidateRewardConditions(ConfigValidationContext context)
    {
        var table = context.Document.GetRequiredTable("Rewards");
        foreach (var row in table.Rows)
        {
            var conditionType = ConfigValues.String(row, "conditionType");
            var rawValue = ConfigValues.String(row, "conditionValue");
            var parsed = long.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value);
            var valid = conditionType switch
            {
                "Clear" => parsed && value == 1,
                "StarAtLeast" => parsed && value is >= 1 and <= 3,
                "ScoreAtLeast" => parsed && value >= 0,
                _ => false,
            };
            if (!valid)
            {
                throw Failure(
                    "CFG009",
                    $"Reward conditionValue '{rawValue}' is invalid for conditionType '{conditionType}'.",
                    table,
                    row,
                    "conditionValue");
            }
        }
    }

    private static void ValidateLevelWaveSpawnGraph(ConfigValidationContext context)
    {
        var levels = context.Document.GetRequiredTable("Levels");
        var waves = context.Document.GetRequiredTable("Waves");
        var spawns = context.Document.GetRequiredTable("Spawns");
        var spawnPoints = context.Document.GetRequiredTable("SpawnPoints");
        var wavesByLevel = waves.Rows.ToLookup(
            row => ConfigValues.String(row, "levelId"),
            StringComparer.Ordinal);
        var spawnsByWave = spawns.Rows.ToLookup(
            row => ConfigValues.String(row, "waveId"),
            StringComparer.Ordinal);

        foreach (var level in levels.Rows)
        {
            var levelId = ConfigValues.String(level, "levelId");
            var mode = ConfigValues.String(level, "mode");
            if (string.Equals(mode, "Timeline", StringComparison.Ordinal) && !wavesByLevel.Contains(levelId))
            {
                throw Failure(
                    "CFG010",
                    $"Level '{levelId}' has no Waves rows.",
                    levels,
                    level,
                    "levelId");
            }

            if (string.Equals(mode, "Endless", StringComparison.Ordinal) && wavesByLevel.Contains(levelId))
            {
                throw Failure(
                    "CFG010",
                    $"Endless level '{levelId}' must not contain fixed Waves rows.",
                    levels,
                    level,
                    "mode");
            }
        }

        foreach (var wave in waves.Rows)
        {
            var waveId = ConfigValues.String(wave, "waveId");
            if (!spawnsByWave.Contains(waveId))
            {
                throw Failure(
                    "CFG010",
                    $"Wave '{waveId}' has no Spawns rows.",
                    waves,
                    wave,
                    "waveId");
            }
        }

        var levelByWave = waves.Rows.ToDictionary(
            row => ConfigValues.String(row, "waveId"),
            row => ConfigValues.String(row, "levelId"),
            StringComparer.Ordinal);
        var scopeBySpawnPoint = spawnPoints.Rows.ToDictionary(
            row => ConfigValues.String(row, "spawnPointId"),
            row => ConfigValues.String(row, "levelId"),
            StringComparer.Ordinal);
        foreach (var spawn in spawns.Rows)
        {
            var waveId = ConfigValues.String(spawn, "waveId");
            var spawnPointId = ConfigValues.String(spawn, "spawnPointId");
            var levelId = levelByWave[waveId];
            var scope = scopeBySpawnPoint[spawnPointId];
            if (scope == "*" || string.Equals(scope, levelId, StringComparison.Ordinal))
            {
                continue;
            }

            throw Failure(
                "CFG010",
                $"Spawn point '{spawnPointId}' is scoped to level '{scope}', not wave level '{levelId}'.",
                spawns,
                spawn,
                "spawnPointId");
        }
    }

    // 无尽配置在导出阶段拒绝模式混用、断裂阶段、空模板、角色错配和必然违反预算的内容。
    private static void ValidateEndlessConfiguration(ConfigValidationContext context)
    {
        var levels = context.Document.GetRequiredTable("Levels");
        var stages = context.Document.GetRequiredTable("EndlessStages");
        var pools = context.Document.GetRequiredTable("EnemyPools");
        var templates = context.Document.GetRequiredTable("EncounterTemplates");
        var slots = context.Document.GetRequiredTable("EncounterSlots");
        var enemies = context.Document.GetRequiredTable("Enemies");
        var behaviors = context.Document.GetRequiredTable("EnemyBehaviors");
        var modifiers = context.Document.GetRequiredTable("EnemyModifiers");
        var global = context.Document.GetRequiredTable("Global");

        var stagesByLevel = stages.Rows.ToLookup(row => ConfigValues.String(row, "levelId"), StringComparer.Ordinal);
        var templatesByLevel = templates.Rows.ToLookup(row => ConfigValues.String(row, "levelId"), StringComparer.Ordinal);
        var slotsByTemplate = slots.Rows.ToLookup(row => ConfigValues.String(row, "templateId"), StringComparer.Ordinal);
        var poolsById = pools.Rows.ToLookup(row => ConfigValues.String(row, "poolId"), StringComparer.Ordinal);
        var enemyById = enemies.Rows.ToDictionary(row => ConfigValues.String(row, "enemyId"), StringComparer.Ordinal);
        var behaviorTypeById = behaviors.Rows.ToDictionary(
            row => ConfigValues.String(row, "behaviorId"),
            row => ConfigValues.String(row, "behaviorType"),
            StringComparer.Ordinal);
        var modifierById = modifiers.Rows.ToDictionary(row => ConfigValues.String(row, "modifierId"), StringComparer.Ordinal);

        decimal playerAnchorX = ReadGlobalNumber(global, "player_anchor_x_normalized");
        decimal playerAnchorY = ReadGlobalNumber(global, "player_anchor_y_normalized");
        if (playerAnchorX is < 0m or > 1m || playerAnchorY is < 0m or > 1m)
        {
            throw Failure("CFG009", "Player anchor normalized coordinates must remain inside [0,1].", global,
                global.Rows.First(row => ConfigValues.String(row, "key") == "player_anchor_x_normalized"), "floatValue");
        }

        foreach (var level in levels.Rows)
        {
            string levelId = ConfigValues.String(level, "levelId");
            string mode = ConfigValues.String(level, "mode");
            long seed = ConfigValues.Integer(level, "directorSeed");
            long duration = ConfigValues.Integer(level, "durationLimitSec");
            if (mode == "Timeline")
            {
                if (seed != 0L || duration <= 0L || stagesByLevel.Contains(levelId) || templatesByLevel.Contains(levelId))
                    throw Failure("CFG009", $"Timeline level '{levelId}' requires duration, seed 0, and no endless rows.", levels, level, "mode");
                continue;
            }

            if (mode != "Endless" || seed <= 0L || duration != 0L ||
                !stagesByLevel.Contains(levelId) || !templatesByLevel.Contains(levelId))
                throw Failure("CFG009", $"Endless level '{levelId}' requires seed, duration 0, stages and templates.", levels, level, "mode");

            ConfigRow[] orderedStages = stagesByLevel[levelId].OrderBy(row => ConfigValues.Integer(row, "order")).ToArray();
            decimal previousStart = -1m;
            for (int index = 0; index < orderedStages.Length; index++)
            {
                decimal start = ConfigValues.Number(orderedStages[index], "startSec");
                if (ConfigValues.Integer(orderedStages[index], "order") != index + 1 ||
                    (index == 0 ? start != 0m : start <= previousStart))
                    throw Failure("CFG009", $"Endless stages for '{levelId}' must be contiguous and start at 0 with increasing startSec.", stages, orderedStages[index], "order");
                if (ConfigValues.Integer(orderedStages[index], "maxBombActive") > ConfigValues.Integer(orderedStages[index], "maxDangerousActive") ||
                    ConfigValues.Integer(orderedStages[index], "maxEliteActive") > ConfigValues.Integer(orderedStages[index], "maxDangerousActive"))
                    throw Failure("CFG009", "Bomb/elite caps cannot exceed the dangerous cap.", stages, orderedStages[index], "maxDangerousActive");
                previousStart = start;
            }

            bool hasEnabledCombat = false;
            bool hasEnabledRest = false;
            var openingTimes = new HashSet<decimal>();
            foreach (ConfigRow template in templatesByLevel[levelId])
            {
                string templateId = ConfigValues.String(template, "templateId");
                string type = ConfigValues.String(template, "templateType");
                bool enabled = ConfigValues.Boolean(template, "enabled");
                decimal openingAt = ConfigValues.Number(template, "openingAtSec");
                if (openingAt < 0m && openingAt != -1m)
                    throw Failure("CFG009", "Opening time must be -1 (random only) or nonnegative.", templates, template, "openingAtSec");
                if (openingAt >= 0m && (type != "Combat" || ConfigValues.Integer(template, "weight") != 0))
                    throw Failure("CFG009", "Opening templates must be combat with zero random weight.", templates, template, "openingAtSec");
                if (enabled && openingAt >= 0m && !openingTimes.Add(openingAt))
                    throw Failure("CFG009", "Enabled opening times must be unique within the level.", templates, template, "openingAtSec");
                int slotCount = slotsByTemplate[templateId].Count();
                if (type == "Rest")
                {
                    if (slotCount != 0 || ConfigValues.Boolean(template, "isDangerous") || ConfigValues.Boolean(template, "isHighPressure"))
                        throw Failure("CFG009", $"Rest template '{templateId}' must have no slots or danger flags.", templates, template, "templateType");
                    hasEnabledRest |= enabled && ConfigValues.Integer(template, "weight") > 0;
                }
                else
                {
                    if (slotCount == 0)
                        throw Failure("CFG009", $"Combat template '{templateId}' requires at least one slot.", templates, template, "templateType");
                    hasEnabledCombat |= enabled && type == "Combat" && openingAt < 0m && ConfigValues.Integer(template, "weight") > 0;
                    decimal restAfter = ConfigValues.Number(template, "restAfterSec");
                    if (ConfigValues.Boolean(template, "isHighPressure") && (restAfter < 3m || restAfter > 5m))
                        throw Failure("CFG009", $"High-pressure template '{templateId}' requires 3-5 seconds restAfterSec.", templates, template, "restAfterSec");
                }
            }
            if (!hasEnabledCombat || !hasEnabledRest)
                throw Failure("CFG009", $"Endless level '{levelId}' requires enabled combat and rest templates.", levels, level, "mode");
        }

        foreach (var group in poolsById)
        {
            ConfigRow[] ordered = group.OrderBy(row => ConfigValues.Integer(row, "order")).ToArray();
            for (int index = 0; index < ordered.Length; index++)
            {
                ConfigRow row = ordered[index];
                if (ConfigValues.Integer(row, "order") != index + 1)
                    throw Failure("CFG009", $"Enemy pool '{group.Key}' order must be contiguous from 1.", pools, row, "order");
                string enemyId = ConfigValues.String(row, "enemyId");
                ConfigRow enemy = enemyById[enemyId];
                string role = ConfigValues.String(row, "role");
                string behavior = behaviorTypeById[ConfigValues.String(enemy, "behaviorId")];
                string modifierId = ConfigValues.String(row, "modifierId");
                bool validRole = role switch
                {
                    "Bomb" => behavior == "BombHazard",
                    "Stealth" => behavior == "StealthGhost",
                    "Elite" => modifierId == "modifier_elite",
                    "Boss" => ConfigValues.String(enemy, "tier") == "Boss",
                    _ => behavior == "None" && ConfigValues.String(enemy, "tier") != "Boss",
                };
                if (!validRole || !modifierById.ContainsKey(modifierId))
                    throw Failure("CFG009", $"Enemy pool role '{role}' does not match enemy '{enemyId}' or modifier '{modifierId}'.", pools, row, "role");
            }
        }

        foreach (var template in templates.Rows)
        {
            string templateId = ConfigValues.String(template, "templateId");
            ConfigRow[] ordered = slotsByTemplate[templateId].OrderBy(row => ConfigValues.Integer(row, "order")).ToArray();
            for (int index = 0; index < ordered.Length; index++)
            {
                ConfigRow slot = ordered[index];
                if (ConfigValues.Integer(slot, "order") != index + 1)
                    throw Failure("CFG009", $"Encounter slots for '{templateId}' must be contiguous from 1.", slots, slot, "order");
                if (!poolsById.Contains(ConfigValues.String(slot, "poolId")))
                    throw Failure("CFG010", $"Encounter slot pool does not exist.", slots, slot, "poolId");
            }
        }
    }

    private static decimal ReadGlobalNumber(ConfigTable global, string key)
    {
        ConfigRow row = global.Rows.First(item => ConfigValues.String(item, "key") == key);
        string type = ConfigValues.String(row, "valueType");
        return type == "int" ? ConfigValues.Integer(row, "intValue") : ConfigValues.Number(row, "floatValue");
    }

    private static void ValidateBossPhases(ConfigValidationContext context)
    {
        var enemies = context.Document.GetRequiredTable("Enemies");
        var phases = context.Document.GetRequiredTable("BossPhases");
        var levels = context.Document.GetRequiredTable("Levels");
        var waves = context.Document.GetRequiredTable("Waves");
        var spawns = context.Document.GetRequiredTable("Spawns");
        var enemyRows = enemies.Rows.ToDictionary(
            row => ConfigValues.String(row, "enemyId"),
            StringComparer.Ordinal);
        var phasesByEnemy = phases.Rows.ToLookup(
            row => ConfigValues.String(row, "enemyId"),
            StringComparer.Ordinal);

        foreach (var group in phasesByEnemy)
        {
            var enemy = enemyRows[group.Key];
            if (!string.Equals(ConfigValues.String(enemy, "tier"), "Boss", StringComparison.Ordinal))
            {
                throw Failure(
                    "CFG010",
                    $"BossPhases enemy '{group.Key}' is not tier Boss.",
                    phases,
                    group.First(),
                    "enemyId");
            }

            var ordered = group.OrderBy(row => ConfigValues.Integer(row, "order")).ToArray();
            if (ConfigValues.Number(ordered[0], "enterHpRatio") != decimal.One)
            {
                throw Failure(
                    "CFG010",
                    "First Boss phase must enter at HP ratio 1.",
                    phases,
                    ordered[0],
                    "enterHpRatio");
            }

            if (ConfigValues.Number(ordered[^1], "exitHpRatio") != decimal.Zero)
            {
                throw Failure(
                    "CFG010",
                    "Last Boss phase must exit at HP ratio 0.",
                    phases,
                    ordered[^1],
                    "exitHpRatio");
            }

            for (var index = 0; index < ordered.Length; index += 1)
            {
                var enter = ConfigValues.Number(ordered[index], "enterHpRatio");
                var exit = ConfigValues.Number(ordered[index], "exitHpRatio");
                if (enter <= exit)
                {
                    throw Failure(
                        "CFG010",
                        $"Boss phase enterHpRatio {enter} must be greater than exitHpRatio {exit}.",
                        phases,
                        ordered[index],
                        "exitHpRatio");
                }

                if (index == 0)
                {
                    continue;
                }

                var previousExit = ConfigValues.Number(ordered[index - 1], "exitHpRatio");
                if (enter != previousExit)
                {
                    throw Failure(
                        "CFG010",
                        $"Boss phase HP coverage has a gap or overlap: previous exit {previousExit}, " +
                        $"current enter {enter}.",
                        phases,
                        ordered[index],
                        "enterHpRatio");
                }
            }
        }

        foreach (var enemy in enemies.Rows.Where(row => string.Equals(
                     ConfigValues.String(row, "tier"),
                     "Boss",
                     StringComparison.Ordinal)))
        {
            var enemyId = ConfigValues.String(enemy, "enemyId");
            if (!phasesByEnemy.Contains(enemyId))
            {
                throw Failure(
                    "CFG010",
                    $"Boss enemy '{enemyId}' has no BossPhases rows.",
                    enemies,
                    enemy,
                    "enemyId");
            }
        }

        var wavesByLevel = waves.Rows.ToLookup(
            row => ConfigValues.String(row, "levelId"),
            StringComparer.Ordinal);
        foreach (var level in levels.Rows)
        {
            var bossEnemyId = ConfigValues.String(level, "bossEnemyId");
            if (bossEnemyId.Length == 0)
            {
                continue;
            }

            var enemy = enemyRows[bossEnemyId];
            if (!string.Equals(ConfigValues.String(enemy, "tier"), "Boss", StringComparison.Ordinal) ||
                !phasesByEnemy.Contains(bossEnemyId))
            {
                throw Failure(
                    "CFG010",
                    $"Level bossEnemyId '{bossEnemyId}' must reference a tier Boss enemy with phases.",
                    levels,
                    level,
                    "bossEnemyId");
            }

            var levelId = ConfigValues.String(level, "levelId");
            if (!wavesByLevel[levelId].Any(wave => string.Equals(
                    ConfigValues.String(wave, "endCondition"),
                    "BossDefeated",
                    StringComparison.Ordinal)))
            {
                throw Failure(
                    "CFG010",
                    $"Boss level '{levelId}' has no BossDefeated wave.",
                    levels,
                    level,
                    "bossEnemyId");
            }

            var levelWaveIds = new HashSet<string>(
                wavesByLevel[levelId].Select(wave => ConfigValues.String(wave, "waveId")),
                StringComparer.Ordinal);
            if (!spawns.Rows.Any(spawn =>
                    levelWaveIds.Contains(ConfigValues.String(spawn, "waveId")) &&
                    string.Equals(ConfigValues.String(spawn, "enemyId"), bossEnemyId, StringComparison.Ordinal)))
            {
                throw Failure(
                    "CFG010",
                    $"Boss level '{levelId}' never spawns boss '{bossEnemyId}'.",
                    levels,
                    level,
                    "bossEnemyId");
            }
        }
    }

    private static ConfigExportException Failure(
        string code,
        string message,
        ConfigTable table,
        ConfigRow row,
        string fieldName)
    {
        return new ConfigExportException(
            code,
            message,
            table.Contract.SheetName,
            row.ExcelRowNumber,
            fieldName);
    }

    private sealed record OrderedPair(
        string SheetName,
        string MinimumField,
        string MaximumField);

    [GeneratedRegex(
        "^[0-9]+\\.[0-9]+\\.[0-9]+(?:-[a-z0-9][a-z0-9.-]*)?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex ContentVersionRegex();

    [GeneratedRegex("^#[0-9A-Fa-f]{8}$", RegexOptions.CultureInvariant)]
    private static partial Regex ColorHexRegex();
}

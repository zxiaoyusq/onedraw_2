using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OneStrokeDemon.Config;

namespace OneStrokeDemon.Tests.EditMode.T230
{
    [Category("ConfigPipeline")]
    public sealed class RuntimeConfigLoadTests
    {
        private static readonly IReadOnlyDictionary<string, Type> RowTypes =
            new Dictionary<string, Type>
            {
                ["GlobalRow"] = typeof(GlobalConfig),
                ["PlayersRow"] = typeof(PlayerConfig),
                ["StancesRow"] = typeof(StanceConfig),
                ["StrokeRulesRow"] = typeof(StrokeRuleConfig),
                ["MultiTouchGesturesRow"] = typeof(MultiTouchGestureConfig),
                ["DamageFormulasRow"] = typeof(DamageFormulaConfig),
                ["DefenseRulesRow"] = typeof(DefenseRuleConfig),
                ["WeakpointRulesRow"] = typeof(WeakpointRuleConfig),
                ["MovePatternsRow"] = typeof(MovePatternConfig),
                ["EnemiesRow"] = typeof(EnemyConfig),
                ["EnemyAttacksRow"] = typeof(EnemyAttackConfig),
                ["ProjectilesRow"] = typeof(ProjectileConfig),
                ["BuffsRow"] = typeof(BuffConfig),
                ["SkillsRow"] = typeof(SkillConfig),
                ["SkillEffectsRow"] = typeof(SkillEffectConfig),
                ["LevelsRow"] = typeof(LevelConfig),
                ["WavesRow"] = typeof(WaveConfig),
                ["SpawnPointsRow"] = typeof(SpawnPointConfig),
                ["EnemyModifiersRow"] = typeof(EnemyModifierConfig),
                ["SpawnsRow"] = typeof(SpawnConfig),
                ["BossPhasesRow"] = typeof(BossPhaseConfig),
                ["RewardsRow"] = typeof(RewardConfig),
                ["TutorialsRow"] = typeof(TutorialConfig),
                ["TextsRow"] = typeof(TextConfig),
                ["AudioCuesRow"] = typeof(AudioCueConfig),
                ["VfxCuesRow"] = typeof(VfxCueConfig),
                ["AssetManifestRow"] = typeof(AssetManifestConfig),
                ["EnumsRow"] = typeof(EnumConfig),
                ["FieldDictionaryRow"] = typeof(FieldDictionaryConfig),
                ["FeedbackCuesRow"] = typeof(FeedbackCueConfig),
                ["StrokeTrailStylesRow"] = typeof(StrokeTrailStyleConfig),
                ["PersistentFieldsRow"] = typeof(PersistentFieldConfig),
                ["EnemyBehaviorsRow"] = typeof(EnemyBehaviorConfig),
                ["EndlessStagesRow"] = typeof(EndlessStageConfig),
                ["EnemyPoolsRow"] = typeof(EnemyPoolConfig),
                ["EncounterTemplatesRow"] = typeof(EncounterTemplateConfig),
                ["EncounterSlotsRow"] = typeof(EncounterSlotConfig),
            };

        [Test]
        public void GeneratedSnapshotLoadsOnceAndBuildsReadOnlyIndexes()
        {
            var service = new GameplayConfigService();

            GameplayConfigLoadSummary summary = service.Load(
                RuntimeConfigTestFixture.LoadJson(),
                RuntimeConfigTestFixture.Source);

            Assert.That(service.State, Is.EqualTo(GameplayConfigServiceState.Ready));
            Assert.That(summary.SchemaVersion, Is.EqualTo(15));
            Assert.That(summary.ContentVersion, Is.EqualTo("0.18.0-sample"));
            Assert.That(summary.ContentHash, Is.EqualTo("c2b5801a0c79db51c1656409279be16acad7ef7c6f7a5c560b07180c9062a111"));
            Assert.That(summary.TableCount, Is.EqualTo(36));
            Assert.That(summary.RecordCount, Is.EqualTo(921));
            Assert.That(summary.PrimaryIndexCount, Is.GreaterThan(0));
            Assert.That(summary.GroupIndexCount, Is.GreaterThan(0));
            Assert.That(summary.ToLogMessage(), Does.Contain("source=test:generated-gameplay-config"));
            Assert.That(summary.ToLogMessage(), Does.Contain("records=921"));

            Assert.That(service.GetGlobal("reference_width").IntValue, Is.EqualTo(1920));
            Assert.That(service.GetStance("stance_blade").DamageFormulaId, Is.EqualTo("damage_player_default"));
            Assert.That(service.GetEnemy("boss_tomb_king").Tier, Is.EqualTo("Boss"));
            Assert.That(service.GetEnemy("enemy_bomb_hazard").BehaviorId, Is.EqualTo("behavior_bomb_hazard"));
            Assert.That(service.GetEnemyBehavior("behavior_stealth_ghost").BehaviorType, Is.EqualTo("StealthGhost"));
            IReadOnlyList<LevelConfig> levels = service.GetLevels();
            Assert.That(levels.Count, Is.EqualTo(2));
            Assert.That(service.GetLevel("lv_002_endless").NextLevelId, Is.Empty);
            var mutableLevels = levels as IList<LevelConfig>;
            Assert.That(mutableLevels, Is.Not.Null);
            Assert.That(mutableLevels.IsReadOnly, Is.True);
            Assert.Throws<NotSupportedException>(() => mutableLevels.Add(levels[0]));
            Assert.That(service.GetEnemyAttacks("attackset_boss_phase1"), Is.Not.Empty);
            Assert.That(service.GetSkill("skill_triangle_slow").TriggerType, Is.EqualTo("Gesture"));
            Assert.That(service.GetMultiTouchGestures().Count, Is.EqualTo(3));
            Assert.That(
                service.GetMultiTouchGesture(
                    ConfigIds.MultiTouchGestures.GestureTwoPinchInSlow).SkillId,
                Is.EqualTo(ConfigIds.Skills.SkillTriangleSlow));
            Assert.That(service.GetSkill(ConfigIds.Skills.SkillCircleField).CooldownSec, Is.EqualTo(7f));
            Assert.That(service.GetSkill(ConfigIds.Skills.SkillSquareWall).CooldownSec, Is.EqualTo(10f));
            Assert.Throws<GameplayConfigException>(() => service.GetSkill("skill_ultimate_seal"));
            Assert.That(service.GetSkillEffects("fx_triangle_slow").Count, Is.EqualTo(2));
            Assert.That(
                service.GetSkillEffects(ConfigIds.EffectGroups.FxCircleField)[0].FieldId,
                Is.EqualTo(ConfigIds.PersistentFields.FieldCircleDamage));
            Assert.That(service.GetWaves("lv_001_tutorial").Count, Is.EqualTo(7));
            Assert.That(service.GetWaves("lv_002_endless"), Is.Empty);
            Assert.That(service.GetEndlessStages("lv_002_endless").Count, Is.EqualTo(4));
            Assert.That(service.GetEnemyPool("pool_fodder").Count, Is.EqualTo(3));
            Assert.That(service.GetEncounterTemplates("lv_002_endless").Count, Is.EqualTo(10));
            Assert.That(service.GetEncounterSlots("enc_v_formation").Count, Is.EqualTo(5));
            Assert.That(service.GetBossPhases("boss_tomb_king").Count, Is.EqualTo(3));
            Assert.That(service.GetRewards("reward_level_001"), Is.Not.Empty);
            Assert.That(service.GetTutorialSteps("tutorial_level_001"), Is.Not.Empty);
            Assert.That(service.GetText("text_level_001").ZhCN, Is.Not.Empty);
            Assert.That(service.GetText(ConfigIds.Texts.TextUiHp).ZhCN, Is.EqualTo("生命"));
            Assert.That(service.GetText(ConfigIds.Texts.TextUiVictory).EnUS, Is.EqualTo("Victory"));
            Assert.That(service.GetAsset("boss_tomb_armor_king").AssetType, Is.EqualTo("Prefab"));
            Assert.That(
                service.GetFeedbackCue(ConfigIds.FeedbackCues.FeedbackArmorBreak).VibrationPattern,
                Is.EqualTo("Heavy"));
            Assert.That(
                service.GetStrokeTrailStyle(ConfigIds.StrokeTrailStyles.StrokeTrailLightningC).CoreColorHex,
                Is.EqualTo("#FFFFFFFF"));
            Assert.That(
                service.GetPersistentField(ConfigIds.PersistentFields.FieldSquareWall).GestureType,
                Is.EqualTo("Square"));
            Assert.That(
                service.GetPersistentField(ConfigIds.PersistentFields.FieldCircleDamage).TickDamage,
                Is.EqualTo(10f));
            Assert.That(service.GetPersistentFields().Count, Is.EqualTo(2));

            IReadOnlyList<WaveConfig> waves = service.GetWaves("lv_001_tutorial");
            var mutableWaves = waves as IList<WaveConfig>;
            Assert.That(mutableWaves, Is.Not.Null);
            Assert.That(mutableWaves.IsReadOnly, Is.True);
            Assert.Throws<NotSupportedException>(() => mutableWaves.Add(waves[0]));

            GameplayConfigException secondLoad = Assert.Throws<GameplayConfigException>(() =>
                service.Load(RuntimeConfigTestFixture.LoadJson(), "test:second-load"));
            Assert.That(secondLoad.Code, Is.EqualTo("CFGRT001"));
            Assert.That(service.State, Is.EqualTo(GameplayConfigServiceState.Ready));
        }

        [Test]
        public void UnknownLookupFailsWithTableFieldAndRequestedId()
        {
            var service = new GameplayConfigService();
            service.Load(RuntimeConfigTestFixture.LoadJson(), RuntimeConfigTestFixture.Source);

            GameplayConfigException exception = Assert.Throws<GameplayConfigException>(() =>
                service.GetEnemy("enemy_missing"));

            Assert.That(exception.Code, Is.EqualTo("CFGRT007"));
            Assert.That(exception.Context, Is.EqualTo("Enemies.enemyId"));
            Assert.That(exception.Message, Does.Contain("enemy_missing"));
            Assert.That(exception.Source, Is.EqualTo(RuntimeConfigTestFixture.Source));
        }

        [Test]
        public void RuntimeDtosExactlyMatchFrozenJsonSchemaAndExposeNoPublicSetters()
        {
            JObject schema = JObject.Parse(System.IO.File.ReadAllText(RuntimeConfigTestFixture.SchemaPath));
            var definitions = (JObject)schema["$defs"];
            Assert.That(definitions.Properties().Select(property => property.Name), Is.EquivalentTo(RowTypes.Keys));

            foreach (KeyValuePair<string, Type> rowType in RowTypes)
            {
                var expectedProperties = (JObject)definitions[rowType.Key]["properties"];
                IReadOnlyDictionary<string, PropertyInfo> actualProperties = JsonProperties(rowType.Value);
                Assert.That(actualProperties.Keys, Is.EquivalentTo(expectedProperties.Properties().Select(property => property.Name)), rowType.Key);

                foreach (JProperty expectedProperty in expectedProperties.Properties())
                {
                    PropertyInfo actual = actualProperties[expectedProperty.Name];
                    Assert.That(actual.PropertyType, Is.EqualTo(ExpectedClrType((JObject)expectedProperty.Value)), $"{rowType.Key}.{expectedProperty.Name}");
                    JsonPropertyAttribute attribute = actual.GetCustomAttribute<JsonPropertyAttribute>();
                    bool nullable = IsNullable((JObject)expectedProperty.Value);
                    Assert.That(attribute.Required, Is.EqualTo(nullable ? Required.AllowNull : Required.Always), $"{rowType.Key}.{expectedProperty.Name}");
                    Assert.That(actual.GetSetMethod(nonPublic: true).IsPublic, Is.False, $"{rowType.Key}.{expectedProperty.Name}");
                }
            }

            IReadOnlyDictionary<string, PropertyInfo> rootProperties = JsonProperties(typeof(GameplayConfigDocument));
            var schemaRootProperties = (JObject)schema["properties"];
            Assert.That(rootProperties.Keys, Is.EquivalentTo(schemaRootProperties.Properties().Select(property => property.Name)));
            foreach (JProperty schemaProperty in schemaRootProperties.Properties())
            {
                PropertyInfo actual = rootProperties[schemaProperty.Name];
                JToken reference = schemaProperty.Value["items"]?["$ref"];
                if (reference != null)
                {
                    string definitionName = reference.Value<string>().Split('/').Last();
                    Assert.That(actual.PropertyType, Is.EqualTo(RowTypes[definitionName].MakeArrayType()), schemaProperty.Name);
                }
            }
        }

        private static IReadOnlyDictionary<string, PropertyInfo> JsonProperties(Type type)
        {
            return type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Select(property => new
                {
                    Property = property,
                    Attribute = property.GetCustomAttribute<JsonPropertyAttribute>(),
                })
                .Where(item => item.Attribute != null)
                .ToDictionary(item => item.Attribute.PropertyName, item => item.Property, StringComparer.Ordinal);
        }

        private static Type ExpectedClrType(JObject property)
        {
            JToken typeToken = property["type"];
            bool nullable = typeToken.Type == JTokenType.Array && typeToken.Values<string>().Contains("null");
            string jsonType = typeToken.Type == JTokenType.Array
                ? typeToken.Values<string>().Single(value => value != "null")
                : typeToken.Value<string>();
            Type result = jsonType switch
            {
                "string" => typeof(string),
                "integer" => typeof(long),
                "number" => typeof(float),
                "boolean" => typeof(bool),
                _ => throw new InvalidOperationException($"Unsupported JSON type {jsonType}."),
            };
            return nullable && result.IsValueType ? typeof(Nullable<>).MakeGenericType(result) : result;
        }

        private static bool IsNullable(JObject property)
        {
            return property["type"].Type == JTokenType.Array && property["type"].Values<string>().Contains("null");
        }
    }
}

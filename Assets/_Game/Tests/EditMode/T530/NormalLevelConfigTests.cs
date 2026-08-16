using System.Linq;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode.T530
{
    [Category("T530")]
    public sealed class NormalLevelConfigTests
    {
        private GameplayConfigService config;
        private EndlessDefinition endless;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T530-endless-migration");
            endless = EndlessCatalog.Create(config, ConfigIds.Levels.Lv002Endless);
        }

        [Test]
        public void FormerFiniteSecondLevelNowUsesConfiguredEndlessContent()
        {
            LevelConfig row = config.GetLevel(ConfigIds.Levels.Lv002Endless);
            Assert.That(row.Mode, Is.EqualTo("Endless"));
            Assert.That(row.DurationLimitSec, Is.Zero);
            Assert.That(row.DirectorSeed, Is.EqualTo(69913));
            Assert.That(config.GetWaves(row.LevelId), Is.Empty);
            Assert.That(endless.Stages.Count, Is.EqualTo(4));
            Assert.That(endless.Templates.Count, Is.EqualTo(10));
        }

        [Test]
        public void AuthoredTemplatesCoverFirstVersionFormationRoster()
        {
            string[] templateIds = endless.Templates.Select(item => item.TemplateId).ToArray();
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncBasicLine));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncDiagonal));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncDualLane));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncVFormation));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncArmoredLead));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncGhostMix));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncBombBreak));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncEliteSupport));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncRest));
            Assert.That(templateIds, Does.Contain(ConfigIds.EncounterTemplates.EncBossPressure));
            Assert.That(
                endless.Templates.Single(item => item.TemplateId == ConfigIds.EncounterTemplates.EncBossPressure).Enabled,
                Is.False,
                "首版保留可选Boss压力内容，但不在没有专用生命周期接管时生成。");
        }

        [Test]
        public void DifficultyPrioritizesBudgetPopulationAndGapBeforeSmallMultipliers()
        {
            for (int index = 1; index < endless.Stages.Count; index++)
            {
                EndlessStageDefinition previous = endless.Stages[index - 1];
                EndlessStageDefinition current = endless.Stages[index];
                Assert.That(current.StartSeconds, Is.GreaterThan(previous.StartSeconds));
                Assert.That(current.ThreatBudget, Is.GreaterThan(previous.ThreatBudget));
                Assert.That(current.MaxActive, Is.GreaterThan(previous.MaxActive));
                Assert.That(current.EncounterGapSeconds, Is.LessThan(previous.EncounterGapSeconds));
                Assert.That(current.SpeedMultiplier, Is.LessThanOrEqualTo(1.1d + 0.000001d));
                Assert.That(current.HpMultiplier, Is.LessThanOrEqualTo(1.1d + 0.000001d));
            }
        }
    }
}

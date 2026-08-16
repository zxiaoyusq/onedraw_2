using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode.T699N
{
    /// <summary>
    /// 锁定T699N的生产合同：运行时只有教学关与第二关，不再暴露大招状态、入口或配置。
    /// </summary>
    [Category("T699N")]
    public sealed class RemovedUltimateContractTests
    {
        [Test]
        public void ConfigAndPublicRuntimeSurfaceExposeOnlyTwoLevelNonUltimateContract()
        {
            var config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T699N:contract");

            Assert.That(
                config.GetLevels().Select(level => level.LevelId),
                Is.EqualTo(new[]
                {
                    ConfigIds.Levels.Lv001Tutorial,
                    ConfigIds.Levels.Lv002Endless,
                }));
            Assert.That(config.GetLevel(ConfigIds.Levels.Lv002Endless).NextLevelId, Is.Empty);
            Assert.Throws<GameplayConfigException>(() => config.GetSkill("skill_ultimate_seal"));
            Assert.Throws<GameplayConfigException>(() => config.GetAsset("icon_skill_ultimate"));

            JObject root = RuntimeConfigTestFixture.LoadRoot();
            Assert.That(root.ToString(), Does.Not.Contain("Ultimate").IgnoreCase);
            Assert.That(root.ToString(), Does.Not.Contain("lv_003_boss"));
            Assert.That(root.ToString(), Does.Not.Contain("tutorial_level_003"));

            Assert.That(Enum.GetNames(typeof(BattleFlowState)),
                Does.Not.Contain("UltimateDrawing"));
            AssertNoUltimateMembers(typeof(BattleFlowStateMachine));
            AssertNoUltimateMembers(typeof(BattleFlowCoordinator));
            AssertNoUltimateMembers(typeof(BattleHudView));
            AssertNoUltimateMembers(typeof(IBattleHudView));
            AssertNoUltimateMembers(typeof(IBattleHudCommandSink));
            Assert.That(ProgressSaveCodec.CurrentVersion, Is.EqualTo(4));
        }

        private static void AssertNoUltimateMembers(Type type)
        {
            string[] names = type
                .GetMembers(BindingFlags.Instance | BindingFlags.Static |
                            BindingFlags.Public | BindingFlags.NonPublic)
                .Select(member => member.Name)
                .Where(name => name.IndexOf("Ultimate", StringComparison.OrdinalIgnoreCase) >= 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            Assert.That(names, Is.Empty, type.FullName);
        }
    }
}

using System;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode.T600
{
    [Category("T600")]
    public sealed class BattleHudPresenterTests
    {
        private GameplayConfigService config;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T600:hud-presenter");
        }

        [Test]
        public void ConfiguredChineseHudTracksCombatAndPauseWithoutUltimateControls()
        {
            var source = new MutableHudSource(CreateState());
            var view = new RecordingHudView();
            var commands = new RecordingHudCommands();
            using var presenter = new BattleHudPresenter(
                config,
                source,
                view,
                commands,
                BattleHudLanguage.ZhCN);

            Assert.That(view.Last.LevelName, Is.EqualTo("幽菌古道"));
            Assert.That(view.Last.HpLabel, Is.EqualTo("生命"));
            Assert.That(view.Last.HpValue, Is.EqualTo("100 / 100"));
            Assert.That(view.Last.StanceValue, Is.EqualTo("斩妖刀"));

            source.Emit(CreateState(combo: 3, score: 521L));
            Assert.That(view.Last.ComboVisible, Is.True);
            Assert.That(view.Last.ComboValue, Is.EqualTo("3"));
            Assert.That(view.Last.ScoreValue, Is.EqualTo("521"));

            view.RequestPauseToggle();
            view.RequestStanceSwitch();
            Assert.That(commands.PauseRequests, Is.EqualTo(new[] { true }));
            Assert.That(commands.StanceSwitchCount, Is.EqualTo(1));

            source.Emit(CreateState(flow: BattleFlowState.Paused));
            Assert.That(view.Last.PauseOverlayVisible, Is.True);
            Assert.That(view.Last.PauseButtonText, Is.EqualTo("继续"));
            view.RequestPauseToggle();
            Assert.That(commands.PauseRequests, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void ResultPanelFormatsConfiguredVictoryRewardsAndGatesCommands()
        {
            var source = new MutableHudSource(CreateState());
            var view = new RecordingHudView();
            var commands = new RecordingHudCommands();
            using var presenter = new BattleHudPresenter(config, source, view, commands);
            var result = new BattleHudResultState(
                BattleSettlement.Victory,
                4480L,
                2,
                new[]
                {
                    new BattleHudRewardState(
                        RewardGrantType.UnlockLevel,
                        ConfigIds.Levels.Lv002Endless,
                        1L),
                    new BattleHudRewardState(
                        RewardGrantType.ScoreToken,
                        "score_token",
                        100L),
                },
                canGoNext: true);

            source.Emit(CreateState(
                score: 2000L,
                flow: BattleFlowState.Victory,
                result: result));

            Assert.That(view.Last.ResultTitle, Is.EqualTo("胜利"));
            Assert.That(view.Last.ResultScoreValue, Is.EqualTo("4480"));
            Assert.That(view.Last.RewardsBody, Is.EqualTo(
                "解锁关卡: 无尽镇妖\n镇妖积分: +100"));
            Assert.That(view.Last.NextLevelVisible, Is.True);

            view.RequestRestart();
            view.RequestNextLevel();
            view.RequestMainMenu();
            Assert.That(commands.RestartCount, Is.EqualTo(1));
            Assert.That(commands.NextCount, Is.EqualTo(1));
            Assert.That(commands.MainMenuCount, Is.EqualTo(1));
        }

        [Test]
        public void EnglishLocaleAndDisposalRemainDeterministic()
        {
            var source = new MutableHudSource(CreateState());
            var view = new RecordingHudView();
            var commands = new RecordingHudCommands();
            var presenter = new BattleHudPresenter(
                config,
                source,
                view,
                commands,
                BattleHudLanguage.EnUS);

            Assert.That(view.Last.LevelName, Is.EqualTo("Luminous Fungi Path"));
            Assert.That(view.Last.HpLabel, Is.EqualTo("HP"));
            int renderCount = view.RenderCount;
            presenter.Dispose();
            source.Emit(CreateState(score: 1L));

            Assert.That(view.RenderCount, Is.EqualTo(renderCount));
            Assert.That(() => presenter.Dispose(), Throws.Nothing);
        }

        private static BattleHudState CreateState(
            int combo = 0,
            long score = 0L,
            BattleFlowState flow = BattleFlowState.Playing,
            double timestamp = 0d,
            BattleHudResultState result = null)
        {
            return new BattleHudState(
                ConfigIds.Levels.Lv001Tutorial,
                currentHp: 100L,
                maximumHp: 100L,
                ConfigIds.Stances.StanceBlade,
                combo,
                score,
                flow,
                timestamp,
                result);
        }

        private sealed class MutableHudSource : IBattleHudStateSource
        {
            public MutableHudSource(BattleHudState initial) => Current = initial;
            public event Action<BattleHudState> Changed;
            public BattleHudState Current { get; private set; }
            public void Emit(BattleHudState state)
            {
                Current = state;
                Changed?.Invoke(state);
            }
        }

        private sealed class RecordingHudView : IBattleHudView
        {
            public event Action PauseToggleRequested;
            public event Action StanceSwitchRequested;
            public event Action RestartRequested;
            public event Action NextLevelRequested;
            public event Action MainMenuRequested;
            public BattleHudViewModel Last { get; private set; }
            public int RenderCount { get; private set; }
            public void Render(BattleHudViewModel model)
            {
                Last = model;
                RenderCount++;
            }

            public void RequestPauseToggle() => PauseToggleRequested?.Invoke();
            public void RequestStanceSwitch() => StanceSwitchRequested?.Invoke();
            public void RequestRestart() => RestartRequested?.Invoke();
            public void RequestNextLevel() => NextLevelRequested?.Invoke();
            public void RequestMainMenu() => MainMenuRequested?.Invoke();
        }

        private sealed class RecordingHudCommands : IBattleHudCommandSink
        {
            public System.Collections.Generic.List<bool> PauseRequests { get; } =
                new System.Collections.Generic.List<bool>();
            public int StanceSwitchCount { get; private set; }
            public int RestartCount { get; private set; }
            public int NextCount { get; private set; }
            public int MainMenuCount { get; private set; }
            public void SetPlayerPaused(bool paused) => PauseRequests.Add(paused);
            public void SwitchStance() => StanceSwitchCount++;
            public void Restart() => RestartCount++;
            public void GoNext() => NextCount++;
            public void ReturnToMainMenu() => MainMenuCount++;
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode.T510
{
    [Category("T510")]
    public sealed class BattleFlowTests
    {
        private GameplayConfigService config;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T510");
        }

        [Test]
        public void SettingsReadCountdownAndLifecycleFromConfiguration()
        {
            BattleFlowSettings settings = BattleFlowSettingsFactory.Create(config);

            Assert.That(settings.CountdownDurationSeconds, Is.EqualTo(2d));
            Assert.That(settings.PauseOnFocusLost, Is.True);
        }

        [Test]
        public void CountdownSplitsLargeDeltaAndUnifiedScaleDrivesLevelClock()
        {
            var world = new RecordingSpawnWorld();
            var coordinator = new BattleFlowCoordinator(
                config,
                ConfigIds.Levels.Lv001Tutorial,
                world);

            BattleFlowAdvanceReport before = coordinator.Advance(1.999d);
            Assert.That(before.State, Is.EqualTo(BattleFlowState.Countdown));
            Assert.That(before.Time.GameplayDeltaSeconds, Is.Zero);
            Assert.That(coordinator.Level.State, Is.EqualTo(LevelRunnerState.Ready));
            Assert.That(coordinator.Level.ElapsedSeconds, Is.Zero);

            BattleFlowAdvanceReport boundary = coordinator.Advance(0.001d);
            Assert.That(boundary.State, Is.EqualTo(BattleFlowState.Playing));
            Assert.That(boundary.Time.GameplayDeltaSeconds, Is.Zero.Within(0.000001d));
            Assert.That(coordinator.Level.State, Is.EqualTo(LevelRunnerState.Running));
            Assert.That(coordinator.Flow.Time.Current.FlowElapsedSeconds, Is.EqualTo(2d).Within(0.000001d));

            coordinator.ApplyGameplayScale(0.25d, 0.8d);
            BattleFlowAdvanceReport scaled = coordinator.Advance(1d);
            Assert.That(
                scaled.Time.GameplayUnscaledDeltaSeconds,
                Is.EqualTo(1d).Within(0.000001d));
            Assert.That(scaled.Time.GameplayDeltaSeconds, Is.EqualTo(0.4d).Within(0.000001d));
            Assert.That(coordinator.Level.ElapsedSeconds, Is.EqualTo(0.4d).Within(0.000001d));
            Assert.That(coordinator.Flow.Time.Current.GameplayScale, Is.EqualTo(1d));
            Assert.That(world.Requests.Count, Is.EqualTo(1));
        }

        [Test]
        public void FocusAndApplicationPauseNestFreezeAndResumeTheSameWay()
        {
            BattleFlowStateMachine countdown = CreateFlow();
            countdown.Advance(1d);
            countdown.SetApplicationFocus(false);
            countdown.Advance(60d);
            countdown.SetApplicationFocus(true);
            countdown.Advance(0.999d);
            Assert.That(countdown.State, Is.EqualTo(BattleFlowState.Countdown));
            countdown.Advance(0.001d);
            Assert.That(countdown.State, Is.EqualTo(BattleFlowState.Playing));

            BattleFlowStateMachine flow = CreateFlow();
            var events = new List<BattleFlowEvent>();
            flow.EventPublished += events.Add;
            flow.Advance(flow.Settings.CountdownDurationSeconds);
            flow.Advance(1d);
            BattleTimeSnapshot beforePause = flow.Time.Current;

            Assert.That(flow.SetApplicationFocus(false), Is.True);
            Assert.That(flow.State, Is.EqualTo(BattleFlowState.Paused));
            Assert.That(flow.ActivePauseReasons, Is.EqualTo(BattlePauseReason.FocusLost));
            Assert.That(Count(events, BattleFlowEventType.StrokeCancellationRequested), Is.EqualTo(1));

            Assert.That(flow.SetApplicationPaused(true), Is.True);
            Assert.That(
                flow.ActivePauseReasons,
                Is.EqualTo(BattlePauseReason.FocusLost | BattlePauseReason.ApplicationPaused));
            Assert.That(Count(events, BattleFlowEventType.StrokeCancellationRequested), Is.EqualTo(1));
            BattleTimeSlice frozen = flow.Advance(60d);
            Assert.That(frozen.FlowDeltaSeconds, Is.Zero);
            Assert.That(frozen.GameplayDeltaSeconds, Is.Zero);
            Assert.That(flow.Time.Current.FlowElapsedSeconds, Is.EqualTo(beforePause.FlowElapsedSeconds));
            Assert.That(flow.Time.Current.GameplayElapsedSeconds, Is.EqualTo(beforePause.GameplayElapsedSeconds));

            Assert.That(flow.SetApplicationFocus(true), Is.True);
            Assert.That(flow.State, Is.EqualTo(BattleFlowState.Paused));
            Assert.That(flow.SetApplicationPaused(false), Is.True);
            Assert.That(flow.State, Is.EqualTo(BattleFlowState.Playing));
            Assert.That(flow.ActivePauseReasons, Is.EqualTo(BattlePauseReason.None));
        }

        [Test]
        public void SameFrameDefeatWinsAndSettlementPublishesExactlyOnce()
        {
            BattleFlowStateMachine flow = CreateFlow();
            var events = new List<BattleFlowEvent>();
            flow.EventPublished += events.Add;
            flow.Advance(flow.Settings.CountdownDurationSeconds);

            Assert.That(
                flow.ResolveOutcome(new BattleOutcomeFacts(
                    playerDied: true,
                    levelCompleted: true,
                    durationLimitReached: true)),
                Is.True);
            Assert.That(flow.State, Is.EqualTo(BattleFlowState.Defeat));
            Assert.That(Count(events, BattleFlowEventType.Settled), Is.EqualTo(1));
            Assert.That(LastSettlement(events), Is.EqualTo(BattleSettlement.Defeat));

            Assert.That(
                flow.ResolveOutcome(new BattleOutcomeFacts(false, true, false)),
                Is.False);
            flow.Advance(100d);
            Assert.That(flow.State, Is.EqualTo(BattleFlowState.Defeat));
            Assert.That(Count(events, BattleFlowEventType.Settled), Is.EqualTo(1));

            BattleFlowStateMachine victory = CreateFlow();
            victory.Advance(victory.Settings.CountdownDurationSeconds);
            Assert.That(
                victory.ResolveOutcome(new BattleOutcomeFacts(false, true, false)),
                Is.True);
            Assert.That(victory.State, Is.EqualTo(BattleFlowState.Victory));
        }

        [Test]
        public void InvalidDeltasAndCombinedPauseReasonsFailExplicitly()
        {
            BattleFlowStateMachine flow = CreateFlow();

            Assert.That(() => flow.Advance(double.NaN), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(
                () => flow.SetPauseReason(
                    BattlePauseReason.FocusLost | BattlePauseReason.ApplicationPaused,
                    true),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(
                () => flow.Time.ApplyGameplayScale(-0.1d, 1d),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        private BattleFlowStateMachine CreateFlow()
        {
            return new BattleFlowStateMachine(
                BattleFlowSettingsFactory.Create(config));
        }

        private static int Count(
            IReadOnlyList<BattleFlowEvent> events,
            BattleFlowEventType eventType)
        {
            int count = 0;
            for (int index = 0; index < events.Count; index++)
            {
                if (events[index].EventType == eventType)
                {
                    count++;
                }
            }

            return count;
        }

        private static BattleSettlement LastSettlement(
            IReadOnlyList<BattleFlowEvent> events)
        {
            for (int index = events.Count - 1; index >= 0; index--)
            {
                if (events[index].EventType == BattleFlowEventType.Settled)
                {
                    return events[index].Settlement;
                }
            }

            return BattleSettlement.None;
        }

        private sealed class RecordingSpawnWorld : ILevelSpawnWorld
        {
            private long nextEntityId = 1L;

            public List<LevelSpawnRequest> Requests { get; } =
                new List<LevelSpawnRequest>();

            public bool TrySpawn(in LevelSpawnRequest request, out long entityId)
            {
                Requests.Add(request);
                entityId = nextEntityId++;
                return true;
            }
        }

    }
}

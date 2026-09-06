using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OneStrokeDemon.Config;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Tests.EditMode.T230;

namespace OneStrokeDemon.Tests.EditMode.T699T
{
    [Category("T699T")]
    public sealed class EndlessProductionFlowTests
    {
        private GameplayConfigService config;

        [SetUp]
        public void SetUp()
        {
            config = new GameplayConfigService();
            config.Load(RuntimeConfigTestFixture.LoadJson(), "test:T699T");
        }

        [Test]
        public void FinalCatalogContainsTwoLevelsAndSevenConfiguredTutorialSteps()
        {
            Assert.That(config.GetLevels(), Has.Count.EqualTo(2));
            Assert.That(config.GetLevels()[0].LevelId, Is.EqualTo(ConfigIds.Levels.Lv001Tutorial));
            Assert.That(config.GetLevels()[1].LevelId, Is.EqualTo(ConfigIds.Levels.Lv002Endless));
            Assert.That(config.GetLevels()[1].Mode, Is.EqualTo("Endless"));
            Assert.That(config.GetWaves(ConfigIds.Levels.Lv002Endless), Is.Empty);

            TutorialDefinition tutorial = TutorialDefinitionFactory.Create(
                config,
                ConfigIds.Levels.Lv001Tutorial);
            Assert.That(tutorial.Steps, Has.Count.EqualTo(7));
            Assert.That(tutorial.Steps[0].Completion.EventType, Is.EqualTo(TutorialEventType.ValidStroke));
            Assert.That(tutorial.Steps[1].GestureType, Is.EqualTo(TutorialGestureType.Charged));
            Assert.That(tutorial.Steps[2].Completion.EventType, Is.EqualTo(TutorialEventType.SkillActivated));
            Assert.That(tutorial.Steps[2].GestureType, Is.EqualTo(TutorialGestureType.TwoFingerPinchIn));
            Assert.That(tutorial.Steps[3].Completion.EventType, Is.EqualTo(TutorialEventType.SquareWallBlocked));
            Assert.That(tutorial.Steps[3].GestureType, Is.EqualTo(TutorialGestureType.TwoFingerDown));
            Assert.That(tutorial.Steps[4].GestureType, Is.EqualTo(TutorialGestureType.TwoFingerUp));
            Assert.That(tutorial.Steps[5].Trigger.EventType, Is.EqualTo(TutorialEventType.BombSpawned));
            Assert.That(tutorial.Steps[5].Completion.EventType, Is.EqualTo(TutorialEventType.BombExpired));
            Assert.That(tutorial.Steps[6].Completion.EventType, Is.EqualTo(TutorialEventType.StrokeHitCount));
            Assert.That(tutorial.Steps[6].Completion.MinimumValue, Is.EqualTo(3L));
        }

        [Test]
        public void EndlessDefeatsPersistIndependentBestRecordsAndRemainIdempotent()
        {
            var store = new MemoryStore();
            var service = new ResultService(config, store);
            UnlockEndless(service);

            ResultReceipt first = SettleEndless(service, "endless-1", 100L, 90.125d, 2);
            Assert.That(first.EndlessRun.IsValid, Is.True);
            Assert.That(first.EndlessRun.HasNewRecord, Is.True);
            Assert.That(first.EndlessRun.BestSurvivalMilliseconds, Is.EqualTo(90125L));
            Assert.That(first.EndlessRun.BestScore, Is.EqualTo(100L));
            Assert.That(first.EndlessRun.HighestStageOrder, Is.EqualTo(2));

            ResultReceipt second = SettleEndless(service, "endless-2", 200L, 80d, 1);
            Assert.That(second.EndlessRun.IsNewBestScore, Is.True);
            Assert.That(second.EndlessRun.IsNewBestSurvival, Is.False);
            Assert.That(second.EndlessRun.IsNewHighestStage, Is.False);

            ResultReceipt third = SettleEndless(service, "endless-3", 150L, 100d, 3);
            Assert.That(third.EndlessRun.IsNewBestScore, Is.False);
            Assert.That(third.EndlessRun.IsNewBestSurvival, Is.True);
            Assert.That(third.EndlessRun.IsNewHighestStage, Is.True);
            Assert.That(third.Progress.TryGetLevel(
                ConfigIds.Levels.Lv002Endless,
                out LevelProgress best), Is.True);
            Assert.That(best.BestScore, Is.EqualTo(200L));
            Assert.That(best.BestSurvivalMilliseconds, Is.EqualTo(100000L));
            Assert.That(best.HighestStageOrder, Is.EqualTo(3));
            Assert.That(best.BestStars, Is.Zero);
            Assert.That(best.ClearCount, Is.Zero);

            int writesBeforeDuplicate = store.WriteCount;
            ResultReceipt duplicate = SettleEndless(service, "endless-3", 999L, 999d, 4);
            Assert.That(duplicate.Status, Is.EqualTo(SettlementApplyStatus.Duplicate));
            Assert.That(duplicate.EndlessRun.HasNewRecord, Is.False);
            Assert.That(store.WriteCount, Is.EqualTo(writesBeforeDuplicate));

            JObject persisted = JObject.Parse(store.Payload);
            Assert.That(persisted.Value<int>("version"), Is.EqualTo(4));
            var reloaded = new ResultService(config, store);
            Assert.That(reloaded.LoadResult.Status, Is.EqualTo(ProgressLoadStatus.Loaded));
            Assert.That(reloaded.Current.TryGetLevel(
                ConfigIds.Levels.Lv002Endless,
                out LevelProgress loaded), Is.True);
            Assert.That(loaded.BestScore, Is.EqualTo(200L));
            Assert.That(loaded.BestSurvivalMilliseconds, Is.EqualTo(100000L));
            Assert.That(loaded.HighestStageOrder, Is.EqualTo(3));
        }

        [Test]
        public void VersionThreeCaveUnlockMigratesWithoutFabricatingEndlessRecord()
        {
            var store = new MemoryStore
            {
                Payload =
                    "{\"version\":3,\"revision\":7,\"scoreTokens\":9," +
                    "\"levels\":[" +
                    "{\"levelId\":\"lv_001_tutorial\",\"bestScore\":100,\"bestStars\":1,\"clearCount\":1}," +
                    "{\"levelId\":\"lv_002_cave\",\"bestScore\":9999,\"bestStars\":3,\"clearCount\":8}]," +
                    "\"unlockedLevelIds\":[\"lv_001_tutorial\",\"lv_002_cave\"]," +
                    "\"unlockedFeatureIds\":[],\"appliedSettlementIds\":[\"legacy\"]," +
                    "\"completedTutorialIds\":[\"tutorial_level_001\"]}",
            };

            var service = new ResultService(config, store);

            Assert.That(service.LoadResult.Status, Is.EqualTo(ProgressLoadStatus.Migrated));
            Assert.That(service.Current.IsLevelUnlocked(ConfigIds.Levels.Lv002Endless), Is.True);
            Assert.That(service.Current.TryGetLevel(ConfigIds.Levels.Lv002Endless, out _), Is.False);
            Assert.That(service.Current.TryGetLevel(
                ConfigIds.Levels.Lv001Tutorial,
                out LevelProgress tutorial), Is.True);
            Assert.That(tutorial.BestSurvivalMilliseconds, Is.Zero);
            Assert.That(tutorial.HighestStageOrder, Is.Zero);
            Assert.That(JObject.Parse(store.Payload).Value<int>("version"), Is.EqualTo(4));
        }

        [Test]
        public void EndlessVictoryIsRejectedBecauseDeathIsTheOnlyTerminalOutcome()
        {
            var service = new ResultService(config, new MemoryStore());
            UnlockEndless(service);

            Assert.Throws<System.InvalidOperationException>(() => service.Settle(
                new ResultRequest(
                    "invalid-endless-victory",
                    ConfigIds.Levels.Lv002Endless,
                    BattleSettlement.Victory,
                    new BattleResultMetrics(1L, 0, 0L, 1d, 1))));
        }

        private static void UnlockEndless(ResultService service)
        {
            service.Settle(new ResultRequest(
                "unlock-endless",
                ConfigIds.Levels.Lv001Tutorial,
                BattleSettlement.Victory,
                new BattleResultMetrics(100000L, 0, 0L, 1d)));
        }

        private static ResultReceipt SettleEndless(
            ResultService service,
            string settlementId,
            long score,
            double seconds,
            int stageOrder)
        {
            return service.Settle(new ResultRequest(
                settlementId,
                ConfigIds.Levels.Lv002Endless,
                BattleSettlement.Defeat,
                new BattleResultMetrics(score, 0, 0L, seconds, stageOrder)));
        }

        private sealed class MemoryStore : IProgressSaveStore
        {
            public string Payload { get; set; }
            public int WriteCount { get; private set; }

            public bool TryRead(out string payload)
            {
                payload = Payload;
                return payload != null;
            }

            public void Write(string payload)
            {
                Payload = payload;
                WriteCount += 1;
            }
        }
    }
}

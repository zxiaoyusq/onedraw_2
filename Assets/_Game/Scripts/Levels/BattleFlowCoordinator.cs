using System;
using System.Collections.Generic;
using OneStrokeDemon.Config;

namespace OneStrokeDemon.Levels
{
    // 定义 BattleFlowAdvanceReport 的关卡领域契约，用于描述时间线、流程或持久化边界。
    public sealed class BattleFlowAdvanceReport
    {
        // 初始化 BattleFlowAdvanceReport，并建立关卡流程所需的初始状态。
        internal BattleFlowAdvanceReport(
            in BattleTimeSlice time,
            LevelAdvanceReport level,
            bool settledThisAdvance,
            BattleFlowState state)
        {
            Time = time;
            Level = level ?? throw new ArgumentNullException(nameof(level));
            SettledThisAdvance = settledThisAdvance;
            State = state;
        }

        public BattleTimeSlice Time { get; }

        public LevelAdvanceReport Level { get; }

        public bool SettledThisAdvance { get; }

        public BattleFlowState State { get; }
    }

    // 定义 BattleFlowCoordinator 的关卡领域契约，用于描述时间线、流程或持久化边界。
    public sealed class BattleFlowCoordinator
    {
        private static readonly IReadOnlyList<LevelRuntimeEvent> NoLevelEvents =
            Array.AsReadOnly(Array.Empty<LevelRuntimeEvent>());

        private readonly BattleFlowStateMachine flow;
        private readonly LevelRunner level;
        private readonly EndlessDirector endless;
        private readonly LevelMode mode;

        // 初始化 BattleFlowCoordinator，并建立关卡流程所需的初始状态。
        public BattleFlowCoordinator(
            IConfigProvider configProvider,
            string levelId,
            ILevelSpawnWorld spawnWorld)
        {
            if (configProvider == null) throw new ArgumentNullException(nameof(configProvider));
            if (spawnWorld == null) throw new ArgumentNullException(nameof(spawnWorld));
            flow = new BattleFlowStateMachine(BattleFlowSettingsFactory.Create(configProvider));
            mode = EndlessCatalog.ParseLevelMode(configProvider.GetLevel(levelId).Mode);
            if (mode == LevelMode.Timeline)
            {
                level = new LevelRunner(configProvider, levelId, spawnWorld);
            }
            else
            {
                if (!(spawnWorld is IEndlessDirectorWorld endlessWorld))
                    throw new ArgumentException("Endless mode requires IEndlessDirectorWorld.", nameof(spawnWorld));
                endless = new EndlessDirector(EndlessCatalog.Create(configProvider, levelId), endlessWorld);
            }
            SynchronizeLevelPause();
        }

        // 初始化 BattleFlowCoordinator，并建立关卡流程所需的初始状态。
        public BattleFlowCoordinator(
            BattleFlowStateMachine stateMachine,
            LevelRunner levelRunner)
        {
            flow = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));
            level = levelRunner ?? throw new ArgumentNullException(nameof(levelRunner));
            mode = LevelMode.Timeline;
            SynchronizeLevelPause();
        }

        public BattleFlowStateMachine Flow => flow;

        public LevelRunner Level => level;

        /// <summary>获取当前关卡调度模式。</summary>
        public LevelMode Mode => mode;

        /// <summary>无尽模式下公开只读导演器；时间轴模式返回null。</summary>
        public EndlessDirector Endless => endless;

        /// <summary>统一暴露实际关卡玩法时钟，避免生产入口依赖某一种调度器。</summary>
        public double ElapsedSeconds => mode == LevelMode.Endless ? endless.ElapsedSeconds : level.ElapsedSeconds;

        // 推进 Advance 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        public BattleFlowAdvanceReport Advance(
            double unscaledDeltaSeconds,
            bool playerDied = false)
        {
            BattleTimeSlice time = flow.Advance(unscaledDeltaSeconds);
            LevelAdvanceReport levelReport = new LevelAdvanceReport(NoLevelEvents);
            // 检查关卡条件或生命周期边界，避免流程进入不一致状态。
            if (IsGameplayActive(flow.State))
            {
                SetRuntimePaused(false);
                levelReport = mode == LevelMode.Endless
                    ? endless.Advance(time.GameplayDeltaSeconds)
                    : level.Advance(time.GameplayDeltaSeconds);
            }

            bool settled = flow.ResolveOutcome(new BattleOutcomeFacts(
                playerDied,
                mode == LevelMode.Timeline && level.State == LevelRunnerState.Completed,
                mode == LevelMode.Timeline && level.DurationLimitReached));
            SynchronizeLevelPause();
            return new BattleFlowAdvanceReport(
                time,
                levelReport,
                settled,
                flow.State);
        }

        // 处理 ConfirmPlayerAction 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        public bool ConfirmPlayerAction()
        {
            return flow.State == BattleFlowState.Playing &&
                   mode == LevelMode.Timeline &&
                   level.ConfirmPlayerAction();
        }

        // 处理 NotifyEnemyDefeated 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        public bool NotifyEnemyDefeated(long entityId)
        {
            return IsGameplayActive(flow.State) &&
                   (mode == LevelMode.Endless
                       ? endless.NotifyEnemyDefeated(entityId)
                       : level.NotifyEnemyDefeated(entityId));
        }

        /// <summary>转发自然消失/危险反噬回收，不写入击杀或 Boss 击败事实。</summary>
        public bool NotifyEnemyRemoved(long entityId)
        {
            return IsGameplayActive(flow.State) &&
                   (mode == LevelMode.Endless
                       ? endless.NotifyEnemyRemoved(entityId)
                       : level.NotifyEnemyRemoved(entityId));
        }

        // 设置 SetPlayerPaused 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        public bool SetPlayerPaused(bool paused)
        {
            bool changed = flow.SetPlayerPaused(paused);
            SynchronizeLevelPause();
            return changed;
        }

        // 设置 SetApplicationFocus 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        public bool SetApplicationFocus(bool hasFocus)
        {
            bool changed = flow.SetApplicationFocus(hasFocus);
            SynchronizeLevelPause();
            return changed;
        }

        // 设置 SetApplicationPaused 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        public bool SetApplicationPaused(bool paused)
        {
            bool changed = flow.SetApplicationPaused(paused);
            SynchronizeLevelPause();
            return changed;
        }

        // 应用 ApplyGameplayScale 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        public void ApplyGameplayScale(double scale, double durationSeconds)
        {
            flow.Time.ApplyGameplayScale(scale, durationSeconds);
        }

        // 处理 SynchronizeLevelPause 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        private void SynchronizeLevelPause()
        {
            SetRuntimePaused(!IsGameplayActive(flow.State));
        }

        private void SetRuntimePaused(bool paused)
        {
            if (mode == LevelMode.Endless)
                endless.SetPaused(paused);
            else
                level.SetPaused(paused);
        }

        // 判断是否 IsGameplayActive 对应的关卡逻辑，并保持时间线、进度与结算状态一致。
        private static bool IsGameplayActive(BattleFlowState state)
        {
            return state == BattleFlowState.Playing;
        }
    }
}

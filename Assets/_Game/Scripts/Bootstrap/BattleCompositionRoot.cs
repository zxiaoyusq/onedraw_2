using System;
using System.Collections.Generic;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Presentation;
using OneStrokeDemon.Skills;
using UnityEngine;

namespace OneStrokeDemon.Bootstrap
{
    [DisallowMultipleComponent]
    // 定义 BattleCompositionRoot 的入口装配契约，集中管理场景、服务与战斗会话所有权。
    public sealed class BattleCompositionRoot : MonoBehaviour
    {
        private ResultService results;
        private BattleResultNavigation navigation;
        private SceneFlowService sceneFlow;

        public ProductionBattleSession CurrentSession =>
            navigation?.Current as ProductionBattleSession;

        public uint SessionGeneration => navigation?.Generation ?? 0U;

        // 启动 Start 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void Start()
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!GameplayConfigRuntime.IsReady ||
                !AssetRegistryRuntime.IsReady ||
                !PointerInputRuntime.IsReady)
            {
                return;
            }

            IConfigProvider config = GameplayConfigRuntime.Current;
            results = new ResultService(config, new PlayerPrefsProgressSaveStore());
            sceneFlow = new SceneFlowService();
            string levelId = ResolveInitialLevel(config, results.Current);
            var factory = new ProductionBattleSessionFactory(
                config,
                AssetRegistryRuntime.Current,
                results,
                transform,
                Restart,
                GoNext,
                ReturnToMainMenu);
            navigation = new BattleResultNavigation(factory, levelId);
        }

        // 响应 OnDestroy 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnDestroy()
        {
            navigation?.Dispose();
            navigation = null;
        }

        // 响应 OnApplicationFocus 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnApplicationFocus(bool hasFocus)
        {
            CurrentSession?.SetApplicationFocus(hasFocus);
        }

        // 响应 OnApplicationPause 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnApplicationPause(bool paused)
        {
            CurrentSession?.SetApplicationPaused(paused);
        }

        // 处理 Restart 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void Restart()
        {
            navigation.Restart();
        }

        // 处理 GoNext 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void GoNext()
        {
            ProductionBattleSession current = CurrentSession;
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (current?.Receipt != null && current.Receipt.CanGoNext)
            {
                navigation.GoNext(current.Receipt);
            }
        }

        // 处理 ReturnToMainMenu 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void ReturnToMainMenu()
        {
            BattleLaunchContext.Clear();
            sceneFlow.LoadMainMenu();
        }

        // 处理 ResolveInitialLevel 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static string ResolveInitialLevel(
            IConfigProvider config,
            ProgressSnapshot progress)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (BattleLaunchContext.HasSelection)
            {
                string selected = config.GetLevel(
                    BattleLaunchContext.SelectedLevelId).LevelId;
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (progress.IsLevelUnlocked(selected))
                {
                    return selected;
                }
            }

            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            for (int index = 0; index < config.GetLevels().Count; index++)
            {
                LevelConfig level = config.GetLevels()[index];
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (progress.IsLevelUnlocked(level.LevelId))
                {
                    return level.LevelId;
                }
            }

            throw new InvalidOperationException(
                "Configured progress must expose at least one playable root level.");
        }
    }

    // 定义 ProductionBattleSessionFactory 的入口装配契约，集中管理场景、服务与战斗会话所有权。
    internal sealed class ProductionBattleSessionFactory : IBattleSessionFactory
    {
        private readonly IConfigProvider config;
        private readonly IAssetRegistry assets;
        private readonly ResultService results;
        private readonly Transform parent;
        private readonly Action restart;
        private readonly Action goNext;
        private readonly Action mainMenu;

        // 初始化 ProductionBattleSessionFactory，并建立生产入口或战斗会话的依赖关系。
        public ProductionBattleSessionFactory(
            IConfigProvider configProvider,
            IAssetRegistry assetRegistry,
            ResultService resultService,
            Transform configuredParent,
            Action restartAction,
            Action goNextAction,
            Action mainMenuAction)
        {
            config = configProvider;
            assets = assetRegistry;
            results = resultService;
            parent = configuredParent;
            restart = restartAction;
            goNext = goNextAction;
            mainMenu = mainMenuAction;
        }

        // 创建 Create 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public IBattleSession Create(string levelId)
        {
            return new ProductionBattleSession(
                config,
                assets,
                results,
                levelId,
                parent,
                restart,
                goNext,
                mainMenu);
        }
    }

    // 定义 ProductionBattleSession 的入口装配契约，集中管理场景、服务与战斗会话所有权。
    public sealed class ProductionBattleSession : IBattleSession, IBattleHudCommandSink
    {
        private const int PlayerFeedbackTargetId = -1;

        private readonly IConfigProvider config;
        private readonly IAssetRegistry assets;
        private readonly ResultService results;
        private readonly Action restart;
        private readonly Action goNext;
        private readonly Action mainMenu;
        private readonly GameObject root;
        private readonly Transform referenceRoot;
        private readonly Camera battleCamera;
        private readonly PlayerCombatController player;
        private readonly ProductionBattleWorld world;
        private readonly BattleFlowCoordinator battle;
        private readonly TutorialLevelCoordinator tutorial;
        private readonly BossLevelCoordinator boss;
        private readonly ComboService combo;
        private readonly ScoreService score;
        private readonly SkillService skills;
        private readonly StrokeInputCollector strokeCollector;
        private readonly MultiTouchGestureCollector multiTouchCollector;
        private readonly StrokeTrailPool trailPool;
        private readonly Material trailMaterial;
        private readonly StrokeRuleConfig chargedStrokeRule;
        private readonly GestureClassifier normalGestureClassifier;
        private readonly PersistentFieldRuntime persistentFields;
        private readonly StrokeHitResolver resolver;
        private readonly LiveStrokeGate liveBlade;
        private readonly LiveStrokeGate liveBrush;
        private readonly InkTrailView inkView;
        private GestureMatchResult brushGesture;
        private float brushExtraMultiplier;
        private Vector2 brushLastPoint;
        private readonly StrokeRuleConfig normalStrokeRule;
        private readonly double touchJoinWindow;
        private GestureMatchResult liveGesture;
        private string strokeStanceId;
        private float liveExtraMultiplier;
        private StrokeData deferredBladeCompletion;
        private readonly HitRecord[] hits;
        private readonly SystemRandomSource random = new SystemRandomSource();
        private readonly BattleHudStateBinding hudBinding;
        private readonly BattleHudRuntime hud;
        private readonly GestureCooldownHudRuntime gestureCooldownHud;
        private readonly TutorialOverlayRuntime tutorialOverlay;
        private readonly CombatFeedbackRuntime feedbackRuntime;
        private readonly CombatFeedbackService feedback;
        private readonly PlayerConfig playerConfig;
        private readonly SpriteRenderer playerRenderer;
        private readonly Animator playerAnimator;
        private readonly SessionDriver driver;
        private readonly BattleBackgroundView backgroundView;
        private double lastBackgroundGameplayTimestamp;
        private ResultReceipt receipt;
        private long playerDamageTaken;
        private int reflectedProjectileCount;
        private int completedStrokeCount;
        private int lastResolvedHitCount;
        private bool disposed;

        // 初始化 ProductionBattleSession，并建立生产入口或战斗会话的依赖关系。
        public ProductionBattleSession(
            IConfigProvider configProvider,
            IAssetRegistry assetRegistry,
            ResultService resultService,
            string levelId,
            Transform parent,
            Action restartAction,
            Action goNextAction,
            Action mainMenuAction)
        {
            config = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
            assets = assetRegistry ?? throw new ArgumentNullException(nameof(assetRegistry));
            results = resultService ?? throw new ArgumentNullException(nameof(resultService));
            restart = restartAction ?? throw new ArgumentNullException(nameof(restartAction));
            goNext = goNextAction ?? throw new ArgumentNullException(nameof(goNextAction));
            mainMenu = mainMenuAction ?? throw new ArgumentNullException(nameof(mainMenuAction));
            LevelId = config.GetLevel(levelId).LevelId;
            root = new GameObject($"Production Battle Session {LevelId}");
            root.transform.SetParent(parent, false);
            battleCamera = Camera.main ??
                throw new InvalidOperationException("Battle scene requires a Main Camera.");
            referenceRoot = new GameObject("Reference Pixel World").transform;
            referenceRoot.SetParent(root.transform, false);
            ConfigureReferenceSpace(referenceRoot, battleCamera, config);
            backgroundView = CreateBackground(config.GetLevel(LevelId));

            playerConfig = config.GetPlayer(ConfigIds.Players.PlayerMoyan);
            GameObject playerObject = CreatePlayerVisual(playerConfig);
            playerRenderer = playerObject.GetComponentInChildren<SpriteRenderer>(true);
            if (playerRenderer == null || playerRenderer.sprite == null)
            {
                throw new InvalidOperationException(
                    $"Player asset '{playerConfig.AssetKey}' must expose a configured SpriteRenderer.");
            }

            playerAnimator = playerObject.GetComponent<Animator>();
            player = playerObject.AddComponent<PlayerCombatController>();
            player.Initialize(config, playerConfig.PlayerId);
            persistentFields = new PersistentFieldRuntime(config);
            world = new ProductionBattleWorld(
                config,
                assets,
                player,
                persistentFields,
                referenceRoot);

            LevelConfig level = config.GetLevel(LevelId);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!string.IsNullOrEmpty(level.BossEnemyId))
            {
                boss = new BossLevelCoordinator(
                    config,
                    LevelId,
                    player,
                    world);
                battle = boss.Battle;
            }
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            else if (!string.IsNullOrEmpty(level.TutorialId))
            {
                tutorial = new TutorialLevelCoordinator(
                    config,
                    LevelId,
                    world);
                battle = tutorial.Battle;
            }
            else
            {
                battle = new BattleFlowCoordinator(
                    config,
                    LevelId,
                    world);
            }

            combo = ComboService.FromConfig(config);
            score = new ScoreService();
            skills = new SkillService(config, player);
            world.Bind(battle, skills);
            world.EnemySpawned += OnEnemySpawned;
            world.EnemyReleased += OnEnemyReleased;
            world.EnemyDefeatedByProjectile += OnEnemyDefeatedByProjectile;
            world.EnemyDefeatedByField += OnEnemyDefeatedByField;
            world.EnemyDefeatedByInk += OnEnemyDefeatedByInk;
            world.InkStrokeConsumed += OnInkStrokeConsumed;
            world.EnemyExpiredNaturally += OnEnemyExpiredNaturally;
            world.BombTriggered += OnBombTriggered;
            world.SquareWallBlocked += OnSquareWallBlocked;
            world.AttackExecuted += OnAttackExecuted;

            StrokeRuleConfig sampling = config.GetStrokeRule(ConfigIds.StrokeRules.StrokeAny);
            chargedStrokeRule = config.GetStrokeRule(ConfigIds.StrokeRules.StrokeCharged);
            if (chargedStrokeRule.ChargeHoldSec <= 0f || chargedStrokeRule.HitRadiusRefPx <= 0L)
            {
                throw new InvalidOperationException(
                    "Charged stroke feedback requires positive chargeHoldSec and hitRadiusRefPx values.");
            }

            // 闭合形状只保留底层几何能力；生产单指战斗只把普通笔迹和蓄力作为攻击分类。
            normalGestureClassifier = new GestureClassifier(new[]
            {
                GestureRuleSetFactory.FromConfig(
                    config,
                    ConfigIds.StrokeRules.StrokeAny),
                GestureRuleSetFactory.FromConfig(
                    config,
                    ConfigIds.StrokeRules.StrokeCharged),
            });
            StrokeHitResolverSettings resolverSettings =
                StrokeHitSettingsFactory.CreateResolverSettings(config);
            resolver = new StrokeHitResolver(
                resolverSettings,
                new Physics2DStrokeHitQuery(
                    resolverSettings.QueryCapacity,
                    Physics2D.AllLayers,
                    includeTriggers: true,
                    referenceRoot));
            hits = new HitRecord[resolverSettings.MaximumUniqueTargets];
            normalStrokeRule = sampling;
            liveBlade = new LiveStrokeGate((int)sampling.MaxPointCount, resolverSettings.MaximumUniqueTargets);
            liveBrush = new LiveStrokeGate(world.Ink.Settings.Capacity + 1, resolverSettings.MaximumUniqueTargets);
            world.ProjectileReleased += liveBrush.ForgetReleasedTarget;
            foreach (MultiTouchGestureConfig rule in config.GetMultiTouchGestures())
                touchJoinWindow = Math.Max(touchJoinWindow, rule.JoinWindowSec);
            StrokeSamplingSettings strokeSamplingSettings =
                StrokeSamplingSettingsFactory.FromConfig(sampling);
            strokeCollector = new StrokeInputCollector(
                PointerInputRuntime.Current,
                strokeSamplingSettings);
            strokeCollector.StrokeStarted += OnStrokeStarted;
            strokeCollector.StrokePointAdded += OnStrokePointAdded;
            strokeCollector.StrokeHoldProgressed += OnStrokeHoldProgressed;
            strokeCollector.StrokeCompleted += OnStrokeCompleted;
            strokeCollector.StreamingStrokeEnded += OnStreamingStrokeEnded;
            strokeCollector.StrokeCanceled += OnStrokeCanceled;
            multiTouchCollector = new MultiTouchGestureCollector(
                PointerInputRuntime.Current,
                new MultiTouchGestureRecognizer(
                    MultiTouchGestureRuleSetFactory.FromConfig(config)),
                strokeSamplingSettings);
            multiTouchCollector.GestureMatched += OnMultiTouchGestureMatched;
            multiTouchCollector.TraceStarted += OnMultiTouchTraceStarted;
            multiTouchCollector.TracePointAdded += OnMultiTouchTracePointAdded;
            multiTouchCollector.TraceCanceled += OnMultiTouchTraceCanceled;
            trailMaterial = CreateTrailMaterial();
            var inkObject = new GameObject("Persistent Brush Ink");
            inkObject.transform.SetParent(referenceRoot, false);
            inkView = inkObject.AddComponent<InkTrailView>();
            inkView.Initialize(world.Ink, StrokeTrailSettingsFactory.CreateStyle(config,
                ConfigIds.Stances.StanceTalisman, ConfigIds.VfxCues.VfxSlash), trailMaterial);
            VfxCueConfig trailCue = config.GetVfxCue(ConfigIds.VfxCues.VfxSlash);
            GameObject trailViewPrefab = assets.GetPrefab(trailCue.AssetKey);
            IReadOnlyList<StrokeChargeVfxPrefab> chargeVfxPrefabs =
                CreateChargeVfxPrefabs(config, assets);
            var trailRoot = new GameObject("Stroke Trail Pool");
            trailRoot.transform.SetParent(root.transform, false);
            trailPool = trailRoot.AddComponent<StrokeTrailPool>();
            trailPool.Initialize(
                StrokeTrailSettingsFactory.CreatePoolSettings(
                    config,
                    ConfigIds.VfxCues.VfxSlash),
                trailMaterial,
                referenceRoot,
                trailViewPrefab,
                chargeVfxPrefabs);

            hudBinding = new BattleHudStateBinding(
                LevelId,
                player,
                combo,
                score,
                battle.Flow,
                results);
            hud = BattleHudRuntime.Create(
                config,
                hudBinding,
                this,
                BattleHudLanguage.ZhCN,
                root.transform);
            gestureCooldownHud = GestureCooldownHudRuntime.Create(
                config,
                skills,
                BattleHudLanguage.ZhCN,
                hud.View.SafeAreaRoot);
            gestureCooldownHud.Advance(0d);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (tutorial != null)
            {
                tutorialOverlay = TutorialOverlayRuntime.Create(
                    config,
                    tutorial,
                    results,
                    hud.View,
                    BattleHudLanguage.ZhCN);
            }

            feedbackRuntime = CombatFeedbackRuntime.Create(
                config,
                assets,
                battle.Flow.Time,
                battleCamera,
                referenceRoot);
            feedback = new CombatFeedbackService(feedbackRuntime.Settings, feedbackRuntime);
            feedbackRuntime.RegisterTarget(
                PlayerFeedbackTargetId,
                playerRenderer.transform,
                playerRenderer);
            player.CombatEventPublished += OnPlayerCombatEvent;

            driver = root.AddComponent<SessionDriver>();
            driver.Initialize(this);
        }

        public string LevelId { get; }

        public ResultReceipt Receipt => receipt;

        /// <summary>指示该会话是否已释放全部订阅、视图和对象池所有权。</summary>
        public bool IsDisposed => disposed;

        public int ActiveEnemyCount => world.ActiveCount;

        public int ActiveProjectileCount => world.PendingProjectileCount;

        // 获取 GetActiveProjectile 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public ProjectileController GetActiveProjectile(int index) =>
            world.GetActiveProjectile(index);

        public BattleFlowState FlowState => battle.Flow.State;

        /// <summary>公开当前关卡调度模式，供HUD、调试与生产验收区分时间轴和无尽模式。</summary>
        public LevelMode LevelMode => battle.Mode;

        /// <summary>无尽模式下返回导演器只读快照；时间轴模式返回默认值。</summary>
        public EndlessDirectorSnapshot EndlessSnapshot =>
            battle.Endless != null ? battle.Endless.Snapshot : default;

        public BattleHudView HudView => hud.View;

        public GestureCooldownHudRuntime GestureCooldownHud => gestureCooldownHud;

        public TutorialOverlayView TutorialView => tutorialOverlay?.View;

        public PlayerCombatController Player => player;

        public bool IsBossSession => boss != null;

        public double GameplayTimestamp =>
            battle.Flow.Time.Current.GameplayElapsedSeconds;

        public int CompletedStrokeCount => completedStrokeCount;

        public int LastResolvedHitCount => lastResolvedHitCount;

        /// <summary>获取当前活动的方形/圆形持续场域数量。</summary>
        public int ActivePersistentFieldCount => persistentFields.ActiveCount;

        /// <summary>获取当前会话复用的方墙生产表现。</summary>
        public SquareWallView SquareWallView => world.SquareWallView;

        /// <summary>获取当前会话复用的圆形伤害法阵表现。</summary>
        public CircleDamageFieldView CircleDamageFieldView => world.CircleDamageFieldView;

        /// <summary>读取技能服务的只读冷却投影，供生产输入和HUD验收复用同一真相源。</summary>
        public SkillCooldownSnapshot GetSkillCooldown(string skillId) =>
            skills.GetCooldownSnapshot(skillId, GameplayTimestamp);

        /// <summary>读取生产投射物池计数，验证墙拦截和重开没有遗留活动租约。</summary>
        public PoolServiceSnapshot ProjectilePoolSnapshot => world.ProjectilePoolSnapshot;

        /// <summary>读取生产敌人池计数，验证会话重开前后没有跨世代活动租约。</summary>
        public PoolServiceSnapshot EnemyPoolSnapshot => world.EnemyPoolSnapshot;
        /// <summary>调试与验收读取实际有界墨段数量，不能通过此入口注入伤害。</summary>
        public int ActiveInkSegmentCount => world.Ink.Count;
        public InkTrailView InkView => inkView;

        /// <summary>读取生产战斗中指定笔势类型的持续场域快照。</summary>
        public bool TryGetPersistentField(
            GestureType gestureType,
            out PersistentFieldSnapshot snapshot) =>
            persistentFields.TryGetActive(gestureType, out snapshot);

        /// <summary>读取活动敌人的特殊行为状态，供 HUD、调试与生产验收复用运行时真相。</summary>
        public bool TryGetEnemyBehavior(long entityId, out EnemyBehaviorSnapshot snapshot) =>
            world.TryGetEnemyBehavior(entityId, out snapshot);

        // 处理 Advance 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void Advance(float unscaledDeltaSeconds)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (disposed)
            {
                return;
            }

            BattleFlowAdvanceReport report;
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (boss != null)
            {
                report = boss.Advance(unscaledDeltaSeconds);
            }
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            else if (tutorial != null)
            {
                report = tutorial.Advance(unscaledDeltaSeconds, player.Current.IsDead);
            }
            else
            {
                report = battle.Advance(unscaledDeltaSeconds, player.Current.IsDead);
            }

            double gameplayTimestamp = report.Time.Current.GameplayElapsedSeconds;
            float gameplayDeltaSeconds = (float)(gameplayTimestamp - lastBackgroundGameplayTimestamp);
            backgroundView.Advance(gameplayDeltaSeconds);
            world.AdvancePersistentFields(gameplayDeltaSeconds, gameplayTimestamp);
            persistentFields.Advance(gameplayDeltaSeconds);
            world.SynchronizePersistentFields(gameplayTimestamp);
            lastBackgroundGameplayTimestamp = gameplayTimestamp;
            if (report.State == BattleFlowState.Playing)
            {
                strokeCollector.Advance(Time.unscaledTimeAsDouble);
                ResolveLiveBlade(Time.unscaledTimeAsDouble, released: false);
                ResolveLiveBrush(Time.unscaledTimeAsDouble, released: false);
                world.AdvanceInk(gameplayTimestamp);
                if (deferredBladeCompletion != null && !liveBlade.IsInJoinWindow(Time.unscaledTimeAsDouble))
                {
                    StrokeData completed = deferredBladeCompletion;
                    deferredBladeCompletion = null;
                    CompleteBlade(completed);
                }
            }

            combo.AdvanceTime(gameplayTimestamp);
            inkView.Synchronize();
            gestureCooldownHud.Advance(gameplayTimestamp);
            world.Advance(battle.ElapsedSeconds, gameplayTimestamp);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (boss != null)
            {
                world.AdvanceBoss(boss.BossPhases);
            }

            PublishRecurringTutorialEvents();
            feedbackRuntime.Advance(unscaledDeltaSeconds);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (report.SettledThisAdvance && receipt == null)
            {
                CancelBrushInput();
                world.Ink.Clear();
                inkView.Synchronize();
                persistentFields.Restart();
                world.SynchronizePersistentFields(gameplayTimestamp);
                // 结算层接管交互后隐藏三形CD卡，避免遮挡底部的返回菜单按钮。
                gestureCooldownHud.Root.gameObject.SetActive(false);
                Settle(report.State);
            }
        }

        // 设置 SetPlayerPaused 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void SetPlayerPaused(bool paused)
        {
            battle.SetPlayerPaused(paused);
            if (paused) liveBlade.Stop();
            if (paused) CancelBrushInput();
        }

        // 处理 SwitchStance 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void SwitchStance()
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (battle.Flow.State != BattleFlowState.Playing || player.Current.IsDead)
            {
                return;
            }

            string next = string.Equals(
                player.Current.StanceId,
                ConfigIds.Stances.StanceBlade,
                StringComparison.Ordinal)
                ? ConfigIds.Stances.StanceTalisman
                : ConfigIds.Stances.StanceBlade;
            double timestamp = battle.Flow.Time.Current.GameplayElapsedSeconds;
            StanceSwitchResult switched = player.TrySwitchStance(next, timestamp);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!switched.DidSwitch)
            {
                return;
            }

            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!string.IsNullOrEmpty(switched.OnSwitchEffectGroupId))
            {
                skills.ExecuteEffectGroup(
                    switched.OnSwitchEffectGroupId,
                    switched.Current.StanceId,
                    new SkillEffectContext(world, timestamp));
            }

            NotifyTutorial(TutorialEventType.StanceChanged);
        }

        // 处理 Restart 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void Restart()
        {
            restart();
        }

        // 处理 GoNext 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void GoNext()
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (receipt != null && receipt.CanGoNext)
            {
                goNext();
            }
        }

        // 处理 ReturnToMainMenu 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void ReturnToMainMenu()
        {
            mainMenu();
        }

        // 设置 SetApplicationFocus 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void SetApplicationFocus(bool hasFocus)
        {
            battle.SetApplicationFocus(hasFocus);
            if (!hasFocus) liveBlade.Stop();
            if (!hasFocus) CancelBrushInput();
        }

        // 设置 SetApplicationPaused 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void SetApplicationPaused(bool paused)
        {
            battle.SetApplicationPaused(paused);
            if (paused) liveBlade.Stop();
            if (paused) CancelBrushInput();
        }

        // 释放 Dispose 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void Dispose()
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (disposed)
            {
                return;
            }

            disposed = true;
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (driver != null)
            {
                driver.Detach();
            }

            player.CombatEventPublished -= OnPlayerCombatEvent;
            world.EnemySpawned -= OnEnemySpawned;
            world.EnemyReleased -= OnEnemyReleased;
            world.ProjectileReleased -= liveBrush.ForgetReleasedTarget;
            world.EnemyDefeatedByProjectile -= OnEnemyDefeatedByProjectile;
            world.EnemyDefeatedByField -= OnEnemyDefeatedByField;
            world.EnemyDefeatedByInk -= OnEnemyDefeatedByInk;
            world.InkStrokeConsumed -= OnInkStrokeConsumed;
            world.EnemyExpiredNaturally -= OnEnemyExpiredNaturally;
            world.BombTriggered -= OnBombTriggered;
            world.SquareWallBlocked -= OnSquareWallBlocked;
            world.AttackExecuted -= OnAttackExecuted;
            strokeCollector.StrokeStarted -= OnStrokeStarted;
            strokeCollector.StrokePointAdded -= OnStrokePointAdded;
            strokeCollector.StrokeHoldProgressed -= OnStrokeHoldProgressed;
            strokeCollector.StrokeCompleted -= OnStrokeCompleted;
            strokeCollector.StreamingStrokeEnded -= OnStreamingStrokeEnded;
            strokeCollector.StrokeCanceled -= OnStrokeCanceled;
            strokeCollector.Dispose();
            multiTouchCollector.GestureMatched -= OnMultiTouchGestureMatched;
            multiTouchCollector.TraceStarted -= OnMultiTouchTraceStarted;
            multiTouchCollector.TracePointAdded -= OnMultiTouchTracePointAdded;
            multiTouchCollector.TraceCanceled -= OnMultiTouchTraceCanceled;
            multiTouchCollector.Dispose();
            trailPool.Clear();
            tutorialOverlay?.Dispose();
            gestureCooldownHud.Dispose();
            hud?.Dispose();
            hudBinding.Dispose();
            feedbackRuntime.Dispose();
            persistentFields.Dispose();
            boss?.Dispose();
            world.Dispose();
            Destroy(root);
            Destroy(trailMaterial);
        }

        // 响应 OnStrokeCompleted 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnStrokeCompleted(StrokeData stroke)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (disposed || battle.Flow.State != BattleFlowState.Playing)
            {
                trailPool.CancelPreview(stroke.StrokeId);
                return;
            }

            completedStrokeCount += 1;
            // 刀的已提交伤害不可在抬手后重放；最终轨迹也保留同一采样点，不再用RDP改写。
            if (liveBlade.StrokeId == stroke.StrokeId)
            {
                if (stroke.CompletionReason != StrokeCompletionReason.PointerEnded &&
                    liveBlade.IsInJoinWindow(stroke.EndedAt) && !liveBlade.IsStopped)
                    deferredBladeCompletion = stroke;
                else CompleteBlade(stroke);
                return;
            }
            lastResolvedHitCount = 0;

            StrokeRuleConfig sampling = config.GetStrokeRule(ConfigIds.StrokeRules.StrokeAny);
            StrokeGeometryData geometry = StrokeGeometry.Process(
                stroke,
                StrokeGeometrySettingsFactory.FromConfig(sampling));
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (geometry.PointCount >= 2)
            {
                trailPool.CompletePreview(
                    StrokeTrailPath.FromGeometry(geometry),
                    StrokeTrailSettingsFactory.CreateStyle(
                        config,
                        player.Current.StanceId,
                        ConfigIds.VfxCues.VfxSlash));
            }
            else
            {
                trailPool.CancelPreview(stroke.StrokeId);
            }
            GestureMatchResult gesture = normalGestureClassifier.Classify(geometry);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!gesture.IsMatch)
            {
                return;
            }

            // 攻击动画只消费已确认的普通有效笔势，不通过动画事件驱动命中或伤害。
            if (playerAnimator != null)
            {
                playerAnimator.SetTrigger(T694PlayerAnimationContract.AttackTriggerHash);
            }

            NotifyTutorial(
                TutorialEventType.ValidStroke,
                1L,
                ToTutorialGesture(gesture.GestureType));

            Physics2D.SyncTransforms();
            StrokeHitRule hitRule = StrokeHitSettingsFactory.CreateRule(
                config.GetStrokeRule(gesture.RuleId));
            int count = resolver.Resolve(geometry, gesture, hitRule, hits);
            lastResolvedHitCount = count;
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (count > 0)
            {
                NotifyTutorial(
                    TutorialEventType.StrokeHitCount,
                    count,
                    ToTutorialGesture(gesture.GestureType));
            }

            world.ClearStrokeSelection();
            double gameplayTimestamp = battle.Flow.Time.Current.GameplayElapsedSeconds;
            // 炸弹优先于普通伤害和形状技能结算；一笔只要碰到炸弹就立即反噬并终止整笔。
            for (int index = 0; index < count; index++)
            {
                HitRecord hit = hits[index];
                if (!(hit.Target is ProjectileHitTarget) &&
                    world.TryTriggerBombByStroke(hit.TargetId, gameplayTimestamp))
                {
                    return;
                }
            }

            float extraMultiplier = world.ConsumeNextStrokeDamageMultiplier();
            ApplyStrokeHits(count, gesture, gameplayTimestamp, player.Current.StanceId,
                extraMultiplier, realtimeBlade: false);
            ResolveMatchedGestureSkill(stroke, gesture, gameplayTimestamp);
        }

        /// <summary>正常抬手或自动截断后仲裁到期，只完成一次表现与教程，不重新查询旧路径。</summary>
        private void CompleteBlade(StrokeData stroke)
        {
            ResolveLiveBlade(Math.Max(stroke.EndedAt, Time.unscaledTimeAsDouble),
                released: stroke.CompletionReason == StrokeCompletionReason.PointerEnded);
            if (stroke.PointCount >= 2)
                trailPool.CompletePreview(new StrokeTrailPath(stroke.StrokeId, stroke.Points),
                    StrokeTrailSettingsFactory.CreateStyle(config, strokeStanceId, ConfigIds.VfxCues.VfxSlash));
            else trailPool.CancelPreview(stroke.StrokeId);
            if (liveGesture != null)
            {
                if (liveBlade.HitCount > 0)
                    NotifyTutorial(TutorialEventType.StrokeHitCount, liveBlade.HitCount,
                        ToTutorialGesture(liveGesture.GestureType));
                if (!liveBlade.IsStopped) ResolveMatchedGestureSkill(stroke, liveGesture, GameplayTimestamp);
            }
            liveBlade.Reset();
            liveGesture = null;
        }

        /// <summary>两种结算入口共用伤害、投射物、连斩和教程链；刀按实际接触顺序截断炸弹之后的伤害。</summary>
        private void ApplyStrokeHits(int count, GestureMatchResult gesture, double gameplayTimestamp,
            string stanceId, float extraMultiplier, bool realtimeBlade, bool brush = false)
        {
            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            for (int index = 0; index < count; index++)
            {
                HitRecord hit = hits[index];
                if (realtimeBlade || brush)
                {
                    LiveStrokeGate gate = brush ? liveBrush : liveBlade;
                    if (!gate.TryHit(hit.TargetId)) continue;
                    lastResolvedHitCount = gate.HitCount;
                    if (!(hit.Target is ProjectileHitTarget) &&
                        world.TryTriggerBombByStroke(hit.TargetId, gameplayTimestamp))
                    {
                        gate.Stop();
                        if (brush) world.Ink.RemoveStroke(hit.StrokeId);
                        return;
                    }
                }
                // 投射物必须由真实笔迹路径命中；规则决定切断、反弹、架势不符或不可切断。
                if (hit.Target is ProjectileHitTarget)
                {
                    if (world.TryResolveProjectileStroke(
                            hit,
                            stanceId,
                            out ProjectileStrokeResult projectileResult) &&
                        (projectileResult.Outcome == ProjectileStrokeOutcome.Cut ||
                         projectileResult.Outcome == ProjectileStrokeOutcome.Reflected))
                    {
                        reflectedProjectileCount += 1;
                        NotifyTutorial(TutorialEventType.ProjectileCut);
                    }

                    continue;
                }

                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (!world.TryGetByHitTarget(
                        hit.TargetId,
                        out long entityId,
                        out EnemyController enemy) ||
                    !enemy.IsAlive)
                {
                    continue;
                }

                world.MarkStrokeTarget(hit.TargetId, insideGesture: true);
                ComboSnapshot comboState = combo.RegisterHit(gameplayTimestamp);
                DamageRuleSet rules = DamageRuleSetFactory.CreateForEnemy(
                    config,
                    stanceId,
                    enemy.Definition.EnemyId);
                var context = new DamageContext(
                    hit.StrokeId,
                    hit.TargetId,
                    hit.GestureType,
                    stanceId,
                    hit.IsWeakpoint,
                    comboState.Count,
                    gameplayTimestamp);
                DamageResult damage = DamageCalculator.Calculate(context, rules, random);
                EnemyHitResolution applied = enemy.ApplyStrokeDamage(
                    damage,
                    hit.GestureType.ToString(),
                    Math.Max(Time.timeAsDouble, enemy.State.LastTimestamp),
                    $"stroke:{hit.StrokeId}");
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (extraMultiplier > 1f && enemy.IsAlive)
                {
                    long extraDamage = checked((long)Math.Round(
                        damage.Damage * (extraMultiplier - 1f),
                        MidpointRounding.AwayFromZero));
                    enemy.ApplyDamage(
                        extraDamage,
                        $"stroke_multiplier:{hit.StrokeId}",
                        Math.Max(Time.timeAsDouble, enemy.State.LastTimestamp));
                }

                score.Record(damage);
                player.GainEnergy(damage, gameplayTimestamp);
                feedback.HandleEnemyHit(
                    damage,
                    applied,
                    $"stroke:{hit.StrokeId}",
                    gameplayTimestamp, realtimeBlade, brush);
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (hit.IsWeakpoint)
                {
                    NotifyTutorial(TutorialEventType.WeakpointHit);
                }

                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (applied.Damage.ArmorBroken)
                {
                    NotifyTutorial(TutorialEventType.ArmorBroken);
                }

                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (!enemy.IsAlive)
                {
                    CompleteEnemyDefeat(entityId, realtimeBlade, brush);
                }
            }
        }

        /// <summary>仲裁结束后消费新增刀段；伤害独立于时间缩放，静止刀光不反复查询敌人。</summary>
        private void ResolveLiveBlade(double timestamp, bool released)
        {
            if (disposed || battle.Flow.State != BattleFlowState.Playing) return;
            bool charged = liveBlade.InitialHoldSeconds >= chargedStrokeRule.ChargeHoldSec;
            StrokeRuleConfig rule = charged ? chargedStrokeRule : normalStrokeRule;
            if (!liveBlade.CanResolve(timestamp, rule.MinLengthRefPx, released)) return;
            if (liveGesture == null)
            {
                liveGesture = GestureMatchResult.DirectStroke(liveBlade.StrokeId, rule.RuleId,
                    charged, liveBlade.Length, liveBlade.InitialHoldSeconds);
                liveExtraMultiplier = world.ConsumeNextStrokeDamageMultiplier();
                world.ClearStrokeSelection();
                if (playerAnimator != null) playerAnimator.SetTrigger(T694PlayerAnimationContract.AttackTriggerHash);
                feedbackRuntime.PlayBladeSwing();
                NotifyTutorial(TutorialEventType.ValidStroke, 1L, ToTutorialGesture(liveGesture.GestureType));
            }
            Physics2D.SyncTransforms();
            int count = resolver.ResolveSegments(liveBlade.Points, liveBlade.NextSegment,
                liveBlade.Points.Count - 1, liveGesture, StrokeHitSettingsFactory.CreateRule(rule),
                timestamp, hits);
            liveBlade.ConsumeSegments();
            ApplyStrokeHits(count, liveGesture, GameplayTimestamp, strokeStanceId,
                liveExtraMultiplier, realtimeBlade: true);
        }

        /// <summary>连续笔保留蓄力/弱点/切弹；留墨另走低频伤害，不重播直接奖励。</summary>
        private void ResolveLiveBrush(double timestamp, bool released)
        {
            if (disposed || battle.Flow.State != BattleFlowState.Playing) return;
            bool charged = liveBrush.InitialHoldSeconds >= chargedStrokeRule.ChargeHoldSec;
            StrokeRuleConfig rule = charged ? chargedStrokeRule : normalStrokeRule;
            if (!liveBrush.CanResolve(timestamp, rule.MinLengthRefPx, released)) return;
            if (brushGesture == null)
            {
                brushGesture = GestureMatchResult.DirectStroke(liveBrush.StrokeId, rule.RuleId,
                    charged, liveBrush.Length, liveBrush.InitialHoldSeconds);
                brushExtraMultiplier = world.ConsumeNextStrokeDamageMultiplier();
                world.ClearStrokeSelection();
                if (playerAnimator != null) playerAnimator.SetTrigger(T694PlayerAnimationContract.AttackTriggerHash);
                NotifyTutorial(TutorialEventType.ValidStroke, 1L, ToTutorialGesture(brushGesture.GestureType));
            }
            world.Ink.Commit(liveBrush.StrokeId);
            Physics2D.SyncTransforms();
            int count = resolver.ResolveSegments(liveBrush.Points, liveBrush.NextSegment,
                liveBrush.Points.Count - 1, brushGesture, StrokeHitSettingsFactory.CreateRule(rule), timestamp, hits);
            liveBrush.ConsumeSegments();
            ApplyStrokeHits(count, brushGesture, GameplayTimestamp, strokeStanceId, brushExtraMultiplier,
                realtimeBlade: false, brush: true);
            liveBrush.DiscardConsumedPoints();
        }

        private void OnStreamingStrokeEnded(ulong strokeId)
        {
            completedStrokeCount++;
            ResolveLiveBrush(Time.unscaledTimeAsDouble, released: true);
            if (brushGesture != null && !liveBrush.IsStopped && liveBrush.HitCount > 0)
                NotifyTutorial(TutorialEventType.StrokeHitCount, liveBrush.HitCount, ToTutorialGesture(brushGesture.GestureType));
            world.Ink.CancelPending(strokeId);
            trailPool.CancelPreview(strokeId);
            liveBrush.Reset(); brushGesture = null;
            inkView.Synchronize();
        }

        private void CancelBrushInput()
        {
            world.Ink.CancelPending(liveBrush.StrokeId);
            trailPool.CancelPreview(liveBrush.StrokeId);
            liveBrush.Stop();
        }
        private void OnInkStrokeConsumed(ulong strokeId)
        {
            if (liveBrush.StrokeId == strokeId) liveBrush.Stop();
        }

        /// <summary>按命中规则配置的技能ID触发效果，使形状识别层不直接依赖具体减速或伤害实现。</summary>
        private void ResolveMatchedGestureSkill(
            StrokeData stroke,
            GestureMatchResult gesture,
            double gameplayTimestamp)
        {
            StrokeRuleConfig rule = config.GetStrokeRule(gesture.RuleId);
            if (string.IsNullOrEmpty(rule.OnMatchSkillId))
            {
                return;
            }

            bool hasSpatialContext = false;
            if (gesture.SpatialResult.IsValid)
            {
                world.SetPendingGestureSpatialResult(gesture.SpatialResult);
                hasSpatialContext = true;
            }

            try
            {
                // SkillService统一使用玩法时钟维护冷却；生产目标适配器负责转换为角色状态机时钟。
                SkillActivationResult activation = skills.TryActivate(
                    new SkillActivationRequest(
                        rule.OnMatchSkillId,
                        SkillTriggerTypes.Gesture,
                        gesture.GestureType.ToString(),
                        gesture.IsMatch,
                        stroke.Duration,
                        gameplayTimestamp),
                    new SkillEffectContext(world, gameplayTimestamp));
                gestureCooldownHud.NotifyActivation(activation, gameplayTimestamp);
                if (activation.Succeeded)
                {
                    NotifyTutorial(
                        TutorialEventType.SkillActivated,
                        1L,
                        ToTutorialGesture(gesture.GestureType));
                }
            }
            finally
            {
                if (hasSpatialContext)
                {
                    world.ClearPendingGestureSpatialResult();
                }
            }
        }

        /// <summary>把配置匹配的多指结果映射到稳定技能，并在同步效果链期间提供同一滑动空间结果。</summary>
        private void OnMultiTouchGestureMatched(MultiTouchGestureMatchResult match)
        {
            if (disposed || match == null)
            {
                return;
            }

            if (battle.Flow.State != BattleFlowState.Playing)
            {
                if (match.TraceId != 0UL)
                {
                    trailPool.CancelPreview(match.TraceId);
                }

                return;
            }

            if ((match.Direction == MultiTouchGestureDirection.Down ||
                 match.Direction == MultiTouchGestureDirection.Up) &&
                match.TraceId != 0UL)
            {
                trailPool.CompletePreview(
                    new StrokeTrailPath(match.TraceId, match.RepresentativePath),
                    CreateCurrentTrailStyle());
            }
            else if (match.TraceId != 0UL)
            {
                trailPool.CancelPreview(match.TraceId);
            }

            MultiTouchGestureConfig gesture = config.GetMultiTouchGesture(match.GestureId);
            SkillConfig skill = config.GetSkill(gesture.SkillId);
            GestureType skillGestureType = ParseSkillGestureType(skill);
            GestureSpatialResult spatial = GestureSpatialResult.FromMultiTouchGesture(
                match,
                skillGestureType);
            double gameplayTimestamp = battle.Flow.Time.Current.GameplayElapsedSeconds;
            world.SetPendingGestureSpatialResult(spatial);
            try
            {
                SkillActivationResult activation = skills.TryActivate(
                    new SkillActivationRequest(
                        skill.SkillId,
                        SkillTriggerTypes.Gesture,
                        skill.GestureType,
                        gestureIsValid: true,
                        match.DurationSeconds,
                        gameplayTimestamp),
                    new SkillEffectContext(world, gameplayTimestamp));
                gestureCooldownHud.NotifyActivation(activation, gameplayTimestamp);
                if (!activation.Succeeded)
                {
                    return;
                }

                world.NotifyMultiTouchSkillActivated(skill.SkillId, gameplayTimestamp);
                NotifyTutorial(
                    TutorialEventType.SkillActivated,
                    1L,
                    TutorialProtocol.FromMultiTouch(match.FingerCount, match.Direction.ToString()));
            }
            finally
            {
                world.ClearPendingGestureSpatialResult();
            }
        }

        /// <summary>把双指中点初始点集装配为唯一实时轨迹；每根手指不会各占一个轨迹实例。</summary>
        private void OnMultiTouchTraceStarted(
            ulong traceId,
            IReadOnlyList<Vector2> initialPoints)
        {
            if (disposed || battle.Flow.State != BattleFlowState.Playing ||
                traceId == 0UL || initialPoints == null || initialPoints.Count < 2)
            {
                return;
            }

            trailPool.BeginPreview(traceId, initialPoints[0], CreateCurrentTrailStyle());
            for (int index = 1; index < initialPoints.Count; index += 1)
            {
                trailPool.TryAppendPreviewPoint(traceId, initialPoints[index]);
            }
        }

        private void OnMultiTouchTracePointAdded(ulong traceId, Vector2 point)
        {
            if (!disposed)
            {
                trailPool.TryAppendPreviewPoint(traceId, point);
            }
        }

        private void OnMultiTouchTraceCanceled(ulong traceId)
        {
            if (!disposed)
            {
                trailPool.CancelPreview(traceId);
            }
        }

        private StrokeTrailStyle CreateCurrentTrailStyle()
        {
            return StrokeTrailSettingsFactory.CreateStyle(
                config,
                ConfigIds.Stances.StanceTalisman,
                ConfigIds.VfxCues.VfxSlash);
        }

        private static GestureType ParseSkillGestureType(SkillConfig skill)
        {
            switch (skill.GestureType)
            {
                case "Triangle":
                    return GestureType.Triangle;
                case "Square":
                    return GestureType.Square;
                case "Circle":
                    return GestureType.Circle;
                default:
                    throw new InvalidOperationException(
                        $"Multi-touch skill '{skill.SkillId}' has unsupported gestureType '{skill.GestureType}'.");
            }
        }

        // 响应 OnStrokeStarted 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnStrokeStarted(StrokePreviewPointEvent preview)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (disposed || battle.Flow.State != BattleFlowState.Playing)
            {
                return;
            }

            strokeStanceId = player.Current.StanceId;
            liveGesture = null;
            liveBlade.Reset();
            liveBrush.Reset(); brushGesture = null;
            deferredBladeCompletion = null;
            if (strokeStanceId == ConfigIds.Stances.StanceBlade)
            {
                lastResolvedHitCount = 0;
                liveBlade.Begin(preview.StrokeId, preview.ReferencePosition, preview.Timestamp,
                    preview.Source == PointerSource.Touch ? touchJoinWindow : 0d);
            }
            else
            {
                strokeCollector.StreamContinuously = true;
                lastResolvedHitCount = 0;
                brushLastPoint = preview.ReferencePosition;
                liveBrush.Begin(preview.StrokeId, preview.ReferencePosition, preview.Timestamp,
                    preview.Source == PointerSource.Touch ? touchJoinWindow : 0d);
            }
            trailPool.BeginPreview(
                preview.StrokeId,
                preview.ReferencePosition,
                StrokeTrailSettingsFactory.CreateStyle(
                    config,
                    player.Current.StanceId,
                    ConfigIds.VfxCues.VfxSlash));
        }

        // 响应 OnStrokePointAdded 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnStrokePointAdded(StrokePreviewPointEvent preview)
        {
            if (liveBrush.StrokeId == preview.StrokeId)
            {
                if (liveBrush.IsStopped || battle.Flow.State != BattleFlowState.Playing) return;
                trailPool.CancelPreview(preview.StrokeId);
                world.Ink.Add(preview.StrokeId, brushLastPoint, preview.ReferencePosition, brushGesture != null);
                brushLastPoint = preview.ReferencePosition;
                liveBrush.Append(preview.ReferencePosition, preview.Timestamp, rolling: true);
                ResolveLiveBrush(preview.Timestamp, released: false);
                inkView.Synchronize();
                return;
            }
            trailPool.TryAppendPreviewPoint(
                preview.StrokeId,
                preview.ReferencePosition);
            if (liveBlade.StrokeId == preview.StrokeId)
            {
                liveBlade.Append(preview.ReferencePosition, preview.Timestamp);
                ResolveLiveBlade(preview.Timestamp, released: false);
            }
        }

        /// <summary>把起笔停留事实映射为配置驱动的触点蓄力环，不提前确认手势或造成命中。</summary>
        private void OnStrokeHoldProgressed(StrokeHoldProgressEvent progress)
        {
            if (disposed || battle.Flow.State != BattleFlowState.Playing)
            {
                return;
            }

            float normalizedProgress = Mathf.Clamp01(
                (float)(progress.ElapsedSeconds / chargedStrokeRule.ChargeHoldSec));
            trailPool.TryUpdateChargePreview(
                progress.StrokeId,
                progress.ReferencePosition,
                normalizedProgress,
                chargedStrokeRule.HitRadiusRefPx);
        }

        // 响应 OnStrokeCanceled 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnStrokeCanceled(StrokeCanceledEvent canceled)
        {
            if (liveBrush.StrokeId == canceled.StrokeId)
            {
                world.Ink.CancelPending(canceled.StrokeId);
                liveBrush.Reset(); brushGesture = null;
                inkView.Synchronize();
            }
            trailPool.CancelPreview(canceled.StrokeId);
            if (liveBlade.StrokeId == canceled.StrokeId)
            {
                liveBlade.Reset();
                liveGesture = null;
                deferredBladeCompletion = null;
            }
        }

        // 处理 NotifyEnemyDefeated 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void NotifyEnemyDefeated(long entityId) => CompleteEnemyDefeat(entityId, false);

        private void CompleteEnemyDefeat(long entityId, bool blade, bool ink = false)
        {
            bool accepted = boss != null
                ? boss.NotifyEnemyDefeated(entityId)
                : tutorial != null
                    ? tutorial.NotifyEnemyDefeated(entityId)
                    : battle.NotifyEnemyDefeated(entityId);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (accepted)
            {
                // 先在目标仍注册且位置有效时发布纯表现死亡事件，再回收怪物实体。
                if (world.TryGetEnemyController(entityId, out EnemyController defeatedEnemy))
                {
                    feedback.HandleEnemyDeath(
                        defeatedEnemy.Damage.HitTargetId,
                        $"enemy_death:{entityId}",
                        battle.Flow.Time.Current.GameplayElapsedSeconds, blade, ink);
                }

                world.Release(entityId);
            }
        }

        /// <summary>回收自然消失或反噬炸弹，不发布死亡反馈、得分、能量或 Boss 击败。</summary>
        private void NotifyEnemyRemoved(long entityId)
        {
            bool accepted = boss != null
                ? boss.NotifyEnemyRemoved(entityId)
                : tutorial != null
                    ? tutorial.NotifyEnemyRemoved(entityId)
                    : battle.NotifyEnemyRemoved(entityId);
            if (accepted)
            {
                world.Release(entityId);
            }
        }

        // 响应 OnEnemySpawned 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnEnemySpawned(
            long entityId,
            EnemyController controller,
            SpriteRenderer[] renderers)
        {
            feedbackRuntime.RegisterTarget(
                controller.Damage.HitTargetId,
                controller.transform,
                renderers);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (controller.Definition.Weakpoint.HasHitbox)
            {
                NotifyTutorial(TutorialEventType.EnemyWeakpointShown);
            }

            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (controller.Damage.MaximumArmor > 0L)
            {
                NotifyTutorial(TutorialEventType.ArmoredEnemySpawned);
            }

            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (world.TryGetEnemyBehavior(entityId, out EnemyBehaviorSnapshot behavior) &&
                behavior.Type == EnemyBehaviorType.StealthGhost)
            {
                NotifyTutorial(TutorialEventType.GhostSpawned);
            }

            if (behavior.IsBombHazard)
            {
                NotifyTutorial(TutorialEventType.BombSpawned);
            }

            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (world.ActiveCount >= 3)
            {
                NotifyTutorial(TutorialEventType.WaveMultiTarget, world.ActiveCount);
            }
        }

        // 响应 OnEnemyReleased 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnEnemyReleased(int hitTargetId)
        {
            liveBrush.ForgetReleasedTarget(hitTargetId);
            feedbackRuntime.UnregisterTarget(hitTargetId);
        }

        // 响应反弹投射物造成的敌人死亡，并复用既有关卡记账、死亡反馈和实体回收链。
        private void OnEnemyDefeatedByProjectile(long entityId)
        {
            NotifyEnemyDefeated(entityId);
        }

        // 响应圆阵Tick造成的敌人死亡，并复用既有关卡记账、死亡反馈和实体回收链。
        private void OnEnemyDefeatedByField(long entityId)
        {
            NotifyEnemyDefeated(entityId);
        }

        private void OnEnemyDefeatedByInk(long entityId) => CompleteEnemyDefeat(entityId, false, true);

        private void OnEnemyExpiredNaturally(long entityId)
        {
            // 远程敌人正常退场同样不计击杀，但不应伪造“忽略炸弹”的教学事实。
            if (world.TryGetEnemyBehavior(entityId, out EnemyBehaviorSnapshot behavior) && behavior.IsBombHazard)
                NotifyTutorial(TutorialEventType.BombExpired);
            NotifyEnemyRemoved(entityId);
        }

        private void OnBombTriggered(long entityId)
        {
            NotifyEnemyRemoved(entityId);
        }

        private void OnSquareWallBlocked()
        {
            NotifyTutorial(
                TutorialEventType.SquareWallBlocked,
                1L,
                TutorialGestureType.TwoFingerDown);
        }

        // 响应 OnAttackExecuted 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnAttackExecuted(EnemyAttackAction action)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!string.IsNullOrEmpty(action.ProjectileId))
            {
                NotifyTutorial(TutorialEventType.ProjectileSpawned);
            }
        }

        // 响应 OnPlayerCombatEvent 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void OnPlayerCombatEvent(PlayerCombatEvent combatEvent)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (combatEvent.EventType == PlayerCombatEventType.HpChanged &&
                combatEvent.SignedAmount < 0L)
            {
                playerDamageTaken = checked(playerDamageTaken - combatEvent.SignedAmount);
                feedback.HandlePlayerEvent(combatEvent, PlayerFeedbackTargetId);
            }
        }

        // 处理 PublishRecurringTutorialEvents 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void PublishRecurringTutorialEvents()
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (tutorial == null || tutorial.Tutorial.State == TutorialSequenceState.Completed)
            {
                return;
            }

            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (world.ActiveCount >= 3)
            {
                NotifyTutorial(TutorialEventType.WaveMultiTarget, world.ActiveCount);
            }
        }

        // 处理 NotifyTutorial 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void NotifyTutorial(
            TutorialEventType eventType,
            long value = 1L,
            TutorialGestureType gesture = TutorialGestureType.Any)
        {
            tutorial?.NotifyGameplayEvent(new TutorialGameplayEvent(
                eventType,
                value,
                gesture));
        }

        // 设置 Settle 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void Settle(BattleFlowState state)
        {
            BattleSettlement settlement = state == BattleFlowState.Victory
                ? BattleSettlement.Victory
                : BattleSettlement.Defeat;
            receipt = results.Settle(new ResultRequest(
                $"runtime:{Guid.NewGuid():N}",
                LevelId,
                settlement,
                new BattleResultMetrics(
                    score.Current.TotalScore,
                    reflectedProjectileCount,
                    playerDamageTaken,
                    battle.Flow.Time.Current.GameplayElapsedSeconds,
                    battle.Mode == LevelMode.Endless
                        ? battle.Endless.Snapshot.StageOrder
                        : 0)));
        }

        // 创建 CreateBackground 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private BattleBackgroundView CreateBackground(LevelConfig level)
        {
            Sprite sprite = assets.GetSprite(level.BackgroundAssetKey);
            var background = new GameObject("Configured Background", typeof(BattleBackgroundView));
            background.transform.SetParent(referenceRoot, false);
            BattleBackgroundView view = background.GetComponent<BattleBackgroundView>();
            float width = ReadReference(ConfigIds.GlobalKeys.ReferenceWidth);
            float height = ReadReference(ConfigIds.GlobalKeys.ReferenceHeight);
            view.Configure(
                sprite,
                ReadBackgroundScrollEnabled(),
                ReadBackgroundScrollSpeed(),
                width,
                height);
            return view;
        }

        // 创建 CreatePlayerVisual 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private GameObject CreatePlayerVisual(PlayerConfig configuredPlayer)
        {
            AssetManifestConfig asset = config.GetAsset(configuredPlayer.AssetKey);
            GameObject playerObject;
            if (string.Equals(asset.AssetType, "Sprite", StringComparison.Ordinal))
            {
                Sprite sprite = assets.GetSprite(configuredPlayer.AssetKey);
                playerObject = new GameObject("Configured Player", typeof(SpriteRenderer));
                playerObject.GetComponent<SpriteRenderer>().sprite = sprite;
            }
            else if (string.Equals(asset.AssetType, "Prefab", StringComparison.Ordinal))
            {
                playerObject = UnityEngine.Object.Instantiate(
                    assets.GetPrefab(configuredPlayer.AssetKey));
                playerObject.name = "Configured Player";
            }
            else
            {
                throw new InvalidOperationException(
                    $"Player asset '{configuredPlayer.AssetKey}' must be a Sprite or Prefab.");
            }

            playerObject.transform.SetParent(referenceRoot, false);
            SpriteRenderer renderer = playerObject.GetComponentInChildren<SpriteRenderer>(true);
            if (renderer == null || renderer.sprite == null)
            {
                Destroy(playerObject);
                throw new InvalidOperationException(
                    $"Player asset '{configuredPlayer.AssetKey}' must expose a configured SpriteRenderer.");
            }

            playerObject.transform.localScale = Vector3.one * renderer.sprite.pixelsPerUnit;
            float width = ReadReference(ConfigIds.GlobalKeys.ReferenceWidth);
            float height = ReadReference(ConfigIds.GlobalKeys.ReferenceHeight);
            playerObject.transform.localPosition = new Vector3(
                width * ReadUnitFloat(ConfigIds.GlobalKeys.PlayerAnchorXNormalized),
                height * ReadUnitFloat(ConfigIds.GlobalKeys.PlayerAnchorYNormalized),
                0f);
            BoxCollider2D body = playerObject.GetComponent<BoxCollider2D>();
            if (body == null)
            {
                body = playerObject.AddComponent<BoxCollider2D>();
            }

            // 身体碰撞体只承担生产战斗的接触判定，不参与笔迹命中查询语义。
            body.isTrigger = true;
            body.offset = playerObject.transform.InverseTransformPoint(
                renderer.transform.TransformPoint(renderer.sprite.bounds.center));
            body.size = renderer.sprite.bounds.size;
            return playerObject;
        }

        // 处理 ReadReference 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private float ReadReference(string key)
        {
            GlobalConfig row = config.GetGlobal(key);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!row.IntValue.HasValue || row.IntValue.Value <= 0L)
            {
                throw new InvalidOperationException(
                    $"Global '{key}' must define a positive reference dimension.");
            }

            return row.IntValue.Value;
        }

        private float ReadUnitFloat(string key)
        {
            GlobalConfig row = config.GetGlobal(key);
            if (!row.FloatValue.HasValue ||
                float.IsNaN(row.FloatValue.Value) ||
                float.IsInfinity(row.FloatValue.Value) ||
                row.FloatValue.Value < 0f || row.FloatValue.Value > 1f)
            {
                throw new InvalidOperationException(
                    $"Global '{key}' must define a float inside [0,1].");
            }

            return row.FloatValue.Value;
        }

        private bool ReadBackgroundScrollEnabled()
        {
            GlobalConfig row = config.GetGlobal(ConfigIds.GlobalKeys.BattleBackgroundScrollEnabled);
            if (!row.BoolValue.HasValue)
            {
                throw new InvalidOperationException(
                    $"Global '{ConfigIds.GlobalKeys.BattleBackgroundScrollEnabled}' must define a boolean value.");
            }

            return row.BoolValue.Value;
        }

        private float ReadBackgroundScrollSpeed()
        {
            GlobalConfig row = config.GetGlobal(
                ConfigIds.GlobalKeys.BattleBackgroundScrollSpeedRefPxPerSec);
            if (!row.FloatValue.HasValue ||
                float.IsNaN(row.FloatValue.Value) ||
                float.IsInfinity(row.FloatValue.Value) ||
                row.FloatValue.Value < 0f)
            {
                throw new InvalidOperationException(
                    $"Global '{ConfigIds.GlobalKeys.BattleBackgroundScrollSpeedRefPxPerSec}' " +
                    "must define a finite non-negative float value.");
            }

            return row.FloatValue.Value;
        }

        // 处理 ToTutorialGesture 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static TutorialGestureType ToTutorialGesture(GestureType gesture)
        {
            return gesture switch
            {
                GestureType.Any => TutorialGestureType.Any,
                GestureType.Horizontal => TutorialGestureType.Horizontal,
                GestureType.Vertical => TutorialGestureType.Vertical,
                GestureType.Diagonal => TutorialGestureType.Diagonal,
                GestureType.Arc => TutorialGestureType.Arc,
                GestureType.Circle => TutorialGestureType.Circle,
                GestureType.Charged => TutorialGestureType.Charged,
                GestureType.Triangle => TutorialGestureType.Triangle,
                GestureType.Square => TutorialGestureType.Square,
                _ => TutorialGestureType.Any,
            };
        }

        // 创建 CreateTrailMaterial 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static Material CreateTrailMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (shader == null)
            {
                throw new InvalidOperationException(
                    "Production stroke trails require the built-in Sprites/Default shader.");
            }

            return new Material(shader)
            {
                name = "Production Stroke Trail Material",
            };
        }

        // 预加载所有样式引用的蓄力Prefab，同一资源键只创建一份池定义。
        private static IReadOnlyList<StrokeChargeVfxPrefab> CreateChargeVfxPrefabs(
            IConfigProvider configProvider,
            IAssetRegistry assetRegistry)
        {
            IReadOnlyList<StrokeTrailStyleConfig> styles = configProvider.GetStrokeTrailStyles();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<StrokeChargeVfxPrefab>(styles.Count);
            for (int index = 0; index < styles.Count; index++)
            {
                StrokeTrailStyleConfig style = styles[index];
                if (seen.Add(style.ChargeVfxAssetKey))
                {
                    result.Add(new StrokeChargeVfxPrefab(
                        style.ChargeVfxAssetKey,
                        assetRegistry.GetPrefab(style.ChargeVfxAssetKey)));
                }
            }

            return result;
        }

        // 处理 ConfigureReferenceSpace 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static void ConfigureReferenceSpace(
            Transform referenceSpace,
            Camera camera,
            IConfigProvider configProvider)
        {
            float width = ReadPositive(configProvider, ConfigIds.GlobalKeys.ReferenceWidth);
            float height = ReadPositive(configProvider, ConfigIds.GlobalKeys.ReferenceHeight);
            float distance = Vector3.Dot(
                Vector3.zero - camera.transform.position,
                camera.transform.forward);
            Vector3 bottomLeft = camera.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
            Vector3 bottomRight = camera.ViewportToWorldPoint(new Vector3(1f, 0f, distance));
            Vector3 topLeft = camera.ViewportToWorldPoint(new Vector3(0f, 1f, distance));
            referenceSpace.position = bottomLeft;
            referenceSpace.rotation = camera.transform.rotation;
            referenceSpace.localScale = new Vector3(
                Vector3.Distance(bottomLeft, bottomRight) / width,
                Vector3.Distance(bottomLeft, topLeft) / height,
                1f);
        }

        // 处理 ReadPositive 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static float ReadPositive(IConfigProvider configProvider, string key)
        {
            GlobalConfig row = configProvider.GetGlobal(key);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!row.IntValue.HasValue || row.IntValue.Value <= 0L)
            {
                throw new ArgumentException(
                    $"Global '{key}' must define a positive reference dimension.",
                    nameof(configProvider));
            }

            return row.IntValue.Value;
        }

        // 处理 Destroy 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static void Destroy(GameObject gameObject)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(gameObject);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        // 处理 Destroy 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static void Destroy(UnityEngine.Object value)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(value);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(value);
            }
        }

        // 定义 SystemRandomSource 的入口装配契约，集中管理场景、服务与战斗会话所有权。
        private sealed class SystemRandomSource : IRandomSource
        {
            private readonly System.Random value = new System.Random();

            // 处理 NextUnitInterval 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
            public double NextUnitInterval()
            {
                return value.NextDouble();
            }
        }

        // 定义 SessionDriver 的入口装配契约，集中管理场景、服务与战斗会话所有权。
        private sealed class SessionDriver : MonoBehaviour
        {
            private ProductionBattleSession session;

            // 处理 Initialize 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
            public void Initialize(ProductionBattleSession configuredSession)
            {
                session = configuredSession;
            }

            // 处理 Detach 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
            public void Detach()
            {
                session = null;
            }

            // 更新 Update 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
            private void Update()
            {
                session?.Advance(Time.unscaledDeltaTime);
            }
        }
    }
}

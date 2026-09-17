using System;
using System.Collections.Generic;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Combat;
using OneStrokeDemon.Config;
using OneStrokeDemon.Core;
using OneStrokeDemon.Fields;
using OneStrokeDemon.Input;
using OneStrokeDemon.Levels;
using OneStrokeDemon.Skills;
using OneStrokeDemon.Presentation;
using UnityEngine;

namespace OneStrokeDemon.Bootstrap
{
    // 定义 ProductionBattleWorld 的入口装配契约，集中管理场景、服务与战斗会话所有权。
    public sealed class ProductionBattleWorld : IBossLevelWorld, IEndlessDirectorWorld, IPersistentFieldEffectWorld, IDisposable
    {
        private readonly IConfigProvider config;
        private readonly IAssetRegistry assets;
        private readonly PlayerCombatController player;
        private readonly Collider2D playerBody;
        private readonly Transform root;
        private readonly Camera battleCamera;
        private readonly EnemyArchetypePool pool;
        private readonly ProductionProjectileRuntime projectiles;
        private readonly ProductionSlowVfxRuntime slowVfx;
        private readonly ProductionGlobalBuffAuraRuntime globalBuffAura;
        private readonly ProductionTriangleSlowFieldVfxRuntime triangleSlowFieldVfx;
        private readonly ProductionSquareWallRuntime squareWall;
        private readonly ProductionCircleDamageFieldRuntime circleDamageField;
        private readonly PersistentFieldRuntime persistentFields;
        private readonly Action<double> inkTick;
        private readonly List<long> inkTargetIds;
        public InkTrailRuntime Ink { get; }
        public event Action<long> EnemyDefeatedByInk;
        public event Action<ulong> InkStrokeConsumed;
        private readonly Dictionary<long, ActiveEnemy> active =
            new Dictionary<long, ActiveEnemy>();
        private readonly List<long> projectileDefeatedIds = new List<long>();
        private readonly List<long> fieldDefeatedIds = new List<long>();
        private readonly List<long> naturallyExpiredIds = new List<long>();
        private readonly ISkillEffectTarget[] auraTargetBuffer = new ISkillEffectTarget[1];
        private readonly float referenceWidth;
        private readonly float referenceHeight;
        private readonly AudioSource audioSource;
        private SkillService skills;
        private BattleFlowCoordinator flow;
        private ISkillEffectTarget primaryTarget;
        private GestureSpatialResult pendingGestureSpatialResult;
        private long nextEntityId = 1L;
        private float nextStrokeDamageMultiplier = 1f;
        private bool hasPendingGestureSpatialResult;
        private bool disposed;

        // 初始化 ProductionBattleWorld，并建立生产入口或战斗会话的依赖关系。
        public ProductionBattleWorld(
            IConfigProvider configProvider,
            IAssetRegistry assetRegistry,
            PlayerCombatController playerController,
            PersistentFieldRuntime persistentFields,
            Transform configuredRoot)
        {
            config = configProvider ?? throw new ArgumentNullException(nameof(configProvider));
            assets = assetRegistry ?? throw new ArgumentNullException(nameof(assetRegistry));
            player = playerController ?? throw new ArgumentNullException(nameof(playerController));
            playerBody = player.GetComponent<Collider2D>() ??
                throw new ArgumentException(
                    "Production player must expose a body Collider2D.",
                    nameof(playerController));
            root = configuredRoot ?? throw new ArgumentNullException(nameof(configuredRoot));
            battleCamera = Camera.main;
            this.persistentFields = persistentFields ?? throw new ArgumentNullException(nameof(persistentFields));
            Ink = new InkTrailRuntime(InkTrailSettings.FromConfig(config));
            inkTargetIds = new List<long>(Ink.Settings.Capacity);
            inkTick = ApplyInkDamageTick;
            referenceWidth = ReadReference(config, ConfigIds.GlobalKeys.ReferenceWidth);
            referenceHeight = ReadReference(config, ConfigIds.GlobalKeys.ReferenceHeight);
            pool = new EnemyArchetypePool(config, assets, root);
            squareWall = new ProductionSquareWallRuntime(persistentFields, root);
            circleDamageField = new ProductionCircleDamageFieldRuntime(persistentFields, root);
            projectiles = new ProductionProjectileRuntime(
                config,
                assets,
                player,
                playerBody,
                root);
            slowVfx = new ProductionSlowVfxRuntime(config, assets, root);
            globalBuffAura = new ProductionGlobalBuffAuraRuntime(config);
            triangleSlowFieldVfx = new ProductionTriangleSlowFieldVfxRuntime(
                config,
                assets,
                root);
            audioSource = root.gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        public event Action<long, EnemyController, SpriteRenderer[]> EnemySpawned;

        public event Action<int> EnemyReleased;

        /// <summary>透传投射物租约结束，供连续输入清除去重记录。</summary>
        public event Action<int> ProjectileReleased
        {
            add => projectiles.TargetReleased += value;
            remove => projectiles.TargetReleased -= value;
        }

        public event Action<long> EnemyDefeatedByProjectile;

        public event Action<long> EnemyDefeatedByField;

        /// <summary>炸弹自然到期或远程退到画外时请求会话按非击杀路径回收。</summary>
        public event Action<long> EnemyExpiredNaturally;

        /// <summary>炸弹受到玩家伤害时已经向玩家反噬，并请求会话按非击杀路径回收。</summary>
        public event Action<long> BombTriggered;

        /// <summary>方墙成功阻挡敌人、近战/冲锋或敌方投射物时发布一次玩法事实。</summary>
        public event Action SquareWallBlocked;

        public event Action<EnemyAttackAction> AttackExecuted;

        public int ActiveCount => active.Count;

        public int PendingProjectileCount => projectiles.ActiveCount;

        public int ActiveSlowVfxCount => slowVfx.ActiveCount;

        public int ActiveTriangleSlowFieldVfxCount => triangleSlowFieldVfx.ActiveCount;

        public SquareWallView SquareWallView => squareWall.View;

        public CircleDamageFieldView CircleDamageFieldView => circleDamageField.View;

        public PoolServiceSnapshot ProjectilePoolSnapshot => projectiles.GetPoolSnapshot();

        public PoolServiceSnapshot EnemyPoolSnapshot => pool.Snapshot;

        /// <summary>仅在导演准备下一遭遇时抓取活动摘要，避免逐帧分配占位集合。</summary>
        public EndlessDirectorFacts CaptureEndlessFacts()
        {
            ThrowIfDisposed();
            long[] ids = GetActiveIds();
            var occupied = new EndlessOccupiedTarget[ids.Length];
            int dangerous = 0;
            int bombs = 0;
            int elites = 0;
            for (int index = 0; index < ids.Length; index++)
            {
                ActiveEnemy item = active[ids[index]];
                bool bomb = item.BehaviorSnapshot.IsBombHazard;
                bool stealth = item.Behavior.Definition.Type == EnemyBehaviorType.StealthGhost;
                bool elite = string.Equals(
                    item.Request.Modifier.ModifierId,
                    ConfigIds.EnemyModifiers.ModifierElite,
                    StringComparison.Ordinal);
                if (bomb) bombs++;
                if (elite) elites++;
                if (bomb || stealth || elite || item.Request.IsBoss) dangerous++;
                Vector2 position = GetBodyReferenceCenter(item);
                occupied[index] = new EndlessOccupiedTarget(position.x, position.y, bomb);
            }

            bool hasCircle = persistentFields.TryGetActive(
                GestureType.Circle,
                out PersistentFieldSnapshot circle);
            return new EndlessDirectorFacts(
                ids.Length,
                dangerous,
                bombs,
                elites,
                Array.AsReadOnly(occupied),
                hasCircle,
                hasCircle ? circle.SpatialResult.CenterReferencePixels.x : 0d,
                hasCircle ? circle.SpatialResult.CenterReferencePixels.y : 0d,
                hasCircle ? circle.SpatialResult.RadiusReferencePixels : 0d);
        }

        /// <summary>在场域寿命扣减前按玩法时间推进方墙反馈与圆阵伤害。</summary>
        public void AdvancePersistentFields(float gameplayDeltaSeconds, double gameplayTimestamp)
        {
            squareWall.Synchronize(gameplayDeltaSeconds);
            circleDamageField.Advance(
                gameplayDeltaSeconds,
                snapshot => ApplyCircleDamageTick(snapshot, gameplayTimestamp));
        }

        /// <summary>留墨与双指伤害带独立计时，不复用技能CD。</summary>
        public void AdvanceInk(double gameplayTimestamp) => Ink.AdvanceTo(gameplayTimestamp, inkTick);

        private void ApplyInkDamageTick(double timestamp)
        {
            fieldDefeatedIds.Clear();
            inkTargetIds.Clear();
            foreach (long id in active.Keys) inkTargetIds.Add(id);
            inkTargetIds.Sort();
            for (int i = 0; i < inkTargetIds.Count; i++)
            {
                long entityId = inkTargetIds[i];
                if (!active.TryGetValue(entityId, out ActiveEnemy item) || !item.Controller.IsAlive ||
                    !item.BehaviorSnapshot.DirectStrokeTargetable) continue;
                int stacks = Ink.CountStacks(GetBodyReferenceCenter(item),
                    item.BodyView.HitRadiusReferencePixels, timestamp, out ulong strokeId,
                    item.BehaviorSnapshot.IsBombHazard ? item.InkSafeBefore : double.NegativeInfinity);
                if (stacks == 0) continue;
                if (item.BehaviorSnapshot.IsBombHazard)
                {
                    Ink.RemoveStroke(strokeId);
                    InkStrokeConsumed?.Invoke(strokeId);
                    TriggerBomb(entityId, item, "ink", timestamp);
                    continue;
                }
                // 不借道普通连斩/暴击奖励，每目标每拍按不同物理笔数封顶。
                EnemyDamageResult damage = item.Controller.ApplyDamage(checked(Ink.Settings.Damage * stacks),
                    "ink", Math.Max(ActorTimestamp(), item.Controller.State.LastTimestamp));
                if (damage.DeathTriggered) fieldDefeatedIds.Add(entityId);
            }
            for (int i = 0; i < fieldDefeatedIds.Count; i++) EnemyDefeatedByInk?.Invoke(fieldDefeatedIds[i]);
        }

        /// <summary>场域激活、到期或重开后立即同步可见状态，不额外推进伤害节拍。</summary>
        public void SynchronizePersistentFields(double gameplayTimestamp)
        {
            squareWall.Synchronize(0f);
            circleDamageField.Advance(
                0f,
                snapshot => ApplyCircleDamageTick(snapshot, gameplayTimestamp));
        }

        // 获取 GetActiveProjectile 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public ProjectileController GetActiveProjectile(int index) =>
            projectiles.GetActiveProjectile(index);

        public IReadOnlyList<ISkillEffectTarget> Targets
        {
            get
            {
                long[] ids = GetActiveIds();
                var targets = new List<ISkillEffectTarget>(ids.Length);
                // 逐项装配或释放会话资源，保持创建与回收顺序一致。
                for (int index = 0; index < ids.Length; index++)
                {
                    ActiveEnemy item = active[ids[index]];
                    // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                    if (item.Target.IsAlive)
                    {
                        targets.Add(item.Target);
                    }
                }

                return targets.AsReadOnly();
            }
        }

        public ISkillEffectTarget PrimaryTarget
        {
            get
            {
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (primaryTarget != null && primaryTarget.IsAlive)
                {
                    return primaryTarget;
                }

                long[] ids = GetActiveIds();
                // 逐项装配或释放会话资源，保持创建与回收顺序一致。
                for (int index = 0; index < ids.Length; index++)
                {
                    ActiveEnemy item = active[ids[index]];
                    // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                    if (item.Target.IsAlive)
                    {
                        return item.Target;
                    }
                }

                return null;
            }
        }

        // 处理 Bind 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void Bind(BattleFlowCoordinator battleFlow, SkillService skillService)
        {
            flow = battleFlow ?? throw new ArgumentNullException(nameof(battleFlow));
            skills = skillService ?? throw new ArgumentNullException(nameof(skillService));
        }

        // 尝试执行 TrySpawn 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public bool TrySpawn(in LevelSpawnRequest request, out long entityId)
        {
            ThrowIfDisposed();
            long candidate = nextEntityId++;
            int hitTargetId = checked((int)candidate);
            double timestamp = ActorTimestamp();
            EnemyController controller;
            bool isPooled;
            EnemyArchetypeSpawnResult pooled;
            GameObject gameObject;
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (request.IsBoss)
            {
                controller = CreateBoss(
                    request.EnemyId,
                    hitTargetId,
                    timestamp);
                isPooled = false;
                pooled = default;
                gameObject = controller.gameObject;
            }
            else
            {
                EnemyArchetypeSpawnResult spawned = pool.Spawn(
                    request.EnemyId,
                    hitTargetId,
                    timestamp,
                    this);
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (!spawned.IsSpawned)
                {
                    entityId = 0L;
                    return false;
                }

                controller = spawned.Actor.Controller;
                isPooled = true;
                pooled = spawned;
                gameObject = spawned.Actor.gameObject;
            }

            EnemyBodyView bodyView = ConfigurePresentation(gameObject, request);
            Collider2D body = bodyView.HitCollider;
            double spawnX = request.Position.X * referenceWidth;
            double spawnY = request.Position.Y * referenceHeight;
            if (isPooled)
            {
                // Timeline与无尽槽位都进入当前租约的移动规则，后续采样不再覆盖回原型起点。
                pooled.Actor.PlaceAtSpawn(spawnX, spawnY);
            }
            else
            {
                gameObject.transform.localPosition = new Vector3((float)spawnX, (float)spawnY, 0f);
            }
            SpriteRenderer[] renderers = gameObject.GetComponentsInChildren<SpriteRenderer>(true);
            EnemyBehaviorDefinition behaviorDefinition = EnemyBehaviorDefinition.Create(
                config,
                controller.Definition.BehaviorId);
            var behaviorRuntime = new EnemyBehaviorRuntime(
                behaviorDefinition,
                flow?.Flow.Time.Current.GameplayElapsedSeconds ?? 0d);
            EnemyBehaviorView behaviorView = null;
            if (behaviorDefinition.Type != EnemyBehaviorType.None)
            {
                behaviorView = gameObject.GetComponent<EnemyBehaviorView>() ??
                    gameObject.AddComponent<EnemyBehaviorView>();
                behaviorView.Configure(behaviorDefinition, renderers, root, body);
            }

            var item = new ActiveEnemy(
                request,
                controller,
                new EnemySkillEffectTarget(controller, ActorTimestamp),
                isPooled,
                pooled,
                gameObject,
                body,
                bodyView,
                behaviorRuntime,
                behaviorView);
            if (request.Route != null)
            {
                item.Route = CreateRoute(request, bodyView);
                PlaceBody(item, item.Route.Current);
                item.RouteClockTime = flow?.ElapsedSeconds ?? 0d;
                if (request.Route.Route.Type == "Charge" && !request.Route.Retreat)
                {
                    item.RouteCue = gameObject.GetComponent<EnemyRouteCueView>();
                    if (item.RouteCue == null) item.RouteCue = gameObject.AddComponent<EnemyRouteCueView>();
                    item.RouteCue.Configure(config, root);
                }
            }
            entityId = candidate;
            active.Add(candidate, item);
            ApplyBehaviorSnapshot(item, behaviorRuntime.Advance(
                flow?.Flow.Time.Current.GameplayElapsedSeconds ?? 0d));
            double gameplayTimestamp = flow?.Flow.Time.Current.GameplayElapsedSeconds ?? 0d;
            item.InkSafeBefore = gameplayTimestamp;
            if (globalBuffAura.TryApplyToSpawnedEnemy(item.Controller, gameplayTimestamp, ActorTimestamp()))
            {
                auraTargetBuffer[0] = item.Target;
                slowVfx.Play(auraTargetBuffer);
                auraTargetBuffer[0] = null;
            }
            EnemySpawned?.Invoke(candidate, item.Controller, renderers);
            return true;
        }

        // 尝试执行 TryGetEnemyController 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public bool TryGetEnemyController(long entityId, out EnemyController controller)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (active.TryGetValue(entityId, out ActiveEnemy item))
            {
                controller = item.Controller;
                return true;
            }

            controller = null;
            return false;
        }

        // 尝试执行 TryGetByHitTarget 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public bool TryGetByHitTarget(int hitTargetId, out long entityId, out EnemyController controller)
        {
            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            foreach (KeyValuePair<long, ActiveEnemy> pair in active)
            {
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (pair.Value.Controller.Damage.HitTargetId == hitTargetId)
                {
                    entityId = pair.Key;
                    controller = pair.Value.Controller;
                    return true;
                }
            }

            entityId = 0L;
            controller = null;
            return false;
        }

        /// <summary>读取活动实体的特殊行为快照，供会话和生产测试按稳定实体 ID 查询。</summary>
        public bool TryGetEnemyBehavior(long entityId, out EnemyBehaviorSnapshot snapshot)
        {
            if (active.TryGetValue(entityId, out ActiveEnemy item))
            {
                snapshot = item.BehaviorSnapshot;
                return true;
            }

            snapshot = default;
            return false;
        }

        /// <summary>普通笔迹命中炸弹时先结算反噬；返回 true 表示整笔应停止普通伤害与形状效果。</summary>
        public bool TryTriggerBombByStroke(int hitTargetId, double gameplayTimestamp)
        {
            foreach (KeyValuePair<long, ActiveEnemy> pair in active)
            {
                ActiveEnemy item = pair.Value;
                if (item.Controller.Damage.HitTargetId == hitTargetId &&
                    item.BehaviorSnapshot.IsBombHazard)
                {
                    return TriggerBomb(pair.Key, item, "stroke", gameplayTimestamp);
                }
            }

            return false;
        }

        // 处理 Advance 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void Advance(double movementElapsedSeconds, double gameplayTimestamp)
        {
            ThrowIfDisposed();
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (flow == null || skills == null ||
                flow.Flow.State != BattleFlowState.Playing)
            {
                return;
            }

            slowVfx.Advance(gameplayTimestamp);
            triangleSlowFieldVfx.Advance(gameplayTimestamp);
            AdvanceProjectiles(gameplayTimestamp);
            long[] ids = GetActiveIds();
            string supportTargetId = FindSupportTargetId(ids);
            double actorTimestamp = ActorTimestamp();
            naturallyExpiredIds.Clear();
            for (int index = 0; index < ids.Length; index++)
            {
                ActiveEnemy item = active[ids[index]];
                EnemyBehaviorSnapshot behavior = item.Behavior.Advance(gameplayTimestamp);
                ApplyBehaviorSnapshot(item, behavior);
                if (behavior.RemovalReason == EnemyBehaviorRemovalReason.NaturalExpiry)
                {
                    naturallyExpiredIds.Add(ids[index]);
                }
            }

            Vector2 playerReferencePosition = root.InverseTransformPoint(player.transform.position);
            // 先统一移动再同步Transform，使本帧接触判定使用最新位置。
            for (int index = 0; index < ids.Length; index++)
            {
                ActiveEnemy item = active[ids[index]];
                if (!item.Controller.IsAlive || !item.IsPooled ||
                    !item.BehaviorSnapshot.CanMove)
                {
                    if (item.Route != null) item.RouteClockTime = movementElapsedSeconds;
                    continue;
                }

                item.Controller.Buffs.Tick(actorTimestamp);
                if (item.Route != null)
                {
                    AdvanceRoute(item, movementElapsedSeconds, gameplayTimestamp, actorTimestamp, ids[index]);
                    continue;
                }
                double movementAge = item.MovementClock.GetScaledElapsedSeconds(
                    movementElapsedSeconds,
                    item.Request.Modifier.SpeedMultiplier * item.Controller.MovementMultiplier);
                Vector2 previousPosition = item.GameObject.transform.localPosition;
                item.Pooled.Actor.AdvanceMovement(movementAge);
                Vector2 desiredPosition = item.GameObject.transform.localPosition;
                if (item.Behavior.TryRevealByProximity(
                        desiredPosition.x,
                        desiredPosition.y,
                        playerReferencePosition.x,
                        playerReferencePosition.y,
                        gameplayTimestamp))
                {
                    ApplyBehaviorSnapshot(item, item.Behavior.Advance(gameplayTimestamp));
                }

                bool wasHidden = item.BehaviorSnapshot.VisibilityPhase == EnemyVisibilityPhase.Hidden;
                Vector2 bodyOffset = GetBodyReferenceCenter(item) - desiredPosition;
                if (squareWall.TryConstrainMovement(
                        previousPosition + bodyOffset,
                        desiredPosition + bodyOffset,
                        item.BodyView.ContactRadiusReferencePixels,
                        out Vector2 resolvedPosition))
                {
                    SquareWallBlocked?.Invoke();
                    resolvedPosition -= bodyOffset;
                    item.GameObject.transform.localPosition = new Vector3(
                        resolvedPosition.x,
                        resolvedPosition.y,
                        0f);
                    if (wasHidden && item.Behavior.TryReveal(
                            EnemyRevealReason.SquareWall,
                            gameplayTimestamp))
                    {
                        ApplyBehaviorSnapshot(item, item.Behavior.Advance(gameplayTimestamp));
                        item.Controller.ApplyBuff(
                            config.GetBuff(ConfigIds.Buffs.BuffStun),
                            item.Behavior.Definition.RevealStunSeconds,
                            "behavior:square_wall_reveal",
                            Math.Max(actorTimestamp, item.Controller.State.LastTimestamp));
                    }
                }
            }

            Physics2D.SyncTransforms();
            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            for (int index = 0; index < ids.Length; index++)
            {
                ActiveEnemy item = active[ids[index]];
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (!item.Controller.IsAlive)
                {
                    continue;
                }

                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (item.IsPooled)
                {
                    if (!item.BehaviorSnapshot.CanAttack || !RouteAllowsAttack(item))
                    {
                        continue;
                    }

                    bool touchingPlayer = IsTouchingPlayer(item);
                    ApplyContactDamage(item, touchingPlayer, gameplayTimestamp);
                    item.Pooled.Actor.TryBeginAttack(
                        new EnemyAttackTriggerContext(
                            cooldownReady: true,
                            targetInDistance: true,
                            hpThresholdReached: true,
                            supportTargetId),
                        UnitSelection(ids[index]),
                        actorTimestamp);
                }
            }

            // 在所有稳定 ID 循环结束后发布移除请求，避免事件订阅方回收实体时修改当前字典迭代。
            for (int index = 0; index < naturallyExpiredIds.Count; index++)
            {
                EnemyExpiredNaturally?.Invoke(naturallyExpiredIds[index]);
            }
        }

        // 处理 AdvanceBoss 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void AdvanceBoss(BossPhaseController phases)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (phases == null || phases.HasEnded)
            {
                return;
            }

            long[] ids = GetActiveIds();
            double timestamp = ActorTimestamp();
            ActiveEnemy boss = FindActiveBoss(ids);
            bool touchingPlayer = false;
            if (boss != null)
            {
                Vector2 previousPosition = boss.GameObject.transform.localPosition;
                boss.Controller.Buffs.Tick(timestamp);
                double movementAge = boss.MovementClock.GetScaledElapsedSeconds(
                    flow.Flow.Time.Current.GameplayElapsedSeconds,
                    boss.Request.Modifier.SpeedMultiplier * boss.Controller.MovementMultiplier);
                EnemyMovementSample sample = phases.Strategy.SampleMovement(
                    movementAge);
                boss.GameObject.transform.localPosition = new Vector3(
                    (float)sample.XReferencePixels,
                    (float)sample.YReferencePixels,
                    0f);
                Vector2 desiredPosition = boss.GameObject.transform.localPosition;
                Vector2 bodyOffset = GetBodyReferenceCenter(boss) - desiredPosition;
                if (squareWall.TryConstrainMovement(
                        previousPosition + bodyOffset,
                        desiredPosition + bodyOffset,
                        boss.BodyView.ContactRadiusReferencePixels,
                        out Vector2 resolvedPosition))
                {
                    resolvedPosition -= bodyOffset;
                    SquareWallBlocked?.Invoke();
                    boss.GameObject.transform.localPosition = new Vector3(
                        resolvedPosition.x,
                        resolvedPosition.y,
                        0f);
                }
                Physics2D.SyncTransforms();
                touchingPlayer = IsTouchingPlayer(boss);
                ApplyContactDamage(
                    boss,
                    touchingPlayer,
                    flow.Flow.Time.Current.GameplayElapsedSeconds);
            }

            phases.TryBeginAttack(
                new EnemyAttackTriggerContext(
                    cooldownReady: true,
                    targetInDistance: true,
                    hpThresholdReached: true,
                    FindSupportTargetId(ids)),
                UnitSelection(ids.Length > 0 ? ids[0] : 1L),
                timestamp);
            phases.Tick(timestamp);
        }

        // 处理 ExecuteAttack 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void ExecuteAttack(
            EnemyController source,
            in EnemyAttackAction action,
            double timestamp)
        {
            ThrowIfDisposed();
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            double gameplayTimestamp = flow?.Flow.Time.Current.GameplayElapsedSeconds ?? 0d;
            ActiveEnemy owner = null;
            foreach (var pair in active)
                if (pair.Value.Controller == source) { owner = pair.Value; break; }
            // 暂停/退场可能发生在攻击前摇期间；释放时再次检查可见窗口，画外不生成伤害。
            if (owner != null && (!RouteAllowsAttack(owner) ||
                (owner.Route != null && flow.Flow.State != BattleFlowState.Playing))) return;
            Vector2 playerReferencePosition = root.InverseTransformPoint(player.transform.position);
            if (squareWall.TryAbsorbEnemyAttack(source, action, playerReferencePosition))
            {
                SquareWallBlocked?.Invoke();
                AttackExecuted?.Invoke(action);
                return;
            }

            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!string.IsNullOrEmpty(action.ProjectileId))
            {
                projectiles.TrySpawn(action.ProjectileId, source, gameplayTimestamp,
                    owner?.Route != null ? GetBodyReferenceCenter(owner) : (Vector2?)null,
                    owner?.Route != null ? (Vector2)root.InverseTransformPoint(playerBody.bounds.center) : (Vector2?)null);
            }

            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!string.IsNullOrEmpty(action.EffectGroupId) && skills != null)
            {
                primaryTarget = ResolveSupportTarget(action.SupportTargetId);
                try
                {
                    skills.ExecuteEffectGroup(
                        action.EffectGroupId,
                        action.AttackId,
                        new SkillEffectContext(this, gameplayTimestamp));
                }
                finally
                {
                    primaryTarget = null;
                }
            }

            AttackExecuted?.Invoke(action);
        }

        // 尝试执行 TryResolveProjectileStroke 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public bool TryResolveProjectileStroke(
            in HitRecord hit,
            string stanceId,
            out ProjectileStrokeResult result)
        {
            return projectiles.TryResolveStroke(hit, stanceId, out result);
        }

        // 清理 ClearStrokeSelection 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void ClearStrokeSelection()
        {
            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            foreach (ActiveEnemy item in active.Values)
            {
                item.Target.SetSelectionFlags(false, false, false);
            }
        }

        /// <summary>在同步技能效果链执行期间暂存同一次识别的空间结果，供场域或三角VFX消费。</summary>
        public void SetPendingGestureSpatialResult(in GestureSpatialResult spatialResult)
        {
            if (!spatialResult.IsValid)
            {
                throw new ArgumentException(
                    "Pending gesture effects require a valid spatial result.",
                    nameof(spatialResult));
            }

            pendingGestureSpatialResult = spatialResult;
            hasPendingGestureSpatialResult = true;
        }

        /// <summary>技能效果链完成后清除短生命周期空间上下文，防止其他技能复用旧几何。</summary>
        public void ClearPendingGestureSpatialResult()
        {
            pendingGestureSpatialResult = default;
            hasPendingGestureSpatialResult = false;
        }

        /// <summary>记录成功多指技能中的全敌Buff，使其持续窗口内的新出生敌人获得剩余效果。</summary>
        public void NotifyMultiTouchSkillActivated(string skillId, double gameplayTimestamp)
        {
            ThrowIfDisposed();
            globalBuffAura.ActivateFromSkill(skillId, gameplayTimestamp);
        }

        /// <summary>消费当前笔势空间结果并按配置fieldId激活场域；成功后立即同步生产表现。</summary>
        public int ActivatePersistentField(string fieldId, string sourceId, double timestamp)
        {
            ThrowIfDisposed();
            if (!hasPendingGestureSpatialResult)
            {
                throw new InvalidOperationException(
                    "ActivateField requires the spatial result from the gesture being resolved.");
            }

            if (!persistentFields.TryActivate(fieldId, pendingGestureSpatialResult))
            {
                return 0;
            }

            SynchronizePersistentFields(timestamp);
            return 1;
        }

        // 处理 MarkStrokeTarget 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void MarkStrokeTarget(int hitTargetId, bool insideGesture)
        {
            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            foreach (ActiveEnemy item in active.Values)
            {
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (item.Controller.Damage.HitTargetId == hitTargetId)
                {
                    item.Target.SetSelectionFlags(
                        inEffectRadius: true,
                        hitByLastStroke: true,
                        insideGesture);
                    return;
                }
            }
        }

        // 释放 Release 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public bool Release(long entityId, PoolReleaseReason reason = PoolReleaseReason.Completed)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!active.TryGetValue(entityId, out ActiveEnemy item))
            {
                return false;
            }

            int targetId = item.Controller.Damage.HitTargetId;
            slowVfx.ReleaseTarget(item.GameObject.transform);
            item.BehaviorView?.ResetForPool();
            item.RouteCue?.ResetForPool();
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (item.IsPooled)
            {
                pool.Release(item.Pooled, reason);
            }
            else
            {
                double timestamp = Math.Max(ActorTimestamp(), item.Controller.State.LastTimestamp);
                item.Controller.Release(EnemyReleaseReason.Manual, timestamp);
                Destroy(item.GameObject);
            }

            active.Remove(entityId);
            EnemyReleased?.Invoke(targetId);
            return true;
        }

        // 处理 RepeatLastStroke 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public int RepeatLastStroke(
            float damageMultiplier,
            float delaySeconds,
            string sourceId,
            double timestamp)
        {
            return 0;
        }

        // 设置 SetTimeScale 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public int SetTimeScale(
            float scale,
            float durationSeconds,
            string sourceId,
            double timestamp)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (flow == null)
            {
                return 0;
            }

            flow.ApplyGameplayScale(scale, durationSeconds);
            return 1;
        }

        // 设置 SetNextStrokeDamageMultiplier 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public int SetNextStrokeDamageMultiplier(
            float multiplier,
            string sourceId,
            double timestamp)
        {
            nextStrokeDamageMultiplier = multiplier;
            return 1;
        }

        // 处理 ConsumeNextStrokeDamageMultiplier 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public float ConsumeNextStrokeDamageMultiplier()
        {
            float value = nextStrokeDamageMultiplier;
            nextStrokeDamageMultiplier = 1f;
            return value;
        }

        // 清理 ClearHostileProjectiles 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public int ClearHostileProjectiles(string sourceId, double timestamp)
        {
            return projectiles.ClearHostileProjectiles();
        }

        // 处理 PlayVfx 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void PlayVfx(
            string vfxKey,
            IReadOnlyList<ISkillEffectTarget> targets,
            string sourceId,
            double timestamp)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (string.IsNullOrEmpty(vfxKey))
            {
                return;
            }

            if (string.Equals(vfxKey, ConfigIds.VfxCues.VfxSlow, StringComparison.Ordinal))
            {
                slowVfx.Play(targets);
                return;
            }

            if (string.Equals(
                    vfxKey,
                    ConfigIds.VfxCues.VfxTriangleSlowField,
                    StringComparison.Ordinal))
            {
                if (hasPendingGestureSpatialResult &&
                    pendingGestureSpatialResult.GestureType == GestureType.Triangle)
                {
                    triangleSlowFieldVfx.Play(pendingGestureSpatialResult);
                }

                return;
            }

            GameObject prefab = assets.GetPrefab(vfxKey);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (targets == null || targets.Count == 0)
            {
                UnityEngine.Object.Instantiate(prefab, root, false);
                return;
            }

            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            for (int index = 0; index < targets.Count; index++)
            {
                GameObject instance = UnityEngine.Object.Instantiate(prefab, root, false);
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (targets[index] is EnemySkillEffectTarget enemyTarget)
                {
                    instance.transform.position = enemyTarget.Enemy.transform.position;
                }
            }
        }

        // 处理 PlayAudio 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void PlayAudio(string audioKey, string sourceId, double timestamp)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (!string.IsNullOrEmpty(audioKey))
            {
                AudioCueConfig cue = config.GetAudioCue(audioKey);
                audioSource.PlayOneShot(assets.GetAudioClip(cue.AssetKey));
            }
        }

        // 释放 Dispose 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        public void Dispose()
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (disposed)
            {
                return;
            }

            long[] ids = GetActiveIds();
            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            for (int index = 0; index < ids.Length; index++)
            {
                Release(ids[index], PoolReleaseReason.Restart);
            }

            projectiles.Dispose();
            circleDamageField.Dispose();
            squareWall.Dispose();
            triangleSlowFieldVfx.Dispose();
            slowVfx.Dispose();
            globalBuffAura.Clear();
            auraTargetBuffer[0] = null;
            pool.Dispose();
            EnemySpawned = null;
            EnemyReleased = null;
            EnemyDefeatedByProjectile = null;
            EnemyDefeatedByField = null;
            EnemyDefeatedByInk = null;
            InkStrokeConsumed = null;
            Ink.Clear();
            EnemyExpiredNaturally = null;
            BombTriggered = null;
            SquareWallBlocked = null;
            AttackExecuted = null;
            disposed = true;
        }

        // 创建 CreateBoss 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private EnemyController CreateBoss(
            string enemyId,
            int hitTargetId,
            double timestamp)
        {
            EnemyConfig enemy = config.GetEnemy(enemyId);
            AssetManifestConfig asset = config.GetAsset(enemy.AssetKey);
            GameObject instance;
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (string.Equals(asset.AssetType, "Prefab", StringComparison.Ordinal))
            {
                instance = UnityEngine.Object.Instantiate(
                    assets.GetPrefab(enemy.AssetKey),
                    root,
                    false);
            }
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            else if (string.Equals(asset.AssetType, "Sprite", StringComparison.Ordinal))
            {
                instance = new GameObject($"Boss {enemyId}", typeof(SpriteRenderer));
                instance.transform.SetParent(root, false);
                instance.GetComponent<SpriteRenderer>().sprite = assets.GetSprite(enemy.AssetKey);
            }
            else
            {
                throw new InvalidOperationException(
                    $"Boss '{enemyId}' uses unsupported asset type '{asset.AssetType}'.");
            }

            instance.name = $"Boss {enemyId}";
            instance.SetActive(false);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (instance.GetComponent<Damageable>() == null)
            {
                instance.AddComponent<Damageable>();
            }

            EnemyController controller = instance.GetComponent<EnemyController>();
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (controller == null)
            {
                controller = instance.AddComponent<EnemyController>();
            }
            WeakpointController weakpoint =
                instance.GetComponentInChildren<WeakpointController>(true);
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (weakpoint == null)
            {
                var weakpointObject = new GameObject("Weakpoint", typeof(CircleCollider2D));
                weakpointObject.transform.SetParent(instance.transform, false);
                weakpoint = weakpointObject.AddComponent<WeakpointController>();
            }

            controller.Spawn(config, enemyId, hitTargetId, timestamp, weakpoint);
            controller.CompleteSpawn(timestamp);
            return controller;
        }

        // 处理 ConfigurePresentation 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private EnemyBodyView ConfigurePresentation(
            GameObject actor,
            in LevelSpawnRequest request)
        {
            SpriteRenderer[] renderers = actor.GetComponentsInChildren<SpriteRenderer>(true);
            SpriteRenderer primary = null;
            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            for (int index = 0; index < renderers.Length; index++)
            {
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (renderers[index].sprite == null)
                {
                    continue;
                }

                renderers[index].sortingOrder = 10;
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (ColorUtility.TryParseHtmlString(request.Modifier.TintHex, out Color tint))
                {
                    renderers[index].color = tint;
                }

                primary ??= renderers[index];
            }

            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (primary == null)
            {
                throw new InvalidOperationException(
                    $"Enemy '{request.EnemyId}' must expose a configured SpriteRenderer.");
            }

            EnemyBodyView body = actor.GetComponent<EnemyBodyView>();
            if (body == null) body = actor.AddComponent<EnemyBodyView>();
            EnemyConfig enemy = config.GetEnemy(request.EnemyId);
            body.Configure(enemy, primary, EnemyBehaviorDefinition.Create(config, enemy.BehaviorId));
            return body;
        }

        // 仅在敌人与主角身体碰撞体相交时消费配置中的接触伤害。
        private void ApplyContactDamage(
            ActiveEnemy item,
            bool touchingPlayer,
            double gameplayTimestamp)
        {
            long damage = item.Controller.Definition.ContactDamage;
            if (!touchingPlayer || damage <= 0L || player.Current.IsDead)
            {
                return;
            }

            player.ApplyDamage(
                damage,
                gameplayTimestamp,
                $"contact:{item.Controller.Definition.EnemyId}");
        }

        // 使用缓存的身体碰撞体做无分配接触检查。
        private bool IsTouchingPlayer(ActiveEnemy item)
        {
            return item.BodyCollider.enabled &&
                   playerBody.enabled &&
                   item.BodyView.ContactBounds.Intersects(playerBody.bounds);
        }

        // 推进真实投射物，并在安全边界外通知会话处理反弹致死与实体回收。
        private void AdvanceProjectiles(double gameplayTimestamp)
        {
            projectileDefeatedIds.Clear();
            projectiles.Advance(
                gameplayTimestamp,
                TryResolveReflectedProjectileImpact,
                TryAbsorbHostileProjectile);
            for (int index = 0; index < projectileDefeatedIds.Count; index++)
            {
                EnemyDefeatedByProjectile?.Invoke(projectileDefeatedIds[index]);
            }
        }

        private bool TryAbsorbHostileProjectile(
            ProjectileController projectile,
            Vector2 previousReferencePosition,
            Vector2 desiredReferencePosition)
        {
            bool absorbed = squareWall.TryAbsorbHostileProjectile(
                projectile,
                previousReferencePosition,
                desiredReferencePosition);
            if (absorbed)
            {
                SquareWallBlocked?.Invoke();
            }

            return absorbed;
        }

        // 每个圆阵节拍重新查询活动敌人，因此后来进入者会受伤，离开者会立即停止。
        private void ApplyCircleDamageTick(
            PersistentFieldSnapshot snapshot,
            double gameplayTimestamp)
        {
            fieldDefeatedIds.Clear();
            long[] ids = GetActiveIds();
            for (int index = 0; index < ids.Length; index++)
            {
                ActiveEnemy item = active[ids[index]];
                if (!item.Controller.IsAlive ||
                    !CircleFieldGeometry.ContainsTarget(
                        snapshot.SpatialResult,
                        GetBodyReferenceCenter(item),
                        item.BodyView.HitRadiusReferencePixels))
                {
                    continue;
                }

                if (item.BehaviorSnapshot.IsBombHazard)
                {
                    TriggerBomb(ids[index], item, "circle_field", gameplayTimestamp);
                    continue;
                }

                if (item.Behavior.TryReveal(EnemyRevealReason.CircleField, gameplayTimestamp))
                {
                    ApplyBehaviorSnapshot(item, item.Behavior.Advance(gameplayTimestamp));
                }

                EnemyDamageResult damage = item.Controller.ApplyDamage(
                    snapshot.CircleDamage.TickDamage,
                    $"field:{snapshot.FieldId}",
                    Math.Max(ActorTimestamp(), item.Controller.State.LastTimestamp));
                if (damage.DeathTriggered)
                {
                    fieldDefeatedIds.Add(ids[index]);
                }
            }

            for (int index = 0; index < fieldDefeatedIds.Count; index++)
            {
                EnemyDefeatedByField?.Invoke(fieldDefeatedIds[index]);
            }
        }

        // 反弹后的玩家归属投射物碰到敌人身体时，沿用T370伤害来源和敌人伤害入口。
        private bool TryResolveReflectedProjectileImpact(
            ProjectileController projectile,
            double gameplayTimestamp)
        {
            long[] ids = GetActiveIds();
            for (int index = 0; index < ids.Length; index++)
            {
                ActiveEnemy item = active[ids[index]];
                if (!item.Controller.IsAlive ||
                    !item.BodyCollider.enabled ||
                    !projectile.HitCollider.Distance(item.BodyCollider).isOverlapped)
                {
                    continue;
                }

                var targetOwner = new ProjectileOwner(
                    ProjectileFaction.Enemy,
                    item.Controller.Damage.HitTargetId);
                if (!projectile.TryResolveImpact(targetOwner, out ProjectileImpactResult impact))
                {
                    continue;
                }

                if (item.BehaviorSnapshot.IsBombHazard)
                {
                    TriggerBomb(ids[index], item, "reflected_projectile", gameplayTimestamp);
                    return true;
                }

                double actorTimestamp = Math.Max(
                    ActorTimestamp(),
                    item.Controller.State.LastTimestamp);
                EnemyDamageResult damage = item.Controller.ApplyProjectileDamage(
                    impact.DamageSource,
                    actorTimestamp);
                if (damage.DeathTriggered)
                {
                    projectileDefeatedIds.Add(ids[index]);
                }

                return true;
            }

            return false;
        }

        // 特殊行为快照是命中资格、移动攻击门和表现的唯一同步点。
        private static void ApplyBehaviorSnapshot(
            ActiveEnemy item,
            in EnemyBehaviorSnapshot snapshot)
        {
            item.BehaviorSnapshot = snapshot;
            item.Controller.SetDirectStrokeTargetable(snapshot.DirectStrokeTargetable);
            item.BehaviorView?.Show(snapshot);
        }

        // 玩家伤害只让炸弹反噬一次；实际实体回收交给会话更新关卡活动集合后完成。
        private bool TriggerBomb(
            long entityId,
            ActiveEnemy item,
            string source,
            double gameplayTimestamp)
        {
            if (!item.Behavior.TryTriggerBomb(gameplayTimestamp))
            {
                return false;
            }

            ApplyBehaviorSnapshot(item, item.Behavior.Advance(gameplayTimestamp));
            player.ApplyDamage(
                item.Behavior.Definition.BacklashDamage,
                gameplayTimestamp,
                $"bomb:{source}:{item.Controller.Definition.EnemyId}");
            BombTriggered?.Invoke(entityId);
            return true;
        }

        // Boss关卡任一时刻只允许一个活动Boss；这里按稳定实体顺序解析它。
        private ActiveEnemy FindActiveBoss(long[] ids)
        {
            for (int index = 0; index < ids.Length; index++)
            {
                ActiveEnemy item = active[ids[index]];
                if (!item.IsPooled && item.Controller.IsAlive)
                {
                    return item;
                }
            }

            return null;
        }

        // 使用缓存首帧主体中心，而非脚底锚点；Transform换算不依赖本帧物理同步是否已执行。
        private Vector2 GetBodyReferenceCenter(ActiveEnemy item) => root.InverseTransformPoint(item.BodyView.Center);

        private EncounterRouteRuntime CreateRoute(in LevelSpawnRequest request, EnemyBodyView body)
        {
            var definition = request.Route.Route;
            double left = 0, right = referenceWidth;
            double bottom = definition.BottomNormalized * referenceHeight, top = definition.TopNormalized * referenceHeight;
            if (battleCamera != null)
            {
                Rect safe = Screen.safeArea;
                float depth = Vector3.Dot(root.position - battleCamera.transform.position, battleCamera.transform.forward);
                Vector3 minimum = root.InverseTransformPoint(battleCamera.ScreenToWorldPoint(new Vector3(safe.xMin, safe.yMin, depth)));
                Vector3 maximum = root.InverseTransformPoint(battleCamera.ScreenToWorldPoint(new Vector3(safe.xMax, safe.yMax, depth)));
                left = Math.Max(left, minimum.x); right = Math.Min(right, maximum.x);
                bottom = Math.Max(bottom, minimum.y); top = Math.Min(top, maximum.y);
            }
            Physics2D.SyncTransforms();
            Vector2 center = root.InverseTransformPoint(playerBody.bounds.center);
            Vector2 half = root.InverseTransformVector(playerBody.bounds.extents);
            return new EncounterRouteRuntime(request.Route, request.Position.X, request.Position.Y,
                referenceWidth, left, right, bottom, top, body.Layout.ReferenceWidth / 2, body.Layout.ReferenceHeight / 2,
                body.Layout.ReferenceWidth * body.Layout.ContactScale / 2, body.Layout.ReferenceHeight * body.Layout.ContactScale / 2,
                center.x, center.y, half.x, half.y);
        }

        private void PlaceBody(ActiveEnemy item, EncounterRouteSample sample)
        {
            Vector2 offset = GetBodyReferenceCenter(item) - (Vector2)item.GameObject.transform.localPosition;
            item.GameObject.transform.localPosition = new Vector3((float)sample.X - offset.x, (float)sample.Y - offset.y, 0);
        }

        private bool RouteAllowsAttack(ActiveEnemy item)
        {
            if (item.Route == null) return true;
            Vector2 center = GetBodyReferenceCenter(item);
            return item.Route.CanAttack(center.x, center.y);
        }

        private void AdvanceRoute(ActiveEnemy item, double elapsed, double gameplayTimestamp, double actorTimestamp, long id)
        {
            double delta = Math.Max(0, elapsed - item.RouteClockTime) * item.Controller.MovementMultiplier;
            item.RouteClockTime = elapsed;
            if (delta <= 0) return;
            Vector2 previous = GetBodyReferenceCenter(item);
            var proposed = item.Route.Sample(item.Route.Age + delta);
            Vector2 desired = new Vector2((float)proposed.X, (float)proposed.Y);
            if (squareWall.TryConstrainMovement(previous, desired, item.BodyView.ContactRadiusReferencePixels, out _))
            {
                // 保留上一个安全采样点且不提交时间；减速结束/墙消失均从这里继续，不能跳到未走过的路线年龄。
                SquareWallBlocked?.Invoke();
                if (item.BehaviorSnapshot.VisibilityPhase == EnemyVisibilityPhase.Hidden &&
                    item.Behavior.TryReveal(EnemyRevealReason.SquareWall, gameplayTimestamp))
                {
                    ApplyBehaviorSnapshot(item, item.Behavior.Advance(gameplayTimestamp));
                    item.Controller.ApplyBuff(config.GetBuff(ConfigIds.Buffs.BuffStun), item.Behavior.Definition.RevealStunSeconds,
                        "behavior:square_wall_reveal", Math.Max(actorTimestamp, item.Controller.State.LastTimestamp));
                }
            }
            else
            {
                item.Route.Commit(delta);
                PlaceBody(item, proposed);
            }
            var current = item.Route.Current;
            Vector2 playerCenter = root.InverseTransformPoint(playerBody.bounds.center);
            if (item.Behavior.TryRevealByProximity(current.X, current.Y, playerCenter.x, playerCenter.y, gameplayTimestamp))
                ApplyBehaviorSnapshot(item, item.Behavior.Advance(gameplayTimestamp));
            item.RouteCue?.Show(GetBodyReferenceCenter(item), playerCenter, current.Preparing);
            if (current.Exited) naturallyExpiredIds.Add(id);
        }

        // 处理 ResolveSupportTarget 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private ISkillEffectTarget ResolveSupportTarget(string targetId)
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (string.IsNullOrEmpty(targetId))
            {
                return null;
            }

            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            foreach (ActiveEnemy item in active.Values)
            {
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (string.Equals(item.Target.TargetId, targetId, StringComparison.Ordinal))
                {
                    return item.Target;
                }
            }

            return null;
        }

        // 处理 FindSupportTargetId 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private string FindSupportTargetId(long[] ids)
        {
            // 逐项装配或释放会话资源，保持创建与回收顺序一致。
            for (int index = 0; index < ids.Length; index++)
            {
                ActiveEnemy item = active[ids[index]];
                // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
                if (item.Target.IsAlive)
                {
                    return item.Target.TargetId;
                }
            }

            return string.Empty;
        }

        // 获取 GetActiveIds 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private long[] GetActiveIds()
        {
            var ids = new long[active.Count];
            active.Keys.CopyTo(ids, 0);
            Array.Sort(ids);
            return ids;
        }

        // 处理 UnitSelection 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static double UnitSelection(long value)
        {
            unchecked
            {
                ulong mixed = ((ulong)value * 11400714819323198485UL) >> 11;
                return mixed * (1d / 9007199254740992d);
            }
        }

        // 处理 ActorTimestamp 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static double ActorTimestamp()
        {
            return Time.timeAsDouble;
        }

        // 处理 ReadReference 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private static float ReadReference(IConfigProvider configProvider, string key)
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

        // 处理 ThrowIfDisposed 对应的入口装配逻辑，并维护会话所有权和跨场景边界。
        private void ThrowIfDisposed()
        {
            // 检查入口状态、依赖或生命周期边界，避免重复装配和悬空引用。
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(ProductionBattleWorld));
            }
        }

        // 定义 ActiveEnemy 的入口装配契约，集中管理场景、服务与战斗会话所有权。
        private sealed class ActiveEnemy
        {
            // 初始化 ActiveEnemy，并建立生产入口或战斗会话的依赖关系。
            public ActiveEnemy(
                in LevelSpawnRequest request,
                EnemyController controller,
                EnemySkillEffectTarget target,
                bool isPooled,
                in EnemyArchetypeSpawnResult pooled,
                GameObject gameObject,
                Collider2D bodyCollider,
                EnemyBodyView bodyView,
                EnemyBehaviorRuntime behavior,
                EnemyBehaviorView behaviorView)
            {
                Request = request;
                Controller = controller;
                Target = target;
                IsPooled = isPooled;
                Pooled = pooled;
                GameObject = gameObject;
                BodyCollider = bodyCollider ??
                    throw new ArgumentNullException(nameof(bodyCollider));
                BodyView = bodyView ?? throw new ArgumentNullException(nameof(bodyView));
                Behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
                BehaviorView = behaviorView;
                MovementClock = new EnemyMovementAgeClock();
            }

            public LevelSpawnRequest Request { get; }
            public EnemyController Controller { get; }
            public EnemySkillEffectTarget Target { get; }
            public bool IsPooled { get; }
            public EnemyArchetypeSpawnResult Pooled { get; }
            public GameObject GameObject { get; }
            public Collider2D BodyCollider { get; }
            public EnemyBodyView BodyView { get; }
            public EnemyBehaviorRuntime Behavior { get; }
            public EnemyBehaviorView BehaviorView { get; }
            public EnemyBehaviorSnapshot BehaviorSnapshot { get; set; }
            public double InkSafeBefore { get; set; }
            public EnemyMovementAgeClock MovementClock { get; }
            public EncounterRouteRuntime Route { get; set; }
            public EnemyRouteCueView RouteCue { get; set; }
            public double RouteClockTime { get; set; }
        }
    }
}

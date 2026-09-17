# CONFIG_SCHEMA：配置表冻结契约

## 1. 版本与唯一真相源

- 当前冻结版本：`schemaVersion = 18`、`contentVersion = 0.22.0-sample`。
- 正式内容唯一源：`Design/Config/GameConfig.xlsx`。
- `config/一笔镇妖_游戏配置表模板.xlsx` 只是随正式源同步的示例镜像，不接受独立内容修改。
- `Assets/_Game/Config/Generated/gameplay_config.json`和`gameplay_config.hash`由T250导出器生成，是可审查、可构建的只读Runtime快照与hash旁车。
- `Assets/_Game/Scripts/Config/Generated/ConfigIds.g.cs`由同一模型生成，并位于`OneStrokeDemon.Config`程序集作用域；生成文件不得手工编辑。
- Unity Runtime只读取JSON，不解析xlsx。Inspector、ScriptableObject和C#都不能保存第二套平衡数据。
- Unity对象引用由后续 `AssetRegistrySO` 按 `assetKey` 提供；配置只保存稳定键，不保存GUID、资源路径或对象引用。

## 2. 数据所有权

| 数据 | 负责人 | 变更规则 |
|---|---|---|
| Sheet、表头、字段类型、主键、ID/枚举/外键契约 | 程序与策划共同审批 | 属于API变更，必须同步工作簿、FieldDictionary、Schema、导出器、DTO、校验、文档和测试。 |
| 玩法内容、数值、关卡、波次、敌人、技能、教程和文案 | 策划 | 只修改正式工作簿，通过导出和校验进入Runtime。 |
| `assetKey`命名与AssetManifest记录 | 策划与美术共同维护 | 键必须稳定；Unity对象绑定由AssetRegistry维护。 |
| JSON、hash、生成ID常量 | 构建工具 | 只生成、不可手工编辑；同输入必须字节一致。 |
| 规则算法、DTO和策略注册表 | 程序 | 不复制工作簿中的平衡值。 |
| Inspector/ScriptableObject | 程序与美术 | 仅保存Unity资源/场景引用和明确的调试兜底。 |

## 3. 工作簿物理结构

- 工作簿固定38个Sheet：1个 `README` 加37个数据Sheet；名称和顺序属于契约。
- 每个数据Sheet第1行为标题、第2行为说明、第3行为策划阅读用中文字段名、第4行为唯一英文API表头、第5行起为数据。
- 首字段为空的整行视为空白行并忽略；数据区中间不得插入“看似空白但带业务值”的行。
- `README` 的示例条目摘要只用于人工阅读；公式及缓存结果都不进入JSON。
- `FieldDictionary` 有380条记录，完整描述其余36个数据Sheet（包括 `MultiTouchGestures`、`Enums`、`FeedbackCues`、`StrokeTrailStyles`、`PersistentFields`、`EnemyBehaviors` 和四张无尽内容表），但不递归描述自身。`FieldDictionaryRow` 的JSON结构由Schema直接定义。
- 表头是API，顺序必须与Schema `$defs/*Row.properties`、`required`及样例JSON对象字段一致。

## 4. Sheet、主键与分组

| Sheet | 行主键或组合键 | 分组/引用语义 | 内容 |
|---|---|---|---|
| Global | key | — | 全局阈值、预算、时间、上限 |
| Players | playerId | — | 玩家基础值与默认架势 |
| Stances | stanceId | `damageFormulaId`引用伤害公式；`strokeTrailStyleId`引用画笔样式 | 刀/符架势倍率、公式、画笔样式与资源 |
| StrokeRules | ruleId | — | 笔势阈值与命中半径 |
| MultiTouchGestures | gestureId | `skillId`引用技能；`fingerCount+direction`唯一 | 并发Touch上下滑或双指向内合拢的识别阈值及稳定技能映射 |
| DamageFormulas | formulaId | — | 伤害与连斩公式参数 |
| DefenseRules | defenseRuleId | — | 护甲、蓄力/架势门、破甲 |
| WeakpointRules | weakpointRuleId | — | 弱点位置、窗口、倍率 |
| MovePatterns | movePatternId | — | 移动策略参数 |
| Enemies | enemyId | attackSetId引用攻击分组；behaviorId引用特殊行为 | 敌人主数据、策略ID与可组合行为ID |
| EnemyAttacks | attackId | attackSetId+order形成连续攻击组 | 前摇、伤害、弹幕、打断窗口 |
| Projectiles | projectileId | — | 弹道、切断、反弹 |
| Buffs | buffId | — | 状态效果与叠层 |
| Skills | skillId | effectGroupId引用效果组 | 触发、CD、能量、效果组 |
| SkillEffects | effectGroupId+order | order在组内从1连续；`ActivateField`以`fieldId`引用场域 | 有序效果链与持续场域激活 |
| Levels | levelId | rewardTableId/tutorialId引用分组 | 关卡入口、背景、奖励和星级 |
| Waves | waveId | levelId+order形成关卡内连续波次 | 波次条件、时间和顺序 |
| SpawnPoints | spawnPointId | levelId允许受控通配符 | 归一化出生位置、抖动和朝向 |
| EnemyModifiers | modifierId | — | 普通/精英出生修饰倍率 |
| Spawns | spawnId | — | 出生时间、位置、数量和模式 |
| BossPhases | bossPhaseId | enemyId+order形成连续阶段 | 阶段条件、策略与进入动作 |
| Rewards | rewardTableId+order | order在奖励表内从1连续 | 评分、解锁和预留货币 |
| Tutorials | tutorialId+order | order在教程内从1连续 | 事件驱动教学步骤 |
| Texts | textKey | — | 中文和英文文案 |
| AudioCues | audioKey | — | 音频资源键与并发参数 |
| VfxCues | vfxKey | — | VFX资源键、生命期和池预热 |
| AssetManifest | assetKey | — | 配置期预期资源键与类型 |
| Enums | enumType+value | enumType内value唯一 | 策划枚举字典 |
| FieldDictionary | sheet+field | 不自描述 | 字段类型、约束与说明 |
| FeedbackCues | feedbackId | `vfxKey/audioKey`引用提示表 | 事件反馈的停顿、闪白、震屏、数字、特效、音频和震动强度 |
| StrokeTrailStyles | styleId | `chargeVfxAssetKey`引用Prefab资源 | 画笔三层颜色/宽度、确定性电弧参数与蓄力特效资源 |
| PersistentFields | fieldId | `gestureType`当前只接受Circle/Square | 持续场域的笔势映射、寿命、预热、同类替换；Square配置墙耐久/阻挡表现，Circle配置周期伤害/Tick与圆阵表现 |
| EnemyBehaviors | behaviorId | `Enemies.behaviorId`引用；behaviorType选择规则 | 普通、隐身幽灵和炸弹危险目标的Gameplay时钟、反制、反噬与提示表现参数 |
| EndlessStages | stageId | `levelId+order`形成无尽关内连续阶段 | 阶段起始时间、活动上限、威胁预算、遭遇间隔和倍率上限 |
| EnemyPools | poolId+order | `enemyId/modifierId`引用敌人与出生修饰 | 导演模板槽位可抽取的敌人候选、权重与威胁成本 |
| EncounterTemplates | templateId | `levelId`引用无尽关；`order`稳定排序 | 遭遇权重、冷却、危险标签、启用状态及休整/压力类型 |
| EncounterSlots | templateId+order | 每个启用非休整模板的有序出生槽位 | 敌人池、出生点、延迟、位置偏移和倍率；明确描述整组空间阵型 |

`attackSetId`、`effectGroupId`、`rewardTableId`和 `tutorialId` 是分组ID；引用校验要求目标组至少存在一行，不能把分组字段单独误判为行主键。

## 5. 字段、空值与类型

- Schema `required` 表示JSON对象必须包含该属性；即使业务字段可空，属性也必须输出。
- FieldDictionary的字符串列 `required` 只允许 `"true"` 或 `"false"`，表示Excel单元格是否必须非空。这与Schema的属性存在性不是同一概念。
- FieldDictionary `type` 只允许 `string`、`int`、`float`、`bool`；`min/max`允许小数。
- 可空字符串导出为 `""`；可空 `int/float/bool` 导出为 `null`。不得把空字符串静默转换为0或false。
- 所有字符串先Trim；小数点固定为 `.`；数值解析使用InvariantCulture；时间统一为秒。
- Safe Area归一化坐标范围为0～1；参考像素字段以1920×1080参考坐标解释，不使用设备DPI。
- `Global` 是带判别字段的联合：每行 `valueType` 对应的 `intValue/floatValue/stringValue/boolValue` 中必须恰好一个非空，且必须是与 `valueType` 同名的值列。因此这四列在FieldDictionary中均为可空。
- 一对多关系使用子表，不在单元格中嵌套JSON。仅明确标注的轻量字符串列表可使用英文逗号，导出时逐项Trim并保持声明顺序。

## 6. ID与命名空间

- 稳定ID/Key必须匹配 `^[a-z][a-z0-9_]*$`，区分大小写，发布后不可复用为其他语义。
- 枚举值不是ID；枚举值使用 `Enums` 中声明的大小写，禁止自动改写大小写或接受未知值。
- 不同命名空间互相独立。`enemyId`、`displayNameKey`和 `assetKey` 不要求同名；修正玩法ID不得顺带改文案键或资源键。
- 当前生产关卡目录只有`lv_001_tutorial`与`lv_002_endless`；后者是`mode=Endless`的无尽关。旧`lv_002_cave`仅由v4存档迁移识别，不再属于配置ID目录。`lv_003_boss`不再是关卡入口，但Boss敌人ID `boss_tomb_king`及其攻击/阶段内容保留为当前禁用、可选开启的无尽压力模板。
- `text_level_001`、`reward_level_001`、`tutorial_level_001`和 `boss_tomb_armor_king`（资源键）属于各自独立命名空间，不因上述玩法ID修正而改名。
- `*` 不是普通ID，只允许作为 `SpawnPoints.levelId`，表示所有关卡可使用该出生点；其他Sheet/字段出现 `*` 必须失败。

## 7. 外键契约

FieldDictionary `foreignKey` 使用以下三种形式：

1. `Sheet.field`：普通或分组外键。空值仅在该字段 `required=false` 时允许；非空值必须在目标字段集合中存在。
2. `conditional`：仅用于 `Rewards.rewardId`，按同一行 `rewardType` 分派：
   - `UnlockLevel`：必须存在于 `Levels.levelId`；
   - `UnlockFeature`：MVP保留的外部命名空间，必须匹配 `feature_[a-z0-9_]+`；
   - `ScoreToken`：MVP保留的外部命名空间，必须匹配 `token_[a-z0-9_]+`；
   - 未登记的rewardType必须失败，不能跳过校验。
3. `SpawnPoints.levelId -> Levels.levelId` 的唯一例外：值为 `*` 时跳过目标存在性检查，但仍执行通配符作用域检查。

外键必须在整份工作簿解析完成后统一校验；任何缺失都阻止整包进入战斗，不能半应用。

T360新增的`Stances.damageFormulaId -> DamageFormulas.formulaId`是必填普通外键。调用方只提供架势ID，Runtime规则工厂必须沿此外键选择公式；禁止在C#维护“刀/符→公式ID”的第二映射。

T698新增的`Stances.strokeTrailStyleId -> StrokeTrailStyles.styleId`也是必填普通外键。颜色、宽度倍率和分支参数必须沿此外键解析；Prefab、Inspector和代码不得复制样式数值。

T699F新增的`StrokeTrailStyles.chargeVfxAssetKey -> AssetManifest.assetKey`是必填普通外键，且语义校验要求目标`assetType=Prefab`。运行时必须沿该键从AssetRegistry取得蓄力特效，不得在场景、Inspector或代码维护样式到Prefab的第二映射。

T699R新增的`Enemies.behaviorId -> EnemyBehaviors.behaviorId`是必填普通外键。普通敌人显式引用`behavior_none`；特殊行为必须按behaviorId组合，运行时不得从enemyId、Prefab名或资源键推断隐身/炸弹语义。

T699S新增的无尽关系均为普通或分组外键：`EndlessStages.levelId`与`EncounterTemplates.levelId`引用`Levels.levelId`，`EnemyPools.enemyId/modifierId`引用敌人和修饰，`EncounterSlots.templateId/poolId/spawnPointId`引用模板、敌人池与出生点。只有`Levels.mode=Endless`的关卡可以拥有阶段/模板且不得拥有Wave；只有`Timeline`关卡可以拥有Wave且必须至少一波。

## 8. 稳定排序与contentHash

- JSON顶层属性顺序固定为：`schemaVersion`、`contentVersion`、`contentHash`，随后按工作簿中的36个数据Sheet顺序使用lowerCamelCase数组名。
- 简单表按行主键Ordinal升序；组合表按组合键依次升序。
- 玩法分组表的稳定顺序为：EnemyAttacks按 `attackSetId, order, attackId`；SkillEffects按 `effectGroupId, order`；Waves按 `levelId, order, waveId`；EndlessStages按`levelId, order, stageId`；EnemyPools按`poolId, order`；EncounterTemplates按`levelId, order, templateId`；EncounterSlots按`templateId, order`；BossPhases按 `enemyId, order, bossPhaseId`；Rewards按 `rewardTableId, order`；Tutorials按 `tutorialId, order`。
- Enums按 `enumType, value`；FieldDictionary按固定Sheet顺序和该Sheet表头顺序。排序不得依赖当前Excel行号、系统区域设置或字典遍历顺序。
- `contentHash` 为小写64位SHA-256，输入是排除 `contentHash` 属性后的完整配置对象：对象键递归按Ordinal升序、数组保持上述稳定导出顺序、UTF-8无BOM、紧凑JSON无多余空白、Unicode直接写入UTF-8并只做JSON必要转义、数字使用不带区域格式的最短合法表示。
- 生成时间只写日志，不写入内容或hash。相同输入连续两次导出必须字节完全相同。
- hash旁车固定为64位小写`contentHash`加单个LF，不带BOM或其他元数据。
- `ConfigIds.g.cs`固定由配置定义表的稳定主键/Key及导出器登记的分组ID生成；集合和值均按Ordinal排序，标识符冲突必须失败。文件同时嵌入schema/content/hash和当前ID组/常量计数，使Unity编译测试可核对三生成物同源。

## 9. 必须校验

- 37个Sheet名称/顺序、每个表头、FieldDictionary覆盖和Schema定义一致。
- 主键/组合键唯一；FieldDictionary必填字段非空；类型、范围、布尔、枚举和Trim规则有效。
- 全部普通、分组、通配符和conditional外键符合第7节。
- SkillEffects、EnemyAttacks、Waves、EndlessStages、EnemyPools、EncounterTemplates、EncounterSlots、Rewards、Tutorials和BossPhases的组内order从1连续且不重复。
- Timeline的Level → Wave → Spawn完整；Endless关卡至少有一个从0秒开始的阶段和一个启用模板，且不允许Wave；时间非负；星级阈值严格递增。
- 无尽阶段起始时间严格递增，活动上限、预算、倍率与间隔合法；启用模板必须可由预算容纳，非休整模板必须有槽位，休整模板不得有槽位。炸弹模板最多一只、不得与其他实体重叠，模板首个威胁与玩家之间必须满足反应距离；禁用Boss压力模板不进入抽取集合。
- Boss阶段覆盖1到0，阈值严格递减、前后相接且无重叠/空洞。
- 敌人引用的策略ID/特殊行为ID、`EnemyBehaviorType`、`EffectType`执行器和`TargetType`选择器由代码显式注册；工作簿Enums、JSON Schema和导出器注册集合必须精确一致；文案、音频、VFX和资源键存在。
- 任意错误都阻止整份配置进入战斗；错误必须定位Sheet、Excel行、字段和稳定错误码。

## 10. Runtime约定

- JSON根包含 `schemaVersion`、`contentVersion`、`contentHash` 和36个表数组。
- `GameplayConfigService` 启动时一次性反序列化、校验版本并构建只读索引。
- 业务代码通过 `IConfigProvider.GetEnemy(id)` 等API访问，不直接遍历或修改原始DTO。
- 启动日志打印配置来源、版本、hash、记录数和校验摘要。
- 业务代码可使用`ConfigIds`避免魔法字符串，但常量只表达稳定ID，不复制配置数值或对象引用；Runtime仍以JSON索引为内容真相。

## 11. T360命中结算公式

- `DamageContext`只携带一次已排序命中的stroke/target、已识别笔势、架势、弱点标记、连斩数和外部时间戳；不读取`Time`、全局随机或敌人MonoBehaviour状态。
- 方向成立条件为：`requiredGestureType=Any`或与本笔势相等，并且`requiredStanceId`为空或与当前架势相等。成立倍率取`DefenseRules.breakDamageMultiplier`；失败倍率取`DamageFormulas.wrongDirectionMultiplier × DefenseRules.wrongGestureDamageMultiplier`，同时发布该防御表行的`reflectDamage`。
- 弱点倍率仅在命中弱点时取`DamageFormulas.weakpointMultiplier × WeakpointRules.damageMultiplier`；弱点能量/评分加值和`interruptAttack`也只在该分支生效。
- 连斩倍率为`min(1 + (comboCount - 1) × comboStep, comboMaxMultiplier)`。`ComboService`按T350稳定命中顺序逐目标递增，同一笔多目标会形成连续计数；相邻命中间隔小于或等于`Global.combo_timeout_sec`时延续，超过时从1重启。
- 暴击由注入的`IRandomSource`在`[0,1)`取值并与`criticalChance`比较，只把`criticalMultiplier`乘到伤害；不允许调用Unity全局随机。
- 原始伤害为`baseDamage × Stances.damageMultiplier × 方向倍率 × 弱点倍率 × 连斩倍率 × 暴击倍率`。
- 原始评分为`(scorePerHit + 弱点评分加值) × 方向倍率 × 连斩倍率 + 原始伤害 × scorePerDamage`。因此伤害、命中、方向、弱点和同笔多目标都会进入T360评分；弹反、无伤与剩余时间由各自后续任务接入，不能在这里预判。
- 原始能量收益为`(energyPerHit + 弱点能量加值) × 方向倍率 × 连斩倍率`。T360只累计“已赚取能量”；玩家当前能量、上限和技能消耗归T400。
- 伤害、评分和能量分别在所有乘法/加法完成后用`MidpointRounding.AwayFromZero`取整为非负`long`；非有限值或溢出必须失败，不允许隐式截断或部分发布。

## 12. T370敌方投射物运行时语义

- `ProjectileRuleSetFactory`只通过`IConfigProvider.GetProjectile(projectileId)`映射`Projectiles`现有字段；速度、寿命、伤害、命中半径、切断/反弹开关、所需架势、移动策略ID和资源键均不得在Prefab、Inspector或控制器中复制。
- 玩家笔迹先检查`requiredStanceId`：为空时任意架势可交互，非空时必须与当前架势Ordinal相等。架势不匹配只发布`RequiredStanceMismatch`，投射物继续保持原归属、方向、寿命和伤害来源。
- 架势通过后按固定优先级解释两个独立布尔量：`reflectable=true`为反弹；否则`cuttable=true`为切断；两者都为false为不可切断。两者都为true时反弹优先，避免同一次笔迹既反弹又回收。
- 初始归属由生成攻击的运行时实体传入；来源保存`currentOwner`与不可变`originalOwner`。反弹把`currentOwner`切到划动玩家、保留原敌方实体并递增反弹次数，同时把显式运动方向取反；反弹后的玩家归属投射物不再接受同阵营笔迹。
- 伤害来源由`projectileId`、表内`damage`、当前归属、原始归属和反弹次数共同组成。敌方投射物只能伤玩家阵营；反弹后只能伤敌方阵营，命中同阵营不消费投射物。
- `ProjectileController`只按调用方给出的参考像素位置/单位方向、表内`speedRefPxSec`与外部`deltaSeconds`做确定性Transform位移，不使用`Rigidbody2D.AddForce`或随机物理力；达到`lifeSec`边界时回收。
- 切断、有效碰撞、寿命到期或显式回收都先生成不可变快照，再清空规则、归属、参考空间、位置、方向、已过时间与`ProjectileHitTarget` ID，禁用并清空Stroke Collider状态，重置Transform并停用GameObject。再次生成必须由新配置和新初始归属完整覆盖；通用池容量、预热与泄漏检测见第17节。

## 13. T400玩家战斗状态与架势切换语义

- `PlayerCombatSettingsFactory`只从`Players`行映射`maxHp`、`maxEnergy`、`defaultStanceId`和`hitInvulnSec`；玩家初始HP等于配置上限，当前能量从战斗语义的空槽开始，不允许Inspector或Prefab复制数值。T699N已删除玩家到终极技能的配置外键；通用能量仍可由普通技能消费，但HUD不再展示终极蓄能。
- `PlayerCombatModel`是无`MonoBehaviour`依赖的纯状态模型。有效伤害把HP夹到0；成功受击后在`hitInvulnSec`内拒绝后续伤害，等于边界时允许再次受击。HP第一次从正数变为0时结果中的`DeathTriggered`为true，之后同帧或后续伤害都只返回`AlreadyDead`。
- T360 `DamageResult.energyAward`进入玩家当前能量时按`Players.maxEnergy`饱和，不溢出；技能消耗只能读取目标`Skills.energyCost`，能量不足、所需架势不匹配或玩家已死亡均不得部分扣除。T400只预留消耗结果，不执行技能CD或EffectGroup，后者属于T410。
- `StanceService`每次从目标`Stances`行构造不可变快照，公开伤害公式/倍率、幽魂倍率、切弹倍率、轨迹宽度、画笔样式ID、切换冷却、即时效果组与资源键。首次切换可立即发生；成功切入目标架势后使用该目标行的`switchCooldownSec`计算下一次可切换时刻，等于边界允许，重复点击当前架势或冷却内请求不发布切换事件。
- 成功切换立即更新唯一当前架势，并发布带`onSwitchEffectGroupId`的`StanceChanged`意图；T410只消费该意图执行配置效果链，不得在T400控制器中硬编码即时效果。玩家死亡后不能再切换架势。
- 当前架势ID必须直接传给T340 `StrokeTrailSettingsFactory`、T360 `DamageRuleSetFactory`和T370 `ProjectileCutResolver`。因此同一玩家状态切换后，轨迹宽度、伤害公式/倍率、`projectileCutMultiplier`快照及投射物`requiredStanceId`门在同一次调用后立即生效，不维护刀/符第二映射。
- `PlayerCombatController`只把纯模型结果转换为单调序号的`HpChanged`、`EnergyChanged`、`StanceChanged`和`Died`战斗事件；致死顺序固定为HP变化后死亡，同一玩家生命周期最多发布一次死亡事件。T400不修改场景/Prefab，也不实现自由移动、HUD、敌人状态机或技能效果执行。

## 14. T410技能与效果链运行时语义

- `SkillService`只从`Skills`读取触发类型、所需架势、能量、CD、笔势、输入窗和`effectGroupId`，再从`SkillEffects`读取组内连续`order`；执行前按order稳定排序并再次拒绝空组、断号、未知执行器/目标选择器和非法条件语法。`ExecuteEffectGroup`消费T400 `onSwitchEffectGroupId`等已经产生的非Skill效果组意图，并复用同一排序、校验和执行路径。新增由现有效果组成的技能只增加配置行，不新增技能专属`MonoBehaviour`或C#分支。
- `Gesture`触发必须收到调用方明确传入的有效笔势事件：配置笔势非`Any`时还必须Ordinal相等，`inputElapsedSeconds <= inputWindowSec`的边界有效。无效、超时、触发类型错误、冷却、架势错误、能量不足或玩家死亡都不部分扣能、不执行任何Effect；计时器不能代替有效笔势。`SkillTriggerType`当前只允许`Passive/Gesture/OnStanceSwitch`，不存在`Ultimate`。
- 成功激活在效果前通过T400原子扣能；相同技能在`timestamp < activatedAt + cooldownSec`时冷却，等于边界允许。效果异常视为配置/运行时致命错误，不静默跳过未知类型。
- `TargetType`解释固定为：`Target`取显式主目标；`NextStroke`与`Battle`为世界作用域；`EnemiesInRadius`、`LastStrokeTargets`、`EnemiesInsideGesture`使用调用方预计算标记；`AllEnemies`取存活敌方；`NormalEnemies`取非Boss敌方（含普通/精英）；`Boss`只取Boss。目标保持世界提供的稳定顺序，不按Unity对象遍历或反射重排。
- 显式`IEffectExecutor`注册表冻结12类：`Damage`、`Heal`、`ApplyBuff`、`RemoveArmor`、`Knockback`、`RepeatStroke`、`TimeScale`、`ExecuteBelowHpRatio`、`DamageMultiplier`、`IncrementCounter`、`PlayVfx`、`ClearProjectiles`。`ApplyBuff.durationSec > 0`覆盖Buff默认持续时间，否则读取`Buffs.durationSec`；其他伤害、倍率、时长、Buff/VFX/Audio键均只来自当前效果行。
- `condition`为空时执行；非空只允许`identifier`加`>=`、`<=`、`==`、`!=`、`>`或`<`和InvariantCulture数值（当前内容为`comboCount>=3`）。缺少调用方变量时条件不成立；语法非法必须在扣能前失败。
- `PlayerCombatModel.Heal`把存活玩家HP封顶到配置`Players.maxHp`并发布正数`HpChanged`；HP为0时返回`AlreadyDead`，治疗执行器不能复活。复活若进入范围必须另立配置和状态机合同。
- T699N已删除`skill_ultimate_seal`、`fx_ultimate_seal`及其专属资源/教程配置。通用执行器（包括`TimeScale`、`ClearProjectiles`等）仍可被其他配置效果组复用，不能因终极内容退出而删除通用能力。

## 15. T420通用敌人状态、伤害与弱点运行时语义

- T420不升级配置版本。`EnemyDefinitionFactory`只从`Enemies`及其`defenseRuleId/weakpointRuleId`外键映射HP、层级、移动/攻击策略ID、护甲、破甲效果、弱点窗/半径/倍率/奖励和资源键；`EnemyAttackTimelineFactory`只从敌人当前`attackSetId`分组内的`EnemyAttacks`行映射前摇、有效段、打断笔势/窗口与效果组。Prefab、Inspector和控制器不保存这些数值的副本。
- `EnemyStateMachine`是无`MonoBehaviour`依赖的纯规则，状态集合固定为`None/Spawn/Move/Windup/Attack/Recovery/Stun/Dead`。`cooldownSec`解释为从攻击开始到再次可攻击的完整周期，恢复时长为`cooldownSec - windupSec - activeSec`；配置若不能覆盖前摇与有效段则拒绝。外部单调时间戳可一次追赶多个状态边界。
- 弱点窗和攻击打断窗都以当前攻击开始时刻为零点，起止边界均包含。弱点Collider只在`WeakpointRules.windowStartSec <= elapsed <= windowEndSec`且状态为Windup/Attack时启用；一次T360弱点命中只有同时满足`interruptAttack=true`和`interruptStartSec/interruptEndSec`才打断。当前全部`EnemyAttacks.gestureInterruptType=Any`，因此不再附加方向或形状要求。
- 弱点/攻击行没有眩晕持续时间，因此弱点打断进入无限期`Stun`，必须由后续战斗/策略流程显式调用恢复；配置`Buffs.type=Stun`仍使用效果传入或Buff默认的配置时长，并在边界自动恢复。不得以Inspector常量或动画长度猜测替代缺失的配置时长。
- `EnemyDamageModel`先用`DefenseRules.armorHp`吸收来伤，溢出伤害进入HP；护甲从正数首次降为0时只发布一次该行`breakEffectGroupId`意图。HP首次归零只触发一次死亡，死亡后伤害与治疗不改变状态且治疗不能复活；回收清空HP、护甲、Buff、计数、攻击、弱点、时钟和目标ID后才允许复用。
- `EnemySkillEffectTarget`在Skills程序集把T410目标端口适配到通用敌人，支持伤害、治疗、Buff、破甲、击退意图、低血处决和计数；Actors不反向依赖Skills。移动/攻击/防御/支援策略见T430，对象池见第17节，Boss阶段覆盖攻击集/防御/弱点归T460。

## 16. T430敌人移动、攻击、防御与支援策略语义

- T699AA1不改变Schema、工作簿或生成物。T430定义仍表示原型路径；生产非Boss移动以`LevelSpawnRequest.Position`（来自出生点/槽位）替换实例起点。非循环保留配置终点并按实际距离计时，循环整体平移；不改配置速度/摆幅/频率。`SpawnPoints.lane/facing`仍不自动生成路线或朝向。完整组路线与最早伤害反应窗口尚待T699AA3，不应把本修复描述为已实现新导演数值。
- 配置合同升级为schema `4` / content `0.4.x`。`BuffType`新增`DamageReduction`；`buff_shield_50`、`fx_puppet_shield`和`text_buff_shield`分别冻结护盾Buff、支援效果与显示文案。该Buff按`max(0, 1 - magnitude * stacks)`组合来伤倍率，当前`magnitude=0.5`即减伤50%；持续时间和叠层只读取Buff/Effect配置，并在配置边界到期。
- `MovementStrategyRegistry`显式登记`Linear/Sine/Dive/Hover/Boss`，未知类型立即失败。起止归一化坐标投影到`Global.reference_width/reference_height`，基础速度为`Enemies.moveSpeedRefPxSec * MovePatterns.speedMultiplier`；循环路径使用往返进度，`Sine/Hover`只读取配置振幅与频率，`Dive`使用确定性二次缓入。采样器不拥有时间缩放常量，调用方必须在Root时停止推进移动时钟，并按Slow等配置效果缩放外部delta。
- `AttackStrategyRegistry`显式登记`Cooldown/Distance/Support/HpThreshold`。触发上下文只接收调用方已经判定的距离、支援目标和HP阈值事实，不在策略层猜测表中不存在的距离或比例；候选按配置`order`稳定、按`weight`选择。动作从当前攻击效果与弹体配置推导为近战、投射物、冲撞或支援，投射物伤害必须与攻击伤害合同一致，支援动作必须携带明确目标。
- `EnemyAttackTelegraph`在`BeginAttack`成功时先公开攻击种类、打断笔势、效果组与预期执行时刻；`EnemyStrategyRuntime`在T420状态机的`Windup -> Attack`边界恰好执行一次动作并关闭预警。动画事件可消费状态做表现，但不是伤害或支援生效的唯一真相。
- `DefenseRuleService`只把配置的防御笔势、架势门、命中/失败倍率、反伤值和破甲效果映射为不可变结果，不复制T360伤害公式，也不直接结算HP。对象池合同见第17节；敌人内容装配与Boss阶段覆盖仍分别属于T450和T460。

## 17. T440通用对象池、预热、耗尽与完整重置语义

- T440不改变JSON字段形状，保持schema `4`并把content升级为`0.5.x`。四类池的共享活动容量分别读取`Global.max_active_enemies`、`max_active_projectiles`、`max_active_vfx`和`damage_number_pool_size`；耗尽策略分别读取新增的`enemy_pool_exhaustion_policy`、`projectile_pool_exhaustion_policy`、`vfx_pool_exhaustion_policy`和`damage_number_pool_exhaustion_policy`，值只能是Enums登记的`Reject`或`ReuseOldest`。
- 敌人每ID预热数读取`Enemies.poolPrewarm`，VFX每Key预热数读取`VfxCues.poolPrewarm`，投射物每ID统一读取新增的`Global.projectile_pool_prewarm_per_type`，伤害数字默认池按`damage_number_pool_size`完整预热。预热只分配并彻底回收对象，不占活动容量；同一family下的不同ID池共享活动上限。
- `ObjectPoolService`与`IPoolable`位于无`MonoBehaviour`依赖的Core程序集。每次成功获取都发出包含pool/family、generation和单调激活序号的租约；显式释放验证对象所有权与精确租约，重复释放、未知对象和旧租约均不得影响当前对象。重开先回收全部活动租约再递增generation，泄漏报告只列出仍持有活动租约的对象。
- `Reject`在family达到活动容量时不创建、不激活也不回收任何对象；`ReuseOldest`按family内激活序号确定性选择最旧对象，先执行其完整`ReleaseToPool`，再从请求的目标ID池获取。容量判断不以`GameObject.activeSelf`代替租约状态；弹体自行因命中/寿命停用后，拥有者仍必须把对应租约交还服务，才算释放family容量。
- 敌人回收清空配置定义、HP/护甲、Buff、计数、攻击/弱点/时钟/目标ID、外部`CombatEventPublished`订阅、事件序号和Transform；投射物回收清空规则、归属、参考空间、位置/方向/时间、命中ID、Collider和Transform。二者都恢复到捕获的池父节点并停用，下一次获取后必须由新生成参数完整覆盖。
- `VfxPoolItem`只保留由`VfxCues`确定的不可变池配置，回收清空目标、播放/完成状态、计时和Transform；`DamageNumberPoolItem`回收清空金额、目标、来源、可见状态和Transform。VFX生命期、跟随与排序仍只从配置读取；T440不实现T620反馈编排，也不装配T450敌人内容、T460 Boss阶段或T500关卡流程。

## 18. T450敌人原型目录与内容装配语义

- T450不修改JSON字段形状或内容版本。`IConfigProvider.GetEnemies()`以只读快照枚举`Enemies`；`EnemyArchetypeCatalog`排除`tier=Boss`后按`enemyId` Ordinal稳定排序，并沿外键聚合`EnemyDefinition`、移动策略、有序攻击、防御、弱点、中英文名称和资源类型。业务层不维护六怪ID列表或每怪子类。
- 非Boss原型必须至少有一个攻击；每个攻击必须有正前摇，且配置打断窗必须跨过`Windup -> Attack`执行边界。教学特征摘要只组合层级、移动类型、架势易伤、防御笔势/架势、弱点窗和攻击/弹体交互语义，不包含敌人/攻击ID或数值；当前非Boss目录中重复摘要会拒绝装配，防止只换名称的重复内容。
- `EnemyArchetypePool`为目录中每个原型注册T440敌人池，预热仍只读`Enemies.poolPrewarm`。`AssetManifest.assetType=Sprite`时在通用容器上绑定Registry Sprite，`Prefab`时实例化Registry Prefab；两条路径都只补齐通用`Damageable/EnemyController/EnemyArchetypeActor`和配置需要的弱点组件，不把HP、速度、攻击或半径写入Inspector。
- `EnemyArchetypeActor`在获取精确池租约后才能Spawn，由同一原型快照创建`EnemyStrategyRuntime`并把移动样本写入调用方参考空间。回收/重开/最旧复用先释放策略订阅，再委托`EnemyController.ReleaseToPool`完整清空运行态；旧租约不能释放重用后实例。
- 当前五个Sprite键和一个Prefab键继续使用T240的类型正确占位引用；T450只证明内容规则与运行时装配，不把占位资源伪报为正式动画/美术。Boss阶段覆盖属于T460，刷怪时间轴与触发事实属于T500，正式原型资源替换属于T630。

## 19. T460配置驱动Boss阶段与切换语义

- T460不改变JSON字段形状或schema，content升级为`0.5.1-sample`。`BossPhaseCatalog`只从`BossPhases`及其移动、攻击、防御、弱点、进入效果和文案外键构造不可变阶段；所属敌人必须是`tier=Boss`，order必须从1连续，首阶段从HP比例1进入、末阶段退出到0，相邻阶段阈值必须精确相接且严格下降。
- 每个阶段通过`EnemyDefinitionFactory.CreateBossPhase`覆盖`movementPatternId/attackSetId/defenseRuleId/weakpointRuleId`，同时保留同一Boss的HP上限、基础速度、资源和层级。当前镇墓玄甲王三阶段分别使用`move_boss_ground/move_boss_phase2/move_boss_phase3`，表内速度倍率为`0.5/0.8/1.2`；最终参考速度由`Enemies.moveSpeedRefPxSec × MovePatterns.speedMultiplier`计算，不在Boss代码或Inspector复制。
- `BossPhaseStateMachine`是无`MonoBehaviour`依赖的纯规则，只比较调用方传入的当前HP比例与表内退出阈值。等于边界时进入下一阶段；重复观察或HP回升不重复事件；一次非致死伤害跨越多个阈值时仍按配置顺序逐阶段发布进入事件，不能跳过中间进入动作；致死伤害直接进入死亡语义，不在尸体上执行后续阶段动作。
- `BossPhaseController`监听`EnemyController`的HP变化并在阶段边界取消旧攻击/眩晕状态，切回`Move`后原子应用新阶段定义。当前HP和HP上限保持不变，护甲按新阶段防御规则重置，弱点规则立即替换，旧策略订阅先释放，再从新攻击集和移动模板创建运行时。
- `onEnterEffectGroupId`统一经T410 `SkillService.ExecuteEffectGroup`按配置order执行，并把Boss作为明确主目标；Boss阶段事件在配置更新、策略重建和进入效果完成后每阶段只发布一次。切换时刻不读取动画时长，动画仅可消费阶段/状态事件做表现。
- 当前样例的三段HP区间为`[1,0.67]`、`[0.67,0.34]`、`[0.34,0]`，护甲为`120/60/0`，弱点由无弱点切为封印弱点；这些都是当前配置内容而非C#常量。修改阈值、速度、防御或弱点只需重导配置并通过连续覆盖校验。

## 20. T500关卡、波次与出生时间轴语义

- T500不改变JSON字段形状、schema或content版本。`LevelCatalog`只沿`Levels -> Waves -> Spawns -> SpawnPoints/EnemyModifiers`构造不可变关卡定义；波次必须按关卡内`order`从1连续，第一波不能使用`PreviousWaveEnd`，后续波不能重新使用`LevelStart`，出生点只能属于当前关卡或使用受控通配符`*`。`BossDefeated`波必须生成`Levels.bossEnemyId`指定的Boss。
- `LevelStart`和`TimeElapsed`的`startDelaySec`都从关卡时钟零点解释；`PreviousWaveEnd`从上一波完成时刻解释；`PlayerConfirmed`必须先收到当前等待门的显式玩家确认，再从确认时刻计算`startDelaySec`。提前确认、暂停期间确认和用于其他波次的旧确认都不能被缓存到未来动作门。
- `AllEnemiesDefeated`只在本波全部计划出生已成功提交且活动实体为0时成立；`BossDefeated`只在世界端口回报本波配置Boss实体死亡时成立；二者和`PlayerConfirmed`成立后再等待`endDelaySec`。由于Waves没有独立持续时间字段，`TimeElapsed`下的`endDelaySec`明确解释为从本波开始到结束的持续时间，不再叠加第二段结束延迟。
- 每个出生时刻为`spawnTimeSec + occurrenceIndex × intervalSec`，跨多行按到期时刻、`spawnId` Ordinal和行内序号稳定排序。`maxAlive`形成背压：容量满或世界端口暂时拒绝时保留当前请求，槽位释放后重试，不跳过、不重排；世界接受后必须返回正且当前唯一的实体ID。
- `Single/Line/Scatter/Stagger`只决定如何在配置的`normalizedX/Y ± jitterX/Y`矩形内取点；最终坐标夹在`[0,1]`，保持`lane/facing`并不读取设备DPI。Scatter使用`spawnId + occurrenceIndex`确定性采样，回放相同配置得到相同位置；出生请求完整携带`EnemyModifiers`的HP、伤害、速度、评分、染色和额外Buff，具体敌人世界适配器不得忽略或另写数值。
- `LevelRunner`只由调用方delta推进单调关卡时钟；暂停时delta、出生、波次条件和玩家确认都不推进。`Levels.durationLimitSec`只公开为到时事实，Countdown、暂停/失焦策略、Victory/Defeat互斥和清场属于T510，不由T500时间轴提前裁决。

## 21. T510战斗流程、时间域与玩家事件门语义

- `BattleFlowSettingsFactory`只读取`Global.battle_countdown_sec`与`Global.pause_on_focus_lost`；流程代码、Inspector和场景不复制倒计时或暂停数值，也不再读取玩家/技能终极字段。
- `BattleTimeSource`统一维护未暂停流程时间、未缩放战斗时间和受效果缩放的战斗时间。Countdown只推进流程时间；Playing把受缩放delta交给LevelRunner及后续战斗消费者；Paused和Victory/Defeat不推进任何时间。`SkillEffects.TimeScale.value1/durationSec`仍可由通用效果世界端口显式传入，并在配置持续时间后恢复1倍，暂停期间不消耗持续时间。
- `PlayerConfirmed`只允许在Playing由显式调用转发到T500当前门。Countdown、Paused、终态和提前确认都不能锁存或跨过未来门；倒计时允许用计时器转入Playing。
- `pause_on_focus_lost=true`时FocusLost与ApplicationPaused是可叠加原因：首次进入暂停发布一次活动笔迹取消请求，全部原因解除后才恢复到被暂停的Countdown或Playing状态。当前流程状态固定为`Countdown/Playing/Paused/Victory/Defeat`，不存在`UltimateDrawing`。
- 同一次结算事实中PlayerDied或`Levels.durationLimitSec`到时优先于LevelCompleted，结果为Defeat；否则LevelCompleted为Victory。首次进入终态后冻结流程并拒绝后续结算，因此Victory/Defeat互斥且`Settled`每局最多一次。T510不负责T550奖励/存档或T600结算UI。

## 22. T520事件驱动教学步骤与关卡门控语义

- `lv_001_tutorial`固定从`Levels.tutorialId -> Tutorials`取得教学组，从`Texts`取得提示文案；当前内容为7个连续步骤、7波、10条出生行、15个敌人和180秒配置上限。波次、敌人、提示、最短展示、触发事件、完成事件、手势及是否阻塞均不得复制到Inspector或产品C#。
- `triggerEvent`与`completeEvent`使用显式协议注册表；当前支持战斗就绪、弱点出现、多目标波、投射物、重甲和幽魂等触发，以及有效笔迹、弱点命中、命中数阈值、切弹、破甲和架势切换等完成事件。阈值语法只允许`event>=positiveInteger`，当前`StrokeHitCount>=3`在值2时拒绝、值3时成立；未知事件、未知手势或非法阈值在创建运行时定义时失败。
- 每一步先处于`WaitingForTrigger`，只接受当前配置触发；触发后进入`Active`并开始累计未暂停的玩法展示时间。只有当前配置完成事件和手势匹配才锁存完成事实；若玩家动作早于`minDisplaySec`，事实保持锁存并在达到边界时完成，不要求玩家重复。单独推进任意长时间、错误事件或未来步骤事件都不能完成当前步骤。
- `blockProgress=true`只在步骤已经触发且仍为Active时阻止当前波次结算，不冻结关卡时钟、出生、敌人或战斗输入；步骤完成并等待下个触发时立即解除。这样教学提示可以观察真实玩法事件，又不会让计时器或清空敌人跨过尚未完成的动作。暂停时T510提供的玩法未缩放delta为0，教学展示时间也不推进；慢动作只缩放战斗世界，不延长配置的真实展示下限。
- 最后一波使用`PlayerConfirmed`结束条件；当前七步教学依次要求普通笔迹、蓄力笔迹、三角技能、方墙阻挡、圆形技能、炸弹自然消失和同笔命中至少3个目标，协调器只在配置要求的真实事件发生后向T500当前门发送一次确认。教学事件不能伪造动作成功。T650遮罩、手势示意和跳过/回看继续只投影当前配置步骤。

## 23. T530混合怪物普通关编排语义

- 本节记录T530交付时的历史快照；从T699S起该8波有限关内容已经退出权威工作簿，当前合同以第48节的Endless模式为准。
- T530不改变JSON字段形状或schema，content升级为`0.5.3-sample`。`lv_002_cave`完全沿既有`Levels -> Waves -> Spawns -> SpawnPoints/EnemyModifiers`合同编排为8波、23条出生行和45个敌人实例；只引用T450目录中5种普通怪与1种精英怪，不增加关卡专用敌人、策略分支或Inspector数值。
- 八波按四个双波战术段递进：先建立基础近战/投射物混合，再加入耐久前排，然后引入精英支援，最后组合六种原型。第5、7、8波的摄魂道傀出生行引用既有精英修饰器；修饰器由T500请求透传到世界端口，关卡表不复制敌人基础属性。
- `maxAlive`按波次从5递进到8，并不得低于该波配置可能达到的合理并发需求；容量满时继续服从T500背压合同，不吞怪。需要不同架势处理的危险目标，其配置出生时刻至少错开当前最大架势切换冷却1秒，避免把同时互斥输入制造成不可解组合。
- 当前普通关时限为210秒，星级阈值为6500/9500/13000。波次起止延迟、出生时间、数量、间隔、组合、修饰器、容量、时限和评分阈值都只允许在工作簿调整；重新导出并加载同一运行时代码后必须产生对应的新节奏和人口结果。

## 24. T540三阶段Boss整关编排语义

- T540不改变JSON字段形状或schema，content升级为`0.5.4-sample`。`lv_003_boss`完全沿既有`Levels -> Waves -> Spawns -> EnemyModifiers`与`BossPhases -> Enemies/EnemyAttacks/DefenseRules/WeakpointRules/SkillEffects/Texts`合同编排为2波、6条出生行和12个敌人实例；产品C#不得列出关卡、Boss、阶段、攻击或文案ID。
- 第一波是11个敌人的混合前置门，覆盖5种普通原型并包含1次精英修饰请求，`maxAlive=11`；第二波只生成配置Boss。Boss未死亡时不得接受`BossDefeated`事实，防止阶段未完成便提前结算；Boss实际出生后才创建并绑定阶段控制器。
- 镇墓玄甲王沿T460既有三阶段合同执行配置攻击集、进入效果、防御与弱点切换。三段提示必须分别表达起手应对、封印弱点和最终打断/处决意图；当前二、三阶段文案只要求命中发光弱点并抓住打断窗口，不再要求横、竖或斜向笔势，不得由场景组件或Inspector覆盖。
- 当前Boss关时限为240秒，星级阈值为8000/12000/17000。关卡达到Victory、Defeat或被显式释放时，阶段攻击运行时、效果订阅和Boss HP订阅必须一起释放；失败重试创建新的协调器与世界实例，不跨局复用终态、实体租约或阶段事件计数。T540只形成胜败/重试原型回路，T550结算奖励、存档和面向玩家的重开入口仍在后续任务。

## 25. T550结算评分、奖励与最小进度语义

- T550不改变JSON字段形状、FieldDictionary或schema，只把content升级为`0.5.5-sample`。最终评分增加三个Global整数：`result_score_per_reflect=150`、`result_score_no_damage_bonus=1000`、`result_score_per_remaining_second=20`；均须为非负整数。最终分数以T360战斗分为基底，仅Victory叠加成功弹反、未受伤和`floor(max(0, durationLimitSec-gameplayElapsedSec))`个剩余整秒奖励；Defeat保留战斗分展示但星级固定0且不发胜利奖励。
- 星级继续只读取当前`Levels.starScore1/2/3`。奖励只沿`Levels.rewardTableId -> Rewards`按order求值：`Clear`在Victory满足，`ScoreAtLeast`比较最终分数，`StarAtLeast`比较最终星级；`UnlockLevel`目标必须存在于Levels，`UnlockFeature`写入功能解锁，`ScoreToken`累加最小非付费积分。奖励、阈值、数量、后继关和功能ID不得复制到Inspector或产品C#。
- 初始可玩关由完整`Levels.nextLevelId`有向图中未被任何后继引用的根自动得到，不在代码列关卡ID。当前存档为版本化JSON v4，保存revision、非付费积分、逐关最佳分/星/通关次数、已解锁关卡/功能、已应用结算ID、已完成教程ID，以及无尽最佳存活毫秒、分数和阶段；所有集合按Ordinal排序后编码。畸形结构、重复/空ID、非法范围或配置目录不存在的关卡/教程ID整包回退初始进度；未来版本和缺失迁移链标为不兼容。迁移只能经`IProgressSaveMigration`逐版本显式注册；完整迁移且配置目录兼容后立即以当前v4确定性格式写回。
- 每次结算必须携带非空稳定settlementId。首次写入先构造完整候选快照并完成JSON编码/存储，写成功后才发布；相同ID重复回调不再次写盘、加分币、解锁或增加通关次数。`IProgressSaveStore`是唯一存储端口，T550不直接使用PlayerPrefs或微信SDK；具体Editor/Web/WeChat适配仍归T130。
- Restart必须释放当前战斗会话后以相同配置levelId创建全新会话；NextLevel只接受当前关Victory、配置后继非空且结算奖励后的进度已解锁该后继。旧会话的对象池租约、GameObject和事件所有权不得进入新会话。T550只交付规则和生命周期入口，不制作T600结算HUD、云存档、付费货币或平台同步。

## 26. T600 HUD文案、状态投影与Safe Area语义

- HUD文案全部沿`Texts`稳定键取得，关卡与架势名称沿各自`displayNameKey -> Texts`外键取得；产品View、Presenter和Inspector不得保存第二套显示文案。T699N不删除可供后续三笔势CD卡复用的通用“冷却/就绪”文案。
- `BattleHudStateBinding`只把`PlayerCombatController/ComboService/ScoreService/BattleFlowStateMachine/ResultService`的只读状态和事件投影成HUD状态，不反向修改任何Model。Presenter是唯一按钮门和本地化格式化所有者；View只接收不可变ViewModel并转发意图。暂停、Restart、NextLevel和MainMenu的实际命令由调用方端口处理，View不能直接调用战斗服务或场景API。
- 顶部HUD当前只展示生命、连斩、评分与架势，不展示能量行或终极按钮。暂停只在Countdown/Playing/Paused可切换；终态隐藏暂停，Restart可用；NextLevel仅在结算回执`CanGoNext=true`时显示。胜负、最终分数、0至3星及已应用奖励只读T550回执，不自行重算分数或发奖励。
- `BattleHUD`的参考分辨率只读`Global.reference_width/reference_height`。全部关键UI挂在动态Safe Area根下，设备像素矩形先与屏幕相交再归一化为锚点；T600保证单一安全区根和可测试的基础布局，不声称完成T640的16:9/19.5:9/平板截图矩阵、左右手镜像或触控遮挡专项，也不包含T610中文字体资产。

## 27. T610配置文案字符覆盖与字体资产语义

- T610不改变工作簿、JSON字段、FieldDictionary、schema、content版本或hash。字体字符清单以受管JSON全部`texts[].zhCN`为内容输入，并与可打印ASCII、NBSP和固定中文UI标点求唯一并集；T699T最终配置对应340个码点。该清单是构建派生物，不是第二套文案源。
- 任一配置中文文案新增码点后，字符清单、OFL重命名子集、TMP静态资产与覆盖测试必须同步重建；运行时不得下载字体、解析xlsx、动态扩Atlas或用Inspector维护额外常用字列表。
- HUD的数值格式仍由T600 Presenter生成，但数字、负号、加号、斜杠、冒号、空格及动态`暴击`示例必须被同一主字体/fallback链覆盖。配置内容、运行时格式字符和字体资产之间的漂移由EditMode/PlayMode共同拒绝。

## 28. T620战斗反馈配置与事件映射语义

- T620把schema升级为`5`、content升级为`0.6.1-sample`，新增`FeedbackCues`。当前五个稳定协议ID分别映射普通命中、弱点命中、破甲、弹反和玩家受击；每行只保存`VfxCues/AudioCues`外键、玩法时间缩放与持续时间、白闪/震屏、伤害数字样式、VFX染色/尺寸及震动等级，不保存伤害或命中裁决。
- `timeScale`范围为0～1，0表达完全停顿；全部持续时间由未缩放时间推进。震屏、伤害数字上浮、字号和VFX尺寸以1920×1080参考像素表达。颜色必须使用`#RRGGBBAA`；震动仅允许`Off/Light/Medium/Heavy`，工作簿Enums、Schema和代码登记集合必须精确一致。
- `CombatFeedbackService`只消费已经形成的战斗结果或显式反馈事件，并按破甲优先于弱点、弱点优先于普通命中的语义选择配置档案；它只能向表现输出与可注入震动端口发命令，不能修改HP、护甲、分数、弹体归属或其他战斗真相。震动总开关关闭后仍须保留视觉/音频命令。
- Unity输出层在创建时一次性解析全部反馈配置、取得Registry中的AudioClip/Prefab并建立音频并发通道和T440 VFX/伤害数字池；命中热路径不得加载资源。回收必须恢复目标颜色、相机基位、TMP内容、VFX染色/缩放、Animator首帧和精确池租约。

## 29. T650教程遮罩、跳过与回看语义

- T650不改变JSON字段形状、FieldDictionary或schema，content升级为`0.6.2-sample`。`Texts`新增`text_ui_tutorial_skip`/`text_ui_tutorial_review`两条中英文按钮文案；步骤提示、高亮目标和手势类型继续只读既有`Tutorials -> Texts`。该任务新增中文均已在当时T610字符清单内，因此T650本身未重建字体二进制或TMP资产。
- `TutorialDirector`消费T520的`StepStarted/StepCompleted/TutorialSkipped/TutorialCompleted`运行时事件，把配置提示、高亮目标和手势投影到遮罩。回看只重现最近步骤，不改变`TutorialSequence`状态或重发玩法事件。
- 显式跳过直接把教程序列置为Completed并发布跳过/完成事实，不伪造任何`StepCompleted`。跳过不删除敌人、不跳过出生时间线；只有最终波已全部出生且活跃敌人为0时才能消费`PlayerConfirmed`门。首次完成或跳过通过`ITutorialCompletionProgress`写入当前v4存档，后续重开可自动跳过教程展示，但仍须正常完成战斗。

## 30. T660生产入口、关卡选择与Battle组合语义

- T660不改变JSON字段形状、FieldDictionary或schema，content升级为`0.6.3-sample`。`Texts`新增`text_game_title`、`text_ui_start_game`和`text_ui_select_level`三条中英文入口文案；标题、开始按钮、选择标题、关卡名和锁定状态全部沿`Texts/Levels/ProgressSnapshot`取得，场景与Inspector不保存第二套文案、关卡列表或解锁规则。
- `MainMenuCompositionRoot`只创建生产Canvas、显示配置Levels并把已解锁选择写入经配置校验的跨场景启动意图；`BattleCompositionRoot`按该levelId组合现有Player、Enemy、Wave、Input、HUD、Tutorial/Boss、Feedback、Result和Navigation，不复制其数值或规则。正式组合根由Unity Editor写入单位变换的独立场景对象，运行时子对象不得继承灰盒展示物的缩放。
- Editor/Web最小进度适配使用版本化T550编码和`IProgressSaveStore`边界；`PlayerPrefs`只作为当前生产入口的本地存储实现，不进入Gameplay规则，也不替代T130未来的`IPlatformService`/微信存储适配。Restart必须释放后重建同关全新会话，下一关和主菜单仍只经T550回执与场景流服务导航。

## 31. T694主角动画资源与触发语义

- T694不改变JSON字段形状、FieldDictionary或schema，content升级为`0.6.4-sample`。`Players.assetKey`继续使用稳定键`char_moyan_idle`；对应`AssetManifest`只把类型从`Sprite`改为`Prefab`并指向`Assets/_Game/Prefabs/Actors/PlayerMoyan.prefab`，玩法参数、技能、手势、关卡和文案均不改变。
- 主角Prefab只保存`SpriteRenderer`、共享`AnimatorController`和Unity资源引用，不保存HP、伤害、速度或其他玩法数值。待机由源JSON九帧自然顺序以12 FPS循环；攻击由十二帧自然顺序以12 FPS单次播放并返回待机。两张源图保持100 PPU、脚底枢轴`(0.5, 0.08)`、`Actors`层和无损源纹理，统一进入Characters Sprite Atlas。
- `BattleCompositionRoot`按AssetManifest类型实例化Sprite或Prefab，普通有效笔势才发送`Attack`触发器；无效笔势和终极绘制不触发该普通攻击表现。Animator事件、Clip时长和当前帧不得成为命中、伤害、能量或教程事实来源，原手势分类、命中解析和技能链继续独占玩法裁决。

## 32. T695怪物死亡动画特效与池化语义

- T695不改变JSON字段形状、FieldDictionary或schema，content升级为`0.6.5-sample`。`VfxCues`新增`vfx_enemy_death`，`FeedbackCues`新增`feedback_enemy_death`，`AssetManifest`新增同名Prefab键；寿命、预热数、跟随策略、层级、排序、震屏、震动、染色与显示尺寸全部来自工作簿。
- 用户提供的十一帧爆炸序列按源JSON自然顺序切成256×256 Sprite，以12 FPS播放一次；末帧重复一个采样间隔但Clip不循环。Prefab只保存Sprite、AnimatorController和`VfxPoolItem`资源引用，不保存死亡条件、伤害、掉落、计分或波次规则。
- 生产入口只在关卡协调器接受既有死亡事实后、敌人目标仍注册时发布死亡反馈，再回收敌人本体。`followTarget=false`使特效固定在发布时的死亡位置；事件的伤害数值为0，不生成伤害数字，也不参与HP或死亡裁决。
- `VfxPoolItem`每次租用播放前对Animator执行重绑并采样默认状态首帧，保证复用对象不会从旧末帧继续。T630通用作者工具跳过`/Animated/`专用Prefab并把动画纹理纳入VFX Sprite Atlas，后续重建不会覆盖专用切片或控制器。

## 33. T698方案C青白闪电画笔语义

- T698把schema升级为`6`、content升级为`0.6.6-sample`，新增`StrokeTrailStyles`并给`Stances`增加必填`strokeTrailStyleId`外键。当前刀/符架势都绑定`stroke_trail_lightning_c`，但仍分别保留自己的`strokeWidthRefPx`；样式表只定义三层/分支相对宽度、颜色与电弧形态，不复制架势基础宽度。
- `outerColor/bodyColor/coreColor/branchColor`必须是`#RRGGBBAA`；外层、主体、核心宽度倍率必须为正。分支间距、长度、抖动和宽度倍率为非负，段数至少为1；当前技术容量最多显示12条分支，容量不是策划数值，也不改变主笔迹。
- 外层、主体和核心三个`LineRenderer`必须读取同一个T340处理点集。`LightningBranchLayout`只用`strokeId`、共享路径和分支序号生成确定性分支，不调用Unity全局随机、不修改输入点，也不参与笔势、命中、伤害、能量或教程裁决。
- `BattleCompositionRoot`沿`VfxCues.vfx_slash -> AssetManifest -> AssetRegistry`取得Prefab；Prefab只保存LineRenderer拓扑、兼容资源引用和池化组件，材质、颜色、宽度、排序、生命期与分支形态在运行时从配置覆盖。全部层和活动分支统一淡出；回收时必须禁用Renderer、清空位置/分支计数和源路径引用。

## 34. T699A生产投射物可见性、碰撞与画笔语义

- T699A不改变JSON字段形状、FieldDictionary或schema，content升级为`0.6.7-sample`。五类`Projectiles.speedRefPxSec/lifeSec`分别调整为幽火180/10、魂片210/9、封印弹190/10、落石200/8、封印波160/11；每类最大航程均不少于1536参考像素，可覆盖1920参考宽度右半区到玩家的行进距离。伤害、命中半径、切断/反弹、所需架势和资源键保持原值。
- 生产运行时必须从发起攻击的`EnemyController`当前位置生成弹体，方向取生成时敌人到玩家的单位向量；速度、寿命、伤害、半径、交互开关和Sprite资源键全部读取对应`Projectiles`行。Sprite只通过`assetKey -> AssetRegistry`解析，场景、Prefab、Inspector和运行时代码不得复制弹速或伤害。
- 敌方投射物只有在自身配置半径与玩家身体碰撞体相交后才能按`Projectiles.damage`调用玩家受击链；生成、攻击事件或仅靠近玩家均不得直接扣HP。反弹后当前归属改为玩家，允许碰撞敌人并复用既有敌人受伤、死亡、计分和关卡结算链。
- 画笔交互必须使用T350实际轨迹产生的`HitRecord`并调用T370 `ProjectileHitTarget`，不能用“存在任意笔迹就递减计数”的替代逻辑。切断立即回池；反弹保留不可变原始归属并反转方向；清除敌方弹体不误删已反弹的玩家弹体。任何回收路径都必须清空Sprite可见性、Collider、规则、归属、参考空间、位置、方向和时钟。

## 35. T699B工作簿中文文档行与字段说明语义

- T699B不改变JSON字段形状、FieldDictionary列结构或schema，content升级为`0.6.8-sample`。每个Sheet第1行是英文稳定表名、第2行是中文用途说明；30个数据Sheet第3行是面向策划的中文字段名，第4行继续是导出器和代码使用的英文API字段名，第5行起才是数据。README不使用数据表头结构。
- 第3行中文字段名与第4行非空英文表头必须逐列一一对应。中文名称只用于工作簿阅读，不参与导出、Schema、DTO、排序、外键或运行时查询；修改中文名称不得被误认为英文API改名。导出器仍只读取第4行表头与第5行起数据。
- FieldDictionary继续只描述其余29个数据Sheet的业务字段，不递归增加自身记录；T699F新增字段后当前为281条，FieldDictionary自己的10列通过第3行中文名称解释。每条`description`必须使用“中文字段名：具体语义”格式，前缀与目标Sheet第3行名称一致，并说明用途、单位、范围/空值、枚举或外键语义中的适用内容；禁止“X表的Y字段”式占位文案。
- 第3行中文名称是非导出元数据，不改变content hash；FieldDictionary.description属于导出内容，修改后必须升级content版本并通过同源生成、漂移门和Runtime快照测试。当前覆盖为31个Sheet中文用途说明、291个可见中文字段名和281条具体业务字段说明。

## 36. T699C字段与枚举的业务说明质量合同

- T699C不改变JSON字段形状、枚举成员、外键或schema，content升级为`0.6.9-sample`。说明质量以“读者能否据此理解配置控制什么、何时生效以及取值会产生什么结果”为准，不设置最少字数；简短但完整的说明合法，冗长但只复述字段名的说明不合法。
- FieldDictionary全部280条`description`必须自包含地说明业务对象与运行时用途，并按字段性质补充触发/结束条件、单位与时间口径、边界/留空语义、外键目标或枚举效果。不得使用“X表的Y字段”“用于配置X”或单纯改写中文字段名等占位表达。
- Enums全部98条`description`必须解释该枚举值被选择后的具体行为。引用枚举的25个字段还必须在字段说明中逐一列出当前允许值及其业务效果，使策划无需跳转到另一Sheet才能判断如何配置。
- 说明必须区分“配置数据表达的意图”和“当前运行时实际消费能力”。目前`SpawnPoints.lane`和`facing`只做校验/透传，不会自动改变移动、碰撞或Sprite朝向；`Enemies.stanceVulnerability`尚未进入伤害链；`Projectiles.movePatternId`已保留但生产投射物仍按显式方向直线移动；`BuffType.DamageOverTime`尚无周期扣血执行器；架势中的幽灵/切断倍率已暴露但尚未被伤害链消费。这些边界必须在相关字段或枚举说明中明确，不得把预期设计写成已实现事实。
- FieldDictionary与Enums说明属于导出内容；任何修改都必须升级content版本、同源更新模板镜像/JSON/hash/ConfigIds/样例快照，并通过说明覆盖测试、确定性漂移门和Runtime版本/hash回归。T699F新增字段后当前覆盖为281个字段、98个枚举值和25个枚举引用字段，模糊占位说明为0。

## 37. T699F独立蓄力粒子Prefab与资源绑定语义

- T699F保持schema `6`并把content升级为`0.6.10-sample`。`StrokeTrailStyles`新增必填`chargeVfxAssetKey`，当前`stroke_trail_lightning_c`绑定`vfx_stroke_charge`；`AssetManifest`新增同键Prefab记录。目标存在性、Prefab类型、Registry覆盖和实际Prefab组件拓扑都必须被校验。
- `StrokeChargeVfxView`只消费位置、0到1蓄力进度、`StrokeRules.hitRadiusRefPx`和当前`StrokeTrailStyle`，以4条环线、8条径向电弧和3组ParticleSystem投影A方案表现。它不得发布手势、命中、伤害或教程事实；首个有效移动点、抬手、取消与池化回收都必须停止并清空全部粒子和线段。
- 组合根在`StrokeTrailPool`预热时按所有样式的稳定键解析Prefab，并为每个轨迹View预建所需实例；活动输入路径不得调用AssetDatabase、Resources、Registry查找或Instantiate。后续替换同技术合同的特效只改Prefab或Registry引用；新增样式则新增配置行和资源键，不修改输入与命中链。

## 38. T699G普通笔势简化与蓄力保留语义

- T699G不改变JSON字段形状、FieldDictionary、枚举或schema，content升级为`0.6.11-sample`。底层`GestureClassifier`和全部`StrokeRules`继续保留，供回放、调试和后续普通形状扩展使用；当时生产普通战斗只以`Any`与`Charged`两条规则分类，横、竖、斜、弧和普通圆形轨迹统一输出`Any`并使用`stroke_any`命中半径。
- `Charged`继续要求起笔停留达到`stroke_charged.chargeHoldSec`后再划出满足最小长度的有效笔迹，并继续使用`stroke_charged`规则、独立蓄力Prefab、石甲龟防御规则和第二关教学。纯长按抬手仍不是攻击；架势要求、护甲、投射物和弱点规则不因本次简化改变。
- 当前除`defense_turtle_shell.requiredGestureType=Charged`外，全部防御行的`requiredGestureType=Any`；全部`EnemyAttacks.gestureInterruptType=Any`。因此普通敌人和Boss的攻击打断只由弱点命中能力与配置时间窗决定，方向/闭合形状不再触发减伤或反伤分支。
- T699N已删除终极Circle技能与教学；`skill_talisman_bind.gestureType=Any`保留。T699O随后把Circle接入普通战斗分类并生成普通圆形空间结果，不恢复任何终极语义。

## 39. T699H三角形识别与配置技能映射语义

- T699H把schema升级为`7`、content升级为`0.7.0-sample`。`StrokeRules`新增三个必填字段：`shapeFitToleranceRefPx`表示处理后笔迹点允许偏离候选形状边界的最大参考像素距离，0表示该规则不使用形状边缘拟合；`minCornerAngleDeg`表示候选多边形允许的最小内角，0表示该规则不检查角度；`onMatchSkillId`表示该规则在普通笔迹分类成功后触发的`Skills.skillId`，空字符串表示只分类和命中、不额外释放技能。非空值必须通过外键和跨表语义校验。
- `Enums.GestureType`新增`Triangle`。当前`stroke_triangle`要求长度至少240参考像素、首尾距离不超过55参考像素、面积至少8,000参考像素²、每个内角至少22度，且所有处理后采样点到候选三边的最近距离不超过40参考像素；命中半径为18参考像素。方向容差、弧度和蓄力字段对该类型不参与判定，但仍按统一行结构保留合法值。
- `stroke_triangle.onMatchSkillId=skill_triangle_slow`；该技能由`Gesture/Triangle`触发，不消耗能量且无冷却，沿`fx_triangle_slow`对`AllEnemies`施加`buff_slow_30`。效果行`durationSec=0`表示使用Buff自身配置，因此当前为移动速度降低30%、持续2秒、最多1层并按`Refresh`刷新；减速数值和持续时间不得复制到识别器、场景或Inspector。
- T699H当时的普通战斗分类器装配`Any/Charged/Triangle`；T699O已扩展为`Square/Triangle/Circle/Charged/Any`。识别层只返回类型、规则ID和不可变空间结果，具体技能和效果仍只由配置链决定；以后新增形状应新增枚举、规则阈值、纯识别器与映射配置，并补充相邻形状反例，不得在通用几何处理器中硬编码Buff。
- T699N完成后的受管快照包含30个数据表、741条记录、283条FieldDictionary说明、98个Enums值和29组362个稳定ID常量；当前快照以第44节为准。

## 40. T699J三角区域VFX配置与识别几何语义

- T699J不改变JSON字段形状、FieldDictionary、Enums或schema，content升级为`0.7.1-sample`。`fx_triangle_slow`保留order 1的`ApplyBuff/AllEnemies/buff_slow_30/vfx_slow`，新增order 2的`PlayVfx/Battle/vfx_triangle_slow_field`；两步按现有`SkillEffects.order`稳定执行。
- 新增`VfxCues.vfx_triangle_slow_field`：`assetKey=vfx_triangle_slow_field`、寿命0.8秒、预热1个、`followTarget=false`、`sortingLayer=VFX`、`sortingOrder=22`。新增同键`AssetManifest` Prefab记录，路径为`Assets/_Game/Art/VFX/vfx_triangle_slow_field.prefab`并纳入MVP必需资源。
- `PlayVfx/Battle`只表示在本次技能上下文播放一次区域表现；区域几何来自`TriangleGestureMatcher`完成分类时使用的同一组三个顶点，不从配置复制阈值，也不在表现层重新分类。Prefab可保存线、粒子、材质和组件引用，但不得保存减速倍率、Buff持续时间、三角阈值或敌人筛选规则。
- `vfx_slow`继续由order 1的Buff效果逐个跟随敌人播放；新增区域Cue不替代状态提示，也不改变30%/2秒减速真相。以后替换同键Prefab无需改工作簿；改变资源键、路径、寿命、预热、跟随或排序时必须修改权威工作簿并重新导出。

## 41. T699K战斗背景固定/横向循环配置语义

- T699K不改变JSON字段形状、FieldDictionary、Enums或schema，content升级为`0.7.2-sample`。新增`Global.battle_background_scroll_enabled`布尔开关和`battle_background_scroll_speed_ref_px_per_sec`非负小数；前者关闭时使用原单Sprite按参考宽高分别拉伸的固定模式，开启时后者表示每秒向左移动的参考像素距离。
- 当前两个`Levels.backgroundAssetKey`均绑定`AssetManifest.bg_twilight_forest_scroll` Sprite，路径为`Assets/_Game/Art/Backgrounds/bg_twilight_forest_scroll.png`。图片选择继续由关卡资源键决定，模式和速度由Global决定；Unity对象只从AssetRegistry解析，场景与Inspector不保存副本。
- 横向模式按背景高度等比缩放，预建三块相邻Sprite并交替镜像；完整离开左边界的图块移动到最右侧并延续镜像奇偶关系。推进只消费Gameplay delta，因此暂停、结算和时间缩放与战斗统一；热路径不加载资源、不查Registry、不创建或销毁对象。
- 当前速度为56参考像素/秒。改变图片、模式或速度应修改权威工作簿并重新导出；只替换同键Sprite对象可仅改Registry绑定。若未来需要多层视差、按关卡独立速度或方向，应先扩展配置契约，不能在Prefab、Inspector或C#新增第二套数值。

## 42. T699L手绘三角闭合交叉与拟合容差语义

- T699L不改变JSON字段形状、FieldDictionary、Enums或schema，content升级为`0.7.3-sample`。`stroke_triangle.shapeFitToleranceRefPx`仍表示全部处理点到候选三边的最大最近距离，当前由28调整为40参考像素；没有引入平均误差、隐藏倍数或Inspector兜底。
- 直接首尾距离不超过`closeDistanceRefPx=55`时继续按原闭合路径判定。若端点因在闭合顶点画过头而超距，只允许首段与尾段在沿笔迹距各自端点均不超过55参考像素的位置真实相交，并以交点裁掉两侧短尾；随后仍需通过配置长度、面积、最小内角和最大边缘偏差检查。
- 单纯开口、远离首尾的自交或没有真实交点的路径不会通过该裁尾分支，因此无需放宽`closeDistanceRefPx`。识别器只返回形状和三顶点，`skill_triangle_slow`、Buff与VFX映射均保持原配置链。
- T699L完成时的受管快照为30个数据表、778条记录、284条FieldDictionary说明、99个Enums值和29组390个稳定ID常量；背景速度为56参考像素/秒。当前快照以第43节为准。

## 43. T699N终极与第三关退出及存档迁移语义

- T699N把schema升级为`8`、content升级为`0.8.0-sample`。`Players.ultimateSkillId`属性及`SkillTriggerType.Ultimate`枚举成员从工作簿、FieldDictionary、Schema、DTO和生成物同时删除；所有终极技能、效果、教程、音频、VFX、图标和文案引用随权威源退出，不允许用保留空字段或Runtime兼容分支继续暴露旧入口。
- `Levels`当前只包含`lv_001_tutorial`和`lv_002_endless`，旧`lv_002_cave`、`lv_003_boss`不再是配置关卡ID；第三关的Level/Wave/Spawn/奖励/教学/文案及专用出生点已退出。Boss敌人、攻击集和`BossPhases`属于可复用内容，保留给当前禁用的可选无尽压力模板，但不构成第三关或菜单入口。
- `ProgressSave`当前版本为v4。历史v2→v3迁移从配置图注入根关卡、清除退出内容；新增v3→v4迁移只把已解锁的`lv_002_cave`映射到`lv_002_endless`，不搬运旧有限关成绩，并初始化空的无尽最佳存活毫秒、分数和阶段。迁移后仍须按当前配置目录校验并确定性写回。
- 受管快照为30个数据表、741条记录、283条FieldDictionary说明、98个Enums值和29组362个稳定ID常量。AssetManifest与Canonical Registry均为75键：Prefab 43、Sprite 16、AudioClip 15、Scene 1。

## 44. T699O方形/圆形空间结果与持续场域配置语义

- T699O把schema升级为`9`、content升级为`0.9.0-sample`。`Enums.GestureType`新增`Square`，`StrokeRules.stroke_square`以长度、闭合距离、面积、边缘最大偏差和最小内角描述手绘四边形；不要求标准正方形或坐标轴对齐，矩形和倾斜四边形均可。Circle继续使用既有闭合、面积与曲率阈值，但现在进入生产普通战斗分类。
- 分类结果新增不可变`GestureSpatialResult`：中心、轴对齐边界和半径由分类消费的同一处理点集计算，Triangle/Square的三/四个候选顶点也随同一次匹配冻结；表现、命中和场域消费者不得重新分析原始笔迹得到另一套几何。
- 新增`PersistentFields`表，当前只有`field_circle_damage/Circle`与`field_square_wall/Square`。`durationSec`按Gameplay时间推进，暂停时不消耗；`poolPrewarm`只控制预热，不改变同类最多一个活动实例；`replacementPolicy=ReplaceSameType`表示先精确回收同类型旧租约，再以新空间结果和完整寿命激活，不影响另一类型。
- 本表在T699O完成时只建立生命周期合同，当时尚不包含墙耐久、碰撞、伤害Tick或视觉资源字段；T699P已补齐方墙字段与阻挡，圆形伤害和三笔势CD仍归T699Q。运行时不得在Inspector或代码补第二套时长、耐久、表现或替换数值。
- T699O完成时的受管快照为31个数据表、751条记录、288条FieldDictionary说明、100个Enums值和30组365个稳定ID常量；32个Sheet中文用途说明、298个可见中文字段名、27个枚举引用字段和Schema镜像均通过严格校验，公式错误为0。content hash为`97b678cb41fcfe88d563d4dabe24027232881b78b6775606dfff09c0ddba6b44`。

## 45. T699P方墙耐久、视觉与阻挡语义

- T699P把schema升级为`10`、content升级为`0.10.0-sample`。`PersistentFields`新增`maxDurability`、`boundaryThicknessRefPx`、`edgeColorHex`、`fillColorHex`、`hitColorHex`和`hitFlashSec`六个字段；FieldDictionary逐项说明其触发对象、单位、空值和运行时效果。Square行要求耐久、厚度和闪白时长为正，颜色严格使用`#RRGGBBAA`；Circle行的墙数值为0、颜色为空，表示不启用墙语义，不能被当作隐藏兜底值。
- 当前`field_square_wall`持续6秒、初始耐久180、厚度18参考像素，边线/填充/受击色依次为`#79F6FFFF`、`#1E8BB34D`、`#FFFFFFFF`，受击闪白0.12秒；`poolPrewarm=1`且`replacementPolicy=ReplaceSameType`。这些值只来自工作簿，Scene、Prefab、Inspector和C#不得复制。
- Square活动快照携带当前耐久。普通怪、精英、Boss的身体跨越以及近战/冲锋攻击统一由墙几何裁决；敌方投射物命墙后按自身伤害扣墙耐久并精确回池。玩家归属的反弹投射物穿墙且不扣耐久。耐久降至0立即击破并释放活动租约，Gameplay暂停时寿命和受击反馈均不推进；到期、替换、重开与Dispose必须清空玩法及表现状态。
- T699P完成时的受管快照为31个数据表、757条记录、294条FieldDictionary说明、100个Enums值和30组365个稳定ID常量；32个Sheet中文用途说明、304个可见中文字段名和27个枚举引用字段通过严格校验，公式错误为0。content hash为`58bc43f861fb6776f0bf870d89b8b872a987806b7f246d0e9348429608ad64c1`。

## 46. T699Q圆形伤害、场域效果与三笔势CD语义

- T699Q把schema升级为`11`、content升级为`0.11.0-sample`。`SkillEffects`新增必填属性`fieldId`：只有`effectType=ActivateField`时必须填写并引用`PersistentFields.fieldId`，其`targetType`固定为`Battle`；其他效果必须留空。运行时执行器消费本次笔势已冻结的`GestureSpatialResult`，成功激活场域后才返回受影响数并启动技能CD，失败不写入新冷却。
- `PersistentFields`新增`tickDamage`、`tickIntervalSec`、`circleLineWidthRefPx`、`circleEdgeColorHex`、`circleFillColorHex`、`circlePulseColorHex`和`circlePulseSec`。Circle行要求伤害、间隔、线宽、脉冲时长为正且三种颜色符合`#RRGGBBAA`；Square行对应数值为0、颜色为空。当前`field_circle_damage`持续4秒，每0.5秒对Tick时仍位于手绘半径内的合法敌人造成10点伤害，线宽12参考像素，脉冲持续0.14秒；暂停不推进，单次大delta不得在剩余寿命之外补发Tick。
- `stroke_triangle/stroke_square/stroke_circle`分别映射`skill_triangle_slow/skill_square_wall/skill_circle_field`，当前CD为8/10/7秒且能量消耗均为0。`Global.gesture_cd_reject_flash_sec=0.28`和`gesture_cd_ready_flash_sec=0.42`只控制只读CD卡短反馈时长；CD真相仍由`SkillService`按单调Gameplay时间分别维护，UI不得拥有或修改冷却。
- 当前受管快照为31个数据表、772条记录、302条FieldDictionary说明、101个Enums值和30组371个稳定ID常量；32个Sheet中文用途说明、312个可见中文字段名和Schema镜像通过严格校验，公式错误为0。content hash为`e909d802b98f0b2dcfe12b98ae4f88f70f366509ab293d0d8ceccdc5673cd64e`。

## 47. T699R敌人特殊行为、显隐与炸弹危险语义

- T699R把schema升级为`12`、content升级为`0.12.0-sample`。新增`EnemyBehaviors`表和`Enemies.behaviorId`必填外键；当前行为类型为`None/StealthGhost/BombHazard`，普通敌人显式引用`behavior_none`，运行时不按enemyId或Prefab推断行为。
- `behavior_stealth_ghost`以`visibleSec=2.8`、`warningSec=0.8`、`hiddenSec=2.2`循环推进；隐身体透明度为0.18并保留配置化青色位置提示，但直接笔迹目标查询必须排除。距离玩家280参考像素内、被圆阵作用或碰方墙会显形；碰墙同时按`revealStunSec=0.65`停顿。预警/隐藏透明度、提示半径、线宽、颜色和脉冲均来自本表，表现不拥有显隐真相。
- `enemy_bomb_hazard`引用`behavior_bomb_hazard`，移动速度、接触伤害、攻击伤害和击杀分均为0。它不向玩家推进，7.5秒后以非击杀事实无害移除，不增加击杀、奖励或死亡反馈；笔迹、圆阵或玩家反弹投射物产生的任何玩家伤害先触发22点反噬再移除。直接笔迹触发炸弹后整笔停止普通伤害与形状效果，确保危险目标优先结算。
- 当前受管快照为32个数据表、800条记录、319条FieldDictionary说明、104个Enums值和31组380个稳定ID常量；33个Sheet中文用途说明和Schema镜像通过严格校验，公式错误为0。content hash为`d6ec1741b2743a429acd38c3b5711e82e58b608c4f034ac2d8cafab563ba546e`。

## 48. T699S确定性无尽导演与遭遇内容语义

- T699S把schema升级为`13`、content升级为`0.13.0-sample`。`Levels`新增`mode`和`directorSeed`：`Timeline`要求正时限、至少一波且种子为0；`Endless`要求时限为0、正种子、至少一个阶段和启用模板，且不得再有Wave。原第二关暂保留`lv_002_cave`以隔离T699T存档迁移，但当前已经按`mode=Endless`运行。
- 新增`EndlessStages`、`EnemyPools`、`EncounterTemplates`与`EncounterSlots`。当前四个阶段从0/90/210/420秒开始，最大活动数为8/11/14/18，单次威胁预算为5/8/11/14，基础遭遇间隔为3.2/2.6/2.1/1.7秒；生命和速度倍率上限均为1.1，不做无限增长。
- 当前启用基础队列、斜向、双路、V形、重甲带队、幽灵混入、炸弹休整、精英支援与纯休整模板；Boss压力模板保留但`enabled=false`。导演按阶段允许标签、活动上限、预算、模板冷却、危险连续、反应窗口、炸弹重叠与活动Circle占位过滤，再按配置权重使用`Levels.directorSeed`确定性抽取。模板是整组空间编排，禁止逐只完全随机，也不包含连接线、连接组、顺序命中或连线奖励。
- `Global.player_anchor_x_normalized/player_anchor_y_normalized`定义公平校验使用的玩家参考锚点。槽位位置来自`SpawnPoints`并叠加归一化偏移；导演在提交前用参考分辨率、身体半径和当前世界事实判定安全。运行时只保存Gameplay时间、随机状态、模板冷却和上次危险模板，不在Scene、Inspector或C#复制阶段/模板数值。
- 当前受管快照为36个数据表、876条记录、363条FieldDictionary说明、117个Enums值和34组373个稳定ID常量；37个Sheet中文用途说明、373个可见中文字段名、32个枚举引用字段和Schema镜像通过严格校验，公式错误为0。content hash为`635231d8d8bb189b50945d818603a719d7d6aa8e14b0368c1894fb2fa17361dd`。

## 49. T699T最终两关、七步教学与无尽纪录约束

- T699T不改变schema结构，content升级为`0.14.0-sample`。第二关稳定ID正式改为`lv_002_endless`；所有配置外键、生成常量、菜单选择与运行时索引只接受新ID，旧`lv_002_cave`只保留在v3→v4存档迁移逻辑中。
- 教学关固定为7波、10条出生记录、15个敌人实例。`TutorialSteps`按真实玩法事实依次使用`ValidStroke/Any`、`ValidStroke/Charged`、`SkillActivated/Triangle`、`SquareWallBlocked/Square`、`SkillActivated/Circle`、`BombExpired/Any`和`StrokeHitCount/Any`且阈值为3；步骤推进不能由计时器、错误手势或测试专用状态替代。
- 无尽死亡结算与菜单文案全部来自`Texts`；`Levels`不新增纪录字段。最佳存活时间、最佳分数和最高阶段属于v4进度快照，结算仅在无尽关玩家死亡时对三项分别取最大值；有限关旧成绩不得迁移成无尽纪录。
- 当前受管快照为36个数据表、891条记录、363条FieldDictionary说明、117个Enums值和34组386个稳定ID常量；37个Sheet中文用途说明与Schema镜像通过严格校验，公式错误为0。content hash为`d0873c2ea8799a70858cce66889f33ca01195acad291490f4875c3e6a20e4756`。

## 50. T699X多指技能映射与旧形状退役约束

- T699X把schema升级为`14`、content升级为`0.15.0-sample`。新增`MultiTouchGestures`表，字段为`gestureId/fingerCount/direction/joinWindowSec/releaseSkewSec/minTravelRefPx/maxHorizontalDriftRefPx/directionToleranceDeg/minFingerSpacingRefPx/maxFingerSpacingRefPx/skillId`；`gestureId`、`fingerCount+direction`和`skillId`分别唯一，`skillId`必须引用零能量、正CD的Gesture技能。
- 当前只允许三条精确签名：`gesture_two_down_defense`为两指下滑并映射`skill_square_wall`，`gesture_three_down_slow`为三指下滑并映射`skill_triangle_slow`，`gesture_two_up_damage`为两指上滑并映射`skill_circle_field`。三条规则当前共用0.12秒加入窗口、0.12秒释放差、180参考像素最小位移、80参考像素最大横移、20度方向容差和80–360参考像素相邻指距；Runtime不得复制或覆盖这些数值。
- `stroke_triangle/stroke_square/stroke_circle.onMatchSkillId`必须为空。旧闭合形状仍可作为底层几何语义供现有场域、表现和教程暂时使用，但生产单指笔迹不再施放减速、方墙或持续伤害；CD卡与教学玩家可见语义的替换归T699Y。
- 双指下滑和双指上滑都以同组触点的完整包围带冻结四顶点空间结果；三指下滑以起指中心为顶点、抬指左右外点为底边冻结三角空间结果。方墙继续使用既有敌人/敌方投射物阻挡合同，伤害带继续使用既有4秒、0.5秒、10点Tick配置；全敌减速窗口内的新出生敌人获得`buff_slow_30`的剩余时长，不创建第二套倍率或持续时间。
- 当前受管快照为37个数据表、907条记录、374条FieldDictionary说明、119个Enums值和35组389个稳定ID常量；38个Sheet具有中文用途说明，384个可见中文字段名、33个枚举引用字段和Schema镜像通过严格校验，公式错误为0。content hash为`05b88d62c92b04a186948bbf514ce2be2ee32b62f5d4dac837d02bbe5475c2ce`。

## 51. T699X1双指向内合拢减速约束

- T699X1把schema升级为`15`、content升级为`0.16.0-sample`，以本节取代T699X对减速输入签名的历史定义。`MultiTouchGestures.maxHorizontalDriftRefPx`重命名为`maxOffAxisDriftRefPx`：Down/Up时表示单指横向漂移上限，PinchIn时同时限制手势中心移动和单指偏离向心轴线的距离。
- 当前只允许三条精确签名：`gesture_two_down_defense + 2/Down -> skill_square_wall`、`gesture_two_pinch_in_slow + 2/PinchIn -> skill_triangle_slow`、`gesture_two_up_damage + 2/Up -> skill_circle_field`。`MultiTouchDirection`只登记`Down/PinchIn/Up`；三指或更多触点不能降级触发任一两指规则。
- PinchIn必须恰好两指，加入/释放时间差继续受配置约束；起止指距至少缩小`minTravelRefPx`，每根手指向两指起始中点的投影位移至少达到该阈值的一半，中心漂移、偏轴距离、方向夹角和起止指距分别受`maxOffAxisDriftRefPx`、`directionToleranceDeg`及80–360参考像素范围约束。平行横移、单指独动、短合拢、整体偏移或交叉均不得触发。
- 减速效果合同不变：仍通过`skill_triangle_slow -> fx_triangle_slow -> buff_slow_30`作用于全部活动敌人，并把成功效果窗口的剩余时长应用给期间新出生敌人；独立CD、倍率、持续时间和VFX继续来自既有配置。PinchIn的三角表现只使用两指起点和实际收缩量派生，不建立第二套伤害或场域规则。
- 当前受管快照为37个数据表、908条记录、374条FieldDictionary说明、120个Enums值和35组389个稳定ID常量；38个Sheet具有中文用途说明，384个可见中文字段名、33个枚举引用字段和Schema镜像通过严格校验，公式错误为0。content hash为`065c3ba26022037c28de8bf21fdebc08b0ecae980c8d16807a897b29fe5ada4f`。

## 52. T699Y多指教学与自然操作容差

- schema仍为15，content为`0.17.0-sample`，本节取代第51节中每指等距收缩、起止指距和旧默认阈值要求；JSON字段、类型和枚举不变。
- 三条规则的加入窗口和释放差均为0.25秒。Down/Up最小纵向位移150、最大水平漂移240参考像素、方向角40度、起止指距48–640；PinchIn最小总收缩120、中心/偏轴漂移160参考像素、方向角50度、开始指距100–1000。所有值均来自MultiTouchGestures，不是代码常量；后续真机调优仍走工作簿导出。
- PinchIn支持任意指间轴方向；最小/最大指距仅检查开始，两指结束时允许靠近或重合，但终点指间向量不得反转。两指向内投影必须分别为正，不要求各承担总收缩阈值的一半。整体平移、单指不动、短收缩、张开和交叉均拒绝。
- Tutorials.gestureType中的Triangle/Square/Circle保留稳定技能语义，通过Skills与MultiTouchGestures映射为实际双指操作；不是画形状的指令。新增三条Skills.displayNameKey对应Texts文案，三个教程提示同步为操作及松手说明；减速教学高亮目标改为BattleArea。
- T699Y快照为38个Sheet、37数据表911条、FieldDictionary374条、Enums120条、35组392个ID；content hash为`2dbfdde8a2e352f52bca848a06e98ca1d2313b9a3fd14c7ccfced93c195c3917`。Texts原生表扩展到A4:D75，其他Sheet顺序、公式、合并、验证、冻结及原生结构无漂移。

## 53. T699Z1刀光、实时结算与分层反馈（历史快照，笔的后续变更见第54节）

- schema保持15，content升级为`0.18.0-sample`；不增加字段或枚举。当前38个Sheet、37数据表921条、FieldDictionary374条、Enums120条、35组402个ID，content hash为`c2b5801a0c79db51c1656409279be16acad7ef7c6f7a5c560b07180c9062a111`。
- Global新增3条float：`blade_trail_lifetime_sec=0.14`是停手或抬手后刀光淡出秒数；`blade_trail_tail_length_ref_px=280`限制可见的最近尾段长度，不改变命中半径；`blade_trail_tip_width_ratio=0.08`是两端宽度相对中段比例，越小越尖。三者必须为正，比例不超过1；缺失/非法值由CFG009定位到表、行、字段并拒绝导出。
- `stance_blade.strokeTrailStyleId`改为新增`stroke_trail_blade`，独立青白外层/主体/白芯且branch颜色透明；刀宽仍18参考像素，笔仍28并用原lightning样式。上述寿命只覆盖刀，笔和双指完整轨迹继续读取既有VfxCue寿命；蓄力资源引用不变。
- AudioCues新增`sfx_blade_hit`和`sfx_blade_finish`，复用`audio_sfx_hit`但分别配置音量、音高区间、冷却和并发；挥刀仍引用`sfx_slash`。FeedbackCues新增`blade_hit/weakpoint/armor_break/death`，普通命中scale=1，弱点/破甲/击杀采用独立短停顿、闪白与震屏。仅更强或已过期反馈可替换当前刀停顿，不以每次命中无限续停。
- `audio_sfx_slash/hit/talisman_hit/armor_break`四个已有AssetManifest地址现在绑定实际原创原型PCM，说明同步更新；Registry类型/键数不变。工作簿原生表TblGlobal扩大到A4:H83、TblAudioCues扩大到A4:H23，保留名称和样式；其余表顺序、字段、公式、合并、验证、保护、冻结与图形结构不变。
- 本节补充第47节炸弹合同：刀的实时结算不能撤回过去命中，按接触顺序在炸弹处停止后续段；笔旧抬手批量路径仍先裁决炸弹。伤害、蓄力阈值、命中半径、三种技能/CD、敌人和关卡数值均未调整。

## 54. T699Z2连续笔与留墨（该任务快照）

- schema保持15，content为`0.19.0-sample`；38Sheet、37数据表930条、FieldDictionary374条、Enums120条、35组411个ID，content hash `ba51cae95c5fb8b5d362ddce62edd035c54e8c9dd302d72ec8e4e1058d98459d`。不增Schema字段/DTO/枚举。
- Global新增`ink_lifetime_sec=3`（float）：每段墨从落墨起存在多久，按年龄渐隐，到期显示/伤害同时消失，切刀不清除，暂停不计时。
- `ink_tick_interval_sec=0.5`（float）：普通留墨伤害节拍；段至少存在一拍才伤害，每拍重查接触者，不按渲染帧扣血。
- `ink_tick_damage=8`（int）：每层、每目标、每拍的基础伤害，先扣护甲，不重复直击的暴击/连斩/能量/评分。
- `ink_max_segments=384`（int）：全场普通墨最多保留的相邻采样段数，满时同时淘汰最旧段的显示和伤害；不是笔数、最大线长或技能CD。
- `ink_max_stacks=1`（int）：同目标同拍最多计入几条不同物理笔；同笔回涂/相邻段永远只算一层，与双指伤害带独立结算。
- 导出器要求对应正类型、寿命大于间隔、容量4–512、层数1–4，否则CFG009拒绝。接触半径读取`stance_talisman.strokeWidthRefPx/2`，无Inspector数值兜底。
- 新增`stroke_trail_ink`并绑定Talisman，三层墨色/透明分叉、蓄力资源引用不变；刀样式不变。普通墨用Global寿命，双指完整预览仍用原VfxCue寿命，不变为普通伤害墨。
- `sfx_ink_touch`复用非静音`audio_sfx_hit`，音量/音高/冷却配置化；`feedback_ink_hit/death`不强停顿/震屏。Registry引用、类型和76键计数不变。
- 权威源与镜像同步，TblGlobal由A4:H83扩至A4:H88、TblAudioCues由A4:H23扩至A4:H24；原生表名/样式、Sheet顺序、字段、公式、合并、验证、冻结及无关值保持不变。

## 55. T699AA2主体尺度与命中边界（该任务快照）

- schema16/content`0.20.0-sample`；38Sheet、37数据表936条、FieldDictionary380条、Enums120条、35组411个ID。content hash为`8b8e6c91c7dd6a8ff0b8aaf10f42b595a1bde542d921205112274db91786ea1a`，Runtime兼容0.20.x。
- Enemies新增六个必填float。`bodyHeightRefPx`（1～1080）表示角色核心身体显示高度，不含武器、尾部或透明留白；以1080参考屏幕为尺度，而非源PNG像素。
- `bodyCenterXNorm/bodyCenterYNorm`（0～1）标定主体中心在首帧Sprite矩形中的位置，左下为(0,0)，右上为(1,1)；不是出生位置，也不是整张动画图集坐标。
- `bodyWidthNorm/bodyHeightNorm`（0.01～1）是主体矩形占该Sprite矩形的宽/高比例。框应覆盖可被划中的核心身体，不追随动画姿势变化；两轴中心±半尺寸必须落在0～1内。导出器越界报CFG009，Runtime加载无效值报CFGRT017并拒绝发布快照。
- `contactScale`（0.01～1）将上述主体命中框等比内缩成与玩家接触的身体范围，越小越接近才扣接触伤害；不改变美术大小、刀/笔宽度或伤害值。炸弹依然禁止接触伤害。
- 缩放=目标主体高度÷首帧主体原始高度。主体中心同时用于命中框、墙占位、墨/伤害带与无尽占位事实；弱点半径始终保持WeakpointRules的参考像素值。
- `EnemyBehaviors.indicatorRadiusRefPx`复用现有值：炸弹红圈同时是实际圆形命中边界，划线自身半径正常参与扫圆接触；幽灵提示环仍只是位置提示，不覆盖主体判定。新增字段未改变HP/速度/攻击/CD/无尽模板。
- 工作簿补齐中文字段名与业务说明；修正既有原生表范围漏行/漏列：TblEnemies `A4:N11→A4:U12`，TblFieldDictionary `A4:J252→A4:J386`，保留表名/样式、无关内容、公式、冻结、合并、验证和保护。

## 56. T699AA3队伍路线与画外可见窗口（历史快照）

- schema17/content`0.21.0-sample`；38Sheet、37数据表953条、FieldDictionary387条、Enums123条、35组418个ID。content hash `09c6cb34f62f0d8e8b6f4100388de0d1a21424e0f9d2f7268e597ac61e9a310a`，Runtime兼容0.21.x。
- EncounterTemplates新增必填字段：`routeType`（Straight/Arc/Charge）、`routeSpeedRefPxSec`（1～500）、`formationSec`（1～20）、`arcHeightRefPx`（-100～100）、`chargeWindupSec`（0.1～5）、`chargeSpeedRefPxSec`（1～800）、`rangedHoldSec`（0.1～20）。速度均为参考像素每秒；保形/准备/停留单位秒。共用模板路线消除混合池各自Sine/Dive干扰；阶段速度倍率仍生效，池内个体精英速度不再拆散队伍。
- `routeType`：Straight整体平移；Arc全队共用一次浅弧；Charge近战保形后准备、锁向并加速。Ranged/Support无论模板类型均停留后右退；炸弹静止/Boss独立路线不消费这些字段。
- Global新增：`endless_entry_padding_ref_px=220`、`endless_body_margin_ref_px=120`、`endless_combat_bottom_normalized=0.22`、`endless_combat_top_normalized=0.82`、`endless_charge_cue_length_ref_px=100`、`endless_charge_cue_width_ref_px=6`（float），`endless_charge_cue_color=#FFB34FFF`（string）。战斗区与设备安全区取交集；缓弧/主体边距从上下内缩，非战斗HUD区不参与槽位映射。
- `EndlessStages.minReactionSec`改为主体首次可见到最早可能接触的真实路径窗口；按实际主体/玩家盒与加速轨迹延长末段，发射前也留足窗口，再加攻击前摇和弹体飞行。`EncounterSlots.spawnPointId`仍引用作者槽位，不直接决定移动怪最终出生屏幕坐标；显式Route保持归一化校验不变。
- 导出CFG009拒绝无效区域/缓冲/箭头颜色、无法容纳缓弧或保形短于延迟入场；生产再按真实素材主体与玩家几何拒绝不可能的路线，不静默夹取或补第二套数值。替换超大主体/改设备布局须复核此几何边界。
- 首轮默认170速度（重型模板140）/5.5秒保形，enc_diagonal使用Arc高度40，enc_dual_lane使用Charge准备1秒/速度360；远程停留4秒。原HP/伤害、技能CD、阶段预算/间隔/倍率、模板权重和槽位值不变。

## 57. T699AA4固定开场与击杀成本（当前快照）

- schema18/content`0.22.0-sample`；38Sheet、37数据表978条、FieldDictionary388条、可见中文字段名398、Enums123条、35组429个ID。content hash `c71e70fd917739b48da72a05cfdcf4ab7ac2a1a594479512c455a58bd3746577`，Runtime兼容0.22.x，主索引381、分组索引74，Registry76键不变。
- EncounterTemplates新增必填float `openingAtSec`：无尽开始后最早安排该组的Gameplay秒数；暂停不计时。`-1`表示正常随机候选，非负表示一次性固定开场；受预算/占位等安全限制可推迟，不跳过或重复。启用的固定时刻必须唯一，固定条必须Combat且weight=0；仍须保留正权重随机Combat和Rest候选以接续无尽。其他负数无效。
- `weight`范围改为非负；它仅用于随机候选间的相对抽取概率，不是刷怪数或固定开场排序。固定条不进入随机池，现有随机条统一openingAtSec=-1。
- 六个新模板最早0/14/30/48/67/90秒：浅斜列、留墨队列、单幽灵、甲龟/火鱼前后排、双路清场、炸弹绕划；新增13槽位、3固定敌人池和1无抖动出生点。沿用安全检查，90秒不触发胜利。僵尸队列速度200、间隔0.7秒，其他开场各自速度仍在表中。
- 僵尸/蝙蝠12HP、火鱼/幽灵24HP、甲龟18HP+18护甲、魂偶32HP+新增独立16护甲，精英池引用魂偶。真实无暴击/弱点/高连击伤害链验证一刀/两刀、两次蓄力破甲收割、三次匹配刀击。原Boss共享护甲60与BossHP、普通刀12/笔7/留墨8每0.5秒、技能CD、投射物与阶段参数不变。
- 工作簿同步更新maxHp、armorHp、weight和openingAtSec中文业务说明。六个原生表仅扩展范围，表名/样式及38Sheet无关值、公式、冻结、合并、验证、保护保持；正式导出生成JSON/hash/IDs与审查样例。

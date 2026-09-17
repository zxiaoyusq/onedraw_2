# DECISIONS

## D-001 · Unity版本策略

- 状态：ACCEPTED
- 决定：采用现有工程已经固定的Unity `6000.5.1f1`，不得在未完成兼容性Spike和新决策前升级或降级。
- 理由：用户已用该版本初始化工程，`ProjectSettings/ProjectVersion.txt` 与本机Editor安装均可核验；T000不为追随原计划建议版本而迁移现有工程。
- 替代：若T110证明官方微信方案不兼容，比较更换补丁、切换已验证版本或最小embedded补丁；必须另写决策。

## D-002 · 配置唯一真相源

- 状态：ACCEPTED
- 决定：Excel为内容源，稳定JSON为构建快照，Runtime不读xlsx。
- 理由：可审查、可验证、适合Web和微信，避免Inspector双主库。

## D-003 · Unity对象引用

- 状态：ACCEPTED
- 决定：AssetRegistrySO只映射assetKey到Prefab、Sprite、Audio和VFX，不保存平衡数值。

## D-004 · 敌人架构

- 状态：ACCEPTED
- 决定：通用EnemyController、状态机和策略注册表，不为每个怪物建立空壳子类。

## D-005 · MVP平台能力

- 状态：ACCEPTED
- 决定：MVP只接存储、震动、生命周期和日志；广告、支付、登录、分享和排行榜不在范围内。

## D-006 · 横屏与参考坐标

- 状态：ACCEPTED
- 决定：横屏，1920×1080参考坐标；输入阈值按Safe Area缩放后的参考像素计算，不依赖Screen.dpi。

## D-007 · Unity工程目录

- 状态：ACCEPTED
- 决定：仓库根目录同时作为唯一Git根和Unity工程根，`Assets/`、`Packages/`、`ProjectSettings/` 不再放入 `game/` 子目录。
- 理由：当前目录已经是初始化完成的Unity 2D工程；避免移动资产产生额外GUID、路径和工具链风险。

## D-008 · T020 Unity包与渲染基线

- 状态：ACCEPTED
- 决定：Unity 6000.5.1f1使用URP 17.5.0、Input System 1.19.0、uGUI/TMP 2.5.0和Test Framework 1.7.0；Unity MCP固定commit `11836003a5e2ffcb7715ecec7e1fbb9d9cdb5bb8`。
- 决定：Graphics默认管线与Low/High质量档统一引用 `Assets/Settings/UniversalRP.asset`，其默认Renderer为 `Renderer2D.asset`。
- 理由：消除Graphics空管线与Git浮动依赖，确保Editor、测试和后续构建使用同一可复现基线。
- 细节：完整直接依赖、质量和输入测试入口见 `docs/PACKAGE_BASELINE.md`。

## D-009 · T110 微信转换 SDK 固定与 Unity 6000.5 补丁

- 状态：ACCEPTED
- 决定：采用微信官方 `wechat-miniprogram/minigame-tuanjie-transform-sdk` 的 `v0.1.33` 发布线，固定 commit `ed4ad28f433c6b52b5fd3f22a6fa155a0c98c228`，不使用浮动分支或已禁用的旧仓库。
- 决定：SDK由 Unity Package Manager embedded 到 `Packages/com.qq.weixin.minigame`。只允许 `WXRuntimeExtDef.cs` 在 `UNITY_6000_5_OR_NEWER` 使用 `GetEntityId` 的单点补丁；较早 Unity 保持上游实现。
- 理由：未修改上游在 Unity 6000.5.1f1 因 `GetInstanceID()` 的 CS0619 无法编译；替代 API 已通过 Unity 反射核验，补丁后全工程编译与回归通过。embedded 使补丁和完整上游快照可复现。
- 许可证：SDK根许可证为 MIT；随包保留 Brotli MIT-style 与 Binaryen 103.0.0 Apache-2.0 许可证。
- 移除条件：官方不可变版本修复该调用，并在 Unity 6000.5.1f1 通过 T110 同等编译与测试矩阵后，删除 embedded 包并恢复纯 Git 依赖。
- 限制：该决定不确认 G2转换、G3 DevTools、G4真机，也不授权迁移 Unity。

## D-010 · T120 可重复微信转换入口与Brotli策略

- 状态：ACCEPTED
- 决定：G2统一通过项目自有 `WechatBuildEntry` 与 `Tools/CI/build-wechat.sh` 调用固定SDK的 `WXConvertCore.DoExport`；输出限定在忽略目录 `Builds/WeChat/**`，Spike配置使用空AppID、横屏、256MB、关闭渲染线程和性能分析。
- 决定：macOS Unity `6000.5.1f1` 使用SDK公开的 `brotliMT=true` 路径。默认单线程路径因错误定位 `Unity.app/PlaybackEngines` 无法运行；这不是新增SDK源码差异。
- 决定：构建包装器在运行前备份、退出后恢复ProjectSettings、embedded SDK配置/元数据、URP构建期字段和SDK临时Assets，避免平台Spike污染可审查基线。
- 理由：第一次完整转换证明默认Brotli路径阻断G2；启用随SDK提供的压缩实现后，Builder、Converter、JSON、产物清单和 `.br` 均通过，并且仓库无平台设置残留。
- 限制：G2为 `PASS WITH KNOWN ISSUES`，不替代G3/G4；93条未匹配替换规则保持BUG-0006，只有实际DevTools和真机可以缩小风险。
- 移除条件：官方固定版本修复macOS路径并在同一Unity版本通过完整G2～G4后，可恢复默认压缩路径并删除兼容策略。

## D-011 · 平台阻塞期间优先推进主内容链

- 状态：ACCEPTED
- 决定：按用户明确指示，T120保持`BLOCKED`并保留现有G2证据，T130保持`BACKLOG`；暂不处理微信开发者工具、真机和打包问题，依赖T040且可独立执行的T200成为唯一`READY`任务。
- 理由：G3/G4需要本机之外的登录工具与设备条件，而P2配置系统到大部分玩法主链不依赖这些运行门；继续主内容可以产生有效进展，同时不伪造平台结论。
- 限制：这是执行顺序延期，不是范围裁剪。`MVP_SCOPE`中的微信四级验证仍必须完成，T120不得改为DONE，G3/G4不得改为PASS。
- 恢复条件：具备已登录微信开发者工具和至少一台可用手机后可恢复T120；无论设备何时到位，平台任务最迟在T640或T750开始前恢复并满足其依赖。

## D-012 · T200配置契约冻结

- 状态：ACCEPTED
- 决定：`Design/Config/GameConfig.xlsx` 为唯一内容源，`config/一笔镇妖_游戏配置表模板.xlsx` 只做字节一致的同步镜像；当前冻结 schema `1` / content `0.1.1-sample`。
- 决定：稳定ID匹配 `^[a-z][a-z0-9_]*$`；玩法权威ID采用 `lv_001_tutorial`、`lv_002_cave`、`lv_003_boss` 与 `boss_tomb_king`。文案键、奖励/教程分组键和资源键是独立命名空间，不跟随玩法ID自动改名。
- 决定：Schema `required` 表示JSON属性存在，FieldDictionary `required` 表示Excel单元格非空；可空字符串导出为空字符串，可空数值/布尔导出为null。Global四个值列组成由valueType判别且恰好一项非空的联合。
- 决定：普通外键使用 `Sheet.field`；分组外键校验目标组存在；`SpawnPoints.levelId="*"` 是唯一通配符；`Rewards.rewardId=conditional` 按UnlockLevel/UnlockFeature/ScoreToken分别校验关卡ID、`feature_`和`token_`命名空间。
- 决定：contentHash对排除自身后的完整配置对象计算SHA-256，采用递归Ordinal对象键序、固定数组排序、UTF-8无BOM和紧凑JSON；生成时间不进入内容。
- 理由：T210导出器和T220校验器需要无歧义的输入、空值、外键、排序及hash合同；先修正与GAME_DESIGN冲突的ID和字段字典必填错误，避免把初始样例缺陷固化到Runtime。
- 限制：T200的项目内审计脚本只用于冻结证据，不是T210导出器或T220生产校验器；本决定不授权Runtime读取xlsx或Inspector保存数值。

## D-013 · T210独立配置导出器与确定性写入

- 状态：ACCEPTED
- 决定：配置导出采用独立 `net8.0` 控制台工具 `Tools/ConfigExporter`；xlsx读取固定为 `DocumentFormat.OpenXml 3.5.1`，直接依赖使用精确版本约束并提交NuGet锁文件。Open XML及测试依赖仅存在于Tools，不进入Unity Runtime。
- 决定：输出顺序和`contentHash`严格执行D-012；所有表显式稳定排序，FieldDictionary按固定Sheet和对应表头序，重复排序键以整行字段作Ordinal/数值兜底，禁止依赖Excel行号、当前区域设置或字典枚举顺序。
- 决定：`export`先在目标同目录写入`.tmp`并强制落盘，重新读取验证顶层顺序、版本、记录数和hash后才原子替换旧文件；`validate`执行同一读取、建模、序列化与内存自检但不写输出。
- 理由：相同工作簿在不同机器和重复运行中必须得到字节一致快照，且导出器异常或自检失败不能破坏最后一份有效JSON。
- 许可证：运行时工具依赖均为MIT；测试依赖为MIT或Apache-2.0，完整版本和上游记录见 `Tools/ConfigExporter/THIRD_PARTY_NOTICES.md`。
- 限制：T210只证明可导出性、契约对齐与确定性，不执行T220的必填、范围、枚举、唯一性、外键或跨表生产校验，不创建T230/T250负责的Unity Runtime资产。

## D-014 · T220生产校验与整包拒绝

- 状态：ACCEPTED
- 决定：`ConfigValidator`在完整工作簿建模后、序列化和原子写入前执行；任一错误以稳定`CFG`错误码和Sheet/Excel行/字段定位并拒绝整包，不半应用、不静默修正。
- 决定：生产合同覆盖必填、类型/范围、稳定ID、主键/组合键、枚举、普通/分组/通配符/conditional外键、连续order、Global联合、Level→Wave→Spawn、星级和Boss全覆盖语义。提供Schema时，FieldDictionary/Enums的类型、可空性、min/max和枚举集合还必须与Schema精确一致。
- 决定：`MovePatternType`与`AttackTriggerType`属于代码拥有的算法合同，当前由导出器登记精确集合；T430实现Runtime策略注册表时必须复用或同步该合同，不能把策略选择变成第二套玩法数值库。
- 测试策略：坏配置样例采用可审查JSON变更清单，只修改正式工作簿读取后的内存副本；37类反例逐一断言错误码、Sheet、Excel数据行和字段，正式xlsx及其镜像、Schema、样例JSON保持只读。
- 限制：T220不生成Unity Runtime快照、DTO、加载服务或AssetRegistry；这些仍分别属于T230、T240和T250。

## D-015 · T230 Runtime一次加载与只读发布

- 状态：ACCEPTED
- 决定：Bootstrap把工具生成的 `gameplay_config.json` 作为 `TextAsset` 交给 `GameplayConfigService`；每个服务实例只解析一次，在局部候选快照上完成严格JSON、schema/content、根与Global版本一致性、contentHash、空键/重复键和组合键检查，全部通过后才发布静态Runtime引用。
- 决定：Runtime兼容线固定为schema `1`和content `0.1.x`。所有业务读取通过 `IConfigProvider` 的显式只读主键/分组索引完成；不公开可变表数组，不在热路径反序列化，不用反射驱动战斗。
- 决定：Unity Runtime直接固定 `com.unity.nuget.newtonsoft-json 3.2.2`（上游 Newtonsoft.Json `13.0.2`）。可空数值/布尔及严格缺失/null语义不能由 `JsonUtility` 无损表达，运行时依赖不得偶然来自开发期Unity MCP的传递依赖。
- 理由：坏包必须在进入MainMenu/Battle前整包失败，正常启动只付出一次解析成本，并为后续玩法提供稳定O(1)配置读取。
- 许可证：Unity包封装使用Unity Companion License；包内列出的第三方Json组件为MIT，版本和边界见 `docs/PACKAGE_BASELINE.md`。
- 限制：T230提交初始JSON快照但不生成hash旁车或ConfigIds，也不实现AssetRegistry；T240/T250分别负责这些后续边界。

## D-016 · T240 AssetRegistry对象引用、占位与构建门

- 状态：ACCEPTED
- 决定：Canonical `AssetRegistrySO`只序列化`assetKey`和`UnityEngine.Object`，Runtime一次校验后发布Ordinal只读索引；场景通过独立`AssetSceneReference`保存明确场景引用。Registry、Inspector和C#均不得复制HP、CD、伤害或其他平衡值。
- 决定：AssetManifest定义76个稳定ID及预期类型；运行时和Editor绑定不使用其中的`addressOrPath`，不以路径或GUID查找资源。替换Sprite、AudioClip或Prefab只修改Registry对象引用，不修改配置ID；场景路径仅存在于明确的Unity场景引用包装中。
- 决定：缺少正式资源的当前阶段按类型复用三个受管占位资产（Sprite、AudioClip、Prefab），`scene_battle`直接引用Build Settings中的Battle场景。作者工具重跑时保留每个键已有的合法类型引用，因此后续可逐项替换而不被占位生成覆盖。
- 决定：Editor菜单和`IPreprocessBuildWithReport`在构建前核对空键、空对象、重复、缺失、额外、类型、持久化Prefab及启用场景；任何失败转换为构建失败。Bootstrap仅在Runtime配置与Registry均通过后进入MainMenu。
- 理由：配置ID需要与Unity资源位置和替换解耦，同时在资源尚未齐备时建立可编译、可测试、可逐项替换的完整绑定合同。
- 限制：共享占位只证明引用覆盖与类型合同，不代表正式表现完成；正式资源接入和视觉验收仍属于各玩法任务及T630，T250只负责配置生成流水线。

## D-017 · T250 同源三生成物与只读漂移门

- 状态：ACCEPTED
- 决定：T250的`generate`必须复用T210/T220的`PreparedExport`，一次生产校验后从同一`ConfigDocument`/`SerializedConfig`生成`gameplay_config.json`、64位contentHash+LF旁车和`ConfigIds.g.cs`；不得新增第二套xlsx解析、排序、hash或数值模型。
- 决定：`ConfigIds.g.cs`放在`Assets/_Game/Scripts/Config/Generated/`，确保实际编入`OneStrokeDemon.Config.dll`；当前按27个定义/分组ID集合生成306个Ordinal常量，并嵌入schema/content/hash。它只消除魔法字符串，不替代JSON内容索引，也不保存平衡值或Unity对象引用。
- 决定：默认`verify`和`Tools/CI/verify-config.sh`只读重建预期字节，任何JSON/hash/C#缺失或单字节漂移以`CFG013`非零失败；只有显式`--update`允许重生成受管文件。脚本在漂移时给出unified diff，不静默修正。
- 决定：一键完整门包含ConfigExporter全套测试及`ConfigPipeline`分类的Unity EditMode/PlayMode；`--skip-unity`只输出PARTIAL。Unity Editor已打开的交互会话可由MCP执行同一分类，但证据必须同时保留脚本的.NET/漂移层和MCP job计数，不能把局部脚本输出伪报为完整一键PASS。
- 理由：代码、Runtime配置与提交快照必须对同一工作簿形成可审查闭环；把生成C#放入正确asmdef并使漂移默认失败，才能在进入玩法开发前阻止“只改Excel”“手改JSON”或遗漏旁车/常量。
- 限制：T250不实现通用全项目CI、Web/微信构建或玩法逻辑；这些分别属于T740、T750和T300以后任务。

## D-018 · T300 单活动指针、Safe Area参考空间与UI起笔门

- 状态：ACCEPTED
- 决定：`IPointerInput`只发布一个统一的Mouse/Touch事件流；事件包含屏幕/参考坐标、来源、pointerId、时间、阶段与取消原因。MVP锁定首个物理TouchControl或Mouse，其他触点在当前指针终止前全部忽略，不做多指手势。
- 决定：参考宽高只由Bootstrap读取已验证配置`Global.reference_width/reference_height`并注入Input Runtime；Safe Area来自每次转换时的`Screen.safeArea`。Safe Area外不能起笔，合法起笔移出后夹紧到参考边界，绝不读取`Screen.dpi`。
- 决定：UI门使用当前EventSystem的uGUI Raycast且只在Began前检查；UI上起笔永不转换为战斗笔迹，从非UI起笔后经过UI仍连续。失焦、应用暂停、适配器禁用、系统取消或活动设备断开都发布一次明确Canceled，后续重复生命周期通知幂等。
- 理由：后续采样、识别、命中和视觉必须消费同一个设备无关、分辨率无关且可回放的输入真相；在入口固定单指所有权、坐标空间和取消语义，可避免UI误攻击、刘海偏移与后台残留笔迹。
- 限制：T300不实现采样距离、点数/长度裁剪、识别、轨迹或命中；这些从T310开始。真机Safe Area形状、触摸延迟和平台暂停仍由T120/T640/T710独立验证。

## D-019 · T360架势公式外键、命中结算次序与评分伤害维度

- 状态：ACCEPTED
- 决定：配置契约升级为schema `2` / content `0.2.x`。`Stances.damageFormulaId`是到`DamageFormulas.formulaId`的必填普通外键，取代任何调用方或C#维护的架势到公式映射；`DamageFormulas.scorePerDamage`显式配置每点原始伤害进入评分的系数。该版本决定只替代D-012/D-015中的当前版本冻结值，其他唯一真相源、空值、外键、hash和一次发布合同继续有效。
- 决定：`DamageCalculator`是无MonoBehaviour依赖的纯规则。伤害依次组合架势、方向、弱点、连斩和暴击倍率；方向失败同时组合公式与防御表的失败倍率。评分组合配置命中奖励、弱点加值、方向/连斩奖励与`原始伤害 × scorePerDamage`；能量组合命中值、弱点加值与方向/连斩奖励。三种结果分别在公式末尾使用`MidpointRounding.AwayFromZero`取整。
- 决定：`ComboService`只接收外部单调时间戳，按T350稳定命中顺序逐目标计数；间隔等于`Global.combo_timeout_sec`仍延续。`ScoreService`累计伤害、评分、已赚取能量和命中维度，但不拥有玩家当前能量、上限或消耗。
- 理由：架势若由调用方传formulaId，T400必然形成第二映射；若评分只使用`scorePerHit`，暴击造成的伤害不会进入GAME_DESIGN规定的“伤害”评分维度。把两项都纳入配置契约可使公式独立断言且不硬编码平衡系数。
- 限制：T360不扣敌人HP、不控制弱点窗口、不拥有玩家状态，也不实现投射物弹反、无伤或剩余时间评分；这些分别属于T420/T400/T370/T550及其后续任务。

## D-020 · T370投射物交互优先级、归属追溯与确定性回收

- 状态：ACCEPTED
- 决定：T370复用现有`Projectiles.cuttable`、`reflectable`和`requiredStanceId`，不升级配置版本。处理顺序固定为架势门→反弹→切断→不可切断；当两个开关都为true时反弹优先，同一笔迹不会同时回收。
- 决定：每枚投射物同时保存当前归属与不可变原始归属。反弹只把当前归属切换为玩家并反转显式单位方向，原敌方实体、表内`projectileId/damage`和反弹次数进入`ProjectileDamageSource`；阵营过滤使用当前归属，因此反弹弹体可伤原敌方而不会伤玩家。
- 决定：`ProjectileController`在参考像素空间按表内速度和寿命做确定性Transform位移，不使用不可控物理力。所有终止路径先发布快照，再清空规则、归属、位置、方向、时间、命中ID、Collider和Transform并停用对象；同对象下一次生成必须以新规则和新来源覆盖全部运行态。
- 理由：只保存一个“owner”会在反弹后丢失原攻击来源，只看`cuttable`会让同时可切/可反弹的现有内容产生歧义；固定优先级和双来源快照可使伤害归因、目标阵营及回收复用独立断言。
- 限制：T370不实现T400玩家HP/架势状态、T420敌人HP/状态机、T430攻击策略或T440通用对象池；这些系统只消费本任务公开的归属、伤害和回收结果。

## D-021 · T400玩家状态、目标架势冷却与战斗事件边界

- 状态：ACCEPTED
- 决定：T400不升级配置版本，直接复用`Players`、`Stances`和`Skills`现有字段。`PlayerCombatModel`拥有HP、当前能量和唯一`StanceService`；初始HP取`Players.maxHp`、能量为空槽，受击无敌、能量上限、默认架势、终极技能及其能量消耗均沿配置读取，不在Inspector或C#复制平衡值。
- 决定：成功切换采用“切入目标行”的`Stances.switchCooldownSec`，并立刻发布该目标行`onSwitchEffectGroupId`作为效果意图；等于冷却边界允许切换，同架势和冷却拒绝不发布事件。T410负责解释和执行EffectGroup，T400不提前执行技能效果。
- 决定：当前架势快照统一提供给轨迹、伤害和投射物入口：轨迹读取`strokeWidthRefPx`，伤害沿`damageFormulaId`及倍率解析，投射物继续执行T370 `requiredStanceId`门并同时暴露`projectileCutMultiplier`。调用方不得维护刀/符分支表。
- 决定：控制器按状态变化发布稳定序号事件；致死固定先`HpChanged`后`Died`，模型只在HP首次归零时标记死亡，后续同帧事件不重复。死亡后拒绝能量获取/消耗和架势切换；有效技能扣能还必须先满足`Skills.requiredStanceId`。
- 理由：把当前架势或能量留在UI/场景脚本会形成多个状态真相；把即时效果直接写进切换控制器又会提前侵入T410。纯模型、配置快照和效果意图可让同一状态被战斗/表现消费，并独立验证一次性死亡与原子扣能。
- 限制：T400不实现技能CD/效果执行、治疗/复活策略、敌人状态、战斗流程或HUD；这些分别属于T410、T420、T510和T600。场景与Prefab接线也留给对应集成任务。

## D-022 · T410显式效果注册、目标选择与终极有效笔势门

- 状态：ACCEPTED
- 决定：配置契约升级为schema `3` / content `0.3.x`。`EffectType`新增`Heal`与`ClearProjectiles`，终极`fx_ultimate_seal`在减速后显式清弹；Enums、JSON Schema、导出器代码注册集合和Unity `EffectExecutorRegistry`必须精确对齐，未知类型不能反射发现或静默跳过。
- 决定：`SkillService`统一执行Skill触发类型、有效笔势/输入窗、冷却、T400架势/能量门，再按`SkillEffects.order`调用显式`IEffectExecutor`。`TargetType`由单一选择器解释主目标、世界作用域、半径/上笔/手势区域及全敌/普通敌/Boss；目标顺序沿调用方稳定列表。条件表达式只支持显式比较语法，缺变量为不成立，非法语法在扣能前失败。
- 决定：效果通过`ISkillEffectWorld`和`ISkillEffectTarget`适配当前/后续战斗对象；治疗封顶且不复活，清弹、减速、重复笔迹和下笔倍率走世界端口。新增由12类现有效果组成的技能只改表，不创建每技能MonoBehaviour；T420/T440接入敌人和投射物时实现端口，不反向复制技能数值。
- 决定：`Gesture`与`Ultimate`必须收到调用方的有效笔势事件且不超过配置输入窗；无效、超时、冷却、架势或能量拒绝都不部分扣能。当前终极执行顺序为减速→清弹→全敌伤害→普通敌低血处决→Boss易伤，等于2.5秒输入窗边界有效。
- 理由：仅在C#添加治疗/清弹会使配置枚举与运行时能力分叉；按技能写组件会让内容组合变成代码发布。冻结注册表、选择器和门控次序后，策划可用现有效果组合新技能，同时保持错误可定位、顺序可回放和终极不能被计时器误判成功。
- 限制：T410不实现T420敌人状态机/具体Damageable、T430攻击策略、T440实际对象池、T510完整`UltimateDrawing`战斗流程、T600 HUD或T620表现；PlayMode只验证真实GameObject玩家、有效笔势事件和世界/目标适配端口。

## D-023 · T420敌人攻击时序、护甲优先与显式打断恢复

- 状态：ACCEPTED
- 决定：T420不升级配置版本，直接复用`Enemies`、`EnemyAttacks`、`DefenseRules`、`WeakpointRules`和`Buffs`。状态机只接收配置快照与外部单调时间，`cooldownSec`定义完整攻击周期，内部依次为Windup、Attack和剩余Recovery；弱点窗与攻击打断窗均相对攻击开始且包含边界。
- 决定：T360弱点结果不能单独强制打断；当前敌人还必须处于Windup/Attack，并满足该攻击行的笔势与打断时间窗。弱点/攻击配置没有眩晕时长，所以此类打断保持无限期Stun直到调用方显式恢复；只有配置Stun Buff按配置持续时间自动恢复。
- 决定：来伤先消耗配置护甲，溢出进入HP；护甲从正数首次归零只发布一次配置`breakEffectGroupId`意图。死亡、重复打断和回收分别只产生一次状态/事件，回收必须清空全部运行态后才允许同一对象复用。
- 理由：把`cooldownSec`另当额外Recovery会把表内攻击频率拉长；只看弱点标记会绕过攻击自身的笔势教学；为缺失的眩晕时长写常量会形成第二数值库。冻结组合条件与显式恢复可以保持配置真相并把后续策略选择留给T430。
- 限制：T420只发布攻击/击退/破甲等运行时意图，不实现T430的移动、攻击、防御、支援策略与Telegraph，不实现T440通用对象池、T450内容装配或T460 Boss阶段覆盖。

## D-024 · T430显式策略注册、状态边界执行与配置护盾

- 状态：ACCEPTED
- 决定：配置合同升级为schema `4` / content `0.4.x`，新增`DamageReduction` Buff类型，并用`buff_shield_50 -> fx_puppet_shield`配置链表达摄魂道傀支援护盾。减伤只由Buff的`magnitude/durationSec/maxStacks/stackMode`决定，运行时不按敌人ID或技能ID写特例。
- 决定：移动、攻击触发分别使用显式注册表，完整覆盖当前`MovePatternType`与`AttackTriggerType`枚举，未知值失败。移动只消费配置路径、速度、振幅和频率及调用方移动时钟；攻击只消费调用方已判定的触发事实，并按配置order/weight稳定选取，从效果和投射物合同生成近战、投射物、冲撞或支援动作。
- 决定：攻击预警在T420 `BeginAttack`成功时打开，动作在纯状态机`Windup -> Attack`边界恰好执行一次；恢复、眩晕、死亡或回收都关闭并清空预警。动画事件只负责表现同步，不能成为伤害、弹体、冲撞或护盾实际执行的唯一来源。
- 决定：防御服务仅映射笔势、架势、命中/失败倍率、反伤与破甲意图，继续由T360/T420负责实际伤害与生命状态；策略运行时不复制伤害公式或配置数值。
- 理由：按敌人ID分支会使T450内容组合再次依赖代码发布；在策略层猜测距离/HP阈值或依赖动画事件会引入不可回放的隐式规则。显式注册、外部事实和状态边界执行可让相同策略跨敌人复用，并让未知合同在加载或测试阶段失败。
- 限制：T430不创建通用对象池、不装配六种敌人内容、不实现Boss阶段或完整关卡流程；这些分别属于T440、T450、T460与T500以后任务。

## D-025 · T440共享family容量、显式租约与确定性耗尽

- 状态：ACCEPTED
- 决定：配置保持schema `4`并升级content `0.5.x`。敌人/VFX沿各自行读取预热，投射物按新增Global统一预热，伤害数字按配置池大小预热；四类family容量和耗尽策略全部读取Global，策略值只允许`Reject`或`ReuseOldest`。
- 决定：Core `ObjectPoolService`只以显式租约管理活动对象。租约包含pool/family、重开generation和单调激活序号；同family下所有ID池共享活动容量。`Reject`不改变池状态，`ReuseOldest`先完整回收family内最旧活动对象再获取目标池对象，重开回收全部活动租约并推进generation。
- 决定：`activeSelf=false`不等同于容量已释放。对象因玩法结束可先清空自身状态，但持有者仍须用精确租约调用服务释放；旧租约、重复释放和未知对象不影响当前租约。泄漏报告以尚未归还的活动租约为真相。
- 决定：敌人、投射物、VFX和伤害数字都实现`IPoolable`完整重置；敌人额外清除外部战斗事件订阅和事件序号，四类对象均恢复池父节点/标准Transform并停用。VFX保留每池不可变配置但清空播放态，伤害数字不在T440引入表外生命期常量。
- 理由：只看GameObject开关无法区分自停用、旧租约和已归还容量；每ID独立上限又会绕开全局活动预算。共享family容量、显式generation租约和确定性最旧复用可以让清场/重开可断言，并让配置直接控制内存预热和峰值行为。
- 限制：T440只提供池合同、配置映射与可复用池项，不负责T450敌人内容装配、T500波次所有权、T620反馈编排、场景/Prefab接线或平台构建。

## D-026 · T450只读敌人目录、资源类型路由与策略租约同生命周期

- 状态：ACCEPTED
- 决定：T450不升级配置版本。`IConfigProvider.GetEnemies()`公开只读敌人快照，`EnemyArchetypeCatalog`从表内自动选取非Boss行，聚合已有移动/攻击/防御/弱点/文案/资源合同并按ID稳定排序。不在产品C#中列六怪ID，不为每怪派生`EnemyController`子类。
- 决定：每个非Boss攻击必须有正前摇，打断窗必须跨过执行边界。目录用不含ID/数值的策略特征摘要检测重复教学点；当前六怪分别以可切可弹火符、横斩打断冲车、蓄力破甲、符术/弧线克幽魂、斜斩俯冲和精英护盾支援形成独立语义。
- 决定：资源创建只根据`AssetManifest.assetType`路由Sprite或Prefab，并从T240 Registry取Unity引用。`EnemyArchetypeActor`与T440池租约同生命周期：获取后才Spawn和创建T430策略运行时，任何池回收先Dispose策略再完整重置敌人。
- 理由：若关卡或Prefab为六怪分别拼接组件，HP/速度/攻击改动仍会需要代码或Inspector同步；若策略订阅不跟随池租约，重开或最旧复用会保留旧攻击世界。只读目录与单一装配路径让内容变更直接来自表与Registry。
- 限制：T450仍使用T240类型占位资源，不声称正式动画、视觉或身体碰撞形状已完成；不实现T460 Boss阶段、T500关卡时间轴、T510战斗流程或T630正式资源。

## D-027 · T460以纯阶段状态机重建Boss战斗档案并顺序执行进入动作

- 状态：ACCEPTED
- 决定：配置保持schema `4`并升级content到`0.5.1-sample`。镇墓玄甲王的HP区间、移动模板、攻击集、防御、弱点、进入效果和双语文案全部由`BossPhases`及外键表提供；二、三阶段使用独立Boss移动模板，让速度变化也只改表。
- 决定：`BossPhaseStateMachine`只消费当前HP比例，按连续阈值顺序推进。等于边界立即换阶段；HP回升和重复观察不重放；单次非致死大伤害跨越多段时仍依次发出所有阶段进入事件，致死则直接进入死亡语义。目录加载同时拒绝非Boss归属、断号、空洞、重叠、空进入效果或空文案。
- 决定：`BossPhaseController`在阶段切换时取消旧攻击/眩晕，保留Boss当前HP与上限，按新防御重置护甲并替换弱点，释放旧策略订阅后从新移动/攻击配置重建T430运行时，再经T410效果链执行进入动作并发布一次阶段事件。
- 理由：把阈值或三套战斗数值写进Boss组件会形成第二配置库；把动画结束当换阶段真相会因表现资源长度变化产生时序漂移。纯规则顺序推进与状态边界重建可独立测试，也能保证非致死大伤害不吞掉进入动作。
- 限制：T460只提供Boss三阶段运行时，不实现T500关卡时间轴、T510战斗流程、T540完整Boss关卡胜败回路、正式演出资源或平台构建。

## D-028 · T500用显式世界回执提交出生并隔离玩家动作门

- 状态：ACCEPTED
- 决定：T500不升级配置版本。`LevelCatalog`沿现有Levels/Waves/Spawns/SpawnPoints/EnemyModifiers查询构造只读定义并执行运行时所有权、连续order、枚举、范围和Boss结束条件校验；产品代码不维护关卡、波次、敌人或出生点ID列表。
- 决定：出生时间线按表内时刻和稳定ID顺序展开，只有`ILevelSpawnWorld`成功接收并给出唯一实体ID后才提交。`maxAlive`或世界拒绝形成可重试背压，不丢请求；归一化出生点及完整修饰器随请求交给世界适配器，Level层不依赖具体敌人池，也不把修饰数值复制到Inspector。
- 决定：玩家确认只消费当前正等待的`PlayerConfirmed`开始/结束门，暂停和提前事件不锁存。非动作门可用大delta追赶，动作门不能被计时器跨越；暂停时关卡时钟、波次、出生和确认全部冻结。`TimeElapsed`结束把唯一可用的`endDelaySec`解释为本波持续时间，其余结束条件把该字段解释为条件成立后的延迟。
- 理由：先移动时间线游标再请求对象池会在容量耗尽时永久吞怪；把确认保存为全局布尔值会让早到事件自动跨过未来教程门；在Level层直接依赖敌人Prefab/池又会把关卡规则和实例化生命周期绑定。显式回执、当前门消费和世界端口让同一纯规则可在EditMode回放，也能由后续T510/T520接入实际战斗世界。
- 限制：T500公开`durationLimitSec`到时事实但不判Victory/Defeat，不实现Countdown/UltimateDrawing/Paused流程、具体关卡教学、完整Boss关、HUD、清场策略或正式资源；这些仍属于T510及后续任务。

## D-029 · T510统一时间源、叠加暂停与一次性胜负裁决

- 状态：ACCEPTED
- 决定：T510不升级配置版本。流程设置只沿`Global.battle_countdown_sec`、`Global.pause_on_focus_lost`和`Players.ultimateSkillId -> Skills`映射；统一时间源区分未暂停流程、未缩放战斗和受配置Effect缩放的战斗时间。Countdown不推进关卡，Playing/UltimateDrawing使用同一战斗delta，Paused与终态完全冻结；暂停恢复保留倒计时进度。
- 决定：终极按钮只把Playing切到UltimateDrawing。成功同时要求非零且本局单调递增的`gestureEventId`和T410对配置终极产生的`SkillActivationResult.Activated`，旧笔迹事件不能跨绘制重放；等于配置输入窗边界有效，严格超过只取消。无效、超时、暂停或主动取消都不能由计时器升级为成功，也不能绕过T410能量/架势/死亡原子门。
- 决定：FocusLost、ApplicationPaused和玩家暂停使用独立位原因。首次暂停统一请求取消当前笔迹，重叠原因全部解除后才恢复；若从UltimateDrawing暂停，本次绘制取消且恢复目标固定为Playing，避免后台旧输入继续生效。
- 决定：`BattleFlowCoordinator`把T500 LevelCompleted/durationLimit事实与玩家死亡在同一裁决点消费；同帧死亡或到时优先于关卡完成，得到Defeat。终态后拒绝所有后续裁决，Victory/Defeat互斥且Settled事件只发布一次。
- 理由：若各系统各读Unity Time，慢动作、暂停和关卡时限会漂移；若用单布尔暂停，失焦与系统暂停回调顺序会提前恢复；若胜负按回调先后直接结算，同帧事件会产生双结算或平台相关结果。统一切片、暂停原因集合和单点事实裁决使流程可回放并保持玩家动作门。
- 限制：T510只提供纯流程/时间/事件合同和T500协调器，不制作T520教学编排、T540完整Boss关、T550结果/存档、T600 HUD、清场演出或场景/Prefab接线。

## D-030 · T520以当前步骤事件锁存完成并仅门控波次结算

- 状态：ACCEPTED
- 决定：配置保持schema `4`并升级content到`0.5.2-sample`。`TutorialDefinitionFactory`只沿`Levels.tutorialId -> Tutorials -> Texts`构造连续步骤，并用显式协议解析事件、`event>=positiveInteger`阈值和手势；未知协议在进入玩法前失败。当前教学内容用6步/6波/15怪覆盖普通斩、弱点、同笔三目标、切弹、架势切换和Circle终极。
- 决定：步骤分为WaitingForTrigger、Active和Completed。只有Active步骤的配置完成事件可被锁存；最短展示时间只决定已观察动作何时发布完成，绝不自行产生完成。错误、旧或未来事件不缓存到下一步，玩家在展示下限前已正确操作时也不被迫重复。
- 决定：`blockProgress`只在当前步骤Active时阻止T500波次结束条件求值，不暂停时钟、出生或战斗实体。步骤完成转回等待触发后立即放开当前波；下个真实玩法事件触发新步骤时再门控当时波次。最终`PlayerConfirmed`波只在整个教程完成时确认，且终极成功仍由T510 gestureEventId与T410配置技能结果共同证明。
- 理由：固定秒数自动翻页无法证明玩家学会动作，把整个关卡暂停又会使敌人/弹体/弱点等触发条件永远不出现；若早到正确动作被丢弃，玩家还会被要求重复。事件锁存、最短展示与仅结算门控能同时保持真实战斗和确定性教学进度。
- 限制：T520不实现T650正式教程遮罩、手势动画、跳过/回看，不新增复杂剧情或精确书法门，也不提前调整T530普通关、T540 Boss关、T550结算和T600 HUD。

## D-031 · T530以表内战术段、容量和错峰约束完成普通关

- 状态：ACCEPTED
- 决定：配置保持schema `4`并升级content到`0.5.3-sample`。`lv_002_cave`只组合T450已有的5种普通怪和1种精英怪，以8波/23条出生行/45个敌人形成四个双波战术段；不增加代码型敌人、关卡ID分支或第二套数值来源。
- 决定：难度同时由敌人组合、出生节奏和`maxAlive`递进，但每波容量必须覆盖配置并发且继续服从T500背压。对需要不同架势处理的危险目标，出生时刻至少错开配置中的最大架势切换冷却1秒；第5、7、8波通过既有精英修饰器请求表达精英压力，不在关卡运行时改写基础属性。
- 决定：T530玩家路径验证实际六种原型和全部45次出生、五类攻击语义、三次精英修饰请求、210秒内Victory及池零泄漏。修饰器在本任务只验证T500世界请求边界；把修饰属性真正应用到T450演员统计若需扩展，应另立通用任务，不能为单关加入专用分支。
- 理由：战术节奏若写在协调器或Prefab中，改波次仍需改代码；只提高数量又可能造成同时互斥输入或池背压假难度。表内分段、容量上限和架势错峰使普通关可重导、可回放，也能用纯配置变体证明节奏调整不改产品C#。
- 限制：T530不实现T540 Boss整关、T550结算、T600 HUD、T620表现、T630正式资源或平台构建，也不声称原型占位资源已经达到最终玩家可读性。

## D-032 · T540仅在配置Boss出生后绑定阶段运行时并以新实例重试

- 状态：ACCEPTED
- 决定：配置保持schema `4`并升级content到`0.5.4-sample`。`lv_003_boss`用2波/6条出生行/12个敌人表达11怪混合前置门和唯一Boss波；240秒时限、8000/12000/17000星级阈值、Boss三阶段攻击/进入效果/防御/弱点与中英文提示全部来自既有配置表和外键，不在产品代码或Inspector复制。
- 决定：通用`BossLevelCoordinator`组合T500时间轴、T510胜负流程、T460阶段控制器与T410效果链，只在世界成功生成配置Boss并返回对应控制器后绑定阶段运行时。Boss仍存活时拒绝`BossDefeated`通知；Victory、Defeat和Dispose都统一释放阶段攻击、效果和HP事件订阅，终态后不再接收阶段变化。
- 决定：失败重试创建全新的协调器与世界实例，不复用上一局的T510终态、阶段状态、实体租约或事件订阅。T540用自动化玩家路径证明Defeat后旧Boss受伤不会再触发阶段事件，新实例可从头完成三阶段并Victory，且两局池活动泄漏均为0。
- 理由：在Boss实际出生前预建阶段运行时会让时间轴、对象池和Boss生命所有权分裂；信任任意击败通知会绕过处决；复用终态协调器则容易把订阅和阶段计数带入下一局。延迟绑定、存活校验、统一释放和新实例重试使整关保持配置驱动且生命周期边界可测试。
- 限制：T540不实现T550奖励/存档/面向玩家的三连重开入口，不制作T600 HUD、T620表现、T630正式资源、T650教程UI、正式过场或平台构建；自动化PlayMode证据不能外推为最终视觉可读性或真机体验。

## D-033 · T550以稳定结算ID原子发布版本化进度并显式替换战斗会话

- 状态：ACCEPTED
- 决定：配置保持schema `4`并升级content到`0.5.5-sample`。最终分数以T360战斗分为基底，Victory再按Global配置叠加弹反次数、无伤与剩余整秒；星级与奖励分别只读Levels阈值和Rewards条件/类型，不在结果代码保存关卡、阈值、数量或奖励ID。
- 决定：ProgressSave v1保存有序的关卡最佳、解锁、非付费积分和已应用settlementId。首次结算先构造候选快照并经`IProgressSaveStore.Write`成功后才替换Current；重复ID直接返回Duplicate且不写盘。坏结构、非法范围和未知配置ID回退由Levels图求得的初始根，未来版本或缺迁移链不猜测兼容，版本升级只经`IProgressSaveMigration`显式执行并在完整迁移、目录校验后写回当前格式。
- 决定：Restart/NextLevel不复用当前协调器或对象池状态，而由`IBattleSessionFactory`创建新会话；替换前统一Dispose旧会话。NextLevel还必须同时满足当前Victory、配置后继存在且结算后已解锁。T550只依赖存储端口，不直接调用PlayerPrefs或微信SDK，平台适配继续归T130。
- 理由：如果用显示分数或按钮点击次数判重，生命周期重复回调仍会重复奖励；如果先发布内存状态再写盘，失败会让本局与重启后进度分叉；如果Restart复用终态对象，订阅、租约和一次性裁决会跨局残留。稳定ID、写后发布和会话所有权边界使结算可重试、存档可迁移且重开可验证。
- 限制：当前存档是本地最小模型，不含云同步、冲突合并、付费货币、加密或平台存储实现；T550不制作T600结算HUD。PlayMode已证明三次重开和下一关替换无活动池租约，但不能替代T710长期生命周期、T120微信DevTools或真机持久化验证。

## D-034 · T600以单向状态投影驱动无业务逻辑HUD并统一Safe Area根

- 状态：ACCEPTED
- 决定：配置保持schema `4`并升级content到`0.6.0-sample`。HUD通用中英文词汇新增到Texts，关卡、架势和终极名称继续读取既有显示文案外键；Presenter只接收配置、只读HUD状态源、View和命令端口，不在C#、Inspector或View复制显示文案、技能费用或关卡结果。
- 决定：`BattleHudStateBinding`统一订阅Player、Combo、Score、BattleFlow和ResultService事件并投影原始只读值；Flow只在状态变化或结算事件刷新，避免取消笔迹等非显示事件造成重复渲染。Presenter产生不可变ViewModel并独占按钮门，本地化和奖励格式化；View只渲染并转发意图，命令端口负责实际暂停、终极和导航动作。
- 决定：BattleHUD由运行时工厂创建Screen Space Overlay Canvas，参考尺寸读取Global，所有关键面板统一挂在一个动态Safe Area根下。T600用Bootstrap真实配置PlayMode装配该入口并验证自定义屏幕安全矩形、HUD数值、暂停/终极和结算导航；当前Battle灰盒尚无完整生产关卡组合根，因此不为接线而手工改Scene YAML或虚构新的战斗装配所有者。
- 理由：若各控件分别订阅战斗服务，状态一致性、解除订阅和按钮门会分散；若View直接调Model，测试点击与真实战斗流程会形成双重规则；若各面板各自计算安全边距，设备适配容易漂移。单一投影、Presenter和Safe Area根使UI可复用、可测试，并为后续完整组合根与T640布局适配保留明确边界。
- 限制：T600不提供中文TMP字体/fallback、完整多比例/左右手适配、正式PSD资源、受击反馈或教程遮罩；头less PlayMode证明接线和布局数学，不替代T610字体截图、T640多设备截图、T120 DevTools或真机视觉验收。

## D-035 · T610以配置字符并集生成静态主字体与中文fallback

- 状态：ACCEPTED
- 决定：字体源固定为Google Fonts官方仓库提交`2894aab31764f10f29c421bdfd2340d3b382d384`的OFL Noto Sans SC。上游完整字体只作本地构建输入；交付物实例化weight 500、去除保留字体名并重命名为`One Stroke Demon UI`，只保留项目字符清单，同时随包保存OFL全文、来源和SHA-256。
- 决定：字符清单是全部受管`texts[].zhCN`、可打印ASCII、NBSP及常用中文UI标点的确定性并集。T660新增入口文案后当前清单为299码点，TMP使用96字符512×512静态Latin主Atlas与203字符1024×1024静态中文fallback，关闭运行时多Atlas；TMP Settings全局fallback和HUD显式资源路径均指向这条链。Unity作者工具导入固定uGUI包的Essential Resources并删除未使用的LiberationSans大Atlas、源字体及非移动shader。
- 决定：验收不以“无Console报错”代替字形证据。EditMode逐码点核对配置、清单、子集hash、静态Atlas预算和fallback；PlayMode读取实际`TMP_CharacterInfo`拒绝replacement glyph，检查HUD/结算无overflow/truncate，并用图形设备保存1920×1080中文HUD与动态伤害数字截图。
- 理由：完整CJK源字体和动态Atlas会增加包体、运行时内存与首次缺字抖动；系统字体不可再分发且跨设备不一致；只验证配置静态文案又会漏掉数值格式字符。固定许可来源、最小子集、静态分层Atlas和配置漂移测试使中文显示可复现且包体边界明确。
- 限制：T610的Metal截图不替代Web/微信压缩包、低端机字体内存、DevTools或真机验证；多比例/刘海/左右手布局仍属T640，战斗反馈、正式美术和教程遮罩分别属T620/T630/T650。

## D-036 · T620以只读反馈事件驱动预缓存、池化的多通道表现

- 状态：ACCEPTED
- 决定：配置升级为schema `5`/content `0.6.1-sample`，新增五行`FeedbackCues`作为事件到VFX、音频、时间缩放、白闪、震屏、数字和震动强度的唯一数值映射。`CombatFeedbackService`只接收既有战斗结果或显式不可变事件，不持有Damageable、分数或弹体写端口；破甲、弱点和普通命中的选择优先级属于事件协议，具体强度与cue全部由配置取得。
- 决定：Unity输出在创建时解析配置、从T240 Registry取得全部AudioClip/VFX Prefab并预建音频并发通道，再沿T440 family/pool合同租用VFX和伤害数字。命中时只发布已缓存资源、推进T510统一时间源、闪白/震屏并返回池；目标颜色、相机基位、TMP文本/透明度、VFX染色/缩放和租约在完成、重开或Dispose时恢复。
- 决定：震动通过`ICombatFeedbackVibration`注入，并由Service总开关门控；Gameplay/Presentation不调用微信SDK静态API。T130未来可把该端口适配到`IPlatformService`，关闭震动只抑制平台请求，不影响视觉和音频反馈。
- 理由：若每个敌人或伤害分支各自播放表现，会复制强度数值并让反馈反向改变结算；若命中时才从Resources/路径加载，会制造首次卡顿且绕过Registry；若震动直接调用SDK，Editor/Web测试和用户开关都会失去统一边界。只读事件、配置档案、预缓存与端口门控保持战斗真相单一并让表现可独立验证。
- 限制：T620继续使用T240类型正确的占位AudioClip/VFX Prefab，因此验证的是cue路由、层次与生命周期而非T630正式资源品质；多比例布局、教程遮罩、Web/微信DevTools和真机震感仍分别属于T640/T650及已延期平台任务。

## D-037 · T630以外部PSD和单独标记的生成角色完成可追溯原型美术闭环

- 状态：ACCEPTED
- 决定：用户提供的2868×1320、SHA-256 `e6a2552a...1fb34` PSD只作为仓库外构建输入，按图层清单导出两张背景、主角、五种敌人、UI和VFX；Runtime只保留RGBA PNG。PSD没有配置所需的魂偶与镇墓玄甲王独立角色图，二者按用户明确许可由ImageGen补齐，并在来源表中与PSD派生物分开记录，不能声称来自PSD。
- 决定：所有角色保持单帧Sprite，不虚构身体拆件或骨骼动画。五个SpriteAtlas v2按Backgrounds、Characters、Enemies、UI、VFX明确文件集合打包；Actor Prefab只含可渲染Sprite，VFX Prefab只含渲染与T440/T620池恢复组件，不保存HP、伤害、速度或其他配置数值。Canonical Registry的18个Sprite和40个Prefab键改绑实际资源，17个AudioClip继续使用T240静音占位。
- 决定：当前输入统一标为`APPROVED_PROTOTYPE`。用户提供允许本项目原型使用，但不推定各PSD图层的商用发布权；轮车僵妖图层名带`Gemini_Generated_Image`且上游平台/账号/条款未知，因此发布候选前必须重新核验，所有T630资源均不得自动升级为`APPROVED_RELEASE`。
- 理由：把大PSD放入Runtime会引入无关图层、导入成本与授权边界；把生成补图伪装为PSD原层会破坏追溯；继续复用单一洋红占位又无法验证配置资产键的实际可读性。外部原稿、逐文件hash、分源登记和同类型Registry替换同时满足原型交付、可重复导出与后续替换边界。
- 限制：T630确定性画廊和自动化测试证明最终RGBA、Importer、Atlas、Sorting Layer、Registry与Prefab合同；一次`-nographics`捕获崩溃和Metal批处理纹理/颜色异常均标为INVALID，不作为玩家证据。标准Web、微信转换、DevTools、真机、多比例布局、正式动画、身体碰撞、音频与发布授权仍属后续任务。

## D-038 · T650以教程事件投影表现并把跳过与战斗完成解耦

- 状态：ACCEPTED
- 决定：配置保持schema `5`并升级content到`0.6.2-sample`，仅新增教程跳过/回看按钮的两条`Texts`。`TutorialDirector`订阅T520已有运行时事件并投影为遮罩、配置手势、高亮目标和本地化提示；View只渲染状态与转发跳过/回看意图，回看不修改教程序列。
- 决定：跳过是显式`TutorialSkipped`事实，同时结束教程序列，但不伪造任何步骤完成事件。T520最终玩家确认门只在出生调度完成且活跃敌人归零后消费，因此跳过只取消教程展示/动作门，不跳过本关战斗。首次完成或跳过经`ITutorialCompletionProgress`写后发布到存档v2的`completedTutorialIds`，内建v1→v2迁移保持旧存档兼容。
- 理由：若遮罩自己用定时器推进会产生第二份教程真相；若跳过直接确认最终波会在敌人尚未出生或存活时结算；若只保存UI布尔值则不能校验配置教程ID。事件投影、延迟战斗门与配置ID集合使显示、规则和进度各有单一所有者。
- 限制：T650在1920×1080 Metal与自动化玩家路径上证明遮罩、手势、跳过/回看及两局Victory；不替代T640多比例/安全区/触控遮挡验收，也不证明T130平台持久化、Web/微信DevTools或真机体验。

## D-039 · T660以独立单位变换场景根组合生产菜单与战斗会话

- 状态：ACCEPTED_IMPLEMENTATION / MANUAL_SMOKE_PENDING
- 决定：配置保持schema `5`并升级content到`0.6.3-sample`，只新增游戏标题、开始游戏和选择关卡三条`Texts`。主菜单按完整Levels顺序生成按钮，锁定只读T550进度；已解锁levelId经配置目录验证后才作为一次性启动意图进入Battle。
- 决定：生产Battle组合根复用既有Player、EnemyArchetypePool、Level/Tutorial/Boss协调器、PointerInput、Damage/Combo/Score/Skill、HUD、Feedback、Result和Navigation；组合根只做对象所有权、事件接线和配置对象映射，不重新实现子系统数值。主菜单与Battle组件由Unity Editor保存到独立、位置零/旋转零/缩放一的场景根，其运行时对象保留父子所有权以保证卸载前确定Dispose。
- 决定：当前Editor/Web进度实现经`IProgressSaveStore`使用PlayerPrefs和T550版本化编码；Gameplay不调用微信SDK静态API，T130仍负责未来平台存储。Metal图形专项通过实际Button监听器进入教学关，并以真实InputSystem鼠标笔迹造成伤害；普通关、Boss、HUD/教程、Defeat、Restart和MainMenu返回均由生产路径PlayMode验证。
- 理由：若继续只在测试夹具装配，Bootstrap可运行并不代表玩家可进入战斗；若把组合组件挂到现有缩放灰盒，参考像素敌人会被放大到屏外；若为避开缩放把会话放成独立场景根，Unity卸载顺序又会先销毁反馈组件。独立单位根加明确子对象所有权同时解决可玩入口、坐标一致性和释放时序。
- 限制：1920×1080截图、197/197 EditMode和49/49 PlayMode不能冒充人手操作当前Unity窗口。主工程Editor未连接MCP且Computer Use不可用，因此人工`Play → 开始游戏 → 幽菌古道 → 划线`冒烟仍待用户确认；T640多比例、T130平台存储、标准Web、微信DevTools和真机不属于T660本次PASS范围。

## D-040 · T694以稳定资源键共享待机/攻击控制器且动画不拥有伤害真相

- 状态：ACCEPTED
- 决定：配置保持schema `5`并升级content到`0.6.4-sample`。`char_moyan_idle`键与Players引用保持稳定，AssetManifest由旧单帧Sprite改为`PlayerMoyan` Prefab；旧单帧只在新Prefab、Controller、Clip和Registry绑定全部成功后删除。用户提供的九帧待机与十二帧攻击各自保留源JSON顺序，以12 FPS共享一个AnimatorController。
- 决定：生产入口同时支持配置Sprite与Prefab，便于已有内容继续工作；仅普通有效笔势发送`Attack`触发器，攻击结束按状态机返回待机。动画事件、帧序号和Clip时长不参与命中、伤害、技能或教程裁决，避免表现资源成为第二套玩法规则。
- 理由：直接更换Players键会扩散配置外键并破坏存档/Registry稳定性；把攻击帧绑定到伤害时点会让换图或调帧率改变玩法。稳定键、共享表现状态机和单向触发保持资源可替换，同时让战斗真相继续由既有手势与命中链拥有。
- 限制：T694只接入当前主角待机/攻击，不制作受击、死亡、移动、终极、音效或其他角色动画；1920×1080 Metal截图与自动化入口证明当前Editor渲染，不替代Web、微信DevTools或真机性能与发布授权验收。

## D-041 · T695以已接受死亡事实驱动固定位置、可重播的池化动画

- 状态：ACCEPTED
- 决定：配置保持schema `5`并升级content到`0.6.5-sample`。新增`vfx_enemy_death`、`feedback_enemy_death`和同名Prefab AssetManifest键；十一帧源序列按自然顺序以12 FPS单次播放，寿命、预热、跟随、排序、尺寸、震屏和震动继续只读配置。
- 决定：死亡反馈只在关卡协调器接受既有死亡事实后发布，并在敌人回收前取得已注册目标的最终位置。该事件携带0伤害、`followTarget=false`，不生成伤害数字，也不能修改HP、掉落、分数、波次或Boss结算。敌人随后可立即回池，特效在快照位置独立完成。
- 决定：通用`VfxPoolItem`在每次播放前重绑Animator并以0秒采样默认状态，保证六个预热实例跨轮复用时从首帧重播。T630通用作者工具明确跳过`/Animated/`专用Prefab并把动画纹理纳入VFX Atlas，避免后续批量修复覆盖专用动画资产。
- 理由：若让Animation Event决定死亡，换帧率或替换美术会改变玩法真相；若特效继续跟随即将回收的敌人，会跳到池根或新租约位置；若只重新激活GameObject而不重置Animator，复用对象会停在末帧。已接受事实、位置快照和显式Animator重置把表现与规则、实体生命周期解耦。
- 限制：T695只新增共享怪物死亡白烟爆炸，不区分敌人类型、不制作死亡音频、尸体、掉落或Boss专属处决；Editor Metal截图与自动化生产路径不替代Web、微信DevTools、真机性能或发布授权验收。

## D-042 · T698以共享命中路径驱动配置化分层闪电画笔

- 状态：ACCEPTED
- 决定：配置升级为schema `6`/content `0.6.6-sample`，新增`StrokeTrailStyles`并由`Stances.strokeTrailStyleId`引用。架势继续拥有基础`strokeWidthRefPx`，样式表拥有青色外辉光、浅青主体、白色核心及分支的颜色、相对宽度、间距、长度、抖动和段数；Prefab和Inspector不保存第二套表现数值。
- 决定：三层主轨迹严格复用T340已经处理并用于命中的同一不可变点集。稀疏电弧以`strokeId + path + branchIndex`经纯C#确定性布局生成，最多使用Prefab预建的12条分支Renderer；不调用Unity随机、不修改路径、不介入笔势、命中、伤害或技能裁决。主层与分支统一淡出并在池回收时清空。
- 决定：生产入口仍沿`VfxCues.vfx_slash -> AssetRegistry`取得稳定Prefab。Unity作者工具用PrefabUtility生成外层/主体/核心/分支拓扑，并保留T630资源门要求的默认禁用兼容Sprite与`VfxPoolItem`；Registry类型和77/43/16/17/1计数不变。
- 理由：让表现重新采样或扰动主路径会造成“看见的线”和“命中的线”分叉；把颜色/宽度写在Prefab会形成第二配置源；运行时动态创建分支对象会增加热路径分配。共享路径、配置样式、确定性纯规则和预建Renderer池同时保持玩法真相、可调性与生命周期稳定。
- 限制：T698只交付当前方案C，不实现方案A/B/D的正式资产、玩家自选UI、样式解锁、Web/微信着色器专项或低端真机性能门；1920×1080 Editor截图和自动化测试不能替代多设备视觉评审。

## D-043 · T699A以池化实体统一生产投射物的移动、碰撞与画笔交互

- 状态：ACCEPTED
- 决定：生产Battle为每次投射物攻击从T440 family池租用真实`ProjectileController`，从攻击者当前位置朝玩家生成，并由单一`ProductionProjectileRuntime`按Gameplay时间推进、碰撞和回收。Sprite继续读取`Projectiles.assetKey -> AssetRegistry`，可见尺寸取配置命中直径；Prefab、Inspector和生产代码不保存第二套弹速、寿命、伤害或半径。
- 决定：敌方弹体与玩家身体碰撞体实际相交后才进入玩家受击链；生成和攻击事件本身不再代表伤害。画笔命中沿T350 `HitRecord`进入T370切断/反弹规则；反弹弹体保持原始敌人归属、把当前归属切到玩家并允许伤害敌人，死亡事实继续交给既有计分、关卡与结算链。敌方清弹只回收当前敌方归属，避免误删已经反弹的玩家弹体。
- 决定：配置保持schema `6`并升级content `0.6.7-sample`，只调整五类投射物速度/寿命到可读且可达的160–210参考像素/秒、8–11秒范围。池释放、寿命结束、切断、碰撞与战斗释放都走同一复位边界，清除Sprite、Collider、规则、归属、参考空间、方向与时钟。
- 理由：不可见计数无法表达空间碰撞，也让任意笔迹都能凭空消弹；直接在攻击事件扣HP又绕开命中半径和玩家无敌帧。复用既有实体、池、轨迹命中和归属规则，使玩家看到的弹道与实际伤害/击落判定保持一致。
- 限制：T699A复用当前Registry中的投射物Sprite，不新增正式弹体动画、拖尾、命中特效或音频，不调整敌人攻击表、关卡、波次和出生点；Web、微信DevTools、真机可读性与低端机性能仍属于后续平台/质量任务。

## D-044 · T699D以显式起笔停留时钟驱动不拥有玩法真相的蓄力环

- 状态：ACCEPTED
- 决定：`StrokeInputCollector`继续只从统一指针端口接收Began/Moved/Ended/Canceled，但由会话每帧用同一`Time.unscaledTimeAsDouble`显式调用`Advance`。只有活动笔迹尚未接受首个最小点距外采样时才发布不可变`StrokeHoldProgressEvent`；抖动不结束停留，有效移动、抬手、取消和Dispose都立即停止发布。
- 决定：生产组合根把停留秒数除以`StrokeRules.stroke_charged.chargeHoldSec`得到0到1进度，并用同规则`hitRadiusRefPx`作为环半径。`StrokeTrailView`复用当前架势画笔样式的主体颜色/宽度和Prefab已有分支Renderer绘制固定32段技术拓扑，不创建运行时对象、不新增Inspector数值，也不修改Animator、Prefab或Registry。
- 决定：蓄力环只表示“起笔停留已达到阈值”，不产生Gesture、HitRecord、伤害或教程完成事实。首个有效移动点隐藏环并继续既有实时轨迹；最终Charged仍由T330在抬手后的完整笔迹上同时检查配置最小长度和起笔停留。因此纯长按后抬手不会被升级为攻击，正确操作仍是“按住蓄满，再划动”。
- 理由：只在首个移动点和抬手时记录停留虽然足以离线分类，却让静止按住阶段没有任何玩家可见状态；把动画事件或View进度当成蓄力成功又会建立第二玩法真相。显式时钟事实与只读视图投影能提供即时反馈，同时保持分类和命中裁决唯一。
- 限制：T699D交付程序化青白进度环，不新增主角专用蓄力动画、音频、震动或新美术；32段是固定渲染拓扑而非玩法数值。多设备触控尺寸、Web/微信着色器和真机反馈仍属于后续平台/质量任务。

## D-045 · T699F以配置绑定的独立粒子Prefab承载蓄力表现

- 状态：ACCEPTED
- 决定：`StrokeTrailStyles`新增必填`chargeVfxAssetKey -> AssetManifest.assetKey`，且目标必须为Prefab；当前样式绑定`vfx_stroke_charge`。Registry只保存同键Unity对象引用，颜色、宽度、半径和排序继续由现有画笔/规则配置在运行时覆盖，Prefab不成为第二数值库。
- 决定：`StrokeChargeVfxView`独占4条环线、8条径向电弧和3组ParticleSystem；`StrokeTrailView`不再借用`vfx_slash`分支Renderer，只转发蓄力位置、0到1进度、样式和规则半径。组合根在轨迹池预热阶段解析并实例化全部样式所需Prefab，移动、取消、抬手与回收统一停止和清空，输入热路径不查资源、不创建对象。
- 理由：蓄力拓扑继续写在轨迹View里会让新增粒子、Shader或其他方案必须修改输入表现代码，也会与正常划线Renderer争用；独立资源键和生命周期组件让策划/美术可通过配置与Registry替换Prefab，同时保持手势、命中和伤害真相不变。
- 限制：当前Prefab复现用户选定的A方案且粒子参数由运行时样式派生，不提供游戏内特效选择UI、音频或震动；新增完全不同的技术方案仍需实现相同视图生命周期合同并完成真实设备性能验证。

## D-046 · T699G普通战斗只保留蓄力特殊笔势，终极独占圆形

- 状态：ACCEPTED
- 决定：底层横、竖、斜、弧、圆与蓄力识别器继续保留，但生产普通战斗只装配`Any/Charged`规则；非蓄力有效笔迹不论几何形状都规范化为`Any`。进入`UltimateDrawing`后改用完整分类器，当前终极继续按配置要求`Circle`。
- 决定：配置保持schema `6`并升级content到`0.6.11-sample`。除石甲龟`Charged`防御外，其余防御笔势与全部敌人攻击打断笔势统一为`Any`；缚妖符改为`Any`，终极与终极教学保留`Circle`，第二关蓄力教学、蓄力反馈、架势、护甲、投射物和弱点参数均保持。
- 理由：当前横、竖、斜、弧的数值与表现差异不足以支持可靠的玩家决策，却会让画对空间目标的有效一笔因形状被惩罚。把普通输入收敛到任意有效划动、蓄力和弱点时机，可保留已有命中深度，同时把圆形的明确学习成本集中到高价值终极技能。
- 限制：通用伤害/防御算法仍支持未来由配置重新引入特定笔势，旧规则ID也保持稳定；若以后恢复方向玩法，必须同时补充可辨识敌人提示、独立效果与专项可用性验证，不能只改一个配置字段。

## D-047 · T699H形状识别与技能效果通过配置边界解耦

- 状态：ACCEPTED
- 决定：`GestureClassifier`只负责输出稳定的`GestureType/RuleId`，`StrokeRules.onMatchSkillId`再把命中规则映射到既有`Skills -> SkillEffects`执行链；三角形识别器不得直接引用Buff、敌人或减速实现。当前普通战斗装配`Any/Charged/Triangle`，终极绘制仍使用完整分类器并保持`Circle`门。
- 决定：`TriangleGestureMatcher`从处理后的同一笔迹选取最远点对和距其最远的第三顶点，依次验证配置中的长度、闭合距离、面积、三角形最小内角与所有采样点到候选三边的最大拟合误差。当前只实现`Triangle`；未来形状应以独立纯规则匹配器接入同一分类裁决，不预建空接口层或形状专属MonoBehaviour。
- 决定：减速通过`skill_triangle_slow -> fx_triangle_slow -> AllEnemies -> buff_slow_30`配置为全部活动普通怪和Boss减速30%持续2秒。敌人移动使用累计缩放增量时钟，只缩放Buff生效后的时间段；技能服务继续使用玩法时钟维护冷却，生产敌人目标适配器在效果入口转换为角色状态机的单调时钟。
- 理由：几何形状和玩法效果会分别扩展；稳定的配置映射允许同一种形状替换效果、多个形状复用技能链，也避免形状算法随Buff系统变化。累计移动时钟可防止倍率切换时用总关卡时间重算而产生瞬移。
- 限制：当前没有三角形教学、屏幕提示、专属VFX或其他新形状；阈值仅以当前参考分辨率与自动化样本验证，后续每新增一种形状都必须补正例、手绘容差、相邻形状反例及生产效果回归。

## D-048 · T699I以组件型池化Prefab投影减速触发，不复制Buff真相

- 状态：ACCEPTED
- 决定：继续复用`fx_triangle_slow -> buff_slow_30 -> vfx_slow -> AssetManifest/AssetRegistry`稳定链，不修改工作簿。`VfxCues`仍独占0.8秒寿命、预热3个、跟随目标和VFX排序；`Buffs`仍独占30%倍率与2秒持续时间。Prefab只保存透明Sprite、LineRenderer、ParticleSystem和组件引用。
- 决定：`VfxPoolItem`通过`IVfxPoolVisual`统一驱动组件型Prefab的播放、规范化进度与复位；`ProductionSlowVfxRuntime`只为`vfx_slow`建立配置池，在效果触发时为全部活动敌人租用并跟随，敌人回池、VFX完成或战斗释放均精确释放租约。同一目标刷新先回收旧租约，不在热路径查找资源或创建粒子对象。
- 决定：当前D方案由三角水墨描边、底部寒雾、三个角点灵焰和符纸粒子组成。100 PPU与1024 Max Size遵循T630导入合同；Prefab内部几何只定义相对拓扑，运行时根据目标本体Sprite尺寸归一化，自动化限制三角跨度为目标的0.7到1.8倍。
- 理由：把减速表现直接写进生产技能代码会让每次美术替换都修改玩法装配，也难以新增其他状态特效；组件型Prefab和稳定配置键把资源拓扑、池生命周期与Buff规则分开，同时保留统一VFX池合同和可视化作者流程。
- 限制：当前是触发时播放0.8秒的提示，不覆盖完整2秒Buff持续期；若以后需要全程状态环、叠层规则或多种减速皮肤，应先调整配置语义并实现同一生命周期合同，不能在Prefab或Inspector另存持续时间。Web、微信DevTools与低端真机性能仍属于后续平台/质量任务。

## D-049 · T699J以识别器确认的同一组三角顶点投影独立区域Prefab

- 状态：ACCEPTED
- 决定：`fx_triangle_slow`保留原有`ApplyBuff(AllEnemies)`第一步，并新增`PlayVfx(Battle)`第二步；区域表现沿独立稳定键`vfx_triangle_slow_field -> AssetManifest/AssetRegistry`取得Prefab。`VfxCues`独占0.8秒寿命、预热1个、不跟随和VFX排序；`buff_slow_30`继续独占30%倍率与2秒持续时间，逐敌人`vfx_slow`也继续由Buff链触发。
- 决定：`TriangleGestureMatcher`在成功时返回分类实际使用的三个顶点与置信度。生产组合根只在同步执行该技能效果链期间保存这份不可变上下文，`ProductionBattleWorld.PlayVfx`消费后立即清空；区域VFX不得重新拟合另一组三角形，也不得参与分类、命中、敌人筛选或Buff裁决。
- 决定：当前C方案Prefab由外/内三角、四条中心冰墨印线、三处顶点环、三组顶点碎屑和一组中心碎屑组成，并通过`IVfxPoolVisual`统一播放、淡出与回池。局部顶点在Reference Pixel World中定位；LineRenderer的参考像素宽度显式换算为世界单位，避免非均匀参考根下膨胀为遮屏色块。T630通用作者工具按稳定键保护该专用Prefab。
- 理由：把区域特效拼进技能代码会让美术替换触碰玩法装配；重新从路径推断顶点又可能让所见区域与识别区域分叉。配置中的独立效果步骤、识别结果上下文和组件型Prefab同时保持资源可替换、几何一致与玩法真相单一。
- 限制：当前只支持同一时间一个区域实例，重复触发会回收旧实例后刷新；中心符记为程序化抽象冰墨印，不引入新的栅格贴图。Web、微信DevTools、低端真机性能以及更多形状/皮肤仍属于后续任务。

## D-050 · T699K以配置切换固定拉伸与镜像图块横向循环

- 状态：ACCEPTED
- 决定：`Levels.backgroundAssetKey`继续选择背景Sprite，新增Global布尔开关与参考像素/秒速度决定全部生产Battle使用固定或横向循环模式。关闭时保留原单Sprite按参考宽高分别拉伸；开启时按高度等比缩放并预建三块相邻Sprite，左右邻块交替镜像以保证接缝两侧像素边缘一致。
- 决定：背景只沿`AssetManifest -> AssetRegistry`解析一次。组合根使用Gameplay时间差推进，完整离开左边界的最左块复用到最右侧；暂停、结算与时间缩放由既有时间源统一控制，热路径不加载资源、不查Registry、不创建或销毁对象。Importer、Background Atlas和Registry只由T699K Unity作者工具维护。
- 理由：把滚动速度或模式放进Scene/Inspector会形成第二配置源，把移动写成材质偏移又限制后续替换非重复贴图；配置选择、预建镜像图块和统一Gameplay时钟同时保留旧模式、可替换资源与可验证生命周期。
- 限制：当前模式和速度是全局配置，三关使用同一新背景；不提供多层视差、纵向移动、按关卡独立速度或动态天气。新图宽高比必须在按高度等比缩放后覆盖参考宽度；更窄素材需先扩展配置/图块合同，不能依赖运行时露底兜底。

## D-051 · T699L以端点邻域真实交点裁尾并保留最大偏差配置语义

- 状态：ACCEPTED
- 决定：`closeDistanceRefPx`继续表示闭合端点容差且保持55参考像素，不为首尾画过头直接放宽。端点超距时，识别器仅搜索沿路径距首、尾各不超过该容差的非相邻线段交点；交点存在才裁掉两侧短尾，以交点闭合后继续原三角拟合。
- 决定：`shapeFitToleranceRefPx`仍是全部处理点到候选三边的最大最近距离，配置由28调整为40参考像素以接受轻微弯曲边；不改为均方误差，也不增加硬编码离群倍数。圆、方形、开放三边、远端自交仍由同一面积、角度、闭合和最大偏差合同拒绝。
- 理由：只提高闭合距离会让已有开口反例通过，只改平均拟合又会改变字段公开语义。端点邻域交点裁尾直接表达“在顶点画过头”，适度调整既有最大偏差则覆盖手绘弯曲，同时保持配置可解释和热路径无集合分配。
- 限制：该规则只修正单笔首尾附近一次真实交叉，不处理复杂涂鸦、多重自交或任意多边形；新增形状仍应使用独立匹配器和配置阈值，并补相邻形状反例。

## D-052 · T699M改为教学加无尽两关并以三种CD笔势构成核心反应循环

- 状态：ACCEPTED
- 决定：取消大招、终极按钮、终极蓄能、`UltimateDrawing`及Circle终极独占语义；目标生产战斗只保留普通/蓄力和`Triangle/Square/Circle`三种独立CD笔势。Circle生成持续伤害法阵，Square生成按玩家实际绘制范围定位的方墙，Triangle继续沿配置技能链群体减速。本决定在目标玩法上取代D-022、D-029、D-034、D-038、D-046与D-047中关于终极流程、终极HUD、终极教学和Circle独占的部分，既有实现将在T699N以后逐步迁移。
- 决定：方墙同时阻挡敌人身体和当前敌方归属投射物，并有配置化持续时间和耐久；玩家反弹投射物可以穿墙。圆形法阵只持续伤害区域目标，不阻挡移动或投射物。三种效果只有实际激活后才启动各自CD，三张不可点击状态卡只投影`SkillService`冷却快照且不拦截画笔。
- 决定：首版关卡目录收敛为固定教学关与无尽关。教学继续使用既有Wave/Spawn时间轴；无尽关使用配置化、固定种子可复现的遭遇导演，按难度阶段、威胁预算、模板冷却、活动上限和公平约束抽取无连接线的空间阵型，直到玩家死亡。现有Boss可作为周期压力模板复用，不再拥有独立第三关入口或传统胜利终点。
- 决定：隐身幽灵必须有预警和位置提示，碰方墙或受圆形伤害后显形；炸弹不向玩家推进且自然到期无害消失，只有收到玩家伤害才爆炸反噬。直接笔迹碰炸弹优先消费本笔，阻止后续普通伤害和形状效果；无尽导演不得把炸弹生成在活动法阵或与合法目标重叠的位置。
- 理由：新的核心乐趣是持续观察空间、CD和敌人提示后选择画法，而不是积累并点击大招；作者化遭遇模板加受约束随机能提供无尽变化，同时保留可读反应窗口和确定性测试。方墙同时处理实体推进与敌方投射物，使Square拥有清晰、持续且可被耐久约束的防守身份。
- 限制：T699M只冻结目标合同和T699N–T699T任务图，不改变当前配置快照或运行时。第一版不实现第四种特殊笔势、怪物连接线、多墙/多法阵、局内三选一、排行榜、新Boss或平台发布门；各产品能力必须由对应原子任务单独交付并验证。

## D-053 · T699N以schema 8显式删除终极合同并用存档v3隔离旧关卡成绩

- 状态：ACCEPTED
- 决定：终极不是隐藏功能，而是从权威配置和公开运行时合同完整退出。`Players.ultimateSkillId`、`SkillTriggerType.Ultimate`、终极技能/效果/教程/资源清单、`UltimateDrawing`、HUD能量行和终极按钮同步删除；通用能量、效果执行器与底层Circle识别器仅因仍有普通消费者或后续任务复用而保留，不得重新解释为隐式大招。
- 决定：生产关卡目录暂收敛为`lv_001_tutorial`和`lv_002_cave`，旧`lv_003_boss`入口及专用编排退出；Boss敌人、攻击与阶段内容保留为T699S可选压力模板。Canonical Registry通过Unity序列化作者工具删除5个已退出AssetManifest的终极资源键，继续保持一一对应。
- 决定：存档升级到v3。v2→v3从当前配置图取得根关卡、合法解锁关卡和教程集合，保留根关卡成绩、当前两关解锁、积分、幂等结算ID和仍存在的教程标记；清除旧第二关成绩以避免把有限关记录冒充未来无尽纪录，同时删除第三关与旧功能解锁。迁移不在产品代码硬编码内容ID，也不凭推断生成无尽成绩。
- 理由：只把按钮隐藏会留下可被旧存档、反射或配置重新触发的半废弃路径；显式升级Schema、运行时和存档合同能让后续Square/Circle/CD与无尽导演建立在单一、可验证的基线上。
- 限制：T699N不把`lv_002_cave`改造成无尽关，不实现Square、普通Circle、持续场域、三笔势CD、特殊怪或无尽导演；这些仍严格归T699O–T699T。

## D-054 · T699O以统一空间结果和独立Fields程序集承接持续笔势

- 状态：ACCEPTED
- 决定：`GestureClassifier`在一次分类中同时产出不可变`GestureSpatialResult`。Circle的中心、边界和半径，Triangle/Square的中心、边界、半径与候选顶点，全部来自分类实际消费的同一处理点集；后续表现、场域和命中消费者不得从原始笔迹重新拟合另一份几何。
- 决定：新增无`MonoBehaviour`依赖的`OneStrokeDemon.Fields`程序集，只引用Core、Config和Input。`PersistentFieldRuntime`按`PersistentFields`配置注册对象池，每种笔势只有一个活动槽位；`ReplaceSameType`先精确释放旧租约再激活新租约，Gameplay delta为0时寿命不变，结算、重开与Dispose统一回收。
- 决定：生产普通战斗固定装配`Square/Triangle/Circle/Charged/Any`，但只有配置存在的Square/Circle会激活持续场域。Triangle继续沿既有技能与VFX链消费同一空间结果；识别层和Fields层都不引用具体墙阻挡、伤害、Buff或UI。
- 理由：把形状空间、效果行为和Unity表现分开，可以保证“识别到哪里”和“效果落在哪里”不分叉，同时让方墙与圆阵共享可测试的所有权/时钟基础而不形成包含所有玩法的巨型组合根。
- 限制：T699O只交付识别、空间和生命周期合同；Square场域尚不阻挡敌人/投射物，Circle场域尚不造成Tick伤害，三笔势也尚无生产CD卡。对应能力分别归T699P和T699Q。

## D-055 · T699P以纯连续几何统一方墙阻挡并由Fields独占耐久

- 状态：ACCEPTED
- 决定：配置升级到schema `10`、content `0.10.0-sample`；`PersistentFields`独占Square的持续时间、当前耐久、参考像素厚度、边线/填充/受击颜色与闪白时长。`PersistentFieldRuntime`负责耐久结算和归零释放，Scene、Prefab、Inspector、世界集成与表现层不得保存第二套数值。
- 决定：无Unity依赖的`SquareWallGeometry`把四条手绘有限边界视为配置厚度的粗线段，并用上一位置到当前位置的连续扫描统一处理普通怪、精英、Boss和投射物。规则同时覆盖墙外进入、墙内离开、身体半径及单帧高速穿越；目标只被约束在原侧，未跨有限边段的对象与无实体效果不受影响。玩法真相不依赖Collider、逐怪MonoBehaviour或表现网格。
- 决定：近战和冲锋越墙被吸收，并按攻击配置伤害扣墙耐久；敌方归属投射物命墙后按自身配置伤害扣耐久并精确回池。玩家归属的反弹投射物明确绕过墙检测，不扣耐久，继续沿原有命敌链运行。`SquareWallView`只投影配置视觉和受击反馈；墙到期、击破、同类替换、暂停、Restart与Dispose沿Fields租约统一清理。
- 理由：敌人和弹体若分别依赖物理碰撞，会出现高速穿墙、墙内对象逃出、池复用残留及表现与规则范围分叉。共享连续几何、单一耐久所有者和只读视图能让方墙在所有生产路径中保持可解释、可测试且配置唯一。
- 限制：首版仍只允许一个Square实例；不阻挡玩家反弹弹体、无实体全屏效果或直接伤害，不实现多墙、破墙专属怪物或圆形伤害。Circle Tick、Triangle/Square/Circle独立CD与状态UI继续归T699Q。

## D-056 · T699Q以技能效果激活场域并让HUD只读投影独立CD

- 状态：ACCEPTED
- 决定：配置新增通用`ActivateField/Battle/fieldId`效果，不在`BattleCompositionRoot`按Circle或Square硬编码技能ID。生产世界只在同步技能执行期间持有本次`GestureSpatialResult`，效果执行器按`fieldId`激活对应场域；实际落地返回0时技能结果为`EffectFailed`且不写入新冷却。
- 决定：圆阵伤害采用独立纯规则目标几何和激活实例Tick调度器。每个Tick重新查询当前敌人并应用配置伤害，Gameplay暂停传0，大时间步最多消费快照剩余寿命；64段圆阵视图只投影配置颜色、线宽和脉冲，不以Collider决定伤害。
- 决定：Triangle/Square/Circle冷却继续由同一个`SkillService`按skillId分别持有截止时间。底部三张卡由Presentation读取不可变`SkillCooldownSnapshot`，只显示就绪、冷却、拒绝和完成反馈；它们没有点击命令，全部Graphic关闭射线，冷却中的同形笔迹仍先走普通轨迹/命中流水线。
- 理由：把形状识别、效果路由、场域规则、冷却真相和UI投影拆开，后续新增形状或场域只需扩展配置与明确执行器，同时避免UI成为第二套CD状态机，也避免特殊笔势吞掉跑酷核心的普通画笔反馈。
- 限制：本任务仍只允许每种场域一个实例；圆阵只伤害合法活动敌人，不影响投射物。隐身幽灵、炸弹反噬和无尽导演分别归T699R/T699S，不能从当前验证外推为已完成。

## D-057 · T699R以组合行为快照区分可见性、可选中性与非击杀移除

- 状态：ACCEPTED
- 决定：配置升级到schema `12`、content `0.12.0-sample`，新增`EnemyBehaviors`并让每个`Enemies`行显式引用`behaviorId`。`EnemyBehaviorRuntime`是无`MonoBehaviour`依赖的唯一行为时钟，输出包含显隐阶段、身体透明度、位置提示、直接轨迹可选中性、移动许可、停顿和移除原因的不可变快照；代码不按enemyId、Prefab名或当前透明度推断行为。
- 决定：幽灵隐藏时只从直接笔迹目标集合排除，仍保留配置化位置环；玩家接近、Square碰撞和Circle作用使用不同显形原因，Square额外施加配置停顿。炸弹不移动、不攻击、不接触伤害；自然到期通过关卡协调器的非击杀移除事实回池，玩家笔迹、Circle或反弹弹体造成的伤害则先按配置反噬玩家，再以危险原因移除。直接笔迹危险结算优先于普通伤害和形状技能，并可消费整笔。
- 决定：`EnemyBehaviorView`只投影快照，位置环线宽从参考像素通过Reference Root变换换算为世界单位；回池、Restart和Dispose统一恢复身体Alpha、隐藏提示、行为时钟和危险标记。新增“爆裂鬼火”文案缺字时，仍按T610固定来源重建字体子集与静态TMP图集，不允许运行时动态字体兜底。
- 理由：显隐、可命中和视觉透明度若绑定为同一状态，会让隐藏提示、法阵反制和画笔规则互相污染；自然消失若冒充死亡，又会错误增加击杀、奖励和死亡反馈。显式行为快照与非击杀移除事实让特殊怪复用通用敌人池、关卡计数和表现层，同时保持玩法真相可测试。
- 限制：当前只有`None/StealthGhost/BombHazard`三种行为，不实现连接线、破墙、分裂、吞符或行为叠加；炸弹尚未由无尽导演按公平门生成，第二关仍是有限时间轴，该部分归T699S。

## D-058 · T699S以作者模板和局部固定种子驱动无尽遭遇

- 状态：ACCEPTED
- 决定：配置升级到schema `13`、content `0.13.0-sample`。`Levels.mode`互斥选择`Timeline`或`Endless`；教学关继续拥有Wave/Spawn，第二关暂保留`lv_002_cave`稳定ID但改为无Wave、无时限的Endless。ID重命名、旧档迁移、无尽纪录与最终菜单文案统一留给T699T，避免在导演任务中半迁移持久化合同。
- 决定：`EndlessStages`独占时间阶段、活动上限、预算、间隔与倍率上限；`EnemyPools`独占候选权重和威胁成本；`EncounterTemplates/EncounterSlots`独占整组阵型、危险标签、冷却、位置和倍率。导演先按活动事实和安全门过滤再加权抽取模板，不逐只完全随机，不允许Runtime为“保证出怪”绕过活动上限、反应距离、炸弹重叠或Circle占位。
- 决定：Levels程序集定义局部`IEndlessRandomSource`，默认由`Levels.directorSeed`构造固定xorshift状态；不引用Combat的`IRandomSource`，也不读取Unity全局Random。`EndlessDirector`只推进Gameplay delta并通过`IEndlessDirectorWorld`查询活动事实、提交出生；事件列表仅在确有输出时分配，正常逐帧空推进不产生临时集合。
- 决定：`BattleFlowCoordinator`按模式互斥拥有时间轴或无尽导演。无尽关不因持续时间、清场、模板完成或Boss死亡进入Victory，只在玩家死亡时Defeat；生产世界继续负责池、敌人行为和场域事实，不反向拥有导演随机状态。当前Boss压力模板保留但禁用。
- 理由：作者化模板能确保空间构图与反应题目可读，受约束权重随机提供可复现变化；把模式、随机和世界端口显式分层，可以在纯C#中做10分钟公平模拟，也避免组合根堆积关卡规则或让配置数值散落到Inspector。
- 限制：本任务不改第二关稳定ID、不重做教学/菜单/结算/纪录，不启用Boss压力模板，也不实现连接线、连接组、顺序攻击或无限HP/速度增长；这些边界分别由T699T或未来独立任务处理。

## D-059 · T699T以v4迁移和真实事件闭合最终教学加无尽路径

- 状态：ACCEPTED
- 决定：最终生产关卡稳定ID为`lv_001_tutorial/lv_002_endless`。v3→v4迁移仅在旧档已解锁`lv_002_cave`时解锁新无尽关，删除旧ID且不搬运旧有限关分数；最佳存活毫秒、分数和阶段是三个独立最大值，只能由无尽关玩家死亡结算更新。
- 决定：教学由工作簿配置为7个事件门，依次要求普通、蓄力、Triangle技能、Square墙实际阻挡、Circle技能、Bomb自然消失和同笔命中至少3个目标。生产世界只把真实战斗事实通知`TutorialSequence`，UI计时、遮罩、测试夹具和错误形状都不能替代动作成功。
- 决定：菜单仍按`Levels`和进度快照生成两个入口；无尽纪录作为第二关只读摘要投影。结算面板按模式显示本局阶段和三项最佳纪录，无尽Defeat只有Restart和MainMenu，不暴露NextLevel；Restart继续使用既有会话世代与资源释放边界。
- 理由：稳定ID迁移必须同时覆盖配置、存档和菜单，否则旧档会产生幽灵入口；把纪录与有限关成绩分离，并让教程依赖真实事件，可以保证最终玩家路径与自动化验证验证的是同一套生产规则。
- 限制：纪录当前仍由`IProgressSaveStore`的本地实现保存，不代表微信云存档或跨设备一致性；本任务不增加排行榜、第四种笔势、连接线、局内三选一、广告、内购或新Boss。

## D-060 · T699W以并发触点事实和精确手指数建立多指输入基础

- 状态：ACCEPTED
- 决定：D-018关于Safe Area、参考像素、起笔UI阻断和生命周期取消的合同继续有效，但“只锁定第一活动指针”被本决定取代。`IPointerInput`按pointerId发布全部合法并发Touch；Mouse仍最多一个，Mouse与Touch不得混合。兼容属性返回最早活动触点，新的`ActivePointerCount`表达完整活动数；生命周期取消逐一终止全部活动触点且每个至多一次。
- 决定：`MultiTouchGestureCollector`只收集同一并发Touch组的起终点、时序和横向最大偏移；`MultiTouchGestureRecognizer`只消费不可变样本和构造注入的规则，严格匹配精确手指数、方向、加入窗口、释放差、位移、角度、相邻指距和轨迹交叉。三指组不能拆成两指组，识别器不引用技能、Buff、场域、CD或Unity生命周期。
- 决定：普通攻击仍由单指`StrokeInputCollector`独占。第二指加入时，当前单笔以`MultiTouchGesture`原因恰好取消一次，之后整组Touch在全部结束前均被抑制；无效或取消的多指操作也不能降级补发普通伤害。T699W不修改工作簿，不把识别结果接到生产技能，效果配置与接线归T699X，CD卡和教学归T699Y。
- 理由：多指手势若建立在“第一指针”适配器或事后拼接的单笔结果上，会丢失真实并发、误把三指识别成两指，并可能同时触发普通伤害。完整触点事实、纯规则识别和显式输入所有权仲裁使后续三种技能可以共享同一可测试基础，同时保持Input层不成为第二玩法配置源。
- 限制：本任务只有EditMode输入与规则证据，不表示`2↓防御/3↓减速/2↑持续伤害`已在生产Battle生效。批处理Unity因项目已被当前Editor占用而未启动第二实例；专项5/5和全量257/257均由当前Editor Test Runner执行并导出结果。PlayMode、手动真机触控、技能场域、HUD和教程验收分别留给T699X/T699Y及后续平台任务。

## D-061 · T699X以配置手势映射复用现有技能语义和场域生命周期

- 状态：ACCEPTED
- 决定：配置升级到schema `14`、content `0.15.0-sample`，`MultiTouchGestures`成为多指签名、识别阈值和技能映射的唯一真相源。当前只接受`2/Down`、`3/Down`、`2/Up`三条精确签名，分别引用既有方墙、减速和持续伤害技能；生产组合根不按手指数或方向硬编码玩法数值。
- 决定：Triangle/Square/Circle继续作为既有技能、场域、VFX和教程的内部语义类型，但三个`StrokeRules.onMatchSkillId`清空，生产单指分类仅保留Charged/Any。多指匹配成功后，组合根从配置取得稳定技能ID，把同一识别结果冻结为技能空间上下文，再交给`SkillService`统一裁决能量、输入窗口、CD和效果；无效组、CD拒绝和炸弹直击优先都不会创建或替换场域。
- 决定：两指轨迹包围带复用Square四边墙和Circle语义的四边伤害带；三指下滑产生三角区域VFX但不创建持久场域。当前敌人的减速仍由原`ApplyBuff/AllEnemies`效果链执行；生产世界只保存该成功效果的配置Buff与Gameplay截止时间，使窗口内新出生敌人获得剩余时长，并继续使用角色时钟适配器，不复制倍率或持续时间。
- 理由：复用稳定技能和场域合同可以保留已验证的墙阻挡、投射物回池、伤害Tick、CD和表现生命周期，同时让手势阈值与效果映射完全由工作簿控制；把新出生敌人覆盖限制为一次短期全敌Buff光环，满足持续减速语义而不把出生系统或配置数值塞进输入层。
- 限制：现有CD卡内部已经改从`MultiTouchGestures`解析技能，以免旧形状映射清空后无法装配，但布局、图标和玩家可见Triangle/Square/Circle文本尚未改变；教程仍临时接收既有技能语义事件。多指光点、方向箭头、卡片文案和旧形状玩家可见语义清理由T699Y完成。

## D-062 · T699X1以双指向内合拢替代三指下滑减速

- 状态：ACCEPTED
- 决定：安卓厂商的三指下滑截图属于系统级手势，Unity应用无法在所有机型上可靠关闭或拦截；生产减速输入因此从`3/Down`替换为精确`2/PinchIn`。配置升级到schema `15`、content `0.16.0-sample`，工作簿只保留`2/Down`、`2/PinchIn`、`2/Up`三条签名，旧稳定手势ID不再进入生成配置或常量。
- 决定：PinchIn仍由纯`MultiTouchGestureRecognizer`消费配置阈值。它要求两指在加入/释放窗口内分别朝起始中点移动，指距总收缩达到配置最小位移，每指向心投影达到其一半，并同时满足中心漂移、偏轴、方向角和80–360参考像素起止指距；多出的触点、平行横移、单指独动、短合拢和整体偏移均拒绝且不回退普通攻击。
- 决定：输入变化不复制玩法效果。匹配后继续引用`skill_triangle_slow`及原全敌Buff链，当前敌人与窗口内新出生敌人仍取得同一配置倍率和剩余时长；三角区域VFX用两指起点与实际收缩量派生稳定三点。方墙、持续伤害带、独立CD、幽灵/炸弹反制和场域生命周期均保持原合同。
- 理由：双指合拢避开常见系统截图冲突，也与双指下划、双指上划形成可区分的运动模式；用中心与双侧向心约束可以拒绝普通双指平移，又不把阈值或技能ID硬编码进Input层。
- 限制：T699X1不修改CD卡布局、教学描线、玩家可见图标或文案；这些内容仍由T699Y统一改为`2↓防御/双指合拢减速/2↑持续伤害`。不同安卓厂商仍需后续真机层验证触控采样与手势舒适度。

## D-063 · T699X2以双指中点单轨迹统一竖滑反馈与防御墙真相

- 状态：ACCEPTED
- 决定：D-060的每指起终识别事实保持不变，`MultiTouchGestureCollector`额外按两指当前位置中点采样唯一代表路径。采样复用普通笔迹配置提供的最小点距、最大长度和最大点数；两指都形成同向竖滑候选后才发布实时轨迹，第三指、取消、无效组和`PinchIn`不会保留竖滑预览。多指轨迹ID使用与普通笔迹隔离的高位命名空间。
- 决定：`MultiTouchGestureMatchResult`冻结这条代表路径。双指下滑的Square空间结果使用开放折线拓扑，`SquareWallView`与`SquareWallGeometry`消费完全相同的相邻点序列，关闭首尾loop、矩形填充与隐藏闭合边；原单指Square继续使用闭合四边形。双指上滑只复用代表路径作为单条操作反馈，其持续伤害范围仍由两指扫过的四边带决定。
- 决定：墙的配置持续时间、耐久、厚度、颜色、受击反馈和敌/我投射物策略保持不变；输入、视图和几何层不新增第二套玩法数值。敌人、幽灵、近战/冲锋与敌方投射物统一跨实际开放轨迹结算，玩家归属投射物继续放行。
- 理由：用两指包围盒生成矩形会让玩家看到的滑动方向与墙体位置/边界不一致，也会凭空产生两条侧边和首尾边。两指中点是一条稳定、可解释的单轨迹，把它直接作为可见墙和连续碰撞真相可消除双轨视觉与隐藏碰撞，同时保留现有技能配置及生命周期。
- 限制：本任务不改变持续伤害带范围、任何识别阈值、CD、HUD或教学；T699Y仍负责玩家可见卡片与方向教学。不同屏幕和安卓真机的双指舒适度仍须平台验收。

## D-064 · T699Y让玩家提示跟随实际多指规则，并以触摸历史保留输入边界

- 日期：2026-09-07
- 决定：教程定义把旧技能语义映射为实际TwoFingerDown/PinchIn/Up；真实多指结果与墙阻挡事件发送同一教学语义。教学与CD图标复用双触点箭头，图标从MultiTouchGestures读取，不从旧形状名推断；CD保持只读。
- 决定：合拢以起始指间轴判断并仅在起点检查指距范围，允许不等距收缩和接近的终点；防御仍是唯一中点开放轨迹。容差数值由配置调优，不修改效果/CD。
- 生命周期：InputSystemPointerAdapter使用EnhancedTouch逐帧视图保留同帧Began/Move边界，启用时持有一次引用，禁用时取消指针并释放自己的引用。教程Dispose显式隐藏示意。
- 理由：真实手机操作不保证绝对水平摆指、尺子般直线、两指等距或同刻落/抬；原测试理想手势掩盖了这些边界。新增失败复现后修复，真实Touch生产测试覆盖弯曲下滑、竖向紧合拢及教学流程。
- 影响：旧技能ID、场域类型和既有减速VFX资源保持不变，它们是实现身份，不再是玩家需要绘制的形状。

## D-065 · T699Z1以增量刀斩和真实音频区分刀笔手感

- 日期：2026-09-07；状态：ACCEPTED。
- 决定：先交付刀的实时命中、短尾与反馈，笔的连续绘制和留墨伤害拆为T699Z2；每次只执行一个可回滚原子任务。
- 决定：刀在纯`LiveStrokeGate`中保存有界采样、待提交段和整笔目标去重。Touch使用既有双指最大加入窗口（当前0.25秒），窗口内只预览；明确单指释放可以提交，长度/点数上限不等于释放。第二指、暂停和取消不能补发待提交伤害，Mouse不等待双指仲裁。
- 决定：起笔架势与初始蓄力资格冻结；新增段按真实路径顺序提交，第一次身体/弱点接触为准，不在抬手后用简化路径升级或重播。炸弹截断之后的命中，之前已发生伤害不回滚；笔旧批量炸弹优先链保留。短残光不拥有伤害，双指墙始终使用完整中点路径。
- 决定：刀普通命中不停顿，重反馈分层且同级连续命中不无限续停；音频冷却统一用未缩放实时时钟，音高读取配置范围。发现15个音频键全部静音后，只将挥刀/命中/弱点/破甲4键替换为Editor离线合成的原创PCM，Registry其他引用保持不变。波形参数属于作者素材生成，不是Runtime玩法数值库。
- 理由：等到抬手才把所有目标同时结算，且只有静音音频，无法形成真实接触节奏；但立即提交第一指伤害又会污染双指技能。显式仲裁边界、增量提交和不可回滚的时间顺序把两者约束说明白并可测试。
- 限制：0.25秒不是零延迟，后续可经工作簿真机调优；本次无实体切片、笔的留墨伤害或手机主观舒适度结论，自动测试和截图不能替代APK试玩。

## D-066 · T699Z2分离连续输入、普通墨与特殊伤害带

- 日期：2026-09-07；状态：ACCEPTED。
- 决定：笔用持续采样而非放大StrokeData或自动分笔，保留点距、双指窗口、初始蓄力与直接命中去重；已处理输入只留末点，回池目标不保留长期去重历史。
- 决定：普通墨用有界环形段、Gameplay出生时间和单Mesh圆头投影；逐段渐隐，容量淘汰同步删除显示与伤害。同笔回涂只算一层、不同笔配置封顶；低频伤害不重复连斩/暴击/弱点/评分/能量，不续接刀的强停顿。
- 生命周期：已确认墨暂停冻结、切刀保留；双指取消仅撤销未确认墨，不回滚既有伤害。结算/重开/离场按会话所有权清空数组、网格与事件。
- 交互：墨本体不切弹、不伤隐藏幽灵，移动笔尖仍可切断/反弹；双指伤害带独立CD、节拍和显形。炸弹记录出生时间以排除旧墨，新墨反噬消费来源笔，主动划中也按顺序截断。
- 理由：无界历史会随长按增长，按帧/相邻段伤害会让采样密度改变伤害；按物理笔与节拍去重使后来进入者受伤且有成本上限。新刷炸弹不应被玩家已无法撤销的旧墨立即引爆。
- 限制：圆头跟随过滤折线，不宣称曲线拟合、正式墨材质或Android GPU/主观舒适度通过；真机仍须实际APK试玩。不实施T700。

## D-067 · 无尽体验先修实例出生路径，再逐项调整呈现与导演

- 日期：2026-09-17；状态：ACCEPTED。
- 决定：用户确认方案后，新增T699AA1–T699AA6串行任务，将T700后移。先修出生衔接，再统一尺寸、完善队伍路线/反应窗口、做90秒样板、扩展起伏导演，最后真机验证；每项独立提交。
- 原因：原生产出生Transform使用槽位，但下一次移动采样使用类型固定起点，阵型在进入移动阶段时被覆盖。仅改配置无法修复这一接线错误。
- 决定：实例移动定义从实际出生坐标开始；非循环保留原配置终点，避免简单平移终点导致近战错过玩家；循环整体平移以保留悬停范围。路径长度重新决定耗时，配置速度、摆幅、频率不变。
- 生命周期：原型配置不可变；当前租约只允许在移动前绑定一次。Release处置策略订阅，Reuse新建策略，不继承出生位置或绑定标志。
- 限制：不同起点会平滑收敛，不等同整组刚性保形；大幅摆动、混合池、模型尺寸、HP/速度/导演数值与禁用Boss阶段均未在T699AA1调整。后续数值必须进入权威工作簿，方案文档不是第二数值库。

## D-068 · 主体尺度与攻击、接触边界分离

- 日期：2026-09-17；状态：ACCEPTED。
- 决定：Enemies记录主体首帧区域、目标参考高度与接触内缩比例。纯EnemyBodyLayout计算几何，EnemyBodyView只做Unity装配，缓存首帧并贯穿同原型池复用，不按每帧透明像素或动画包围盒更新碰撞。
- 原因：按PNG原尺寸展示会让不同精度的素材差距过大；旧碰撞框留在脚底Pivot，弱点还会随素材缩放放大，造成视觉主体与可操作目标不一致。
- 决定：直接命中用主体框，玩家接触用独立内缩盒；墙/墨/伤害带使用主体中心和对应近似半径。弱点在主体中心抵消素材缩放，保持配置参考半径。炸弹共用现有红圈半径建立CircleCollider，反弹弹体使用精确Collider距离排除外接框角落。
- 限制：现有轴对齐资源的标定，不是逐像素或骨骼碰撞；替换资源需要复核主体字段，但不改Registry稳定身份。未修改数值平衡、组路线、导演或APK主观手感验收。

## D-069 · 无尽实例路线、接受时间与可见攻击门

- 日期：2026-09-17；状态：ACCEPTED。
- 决定：无尽普通移动怪以EncounterTemplates路线覆盖个体移动原型，作者Position与实际画外出生分开。主体中心映射到安全战斗区；近战接近、远程有限停留退场，炸弹和Boss不强行套用。
- 原因：个体绝对年龄路径破坏阵型，永久悬停占用活动名额，旧横向距离÷基础速度不能代表玩家实际反应窗口。
- 决定：路线纯规则计算主体AABB接触和加速交点，攻击开始/释放检查可见窗口；弹体使用真实主体中心。墙阻挡不提交路线增量，Buff缩放已接受时间，解除后不追赶。方向箭头归属当前池租约，退场释放不伪造击杀或炸弹教学事件。
- 限制：玩家当前为固定位置；适用于现有轴对齐几何。队形可因实际阻挡/个体控制而改变；槽位间距与美术外轮廓重叠、击杀成本、阶段节奏由T699AA4/5继续调优，不等同Android主观手感完成。

## D-070 · 固定开场复用安全导演与真实伤害链

- 日期：2026-09-17；状态：ACCEPTED。
- 决定：用EncounterTemplates.openingAtSec配置一次性开场，复用原预算、活动数、危险和炸弹安全过滤；受阻延后当前条，提交成功才推进。固定配方权重为0且不进入随机池，开场后继续无尽，不新增第二套刷怪系统。
- 决定：按实际DamageCalculator和EnemyDamageModel校准HP/护甲。魂偶使用独立16点护甲，保留Boss共享的60点护甲；精英池直接引用魂偶，不依赖当前未消费的hpMultiplier制造纸面击杀成本。
- 决定：留墨队列用较窄僵尸而非宽翼蝙蝠，速度200、间隔0.7秒形成140参考像素中心间距；蝙蝠保留在清场配方。数值只保存在权威工作簿。
- 限制：本项只交付开场样板和成本，不实现AA5阶段/短周期随机改造，不以自动化或截图替代AA6 Android主观手感验收。

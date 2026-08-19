# TEST_PLAN：测试与证据

## 验证金字塔

| 层 | 范围 | 示例 |
|---|---|---|
| L0 结构 | 文件、asmdef、schema、静态扫描 | 字段漂移、硬编码数值 |
| L1 EditMode | 纯算法和公式 | RDP、闭合、方向、伤害、配置校验 |
| L2 PlayMode | Unity接线和生命周期 | Collider、输入、Prefab、对象池、场景状态 |
| L3 玩家路径 | 真实场景操作 | 教学、普通/蓄力笔迹、暂停、重开 |
| L4 稳定性 | 压力、暂停、重复进入 | 10分钟战斗、重开3次、前后台 |
| L5 平台 | Web、转换、DevTools、真机 | 四级平台门 |

## 必须有的EditMode测试

- `StrokeSamplerBoundaryTests`
- `StrokeGeometryTests`
- `GestureClassifierTests`
- `StrokeHitResolverTests`
- `DamageFormulaTests`
- `SkillEffectPipelineTests`
- `EnemyStateMachineTests`
- `PoolResetTests`
- `EnemyArchetypeConfigTests`
- `BossPhaseTests`
- `SpawnTimelineTests`
- `BattleFlowTests`
- `TutorialFlowTests`
- `ConfigValidationTests`
- `SaveMigrationTests`
- `LocalizationGlyphTests`
- `FeedbackEventTests`

## 必须有的PlayMode测试

- `PointerCancelPlayModeTests`
- `MultiTargetHitPlayModeTests`
- `ProjectileReflectPlayModeTests`
- `StanceSwitchPlayModeTests`
- `WaveRunnerPlayModeTests`
- `NoAdvanceBeforePlayerActionTests`
- `TutorialLevelE2EPlayModeTests`
- `NormalLevelE2EPlayModeTests`
- `RestartThreeTimesPlayModeTests`
- `EnemyGalleryPlayModeTests`
- `HudBindingPlayModeTests`
- `LocalizationGlyphPlayModeTests`
- `CombatFeedbackPlayModeTests`

T510专项必须覆盖：配置倒计时到Playing的delta切分；统一时间缩放精确到期；Countdown暂停保留进度；FocusLost/ApplicationPaused叠加后完整恢复；大delta不能跨PlayerConfirmed；同帧死亡/到时/完成只产生一次互斥结算。PlayMode从Bootstrap真实配置路径验证Countdown/Playing/Paused/Victory/Defeat生命周期，公开状态和协调器不得再出现`UltimateDrawing`或终极输入API。

T520专项必须覆盖：最终配置映射7步/7波/15怪与180秒上限；错误触发、未来完成事件和计时器单独推进均不改变步骤；正确动作可在最短展示前锁存并于边界完成；`StrokeHitCount>=3`严格拒绝2并接受3；Active步骤阻止波次结算而Waiting步骤不阻塞。PlayMode必须从Bootstrap真实配置走完普通、蓄力、三角技能、方墙阻挡、圆形技能、炸弹自然消失和同笔三目标，断言7次开始、7次完成、1次教程完成、15次出生和最终Victory；配置与事件协议不得包含终极步骤。

T530原有限第二关的8波/45怪/Victory断言在T699S切换为`mode=Endless`后退出当前回归矩阵；文件与分类名保留为历史追溯。当前PlayMode必须从Bootstrap解锁并选择`lv_002_endless`，断言生产会话实际装配Endless、首阶段提交遭遇、清场和时间都不自动Victory、暂停冻结导演Gameplay时间，并在Restart后创建新世代且不泄漏旧终态；玩家死亡必须进入Defeat并刷新纪录。

T540原独立Boss关E2E在T699N随`lv_003_boss`生产入口退出，不再列入当前回归矩阵。`BossPhases`、Boss攻击和`BossLevelCoordinator`作为可复用运行时仍由其纯规则/集成测试覆盖；T699S保留`enc_boss_pressure`作者模板但明确禁用，未来只有配置启用该模板时才需要重新建立Boss无尽生产路径验收。

T550专项必须覆盖：最终分数按配置拆分T360战斗分、弹反、无伤与剩余整秒，Victory使用Levels阈值得星并按Rewards顺序执行解锁/非付费积分，Defeat不发胜利奖励；相同settlementId重复结算不得再次写盘、加币、解锁或增加通关次数，写盘异常不得发布候选快照。SaveMigrationTests必须覆盖缺失、确定性往返、畸形JSON、未来版本、显式v0→v1、v1→v2、v2→v3和v3→v4迁移及未知配置ID回退；v3→v4只把旧`lv_002_cave`解锁迁移为`lv_002_endless`，不能把旧有限成绩伪造成无尽纪录。无尽玩家死亡必须分别刷新最佳存活毫秒、分数和阶段，非死亡或重复结算不得改写纪录。PlayMode必须从Bootstrap真实配置连续Restart三次，断言旧会话、GameObject和活动池租约全部释放。

T600专项必须覆盖：Presenter只从配置和单一只读状态源生成生命、连斩、实时评分、架势、暂停与结算ViewModel；流程终态和`CanGoNext`必须完整门控按钮，View点击不得绕过门直接改Model，Dispose后不得继续渲染或执行命令。状态绑定必须覆盖Player、Combo、Score、BattleFlow和ResultService事件；HUD树与公开状态不得包含能量行、终极按钮或终极冷却。`HudBindingPlayModeTests`必须从Bootstrap真实配置创建实际Canvas，断言全部关键面板位于同一Safe Area根、自定义安全矩形锚点准确，并走通暂停、主菜单、Victory 4480分/2星/奖励、Restart和NextLevel按钮路径。

T610专项必须覆盖：字符清单与全部`texts[].zhCN`、可打印ASCII、NBSP和常用中文UI标点精确一致；OFL子集的来源提交、重命名、SHA-256和体积固定；Latin主字体与中文fallback均为Static单Atlas且不超过512×512/1024×1024，TMP Settings及HUD资源路径指向同一fallback链。PlayMode必须从Bootstrap真实配置渲染中文HUD、结算和动态负伤害/暴击数字，逐字符拒绝replacement glyph并检查活动文本无overflow/truncate；图形设备路径保存1920×1080截图并目检，`-nographics`专项仍须独立通过。

T620专项必须覆盖：五类语义事件选择的`FeedbackCues`档案、配置变体无需改代码即可改变cue/强度、原始伤害与事件字段不被反馈层改写，以及震动总开关关闭后平台端口零请求但视觉命令保留。PlayMode必须从Bootstrap真实配置与Registry预缓存音频/VFX，验证白闪、时间缩放、相机震动、池化VFX和伤害数字的激活/完成/重开清理，并以图形设备保存五类反馈同屏截图进行人工感知验收。

T630专项必须覆盖：Runtime不存在PSD/PSB/JPG/JPEG，全部目标PNG可解码为RGBA且前景具有透明像素；Importer的Sprite Single、PPU、Pivot、Mesh、Clamp/Bilinear、Mip/ReadWrite、压缩和Max Size按资源类型一致；五个SpriteAtlas v2均启用sRGB、覆盖明确类别且不把字体等目录杂项打包；Sorting Layer顺序固定为Background、Default、Actors、Projectiles、VFX；Registry的18个Sprite与40个Prefab键均指向实际持久化资源，可渲染Prefab不保存玩法组件或数值。视觉证据使用确定性1920×1080最终RGBA资产画廊；离屏GPU捕获异常必须标为INVALID，不能替代Web/微信/真机路径。

T650专项必须覆盖：提示、高亮目标、手势与跳过/回看文案只来自`Tutorials/Texts`；计时、错误事件和回看都不能代替正确玩家动作；显式跳过不伪造`StepCompleted`，只持久化一次完成标记；v1存档迁移到v2后标记可确定性往返。PlayMode必须从Bootstrap真实配置创建HUD/遮罩，验证中文提示、手势、高亮、跳过和回看无overflow/truncate，并走通“首局跳过但仍击败15怪后Victory → 重开自动跳过但仍击败15怪后Victory”，存储只写一次。

T660专项必须覆盖：主菜单标题/开始/选择文案和Levels按钮只来自配置，锁定状态只来自ProgressSnapshot，非法或未解锁跨场景选择不得进入Battle；当前菜单精确显示两关且不存在第三关入口。PlayMode必须从Bootstrap进入生产MainMenu，触发实际Button监听器选择教学关，并断言Battle开发灰盒`BattleGraybox`保持inactive，再以InputSystem鼠标笔迹命中屏内真实敌人、扣减HP、刷新HUD；按下后的首点与每个满足配置采样门的点必须在释放前实时延长可见轨迹，完成后的残留轨迹继续使用同一处理几何。LineRenderer本体必须位于单位变换层，参考坐标和`Stances.strokeWidthRefPx`宽度通过独立参考空间转换，画面不得出现开发灰盒白板或异常粗线；架势切换等技能音效必须沿`AudioCues.audioKey -> assetKey -> AssetRegistry`配置链解析。还要解锁第二关并验证教程/HUD存在、Defeat结算、Restart全新会话和MainMenu返回；Bootstrap→Battle暂停/重开/Dispose后不得创建终极按钮、终极状态或终极公开API。专项须保存1920×1080图形设备菜单截图并目检；全量EditMode/PlayMode必须排除生产EventSystem、场景卸载和测试顺序回归。人工Unity窗口点击若缺可用UI控制链必须明确标为BLOCKED，不能用自动化截图冒充。

T699O专项必须覆盖：矩形和倾斜四边形识别为Square，圆、三角和开放折线不能误判为Square；Circle/Square/Triangle的中心、边界、半径和顶点来自分类使用的同一处理点集。场域纯规则测试必须覆盖同类替换、不同类型并存、暂停不消耗寿命、到期回池、重开世代失效和Dispose；PlayMode必须以生产Bootstrap→MainMenu→Battle真实输入画圆，断言普通战斗输出Circle并创建配置化空间场域，而不是回退为Any。T699O完成门为ConfigExporter 64/64、专项EditMode 4/4、专项PlayMode 2/2、全量EditMode 231/231、PlayMode 61/61和Console Error/Warning为0。

T699Q专项必须覆盖：圆形目标查询包含身体半径边界，Tick在进入后生效、离开后停止、暂停不推进、替换后重置节拍且大delta不越过剩余寿命；Triangle/Square/Circle的8/10/7秒CD互不影响，场域效果失败不写入新CD，冷却中重画不重置截止时间。HUD EditMode必须断言三张卡按配置映射技能、显示就绪/剩余时间/拒绝/完成、没有Button且全部Graphic关闭射线。PlayMode必须从Bootstrap→MainMenu→Battle使用InputSystem真实圆形笔迹，验证圆阵可见、配置Tick扣血、离开/暂停语义、冷却拒绝不替换旧场域且普通笔迹完成计数继续增长，Restart后全部卡恢复就绪。T699Q完成门为ConfigExporter 64/64、专项EditMode 3/3、专项PlayMode 1/1、T699O/T699P兼容回归12/12、全量EditMode 237/237和PlayMode 64/64，并保留真实Battle截图。

T699T专项必须从Bootstrap→MainMenu→教学完整触发7个配置步骤并解锁`lv_002_endless`，再通过真实InputSystem方形手绘验证生产方墙；无尽玩家死亡后必须显示本局时间/分数/阶段和三项最佳纪录，结算不得显示下一关，连续Restart三次不得泄漏旧会话，返回菜单后必须回显相同纪录。v4迁移、独立最大值、死亡门和最终两关配置合同优先用EditMode覆盖；最终门为ConfigExporter 64/64、全量EditMode 247/247、PlayMode 68/68和图形生产E2E 1/1，两张1920×1080截图须目检。

T699R专项必须覆盖：幽灵显形/预警/隐身周期边界、隐藏直接笔迹不可选中、接近/方墙/圆阵显形和方墙停顿；炸弹静止、无接触/攻击伤害、自然到期非击杀移除、笔迹/圆阵/反弹弹体反噬，以及直接笔迹危险优先消费。PlayMode必须从Bootstrap生产Battle验证隐藏提示可见而身体不可直接命中、法阵与墙能反制幽灵、炸弹自然消失不奖励且任一玩家伤害触发配置反噬；Restart/回池后不得残留透明度、时钟、指示环或危险标记。T699R完成门为ConfigExporter 64/64、专项EditMode 4/4、专项PlayMode 3/3、全量EditMode 241/241和PlayMode 67/67；截图必须同时能辨认隐身位置提示与炸弹危险提示，且提示LineRenderer参考像素宽度需经世界空间换算验证。

T699S专项必须覆盖：同一配置、种子和逐帧外部事实得到完全相同的模板/出生序列；10分钟模拟跨越全部四个难度阶段并持续推进，活动数不超过阶段上限、同时炸弹不超过1，炸弹重叠、活动圆阵占位、最短反应距离与危险模板连续违规均为0；活动上限或Circle覆盖所有候选时只延后不绕过公平门、也不死锁。配置语义门必须拒绝模式与Wave并存、阶段不连续、预算不可达、空启用模板、非法槽位/池引用及不安全炸弹组合。生产PlayMode必须从Bootstrap实际选择第二关，断言Endless模式提交敌人、暂停冻结、清场/时长不胜利并可Restart换代。T699S完成门为ConfigExporter 64/64、专项EditMode 3/3、全量EditMode 243/243、PlayMode 67/67和Console Error/Warning为0。

T699U专项必须覆盖：Triangle、Square和Circle教程示意分别生成独立闭合三边、四边和圆形网格，不能回退为Any/Horizontal横线；Bootstrap生产教程进入第3/4/5步时必须显示配置手势对应的青白描线和方向箭头，步骤完成后Overlay隐藏、`GestureType=None`且不残留网格。图形设备路径分别保存三张1920×1080截图并目检形状可辨识、尺寸不覆盖顶部HUD或底部提示卡。完成门为ConfigExporter 64/64、专项EditMode 4/4、专项PlayMode 1/1、图形路径1/1、全量EditMode 251/251和PlayMode 69/69。

T699X专项必须覆盖：权威配置只包含`2/Down -> skill_square_wall`、`3/Down -> skill_triangle_slow`、`2/Up -> skill_circle_field`三条唯一签名，识别器从DTO取得全部阈值，旧Triangle/Square/Circle的`onMatchSkillId`为空；防御与伤害使用同一次多指轨迹的四边包围带，方墙阻挡敌人和敌方投射物，伤害带按配置Tick；三指下滑为当前全部敌人施加减速，并让效果窗口内的新出生敌人获得同一Buff剩余时长。Bootstrap生产PlayMode必须用真实InputSystem Touch先验证位移不足不触发，再依次激活三种技能，验证CD拒绝不替换旧场域且多指输入不计入普通笔迹。炸弹直接笔迹危险优先保持原合同。完成门为配置漂移门、ConfigExporter 64/64、专项EditMode 3/3、专项PlayMode 1/1、全量EditMode 260/260和PlayMode 70/70。

T699X1专项必须覆盖：权威配置精确替换为`2/Down -> skill_square_wall`、`2/PinchIn -> skill_triangle_slow`、`2/Up -> skill_circle_field`，旧`gesture_three_down_slow`和三指回退均不存在；PinchIn正例同时满足同步起落、总收缩、双指向心、中心稳定、偏轴、角度与起止指距，平行横移、位移不足、单指独动和整体偏轴反例均失败。空间结果必须从两指起点与实际收缩量派生非退化三角表现；生产PlayMode用真实Touch验证当前敌人和效果窗口中新出生敌人都获得同一配置减速，原防御、持续伤害、CD拒绝、幽灵和炸弹合同不回归。完成门为配置漂移门、ConfigExporter 64/64、专项EditMode 9/9、专项PlayMode 2/2、全量EditMode 261/261和PlayMode 70/70。

## 证据模板

每个任务写`artifacts/evals/TASK-ID/verification.md`。模板真相源为`templates/verification.md`和`templates/change-whitelist.md`，可用下列命令初始化且不会覆盖已有证据：

```bash
Tools/CI/new-task-evidence.sh TASK-ID
```

Unity测试必须用`Tools/CI/run-unity-tests.sh`分别执行EditMode和PlayMode，并各自保存NUnit XML。脚本会解析XML并把测试失败、零测试、缺失或损坏结果转换为非零退出码。完整命令、日志卫生、标准Web入口和提交步骤见`docs/WORKFLOW.md`。

verification至少覆盖：

```markdown
# TASK-ID Verification
- Git与Unity追溯、任务范围和明确不做
- 预计白名单、实际改动和用户已有改动保护
- EditMode/PlayMode总数、通过、失败和XML路径
- 玩家路径、可断言值、Console和平台分层结论
- 已知问题及PASS / REVIEW / BLOCKED / KNOWN ISSUE结论
```

证据包含可断言值，例如HP变化、命中数、阶段、配置hash和帧率，不只写“看起来正常”。

# TECH_SPEC：Unity技术规格

## 1. 引擎基线

- 当前工程固定Unity `6000.5.1f1`，机器真相为 `ProjectSettings/ProjectVersion.txt`，索引真相同步写入 `project-index.yaml`。
- Unity工程直接位于仓库根目录，不使用额外的 `game/` 包装目录。
- 不得静默升级或降级；任何版本迁移必须先完成微信平台兼容性Spike并写入 `DECISIONS.md`。
- 当前工程由Unity 2D模板初始化；目标渲染基线为URP 2D Renderer，具体管线绑定在T020验证和固定。
- 输入Unity Input System；UI使用uGUI + TextMeshPro。
- 测试使用Unity Test Framework；Runtime、Editor、EditMode、PlayMode程序集分离。
- 横屏；参考分辨率1920×1080。手势阈值使用“参考像素”，不依赖 `Screen.dpi`。

## 2. Web与微信约束

- 运行时不解析Excel。
- 不使用 `Task.Run`、自建线程或依赖托管多线程的核心库；耗时工作在构建期处理，运行时用协程或分帧。
- 不依赖任意文件系统路径；保存、震动、生命周期和平台API通过 `IPlatformService`。
- 平台SDK是可替换适配层，Gameplay程序集不能直接引用微信SDK程序集。
- MVP无后端；后续网络只经可替换Web请求抽象。
- 不使用 `BinaryFormatter`；存档为版本化JSON。

## 3. 目标目录

```text
repo/
├─ AGENTS.md
├─ CLAUDE.md
├─ project-index.yaml
├─ Design/Config/GameConfig.xlsx
├─ Tools/ConfigExporter/
├─ docs/
├─ artifacts/evals/
├─ Assets/_Game/
│  ├─ Art/{Characters,Enemies,Backgrounds,UI,VFX,Audio}
│  ├─ Config/{Registry,Generated}
│  ├─ Prefabs/{Actors,Projectiles,UI,VFX}
│  ├─ Scenes/{Bootstrap,MainMenu,Battle}
│  ├─ Scripts/
│  │  ├─ Core
│  │  ├─ Config
│  │  ├─ Input
│  │  ├─ Fields
│  │  ├─ Combat
│  │  ├─ Actors
│  │  ├─ Skills
│  │  ├─ Levels
│  │  ├─ Presentation
│  │  └─ Platform
│  └─ Tests/{EditMode,PlayMode}
├─ Packages/
└─ ProjectSettings/
```

## 4. 程序集边界

```text
OneStrokeDemon.Core
OneStrokeDemon.Config        -> Core
OneStrokeDemon.Input         -> Core
OneStrokeDemon.Fields        -> Core, Config, Input
OneStrokeDemon.Combat        -> Core, Config, Input
OneStrokeDemon.Actors        -> Core, Config, Combat
OneStrokeDemon.Skills        -> Core, Config, Combat, Actors
OneStrokeDemon.Levels        -> Core, Config, Actors, Skills
OneStrokeDemon.Presentation  -> Core, Config, Input, Fields, Combat, Actors, Skills, Levels
OneStrokeDemon.Platform      -> Core
OneStrokeDemon.Bootstrap     -> all runtime modules
Tests.EditMode / Tests.PlayMode
```

禁止循环依赖。平台实现由Bootstrap注入接口。

## 5. 关键组件

### 配置

- `GameplayConfigDocument`：JSON DTO数组。
- `GameplayConfigService`：启动解析、完整校验和只读索引。
- `AssetRegistrySO`：只映射 `assetKey → UnityEngine.Object`，不保存HP、CD等数值。
- `ConfigIds.g.cs`：可选生成ID常量，避免魔法字符串。

### 手势

- `StrokeSampler`：采样、长度裁剪、点数上限。
- `StrokeGeometry`：RDP、重采样、长度、面积、闭合、曲率。
- `GestureClassifier`：配置驱动笔势匹配。
- `MultiTouchGestureCollector`：按同时活动的Touch触点组成一次候选组，记录各指起终点、时序与横向最大偏移，并按普通笔迹同一配置采样两指中点的唯一代表路径；任一触点取消时整组拒绝。
- `MultiTouchGestureRecognizer`：无`MonoBehaviour`依赖的多指纯规则，按注入规则严格匹配手指数、上下或向内合拢运动、加入/释放时间、位移、角度、指距和交叉关系，不拥有技能效果语义。
- `GestureSpatialResult`：以同一处理点集保存形状中心、边界、半径、顶点及开放/闭合拓扑，供场域定位，不拥有效果语义。
- `StrokeHitResolver`：分段NonAlloc命中、排序、同笔去重。
- `StrokeTrailView`：纯表现，不决定结果。

### 战斗与角色

- `DamageContext` / `DamageCalculator`：纯规则。
- `PlayerCombatModel`：HP、能量、架势。
- `EnemyController`：通用状态机；策略注册表组合移动、攻击和防御。
- 生产敌人按各自首次推进时刻建立独立移动年龄，不能把关卡累计时间直接当作新出生敌人的路径时间；出生点、朝向、路径、速度与精英速度倍率均来自配置。
- `EnemyBodyLayout`是纯数值主体规则；`EnemyBodyView`只缓存首帧原始Sprite矩形，按Enemies主体区域与参考高度等比缩放，不随动画姿势或池复用重算。现有资源为轴对齐正缩放，不宣称支持任意旋转/镜像的Prefab层级。
- 普通敌人的主`Collider2D`用于笔迹/弹体命中，独立的内缩`ContactBounds`与玩家身体相交后才按`Enemies.contactDamage`扣HP并复用无敌帧；攻击演出不能越过接触门。炸弹不移动/不接触伤害，CircleCollider与红圈共用配置半径，反弹弹体采用`Collider2D.Distance`而非外接盒角落判断。
- 墙使用主体中心与内缩占位半径，墨/持续伤害带使用主体中心与命中近似半径；普通矩形仍取最大半边作为场域近似，不宣称逐像素碰撞。弱点子节点抵消素材缩放并移至主体中心，维持WeakpointRules参考像素半径。投射物伤害保持独立。
- `SkillService`：Skill → EffectGroup → 有序Effect执行器。
- `PersistentFieldRuntime`：无`MonoBehaviour`依赖地池化管理最多一个Square场域和一个Circle场域，推进配置寿命和同类替换，独占Square当前耐久与Circle伤害定义；墙阻挡与圆阵目标查询由Bootstrap世界集成。
- `ObjectPoolService`：敌人、投射物、VFX和数字复用并完整重置。
- `CombatFeedbackService`：消费只读战斗结果，按`FeedbackCues`发布停顿、闪白、震屏、池化VFX/数字、预载音频与可关闭震动命令；不修改伤害真相。

### 流程

- 游戏：Boot → MainMenu → Loading → Battle → Result。
- `MainMenuCompositionRoot`与`BattleCompositionRoot`是生产场景的唯一装配所有者；二者必须位于Unity Editor保存的独立单位变换根，运行时UI/参考像素世界作为其子对象随场景确定释放，不能挂在带展示缩放的灰盒对象下。
- 主菜单只从配置Levels和进度快照生成教学/无尽入口，只把已解锁且经配置目录验证的levelId写入`BattleLaunchContext`；Battle按`Levels.mode`选择固定教学时间轴或无尽导演，不在组合根重写任何子系统规则。
- 战斗：`Countdown → Playing ↔ Paused → Victory/Defeat`。当前合同不包含`UltimateDrawing`或终极入口。
- 必须由玩家完成的门使用事件，不允许超时自动确认。
- `TutorialSequence`只根据配置的玩法事件推进；`TutorialDirector`只消费其运行时事件并投影遮罩、高亮、手势示意和配置文案，不反向伪造步骤完成。
- 显式跳过会发布`TutorialSkipped`/`TutorialCompleted`，但不发布虚假`StepCompleted`、不清除战斗实体；最终`PlayerConfirmed`门仍需当前波已全部出生且活跃敌人为0。
- 教程一次性完成标记写入版本化进度JSON v4的`completedTutorialIds`；迁移链逐版本执行并以当前格式回写。v3→v4只迁移旧第二关解锁，不把旧有限关成绩写入无尽纪录。
- 无尽关只在玩家死亡时进入Defeat；结算对最佳存活毫秒、分数和阶段分别取最大值。无尽结算只提供Restart和MainMenu，菜单从同一进度快照回显纪录。

## 6. 手势实现细节

- 输入在Safe Area内转换为1920×1080参考像素，算法测试不依赖设备分辨率。
- T300由Bootstrap从配置`Global.reference_width/reference_height`初始化`PointerInputRuntime`，不得在Input程序集或Inspector保存另一套参考分辨率；`Screen.safeArea`在事件转换时动态读取，不缓存设备绝对边距。
- `IPointerInput`统一Mouse与Touch的Began/Moved/Ended/Canceled事件，并按`pointerId`发布全部合法并发Touch；Mouse仍最多一个，Mouse与Touch不得混合成同一活动输入组。Safe Area外起笔无效，合法笔迹移出Safe Area后夹紧到参考边界以保留终止事件。
- uGUI命中只在起笔时阻断：UI上起笔不会形成笔迹，合法起笔后的移动不因跨过UI而截断。失焦、应用暂停、禁用、系统取消或活动设备断开必须产生至多一次带原因的Canceled事件。
- `InputSystemPointerAdapter`每帧读取当前触屏的`EnhancedTouch.Touch.activeTouches`，不用“第一根手指”替代多指事实。直接轮询TouchControl会漏掉同帧按下后立即移动的Began；EnhancedTouch保留生命周期边界。适配器启用/初始化时持有一次EnhancedTouchSupport引用，禁用时取消全部指针并释放该引用，恢复不能续接旧触点。
- 上下滑允许配置范围内的弯曲，以净纵向位移、最大横移和方向角共同判断；合拢沿两指起始连线判断，不依赖屏幕X顺序。合拢的最小/最大指距只约束起点，终点允许接近；两指都必须朝内，指距总收缩达到配置阈值且不交叉，中心和偏轴漂移继续受配置约束。
- `StrokeInputCollector`只拥有单指普通攻击：第二根Touch加入时以`MultiTouchGesture`原因恰好取消一次当前普通笔迹，并抑制整组Touch直到全部结束，避免同一多指操作降级补发普通伤害。
- 多指候选只有在实际活动数精确等于规则手指数时才可命中；多出的触点不能拆出两指组。识别阈值必须由调用方构造的不可变`MultiTouchGestureRule`注入，Input程序集不硬编码技能ID、CD或效果数值。双指中点路径复用普通笔迹配置的点距、最大长度与最大点数；只有两指形成同向竖滑候选后才发布一条实时预览，`PinchIn`中心抖动不得误显示成竖滑轨迹。
- 采样先按最小距离过滤；刀与双指完整路径仍受原最大长度/点数约束，保留RDP/重采样模块。刀笔增量查询使用过滤后采样路径，不在抬手后重播简化路径伤害；笔由StreamContinuously只保存末点，原长度/点数上限不再中断物理笔。
- `GestureClassifier`输出类型、置信度、长度、速度、角度、曲率、闭合比和只读空间结果；生产普通战斗只装配`Charged/Any`攻击分类，多指识别结果通过配置映射现有技能。
- 命中用每段胶囊NonAlloc查询或等价低分配实现；不为轨迹生成大量Collider。
- 命中记录包含 `strokeId`、目标、弱点标记、路径参数、笔势和时间。
- 同一笔默认同目标只命中一次；重复命中必须由技能配置明确允许。
- 刀的增量命中与可见尾段、笔的增量命中与墨迹分别共用采样中心线；双指上/下滑使用Talisman全路径样式，不继承刀的短尾裁剪，下滑墙复用同一不可变中点路径。
- 刀笔都按已确认段的路径顺序结算，触及炸弹后停止整个strokeId后续伤害，不回滚此前已提交伤害；连续笔同时删除该物理笔的墨。旧完整StrokeData路径仅供兼容入口使用。

### T699Z1实时刀斩与反馈

- `LiveStrokeGate`是纯C#状态：预分配采样缓冲和目标去重集合，只提交新增相邻段。起笔冻结架势，首个有效移动冻结初始停留；达到对应Any/Charged最小长度后只创建一次攻击语义、消费一次次笔倍率并发一次挥刀声。
- Touch取现有MultiTouchGestures最大加入窗口作为普通攻击提交门，Mouse为0；真实单指释放可提前结束仲裁。最大长度/点数引起的自动完成不是释放，在加入窗口内必须延迟；采集器即使已自动完成，第二指或取消仍撤销待处理笔迹。暂停/失焦/应用暂停停止未提交命中，不在恢复时补伤害。
- `StrokeHitResolver.ResolveSegments`复用NonAlloc查询、命中缓冲及稳定路径排序；同strokeId同目标至多一次直接交互。当前首次接触的弱点/身体语义生效，不追溯升级或重新查询已消费旧段；可见残光没有接触伤害。教程的一笔多目标在结束时收到累计数而不重复伤害。
- `StrokeTrailView`预分配路径缓冲，只显示配置长度内的最近尾段，以缓存宽度曲线收尖；停止移动或抬手后按配置寿命淡出。多指完整轨迹、蓄力环、笔轨迹和池化清理维持各自合同。
- `CombatFeedbackService`新增BladeHit/Weakpoint/ArmorBreak/Death配置映射；Runtime只允许更强或已过期的刀停顿替换当前停顿，同级连续命中不续停。轻命中scale=1不覆盖已有重反馈，输入仍按未缩放时间采集。
- 所有预载音频通道统一使用`Time.unscaledTimeAsDouble`冷却，不能把Gameplay/测试事件时间与真实音频时间混用；音高在AudioCues范围内按局部确定性序列变化。4个PCM文件由Editor作者工具离线生成并仅更新既有Registry键，不在Runtime合成或读路径；BGM等其他11键仍为静音占位。

### T699Z2连续笔与逐段留墨

- `StreamContinuously`在StrokeStarted按架势选择，仍保留单指生命周期、最小点距和初始蓄力；StreamingStrokeEnded只报告物理抬手，不构建无界StrokeData或用截断重启模拟连续输入。
- 复用纯C# `LiveStrokeGate`的加入窗口与去重；已处理段只留末点，敌人/投射物回池时清除去重项，累计命中数独立保留。投射物保存租约出生时HitTargetId，不能从已重置的控制器反推旧ID。
- `InkTrailRuntime`用预分配环形段数组保存strokeId、首尾点、Gameplay出生时间和提交状态。超龄/容量淘汰同步删除显示与伤害，不连接不同笔；只在有效长度和加入窗口确认后提交，已生效墨不回滚。
- 空场首段落墨重置节拍，每拍查询当前敌人与有效段；未提交或年龄不足一拍不伤害，同笔只算一层、不同笔按Global封顶。先扣护甲，不借道直击的连斩/暴击/评分/能量链，死亡仍通知正常关卡事实。
- 普通墨排除隐藏幽灵与炸弹出生前墨段；新墨反噬先消费来源笔并停止其后续输入，再走既有炸弹移除。普通墨不切弹，不与双指伤害带共享实例、CD、节拍、叠层或显形规则。
- `InkTrailView`单Mesh三层圆头，颜色/宽度来自笔样式，直接跟随过滤后中心线，无延迟曲线拟合；每段66顶点/162索引，默认384段为25,344顶点，结构上限512段为33,792顶点。不建立逐段GameObject/Collider或材质；纯墨规则预热后10,000次加段/推进分配为0，不等于整场或手机GPU零成本。
- 墨只随Gameplay时间老化，暂停冻结、切刀保留、结算/Dispose清空；新会话独占数组/网格。InkHit/InkDeath使用轻声短闪，不改GameplayScale或续停；残留Tick不逐帧发强反馈。

### 持续场域与投射物

- 方墙和圆形法阵只消费`GestureSpatialResult`与配置定义；识别器不引用场域、Buff或敌人。
- 同类型场域最多一个，新实例精确释放旧租约后替换；暂停、结算、重开和场景释放均走同一所有权边界。
- `SquareWallGeometry`是无Unity生命周期依赖的唯一阻挡规则：生产双指下滑把两指中点的开放折线解释为配置厚度的有限粗线段，只遍历相邻采样点且绝不补首尾边；底层单指Square仍兼容闭合轮廓。连续扫描与身体半径处理触碰和单帧高速穿越，未跨过实际轨迹、无实体全屏效果和直接伤害不受阻挡。普通怪、精英、Boss和弹体必须复用该规则，不能依赖逐敌人专属MonoBehaviour或Collider回调作为玩法真相。
- 敌人被约束在原侧；近战/冲锋跨墙时由配置攻击伤害消耗墙耐久而不伤玩家。敌方当前归属投射物跨越墙边界后精确回池并按自身配置伤害消耗墙耐久；已反弹玩家归属投射物穿过且不消耗耐久。墙不把投射物命中玩家、画笔切断和反弹三条既有真相链合并。
- `SquareWallView`只按配置投影参考像素厚度、颜色和受击闪白，不挂玩法Collider；开放轨迹关闭LineRenderer首尾循环与填充，只有旧闭合四边形才允许半透明填充。`ProductionSquareWallRuntime`只同步Fields快照到世界与视图；到期、耐久归零、同类替换、Restart和Dispose必须同时清除约束、视图与池租约。
- `CircleFieldGeometry`以手绘中心/半径和目标身体半径判断当次Tick是否在区内；`CircleFieldTickScheduler`按激活实例ID重置节拍，只消费Gameplay delta且将单帧消费限制在场域剩余寿命。每个到期Tick重新查询当前活动敌人，因此后来进入者从下一Tick受伤、离开者立即停止，暂停传0不累计。
- `CircleDamageFieldView`预建64段闭合边线和填充网格，只投影配置线宽、颜色与Tick脉冲，不挂玩法Collider；替换、到期、Restart和Dispose必须同时隐藏并清空节拍。查询使用复用ID缓冲，不在逐帧热路径创建临时集合。

## 7. 敌人与技能的数据驱动边界

- 新敌人若只组合现有移动、攻击、防御、弱点和数值，必须只改配置和资源，不写子类。
- 新行为策略才允许新增代码，并同步策略枚举、校验和测试。
- Skill只描述触发、目标、CD、能量、EffectGroup。
- Effect执行器使用显式注册表，不使用运行时反射。
- Boss阶段由条件、阈值、策略、倍率和进入技能组成，百分比不硬编码。
- 三个特殊技能CD由`SkillService`按skillId和单调Gameplay时间独立维护；只有效果链实际返回正受影响数才写入新CD，冷却拒绝和效果失败均保留原截止时间。`GestureCooldownHudRuntime`从MultiTouchGestures读取图标方向、从Skills.displayNameKey读取文案，显示双指下滑防御/合拢减速/上滑伤害；三张状态卡没有Button且全部Graphic关闭射线，不截获输入或反写冷却真相。
- TutorialProtocol将配置中保留的Triangle/Square/Circle技能语义映射为TwoFingerPinchIn/Down/Up。完成事件来自真实多指识别或实际墙体阻挡，不由示意图、计时器或旧形状事件驱动。教程与CD共用双触点箭头；步骤结束、跳过、回看关闭和Dispose均清除教学示意。
- `EnemyBehaviorRuntime`按`Enemies.behaviorId -> EnemyBehaviors`建立每个租约的纯状态实例。隐身幽灵按Gameplay时钟循环显形/预警/隐藏，隐藏阶段仍有位置提示但从直接轨迹目标集合排除；玩家接近、方墙碰撞和圆阵作用分别以显式原因触发显形，方墙额外触发配置化停顿。表现只读取快照，不以Sprite透明度反推可选中性。
- 炸弹行为把移动、攻击、接触伤害与击杀奖励明确隔离：实体保持出生位置，自然到期通过非击杀移除链回池；笔迹、圆阵和玩家反弹投射物造成的玩家伤害统一先触发配置反噬，再以危险原因移除。直接笔迹触发炸弹后停止该笔普通伤害和形状技能，避免同笔再生成保护/伤害场域。

## 7.1 无尽导演的数据驱动边界

- T699AA4：EncounterTemplates.openingAtSec非负时为一次性固定开场，-1为随机候选。导演构造时排序开场；到时仍通过同一CanPlan预算、活动数、危险间隔及炸弹占位检查，不安全则延后当前条，不跳过、不补发多组。只有提交成功才推进游标，槽位时间不早于配置时刻或当前接受时间。固定条不进入加权随机；最后一条及休整结束后回到原随机，不触发Victory。暂停不推进Gameplay时钟，重开创建新游标。
- T699AA3：`LevelSpawnRequest.Route`显式携带模板路线、槽位延迟、阶段速度与最短反应时间，Position仍是0～1作者槽位；不借越界/夹取实现画外出生。生产用主体中心映射到配置战斗矩形与Screen.safeArea的交集，预留主体/缓弧边距，再从右侧画外缓冲进入；教学、静止炸弹、Boss不走这条路线。
- `EncounterRouteRuntime`为纯C#：保形期共享平移/缓弧相位，不使用成员原型Sine/Dive；近战按连续末段接近固定玩家，Charge先原地预警再二次加速。Ranged/Support按配置停留后向右退场，通过非击杀事件释放导演名额，不发布炸弹教学事实。
- 路线年龄只提交通过墙约束的Gameplay增量，再乘当前Buff移动倍率。墙拒绝则保留上一个安全采样点；暂停/不可移动期间不积累追赶时间。突进箭头是池租约绑定的表现子对象，回池隐藏、场景释放时销毁。
- 公平性从主体首次进入画面起计算，采用主体接触内缩盒+实际玩家AABB求首次交点，Charge使用加速进度反解，必要时延长末段耗时；不靠隐形无敌掩盖过早接触。攻击开始与释放都检查主体完整位于安全区、最短可见窗口、非退场；释放还检查暂停。弹体发射点/目标为实际主体/玩家中心，预测计入攻击前摇、弹速及弹体半径；墙/减速/隐身等干扰只会延后，预测是无干扰下界，不是假定真实每次发射时刻。
- T699AA1：`ProductionBattleWorld`将实际出生参考坐标交给`EnemyArchetypeActor.PlaceAtSpawn`，同时更新当前租约的`EnemyStrategyRuntime`路径与显示；不再只改Transform。纯`EnemyMovementDefinition.WithSpawnPosition`保留非循环配置终点、平移循环起止点；速度/振幅/频率不复制到表现层。绑定仅允许一次且必须在正移动年龄采样前，回池Dispose策略后新建实例。此修复不承担完整队伍保形、画外入场或禁用Boss的阶段路线，后续边界见T699AA3。
- 教学关继续复用T500固定Wave/Spawn时间轴；无尽关使用独立`EndlessDirector`，二者通过`Levels.mode`选择，不在同一调度器中堆条件分支。
- `EndlessDirector`是无MonoBehaviour依赖的纯规则，只消费不可变配置定义、Gameplay增量、`IEndlessDirectorWorld`活动事实和由`Levels.directorSeed`创建的局部`IEndlessRandomSource`，输出明确的遭遇提交请求；不读取Unity全局随机，也不与Combat暴击随机接口形成程序集反向依赖。
- 难度阶段、威胁预算、最大活动数、模板权重/冷却、敌人槽位、位置偏移、倍率和休整全部来自配置；Runtime只保存当前预算、阶段、随机状态和模板冷却。
- 随机选择先过滤活动上限、威胁预算、阶段标签、模板冷却、危险重复、炸弹重叠及活动法阵占位，再加权抽取；反应时间交由实际实例路线几何和可见攻击门执行，不再以旧原型横向距离/速度筛候选。同配置、种子和外部事实必须生成相同序列。若当前没有安全模板，导演按配置间隔退避。
- 生产`BattleFlowCoordinator`按`LevelMode`互斥持有`WaveRuntime`或`EndlessDirector`；无尽模式不会因清场、持续时间或模板完成自动Victory，只在玩家死亡时进入Defeat。`ProductionBattleWorld`只实现出生提交和活动事实端口，表现与物理不拥有导演状态。
- 第一版模板只有普通空间阵型，不包含连接线、连接组、按顺序命中或连线奖励。

## 8. 性能内部目标

这些是项目目标，不是微信官方限制：

- 目标60fps；低端机短时可降到30fps，但不得持续卡顿。
- 单笔最多96个简化点，最多3条残留轨迹。
- 活跃敌人目标≤40，活跃投射物≤60，全部池化。
- 热路径避免LINQ、闭包、字符串拼接、每帧分配和材质实例化。
- 角色、敌人、UI、背景、VFX分别使用SpriteAtlas。
- 纹理、音频、字体和包体预算在平台Spike后记录，不凭旧资料硬编码。

## 9. C#规范

- 命名空间 `OneStrokeDemon.*`。
- 组合优于继承。
- 纯规则不得依赖MonoBehaviour、Time或全局Random。
- 随机必须通过所属模块的可注入接口；Combat使用`IRandomSource`，Levels无尽导演使用`IEndlessRandomSource`，测试均固定种子。
- Runtime配置只读；临时状态单独存储。
- 错误必须包含配置ID和上下文；不吞异常，不半份回退。
- `.unity/.prefab/.asset` 由Unity Editor或MCP保存，任务未授权时禁止手改YAML。

## 10. 中文TMP字体与fallback

- UI字体采用OFL来源的重命名子集；上游完整CJK字体只作本地构建输入，不进入仓库或交付，许可证、固定提交和源/子集hash必须随包保存。
- 字符清单由全部`Texts.zhCN`、可打印ASCII、动态数字所需符号和常用中文UI标点求并集；配置文案新增字符后，`LocalizationGlyphTests`必须先失败，再重建子集与TMP资产。
- 运行时不动态扩Atlas。默认Latin主字体和中文fallback均为Static、单Atlas，最大尺寸分别为512×512和1024×1024；HUD显式加载项目字体，不允许静默退回系统字体。
- TMP `.asset`、Settings与shader资源只能由Unity Editor作者工具生成/导入。固定uGUI包的Essential Resources导入后只保留移动SDF shader、Settings、样式及中文换行规则，删除未使用的默认大Atlas和源字体。
- PlayMode必须逐字符验证实际`TMP_CharacterInfo`没有替换字形，同时检查活动HUD/结算文本无overflow或truncate，并保存带中文HUD和动态伤害数字的1920×1080实际渲染截图。

## 11. 生产入口与场景生命周期

- `BootstrapController`仍负责配置、Registry和统一指针输入先于MainMenu就绪；MainMenu/Battle组合根检测运行时未就绪时不得创建半套UI或战斗。
- 生产View可以运行时创建Unity对象，但所有标题、按钮、关卡名、锁定与战斗内容都必须读取配置/进度；硬编码只允许布局、颜色和引用像素表现，不允许形成第二玩法或文案库。
- 战斗参考像素根按当前Camera视口映射Global参考宽高；玩家和敌人Transform、Collider、轨迹命中必须共享该根。组合根自身必须为单位变换，避免灰盒缩放导致敌人出屏或命中空间漂移。
- Scene卸载、Restart和MainMenu返回必须先经会话所有者Dispose，解除事件、回收池租约并恢复反馈对象，再销毁其子层级；不能把会话对象放成无所有者的独立场景根。

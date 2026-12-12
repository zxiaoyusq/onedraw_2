# TASKS：一笔镇妖原子任务清单

> 状态仅允许 `BACKLOG / READY / IN_PROGRESS / REVIEW / DONE / BLOCKED`。原则上任何时刻只能有一个任务为 `IN_PROGRESS`。

## 总览

| ID | 阶段 | 状态 | 依赖 | 估算人日 | 目标 |
|---|---|---|---|---:|---|
| T000 | P0 合同与Harness | DONE | — | 0.5 | 统一玩法、MVP范围、技术基线、配置唯一真相源和完成定义。 |
| T010 | P0 合同与Harness | DONE | T000 | 1.0 | 验收并纳管仓库根目录现有Unity 6000.5.1f1 2D工程基线。 |
| T020 | P0 合同与Harness | DONE | T010 | 1.0 | 固定URP 2D、Input System、TMP、Test Framework和质量档。 |
| T030 | P0 合同与Harness | DONE | T020 | 1.0 | 建立目录、asmdef和Bootstrap/MainMenu/Battle三场景骨架。 |
| T040 | P0 合同与Harness | DONE | T030 | 1.0 | 建立构建、测试、证据和一任务一提交工作流。 |
| T100 | P1 微信平台Spike | DONE | T040 | 1.0 | 先验证标准Unity Web构建，不接微信转换。 |
| T110 | P1 微信平台Spike | DONE | T100 | 2.0 | 确认当前官方微信Unity转换方案并做Unity/SDK兼容矩阵。 |
| T120 | P1 微信平台Spike | BLOCKED | T110 | 2.0 | 完成微信转换、开发者工具和至少一台真机的分级冒烟。 |
| T130 | P1 微信平台Spike | BACKLOG | T110 | 1.0 | 建立Editor/Web/WeChat平台服务抽象。 |
| T200 | P2 配置系统 | DONE | T040 | 1.0 | 确认Excel工作簿、字段字典、ID规则和数据所有权。 |
| T210 | P2 配置系统 | DONE | T200 | 2.0 | 实现独立.NET配置导出器：xlsx到稳定JSON。 |
| T220 | P2 配置系统 | DONE | T210 | 2.0 | 实现结构、范围、枚举、唯一性、外键和跨表语义校验。 |
| T230 | P2 配置系统 | DONE | T220 | 2.0 | 实现Unity Runtime配置加载、版本检查和只读索引。 |
| T240 | P2 配置系统 | DONE | T230 | 1.0 | 建立assetKey到Unity对象的AssetRegistry，且不保存平衡值。 |
| T250 | P2 配置系统 | DONE | T240 | 1.0 | 把导出、校验、JSON diff和Unity配置测试接入一条命令。 |
| T300 | P3 手势战斗核心 | DONE | T250, T030 | 1.0 | 实现统一指针输入、UI阻挡、Safe Area和参考像素坐标。 |
| T310 | P3 手势战斗核心 | DONE | T300 | 1.0 | 实现笔迹采样、最小距离、最大点数和长度裁剪。 |
| T320 | P3 手势战斗核心 | DONE | T310 | 2.0 | 实现RDP简化、重采样、长度、包围盒、面积、闭合和曲率。 |
| T330 | P3 手势战斗核心 | DONE | T320 | 2.0 | 配置驱动识别横、竖、斜、弧、圆和蓄力笔势。 |
| T340 | P3 手势战斗核心 | DONE | T310 | 1.5 | 实现低分配笔迹视觉、淡出和池化。 |
| T350 | P3 手势战斗核心 | DONE | T320, T340 | 2.0 | 实现分段胶囊命中、顺序排序、同笔去重和弱点命中。 |
| T360 | P3 手势战斗核心 | DONE | T350, T230 | 1.5 | 实现伤害公式、方向奖励、连斩、评分和能量。 |
| T370 | P3 手势战斗核心 | DONE | T350 | 1.5 | 实现可切断、不可切断和可反弹的敌方投射物。 |
| T400 | P4 玩家敌人技能 | DONE | T360 | 1.5 | 实现玩家HP、能量、刀/符架势、切换冷却和战斗事件。 |
| T410 | P4 玩家敌人技能 | DONE | T400, T230 | 3.0 | 实现数据驱动Skill到EffectGroup到有序Effect执行链。 |
| T420 | P4 玩家敌人技能 | DONE | T360 | 2.0 | 实现通用敌人状态机、Damageable和Weakpoint。 |
| T430 | P4 玩家敌人技能 | DONE | T420, T370 | 3.0 | 实现可组合移动、攻击、防御和支援策略注册表。 |
| T440 | P4 玩家敌人技能 | DONE | T420 | 1.5 | 建立敌人、投射物、VFX和伤害数字对象池及完整重置。 |
| T450 | P4 玩家敌人技能 | DONE | T430, T440 | 2.0 | 只用配置组合5种普通怪和1种精英怪。 |
| T460 | P4 玩家敌人技能 | DONE | T410, T430 | 3.0 | 实现配置驱动Boss阶段、阈值、技能序列和切换。 |
| T500 | P5 关卡完整单局 | DONE | T450 | 2.0 | 实现Level/Wave/Spawn时间轴和条件结束。 |
| T510 | P5 关卡完整单局 | DONE | T500, T400 | 1.5 | 实现Countdown/Playing/UltimateDrawing/Paused/Victory/Defeat状态机。 |
| T520 | P5 关卡完整单局 | DONE | T510 | 2.0 | 完成幽菌古道教学关：普通斩、连斩、切弹、架势和终极。 |
| T530 | P5 关卡完整单局 | DONE | T520 | 2.0 | 完成混合怪物普通关，验证战术组合和难度曲线。 |
| T540 | P5 关卡完整单局 | DONE | T460, T530 | 2.5 | 完成Boss关和镇墓玄甲王三阶段战斗。 |
| T550 | P5 关卡完整单局 | DONE | T540 | 2.0 | 实现结算、星级/评分、解锁、重开和最小进度保存。 |
| T600 | P6 表现与资源 | DONE | T510 | 2.0 | 实现生命、能量、连斩、评分、架势、终极、暂停和结算UI。 |
| T610 | P6 表现与资源 | DONE | T600 | 1.0 | 建立中文TMP字体、fallback和字符覆盖检查。 |
| T620 | P6 表现与资源 | DONE | T360, T440 | 2.0 | 实现受击停顿、闪白、震屏、伤害数字、音效、震动和慢动作。 |
| T630 | P6 表现与资源 | DONE | T450, T600 | 2.0 | 接入PSD解析出的背景、主角、怪物、UI和特效作为原型资源。 |
| T640 | P6 表现与资源 | BACKLOG | T600, T120 | 1.5 | 适配横屏比例、刘海/圆角、安全区和触控遮挡。 |
| T650 | P6 表现与资源 | DONE | T520, T600 | 1.5 | 完成事件驱动教程遮罩、手势示意和跳过/回看。 |
| T660 | P6 表现与资源 | DONE | T540, T550, T630, T650 | 3.0 | 建立生产可玩入口与Battle组合根。 |
| T670 | P6 代码可读性 | DONE | T660 | 0.5 | 为Core与Platform脚本补齐中文注释。 |
| T671 | P6 代码可读性 | DONE | T670 | 1.0 | 为Config手写运行时脚本补齐中文注释。 |
| T672 | P6 代码可读性 | DONE | T671 | 1.0 | 为Input脚本补齐中文注释。 |
| T673 | P6 代码可读性 | DONE | T672 | 1.0 | 为Combat脚本补齐中文注释。 |
| T674 | P6 代码可读性 | DONE | T673 | 1.5 | 为Actors脚本补齐中文注释。 |
| T675 | P6 代码可读性 | DONE | T674 | 1.0 | 为Skills脚本补齐中文注释。 |
| T676 | P6 代码可读性 | DONE | T675 | 1.5 | 为Levels脚本补齐中文注释。 |
| T677 | P6 代码可读性 | DONE | T676 | 1.5 | 为Presentation脚本补齐中文注释。 |
| T678 | P6 代码可读性 | DONE | T677 | 1.0 | 为Bootstrap脚本补齐中文注释。 |
| T679 | P6 代码可读性 | DONE | T678 | 1.0 | 为Editor脚本补齐中文注释。 |
| T680 | P6 代码可读性 | DONE | T679 | 0.5 | 通过导出器为ConfigIds生成中文注释。 |
| T681 | P6 代码可读性 | DONE | T680 | 0.5 | 审计Scripts全量中文注释覆盖。 |
| T690 | P6 表现与资源 | DONE | T630, T660 | 0.5 | 将火鱼静态原型替换为用户提供的九帧循环动画Prefab。 |
| T691 | P6 工程卫生 | DONE | T690 | 0.1 | 仅放开Assets目录下Unity必需的meta跟踪。 |
| T692 | P6 表现与资源 | DONE | T690 | 0.2 | 修复Lit角色在Actors层缺少2D全局光而显示全黑。 |
| T693 | P6 工程修复 | DONE | T660 | 0.2 | 固定Android包只允许横屏方向。 |
| T694 | P6 表现与资源 | DONE | T630, T660, T692 | 0.8 | 将主角静态原型替换为用户提供的待机与攻击动画Prefab。 |
| T695 | P6 表现与资源 | DONE | T440, T620, T630, T660, T692 | 0.8 | 将用户提供的十一帧爆炸动画接入怪物死亡特效。 |
| T696 | P6 工程治理 | DONE | T695 | 0.1 | 明确增量、按风险升级的快速收尾合同。 |
| T697 | P6 工程修复 | DONE | T695 | 0.2 | 修复生产参考空间中怪物死亡特效被错误缩小的问题。 |
| T698 | P6 表现与资源 | DONE | T340, T630, T660 | 1.0 | 实现方案C青白闪电画笔特效并打通配置、Prefab、池化渲染和生产入口。 |
| T699 | P6 工程修复 | DONE | T420, T500, T660 | 0.5 | 修复生产战斗接触伤害与右侧出生推进。 |
| T699A | P6 工程修复 | DONE | T370, T440, T660, T699 | 0.8 | 接入生产投射物命中、可见移动与画笔击落。 |
| T699B | P6 配置可读性 | DONE | T250, T699A | 0.8 | 完善配置工作簿全部Sheet与字段的中文说明。 |
| T699C | P6 配置可读性 | DONE | T699B | 0.8 | 将字段和枚举说明完善为可直接理解的业务语义。 |
| T699D | P6 工程修复 | DONE | T330, T340, T660, T699C | 0.5 | 为生产战斗补齐配置驱动的蓄力按住反馈。 |
| T699E | P6 表现与资源 | DONE | T698, T699D | 0.3 | 将画笔单环蓄力反馈替换为A方案青白雷核特效。 |
| T699F | P6 表现与资源 | DONE | T699E | 0.5 | 将画笔蓄力雷核迁移到配置绑定的独立粒子Prefab。 |
| T699G | P6 玩法简化 | DONE | T360, T410, T420, T510, T699D | 0.5 | 保留终极大招与蓄力，取消普通战斗的方向和形状门槛。 |
| T699H | P6 玩法扩展 | DONE | T330, T410, T660, T699G | 0.8 | 新增可扩展的三角形笔势识别，并触发全体怪物减速。 |
| T699I | P6 表现与资源 | DONE | T440, T630, T699H | 0.5 | 为三角减速触发接入D方案水墨寒雾池化特效。 |
| T699J | P6 表现与资源 | DONE | T440, T630, T699H, T699I | 0.5 | 为画笔三角区域接入C方案冰墨封阵池化特效。 |
| T699K | P6 表现与资源 | DONE | T630, T660 | 0.8 | 导入主视觉02纯背景并以配置切换固定/横向移动模式。 |
| T699L | P6 工程修复 | DONE | T330, T699H, T699K | 0.5 | 提高手绘弯曲边与首尾交叉三角形的识别成功率。 |
| T699M | P6 玩法重构 | DONE | T699L | 0.5 | 重置为教学加无尽两关，冻结取消大招、三形状CD、方墙、危险怪和无尽导演合同。 |
| T699N | P6 玩法重构 | DONE | T699M | 1.0 | 移除大招、终极流程和旧第三关生产入口。 |
| T699O | P6 玩法重构 | DONE | T699N | 2.0 | 新增方形/普通圆形识别空间结果与持续场域基础。 |
| T699P | P6 玩法重构 | DONE | T699O | 1.5 | 实现方墙阻挡怪物与敌方投射物。 |
| T699Q | P6 玩法重构 | DONE | T699P | 1.5 | 实现圆形持续伤害、三笔势独立CD及状态UI。 |
| T699R | P6 玩法重构 | DONE | T699Q | 2.0 | 实现隐身幽灵与自动消失炸弹怪。 |
| T699S | P6 玩法重构 | DONE | T699R | 2.5 | 实现配置化确定性无尽导演、难度阶段和无连线遭遇模板。 |
| T699T | P6 玩法重构 | DONE | T699S | 2.0 | 重做教学、菜单、无尽结算、最佳纪录和完整生产玩家路径。 |
| T699U | P6 玩法修正 | DONE | T699T | 0.5 | 为三角、方块和圆形教学步骤显示对应画线示意。 |
| T699V | P6 工程修复 | DONE | T630, T699U | 0.25 | 修复SpriteAtlas错误关闭sRGB造成的全局画面洗灰。 |
| T699W | P6 玩法重构 | DONE | T699V | 1.0 | 建立多指触控输入、手势纯规则和单指攻击仲裁。 |
| T699X | P6 玩法重构 | DONE | T699W | 1.5 | 配置并接入两指下划防御、三指下划减速和两指上划持续伤害。 |
| T699X1 | P6 玩法重构 | DONE | T699X | 0.5 | 将三指下滑减速替换为双指向内合拢，规避安卓系统截图手势冲突。 |
| T699X2 | P6 玩法重构 | DONE | T699X1 | 0.5 | 上/下滑显示单条双指中点轨迹，并让下滑轨迹本身成为开放墙体。 |
| T699Y | P6 玩法重构 | DONE | T699X2 | 1.0 | 多指教学/CD提示迁移，修复自然合拢和弯曲下滑识别及同帧触摸遗漏。 |
| T699Z1 | P6 操作手感 | DONE | T699Y | 1.5 | 实现受双指仲裁保护的实时刀斩、短促刀光与分层命中反馈。 |
| T699Z2 | P6 操作手感 | DONE | T699Z1 | 1.5 | 实现笔的连续涂鸦、逐段留墨渐隐及接触伤害。 |
| T699AA1 | P6 无尽体验 | DONE | T699Z2 | 1.0 | 修复出生槽位被移动覆盖及实例复用边界。 |
| T699AA2 | P6 无尽体验 | DONE | T699AA1 | 1.5 | 统一怪物主体尺寸、命中与接触边界。 |
| T699AA3 | P6 无尽体验 | DONE | T699AA2 | 2.0 | 实现队伍相对路线、清晰入场与实际伤害反应窗口。 |
| T699AA4 | P6 无尽体验 | DONE | T699AA3 | 2.0 | 配置90秒刀笔遭遇样板与基准击杀成本。 |
| T699AA5 | P6 无尽体验 | READY | T699AA4 | 2.0 | 配置分阶段、短周期起伏和受约束随机导演。 |
| T699AA6 | P6 无尽体验 | BACKLOG | T699AA5 | 1.0 | 完成固定种子回归、可诊断数据与Android试玩验证。 |
| T700 | P7 质量发布 | BACKLOG | T699AA6 | 2.0 | 按新玩法补齐纯规则EditMode回归矩阵。 |
| T710 | P7 质量发布 | BACKLOG | T699T, T700 | 3.0 | 补齐教学/无尽集成、暂停、重开和生命周期PlayMode测试。 |
| T720 | P7 质量发布 | BACKLOG | T710, T250 | 1.0 | 审计所有玩法数值、内容和文案是否来自配置表。 |
| T730 | P7 质量发布 | BACKLOG | T710, T630 | 3.0 | 在目标低端机收敛CPU、GC、内存、DrawCall、纹理和包体。 |
| T740 | P7 质量发布 | BACKLOG | T730 | 2.0 | 自动化配置验证、Unity测试、Web构建和证据归档。 |
| T750 | P7 质量发布 | BACKLOG | T740, T120 | 2.0 | 生成微信小游戏发布候选并完成四级平台验收。 |
| T760 | P7 质量发布 | BACKLOG | T750 | 1.0 | 完成发布资料、版本冻结、回滚方案和最终证据索引。 |

## P0 合同与Harness

### T000 · 统一玩法、MVP范围、技术基线、配置唯一真相源和完成定义。

- **状态：** `DONE`
- **依赖：** 无
- **估算：** 0.5 人日
- **产出：** 处理文档中的待确认项；更新project-index；锁定下一任务。
- **明确不做：** 不写业务C#；不导入正式美术；不安装微信SDK。
- **验收：** 权威文档之间无冲突；所有TBD被确认或明确BLOCKED；T010改为READY。
- **验证：** 文档交叉检查；git status基线。
- **证据：** `artifacts/evals/T000/`
- **提交：** `T000: <imperative summary>`

### T010 · 验收并纳管仓库根目录现有Unity 6000.5.1f1 2D工程基线。

- **状态：** `DONE`
- **依赖：** T000
- **估算：** 1.0 人日
- **产出：** 根目录Unity工程；根.gitignore；确认精确ProjectVersion.txt；空场景。
- **明确不做：** 不接微信SDK；不写战斗代码；不创建嵌套.git。
- **验收：** Unity 6000.5.1f1可打开并进入Play Mode；Console无Error；仓库只有一个.git。
- **验证：** Unity空场景冒烟；git status审查。
- **证据：** `artifacts/evals/T010/`
- **提交：** `T010: <imperative summary>`

### T020 · 固定URP 2D、Input System、TMP、Test Framework和质量档。

- **状态：** `DONE`
- **依赖：** T010
- **估算：** 1.0 人日
- **产出：** URP Asset与2D Renderer；Input Actions；Low/High质量档；包版本清单。
- **明确不做：** 不引入非必要框架；不实现玩法。
- **验收：** Graphics及Quality均指向正确URP；鼠标/触摸统一输入可读；测试程序集可发现。
- **验证：** RenderPipelineBaselineTests；InputBaselinePlayModeTests。
- **证据：** `artifacts/evals/T020/`
- **提交：** `T020: <imperative summary>`

2026-12-12 工具链维护（DONE）：接入 Unity Pipeline 1.1.0，卸载本工程的 CoplayDev 包并在项目级禁用旧入口，仅保留官方 Unity MCP。详见 `docs/PACKAGE_BASELINE.md`，不改变玩法任务顺序。

### T030 · 建立目录、asmdef和Bootstrap/MainMenu/Battle三场景骨架。

- **状态：** `DONE`
- **依赖：** T020
- **估算：** 1.0 人日
- **产出：** 模块目录；Runtime/Editor/EditMode/PlayMode asmdef；Bootstrap场景；场景流接口。
- **明确不做：** 不实现具体战斗；不手改Unity YAML。
- **验收：** 无程序集循环依赖；Bootstrap能加载主菜单和战斗灰盒；场景由Unity保存。
- **验证：** AssemblyDependencyTests；SceneFlowSmokePlayModeTests。
- **证据：** `artifacts/evals/T030/`
- **提交：** `T030: <imperative summary>`

### T040 · 建立构建、测试、证据和一任务一提交工作流。

- **状态：** `DONE`
- **依赖：** T030
- **估算：** 1.0 人日
- **产出：** 批处理测试命令；Web构建入口；verification模板；改动白名单流程。
- **明确不做：** 不宣称微信真机通过。
- **验收：** EditMode/PlayMode可独立输出XML；失败返回非零；证据模板可复用。
- **验证：** 空测试流水线冒烟。
- **证据：** `artifacts/evals/T040/`
- **提交：** `T040: <imperative summary>`


## P1 微信平台Spike

### T100 · 先验证标准Unity Web构建，不接微信转换。

- **状态：** `DONE`
- **依赖：** T040
- **估算：** 1.0 人日
- **产出：** 最小Web构建；输入/音频/中文/存储冒烟；构建日志与体积。
- **明确不做：** 不接业务内容；不把浏览器成功等同微信成功。
- **验收：** 标准Web构建完成；本地HTTP可运行；核心冒烟有记录。
- **验证：** WebBuildSmoke；浏览器人工冒烟。
- **证据：** `artifacts/evals/T100/`
- **提交：** `T100: <imperative summary>`

### T110 · 确认当前官方微信Unity转换方案并做Unity/SDK兼容矩阵。

- **状态：** `DONE`
- **依赖：** T100
- **估算：** 2.0 人日
- **产出：** SDK来源/版本/commit/许可证；兼容矩阵；UPSTREAM.md；补丁决策。
- **明确不做：** 不使用浮动分支；不把旧失效仓库当安装源；未经决策不换Unity版本。
- **验收：** 依赖可复现；导入后全工程编译；失败保留原始错误并正确标记。
- **验证：** SDKImportCompile；版本与许可证审查。
- **证据：** `artifacts/evals/T110/`
- **提交：** `T110: <imperative summary>`

### T120 · 完成微信转换、开发者工具和至少一台真机的分级冒烟。

- **状态：** `BLOCKED`
- **依赖：** T110
- **估算：** 2.0 人日
- **产出：** 转换输出；DevTools日志/截图；真机触摸/音频/前后台/存储结果。
- **明确不做：** 缺工具或真机时不得写PASS。
- **验收：** 四级结果独立记录：Web/转换/DevTools/真机；失败可定位到层级。
- **验证：** 人工平台矩阵。
- **证据：** `artifacts/evals/T120/`
- **提交：** `T120: <imperative summary>`

### T130 · 建立Editor/Web/WeChat平台服务抽象。

- **状态：** `BACKLOG`
- **依赖：** T110
- **估算：** 1.0 人日
- **产出：** IPlatformService；存储/震动/生命周期/日志接口；Editor/Web Stub；微信实现壳。
- **明确不做：** 不接广告支付排行榜；Gameplay不直接调用WX静态API。
- **验收：** Gameplay程序集不依赖微信SDK；无SDK时Editor仍可运行；平台实现可替换。
- **验证：** PlatformServiceContractTests。
- **证据：** `artifacts/evals/T130/`
- **提交：** `T130: <imperative summary>`


## P2 配置系统

### T200 · 确认Excel工作簿、字段字典、ID规则和数据所有权。

- **状态：** `DONE`
- **依赖：** T040
- **估算：** 1.0 人日
- **产出：** GameConfig.xlsx；CONFIG_SCHEMA；枚举/字段字典；样例数据。
- **明确不做：** 不让Inspector成为第二数值库；运行时不读xlsx。
- **验收：** 玩家/手势/敌人/技能/关卡/Boss/文本/VFX均有表；外键关系明确。
- **验证：** Schema人工审查。
- **证据：** `artifacts/evals/T200/`
- **提交：** `T200: <imperative summary>`

### T210 · 实现独立.NET配置导出器：xlsx到稳定JSON。

- **状态：** `DONE`
- **依赖：** T200
- **估算：** 2.0 人日
- **产出：** Tools/ConfigExporter；export/validate命令；稳定排序和hash；原子写入。
- **明确不做：** Excel库不进入Unity Runtime；输出不含无意义随机时间戳。
- **验收：** 同一输入重复导出字节一致；错误返回非零；输出自校验后替换。
- **验证：** ExporterDeterminismTests；ExporterHeaderTests。
- **证据：** `artifacts/evals/T210/`
- **提交：** `T210: <imperative summary>`

### T220 · 实现结构、范围、枚举、唯一性、外键和跨表语义校验。

- **状态：** `DONE`
- **依赖：** T210
- **估算：** 2.0 人日
- **产出：** ConfigValidator；Sheet/Row/Field定位；错误码；坏配置样例。
- **明确不做：** 不允许半应用坏配置；不静默修正策划数据。
- **验收：** 重复ID/缺外键/负时间/Boss阈值乱序等全部失败；错误可定位单元格。
- **验证：** ConfigValidationTests。
- **证据：** `artifacts/evals/T220/`
- **提交：** `T220: <imperative summary>`

### T230 · 实现Unity Runtime配置加载、版本检查和只读索引。

- **状态：** `DONE`
- **依赖：** T220
- **估算：** 2.0 人日
- **产出：** GameplayConfigDocument DTO；GameplayConfigService；ID索引；启动摘要。
- **明确不做：** 热路径不反序列化；不使用反射驱动战斗。
- **验收：** 启动一次解析并建立只读字典；版本不兼容阻止进战斗；日志有来源/hash/数量。
- **验证：** RuntimeConfigLoadTests；InvalidConfigTests。
- **证据：** `artifacts/evals/T230/`
- **提交：** `T230: <imperative summary>`

### T240 · 建立assetKey到Unity对象的AssetRegistry，且不保存平衡值。

- **状态：** `DONE`
- **依赖：** T230
- **估算：** 1.0 人日
- **产出：** AssetRegistrySO；Prefab/Sprite/Audio/VFX映射；Editor校验器。
- **明确不做：** SO不复制HP/CD/伤害；配置不写GUID或路径。
- **验收：** 每个assetKey可校验；缺失/重复键构建失败；资源替换不改配置ID。
- **验证：** AssetRegistryValidationTests。
- **证据：** `artifacts/evals/T240/`
- **提交：** `T240: <imperative summary>`

### T250 · 把导出、校验、JSON diff和Unity配置测试接入一条命令。

- **状态：** `DONE`
- **依赖：** T240
- **估算：** 1.0 人日
- **产出：** verify-config脚本；生成JSON快照；CI说明。
- **明确不做：** 不允许只改Excel不提交JSON；不允许手改生成JSON。
- **验收：** 一键导出验证；生成物漂移可检测；全绿后才进入玩法任务。
- **验证：** ConfigPipelineE2E。
- **证据：** `artifacts/evals/T250/`
- **提交：** `T250: <imperative summary>`


## P3 手势战斗核心

### T300 · 实现统一指针输入、UI阻挡、Safe Area和参考像素坐标。

- **状态：** `DONE`
- **依赖：** T250, T030
- **估算：** 1.0 人日
- **产出：** IPointerInput；InputSystemPointerAdapter；ReferencePixelConverter；失焦取消。
- **明确不做：** 不依赖Screen.dpi；MVP不支持多指战斗。
- **验收：** 鼠标与触摸同接口；UI上起笔不攻击；前后台会取消当前笔迹。
- **验证：** PointerInputTests；PointerCancelPlayModeTests。
- **证据：** `artifacts/evals/T300/`
- **提交：** `T300: <imperative summary>`

### T310 · 实现笔迹采样、最小距离、最大点数和长度裁剪。

- **状态：** `DONE`
- **依赖：** T300
- **估算：** 1.0 人日
- **产出：** StrokeSampler纯C#；不可变StrokeData；配置阈值。
- **明确不做：** 不为每点创建GameObject；Update热路径不分配列表。
- **验收：** 短抖动过滤；超长笔迹精确截断；点数上限稳定。
- **验证：** StrokeSamplerBoundaryTests。
- **证据：** `artifacts/evals/T310/`
- **提交：** `T310: <imperative summary>`

### T320 · 实现RDP简化、重采样、长度、包围盒、面积、闭合和曲率。

- **状态：** `DONE`
- **依赖：** T310
- **估算：** 2.0 人日
- **产出：** StrokeGeometry纯C#；容差说明；退化输入处理。
- **明确不做：** 算法不藏在MonoBehaviour。
- **验收：** 直线/折线/弧/圆稳定；重复点和极短输入不崩溃；结果可回放。
- **验证：** StrokeGeometryTests。
- **证据：** `artifacts/evals/T320/`
- **提交：** `T320: <imperative summary>`

### T330 · 配置驱动识别横、竖、斜、弧、圆和蓄力笔势。

- **状态：** `DONE`
- **依赖：** T320
- **估算：** 2.0 人日
- **产出：** GestureClassifier；GestureMatchResult及置信度；规则表映射。
- **明确不做：** MVP不做机器学习；不要求像素级书法精度。
- **验收：** 角度/闭合/曲率均来自表；输入相同结果相同；误识别样例有回归。
- **验证：** GestureClassifierTests。
- **证据：** `artifacts/evals/T330/`
- **提交：** `T330: <imperative summary>`

### T340 · 实现低分配笔迹视觉、淡出和池化。

- **状态：** `DONE`
- **依赖：** T310
- **估算：** 1.5 人日
- **产出：** StrokeTrailView；LineRenderer或程序化Mesh；轨迹对象池。
- **明确不做：** 视觉组件不决定命中；不为每段实例化材质。
- **验收：** 快速连续划动无明显GC尖峰；刀/符轨迹可配置切换。
- **验证：** StrokeTrailPoolPlayModeTests。
- **证据：** `artifacts/evals/T340/`
- **提交：** `T340: <imperative summary>`

### T350 · 实现分段胶囊命中、顺序排序、同笔去重和弱点命中。

- **状态：** `DONE`
- **依赖：** T320, T340
- **估算：** 2.0 人日
- **产出：** StrokeHitResolver；IHittable；HitRecord；NonAlloc查询缓存。
- **明确不做：** 不动态生成大量Collider；默认同一目标同笔只伤一次。
- **验收：** 一笔多目标顺序正确；同目标不重复伤害；弱点与主体可区分。
- **验证：** StrokeHitResolverTests；MultiTargetHitPlayModeTests。
- **证据：** `artifacts/evals/T350/`
- **提交：** `T350: <imperative summary>`

### T360 · 实现伤害公式、方向奖励、连斩、评分和能量。

- **状态：** `DONE`
- **依赖：** T350, T230
- **估算：** 1.5 人日
- **产出：** DamageCalculator纯C#；ComboService；ScoreService；DamageContext。
- **明确不做：** 不在敌人脚本散落公式；不硬编码倍率。
- **验收：** 所有倍率来自表；弱点/方向/连斩可独立断言；浮点取整规则明确。
- **验证：** DamageFormulaTests；ComboScoreTests。
- **证据：** `artifacts/evals/T360/`
- **提交：** `T360: <imperative summary>`

### T370 · 实现可切断、不可切断和可反弹的敌方投射物。

- **状态：** `DONE`
- **依赖：** T350
- **估算：** 1.5 人日
- **产出：** ProjectileController；ProjectileHitTarget；切断/反弹规则。
- **明确不做：** 不依赖不可控物理力。
- **验收：** 三类规则均可配；反弹归属和伤害来源正确；回收状态完整。
- **验证：** ProjectileCutTests；ProjectileReflectPlayModeTests。
- **证据：** `artifacts/evals/T370/`
- **提交：** `T370: <imperative summary>`


## P4 玩家敌人技能

### T400 · 实现玩家HP、能量、刀/符架势、切换冷却和战斗事件。

- **状态：** `DONE`
- **依赖：** T360
- **估算：** 1.5 人日
- **产出：** PlayerCombatModel；PlayerCombatController；StanceService。
- **明确不做：** MVP不做自由移动；数值不放Inspector。
- **验收：** 架势影响轨迹/伤害/切弹；能量获取消耗可配；死亡只触发一次。
- **验证：** PlayerCombatTests；StanceSwitchPlayModeTests。
- **证据：** `artifacts/evals/T400/`
- **提交：** `T400: <imperative summary>`

### T410 · 实现数据驱动Skill到EffectGroup到有序Effect执行链。

- **状态：** `DONE`
- **依赖：** T400, T230
- **估算：** 3.0 人日
- **产出：** SkillService；IEffectExecutor；伤害/治疗/Buff/击退/清弹/慢动作等。
- **明确不做：** 不为每个技能写独立MonoBehaviour；不反射查执行器。
- **验收：** 新增由现有效果组成的技能只改表；顺序稳定；目标过滤可配。
- **验证：** SkillEffectPipelineTests；UltimateSkillPlayModeTests。
- **证据：** `artifacts/evals/T410/`
- **提交：** `T410: <imperative summary>`

### T420 · 实现通用敌人状态机、Damageable和Weakpoint。

- **状态：** `DONE`
- **依赖：** T360
- **估算：** 2.0 人日
- **产出：** EnemyController；EnemyStateMachine；Damageable；WeakpointController。
- **明确不做：** 不创建每怪空壳子类。
- **验收：** Spawn/Move/Windup/Attack/Recovery/Stun/Dead清晰；死亡/打断/回收幂等。
- **验证：** EnemyStateMachineTests。
- **证据：** `artifacts/evals/T420/`
- **提交：** `T420: <imperative summary>`

### T430 · 实现可组合移动、攻击、防御和支援策略注册表。

- **状态：** `DONE`
- **依赖：** T420, T370
- **估算：** 3.0 人日
- **产出：** MovementStrategyRegistry；AttackStrategyRegistry；DefenseRuleService；Telegraph。
- **明确不做：** 不引入NavMesh/A*；不把动画事件当唯一伤害真相。
- **验收：** 靠近/悬浮/俯冲/冲撞/投射物/护盾可复用；未知策略ID校验失败。
- **验证：** EnemyStrategyTests；AttackTelegraphPlayModeTests。
- **证据：** `artifacts/evals/T430/`
- **提交：** `T430: implement configured enemy strategies`

### T440 · 建立敌人、投射物、VFX和伤害数字对象池及完整重置。

- **状态：** `DONE`
- **依赖：** T420
- **估算：** 1.5 人日
- **产出：** ObjectPoolService；IPoolable；预热配置；泄漏检测。
- **明确不做：** 不只重置activeSelf；不让事件订阅跨回收残留。
- **验收：** 连续生成/击杀/清场/重开3次无旧状态；池不足策略可配。
- **验证：** PoolResetTests；RestartThreeTimesPlayModeTests。
- **证据：** `artifacts/evals/T440/`
- **提交：** `T440: implement configured object pools`

### T450 · 只用配置组合5种普通怪和1种精英怪。

- **状态：** `DONE`
- **依赖：** T430, T440
- **估算：** 2.0 人日
- **产出：** 符火鱼妖；轮车僵妖；石甲龟妖；骷髅幽魂；飞行符蝠；摄魂道傀。
- **明确不做：** 不为内容复制业务代码；不先追求正式动画。
- **验收：** 每怪有独立教学点与清晰前摇；改HP/速度/攻击无需改C#。
- **验证：** EnemyArchetypeConfigTests；EnemyGalleryPlayModeTests。
- **证据：** `artifacts/evals/T450/`
- **提交：** `T450: assemble configured enemy archetypes`

### T460 · 实现配置驱动Boss阶段、阈值、技能序列和切换。

- **状态：** `DONE`
- **依赖：** T410, T430
- **估算：** 3.0 人日
- **产出：** BossPhaseController；阶段条件/进入动作；镇墓玄甲王三阶段。
- **明确不做：** 不在Boss脚本硬编码百分比；切换不依赖动画长度猜测。
- **验收：** 阈值顺序校验；阶段可换攻击/速度/护甲/弱点；事件只触发一次。
- **验证：** BossPhaseTests；BossBattlePlayModeTests。
- **证据：** `artifacts/evals/T460/`
- **提交：** `T460: implement configured boss phases`


## P5 关卡完整单局

### T500 · 实现Level/Wave/Spawn时间轴和条件结束。

- **状态：** `DONE`
- **依赖：** T450
- **估算：** 2.0 人日
- **产出：** LevelRunner；WaveRunner；SpawnScheduler；归一化出生区域。
- **明确不做：** 不在场景手摆每波敌人；不让计时器跨过玩家必须完成的动作门。
- **验收：** 波次和刷怪完全来自表；AllDefeated/TimeElapsed/BossDefeated可用；暂停不推进。
- **验证：** SpawnTimelineTests；WaveRunnerPlayModeTests。
- **证据：** `artifacts/evals/T500/`
- **提交：** `T500: implement configured level timelines`

### T510 · 实现Countdown/Playing/UltimateDrawing/Paused/Victory/Defeat状态机。

- **状态：** `DONE`
- **依赖：** T500, T400
- **估算：** 1.5 人日
- **产出：** BattleFlowStateMachine；事件门；统一时间源。
- **明确不做：** 不以计时器替代玩家确认；不允许重复结算。
- **验收：** 终极必须收到有效笔势事件；暂停/失焦恢复一致；胜负互斥。
- **验证：** BattleFlowTests；NoAdvanceBeforePlayerActionTests。
- **证据：** `artifacts/evals/T510/`
- **提交：** `T510: implement deterministic battle flow`

### T520 · 完成幽菌古道教学关：普通斩、连斩、切弹、架势和终极。

- **状态：** `DONE`
- **依赖：** T510
- **估算：** 2.0 人日
- **产出：** lv_001_tutorial配置；约6波；教程步骤。
- **明确不做：** 不做复杂剧情；不强制精确书法。
- **验收：** 新玩家约3分钟理解核心；教程由事件触发而非固定秒数。
- **验证：** TutorialLevelE2EPlayModeTests；人工无提示试玩。
- **证据：** `artifacts/evals/T520/`
- **提交：** `T520: complete event-driven tutorial level`

### T530 · 完成混合怪物普通关，验证战术组合和难度曲线。

- **状态：** `DONE`
- **依赖：** T520
- **估算：** 2.0 人日
- **产出：** lv_002_cave配置；约8波；精英与危险目标组合。
- **明确不做：** 不新增代码型敌人。
- **验收：** 节奏只改表即可；核心机制都有发挥；不存在不可解组合。
- **验证：** NormalLevelE2EPlayModeTests。
- **证据：** `artifacts/evals/T530/`
- **提交：** `T530: complete configured mixed-enemy level`

### T540 · 完成Boss关和镇墓玄甲王三阶段战斗。

- **状态：** `DONE`
- **依赖：** T460, T530
- **估算：** 2.5 人日
- **产出：** lv_003_boss配置；阶段与处决流程；胜败回路。
- **明确不做：** 不加入第二Boss；不依赖正式过场。
- **验收：** 约4分钟可完成；阶段提示清晰；失败重试和胜利均稳定。
- **验证：** BossLevelE2EPlayModeTests。
- **证据：** `artifacts/evals/T540/`
- **提交：** `T540: complete configured boss level`

### T550 · 实现结算、星级/评分、解锁、重开和最小进度保存。

- **状态：** `DONE`
- **依赖：** T540
- **估算：** 2.0 人日
- **产出：** ResultService；ProgressSave v1；Restart/NextLevel；迁移接口。
- **明确不做：** 不做云存档；不做付费货币。
- **验收：** 重复结算幂等；坏存档可回退；连续重开3次无泄漏。
- **验证：** ResultTests；SaveMigrationTests；RestartThreeTimesPlayModeTests。
- **证据：** `artifacts/evals/T550/`
- **提交：** `T550: complete result and progress loop`


## P6 表现与资源

### T600 · 实现生命、能量、连斩、评分、架势、终极、暂停和结算UI。

- **状态：** `DONE`
- **依赖：** T510
- **估算：** 2.0 人日
- **产出：** BattleHUD；UI Presenter；按钮状态/冷却；无业务逻辑View。
- **明确不做：** UI不直接改战斗Model；UI文字不硬编码。
- **验收：** UI只订阅状态/事件；按钮状态完整；Safe Area内可用。
- **验证：** HudBindingPlayModeTests。
- **证据：** `artifacts/evals/T600/`
- **提交：** `T600: implement battle HUD and result UI`

### T610 · 建立中文TMP字体、fallback和字符覆盖检查。

- **状态：** `DONE`
- **依赖：** T600
- **估算：** 1.0 人日
- **产出：** 中文字体Asset；fallback设置；常用字符集清单。
- **明确不做：** 不打包不必要超大Atlas；不在交付包外发字体源文件。
- **验收：** 配置文本无方框/缺字/裁切；动态伤害数字正常。
- **验证：** LocalizationGlyphTests；PlayMode截图。
- **证据：** `artifacts/evals/T610/`
- **提交：** `T610: add Chinese TMP fallback coverage`

### T620 · 实现受击停顿、闪白、震屏、伤害数字、音效、震动和慢动作。

- **状态：** `DONE`
- **依赖：** T360, T440
- **估算：** 2.0 人日
- **产出：** CombatFeedbackService；VFX/Audio cue映射；反馈强度设置。
- **明确不做：** 反馈不改变伤害真相；不阻塞加载音频。
- **验收：** 不看Console也能理解命中/弱点/破甲/弹反；对象池化；震动可关闭。
- **验证：** FeedbackEventTests；人工感知验收。
- **证据：** `artifacts/evals/T620/`
- **提交：** `T620: <imperative summary>`

### T630 · 接入PSD解析出的背景、主角、怪物、UI和特效作为原型资源。

- **状态：** `DONE`
- **依赖：** T450, T600
- **估算：** 2.0 人日
- **产出：** Sprite导入规范；SpriteAtlas；Pivot/PPU/SortingLayer；来源记录。
- **明确不做：** 不把125MB PSD放进Runtime Assets；不把单张角色当骨骼拆件。
- **验收：** 只导出透明PNG；尺寸/压缩/命名统一；生成图素材完成授权核对。
- **验证：** AssetImportValidationTests；确定性1920×1080原型资产画廊；真机视觉冒烟因平台任务延期明确NOT RUN。
- **证据：** `artifacts/evals/T630/`
- **提交：** `T630: <imperative summary>`

### T640 · 适配横屏比例、刘海/圆角、安全区和触控遮挡。

- **状态：** `BACKLOG`
- **依赖：** T600, T120
- **估算：** 1.5 人日
- **产出：** SafeAreaFitter；背景裁切策略；左右手按钮镜像。
- **明确不做：** 不按单一设备绝对坐标布局。
- **验收：** 16:9/19.5:9/平板不遮挡关键内容；UI区与划动区冲突可测。
- **验证：** ResolutionLayoutPlayModeTests；多设备截图。
- **证据：** `artifacts/evals/T640/`
- **提交：** `T640: <imperative summary>`

### T650 · 完成事件驱动教程遮罩、手势示意和跳过/回看。

- **状态：** `DONE`
- **依赖：** T520, T600
- **估算：** 1.5 人日
- **产出：** TutorialDirector；配置化步骤；一次性标记。
- **明确不做：** 不靠固定延时推进关键步骤。
- **验收：** 完成目标动作才推进；重开/跳过不锁死；文案来自Texts表。
- **验证：** TutorialGateTests；TutorialSkipPlayModeTests。
- **证据：** `artifacts/evals/T650/`
- **提交：** `T650: add event-driven tutorial overlay`

### T660 · 建立生产可玩入口与Battle组合根。

- **状态：** `DONE`
- **依赖：** T540, T550, T630, T650
- **估算：** 3.0 人日
- **产出：** 主菜单开始按钮与配置关卡选择；跨场景启动意图；玩家、敌人、波次、战斗输入、HUD、教程、结算和导航的生产组合根。
- **明确不做：** 不在场景/Inspector复制玩法数值或文案；不把测试夹具当生产运行时；不实现T640多设备适配、T700回归矩阵或微信平台验收。
- **验收：** 从Bootstrap点击Play进入MainMenu；点击开始后可选择普通关或Boss关；选择后进入Battle并能通过真实划线输入造成伤害、推进波次、显示HUD/教程与结算；Restart创建全新会话，Main Menu返回正式入口。
- **验证：** T660 EditMode；Bootstrap→MainMenu→Battle生产路径PlayMode；普通关与Boss玩家路径；Unity Editor手动点击冒烟与1920×1080截图；全量EditMode/PlayMode。
- **当前评审：** 中央白板与松开后闪线问题已修复；专项StrokeSampling 10/10、StrokeTrail 5/5、T660 PlayMode 4/4及全量EditMode 198/198、PlayMode 50/50通过。2026-07-17用户确认视觉复测通过，T660转为DONE。
- **证据：** `artifacts/evals/T660/`
- **提交：** `T660: add production playable battle entry`


## P6 代码可读性

> 用户要求为`Assets/_Game/Scripts`全量脚本补充中文注释。为遵守“一次一个原子任务”，手写代码按模块顺序处理，生成文件只经导出器修改。所有批次只允许增加注释，不改变运行语义。

### T670 · 为Core与Platform脚本补齐中文注释。

- **状态：** `DONE`
- **依赖：** T660
- **产出：** Core/Platform中所有手写C#的类型、方法与主要逻辑中文注释。
- **明确不做：** 不修改运行语义、测试、配置或Unity资源。
- **验收：** 六个脚本的公开/内部类型和每个方法均有易懂中文注释，非显而易见分支与池租约生命周期有逻辑说明。
- **验证：** 静态注释覆盖审查；Core/ObjectPool相关EditMode；全量EditMode/PlayMode。
- **证据：** `artifacts/evals/T670/`
- **提交：** `T670: document core and platform scripts in Chinese`

### T671–T681 · 分模块补齐其余中文注释并审计。

- **状态：** T671–T681全部`DONE`
- **依赖：** 按T671→T681顺序串行，首任务依赖T670。
- **产出：** Config手写Runtime、Input、Combat、Actors、Skills、Levels、Presentation、Bootstrap、Editor、ConfigIds生成器/生成物，以及最终全量审计。
- **明确不做：** 不把注释批次变成功能重构；不手改受管生成文件。
- **验收：** 每个批次独立证据、回归和可回滚提交；T681最终审计覆盖`Assets/_Game/Scripts`全量C#。
- **证据：** `artifacts/evals/T671/`至`artifacts/evals/T681/`

| 任务 | 状态 | 依赖 | 原子范围 |
|---|---|---|---|
| T671 | DONE | T670 | Config手写Runtime，排除`Generated/ConfigIds.g.cs` |
| T672 | DONE | T671 | Input |
| T673 | DONE | T672 | Combat |
| T674 | DONE | T673 | Actors |
| T675 | DONE | T674 | Skills |
| T676 | DONE | T675 | Levels |
| T677 | DONE | T676 | Presentation |
| T678 | DONE | T677 | Bootstrap |
| T679 | DONE | T678 | Editor |
| T680 | DONE | T679 | ConfigExporter注释生成逻辑与重新生成`ConfigIds.g.cs` |
| T681 | DONE | T680 | `Assets/_Game/Scripts`全量覆盖审计与最终回归 |

### T690 · 将火鱼静态原型替换为九帧循环动画Prefab。

- **状态：** `DONE`
- **依赖：** T630, T660
- **估算：** 0.5 人日
- **产出：** 用户提供的3×3鱼妖图集、九帧循环AnimationClip、AnimatorController、`EnemyFireFish` Prefab，以及保持`enemy_fire_fish`稳定键的配置与Registry绑定。
- **明确不做：** 不改火鱼玩法数值、攻击判定或状态机；不接入主角或其他敌人动画；不手工编辑Unity YAML和生成配置。
- **验收：** 九帧按源JSON顺序循环；对象池实例使用Prefab并保留现有敌人组件补齐与回收语义；配置与Registry严格校验通过；无新增编译警告或错误。
- **验证：** 配置完整门；动画资源EditMode；火鱼对象池PlayMode；全量EditMode/PlayMode；Unity Editor玩家路径目视确认。
- **证据：** `artifacts/evals/T690/`
- **提交：** `T690: animate fire fish prototype`

### T691 · 仅放开Assets目录下Unity必需的meta跟踪。

- **状态：** `DONE`
- **依赖：** T690
- **估算：** 0.1 人日
- **产出：** `.gitignore`保留全局meta兜底，仅反向放开`Assets/**/*.meta`；补齐对应已跟踪资产遗漏的meta。
- **明确不做：** 不放开Library、Temp、工具缓存或其他目录的meta；不修改产品逻辑或Unity资源内容。
- **验收：** Assets下meta不再被忽略；Assets外meta仍被忽略；无成批历史遗漏或无主meta进入提交。
- **验证：** `git check-ignore`边界检查；未跟踪meta审计；暂存白名单检查。
- **证据：** `artifacts/evals/T691/`
- **提交：** `T691: track Unity asset metadata`

### T692 · 修复Lit角色在Actors层缺少2D全局光而显示全黑。

- **状态：** `DONE`
- **依赖：** T690
- **估算：** 0.2 人日
- **产出：** 三个运行场景的Global Light 2D覆盖全部项目Sorting Layer；可重复执行的场景修复工具与回归测试。
- **明确不做：** 不改火鱼图集、动画、Prefab、Registry、玩法配置或材质类型；不以切回Default层或Unlit材质掩盖场景灯光配置缺口。
- **验收：** `Actors`层被Bootstrap、MainMenu、Battle的Global Light 2D覆盖；火鱼继续使用`Actors`层和`Sprite-Lit-Default`材质；运行时不再呈现全黑剪影。
- **验证：** T692 EditMode；T692 PlayMode；全量EditMode/PlayMode；Unity场景运行目视确认。
- **证据：** `artifacts/evals/T692/`
- **提交：** `T692: fix 2D light sorting layer coverage`

### T693 · 固定Android包只允许横屏方向。

- **状态：** `DONE`
- **依赖：** T660
- **估算：** 0.2 人日
- **产出：** Android Player Settings仅允许左右横屏；方向回归测试。
- **明确不做：** 不修改场景、Prefab、Build Profile、微信方向配置或T640多比例安全区适配。
- **验收：** Android构建不再以竖屏启动；设备可在左右横屏之间自动旋转；已有用户ProjectSettings改动完整保留。
- **验证：** T693 EditMode；ProjectSettings静态差异审计。
- **证据：** `artifacts/evals/T693/`
- **提交：** `T693: force Android landscape orientation`

### T694 · 将主角静态原型替换为待机与攻击动画Prefab。

- **状态：** `DONE`
- **依赖：** T630, T660, T692
- **估算：** 0.8 人日
- **产出：** 用户提供的九帧待机与十二帧攻击图集、两个AnimationClip、共享AnimatorController、`PlayerMoyan` Prefab，以及保持`char_moyan_idle`稳定键的配置与Registry绑定。
- **明确不做：** 不改玩家HP、伤害、手势判定、技能、关卡或文案；动画事件不承担伤害真相；不接入其他角色动画；不手工编辑Unity YAML和生成配置。
- **验收：** 两组帧按源JSON自然顺序播放；待机循环、攻击单次播放后回待机；生产战斗入口实例化配置Prefab，有效普通笔势触发攻击表现；配置、Registry、图集和2D光照合同保持有效。
- **验证：** 素材批次预检；配置完整门；T694动画资源EditMode；生产入口攻击动画PlayMode；全量EditMode/PlayMode；真实相机目视确认。
- **证据：** `artifacts/evals/T694/`
- **提交：** `T694: animate player prototype`

### T695 · 将十一帧爆炸动画接入怪物死亡特效。

- **状态：** `DONE`
- **依赖：** T440, T620, T630, T660, T692
- **估算：** 0.8 人日
- **产出：** 用户提供的十一帧爆炸图集、非循环AnimationClip、AnimatorController、池化`vfx_enemy_death` Prefab，以及`VfxCues`、`FeedbackCues`、AssetManifest和Registry绑定。
- **明确不做：** 不改敌人HP、死亡判定、掉落、计分、波次或Boss结算；动画完成事件不承担死亡真相；不替换其他VFX；不手工编辑Unity YAML和生成配置。
- **验收：** 十一帧按源JSON自然顺序播放且末帧获得完整帧时长；生产战斗入口只在已接受的敌人死亡事件上播放一次；敌人本体回收后特效仍在死亡位置完成播放；池化复用从首帧重新开始；配置、Registry、图集和2D光照合同保持有效。
- **验证：** 素材批次预检；配置完整门；T695动画资源EditMode；死亡反馈池化PlayMode；全量EditMode/PlayMode；真实相机目视确认。
- **证据：** `artifacts/evals/T695/`
- **提交：** `T695: animate enemy death effect`

### T696 · 明确增量、按风险升级的快速收尾合同。

- **状态：** `DONE`
- **依赖：** T695
- **估算：** 0.1 人日
- **产出：** `AGENTS.md`快速收尾规则，明确一次验证边界、条件文档、合并证据、路径优先审计和显式暂存。
- **明确不做：** 不降低原子提交、用户改动保护、配置唯一真相源和Unity YAML作者工具约束；不修改产品代码、配置或Unity资源。
- **验收：** 常规任务收尾限定为一次文档补丁、一次批量审计、一次显式暂存和一次提交；只有异常路径、漂移、ProjectSettings变化或验证边界后再改产品产物时升级深审。
- **验证：** 文档差异与白名单路径审计；纯文档变更不运行Unity测试。
- **提交：** `T696: streamline task closeout contract`

### T697 · 修复生产参考空间中怪物死亡特效被错误缩小的问题。

- **状态：** `DONE`
- **依赖：** T695
- **估算：** 0.2 人日
- **产出：** `VfxPoolItem`按Sprite二维XY边界计算配置缩放；生产Battle相机死亡特效像素尺寸回归断言。
- **明确不做：** 不修改死亡判定、敌人回收、死亡动画资源、Prefab、Registry、配置表或其他反馈参数。
- **验收：** 怪物死亡时特效在真实Battle参考空间中保持配置尺寸，不再因父节点Z缩放缩小；既有死亡位置快照与池化复用语义保持不变。
- **验证：** T695 PlayMode；全量PlayMode；真实Battle相机目视确认。
- **证据：** `artifacts/evals/T697/`
- **提交：** `T697: fix production VFX scaling`

### T698 · 实现方案C青白闪电画笔特效并打通完整流程。

- **状态：** `DONE`
- **依赖：** T340, T630, T660
- **估算：** 1.0 人日
- **产出：** 权威配置中的画笔样式表与架势绑定；分层青白主轨迹、确定性稀疏电弧、池化复用；由Unity作者工具生成的`vfx_slash` Prefab；生产入口集成与自动化、目视证据。
- **明确不做：** 不修改笔迹采样、命中判定、伤害、技能、关卡或其他VFX；不把Prefab或Inspector变成第二数值库；不手工编辑Unity YAML。
- **验收：** 刀/符架势均从配置解析到方案C；外辉光、青白主体、白色核心与稀疏电弧共用同一命中路径并按配置宽度缩放；电弧生成可重复；完成后整体淡出并可安全复用；生产Battle入口从`VfxCues`和AssetRegistry取得Prefab；配置、Unity测试及真实相机目视检查通过。
- **验证：** 配置导出器测试与完整门；T698 EditMode/PlayMode；全量EditMode/PlayMode；真实Battle相机截图。
- **证据：** `artifacts/evals/T698/`
- **提交：** `T698: add lightning stroke trail`

### T699 · 修复生产战斗接触伤害与右侧出生推进。

- **状态：** `DONE`
- **依赖：** T420, T500, T660
- **估算：** 0.5 人日
- **产出：** 玩家和敌人身体碰撞体；配置驱动的接触伤害；按各自出生时刻推进的敌人移动时钟；生产入口回归测试。
- **明确不做：** 不修改敌人、攻击、关卡、波次或出生点数值；不实现投射物命中；不提前实施T700。
- **验收：** 敌人在屏幕右半区出生并持续向主角方向推进；晚出生敌人不会按关卡累计时间跳到路径中段；敌人未接触主角时攻击执行不扣血，身体接触后按`Enemies.contactDamage`扣血并沿用玩家受击无敌帧。
- **验证：** T699 EditMode/PlayMode；全量EditMode/PlayMode；真实Battle场景目视检查。
- **证据：** `artifacts/evals/T699/`
- **提交：** `T699: fix enemy contact damage and approach`

### T699A · 接入生产投射物命中、可见移动与画笔击落。

- **状态：** `DONE`
- **依赖：** T370, T440, T660, T699
- **估算：** 0.8 人日
- **产出：** 配置驱动的生产投射物生成、可见渲染、较慢弹道、碰撞扣血、画笔切断/反弹与池化回收。
- **明确不做：** 不修改敌人本体接触伤害、攻击配置/策略定义、关卡/波次/出生点、投射物美术绑定、场景、Prefab、Registry或ProjectSettings；不提前实施T700。
- **验收：** 远程攻击在攻击者位置生成可见弹体并向玩家飞行；速度与寿命来自权威配置且弹道可读、能覆盖右侧出生点到玩家的距离；敌方弹体只有命中玩家时才按`Projectiles.damage`扣血并沿用受击无敌帧；真实画笔路径可命中弹体并按既有配置切断或反弹，回收后不残留归属、碰撞或可见状态。
- **验证：** 配置导出器与漂移门；T699A EditMode/PlayMode；全量EditMode/PlayMode；真实Battle场景目视检查。
- **证据：** `artifacts/evals/T699A/`
- **提交：** `T699A: integrate production projectiles`

### T699B · 完善配置工作簿全部Sheet与字段的中文说明。

- **状态：** `DONE`
- **依赖：** T250, T699A
- **估算：** 0.8 人日
- **产出：** 31个Sheet的中文用途说明；30个数据Sheet第3行中文字段名；`FieldDictionary`全部280个业务字段的非占位中文语义说明；同源配置快照与覆盖测试。
- **明确不做：** 不改第4行英文API字段名、FieldDictionary列结构、Schema版本、DTO、玩法数值、ID、枚举、外键、场景、Prefab、Registry或ProjectSettings；不提前实施T700。
- **验收：** 每个Sheet均有中文用途说明；每个字段均可直接看到中文名称，并能在FieldDictionary查到包含用途/单位/边界或引用语义的中文说明；不存在“X表的Y字段”占位文案；导出表数、记录数与ID计数不变，配置门及Unity回归通过。
- **验证：** 工作簿结构/说明覆盖审计；31个Sheet渲染检查；配置导出器与漂移门；配置相关Unity测试；全量EditMode/PlayMode。
- **证据：** `artifacts/evals/T699B/`
- **提交：** `T699B: document workbook fields in Chinese`

### T699C · 将字段和枚举说明完善为可直接理解的业务语义。

- **状态：** `DONE`
- **依赖：** T699B
- **估算：** 0.8 人日
- **产出：** FieldDictionary全部280个字段的自包含业务说明；Enums全部98个枚举值的行为说明；25个枚举字段的逐值含义与当前运行时限制；同源配置快照和质量测试。
- **明确不做：** 不以说明字数作为质量标准；不修改字段形状、玩法数值、ID、枚举成员、外键、Schema、DTO、场景、Prefab、Registry或ProjectSettings；不提前实施T700。
- **验收：** 阅读字段说明即可知道其控制对象、触发时机、单位/边界、枚举取值效果和当前实现限制中的适用内容；不存在仅复述字段名或“X表的Y字段”式占位文案；导出表数、记录数和ID计数不变，配置门及相关Unity回归通过。
- **验证：** 31个Sheet结构与公式审计、工作簿渲染检查、说明覆盖测试、配置确定性/漂移门、ConfigPipeline EditMode/PlayMode。
- **证据：** `artifacts/evals/T699C/`
- **提交：** `T699C: clarify configuration business semantics`

### T699D · 为生产战斗补齐配置驱动的蓄力按住反馈。

- **状态：** `DONE`
- **依赖：** T330, T340, T660, T699C
- **估算：** 0.5 人日
- **产出：** 静止按住进度事件；触点青白环形蓄力反馈；从蓄力环到正常闪电笔迹的无缝切换；生产入口和生命周期回归。
- **明确不做：** 不改“先按住、再划动”的既有蓄力识别规则，不把纯长按抬手改成攻击；不新增Inspector数值、配置表、动画资源、Animator状态、Scene、Prefab或Registry；不提前实施T700。
- **验收：** 合法起笔后即在触点显示蓄力环，并按`StrokeRules.stroke_charged.chargeHoldSec`从空推进到满；环半径读取同规则`hitRadiusRefPx`，颜色/宽度读取当前架势的画笔样式；首个有效移动点出现后环消失并转为正常轨迹，抬手后继续由T330按最小长度与起笔停留判断Charged；取消、抬手和池化复用不残留环。
- **验证：** StrokeSampling EditMode；StrokeTrail与T660生产入口PlayMode；全量EditMode/PlayMode；640宽隔离批处理下既有投射物测试边界回归。
- **证据：** `artifacts/evals/T699D/`
- **提交：** `T699D: add charged stroke hold feedback`

### T699E · 将画笔单环蓄力反馈替换为A方案青白雷核特效。

- **状态：** `DONE`
- **依赖：** T698, T699D
- **估算：** 0.3 人日
- **产出：** 用户选定A方案参考图；白色雷核、青白中环与外环、八向径向电弧的分阶段蓄力表现；生产入口与池化复位回归。
- **明确不做：** 不修改Charged手势、命中半径、蓄力时间、伤害或其他玩法数值；不新增配置字段、贴图、粒子系统、Scene、Prefab、Registry或ProjectSettings；不提前实施T700。
- **验收：** 蓄力从中心雷核依次展开中环和外环，满蓄时显示八向向外收尖的电弧；颜色、宽度、视觉外圈与抖动继续消费现有画笔配置，规则命中半径保持不变；首个有效移动点后全部蓄力层清空并切换为正常闪电轨迹，池化复用无残留。
- **验证：** StrokeTrail与T660生产入口PlayMode；全量PlayMode；真实Battle相机截图。
- **证据：** `artifacts/evals/T699E/`
- **提交：** `T699E: replace charged stroke effect with thunder core`

### T699F · 将画笔蓄力雷核迁移到配置绑定的独立粒子Prefab。

- **状态：** `DONE`
- **依赖：** T699E
- **估算：** 0.5 人日
- **产出：** `vfx_stroke_charge`独立Prefab；三组ParticleSystem与独立环/径向电弧拓扑；`StrokeTrailStyles.chargeVfxAssetKey`配置绑定；预热实例化、切换和池化清理回归。
- **明确不做：** 不修改Charged手势、蓄力时间、命中半径、伤害、轨迹点或其他玩法数值；不新增第二套Inspector表现数值；不提前实施T700。
- **验收：** 生产蓄力只把位置、进度、当前画笔样式和规则半径转发给独立`StrokeChargeVfxView`；首个有效移动点后立即隐藏并清空粒子，切换到`vfx_slash`轨迹；更换样式表资源键或Registry同键Prefab即可替换特效，不改输入/命中代码。
- **验证：** ConfigExporter与生成物漂移门；Prefab/Registry EditMode；StrokeTrail与生产入口PlayMode；全量EditMode/PlayMode；真实Battle截图。
- **证据：** `artifacts/evals/T699F/`
- **提交：** `T699F: move charged stroke effect into particle prefab`


### T699G · 保留终极大招与蓄力，取消普通战斗的方向和形状门槛。

- **状态：** `DONE`
- **依赖：** T360, T410, T420, T510, T699D
- **估算：** 0.5 人日
- **产出：** 普通战斗统一为Any/Charged两类笔势语义；同源配置、生成物、测试和规则说明。
- **明确不做：** 不删除底层几何识别器；不修改终极大招Circle、普通蓄力Charged及其按住反馈、弱点位置/时间窗/倍率、护甲数值、架势、投射物、场景、Prefab或表现资源。
- **验收：** 普通横/竖/斜/弧/圆均统一为Any并使用Any命中规则；达到起笔停留阈值的有效长笔画仍识别为Charged并使用蓄力规则；石甲龟蓄力破甲和第二关蓄力教程保持；其余敌人防御与攻击打断不再要求方向或形状；非终极技能不再要求圆形；终极技能及对应教程仍要求Circle；弱点命中、窗口、倍率和打断能力保持不变。
- **验证：** 配置导出/漂移门；普通笔势与大招专项EditMode/PlayMode；全量EditMode/PlayMode；真实Bootstrap→Battle路径和Console检查。
- **证据：** `artifacts/evals/T699G/`
- **提交：** `T699G: remove normal gesture shape gates`


### T699H · 新增可扩展的三角形笔势识别，并触发全体怪物减速。

- **状态：** `DONE`
- **依赖：** T330, T410, T660, T699G
- **估算：** 0.8 人日
- **产出：** `Triangle`笔势类型和纯几何匹配器；`StrokeRules.onMatchSkillId -> Skills -> SkillEffects`配置化触发链；全体活动普通怪与Boss的减速接入；同源工作簿、Schema、生成物和自动化测试。
- **明确不做：** 不提前实现矩形、五角星等其他形状；不新增形状专属MonoBehaviour、Inspector数值、教学步骤、UI按钮或新美术资源；不改变终极`Circle`、蓄力`Charged`、普通伤害、护甲、弱点和投射物规则；不提前实施T700。
- **验收：** 玩家画出的近似闭合三角形满足配置长度、面积、闭合距离、边缘拟合误差和最小角度时识别为`Triangle`；圆形、矩形及未闭合折线不得误识别；命中规则只通过配置技能ID触发`AllEnemies`效果，场上普通怪和Boss均获得`buff_slow_30`；减速期间移动按配置倍率连续变慢，Buff结束后连续恢复，不发生位置跳变；以后新增形状可新增识别器和配置映射，不把具体效果写入几何算法。
- **验证：** ConfigExporter严格导出/漂移门；T699H EditMode 4/4与生产入口PlayMode 1/1；全量EditMode 223/223、PlayMode 62/62；Unity刷新编译与Console Error/Warning检查。
- **证据：** `artifacts/evals/T699H/`
- **提交：** `T699H: add triangle slow gesture`

### T699I · 为三角减速触发接入D方案水墨寒雾池化特效。

- **状态：** `DONE`
- **依赖：** T440, T630, T699H
- **估算：** 0.5 人日
- **产出：** 三张透明水墨寒雾PNG；`vfx_slow`专用Prefab与幂等Unity作者工具；组件型VFX生命周期合同；配置驱动的预热、跟随、播放和回收运行时；Registry/Prefab/生产入口自动化与真实相机截图。
- **明确不做：** 不修改`GameConfig.xlsx`中的减速倍率、Buff持续时间、VFX寿命、池容量、排序或稳定ID；不新增第二套Inspector数值；不改变三角识别、伤害、投射物、敌人攻击和关卡规则；不提前实施T700。
- **验收：** `fx_triangle_slow -> buff_slow_30 -> vfx_slow`继续作为唯一触发链；玩家在生产Battle画出有效三角后，每个活动敌人都出现三角水墨描边、底部寒雾、三处角点灵焰和符纸粒子，跟随目标且按`VfxCues.lifeSec=0.8`回池；Prefab不拥有Buff真相，三角世界尺寸保持在目标Sprite的0.7到1.8倍；T630重跑不会覆盖专用Prefab。
- **验证：** 配置只读导出/漂移门与ConfigExporter 64/64；全量EditMode 224/224；完整PlayMode中本任务生产路径1/1通过并生成1920×1080截图。完整PlayMode其余60项通过，旧T450对象引用断言1项顺序依赖失败，隔离复跑1/1通过，登记为BUG-0010并留给T700测试稳定性任务。
- **证据：** `artifacts/evals/T699I/`
- **提交：** `T699I: add ink slow status VFX`

### T699J · 为画笔三角区域接入C方案冰墨封阵池化特效。

- **状态：** `DONE`
- **依赖：** T440, T630, T699H, T699I
- **估算：** 0.5 人日
- **产出：** 新增配置绑定的三角区域VFX稳定键与池化Prefab；识别结果把同一组三角顶点交给表现层，绘制外三角、内三角、中心冰墨印与三个顶点墨印。
- **明确不做：** 不修改三角识别阈值、减速倍率、Buff持续时间、命中、伤害、敌人或关卡规则；不把区域特效参数写成第二套玩法数值；不提前实施T700。
- **验收：** 真实生产输入闭合三角后，全部敌人仍沿配置减速，同时在玩家刚画出的三角区域播放一次C方案冰墨封阵；资源可通过Prefab与配置稳定键独立替换，完成后无池泄漏。
- **验证：** 工作簿渲染/公式与配置导出门；专项及全量EditMode/PlayMode；真实Battle相机截图与三角顶点对齐断言。
- **证据：** `artifacts/evals/T699J/`
- **提交：** `T699J: add triangle slow field VFX`

### T699K · 导入主视觉02纯背景并以配置切换固定/横向移动模式。

- **状态：** `DONE`
- **依赖：** T630, T660
- **估算：** 0.8 人日
- **产出：** 导入用户PSD中独立“场景”图层的完整背景PNG；新增配置开关与速度，以原固定单图表现或三图块镜像连续横移表现当前关卡背景。
- **明确不做：** 不修改敌人/玩家移动、关卡时限、镜头、碰撞、输入、战斗数值或Scene；不把速度写进Inspector；不提前实施T700。
- **验收：** 配置开启时真实Battle使用新背景持续横向移动且无短时露底，关闭时仍使用原固定单图逻辑；图片、模式和速度均可改表替换，运行时无逐帧创建对象。
- **验证：** 工作簿渲染/公式与配置导出门；背景资源/Registry EditMode合同；固定和滚动生产PlayMode；真实Battle相机间隔截图；全量回归。
- **验证结果：** 31个Sheet渲染目检且公式错误0；ConfigExporter 64/64；T699K EditMode 3/3、生产PlayMode 1/1；最终全量EditMode 229/229、PlayMode 63/63。1920×1080 Metal前后帧确认背景位移且无露底。
- **证据：** `artifacts/evals/T699K/`
- **提交：** `T699K: add configurable scrolling battle background`

### T699L · 提高手绘弯曲边与首尾交叉三角形的识别成功率。

- **状态：** `DONE`
- **依赖：** T330, T699H, T699K
- **估算：** 0.5 人日
- **产出：** 保持配置闭合距离不变，在首尾附近真实相交时裁掉越界短尾；将三角边缘最大拟合容差由28调整为40参考像素，并补充生产采样链正例。
- **明确不做：** 不放宽开放路径的闭合距离；不修改三角减速、技能、伤害、敌人或关卡规则；不新增Inspector数值、Scene、Prefab、Registry或美术资源；不提前实施T700。
- **验收：** 用户示例中的首尾交叉和轻微弯曲三角形可识别；圆、方形和开放三边仍不误判；识别热路径不分配集合。
- **验证：** 31个Sheet渲染目检且公式错误0；ConfigExporter 64/64；T699L EditMode 3/3、GestureClassifier 21/21、最终全量EditMode 232/232。PlayMode完整运行60/63，3项仅因旧content版本日志快照失败，更新后定向3/3通过；T699H生产路径修正后隔离1/1通过。
- **证据：** `artifacts/evals/T699L/`
- **提交：** `T699L: improve hand-drawn triangle recognition`


### T699M · 重置教学加无尽两关玩法合同与任务图。

- **状态：** `DONE`
- **依赖：** T699L
- **估算：** 0.5 人日
- **产出：** 取消大招、三形状CD、方墙阻挡怪物/投射物、隐身幽灵、自动消失炸弹、确定性无尽导演及两关流程的权威玩法/范围/技术合同；T699N–T699T任务图。
- **明确不做：** 不修改工作簿、Schema、生成物、C#、Scene、Prefab、Registry、Packages或ProjectSettings；不提前实施T699N。
- **验收：** `GAME_DESIGN_MVP/MVP_SCOPE/TECH_SPEC/TASKS/PROGRESS/DECISIONS/project-index`对目标玩法无冲突；既有T699I–T699L身份保持；T700改为依赖T699T的BACKLOG；只有T699N为下一READY任务。
- **验证：** 文档交叉搜索；任务状态/依赖审计；Git白名单审计。
- **证据：** `artifacts/evals/T699M/`
- **提交：** `T699M: reset endless gesture gameplay contract`

### T699N · 移除大招、终极流程和旧第三关生产入口。

- **状态：** `DONE`
- **依赖：** T699M
- **估算：** 1.0 人日
- **产出：** 删除`UltimateDrawing`运行时分支、终极按钮/状态/教程/配置及第三关生产入口；建立教学/无尽两关目录迁移基线。
- **明确不做：** 不实现Square、普通Circle、场域、CD卡、隐身、炸弹或无尽随机导演；底层能量模型若仍有非终极消费者则暂保留且不显示终极语义。
- **验收：** Bootstrap→菜单→Battle不创建终极按钮或终极状态；Pause/Restart/Dispose无终极订阅；配置不存在终极技能与第三关入口；旧存档可显式迁移到两关目录且不伪造无尽纪录。
- **验证：** 31个Sheet结构/渲染复核且公式错误0；ConfigExporter 64/64；全量EditMode 227/227、PlayMode 59/59；T699N生产入口专项1/1；Console仅保留测试故意触发的schema 999拒绝与Test Runner保存结果提示。
- **证据：** `artifacts/evals/T699N/`
- **提交：** `T699N: remove ultimate and third level flow`

### T699O · 新增方形与普通圆形空间识别及持续场域基础。

- **状态：** `DONE`
- **依赖：** T699N
- **估算：** 2.0 人日
- **产出：** `Square`手绘匹配器；生产`Square/Triangle/Circle/Charged/Any`分类；不可变形状空间结果；配置化、池化的通用持续场域生命周期。
- **明确不做：** 不在本任务接入墙的敌人/投射物阻挡、圆形Tick伤害或生产CD UI；不要求标准正方形，不实现其他新形状。
- **验收：** 长方形/倾斜四边形正例通过，圆/三角/开放折线反例失败；Circle在普通战斗可识别；中心、边界、半径/顶点来自同一处理点集；场域替换、暂停、回收和重开无租约泄漏。
- **验证：** 32个Sheet结构/渲染复核且公式错误0；ConfigExporter 64/64；T699O EditMode 4/4、PlayMode 2/2；全量EditMode 231/231、PlayMode 61/61；Console Error/Warning为0。
- **证据：** `artifacts/evals/T699O/`
- **提交：** `T699O: add square gesture field foundation`

### T699P · 实现方墙阻挡怪物与敌方投射物。

- **状态：** `DONE`
- **依赖：** T699O
- **估算：** 1.5 人日
- **产出：** 配置化方墙持续时间、耐久和视觉；敌人边界阻挡/攻击；敌方投射物拦截、回池与墙耐久结算；玩家反弹投射物穿墙。
- **明确不做：** 不阻挡无实体全屏效果或直接伤害，不允许多墙并存，不在Inspector保存耐久/持续时间，不接入隐身/炸弹特殊交互。
- **验收：** 普通怪、精英和Boss不能穿墙；墙内目标不能穿出；五类敌方投射物跨墙后不伤玩家并精确回池；玩家归属反弹弹体穿墙；墙到期、击破、替换、暂停和重开无隐形碰撞或状态残留。
- **验证：** 32个Sheet结构/渲染复核且公式错误0；ConfigExporter 64/64；T699P EditMode 3/3、生产PlayMode 2/2；T699O回归EditMode 4/4、PlayMode 2/2；最终全量EditMode 234/234、PlayMode 63/63。真实Battle截图确认按手绘区域生成的青白半透明方墙位于玩家与右侧敌群之间；截图SHA-256为`da8da9ddfd7f959d54a13e4e23a5100ebb1997f1dcef665063a5c060ce1f571c`。
- **证据：** `artifacts/evals/T699P/`
- **提交：** `T699P: block enemies and projectiles with square wall`

### T699Q · 实现圆形持续伤害、三笔势独立CD及状态UI。

- **状态：** `DONE`
- **依赖：** T699P
- **估算：** 1.5 人日
- **产出：** 配置化圆形法阵Tick与目标查询；三角/方形/圆形独立CD；三张不可点击、不中断输入的只读CD状态卡；生产笔势技能映射。
- **明确不做：** 三种笔势不额外消耗能量；不允许多个同类场域并存；UI不拥有CD数值、不提供点击释放；不接入炸弹/幽灵特殊逻辑。
- **验收：** 新进入圆形区域的目标开始受伤、离开停止、暂停不Tick；效果成功才启动对应CD；CD中形状只保留普通轨迹伤害且不重置CD；三张卡分别显示就绪/剩余时间/拒绝/完成反馈并且UGUI射线不阻挡画笔。
- **验证：** Skill/Field/HUD EditMode；真实输入生产PlayMode；TMP字符与布局检查；全量回归和截图。
- **证据：** `artifacts/evals/T699Q/`
- **提交：** `T699Q: add circle field and gesture cooldown HUD`

### T699R · 实现隐身幽灵与自动消失炸弹怪。

- **状态：** `DONE`
- **依赖：** T699Q
- **估算：** 2.0 人日
- **产出：** 配置驱动幽灵显形/预警/隐身/显形状态；方墙/圆形/三角交互；不推进玩家、自然到期消失、受玩家伤害反噬的炸弹危险目标；危险优先笔迹结算。
- **明确不做：** 不新增连接线、破墙/分裂/吞符等后续怪物，不把自然消失计为击杀/奖励，不让炸弹产生接触伤害。
- **验收：** 隐身幽灵不可被直接轨迹选中但有位置提示，接近玩家前显形，碰墙或受法阵伤害显形；炸弹不向玩家推进、到期无伤消失，任何玩家伤害使其爆炸反噬；直接笔迹碰炸弹取消本笔普通伤害和形状效果；回池无透明度/时钟/危险标记残留。
- **验证：** 显隐与危险结算EditMode；墙/法阵/真实笔迹PlayMode；全量回归和可见性截图。
- **证据：** `artifacts/evals/T699R/`
- **提交：** `T699R: add stealth ghost and bomb hazard`

### T699S · 实现确定性无尽导演、难度阶段和无连线遭遇内容。

- **状态：** `DONE`
- **依赖：** T699R
- **估算：** 2.5 人日
- **产出：** `Levels.mode`；配置化难度阶段、威胁预算、遭遇模板/槽位/敌人池；固定种子无尽导演；基础队列、斜向、双路、V形、重甲带队、幽灵/炸弹/精英混入、休整和可选Boss压力模板。
- **明确不做：** 不实现怪物连接线、符链、连接组、顺序攻击或连线奖励；不逐只完全随机；不依赖无限HP/速度增长。
- **验收：** 同配置、种子和外部事实生成相同序列；活动上限、模板冷却、危险重复、反应时间、炸弹重叠和活动法阵占位门全部生效；难度随时间在数量/组合/间隔上可观察提升；至少10分钟模拟无死锁、无无解组合。
- **验证：** 导演纯规则EditMode、固定种子快照、配置语义门、10分钟模拟和生产PlayMode；全量回归。
- **验证结果：** ConfigExporter 64/64；T699S纯规则EditMode 3/3；最终全量EditMode 243/243、PlayMode 67/67。固定种子双模拟序列一致，10分钟模拟进入第四阶段且持续生成，活动数≤18、炸弹数≤1，并保持炸弹重叠/圆阵占位/反应窗口/危险连续模板违规均为0；生产第二关从Bootstrap入口运行Endless、暂停冻结导演、Restart创建新会话且不会自动Victory。37个Sheet结构与关键Sheet渲染目检、公式错误0，三份工作簿字节一致。
- **证据：** `artifacts/evals/T699S/`
- **提交：** `T699S: add deterministic endless encounter director`

### T699T · 重做教学、菜单、无尽结算、最佳纪录和生产玩家路径。

- **状态：** `DONE`
- **依赖：** T699S
- **估算：** 2.0 人日
- **产出：** 两关主菜单；教学重编排；无尽死亡结算；最佳时间/分数/阶段存档与旧档迁移；完整Bootstrap生产路径。
- **明确不做：** 不新增第四种笔势、连接线、局内三选一、排行榜、广告、内购、云存档或新Boss；T700及平台发布门保持后续独立任务。
- **验收：** Bootstrap→菜单→教学→解锁无尽→持续战斗→死亡结算→刷新纪录→重开/返回主菜单完整可玩；菜单无第三关/下一关/终极入口；教学覆盖普通、蓄力、三角CD、方墙挡幽灵/投射物、圆形法阵、炸弹避让和综合战斗；连续重开无会话/池泄漏。
- **验证：** 配置导出/漂移门；存档迁移EditMode；教学/无尽E2E PlayMode；全量回归；真实手绘试玩和结算截图。
- **验证结果：** 配置升级为schema 13/content `0.14.0-sample`并保持36表，最终两关稳定ID为`lv_001_tutorial/lv_002_endless`；教学重编为7步/7波/15怪，配置化覆盖普通、蓄力、三角减速、方墙挡幽灵/投射物、圆阵、炸弹自然消失和同笔三目标。v4存档只把旧`lv_002_cave`解锁迁移到无尽关，不把旧有限关成绩伪造成纪录；死亡结算分别刷新最佳时间、分数和阶段。ConfigExporter 64/64、最终全量EditMode 247/247、PlayMode 68/68及图形生产E2E 1/1通过；从Bootstrap走通教学解锁、真实方形手绘、无尽死亡结算、连续重开3次和菜单纪录回显，保留两张1920×1080截图。
- **证据：** `artifacts/evals/T699T/`
- **提交：** `T699T: ship tutorial and endless production flow`

### T699U · 为特殊形状教学显示对应画线示意。

- **状态：** `DONE`
- **依赖：** T699T
- **估算：** 0.5 人日
- **产出：** 教学遮罩内由当前`Tutorials.gestureType`驱动的Triangle/Square/Circle描线示意；步骤完成、跳过、回看关闭、重开与Dispose时正确清理。
- **明确不做：** 不修改笔势识别阈值、技能效果、CD、教程事件、关卡波次、文案、配置结构、Scene、Prefab或Registry；不提前实施T700。
- **验收：** 进入三角、方块、圆形教学步骤时，屏幕分别显示闭合三边、四边和圆形青白画线及方向箭头；不存在把三角/方块回退成横线的情况；非形状步骤保持既有示意；步骤隐藏后不残留图形。
- **验证：** 描线拓扑EditMode；Bootstrap生产教程PlayMode；三种形状1920×1080图形截图；全量回归。
- **验证结果：** `TutorialGestureGraphic`新增Triangle四点闭合路径和Square五点闭合路径，Circle沿既有25点闭合路径绘制；三种示意均复用青白线与末端方向箭头，并把参考空间缩放上限限制为320，避免覆盖顶部HUD和底部提示卡。专项EditMode 4/4、生产PlayMode 1/1、图形生产路径1/1、最终全量EditMode 251/251和PlayMode 69/69通过；三张1920×1080截图已目检，步骤完成后`GestureType=None`且无残留网格。配置未修改，导出器64/64与生成物漂移门通过。
- **证据：** `artifacts/evals/T699U/`
- **提交：** `T699U: show shape guides during tutorial`

### T699V · 修复Linear项目中SpriteAtlas错误关闭sRGB造成的全局画面洗灰。

- **状态：** `DONE`
- **依赖：** T630, T699U
- **估算：** 0.25 人日
- **产出：** 五类SpriteAtlas统一sRGB作者设置；现有图集定向修复入口；图集色彩空间回归断言。
- **明确不做：** 不修改源PNG、材质、Global Light、后处理、玩法配置、工作簿、Scene、Prefab或Registry；不提前实施T700。
- **验收：** Backgrounds、Characters、Enemies、UI、VFX五个图集均以sRGB采样；任何通用或专用作者工具重建图集后仍保持sRGB；Linear项目不再对源美术中间调执行额外提亮并降低饱和度。
- **验证：** T630 AssetImport EditMode；全量EditMode/PlayMode；真实Game View颜色对照。
- **验证结果：** 五个SpriteAtlas `.meta`均由`sRGB: 0`修复为`sRGB: 1`，通用T630及T690/T694/T695/T699K专用作者工具均显式写入`sRGB = true`；新增定向修复菜单并由Unity Editor重新导入全部五个图集。T630专项EditMode 5/5、全量EditMode 251/251、PlayMode 69/69通过。修复前战斗截图平均饱和度16.7%，修复后Game View非遮罩背景区域31.7%，已接近源PNG的32.8%；未修改配置与运行时玩法。
- **证据：** `artifacts/evals/T699V/`
- **提交：** `T699V: restore sprite atlas sRGB colors`

### T699W · 建立多指触控输入、手势纯规则和单指攻击仲裁。

- **状态：** `DONE`
- **依赖：** T699V
- **估算：** 1.0 人日
- **产出：** 同时发布全部合法触点的统一输入端口；配置对象注入式多指上/下划识别器；多指开始后取消并抑制同组普通笔迹。
- **明确不做：** 不修改工作簿、技能、场域几何、CD卡、教程、场景、Prefab或玩家可见文案；不让新识别结果在生产战斗中触发效果；不提前实施T699X或T700。
- **验收：** 输入处理器可并行维护多个Touch且仍禁止Mouse与Touch混合；两指/三指轨迹按手指数、方向、加入窗口、释放时间差、最小位移、角度和相邻指距识别；三指不会被拆成两指；第二指加入时当前普通笔迹只取消一次且整组结束前不会补发伤害笔迹；失焦、暂停、禁用、设备断开和系统取消可终止全部活动触点。
- **验证：** 多触点处理器、识别正反例、两/三指冲突、单指仲裁专项EditMode；全量EditMode；编译无新增警告。
- **验证结果：** 当前Unity Editor内专项`MultiTouchGesture` EditMode 5/5、全量EditMode 257/257通过；并发Touch、精确手指数、方向/时序/距离/角度/指距/交叉反例、第二指普通笔迹取消与整组抑制均覆盖。工作簿、生成配置、技能、场域、HUD、教程、Scene、Prefab和Registry均未修改，新多指结果尚未接入生产效果。
- **证据：** `artifacts/evals/T699W/`
- **提交：** `T699W: add multi-touch gesture input foundation`

### T699X · 配置并接入三种多指技能效果。

- **状态：** `DONE`
- **依赖：** T699W
- **估算：** 1.5 人日
- **产出：** 权威工作簿多指规则与运行时DTO；两指下划防御幕、三指下划全体减速、两指上划持续伤害带生产接线；旧形状不再触发特殊技能。
- **明确不做：** 不改冷却UI布局和教程表现；不新增第四种多指手势；不修改敌人、炸弹或无尽导演规则。
- **验收：** 三种手势只通过配置映射现有稳定技能ID；防御幕阻挡敌人与敌方投射物；减速影响当前及持续期间进入的敌人；伤害带按配置Tick伤害；无效多指轨迹、冷却拒绝和炸弹优先级不产生场域。
- **验证：** 配置导出/漂移门；场域纯规则EditMode；Bootstrap生产手势PlayMode；全量回归。
- **验证结果：** 新增权威`MultiTouchGestures`表并固定`2/Down -> skill_square_wall`、`3/Down -> skill_triangle_slow`、`2/Up -> skill_circle_field`，加入/释放窗口、最小位移、横移、方向角和指距阈值均来自配置；旧Triangle/Square/Circle的`onMatchSkillId`已清空，生产单指分类仅保留Charged/Any。防御和伤害使用本次多指轨迹包围带，方墙继续阻挡敌人与敌方投射物；三指减速除当前敌人外，还在2秒Gameplay窗口内把同一配置Buff剩余时长应用给新出生敌人。配置升级为schema 14/content `0.15.0-sample`，37个数据表907条、FieldDictionary 374条、Enums 119条、35组389个ID常量，content hash为`05b88d62...75c2ce`；三份38-Sheet工作簿158,206字节且SHA-256均为`22fc8024...19f89`，全Sheet渲染目检与公式扫描0错误。配置漂移门和ConfigExporter 64/64、专项EditMode 3/3、Bootstrap生产PlayMode 1/1、最终全量EditMode 260/260和PlayMode 70/70通过。
- **证据：** `artifacts/evals/T699X/`
- **提交：** `T699X: connect configured multi-touch skills`

### T699X1 · 将减速输入替换为双指向内合拢。

- **状态：** `DONE`
- **依赖：** T699X
- **估算：** 0.5 人日
- **目标：** 规避安卓手机常见三指下滑截图快捷方式与游戏减速操作冲突，同时保留既有全体减速、独立CD和生产效果闭环。
- **产出：** schema 15/content `0.16.0-sample`权威`2/PinchIn`配置签名；纯C#双指合拢识别、实际轨迹三角表现和生产减速接线；旧三指手势ID、生成常量与回退路径移除。
- **明确不做：** 不修改减速倍率、持续时间或CD，不改方墙和持续伤害效果，不改HUD布局、教程表现、玩家可见文案、Scene、Prefab、Registry、敌人、关卡或无尽导演。
- **验收：** 两指同步向共同起始中点合拢且满足配置总收缩、每指向心、中心漂移、偏轴、角度和指距时触发全体减速；平行、短距、单边、整体偏移、三指或更多触点均拒绝且不回退普通攻击；当前敌人和效果窗口内新出生敌人继续取得同一配置Buff剩余时长。
- **验证结果：** 三份38-Sheet工作簿均为158,317字节且SHA-256为`36624f46...027aef`，schema 15/content `0.16.0-sample`、37表908条、FieldDictionary 374条、Enums 120条、35组389个ID常量，content hash `065c3ba2...ada4f`；全Sheet渲染目检和公式扫描0错误。配置漂移门与ConfigExporter 64/64、专项EditMode 9/9、专项PlayMode 2/2、全量EditMode 261/261和PlayMode 70/70通过。全量发现的T699Q自动/手动时钟混用竞态已改为从手势开始手动推进，定向1/1及最终全量通过；未修改产品场景与资源。
- **证据：** `artifacts/evals/T699X1/`
- **提交：** `T699X1: replace slow gesture with pinch-in`

### T699X2 · 双指竖滑显示单轨迹并把下滑轨迹作为墙体。

- **状态：** `DONE`
- **依赖：** T699X1
- **估算：** 0.5 人日
- **目标：** 两指上划和下划都只显示一条与操作一致的轨迹；防御墙不再由两根手指的包围范围生成矩形，而直接使用玩家画出的轨迹。
- **产出：** 受现有普通笔迹采样配置约束的双指中点实时轨迹；带不可变代表路径的多指匹配结果；支持开放/闭合拓扑的`GestureSpatialResult`；按开放折线渲染和连续碰撞的生产方墙。
- **明确不做：** 不修改多指识别阈值、工作簿、技能ID、CD、减速/伤害数值、持续伤害带范围、HUD、教程、Scene、Prefab、Registry、敌人、关卡或无尽导演。
- **验收：** 双指上/下滑时只建立一条中点轨迹且松手后按原画笔样式淡出；下滑成功后墙的可见点集与阻挡点集完全相同、首尾不闭合、不显示矩形填充；敌人和敌方投射物仍被实际轨迹阻挡，玩家归属投射物仍穿过；PinchIn不显示竖滑轨迹。
- **验证结果：** 配置保持schema 15/content `0.16.0-sample`及hash `065c3ba2...ada4f`不变。专项EditMode 10/10、专项PlayMode 3/3、幽灵实际轨迹墙复核1/1、教学长流程隔离复核1/1、最终全量EditMode 262/262和PlayMode 70/70通过；Unity刷新编译与Console Error/Warning为0。首次无程序集筛选的全量EditMode及两次域重载后的PlayMode初始化任务均在0用例时超时，不计入产品结论；有效程序集筛选运行完整执行并全绿。
- **证据：** `artifacts/evals/T699X2/`
- **提交：** `T699X2: make swipe trace the defense wall`

### T699Y · 将特殊手势冷却UI与教学示意改为多指方向语义。

- **状态：** `DONE`
- **依赖：** T699X2
- **估算：** 1.0 人日
- **产出：** `2↓防御/双指合拢减速/2↑持续伤害`冷却状态卡；双指光点、合拢/上下方向箭头教学；旧三角/方块/圆形玩家可见语义清理。
- **明确不做：** 不改技能效果/CD；不新增按钮施法、排行榜或新美术资源。根据本次手机复测反馈，将自然合拢/弯曲下滑容差和同帧触摸遗漏修复纳入此任务。
- **验收：** 三张卡按各自技能CD显示可用/冷却；教学准确显示手指数与方向并只由真实多指事件推进；步骤完成、跳过、回看关闭、重开和Dispose均无示意残留；生产界面不再要求绘制三角、方块或圆形。
- **验证：** HUD与教学纯规则EditMode；Bootstrap教学PlayMode；三种1920×1080截图；全量回归。
- **验证结果：** ConfigExporter 64/64、最终EditMode 270/270、PlayMode 71/71；三种真实Touch教学及截图通过，Bootstrap→MainMenu正常且产品Console Error/Warning为0。schema 15/content `0.17.0-sample`，hash `2dbfdde8...c3917`；手机未连接，APK触感待重新打包后复测，不计为真机PASS。
- **证据：** `artifacts/evals/T699Y/`
- **提交：** `T699Y: teach multi-touch skill gestures`


### T699Z1 · 实时刀斩、短促刀光与分层命中反馈。

- **状态：** `DONE`
- **依赖：** T699Y
- **产出：** 受多指加入窗口保护的增量命中/整笔去重、刀架势独立轨迹配置、实际命中节奏驱动的音色和轻重反馈。
- **验收：** 仲裁确认后抬手前伤害生效，抬手不重算；双指手势不误伤；蓄力/炸弹/幽灵/投射物及暂停重开回归；刀光跟手、短促消退，顿帧不阻塞采样；配置与全量 Unity 测试通过。
- **明确不做：** 笔的留墨伤害、新角色/VFX动画、实体切片和 T700。原音频全部静音，故本任务补齐4个原创合成短音效并只替换4个既有Registry引用。
- **验证结果：** ConfigExporter 67/67与只读漂移门、最终EditMode 279/279、PlayMode全量74/75加旧hash快照修正后定向1/1通过；真实Touch覆盖抬手前命中、回划/抬手去重、双指取消、短划、暂停及长度上限提前完成的仲裁。刀光按配置保留280参考像素尾段并在停手/抬手后0.14秒淡出；4个实际PCM资源通过非静音、峰值、首尾与引用校验。Bootstrap→MainMenu正常、产品Console Error/Warning为0。schema 15/content `0.18.0-sample`，37表921条、35组402个ID。手机无连接，未打包APK或宣称真机手感PASS。
- **证据：** `artifacts/evals/T699Z1/closeout.md`
- **提交：** `T699Z1: add responsive blade combat feedback`

### T699Z2 · 连续涂鸦与留墨伤害。

- **状态：** `DONE`
- **依赖：** T699Z1
- **产出：** 跟手平滑笔迹、按段寿命渐隐的留墨、配置化低频接触伤害及叠加上限。
- **验收：** 长时间绘画不中断，后来接触留墨的敌人受伤；不每帧扣血、不反复强震屏；炸弹及双指伤害带交互明确；生命周期和性能上限可验证。
- **明确不做：** 改变三种双指技能或新增关卡内容。
- **验证结果：** 连续笔越过旧长度/点数限制不中断；按段3秒渐隐、默认0.5秒/8点/1层及384段容量，全部来自配置。保留直接蓄力/弱点/切弹，同笔直击去重，留墨不重复连斩/能量/评分或强顿挫；暂停冻结、切刀保留、离场清空。新生炸弹排除出生前旧墨，新墨反噬一次并消费来源笔。ConfigExporter 70/70及只读漂移门、全量EditMode 288/288通过；PlayMode全量77/79，旧透明度断言与测试抬手等待修正后相关两组10/10复核，覆盖全部79项。真实截图目检、Bootstrap→MainMenu冒烟与Console Error/Warning 0；无APK/Android真机手感结论。
- **证据：** `artifacts/evals/T699Z2/closeout.md`
- **提交：** `T699Z2: add flowing persistent ink strokes`

## P7 质量发布

### T699AA1 · 修复出生槽位与移动路径衔接。

- **状态：** `DONE`
- **依赖：** T699Z2
- **产出：** 每次出生的参考坐标进入移动实例；首次采样不回跳；不复用上次租约路径；教学与无尽共用生产装配。
- **明确不做：** 不调尺寸、血量、速度、振幅、模板、阶段、技能；完整队伍路线与预警属于T699AA3。
- **验收：** 不同出生点和槽位在首帧/后续移动中生效；非循环路径仍抵达配置终点，循环路径保留相对形态；出生年龄、减速、墙、静止炸弹和回池复用无回归。
- **验证：** 纯规则EditMode、生产PlayMode及接触/墙/隐身/减速关联回归；无需APK主观手感结论。
- **结果：** 全量EditMode297/297（新增9）；关联生产PlayMode28/28（新增2），包含刀笔、多指、教程/无尽和生命周期回归；Console错误/警告0。非循环槽位平滑趋向原配置终点，循环范围平移；完整队伍保形/入场预警/Boss阶段仍属后续任务。工作簿与平衡值未变，无APK手感结论。
- **证据：** `artifacts/evals/T699AA1/closeout.md`
- **提交：** `T699AA1: preserve enemy spawn positions in movement`

### T699AA2 · 统一主体尺寸与碰撞边界。

- **状态：** `DONE`；依赖T699AA1。
- **结果：** Enemies新增6个主体尺寸/区域/接触比例字段与中文业务说明。首帧主体决定等比缩放，动画与池复用不重算；主体命中框与内缩接触盒分离，弱点保持参考像素半径，墙/墨/伤害带使用主体中心。炸弹CircleCollider与现有红圈共用半径，反弹弹体使用精确Collider距离而非AABB角落。
- **验证：** ConfigExporter72/72及只读漂移门、全量EditMode310/310；PlayMode完成83项、6项旧配置日志快照失败，修正测试后4/4与ConfigPipeline3/3复核通过。新增真实资源尺寸/接触测试2/2、实际截图目检、Bootstrap冒烟通过，冒烟Console错误/警告0。未构建APK，不宣称Android舒适度通过。
- **证据：** `artifacts/evals/T699AA2/closeout.md`。
- **提交：** `T699AA2: normalize enemy body size and collision bounds`。

### T699AA3 · 队伍路线、画外入场与实际反应窗口。

- **状态：** `DONE`；依赖T699AA2。
- **产出：** 纯C#队伍路线与实例时钟，Straight/Arc/Charge；主体从安全区右侧画外进入，保形后近战连续接近，远程停留后退场。突进准备显示配置化方向箭头；墙拒绝位移不提交路线时间，Buff/暂停不补跑。主体/玩家边界和加速路径约束接触窗口，发射前后都检查可见/退场/暂停门，弹体从实际主体中心发射。
- **配置：** EncounterTemplates新增7字段、Global新增7项；schema17/content0.21.0-sample，37表953条、387条业务字段说明、123枚举、35组418个ID。HP/伤害/CD、阶段曲线、权重与槽位间距未调；炸弹静止与禁用Boss路径保持独立。
- **验证：** ConfigExporter75/75与三生成物漂移门；全量EditMode320/320。PlayMode完成86项，2项旧反射参数测试失败；适配后关联11项中10项通过，剩余旧画外出生等待条件修正后墙组2/2通过，覆盖原失败项。新增生产路线3项、截图目检、Bootstrap冒烟及Console错误/警告0；不宣称单次全量86/86或Android真机通过。
- **证据：** `artifacts/evals/T699AA3/closeout.md`。
- **提交：** `T699AA3: add shared encounter routes and visible reaction windows`。

### T699AA4 · 90秒刀笔遭遇样板与基准击杀成本。

- **状态：** `DONE`；依赖T699AA3。
- **实现：** 工作簿配置0/14/30/48/67/90秒六个固定开场，沿用预算、危险与占位安全检查；不安全则延后，不跳过。完成后恢复原随机导演，不结束无尽。按真实伤害链校准脆皮一刀、中型两刀、护甲破甲收割与精英三刀。
- **验证：** ConfigExporter78/78与三生成物漂移门、全量EditMode329/329。PlayMode全量89项中80通过，9项旧假设失败；适配后关联22项中20通过，最后相关5/5通过，覆盖原失败项。生产输入一刀多杀、后来触墨、炸弹绕划截图及Bootstrap冒烟通过；不宣称单次89/89或Android手感通过。
- **证据：** `artifacts/evals/T699AA4/closeout.md`。
- **提交：** `T699AA4: add opening encounters and baseline kill costs`。

### T699AA5–T699AA6 · 无尽体验后续原子任务。

- **状态：** T699AA5为`READY`，T699AA6为`BACKLOG`；按总表串行依赖。本次不继续下一任务。
- **详细范围与验收：** `docs/ENDLESS_EXPERIENCE_PLAN.md`。参考数值是首轮调试假设，不是已导出的配置或真机结论。

### T700 · 补齐纯规则EditMode回归矩阵。

- **状态：** `BACKLOG`
- **依赖：** T699AA6
- **估算：** 2.0 人日
- **产出：** 新手势/场域/伤害/配置/技能/状态机/危险怪/无尽导演测试。
- **明确不做：** 纯算法不使用场景测试。
- **验收：** 新玩法边界、无效输入、重复事件、固定种子和BUG-0010/0011顺序依赖覆盖；测试无顺序依赖。
- **验证：** 全量EditMode。
- **证据：** `artifacts/evals/T700/`
- **提交：** `T700: <imperative summary>`

### T710 · 补齐Unity集成、完整单局、暂停、重开和生命周期PlayMode测试。

- **状态：** `BACKLOG`
- **依赖：** T699T, T700
- **估算：** 3.0 人日
- **产出：** 专项与E2E测试；按玩家意图命名的测试helper。
- **明确不做：** 不直接篡改内部状态伪造玩家动作。
- **验收：** 教学到无尽死亡结算核心路径可自动跑完；动作前不会错误推进；重开3次通过。
- **验证：** 全量PlayMode。
- **证据：** `artifacts/evals/T710/`
- **提交：** `T710: <imperative summary>`

### T720 · 审计所有玩法数值、内容和文案是否来自配置表。

- **状态：** `BACKLOG`
- **依赖：** T710, T250
- **估算：** 1.0 人日
- **产出：** ConfigCoverageReport；硬编码扫描规则；例外白名单。
- **明确不做：** 不把引擎常量误判策划数值；不保留Inspector双真相。
- **验收：** 敌人/技能/关卡改动无需改C#；所有例外有Decision记录。
- **验证：** rg静态扫描；配置覆盖测试。
- **证据：** `artifacts/evals/T720/`
- **提交：** `T720: <imperative summary>`

### T730 · 在目标低端机收敛CPU、GC、内存、DrawCall、纹理和包体。

- **状态：** `BACKLOG`
- **依赖：** T710, T630
- **估算：** 3.0 人日
- **产出：** Profiler记录；质量档；图集/音频/纹理优化；预算报告。
- **明确不做：** 不只看Editor Profiler；不牺牲到不可读画质。
- **验收：** 目标60fps且不持续低于30fps；热路径GC约0；内存与包体在项目预算。
- **验证：** 设备性能场景；10分钟压力。
- **证据：** `artifacts/evals/T730/`
- **提交：** `T730: <imperative summary>`

### T740 · 自动化配置验证、Unity测试、Web构建和证据归档。

- **状态：** `BACKLOG`
- **依赖：** T730
- **估算：** 2.0 人日
- **产出：** verify-all脚本；测试XML/构建日志/体积摘要；版本号注入。
- **明确不做：** 日志不泄露AppSecret；长构建不放在最小反馈环前。
- **验收：** 一条命令产出可审查结果；失败层级清晰；构建可复现。
- **验证：** 本地/CI流水线冒烟。
- **证据：** `artifacts/evals/T740/`
- **提交：** `T740: <imperative summary>`

### T750 · 生成微信小游戏发布候选并完成四级平台验收。

- **状态：** `BACKLOG`
- **依赖：** T740, T120
- **估算：** 2.0 人日
- **产出：** RC构建；转换日志；DevTools结果；真机矩阵；已知问题。
- **明确不做：** 任一未执行层不得PASS；不使用未固定SDK。
- **验收：** 教学关与无尽关/前后台/音频/存档/触摸/异常重启真机通过；阻断问题为0。
- **验证：** 人工RC清单。
- **证据：** `artifacts/evals/T750/`
- **提交：** `T750: <imperative summary>`

### T760 · 完成发布资料、版本冻结、回滚方案和最终证据索引。

- **状态：** `BACKLOG`
- **依赖：** T750
- **估算：** 1.0 人日
- **产出：** RELEASE_CHECKLIST；代码/配置/SDK/Unity追溯；回滚说明；风险接受记录。
- **明确不做：** 冻结后不顺手加功能。
- **验收：** 发布包可完整追溯；所有KNOWN ISSUE有明确处理决定。
- **验证：** 独立验收。
- **证据：** `artifacts/evals/T760/`
- **提交：** `T760: <imperative summary>`

## 状态推进规则

1. 只选择依赖全部为 `DONE` 的第一个 `READY` 任务。
2. 开始前记录 `git status --short --branch` 并写预计改动白名单。
3. 完成后依次执行专项测试、真实玩家路径、Console检查和diff审查。
4. 通过后写 `verification.md`、提交当前任务文件、把下一任务改为READY，然后停止。
5. 缺Unity Editor、微信开发者工具或真机时，相关结论必须是 `BLOCKED` 或 `KNOWN ISSUE`。

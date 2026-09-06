# T699Y 收尾记录

## 起始状态与白名单

- 2026-09-07，`main`，HEAD `a22580159e83a08349845857d95258d43dffa9a8`，Git 工作区干净，无需保留既有用户改动。
- 选择第一个依赖完成的 READY 任务 T699Y。用户同时报告 APK 双指下滑不出墙，本任务允许修复实际触摸采集缺陷，不调整识别阈值和技能效果。
- 预计白名单：`Assets/_Game/Scripts/Input/InputSystemPointerAdapter.cs`；`Assets/_Game/Scripts/Levels/TutorialFlow.cs`；`Assets/_Game/Scripts/Presentation/{TutorialDirector.cs,TutorialOverlayView.cs,GestureCooldownShapeGraphic.cs,GestureCooldownHudRuntime.cs}`；`Assets/_Game/Scripts/Bootstrap/BattleCompositionRoot.cs`；对应 EditMode/PlayMode 的 T300、T520、T699Q、T699T、T699U、T699X、T699Y 测试及 Unity 生成的新增 .meta；`Design/Config/GameConfig.xlsx`、`config/一笔镇妖_游戏配置表模板.xlsx`、导出器生成的 JSON/hash/ConfigIds；`docs/{TASKS,PROGRESS,DECISIONS,BUGS,TECH_SPEC,CONFIG_SCHEMA,CONFIG_PIPELINE,GAME_DESIGN_MVP,MVP_SCOPE}.md`、`project-index.yaml`；本目录证据。
- 不修改场景、Prefab、Registry、Packages 或 ProjectSettings；测试自行生成的无关资源变化需恢复到基线。
- 白名单补充（用户追报与依赖排查后、修改前确认）：`Input/MultiTouchGestureRecognizer.cs`；配置版本/hash/计数断言对应的 `Tools/ConfigExporter/Tests/{ExporterDeterminismTests,ConfigPipelineE2ETests,ExporterCliTests}.cs` 与 Unity 测试 T230/T240/T250/T600/T610/T620/T650/T699K；新文案缺字所需 `Assets/_Game/Art/UI/Fonts/OneStrokeDemonUI-Regular.ttf`、`OneStrokeDemonUI.charset.txt` 和两份 TMP SDF 字体资源（只由既有 Unity 字体作者工具生成）、必要的 TMP Settings 引用更新。识别参数调整与合拢几何修复纳入本任务，不改变技能效果/CD。

## 实现与最终白名单补充

- 除上列路径，配置发布依赖增加`GameplayConfigCompatibility.cs`、`config/examples/gameplay_config.sample.json`；字体来源文档`FONT_SOURCE.md`；T610字体hash/计数断言。所有资产写入通过既有作者工具；字体.meta恢复旧GUID，随后用Unity API恢复primary/fallback引用。
- 弯曲下滑和三种轴向紧合拢的4个回归用例在旧配置/算法下全部红测；同帧Touch Begin+Move复现缺少Began。修复后再执行最终回归。
- 双指合拢按初始指间轴判断，终点可接近、每指不必等距移动；调整配置内时间/位移/指距容差。保留精确两指、足够总收缩、双指都向内、拒绝交叉和普通伤害回退。
- 教学完成语义从配置旧技能身份映射为真实多指；仅显示两触点箭头。三个技能独立CD与效果不变，防御继续沿唯一实际中点轨迹。三步专项用实际Touch推进，墙教学先等屏外幽灵进入可触摸区域，不伪造墙阻挡事件。
- 工作簿经Artifact Tool编辑并由正式导出器生成Runtime、审查样例和ID；新名称进入原生TextsTable。38表无无关公式/列宽/合并/验证/冻结/图形结构变化，仅TextsTable扩展A4:D72→A4:D75；变更视图渲染及公式扫描通过。
- 字体新增21码点（361总数，96 Latin + 265 fallback），源子集142,764字节，静态512/1024 Atlas预算保持，许可证/上游源未变。

## 冻结验证边界与结果

最后的产品变更为CD图标中心对齐、误触拒绝回归及Texts原生表扩展；此后没有修改运行时代码、配置数值或资源。以下为冻结边界后的结果：

| 验证 | 结果/证据 |
|---|---|
| 配置只读漂移门 + ConfigExporter | 64/64；`verify-config.sh --skip-unity`，CLI自身如实报告PARTIAL_PASS |
| 全量EditMode | 270/270，job `bab7b176020544dfa446b182b00bc5db` |
| 全量PlayMode | 71/71，job `6b665b3c34fd4f4f9fe8c96d34ddca8b` |
| 后台首轮失败隔离复核 | 3/3，job `d63fbfae4a8544e6859830133f13695d` |
| 教学截图 | `tutorial-pinch-in.png`、`tutorial-two-down.png`、`tutorial-two-up.png`，均1920×1080实际渲染 |
| 正常入口 | 恢复项目原EnterPlayModeOptions=0后，Bootstrap Play→MainMenu，Console Error/Warning为0 |
| Android | adb devices无连接设备；未生成/安装新APK、未声称真机PASS |

过程中的两次PlayMode初始化在0用例时因Test Runner内部NullReferenceException中断（jobs `405f27af27d741b288e7e89f5c976285`、`19b7a025ebef4d46a3922c44d5f70854`），确认Editor idle及XML未更新后清除孤立任务。首轮有效全量PlayMode在后台有蓄力、幽灵减速、教学时序3项失败（68/71）；前台隔离3/3、无产品改动的前台全量71/71通过。没有隐藏或删除失败结果，环境问题登记BUG-0012。

测试故意触发schema999拒绝、Test Framework结果保存及IPostBuildCleanup信息已与产品错误区分。恢复测试自行修改的EditorSettings和T699R旧截图，删除测试框架新建的临时InitTestScene，最终停在Bootstrap编辑态。

## 最终配置身份

- schema15/content0.17.0-sample；content hash `2dbfdde8a2e352f52bca848a06e98ca1d2313b9a3fd14c7ccfced93c195c3917`。
- 权威工作簿与模板镜像158,563字节，SHA-256 `f34171dcd6fac07d2b3603a332e6a64a8e9255283b725aefdcb006313fcf8b12`。
- JSON316,453字节、37表911条、374字段字典、120枚举；35组392个常量。Runtime实际加载36表911条、347主索引和65分组索引。
- Registry仍76键：43 Prefab/17 Sprite/15 Audio/1 Scene，没有场景、Prefab或Registry变更。

## 保留改动与提交边界

起始工作区干净，无用户改动需要暂存排除。仅提交上述白名单内变更；不实现下一任务T700。最终Git审计与提交结果由本任务末尾命令记录。

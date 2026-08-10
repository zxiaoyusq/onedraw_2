# T699L 收尾证据

## 起始状态

- 基线提交：`2acea0920f8eab06b89e9591f431bb1e934284e5`（`Increase background scroll speed in gameplay config`）。
- 起始工作区：干净，无需保留的未提交用户改动。
- 用户样例：首尾越过交叉、边线存在手绘弯曲的闭合三角形。

## 预计改动白名单

- `Assets/_Game/Scripts/Input/TriangleGestureMatcher.cs`
- `Assets/_Game/Tests/EditMode/T330/GestureClassifierTests.cs`
- `Design/Config/GameConfig.xlsx`
- `config/一笔镇妖_游戏配置表模板.xlsx`
- `outputs/T699L/GameConfig.xlsx`
- `config/配置表预览.png`
- `Assets/_Game/Config/Generated/gameplay_config.json`
- `Assets/_Game/Config/Generated/gameplay_config.hash`
- `Assets/_Game/Scripts/Config/Generated/ConfigIds.g.cs`
- `config/examples/gameplay_config.sample.json`
- `Tools/ConfigExporter/Tests/ConfigPipelineE2ETests.cs`
- `Tools/ConfigExporter/Tests/ExporterDeterminismTests.cs`
- `Assets/_Game/Tests/EditMode/T230/RuntimeConfigLoadTests.cs`
- `Assets/_Game/Tests/EditMode/T699K/BattleBackgroundViewTests.cs`
- `Assets/_Game/Tests/PlayMode/T230/RuntimeConfigBootstrapPlayModeTests.cs`
- `Assets/_Game/Tests/PlayMode/T240/AssetRegistryBootstrapPlayModeTests.cs`
- `Assets/_Game/Tests/PlayMode/T600/HudBindingPlayModeTests.cs`
- `Assets/_Game/Tests/PlayMode/T610/LocalizationGlyphPlayModeTests.cs`
- `Assets/_Game/Tests/PlayMode/T650/TutorialSkipPlayModeTests.cs`
- `Assets/_Game/Tests/PlayMode/T699K/ScrollingBackgroundProductionPlayModeTests.cs`
- `docs/TASKS.md`
- `docs/PROGRESS.md`
- `docs/CONFIG_SCHEMA.md`
- `docs/CONFIG_PIPELINE.md`
- `docs/DECISIONS.md`
- `project-index.yaml`
- `artifacts/evals/T699L/closeout.md`

## 验证摘要

- 配置策略：保留`closeDistanceRefPx=55`，避免开放三边误判；`shapeFitToleranceRefPx`由28调整为40。端点超距时只接受沿路径距首尾均不超过55参考像素的真实交点，并裁掉交点外短尾。
- 工作簿：31个Sheet全部渲染目检，公式错误0；权威源、模板镜像和输出副本均为126,660字节，SHA-256 `872447465fc5799044e646577c595bbc7b5cbbe6b89f2294a94b6c0e0855c997`，三份字节一致。
- 配置生成：schema 7 / content `0.7.3-sample` / hash `acd3934e0e72b416938a1a8058f85bf9faba6b3832862df6127a90d06763f36f`；30表778条、JSON 266,053字节、29组390个ID常量。`Tools/CI/verify-config.sh --skip-unity`通过，ConfigExporter 64/64。
- Unity EditMode：T699L 3/3、GestureClassifier 21/21、全量232/232通过。正例覆盖首尾交叉和轻微弯曲边；既有圆、方形、开放三边及远离端点的自交反例保持失败。
- Unity PlayMode：一次完整运行60/63，三项失败均为旧`0.7.2-sample`日志快照；更新快照后定向3/3通过。T699H三角生产路径在最终逻辑下隔离1/1通过，完整运行中的T699K背景生产路径通过。
- 环境清理：Unity Test Framework在两次后续启动时停在临时InitTestScene并于`PlayModeRunTask.cs:52`抛空引用；均清理孤儿任务并恢复Bootstrap。测试改写的`ProjectSettings/EditorSettings.asset`已通过Unity API恢复，继承环境变量覆盖的T699J截图已恢复基线SHA-256 `d9e319dc05b22cb143a2fb344b00214e70877ce10f53512e08543f13887b1526`。

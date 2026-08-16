# T699U 收尾证据

## 起始状态

- 基线提交：`32799c37 T699T: ship tutorial and endless production flow`
- Unity版本：`6000.5.1f1`
- 用户请求：三角、方块、圆形教学步骤在屏幕显示对应画线示意。
- 起始保留改动：`Assets/_Game/Art/UI/Fonts/Resources/Fonts/OneStrokeDemon UI Latin SDF.asset`已有未提交材质参数变化，本任务不修改、不暂存、不回退。
- T700从`READY`暂退为`BACKLOG`；新增T699U为唯一`IN_PROGRESS`原子任务。

## 预计改动白名单

- `Assets/_Game/Scripts/Presentation/TutorialOverlayView.cs`
- `Assets/_Game/Tests/EditMode/T699U/**`
- `Assets/_Game/Tests/PlayMode/T699U/**`
- `artifacts/evals/T699U/**`
- `docs/TASKS.md`
- `docs/PROGRESS.md`
- `docs/DECISIONS.md`（仅在产生新的架构或生命周期决定时）
- `docs/TEST_PLAN.md`
- `project-index.yaml`

## 验证摘要

- 根因：`TutorialGestureGraphic.CreatePoints`原先实现Circle，但没有Triangle/Square分支；两者进入`default`后都只绘制横线。
- 实现：Triangle使用4个点闭合三边，Square使用5个点闭合四边，Circle保留25点/24段闭合轮廓；三种形状复用既有青白线宽与末端方向箭头。示意缩放上限为320参考单位，避免BattleArea全屏高亮时压住HUD和提示卡。
- 生命周期：教程步骤仍由`Tutorials.gestureType`驱动；步骤完成、跳过、回看关闭及Overlay隐藏时，既有Director渲染`TutorialGestureType.None`并清空网格。Restart和Dispose销毁整套Overlay。
- 配置：工作簿、受管JSON、hash和ID生成物均未修改。`Tools/CI/verify-config.sh --skip-unity`通过生成物漂移门与ConfigExporter `64/64`；Unity层由后续全量测试覆盖。
- 专项EditMode：`4/4`，验证Triangle 20、Square 24、Circle 104个最终网格顶点以及None为0；见`editmode-results.xml`。
- 专项PlayMode：`1/1`，从Bootstrap→MainMenu→教学实际进入第3/4/5步，逐步断言Overlay可见、手势类型匹配、完成后隐藏且类型为None；见`playmode-results.xml`。
- 图形生产PlayMode：`1/1`；见`playmode-graphics-results.xml`。三张截图均为1920×1080并已目检：形状位于战斗区中央、边数明确、方向箭头清晰，未覆盖顶部HUD或底部提示卡。
- 最终全量EditMode：`251/251`；见`full-editmode-results.xml`。
- 最终全量PlayMode：`69/69`；见`full-playmode-results.xml`。
- 批处理使用Unity `6000.5.1f1`在同一工作区快照的隔离工程执行，避免与用户已打开的原工程Editor争用锁。

## 图形证据

- `tutorial-triangle.png`：SHA-256 `a0f3b95455e4e46112ff6fbc21e89820e0ba84456149fb9d016d531fe57557ab`
- `tutorial-square.png`：SHA-256 `54d02d9c067c04b8b6861ac70a6336e6fbd73d5fb76aee743dd59769f0b32449`
- `tutorial-circle.png`：SHA-256 `cb18740ac4f331ea5b02037b187936a68aa4acd7ff49ac338d8234eb6ea83fa0`

## 用户改动保护

- 起始已有的`Assets/_Game/Art/UI/Fonts/Resources/Fonts/OneStrokeDemon UI Latin SDF.asset`材质参数变化未被本任务修改、暂存或回退；提交后继续保留在用户工作区。

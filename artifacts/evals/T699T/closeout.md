# T699T 收尾证据

## 起始状态

- 基线提交：`9f02e4b7 T699S: add deterministic endless encounter director`
- Git 状态：干净；无需要保留的用户改动。
- Unity 版本：`6000.5.1f1`
- 当前唯一 READY 任务：`T699T`

## 预计改动白名单

- `Design/Config/GameConfig.xlsx`
- `config/examples/gameplay_config.sample.json`
- `config/schema/gameplay.schema.json`
- `config/一笔镇妖_游戏配置表模板.xlsx`
- `Assets/_Game/Config/Generated/**`
- `Assets/_Game/Scripts/Config/**`
- `Assets/_Game/Scripts/Levels/**`
- `Assets/_Game/Scripts/Bootstrap/**`
- `Assets/_Game/Scripts/Presentation/**`
- `Assets/_Game/Art/UI/Fonts/**`（仅新增配置文案缺字时）
- `Assets/_Game/Tests/EditMode/**`中受存档、配置、教程、结算影响的回归与`T699T/**`
- `Assets/_Game/Tests/PlayMode/**`中受生产玩家路径影响的回归与`T699T/**`
- `Tools/ConfigExporter/**`
- `outputs/T699T/GameConfig.xlsx`
- `artifacts/evals/T699T/**`
- `docs/TASKS.md`
- `docs/PROGRESS.md`
- `docs/DECISIONS.md`
- `docs/CONFIG_SCHEMA.md`
- `docs/CONFIG_PIPELINE.md`
- `docs/PROJECT_STRUCTURE.md`
- `docs/TECH_SPEC.md`
- `docs/TEST_PLAN.md`
- `project-index.yaml`

## 验证摘要

- 配置只读导出与漂移门通过；ConfigExporter/Validator全套`64/64`。最终快照为schema `13`、content `0.14.0-sample`、36表891条、34组386个ID常量，content hash为`d0873c2ea8799a70858cce66889f33ca01195acad291490f4875c3e6a20e4756`。
- 权威工作簿、模板镜像和交付副本均为154,630字节，SHA-256均为`03800d7c498961592b2eaa71c5ab4ef54e94b3eab80ece0f0c63b87505f45038`；37个Sheet结构与关键Sheet渲染目检通过，公式扫描错误为0。
- 固定上游字体作者流程通过：`primary=96 fallback=244 total=340 atlases=512x512+1024x1024`。TTF为137,576字节，SHA-256为`898b7165bceea311131326ccdac8dfea8873c5e2b458b7aaf08cfedcb143d22c`。
- Unity `6000.5.1f1`最终全量EditMode：`247/247`，见`full-editmode-results.xml`与`full-editmode-unity.log`。
- Unity `6000.5.1f1`最终全量PlayMode：`68/68`，见`full-playmode-results.xml`与`full-playmode-unity.log`。
- 图形生产路径专项：`1/1`。从Bootstrap经菜单完成七步教学并解锁无尽，使用真实InputSystem画出方形，进入无尽后由玩家死亡结算，连续Restart三次并返回菜单验证纪录回显；见`playmode-graphics-results.xml`与`playmode-graphics-unity.log`。因原工程当时被已打开的Editor锁定，批处理验证在同一工作区快照的隔离副本执行。
- `production-flow-gesture.png`为1920×1080，确认真实方形笔迹和方墙；SHA-256为`f4cbe0c7d83b5f720beee6e63288d22f5a50f1a01de6b6cbedc671892268c398`。
- `production-flow.png`为1920×1080，确认无尽Defeat结算、最佳纪录、Restart/MainMenu且无NextLevel；SHA-256为`d408d141fc9e6f7f026314b16aa810cde1fb1f414f02e677cbbafb78fb4f668b`。

## 交付摘要

- 最终生产关卡ID为`lv_001_tutorial`和`lv_002_endless`；菜单没有第三关。
- 教学为7步/7波/10条出生记录/15个敌人，覆盖普通、蓄力、三角减速、方墙挡幽灵/投射物、圆阵、炸弹自然消失和同笔三目标。
- 进度格式升级为v4；旧`lv_002_cave`只迁移解锁，不迁移旧有限关成绩。无尽最佳存活毫秒、分数和阶段仅在玩家死亡结算时分别取最大值。
- 无尽HUD显示阶段，结算不显示下一关；重开与返回菜单沿既有会话生命周期释放资源。

## 收尾审计

- `git diff --check`通过；没有删除项。
- 所有变更路径均落在起始白名单内；未发现白名单外文件。
- 三份工作簿逐字节一致；受管JSON为309,623字节，SHA-256为`a88c0f03d13dcb0c0bb82cc1052b60f3fd73876a5f93b906e7ed3bc0fd95b3a9`。
- 测试XML复核为EditMode `247/247`、PlayMode `68/68`、图形生产路径`1/1`，失败数均为0。
- 起始时无用户改动，因此没有需要保留在未暂存区的用户文件。

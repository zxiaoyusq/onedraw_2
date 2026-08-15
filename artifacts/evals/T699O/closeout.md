# T699O 收尾证据

## 起始状态

- 基线提交：`68d6d410 T699N: remove ultimate and third level flow`。
- 分支：`main`，相对`origin/main` ahead 3。
- 工作树：干净，没有需要保留的用户修改或删除项。
- 起始任务：`T699O READY`，依赖`T699N DONE`。

## 预计改动白名单

- 权威配置及镜像：`Design/Config/GameConfig.xlsx`、`config/一笔镇妖_游戏配置表模板.xlsx`；电子表格技能要求的交付副本为`outputs/T699O/GameConfig.xlsx`。
- 配置合同、导出器及生成物：`config/schema/gameplay.schema.json`、`config/examples/gameplay_config.sample.json`、`Tools/ConfigExporter/Tests/`、`Assets/_Game/Config/Generated/`、`Assets/_Game/Scripts/Config/Generated/`及直接受新字段影响的配置DTO/兼容代码。
- 输入与形状规则：`Assets/_Game/Scripts/Input/`、`Assets/_Game/Scripts/Bootstrap/BattleCompositionRoot.cs`及直接接线文件。
- 持续场域基础：`Assets/_Game/Scripts/Fields/`及对应程序集引用；如验证证明Unity生命周期必须接线，允许修改直接消费者，但不接入墙阻挡、圆形Tick或CD UI。
- 测试：`Assets/_Game/Tests/EditMode/T699O/`、`Assets/_Game/Tests/PlayMode/T699O/`、对应`.meta`，以及因配置版本/计数或分类优先级变化必须同步的既有测试。
- 文档与索引：`docs/CONFIG_SCHEMA.md`、`docs/CONFIG_PIPELINE.md`、`docs/DECISIONS.md`、`docs/TASKS.md`、`docs/PROGRESS.md`、`docs/PROJECT_STRUCTURE.md`、`docs/TECH_SPEC.md`、`docs/TEST_PLAN.md`、`project-index.yaml`。新增 Fields 程序集改变了运行时程序集边界，因此 `docs/TECH_SPEC.md` 属于必须同步的直接合同。
- 本任务证据：`artifacts/evals/T699O/`。

## 明确不做

- 不实现方墙阻挡敌人或投射物，不实现圆形周期伤害，不实现三笔势CD卡。
- 不实现隐身幽灵、炸弹怪、无尽导演或两关最终教学/菜单重做。
- 不修改Scene、Prefab、Registry、Packages、ProjectSettings、微信SDK或美术音频资源；持续场域基础仅交付数据、空间与生命周期合同。

## 验证摘要

- 配置导出：生成命令成功；独立导出器测试 `64/64` 通过。日志见 `config-generate.log` 与 `config-tests.log`。
- 配置产物：Schema `9`、内容版本 `0.9.0-sample`、`31` 个运行时表、`751` 条记录、`30` 组 ID、`365` 个生成常量；配置内容哈希为 `97b678cb41fcfe88d563d4dabe24027232881b78b6775606dfff09c0ddba6b44`。
- 工作簿：正式源、模板镜像和交付副本均为 `128225` 字节，SHA-256 均为 `2d63ae7cb60d7a1f5cf95f2c05ba1544c25ea11af293dc4ec333c1c38a564e20`；`32` 个工作表全部渲染检查，公式错误为 `0`。清单见 `workbook-sha256.txt`、`artifact-sizes.txt` 与 `workbook-verify.ndjson`。
- Unity 专项：T699O EditMode `4/4`、PlayMode `2/2` 通过，覆盖方形识别、空间结果不可变性、场域替换/暂停/回收/重开以及真实生产输入接线。
- Unity 全量：冻结边界后的 EditMode `231/231` 通过（job `b44a1cd1ca1846dca24e6d672a63ad73`）；PlayMode `61/61` 通过（job `b695d3fc2dfb43c1a1fa2fe49a582be4`）。Unity `6000.5.1f1` 保持 `Bootstrap.unity`、非 Play、非编译状态；最终 Error/Warning 控制台为 `0`。
- 首轮全量 EditMode 暴露 `3` 个真实回归：程序集依赖白名单缺少 Fields，以及两个无效配置快照仍使用旧 Schema/内容版本；修复后专项与全量均通过。另有两次测试框架域重载初始化超时且执行数为 `0`，已重试获得上述有效全量结果，不作为测试通过证据。
- 工作簿最终视觉格式调整发生在早期全量测试之后，因此重新冻结边界并重复执行上述最终 EditMode/PlayMode 全量测试。

## 最终范围结论

- 实际改动均落在上述白名单内；Unity 验证产生的 `ProjectSettings/EditorSettings.asset` 与旧任务截图漂移已按起始基线恢复。
- 没有 Scene、Prefab、Registry、Packages、ProjectSettings、微信 SDK、美术或音频产品改动，没有删除项。
- T699O 验收通过，下一原子任务为 `T699P READY`；本提交不包含方墙碰撞、圆形伤害或 CD UI。

## 保留的用户改动

- 起始工作树无用户改动；最终审计应保持除白名单外无差异。

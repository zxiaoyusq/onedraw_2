# T699N 收尾证据

## 起始状态

- 基线提交：`2c45c383 T699M: reset endless gesture gameplay contract`。
- 分支：`main`，相对`origin/main` ahead 2。
- 工作树：干净，没有需要保留的用户修改或删除项。
- 起始任务：`T699N READY`，依赖`T699M DONE`。

## 预计改动白名单

- 权威配置及镜像：`Design/Config/GameConfig.xlsx`、`config/一笔镇妖_游戏配置表模板.xlsx`。
- 配置合同、导出器及生成物：`config/`下Schema，`Tools/ConfigExporter/`下导出/校验测试，`Assets/_Game/Config/Generated/`与`Assets/_Game/Scripts/Config/Generated/`。
- 资源注册表：`Assets/_Game/Config/Registry/AssetRegistry.asset`；配置移除大招专属音效、VFX和图标后，必须通过Unity作者工具同步删除5个无消费者条目，保持Registry与AssetManifest一一对应。
- 运行时：`Assets/_Game/Scripts/Actors/`、`Bootstrap/`、`Config/`、`Levels/`、`Presentation/`、`Skills/`中与玩家能量、大招状态、HUD、教程、菜单和两关目录迁移直接相关的文件。
- 测试：`Assets/_Game/Tests/EditMode/`、`Assets/_Game/Tests/PlayMode/`中受合同迁移影响的既有测试，以及新增`T699N`专项测试与`.meta`。
- 文档与索引：`docs/CONFIG_SCHEMA.md`、`docs/CONFIG_PIPELINE.md`、`docs/DECISIONS.md`、`docs/TASKS.md`、`docs/PROGRESS.md`、`docs/PROJECT_STRUCTURE.md`、`docs/TEST_PLAN.md`、`project-index.yaml`。
- 本任务证据：`artifacts/evals/T699N/`。

## 明确不做

- 不实现Square、普通Circle、持续场域、三种笔势CD卡、隐身、炸弹或无尽随机导演。
- 不修改Scene、Prefab、Packages、ProjectSettings、微信SDK或美术音频资源；Registry仅同步删除上述5个已退出AssetManifest的无消费者条目。
- 不删除底层Circle识别器；Circle将在T699O作为普通形状接入。

## 验证摘要

- 工作簿：通过结构/公式扫描并完成31个Sheet前后渲染复核，公式错误0；`Design/Config/GameConfig.xlsx`与模板镜像均为125,747字节，SHA-256均为`96a2f9861572c92c701b616e7d012930083176f0a864bbaa342fe542285b5fa0`。
- 配置流水线：`Tools/CI/verify-config.sh --skip-unity --results-root artifacts/evals/T699N/config`通过，ConfigExporter 64/64；schema 8/content `0.8.0-sample`，30表741条、29组362个ID常量，content hash `1d48c9ade3c05dfa9e76dc965fdd127a846522aaa0b1fa8bb3756662c168ef90`。
- Registry：通过Unity 6000.5.1f1 SerializedObject作者工具删除5个终极无消费者条目；AssetManifest与Canonical Registry均为75键，类型计数为Prefab 43、Sprite 16、AudioClip 15、Scene 1。
- Unity EditMode：最终完整任务`a409c48277b841d9996305ad1aaf6fa4`，227/227通过，0失败、0跳过，耗时17.40秒；v2→v3迁移由当前配置目录注入ID并覆盖“不伪造无尽纪录”断言。
- Unity PlayMode：T699N生产入口专项1/1通过；最终完整任务`904f5255b66d443794dbc89ddb4cb091`为59/59通过，0失败、0跳过，耗时64.10秒。此前一次失焦初始化在0测试时超时，另一次EditMode后遗留Test Runner初始化孤儿任务，二者均未执行产品用例、不计入结论；恢复Bootstrap后的有效全量运行通过。
- 生产静态门：`Assets/_Game/Scripts`与受管JSON中不存在终极或`lv_003_boss`残留；Bootstrap→菜单精确两关，Battle暂停/重开/Dispose不创建终极按钮、状态或公开API。
- Console：完整回归后只有测试故意触发的schema 999拒绝日志与Unity Test Runner“Saving results”提示，没有编译错误或未预期产品异常。
- 验证边界后仅更新本收尾证据和文档。Unity测试临时修改的`ProjectSettings/EditorSettings.asset`及旧T699J截图已恢复起始基线；未修改Scene、Prefab、Packages、ProjectSettings、微信SDK或美术资源。

## 保留的用户改动

- 起始工作树无用户改动；最终审计应保持除白名单外无差异。

# T699AA1：出生槽位与移动路径衔接

## 起始状态、范围和白名单

- 2026-09-17，用户确认无尽体验改造方案；先建立串行任务图，只实施首项，不提前调整尺寸、伤害、速度、阶段或随机权重。
- 起始HEAD：`b6de0fcd13402584c053fcbe01b6a62911ab85d8`。
- Git起始扫描：`Packages/packages-lock.json`有用户修改；`Assets/_Recovery/0 (1).unity`及其`.meta`为用户未跟踪恢复场景。全部保留，不暂存、不覆盖。
- 白名单：`Assets/_Game/Scripts/Actors/EnemyMovementStrategy.cs`、`EnemyStrategyRuntime.cs`、`EnemyArchetypeRuntime.cs`；`Assets/_Game/Scripts/Bootstrap/ProductionBattleWorld.cs`；新增`Assets/_Game/Tests/EditMode/EnemySpawnMovementTests.cs`、`Assets/_Game/Tests/PlayMode/SpawnMovementProductionTests.cs`及Unity生成的对应`.meta`；直接受影响的既有T699接触测试（仅确有旧位置假设时）；`docs/TASKS.md`、`docs/PROGRESS.md`、`docs/GAME_DESIGN_MVP.md`、`docs/TECH_SPEC.md`、`docs/CONFIG_SCHEMA.md`、`docs/DECISIONS.md`、`docs/ENDLESS_EXPERIENCE_PLAN.md`、`project-index.yaml`；本目录`closeout.md`和真实测试结果。新增未解决缺陷时允许`docs/BUGS.md`。
- 工作簿、生成配置、场景、Prefab、Registry、既有美术、ProjectSettings和Packages不在产品改动范围。MCP调试脚本与完整临时日志置于忽略目录`artifacts/tmp/T699AA1/`。
- 验证计划：先补纯规则用例；Unity EditMode全量；生产出生/移动/复用专项，以及T699接触、T699P墙、T699R行为、T699H减速回归。非真机手感任务，不声称手机试玩通过。

## 验证与收尾

- 产品：纯移动定义支持实例出生起点；非循环保留终点并按实际距离计时，循环整体平移。策略只允许移动前绑定一次，回池后新建；生产非Boss出生同时绑定路径和显示。保留现有配置速度/摆幅/频率与独立移动年龄，未实现整组保形或禁用Boss阶段路线。
- 验证边界：最终产品/测试变更为新生产测试调用现有`SpawnScheduler.TryGetNextDue`；之后冻结，未再修改代码或配置。
- Unity6000.5.1f1编译通过；全量EditMode `editmode-results.json` 297/297（新增9），关联生产PlayMode `playmode-results.json` 28/28（新增2）。MCP分类匹配也覆盖T699其他关联用例，实际28项包含接触、投射物、墙、幽灵/炸弹、多指、教程/无尽、刀与留墨，无失败/跳过；不是全量PlayMode81项结论。
- 新生产测试观察真实导演出生事件，零时刻重采样位置不变，后续实际向左移动；核对每个活动请求坐标，暂停不位移。教学时间轴请求通过同一ProductionBattleWorld执行；独立真实资源池耗尽预热空闲后精确复用同一Actor，验证旧策略释放、不同出生坐标与禁止中途重绑定。
- `console-results.json`错误/警告0；Editor测试后回到Bootstrap、非Play、非编译状态。没有新截图或APK/手机主观手感、性能结论；复用测试生成的历史截图不作为本项新证据。
- 用户保留文件起始SHA-256：Packages锁文件`85380b6b01fd36d0200ea9cbd31e10e761be1bf91ab36bb341595f952974111a`；恢复场景`de0c308d5682247114ecb2dde127668ca3650b547e666c8e864c53539f454528`；恢复场景meta`e8d4ec239c5ed7f997d03c7522f28b173944af3977109997a802601c595f1f3b`。
- 配置保留基线：权威工作簿SHA-256 `2fbf699d972d13f593cd16f56fc5e02b5a95b2b45f328983a8bba4c664cfb220`；生成JSON SHA-256 `64e04d7ea4b6501aa398f10b3c590363e2ba7b8dbc7ef00b2ad4b10ddb16b9e2`。schema15/content0.19.0-sample/contentHash `ba51cae95c5fb8b5d362ddce62edd035c54e8c9dd302d72ec8e4e1058d98459d`不变；Registry资源身份不变。
- 文档集中更新方案、玩法/技术/配置消费语义、D-067、任务/进度/索引。T699AA1 DONE，T699AA2 READY，其余体验任务及T700 BACKLOG；未顺手实施下一项。
- 批量审计：产品路径在白名单内，非生成文件空白检查通过，工作簿/JSON及三项用户保留文件hash均与起始一致。Test Runner将EditorSettings的EnterPlayModeOptions从0改为1，并重写四张历史任务截图；已通过Editor API恢复选项为0、将仅由本次回归覆盖的历史PNG恢复到起始HEAD。该清理不改变已验证产品代码/配置，测试结果复用。最终仅显式暂存本任务白名单文件，用户改动不入提交。

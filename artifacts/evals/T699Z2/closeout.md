# T699Z2：连续涂鸦与留墨伤害

## 起始状态与计划

- 起始HEAD：`377cae55613877bb4019607e2aa2652318afe30c`；工作区干净，无需保留的用户改动。基线只扫描一次。
- 当前首个可执行READY任务为T699Z2，依赖T699Z1 DONE；只实施本任务，不提前实施T700。
- 计划：核对输入/场域/伤害接口；先补纯规则测试；实现有界连续采样、逐段寿命和同一墨迹几何的表现/伤害；配置表导出；真实生产路径与计划内全量回归；集中更新文档、一次白名单审计并提交。
- 验收：长时间按住绘画越过原长度/点数上限仍连续；墨迹按段淡出且到期失去伤害；后来进入者按配置间隔受伤，重叠不无限叠加；无逐帧强顿挫；双指仲裁、蓄力、刀、投射物、幽灵、炸弹、暂停、重开和释放边界正确。

## 预计改动白名单

- Input：`StrokeInputCollector.cs`及必要采样接口；新增纯C#连续墨迹采样/几何/寿命规则与Unity生成.meta（优先归入现有Fields程序集）。
- Bootstrap：`BattleCompositionRoot.cs`、必要的`ProductionBattleWorld`/持续场域集成文件。
- Presentation：新增墨迹视图及必要的笔样式、反馈接线；只复用现有材质/资源，不新增Scene、Prefab、Registry、图集、字体或音频资产。
- 配置：权威`Design/Config/GameConfig.xlsx`、镜像`config/一笔镇妖_游戏配置表模板.xlsx`；Global/笔样式/反馈内容和必要业务说明；兼容版本、导出器语义校验与反例；官方导出JSON/hash/ConfigIds及审查样例。
- 测试：T699Z2 EditMode/PlayMode及对应.meta；直接受影响的既有输入、配置快照、笔迹/战斗/生产场景测试；ConfigExporter快照与非法样本。
- 文档：TASKS、PROGRESS、GAME_DESIGN_MVP、MVP_SCOPE、TECH_SPEC、CONFIG_SCHEMA、CONFIG_PIPELINE、DECISIONS、project-index；仅新增未解决缺陷时更新BUGS。
- 证据：本目录closeout与真实截图/XML；临时作者脚本仅放忽略目录`artifacts/tmp/T699Z2/`。
- 不允许ProjectSettings/Packages、Scene/Prefab/Registry、既有美术资源或历史任务截图漂移；测试产生者恢复起始状态。

## 验证与收尾

- 验证边界：最终产品变更为首段墨从落墨时刻起拍；后续仅修正测试断言/等待，不再修改产品逻辑和配置。
- 配置：`Tools/CI/verify-config.sh --skip-unity --results-root artifacts/tmp/T699Z2/pipeline`严格导出/3生成物漂移门通过，.NET70/70、0警告/错误，非法样本50。CLI自报PARTIAL_PASS，Unity独立执行。
- 全量EditMode：`editmode-results.xml` 288/288，其中新规则9项；覆盖寿命、初拍、叠层、容量、旧墨炸弹豁免、连续输入。10,000次纯墨热路径0托管分配，不是整场或手机性能结论。
- 全量PlayMode：`playmode-results.xml` 77/79。失败为T340写死旧alpha=1、长划测试在Touch终止事件消费前断言；改为读取配置alpha及最多1秒等实际事件后，两组`playmode-retest-results.xml` 10/10，覆盖两项失败及全部4项新生产用例。不能表述为单次79/79全绿。
- 开发期`playmode-development-results.xml`保留首拍错位及压力曲线未达到容量的失败；产品首拍修复，测试改用足够密度/长度输入，切架势等待读实际配置CD。两次PlayModeRunTask初始化空引用均为0用例，恢复Bootstrap/域重载后成功，不计产品测试。
- 生产验收：真实菜单进无尽，Touch超过旧长度/点数仍一笔、最多384段/25,344顶点/0逐段Collider；后来进入者低频受伤不加连斩，同笔回划不重复直击；双指撤销待确认墨，暂停冻结、切刀保留、到期清空、离场销毁。真实导演生成炸弹验证旧墨无反噬、新墨反噬一次并消费来源笔。
- 截图：`continuous-ink.png`、`late-ink-contact.png`、`fading-ink.png`已目检实际圆润墨轨、敌人及双指CD卡。压力画面刻意冻结Gameplay累计大量重叠墨，不是自然绘速/手机帧率证据；渐隐数值和网格清空另有断言。
- 独立Bootstrap→MainMenu冒烟通过，产品Console Error/Warning=0；结束回Bootstrap非Play。测试EditorSettings通过Unity SerializedObject恢复起始字段，历史T699R截图恢复起始版本。
- 工作簿：38Sheet结构/无关值/公式保留，仅扩TblGlobal A4:H83→A4:H88和TblAudioCues A4:H23→A4:H24；变更区渲染目检/公式错误0。权威与镜像160,907字节，SHA-256均`2fbf699d972d13f593cd16f56fc5e02b5a95b2b45f328983a8bba4c664cfb220`。
- 当前schema15/content0.19.0-sample，37表930条、374字段说明、120枚举、35组411个ID，主索引366/组索引65，contentHash `ba51cae95c5fb8b5d362ddce62edd035c54e8c9dd302d72ec8e4e1058d98459d`，JSON324,869字节，Registry仍76键。
- 未执行APK/Android主观手感与GPU性能、微信平台门；`adb devices -l`无设备。无新增未解决产品缺陷，不改BUGS，不实施T700。
- 收尾：TASKS将T699Z2标DONE/T700标READY，玩法/技术/配置/D-066/索引集中更新。批量审计发现T699Z1回归另行覆盖其历史刀光截图，已按起始HEAD恢复；非生成文件空白检查通过，工作簿镜像/JSON样例字节一致，Registry SHA-256与基线一致，ProjectSettings/Packages/Scene/Prefab无漂移。起始无用户改动；只显式暂存白名单并以T699Z2提交。

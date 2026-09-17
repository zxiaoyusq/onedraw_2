# T699AA3：队伍路线、入场与反应窗口

## 起始状态与预计白名单

- 2026-09-17；HEAD `b2bbd0fc3223a6e48c7973440de5d16606d2b2d6`。首个READY任务T699AA3，依赖T699AA2 DONE；仅执行本项。
- 一次性Git基线：保留用户`Packages/packages-lock.json`修改和未跟踪`Assets/_Recovery/0 (1).unity`及其`.meta`，不覆盖、不暂存。
- 代码白名单：Levels无尽定义/导演/出生请求，Actors必要路线纯规则，Bootstrap生产世界/会话接线，Presentation入场/突进预警（若必要）；Config DTO/快照/兼容性与导出器Schema/语义校验；对应新增测试及直接受影响的旧快照/生产测试，Unity生成meta。
- 配置白名单：权威`Design/Config/GameConfig.xlsx`、模板镜像、Schema；正式导出JSON/hash/ConfigIds及审查样例。仅路线、入场、安全战斗区域、反应窗口和必要运动兼容配置；不修改HP/伤害、技能CD、阶段曲线或遭遇节奏配方。
- 文档白名单：TASKS、PROGRESS、TECH_SPEC、CONFIG_SCHEMA、CONFIG_PIPELINE、DECISIONS、ENDLESS_EXPERIENCE_PLAN、project-index及必要BUGS；本目录验证证据。临时作者脚本放`artifacts/tmp/T699AA3`。
- 不修改现有PNG/动画/Prefab/Scene/Registry、Packages或ProjectSettings；测试造成历史截图/Editor选项漂移按基线恢复。
- 验证计划：先纯规则边界与预测测试；配置同源导出/漂移与.NET；真实Editor生产队伍入场、接触/投射物公平、墙/减速/暂停/重开回归；全量EditMode与相关PlayMode。Android主观验收仍留T699AA6。

## 结果

- DONE。无尽普通移动怪使用Straight/Arc/Charge共享模板路线，保持槽位/延迟产生的相对偏移；原型Sine/Dive不再覆盖队伍。主体中心从安全画面右侧之外进入，纵向取HUD预留区与Screen.safeArea交集。近战连续接近，Charge先显示方向箭头再加速；Ranged/Support有限停留后右退并非击杀回收，炸弹和Boss保持独立。
- 路线时钟只提交墙约束接受的Gameplay增量，Buff改变推进量而不重采绝对历史时间，墙消失/减速到期/暂停恢复不跳位。接触预测用实际主体内缩盒、玩家盒与加速交点，必要时延长末段；发射开始/释放检查可见窗口，释放检查暂停与退场。投射物以主体中心为发射点，玩家实际盒中心为目标，预测包括前摇、弹速及半径。
- 新增纯规则10项、生产3项；旧AA1测试不再调用已退出无尽生产路径的原型采样覆盖Transform，T699S模拟改为实例路线预测。所有敌人HP/伤害、技能CD、阶段预算/间隔/倍率、模板权重与槽位间距未修改；素材、Registry76键未变。队伍间距和外轮廓重叠、击杀成本、短周期节奏仍留AA4/5，Android主观验收留AA6。

## 配置与工作簿

- 使用Spreadsheets技能与artifact-tool编辑权威工作簿并渲染变更区，唯一作者脚本为临时`artifacts/tmp/T699AA3/update.mjs`，不是Unity运行依赖。保留38Sheet无关值/公式及原生冻结、合并、验证、保护；结构比较见临时`workbook-preservation.json`。四个原生表范围按新增行列扩展，其中Enums修复原有漏行；表名、样式保留，Global新增说明调高行高避免裁切。
- EncounterTemplates新增7字段与Global7值；默认队伍速度170（重型140）、保形5.5秒、缓弧40、突进准备1秒/基准速度360、远程停留4秒；以权威表为准。schema17/content0.21.0-sample，37表953条，387字段说明、397中文列名、123枚举、34枚举引用字段、35组418个ID。
- 工作簿与镜像165476字节，SHA-256 `afd2c47359a5ad434579bd25097a803c5f30ade653059b4af00d61d65d272e25`。content hash `09c6cb34f62f0d8e8b6f4100388de0d1a21424e0f9d2f7268e597ac61e9a310a`；JSON337902字节、SHA-256 `1a78e43d2ab1a0568882a5fb35393ce15f4ca49df271837c98b5d1331651e39d`；ConfigIds54529字节、SHA-256 `45ea6536d796dc1130265726a15d6aae8b605b65dd4ca4d54d80816598c1637b`；hash旁车65字节、SHA-256 `1f5ad3b3dafcac29cf9526633defaea54dec5c98e7a637db3538de7835e8d2c9`。生成物只由正式导出器重建，审查样例与JSON相同。

## 验证摘要

- `Tools/CI/verify-config.sh --skip-unity --results-root artifacts/tmp/T699AA3/pipeline`退出0：构建0错误/警告，ConfigExporter75/75、三生成物只读漂移门通过。早期一次74/75因新枚举字段说明缺少Straight=/Arc=/Charge=被文档测试拒绝，补业务说明并重新导出后通过；不修改规则绕过校验。命令自身为PARTIAL_PASS，Unity结果独立记录。
- 开发纯规则10/10，全量EditMode320/320，见`editmode-*-result.json`。覆盖延迟成员共同相位、可见入場、连续末段、加速接触、投射物飞行、非法几何、墙与减速时钟及600秒导演回归。
- 开发PlayMode3项中2项通过，远程测试首次以独立世界时钟推进、却以会话时钟发弹导致测试时钟倒退；改为会话时钟和导演实际登记的远程实例，不改变产品投射物规则，后续全量与关联复核通过。见`playmode-development-result.json`。
- 全量PlayMode完成86项，2项旧测试因反射TrySpawn仍传3参数而失败，见`playmode-final-result.json`（MCP失败任务result为空，保留完成数/失败明细）。更新为5参数并等源怪入场后，关联分类实际选中11项，10项通过；剩余挡弹测试仍以画外出生点假设五秒内到墙，修正其入场等待后最终墙组2/2通过。见`playmode-retest-result.json`和`playmode-wall-retest-result.json`。原失败项均覆盖复核，不声称单次全量86/86。
- 新增生产验证：真实菜单/导演出生画外且保持平移、暂停无位移/无早伤；实际墙阻挡不累计路线年龄、减速到期正常推进、突进箭头可见且实际首次接触吻合预测；画外/暂停/退场不发弹、真实主体中心发射、远程退场回收且不计击杀。实际Game View的`entry-formation.png`、`charge-preparation.png`已目检；截图不是新增美术资产。
- 最后产品变更后冻结配置/逻辑，后续仅测试适配和文档更新，复用已通过.NET/EditMode结果。Bootstrap→MainMenu加载schema17/953条/主索引373/分组65；Console错误/警告0，见`bootstrap-smoke.json`和`console-smoke.json`。结束非Play，返回Bootstrap；Editor测试选项用Editor API恢复起始值。
- 未构建APK、未执行Android真机验收，无新增未解决产品缺陷。下一任务T699AA4 READY，本次不继续实现。

## 保留用户改动与收尾

- 用户文件起始SHA-256：Packages锁文件`85380b6b01fd36d0200ea9cbd31e10e761be1bf91ab36bb341595f952974111a`；恢复场景`de0c308d5682247114ecb2dde127668ca3650b547e666c8e864c53539f454528`；恢复meta`e8d4ec239c5ed7f997d03c7522f28b173944af3977109997a802601c595f1f3b`。不暂存这三项。
- 本轮测试重写的五张历史PNG按起始HEAD恢复；新增证据只在T699AA3目录。ProjectSettings起始EditorSettings SHA-256 `0fb461f541e66020ceb4503a964afb7ef3ee197e144afd114f593dfa661ed872`；最后审计核对此值、白名单、工作簿镜像与生成摘要，再显式暂存提交。

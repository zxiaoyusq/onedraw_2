# T699AA4：90秒刀笔遭遇样板

## 起始状态与预计白名单

- 2026-09-17，HEAD `1aef694b1a587c606d88eea5e866cc2dc05e1cd2`；首个依赖满足的READY为T699AA4，仅做本项，不提前实现AA5阶段/周期随机导演。
- Git基线仅保留用户 `Packages/packages-lock.json` 修改及未跟踪 `Assets/_Recovery/0 (1).unity`、`.meta`。不覆盖、不暂存。
- 用户文件SHA-256依次为 `85380b6b01fd36d0200ea9cbd31e10e761be1bf91ab36bb341595f952974111a`、`de0c308d5682247114ecb2dde127668ca3650b547e666c8e864c53539f454528`、`e8d4ec239c5ed7f997d03c7522f28b173944af3977109997a802601c595f1f3b`。EditorSettings起始SHA-256 `0fb461f541e66020ceb4503a964afb7ef3ee197e144afd114f593dfa661ed872`。
- 配置白名单：权威 `Design/Config/GameConfig.xlsx`、模板镜像、Schema，正式导出JSON/hash/ConfigIds及审查样例。限定固定样板调度、现有敌人刀笔击杀成本、配方/槽位/池/间距及对应业务说明；不新增美术角色或修改技能CD。
- 代码白名单：Levels样板定义/导演与必要出生接线，Config DTO/兼容/验证/快照；导出器相关合同/校验；必要Combat/Actors或Bootstrap接线仅限样板与真实伤害校验。优先纯规则，不修改既有美术/Prefab/Scene/Registry/Packages/ProjectSettings。
- 测试白名单：对应新增EditMode/PlayMode及受配置快照/教学击杀成本直接影响的既有测试，Unity生成meta；临时作者脚本放 `artifacts/tmp/T699AA4`。
- 文档白名单：TASKS、PROGRESS、ENDLESS_EXPERIENCE_PLAN、CONFIG_SCHEMA、CONFIG_PIPELINE、TECH_SPEC、DECISIONS、project-index，以及出现新未解决问题时BUGS；本目录证据。
- 验证计划：实际无暴击伤害链与样板确定性/安全上限纯规则；配置导出/漂移/.NET；真实生产输入一刀多杀、后续来怪触墨、墙/幽灵/弹体和炸弹绕划；教学/投射物及全量EditMode/相关PlayMode。截图不替代Android主观舒适度。

## 结果

- DONE。六个固定开场最早0/14/30/48/67/90秒：浅斜列、留墨僵尸队列、单幽灵、前排甲龟/后排火鱼、双路清场、可绕划炸弹。安全检查可延后当前条，不跳过；固定条不入随机池，最后一条后恢复原随机，不终止无尽。
- 基准：杂兵12HP一刀，中型24HP两刀，甲龟18HP+18甲两次蓄力，魂偶32HP+独立16甲三次匹配刀击。保留Boss共享60甲、刀12/笔7/墨8每0.5秒、技能CD及阶段参数。留墨队列改用较窄僵尸，速度200、间隔0.7秒，避免宽翼拥挤。
- schema18/content0.22.0-sample，contentHash `c71e70fd917739b48da72a05cfdcf4ab7ac2a1a594479512c455a58bd3746577`；37表978条，388业务字段、398中文标签、123枚举、429个ID；Registry76不变，Runtime主索引381/分组74。

## 工作簿与生成物

- 权威源及镜像167527字节，SHA256 `72a35aa5f5fe8b93ffe21009c6de95b31be02d06d100235b91a6e82c48510f26`。正式导出器生成JSON/hash/IDs及审查样例，没有手改生成物。
- JSON347483字节，SHA256 `5245f342756f79a1785d49c9708f44f70cb838395c0e434e4f4bf7145a7685b0`；IDs55755字节，SHA256 `8d7d9365d305cfc37a08bb296de9449bd0fede1f397020dc9772475fb133300e`；hash旁车65字节，SHA256 `f8cc269c24d339d97ad2f04125692575c2ccf804c14572eb1643bfca8eae01fe`。
- 38Sheet无关值/公式、冻结、合并、数据验证、保护与条件格式保持；34个原生表名称/样式保持，仅六表范围扩展。中文说明与变更区渲染目检通过，公式错误0。最后SpawnPoints原生表范围纠正为A4:I9，重新漂移门确认生成物字节不变，复用Unity测试。

## 验证边界与结果

- ConfigExporter最终78/78、构建0警告/错误，三个生成物只读字节门通过；命令`Tools/CI/verify-config.sh --skip-unity --results-root artifacts/tmp/T699AA4/pipeline-final-layout`。该命令自身为PARTIAL_PASS，Unity验证独立如下。
- 全量EditMode329/329：`editmode-result.json`，job `677d023671e04114b513b09668659a25`。新增9项验证真实伤害链、开场顺序/暂停/重开/随机接续、受阻延期及间距。
- 最终审计恢复被计数替换误碰的旧T699O坐标428（该文件无最终改动），定向1/1通过：`editmode-audit-retest.json`，job `6f8ef77d57014f59a748bf7b8653395b`；运行时与配置未变，其余验证复用。
- 全量PlayMode89项完成80通过/9失败：`playmode-full-result.json`，job `852a9afe8f2f480ba002ef9ee51138fb`。失败是旧测试对立即火鱼、已出生首组、旧hash、幽灵位置覆盖、受伤无敌/停顿时钟的假设；生产代码/配置冻结后只修测试适配。
- 关联复核22项20通过/2失败：`playmode-retest-result.json`，job `89b807a5d58648848edc7882b369dc32`；剩余两项修正混用场域未来时钟与无敌期等待后，Q/R/T最终5/5：`playmode-final-five-result.json`，job `acbdefcd6f8442af8cf346431ba3d6bb`。覆盖所有原失败项，含墙挡幽灵/投射物、伤害带CD、炸弹、教学及三次重开；不宣称一次全量89/89。
- 开发阶段初次EditMode325/329暴露共享Boss甲、浮点到期和旧计数，已修复。首次PlayMode输入沙箱清理导致旧UI Action残留，已在新测试Setup/TearDown处销毁旧EventSystem并Dispose会话。一次定向job `5cbe2d1e02134229ba43aa5c4cd3ef52`在编译未结束时启动，0测试/120秒初始化失败并取消，不计通过或产品失败。
- 新增3个PlayMode通过真实生产会话与输入，验证一刀自然斜列多杀、抬笔后后来敌人触墨死亡、90秒前无炸弹及绕划/自然消失不扣血。后段场景为隔离配方清理无关前组，不冒充真人完整90秒试玩。
- 保留并目检`blade-before.png`、`ink-queue-before.png`、`bomb-safe-route.png`；删除本任务空白冗余after截图。旧任务截图被测试重写的部分在收尾恢复基线，不修改历史证据。
- Bootstrap冒烟见`bootstrap-smoke.json`：MainMenu、CONFIG_RUNTIME_READY schema18/content0.22.0、tables36/records978/primary381/groups74、Registry76；`console-smoke.json`错误/警告0。退出Play并返回Bootstrap，EditorSettings恢复起始选项。
- 本轮未构建APK/执行Android主观舒适度验证，不实现AA5阶段/短周期导演；下一项T699AA5 READY。未新增未解决缺陷。

## 保留与提交

- 保留起始用户包锁文件和两份恢复场景文件，不暂存；最终按起始SHA256复核。Unity自动生成新测试meta，不手改YAML。
- 文档集中更新后按白名单审计、显式暂存，单次提交`T699AA4: add opening encounters and baseline kill costs`。

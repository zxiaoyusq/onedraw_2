# T699AA2：怪物主体尺寸与碰撞边界

## 起始状态与白名单

- 2026-09-17，首个可执行READY为T699AA2，依赖T699AA1 DONE；仅执行本任务。
- Git基线仅扫描一次：保留用户`Packages/packages-lock.json`修改和未跟踪`Assets/_Recovery/0 (1).unity`及其`.meta`，不暂存、不覆盖。
- 预计白名单：新增Actors纯尺寸规则与Presentation运行时尺寸装配；`ProductionBattleWorld.cs`及必要的`EnemyBehaviorView.cs`、`Physics2DStrokeHitQuery.cs`接线；对应EditMode/PlayMode测试与Unity生成meta；直接受影响的既有配置快照/生产交互测试。
- 配置白名单：权威`Design/Config/GameConfig.xlsx`、模板镜像、Schema、Runtime DTO/兼容性与语义校验、ConfigExporter语义校验/测试；通过导出器更新JSON/hash/ConfigIds/样例。只新增尺寸与边界参数/业务说明及必要版本元数据，不调整HP/伤害/速度/阶段/模板/技能CD。
- 文档白名单：TASKS、PROGRESS、ENDLESS_EXPERIENCE_PLAN、TECH_SPEC、CONFIG_SCHEMA、CONFIG_PIPELINE、DECISIONS、ASSET_INTEGRATION（资源消费规则变化时）、project-index、必要BUGS及本目录证据。临时作者脚本/图片分析/日志放`artifacts/tmp/T699AA2`。
- 禁止修改现有PNG、动画、Prefab、Scene、Registry、Packages、ProjectSettings；测试导致的历史截图/Editor设置漂移应恢复。
- 验证：工作簿编辑前后定向渲染/保留检查、同源导出与漂移门、ConfigExporter与全量EditMode、尺寸/边界生产测试及关联PlayMode；真实Editor截图目检。不声称完成Android手感、导演和路线任务。

## 结果

- 起始HEAD：`9edbc9f30ee2d8047ac8d35483524b8427e8c024`。
- Enemies追加6个主体字段（目标参考高度、首帧区域中心X/Y、宽高比例、接触内缩），中文表头/业务描述同步。7种非Boss真实素材并排验证，8种配置（含当前未开放Boss）通过纯尺度规则测试。轮车/鱼妖120、符蝠/炸弹100、幽魂150、石龟180、魂偶210、Boss220参考像素。
- 首帧局部矩形只缓存一次；动画换帧/池复用不追随Sprite包围盒。普通主体框与内缩接触盒分离；墙、墨、伤害带和导演占位采用主体中心。弱点抵消素材缩放，炸弹CircleCollider与红圈共用现有72半径，反弹弹体用精确几何避免AABB角落误判。
- 未调整HP/伤害/速度/阶段/模板/CD；不宣称群间距、队形/路线、入场公平窗或主观爽感完成。现有正缩放轴对齐资源为支持边界；普通场域仍以最大半边近似主体半径，不是逐像素判定。

## 配置与工作簿验证

- 使用Spreadsheets技能的artifact-tool编辑权威工作簿，保留已有样式并渲染变更区。临时唯一构建脚本`artifacts/tmp/T699AA2/update.mjs`，保留检查`workbook-preservation.json`；均为任务临时产物，不是运行时依赖。
- 无关单元格值/公式及38Sheet的冻结、数据验证、条件格式、合并和保护无漂移。原生表范围原已漏列/漏行，定向修正TblEnemies `A4:N11→A4:U12`及TblFieldDictionary `A4:J252→A4:J386`；表名/样式保留。变更区图像已目检，公式错误扫描0。
- schema16/content0.20.0-sample；37数据表936条、380字段说明、390可见中文表头、120枚举、35组411个ID，Runtime主索引366/分组65，Registry76键（43/17/15/1）不变。
- 工作簿与镜像均162456字节，SHA-256 `9cbe8f426a52a15444ee53354319513221965082d45997dec1b5e33550781d48`。
- content hash `8b8e6c91c7dd6a8ff0b8aaf10f42b595a1bde542d921205112274db91786ea1a`；JSON329089字节、SHA-256 `61d8087a205703481ca674ad2b9f25132e2a550d8499e6d863d2eacfdca2a1d8`，ConfigIds53467字节、SHA-256 `48c684e2653082d7fd7f6ec0036c80b5fbfbb2c013308745cd4e6ba3f774f282`，hash旁车65字节、SHA-256 `6d4858d096f84a2a7b5eb5b933c2084dfc54fd1fabf6ec16d5e77a302b7d6518`。均由正式导出器生成；审查样例与JSON一致。
- `Tools/CI/verify-config.sh --skip-unity --results-root artifacts/tmp/T699AA2/pipeline`退出0：ConfigExporter72/72、构建0警告/错误、三生成物确定性漂移门通过；命令本身PARTIAL_PASS，Unity证据另列，不伪报完整CI。

## Unity验证与收尾边界

- Unity6000.5.1f1真实Editor/MCP；全量EditMode310/310（新增13），见`editmode.json`。
- 专项生产2/2，见`playmode-focused.json`。开发首轮因原生BoxCollider的Unity假null与`??`差异失败，改用Unity显式空值判定后通过；保留`playmode-development.json`，不计通过结果。
- 全量PlayMode完成83项，6项旧配置日志快照失败，见`playmode.json`；该MCP失败任务只保留完成数/失败明细，最终result为空。失败均为schema15/content0.19/930或旧hash断言；修正6个测试文件后T600/T610/T620/T650复核4/4、ConfigPipeline复核3/3，见`playmode-retest.json`和`playmode-config.json`。不宣称单次全量83/83。
- 生产回归包含主体接触掉血、墙挡怪/挡弹、幽灵显形、炸弹、刀实时划中/留墨、双指技能、教学、无尽和重开生命周期。`body-lineup.png`为实际Game View的7怪尺寸检视（非新刷怪队形），已目检；移除暂停遮罩仅改测试截图步骤。
- 配置负例主动注入schema999产生预期CFGRT003，见`console.json`；清理该测试日志后执行Bootstrap→MainMenu冒烟，加载schema16，Console错误/警告0，见`bootstrap-smoke.json`和`console-smoke.json`。结束回Bootstrap非Play，Editor测试选项通过Editor API恢复起始值。
- 最后逻辑变更后复用已通过EditMode/.NET结果；随后仅测试快照、截图步骤及中文注释修正，定向PlayMode完成复核。文档集中更新，不重跑无关昂贵测试。
- 保留用户文件起始SHA-256：Packages锁文件`85380b6b01fd36d0200ea9cbd31e10e761be1bf91ab36bb341595f952974111a`；恢复场景`de0c308d5682247114ecb2dde127668ca3650b547e666c8e864c53539f454528`；恢复meta`e8d4ec239c5ed7f997d03c7522f28b173944af3977109997a802601c595f1f3b`。最终审计按这些值确认保留，历史测试截图漂移恢复为起始HEAD版本，不纳入本提交。
- 下一任务T699AA3置READY，本次不继续实现。未构建APK/执行Android真机测试，无新增未解决产品缺陷记录。

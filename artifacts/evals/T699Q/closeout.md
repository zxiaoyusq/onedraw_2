# T699Q 收尾证据

## 起始状态

- 基线提交：`5ddcfdfa T699P: block enemies and projectiles with square wall`。
- 分支：`main`。
- 工作树：干净，没有需要保留的用户修改或删除项。
- 起始任务：`T699Q READY`，依赖`T699P DONE`。

## 预计改动白名单

- 权威配置及镜像：`Design/Config/GameConfig.xlsx`、`config/一笔镇妖_游戏配置表模板.xlsx`；电子表格交付副本为`outputs/T699Q/GameConfig.xlsx`。
- 配置合同、导出器及生成物：`config/schema/gameplay.schema.json`、`config/examples/gameplay_config.sample.json`、`Tools/ConfigExporter/`、`Assets/_Game/Config/Generated/`、`Assets/_Game/Scripts/Config/`，以及因Schema、版本、字段、文案和计数变化必须同步的既有配置测试。
- 圆形场域、冷却与接线：`Assets/_Game/Scripts/Fields/`、`Assets/_Game/Scripts/Skills/`、`Assets/_Game/Scripts/Bootstrap/`、`Assets/_Game/Scripts/Presentation/`及对应程序集引用；仅允许实现圆阵Tick、三种特殊笔势独立CD、状态快照和只读HUD表现。
- 测试：`Assets/_Game/Tests/EditMode/T699Q/`、`Assets/_Game/Tests/PlayMode/T699Q/`、对应`.meta`，以及因配置版本、程序集引用或生产接线变化必须同步的既有测试。
- 文档与索引：`docs/CONFIG_SCHEMA.md`、`docs/CONFIG_PIPELINE.md`、`docs/DECISIONS.md`、`docs/TASKS.md`、`docs/PROGRESS.md`、`docs/PROJECT_STRUCTURE.md`、`docs/TECH_SPEC.md`、`docs/TEST_PLAN.md`、`project-index.yaml`。
- 本任务证据：`artifacts/evals/T699Q/`，包含配置、Unity测试和真实Battle截图摘要。

## 明确不做

- 不实现隐身幽灵、炸弹怪、无尽导演、教学/菜单/结算终局改造或第四种特殊笔势。
- 不允许多个同类场域并存，不让CD卡点击释放技能，不让UI拥有冷却数值，不给三种笔势增加能量消耗。
- 不在Inspector、Scene或Prefab中保存圆阵伤害、Tick间隔、技能CD、显示文案或状态反馈时长。

## 验证摘要

- 配置：正式工作簿、模板镜像与交付副本均为131,618字节，SHA-256均为`bb9f02b71085d8dcfa33f44da674e422c24c196857ceb752ab9d2e32fb9e65de`。严格生成物漂移验证通过：schema 11、content `0.11.0-sample`、hash `e909d802b98f0b2dcfe12b98ae4f88f70f366509ab293d0d8ceccdc5673cd64e`、31表772条、30组371个ID常量。ConfigExporter最终64/64通过。
- 工作簿：32个Sheet全部通过artifact-tool渲染目检；新增`SkillEffects.fieldId`及`PersistentFields`圆阵列继承既有标题、表头、斑马纹和数字格式。公式错误扫描匹配0项；关键区域结构见`workbook-inspect.ndjson`，扫描结果见`workbook-formula-errors.ndjson`，32张渲染SHA-256见`workbook-render-index.tsv`。
- T699Q EditMode：任务`c719cf256de94233bf43bc2e2fa2aff4`，3/3通过，覆盖圆阵几何/Tick、三技能独立CD、效果失败不启动CD、拒绝不重置及非射线HUD四态。
- T699Q生产PlayMode：任务`58866a22f1b14ee6944e5233d199a5d2`，1/1通过；从Bootstrap→MainMenu→Battle经InputSystem真实画圆，验证区域进入/离开/暂停、CD拒绝不替换、普通笔迹继续完成、HUD不阻挡与Restart复位。
- 兼容回归：T699O/T699P EditMode任务`952625bc4846464f9fc42d38b4a0c867`为8/8，PlayMode任务`0e861585ea364a42b29a4835a7de8a01`为4/4。
- 最终完整回归：EditMode任务`741f3cc98ab94804b1f16e0ffec33d7e`为237/237；PlayMode任务`935b26a485e74c1687f184ac5a8aa405`为64/64。PlayMode第一次域重载任务在0/64执行前失去Test Runner状态，已清理并重启，不计入产品测试结论；测试期预期日志清理后Console Error/Warning为0。
- 真实Battle视觉：`production-circle-cooldown.png`为1663×871 RGBA，显示圆阵覆盖敌群、Circle卡处于冷却且三张卡位于底部；SHA-256为`9bd10b194684012ee3e81672f10dcf9dc62161e58becd428c00f5a05bb095fb7`。截图后已退出Play并清除临时关卡解锁、BattleLaunchContext及PlayerPrefs。
- 最终结论：PASS。未实现T699R幽灵/炸弹、T699S无尽导演或T699T终局入口改造。

## 保留的用户改动

- 起始工作树无用户改动；最终审计应保持除白名单外无差异。
- 全量测试曾改写`ProjectSettings/EditorSettings.asset`和T699J旧截图；两者已按起始基线恢复，未纳入T699Q。

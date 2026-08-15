# T699R 收尾证据

## 起始状态

- 基线提交：`20f46e91 T699Q: add circle field and gesture cooldown HUD`
- Git 状态：干净；无需要保留的用户改动。
- Unity 版本：`6000.5.1f1`
- 当前唯一 READY 任务：`T699R`

## 预计改动白名单

- `Design/Config/GameConfig.xlsx`
- `config/examples/gameplay_config.sample.json`
- `config/schema/gameplay.schema.json`
- `config/一笔镇妖_游戏配置表模板.xlsx`
- `Assets/_Game/Config/Generated/**`
- `Assets/_Game/Scripts/Actors/**`
- `Assets/_Game/Scripts/Bootstrap/**`
- `Assets/_Game/Scripts/Combat/**`
- `Assets/_Game/Scripts/Config/**`
- `Assets/_Game/Scripts/Levels/**`
- `Assets/_Game/Scripts/Presentation/**`
- `Assets/_Game/Config/Registry/AssetRegistry.asset`
- `Assets/_Game/Art/UI/Fonts/OneStrokeDemonUI-Regular.ttf`
- `Assets/_Game/Art/UI/Fonts/OneStrokeDemonUI.charset.txt`
- `Assets/_Game/Art/UI/Fonts/Resources/Fonts/OneStrokeDemon UI Chinese SDF.asset`
- `Assets/_Game/Art/UI/Fonts/Resources/Fonts/OneStrokeDemon UI Latin SDF.asset`
- `Assets/_Game/Scripts/Editor/Localization/LocalizationFontAssetAuthoring.cs`
- `Assets/_Game/Tests/EditMode/T699R/**`
- `Assets/_Game/Tests/PlayMode/T699R/**`
- 因配置 Schema/DTO 变化而必须同步的既有配置加载、导出与回归测试
- `Tools/ConfigExporter/**`
- `outputs/T699R/GameConfig.xlsx`
- `artifacts/evals/T699R/**`
- `docs/TASKS.md`
- `docs/PROGRESS.md`
- `docs/DECISIONS.md`
- `docs/CONFIG_SCHEMA.md`
- `docs/CONFIG_PIPELINE.md`
- `docs/ASSET_INTEGRATION.md`
- `docs/PROJECT_STRUCTURE.md`
- `docs/TECH_SPEC.md`
- `docs/TEST_PLAN.md`
- `project-index.yaml`

## 验证摘要

- 配置：`schema=12`、`content=0.12.0-sample`、content hash `d6ec1741b2743a429acd38c3b5711e82e58b608c4f034ac2d8cafab563ba546e`；32个数据表、800条记录、31组380个ID常量。ConfigExporter全量64/64通过，默认只读漂移门与三生成物同源检查通过。
- 工作簿：正式源、模板镜像和交付副本均136,927字节，SHA-256均为`1754123501b7f6048e35f8a8d597ab62b9afda22cd71321b0edb59d70c67605d`；33个Sheet全部渲染目检，公式错误扫描为0。
- 字体：新增“爆裂”后，固定上游提交与SHA保持不变；交付子集125,424字节、SHA-256 `31474c152ac9141d1f966f4c8a7443fcab2d37fd2ab16a0a6a1bca5529a692eb`，294个Unicode码点；Chinese/Latin静态TMP资产重建，中文fallback包含新字符。
- Registry：76键全部通过，分类为43 Prefab、17 Sprite、15 AudioClip、1 Scene；`enemy_bomb_hazard`绑定实际鬼火Sprite。
- 专项：T699R EditMode 4/4、PlayMode 3/3通过。最终全量EditMode 241/241（作业`522a044ad5b246c8afee4efac766627b`，27.708秒）和PlayMode 67/67（作业`b98331ba29fe4b5a896295f19115a545`，85.810秒）通过。
- 玩家路径：生产Bootstrap战斗验证隐藏幽灵位置环、炸弹危险环、直接笔迹危险优先、方墙/圆阵显形、自然非击杀移除与回池复位；证据`stealth-bomb-visibility.png`为1920×1080，SHA-256 `22cffece538fae6e37a40e0b63a456c3502bd784880b0db247c62183ada39fa8`。
- Unity最终恢复`Bootstrap.unity`，Console Error/Warning为0。全量测试中首次PlayMode域重载作业在0项执行前卡住，清理孤儿作业后的有效重跑67/67全绿，不影响产品结论。
- 白名单扩展仅包含新增中文文案所需字体/TMP重建和全量回归中必须同步的旧断言；历史T699J截图与Editor设置测试副作用已恢复基线，无用户改动被覆盖。
- 结论：PASS。未提前实现T699S无尽导演、T699T教学/结算或其他特殊怪。

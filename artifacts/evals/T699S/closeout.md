# T699S 收尾证据

## 起始状态

- 基线提交：`2239d976 T699R: add stealth ghost and bomb hazard`
- Git 状态：干净；无需要保留的用户改动。
- Unity 版本：`6000.5.1f1`
- 当前唯一 READY 任务：`T699S`

## 预计改动白名单

- `Design/Config/GameConfig.xlsx`
- `config/examples/gameplay_config.sample.json`
- `config/schema/gameplay.schema.json`
- `config/一笔镇妖_游戏配置表模板.xlsx`
- `Assets/_Game/Config/Generated/**`
- `Assets/_Game/Scripts/Config/**`
- `Assets/_Game/Scripts/Levels/**`
- `Assets/_Game/Scripts/Bootstrap/**`
- `Assets/_Game/Tests/EditMode/T699S/**`
- `Assets/_Game/Tests/PlayMode/T699S/**`
- 因配置Schema、关卡ID、记录数和生产模式变化必须同步的既有配置/关卡/入口回归测试
- `Tools/ConfigExporter/**`
- `outputs/T699S/GameConfig.xlsx`
- `artifacts/evals/T699S/**`
- `docs/TASKS.md`
- `docs/PROGRESS.md`
- `docs/DECISIONS.md`
- `docs/CONFIG_SCHEMA.md`
- `docs/CONFIG_PIPELINE.md`
- `docs/PROJECT_STRUCTURE.md`
- `docs/TECH_SPEC.md`
- `docs/TEST_PLAN.md`
- `project-index.yaml`

## 实际白名单补充

- `Assets/_Game/Art/UI/Fonts/FONT_SOURCE.md`
- `Assets/_Game/Art/UI/Fonts/OneStrokeDemonUI-Regular.ttf`
- `Assets/_Game/Art/UI/Fonts/OneStrokeDemonUI.charset.txt`
- `Assets/_Game/Art/UI/Fonts/Resources/Fonts/OneStrokeDemon UI Latin SDF.asset`
- `Assets/_Game/Art/UI/Fonts/Resources/Fonts/OneStrokeDemon UI Chinese SDF.asset`
- 原因：第二关显示名新增“无”“尽”，T610静态字符合同要求从固定上游重新子集化字体并由Unity作者工具重建TMP资产；没有改变字体来源、授权、运行时动态策略或Registry。
- 受配置版本、记录数、关卡模式及生产导演自动运行影响的既有EditMode/PlayMode测试，均限于`Assets/_Game/Tests/**`的明确回归文件；没有新增独立PlayMode目录，生产验收复用历史T530文件并增加`T699S`分类。

## 验证摘要

- 配置源：schema `13`、content `0.13.0-sample`、content hash `635231d8d8bb189b50945d818603a719d7d6aa8e14b0368c1894fb2fa17361dd`；36个数据表、876条记录、34组373个ID常量。
- 生成物只读门：`CONFIG_GENERATED_VERIFY_PASS`；JSON 306,108字节，hash旁车65字节，ConfigIds 48,557字节。ConfigExporter全量64/64通过。
- 工作簿：权威源、模板镜像与`outputs/T699S/GameConfig.xlsx`均为153,867字节、SHA-256 `8d60f98c6f88a4f3a91da8eeb13da32471047633bd7c42ae14183db149c314eb`，三份字节一致。37个Sheet完成结构检查；README、Levels、EndlessStages、EnemyPools、EncounterTemplates、EncounterSlots、FieldDictionary完成最终渲染目检；公式错误搜索0项。
- 配置文档质量：363条FieldDictionary业务说明、117条Enums说明、373个中文字段名和32个枚举引用字段通过导出器质量测试；不存在占位说明。
- 字体：字符清单296字；Latin 96字/512×512静态单图集，中文fallback 200字/1024×1024静态单图集。TTF 125,816字节、SHA-256 `5241ce1228adc8f6f1694777f098a6d71b96622fa6c20961883dd496f306bca7`；Unity作者工具输出`T610_FONT_ASSETS_READY primary=96 fallback=200 total=296`。
- T699S纯规则EditMode：3/3通过。同配置/种子/外部事实的180秒双模拟序列完全一致；600秒模拟进入第四阶段，遭遇数持续增长，最大活动数18、最大炸弹数1，炸弹重叠、Circle占位、反应距离和危险连续模板违规均为0；强制容量/Circle阻塞场景没有绕过门且没有死锁。
- 最终Unity全量EditMode：job `8f6f0a2b0e75404cbf76fce7917e8a61`，243/243通过，失败0、跳过0。
- 最终Unity全量PlayMode：job `25eecff3c332408d8f42b3488b4708a9`，67/67通过，失败0、跳过0。生产第二关实际装配Endless导演、产生敌人、不会自动Victory；暂停冻结导演时间，Restart创建新会话。
- Unity 6000.5.1f1最终刷新编译成功；测试预期的schema 999拒绝日志与Test Runner保存提示在结果确认后清理，最终Console Error/Warning为0。
- 测试运行临时改写的`ProjectSettings/EditorSettings.asset`、T699J/T699R既有截图及表格检查旁车均按本任务干净基线恢复或删除，未进入白名单或提交。
- 明确未做：未重命名`lv_002_cave`、未修改存档格式/最佳纪录、未重做教学/菜单/结算、未启用Boss压力模板、未实现连接线；这些仍归T699T或未来任务。
- 结论：T699S验收通过；T699T成为唯一下一READY内容任务。

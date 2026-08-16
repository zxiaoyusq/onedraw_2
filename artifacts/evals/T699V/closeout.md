# T699V 收尾证据

## 起始状态

- 基线提交：`c1b47d24 Adjust UI font scale ratios`
- Unity版本：`6000.5.1f1`
- 用户请求：修复整体画面偏灰，并统一补齐SpriteAtlas的sRGB设置。
- 起始保留改动：`config/~$一笔镇妖_游戏配置表模板.xlsx`为用户已有未跟踪Excel临时锁文件，本任务不修改、不暂存、不回退。
- T700保持`READY`；新增T699V作为其前置原子热修复，完成后下一任务仍为T700。

## 预计改动白名单

- `Assets/_Game/Scripts/Editor/Art/T630ArtAssetAuthoring.cs`
- `Assets/_Game/Scripts/Editor/Art/T690FireFishAnimationAuthoring.cs`
- `Assets/_Game/Scripts/Editor/Art/T694MoyanAnimationAuthoring.cs`
- `Assets/_Game/Scripts/Editor/Art/T695EnemyDeathVfxAuthoring.cs`
- `Assets/_Game/Scripts/Editor/Art/T699KBattleBackgroundAuthoring.cs`
- `Assets/_Game/Art/SpriteAtlases/*.spriteatlasv2.meta`
- `Assets/_Game/Tests/EditMode/T630/AssetImportValidationTests.cs`
- `artifacts/evals/T699V/**`
- `docs/TASKS.md`
- `docs/PROGRESS.md`
- `docs/ART_PIPELINE.md`
- `docs/TEST_PLAN.md`

## 根因与实现

- 项目使用Linear色彩空间，源PNG Importer均为sRGB且当前背景Alpha全为255；Global Light为白色强度1，Camera没有启用会洗灰的后处理，SpriteRenderer也没有额外Tint。
- 五个SpriteAtlas作者路径用对象初始化器创建`SpriteAtlasTextureSettings`时漏写`sRGB`，布尔默认值导致全部图集`.meta`为`sRGB: 0`。源背景平均RGB `98/95/136`被错误显示为约`167/166/194`，与额外一次Linear→sRGB转换的`167/164/193`吻合。
- T630通用作者工具及T690火鱼、T694墨衍、T695死亡特效、T699K背景专用作者工具全部显式设置`sRGB = true`；新增`Repair Sprite Atlas Color Space`菜单，仅修复现有五个图集而不重建Prefab、Registry或配置。
- `AssetImportValidationTests`现在对Backgrounds、Characters、Enemies、UI、VFX逐一断言`importer.textureSettings.sRGB == true`。Unity Editor作者菜单实际运行并输出`SPRITE_ATLAS_COLOR_SPACE_PASS atlases=5`，五个`.meta`均变为`sRGB: 1`。

## 验证摘要

- T630专项EditMode：`5/5`，见`editmode-results.xml`。
- 最终全量EditMode：`251/251`，见`full-editmode-results.xml`。
- 最终全量PlayMode：`69/69`，见`full-playmode-results.xml`。
- 真实Metal Game View：主菜单非遮罩背景区域平均饱和度`31.7%`，接近源PNG的`32.8%`，修复前战斗证据为`16.7%`；截图见`main-menu-srgb.png`，SHA-256为`8d53adce260a395f5beecb84dab63e87a91f2fedb127ac51a30d3204a72ba87b`。
- 工作簿、受管JSON/hash/ID、玩法代码、Scene、Prefab、Registry、Packages和ProjectSettings均未修改，因此未运行配置导出器或平台构建。
- PlayMode结构化结果为69/69；结果完成后Unity Connect自身曾输出一次`services-gateway`配置异常，不来自项目程序集且不影响测试结果，本任务不宣称最终Console零错误。

## 用户改动保护

- 起始已有的Excel临时锁文件未被本任务修改、暂存或回退；提交后继续保留在用户工作区。

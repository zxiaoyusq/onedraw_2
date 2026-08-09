# T699K Closeout

## 起始状态与白名单

- 起始HEAD：`792095c7 T699J: add triangle slow field VFX`。
- 起始工作树：clean，没有需要保留的用户改动。
- 外部输入：`一笔镇妖 主视觉 02.psd`，2868×1320、20,352,737字节、SHA-256 `d48d7fe038b78aa860fd0abab64235f0e5bd67136ea401b9fb81730c0e2ac0ab`；独立“场景”图层导出完整背景4318×1992、SHA-256 `5ca27ad6e301dad945c72b94fba742d924ee3833c1855ac43532dd05559dea4b`。
- 预计白名单：权威工作簿、模板镜像、交付副本、配置预览、审查样例、受管JSON/hash/ConfigIds及冻结版本/记录/Registry计数测试；新背景PNG、Importer meta、Background Atlas与Canonical Registry；背景固定/滚动表现脚本、生产装配及直接相关EditMode/PlayMode测试；`artifacts/evals/T699K/**`、`outputs/T699K/**`；`docs/TASKS.md`、`docs/PROGRESS.md`、`docs/DECISIONS.md`、`docs/CONFIG_SCHEMA.md`、`docs/CONFIG_PIPELINE.md`、`docs/ASSET_INTEGRATION.md`、`docs/ASSET_SOURCES.md`、`docs/CONTENT_AUTHORING_GUIDE.md`和`project-index.yaml`。
- 明确不改：敌人/玩家移动、关卡时限、镜头、碰撞、输入、战斗数值、Scene、Packages、ProjectSettings和微信SDK。

## 验证摘要

- 工作簿：31个Sheet全部渲染目检；README、Global、Levels、AssetManifest重点范围无截断或错位；公式错误扫描0。权威源、镜像和`outputs/T699K/GameConfig.xlsx`均为126,681字节，SHA-256 `c7b2535373dc4e4457eae6d428f8ce0946e5ba70724b056b5610e79e072da60b`，字节一致。
- 配置：schema 7/content `0.7.2-sample`，30表778条，content hash `091db653fc0b688ec3861241a2a2b9bd5ef25405b74c653d737e65d02dde3f1f`；JSON 266,053字节，ConfigIds 29组390个稳定ID。只读生成物漂移门通过，ConfigExporter 64/64通过。第一次更新门准确暴露旧冻结hash/ID/样例断言，完成同源更新后最终全绿。
- Unity作者工具：`T699K_BACKGROUND_AUTHORING_PASS`；新背景以100 PPU、Single、FullRect、Clamp、Bilinear、无MipMap、CompressedHQ、4096 Max Size导入，Background Atlas可绑定；Canonical Registry精确为80键/45 Prefab/17 Sprite/17 AudioClip/1 Scene。
- 专项：T699K EditMode 3/3、生产PlayMode 1/1。固定模式保持一个Sprite按参考宽高XY拉伸且不移动；滚动模式预建三块等比高度镜像图块，长时间推进后仍连续覆盖且不创建新对象。
- 全量：Unity EditMode 229/229、PlayMode 63/63；全量顺序下没有复现BUG-0011。测试输出中的schema 999拒绝日志和Test Runner清理Warning属于既有负例/框架预期，Test Runner结论为全绿。
- 视觉：1920×1080 Metal前帧`scroll-before.png` SHA-256 `b93da3163f87cb905de7e9ae3a955e5f73e8a08ec792779e4d0ac42938fec808`，推进后`scroll-after.png` SHA-256 `202baa9c454cba1ea50288b8ec9f5e07791c4309d0684b88f2d241e23809c468`；人物保持原位，背景向左展示右侧新区域，无黑边、空洞或可见断缝。
- 最终只读审计按上述路径白名单执行；起始工作树无用户改动，因此提交后不应保留未暂存产品改动。未修改Scene、Packages、ProjectSettings、微信SDK、玩法数值、镜头、碰撞或输入。

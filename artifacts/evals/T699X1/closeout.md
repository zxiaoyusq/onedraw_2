# T699X1 Closeout

## 起始状态与范围

- 起始分支：`main`
- 起始提交：`29a2a29ee789445018e34dc6eda9e32b40fe4a4d`
- 起始工作树：干净；没有需要保留的用户改动。
- 原子目标：把`3/Down`全体减速替换为`2/PinchIn`，规避安卓系统三指截图冲突；保留原技能、Buff、CD和新刷怪继承效果。
- 白名单：三份工作簿与T699X1交付副本、配置Schema/导出器/DTO/生成物、直接Input/Combat/Bootstrap/Presentation接线、受影响测试、本目录证据、`TASKS/PROGRESS/CONFIG_SCHEMA/CONFIG_PIPELINE/DECISIONS/TEST_PLAN/GAME_DESIGN_MVP/MVP_SCOPE/TECH_SPEC/PROJECT_STRUCTURE`与`project-index.yaml`。
- 明确不做：Scene、Prefab、Registry、HUD布局、教程表现、玩家可见文案、敌人、关卡、无尽导演、减速倍率/持续时间/CD数值。

## 实现与配置摘要

- 权威签名：`2/Down -> skill_square_wall`、`2/PinchIn -> skill_triangle_slow`、`2/Up -> skill_circle_field`；旧`gesture_three_down_slow`不存在于当前配置和生成常量。
- PinchIn精确要求两指，按配置校验加入/释放时间、指距总收缩、每指向心投影、中心漂移、偏轴、方向角与80–360参考像素起止指距；三指、平行、短距、单边和整体偏移均拒绝。
- schema/content/hash：`15` / `0.16.0-sample` / `065c3ba26022037c28de8bf21fdebc08b0ecae980c8d16807a897b29fe5ada4f`。
- 配置规模：37个数据表、908条记录、374条FieldDictionary、120个Enums值、35组389个稳定ID常量。
- 工作簿：三份均158,317字节，SHA-256 `36624f468267f42572d41a62c88ff9fcef9ac0cfb724537ee4261573a3027aef`；38个Sheet全量渲染目检，公式错误扫描0项。
- 受管JSON：315,901字节，SHA-256 `cd1461be9dd24f94f9ee9eccd99011bc53121fcae17dd20a97bffd87bcee30ea`。
- `ConfigIds.g.cs`：50,688字节，SHA-256 `b56b0353229f9306403f40d8f3308d0586a2f24f825573f0822e5646a8a88ff1`。
- 全量PlayMode发现T699Q自动帧时间与手动测试时间混用的竞态；测试改为从手势开始禁用驱动并显式推进，定向1/1及最终全量通过，生产圆阵逻辑未改。

## 验证摘要

- `Tools/CI/verify-config.sh --skip-unity`：PASS；ConfigExporter 64/64，生成漂移0，编译0警告/0错误。
- T699X1 EditMode：9/9 PASS；`editmode-targeted.xml` SHA-256 `d0b5c3d4b0456e92cc5483dd688096f849ccb56d60e92b285d595704c44754e8`。
- T699X1 PlayMode：2/2 PASS；`playmode-targeted.xml` SHA-256 `d87e99428801bdec9699eb60f932040c3fe09b458f56b1364160451e4bee85f2`。
- 全量EditMode：261/261 PASS；`editmode-full.xml` SHA-256 `e4b96671be0a2ffe0ae20f075c4be155bd24bf5737514c41ad8ae3110f58ed6a`。
- 全量PlayMode：70/70 PASS；`playmode-full.xml` SHA-256 `da3d4a48a07e5b7c1eede3baaa4192ed0efe101bf4168e040f2289e30b5d698c`。
- Unity：6000.5.1f1，当前编辑器执行；产品Scene、Prefab、Registry与ProjectSettings最终均无任务改动。

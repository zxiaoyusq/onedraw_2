# T699Z1：刀架势实时切割与反馈分层

## 起始状态与计划

- 用户确认先实现刀的实时命中/切割反馈，笔的持续涂鸦与留墨伤害作为下一独立任务 T699Z2。
- 起始 HEAD：`ed62c8d3cfccdce7efb745ff889bf19dd53a10ed`；Git 工作区干净，无需保留的用户改动。该基线只记录一次。
- 先登记 T699Z1 为首个 READY，依赖已 DONE 的 T699Y；执行期间只有 T699Z1 为 IN_PROGRESS。T699Z2 BACKLOG，T700 后移并依赖 T699Z2。
- 步骤：补纯规则/生产路径测试；实现受双指仲裁保护的增量命中及去重；配置独立刀光与音效/反馈；Unity 实际场景验证与全量回归；一次集中更新文档和审计后提交。
- 验收：单指仲裁确认后在抬手前命中，抬手不重复扣血；短划正常结算；双指加入窗口内不得误伤；蓄力、炸弹、幽灵、投射物与暂停/重开正确；刀光短促、命中反馈分层且输入不受顿帧阻塞。真机主观手感单独标注，不以自动化代替。
- 不做：笔的持续留墨伤害/无限涂鸦、新美术动画资源、实体切片、新敌人/技能/关卡、平台发布、T700 回归矩阵任务。

## 预计改动白名单

- `Assets/_Game/Scripts/Input/StrokeInputCollector.cs`、`StrokeSampler.cs`，新增增量笔迹纯规则类型及对应 Unity `.meta`。
- `Assets/_Game/Scripts/Combat/StrokeHitResolver.cs`、`StrokeHitQuery.cs`、`Physics2DStrokeHitQuery.cs`、`HitRecord.cs`、新增实时笔迹去重/增量查询类型及 `.meta`（按实际需要收敛）。
- `Assets/_Game/Scripts/Bootstrap/BattleCompositionRoot.cs`，必要的生产战斗世界接入。
- `Assets/_Game/Scripts/Presentation/StrokeTrailView.cs`、`StrokeTrailSettings.cs`、`StrokeTrailSettingsFactory.cs`、`StrokeTrailPool.cs`、`CombatFeedbackService.cs`、`CombatFeedbackRuntime.cs`。
- 配置源 `Design/Config/GameConfig.xlsx` 及示例镜像；配置 Schema、DTO、兼容版本、导出器校验（仅本任务必要合同）；导出器生成 JSON/hash/ConfigIds 与审查样例。
- EditMode/PlayMode 的 T699Z1 新测试及直接受影响旧测试；ConfigExporter 配置快照测试；Unity 自动生成的测试目录/脚本 `.meta`。
- `docs/TASKS.md`、`PROGRESS.md`、`GAME_DESIGN_MVP.md`、`MVP_SCOPE.md`、`TECH_SPEC.md`、`CONFIG_SCHEMA.md`、`CONFIG_PIPELINE.md`、`DECISIONS.md`、必要时 `BUGS.md`、`project-index.yaml`。
- 本目录 `closeout.md` 及真实 Unity 截图/测试证据；作者临时文件只在被忽略的 `artifacts/tmp/T699Z1/`。
- 不允许 Scene/Prefab/ProjectSettings/Packages 或既有美术资源漂移；Registry仅允许下文事先登记的4个音频引用替换。

## 验证摘要

- 结果：T699Z1 DONE；T699Z2 READY；T700保持BACKLOG。本次没有实现普通笔迹持续伤害。
- 最终验证边界为四个PCM资源导入绑定后，视觉复核又修正3条Global说明的换行/行高与尾长字段业务解释并同源重新导出；此后产品产物冻结，只补文档与证据。改动了内容hash，所以没有复用之前的Unity全绿结果，重新运行完整计划。
- ConfigExporter：67/67，47个非法配置样本，构建0 warning/0 error；`Tools/CI/verify-config.sh --skip-unity`只读漂移门通过。该CLI自身为PARTIAL_PASS，Unity独立结果如下，不把skip-unity写成单次完整门。
- 最终EditMode：279/279，失败/跳过0，job `55cec1bbe0b24babbf159d70dfffb62b`；2026-09-07 02:06:26–02:07:01（北京时间），27.100秒；原始XML见`editmode-results.xml`。新增纯规则5项与4个真实音频资源校验均通过。
- 最终PlayMode：全量74/75，唯一失败是T240仍匹配旧短hash的日志快照；只改该测试两处hash前缀后定向复测1/1，产品代码/配置未再变化。全量job `765cc01fb75943f4a5158b8d7260f94d`、原始XML `playmode-results.xml`，2026-09-07 02:07:41–02:10:01（北京时间），139.493秒；定向XML见`playmode-snapshot-retest.xml`。新增4项真实Touch生产测试及原有蓄力/炸弹/幽灵/投射物/教程/双指墙/暂停重开在全量轮通过；不把组合证据称为单轮75/75。
- 生产冒烟：从Bootstrap进入Play，实际Active Scene=MainMenu；配置加载schema15/content0.18.0、921records、357primaryIndexes/65groupIndexes，产品Console Error/Warning=0；停止后回到Bootstrap。
- 真实Game View截图`live-blade.png`（1663×871）已目检：刀架势青白短尾尖端可见、HUD与三张双指CD卡正常。截图来自真实Battle/Touch路径，测试为隔离接触目标冻结世界驱动；不冒充手机手动试玩或长时间性能证据。
- Android adb设备列表为空；未生成APK、未做手机听感/触感或微信四级发布验收。

### 失败复现与修正记录

- 首轮全量PlayMode为66/74：T340/T660的5个旧全长闪电分支断言与刀的新样式冲突，改为保留笔样式验证、刀短尾/宽度曲线断言；T620把人工事件时间误当真实音频冷却，改用实际未缩放等待；T699T/T699U反射调用遭遇新增重载歧义，产品方法改为不同名称保持既有入口。修正后受影响集合18/18，之后音频版本曾单轮75/75；最终说明修订版按上文全量74/75加快照定向1/1记录，不用隔离结果冒充全量。
- 配置非法样本最初误填JSON数字而样本合同要求字符串，修正样本类型后67/67；未放宽验证器或删除失败测试。
- 末次字段业务说明校正后，导出器先成功重生成、3项旧content hash快照按预期失败；同步显式快照并再次执行只读漂移/67项全量通过，没有删除或放松断言。
- 收尾发现原15个音频键全部绑定静音占位，追加下文限定作者资源后重新执行最终全量EditMode/PlayMode。测试直接读取PCM，校验非静音、峰值未裁切、首尾为0、可确定性重生成和Registry路径匹配，不仅断言播放次数。
- PlayMode故意构造schema999拒绝的CFGRT003属于已有负例预期；保存该测试结果后清Console再做生产冒烟，0产品错误/警告。
- 最终旧短hash断言定向job为`a35eeea0089547b080a203f2aa657188`，1/1通过、1.109秒；它实际完成Bootstrap配置与Registry加载再进入MainMenu。随后返回Bootstrap并恢复Test Runner临时设置，保留全量失败XML和定向通过XML，不覆盖或隐藏失败历史。

### 实现边界与配置身份

- 刀只查询新增采样段并整笔去重，抬手不重播；Touch保留当前0.25秒双指加入窗口，短单指释放可提交，长度/点数上限不能提前绕过仲裁。起笔架势/蓄力资格冻结，暂停或第二指撤销未提交伤害。炸弹截断后续命中、不回滚过去，刀残光无持续伤害。
- 刀光寿命0.14秒、可见尾长280参考像素、端宽比0.08由3条Global提供；刀独立样式、2条AudioCue与4条FeedbackCue共新增10条记录。双指上/下滑始终保留完整中点轨迹；笔的旧抬手直接伤害链不变。
- 普通刀命中无顿帧，弱点/破甲/击杀有分层短停顿；同级连击不会无限续停，所有音频通道冷却统一用未缩放实时时钟。音高变化来自配置区间；波形为原创离线原型素材，不在Runtime合成。
- 内容版本0.18.0-sample、schema15；38个Sheet/37数据表/921记录、374字段说明、120枚举、35组402个ID。无关原有值/公式逐格比对通过；Sheet顺序、列、合并、验证、保护、图形、冻结不变；TblGlobal和TblAudioCues仅扩大数据覆盖，名称/样式保留。关键改动范围渲染与公式扫描0错误。
- 权威/镜像工作簿：159,852字节，SHA-256 `578a3fbe428be72fb8d5d87ddfe7d4bdebc7bff97cef2cd4c7d5e99b2918442c`。
- JSON：321,162字节，文件SHA-256 `5d7f9e56c4ca6c883059e0bd5037700ccebc7130aac05f313b7b490ee6be7054`；content hash `c2b5801a0c79db51c1656409279be16acad7ef7c6f7a5c560b07180c9062a111`。
- hash旁车：65字节，文件SHA-256 `f34d9095bc8cd76747e77de749a3aafb9bba3103e4a7742b0ce838fc0a8146dc`；ConfigIds：52,430字节，SHA-256 `46f51ade844cce94379dae43d4985ff9af494b8f1e15c725a07dad8348037bcf`。
- Registry仍76键：43Prefab/17Sprite/15AudioClip/1Scene，其中4个真实PCM、11个静音键；其他Unity资产未更改。
- 原有用户改动：无；测试覆盖写入的历史截图仅保留HEAD原件，不把其他任务截图漂移混入提交。未修改ProjectSettings、Packages、Scene、Prefab、字体或图集；没有新增未解决产品缺陷，故不更新BUGS。
- 收尾白名单审计仅发现Test Runner的EditorSettings临时选项和T699R旧截图覆盖：通过Unity SerializedObject恢复起始序列化设置（enabled=1/options=0），旧截图恢复HEAD；其他变更均在白名单，无删除、Registry计数漂移或配置镜像漂移。新增Global说明只设置本次新增行换行/行高，不改变原行格式。

## 必要白名单扩展：非静音原型音效

- 收尾核查确认全部15个AudioClip键仍复用T240的静音占位资源。仅调整播放参数不能交付切割节奏，因此在当前刀手感任务内补齐4个原创离线合成的短音效；已向用户说明。
- 新增 `Assets/_Game/Scripts/Editor/T699Z1BladeAudioAuthoring.cs` 与 `.meta`，通过Unity Editor生成并导入 `Assets/_Game/Art/Audio/audio_sfx_slash.wav`、`audio_sfx_hit.wav`、`audio_sfx_talisman_hit.wav`、`audio_sfx_armor_break.wav` 及 `.meta`。
- Unity序列化更新 `Assets/_Game/Config/Registry/AssetRegistry.asset` 的上述4个既有AudioClip引用，类型/键数保持不变；相应工作簿AssetManifest说明经导出器更新。
- 同步 `docs/ASSET_INTEGRATION.md` 与资源证据。新增音频非静音/引用/可重生成测试；BGM和其余11个静音占位键不动。
- 补充明确实际涉及的 `Assets/_Game/Scripts/Input/GestureMatchResult.cs`、`Tools/ConfigExporter/Validation/SemanticValidator.cs`、`Tools/ConfigExporter/Tests/Fixtures/invalid-config-cases.json` 已包含在相应输入/配置合同范围。

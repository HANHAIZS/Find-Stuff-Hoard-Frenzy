---
id: tidy-room-level-import-validation
title: Tidy Room 第一关重制资源导入验证
status: Verified
owner: Project
created: 2026-12-01
updated: 2026-12-01
---

# Tidy Room 第一关重制资源导入验证

## Goal
验证用户提供并授权解码、重绘的第一关资源能否在当前 Unity 2022.3 Clutter Hunt 项目中显示和运行，区分原样导入与格式转换后的兼容性。

## User-visible behavior
独立导入26张Sprite；保留背景与物品的原PPU。原关卡JSON/TRLV不得误当作本项目CHL数据。通过测试转换得到25种物品、26个实例、90秒、5组目标，在现有Gameplay中预览。

## Out of scope
不替换正式1—11关，不改变目录、构建场景、正式Gameplay场景、存档或玩法代码；不重制后续149关，不发布iOS版本。

## Ownership and architecture
本次为项目所有的诊断与导入资产，不新增Architecture、运行时Controller、Command、Model或System。转换器是工作区离线测试脚本；实际加载复用 LevelPresentation / EncryptedLevelReader、FirstLevelView、StartLevelCommand 与现有LevelSystem。运行测试使用MemorySaveStore隔离存档。

## State and persistence
正式关卡目录保持原文件内容；测试时可在PlayMode内临时改变已加载目录的第一关资源键，结束前恢复。所有测试状态为内存状态。存档版本不变。

## UI, prefab, scene, and Inspector impact
- Sprite直接引用目录：Assets/Sprites/ImportValidation/TidyRoomLevel01。
- 原JSON、原TRLV和转换后的CHL：Assets/Art/DesignImports/TidyRoomLevel01Validation。
- 测试展示资源：Assets/Resources/Levels/ImportValidation/TidyRoomStudy01.asset，测试Resources键为Levels/ImportValidation/TidyRoomStudy01，不加入正式目录。
- 测试引导场景：Assets/Scenes/ImportValidation/TidyRoomValidationBootstrap.unity，仅用于在启动Gameplay前配置内存测试环境，不加入Build Settings。
- 复用已有Gameplay场景和HUD，不改变Prefab、UI层、按钮、Inspector引用或已有导入设置。生产资源原始哈希在测试前保存，结束后核对。
- 新Sprite由测试Presentation引用；运行实例由现有场景视图管理，退出PlayMode清理。

## Integrations and failure behavior
无SDK、网络或热更新改动。原格式被项目加载器拒绝属于预期兼容性结果；资源缺失、转换错误或加载失败记录诊断，恢复目录键和原场景，不以跳过校验掩盖问题。

## Performance considerations
仅为一个测试关卡加载26张Sprite。测试资产位于Resources中但没有生产启动引用；量产接入及资源包大小优化不在本次范围。测试脚本不进入运行程序集。

## Acceptance criteria
- [x] Unity实际导入26张Sprite，尺寸、枢轴和PPU读回正确。
- [x] 原JSON/TRLV与本项目格式的兼容性有真实调用证据。
- [x] 转换数据通过项目加载器和LevelPresentation校验，目标数量与26个实例一致。
- [x] 现有Gameplay在PlayMode显示全部新图，图像显示画布、变换和遮挡顺序正确。
- [x] 验证至少一个实际拾取及一轮完整收集或明确记录未通过边界。
- [x] 恢复原场景、目录键及测试环境，正式关卡文件哈希不变。

## Verification matrix
| Boundary | Evidence required | Result |
| --- | --- | --- |
| Project conventions | Scripts/validate_game_foundation_project.py | PASS — 2026-12-01，见工作区 ImportValidation/TidyRoomLevel01/verification-summary.json |
| Unity compilation | No new compiler errors | PASS — 2026-12-01，见工作区 ImportValidation/TidyRoomLevel01/verification-summary.json |
| Import | Importer / Sprite exact readback | PASS — 2026-12-01，见工作区 ImportValidation/TidyRoomLevel01/verification-summary.json |
| Original format | Actual EncryptedLevelReader invocation | PASS — 2026-12-01，见工作区 ImportValidation/TidyRoomLevel01/verification-summary.json |
| Adapted format | CHL reader / Presentation.Validate | PASS — 2026-12-01，见工作区 ImportValidation/TidyRoomLevel01/verification-summary.json |
| Runtime | Actual shared Gameplay screenshot, readback and pickup | PASS — 2026-12-01，见工作区 ImportValidation/TidyRoomLevel01/verification-summary.json |
| Regression boundary | Protected production hashes and restored scene | PASS — 2026-12-01，见工作区 ImportValidation/TidyRoomLevel01/verification-summary.json |

## Definition of Done
- [x] 导入和适配边界的证据齐全。
- [x] 规范、编译、资源和运行核验完成。
- [x] 未通过和未执行的设备核验明确列出。
- [x] 状态仅在上述要求有证据后标为Verified。

## Decision log
- 2026-12-01: 原作Sprite使用PPU 156/312；本项目uGUI按displaySize布局。转换物品displaySize为PNG画布的一半，保留原实例缩放和原Img轮廓坐标。
- 2026-12-01: coverageThreshold=0.05为当前项目导入测试采用的规则，不声称等同于原作运行参数。

## Final verification — 2026-12-01

导入、转换、Gameplay运行和UI拾取均已通过。26张Sprite（1背景+25物品）、26个摆放实例、90秒与5组目标；原JSON不匹配项目字段，原TRLV被EncryptedLevelReader拒绝，转换后的CHL经Presentation.Validate通过。

EventSystem.RaycastAll确认点击目标后，通过ExecuteEvents调用现有PointerDown/PointerClick处理器，26次收取完成整关并进入Won，剩余0件、暂存0件；使用现有3订单槽和7暂存槽，无道具、无复活、MemorySaveStore隔离存档。自动测试约19.5秒，不是玩家通关时间。

26个实例的画布尺寸、坐标、缩放、角度均读回匹配。已查看runtime-before.png与runtime-after.png。Game View截图为720×1560，但Screen尺寸读回3024×1630，不据此声称设备比例验证通过。不是物理鼠标/触控测试，手机真机未执行。

退出PlayMode，恢复Startup场景、第一关正式目录键Levels/Presentations/NewLevel01、playModeStartScene空值与Game View尺寸索引5，移除测试分辨率。35个受保护的正式关卡、Gameplay场景和Build Settings文件哈希未变化。项目规范验证通过，留有MenuNavigationSystem.cs所有权提示；Unity控制台Error查询0条，音频设备重置警告不在本轮核验范围。

证据目录：/Users/zhangshuai/Documents/ChatGPT/Hunt/ImportValidation/TidyRoomLevel01/。含import-readback.json、runtime-readback.json、ui-pickup-verification.json、runtime-before.png、runtime-after.png、environment-restored.json、protected-before.json、protected-after.json与verification-summary.json。本轮只新增独立测试资源与验证文档，没有修改玩法代码或替换正式关卡。

## Bottom background repair — 2026-12-01

用户报告托盘和底部工具栏后方背景竖向拉伸。原因读回：测试Presentation.backgroundExtension为空，fitArtwork=true使其未被现有兼容性校验拒绝；超出背景的负UV使用UI/Default并Clamp边缘行。

本次只新增重制书房的底部续画贴图和材质，并绑定独立测试Presentation。原背景PNG、物品图、26个摆放、玩法代码、正式目录和其他关卡均保持原内容。复用ClutterHunt/ExtendedLevelBackground，仅在原图UV以下采样续图；原图有效区域保持原图。贴图：Assets/Art/Textures/Levels/BackgroundExtensions/TidyRoomStudy01BottomExtension.png；材质：Assets/Art/Materials/ImportValidation/TidyRoomStudy01BottomExtension.mat，由测试Presentation直接引用，随关卡依赖加载，退出运行释放实例。底图为现有非交互背景层，不改变UI层级或按钮布局。

验收：绑定续图材质；负UV渲染区域有真实纵向细节，不能重复一行；原图有效UV像素不变；720×1560运行截图接缝自然、底部无竖条；35个正式文件哈希不变；UI拾取回归、环境恢复和控制台检查。手机触控与音频验证仍未执行。

## Bottom repair result

PASS：已新增1220×640真实续画纹理和独立材质，绑定测试Presentation；复用现有shader，没有修改共享Shader或玩法脚本。真实负UV渲染回归由FAIL（纵向平均行差0）变为PASS（5.998）。有效原图区域76128像素对照零通道差异，原背景PNG逐字节未变。已查看720×1560修复后运行图，底部无竖向拉伸，地毯与木地板自然延续。UI回归26/26进入Won，仍无道具、复活和磁吸。

新增纹理未压缩RGBA约2.98MiB，由测试Presentation材质直接引用；非启动全局引用。不新增每帧逻辑。恢复Startup、正式目录键、GameView设置，测试尺寸已移除；正式35文件哈希保持一致。资源/材质经Unity导入和属性读回，项目规范验证通过，沿用MenuNavigationSystem已有1条提示。证据详见verification-summary.json.backgroundFix及BackgroundFix/runtime-before.png。手机触控尚未验证。

## Editor exit issue recorded

退出PlayMode后另检出1条NullReferenceException，堆栈位于Unity Test Framework 1.1.33的PlaymodeLauncher.BackgroundWatcher.OnPlayModeStateChanged（PlaymodeLauncher.cs:113），触发于ExitingPlayMode清理；Gameplay回放期间Error查询为0。未修改框架包。已复查编辑器为idle、非PlayMode、场景Startup，测试资源目录键已恢复。该编辑器退出异常独立列出，不声称整轮控制台零错误。见verification-summary.json.editorExitIssue。

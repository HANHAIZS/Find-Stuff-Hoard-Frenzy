---
id: single-gameplay-scene
title: 七关共用 Gameplay 场景
status: Verified
owner: Project
created: 2026-11-23
updated: 2026-11-23
---

# 七关共用 Gameplay 场景

本方案已获用户确认并完成迁移、回归、原生机型检查及独立审阅。输入为用户要求、当前Git基线62ae597和升级包的静态审阅；包内提示词不是执行授权。用户确认方案后，再制定实施步骤并进入代码迁移。

## Goal

运行入口统一为Startup、MainMenu、Gameplay三个场景；七关通过独立表现配置进入同一Gameplay。保留庭院第一关、后续六关、美术、加密关卡数据、现有玩法和存档规则。主要收益是统一维护，不预先宣称安装包或内存必然减小。

## User-visible behavior

- 菜单选择、推荐关卡、胜利Continue、最终关回菜单、失败复活、商店返回和退出保持现有行为。
- 第一关仍为24件庭院关，禁止横向移动；第2～7关保留横移、额外抬升和背景扩展。
- 既有Mikado英文标签、三订单箱、七格暂存箱、底栏高度/白边穿过按钮中心、Spine反馈和结算动效保持。
- 当前关卡号由成功进入的关卡数据决定，不从Gameplay场景名推断。
- 资源或场景加载失败不吞体力，不跳到错误关卡；在可恢复界面显示失败并允许重试。

## Out of scope

开发者面板、加币/解锁/速通、新关卡、美术重绘、玩法平衡、存档版本变化、广告/IAP/SDK、Foundation包修改、YooAsset迁移及旧场景文件删除。本轮只把旧场景移出Build Settings，保留文件作为迁移记录；删文件不作为合并验收条件。

## 方案比较与选择

| 方案 | 优点 | 代价/限制 |
| --- | --- | --- |
| 单场景＋一个硬引用全部七关的Catalog | 最简单、接近原包 | 场景依赖包含全部关卡资源，不能保证按关加载 |
| 单场景＋轻目录＋每关独立配置，按需加载（推荐） | 保持数据化、避免主动常驻全部七关、后续扩关清楚 | 增加内容准备、资源生命周期和错误恢复验证 |
| 共用壳＋每关Prefab/附加场景 | 适合有独特场景对象的关卡 | 当前七关都由同一个View动态生成，没有必要引入 |

采用第二种。每次进入或切换关卡仍重新加载Gameplay场景，利用既有销毁/重建流程，不在同一个存活View内热替换房间；现有本局重玩仍重置当前回合，并沿用旧代码的体力扣费规则。

## Ownership and architecture

| Responsibility | Owner | Planned type/path | Notes |
| --- | --- | --- | --- |
| 资源配置结构 | Model | Models/Levels/LevelPresentationCatalog.cs、LevelPresentation.cs | ScriptableObject数据，不保存玩家进度 |
| 当前回合与实际关卡号 | Model | 现有LevelModel | CurrentLevel默认0；仅成功初始化提交，菜单就绪后归0 |
| 切关事务/体力预留与回退 | System | 现有MenuNavigationSystem | 维护pending/active、请求编号、资源和场景完成握手 |
| 本局玩法及胜利记录 | System | 现有LevelSystem、ProgressSystem | 从显式关卡号初始化，计时/星级/存档规则保持 |
| 状态写入、就绪/失败报告 | Command | Commands/Menu及Commands/Levels | UI发送命令；不直接设置CurrentLevel或写钱包 |
| 资源加载与释放适配 | Utility | Utilities/Levels/ILevelPresentationProvider、ResourcesLevelPresentationProvider | 沿用操作/回调风格，可用测试替身控制失败与时序，不引入异步框架 |
| 显示与输入 | ViewController | 现有FirstLevelView及partial | 从已准备的加载上下文初始化并报告就绪；缓存依赖 |
| 原生迁移与维护工具 | Editor | Editor/Levels内项目工具 | Unity API创建资产/场景；保留GUID及已有Inspector呈现 |
| 跨项目基础设施 | Foundation / None | 无 | 本次不更改包 |

### 场景与数据组织

```text
Build Settings
  Startup
  MainMenu
  Gameplay

Assets/Resources/Levels/
  LevelPresentationCatalog.asset          # 仅levelId与资源key，不引用七关Sprite
  Presentations/Level01.asset … Level07.asset

Assets/Levels/Level01.bytes … Level07.bytes # 原路径及加密内容保持
Assets/Sprites/...                         # 原路径及成品引用保持
```

目录key为`Levels/LevelPresentationCatalog`；每关key为`Levels/Presentations/Level01`等。每关配置包含levelId、encryptedLevel、background、itemSprites、horizontalRoom、nextLevel和第2～7关的backgroundExtension材质引用。目录只保存编号和字符串key；不得再由共享场景或目录直接引用全部七关配置。

LevelCatalog.Count保持7。唯一性、1～7完整性、配置自报levelId与请求匹配、背景/引用非空、Sprite名唯一、加密验签、所有shape都有Sprite及订单总数一致均须校验。Editor全量审计七关；运行时校验当次配置。nextLevel从原nextScene迁移，验证1→2→…→7→0，不默默修正错误来源。

审阅时Sprite槽数为24/65/126/112/103/131/104（含跨关复用，非独立纹理数量）。不改现有.bytes和PNG；迁移前后校验哈希。Assets/GameContent仍仅服务明确选择的热更内容，本次配置使用上述Resources路径。

## State and persistence

- CompletedThrough、金币、体力、设置和已有保存格式保持，不增加玩家存档迁移。
- CurrentLevel为成功初始化的关卡身份；目标关卡仅存于未完成事务中。请求发起不提前改当前关卡号。
- 每次请求有唯一编号/代次；Gameplay就绪信息必须匹配请求。LevelModel与LevelSystem的回合身份在初始化成功时一致提交。
- 不把公共BindableProperty当成任意赋值入口。准备加载、开始回合、提交就绪和失败回退均经项目Commands/Systems。
- 所有System/Model/Utility依赖在初始化缓存；回调、布局和动画不重复查找依赖。

### 加载流程与失败恢复

1. OpenGameSceneCommand沿用0回菜单、负数进入推荐关卡、正数进入指定关卡的调用习惯。
2. 校验门控、编号、可玩进度、体力与轻目录。禁止并发请求；重复点击只接受一次。
3. 沿用现有先预留1体力、失败退款的行为，并将资源准备纳入同一事务；预留不等于成功消费。UI加载门控覆盖整个过程。
4. 按需载入目标配置和依赖，验签/校验完整后才允许进入Gameplay；配置失败时原场景尚未销毁，释放本次引用、退款一次、保留旧身份并恢复操作。
5. 加载同一个Gameplay；FirstLevelView获取匹配请求的已准备内容，在BuildLayers之前确定背景、物品、横移、关卡号和nextLevel。
6. View构建回合成功后，通过命令报告就绪。只有场景加载完成与正确代次的Gameplay就绪都成立，才提交当前关卡、结束体力预留和解除门控；两种回调到达顺序都支持。
7. 切关后清理旧View/旧内容引用。返回菜单时释放本关资源并清除活动关卡号。

场景激活后若初始化失败，旧场景通常已经被销毁：不假装可以恢复原棋盘，而是退款、清除无效上下文并回MainMenu，保留进度后允许重试。恢复菜单失败时保留可见错误/重试状态，不清空为黑屏。

超时使用可配置的前台有效等待时间，初始30秒，后台挂起不计时。Unity异步场景操作不能真正取消：失效请求的回调不能提交新关卡，仍须释放被暂停的激活操作并等其结束，防止后续加载被卡住。失败、超时、owner销毁、迟到回调都只退款/释放一次。

### 资源生命周期

资源适配器只保留轻目录、当前关和正在准备的下一关；禁止预加载全部七关及永久缓存全部配置。当前View使用期间持有本关引用；切换完成或回菜单后清除旧配置/数组/回调引用。

不逐张强制卸载共享Sprite或Texture。旧引用解除后，在统一的关卡切换清理阶段采用受控异步UnusedAssets回收，并保持现有输入门控；不在弹窗关闭、点击、布局或每帧执行全局卸载。共享UI和新关仍引用的资源必须继续有效。跨关过渡可能同时持有两关资源，需测量峰值；资源释放以运行证据确认，不能只看Dispose函数名。

## UI, prefab, scene, and Inspector impact

- 新Gameplay以审计后的现有场景壳为模板，共享Camera/EventSystem/FirstLevelView及UI引用；不复制七份运行物品。
- 各关专属字段最终只在独立配置资产维护，View内部仅为运行时缓存；移除nextScene的运行时用法，用配置nextLevel决定Continue。过渡期旧字段只服务兼容/迁移，收尾清除兼容分支。
- 保留原层级所有者：Pages/Panels/Popups/Guides/Effects/Toasts/Blockers，继续现有Replace和暂停/输入门控，不新增常驻Canvas。
- 过场条和既有Loading门控覆盖资源准备、场景激活与必要清理；就绪前不接收拾取、重复切关或陈旧弹窗动作。
- 保护字体、按钮Image Type/Preserve Aspect、Sprite、已有Resources keys、白边/按钮对齐、计时/星级和Spine引用。
- Editor直接播放Gameplay提供明确的Editor预览关卡号（默认1），走相同准备/校验路径；正式版无有效加载上下文时走错误恢复，不能默默加载第1关。
- 初次资源缺失不展示半初始化棋盘；新配置资产与共享场景的绑定由原生工具完成并读回，不依赖用户手工拖665项引用。

## Editor迁移与回退策略

- 新建分支保留62ae597及baseline-2026-11-23。按阶段提交，禁止一次性覆盖所有场景和测试。
- 迁移工具拒绝Play模式及未保存场景。先读七关、审计共享字段和所有专属引用，全部通过才创建/更新资产；还原编辑器场景上下文。
- 资产已存在时保留GUID并更新；新建资产也先完整验证，避免留下空目录资产被误用。新场景/资产通过Unity API生成，不文本编辑.unity/.asset/.prefab。
- Phase A：仅导出轻目录及七个配置、读回对照表，现有七场景流程保持可运行。
- Phase B：新Gameplay与资源准备/关卡上下文就绪路径，先验第一关和一个横向关，再扩大至七关。旧路径仅作临时迁移兼容。
- Phase C：全部入口统一为Gameplay，接入下一关/最后一关/失败恢复；迁移测试。
- Phase D：迁移MainMenuBuilder、MainMenuFontSetup及LevelOneCourtyardBuilder。庭院生成器更新第1关配置和现有加密数据，不再依赖Level01.unity；共享字体/Home图标只更新Gameplay。
- Phase E：回归、资源清理检查和12机型截图后，Build Settings收敛到三个场景，清理旧运行分支；旧七场景文件先保留，不纳入构建。更新UiLayers.Project及相关功能文档。
- 定向审计场景加载/场景号推断/Editor开场景调用。Level01.bytes、Sprite及背景材质路径等合法资源编号不得被全局字符串替换误伤。

## Integrations and failure behavior

完全本地可离线；不增加SDK、许可、远程资源或热更新依赖。已有ISceneLoadingGateway继续使用；内容加载使用同样可控的操作/回调风格与独立测试替身。晚到、重复、失效或错误levelId的完成通知不得更新状态或重复收费。错误恢复前不得释放仍在使用的共享资源。

## Performance considerations

避免一个大Catalog硬引用全部七关；轻目录常驻，关卡按需读取。记录启动、1→2、2→7、7→菜单、重复进出后的纹理/原生内存和GC，区分Editor和设备、过渡峰值与清理后的稳定值。资源文件大小、场景数量和Editor对象可见性不等于设备实际内存；不在设计阶段声称已节省多少内存。

## Acceptance criteria

- [x] 发布Build Settings仅Startup/MainMenu/Gameplay，七关实际可玩且无错关资源。
- [x] 既有美术与七个.bytes哈希保持，庭院24件/6类、后六关物品与订单不变。
- [x] 同一Gameplay切关与同关重进具有新的就绪代次；CurrentLevel不在请求刚发出时抢先改变。
- [x] 1→2→…→7与末关回菜单、返回商店/菜单、重玩、失败复活、体力不足、设置和退出均保持现有行为。
- [x] 配置不存在/损坏/错号、场景失败、就绪失败、超时和重复请求不吞体力、不留下死锁，失败后可重试。
- [x] 轻目录无全七关硬依赖；当前/准备中资源生命周期和回收有审计/运行证据。
- [x] 庭院生成器与共享UI工具适配后可重复运行，配置/场景GUID和呈现稳定。
- [x] 所有迁移后的EditMode/PlayMode通过；现有96+91测试作为基线，允许为新增失败/资源路径增加有意义的用例。
- [x] iPhone12/13/14共12配置复核布局和所有可拾取物品可达性；性能结论标明Editor或设备证据。

## Verification matrix

| Boundary | Evidence required | Result |
| --- | --- | --- |
| 配置导出 | 七关逐字段/完整数组/下一关链/共享字段/哈希对比 | 通过：七关完整引用读回＋578个哈希保持 |
| 内容提供者 | 缺失、损坏、错号、重复Sprite、延迟成功/失败、租约释放与共享资源 | 通过：配置验证＋真实异步租约/取消/缺失测试 |
| 导航事务 | 一次预留/消费/退款、并发拒绝、两种就绪顺序、迟到回调、菜单回退 | 通过：8个专项事务用例＋真实 owner 销毁/恢复回归 |
| 真实流程 | 点击菜单/Continue后等待正确Gameplay代次；真实拾取/结算/重玩/恢复 | 通过：真实点击、庭院24件完成、Continue、复活及退出 |
| 测试迁移 | 准备用LoadLevel；动作后只等待就绪，禁止手动加载掩盖导航失败 | 通过：动作后只等待新代次/当前关/就绪和Loading结束 |
| 同场景复用 | Scene名相同也必须证明新View/新代次、正确定义和UI就绪 | 通过：同场景新代次、同关重进及两轮真实跨关 |
| 资源/呈现 | 当前资源直接/间接依赖审计、跨关回收记录、12机型原生截图 | 通过：84组原生模拟器检查、12张截图、两轮卸载样本 |
| 构建/规范 | Unity编译、项目校验、非开发构建场景和资源完整性 | 通过：107 EditMode＋99 PlayMode；macOS非开发构建0错误0警告；规范校验通过（1条已审阅提示） |
| 发布范围 | 无DevPanel/加币/解锁改动，旧场景不在Build Settings | 通过：构建仅3场景；未新增开发面板或经济功能 |

WaitForLevelReady(level, afterGeneration)必须同时检查Gameplay、实际CurrentLevel、View就绪、事务Loading已结束及代次大于动作前。只改CurrentLevel断言或只等场景名都会在共享场景下误判。测试准备helper可以走受控准备路径；菜单、下一关和重开行为测试必须点击/发真实命令后等待，不允许代为加载目标。

## Definition of Done

- [x] 设计确认后才开始实现，实施阶段按约定提交并保留回退点。
- [x] 模块职责和Commands写状态符合项目规则，未改Foundation。
- [x] 三场景、七份配置、加载事务及所有入口实际验证完成。
- [x] 玩法/存档/美术/UI保持，工具和测试已迁移，失败恢复与资源生命周期有证据。
- [x] 编译、项目校验、回归、原生读回与机型检查通过，剩余硬件验证范围如实记录。
- [x] 只在上述实现证据满足后标Verified；本功能当前为Verified。

## Decision log

- 2026-11-23：仅实施单Gameplay迁移，开发面板独立且不在本轮。
- 推荐轻目录＋每关独立Resources配置；保留既有加密数据、Sprite路径和QFramework架构。
- 采用每次切关重载共享场景，当前身份与待加载目标分离，失败资金/资源按事务恢复。
- 旧场景先退出构建并保留文件；禁止按升级包示例把“等待跳转”替换为“主动加载”。

## Implementation evidence (2026-11-23)

- Native export/readback: seven presentations preserve every Sprite slot, background, encrypted reference and horizontal setting; slots24/65/126/112/103/131/104; placements24/80/200/203/200/191/170; next1→2→3→4→5→6→7→0.
- Gameplay native shell has18 dependencies and no per-level references; catalog has no PNG dependency. Build Settings exactlyStartup/MainMenu/Gameplay. Old seven scene files retained unchanged.
- Hash audit:578 protected source PNG/encrypted/old-scene files unchanged, including all seven.bytes.
- Final EditMode107/107 (38157e873c0047dcb3846c66796b5ae1); PlayMode99/99 (b853f401f53240b298dc8378cd3013d5). Added both readiness orderings, stale callbacks, duplicate/reentrant entry, resource failure, background-excluded timeout, activated recovery, destroyed-owner timeout, real async leases and two actual1→2→7→menu cycles.
- Native tools repeated twice: export validation, shared scene installation, courtyard build and shared-font setup preserve nine configuration/scene GUIDs and all seven encrypted byte files. Font maintenance updates fonts only, avoiding a navigation-art rebuild.
- Scene-local tick drives normal loading; a temporary onBeforeRender callback covers destroyed loading owners, checks the last advanced frame, and unsubscribes on completion/abandonment. No permanent GameObject or Canvas added.
- Resource sample lives in Docs/Evidence/single-gameplay-scene/resource-lifecycle-editor.json once final evidence is collected. Two cycles show one live presentation/lease in Gameplay and zero on menu, and the retired configuration object is actually unloaded. Editor texture sums include Editor-wide resources; no device savings claim.
- Existing replay energy charge is preserved; draft claim of free replay corrected from source audit.
- Native Simulator84/84 combinations passed (seven levels × twelve iPhone12/13/14 models):84 white-rim/center checks,84 geometry/alpha-outline reachability checks after occlusion removal and allowed pan,12 actual first-level captures. Full actual pickup and courtyard solve are separately covered in PlayMode.
- Independent whole-branch review identified two issues (gameplay-owner timeout handoff and recovery notice); both reproduced RED and fixed GREEN with real scene tests. Focused reviewer confirmation found no remaining actionable issue; final full regression passed107/107 EditMode and99/99 PlayMode.

- Non-development StandaloneOSX Player build succeeded (build-0076920dc4),0 errors/0 warnings,37.94s,307.12MiB, exactly three scenes. This verifies Player compilation including the non-Editor bootstrap path; it is not an iOS device performance test.
- Final default-registration preview: Gameplay level1,24 items,IsReady=true,Loading=false,FileSaveStore. Editor left stopped in Assets/Scenes/Gameplay.unity, preview default1; original fast-enter options/GameView size/runInBackground restored.
- Hardware scope: the twelve iPhone checks use Unity Device Simulator; iOS device builds, touch behavior and device memory/performance remain outside this local verification.

# ClutterHunt UI layer adoption

## Shared popup and button motion (2026-11-20)

UiPopupMotion runs in each existing popup root and scales only PopupContent (or the level-settings rail) relative to its fit scale; separate CanvasGroups fade panel and backdrop without changing layer sorting, Image tint or authored prefabs. The0.25s opening curve is85%→103%→100%; ordinary close is0.15s. View actions become invalid on close request, while root raycasts and existing Command-owned gates persist until completion. A Replace open completes pending sibling retirement first; owner disable/destruction completes cancellation and releases callbacks. Loading's parent gates remain higher priority. Result Modal uses the same motion and preserves its input gate until hidden.

UiButtonPress is bound once to visible authored and runtime Buttons by scene/popup owners, excluding backdrop click shields. It provides unscaled pointer down/up/exit and submit feedback, restores the existing scale on disable, adds no action listeners and does not intercept ScrollRect drag handlers. No global discovery loop or independent Canvas is introduced. Resource lifetime, popup caching and the six existing popup paths remain in their original owners. Evidence: Docs/Features/ui-motion.md.

## Level storage and tool navigation revision (2026-11-20)

Levels 1–7 share the existing FirstLevelView HUD domain. Three supplied order-basket bodies and a static mechanical-arm crop replace the old order art; the supplied seven-cell Stash Tray is above the bottom Tool Navigation. Four placeholder Buttons absorb pointer hits without gameplay callbacks. The existing settings gear keeps its HUD parent, command paths and popup host, positioned in the fifth column. PortraitScale fits the bar to safe width and anchors its background below the button centers; a small button-bottom crop is intentional per the user's final reference. Tray and settings rail follow safe-area geometry. The board and background share a computed upward translation based on item outlines to keep a clickable part of each item above the tray; horizontal panning and its geometry remain synchronized.

FirstLevelView loads Prefabs/UI/LevelStorageHud once during HUD construction as an art-reference template, caching the used Sprites in scene UI. It creates no extra Canvas, popup stack, subscription or per-frame asset lookup. Input remains owned by existing HUD/Pages/modal/loading gates; the new bar and tray intercept raycasts and board-start handlers exclude their covered band. LevelSystem.Start owns the 3-order/7-stash policy for level numbers 1–7, while legacy generic definitions retain their previous policy. Missing art template warns and uses legacy presentation with all three order slots and seven usable stash slots. Existing MainMenu and popup authored assets are untouched. See Docs/Features/level-storage-toolbar.md for runtime evidence and the deferred Spine editor export.

Adopt the contract in [UiLayers.md](UiLayers.md) when creating production UI. This file is project-owned and preserved by default during Setup repair. Setup installs guidance; it does not create or validate production UI hosts.

Record the following before the first UI implementation:

- UI domain, root asset/scene and lifetime owner.
- Actual hosts for Pages / Panels / Popups / Guides / Effects / Toasts / Blockers; default orders 0 / 100 / 200 / 300 / 400 / 500 / 600, or the centrally configured ordered equivalent.
- Layer mounting and Canvas/sorting owner; camera/rendering-domain choices, Safe Area and page scalers.
- Popup loader/cache owner, Replace/Stack interfaces and unsupported modes; top-window close/back behavior.
- Owner-scoped uGUI gates, release paths and routing for keyboard/gamepad/back/world input.
- Project Commands/Systems that decide gameplay pause/resume and navigation cleanup.
- Exact layer/asset/runtime verification entry points and recorded evidence.

Do not claim these bindings or runtime checks are complete until the project implements and verifies them. Keep product-specific buttons, prices, page geometry and business state out of the portable contract.

## 首关「我的书房」

`Assets/Scenes/Level01.unity` 的 First Level Canvas 拥有场景内唯一屏幕 UI 域。视图用 720 × 1560 的居中版面适配安全区。Layers 按 Pages、Panels、Popups、Guides、Effects、Toasts、Blockers 的固定子层顺序绘制，共用一个 GraphicRaycaster。棋盘和 HUD 位于 Pages，拾取动画位于 Effects，短消息位于 Toasts。装饰和动画不拦截射线。

结算与重试确认使用 Popups 下的同一个按需创建的视图，按 Replace 更新。场景直接绑定背景、物品与界面 Sprite。模态激活时暂停页面和面板输入，继续按钮关闭确认框，重玩按钮通过 QFramework 命令重置关卡。实例随场景销毁。验证通过 Unity Play Mode 的指针输入和关卡状态读回。

## 第三关「周末整理卧室」

第三关由 `Assets/Scenes/Level03.unity` 的 FirstLevelView 管理。Pages 中棋盘与背景同步横移，HUD 固定。Effects 在屏幕 UI 坐标中显示勾和飞行物品，Toasts 显示操作提示，均不拦截射线。弹窗继续按 Replace 管理。重玩释放拖动并复位镜头，实例与输入门控随场景销毁。


## Main menu

Assets/Scenes/MainMenu.unity instantiates Assets/Prefabs/UI/MainMenuPage.prefab. MainMenuView owns one screen-space overlay Canvas and sibling Content/Layers hosts Pages, Panels, Popups, Guides, Effects, Toasts, Blockers. Pages owns the SafeArea and five-tab page replacement. Effects/Toasts have no input; loading activates a full-screen Blockers shield and gates Pages. No popup stack or new pause behavior is introduced. Loading failure keeps the selected page and releases the gate. Navigation calls project Commands/Systems; subscribers and the scene-local prefab are destroyed on scene exit. Serialized sprite bindings and tab geometry are owned by this feature; existing level UI fields remain protected. Verification evidence is recorded in Docs/Features/main-menu.md.


## Main-menu wallet HUD

Content/Layers/Pages/SafeArea/WalletHud is shared page chrome owned by MainMenuView.Wallet. Coins/energy plus buttons use the existing Pages gate; decoration and numeric labels do not raycast. Scene loading closes Pages input and WalletSystem also rejects direct additions/spend while loading. Wallet views subscribe once and unregister with the menu scene; recovery uses one unscaled-time poll per second while the menu exists, backed by persisted UTC deadlines. The in-level insufficient-energy Home action lives inside the existing Replace result modal, so it never pierces popup gates. Details/evidence: Docs/Features/main-menu-wallet.md.


## Main-menu settings popup

MainMenuView.Settings owns first-use Resources loading of Prefabs/UI/Popups/SettingsPopup, initialization, UiPopupRouter Replace registration, same-instance reuse and teardown. The prefab has no Canvas and mounts under Content/Layers/Popups; DimBackground blocks outside input. MainMenuView composes SettingsOpen and Loading gates, disabling Pages while either is active and popup input while Blockers is active. Closing settings never releases a loading gate. Commands also reject wallet/tab/level actions while settings is open; passive recovery continues. Close/Back hides the owned view; scene destruction unregisters and destroys it and releases all subscriptions. Missing keys or bad prefabs leave the existing page and gate unchanged, with a Toast and retry. Settings preferences persist independently; details in Docs/Features/main-menu-settings.md.


## Main-menu game-entry transition

MainMenuView.Loading owns the supplied full-screen Transition under the existing Content/Layers/Blockers host. It has no independent Canvas/sorting and blocks the full screen using the covered background and existing shield. MenuNavigationSystem owns Loading, TransitionVisible, readiness and progress via project Commands; Pages and Popups remain gated until completion/failure. The async adapter holds activation only for MainMenu-to-game entry, releases after a smooth bar and visible full state, and owner teardown releases any remaining hold. Return-home/replay keep their existing immediate loading behavior. All four Sprite assets are direct dependencies of MainMenuPage; subscriptions and transition content die with the menu. No Stack/Replace popup changes or gameplay pause are introduced. Details/evidence: Docs/Features/menu-scene-transition.md.

## Level settings

The shared level HUD owns the bottom-right gear. FirstLevelView loads LevelSettingsPopup on first open and mounts it in the existing Popups layer using Replace. The gear and rail use the same safe-area alignment and the backdrop covers the canvas. The same gate disables board, HUD and Panels while open; result presentation and view teardown close the settings rail. Preferences use the shared settings commands and save slot. See Docs/Features/level-settings.md.

## In-level quit confirmation

The existing Level Settings rail's red Exit control is the only entry point. FirstLevelView lazily loads and reuses LevelQuitPopup under the same Popups host; UiPopupRouter Replace closes the rail while the dedicated LevelQuitOpen command gate remains active. Close/Escape cancel without changing round, stash, pan, progress, energy or preferences. Quit uses a guarded project command for a free return to MainMenu; loading disables popup actions and scene-owner teardown releases registrations and the transient gate. Missing resources leave the rail open and retryable. Details: Docs/Features/level-quit-confirmation.md.


## Shop Starter Bundle

MainMenuView.Shop owns ShopScroll under Content/Layers/Pages/SafeArea/PageContent/ShopContent. Its masked viewport scrolls StarterBundle then the original CoinOffers while the existing awning/wallet and navigation remain fixed. No extra Canvas/sorting owner or popup mode is added. New purchase input uses the same tab/settings/loading eligibility checks and existing Pages gate as coin buttons; no reward or payment mutation. Direct Sprites and children belong to the existing menu prefab and scene lifetime. Reopening reuses the same instances and listeners. Dual portrait, real pointer, gate, reuse and scroll readback evidence is in Docs/Features/shop-starter-bundle.md.


## Shop purchase popup

MainMenuView.ShopPurchase owns first-use Resources loading of Prefabs/UI/Popups/ShopPurchasePopup, registration with the existing UiPopupRouter in Replace mode, same-instance reuse and teardown. It mounts under Content/Layers/Popups and has no Canvas or independent sorting owner. Only the Starter Bundle and six coin purchase buttons trigger it. DimBackground intercepts outside pointer input. MenuModel.ShopPurchaseOpen is a transient project Command-owned gate composed with SettingsOpen and Loading; Pages, navigation, settings entry and wallet mutations reject underlying/stale actions. Loading also blocks popup input. Continue, red close and the Back/Escape handler share the guarded close path; physical Back/Escape remains a manual check. Closing releases only the purchase gate and preserves Shop scroll. No gameplay pause, payment, network or save policy is added. Missing/invalid resources or a missing host produce the existing nonblocking Toast without changing modal/page state and allow retry; owner destruction unregisters, destroys the cached instance and releases its own state/subscriptions. Feature checks and the separate full-suite Level05/Level06 failures are recorded in Docs/Features/shop-purchase-popup.md.


## Startup opening and level-entry artwork (2026-11-20)

Startup.unity is the first enabled build scene and instantiates Assets/Prefabs/UI/StartupPage.prefab. StartupView owns one scene-local overlay Canvas, the seven ordered semantic hosts and its Blockers/Transition content. It reuses the original illustrated background, logo and progress art while MenuNavigationSystem loads MainMenu without energy charge through StartGameCommand. It has no underlying gameplay/UI domain, persistent root or popup preload. Retry appears on unavailable/load failure, remains inside Blockers and starts the same guarded project Command. Subscriptions and scene UI die with Startup; teardown releases any held activation. Menu-to-level remains in the existing MainMenu Blockers domain and uses LevelBackground.png with the original progress, charge/refund and input rules. Returning Home bypasses Startup. Background-only raycasts, one Canvas per domain, actual routing/teardown, dual portrait captures and known full-suite failures are documented in Docs/Features/startup-and-level-transition.md. Original Background.png remains shared with Team; no global resource unload is introduced.


## Main-menu per-tab wallet visibility (2026-11-20)

MainMenuView renders the existing Pages/SafeArea/WalletHud Coins and Energy group visibility during initial page render and tab changes: both on Home, Coins only on Shop, neither on Rank/Team/Levels. Inactive descendants cannot raycast; UI callbacks also reject inactive controls. Existing model subscriptions/recovery and higher modal/loading gates remain unchanged. No hierarchy, Canvas, sorting, resource or lifecycle changes. Verification: Docs/Features/menu-wallet-tab-visibility.md.

## Zero-energy restriction and refill (2026-11-20)

MainMenuView and FirstLevelView own scene-local EnergyShortagePopupHost helpers. Home Play, unlocked Levels entries and in-level replay/Next show Prefabs/UI/Popups/EnergyShortagePopup only after energy entry fails. The helper lazily loads, validates, registers and reuses one instance under the existing Popups host with UiPopupRouter Replace; there is no extra Canvas or sorting owner. The existing result modal stays visible underneath with its own CanvasGroup input gated until cancel/refill. A full-canvas dim blocks outside input while content fits the safe area in either menu or scaled level coordinates.

MenuModel.EnergyShortageOpen is Command-owned, composed with existing modal and Loading gates in navigation, wallet and settings paths. Close/Escape, natural recovery, owner disable and destruction release only the shortage gate. Loading blocks popup input independently. Missing/wrong resources or host failures leave the original page/result usable with a Toast and allow retry. BuyEnergyCommand spends 900 coins for one point through WalletSystem and closes without automatic entry; passive recovery uses fifteen-minute intervals while the popup deliberately shows fixed 15:00. Resource keys are configurable on both owners. Source art, prefab/readback, real pointer tests, four portrait captures and regression results: Docs/Features/zero-energy-popup.md.

## Single-gear quick settings and navigation exemption (2026-11-20)
Main-menu bottom navigation Buttons are excluded from UiButtonPress while retaining their existing selection animation. In-level quick settings hides only the HUD gear after successful popup opening, aligns the popup gear to its exact safe-area origin, and restores HUD visibility after root dismissal. Following unity-settings-popup.zip, UiSettingsRailMotion animates cached Exit/Music/Haptics/Sound rows bottom-up with65ms stagger and0.52s per row, falling26 units from above their own endpoints with72% initial scale and cubic-bezier(.2,1.5,.4,1) overshoot. Top-down close uses45ms stagger and0.34s per row. Each row enables input after its entrance. Gear position stays fixed, with-90° rotation/90% scale over0.45s; dim uses0.26s. UiPopupMotion has instance durations0.715/0.475s only for this rail, panel motion disabled; normal popups retain0.25/0.15s. Root raycasts and SettingsOpen block gameplay until complete dismissal. Replacement/teardown cleanup uses the existing motion owner; no prefab, extra Canvas or routing mode changes. See Docs/Features/level-settings-sequence.md.

## Compatible Spine order baskets (2026-11-20)
The supplied 2021-11-10 runtime supersedes the earlier incompatible runtime probe and deferred re-export for basket playback. FirstLevelView loads Prefabs/UI/SpineOrderBaskets once during existing HUD construction. Three decorative SkeletonGraphics mount below the existing labels/counts with raycasts disabled; the transparent order parents retain their existing input boundary. Each helper owns a filtered blue skin, keeping imported SkeletonData immutable. Static basket/arm art stays available as a missing/invalid-resource fallback. Entrance/replay uses luo, arrival uses wupin and completed orders use qi followed by luo when a replacement exists. Scene teardown releases the instances; no new Canvas, modal, gate or gameplay mutation is introduced. Native data/material references and original textures live under Assets/Art/Spine/OrderBaskets. See Docs/Features/spine-order-baskets.md.

## Home avatar (2026-11-21)
MainMenuPage has AvatarButton under Content/Layers/Pages/SafeArea, directly referencing Assets/Sprites/UI/MainMenu/Home/Avatar.png. MainMenuView renders HOME-only visibility from its cached serialized Button; the existing UiMotion binding supplies press/rebound and Pages CanvasGroup owns modal/loading input eligibility. The124×124 avatar sits left of Coins at safe-left94/top132 without changing wallet/settings layout. It has no profile action, additional Canvas, popup or runtime resource lookup. Scene lifetime owns the instance. See Docs/Features/home-avatar.md for actual interaction and dual-portrait verification.


## Storage-full failure continuation (2026-11-21)
FirstLevelView.StorageFullFailure loads Prefabs/UI/Popups/StorageFullFailurePopup on first actual full-stash failure, registers it with the existing Popups UiPopupRouter using Replace, reuses it for later full failures and unregisters/destroys it on owner teardown. It has no Canvas and uses the imported cover with aligned transparent Button hit areas. Page/HUD/Panel input remains gated through the close animation; loading and other existing modal gates reject stale actions. Safe-area fitting covers the viewport with DimBackground and keeps the authored aspect and hotspots inside portrait screens.

ReviveFromStorageFullCommand delegates to LevelSystem with a reentrancy guard and cached WalletSystem. A 900-coin spend restores exactly the first three stash IDs to their original board flags and removes only those entries, retaining orders, energy, placement transforms and pan. Insufficient balance invokes the existing scene navigation Command with Shop as the requested menu destination; Close/Escape requests Home. Both navigation paths retain Failed and never spend or restore items. Missing resources preserve the generic failure fallback and do not charge; recovery retires that fallback before gameplay input resumes. Verified: EditMode 74/74 and PlayMode 63/63, including 900/899 boundary, same-item restoration, Shop/Home routing, owner re-enable, shared UI action reentrancy guard, resource recovery and dual-portrait hit tests. See Docs/Features/storage-full-revive.md for evidence.


## Stash cell alignment correction (2026-11-21)
The existing seven-slot tray uses its original1258x233 Sprite and authored Preserve Aspect. Slot/item centers now follow the painted inner-cell pixel centers mapped through the fitted draw rect, rather than a fixed88-unit pitch. Stored-item RectTransforms are the single source of pickup destinations via world-to-Effects conversion; the active flight follows viewport changes without asset/dependency lookup. Capacities, stash order, input layers, coin revival and board state remain unchanged. Seven scenes at both portrait sizes and all138 project tests passed; evidence is in Docs/Features/level-storage-toolbar.md.


## In-level category feedback

FirstLevelView owns first-use Resources loading of Prefabs/UI/Toasts/LevelCategoryToast and reuses one scene-owned instance under existing Safe Area/Layers/Toasts. Each stash landing replaces the previous category and resets a two-unscaled-second deadline. This small tag follows the incoming stash icon’s horizontal center above the tray, using actual Safe Area bounds for edge text fitting. No Canvas, raycast target, popup routing, gameplay pause or input gate is added. Disable/replay invalidates pending animation feedback and hides the tag; scene teardown destroys it. Missing art/prefab uses a noninteractive pale-blue fallback without changing gameplay. Details and evidence: Docs/Features/english-level-categories.md.


## Adaptive level bottom HUD

PortraitScale positions the existing HUD toolbar against physical viewport bounds and its interactive row/tray against Safe Area bounds. One noninteractive opaque fill Image sits under Tool Navigation in the same HUD to cover the original Sprite's transparent padding; no extra Canvas or sorting owner is added. Settings gear/rail use the fifth responsive column. FirstLevelView derives board input bounds from live order badges/tray, while optional room lift is limited to playable space. Existing HUD/Pages modal gates and scene-owned teardown remain unchanged. Evidence: Docs/Features/level-storage-toolbar.md, adaptive bottom layout verification.


## Adaptive main-menu navigation

MainMenuView keeps five tab hitboxes/icons/captions inside SafeArea with bottom clearance; one existing BottomBar and noninteractive NavigationUnderlay in Pages cover physical viewport bottom. The redundant GlossBackground is disabled. The noninteractive selected surface extends below the safe row with a preserved sliced crest; dividers follow the same bottom bound. Existing selection motion, page replacement, popup/loading gates and scene-owned cleanup remain intact. Direct-reference prefab/art configuration and verification: Docs/Features/main-menu.md, adaptive bottom navigation.


## Fixed-height main-menu correction

The latest user reference supersedes the preceding inset-expanded navigation policy. MainMenuView keeps a144design-unit normal bar and184unit selected crest at physical bottom; safe-area height is never added to either. Touch rectangles reserve the actual gesture inset, while noninteractive icons/text are arranged proportionally inside the fixed visual surfaces. HOME keeps its authored21unit gap above the crest. Existing Pages host, backdrop/underlay, popup/loading gates and selected motion are retained. First verification scope is the twelve iPhone12/13/14 portrait model configurations; see Docs/Features/main-menu.md and Evidence/main-menu/fixed-height-iphone12-14.


## Shared Gameplay loading (2026-11-23)

All seven levels now use one Gameplay scene. FirstLevelView builds the existing Pages/room and Safe Area layer hierarchy from one validated per-level presentation before reporting a matching navigation generation ready. MenuModel.Loading gates Pages/HUD/Popups through preparation, activation and controlled UnusedAssets cleanup. Existing popup keys, Replace/Stack ownership and fonts/art remain. Scene completion alone does not enable input; CurrentLevel and ReadyGeneration commit only after matching view initialization. Resource failures before activation keep the original board; activated initialization failures refund the reserved energy once and recover MainMenu. A scene-local visible return-home fallback handles missing bootstrap context. Preview is Editor-only and uses the same provider validation. No additional Canvas or permanent scene host is introduced.


## Minimal developer panel (2026-11-23)

Editor/Development Build only: one persistent DeveloperPanelView owns a screen-space overlay Canvas at sorting32000. Its small safe-area DEV entry accepts pointer input while collapsed; an open panel mounts a full-screen Blockers shield with safe-area fitted controls. F9 toggles globally. The tap-anywhere victory celebration hides touch DEV until settlement while retaining F9. This diagnostic domain does not change authored production Canvases or Resources assets and is compiled out of release players.

MenuModel developer gates, mutated through Commands/DeveloperToolsSystem, pause LevelSystem time and block Pages plus gameplay/menu popup/result interaction. Underlying Escape consumers also honor the panel-close frame so closing DEV preserves business modals. Before developer scene navigation, scene-owned subscriptions dismiss business popups; the existing shared Gameplay request/readiness/cleanup transaction remains authoritative. The persistent view rebinds cached architecture and scene references once per scene, unregisters old listeners, and releases its open gate on disable/destruction. It borrows MikadoBlack from scene UI and creates no new art or prefab. Spec/evidence: Docs/Features/developer-panel.md and Docs/Evidence/developer-panel.


## Stash auto-collection feedback (2026-11-23)

FirstLevelView consumes committed per-item stash-transfer notifications in the existing Effects layer. Noninteractive transient original-sprite images fly from cached rendered stash-slot identities to basket landing positions; HUD labels/counters follow each arrival. The existing busy pickup gate covers primary pickup plus queued flights; final render/result follows visual completion. No Canvas, popup router or sorting owner is added. View disable/replay cancels owned collection coroutines/ghosts/check marks and restores committed model rendering; subscriptions unregister on scene destruction. Spec/evidence:Docs/Features/stash-transfer-feedback.md.


## Victory coin collection (2026-11-24)

The existing VictorySettlementPopup owns a noninteractive safe-top-left coin wallet, a30quantity caption beneath the pile, and a local Coin Reward Effects decoration root above popup content. No Canvas/sorting/router owner is added. Cached WalletModel subscription renders balance; six transient coin Images pop, flip and accelerate into the icon, with one noninteractive procedural arrival-sparkle Graphic and presentation-only balance count-up. During collection the effects root moves above the wallet to keep arrival glints visible; it creates no Canvas and clears all transient children on completion/disable. ClaimVictoryRewardCommand/LevelSystem/WalletSystem own once-per-round credit and persistence. FirstLevelView holds Continue input until animation ends, then invokes existing navigation; owner suspend cancels effects and releases its action gate. Popup destruction unregisters the wallet listener. Resource paths/art and implementation evidence:Docs/Features/victory-coin-reward.md.


## Idle collection hint (2026-11-24)

FirstLevelView owns one reused noninteractive IdleCollectionHintGraphic under the selected board item, retaining its depth/masking in existing Pages. The soft halo pulses independently without changing the item's transform, Sprite, raycasts or geometry. A cached read-only LevelSystem query evaluates visible board points against actual hit/coverage/current orders. The view counts15unscaled active seconds without an item click; modal/loading/busy/drag/background/win gates hide it and exclude their time. Item clicks/replay/disable reset the timer. No Canvas, resource, popup or save state is added. See Docs/Features/idle-collection-hint.md for eligibility and evidence.


## More Lives refill (2026-11-24)

The existing EnergyShortagePopup Resources key, Popups hosts and Replace router now also serve manual energy-plus entry. MainMenuView/FirstLevelView retain gate and lifetime ownership. Refill spends 900 through BuyEnergyCommand/WalletSystem and fills to 5; full disables purchase; insufficient coins closes the modal then the active owner navigates Shop, after its own gate is released. Owner disable/disposal cancels stale navigation. Manual mode keeps rendering natural recovery; zero-entry mode keeps its prior dismiss-on-first-recovery policy. Cached wallet/system, one energy subscription and one-second refresh render the current count and HOME deadline. Popup art and bindings are rebuilt through the scoped Editor builder; seven existing supplied Sprite matches are reused, only the new clock/timer variants are imported. No new Canvas, startup hard reference, sort owner or save schema. See Docs/Features/more-lives-refill.md.


## Gameplay countdown and Out of Time (2026-11-24)

One noninteractive 190×54 countdown prefab mounts under the existing safe-area HUD, above the three bins, using original translucent panel/stopwatch sprites and MikadoBlack. No new Canvas or sorting owner. FirstLevelView loads it once; text changes only on whole-second changes, with numeric fallback for missing/wrong resources. The model/system share the existing active clock and per-round budget, excluding modal/background/owner-disabled time.

OutOfTimePopup mounts under existing Popups using Replace, lazy first-use Resources loading, cached instance and owner disposal. Failed/TimeExpired state gates board input; closing animation retains the popup gate until completion, then paid extension resumes the same round. ExtendLevelTimeCommand/LevelSystem own the guarded 900-coin/600-second transaction and existing wallet persistence. Close/Escape navigate Home, insufficient coins navigate Shop, and loading remains authoritative. Owner disable dismisses/reopens failure safely, replay resets budget, and developer navigation/force-win retires the popup through existing lifecycle hooks. Runtime resources have no network dependency; original Lanhu cover provides a native alarm Sprite while common popup art is reused. See Docs/Features/gameplay-countdown.md and its source/native audits.


## Gameplay viewport gestures (2026-11-24)

FirstLevelView arbitrates board-origin contacts in existing Pages/Room/Board; PortraitScale applies1–2x fixed-focus zoom and synchronized background UVs. Existing HUD/Popups/Effects remain fixed. A multi-touch HUD hold composes with business/modal/loading gates, lasts through the release frame, and requires all contacts up after cancellation. No Canvas, sorting owner, Resources key or popup is added. Cached lists/delegates are owned by the scene view; replay resets presentation, disable/focus/pause cancels interpolation and preserves held-contact isolation. See Docs/Features/level-viewport-gestures.md.


## Twenty-level Map page (2026-11-25)

The existing Levels tab route/value4now presents Map inside the same Pages/SafeArea domain. One authored ScrollRect/RectMask2D contains six noninteractive decorative card subtrees, with original art and dynamic20-level progress text/fill. Only the viewport accepts scroll/drag; no card has a gameplay Button. Title and bottom navigation remain outside the clipped scroll host. MainMenuView caches ProgressModel and owns its existing subscription/unregister lifecycle; current-card focus updates on entry, resize and group change, preserving manual scroll for changes within a group. Existing page/modal/loading gates remain authoritative. No Canvas, popup, sorting owner or new Resources key is added. See Docs/Features/map-page.md.


## Supplied victory celebration videos (2026-11-25)

The existing VictorySettlementPopup owns two VideoPlayers and noninteractive RawImages under PopupContent/Celebration. Both prepare before simultaneous unscaled playback. Original source VideoClips are direct references loaded with the first-use popup. Video output uses two reusable ARGB targets, released on settlement/hide and destroyed with the owner. The completed Logo frame remains visible until the existing anywhere-tap handler advances. Preparation/error fallback restores the original logo. Each video now drives its original embedded audio through a popup-owned 2D AudioSource controlled by Music; hide/skip stops both and unsubscribes settings. The former standalone victory track is not played. Current Popups, Effects and terminal-result input gates own sorting and navigation. No additional Canvas or popup router is added. See Docs/Features/victory-settlement.md and Docs/Evidence/victory-video-celebration.


## First-level four-ball guide (2026-11-25)

FirstLevelView owns one scene-local First Level Tutorial root in existing Guides, with an input-accepting perforated mask, noninteractive halo and arrow. Guides CanvasGroup now permits raycasts; only the guide Graphic adds a surface, and hiding it restores the existing underlying interaction. The ball window passes through only to exact-hit validated PickLevelItemCommand input. Basket is a visual window, while HUD/other items and viewport gestures remain gated. Existing Effects show ball flights above the mask. Modal/loading and application gates hide the guide; restart/every entry reset it. Completion/cancellation/failure releases all overlay input, owner destruction reclaims the child subtree and cached Sprite reference. No popup stack/Canvas/sorting owner or saved state changes. See Docs/Features/first-level-tutorial.md.


## Second-level zoom gesture guide (2026-11-25)

FirstLevelView owns a scene-local Zoom Tutorial in existing Guides, with one textured articulated white-hand Graphic and two procedural curved arrow Graphics. Its CanvasGroup and all Graphics disable raycasts; it introduces no modal/input gate, Canvas, sorting owner or gameplay zoom write. Position follows the playable area between basket counts and tray. Observe existing PortraitScale real scale to dismiss, while existing gesture/modality/HUD/loading rules remain authoritative. Pending animation pauses/hides with modal/loading/busy/application/owner suspension; dismissal lasts until a new level2entry/restart. Owner destruction reclaims the subtree and cached Sprite. Idle item hint presentation suspends while the zoom guide is pending. See Docs/Features/second-level-zoom-tutorial.md.


## Shop Bundles / Small Bundle (2026-11-25)

The existing Pages-owned ShopScroll/Viewport/Offers now holds Bundles between StarterBundle and CoinOffers. New card art is decorative/noninteractive except the Small Bundle purchase button, which uses the same first-use/reused ShopPurchase popup and existing menu/terminal/loading/input gates. No Canvas/router/sorting owner or model state is added. Content height remains authored while width adapts and scroll clamps above fixed navigation. Existing MainMenuView binding owns the button listener and child lifetime; menu destruction reclaims them. See Docs/Features/shop-small-bundle.md.

## Courtyard item contact shadows (2026-11-25)

Only level1adds34texture-free noninteractive shadow Graphics directly in Board/Pages, each immediately before its associated item. They follow existing board pan/zoom, hide when that item starts pickup, restore from model state on restart/cancellation, and are reclaimed with Board. No additional Canvas, input surface, resource key, state or per-frame dependency search is added. See Docs/Features/first-level-layered-courtyard.md.

Storage-full return transition: UiSceneFade is a lazy, transaction-local cross-scene Blockers canvas at sortingOrder32760. It blocks all pointer input, persists only through the real navigation command/readiness boundary, fades out/in, and destroys its own root on completion/failure. No startup residency or popup sorting ownership change.

Failure returns now reuse the native-extracted MainMenu Transition art at Resources key Prefabs/UI/FailureSceneTransition, under the same transient UiSceneFade Blockers canvas. Both timeout and full-stash failures share .85 dim and press/popup feedback, with independent popup routers and existing Commands. No black fill is used in the return curtain; actual scene readiness and failure cleanup retain the existing lifecycle.

All modal popup shades now match the MainMenu Settings source: black alpha .97, including timeout, storage failure, runtime Result fallback and Developer overlay. Guides and Toasts retain their own presentation policy.


## Freeze countdown foreground and icon handoff (2026-11-27)

For the active freeze sequence only, the existing Gameplay Countdown root moves from HUD to the existing Effects host immediately after Frozen Watch Effects, preserving world-space bounds and the cached PortraitScale safe-area fit. Thus its icon, digits, original panel and temporary icy rim all render above the physical screen ice. No child Canvas, sorting override or input bypass is added; all countdown Graphics remain noninteractive under Effects. FreezeTimePresentation restores the original HUD parent and sibling on thaw, reset/cancel and disposal. The original gold icon remains enabled during flight; the arrival sample activates the purple covering icon before the controller hides gold in the same frame. Stop/cleanup restores gold. Other HUD components, layer owners and modal gates are unchanged. See Docs/Features/freeze-time-tool.md for current checks and evidence.

## Inserted three-level layout (2026-11-27)

Levels1–10 share the existing Pages/HUD, Guides, Effects and Popups owners, input gates and first-use resource leases. New1–3 render a full-viewport background with synchronized world UVs and horizontal exploration; no extra Canvas or opaque surround. Original1–7 are now4–10, preserving background extensions and courtyard shadows. HUD stays720×1560 independently of the1254-square source board. Stable authored basket bounds and the live storage tray define initial vertical item clearance. Background3 has1.15× UV magnification only; it does not scale item world poses. Both original four-ball guide entry and its replay entry are retired. The nonblocking pinch guide appears only on new2. All ten levels retain open storage and locked tool controls. See Docs/Features/new-three-levels.md.

## Coin IAP failures (2026-11-27)

Six existing Shop coin Buttons send BuyShopCoinsCommand with catalog SKU; ShopPurchaseModel.Busy disables those buttons without adding a modal or Canvas. Native App Store owns payment UI. Only nonempty purchase failure state opens the existing cached ShopPurchasePopup on Popups/Replace; pending, success and cancellation do not. Modal ownership, loading/settings/energy gates, close animation and scene cleanup remain in MainMenuView. Failures wait while another modal or tab owns input and can appear when Shop becomes available. No popup is preloaded at startup. The architecture-owned purchase System handles callbacks after the menu is destroyed; it persists wallet transaction/balance before confirming.


## Magnet attraction (2026-11-30)

The existing FirstLevelView HUD fourth tool now activates the magnet. Its cached Resources template `Prefabs/UI/Effects/Magnet` references generated Sprite art; the scene's existing Effects host owns noninteractive magnet, item ghosts, trails and sparkles, with no extra Canvas. First-use template caching and owner destruction follow the current view lifetime. Commands reserve/commit/cancel the order and hold the gameplay clock; existing busy, modal, loading, developer and application gates suspend presentation. Cancellation restores source visuals, original tool feedback and basket pose. The third freeze tool remains enabled, with its hold suspended during attraction. The first two tools remain locked. See Docs/Features/magnet-tool.md for verification, assets and device limits.


## Basket swap (2026-11-30)

FirstLevelView's existing second toolbar button activates the orange/cyan two-arrow swap. The first tool remains locked; freeze and magnet remain available. The existing Effects host owns noninteractive arrow, arc, glow and eight sparkles, with no extra Canvas or modal. First-use `Prefabs/UI/Effects/BasketSwap` is a native-authored reference template for Sprite art; the view caches Sprites and destroys activation instances on completion/disable. Commands reserve and exchange order identities while LevelModel retains per-order counts. Existing gameplay busy and clock gates hold input, countdown and freeze; Settings/developer/background gates suspend presentation and native Spine time. Stash auto-transfers reuse the shared nested transition driver. Cancellation before commit changes no orders; cleanup after commit reconciles from model and resets box pose. Existing Inspector values and authored scene/prefab hierarchies are retained. See Docs/Features/basket-swap-tool.md.


## Fan return (2026-11-30)

FirstLevelView's existing first toolbar button now activates the fan; all four tools are available. The Resources reference template `Prefabs/UI/Effects/Fan` directly owns Wind, Swirl, FanBody and Blade Sprite references under `Assets/Sprites/UI/Fan`. First use caches sprites in the existing view. Existing Effects owns one noninteractive fan with independently rotated blades, three gust Images and up to three real-item ghosts/tails; no Canvas or popup is added. Begin/Complete/CancelFanReturn Commands reserve the latest stash tail and atomically restore original board instances after all endpoints. Empty activation has zero flights and the same brief fan sequence. Existing scene input/clock/basket-tool gates suspend countdown and freeze; Settings/developer/background hold animation. Before commit, disable/replay/navigation/terminal cleanup restores stash and board visuals from model without changing orders. All authored board transforms, input/occlusion and camera remain unchanged. New prefab is authored through Unity APIs; no Inspector step. See Docs/Features/fan-return-tool.md.


## Central fan wind field (2026-11-30)
The existing Effects-owned fan now flies from its toolbar slot to viewport center, shows a short enlarged charge with a generated Ring Sprite, connects to the stash with6low-opacity wind segments, then lifts0–3items and returns to the button. Existing Commands, transient clock/input holds and cancel/disable ownership remain. Ring is directly referenced by the native-authored Resources Fan template, first-use cached alongside original art. No Canvas/modal or input host is added. See fan-return-tool.md for current timing and local verification.


## Growing freeze border and one-minute hold (2026-11-30)
Existing Frozen Watch Effects uses FreezeFrostGraphic (Image subclass) for the original cracked Sprite. Physical viewport edge distance controls a .7s feathered inward reveal and white-to-blue-to-transparent tint, with no new Canvas/material/shader or input surface. Original timer stays above physical ice, gold-to-purple handoff is unchanged. Existing owner-scoped clock and application/modal/tool gates hold the60-second duration and presentation; thaw/reset/disposal restore parents and visuals. Airborne flyer uses slow envelope-controlled rocking before flight. See freeze-time-tool.md for final test and screenshot evidence.


## Central swap scan (2026-11-30)
Existing Effects now presents the swap arrows at viewport center, sweeps one cached glow across the basket row and retains a selection glow on only the reserved slot, then flies arrows to the target and reuses the established replacement/stash flow. All new Images are noninteractive and use existing Sprite references. No new Canvas, modal, resource key or authored asset. Existing busy, clock/freeze and settings/background lifecycle gates remain in FirstLevelView and Commands. See basket-swap-tool.md for stage and verification evidence.


## Central magnet charging and centered docking (2026-11-30)
The existing Effects host presents the enlarged magnet at viewport center, then highlights only the reserved basket, shrinks/flys to its mouth and starts staggered real-item flights. Magnet/halo share one point; docking and landing retain the selected basket horizontal centerline, with vertical clearance only. Preserve the supplied icon orientation, returning its gentle charging sway to zero at docking. Reuse cached Glow/Trail/Sparkle sprites, the existing busy/input/countdown/freeze holds and modal/background lifecycle gates. No new Canvas, input surface, prefab or resource key. See magnet-tool.md for verified stage timing and local evidence.

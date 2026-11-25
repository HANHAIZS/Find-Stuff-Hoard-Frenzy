# Second-level animated pinch guide

The source video’s first3seconds were sampled to inspect thumb/index spreading, closing, arrows and fade timing. User photograph supplies diagonal orientation; broom/clock supply glossy toy material. Generated white glove Sprite is articulated with a24×24UI mesh, keeping wrist/palm base fixed. Two noninteractive cyan/white curved arrows follow the fingertips. A1.5sunscaled loop presents the gesture without automatically zooming the real scene.

The scene-local guide lives in existing Guides, near playable-area center. All graphics pass pointer input through. Observe actual PortraitScale.ZoomFactor, dismiss when it changes by0.005; touch-down, pair translation, HUD contacts and clamped zoom requests do not dismiss. Existing gesture rules/1–2xlimits remain unchanged. Pending guide hides during modal/loading/pause/busy/owner disable; completed guide stays dismissed thisround. By stated assumption following level1convention, each level2entry/restart shows it; no saveflag. Idle item hints wait until the zoom prompt finishes. No new Canvas, input gate, gameplay mutation, sound or imported video.

A25/25regression run passed for second/first-level guide, viewport and category/idle behavior. After smoothing procedural arrow edges, all5new guide cases passed again with fresh native captures. Actual raw-contact/wheel handlers, nonintercepting pointer rays, mesh animation/unscaled time, clamped/HUD/translation cases and lifecycle were checked. See verification.json for job IDs and diagnostic history. Project conventions pass with the existing Request advisory; no new compiler errors. Known Test Framework teardown exception remains separate. Read-only review approved.

Native512×486texture uses223584runtime bytes; one cached Resources load per level2view. Animated625vertex hand and2small arrow meshes update only while visible; no per-frame resource/dependency lookups or model writes. Device touch behavior and mobile GPU/CPU profiling remain unverified. Portrait screenshots cover pixel sizes, not a full Device Simulator safe-area sweep.

- [Animation preview](preview.gif)
- [Gesture detail](gesture-detail.gif)
- [Native pose contact sheet](poses.jpg)
- [1170×2532](guide-1170x2532-00.png)
- [1284×2778](guide-1284x2778-00.png)
- [1179×2556](guide-1179x2556-00.png)

Original generated PNG: Assets/Resources/Sprites/UI/Tutorial/ZoomHand.png, Resources key Sprites/UI/Tutorial/ZoomHand. Built-in imagegen generation prompt, source/reference paths and hash are in hand-generation.json. The GIF exports8native rendered phase samples at16/3fps; it is a sampled preview rather than continuous screen-recorded performance footage.

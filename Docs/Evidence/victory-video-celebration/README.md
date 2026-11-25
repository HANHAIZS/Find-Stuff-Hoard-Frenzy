# Transparent victory video integration

The two supplied WebM clips start together in the existing celebration stage after both prepare. Each keeps its source aspect ratio. Logo holds the completed final frame, Characters plays through to a transparent final frame. Video audio is muted and the existing victory music plays. Any screen tap opens settlement, including while videos are preparing.

Source originals are byte-identical under Assets/Art/Video/Victory. Native import confirms sourceHasAlpha, keepAlpha and enabled H264 transcode. ARGB RenderTextures retain decoded transparency. Preparation timeout/error/missing clip restores the original interactive logo. Hide/settlement releases GPU targets and stops both players. Pause/resume restarts the current celebration and clips retain cached asset references until owner destruction.

Final PlayMode job48537aac19584870ab33a9df2d17b33b passed18/18. Runtime checks cover unscaled decoding, start skew within2frames, actual transparent/opaque output pixels, final-frame behavior, early tap, owner cancellation, suspension, missing clip fallback, existing stars/rays/coin reward and Continue. Read-only review approved. See verification.json for complete provenance and remaining device checks.

Foundation validation passes with the existing Request advisory. The popup profile reports2existing root-child issues for Wallet HUD and Coin Reward Effects, which are preserved outside the new video subtree. Source/native audit shows only the view bindings and Celebration child list changed among existing objects. A known Test Framework teardown exception is recorded separately.

![Simultaneous playback, mid-animation](combined.png)
![Completed logo after characters disappear](final-frame.png)

These captures are Unity Editor rendering. Physical iPhone playback and GPU profiling remain unverified. Two source-sized ARGB targets require about15.8MiB before decoder buffers. Targets are released when the celebration ends.

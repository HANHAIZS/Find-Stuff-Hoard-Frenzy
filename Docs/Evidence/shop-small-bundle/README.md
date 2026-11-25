# Shop Small Bundle

Added the purple Bundles header and Small Bundle card below the existing Special Offers, before6coin offers. Supplied purple bag shows2000,4shared tools each×1, shared infinite-energy heart1h, footer Small Bundle and$4.99. All text uses existing MikadoBlack/white outline styling. The new button opens the existing purchase-message popup; no real IAP, balance spend or reward grant is introduced.

Only3new source PNGs are imported. Inset, InfiniteEnergy and PriceButton match the supplied originals by SHA256and reuse existing direct Sprite assets, as do all4tool icons. source-art.json records every input and shared asset. Editor import readback preserves original alpha, no mipmaps, uncompressed textures, max2048; new textures total6922400runtime bytes in Editor, not a device-memory claim.

Native prefab authoring clones the existing Starter subtree and changes only the clone, content height and original coin section Y. Protected original non-Transform component snapshot passed. A serialized-block audit confirms3existing blocks changed (view button binding, Offers height/children, CoinOffers Y),92new objects and0original removals. Original Starter card, quantities, offers, UI fitting and callbacks remain intact. One existing Canvas and Pages/scroll host; no new popup, Resources key, root or sorting owner. Content uses its authored1806height on resize instead of being reset to1306.

The first focused test failed on missing card. New2tests passed, then final8/8Shop-related PlayMode tests passed (job df1d124d85a54ed5b0780e1f8b1bb5b7). Native EventSystem interaction, purchase-popup routing, wallet invariance, hidden callbacks, reuse, exact contents,3portrait layouts, original Starter/coin/header behavior and last-product reachability are covered. Two old regression assertions expected the obsolete free1600coin addition; aligned them with the already documented coin-plus→Shop/no grant rule. Production wallet logic was not changed.

Native Page validator:valid,0issues. Project conventions pass with existing Request advisory. No new compiler errors; known Test Framework BackgroundWatcher teardown exception is recorded separately. Read-only review approved. Native Editor screenshots are not physical-device or full Device Simulator preset validation; real IAP and mobile profiling remain out of scope/unverified.

- [Shop initial view](shop-start-720x1560.png)
- [Small Bundle720×1560](small-720x1560.png)
- [Small Bundle1080×1920](small-1080x1920.png)
- [Small Bundle1170×2532](small-1170x2532.png)

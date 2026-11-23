# Independent read-only review

/root/review_menu_safe_area reviewed source and exact prefab/importer differences against backups. No Critical/Important/Minor findings. Checked coordinate spaces/anchors, fixed crest height, divider continuity, unchanged button hitboxes and motion, scoped authoring/identity, idempotence, full-rebuild hook and scene ownership. No Unity calls or file changes by reviewer; native/runtime verification is root-owned.

The native Simulator driver checks actual device render targets and wired five-tab callbacks/rapid retargets. Actual pointer raycasts are exercised by PlayMode tests, including changed safe insets and existing menu interruption tests. Editor-update pointer injection was unreliable during intermediate animated geometry, so the device driver uses the wired Button callbacks and does not claim independent device-context pointer verification. This harness distinction adds no runtime input changes.

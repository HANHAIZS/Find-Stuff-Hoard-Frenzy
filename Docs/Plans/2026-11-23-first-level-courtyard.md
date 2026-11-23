# First Level Courtyard Implementation Plan

> Implement inline with executing-plans and the project develop-foundation-feature workflow. Design and execution were authorized by the user's approved preview and Unity import request.

**Goal:** Replace Level01 with the approved courtyard and24actual interactable items.
**Architecture:** Reuse FirstLevelView/PortraitScale, QFramework level Commands/Model/System, existing authenticated level reader, shared HUD and settlement. Author data and scene references in a native project Editor builder.
**Tech Stack:** Unity2022.3, C#, native Sprite outlines, AES/HMAC envelope. The project has no Git repository; use recoverable external backups and protected hashes instead of worktrees/commits.

- [x] Audit later-level category/resource IDs and existing assets; inspect actual Sprite artwork before reuse. Back up Level01 scene/config and relevant test/spec; hash protected later assets.
- [x] Copy approved background, supply only missing item art as necessary, keep design mockup separate from runtime art.
- [x] Update existing FirstLevelTests content expectations to courtyard24/six4-item orders; verify failing baseline.
- [x] Implement native LevelOneCourtyardBuilder: source references and placements, independent final-alpha shapes, authenticated encoding, exact Level01 scene-reference update. Preserve source assets/import settings and unrelated components.
- [x] Run builder, verify serialized bindings, compile and focused EditMode tests. Open real scene and align support/contact positions from native screenshots.
- [x] Verify actual pickup/stash/refill/full win/replay/continue and portrait layouts using isolated save state; adapt existing appropriate tests only where old first-level content assumptions are obsolete.
- [x] Run shared regression/convention validation, check protected hashes, review final changes and evidence, restore real FileSaveStore and Level01 for user review, mark spec Verified only after evidence.

Completion requires actual playable content, not a full-screen flattened mockup; no known missing references or inaccessible items.

Completed2026-11-23. Actual24itempointer flow, final187tests and12Simulator profiles passed. Review fixes resolved. Evidence: Docs/Features/Evidence/first-level/courtyard-import/README.md. No Git repository or commits; recoverable backup remains outside Assets.

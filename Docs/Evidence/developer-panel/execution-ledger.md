# Execution ledger — developer-panel

Baseline a7a5a97; branch codex/developer-panel; approved design in prior user turn.
Ruling: use live Unity-bound feature branch rather than another worktree — preserves active Editor binding and avoids duplicate import. Cost: rollback uses Git commits.
Ruling: single debug-only Canvas, no Resources prefab — excluded classes must not leave release prefab missing-script references; use existing scene MikadoBlack font reference.
Ruling: unlock using existing completedThrough>=N−1 — preserves save schema and opens last level without falsely completing it.
Ruling: snapshot rollback promotes backup-only data to primary if needed — ISaveStore has no backup-only writer; preserve content rather than recreate a missing primary.
Preflight: coordinator consumes guarded partial methods, UI consumes guarded menu gate/events; release references must be guarded at every integration point. No conflicting interfaces.
Task1 active; Task2 pending; Task3 pending.

Task1 RED six missing-command tests f9b29660994c42a88f296f71378338d0 -> GREEN6/6 c339a8fc76834a14ab702fe3dd9cc5d2. Task2 real UI tests added before view implementation; expected missing-host RED.

Task2 RED3/3 missing-host e23b688d6cf44cdf94543714c8d8d52f -> GREEN3/3 8477d2674e3548ec9b21555690823afe. Same-frame confirmation fixture hit Window at depth=-1; await render frame before next user pointer, no production patch.
Whole-branch fresh review found Escape and popup CanvasGroup gate leak. RED2/2 56d236ec3cc84e09a56c538c7e93de8c -> guarded close-frame keyboard gate + popup/result group gate -> GREEN5/5 477c6ba622564fa2bb277fcdd499364b. Focused reviewer re-review clean.
Interrupted job51bd0a548a054d34a6bbe101b5c0c50e suffered Unity compilation/domain reload mid-run; stopped and cleared orphan, reset fixture registration; never counted as validation.
Full EditMode GREEN114/114 92d1235c4244464cbc934d1e4f7dcb2f. Full PlayMode bb3a5e1f403e4cce89376377ba2fd8e3 103/104; old victory click-anywhere regression hit DEV at top-left.
Ruling: hide only touch DEV during victory celebration, restore for settlement; F9 remains available — preserves existing tap-anywhere behavior and global keyboard access. Cost: touch-only dev access waits for settlement.

Full PlayMode job108ba7dd848245c8b3c1ef9d11f23fea was invalidated by a later Unity compile/domain reload while running; stopped/cleared and not counted. After synchronous import and no file writes during test run, full104/104 passed jobc3e92d353be74a568ccbb6fdd4ea6be4. Final victory-entry fix sanity review clean.
Both Player builds passed0errors/0warnings; real metadata checked development present/release absent (see verification.md).
Ruling: user explicitly waived iPhone safe-area layout checks for this personal developer UI — skip the device sweep. Attempted native setup code failed compilation before executing, so no native QA scene/store mutation occurred.
Ruling: consolidate implementation/fixes/evidence in one feature commit after full validation, and keep local feature branch without merge/push — user requested implementation and Git versioning, no remote integration.
Tasks1–3 complete. No deferred minor findings. Production store wiring read back as FileSaveStore, Editor not playing, Startup scene clean. See verification.md for final evidence.

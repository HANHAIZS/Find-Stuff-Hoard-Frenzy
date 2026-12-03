---
id: ios-release-101
title: Find Stuff Hoard Frenzy iOS 1.0.1 build
status: Verified
owner: Project
created: 2026-11-28
updated: 2026-11-28
---
# iOS 1.0.1 build

## Goal
Build and deliver the current corrected ten-level game as an iOS Xcode ZIP, plus signed binary only if an authorized signing identity is available. No TestFlight/App Store upload.

## User-visible behavior
Product Find Stuff: Hoard Frenzy; version1.0.1; bundle com.room.diy.design; build1; supplied Downloads/ICON.png. Release build Development=false so developer classes are excluded; existing DEV control is also hidden in Editor. Keep verified startup, level-entry and corrected placement/click behavior.
User explicitly requests fresh game progress,1600coins,5energy. Introduce a one-time progress schema2→3 reset and wallet schema1→2 reset. Existing purchase transaction IDs are retained to prevent paid-order replay; settings stay unchanged. New saves use current schemas and resume normally, not reset every launch. Preserve primary/backup before local reset.

## Out of scope
Publishing, real payments, credential changes, deleting unrelated saves, repeating reset on every startup, changing source artwork or level timers.

## Ownership and architecture
ProgressRepository and WalletRepository own versioned migrations through existing Foundation ISaveMigration; WalletSaveData defaults remain1600/5. Native Editor build helper configures PlayerSettings/icon and exports enabled scenes through BuildPipeline; export postprocessing writes Boolean false encryption declaration and automatic team signing. No Foundation changes or second architecture.

## Acceptance criteria
- [x] Exact product/version/bundle/icon and non-development flags read back from Unity and exported Info.plist.
- [x] One-time reset and preserved transaction ledger tested; settings unaffected.
- [x] Current project compiles and focused tests/validator pass.
- [x] Real BuildPipeline succeeds and export contains current game data, iOS icon catalog and native IAP dependencies.
- [x] Deliver ZIP plus checksums/build report; state signed-build availability precisely.

## Verification matrix
| Boundary | Evidence | Result |
| --- | --- | --- |
| Reset | Versioned-save tests | Passed; see evidence |
| Configuration | Native Editor/Info.plist readback | Passed; see evidence |
| Build | Actual BuildReport/log | Passed; see evidence |
| Signature | Identity/provisioning availability | Passed; see evidence |

## Definition of Done
- [x] Build output and verification report delivered locally.
- [x] No upload performed; unsigned export is not described as installable IPA.
- [x] Signing limitations and any manual check stated.

## Final result — 2026-11-28

Unity export succeeds with0errors/0warnings. Xcode27.2 ARM64 iOS15+ Release native build succeeds with CODE_SIGNING_ALLOWED=NO. Actual App Info.plist matches product title, bundle com.room.diy.design, version1.0.1/build1 and Boolean false encryption declaration. All19 icon slots exist; marketing icon1024×1024 RGB without alpha. Supplied icon hash matches source asset. DeveloperPanelView is absent from generated release game code.187/187EditMode and4/4post-configuration startup/purchase UI tests pass. Local profile readback:completed0,coins1600,energy5.

Delivered dated Xcode ZIP with workspace, source, native dependencies, README and BUILD_VERIFICATION.json. No Pods required. No signed IPA or Archive/upload claimed: requested teamCY5PTS6XYU has no local signing identity; configured SSH alias does not resolve and the known workstation address times out. Existing keys/accounts were not modified. User can sign/archive using the required team on their build machine. Evidence: [verification.json](../Evidence/ios-release-101/verification.json).

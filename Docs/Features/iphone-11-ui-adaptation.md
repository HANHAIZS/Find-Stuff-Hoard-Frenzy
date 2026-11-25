---
id: iphone-11-ui-adaptation
title: Add iPhone11family to the shared portrait UI matrix
status: Verified
owner: Project
created: 2026-11-25
updated: 2026-11-25
---

# iPhone11UI adaptation

## Goal

Add iPhone11,11Pro and11ProMax to the existing twelve iPhone12/13/14portrait UI configurations. All player-facing interfaces participate: Startup, Home/Shop/Rank/Team/Map, fixed bottom navigation and wallet HUD, Gameplay1–7HUD/tray/tools/countdown, both tutorials and shared settings/refill/quit/failure/revive/victory/purchase dialogs. Existing Developer panel is internal and remains outside physical safe-area polish per prior user instruction.

## User-visible behavior

Preserve fixed bar heights and gameplay white-rim/tool-center alignment. Main menu additionally reserves12design units above icon bounds (8more than before), as requested after the expanded device scope. Backgrounds fill the physical viewport; interactive controls respect the actual safe area, remain unclipped and avoid unintended overlaps. No runtime device-name special cases, new currency/state rules, SDKs or production-save mutations. Existing Screen.safeArea/Canvas fitting owns runtime behavior. Add missing Editor-only portrait profiles; keep installed package profiles and all existing twelve untouched.

## Out of scope

No new UI screens, gameplay/economy changes, production save writes, SDK changes, landscape/tablet redesign or physical-device certification. The internal Developer panel remains outside safe-area polish.

## Profiles and provenance

Unity installed package already supplies Apple iPhone11. Missing Pro/ProMax profiles use1125×2436 and1242×2688 respectively, verified against Apple technical specifications. Their portrait safe rectangles reuse installed Unity XS/XSMax profiles with identical display geometry (top132px, bottom102px). These are UI simulation inputs, not a hardware certification or a complete SystemInfo emulation.

[Apple iPhone11Pro specs](https://support.apple.com/en-us/111879). Runtime uses real Screen.safeArea on a physical device. Reference metadata lives in Assets/Settings/DeviceSimulator/iPhonePortrait/README.md.

## Ownership and architecture

Editor .device profile data under Assets/Settings/DeviceSimulator/iPhonePortrait, native generated meta files. Existing portrait scaling/helpers and popup owners remain authoritative. Diagnostic PlayMode tests use isolated MemorySaveStore and restore prior architecture, device and scene ownership after capture. No new scene, prefab or Canvas unless a reproduced defect requires a narrow documented fix.

## Acceptance criteria

- [x] All15Simulator configurations available, original12unchanged.
- [x] Three new profiles have correct portrait resolution and bounded safe rectangles.
- [x] Actual native Simulator captures/checks cover main pages, gameplay content/HUD and popup families on all3new devices.
- [x] Existing fixed navigation height, input, scroll and gameplay flow regressions pass.
- [x] No new compile errors; foundation validator passes; source scope and physical-device limitations recorded.

## Verification matrix

Native simulator checks passed. Physical device testing remains unverified. A Simulator render/check is not a Player performance or UIKit certification.

| Boundary | Verification | Status |
| --- | --- | --- |
| Profiles | Native import + source resolution/safe-area audit | Passed; see evidence |
| Main pages | Three device native render and interactive geometry | Passed; see evidence |
| Gameplay/popup families | Native captures, fixed HUD and visible-button bounds | Passed; see evidence |
| Regression | Existing12profiles + focused/full suites | Passed; see evidence |

## Definition of Done

- [x] Fifteen-profile coverage documented and required UI checks pass.
- [x] Evidence, source scope, validation and physical-device limitations recorded.

## Final evidence

[Native overview and exact verification](../Evidence/iphone11-ui/README.md). Three new profiles:84independently audited native captures with expected sizes/safe rectangles, five main pages + Shop/Map scroll endpoints,8popup families,7level HUDs and2guides. Original12profiles have native Home/navigation regression and unchanged profile hashes.43UI regression +19combined EditMode tests passed. Physical devices remain unverified. The existing low gameplay-circle policy is retained; all other action buttons use full safe-area bounds. No new scene/prefab/Canvas or runtime device-name rule was introduced.

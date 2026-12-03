---
id: ios-development-build
title: Local iPhone development build compatibility and signing
status: Verifying
owner: Project
created: 2026-11-24
updated: 2026-11-24
---

# Local iPhone development build

## Goal

Fix the two iOS12 deployment-target errors in Unity-iPhone/UnityFramework and the missing development provisioning profile in the current Xcode export. This is a personal Development build for the connected iPhone14. No App Store upload, distribution certificate, gameplay change, entitlement expansion or save migration.

## Ownership and architecture

Unity PlayerSettings own minimum iOS15 and automatic-signing defaults for subsequent exports. Use native Unity APIs for ProjectSettings and Unity PBXProject APIs for the existing generated Xcode project. The current file already has a user-authored minimum15 change while the loaded Unity settings still report12; reconcile through the native setter without reverting that intent. The exported project and signing account remain local build state. The selected non-secret development team ID is persisted in PlayerSettings so the next Unity export retains automatic signing. No account password, private key, provisioning profile or certificate is committed.

No QFramework Model/System/Command/Controller changes, scene/prefab/UI/Inspector bindings, resource paths, runtime allocation or performance changes.

## User-visible behavior and failure paths

- Existing main/framework/test/assembly build configurations target iOS15 or above; future Unity export uses15.
- Development signing uses automatic signing and the user's selected Apple Development/Personal Team.
- Missing Apple login or team leaves installation unverified; ask the user to complete their own login. Do not use unsigned installation or distribution signing as a workaround.
- Existing Xcode export is backed up before modification; account credentials and private signing material remain local.

## Acceptance criteria

- [x] Reproduce the exact three errors in xcode-device-before.log.
- [x] Read back Unity minimum15 and automatic signing.
- [x] Read back existing Xcode target/configuration minimum15.
- [x] Xcode compile no longer reports either deployment-target error.
- [ ] Signed device build succeeds using the user's team; otherwise record the concrete account/provisioning blocker.
- [ ] Validate conventions, record final logs and scope, and commit project-owned configuration/docs only.

Evidence logs/export are under the local workspace Builds folder, excluded from the Unity repository. No PlayMode test is needed for these configuration-only changes; native settings readback and real Xcode compilation verify the changed boundary. Status becomes Verified only when signing/build acceptance succeeds.

## Out of scope

App Store/TestFlight distribution, publishing, gameplay changes, certificate/private-key storage in Git, and unsigned installation.

## Verification matrix

| Boundary | Evidence | Result |
| --- | --- | --- |
| Before | xcode-device-before.log |3 reported errors reproduced |
| Unity source config | Native PlayerSettings readback |minimum15; automatic signing |
| Exported targets | Native PBXProject readback |4 targets minimum15 |
| After | xcode-device-after-ios15.log |deployment errors removed; missing team remains |
| Native compilation | xcode-device-compile.log |BUILD SUCCEEDED; compile-only without signing |
| Signed installation | Real connected iPhone14 |Personal Team/Apple Development profile ready; Xcode Run waiting for macOS keychain authorization |
| Conventions | Foundation validator |Passed with pre-existing MenuNavigationSystem ownership advisory |

## Definition of Done

- [x] Source and generated target defaults reconciled using native APIs.
- [x] No unrelated scene, prefab or gameplay changes.
- [x] Native compilation and convention validation pass.
- [ ] Signed development build/install succeeds, or remaining external prerequisite is explicitly reported.
- [ ] Final evidence and project-owned changes committed; status matches completed acceptance.

## Current verification notes

User completed Apple login. The only available Personal Team was selected in Xcode; it created a valid Apple Development identity and Xcode Managed Profile with no signing error shown. Xcode Run reached127/134 and paused in codesign waiting for macOS SecurityAgent approval. Computer Use refuses access to SecurityAgent, so the user must complete that local OS prompt; no alternate UI automation or credential handling is used.

Configuration changes are limited to minimum iOS15, automatic signing and the selected team identifier in ProjectSettings. The exported Xcode project's4targets×4configurations were read back at15.0. No runtime tests are added for this configuration-only fix.

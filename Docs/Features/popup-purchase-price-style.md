---
id: popup-purchase-price-style
title: Rounded green price outline on purchase popups
status: Verified
owner: Project
created: 2026-11-27
updated: 2026-11-27
---

# Popup purchase price style

## Goal

Refine green popup action typography to the supplied900 and Continue references.

## User-visible behavior

Match the supplied900-button reference: MikadoBlack ivory-white digits, a smooth dark-green contour and a small right/down bias that reads as depth. One contour mesh effect only; remove existing legacy Outline/Shadow effects from these digits to avoid duplicated edges. Apply to the900-coin More Lives (including zero-energy entry), Out of Time and Out of Space popup purchase prices, and the victory settlement Continue caption using the supplied second reference. Preserve existing text size, alignment, position, button art/layout, caption, price and purchase behavior.

## Out of scope

Price values, purchase/navigation logic, button geometry/art, other captions, Shop/Map styling, saves and scene structure.

## Ownership and architecture

Project-owned PurchasePriceOutline is a focused presentation subclass of existing RoundedTextOutline. Add an optional zero-default stroke offset to that shared base; Shop/Map subclasses keep their current geometry. Editor PopupPurchasePriceStyling owns the three exact Price text migrations plus the victory Continue caption and builder consistency. Existing Resources keys Prefabs/UI/Popups/EnergyShortagePopup, OutOfTimePopup and StorageFullFailurePopup stay unchanged; existing hosts load/cache/dispose these popups. Change only the Price Text color/font and mesh effect components through native PrefabUtility APIs. No Canvas, input gate, binding, modal, navigation, save, SDK or runtime model changes. Popup actions and click animations remain authoritative in current views/Commands.

## Acceptance criteria

- [x] Three Price texts and Continue caption use MikadoBlack and one rounded dark-green outline with subtle directional bias; no separate legacy Outline/Shadow or duplicate text.
- [x] Native capture matches the reference's clear smooth digit edges without clipping or coin collision.
- [x] Protected authored layout/button behavior and Shop/Map zero-offset outlines remain unchanged.
- [x] Compilation, native property readback, relevant popup runtime checks and Foundation validation pass.

## Verification matrix and failure behavior

Authoring fails if the targeted prefab/text is missing. No native asset writes via text editing. Inspect loaded prefab references/properties and native rendering after compilation. Existing input/lifetime behavior is exercised by focused popup checks; unavailable physical-device comparison is reported. Reuse cached24-sample contour generation; slight3-digit vertex increase is bounded and only rebuilt when UI text dirties. No per-frame texture work.

## Definition of Done

Verified only after native visual/property checks, compile and conventions. Evidence and scoped Git commit preserve unrelated staged iOS files.


## Final verification

Native four-popup capture and clipping check passed1/1; actual timeout/refill/storage/Continue checks passed4/4. All protected authored properties unchanged; Shop/Map default offset zero. Console0errors and Foundation validation passed (existing ownership advisory only). [Evidence and button crops](../Evidence/popup-purchase-price-style/README.md). No physical-device check.

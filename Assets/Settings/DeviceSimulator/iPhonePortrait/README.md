# iPhone portrait UI profiles

Missing iPhone13/base/mini and14family profiles for menu layout verification. These are portrait UI/safe-inset profiles, without cosmetic bezel overlays, and are not hardware/SystemInfo certification. Base metadata follows the installed Unity Device Simulator device package. Existing package profiles are untouched.

Sources: Apple iPhone13mini resolution https://support.apple.com/en-asia/111873 ; Apple iPhone14Plus https://support.apple.com/en-us/111854 ; other classic-notch profiles reuse corresponding installed Unity1170x2532 or1284x2778safe rectangles. 14Pro/ProMax portrait resolution/insets follow the primary .device source https://github.com/AliAlbarrak/com.unity.device-simulator-Apple-iPhone-14-and-15-models (1179x2556/1290x2796, bottom102/top177). 13mini uses physical1080x2340 with rounded portrait margins98bottom/144top, consistent with the mini display scale; validate on hardware before claiming exact UIKit inset reproduction.

These files add Editor Simulator choices only. Runtime layout uses actual Screen.safeArea and has no model-name branches.

## iPhone11family extension —2026-11-25

The installed Unity package provides Apple iPhone11(828×1792, bottom68/top88). New portrait-only Apple iPhone11Pro(1125×2436) and11ProMax(1242×2688) choices reuse the installed XS/XSMax display geometry and safe rectangles (bottom102/top132), with A13base metadata. Resolutions: [Apple11Pro](https://support.apple.com/en-us/111879), [Apple11ProMax](https://support.apple.com/en-us/111878). These inputs are for UI layout simulation; hardware/SystemInfo certification and exact physical UIKit inset validation remain outside scope. All original12profiles stay unchanged. Runtime continues to use Screen.safeArea. The coverage matrix now includes15models.

# iPhone portrait UI profiles

Missing iPhone13/base/mini and14family profiles for menu layout verification. These are portrait UI/safe-inset profiles, without cosmetic bezel overlays, and are not hardware/SystemInfo certification. Base metadata follows the installed Unity Device Simulator device package. Existing package profiles are untouched.

Sources: Apple iPhone13mini resolution https://support.apple.com/en-asia/111873 ; Apple iPhone14Plus https://support.apple.com/en-us/111854 ; other classic-notch profiles reuse corresponding installed Unity1170x2532 or1284x2778safe rectangles. 14Pro/ProMax portrait resolution/insets follow the primary .device source https://github.com/AliAlbarrak/com.unity.device-simulator-Apple-iPhone-14-and-15-models (1179x2556/1290x2796, bottom102/top177). 13mini uses physical1080x2340 with rounded portrait margins98bottom/144top, consistent with the mini display scale; validate on hardware before claiming exact UIKit inset reproduction.

These files add Editor Simulator choices only. Runtime layout uses actual Screen.safeArea and has no model-name branches.

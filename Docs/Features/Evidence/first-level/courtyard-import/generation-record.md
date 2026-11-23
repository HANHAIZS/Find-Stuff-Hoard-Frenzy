# Generated art and asset reuse

Tool: built-in image_gen (not Blender, not CLI/API fallback).

## Runtime assets

-Approved clean courtyard background: `Assets/Sprites/Level01/Courtyard.png` (910×1729), copied from generated image `exec-d9655454-aff3-49e9-9f05-372e25662b37.png`. Style: warm fine-brown-outlined 2D cozy game illustration; HOME's porch/fence/flowers/string lights, empty bench/table and open patio; no HUD/collectibles baked in.
-Transparent new cushion variant: `Assets/Sprites/Level01/CourtyardItems/CourtyardCushion.png` (1325×1187), generated image `exec-c03a189c-58bf-4fa8-913c-b79b9f354ffb.png`. Existing Level06/Items/200-7.png is the reference and remains byte-identical.
-Approved composite preview `exec-70b69246-eb1a-4db2-a236-d45ae379edae.png` remains a design reference only; it is not used as a gameplay background or texture atlas. Current actual UI always comes from the existing project.

## Exact new cushion prompt

Precise object edit for one new collectible sprite variant. Keep this exact square soft cushion silhouette, elevated three-quarter view, thin warm brown outlines, simple matte hand-drawn 2D casual hidden-object game style and gently shaded seams. Change the beige fabric to soft sunny golden yellow with a clearly readable cream-white repeating quatrefoil lattice pattern, matching a cozy garden party cushion. No tassels, no extra objects, no text, no border, no ground, no drop shadow outside the object. Preserve one cushion only, fully visible and centered, nearly filling the canvas with a small safe margin. Output an isolated game-item sprite on a genuinely transparent background. This is a new separate variant, not a change to the source asset.

## Existing finished Sprite IDs reused directly

-Paper Cups: Level06/Items/59-10,59-11,59-13,59-14.
-Hats: Level04/Items/11-1,11-2,11-3 and Level02/Items/11-4.
-Balls: Level07/Items/236-1,236-4,236-5,236-6.
-Drink Cans: Level04/Items/5-1,5-2,5-4 and Level03/Items/5-5.
-Snack Bags: Level06/Items/4-2, Level04/Items/4-3,4-6 and Level03/Items/4-7.
-Cushions: Level06/Items/200-7,200-8,200-9 plus the one new yellow Sprite.

Original resource IDs and raw PNG alpha were audited before generation. Existing shared import settings are not changed by outline baking. Exact placement/support coordinates and scene authoring are reproducible in `Assets/Scripts/Game/Editor/Levels/LevelOneCourtyardBuilder.cs`.

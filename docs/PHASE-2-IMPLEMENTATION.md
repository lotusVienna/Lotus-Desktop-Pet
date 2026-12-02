# Lotus Desktop Pet — Phase 2 implementation notes

## Runtime changes in this package

- Replaced the single-loop idle pose with layered low-amplitude breathing, torso sway and vertical bob.
- Added damped spring integration for head tilt, weight shift and the pet/pat reaction.
- Added autonomous randomized blinking (including occasional double blinks) and randomized idle head/weight gestures.
- Uses render delta time with a capped integration step, so spring motion is less dependent on monitor refresh rate and avoids large jumps after a stalled frame.
- Removed the duplicate timer-driven blink for skeletal characters; the skeletal renderer now owns blink timing.
- Kept the existing transparent-window drag, tray menu, character catalog and settings behavior unchanged.
- Added `secondaryMotion` values to Yunara's `rig.json` so the motion can be tuned without recompiling.

## Important art limitation

The current Yunara runtime artwork still contains only two authored transparent layers: `head.png` and `body.png`. The 12 PNGs in `animations/idle` are full-character pose images, not independently rigged parts. This phase improves the motion of the existing two-layer rig; it does **not** claim to add separate hair, braids, arms, sleeves, skirt, eyes or tassel bones.

For true secondary motion on individual parts, the next art deliverable must provide independently painted transparent PNGs aligned to the same 1024×1024 canvas, including clean overlap/underlap regions. Do not cut the existing flattened images automatically and present those cuts as finished rig art: that would create visible holes and edge artifacts.

## Build and verification

- Static source review completed.
- Windows WPF build must be confirmed by the repository's Windows GitHub Actions workflow. This Linux workspace does not have the .NET SDK installed, so a local Windows-targeted build was not run here.

# Lotus Desktop Pet — Yunara 2D rig Phase 1

## Delivered

- Replaced the old semi-3D-looking Yunara runtime artwork with a new clean 2D chibi illustration.
- Exported transparent 1024×1024 body and head layers from the character design sheet.
- Added a WPF skeletal-style renderer that moves the body and head independently.
- Added a 4.4-second idle cycle with subtle breathing, restrained shoulder/body sway and head counter-rotation.
- Added eased blink and pat response prototypes.
- Updated the app to use high-quality bitmap scaling and render-synchronized animation.
- Kept the character-pack system and PNG frame renderer as a fallback for future characters.
- Kept the app offline by default and retained explicit-only update checking.
- UI text and the application satellite-resource configuration remain Simplified Chinese only.

## Current limitations — stated explicitly

The current artwork is a two-layer rig (body + head), not a full production rig. Hair, braids, tassels, arms, clothing, eyes and mouth are still combined into those two images. The current blink is a subtle head-layer squash rather than a dedicated eyelid animation. The old 12 PNG idle sequence remains in the pack as fallback/history but is no longer the default Yunara renderer.

## Windows verification

This authoring environment does not contain the .NET SDK, so the Windows build cannot be executed here. Run the GitHub Actions workflow after uploading this ZIP. Do not tag a release until the build passes and the motion has been visually checked on Windows.

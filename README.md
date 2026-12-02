# Lotus Desktop Pet

**A modular, character-agnostic Windows desktop pet platform.** Yunara is the first bundled character pack, not the product identity.

## Project baseline

- New product/repository identity: `Lotus Desktop Pet` / `lotus-desktop-pet`.
- Technical starting point: the uploaded `v0.4.0-alpha.2` modular rebuild source.
- Historical source baseline: v0.2.2, preserved in `history/`; do not roll back to v0.1.4.
- VPet Core experiment: discontinued; no VPet Core runtime dependency.
- Target: Windows 10/11 x64, .NET 8 WPF.
- Default behavior: offline. Network access is only used when the user explicitly chooses **检查更新**.

## Current capabilities in this source package

- Borderless transparent WPF desktop window with a replaceable character renderer (skeletal layers or PNG frame fallback).
- Character-pack discovery from `Assets/Characters/*/character.json`.
- Character switching from the context menu and system tray.
- Yunara's first high-resolution 2D chibi model, rendered from independently transformable body/head layers with a smooth 30 FPS breathing-and-sway idle loop.
- Scale control (40%–160%), drag movement and saved position/settings.
- Click interaction, speech bubble, system tray hide/show and exit.
- Explicit GitHub Releases update check, configured for `lotusVienna/lotus-desktop-pet`.
- AI provider contracts are extension points only; no AI provider or network activity is active.

## Add or replace a character

Create `Assets/Characters/<id>/character.json` and place the referenced assets under that character's folder. For frame animation use PNG sequences; for the skeletal renderer provide `rig.json` and same-canvas transparent PNG layers. The `id` must match the directory name. Restart the app; the catalog discovers the new character automatically. Yunara is not hard-coded as the only supported character.

Example layout:

```text
Assets/Characters/
  yunara/
    character.json
    animations/idle/
  another-character/
    character.json
    animations/idle/
```

See [architecture](docs/REBUILD-ARCHITECTURE.md) and [animation status](docs/ANIMATION-STATUS.md).

## Build on Windows

Requirements: Windows 10/11 x64 and .NET 8 SDK.

```powershell
.\build_windows.bat
```

Output: `publish\win-x64`. Keep the EXE, DLLs, runtime files and `Assets` folder together. GitHub Actions also builds on pushes to `main` and manual dispatch.

## Current limitations

The first Yunara skeletal pass currently has two independently moving layers (body and head); hair, braids, arms, clothing and facial features are not yet individually rigged. Walk, Run, Sit, Sleep and emotion actions remain future work. The AI contracts are not a working AI feature. This package has not been compiled in the current authoring environment; the first Windows GitHub Actions run is required for compile verification.


## Phase 2 — idle motion upgrade

Yunara now uses layered breathing and sway, spring-based head/weight response, randomized idle gestures, and autonomous blinking. See [Phase 2 implementation notes](docs/PHASE-2-IMPLEMENTATION.md). The current artwork remains a two-layer rig; individual hair, braids, limbs, clothing and facial layers require a separate transparent-art pass.

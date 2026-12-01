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

- Borderless transparent WPF desktop window with PNG frame playback.
- Character-pack discovery from `Assets/Characters/*/character.json`.
- Character switching from the context menu and system tray.
- Yunara 12-frame Idle test sequence at 8 FPS.
- Scale control (40%–160%), drag movement and saved position/settings.
- Click interaction, speech bubble, system tray hide/show and exit.
- Explicit GitHub Releases update check, configured for `lotusVienna/lotus-desktop-pet`.
- AI provider contracts are extension points only; no AI provider or network activity is active.

## Add or replace a character

Create `Assets/Characters/<id>/character.json` and place the referenced PNG sequences under that character's folder. The `id` must match the directory name. Restart the app; the catalog discovers the new character automatically. Yunara is not hard-coded as the only supported character.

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

Only the Yunara Idle test sequence is included. Dedicated Blink, Walk, Run, Sit, Sleep, emotion and touch sequences are not yet produced. The AI contracts are not a working AI feature. This package has not been compiled in the current authoring environment; the first Windows GitHub Actions run is required for compile verification.

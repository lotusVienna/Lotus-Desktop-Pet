# Lotus Desktop Pet — modular architecture

## Product decisions

- Lotus Desktop Pet is the platform; Yunara is only the first bundled character.
- Keep v0.2.2 as the historical source baseline. Do not roll back to v0.1.4.
- VPet Core experiment is discontinued; no VPet assemblies or runtime dependency are used.
- Character packs are discovered from `Assets/Characters/<id>/character.json`.
- The app remains offline unless the user explicitly selects **检查更新**. AI integration is an optional future provider and is not active in this build.

## Runtime layers

```text
WPF Desktop Shell
  ├─ Transparent borderless window / drag / tray / context menu
  ├─ Speech bubble / scale / persisted position and preferences
  └─ Character switcher
       │
Character Catalog
  ├─ Reads Assets/Characters/*/character.json
  ├─ Validates character IDs, animation paths and frame names
  └─ Resolves default animation and character display metadata
       │
Animation Runtime
  ├─ AnimationClip (name, FPS, loop, ordered frame list)
  ├─ FrameAnimationPlayer (WPF DispatcherTimer + frozen BitmapImage cache)
  └─ PNG RGBA sequence playback
       │
Character Content Packs
  └─ Yunara / future characters / future animation and effect layers

Settings Service ── %LOCALAPPDATA%/LotusDesktopPet/settings.json
Update Service  ── explicit GitHub Releases check only
AI Contracts    ── future opt-in boundary; no network activity by default
```

## Character pack contract

```text
Assets/Characters/
  yunara/
    character.json
    animations/idle/idle_01.png ... idle_12.png
  <new-character-id>/
    character.json
    animations/<action>/*.png
```

Each `character.json` declares `id`, `displayName`, `defaultAnimation`, and animation entries containing a relative directory, FPS, loop flag and explicit ordered PNG frame names. The `id` must match the folder name.

PNG frames should be 512×512 RGBA with a real alpha channel, common character scale, stable registration and a shared ground line. Never use a promotional contact sheet as runtime frames; it must first be sliced into individual PNGs and checked for alpha.

## Implemented scope

- Independent WPF desktop shell, transparent background and no VPet Core dependency.
- Character pack discovery and switching. Yunara is the first pack.
- Yunara Idle test pack: 12 PNG frames at 8 FPS.
- User scale 40%–160%, saved character selection and window position.
- Left-click interaction, drag movement, speech bubble, context menu and tray controls.
- Explicit GitHub update check; no background update polling.
- Settings migration from the previous `%LOCALAPPDATA%/LotusYunaraPet` folder to `%LOCALAPPDATA%/LotusDesktopPet`.

## Artwork status

| Action | Frames | State |
|---|---:|---|
| Idle | 12 | Test sequence integrated; needs visual review on Windows |
| Blink | — | Not yet produced |
| Walk left/right | — | Pending |
| Run | — | Pending |
| Sit | — | Pending |
| Sleep | — | Pending |
| Happy / Think / Angry | — | Pending |
| Touch / head-pat reaction | — | Pending |
| Effects / floating orbs | — | Pending |

Do not label remaining actions as completed until their frame assets exist and have been tested.

## Build and validation

- Target: .NET 8 WPF, Windows x64, self-contained folder publish.
- Keep `PublishSingleFile=false`; keep runtime files and `Assets` together.
- GitHub Actions builds on `main`, manual dispatch and version tags.
- Only create a release tag after the Windows build and in-app visual test pass.
- This source package has not been compiled in the current authoring environment; Windows/GitHub Actions is the authoritative compile and runtime check.

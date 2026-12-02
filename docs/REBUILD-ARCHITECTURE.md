# Lotus Desktop Pet — modular runtime architecture

## Product decisions

- Lotus Desktop Pet is the platform; Yunara is the first bundled character, not the product identity.
- Windows 10/11 x64, .NET 8 WPF.
- VPet Core experiment is discontinued; no VPet runtime dependency.
- Character packs are discovered from `Assets/Characters/<id>/character.json`.
- The app remains offline unless the user explicitly selects **检查更新**.

## Runtime layers

```text
WPF Desktop Shell
  ├─ Transparent window / drag / tray / context menu
  ├─ Speech bubble / scale / saved position
  └─ Character switcher
       │
Character Catalog
  ├─ Reads character.json
  ├─ Validates character IDs and animation paths
  └─ Selects renderer by renderMode
       │
Animation Runtime
  ├─ SkeletalAnimationPlayer
  │    ├─ Shared-canvas transparent PNG layers
  │    ├─ Independent pivots and WPF transforms
  │    └─ CompositionTarget.Rendering + rig.json motion values
  └─ FrameAnimationPlayer
       └─ Frozen PNG frame cache for legacy/fallback character packs
```

## Character pack contract

```text
Assets/Characters/
  yunara/
    character.json
    rig.json
    layers/
      body.png
      head.png
    animations/idle/       # retained fallback/test sequence
  <another-character-id>/
    character.json
    animations/<action>/
```

`renderMode` may be `2d-skeletal` or `frames`. A skeletal character provides a `rig.json` and transparent PNG layers with a shared canvas and independent pivots. A frame character provides PNG sequences in the animation directories. New characters are discovered without hard-coding Yunara as the only character.

## Yunara current implementation

- Pure 2D chibi illustration, transparent 1024×1024 source layers.
- Two independently animated layers: body and head.
- Idle loop: 4.4 seconds, smooth breathing, restrained body sway and head counter-rotation.
- Blink and pat reactions are procedural prototypes.
- WPF render-loop updates; no disk reads during animation.
- High-quality bitmap scaling.
- Old 12-frame PNG sequence retained as fallback/history, not the default Yunara renderer.

## Explicit limitations

This is a first functional skeletal-style prototype, not a finished Spine/Live2D-equivalent rig. Hair, braids, tassels, arms, clothing, eyes and mouth are not yet independent bones/layers. Walk, Run, Sit, Sleep and full expression actions remain future work.

## Build and validation

- Target: .NET 8 WPF, Windows x64, self-contained folder publish.
- Keep `PublishSingleFile=false`; keep runtime files and `Assets` together.
- GitHub Actions builds on `main`, manual dispatch and version tags.
- The current authoring environment does not contain the .NET SDK; the Windows GitHub Actions run is required for compile verification.

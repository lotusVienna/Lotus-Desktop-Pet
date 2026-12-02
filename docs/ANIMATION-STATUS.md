# Animation status — skeletal prototype 0.2.0

| Action | Runtime | State |
|---|---|---|
| Idle | 30 FPS render-synchronized procedural motion | Implemented: smooth breathing, gentle torso sway and head counter-rotation |
| Blink | 0.20 s eased head-layer squash | Prototype implemented; eye artwork is not yet a separate layer |
| Pat reaction | Dampened body impulse + blink | Prototype implemented |
| Walk / Run | — | Not implemented |
| Sit / Sleep | — | Not implemented |
| Happy / Think / Angry | — | Not implemented |

## Current rig scope

- `body.png`: lower body and clothing silhouette.
- `head.png`: face, hair, braids and upper overlap region.
- Both layers share a 1024×1024 transparent canvas and move around independent pivots.
- `rig.json` is loaded by the runtime for idle timing and motion amplitudes.
- WPF `CompositionTarget.Rendering` drives updates; transforms are updated at render cadence, with no disk access during playback.

This is the first functional skeletal-style runtime pass, not a finished Spine/Live2D-equivalent rig. The next art pass should separate back hair, front hair, braids, tassels, arms, eyes and mouth into independent layers, then bind those parts to dedicated bones.

# Animation status — 0.3.0 Phase 2 runtime

| Action | Runtime | State |
|---|---|---|
| Idle | Render-synchronized breathing, layered torso sway/bob, spring head tilt and weight shift | Implemented on current two-layer artwork |
| Blink | Autonomous randomized blink with occasional double blink | Implemented; eye artwork is still part of the head layer, so squash is intentionally subtle |
| Pat reaction | Damped spring impulse and blink/head response | Implemented |
| Hair / braids / tassels | — | Not independently rigged; still baked into head/body artwork |
| Arms / sleeves / skirt / legs | — | Not independently rigged; still baked into head/body artwork |
| Walk / Run / Sit / Sleep | — | Not implemented |
| Happy / Think / Angry | — | Not implemented |

## Current rig scope

- `body.png`: lower body and clothing silhouette.
- `head.png`: face, hair, braids and upper overlap region.
- Both layers share a 1024×1024 transparent canvas and move around independent pivots.
- `rig.json` supplies idle and secondary-motion tuning values.
- WPF `CompositionTarget.Rendering` drives updates; images are decoded once and no disk access occurs during playback.

This remains a lightweight two-layer skeletal-style runtime, not a finished Spine/Live2D-equivalent rig. The next art pass must supply clean, separately painted transparent parts for back hair, front hair, braids, tassels, arms, eyes, mouth and clothing before those parts can receive independent bones.

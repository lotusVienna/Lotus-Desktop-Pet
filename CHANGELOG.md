# Changelog

## 0.1.0 — Lotus Desktop Pet foundation

- Rebranded the product and application assembly from Lotus Yunara Pet to Lotus Desktop Pet.
- Renamed the source project and namespaces to `LotusDesktopPet`.
- Updated GitHub Actions artifact/release package names and updater target to `lotusVienna/lotus-desktop-pet`.
- Kept Yunara as the first replaceable character pack.
- Added one-time migration of settings from the previous LotusYunaraPet local settings folder.
- Preserved v0.2.2 as the historical source baseline.
- No new animation actions or live AI provider are claimed in this release.


## 2026-12-02 — Build namespace and IO fixes

- Added explicit filesystem and LINQ imports to character discovery, frame playback, and settings persistence.
- Qualified WPF UI types that can collide with Windows Forms types (`MessageBox`, `Slider`, and `Color`).
- Preserved the replaceable character-pack architecture and existing workflow.

## 0.1.1 — Desktop interaction and animation refinement

- Replaced timer-driven frame stepping with WPF render-loop synchronization to reduce playback jitter.
- Cached decoded PNG frames and advanced frames against elapsed time to avoid cumulative timer drift.
- Increased Yunara idle playback from 8 FPS to 12 FPS; smoothness remains limited by the number and quality of source frames.
- Reworked mouse dragging to move the transparent desktop window directly while the character is held.
- Restricted satellite resource languages to Simplified Chinese and added publish-time cleanup for unused language folders.
- Kept the character-pack architecture so additional characters can be installed later.

## [0.2.0-alpha.1] - 2026-12-02
### Added
- Added Yunara pure-2D skeletal rig blueprint (`rig.json`).
- Added Phase 2 layer-export and idle-animation specification.
- Added the approved Yunara character design reference.
### Notes
- This is a rigging-preparation milestone, not yet a runtime skeletal animation release. Independent transparent layer artwork and the WPF rig renderer remain the next implementation steps.

## 0.3.0 — Phase 2 idle motion

- Added spring-based secondary motion, subtle weight shifts and autonomous randomized blinking for Yunara's current two-layer 2D rig.
- Added render-delta integration and configurable motion values in `rig.json`.
- Prevented the legacy idle timer from issuing duplicate blinks for skeletal characters.
- Documented the remaining requirement for individually separated character-art layers.

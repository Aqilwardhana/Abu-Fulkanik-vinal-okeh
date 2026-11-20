# VR polish — 20 November 2026

## Audit and scope
- Started from clean Git / saved scene, commit `95ca5ea` (“irsyad VR Penambahn air dan intraksi pembersih”).
- Irsyad added the existing water prefab (three particle systems), `WateringCanSprayer` (H toggle), and `WaterAshCleaner` (water could also clean).
- Reused that effect. Activate/Trigger now starts water; release/drop stops it. Particle contacts only wet the two demo targets; broom remains required to clean.
- Retained existing ash states, materials, reset flow, terrace logic, PPE, tracking, input-action assets, environment, and package versions.

## Changes
- Left Near-Far cast and visual reach: 4 m. Previously cast was 10 m but idle visual retracted to 0.25 m.
- Demo tools accept either tracked controller, one tool globally at a time. Right-hand workflow remains supported; targeting follows the selecting hand. F and optional right A retain persistent equip.
- Tool-to-tool collisions ignored to prevent dropped broom from launching the can.
- Same `Abu Halaman Demo 2` moved from `(6.088, 0.72173, 1.747)` to `(6.088, 0.72173, 3.5)`: old position was behind the full-width doorstep guard. No boundary or house collider changed.
- Original block hands were Cube meshes under `Hand Visual - Left/Right`, not tracking or gizmos. These visual-only parents are disabled, not deleted.
- Existing `gloves.glb` is a pair of overlapping loose gloves. Preserved it for PPE; tracked visuals use baked rounded palm/finger/thumb/cuff meshes with dark materials and safety stitching. No hand colliders or tracking changes.
- Existing world-space UI restyled with rounded panels, charcoal/off-white/orange palette, larger hierarchy and button hover/press colors. Indonesian meaning, buttons and listeners retained.
- Presentation-only `AbuSafetyButtonFeedback` adds hover/press tint to legacy 3D button surfaces without changing their commands.

## Simulator validation
Queued keyboard/mouse events through XR Device Simulator and XRI; no direct gameplay, select, equip or teleport calls. Automation temporarily routed input to Game View despite OS focus and restored settings/devices in `finally`.

Passed:
- MULAI → PPE; N95, goggles and gloves G/F equip and checklist; MULAI BERSIH → Outside.
- Dry sweep rejection with actual warning; persistent F equip after releasing G; simultaneous tool exclusion.
- Both targets Wet, actual material-property-block tint darkened.
- Existing particles emit on Activate and stop on trigger release; holding water does not clean.
- Both targets shrink during sweep, become Clean/hidden; exact `2/2 Abu Dibersihkan`; PPE retained and phase remains Outside.
- F drop, normal G/Grip release, simulated primary-button equip/drop, and WASD movement.
- Both tools selected/released with left controller (approximately 1.4–1.7 m).
- Additional left-controller simulator probe: can hovered/selected at 3.197 m, released normally; visible extent 3.115 m to collider, cast limit 4 m.

## Still manual / unverified
- Physical Meta Quest / Android build, controller ergonomics, stereo UI comfort and performance have NOT been tested.
- Actual action bindings inspected: left/right Select → GripButton, Activate → TriggerButton; right A → persistent equip. No keyboard is needed for Stage 3 hardware interaction.
- In Unity Game View, check final UI padding, hand appearance at several angles, and safe repeated tool drops.
- Legacy comfort-button hover/press probe was inconclusive: those welcome controls were not hoverable in the current runtime layout. Their activation/visibility was not forced or changed. Main MULAI and MULAI BERSIH were successfully clicked in the full simulator pass.
- On Quest: complete PPE; grab with either Grip, hold Trigger to water, release Grip to drop; use tools sequentially, sweep both wet patches, confirm 2/2; test optional right A and independent tracking.

No automatic commit, package upgrade, asset deletion, or Git history operation.

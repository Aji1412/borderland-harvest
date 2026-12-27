# 3D Diorama Placeholder Spec & DAW Audio Handoff (Gray)

## Scale & Metric Hygiene (`1 Unity Unit = 1 Meter`)
- **Diorama Slab:** `18m x 0.6m x 12m` centered at `(0, -0.3, 0)`
- **6 Garden Plots (`Plot_0..5`):** 2x3 grid at `X = -3.0, 0.0, 3.0`, `Z = -1.5, 1.5` (each `2.0m x 0.2m x 2.0m`)
- **Stone Well (`Well`):** `(-6.2, 0, 2.2)`
- **Hybridization Table (`HybridTable`):** `(-6.2, 0, -2.2)`
- **Rest Hut (`RestArea`):** `(0.0, 0, 4.4)`
- **Borderland Wall & Gate (`GateStop` -> `GateSpawn`):** Gate at `(6.6, 0, 0.0)`, Spawn outside gate at `(9.8, 0, 0.0)`
- **Camera 2.5D Octopath Setup:** Position `(0, 10.5, -13.2)`, Rotation `(38, 0, 0)`, FOV `30`

## Lighting & Render Pipeline Notes
- Works out-of-the-box on both **URP (Unity 2022.3 LTS / Unity 6)** and Built-in.
- For final art pass: enable URP Volume (`Tonemapping = ACES/AgX`, subtle `DepthOfField` Tilt-Shift, warm directional key + cool shadow fill).
- Export final `.glb` meshes from Blender with applied transforms (`Ctrl+A`), origin at base `(0,0,0)`, `< 15k tris` total diorama.

## Manual DAW Audio Hook IDs (Zero AI Audio)
Subscribe Bos's audio manager to `GameEvents.OnAudioHook(string sfxId)`:
- `SFX_HYBRID_POP` — Crystal pop when hybrid seed created
- `SFX_GATE_BELL` — Short borderland bell when merchant/applicant arrives
- `SFX_DISASTER_WARN` — Low rumble/wind on disaster start
- `SFX_CROP_CRITICAL` — Soft alert chime when plot water < 30
- `SFX_DEAL_ACCEPT` — Coin clink + warm chord on accepted trade / trust up
- `SFX_DEAL_REJECT` — Suspicious murmur / muted wood hit on rejected trade
- `SFX_WORKER_RESIGN` — Sad low pluck on worker departure

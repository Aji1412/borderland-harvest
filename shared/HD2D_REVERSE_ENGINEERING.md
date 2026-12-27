# HD-2D Visual DNA Reverse-Engineering Breakdown (Freed + Gray)

## 1. Evidence-First Analysis of Both References
- **Ref 1 (HD-2D Forest Cottage):**
  - Shadow `#151808` (lum 32.6) -> Olive Mid `#4A531F` -> Warm Sunlit Highlight `#B7C04F` (lum 140.0).
  - Key elements: diagonal additive volumetric sunbeams, emissive teal-cyan mullioned window contrasting warm gold roof shingles, layered pine trees, mushrooms, signpost, stone steps, top-left 3 pixel hearts.
- **Ref 2 (Octopath Traveler `#ue4fest` 2018 Village & Farm):**
  - High-contrast diorama: Warm-Slate Shadow `#1E1C15` (lum 36.2) vs Parchment Highlight `#D1D8BA` (lum 177.8), strong vignette drop (`-114.9` lum at edges).
  - Key elements: half-timbered cobblestone/plaster cottages with baked dark eave AO, staggered roof shingles, split-rail wooden farm fences, deeply furrowed normal-mapped brown soil ridges, wooden harvest crates, bright ochre sunlit paths, stepped rocky cliff banks.

## 2. Shader, PBR & Texture Pipeline Applied in `v0.6`
1. **Point-Filtered Pixel Albedo + Tangent-Space Pixel Normal Maps (`_BumpMap`):**
   Every 3D diorama material (`Mat_HD2D_Ground`, `Mat_HD2D_Path`, `Mat_HD2D_SoilFurrow`, `Mat_HD2D_HalfTimber`, `Mat_HD2D_ShingleGold`, `Mat_HD2D_Cliff`, `Mat_HD2D_Wood`, `Mat_HD2D_Stone`, `Mat_HD2D_Water`) pairs crisp `64x64` Point-filtered Albedo with a matched height-baked `_normal.png` (`BumpScale 0.8–1.4`).
2. **Matte Roughness Discipline:**
   `Metallic = 0`, `Smoothness = 0.05–0.12` on stone/wood/soil/roof so pixel art never looks like shiny plastic; only water (`Smoothness = 0.72`) and arcane crystal (`0.55`) catch crisp specular glints.
3. **Emissive Focal Accents (`_EmissionMap` + Point Lights):**
   Glowing mullioned windows (`tex_window_amber` on Rest Hut & Gate Lantern, `tex_window_teal` on Hybrid Lab) anchor focal warmth without blowing out shadows.
4. **Volumetric Sunbeams, Dust Motes & Tilt-Shift Vignette:**
   `HD2DAtmosphereController` drives 3 drifting diagonal additive god-ray shafts, sunlit pollen/ember particles, Trilight ambient contrast (cool slate sky shadow vs warm amber sun), linear depth fog, plus `PlaceholderUIStyle.DrawDioramaVignette()` for edge focus framing with zero Post-Processing package risk.

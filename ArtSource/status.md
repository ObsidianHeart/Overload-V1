# Overload art pass — status notes

Updated: 2026-12-20. Spec: `ArtSource/art-spec.md` (source PDF kept as `art-spec.pdf`).

## Tooling
- Blender 5.3.1 headless copy: `C:\Users\mohap\AppData\Local\Temp\opencode\blender-5.3.1\blender.exe`
  (run with `-b --factory-startup --python <script>`).
- Unity 6000.6.7f1: `C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe`.
  Never batchmode the real project; use the temp copy
  `C:\Users\mohap\AppData\Local\Temp\opencode\OverloadBuildTest`.
- The temp project's `Library/PackageCache` had been gutted (most package files missing -> CS0234 in
  InputSystem/UGUI). Fixed by robocopy `/MIR` of the real project's `Library/PackageCache` into the
  temp project and deleting temp `Library/ScriptAssemblies`. If compile errors about `UnityEngine.UI`
  or `EventSystems` reappear, check the temp package cache file counts against the real project.
- Temp-only helpers (not in the real project): `Assets/Editor/ArtImportCheck.cs` (creates materials,
  reimports `TestArrow.fbx`, dumps `art_import_check.json`).

## Done
1. `ArtSource/unity-reference.json` — reference pass for player, wrench, FP wrench, Spark drone,
   turret, shield bot, Core Warden, energy orb, health cell, 3 pickups, stun grenade, shield bubble,
   arena (floor, walls, gates, pillars, reactor core/wall, props) + sockets + 20 differences.
2. `ArtSource/scripts/common.py` + `ArtSource/scripts/test_arrow.py` — shared Blender helpers and the
   1 m arrow export test (`Assets/Art/Models/TestArrow.fbx`, 114 tris). Verified in temp Unity:
   scale 1:1 (Z size exactly 1.0), tip/tail on +Z/-Z (`Head` local Z +0.425, `Tip` empty +0.5,
   `Tail` empty -0.5), so Blender -Y forward maps to Unity +Z with default import settings
   (`bakeAxisConversion` false, `materialImportMode` ImportViaMaterialDescription).
3. Unity materials + import scripts (real project):
   - `Assets/Editor/CreateMaterials.cs`: creates 15 URP Lit materials in `Assets/Art/Materials`
     from the spec table (sRGB hex -> linear, HDR emission via `_EMISSION` keyword and
     `MaterialGlobalIlluminationFlags.RealtimeEmissive`, GPU instancing on, no textures).
     `ShieldBubble` is transparent (alpha 0.25, queue 3000, ZWrite 0, ShadowCaster pass off).
     The spec table names 15 materials although the budget line says "16 shared"; no 16th name is
     defined, so 15 were created.
   - `Assets/Editor/ModelMaterialRemap.cs`: AssetPostprocessor `OnAssignMaterialModel` for
     `Assets/Art/Models/*`, maps by material name to `Assets/Art/Materials/<name>.mat`, strips
     `.001`/`(Instance)`, falls back to `MetalDark` with an error log so no Blender material remains.
   - Verified in temp Unity (15 created, all 5 arrow renderers reference external materials, emission
     and transparency keywords persisted after import). Generated `.mat` + `.meta` copied back to
     the real project (plus script `.meta` files and folder metas).
   - Still open: ShieldBubble "fresnel rim" is not implemented yet (URP Lit has no rim term).
4. Player + third-person wrench, rounded detail pass (`ArtSource/scripts/player.py`,
   `ArtSource/models/Player.blend`, `ArtSource/previews/Player/`):
   - Rebuilt after the blockout was rejected as too boxy: lathe-revolved rounded white torso,
     pelvis and battery backpack, sphere head with a curved wrapping visor (`arc_band`), cyan
     chest disc in a dark bezel, 3 cyan backpack strips, ellipsoid shoulders/hands/thumbs/hips/
     knees, tapered forearms/shins, bevelled rounded feet. 16 bones (budget 24; root, hips,
     spine, head, arms/legs .L/.R), rigid 1-bone weights, 30 FPS baked actions.
   - `Player` mesh 3,888 tris, bounds x -0.524..0.524, y -0.265..0.425, z 0..1.600 (exact
     1.6 m spec height); materials PlayerShell, MetalDark, MetalMid, Cyan.
   - `Wrench_TP` 588 tris, 0.90 m long (handle 0.65, 0.28 wide x 0.08 thick C-jaw with Cyan
     strip, origin at grip, points -Y), attached to `hand.R`; total 4,476 tris vs 5,000 budget.
   - Sockets at rest: `WeaponSocket` (-0.44, 0, 0.54) on hand.R, `WrenchTip` (-0.44, -0.796,
     0.54) on the wrench, `ShieldSocket` (0, 0, 0.95) on spine.
   - Clips (actions): player_idle 60 loop, player_run 20 loop, player_attack1/2/3 9,
     player_dash 5, player_shockwave 18, player_hit 8, player_death 36. `animation-events.json`
     written for all characters from the spec tables.
   - `ArtSource/scripts/validate_models.py` written and PASSES for Player (budgets, bone/object/
     socket/action names, transforms, origin, height, materials, manifold/loose verts, loops).
   - `Player.fbx` exported to `Assets/Art/Models/Player.fbx` and test-imported in temp Unity:
     Generic rig, 16 bones, 9 clips at 30 fps, all named materials resolve to shared `.mat`s,
     rest pose exact (sockets verified from re-imported FBX with animation off).
   - (Approved and wired: `ArtModelLibrary.asset` + `ArtAnimationDriver`, runtime swap in
     `PlayerFactory`/`PlayerVisuals`, verified in temp Unity `-autotest` build and screenshots.)
5. First-person arms + wrench draft (`ArtSource/scripts/player_fp.py`, `ArtSource/models/PlayerFP.blend`,
   `ArtSource/previews/PlayerFP/`):
   - Armature `PlayerFPRig`: 9 bones (`fp_root`, `fp_upper.R`, `fp_forearm.R`, `fp_hand.R`,
     `fp_fingers.R`, `fp_thumb.R`, `fp_upper.L`, `fp_forearm.L`, `fp_hand.L`). The spec text lists
     these 9 names, but its triangle table separately says "first-person arm 10"
     (reported discrepancy; 9 built).
   - Single skinned mesh `PlayerFP` (1,248 tris; 656 verts; both forearms + hands, 4 fingers + thumb
     per hand, cuff + palm) + separate `Wrench_FP` (1,108 tris; 576 verts; handle 0.65 m with 3
     grip rings, C-jaw with 2 hex bolts, 2 Cyan strips, pommel cap) bone-parented to `fp_hand.R`.
     Wrench is 1,108 tris vs the spec's "~1,200" (-7.7%, reported). Total 2,356 / 3,000 tris.
   - Materials: MetalDark, MetalMid, PlayerShell, Cyan (4). Sockets: `WrenchTip` at the jaw centre
     (rest world (-0.380, -1.214, 0.036)); no other sockets.
   - Clips (actions, 30 fps): `fp_idle` 90 loop, `fp_run` 20 loop, `fp_draw` 12, `fp_attack1/2/3` 9,
     `fp_dash` 5, `fp_shockwave` 18, `fp_throw` 10, `fp_hit` 6. Contact frames 4/4/5; shockwave
     release 10; throw release 5.
   - Projection check (`fp_projection.json`, 60 deg vertical FOV 16:9, camera origin, forward -Y):
     all 10 clips PASS. `fp_idle` / `fp_run` / `fp_draw` (from f8 on) keep every on-screen vertex of the
     right arm inside NDC x >= 1/3 and y <= 0 (idle minX 0.357, maxY -0.309; run minX 0.358,
     maxY -0.278); left arm fully off-screen in idle/run/draw/attacks/dash/hit. Attacks sweep wider
     than the lower-right quarter for a moment; contact frames put the jaw near centre; shockwave
     (f10) and throw (f5) bring the left palm clearly on-screen (~280 verts).
   - `validate_models.py` extended with `SPECS["PlayerFP"]` and an `"origin": "camera"` mode: PASS.
   - `PlayerFP.fbx` exported to `Assets/Art/Models/PlayerFP.fbx` (not yet imported into Unity).
   - WAITING FOR USER APPROVAL of the FP arms/wrench look + clips before wiring the viewmodel
     into Unity.

## Next steps
1. After FP approval: add `PlayerFP` to `CreateArtModelLibrary` (`Id="PlayerFP"`, `Fbx="PlayerFP"`,
   `Animated=true`, `StatePrefix=null`, loops `fp_idle`/`fp_run`), regenerate in temp Unity, copy
   generated controller/asset/metas back, rebuild temp Windows player (`-buildTarget
   StandaloneWindows64`) + `-autotest`, check FP screenshots. Confirm existing `PlayerViewmodel` hook
   (FOV 60, near 0.01, layer 8, `fp_*` state names) plays arm + wrench.
2. Spark drone (blockout gate), turret, shield bot; arena; pickups/grenade/bubble; Core Warden
   (blockout gate); props/reactor; animation events + WebGL test.
3. Spark drone (blockout gate), turret, shield bot; arena; pickups/grenade/bubble; Core Warden
   (blockout gate); props/reactor; animation events + WebGL test.

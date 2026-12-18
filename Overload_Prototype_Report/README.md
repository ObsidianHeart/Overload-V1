# OVERLOAD — Playable Unity Prototype (V0.3)

Placeholder-art prototype built from the GDD in `Overload game design document 2.pdf`, the
**camera switch + pickups/effects** feature specs, and the **UI redesign specification**. Everything
is generated procedurally in Unity (primitives, runtime materials, procedural audio, uGUI) — no
external models, no Blender assets yet.

---

## 1. How to see it in Unity

Everything is already synced into this project.

1. Switch to the open Unity Editor window (Unity 6000.6.7f1). Wait for the status bar to finish
   recompiling / importing (a few seconds).
2. Menu **Overload ▸ Open Game Scene (Play This)** — opens `Assets/Scenes/Overload.unity`.
3. Press **Play**. The title screen appears; click **PLAY** or press **Enter**.

To just *look* at the arena in the Scene view without pressing Play:

- Menu **Overload ▸ Open Baked Arena Preview Scene** — opens `Assets/Scenes/Overload_Preview.unity`.
  This is a saved, static scene with real saved assets and **baked lightmaps** (Progressive CPU,
  Baked Indirect). The camera is already framed on the arena.
- A rendered image of that baked scene is at `Assets/Overload/Docs/Preview/arena_preview_baked.png`.

> If the menu bar does not show **Overload** yet, click into Unity and let it finish compiling
> (or press Ctrl+R). If anything looks stale, close and reopen Unity once.

Editable scenes:

| Scene | Purpose |
| --- | --- |
| `Assets/Scenes/Overload.unity` | The playable game. Contains only `Game Bootstrap` + camera; everything else is assembled at runtime. |
| `Assets/Scenes/Overload_Preview.unity` | Static, baked showcase of the arena (not in build settings). |

### Overload menu (Editor)

| Item | What it does |
| --- | --- |
| Open Game Scene (Play This) | Opens the playable scene. |
| Open Baked Arena Preview Scene | Opens the baked showcase scene. |
| Add Scene To Build Settings | Puts `Overload.unity` at build index 0. |
| Bake Arena Preview Scene (Baked Lighting) | Rebuilds materials/textures/mesh assets in `Assets/Overload/Generated`, re-marks static GI objects, bakes lightmaps and saves the preview scene + screenshot. |
| Rebuild Arena Preview Scene (No Lightmap Bake) | Same, without the lightmap bake. |
| Capture Baked Preview Screenshot | Re-renders the preview camera to `Assets/Overload/Docs/Preview/arena_preview_baked.png`. |
| Build Windows Prototype | Builds `Builds/Windows/Overload.exe`. |
| Build WebGL Prototype (itch.io) | Builds Gzip-compressed WebGL to `Builds/WebGL`. |
| Apply Prototype Player Settings | Product name, resolution, linear colour, Mono backend, WebGL fallback. |
| Validate Prototype Setup | Logs checks for scene, fonts, URP shaders, build settings. |

---

## 2. Controls

| Action | Input |
| --- | --- |
| Move (screen-relative in 3P, look-relative in 1P) | W A S D |
| Aim / look | Mouse (3P: aims on the ground · 1P: turns the robot, pitch ±60°) |
| **Switch view — 3rd person ⇄ 1st person** | **V** (works any time, including mid-fight; 0.25 s blend + lock) |
| Strike (3-hit combo 20 / 20 / 35) | Left mouse button |
| Shockwave (needs full charge) | Right mouse button |
| **Throw stun grenade** (at cursor in 3P / crosshair in 1P) | **G** (hold up to 2) |
| Dash (4 m, 0.15 s, 0.8 s cooldown, i-frames) | Space |
| Gain charge | Dash +10, landing a hit +8, decays 5/s after 1 s idle |
| Pause | Esc (opens the redesigned pause menu) |
| Menus | Mouse click, or W/S/A/D + arrow keys + Enter/Space, Esc to go back, R to retry on Game Over |

---

## 3. What is implemented

### Gameplay (GDD scope)
- **Player**: 100 HP, 6 m/s, 3-hit melee combo (20/20/35, 2 m reach, 120° arc), dash with
  invulnerability frames and cooldown, charge meter with shockwave at 100% (6 m radius, 40 dmg,
  2 s stun), trailing-damage health bar.
- **Arena**: 30 × 30 m octagonal arena, raised perimeter walls, 4 destructible-cover pillars,
  4 orange spawn gates (south / west / east / north sides), reactor core centrepiece and prop
  crates / consoles / pipes. Player and enemies are clamped to the arena.
- **Enemies** (all pooled, steering AI, weak points, telegraphs):
  - **Spark Drone** — fast flyer, strafes and dives, bursts sparks on death.
  - **Turret** — stationary ranged, telegraphed shots with a persistent orange **laser line,
    floor fire-lane strip and warning ring** that stay readable from the low 1P camera angle;
    the telegraph hides while the turret is stunned and returns afterwards.
  - **Shield Bot** — frontal energy shield, must be flanked or broken, closes to melee.
  - **Core Warden** (mini-boss, wave 5) — charge, radial burst, summons, phase 2 enrage at 50%.
- **Waves**: 5 waves exactly per the GDD tables, spawn-gate warnings, max 12 alive, summons
  counted, 25 HP health cell drops after each cleared wave, 1.5 s wave announcements, danger warnings.
- **Flow**: Title → Controls → Settings → Run (5 waves) → Victory / Game Over → Retry / Title.
  Best clear time is saved with PlayerPrefs. Pause menu, settings (**ambience / effects volume**,
  camera shake, mouse sensitivity), full redesigned HUD.
- **Presentation**: Orbitron / Rajdhani fonts (OFL, in `Assets/Overload/Resources/Fonts`),
  dark-metal + cyan/orange/green palette, cut-corner panels, custom hit-tested buttons,
  procedural sound effects, hit-stop, hit flashes, camera shake, FOV kick, damage numbers,
  ground telegraphs, shockwave rings, trails, HDR emissive materials, URP Bloom / Vignette /
  Colour Adjustments / Neutral tonemapping.
- **FX readability fixes (v0.2)**: FX pools are hard-capped (cubes 40, rings 9, beams 6, oldest
  released first) and burst counts toned down, removing the "screen full of effects" clutter when
  several enemies die or shockwaves land together; rings spawn at the right local position.
- **Fast Play Mode fix (v0.2.1)**: the project runs with **Enter Play Mode Options + Domain Reload
  disabled** (fast iteration), so static caches survive a Play session while the runtime-created
  ScriptableObjects are destroyed. `Core/StaticState.cs` now clears `GameContent`,
  `PickupContent`, `EnemyBase.Active`/`AnyDied`, `UiSprites` and `UiFonts` at every Play start, and
  the content caches also validate their elements. This fixes the second Play having **no pickup
  drops and no Core Warden** (verified with an Editor test that enters Play mode twice in one
  process — see `reentry_test.log`).
- **Core Warden burst fix (v0.2.1)**: the radial burst used to fire a flat ring at chest height
  (2.7 m), so the orbs always flew over the player and could never hit. The ring is now fired from
  the chest down onto the player's torso height/distance and rotated with the boss's facing, so the
  two dodge gaps sit to its sides and an idle player takes damage (autotest: HP 100 → 70 on an idle
  player).

### Camera switch (v0.2 feature spec)
- **V toggles** third person (default) and first person at any time, including mid-dash, mid-combo
  and while stunned; input state is shared so switching never leaves stuck movement or attack.
- **0.25 s pose blend** with a **0.25 s switch lock** (extra presses inside the lock are ignored);
  full control is kept during the blend.
- **3rd person**: 14 m follow camera, fixed 55° pitch, mouse aims on the ground, WASD is
  screen-relative, body + wrench visible, cursor unlocked.
- **1st person**: eye height 1.45 m, vertical FOV 80°, mouse look turns the robot, WASD is
  look-relative, pitch clamped to ±60°, body hidden (renderers masked, only right forearm, hand and
  wrench stay visible), cursor locked, centre crosshair dot, dash goes toward the move direction
  and kicks FOV +10° for 0.15 s, melee uses the same 120° arc aimed at the camera centre, the
  shockwave ring and screen pulse show, camera shake is halved, and **orange off-screen enemy
  arrows** orbit the centre dot (1P only; they turn red while the enemy telegraphs).
- Enemy numbers, HP, damage, telegraphs and orange warnings are **identical in both views**.
- The chosen view is saved in `PlayerPrefs` (`OverloadViewMode`) and restored on the next launch.

### Pickups & effects (v0.2 feature spec)
All numbers live in ScriptableObjects (`PickupDefinition`, `DropTable` in `Scripts/Data/Pickups.cs`,
created by `PickupContent`).
- **Drop rules**: one roll per kill — Spark Drone 12 %, Turret 20 %, Shield Bot 30 %; type weights
  Shield 40 / Stun grenade 35 / Buffer 25; max 2 pickups on the floor; no new drop within 8 s of
  the last one; bad-luck protection (after 8 kills without a drop the next kill always drops);
  Core Warden drops nothing, summoned drones drop normally; uncollected pickups expire after 12 s
  and blink during the last 3 s; collected within 1 m; the health cell stays separate.
- **Shield** (blue hexagon badge): absorbs 40 damage before HP for 10 s or until used; repicking
  refreshes to 40; automatic; blue bubble that reddens/cracks as it weakens; dash i-frames still
  work; breaking plays a glass-crack sound + small no-damage shockwave.
- **Stun grenade** (yellow canister with ring): G throws at the cursor (3P) or crosshair (1P), up
  to 10 m, 0.5 s arc flight with arc trail, then a pulse that stuns enemies within 4 m for 2.5 s,
  cancels their current attack and draws electric crackle on them. Core Warden is immune to the
  stun and is slowed 30 % for 2 s instead. Slow bots are stunned from any angle. Hold max 2.
- **Buffer** (purple lightning-bolt cell): +30 % move speed and +30 % attack speed for 8 s,
  refreshed on repick, no stacking, automatic; purple translucent aura shell + twin halo rings +
  light + speed lines; dash cooldown stays 0.8 s, shockwave unchanged.
- **HUD**: effect icons with countdown rings sit above the health panel (Shield value, Buffer
  seconds, Grenade count ×1/×2 + G keycap); crosshair and off-screen arrows are 1P only.

### Audio rework (v0.3)
- **Music is removed.** There is no music track or music volume setting anywhere in the build.
- A **continuous synthetic environment ambience bed** is generated at runtime (8 s loop, 44.1 kHz
  mono): low reactor hum, filtered wind/vent noise and slow swells. `AudioManager` crossfades it
  with the run state and lifts it slightly for the boss.
- Settings now expose **AMBIENCE** and **EFFECTS** sliders (0–100, live). Values persist in
  `PlayerPrefs` as `OverloadAmbienceVolume` (default 0.55) and `OverloadSfxVolume` (default 0.85);
  a legacy `OverloadMusicVolume` value is still read as the initial ambience fallback, so existing
  installs keep a sensible volume.
- All other sounds remain procedural: melee, shockwave, dash, hits, pickups, shield crack, grenade
  throw/zap, buffer start/end, UI clicks, boss telegraph/burst.

### UI redesign (v0.3)
The UI redesign specification is implemented in full, runtime-built with uGUI (see the deviation
notes in section 5):

- **Global rules**: 1920×1080 reference canvas with Scale With Screen Size / match 0.5, a **5 %
  safe area** for every HUD group, Orbitron 96 titles and Rajdhani body/labels, the specified
  colour set, 12 px cut-corner panels at 70 % with a 2 px cyan border, 420×64 buttons with a 4 px
  left accent bar and 0.08 s shared hover/keyboard-focus highlight, keycaps, segmented bars,
  0.15 s unscaled panel fades, mouse + keyboard navigation with one shared selection.
- **HUD**: 520×96 health panel (HULL INTEGRITY, bold HP number, 360×20 bar with green / yellow /
  red thresholds, 1 Hz pulse below 25 %, pale trailing segment after 0.6 s); 64×64 effect icons
  (shield hexagon + value, buffer bolt + countdown ring, grenade canister + count + G keycap) with
  0.2 s pop and blink under 3 s; bottom-centre 10-segment shockwave charge with label and RMB
  keycap, 1 Hz glow and READY at full; top-right wave panel (WAVE n / 5, fixed-width timer,
  hostile count); top-centre 800×18 Core Warden bar for wave 5 only (label, 0.4 s slide-in, 50 %
  notch, red → orange in phase 2); 1P 28 px ring/6 px dot crosshair with outline and 0.1 s hit
  marker; 1P off-screen arrows on a 260 px radius (orange, red while telegraphing); world enemy
  bars 96×8 scaled 0.6–1.2, shown 3 s after damage, no names; control-hint keycaps for the first
  20 s of a session; 0.3 s damage vignette plus a red wedge pointing at the attacker for 0.5 s;
  the HUD fades out while paused and on game over.
- **Title**: dark left→right gradient over a slow arena orbit, left-aligned block at x = 160 with
  OVERLOAD (Orbitron 120 + cyan glow), tracked "REACTOR BREACH PROTOCOL", PLAY / CONTROLS /
  SETTINGS buttons, footer tagline and "Prototype 0.3", and a best-time panel under the buttons
  once a run has been cleared; the title fades in 0.5 s and the buttons slide 0.3 s.
- **Controls**: centred 1100 px panel at 85 %, title above, BACK with an ESC keycap below, a fixed
  260 px keycap column with every description starting at the same x, 56 px rows with 1 px
  separators, sentence-case 24 px text, MOVEMENT / COMBAT / GAME groups, plus PICKUPS and TIPS
  boxes.
- **Pause**: 65 % black dim over the game with the HUD fading out, 560-wide panel with PAUSED
  (Orbitron 96) and "Wave n / 5 · mm:ss.t", RESUME (selected on open), RESTART RUN, SETTINGS,
  CONTROLS, a 24 px extra gap, then ABANDON RUN in the danger style; ESC keycap + "Resume" at the
  panel foot. Esc toggles pause; all animation uses unscaled time.
- **Confirm dialog** (560×240): Restart Run and Abandon Run open "Restart this run? Progress is
  lost." / "Abandon this run? Progress is lost." with CANCEL selected by default; keyboard
  Up/Down/Left/Right + Enter, Esc cancels and restores the pause selection.
- **Game Over**: 70 % dim, "RUN FAILED" in red, wave reached / time / enemies defeated, RETRY
  (primary, R keycap) and MAIN MENU.
- **Victory**: 60 % dim, "REACTOR SECURED" in cyan, clear time / best time, a NEW BEST badge when
  the record is beaten, PLAY AGAIN and MAIN MENU.
- **Settings**: AMBIENCE, EFFECTS and MOUSE SENSITIVITY sliders 0–100 with numbers, CAMERA SHAKE
  toggle, BACK; changes apply live and persist in PlayerPrefs.
- **Wave banner**: "WAVE n" in Orbitron 96 with a 32 px subtitle on a 140 px dark band at 55 %,
  centred at y ≈ 300 (top-anchored, so it stays clear of the boss bar on 21:9), 1.5 s with 0.2 s
  fades.
- **Responsive layout**: on 16:10 and narrower the bottom-centre HUD column (charge bar, hint row,
  danger line) shifts right just enough to clear the health panel; at 16:9 it is unchanged.
- **World health bars** are a separate screen-space canvas (sorting order 8) with 16 pooled bars,
  no per-frame allocations.
- Damage feedback, effect icons, the boss bar, wave banner and confirm dialogs were all captured
  and reviewed in the automated UI test (screenshots 15–31 in this folder).

### Technical
- Unity 6 (6000.6.7f1) URP, new **Input System** (`Keyboard.current` / `Mouse.current`), no
  Cinemachine, no NavMesh, no TextMeshPro dependency (uGUI `Text` with the bundled TTFs).
- Shared state machine (`GameManager.GameState`: Title, Controls, Settings, Playing, Paused,
  GameOver, Victory), ScriptableObject tuning data (`EnemyStats`, `WaveDefinition`, built in
  `GameContent`), object pools for enemies / projectiles / FX / pickups, no per-frame combat
  allocations in the hot paths.
- 47 runtime C# files (~12,070 lines) + 1 editor tool file (~450 lines) under
  `Assets/Overload/Scripts` and `Assets/Overload/Editor`. The UI is split by concern:
  `UI/UiTheme.cs` (colours, type scale, control data, procedural sprites), `UI/GameUI.cs` (canvas,
  layout helpers, navigation/input, sliders), `UI/GameUIHud.cs`, `UI/GameUIMenus.cs` (title,
  controls, settings), `UI/GameUIEndScreens.cs` (screen switching, pause/confirm, game over,
  victory) and `UI/WorldHealthBars.cs`.
- One screen-space overlay canvas (sorting order 10) for HUD and menus; the world enemy bars use a
  second canvas (order 8) so they draw behind the HUD. Menu buttons use custom hit-testing and a
  single shared selection highlight; there is no EventSystem, so mouse and keyboard can never
  highlight two buttons at once.
- All UI sprites (chamfered panels, frames, keycaps, bars, rings, arrow, wedge, icons, gradients)
  are generated once in `UiSprites` and cached; `StaticState` clears them (and `UiFonts`) on every
  Play start so fast Play Mode stays correct.
- Shield bubble and Buffer aura use translucent URP/Unlit materials (`MaterialLibrary.ShieldBubble`
  / `BufferAura`), pickup bodies use unlit HDR materials so they stay vivid at camera distance.
- `Core/StaticState.cs` resets all cross-session statics via `RuntimeInitializeOnLoadMethod`
  (`SubsystemRegistration`), so repeated Play sessions behave like a fresh launch.

### Baked / saved project assets
- `Assets/Overload/Generated/` — saved `ArenaPreviewLighting.lighting`, octagon floor mesh,
  floor grid texture, and 12 palette materials (`Materials/*.mat`) used by the preview scene.
- `Assets/Scenes/Overload_Preview.unity` + `Assets/Scenes/Overload_Preview/` — baked lightmaps
  (`Lightmap-0/1` colour + direction), `LightingData.asset`, reflection probe, 153 static GI
  objects.
- `Assets/Overload/Docs/Preview/arena_preview_baked.png` — baked scene render.

---

## 4. Test results (v0.3 build)

Automated runs were executed on the built Windows player (temp copy of the project, same
scripts/assets as here). The gameplay runs used 1600×900 / 1280×720; the UI runs also covered
1920×1080, 16:10 and 21:9.

| Test | Result |
| --- | --- |
| `-autotest` | Completed: 14 screenshots (`01_title` → `14_game_over`), all state transitions (Title, Controls, Settings, Playing, Paused, Victory, Game Over) logged, no exceptions; 60–68 FPS in combat at 1600×900. |
| Core Warden burst | Autotest forces wave 5 with the player idle and invulnerability off: HP 100 → 70 after the burst, proving the ring reaches the player instead of flying overhead. |
| Cache rebuild regression | Autotest destroys the live `DropTable` and `EnemyStats` and re-reads them: `drops=ok cap=2 definitions=ok wardenHp=600`, so a destroyed runtime cache self-heals. |
| Drop-rate log (200 kills per enemy kind) | Spark Drone table 12 % → raw rolls 19/200 (9.5 %); Turret 20 % → 35/200 (17.5 %); Shield Bot 30 % → 72/200 (36.0 %). Type weights across 400 rolls per table stayed near the configured 40/35/25. Live-rules pass at 0.6 s per kill shows the 8 s cooldown + bad-luck protection dominating (≈ 7 %, 13–14 bad-luck drops) — logged for transparency. |
| Pickup & effect checks | Spawned 3 debug pickups (all materials = Pickup Shield Blue / Pickup Yellow / Pickup Purple); stepping on the grenade pickup gave `grenades=1`; forced hit on a shielded player: shield 40 → 25, absorbed 15, HP 100 → 100; Buffer active: speed ×1.3, attack ×1.3. |
| View switch checks | `SetView(FirstPerson)` → cursor `Locked`, `visible=False`, `savedPref=1`; two toggles in the same frame → only the first applied (second ignored by the 0.25 s lock); after the lock the next V toggles back; `SetView(ThirdPerson)` → cursor `None`, `visible=True`, `savedPref=0`. |
| `-hittest` | Idle player vs. Turret + Spark Drone + Shield Bot: HP 100 → 75 → 65 → 30 → 15 → 5 → 0, Game Over screen; enemy attacks land. |
| `-soak` (autoplay bot, vulnerable) | Autoplay bot played with live enemy AI for the 180 s soak window and reached wave 4 with 10/100 HP — enemy attacks land, and the naive bot cannot simply tank the run. |
| `-soak -soakinvuln` (autoplay bot, invulnerable) | Autoplay bot cleared waves 1–5, Core Warden 600 → 0 HP, reached **Victory** in 87 s wall clock, 60 FPS, no exceptions. |
| UI screen test (`-uitest`) | 12 screens captured per resolution and reviewed: title with saved best time, controls, settings, wave banner, low-health HUD (15 HP, trail, red wedge, vignette, danger line), enemy world bars (3 damaged → 3 shown), boss bar in phase 2 (orange, 50 % notch), Abandon + Restart confirm dialogs (CANCEL default, cancel restores the pause selection), Victory with NEW BEST badge, title again with the new best time. No exceptions. |
| Resolution checks | 1280×720, 1600×900 and 1920×1080 on the real window; 1920×1200 (16:10) and 2560×1080 (21:9) with a virtual-canvas emulation (the test display is 1080p and Unity clamps larger windows). All screens fit; two layout issues were found and fixed: the bottom-centre HUD overlapped the health panel at 16:10, and the wave banner met the boss bar at 21:9. |
| Screenshot review | `16_controls_v03` shows identical description x positions and the pickups/tips boxes; `17_settings_v03` shows AMBIENCE / EFFECTS / MOUSE SENSITIVITY / CAMERA SHAKE; `19_low_health_wedge` shows the red wedge and low-HP treatment; `21_boss_phase2` shows the orange boss bar; `25_victory_new_best` shows the NEW BEST badge; `30_boss_21x9_2560x1080_emulated` confirms the banner/boss bar clearance. |
| Editor bake (`BakeArenaPreview`) | 153 static GI objects, lightmaps baked = True, preview screenshot rendered. |

Screenshots from the automated run: `Screenshots/01_title.png` … `14_game_over.png`,
`hittest_game_over.png`, the v0.3 UI set `15_title_best_time.png` … `26_title_after_new_best.png`,
1280×720 / 16:10 / 21:9 checks `27_controls_1280x720.png` … `31_title_21x9_2560x1080_emulated.png`,
plus `00_arena_preview_baked.png` (the baked Editor preview scene).
Raw logs are in this folder (`autotest.log`, `hittest.log`, `soak_invulnerable.log`,
`soak_vulnerable.log`, `uitest_1920x1080.log`, `uitest_1280x720.log`,
`uitest_1920x1200_emulated.log`, `uitest_2560x1080_emulated.log`, `build_windows.log`,
`build_webgl.log`).

| Build | Result |
| --- | --- |
| Windows x64 (`Builds/Windows/Overload.exe`) | Succeeded — 78.9 MB, Mono backend, .NET Standard. Playable build copied into this project. |
| WebGL (Gzip, fallback) | Succeeded — 13.4 MB (17 files, `WebGL.data.unityweb` 4.16 MB, `WebGL.wasm.unityweb` 9.70 MB). Output copied to `Builds/WebGL` and zipped at `Builds/Overload_WebGL_v0.3_itch.zip` (13.0 MB, `index.html` at the root). **Not uploaded** — see sections 6–7. |

---

## 5. Where this differs from the specification (and why)

The UI redesign spec assumes a particular production pipeline. This prototype is deliberately
runtime-built (no prefab assets, no TextMeshPro package, no EventSystem setup in the scene), so
the same visual and interaction rules were implemented with the project's existing conventions:

| Spec expectation | What v0.3 does instead | Effect / note |
| --- | --- | --- |
| TextMeshPro SDF text | Unity uGUI `Text` with TTF `Orbitron`, `Rajdhani-SemiBold`, `Rajdhani-Medium` (fake bold via `FontStyle.Bold` for the 44 px HP number) | Same type scale, sizes, tracking (manually simulated with characters-per-line spacing where used). Slightly softer glyph edges at large sizes vs. SDF, no TMP dependency. |
| Shared widget prefabs | Widgets are built in code from primitives + procedurally generated 9-slice-free sprites (`UiSprites` / `UiTheme`) | No prefab to accidentally edit or lose; identical look, small startup cost (once). |
| `UITheme` ScriptableObject asset | Static `UiTheme` class with the same tokens (colours, radii, sizes, fonts, timings) | Theme is in versioned C#; changing a colour is a one-line edit + rebuild. |
| Separate canvases per screen layer / EventSystem | One overlay canvas (order 10) holds every HUD group, screen root and confirm dialog; world health bars use a second canvas (order 8). No EventSystem: hit-testing, hover, keyboard focus and the single shared highlight are custom in `GameUI` | Guarantees exactly one highlighted control (mouse and keyboard can never disagree), keyboard-only navigation works for every menu/dialog. Trade-off: standard uGUI navigation/accessibility features are not present. |
| First-person view model on its own camera | The existing `PlayerVisuals` right arm / wrench is scaled to 60 % and posed lower-right in the same first-person camera (only right forearm, hand and wrench renderers stay enabled) | Keeps the centre third clear as specified; a dedicated view-model camera with depth isolation was not needed for the placeholder arm. |
| Pause / overlays as separate scenes | Screens are panels on the single canvas above the paused or live arena, with unscaled-time fades | Simpler state machine; no scene loads while playing. |
| (Layout) Wave banner centred at y≈300 | Banner is top-anchored at 230 px below the safe-area top edge (band 230–370 in 1080p reference units) | Identical position at 16:9; guarantees clearance above the boss bar at 21:9, where a centre-anchored placement would collide. |
| (Layout) Bottom-centre HUD column | Charge block, hint row and danger line shift right by `max(0, 530 + 334 − safeWidth/2)` reference pixels so they clear the 520 px health panel at 16:10 and narrower | No change at 16:9 (shift 0); at 16:10 the column moves 44 px right and the health number stays visible. |

Other intentional choices: menus open with their primary button selected, confirm dialogs select
CANCEL by default and restore the Pause selection when cancelled, Esc is handled only in
`GameManager.Update` so one press can never both close a dialog and unpause, and all UI
animation uses `Time.unscaledDeltaTime` so it still runs while `Time.timeScale = 0`.

---

## 6. Known limitations / open items

- **Placeholder art only.** Primitives, unlit/HDR materials, runtime-generated props. No Blender
  models, textures, animation clips or humanoid rig are in this build by design (waiting for art
  direction approval).
- **Display coverage of aspect ratios.** This workstation's desktop is 1920×1080 and Unity
  clamps both window size and `Screen.SetResolution` to the desktop, so 1280×720, 1600×900,
  1920×1080 (16:9), 1920×1200 (16:10) and 2560×1080 (21:9) are what was verified. 16:10 and 21:9
  were rendered through the `-uitest-res` virtual-canvas emulation (the UI is laid out for a
  canvas of that aspect and uniformly scaled to fit the 1080p window). 2560×1440, 4K and real
  ultrawide monitors share the same reference-unit layout as 1920×1080 (Scale With Screen Size,
  match 0.5) but were not run on native displays. One legacy-`Text` wrapping artefact was only
  visible under the emulation's downscale (the pickups line breaking "…press G." in Controls);
  on a real 16:10 screen the scale factor is 1.054 and the text fits.
- **Single canvas text renderer.** Dynamic uGUI fonts can re-rasterise atlas glyphs the first
  time a new size/string appears; that happens at screen build time, not during combat.
- **No gamepad/touch UI navigation.** Keyboard + mouse only, as scoped.
- **WebGL / itch.io.** The WebGL build compiles cleanly, but earlier feedback was that the
  itch.io WebGL build was not playable ("VERY BAD"). The v0.3 WebGL zip is built and attached
  here but **not uploaded**; the itch project remains an unpublished draft. Browser/GPU-specific
  WebGL issues could not be reproduced or fixed from this machine's native player runs.
- **Audio is fully synthetic.** Environment ambience is an 8 s procedural loop (hum + filtered
  noise + swells); it is not a composed soundtrack. All SFX are procedural one-shots.

---

## 7. What I need from you

1. **Play the Windows build** (`Builds/Windows/Overload.exe`) and look at the v0.3 screens:
   title, controls, settings, pause, confirm dialogs, low-HP HUD, wave banner, Core Warden bar,
   victory/game over. Tell me what feels off before I move on (numbers, spacing, wording,
   button order, anything).
2. **Approve or redirect the art direction.** Once approved I can replace the placeholder
   primitives with Blender assets (arena, player + wrench, three enemies, Core Warden, pickups)
   and textures.
3. **Decide what to do about itch.io / WebGL.** Given the "not playable" report, options are:
   keep the upload paused while we add a WebGL-safe fallback/quality setting; test a small
   diagnostic WebGL build on itch from a specific browser so I can see the console error; or
   ship Windows-only for now. Nothing has been uploaded or changed on the itch project for
   v0.3.
4. **Optional gameplay tuning** once you have played a full 5-wave run: drop rates, enemy
   health/damage, charge build-up, boss burst gaps.

---

*Files in this report folder:* `README.md`, `Screenshots/` (baked preview, automated captures,
v0.3 UI review set, resolution/aspect checks), and raw logs (`autotest.log`, `hittest.log`,
`soak_*.log`, `uitest_*.log`, `build_*.log`, `reentry_test.log`).


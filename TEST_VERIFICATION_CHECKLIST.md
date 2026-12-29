# Overload V1 - Test Verification Checklist
**Date:** 2026-12-29
**Build:** Windows + WebGL feedback implementation test

> **Latest update (tips):** tips now pause the game, carry a "Don't show tips again" check box,
> and the Gameplay Tips toggle moved from Settings into the pause menu. Tips no longer auto-fade.
> See `TIPS_PAUSE_FEEDBACK_RESULTS.md` for the current tips verification results.

## 🎯 Feedback Items Implementation Status

### ✅ 1. Camera System
- [x] **Distance**: Reduced from 14m to 10.5m (GameConstants.cs)
- [x] **Drift Fix**: Replaced SmoothDamp with Lerp in ArenaCamera.cs
- [ ] **Test**: Hold A or D for 2s in TP mode - camera should stay centered, no 30-40° rotation drift
- [ ] **Test**: Player should not slide to left edge of screen when holding A

### ✅ 2. FX Clearing
- [x] **ClearAll() Method**: Added to FxManager.cs
- [x] **PlayerDied()**: Calls `_ctx.Fx.ClearAll()` before Game Over panel
- [x] **BossDefeated()**: Calls `_ctx.Fx.ClearAll()` before Victory panel
- [ ] **Test**: Death sparks should NOT show through Run Failed panel
- [ ] **Test**: Boss death FX should NOT show through Victory screen

### ✅ 3. URP Shader Warnings Fix
- [x] **PC_RPAsset.asset**: m_UpscalingFilter set to 1 (Linear)
- [x] **Mobile_RPAsset.asset**: m_UpscalingFilter set to 1
- [x] **DefaultVolumeProfile.asset**: DepthOfField disabled (active: 0)
- [x] **DefaultVolumeProfile.asset**: PaniniProjection disabled (active: 0)
- [ ] **Test**: Player.log should have NO "GaussianDepthOfField stripped" warnings
- [ ] **Test**: Player.log should have NO "BokehDepthOfField stripped" warnings
- [ ] **Test**: Player.log should have NO "PaniniProjection stripped" warnings
- [ ] **Test**: Player.log should have NO "PostProcessing render passes will not execute" warnings

### ✅ 4. Pickup System Overhaul (Pickup.cs)
- [x] **Per-instance materials**: Each pickup creates its own additive material (no shared)
- [x] **Thin beams**: All three beams ~0.035 width (equal, not blooming)
- [x] **Equal brightness**: HDR alpha 0.4f for all (yellow no longer blooms into white column)
- [x] **Distance fade**: <1.5m hidden, >4m visible, smooth fade between
- [x] **Shield redesign**: Plus-shaped badge with corner chevrons (friendly symbol)
- [ ] **Test**: All three pickup beams (yellow/purple/green) should be equally thin and bright
- [ ] **Test**: Yellow beam should NOT bloom wider or fill half screen close-up
- [ ] **Test**: Beams should fade out within ~4m of player approach
- [ ] **Test**: Shield pickup should read as friendly badge, NOT blue orb + enemy marker
- [ ] **Test**: Standing near pickup (<1.5m) should hide beam/ring completely
- [ ] **Test**: Screenshot 05_pickups.png should show equal beam brightness

### ✅ 5. Player Cyan Rim Light (PlayerFactory.cs)
- [x] **Cyan under-light**: Added at y=0.4, range 2.8f, intensity 0.85f
- [ ] **Test**: Cyan glow visible under/around player capsule in TP mode
- [ ] **Test**: Rim light should enhance player visibility until real model arrives
- [ ] **Note**: FP dimming deferred (needs PlayerVisuals.cs extension)

### ✅ 6. Tip Panel Improvements (GameUITips.cs)
- [x] **Relocated**: Top-centre at y=-210 (under wave/boss panel)
- [x] **Text size**: 22px body text
- [x] **Max 2 lines**: Panel height 136px
- [x] ~~**Auto-fade**: 8s duration for all tips~~ → **Superseded:** tips pause gameplay until dismissed (any key except Esc, or click); check box "Don't show tips again"
- [x] **Removed footer**: Old footer text deleted
- [x] **Rewritten tips**: All fit in 2 lines max
- [x] **Once-per-run**: Already working via _tipsShownThisRun HashSet
- [ ] **Test**: Tip panel should appear top-centre, NOT middle of play area
- [ ] **Test**: All tips should fit in 2 lines at 22px font
- [x] ~~**Test**: Tips should auto-fade after ~8 seconds~~ → **Superseded:** gameplay freezes while a tip is shown and resumes on dismissal (verified in autotest)
- [ ] **Test**: Each tip shown only once per run (restart to see again)
- [ ] **Test**: Screenshot 04_wave1.png should show intro tip at top-centre

### ✅ 7. Key Hints with Action Labels (GameUIHud.cs)
- [x] **Action labels**: Move, Strike, Shockwave, Dash, Throw, View, Pause
- [x] **Label size**: 16px, secondary color
- [x] **Layout**: Centered under each key group
- [x] **Row dimensions**: 820px width, 56px height
- [x] **Safe layout**: HintsRowHalfWidth = 410f
- [ ] **Test**: Each key should have readable label below it
- [ ] **Test**: Labels should be: "Move" (WASD), "Strike" (LMB), "Shockwave" (RMB), "Dash" (SPACE), "Throw" (G), "View" (V), "Pause" (ESC)
- [ ] **Test**: Labels should be centered and readable at 1600x900 and 1920x1080
- [ ] **Test**: Screenshot 07_first_person.png should show key hints with labels

### ✅ 8. Enemy Arrows Draw Order Fix (GameUIHud.cs)
- [x] **Draw order**: Arrows built BEFORE crosshair in BuildFirstPersonOverlay()
- [ ] **Test**: Red off-screen enemy arrows should NOT draw over key-hint bar
- [ ] **Test**: Arrows should render behind HUD elements (z-ordering correct)
- [ ] **Test**: Screenshot 07_first_person.png should show arrows not covering key hints

### ✅ 9. UI Polish (GameUIMenus.cs)
- [x] **Slider tracks**: Thickened to 20px (was 12px)
- [x] **Slider knobs**: Thickened to 28px (was 20px)
- [x] **Hit-test math**: Track width 260f preserved
- [x] **Grenade description**: Mentions FP hold-G landing preview
- [ ] **Test**: Sliders in Settings should be visually thicker and easier to grab
- [ ] **Test**: Screenshot 03_settings.png should show thicker slider tracks/knobs
- [ ] **Test**: Controls screen G row should mention "hold G for landing preview, release to throw"
- [ ] **Test**: Screenshot 02_controls.png should show updated grenade description

### ✅ 10. Wave Pacing (WaveSpawner.cs + GameManager.cs)
- [x] **Wave-1 delay**: 3.5s ready time (was 0.55s)
- [x] **Boss delay**: 1.2s (unchanged)
- [x] **Health restore**: 25 HP heal on wave clear (GameConfig.WaveHealAmount)
- [ ] **Test**: Wave 1 should have 3-4s "get ready" before first enemy spawns
- [ ] **Test**: Player should be healed on wave clear (not enter wave 2 at low HP)
- [ ] **Test**: Bot should not die immediately at wave 2 start (was 10 HP bug)
- [ ] **Test**: First enemy hit should occur within reasonable time (~3-5s, not instant)

### ✅ 11. FP Grenade Preview Polish (GrenadePreview.cs)
- [x] **Arc width**: Reduced to 0.055f (was 0.075f)
- [x] **Ring width**: Reduced to 0.09f (was 0.12f)
- [ ] **Test**: FP grenade preview arc should be thinner/cleaner
- [ ] **Test**: Landing ring should be thinner
- [ ] **Test**: Screenshot 07b_fp_grenade_preview.png should show thinned preview

## 🔍 Autotest Verification Points

### Screenshots to Review:
1. **01_title.png**: Title/tagline should not overlap reactor glow (may need separate fix)
2. **02_controls.png**: Grenade description mentions hold-G preview
3. **03_settings.png**: Thicker sliders visible
4. **04_wave1.png**: Intro tip at top-centre, wave-1 delay timing
5. **05_pickups.png**: All three beams equal brightness, thin, equal width
6. **06_effects_hud.png**: HUD layout check
7. **07_first_person.png**: Key hints with labels, arrows not over hints, cyan rim light
8. **07b_fp_grenade_preview.png**: Thinner arc/ring
9. **09_paused.png**: Pause menu check (tips button label TBD)
10. **14_game_over.png**: No death sparks showing through panel

### Player.log to Check:
- [ ] NO "GaussianDepthOfField stripped" warnings
- [ ] NO "BokehDepthOfField stripped" warnings
- [ ] NO "PaniniProjection stripped" warnings
- [ ] NO "PostProcessing render passes will not execute" warnings
- [ ] Material `_EmissionColor` warning may still appear (UnlitHdr shader limitation, not critical)

### Autotest.log to Check:
- [ ] Pickup material names show per-instance materials (not shared "Additive")
- [ ] Camera distance ~10.5m verified
- [ ] Tips enabled/disabled toggle working
- [ ] FP grenade preview shown/hidden correctly
- [ ] Shield absorb test passes
- [ ] All prior regression tests pass (turret lock, viewmodel leak, cache rebuild)

## 🚫 Deferred Items (Not Implemented)

### 1. PlayerVisuals Rim Light FP Dimming
**Reason**: Requires extending PlayerVisuals.cs initialization to track rim light component and dim in SetFirstPerson()
**Status**: Deferred - rim light added but always visible in both modes
**Future**: Pass rim light reference through Setup() and add dimming logic

### 2. Pause Menu "TIPS: ON/OFF" Label
**Reason**: Current implementation uses "DISABLE TIPS" / "ENABLE TIPS" toggle button
**Status**: Deferred - functional but label doesn't match Settings exactly
**Future**: Track button in BuildPausePanel and update RefreshTipsControls()

### 3. Spark Drone Fairness Balancing
**Reason**: Requires gameplay testing and enemy AI/stats tuning
**Status**: Deferred - wave-1 delay added, health restore added, but drone damage/speed not changed
**Future**: Playtest and adjust EnemyStats for SparkDrone if too aggressive

### 4. Title/Tagline Reactor Glow Overlap
**Reason**: Visual positioning issue, may need camera/lighting adjustment rather than UI code
**Status**: Deferred - requires scene/lighting changes
**Future**: Adjust title screen camera or add UI background panel

## 📊 Build Checklist

### Windows Build (Temp Project)
- [x] Sync all modified scripts from real to temp (excluding GameBootstrap.cs)
- [x] Preserve temp test harness (MD5: 28DF09105B0D10685719465ACBA71953)
- [x] Sync URP settings assets
- [x] Build via Unity batchmode
- [x] Run autotest with screenshots
- [ ] Review all 17+ screenshots for visual changes
- [ ] Check Player.log for shader warnings
- [ ] Check autotest.log for test assertions

### WebGL Build (Temp Project)
- [ ] Build via Unity batchmode (switches active platform)
- [ ] Serve via Python http.server on port 8765
- [ ] Load http://127.0.0.1:8765/index.html in browser
- [ ] Verify shader warnings in browser console
- [ ] Manual UI testing (tips, pickups, sliders, arrows)

## 🎮 Manual Testing Priorities

1. **Pickup beams**: Walk toward each pickup type, verify equal brightness and fade
2. **Shield visual**: Confirm new plus+chevron design doesn't look like enemy marker
3. **Tip panel**: Read all tips, verify 2-line fit and top-centre placement
4. **Key hints**: Check labels align properly at various resolutions
5. **Wave pacing**: Feel "get ready" delay, confirm health restore after wave clear
6. **Camera drift**: Hold A/D for 2s in TP, verify no rotation/sliding
7. **FX clearing**: Die and check Game Over, beat boss and check Victory - no FX bleed-through
8. **Grenade preview**: Hold G in FP, verify thinner arc/ring

## ✨ Success Criteria

### Critical (Must Pass):
- ✅ All 8 major feedback items implemented in code
- ✅ Project compiles without errors
- ✅ Windows build succeeds
- ✅ Autotest runs to completion without crashes
- ⏳ URP shader warnings eliminated in Player.log
- ⏳ All prior regression tests still pass

### High Priority (Should Pass):
- ⏳ Pickup beams visually equal and thin in screenshots
- ⏳ Tip panel at top-centre, not middle of play area
- ⏳ Key hints show action labels in FP screenshot
- ⏳ Camera drift eliminated (manual test)
- ⏳ FX cleared in Game Over/Victory panels

### Medium Priority (Nice to Have):
- ⏳ WebGL build succeeds and runs
- ⏳ All deferred items documented for future work
- ⏳ Title/tagline overlap addressed or documented

---
**Next Steps After Test Verification:**
1. Review all autotest screenshots and logs
2. Address any critical failures immediately
3. Document any visual regressions or new issues
4. Proceed with WebGL build if Windows tests pass
5. Final summary report with before/after comparisons

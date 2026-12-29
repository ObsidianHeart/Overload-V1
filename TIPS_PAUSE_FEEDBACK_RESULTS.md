# Overload V1 - Tips Pause, Check Mark & Pause Toggle (Latest Feedback)
**Date:** 2026-12-29
**Status:** ✅ Implemented, built and verified (Windows build + autotest + uitest)

> This round supersedes the tips-related notes in the earlier reports
> (`IMPLEMENTATION_SUMMARY.md`, `FINAL_SUMMARY.md`, `FEEDBACK_IMPLEMENTATION_RESULTS.md`,
> `COMPLETE_IMPLEMENTATION_REPORT.md`, `TEST_VERIFICATION_CHECKLIST.md`): tips no longer
> auto-fade after 8 seconds and the Gameplay Tips toggle now lives in the pause menu,
> not in Settings.

---

## Requested Changes

1. Move the Gameplay Tips toggle out of Settings into the pause menu.
2. Pause gameplay while an in-game tip is on screen so the player can read it.
3. Add a check mark inside the tip so the player can turn tips off from there.

---

## What Changed

### 1. Gameplay Tips toggle moved to the pause panel
**Files:** `Assets/Overload/Scripts/UI/GameUIMenus.cs`, `GameUIEndScreens.cs`, `GameUI.cs`

- Removed the `GAMEPLAY TIPS` row from the Settings screen (it now has 4 rows:
  Ambience, Effects, Mouse Sensitivity, Camera Shake). Settings panel height reduced
  `392 -> 320`, stack height `584 -> 512`, separator loop `4 -> 3`.
- Replaced the old `DISABLE TIPS` / `ENABLE TIPS` pause button with a compact toggle row
  (`GAMEPLAY TIPS` + ON/OFF value + 64x30 switch) built by `BuildCompactToggleRow()` at the
  same slot in the pause menu (y = -508). It is part of keyboard/gamepad navigation and
  flips the same `OverloadTipsEnabled` preference.
- `ApplyRowVisual()` now brightens a row's accent bar when highlighted (used by the toggle row).
- `RefreshTipsControls()` updates the pause row (removed the old `_pauseTipsButton`/`_tipsRow`).

### 2. Tips pause gameplay
**Files:** `Assets/Overload/Scripts/Core/GameManager.cs`, `GameFeel.cs`, `PlayerEffects.cs`,
`Assets/Overload/Scripts/UI/GameUITips.cs`, `GameUIHud.cs`

- `GameManager` gained `_tipPause` / `TipPaused` / `SetTipPause(bool)` and a single
  `ApplyTimeScale()`. While `State == Playing` and a tip is active, `Time.timeScale = 0`;
  the state stays `Playing` (so the tip/HUD keep updating with unscaled time).
- The cursor is unlocked while tip-paused (`ApplyCursor(state == Playing && !_tipPause)`) so the
  check box can be clicked in first-person view too; it re-locks when the tip is dismissed.
- `StartRun()` clears `_tipPause`; leaving to Title/GameOver/Victory clears it; Paused and
  Controls/Settings-from-Pause still freeze as before.
- `GameFeel.HitPause` ignores hit-stop while `Time.timeScale <= 0`, so a hit on the frame a tip
  appears cannot override the freeze.
- `PlayerEffects.Update` returns early when `Time.timeScale <= 0`, so dismissal keys (like G)
  never start a grenade preview/throw during a tip.
- Tips no longer auto-fade after 8s: the tip fades in, stays until any key (except Esc, which
  still opens the pause menu) or mouse click, then fades out (0.18s) with a 0.25s gap before
  the next queued tip. The game stays frozen across the whole queue.
- Added hint text `CLICK OR PRESS ANY KEY TO CONTINUE` next to the `TIP` tag.
- Wave announcements are held while a tip is active so the banner never covers the tip.
- Added `GameUI.DismissTips()` (closes the tip + queue immediately) for input scripts/tools.

### 3. "Don't show tips again" check mark inside the tip
**File:** `Assets/Overload/Scripts/UI/GameUITips.cs`

- Top-right of the tip panel: 24x24 check box (Keycap fill/frame) + two rotated bars forming
  a check mark + label `Don't show tips again` (16px).
- Clicking the box (or its label) toggles `_tipDontShowAgain`: checking it sets
  `TipsEnabled = false`, persists `OverloadTipsEnabled = 0`, drops the remaining queued tips,
  and leaves the current tip on screen to finish reading until dismissed. Unchecking re-enables.
- Box hover brightens the label; the checked state fills the box cyan with a white check mark.
- Checkbox state resets for each new tip; the pause toggle and check box stay in sync.

---

## Iconography / Layout Notes
- Tip panel unchanged in size (720x136) and position (top-centre, y = -210, under the wave/boss
  panel); body text remains 22px max 2 lines.
- Tag moved to x=28, hint text at x=92, check row right-aligned (-18, -8).

---

## Verification (temp build `C:\...\Temp\opencode\OverloadBuildTest`)

**Build:** `ExitCode=0`, `[Overload] Build succeeded: Builds/Windows/Overload.exe (80.4 MB)`, no `error CS`.
The production `GameBootstrap.cs` was also swapped into the temp project for a compile-only pass
(`ExitCode=0`, no compiler errors) and the temp harness was restored afterwards.

**Autotest (`Overload.exe -autotest -screen-width 1600 -screen-height 900 -screen-fullscreen 0`):**
```
Intro tip check: enabled=True visible=True title='THE MISSION' bodyLen=96 paused=True timeScale=0 runTimeDelta=0.000 cursorLock=None cursorVisible=True
Tip 2 check: visible=True title='MOVE & AIM' paused=True timeScale=0
Tip 3 check: visible=True title='DASH - SPACE' paused=True timeScale=0
Tip 4 check: visible=True title='STRIKE - LMB' paused=True timeScale=0
Tip dismiss check: dismissed=4 visible=False paused=False timeScale=1 tipsEnabled=True
Tip check test: visible=True title='SALVAGE CELL' paused=True timeScale=0 dontShow=False
Tip check click: screen=(981, 661) dontShow=True enabled=False pref=0 visible=True paused=True timeScale=0
Tip after disable: visible=False paused=False timeScale=1 enabled=False pref=0
Tips re-enabled: enabled=True pref=1
Tips toggle placement: settingsToggles=1 pauseToggle=True label='GAMEPLAY TIPS' value=ON
Tips off check: enabled=False pref=0 tipVisible=False pauseToggle=OFF
Tips on check: enabled=True pref=1 pauseToggle=ON
Resumed paused=False timeScale=1
=== AUTOTEST COMPLETE ===
```
- Run time did not advance while the tip was shown (runTimeDelta 0.000), tips advanced on Space,
  and the game resumed with timeScale 1 after the queue was cleared.
- Clicking the check box disabled tips, saved the pref, kept the current tip readable, then
  dismissed cleanly; no further tips appeared.
- Settings now has only 1 toggle (Camera Shake); the pause panel has the Gameplay Tips toggle.

**UITest (`Overload.exe -uitest ...`):** all 12 screenshots produced, `=== UI TEST COMPLETE ===`,
no errors.

**Screenshots reviewed:**
- `AutoTest/04b_tip_paused.png` - intro tip top-centre, paused HUD timer 00:00.0, checkbox + hint.
- `AutoTest/08b_tip_checkbox.png` / `08c_tip_checked.png` - check box unchecked -> checked (cyan), tips disabled while tip stays visible.
- `AutoTest/08d_after_tip_disabled.png` - game resumed, no further tips.
- `AutoTest/09_paused.png`, `UITest/u09_pause_after_cancel.png` - pause panel with Gameplay Tips toggle.
- `AutoTest/03_settings.png`, `UITest/u03_settings.png` - Settings without the tips row.

---

## Files Modified (this round)
- `Assets/Overload/Scripts/UI/GameUITips.cs`
- `Assets/Overload/Scripts/UI/GameUIEndScreens.cs`
- `Assets/Overload/Scripts/UI/GameUIMenus.cs`
- `Assets/Overload/Scripts/UI/GameUI.cs`
- `Assets/Overload/Scripts/UI/GameUIHud.cs`
- `Assets/Overload/Scripts/Core/GameManager.cs`
- `Assets/Overload/Scripts/Core/GameFeel.cs`
- `Assets/Overload/Scripts/Player/PlayerEffects.cs`
- `Assets/Overload/Scripts/Core/GameBootstrap.cs` (autotest/soak/hittest waits & `DismissTips()`)
- Docs: this file + tips updates in the existing reports.

No temp/harness-only code was copied into the production project; the temp project's
`GameBootstrap.cs` test harness remains temp-only.

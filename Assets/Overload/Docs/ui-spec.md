# Overload UI redesign specification

Dec 18, 2026 · @Mohab Rabea

This specification fixes the Overload HUD, main menu, pause and controls screens, with a ready-to-paste Claude Code prompt for each. It is based on your gameplay video and the pause and controls screenshots.

## How to use this with Claude Code

Export this document as Markdown and save it in the Unity project as `Docs/ui-spec.md`. Give Claude Code the master prompt below, then one screen prompt at a time. After each screen, check the Game view yourself before moving on.

```text
Read Docs/ui-spec.md. It is the UI specification for the Unity 6 game Overload.
First, find the existing UI: every Canvas, the TextMeshPro objects, and the scripts that
drive the HUD, main menu, pause menu and controls screen. Change them in place; do not
rebuild from scratch unless a screen cannot be fixed.
Apply "Global UI rules" first: one UITheme asset, Canvas Scaler 1920x1080 with match 0.5,
shared prefabs for button, keycap, panel and bar.
Then do one screen per step, in this order: HUD, pause, controls, main menu, other screens.
After each screen: enter Play mode, capture the Game view at 1920x1080 and 1280x720,
fix anything that overlaps, is cut off or is below the minimum font size, then stop and
report what changed. Do not edit gameplay scripts except to expose events the UI needs.
If you cannot edit scenes or prefabs directly, write an Editor script under Assets/Editor
that builds the UI, and list any manual steps for me.
```

**Order of work**

1. Global rules and shared prefabs
2. In-game HUD
3. Pause screen
4. Controls screen
5. Main menu
6. Other screens
7. Acceptance checklist, then a WebGL build check

Each screen section lists what is wrong today, the target, and a prompt for Claude Code. Problems come from what the video and screenshots show; the main menu was seen in one low-resolution video frame, so check it in the editor.

## Global UI rules

Every screen uses the same canvas, type scale, colours and components, so the game reads as one product.

**Canvas**

- Canvas Scaler: Scale With Screen Size, reference 1920 × 1080, match 0.5.
- A `SafeArea` container inset 5%: 96 px left and right, 54 px top and bottom. All HUD groups are anchored to its corners.
- Test at 1280 × 720, 1920 × 1080, 2560 × 1440, 16:10 and 21:9. Nothing may be cut off or leave the safe area.

**Type scale** (keep the current fonts: Orbitron for titles, Rajdhani for everything else)

| Role | Font | Size (px) | Style |
| --- | --- | --- | --- |
| Screen title, wave banner | Orbitron | 96 | Regular, caps |
| Wave counter | Orbitron | 36 | Regular |
| Button | Rajdhani | 28 | Semibold, caps |
| Health number | Rajdhani | 44 | Bold |
| Body and descriptions | Rajdhani | 24 | Medium, sentence case |
| Label | Rajdhani | 18 | Semibold, caps, 4% letter spacing |
| Smallest allowed text | Rajdhani | 16 | Never smaller |

**Colours**

| Name | Value | Use |
| --- | --- | --- |
| Panel | #0B0F16 at 70% | Behind all HUD groups and menu panels |
| Panel border | #27E0FF at 35% | 2 px outline |
| Text primary | #E8F6FF | Main text |
| Text secondary | #A9BFCC | Labels and hints; at least 4.5:1 on the panel |
| Cyan | #27E0FF | Player, selection, power |
| Orange | #FF8A1E | Danger and warnings only |
| Health green | #4CFF7A | Health above 50% |
| Caution yellow | #F2C230 | Health 25–50% |
| Danger red | #FF4B4B | Health below 25%, boss bar |
| Disabled | #5A6672 | Disabled controls |

**Components**

- **Panel:** 12 px cut corners, 2 px border, no shadows, 16 px inner padding.
- **Button:** 420 × 64, 16 px apart, 4 px accent bar on the left.
  - Variants: primary (filled cyan at 35%), secondary (dark fill), danger (orange text and border).
  - States: normal, hover or keyboard focus (brighter fill and a cyan border), pressed (darker), disabled (grey text, no accent bar).
  - Only one button is highlighted at a time; mouse hover and keyboard focus share the same selection.
- **Keycap:** at least 40 × 40, 2 px border, 6 px corner radius, 20 px semibold text; wide keys such as SPACE and ESC grow with 16 px padding each side.
- **Bar:** 4 px corner cut, a track at 20% fill, and a pale trailing segment that shows recent change.
- **Text over the game:** TextMeshPro with a 1 px dark outline, and always on a panel when over the arena.

**Motion and input**

- Panels fade in over 0.15 s; button hover takes 0.08 s. Use unscaled time so menus work while the game is paused.
- Menus open with the primary button selected. Up and Down keys and Enter work, Esc goes back.
- Never rely on colour alone: pair it with an icon, a shape or a number.

## In-game HUD

The HUD becomes a few backed panels with large numbers, one place for each kind of information and a clear centre.

*Diagram: Every HUD group sits inside a 5% safe area and the centre stays clear (in-game HUD layout, 1920 × 1080)*

**Problems seen in the video**

- Text is too small to read: the health label, timer, hostile count, percentages, enemy names and the control strip.
- The charge bar is the largest element, while health is a thin bar in the corner.
- Text sits straight on the bright floor and glow, with no panel behind it.
- The player’s health and the boss bar sit side by side at the top and read as one bar.
- Pickup icons are tiny, with no label, timer or key.
- The control strip runs into the charge bar.
- In first person the wrench and hand cover about a quarter of the screen and hide the wave banner.

**Elements**

| # | Element | Position | Size (px) | Spec |
| --- | --- | --- | --- | --- |
| 1 | Health panel | Bottom left | 520 × 96 | Label “HULL INTEGRITY” (18), number (44 bold), bar 360 × 20. Green above 50%, yellow 25–50%, red below 25% with a 1 Hz pulse. A pale trailing segment shows damage and drains after 0.6 s. |
| 2 | Effect icons | Directly above the health panel, 16 px gap | 64 × 64, 12 apart | Shield: blue hexagon with the remaining value. Buffer: purple bolt with a countdown ring. Stun grenade: yellow canister with a count and a G keycap. Pop in over 0.2 s; blink for the last 3 s. |
| 3 | Shockwave charge | Bottom centre | 480 × 16, label row 24 | Label “SHOCKWAVE” with an RMB keycap. Ten segments instead of a percentage. At full charge the bar glows at 1 Hz and shows “READY”. |
| 4 | Wave panel | Top right | 300 × 110 | “WAVE 2 / 5” (36), time (24, fixed-width digits), hostiles left with an icon (20). |
| 5 | Boss bar | Top centre | 800 × 18, name 24 above | Wave 5 only. Red, slides in over 0.4 s, notch at 50% where phase 2 starts, turns orange in phase 2. |
| 6 | Crosshair | Screen centre | 28 ring, 6 dot | First person only. White at 80% with a 1 px dark outline; a small X hit marker for 0.1 s on a landed hit. |
| 7 | Off-screen arrows | Ring of radius 260 around the centre | 36 | First person only. Orange, fade after 1 s, turn red when the enemy starts an attack. |
| 8 | Enemy bars | World space above each enemy | 96 × 8 at 10 m, scaled 0.6–1.2 with distance | Shown after the first hit, hidden after 3 s without damage. No names; the boss uses the top bar only. |
| 9 | Control hints | Bottom centre, above the charge bar | One row of keycaps | Shown for the first 20 s of a session, then only on the pause and controls screens. |
| 10 | Wrench and hand | Lower right | 60% of today’s size | First person only. Render on its own camera with a narrower field of view so it never clips walls. Hide the hand mesh until the real model exists. |
| 11 | Damage feedback | Screen edges | Full screen | Keep the red vignette (0.3 s). Add a red wedge pointing toward the attacker for 0.5 s. |

**Rules**

- Every HUD group sits on a Panel and inside the safe area.
- Bars and numbers update from events (health changed, charge changed, effect started or ended), not every frame.
- The whole HUD fades out when the game is paused or over.
- Wave banner: see Other screens.

**Prompt for Claude Code**

```text
Read Docs/ui-spec.md, sections "Global UI rules" and "In-game HUD".
Rebuild the in-game HUD to match the element table and the layout drawing: health panel bottom
left, effect icons above it, shockwave charge bottom centre, wave panel top right, boss bar top
centre (wave 5 only), crosshair at the centre (first person only), off-screen enemy arrows on a
260 px ring, small world-space enemy bars.
Rules: every text at least 16 px at 1920x1080; every HUD group on a Panel prefab and inside the
SafeArea; update bars from events, not in Update; fade the whole HUD out when paused or game over.
Shrink the first-person wrench and hand to 60%, move them lower right and keep the centre third
of the screen clear. Move the wave banner to the upper third (about y = 300) with a dark band.
Capture the Game view at wave 1, at wave 3 with two pickup effects active, and at wave 5 with the
boss bar, each at 1920x1080 and 1280x720. Report anything that overlaps. Do not change gameplay logic.
```

## Main menu

The menu should look like the game: dark, with the arena visible and the title easy to read.

**Problems seen** (one low-resolution video frame; confirm in the editor)

- A flat teal wash covers the whole screen, so the menu looks different from the dark game and the title, subtitle and buttons have little contrast against it.
- The title sits on top of a bright tower, which cuts through the letters.
- The subtitle “REACTOR BREACH PROTOCOL” and the footer line “HOLD THE REACTOR · FIVE WAVES · ONE WARDEN” are tiny and almost invisible.
- The buttons are a reasonable size, but only the hover state is clear, and nothing shows version or best time.

**Target**

| Part | Spec |
| --- | --- |
| Background | Remove the teal wash: find what causes it (fog, ambient light, a Volume override or a full-screen image) and make the menu scene as dark as the game. Add a dark gradient from the left edge (#05070B at 85%) fading to clear at 65% of the width. Keep the slow arena camera orbit on the right. |
| Layout | Left-aligned block starting 160 px from the left edge, vertically centred: title, subtitle, buttons. |
| Title | “OVERLOAD”, Orbitron 120 px, white, with a thin cyan glow. Nothing bright may sit behind it. |
| Subtitle | 28 px, cyan, 20% letter spacing, 16 px below the title. |
| Buttons | PLAY (primary), CONTROLS, SETTINGS, each 420 × 64, 16 px apart, 48 px below the subtitle. PLAY is selected when the menu opens; hover and keyboard focus use the same highlight. |
| Footer | The tagline at 18 px in secondary text colour, bottom left, inside the safe area. “Prototype 0.2” at 16 px, bottom right. |
| Best time | If a best clear time exists, show it in a small panel under the buttons. |
| Entrance | Title fades in over 0.5 s, then the buttons slide in over 0.3 s. |

**Prompt for Claude Code**

```text
Read Docs/ui-spec.md, sections "Global UI rules" and "Main menu".
Fix the main menu scene. First find why the whole menu has a flat teal wash while the game scene
is dark (check RenderSettings fog and ambient, Volume overrides, post-processing and any
full-screen Image) and fix the cause. Then lay out the menu as specified: left-aligned block at
160 px, title 120 px, subtitle 28 px, three buttons 420x64 using the shared Button prefab, a dark
left-to-right gradient behind the block, tagline and version in the footer, best time if saved.
Select PLAY on open; mouse hover and keyboard focus must share one highlight.
Capture the menu at 1920x1080 and 1280x720 and check the title contrast is at least 4.5:1
against what is behind it. Report what caused the teal wash.
```

## Pause screen

The pause screen should show one clear menu over a dimmed game, with Resume as the obvious first choice.

**Problems seen in your screenshot**

- The gameplay HUD (health, wave panel, charge bar, control strip) stays at full strength behind the menu and competes with it.
- The dimming is weak: the arena grid and the large circle run through the menu, and the circle line crosses the hint line under the buttons.
- Button states are inconsistent. Restart Run looks selected, Resume looks normal and Abandon Run has almost no fill, so it looks disabled.
- Settings is missing, although the design document lists it.
- Abandon Run and Restart Run act immediately; one misclick loses the run.
- The hint line shows only two controls, and the text is hard to read.
- A dark green strip runs along the bottom and a grey bar along the right edge of the screenshot. Check that the Canvas covers the full Game view (it may only be the capture).

**Target**

| Part | Spec |
| --- | --- |
| Dim layer | Full-screen black at 65%, over the arena. Fade the HUD out over 0.15 s. |
| Panel | Centred, 560 wide, panel style from the global rules, with the title “PAUSED” (Orbitron 96) and a line of run info under it: “Wave 2 / 5 · 00:20.5” (24, secondary colour). |
| Buttons, top to bottom | RESUME (primary, selected on open), RESTART RUN, SETTINGS, CONTROLS, then 24 px extra space and ABANDON RUN (danger style). All 420 × 64. |
| Confirmation | Restart Run and Abandon Run open a small dialog: “Abandon this run? Progress is lost.” with CANCEL (default) and ABANDON. |
| Hint | Remove the loose hint line. At the panel’s foot show an ESC keycap with “Resume”. |
| Behaviour | Esc toggles pause. The game time scale is 0 while paused; every UI animation uses unscaled time. |

**Prompt for Claude Code**

```text
Read Docs/ui-spec.md, sections "Global UI rules" and "Pause screen".
Rebuild the pause menu to match the spec: 65% black dim layer, HUD fades out while paused, one
Panel with title, run info (wave and time), and buttons Resume, Restart Run, Settings, Controls,
then Abandon Run in the danger style. Resume is selected when the menu opens, and mouse hover
and keyboard focus share one highlight. Restart Run and Abandon Run show a confirm dialog whose
default button is Cancel. Remove the old hint line and add an ESC keycap hint at the panel's foot.
Use unscaled time for all UI animation. Also check why the Game view shows a dark green strip at
the bottom and a grey bar at the right: make sure the Canvas and Camera fill the whole screen.
Capture the pause screen at 1920x1080 and 1280x720 and report what changed.
```

## Controls screen

The controls screen should be a tidy two-column reference that is readable over any background.

**Problems seen in your screenshot**

- The description column starts at a different position on every row (MOVE, STRIKE and SHOCKWAVE are indented differently from G, V and ESC), because each row is sized to the width of its key label.
- The whole list sits left of centre, while the title and the Back button are centred.
- Some rows run over bright background props, for example the Shockwave line over a glowing cyan object, which hurts legibility.
- Keys are plain cyan text instead of keycaps, descriptions are long all-caps lines, and “3P” and “1P” are jargon.
- The tips line at the bottom is tiny and low contrast.
- There is no Esc hint on the Back button, and pickups are not explained.

**Target**

- One centred panel, 1100 wide, with the title above it and BACK below it (with an ESC keycap).
- Dark panel fill (85%) behind all rows, so nothing from the arena shows through the text.
- Two fixed columns: keys in a 260 px column, left-aligned keycaps; descriptions start at the same x on every row. Rows 56 px high, with 1 px separators at 20% opacity.
- Descriptions in sentence case at 24 px; group headings in label style (18, caps, cyan).

| Group | Key | Description |
| --- | --- | --- |
| Movement | W A S D | Move. Third person: relative to the screen. First person: relative to where you look. |
| Movement | Mouse | Aim. Third person: the robot faces the cursor. First person: look around. |
| Movement | Space | Dash. Brief invulnerability. |
| Combat | Left click | Strike. Three-hit combo. |
| Combat | Right click | Shockwave. Needs a full charge. |
| Combat | G | Throw a stun grenade at the cursor or crosshair. |
| Game | V | Switch between third and first person. |
| Game | Esc | Pause. |

**Pickups box** (below the table, three short lines with icons): Shield absorbs 40 damage for 10 s. Stun grenade stuns enemies within 4 m for 2.5 s; press G. Buffer gives +30% move and attack speed for 8 s.

**Tips box** (4 bullets, 20 px): Dashing and landed hits build charge. Flank shield bots. Dodge orange warnings. Collect drops.

**Prompt for Claude Code**

```text
Read Docs/ui-spec.md, sections "Global UI rules" and "Controls screen".
Rebuild the controls screen. Use one centred 1100 px panel at 85% opacity so nothing behind it
shows through the text. Lay the rows out with fixed widths (a Grid Layout Group or a
LayoutElement with preferredWidth 260 on the key column) so that every description starts at the
same x. Use the shared Keycap prefab for keys, sentence-case 24 px descriptions, group headings in
label style, a pickups box and a tips box, and a BACK button with an ESC keycap. Esc must also
go back. Replace "3P" and "1P" with the full wording from the table.
Capture the screen at 1920x1080, 1280x720 and 2560x1080 (21:9), and check the description x
positions are identical across rows. Report what changed.
```

## Other screens

I have not seen these screens yet; they are specified from the design document so they match the rest. Send screenshots and I’ll review them.

| Screen | Spec |
| --- | --- |
| Wave banner | “WAVE 3” in Orbitron 96, subtitle 32, centred horizontally at about y = 300 (the upper third), on a dark band 140 px high at 55% opacity. Visible for 1.5 s with 0.2 s fades. Keeps the crosshair area clear. |
| Game over | Dim layer 70%. Title “RUN FAILED” in danger red. Stats: wave reached, time, enemies defeated. Buttons: RETRY (primary, with an R keycap) and MAIN MENU. |
| Victory | Dim layer 60%. Title “REACTOR SECURED” in cyan. Stats: clear time, best time, with a “New best” badge when beaten. Buttons: PLAY AGAIN (primary) and MAIN MENU. |
| Settings | Sliders 0–100 with a number for Music and Effects volume, and for mouse sensitivity (first person); a toggle for camera shake. BACK button. Changes apply live and are saved with PlayerPrefs. |
| Confirm dialog | 560 × 240 panel, one line of text, two buttons; the safe choice is the default. Used by Restart Run and Abandon Run. |

## Implementation notes and checklist

**Implementation**

- A `UITheme` ScriptableObject holds the colours, fonts and sizes; no screen uses a hard-coded value.
- Shared prefabs: `UIPanel`, `UIButton` (variant and state aware), `UIKeycap`, `UIBar`, `UIConfirmDialog`.
- Chamfered panels use a 9-sliced sprite generated once by an Editor script, so every panel scales cleanly.
- A `UIScreenManager` shows and hides screens with a `CanvasGroup`, using unscaled time.
- Split canvases: one static canvas for panels and labels, one for values that change every frame, so redraws stay cheap in WebGL.
- Use anchors for the HUD, and layout groups for menus.
- TextMeshPro SDF for all text, with the fonts included in the build.

**Acceptance checklist**

- [ ] No text smaller than 16 px at 1920 × 1080; nothing is cut off at 1280 × 720
- [ ] HUD stays inside the safe area at 16:9, 16:10 and 21:9
- [ ] HUD fades out when paused and on game over
- [ ] Pause opens with Resume selected; mouse and keyboard never highlight two buttons
- [ ] Restart Run and Abandon Run ask for confirmation, with Cancel as the default
- [ ] On the controls screen every description starts at the same x
- [ ] Main menu title contrast is at least 4.5:1 and the teal wash is gone
- [ ] At wave 5, the boss bar, effect icons and key hints do not overlap anything
- [ ] The first-person wrench never covers the crosshair or the centre third of the screen
- [ ] The Game view has no stray coloured strip at its edges
- [ ] The WebGL build shows crisp text and the correct fonts

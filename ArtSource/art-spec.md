Overload art and model specification
Dec 14, 2026  · Mohab Rabea
Every model is built by Python scripts in Blender from the measurements below, then 
exported to Unity. All visuals are original, made for this game.
How to use this with Claude Code
Build one model at a time and check its rendered preview before moving on. Export this 
document as Markdown, save it in the project as ArtSource/art-spec.md , then give 
Claude Code this prompt:
Read ArtSource/art-spec.md. Check which Blender version is installed. 
Write ArtSource/scripts/common.py (materials, primitives, rig, export, 
preview render), 
then one script per model. Run each with: blender --background --python 
<script> 
For each model: save the .blend, export FBX to Assets/Art/Models/, render 
front, 
side and three-quarter previews, and report height and triangle count. 
Do the Unity reference pass first (see Unity integration), then build only 
the player and stop for my review. 
Follow the Process section: validate each model, render turnarounds, and wait 
for my approval after each one.
Build order
1. Reference pass in Unity (see Unity integration): write ArtSource/unity-
reference.json , then report before modelling.
2. Export test: a 1 m arrow, to confirm scale and facing in Unity.
3. Unity materials and import scripts (see Unity materials).
4. Player and third-person wrench.
5. First-person arm and wrench.
6. Spark drone, turret, shield bot.
7. Arena floor, walls, gate and pillar.
8. Pickups, grenade and shield bubble.
9. Core Warden.
10. Props and reactor core.
11. Animation events, then a full test in the WebGL build.
Accept a model when

---


Height matches this spec within 5%
Triangle count is within budget
Origin is at ground centre and it faces +Z in Unity
Every listed animation clip plays in Unity
Its silhouette is recognisable from the game camera
Unity integration
The game already runs with primitive placeholders. The models replace how things look 
and must not change how the game plays.
Phase 0: reference pass (before any modelling)
Claude Code opens the Unity project, writes ArtSource/unity-reference.json , reports 
a short summary and stops. For each of these objects it records: player, Spark drone, 
Turret, Shield bot, Core Warden, projectile orb, health cell, the three pickups, grenade, 
arena floor, walls, gates, pillars, reactor core and props.
• Object name, prefab path, layer and tag.
• World bounds (size), pivot position, and the collider type and size.
• Child objects that scripts refer to (muzzle, hit point, weapon socket).
• The transform of the first-person wrench on the camera.
If Claude Code cannot read the Unity project, it writes an Editor script that dumps this 
file, and I run it.
Rules
1. Unity’s current size wins for anything that affects gameplay (colliders, attack reach, 
spawn spacing). This spec’s size wins for appearance inside those bounds. Report 
every difference larger than 5%.
2. Replace visuals only. Put each model under a child object named Visual , turn off the 
old primitive’s renderer, and keep its collider, scripts, tag, layer and references.
3. Colliders stay simple (box, capsule or sphere). Never add a mesh collider.
4. Sockets are empty objects with these exact names, set in Blender and kept by the 
FBX: Muzzle  (turret, Core Warden), HitPoint  (centre of every enemy’s body), 
WeaponSocket  (player’s hand), WrenchTip  (wrench jaw), ShieldSocket  (player’s 
centre). If the scripts already use other names for these, keep those names and list 
them in the reference file.
5. Folders: ArtSource/  for .blend files, scripts, references and preview renders; 
Assets/Art/Models , Assets/Art/Materials  and Assets/Art/Animations  for Unity.

---


6. Swap order for each model: import, create a prefab variant, swap the visual, enter 
Play mode, and replay waves 1 to 5 to check that nothing hits or misses differently.
Global rules
The style is chunky low-poly sci-fi: flat colours, bevelled edges, glowing accents and no 
image textures.
Units and axes in Blender
• 1 unit = 1 m. Z is up.
• Characters face -Y. Their right side is -X.
• Origin at ground centre between the feet. Apply all transforms before export.
• Part tables give size as X × Y × Z and position as the part's centre (x, y, z), in metres.
Materials (shared by name across all models)
Name Colour Emission Used for
MetalDark #2B2F38 none Joints, frames, walls
MetalMid #4A5160 none Trim, props
Floor #1E222B none Arena floor
PlayerShell #E8EDF2 none Player body
EnemyShell #7A3B33 none Enemy bodies
BossShell #3B2F45 none Core Warden
Cyan #27E0FF 3 Player and station power
Orange #FF8A1E 3 Enemy eyes and danger
Green #4CFF7A 2 Health
Hazard #F2C230 none Gate stripes
Modelling: 1–2 segment bevels, 8–16 sides on cylinders, no hidden internal faces, one 
mesh per character.
Rig: characters use an armature with rigid skinning: each part is weighted 100% to one 
bone. Animations are 30 FPS, in place, with no root motion. Each clip is a separate action 
named model_clip .
Export

---


bpy.ops.export_scene.fbx(filepath=path, use_selection=True, 
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', 
    axis_forward='-Z', axis_up='Y', 
    object_types={'ARMATURE', 'MESH', 'EMPTY'}, 
    bake_anim=True, bake_anim_use_all_actions=True, 
    add_leaf_bones=False)
If the test arrow points the wrong way in Unity, turn on Bake Axis Conversion in the 
model import settings, or fix the rotation in common.py . In Unity, remap materials to URP 
materials with the same names.
Player: repair robot
A friendly, compact maintenance robot: white rounded shell, cyan visor and a battery 
backpack. Height 1.6 m, budget 5,000 triangles.
Part Shape Size Centre Material
Pelvis bevelled box 0.40 × 0.30 × 
0.20
0, 0, 0.62 MetalDark
Torso rounded box 0.62 × 0.46 × 
0.52
0, 0, 0.98 PlayerShell
Chest light disc diameter 0.16 0, -0.24, 1.02 Cyan
Head sphere diameter 0.48 0, 0, 1.36 PlayerShell
Visor curved bar 0.30 × 0.06 × 
0.10
0, -0.22, 1.38 Cyan
Battery pack box with 3 glowing 
strips
0.36 × 0.18 × 
0.40
0, 0.32, 1.00 MetalDark, 
Cyan
Shoulders (2) sphere diameter 0.22 ±0.40, 0, 1.14 MetalDark
Upper arms 
(2)
cylinder 0.12 × 0.12 × 
0.26
±0.44, 0, 0.98 MetalMid
Forearms (2) tapered cylinder 0.16 × 0.16 × 
0.28
±0.44, 0, 0.72 PlayerShell
Hands (2) box 0.14 × 0.14 × 
0.14
±0.44, 0, 0.54 MetalDark
Thighs (2) cylinder 0.16 × 0.16 × 
0.24
±0.15, 0, 0.44 MetalMid

---


Part Shape Size Centre Material
Shins (2) cylinder 0.18 × 0.18 × 
0.22
±0.15, 0, 0.22 PlayerShell
Feet (2) bevelled box 0.20 × 0.32 × 
0.12
±0.15, -0.04, 
0.06
MetalDark
Weapon: energy wrench. 0.9 m long, as a separate object. A 0.65 m handle (diameter 0.06, 
MetalMid), a C-shaped jaw (0.28 wide, 0.08 thick, MetalDark) and a Cyan strip inside the 
jaw. Its origin is at the grip; attach it to hand.R , head pointing forward.
Bones: root, hips, spine, head, and left and right upper_arm, forearm, hand, thigh, shin, 
foot.
Clip Frames Motion
idle (loop) 60 Gentle bob, head glances
run (loop) 20 Lean 10° forward, big arm swing
attack1 9 Swing right to left; contact on frame 4
attack2 9 Swing left to right; contact on frame 4
attack3 9 Overhead slam; contact on frame 5
dash 5 Body low, arms swept back
shockwave 18 Crouch, then fling arms open on frame 10
hit 8 Snap backward and recover
death 36 Knees buckle, head drops, falls forward
Enemies
Each enemy has its own silhouette: the drone is round and floating, the turret is a tripod, 
the shield bot is a wide wall.
Spark drone (0.8 m, 1,500 triangles)
Part Shape Size Centre Material
Body sphere diameter 0.55 0, 0, 0.90 EnemyShell

---


Part Shape Size Centre Material
Eye disc diameter 0.22 0, -0.28, 0.92 Orange
Prongs (2) tapered cone 0.06 × 0.25 × 0.06 ±0.14, -0.34, 0.76 MetalMid
Side fins (2) flat wedge 0.20 × 0.25 × 0.05 ±0.36, 0.05, 0.92 MetalDark
Thruster cone diameter 0.20 0, 0, 0.58 Orange
Clips: hover (40, loop), windup (12, pull back and shake), lunge (9), recover (30, wobble 
and tilt), death (20, spin and drop).
Turret (1.4 m, 2,000 triangles)
Part Shape Size Centre Material
Legs 
(3)
angled beam, 120° 
apart
0.14 × 0.70 × 0.14 radius 0.35, height 
0.25
MetalDark
Column cylinder 0.30 × 0.30 × 
0.60
0, 0, 0.70 MetalMid
Head bevelled box 0.60 × 0.55 × 
0.40
0, 0, 1.20 EnemyShell
Barrel cylinder along -Y 0.18 × 0.60 × 0.18 0, -0.55, 1.18 MetalDark
Sensor disc diameter 0.14 0.18, -0.29, 1.30 Orange
The head is a separate bone that turns. Add an empty named Muzzle  at (0, -0.86, 1.18). 
Clips: idle (60, loop), aim (30), warn (18, head shakes), fire (8, barrel recoils), cooldown (60, 
head droops), death (24).
Shield bot (2 m, 4,000 triangles)
Part Shape Size Centre Material
Legs (2) thick box 0.30 × 0.34 × 
0.75
±0.30, 0, 0.45 MetalDark
Feet (2) box 0.38 × 0.50 × 
0.16
±0.30, -0.05, 
0.08
MetalMid
Torso bevelled box 1.00 × 0.70 × 
0.90
0, 0, 1.28 EnemyShell

---


Part Shape Size Centre Material
Head low box 0.34 × 0.34 × 
0.27
0, -0.05, 1.86 MetalDark
Eye slit bar 0.24 × 0.04 × 
0.06
0, -0.23, 1.88 Orange
Shield curved plate, separate 
bone
1.15 × 0.14 × 
1.30
0, -0.62, 1.05 MetalMid, Orange 
rim
Rear 
battery
exposed cell, the weak 
point
0.46 × 0.20 × 
0.50
0, 0.45, 1.35 Orange
Arms (2) box 0.20 × 0.60 × 
0.20
±0.58, -0.28, 
1.15
MetalDark
Clips: idle (60, loop), walk (30, loop), block (10), windup (18, stamp and lean back), charge 
(16, loop), stunned (45, shield drops, body sways), death (30).
Core Warden and objects
The Core Warden is a 4 m reactor guardian with huge arms, a small head and a glowing 
chest core. Budget: 12,000 triangles.
Part Shape Size Centre Material
Legs (2) tapered block 0.70 × 0.80 × 
1.50
±0.65, 0, 0.90 MetalDark
Feet (2) wide box 0.90 × 1.20 × 
0.35
±0.65, -0.10, 0.18 BossShell
Torso bevelled wedge, 
wider at top
2.20 × 1.40 × 
1.60
0, 0, 2.45 BossShell
Chest core sphere in a ring diameter 
0.90
0, -0.70, 2.50 Orange
Head low dome 0.70 × 0.70 × 
0.60
0, -0.15, 3.55 MetalDark
Eye bar 0.45 × 0.05 × 
0.10
0, -0.51, 3.55 Orange
Shoulders 
(2)
armoured dome 1.00 × 1.00 × 
0.80
±1.50, 0, 3.10 BossShell

---


Part Shape Size Centre Material
Forearm fists 
(2)
heavy block 0.75 × 0.90 × 
1.30
±1.60, -0.10, 1.70 MetalMid
Back vents 
(3)
cylinder 0.30 × 0.30 × 
0.80
x = -0.5, 0, 0.5; y = 
0.70; z = 3.20
MetalDark, 
Orange
Clips: idle (60), walk (40), windup (24), charge (16, loop), burst (36, core opens on frame 
24), summon (45), stunned (60, kneels), death (90, collapses in stages). Phase 2 is a 
brighter core material, swapped in Unity.
Objects
Model Description Size Triangles
Energy orb Orange sphere inside two thin rings diameter 0.4 200
Health cell Green battery with metal caps and a plus sign 0.5 tall 300
Crate Bevelled box, corner braces, one cyan strip 1 × 1 × 1 200
Pipe run Straight pipe with two flanges, plus an elbow 4 long, 0.4 wide 300
Console Slanted desk with a cyan screen 1.2 × 0.7 × 1.1 400
Cable coil Curved tube on the floor edge 1.5 wide 300
Pickups, grenade and shield bubble
Pickups float and spin in code, so their origin is at the centre of the model, not at the 
ground. Material names are defined in Unity materials. The health cell above stays as it is. 
Each pickup must be recognisable by silhouette alone: hexagon, canister, bolt.

---


Model Size (m) Construction Materials Triangles
Shield 
pickup
0.50 × 
0.50 × 
0.10
Upright hexagonal 
badge. Outer hexagon 
plate 0.50 across and 0.10 
thick with a 0.05 raised 
rim. Inner hexagon 0.34 
across, set 0.03 deep. A 
small hexagon 0.16 
across raised 0.02 in the 
centre.
MetalDark rim, 
PickupBlue face
400
Stun 
grenade 
pickup
0.20 × 
0.20 × 
0.40
Cylinder body 0.20 
across and 0.30 tall, 12 
sides. Dome cap 0.20 
across and 0.05 tall. A 
0.08 tall band around the 
middle, 0.01 proud. A pull 
ring on top (torus, 0.12 
outside diameter, 0.02 
thick) tilted 20°. Flat 
base 0.02 thick.
MetalMid body, 
PickupYellow band, 
MetalDark ring and 
base
350
Buffer 
pickup
0.28 × 
0.28 × 
0.42
Battery cell: bevelled box 
0.28 × 0.28 × 0.34 with 
metal caps 0.24 × 0.24 × 
0.04 top and bottom. A 
lightning bolt (6-point 
polygon, 0.14 wide and 
0.26 tall) extruded 0.04 
on the front and the 
back. Two vertical strips 
0.03 wide on the side 
edges.
MetalDark cell and 
caps, PickupPurple bolt 
and strips
350
Thrown 
grenade
Same as 
the 
pickup
Same mesh and prefab as 
the stun grenade pickup. 
Unity adds the arc trail.
Same 0 extra

---


Model Size (m) Construction Materials Triangles
Shield 
bubble
2.0 across Icosphere with 2 
subdivisions (320 
triangles), flat shading, 
origin at its centre, 
named ShieldBubble . 
Placed on 
ShieldSocket . Hidden 
in first person except a 
brief flicker when it is hit.
ShieldBubble 320
First-person arm and wrench
In first person the player sees only an arm and the wrench. This model is separate from 
the third-person body and is on screen most of the time, so it gets more detail than the 
body. The current wrench is a flat slab and the hand is a plain blob; both are replaced. 
Budget: 3,000 triangles for both arms and the wrench.
Placement
• Own camera or layer Viewmodel , field of view 60° (the world camera uses 80°), near 
clip 0.01 m.
• Origin is the camera position. Build the arm already in its idle position. In Unity terms 
(x right, y up, z forward) the right hand rests at (0.28, -0.30, 0.50) m; in Blender (x 
right, y forward is -Y, z up) that is (0.28, -0.50, -0.30). Tune in Unity.
• Idle and running: the arm and wrench stay in the lower-right quarter of the screen. 
Nothing crosses the centre third or rises above the vertical centre. Attacks may 
sweep wider for a moment.
• The third-person body and Wrench_TP  are hidden in first person.
Parts
Part Shape Size (m) Notes Material
Right 
forearm
Tapered cylinder 0.10 at the 
elbow end to 
0.08 at the 
wrist, 0.32 
long
Leaves the wrist 
toward the lower 
right and out of 
frame
PlayerShell
Cuff Cylinder 0.10 across, 
0.04 long
At the wrist MetalDark

---


Part Shape Size (m) Notes Material
Palm Bevelled box 0.09 × 0.05 × 
0.10
At the hand 
position above
MetalDark
Fingers (4) Boxes 0.022 × 0.022 
× 0.07 each
Wrapped around 
the handle, 0.024 
apart
MetalDark
Thumb Box 0.025 × 0.025 
× 0.06
Across the handle MetalDark
Wrench 
Wrench_FP
Same design as 
the third-person 
wrench, more 
detail (1,200 
triangles)
0.9 long Handle 0.65 long 
and 0.05 across 
with 3 grip rings 
(0.06 across, 0.02 
wide, 0.06 apart). 
C-shaped jaw 
0.28 wide and 
0.08 thick with 2 
hex bolts (0.03 
across). A Cyan 
strip 0.20 long in 
the jaw and a thin 
one along the 
handle. Pommel 
cap 0.07 across. 
Tilted 25° up from 
straight ahead, 
jaw up and 
slightly right.
MetalMid 
handle, 
MetalDark jaw, 
Cyan strips
Left forearm 
and hand
Mirror of the 
right, no wrench, 
open hand
Same Rests below the 
lower-left screen 
edge at about 
(-0.30, -0.45, 
-0.45) in Blender; 
moves in for the 
shockwave and 
grenade throw
PlayerShell, 
MetalDark
Rig: bones fp_root , fp_upper.R , fp_forearm.R , fp_hand.R , fp_fingers.R , 
fp_thumb.R , fp_upper.L , fp_forearm.L , fp_hand.L . Wrench_FP  is a separate object 
parented to fp_hand.R , with an empty WrenchTip  at the jaw centre. Rigid skinning, as 
for the other characters.

---


Clips (30 FPS, in place)
Clip Frames Motion
fp_idle (loop) 90 Gentle sway
fp_run (loop) 20 Bob, wrench swings slightly
fp_draw 12 Arm rises from below into idle; plays when 
switching to first person
fp_attack1 9 Swing right to left; contact on frame 4
fp_attack2 9 Swing left to right; contact on frame 4
fp_attack3 9 Overhead slam; contact on frame 5
fp_dash 5 Arm pulls back and lowers
fp_shockwave 18 Both hands thrust forward; release on frame 10
fp_throw 10 Left hand throws; release on frame 5
fp_hit 6 Small kick backward
Environment
The arena is a damaged reactor room floating in a dark shaft: near-black metal, cyan 
power lines and one huge glowing core to the north.

---


arena layout, top-down
Positions below are Unity (x, z) coordinates; north is +Z.
Piece Construction Placement
Floor One octagonal slab, 0.5 thick, panel 
grooves every 2 m, cyan lines from the 
centre to each gate
Top surface at height 0
Straight 
wall
4 long, 0.5 thick, ribbed panels, one cyan 
strip
2 on each flat side, beside the 
gate
Diagonal 
wall
4.24 long, same design 3 on each diagonal side
Wall 
heights
North 3 m, east and west 2 m, south 0.8 
m
Three height variants
Gate 4 long frame with a 3 m opening, Hazard 
stripes, sliding door, orange lamp
(0, ±15) and (±15, 0)

---


Piece Construction Placement
Pillar 2 × 2 × 3 power column, cyan slots, 
cracked corners
(±7, ±7)
Reactor 
core
6 wide: glowing sphere, 3 slowly rotating 
rings, support arms
(0, 19)
Shaft below Dim pipes, beams and a few lamps Under and around the floor
Props Crates, consoles, pipes, cables Against walls only, never in the 
fight space
Lighting, camera and post-processing
The room stays dark and cool so that cyan (you) and orange (danger) stand out. These are 
set up in Unity, not Blender.
Setting Value
Camera Perspective, 45° field of view, 55° pitch, 14 m from 
the player, smooth follow
Main light Directional, pale blue, intensity 0.6, soft shadows 
from this light only
Ambient Flat dark blue-grey, #252A38
Reactor Cyan point light, slow pulse; turns orange in wave 5
Gates Orange point light, on only while spawning
Background Solid #0B0D12 with light fog in the shaft
Bloom Threshold 1.1, intensity 0.8
Tonemapping ACES
Vignette 0.25; turns red for 0.3 s when the player is hurt
Mood by wave: waves 1–2 calm cyan; waves 3–4 add flickering lamps and sparks from the 
walls; wave 5 shifts the room to orange.
Visual effects
Effects are built in Unity with the Particle System, trails and simple shaders, all pooled. 
Keep fewer than 500 particles alive.

---


Effect Look Duration Particles
Wrench slash Cyan arc mesh that fades 0.15 s 0
Hit sparks Orange-white streaks from the contact point 0.25 s 12
Enemy hit flash Whole model turns white 0.08 s 0
Dash Cyan trail and 3 fading afterimages 0.25 s 8
Charge full Cyan arcs around the player, pulsing loop 15
Shockwave Ring grows to 6 m radius, floor flash 0.25 s 40
Drone windup Eye brightens, small sparks on prongs 0.4 s 6
Turret warning Thin orange laser line, thickens before firing 0.6 s 0
Muzzle flash Short orange burst 0.1 s 6
Orb Glowing core with a short trail; burst on 
impact
flight 10
Shield block Hexagon ripple and sparks on the shield 0.2 s 8
Boss charge 
warning
Orange strip on the floor along the path 0.8 s 0
Boss burst warning Orange ring on the floor, core swells 0.8 s 20
Enemy death Flash, 8 small metal chunks, sparks 0.8 s 20
Spawn Vertical orange beam and floor circle 0.8 s 15
Health pickup Green glow, then rising plus signs when 
taken
0.5 s 10
Rule: orange on the floor or on an enemy always means "move now". Use it for nothing 
decorative in the play area.
Unity materials
FBX files do not carry emission strength, smoothness or metallic values, so the materials 
are created in Unity by name. The values here win over the emission numbers in Global 
rules, which only guide the Blender preview.
• Claude Code writes Assets/Editor/CreateMaterials.cs , which creates one URP 
material per name below, and an AssetPostprocessor  called ModelMaterialRemap  
that assigns them by name on import. No model keeps Blender’s default material.

---


• Use URP Lit, Metallic workflow, GPU instancing on, compatible with the SRP Batcher. 
If the WebGL frame rate drops, switch to Simple Lit.
• Emission above 1.1 only glows if HDR is on in the URP asset used by the WebGL quality 
level, and bloom needs the threshold of 1.1 from Lighting.
Material Base 
colour
Metallic Smoothness Emission 
(HDR)
Notes
MetalDark #2B2F38 0.3 0.35 none  
MetalMid #4A5160 0.3 0.40 none  
Floor #1E222B 0.0 0.15 none Low smoothness avoids a wide 
pale sheen
PlayerShell #E8EDF2 0.0 0.50 none  
EnemyShell #7A3B33 0.1 0.40 none  
BossShell #3B2F45 0.2 0.40 none  
Cyan #27E0FF 0.0 0.20 #27E0FF × 
2.5
 
Orange #FF8A1E 0.0 0.20 #FF8A1E × 
2.5
Danger only
Green #4CFF7A 0.0 0.20 #4CFF7A × 
2.0
 
Hazard #F2C230 0.0 0.30 none  
PickupBlue #3D7BFF 0.0 0.30 #3D7BFF × 
2.5
Shield
PickupYellow #FFD23D 0.0 0.30 #FFD23D × 
2.5
Stun grenade
PickupPurple #A855FF 0.0 0.30 #A855FF × 
2.5
Buffer
ShieldBubble #3D7BFF 0.0 0.80 #3D7BFF × 
1.5
Transparent, alpha 25%, no depth 
write; a fresnel rim is added in 
Unity
BossCore_Phase2 #FF8A1E 0.0 0.20 #FF8A1E × 4 Swapped onto the Core Warden’s 
chest core in phase 2
Animation events and Animator hookup
Blender cannot export Unity animation events. The model scripts therefore also write 
ArtSource/animation-events.json , and an Editor script 
Assets/Editor/ModelAnimationSetup.cs  (an AssetPostprocessor ) adds the events to 
the imported clips by name and frame.

---


Rules
• Clips are named model_clip  in Blender. In Unity the Animator states use only the clip 
part (for example attack1 ); first-person clips keep their fp_  prefix.
• Root motion is off. Looping clips are idle, run, walk, hover, charge and fp_idle; 
everything else plays once.
• Do not change gameplay scripts. Add one small AnimationDriver  component per 
character. It listens to the existing state machine’s state changes and calls CrossFade  
to the matching clip over 0.1 s.
• Events are used for sound and effects first. Do not move damage timing out of the 
existing scripts unless I ask.
• Clips not listed below have no events.
Character Clip Frames Events (frame: name)
Player run 20 5: Footstep, 15: Footstep
Player attack1, attack2 9 2: Swing, 4: HitStart, 6: HitEnd
Player attack3 9 3: Swing, 5: HitStart, 7: HitEnd
Player dash 5 1: DashStart
Player shockwave 18 10: ShockwaveRelease
Player death 36 36: DeathEnd
First person fp_attack1, fp_attack2 9 2: Swing, 4: HitStart, 6: HitEnd
First person fp_attack3 9 3: Swing, 5: HitStart, 7: HitEnd
First person fp_dash 5 1: DashStart
First person fp_shockwave 18 10: ShockwaveRelease
First person fp_throw 10 5: GrenadeRelease
Spark drone lunge 9 3: HitStart, 8: HitEnd
Spark drone death 20 20: DeathEnd
Turret fire 8 2: Fire
Turret death 24 24: DeathEnd
Shield bot walk 30 8: Footstep, 23: Footstep
Shield bot windup 18 18: ChargeStart
Shield bot charge 16 4: Footstep, 12: Footstep

---


Character Clip Frames Events (frame: name)
Shield bot death 30 30: DeathEnd
Core Warden walk 40 10: Footstep, 30: Footstep
Core Warden windup 24 24: ChargeStart
Core Warden charge 16 4: Footstep, 12: Footstep
Core Warden burst 36 24: BurstFire
Core Warden summon 45 30: SummonSpawn
Core Warden death 90 90: DeathEnd
WebGL budgets and readability rules
The game runs in a browser, so models stay light and must read clearly at small sizes.
Item Limit
Triangles on screen at once 150,000 in the worst case (wave 5)
Draw calls Under 150 in the busiest wave
Materials 16 shared; no per-object copies
Image textures None; colour and glow come from materials
Skinned meshes One per character, rigid skinning; set Unity’s Skin 
Weights quality to 1 bone
Bones Player 24, Spark drone 4, Turret 4, Shield bot 12, 
Core Warden 24, first-person arm 10
Arena pieces and props Static and batched; GPU instancing on repeated 
pieces
Mesh colliders None
Triangles per model As given in each model’s table; report the real 
count
Readability rules
• Details are at least 4 cm thick. No thin wires or antennas: thin geometry shimmers in 
the browser.

---


• Bevel hard edges by 1–2 segments, use flat shading with a weighted-normal modifier 
so highlights catch the edges, and triangulate before export.
• Model every side, including undersides and backs. In first person, enemies are seen 
from low angles.
• Every enemy must be identifiable by silhouette alone in a 320 × 180 screenshot at 10 
m, both from the game camera and from first-person eye height (1.45 m).
• Colour meaning is fixed: cyan is the player and station power, orange is danger only, 
green is health, blue is shield, yellow is stun, purple is buffer. Enemy bodies are darker 
than the floor so they stand out.
• Nothing glows unless it is a gameplay cue, apart from the station’s power lines.
Process: references, approval and validation
1. References. If ArtSource/references/  holds images named <model>_front.png , 
<model>_side.png  and <model>_top.png , use them for proportions and shape; 
gameplay bounds from Unity still win. For the player, Spark drone and Core Warden, 
first build a quick blockout from the part tables, render front, side and top views, and 
wait for my approval before adding detail.
2. Per-model loop. Build, then run validate_models.py , then render turnarounds 
(front, side, back, top, three-quarter) at 1280 × 720, plus a game-camera view and a 
first-person view at 10 m, plus 320 × 180 versions of both. Report triangle count, 
bounds and sockets, then stop for my review. After approval: export, import into 
Unity, swap the visual and send a Game view screenshot.
3. Validation script ArtSource/scripts/validate_models.py , run with blender --
background . It prints a table and exits with an error if any of these is wrong:
◦ triangle count over budget, or more bones than the budget
◦ object, bone, socket and action names
◦ transforms not applied (scale 1, rotation 0)
◦ origin position (ground centre; model centre for pickups, orb and bubble)
◦ dimensions more than 5% from the spec
◦ materials that are not in the list
◦ loose vertices or missing faces
Final checklist
unity-reference.json  is written and every difference from this spec is reported
Every model passes validate_models.py
Materials are created and assigned by name; no model uses Blender’s default material
Animation events are present on the imported clips

---


Colliders and gameplay are unchanged: waves 1 to 5 replayed with no new hits or 
misses
The first-person arm stays in the lower-right quarter when idle and running
All models are readable in the WebGL build at 1280 × 720
The WebGL build still reaches the 60 FPS target
20 / 20

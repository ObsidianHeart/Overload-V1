"""First-person viewmodel: right arm with energy wrench, left arm with open hand.

Built from ArtSource/art-spec.md ("First-person arm and wrench"):
  * origin = camera position; Unity right hand rest = (0.28, -0.30, 0.50) m.
  * Unity X maps to -X in Blender for our FBX export (verified in the Unity
    rest-pose probe: Player's Blender +X lands on Unity -X), so the right hand
    sits at Blender (-0.28, -0.50, -0.30) and the left hand at (+0.30, -0.45, -0.45).
  * 0.9 m wrench tilted 25 deg up and slightly right, C-jaw up.
  * 9 bones: fp_root, fp_upper/forearm/hand .R/.L, fp_fingers.R, fp_thumb.R.
  * 10 clips: fp_idle 90 loop, fp_run 20 loop, fp_draw 12, fp_attack1/2/3 9,
    fp_dash 5, fp_shockwave 18, fp_throw 10, fp_hit 6.

Run:
    blender --background --factory-startup --python ArtSource/scripts/player_fp.py
"""

import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
from mathutils import Euler, Vector  # noqa: E402

import common as C  # noqa: E402

FPS = 30
RX = -1.0  # right side = Blender -X (Unity +X)

# Hand positions (Blender, camera at origin, forward = -Y).
G_R = Vector((RX * 0.28, -0.50, -0.30))   # right hand / grip  -> Unity (0.28, -0.30, 0.50)
G_L = Vector((-RX * 0.30, -0.45, -0.45))  # left hand (below lower-left) -> Unity (-0.30, -0.45, 0.45)

D_R = Vector((RX * 0.72, 0.55, -0.42)).normalized()   # wrist -> elbow (lower right, out of frame)
D_L = Vector((-RX * 0.72, 0.55, -0.42)).normalized()  # wrist -> elbow (lower left, out of frame)
W_R = G_R + D_R * 0.055
E_R = W_R + D_R * 0.32
S_R = Vector((RX * 0.42, 0.18, -0.50))    # shoulder pivot (off screen, behind/below camera)
W_L = G_L + D_L * 0.055
E_L = W_L + D_L * 0.32
S_L = Vector((-RX * 0.42, 0.18, -0.50))

# Wrench / right-hand frames: 25 deg up, 8 deg toward the camera's right.
R_W = Euler((math.radians(-25.0), 0.0, math.radians(-8.0)), "XYZ").to_matrix()
R_L = Euler((math.radians(-25.0), 0.0, math.radians(8.0)), "XYZ").to_matrix()
A_R = R_W @ Vector((0.0, -1.0, 0.0))  # wrench forward (jaw) direction
A_L = R_L @ Vector((0.0, -1.0, 0.0))  # left-hand finger direction
JAW_S = 0.795                         # jaw centre distance from the grip
JAW_LOCAL = (0.0, -JAW_S, 0.0)
TIP = G_R + A_R * JAW_S               # WrenchTip

BONES = [
    ("fp_root", (0.0, 0.0, 0.0), (0.0, 0.0, 0.15), None, False),
    ("fp_upper.R", tuple(S_R), tuple(E_R), "fp_root", False),
    ("fp_forearm.R", tuple(E_R), tuple(W_R), "fp_upper.R", True),
    ("fp_hand.R", tuple(W_R), tuple(G_R + A_R * 0.09), "fp_forearm.R", True),
    ("fp_fingers.R", tuple(G_R + R_W @ Vector((-0.045, 0.0, -0.034))),
     tuple(G_R + R_W @ Vector((0.040, 0.0, -0.034))), "fp_hand.R", False),
    ("fp_thumb.R", tuple(G_R + R_W @ Vector((-0.035, 0.049, 0.034))),
     tuple(G_R + R_W @ Vector((0.025, 0.049, 0.034))), "fp_hand.R", False),
    ("fp_upper.L", tuple(S_L), tuple(E_L), "fp_root", False),
    ("fp_forearm.L", tuple(E_L), tuple(W_L), "fp_upper.L", True),
    ("fp_hand.L", tuple(W_L), tuple(G_L + A_L * 0.10), "fp_forearm.L", True),
]
ANIM_BONES = [b[0] for b in BONES]


# --------------------------------------------------------------------------- mesh
def _align(direction):
    """Euler rotation that aligns a primitive's local +Z with direction."""
    return Vector((0.0, 0.0, 1.0)).rotation_difference(Vector(direction)).to_euler()


def _rw(p, rot=None):
    loc = G_R + R_W @ Vector(p)
    if rot is None:
        return loc, (0.0, 0.0, 0.0)
    return loc, (R_W @ Euler(rot, "XYZ").to_matrix()).to_euler()


def _lw(p, rot=None):
    loc = G_L + R_L @ Vector(p)
    if rot is None:
        return loc, (0.0, 0.0, 0.0)
    return loc, (R_L @ Euler(rot, "XYZ").to_matrix()).to_euler()


def build_parts():
    parts = []

    def add(obj, bone):
        parts.append((obj, bone))
        return obj

    # ---- right hand: palm, four fingers wrapped under the handle, thumb on top
    loc, rot = _rw((-0.050, 0.0, 0.0))
    add(C.box("Palm R", (0.050, 0.100, 0.090), loc, rot=rot, mat="MetalDark",
              bevel=0.010, segments=2), "fp_hand.R")
    for i, y in enumerate((0.036, 0.012, -0.012, -0.036)):
        loc, rot = _rw((-0.010, y, -0.034))
        add(C.box("Finger R%d" % (i + 1), (0.070, 0.022, 0.022), loc, rot=rot,
                  mat="MetalDark", bevel=0.005, segments=1), "fp_fingers.R")
    loc, rot = _rw((-0.005, 0.049, 0.034))
    add(C.box("Thumb R", (0.060, 0.025, 0.025), loc, rot=rot, mat="MetalDark",
              bevel=0.005, segments=1), "fp_thumb.R")

    # ---- right forearm: cuff + 0.32 m tapered shell from wrist out of frame
    add(C.cylinder("Cuff R", 0.10, 0.04, W_R + D_R * 0.012, rot=_align(D_R),
                   mat="MetalDark", vertices=14, bevel=0.008, segments=1), "fp_forearm.R")
    add(C.tapered_cylinder("Forearm R", 0.08, 0.10, 0.32, W_R + D_R * 0.16,
                           rot=_align(-D_R), mat="PlayerShell", vertices=16,
                           bevel=0.009, segments=2), "fp_forearm.R")

    # ---- left hand: open palm, four straight fingers, thumb out to the side
    loc, rot = _lw((0.0, 0.0, 0.0))
    add(C.box("Palm L", (0.090, 0.100, 0.050), loc, rot=rot, mat="MetalDark",
              bevel=0.012, segments=2), "fp_hand.L")
    for i, x in enumerate((-0.036, -0.012, 0.012, 0.036)):
        loc, rot = _lw((x, -0.0875, 0.0))
        add(C.box("Finger L%d" % (i + 1), (0.022, 0.075, 0.022), loc, rot=rot,
                  mat="MetalDark", bevel=0.005, segments=1), "fp_hand.L")
    loc, rot = _lw((0.060, -0.030, 0.0), rot=(0.0, 0.0, math.radians(25.0)))
    add(C.box("Thumb L", (0.025, 0.060, 0.025), loc, rot=rot, mat="MetalDark",
              bevel=0.005, segments=1), "fp_hand.L")

    # ---- left forearm
    add(C.cylinder("Cuff L", 0.10, 0.04, W_L + D_L * 0.012, rot=_align(D_L),
                   mat="MetalDark", vertices=14, bevel=0.008, segments=1), "fp_forearm.L")
    add(C.tapered_cylinder("Forearm L", 0.08, 0.10, 0.32, W_L + D_L * 0.16,
                           rot=_align(-D_L), mat="PlayerShell", vertices=16,
                           bevel=0.009, segments=2), "fp_forearm.L")
    return parts


def build_wrench_fp():
    """0.9 m energy wrench in its own local frame (grip at origin, jaw toward -Y)."""
    along_y = (math.radians(90.0), 0.0, 0.0)
    jc = JAW_LOCAL
    parts = [
        C.cylinder("FP Handle", 0.050, 0.65, (0.0, -0.325, 0.0), rot=along_y,
                   mat="MetalMid", vertices=12, bevel=0.004, segments=1),
        C.cylinder("FP Pommel", 0.070, 0.050, (0.0, -0.005, 0.0), rot=along_y,
                   mat="MetalDark", vertices=12, bevel=0.008, segments=1),
        C.cylinder("FP Collar", 0.090, 0.060, (0.0, -0.645, 0.0), rot=along_y,
                   mat="MetalDark", vertices=12, bevel=0.008, segments=1),
        C.arc_band("FP Jaw", jc, 0.070, 0.140, 0.080, 42.0, 318.0, steps=12,
                   mat="MetalDark", bevel=0.007, segments=1),
        C.arc_band("FP Jaw Glow", jc, 0.050, 0.080, 0.088, 98.0, 262.0, steps=8,
                   mat="Cyan", bevel=0.004, segments=1),
        C.box("FP Handle Strip", (0.016, 0.360, 0.012), (0.0, -0.430, 0.0275),
              mat="Cyan", bevel=0.003, segments=1),
    ]
    # 3 grip rings, 0.06 across, 0.02 wide, 0.06 apart.
    for i, y in enumerate((-0.085, -0.145, -0.205)):
        parts.append(C.cylinder("FP Grip Ring %d" % (i + 1), 0.062, 0.020, (0.0, y, 0.0),
                                rot=along_y, mat="MetalDark", vertices=12, bevel=0.004, segments=1))
    # 2 hex bolts through the jaw shoulders.
    for i, side in enumerate((-1.0, 1.0)):
        ang = math.radians(180.0 + side * 52.0)
        bx = 0.105 * math.sin(ang)
        by = jc[1] - 0.105 * math.cos(ang)
        parts.append(C.cylinder("FP Bolt %d" % (i + 1), 0.030, 0.094, (bx, by, 0.0),
                                mat="MetalMid", vertices=6, bevel=0.003, segments=1))
    wrench = C.join_meshes(parts, "Wrench_FP")
    bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
    C._activate(wrench)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    wrench.rotation_euler = R_W.to_euler("XYZ")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    wrench.rotation_euler = (0.0, 0.0, 0.0)
    wrench.location = G_R
    C.triangulate(wrench)
    C.weighted_normals(wrench)
    bpy.context.view_layer.update()
    return wrench


# --------------------------------------------------------------------------- animation
def _smooth(u):
    u = 0.0 if u < 0.0 else 1.0 if u > 1.0 else u
    return u * u * (3.0 - 2.0 * u)


def _track(keys, f):
    if f <= keys[0][0]:
        return keys[0][1]
    for (f0, v0), (f1, v1) in zip(keys, keys[1:]):
        if f <= f1:
            u = _smooth((f - f0) / float(f1 - f0)) if f1 > f0 else 1.0
            return v0 + (v1 - v0) * u
    return keys[-1][1]


# Idle/run hold the arm slightly lower and to the right of the literal rest
# position so the whole wrench stays in the lower-right quarter (no vertex left
# of the right third and none above the horizontal centre line).
BASE = {
    "fp_upper.R": (10.0, 0.0, -12.0),
    "fp_forearm.R": (6.0, 0.0, 0.0),
    "fp_hand.R": (4.0, 0.0, 0.0),
}


def _pose(d=None, root=(0.0, 0.0, 0.0), left=None):
    """Right arm = BASE + deltas d; left arm at rest unless `left` is given.

    left is a 5-tuple (upper rx, upper rz, forearm rx, forearm rz, hand rx)
    in armature axes relative to the rest pose; (0,0,0,0,0) rests below the
    lower-left screen edge.
    """
    rots = {name: tuple(v) for name, v in BASE.items()}
    if d:
        for name, v in d.items():
            b = rots.get(name, (0.0, 0.0, 0.0))
            rots[name] = (b[0] + v[0], b[1] + v[1], b[2] + v[2])
    if left is not None:
        urx, urz, frx, frz, hrx = left
        rots["fp_upper.L"] = (urx, 0.0, urz)
        rots["fp_forearm.L"] = (frx, 0.0, frz)
        rots["fp_hand.L"] = (hrx, 0.0, 0.0)
    return rots, tuple(root)


def _key_vec(keys, f):
    """Smoothstep interpolation of equal-length numeric tuples keyed by frame."""
    if f <= keys[0][0]:
        return tuple(keys[0][1])
    for (f0, v0), (f1, v1) in zip(keys, keys[1:]):
        if f <= f1:
            u = _smooth((f - f0) / float(f1 - f0)) if f1 > f0 else 1.0
            return tuple(a + (b - a) * u for a, b in zip(v0, v1))
    return tuple(keys[-1][1])


def _right_keys(keys, f, root, left=None):
    """keys: [(frame, (upper drx,dry,drz, forearm drx,dry,drz, hand drx,dry,drz))]."""
    v = _key_vec(keys, f)
    return _pose({
        "fp_upper.R": v[0:3],
        "fp_forearm.R": v[3:6],
        "fp_hand.R": v[6:9],
    }, _key_vec(root, f), _key_vec(left, f) if left is not None else None)


def pose_fp_idle(f):
    """Breathing sway: slow shoulder rise/fall, wrist float, tiny wrench tip drift."""
    t = 2.0 * math.pi * f / 90.0
    t2 = 4.0 * math.pi * f / 90.0
    return _pose({
        "fp_upper.R": (1.8 * math.sin(t) + 0.4 * math.sin(3.0 * t), 0.9 * math.sin(t2),
                       1.1 * math.sin(t + 0.6)),
        "fp_forearm.R": (1.4 * math.sin(t + 0.5), 0.0, 0.7 * math.sin(t2 + 0.2)),
        "fp_hand.R": (2.6 * math.sin(t2 + 0.3), 1.8 * math.sin(t + 0.4),
                      1.2 * math.sin(t + 1.0)),
    }, (-0.007 - 0.006 * math.sin(t), 0.0, 0.006 * math.sin(t2) + 0.002 * math.sin(t)))


def pose_fp_run(f):
    """Running carry: double bob per stride, side sway, wrench tip pumps with the steps."""
    t = 2.0 * math.pi * f / 20.0
    c2 = math.cos(2.0 * t)
    s = math.sin(t)
    return _pose({
        "fp_upper.R": (2.8 * c2 + 0.6, 0.5 * s, 1.1 * s + 0.3 * c2),
        "fp_forearm.R": (2.6 * math.cos(2.0 * t + 0.6), 0.0, 0.7 * s),
        "fp_hand.R": (3.8 * math.cos(2.0 * t + 1.0), 2.4 * s, 1.0 * math.sin(t + 0.4) + 0.4 * c2),
    }, (-0.008 + 0.005 * s, 0.0, -0.016 + 0.016 * c2))


def pose_fp_draw(f):
    """Arm rises from below the frame into the idle pose."""
    k = _smooth(f / 12.0)
    down = 1.0 - k
    settle = math.sin(math.pi * k)
    return _pose({
        "fp_upper.R": (30.0 * down - 2.5 * settle, -4.0 * down, 4.0 * down),
        "fp_forearm.R": (10.0 * down, 0.0, 0.0),
        "fp_hand.R": (14.0 * down, 0.0, 0.0),
    }, (0.02 * down, 0.0, -0.30 * down + 0.02 * settle))


# Right-arm key deltas are relative to BASE; left arm stays at rest (hidden)
# unless a clip passes a left-arm pose tuple.
def pose_fp_attack1(f):
    """Swing right to left; contact on frame 4."""
    keys = [
        (0, (0, 0, 0, 0, 0, 0, 0, 0, 0)),
        (2, (-20, 0, -8, -2, 0, -6, -2, 0, -4)),    # wind up at the right edge
        (4, (-12, 0, 18, -2, 0, 11, 1, 0, 7)),      # contact just left of centre
        (6, (-10, 0, 30, 0, 0, 14, 2, 0, 8)),       # follow through to the left
        (9, (0, 0, 0, 0, 0, 0, 0, 0, 0)),
    ]
    root = [(0, (0, 0, 0)), (2, (-0.01, 0, 0.01)), (4, (0, -0.015, 0)),
            (6, (0.02, 0, 0)), (9, (0, 0, 0))]
    return _right_keys(keys, f, root)


def pose_fp_attack2(f):
    """Swing left to right; contact on frame 4."""
    keys = [
        (0, (0, 0, 0, 0, 0, 0, 0, 0, 0)),
        (2, (-18, 0, 26, -4, 0, 14, -4, 0, 8)),     # wind up raised to the left
        (4, (-10, 0, 14, -2, 0, 0, 2, 0, 0)),       # contact right of centre
        (6, (-2, 0, -1, 2, 0, -6, 4, 0, -4)),       # follow through to the right
        (9, (0, 0, 0, 0, 0, 0, 0, 0, 0)),
    ]
    root = [(0, (0, 0, 0)), (2, (0.015, 0, 0.01)), (4, (-0.01, -0.015, 0)),
            (6, (-0.01, 0, 0)), (9, (0, 0, 0))]
    return _right_keys(keys, f, root)


def pose_fp_attack3(f):
    """Overhead slam; contact on frame 5."""
    keys = [
        (0, (0, 0, 0, 0, 0, 0, 0, 0, 0)),
        (2, (-30, 0, 12, -2, 0, 0, -2, 0, 0)),      # wrench raised high (jaw up)
        (4, (-22, 0, 8, -4, 0, 0, 0, 0, 0)),        # start of the downstroke
        (5, (-16, 0, 14, -2, 0, 0, 14, 0, 0)),      # slam contact in front
        (7, (-6, 0, 8, 4, 0, 0, 10, 0, 0)),         # low settle
        (9, (0, 0, 0, 0, 0, 0, 0, 0, 0)),
    ]
    root = [(0, (0, 0, 0)), (2, (0, 0.01, 0.02)), (4, (0, -0.01, 0.01)),
            (5, (0, 0, -0.01)), (7, (0, 0, -0.015)), (9, (0, 0, 0))]
    return _right_keys(keys, f, root)


def pose_fp_dash(f):
    """Arm pulls back and lowers."""
    k = _track([(0, 0.0), (1, 1.0), (2, 0.55), (3.5, 0.2), (5, 0.0)], f)
    return _pose({
        "fp_upper.R": (4.0 * k, 0.0, -4.0 * k),
        "fp_forearm.R": (4.0 * k, 0.0, -2.0 * k),
        "fp_hand.R": (2.0 * k, 0.0, 0.0),
    }, (-0.01 * k, 0.05 * k, -0.035 * k))


# Left-arm poses (upper rx, upper rz, forearm rx, forearm rz, hand rx).
L_REST = (0.0, 0.0, 0.0, 0.0, 0.0)
L_THROW = (-35.0, -30.0, 20.0, 20.0, 0.0)     # release thrust, palm lower-left
L_SHOCK = (-35.0, -30.0, 15.0, 30.0, 0.0)     # both-hands thrust, palm mid-left


def _scale(v, k):
    return tuple(c * k for c in v)


def pose_fp_shockwave(f):
    """Both hands thrust forward; release on frame 10."""
    th = _track([(0, 0.0), (4, -0.25), (8, 0.85), (10, 1.0), (13, 0.92), (18, 0.0)], f)
    thl = _track([(0, 0.0), (3, 0.0), (5, 0.28), (7, 0.68), (9, 0.93), (10, 1.0),
                  (12, 0.98), (14, 0.9), (16, 0.5), (18, 0.0)], f)
    root = (0.0, _track([(0, 0.0), (4, 0.05), (10, -0.04), (18, 0.0)], f),
            _track([(0, 0.0), (4, -0.03), (10, 0.01), (18, 0.0)], f))
    return _pose({
        "fp_upper.R": (-14.0 * th, 4.0 * th, 16.0 * th),
        "fp_forearm.R": (-20.0 * th, 0.0, 10.0 * th),
        "fp_hand.R": (-6.0 * th, 4.0 * th, 6.0 * th),
    }, root, _scale(L_SHOCK, thl))


def pose_fp_throw(f):
    """Left hand comes in, winds up and throws; release on frame 5."""
    up = _track([(0, 0.0), (2, 0.9), (5, 1.0), (8, 0.5), (10, 0.0)], f)
    left = _key_vec([
        (0, L_REST),
        (1, (-11.0, -9.0, 0.0, 9.0, 0.0)),
        (2, (-25.0, -20.0, 0.0, 20.0, 0.0)),       # wind up, hand in lower-left
        (3, (-29.0, -24.0, 4.0, 22.0, 0.0)),
        (4, (-32.0, -27.0, 14.0, 21.0, 0.0)),
        (5, L_THROW),                               # release
        (6, (-36.0, -32.0, 26.0, 22.0, 6.0)),       # follow through
        (8, (-18.0, -15.0, 8.0, 10.0, 0.0)),        # retract
        (10, L_REST),
    ], f)
    root = (_track([(0, 0.0), (3, 0.01), (5, 0.025), (7, 0.015), (10, 0.0)], f),
            _track([(0, 0.0), (2, 0.035), (4, 0.01), (5, -0.03), (7, -0.025), (10, 0.0)], f),
            _track([(0, 0.0), (2, -0.01), (5, 0.0), (10, 0.0)], f))
    return _pose({
        "fp_upper.R": (3.0 * up, 0.0, -3.0 * up),
        "fp_hand.R": (3.0 * up, 0.0, 0.0),
    }, root, left)


def pose_fp_hit(f):
    """Small kick backward."""
    k = _track([(0, 0.0), (1, 1.0), (3, 0.4), (6, 0.0)], f)
    return _pose({
        "fp_upper.R": (-4.0 * k, 0.0, -2.0 * k),
        "fp_forearm.R": (-2.0 * k, 0.0, 0.0),
        "fp_hand.R": (-2.0 * k, -2.0 * k, 0.0),
    }, (0.0, 0.045 * k, 0.005 * k))


CLIPS = [
    ("fp_idle", 90, True, pose_fp_idle),
    ("fp_run", 20, True, pose_fp_run),
    ("fp_draw", 12, False, pose_fp_draw),
    ("fp_attack1", 9, False, pose_fp_attack1),
    ("fp_attack2", 9, False, pose_fp_attack2),
    ("fp_attack3", 9, False, pose_fp_attack3),
    ("fp_dash", 5, False, pose_fp_dash),
    ("fp_shockwave", 18, False, pose_fp_shockwave),
    ("fp_throw", 10, False, pose_fp_throw),
    ("fp_hit", 6, False, pose_fp_hit),
]

STRICT_CLIPS = ("fp_idle", "fp_run")  # stay in the lower-right quarter
LEFT_CLIPS = ("fp_shockwave", "fp_throw")  # left hand enters the frame
LEFT_VISIBLE_FRAME = {"fp_shockwave": 10, "fp_throw": 5}  # release frame
ENTER_FRAME = {"fp_draw": 8}  # enters from below, then stays in the quarter
CONTACT_FRAME = {"fp_attack1": 4, "fp_attack2": 4, "fp_attack3": 5}


# --------------------------------------------------------------------------- projection check
def _ndc(p):
    """Camera at origin looking -Y, up +Z, 60 deg vertical FOV, 16:9 (screen right = -X)."""
    depth = -p.y
    if depth <= 1e-4:
        return None
    tan_v = math.tan(math.radians(30.0))
    tan_h = tan_v * 16.0 / 9.0
    return ((-p.x) / (depth * tan_h), p.z / (depth * tan_v))


def _eval_points(scene, arm, meshes, right_groups, left_groups):
    deps = bpy.context.evaluated_depsgraph_get()
    out = {"right": [], "left": []}
    for obj, kind in meshes:
        ev = obj.evaluated_get(deps)
        me = ev.to_mesh()
        mw = ev.matrix_world
        for v in me.vertices:
            p = mw @ v.co
            ndc = _ndc(p)
            if ndc is None:
                continue
            if kind == "wrench":
                out["right"].append(ndc)
            else:
                gi = v.groups[0].group if v.groups else -1
                gname = obj.vertex_groups[gi].name if gi >= 0 else ""
                if gname in right_groups:
                    out["right"].append(ndc)
                elif gname in left_groups:
                    out["left"].append(ndc)
        ev.to_mesh_clear()
    return out


def projection_report(scene, arm, mesh, wrench):
    right_groups = {"fp_hand.R", "fp_fingers.R", "fp_thumb.R", "fp_forearm.R"}
    left_groups = {"fp_hand.L", "fp_forearm.L"}
    meshes = [(wrench, "wrench"), (mesh, "body")]
    report = {}
    ad = arm.animation_data
    for name, frames, loop, fn in CLIPS:
        act = bpy.data.actions[name]
        ad.action = act
        rows = []
        mn_x = 9.0
        mx_y = -9.0
        for f in range(frames + 1):
            scene.frame_set(f)
            pts = _eval_points(scene, arm, meshes, right_groups, left_groups)
            on_r = [p for p in pts["right"] if abs(p[0]) <= 1.0 and abs(p[1]) <= 1.0]
            on_l = [p for p in pts["left"] if abs(p[0]) <= 1.0 and abs(p[1]) <= 1.0]
            rmin = min((p[0] for p in on_r), default=None)
            rmax = max((p[1] for p in on_r), default=None)
            tip = _ndc(bpy.data.objects["WrenchTip"].matrix_world.translation)
            rows.append({"f": f, "rightOnScreen": len(on_r), "minX": rmin, "maxY": rmax,
                         "leftOnScreen": len(on_l),
                         "tipX": tip[0] if tip else None, "tipY": tip[1] if tip else None})
            if on_r:
                mn_x = min(mn_x, rmin)
                mx_y = max(mx_y, rmax)
        strict = name in STRICT_CLIPS
        bad = []
        for row in rows:
            if name in STRICT_CLIPS:
                if row["rightOnScreen"] == 0:
                    bad.append("f%d: arm not on screen" % row["f"])
                else:
                    if row["minX"] < 1.0 / 3.0 - 1e-3:
                        bad.append("f%d minX=%.3f < 1/3" % (row["f"], row["minX"]))
                    if row["maxY"] > 1e-3:
                        bad.append("f%d maxY=%.3f > 0" % (row["f"], row["maxY"]))
            elif name in ENTER_FRAME:
                if row["f"] >= ENTER_FRAME[name]:
                    if row["rightOnScreen"] == 0:
                        bad.append("f%d: arm not on screen after entry" % row["f"])
                    else:
                        if row["minX"] < 1.0 / 3.0 - 1e-3:
                            bad.append("f%d minX=%.3f < 1/3" % (row["f"], row["minX"]))
                        if row["maxY"] > 1e-3:
                            bad.append("f%d maxY=%.3f > 0" % (row["f"], row["maxY"]))
            elif row["rightOnScreen"] == 0:
                bad.append("f%d: arm not on screen" % row["f"])
            if name in LEFT_CLIPS:
                if row["f"] in (0, rows[-1]["f"]) and row["leftOnScreen"] > 0:
                    bad.append("f%d left arm visible at rest frame (%d verts)" % (row["f"], row["leftOnScreen"]))
            elif row["leftOnScreen"] > 0:
                bad.append("f%d left arm on screen (%d verts)" % (row["f"], row["leftOnScreen"]))
        cf = CONTACT_FRAME.get(name)
        if cf is not None:
            row = rows[cf]
            if row["rightOnScreen"] < 250:
                bad.append("contact f%d rightOnScreen=%d < 250" % (cf, row["rightOnScreen"]))
            if (row["tipX"] is None or abs(row["tipX"]) > 0.35
                    or not (-0.6 <= row["tipY"] <= 0.25)):
                bad.append("contact f%d jaw not near centre (%.2f, %.2f)" % (
                    cf, row["tipX"] or 0.0, row["tipY"] or 0.0))
        lf = LEFT_VISIBLE_FRAME.get(name)
        if lf is not None and rows[lf]["leftOnScreen"] < 200:
            bad.append("release f%d leftOnScreen=%d < 200" % (lf, rows[lf]["leftOnScreen"]))
        report[name] = {
            "strict": strict,
            "rightMinX": round(mn_x, 4) if mn_x < 9.0 else None,
            "rightMaxY": round(mx_y, 4) if mx_y > -9.0 else None,
            "leftHiddenRequired": name not in LEFT_CLIPS,
            "frames": rows,
            "ok": not bad,
            "problems": bad[:8],
        }
        print("PROJ", name, "minX", report[name]["rightMinX"], "maxY", report[name]["rightMaxY"],
              "leftOnScreenMax", max(r["leftOnScreen"] for r in rows), "OK" if not bad else "FAIL")
        for b in bad[:6]:
            print("   PROJ_ERR", name, b)
    ad.action = None
    C.reset_pose(arm)
    scene.frame_set(0)
    return report


# --------------------------------------------------------------------------- previews
def _anim_checks(scene, arm, out_dir, checks, res=(640, 360)):
    os.makedirs(out_dir, exist_ok=True)
    scene.render.resolution_x, scene.render.resolution_y = res
    ad = arm.animation_data
    for name, frames in checks:
        ad.action = bpy.data.actions[name]
        for f in frames:
            scene.frame_set(f)
            scene.render.filepath = os.path.join(out_dir, "%s_f%02d.png" % (name, f))
            bpy.ops.render.render(write_still=True)
    ad.action = bpy.data.actions["fp_idle"]
    scene.frame_set(0)


def setup_fp_preview():
    """Camera at origin (60 deg vertical FOV, looking -Y) with soft studio lights."""
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    world = bpy.data.worlds.new("StudioFP")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.022, 0.028, 0.040, 1.0)
    bg.inputs[1].default_value = 1.0
    scene.world = world

    def area(name, loc, energy, size, color=(1.0, 1.0, 1.0), target=(-0.25, -0.85, -0.15)):
        ld = bpy.data.lights.new(name, "AREA")
        ld.energy = energy
        ld.shape = "DISK"
        ld.size = size
        ld.color = color
        obj = bpy.data.objects.new(name, ld)
        scene.collection.objects.link(obj)
        obj.location = loc
        C._look_at(obj, target)
        return obj

    area("Key", (-0.9, 0.5, 0.9), 140.0, 1.6)
    area("Fill", (1.1, 0.4, 0.2), 60.0, 1.4, (0.55, 0.75, 1.0))
    area("Rim", (0.2, -0.1, 1.1), 90.0, 1.2, (0.5, 0.9, 1.0))

    cam_data = bpy.data.cameras.new("FP Camera")
    cam = bpy.data.objects.new("FP Camera", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.location = (0.0, 0.0, 0.0)
    cam.rotation_euler = (math.radians(90.0), 0.0, math.radians(180.0))
    cam_data.type = "PERSP"
    cam_data.sensor_fit = "VERTICAL"
    cam_data.angle = math.radians(60.0)
    cam_data.clip_start = 0.01
    cam_data.clip_end = 60.0
    return cam


# --------------------------------------------------------------------------- main
def main():
    scene = C.new_scene("PlayerFP")
    scene.render.fps = FPS
    scene.frame_start = 0
    scene.frame_end = 90

    arm = C.make_armature("PlayerFPRig", BONES)
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"

    parts = build_parts()
    for obj, bone in parts:
        C.assign_vertex_group(obj, bone)
    mesh = C.join_meshes([obj for obj, _ in parts], "PlayerFP")
    mesh.data.name = "PlayerFP"
    C.triangulate(mesh)
    C.weighted_normals(mesh)
    mod = mesh.modifiers.new("Armature", "ARMATURE")
    mod.object = arm
    mesh.parent = arm
    mesh.matrix_parent_inverse = arm.matrix_world.inverted()

    wrench = build_wrench_fp()
    C.bone_parent(arm, wrench, "fp_hand.R")

    tip = C.socket("WrenchTip", tuple(TIP), parent=wrench)

    for name, frames, loop, fn in CLIPS:
        C.bake_action(arm, name, frames, fn, ANIM_BONES, root_bone="fp_root")
    arm.animation_data.action = None
    C.reset_pose(arm)
    scene.frame_set(0)
    bpy.context.view_layer.update()

    print("BONES", len(arm.data.bones), [b.name for b in arm.data.bones])
    print("ACTIONS", [(a.name, tuple(round(v, 2) for v in a.frame_range)) for a in bpy.data.actions])
    print("ARMS_STATS", C.model_stats([mesh], arm))
    print("WRENCH_STATS", C.model_stats([wrench]))
    print("ALL_STATS", C.model_stats([mesh, wrench], arm))
    print("SOCKET", tip.name, tuple(round(v, 4) for v in tip.matrix_world.translation))

    report = projection_report(scene, arm, mesh, wrench)
    out_dir = os.path.join(C.PREVIEW_DIR, "PlayerFP")
    os.makedirs(out_dir, exist_ok=True)
    with open(os.path.join(out_dir, "fp_projection.json"), "w") as fh:
        json.dump(report, fh, indent=1)

    if os.environ.get("FP_FAST"):
        print("PLAYER_FP_FAST_OK", "ALL_OK" if all(v["ok"] for v in report.values()) else "SOME_FAIL")
        return

    # Save the file in rest pose (no active action).
    arm.animation_data.action = None
    C.reset_pose(arm)
    scene.frame_set(0)
    C.save_blend("PlayerFP")
    C.export_fbx("PlayerFP", [arm, mesh, wrench, tip])

    # ---- previews
    cam = setup_fp_preview()
    arm.animation_data.action = bpy.data.actions["fp_idle"]
    scene.frame_set(0)
    scene.render.filepath = os.path.join(out_dir, "PlayerFP_fp.png")
    bpy.ops.render.render(write_still=True)
    scene.render.resolution_x, scene.render.resolution_y = 320, 180
    scene.render.filepath = os.path.join(out_dir, "PlayerFP_fp_320.png")
    bpy.ops.render.render(write_still=True)

    # Overview sheet from outside the camera (shows both arms and the wrench).
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    arm.animation_data.action = None
    C.reset_pose(arm)
    scene.frame_set(0)
    fp_loc = cam.location.copy()
    fp_rot = cam.rotation_euler.copy()
    sheet_cam_data = bpy.data.cameras.new("Sheet Camera")
    sheet_cam = bpy.data.objects.new("Sheet Camera", sheet_cam_data)
    scene.collection.objects.link(sheet_cam)
    scene.camera = sheet_cam
    sheet_cam_data.sensor_fit = "VERTICAL"
    sheet_cam_data.angle = math.radians(40.0)
    for tag, direction in (("sheet_front", (0.25, -1.0, 0.35)), ("sheet_back", (-0.55, 0.85, 0.45))):
        centre = Vector((0.0, -0.80, -0.22))
        d = Vector(direction).normalized()
        sheet_cam.location = centre + d * 2.6
        C._look_at(sheet_cam, centre)
        scene.render.filepath = os.path.join(out_dir, "PlayerFP_%s.png" % tag)
        bpy.ops.render.render(write_still=True)

    # Turnaround sheet (front / right / back / top / three-quarter).
    turn_dir = os.path.join(out_dir, "turnaround")
    os.makedirs(turn_dir, exist_ok=True)
    scene.render.resolution_x, scene.render.resolution_y = 640, 360
    sheet_cam_data.angle = math.radians(35.0)
    for tag, direction in (("front", (0.0, -1.0, 0.12)), ("right", (-1.0, -0.25, 0.12)),
                           ("back", (0.0, 1.0, 0.15)), ("top", (0.0, -0.08, 1.0)),
                           ("three_quarter", (0.6, -0.8, 0.45))):
        centre = Vector((0.0, -0.70, -0.25))
        d = Vector(direction).normalized()
        sheet_cam.location = centre + d * 2.0
        C._look_at(sheet_cam, centre)
        scene.render.filepath = os.path.join(turn_dir, "%s.png" % tag)
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(sheet_cam)
    scene.camera = cam
    cam.location = fp_loc
    cam.rotation_euler = fp_rot

    checks = [
        ("fp_idle", (0, 22, 45, 68)),
        ("fp_run", (0, 5, 10, 15)),
        ("fp_draw", (0, 3, 6, 9, 12)),
        ("fp_attack1", (0, 2, 4, 6, 9)),
        ("fp_attack2", (0, 2, 4, 6, 9)),
        ("fp_attack3", (0, 2, 4, 5, 7, 9)),
        ("fp_dash", (0, 1, 3, 5)),
        ("fp_shockwave", (0, 4, 8, 10, 13, 18)),
        ("fp_throw", (0, 2, 4, 5, 7, 10)),
        ("fp_hit", (0, 1, 2, 4, 6)),
    ]
    _anim_checks(scene, arm, os.path.join(out_dir, "anim_checks"), checks)
    print("PLAYER_FP_OK")


if __name__ == "__main__":
    main()

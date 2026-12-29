"""Player (repair robot) and third-person energy wrench.

Design follows ArtSource/art-spec.md: a compact maintenance robot with a white
rounded shell, a cyan wrapped visor, a glowing chest disc and a battery backpack
with three glowing strips, plus a 0.9 m energy wrench (MetalMid handle, MetalDark
C-jaw with a Cyan strip, origin at the grip).

Run:
    blender --background --factory-startup --python ArtSource/scripts/player.py
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import common as C  # noqa: E402

# Right side is -X (characters face -Y, Z up).
RX = -1.0
FPS = 30

# 19 bones (budget 24): root, hips, spine, head + 2 x (arm, forearm, hand,
# thigh, shin, foot).
BONES = [
    ("root", (0.0, 0.0, 0.0), (0.0, 0.0, 0.20), None, False),
    ("hips", (0.0, 0.0, 0.56), (0.0, 0.0, 0.74), "root", False),
    ("spine", (0.0, 0.0, 0.74), (0.0, 0.0, 1.24), "hips", True),
    ("head", (0.0, 0.0, 1.24), (0.0, 0.0, 1.60), "spine", True),
    ("upper_arm.L", (0.40, 0.0, 1.14), (0.44, 0.0, 0.86), "spine", False),
    ("forearm.L", (0.44, 0.0, 0.86), (0.44, 0.0, 0.58), "upper_arm.L", True),
    ("hand.L", (0.44, 0.0, 0.58), (0.44, 0.0, 0.46), "forearm.L", True),
    ("upper_arm.R", (-0.40, 0.0, 1.14), (-0.44, 0.0, 0.86), "spine", False),
    ("forearm.R", (-0.44, 0.0, 0.86), (-0.44, 0.0, 0.58), "upper_arm.R", True),
    ("hand.R", (-0.44, 0.0, 0.58), (-0.44, 0.0, 0.46), "forearm.R", True),
    ("thigh.L", (0.15, 0.0, 0.56), (0.15, 0.0, 0.32), "hips", False),
    ("shin.L", (0.15, 0.0, 0.32), (0.15, 0.0, 0.11), "thigh.L", True),
    ("foot.L", (0.15, 0.0, 0.11), (0.15, -0.19, 0.04), "shin.L", True),
    ("thigh.R", (-0.15, 0.0, 0.56), (-0.15, 0.0, 0.32), "hips", False),
    ("shin.R", (-0.15, 0.0, 0.32), (-0.15, 0.0, 0.11), "thigh.R", True),
    ("foot.R", (-0.15, 0.0, 0.11), (-0.15, -0.19, 0.04), "shin.R", True),
]

DEFORM_BONES = [b[0] for b in BONES]

GRIP = (RX * 0.44, 0.0, 0.54)          # right hand centre (WeaponSocket)
JAW_CENTRE_LOCAL = (0.0, -0.796, 0.0)  # WrenchTip relative to the grip


# --------------------------------------------------------------------------- mesh
def build_body_parts():
    """Return [(object, bone)] for the player; right side is -X."""
    parts = []

    def add(obj, bone):
        parts.append((obj, bone))
        return obj

    # ---- torso: rounded white shell, widest across the chest -----------------
    torso_profile = [
        (0.185, 0.720),
        (0.255, 0.750),
        (0.300, 0.825),
        (0.312, 0.955),
        (0.296, 1.080),
        (0.250, 1.180),
        (0.185, 1.235),
    ]
    add(C.lathe("Torso", torso_profile, sides=16, y_scale=0.742, mat="PlayerShell"), "spine")

    # chest light: cyan disc in a dark bezel, proud of the shell front (-Y)
    add(C.cylinder("Chest Bezel", 0.215, 0.055, (0.0, -0.222, 1.02),
                   rot=(math.radians(90.0), 0.0, 0.0), mat="MetalDark",
                   vertices=16, bevel=0.008, segments=1), "spine")
    add(C.cylinder("Chest Light", 0.160, 0.050, (0.0, -0.240, 1.02),
                   rot=(math.radians(90.0), 0.0, 0.0), mat="Cyan",
                   vertices=16, bevel=0.010, segments=1), "spine")

    # ---- waist + pelvis -------------------------------------------------------
    add(C.lathe("Waist Belt", [(0.160, 0.688), (0.196, 0.702), (0.204, 0.725),
                               (0.196, 0.748), (0.160, 0.762)],
                sides=14, y_scale=0.75, mat="MetalDark"), "hips")
    add(C.lathe("Pelvis", [(0.135, 0.520), (0.185, 0.548), (0.200, 0.615),
                           (0.192, 0.688), (0.150, 0.720)],
                sides=14, y_scale=0.75, mat="MetalDark"), "hips")

    # ---- head + wrapped cyan visor -------------------------------------------
    add(C.sphere("Head", 0.48, (0.0, 0.0, 1.36), mat="PlayerShell",
                 segments=18, rings=9), "head")
    add(C.arc_band("Visor", (0.0, 0.0, 1.38), 0.200, 0.250, 0.105, -39.0, 39.0,
                   steps=8, mat="Cyan", bevel=0.006, segments=1), "head")

    # ---- battery backpack with three glowing strips ---------------------------
    pack_profile = [
        (0.090, 0.800),
        (0.150, 0.828),
        (0.180, 0.900),
        (0.180, 1.070),
        (0.152, 1.160),
        (0.090, 1.200),
    ]
    add(C.lathe("Battery Pack", pack_profile, sides=12, loc=(0.0, 0.320, 0.0),
                y_scale=0.5, mat="MetalDark"), "spine")
    for i, z in enumerate((0.90, 1.00, 1.10)):
        add(C.box("Battery Strip %d" % (i + 1), (0.19, 0.040, 0.050),
                  (0.0, 0.405, z), mat="Cyan", bevel=0.012, segments=1), "spine")

    # ---- arms (left = +X, right = -X) ----------------------------------------
    for side, label in ((1.0, "L"), (-1.0, "R")):
        add(C.ellipsoid("Shoulder %s" % label, (0.22, 0.22, 0.22),
                        (side * 0.40, 0.0, 1.14), mat="MetalDark",
                        segments=12, rings=6), "upper_arm.%s" % label)
        add(C.tapered_cylinder("Upper Arm %s" % label, 0.128, 0.116, 0.26,
                               (side * 0.44, 0.0, 0.98), mat="MetalMid",
                               vertices=12, bevel=0.012, segments=2), "upper_arm.%s" % label)
        add(C.cylinder("Elbow Cuff %s" % label, 0.168, 0.050,
                       (side * 0.44, 0.0, 0.848), mat="MetalDark",
                       vertices=12, bevel=0.008, segments=1), "forearm.%s" % label)
        add(C.tapered_cylinder("Forearm %s" % label, 0.165, 0.130, 0.28,
                               (side * 0.44, 0.0, 0.72), mat="PlayerShell",
                               vertices=14, bevel=0.014, segments=2), "forearm.%s" % label)
        add(C.ellipsoid("Hand %s" % label, (0.142, 0.150, 0.155),
                        (side * 0.44, 0.0, 0.54), mat="MetalDark",
                        segments=10, rings=5), "hand.%s" % label)
        add(C.ellipsoid("Thumb %s" % label, (0.062, 0.075, 0.095),
                        (side * 0.382, -0.035, 0.565), mat="MetalDark",
                        segments=8, rings=4), "hand.%s" % label)

    # ---- legs -----------------------------------------------------------------
    for side, label in ((1.0, "L"), (-1.0, "R")):
        add(C.ellipsoid("Hip Joint %s" % label, (0.185, 0.185, 0.160),
                        (side * 0.15, 0.0, 0.56), mat="MetalMid",
                        segments=10, rings=5), "thigh.%s" % label)
        add(C.tapered_cylinder("Thigh %s" % label, 0.160, 0.138, 0.24,
                               (side * 0.15, 0.0, 0.44), mat="MetalMid",
                               vertices=12, bevel=0.014, segments=2), "thigh.%s" % label)
        add(C.ellipsoid("Knee %s" % label, (0.150, 0.160, 0.135),
                        (side * 0.15, -0.012, 0.325), mat="MetalDark",
                        segments=10, rings=5), "shin.%s" % label)
        add(C.tapered_cylinder("Shin %s" % label, 0.180, 0.152, 0.22,
                               (side * 0.15, 0.0, 0.22), mat="PlayerShell",
                               vertices=14, bevel=0.014, segments=2), "shin.%s" % label)
        add(C.box("Foot %s" % label, (0.20, 0.32, 0.12), (side * 0.15, -0.04, 0.06),
                  mat="MetalDark", bevel=0.036, segments=2), "foot.%s" % label)

    return parts


def build_wrench_tp():
    """0.9 m energy wrench built around its grip at the world origin, head -Y."""
    along_y = (math.radians(90.0), 0.0, 0.0)
    jaw_centre = (0.0, JAW_CENTRE_LOCAL[1], 0.0)
    parts = [
        C.cylinder("Wrench Handle", 0.060, 0.65, (0.0, -0.325, 0.0), rot=along_y,
                   mat="MetalMid", vertices=12, bevel=0.006),
        C.cylinder("Wrench Pommel", 0.078, 0.045, (0.0, -0.020, 0.0), rot=along_y,
                   mat="MetalDark", vertices=12, bevel=0.010),
        C.cylinder("Wrench Collar", 0.095, 0.065, (0.0, -0.655, 0.0), rot=along_y,
                   mat="MetalDark", vertices=12, bevel=0.010),
        # C jaw in the XY plane, 0.28 wide, 0.08 thick, open toward -Y.
        C.arc_band("Wrench Jaw", jaw_centre, 0.070, 0.140, 0.080, 42.0, 318.0,
                   steps=10, mat="MetalDark", bevel=0.008),
        # Cyan strip along the inner back of the jaw.
        C.arc_band("Wrench Jaw Glow", jaw_centre, 0.050, 0.078, 0.046, 100.0, 260.0,
                   steps=6, mat="Cyan", bevel=0.004),
    ]
    wrench = C.join_meshes(parts, "Wrench_TP")
    # Origin at the grip: geometry was built with the grip at the world origin.
    bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
    C._activate(wrench)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    C.triangulate(wrench)
    C.weighted_normals(wrench)
    wrench.location = GRIP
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
            if isinstance(v0, tuple):
                return tuple(a + (b - a) * u for a, b in zip(v0, v1))
            return v0 + (v1 - v0) * u
    return keys[-1][1]


def pose_idle(f):
    """Ready stance: slow breathing, weight sway, head scan, wrench held low at the side."""
    t = f / 60.0
    a = math.sin(2.0 * math.pi * t)
    b = math.sin(4.0 * math.pi * t)
    sway = math.sin(2.0 * math.pi * t + 0.45)
    rots = {
        "hips": (0.8 * a, 0.0, 1.1 * sway),
        "spine": (1.4 + 1.5 * a, 0.7 * b, -0.9 * sway),
        "head": (-1.2 - 1.2 * a + 0.9 * b, 0.0, 7.0 * math.sin(2.0 * math.pi * t - 0.35)),
        "upper_arm.L": (-1.5 * a, -5.0 - 1.3 * a, 0.0),
        "upper_arm.R": (-3.0 - 1.0 * a, 7.0 + 1.2 * a, 0.0),
        "forearm.L": (-14.0 - 2.5 * a, 0.0, 0.0),
        "forearm.R": (-20.0 - 2.0 * a, 0.0, 0.0),
        "hand.L": (2.5 * a, 0.0, 3.0 * b),
        "hand.R": (34.0 + 2.5 * a, 0.0, 0.0),
    }
    return rots, (0.0, 0.0, 0.006 * a - 0.008)


# Sprint leg cycle (phase 0..20 frames, 0 = heel strike on the forward leg).
# Each key is (frame, (thigh rx, shin rx, foot rx)); thigh negative = forward,
# shin positive = knee bend, foot positive = toes down.
_RUN_LEG = [
    (0.0, (-34.0, 12.0, -8.0)),    # contact: heel strike, leg reaching forward
    (2.0, (-24.0, 30.0, 2.0)),     # load: knee flexes, foot flat
    (4.0, (-10.0, 30.0, 2.0)),     # mid-stance under the body
    (6.0, (8.0, 20.0, 12.0)),      # drive: pushing back and off
    (8.0, (26.0, 34.0, 22.0)),     # toe-off, body airborne
    (10.0, (36.0, 72.0, 12.0)),    # trailing leg folds, heel kicks up
    (13.0, (16.0, 92.0, -4.0)),    # knee drives forward, heel near hip
    (16.0, (-26.0, 76.0, -14.0)),  # thigh forward, shin hanging
    (18.0, (-42.0, 42.0, -14.0)),  # reach out for the next contact
    (20.0, (-34.0, 12.0, -8.0)),   # loop closure
]


def _run_leg(f):
    return _track(_RUN_LEG, f % 20.0)


def pose_run(f):
    """Sprint: forward lean, long stride, pumping free arm, wrench carried ready in the right hand."""
    t = f / 20.0
    c = math.cos(2.0 * math.pi * t)
    s = math.sin(2.0 * math.pi * t)
    s4 = math.sin(4.0 * math.pi * t)
    # Two bobs per cycle: lowest while loading the planted leg, highest in flight.
    bob = 0.5 - 0.5 * math.cos(4.0 * math.pi * (t - 0.10))
    th_l, sh_l, ft_l = _run_leg(f)
    th_r, sh_r, ft_r = _run_leg(f + 10.0)
    rots = {
        "hips": (7.0 + 1.0 * s4, 2.0 * s, 7.0 * c),
        "spine": (12.0 + 1.5 * s4, 0.0, -10.0 * c),
        "head": (-11.0 - 1.0 * s4, 0.0, 4.0 * c),
        "thigh.L": (th_l, 0.0, 0.0),
        "shin.L": (sh_l, 0.0, 0.0),
        "foot.L": (ft_l, 0.0, 0.0),
        "thigh.R": (th_r, 0.0, 0.0),
        "shin.R": (sh_r, 0.0, 0.0),
        "foot.R": (ft_r, 0.0, 0.0),
        # free left arm pumps opposite the left leg
        "upper_arm.L": (4.0 + 30.0 * c, -9.0, 0.0),
        "forearm.L": (-52.0 + 18.0 * c, 0.0, 0.0),
        "hand.L": (6.0 + 6.0 * c, 0.0, 0.0),
        # right arm holds the wrench forward at hip height with only a small carried swing
        "upper_arm.R": (-12.0 - 5.0 * c, 10.0, -4.0),
        "forearm.R": (-42.0 + 4.0 * c, 0.0, 0.0),
        "hand.R": (48.0 + 2.0 * c, 0.0, 0.0),
    }
    return rots, (0.0, -0.015, -0.050 + 0.040 * bob)


def pose_attack1(f):
    """Swing right to left; contact frame 4."""
    swing = _track([(0, -52.0), (2, -62.0), (4, 8.0), (6, 42.0), (9, 35.0)], f)
    yaw = _track([(0, -22.0), (2, -26.0), (4, 6.0), (6, 20.0), (9, 12.0)], f)
    lean = _track([(0, 2.0), (4, 9.0), (9, 5.0)], f)
    rots = {
        "spine": (lean, 0.0, yaw),
        "head": (-lean * 0.4, 0.0, -yaw * 0.55),
        "upper_arm.R": (-82.0 + _track([(0, 8.0), (4, -6.0), (9, 0.0)], f), 0.0, swing),
        "forearm.R": (_track([(0, -34.0), (2, -46.0), (4, -10.0), (9, -16.0)], f), 0.0, 0.0),
        "hand.R": (_track([(0, 46.0), (2, 52.0), (4, 66.0), (6, 58.0), (9, 50.0)], f), 0.0,
                    _track([(0, -10.0), (4, 8.0), (7, 4.0), (9, 4.0)], f)),
        "upper_arm.L": (_track([(0, 14.0), (4, -14.0), (9, 6.0)], f), -14.0, 0.0),
        "forearm.L": (-22.0, 0.0, 0.0),
        "thigh.L": (-10.0, 0.0, 0.0),
        "thigh.R": (10.0, 0.0, 0.0),
        "shin.L": (12.0, 0.0, 0.0),
        "shin.R": (8.0, 0.0, 0.0),
    }
    return rots, (0.0, 0.0, _track([(0, -0.03), (4, -0.05), (9, -0.02)], f))


def pose_attack2(f):
    """Swing left to right; contact frame 4."""
    swing = _track([(0, 62.0), (2, 70.0), (4, -4.0), (6, -46.0), (9, -34.0)], f)
    yaw = _track([(0, 24.0), (2, 28.0), (4, -4.0), (6, -20.0), (9, -12.0)], f)
    lean = _track([(0, 2.0), (4, 8.0), (9, 4.0)], f)
    rots = {
        "spine": (lean, 0.0, yaw),
        "head": (-lean * 0.4, 0.0, -yaw * 0.55),
        "upper_arm.R": (-84.0, 0.0, swing),
        "forearm.R": (_track([(0, -40.0), (2, -50.0), (4, -8.0), (9, -16.0)], f), 0.0, 0.0),
        "hand.R": (_track([(0, 50.0), (2, 56.0), (4, 66.0), (6, 54.0), (9, 50.0)], f), 0.0,
                    _track([(0, 8.0), (4, -8.0), (7, -4.0), (9, -4.0)], f)),
        "upper_arm.L": (_track([(0, -10.0), (4, 14.0), (9, 4.0)], f), -16.0, 0.0),
        "forearm.L": (-18.0, 0.0, 0.0),
        "thigh.L": (9.0, 0.0, 0.0),
        "thigh.R": (-9.0, 0.0, 0.0),
        "shin.L": (8.0, 0.0, 0.0),
        "shin.R": (12.0, 0.0, 0.0),
    }
    return rots, (0.0, 0.0, _track([(0, -0.03), (4, -0.05), (9, -0.02)], f))


def pose_attack3(f):
    """Overhead slam; contact frame 5."""
    arm_rx = _track([(0, -70.0), (2, -168.0), (5, -32.0), (7, -14.0), (9, -12.0)], f)
    fore_rx = _track([(0, -40.0), (2, -78.0), (5, -8.0), (9, -10.0)], f)
    lean = _track([(0, 0.0), (2, -9.0), (5, 17.0), (9, 10.0)], f)
    head_rx = _track([(0, 0.0), (2, 8.0), (5, -10.0), (9, -6.0)], f)
    arm_l = _track([(0, -30.0), (2, -44.0), (5, 18.0), (9, 8.0)], f)
    drop = _track([(0, 0.0), (2, 0.03), (5, -0.07), (9, -0.03)], f)
    bend = _track([(0, 0.0), (2, 0.0), (5, 1.0), (9, 0.6)], f)
    rots = {
        "spine": (lean, 0.0, 0.0),
        "head": (head_rx, 0.0, 0.0),
        "upper_arm.R": (arm_rx, 4.0, -8.0),
        "forearm.R": (fore_rx, 0.0, 0.0),
        "hand.R": (_track([(0, 20.0), (2, -24.0), (5, 56.0), (7, 42.0), (9, 34.0)], f), 0.0, 0.0),
        "upper_arm.L": (arm_l, -16.0, 0.0),
        "forearm.L": (-25.0, 0.0, 0.0),
        "thigh.L": (-8.0 * bend, 0.0, 0.0),
        "thigh.R": (-8.0 * bend, 0.0, 0.0),
        "shin.L": (16.0 * bend, 0.0, 0.0),
        "shin.R": (16.0 * bend, 0.0, 0.0),
        "foot.L": (-8.0 * bend, 0.0, 0.0),
        "foot.R": (-8.0 * bend, 0.0, 0.0),
    }
    return rots, (0.0, 0.0, drop)


def pose_dash(f):
    """Body low, arms swept back."""
    k = _track([(0, 0.25), (1, 1.0), (5, 1.0)], f)
    rots = {
        "hips": (10.0 * k, 0.0, 0.0),
        "spine": (22.0 * k, 0.0, 0.0),
        "head": (-16.0 * k, 0.0, 0.0),
        "upper_arm.L": (58.0 * k, -16.0 * k, 0.0),
        "upper_arm.R": (58.0 * k, 16.0 * k, 0.0),
        "forearm.L": (-22.0 * k, 0.0, 0.0),
        "forearm.R": (-22.0 * k, 0.0, 0.0),
        "hand.R": (-55.0 * k, 0.0, 0.0),
        "thigh.L": (-34.0 * k, 0.0, 0.0),
        "thigh.R": (20.0 * k, 0.0, 0.0),
        "shin.L": (42.0 * k, 0.0, 0.0),
        "shin.R": (30.0 * k, 0.0, 0.0),
        "foot.L": (-16.0 * k, 0.0, 0.0),
        "foot.R": (-14.0 * k, 0.0, 0.0),
    }
    return rots, (0.0, 0.0, -0.15 * k)


def pose_shockwave(f):
    """Crouch, then fling arms open on frame 10."""
    crouch = _track([(0, 0.35), (6, 1.0), (10, 0.0), (18, 0.0)], f)
    fling = _track([(0, 0.0), (8, 0.0), (10, 1.0), (13, 0.92), (18, 1.0)], f)
    rots = {
        "hips": (8.0 * crouch, 0.0, 0.0),
        "spine": (20.0 * crouch - 8.0 * fling, 0.0, 0.0),
        "head": (-8.0 * crouch + 8.0 * fling, 0.0, 0.0),
        "upper_arm.L": (-52.0 * crouch - 38.0 * fling, 34.0 * crouch - 66.0 * fling, 0.0),
        "upper_arm.R": (-52.0 * crouch - 38.0 * fling, -34.0 * crouch + 66.0 * fling, 0.0),
        "forearm.L": (-58.0 * crouch - 12.0 * fling, 0.0, 0.0),
        "forearm.R": (-58.0 * crouch - 12.0 * fling, 0.0, 0.0),
        "thigh.L": (-38.0 * crouch, 0.0, 0.0),
        "thigh.R": (-38.0 * crouch, 0.0, 0.0),
        "shin.L": (62.0 * crouch, 0.0, 0.0),
        "shin.R": (62.0 * crouch, 0.0, 0.0),
        "foot.L": (-24.0 * crouch, 0.0, 0.0),
        "foot.R": (-24.0 * crouch, 0.0, 0.0),
    }
    return rots, (0.0, 0.0, -0.20 * crouch + 0.02 * fling)


def pose_hit(f):
    """Snap backward and recover."""
    k = _track([(0, 0.0), (2, 1.0), (5, 0.35), (8, 0.0)], f)
    rots = {
        "hips": (-4.0 * k, 0.0, 3.0 * k),
        "spine": (-16.0 * k, 3.0 * k, -6.0 * k),
        "head": (-14.0 * k, 0.0, 5.0 * k),
        "upper_arm.L": (16.0 * k, -14.0 * k, 0.0),
        "upper_arm.R": (16.0 * k, 14.0 * k, 0.0),
        "forearm.L": (-14.0 * k - 8.0, 0.0, 0.0),
        "forearm.R": (-14.0 * k - 8.0, 0.0, 0.0),
        "thigh.L": (6.0 * k, 0.0, 0.0),
        "thigh.R": (-4.0 * k, 0.0, 0.0),
        "shin.L": (8.0 * k, 0.0, 0.0),
    }
    return rots, (0.0, 0.06 * k, -0.02 * k)


def pose_death(f):
    """Knees buckle, head drops, falls forward (root pitches 88 deg)."""
    buckle = _track([(0, 0.0), (7, 1.0), (13, 1.0), (24, 0.25), (34, 0.0), (36, 0.0)], f)
    fall = _track([(0, 0.0), (12, 0.0), (24, 1.0), (29, 1.02), (34, 1.0), (36, 1.0)], f)
    rots = {
        "root": (88.0 * fall, 0.0, 0.0),
        "spine": (24.0 * buckle - 16.0 * fall, 0.0, 0.0),
        "head": (22.0 * buckle - 14.0 * fall, 0.0, 8.0 * fall),
        "thigh.L": (-52.0 * buckle + 30.0 * fall, 0.0, 0.0),
        "thigh.R": (-52.0 * buckle + 30.0 * fall, 0.0, 0.0),
        "shin.L": (86.0 * buckle - 52.0 * fall, 0.0, 0.0),
        "shin.R": (86.0 * buckle - 52.0 * fall, 0.0, 0.0),
        "foot.L": (-34.0 * buckle + 20.0 * fall, 0.0, 0.0),
        "foot.R": (-34.0 * buckle + 20.0 * fall, 0.0, 0.0),
        "upper_arm.L": (-18.0 * buckle - 10.0 * fall, -8.0 - 26.0 * fall, 0.0),
        "upper_arm.R": (-18.0 * buckle - 10.0 * fall, 8.0 + 26.0 * fall, 0.0),
        "forearm.L": (-20.0 * buckle - 6.0 * fall, 0.0, 0.0),
        "forearm.R": (-20.0 * buckle - 6.0 * fall, 0.0, 0.0),
        "hand.R": (-10.0 * buckle - 82.0 * fall, 0.0, 0.0),
    }
    return rots, (0.0, 0.0, -0.24 * buckle + 0.28 * fall)


CLIPS = [
    ("player_idle", 60, True, pose_idle),
    ("player_run", 20, True, pose_run),
    ("player_attack1", 9, False, pose_attack1),
    ("player_attack2", 9, False, pose_attack2),
    ("player_attack3", 9, False, pose_attack3),
    ("player_dash", 5, False, pose_dash),
    ("player_shockwave", 18, False, pose_shockwave),
    ("player_hit", 8, False, pose_hit),
    ("player_death", 36, False, pose_death),
]


# --------------------------------------------------------------------------- main
def main():
    scene = C.new_scene("Player")
    scene.render.fps = FPS
    scene.frame_start = 0
    scene.frame_end = 60

    arm = C.make_armature("PlayerRig", BONES)
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"

    parts = build_body_parts()
    for obj, bone in parts:
        C.assign_vertex_group(obj, bone)
    player = C.join_meshes([obj for obj, _ in parts], "Player")
    player.data.name = "Player"
    C.triangulate(player)
    C.weighted_normals(player)
    mod = player.modifiers.new("Armature", "ARMATURE")
    mod.object = arm
    player.parent = arm
    player.matrix_parent_inverse = arm.matrix_world.inverted()

    wrench = build_wrench_tp()
    C.bone_parent(arm, wrench, "hand.R")

    # Sockets: exact spec names, following the relevant bone / the wrench.
    ws = C.socket("WeaponSocket", GRIP, parent=arm, bone="hand.R")
    wt = C.socket("WrenchTip", (GRIP[0] + JAW_CENTRE_LOCAL[0],
                                GRIP[1] + JAW_CENTRE_LOCAL[1],
                                GRIP[2] + JAW_CENTRE_LOCAL[2]), parent=wrench)
    ss = C.socket("ShieldSocket", (0.0, 0.0, 0.95), parent=arm, bone="spine")

    for name, frames, loop, fn in CLIPS:
        C.bake_action(arm, name, frames, fn, DEFORM_BONES)
    # Measure everything in the rest pose (all transforms applied, sockets at rest).
    arm.animation_data.action = None
    C.reset_pose(arm)
    scene.frame_set(0)
    bpy.context.view_layer.update()

    print("BONES", len(arm.data.bones), [b.name for b in arm.data.bones])
    print("ACTIONS", [(a.name, tuple(round(v, 2) for v in a.frame_range)) for a in bpy.data.actions])
    print("BODY_STATS", C.model_stats([player], arm))
    print("WRENCH_STATS", C.model_stats([wrench]))
    print("ALL_STATS", C.model_stats([player, wrench], arm))
    for e in (ws, wt, ss):
        print("SOCKET", e.name, tuple(round(v, 4) for v in e.matrix_world.translation))

    C.save_blend("Player")
    C.export_fbx("Player", [arm, player, wrench, ws, wt, ss])

    C.setup_studio()
    preview_dir = os.path.join(C.PREVIEW_DIR, "Player")
    C.render_set("Player", (0.0, -0.21, 0.82), (1.04, 1.33, 1.60), out_dir=preview_dir)
    print("PLAYER_OK")


if __name__ == "__main__":
    main()

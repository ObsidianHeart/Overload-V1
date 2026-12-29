"""Validate Overload Blender models against ArtSource/art-spec.md.

Run with:
    blender --background --factory-startup --python ArtSource/scripts/validate_models.py
    blender --background --factory-startup --python ArtSource/scripts/validate_models.py -- Player

Every saved ArtSource/models/<Model>.blend listed in SPECS is opened and checked:
budget (triangles, bones), object/bone/socket/action names, transforms applied,
origin, dimensions (5% tolerance), material names, loose vertices / open edges /
degenerate faces, triangle-only faces and rigid skin weights. Prints a table and
exits with a non-zero code if anything is wrong.
"""

import math
import os
import sys

import bpy
from mathutils import Vector

ART_SOURCE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MODELS_DIR = os.path.join(ART_SOURCE, "models")

# Unity material table (Global rules + Unity materials section).
ALLOWED_MATERIALS = {
    "MetalDark", "MetalMid", "Floor", "PlayerShell", "EnemyShell", "BossShell",
    "Cyan", "Orange", "Green", "Hazard", "PickupBlue", "PickupYellow",
    "PickupPurple", "ShieldBubble", "BossCore_Phase2",
}

PLAYER_BONES = [
    "root", "hips", "spine", "head",
    "upper_arm.L", "forearm.L", "hand.L",
    "upper_arm.R", "forearm.R", "hand.R",
    "thigh.L", "shin.L", "foot.L",
    "thigh.R", "shin.R", "foot.R",
]

SPECS = {
    "Player": {
        "armature": "PlayerRig",
        "bones": PLAYER_BONES,
        "max_bones": 24,
        "meshes": ["Player", "Wrench_TP"],
        "max_tris": 5000,
        "main_mesh": "Player",
        "height": 1.6,
        "origin": "ground",  # ground centre for characters
        "sockets": {
            "WeaponSocket": (-0.44, 0.0, 0.54),
            "WrenchTip": (-0.44, -0.796, 0.54),
            "ShieldSocket": (0.0, 0.0, 0.95),
        },
        "clips": {
            "player_idle": (60, True),
            "player_run": (20, True),
            "player_attack1": (9, False),
            "player_attack2": (9, False),
            "player_attack3": (9, False),
            "player_dash": (5, False),
            "player_shockwave": (18, False),
            "player_hit": (8, False),
            "player_death": (36, False),
        },
    },
    "PlayerFP": {
        "armature": "PlayerFPRig",
        "bones": [
            "fp_root", "fp_upper.R", "fp_forearm.R", "fp_hand.R",
            "fp_fingers.R", "fp_thumb.R", "fp_upper.L", "fp_forearm.L",
            "fp_hand.L",
        ],
        # Spec lists 9 bone names; its triangle table separately says
        # "first-person arm 10" (reported discrepancy). The rig has 9.
        "max_bones": 10,
        "meshes": ["PlayerFP", "Wrench_FP"],
        "max_tris": 3000,
        "main_mesh": "PlayerFP",
        "origin": "camera",  # origin at the FP camera, forward = -Y
        "sockets": {
            "WrenchTip": (-0.380, -1.214, 0.036),
        },
        "clips": {
            "fp_idle": (90, True),
            "fp_run": (20, True),
            "fp_draw": (12, False),
            "fp_attack1": (9, False),
            "fp_attack2": (9, False),
            "fp_attack3": (9, False),
            "fp_dash": (5, False),
            "fp_shockwave": (18, False),
            "fp_throw": (10, False),
            "fp_hit": (6, False),
        },
    },
}

TOL_POS = 0.01      # metres
TOL_DIM = 0.05      # 5 % of the spec dimension
TOL_XFORM = 1e-4


def _action_fcurves(act):
    """Curves of an action, for both legacy and Blender 4.4+ layered (slotted) actions."""
    curves = []
    try:
        if act.is_action_layered and len(act.layers):
            for layer in act.layers:
                for strip in layer.strips:
                    for bag in strip.channelbags:
                        curves.extend(bag.fcurves)
            return curves
    except AttributeError:
        pass
    try:
        curves = list(act.fcurves)
    except AttributeError:
        pass
    return curves


def _reset_rest_pose(armature):
    if armature is None:
        return
    ad = armature.animation_data
    if ad is not None:
        ad.action = None
    for pb in armature.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)
    bpy.context.view_layer.update()


def _mesh_bounds(obj):
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


def _check_mesh(obj, armature, errors):
    me = obj.data
    name = obj.name
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    # transforms applied
    if any(abs(s - 1.0) > TOL_XFORM for s in obj.scale):
        errors.append("%s: scale not applied %s" % (name, tuple(round(s, 4) for s in obj.scale)))
    if obj.rotation_euler.to_quaternion().angle > TOL_XFORM and abs(obj.rotation_euler.to_quaternion().angle):
        errors.append("%s: rotation not applied" % name)
    if obj.rotation_mode == "QUATERNION" and abs(obj.rotation_quaternion.w - 1.0) > TOL_XFORM:
        errors.append("%s: rotation not applied" % name)
    # geometry
    if len(me.polygons) == 0:
        errors.append("%s: mesh has no faces" % name)
    non_tri = sum(1 for p in me.polygons if len(p.vertices) != 3)
    if non_tri:
        errors.append("%s: %d non-triangle faces (triangulate before export)" % (name, non_tri))
    used = set()
    for p in me.polygons:
        used.update(p.vertices)
    loose = len(me.vertices) - len(used)
    if loose:
        errors.append("%s: %d loose vertices" % (name, loose))
    # edge use: each edge must belong to exactly 2 faces (closed, every side modelled)
    edge_faces = {}
    for p in me.polygons:
        vs = list(p.vertices)
        for a, b in zip(vs, vs[1:] + vs[:1]):
            key = (a, b) if a < b else (b, a)
            edge_faces[key] = edge_faces.get(key, 0) + 1
    open_edges = sum(1 for c in edge_faces.values() if c == 1)
    weird_edges = sum(1 for c in edge_faces.values() if c > 2)
    if open_edges:
        errors.append("%s: %d open edges (missing faces)" % (name, open_edges))
    if weird_edges:
        errors.append("%s: %d non-manifold edges" % (name, weird_edges))
    zero = sum(1 for p in me.polygons if p.area <= 1e-9)
    if zero:
        errors.append("%s: %d zero-area faces" % (name, zero))
    # materials
    if not me.materials:
        errors.append("%s: no material" % name)
    for slot in me.materials:
        mname = slot.name if slot else "None"
        if mname not in ALLOWED_MATERIALS:
            errors.append("%s: material %r not in the spec list" % (name, mname))
    # rigid skinning: exactly one group, weight 1, group is a bone
    skinned = any(m.type == "ARMATURE" for m in obj.modifiers)
    if skinned:
        if armature is None:
            errors.append("%s: skinned mesh has no armature" % name)
        else:
            bone_names = {b.name for b in armature.data.bones}
            for g in obj.vertex_groups:
                if g.name not in bone_names:
                    errors.append("%s: vertex group %r is not a bone" % (name, g.name))
            bad = 0
            for v in me.vertices:
                if len(v.groups) != 1 or abs(v.groups[0].weight - 1.0) > 1e-4:
                    bad += 1
            if bad:
                errors.append("%s: %d vertices without one rigid (1.0) bone weight" % (name, bad))
    return tris


def check_model(model, spec, errors):
    path = os.path.join(MODELS_DIR, model + ".blend")
    if not os.path.exists(path):
        errors.append("%s: missing %s" % (model, path))
        return None
    bpy.ops.wm.open_mainfile(filepath=path)
    info = {"tris": 0, "bones": 0, "height": 0.0, "objects": [], "materials": set()}

    arm = bpy.data.objects.get(spec["armature"]) if spec.get("armature") else None
    if spec.get("armature") and (arm is None or arm.type != "ARMATURE"):
        errors.append("%s: armature %r missing" % (model, spec["armature"]))
        arm = None
    _reset_rest_pose(arm)

    # objects present
    expected_objs = set(spec["meshes"])
    if spec.get("armature"):
        expected_objs.add(spec["armature"])
    expected_objs.update(spec.get("sockets", {}).keys())
    present = {o.name: o for o in bpy.data.objects}
    info["objects"] = sorted(present.keys())
    for name in sorted(expected_objs):
        if name not in present:
            errors.append("%s: expected object %r missing" % (model, name))
    for name, obj in present.items():
        if name not in expected_objs:
            errors.append("%s: unexpected object %r" % (model, name))
        if obj.type in ("MESH", "ARMATURE"):
            if any(abs(s - 1.0) > TOL_XFORM for s in obj.scale):
                errors.append("%s: %s scale not applied" % (model, name))
            ang = obj.rotation_euler.to_quaternion().angle
            if min(ang, abs(ang - 2.0 * math.pi)) > TOL_XFORM:
                errors.append("%s: %s rotation not applied" % (model, name))

    # bones
    if arm is not None:
        got = [b.name for b in arm.data.bones]
        info["bones"] = len(got)
        if len(got) > spec["max_bones"]:
            errors.append("%s: %d bones > budget %d" % (model, len(got), spec["max_bones"]))
        if sorted(got) != sorted(spec["bones"]):
            errors.append("%s: bone names differ: %s" % (model, sorted(set(got) ^ set(spec["bones"]))))
        if arm.pose is not None:
            for pb in arm.pose.bones:
                if abs(pb.scale.x - 1) > TOL_XFORM or abs(pb.location.length) > 1e-6 or abs(pb.rotation_quaternion.w - 1) > 1e-6:
                    errors.append("%s: pose of %s not reset in saved file" % (model, pb.name))
                    break

    # meshes
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        info["tris"] += _check_mesh(obj, arm if obj.parent == arm or any(m.type == "ARMATURE" for m in obj.modifiers) else None, errors)
        for slot in obj.data.materials:
            if slot:
                info["materials"].add(slot.name)
    if info["tris"] > spec["max_tris"]:
        errors.append("%s: %d triangles > budget %d" % (model, info["tris"], spec["max_tris"]))

    # origin + dimensions on the main mesh
    main = present.get(spec["main_mesh"])
    if main is not None:
        lo, hi = _mesh_bounds(main)
        size = hi - lo
        info["height"] = size.z
        info["bounds"] = (tuple(round(v, 4) for v in lo), tuple(round(v, 4) for v in hi))
        origin = spec.get("origin", "ground")
        if origin == "ground":
            if abs(lo.z) > TOL_POS:
                errors.append("%s: origin not on ground (min z %.4f)" % (model, lo.z))
            if abs(0.5 * (lo.x + hi.x)) > 0.02:
                errors.append("%s: origin not centred in X (%.4f)" % (model, 0.5 * (lo.x + hi.x)))
        elif origin == "camera":
            # First-person viewmodel: camera at the origin looking -Y (forward).
            if hi.y > 0.0:
                errors.append("%s: geometry behind the camera plane (max y %.4f)" % (model, hi.y))
            if max(abs(lo.x), abs(hi.x), abs(lo.y), abs(hi.y), abs(lo.z), abs(hi.z)) > 2.0:
                errors.append("%s: geometry too far from the camera origin" % model)
        else:  # centre-origin props (pickups, orb, bubble)
            c = 0.5 * (lo + hi)
            if max(abs(c.x), abs(c.y), abs(c.z)) > TOL_POS:
                errors.append("%s: origin not at model centre %s" % (model, tuple(round(v, 4) for v in c)))
        if origin != "camera":
            for dim, size in (("height", spec["height"]),):
                if dim == "height":
                    diff = abs(info["height"] - size) / size
                    info["height_spec"] = size
                    info["height_diff"] = diff
                    if diff > TOL_DIM:
                        errors.append("%s: height %.3f m is %.1f%% from spec %.3f m" % (model, info["height"], diff * 100.0, size))

    # sockets
    for sname, pos in spec.get("sockets", {}).items():
        e = present.get(sname)
        if e is None:
            continue
        if e.type != "EMPTY":
            errors.append("%s: socket %r is %s, expected EMPTY" % (model, sname, e.type))
            continue
        wp = e.matrix_world.translation
        err = (wp - Vector(pos)).length
        if err > TOL_POS:
            errors.append("%s: socket %s at %s, expected %s" % (model, sname, tuple(round(v, 4) for v in wp), pos))

    # actions / clips
    clips = spec.get("clips", {})
    actions = {a.name: a for a in bpy.data.actions}
    for name in sorted(actions):
        if name not in clips:
            errors.append("%s: unexpected action %r" % (model, name))
    for cname, (frames, loop) in clips.items():
        act = actions.get(cname)
        if act is None:
            errors.append("%s: missing action %r" % (model, cname))
            continue
        fr = tuple(act.frame_range)
        if abs(fr[0]) > 1e-3 or abs(fr[1] - frames) > 1e-3:
            errors.append("%s: action %s spans %s, expected 0..%d" % (model, cname, fr, frames))
        fcurves = _action_fcurves(act)
        if not fcurves:
            errors.append("%s: action %s has no curves" % (model, cname))
        if loop and fcurves:
            worst = 0.0
            for fc in fcurves:
                worst = max(worst, abs(fc.evaluate(0.0) - fc.evaluate(float(frames))))
            if worst > 1e-4:
                errors.append("%s: loop action %s does not loop (delta %.4f)" % (model, cname, worst))
    return info


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    models = argv or [m for m in SPECS if os.path.exists(os.path.join(MODELS_DIR, m + ".blend"))]
    if not models:
        print("VALIDATE: no model .blend files found in %s" % MODELS_DIR)
        sys.exit(1)
    failed = False
    rows = []
    for model in models:
        if model not in SPECS:
            print("VALIDATE: unknown model %r (not in SPECS)" % model)
            failed = True
            continue
        spec = SPECS[model]
        errors = []
        info = check_model(model, spec, errors)
        if info is not None:
            rows.append((model, info, spec))
        status = "PASS" if not errors else "FAIL"
        print("== %s: %s (tris %s / %d, bones %s / %d, materials %s)" % (
            model, status, info["tris"] if info else "?", spec["max_tris"],
            info["bones"] if info else "?", spec["max_bones"],
            ",".join(sorted(info["materials"])) if info else "?"))
        for e in errors:
            print("   ERROR:", e)
        if errors:
            failed = True
    print("")
    print("%-10s %-10s %-11s %-16s %-6s" % ("MODEL", "TRIS", "BONES", "HEIGHT(spec)", "STATUS"))
    for model, info, spec in rows:
        if spec.get("origin") == "camera":
            hcol = "camera origin (n/a)"
        else:
            hs = info.get("height_spec", 0.0)
            hd = info.get("height_diff", 0.0) * 100.0
            hcol = "%.3f m (%.1f%%)" % (info["height"], hd)
        print("%-10s %4d/%-5d %2d/%-8d %-21s %s" % (
            model, info["tris"], spec["max_tris"], info["bones"], spec["max_bones"],
            hcol, "ok"))
    print("")
    print("VALIDATION", "FAILED" if failed else "PASSED")
    if failed:
        sys.exit(1)


if __name__ == "__main__":
    main()

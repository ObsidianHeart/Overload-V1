"""Shared helpers for the Overload Blender model scripts.

Every model is built from the part tables in ArtSource/art-spec.md:
1 unit = 1 m, Z up, characters face -Y, origin at ground centre.
The helpers here keep materials, bevels, rigging, sockets, export and preview
renders identical across models.

Run a model script with:
    blender --background --factory-startup --python ArtSource/scripts/<model>.py
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector, Matrix, Euler

# --------------------------------------------------------------------------- paths
SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ART_SOURCE = os.path.dirname(SCRIPT_DIR)
PROJECT_ROOT = os.path.dirname(ART_SOURCE)
MODELS_DIR = os.path.join(ART_SOURCE, "models")
PREVIEW_DIR = os.path.join(ART_SOURCE, "previews")
EXPORT_DIR = os.path.join(PROJECT_ROOT, "Assets", "Art", "Models")


def ensure_dirs():
    for path in (MODELS_DIR, PREVIEW_DIR, EXPORT_DIR):
        os.makedirs(path, exist_ok=True)


# --------------------------------------------------------------------------- materials
# Colours and emission strengths from the art spec's Global rules. Unity's
# material table wins for the final URP materials; these values only drive the
# Blender preview.
MATERIALS = {
    "MetalDark":  {"color": (0.169, 0.184, 0.220), "metallic": 0.3, "roughness": 0.65, "emission": None},
    "MetalMid":   {"color": (0.290, 0.318, 0.376), "metallic": 0.3, "roughness": 0.60, "emission": None},
    "Floor":      {"color": (0.118, 0.133, 0.169), "metallic": 0.0, "roughness": 0.85, "emission": None},
    "PlayerShell": {"color": (0.910, 0.929, 0.949), "metallic": 0.0, "roughness": 0.50, "emission": None},
    "EnemyShell": {"color": (0.478, 0.231, 0.200), "metallic": 0.1, "roughness": 0.60, "emission": None},
    "BossShell":  {"color": (0.231, 0.184, 0.271), "metallic": 0.2, "roughness": 0.60, "emission": None},
    "Cyan":       {"color": (0.153, 0.878, 1.000), "metallic": 0.0, "roughness": 0.20, "emission": (0.153, 0.878, 1.000, 3.0)},
    "Orange":     {"color": (1.000, 0.541, 0.118), "metallic": 0.0, "roughness": 0.20, "emission": (1.000, 0.541, 0.118, 3.0)},
    "Green":      {"color": (0.298, 1.000, 0.478), "metallic": 0.0, "roughness": 0.20, "emission": (0.298, 1.000, 0.478, 2.0)},
    "Hazard":     {"color": (0.949, 0.761, 0.188), "metallic": 0.0, "roughness": 0.70, "emission": None},
    "PickupBlue": {"color": (0.239, 0.482, 1.000), "metallic": 0.0, "roughness": 0.30, "emission": (0.239, 0.482, 1.000, 2.5)},
    "PickupYellow": {"color": (1.000, 0.824, 0.239), "metallic": 0.0, "roughness": 0.30, "emission": (1.000, 0.824, 0.239, 2.5)},
    "PickupPurple": {"color": (0.659, 0.333, 1.000), "metallic": 0.0, "roughness": 0.30, "emission": (0.659, 0.333, 1.000, 2.5)},
    "ShieldBubble": {"color": (0.239, 0.482, 1.000), "metallic": 0.0, "roughness": 0.20, "emission": (0.239, 0.482, 1.000, 1.5)},
    "BossCore_Phase2": {"color": (1.000, 0.541, 0.118), "metallic": 0.0, "roughness": 0.20, "emission": (1.000, 0.541, 0.118, 4.0)},
}


def material(name):
    """Return a shared material, creating it once. Raises on unknown names."""
    if name not in MATERIALS:
        raise KeyError("Unknown material %r. Allowed: %s" % (name, ", ".join(sorted(MATERIALS))))
    mat = bpy.data.materials.get(name)
    if mat is not None:
        return mat
    spec = MATERIALS[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.diffuse_color = (*spec["color"], 1.0)
    nodes = mat.node_tree.nodes
    bsdf = nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*spec["color"], 1.0)
    bsdf.inputs["Metallic"].default_value = spec["metallic"]
    bsdf.inputs["Roughness"].default_value = spec["roughness"]
    if spec["emission"]:
        r, g, b, strength = spec["emission"]
        bsdf.inputs["Emission Color"].default_value = (r, g, b, 1.0)
        bsdf.inputs["Emission Strength"].default_value = strength
    return mat


# --------------------------------------------------------------------------- scene
def new_scene(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = name
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.fps = 30
    return scene


def collection(name):
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def _link(obj, col=None):
    target = col or bpy.context.scene.collection
    if obj.name not in target.objects:
        target.objects.link(obj)


def _activate(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def apply_transform(obj):
    _activate(obj)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)


def _finish(obj, mat, bevel, segments=1, flat=True):
    obj.data.materials.append(material(mat))
    apply_transform(obj)
    if bevel and bevel > 0.0:
        mod = obj.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = "ANGLE"
        mod.angle_limit = math.radians(40)
        _activate(obj)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if flat:
        for poly in obj.data.polygons:
            poly.use_smooth = False
    return obj


# --------------------------------------------------------------------------- primitives
def box(name, size, loc=(0, 0, 0), rot=(0, 0, 0), mat="MetalDark", bevel=0.01, segments=1, col=None):
    # primitive_cube_add(size=1.0) creates a 1 m cube, so scale = requested size.
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    obj.scale = (size[0], size[1], size[2])
    _link(obj, col)
    return _finish(obj, mat, bevel, segments)


def cylinder(name, diameter, height, loc=(0, 0, 0), rot=(0, 0, 0), mat="MetalDark", bevel=0.008,
             vertices=12, segments=1, col=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=diameter * 0.5, depth=height,
                                        location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    _link(obj, col)
    return _finish(obj, mat, bevel, segments)


def tapered_cylinder(name, diameter_top, diameter_bottom, height, loc=(0, 0, 0), rot=(0, 0, 0),
                     mat="MetalDark", bevel=0.006, vertices=12, segments=1, col=None):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=diameter_bottom * 0.5,
                                    radius2=diameter_top * 0.5, depth=height, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    _link(obj, col)
    return _finish(obj, mat, bevel, segments)


def sphere(name, diameter, loc=(0, 0, 0), mat="MetalDark", segments=16, rings=8, smooth=False, col=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=diameter * 0.5,
                                         location=loc)
    obj = bpy.context.object
    obj.name = name
    _link(obj, col)
    obj.data.materials.append(material(mat))
    apply_transform(obj)
    for poly in obj.data.polygons:
        poly.use_smooth = smooth
    return obj


def cone(name, diameter_bottom, diameter_top, height, loc=(0, 0, 0), rot=(0, 0, 0), mat="MetalDark",
         bevel=0.006, vertices=12, col=None):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=diameter_bottom * 0.5,
                                    radius2=diameter_top * 0.5, depth=height, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    _link(obj, col)
    return _finish(obj, mat, bevel, 1)


def torus(name, major_diameter, minor_diameter, loc=(0, 0, 0), rot=(0, 0, 0), mat="MetalDark",
          major_segments=16, minor_segments=6, col=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=major_diameter * 0.5,
                                     minor_radius=minor_diameter * 0.5,
                                     major_segments=major_segments, minor_segments=minor_segments,
                                     location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    _link(obj, col)
    obj.data.materials.append(material(mat))
    apply_transform(obj)
    for poly in obj.data.polygons:
        poly.use_smooth = False
    return obj


def _object_from_bmesh(name, bm, mat, loc=(0, 0, 0), col=None, flat=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    _link(obj, col)
    obj.location = loc
    me.materials.append(material(mat))
    for poly in me.polygons:
        poly.use_smooth = not flat
    return obj


def _apply_bevel(obj, width, segments=1):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(40)
    _activate(obj)
    bpy.ops.object.modifier_apply(modifier=mod.name)


def lathe(name, profile, sides=16, loc=(0, 0, 0), y_scale=1.0, mat="PlayerShell", bevel=0.0,
          segments=1, flat=True, col=None):
    """Surface of revolution around Z from (radius, z) points listed bottom to top.

    y_scale squashes the cross-section in Y to give an oval (torso, backpack, pelvis).
    """
    bm = bmesh.new()
    rings = []
    for radius, z in profile:
        ring = []
        for i in range(sides):
            a = 2.0 * math.pi * i / sides
            ring.append(bm.verts.new((radius * math.cos(a), radius * math.sin(a) * y_scale, z)))
        rings.append(ring)
    for lower, upper in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((lower[i], lower[j], upper[j], upper[i]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    obj = _object_from_bmesh(name, bm, mat, loc, col, flat)
    if bevel > 0.0:
        _apply_bevel(obj, bevel, segments)
    return obj


def arc_band(name, center, radius_inner, radius_outer, thickness, angle_start, angle_end,
             steps=12, mat="Cyan", bevel=0.0, segments=1, col=None):
    """Part of an annulus in the XY plane extruded in Z (visor, C jaw, straps).

    Angles in degrees: 0 = forward (-Y), +90 = character's left (+X), 180 = back.
    angle_end > angle_start sweeps counter-clockwise seen from +Z.
    """
    cx, cy, cz = center
    bm = bmesh.new()
    rings = []
    for s in range(steps + 1):
        a = math.radians(angle_start + (angle_end - angle_start) * s / steps)
        dx, dy = math.sin(a), -math.cos(a)
        ring = []
        for r, z in ((radius_inner, -thickness * 0.5), (radius_outer, -thickness * 0.5),
                     (radius_outer, thickness * 0.5), (radius_inner, thickness * 0.5)):
            ring.append(bm.verts.new((cx + dx * r, cy + dy * r, cz + z)))
        rings.append(ring)
    for r0, r1 in zip(rings, rings[1:]):
        for k in range(4):
            k2 = (k + 1) % 4
            bm.faces.new((r0[k], r0[k2], r1[k2], r1[k]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    obj = _object_from_bmesh(name, bm, mat, (0, 0, 0), col, True)
    if bevel > 0.0:
        _apply_bevel(obj, bevel, segments)
    return obj


def ring_band(name, center, radius_inner, radius_outer, thickness, steps=14, mat="Cyan",
              bevel=0.0, segments=1, col=None):
    """Closed annulus (a washer/slot band) in the XY plane extruded in Z."""
    return arc_band(name, center, radius_inner, radius_outer, thickness, 0.0, 360.0,
                    steps=steps, mat=mat, bevel=bevel, segments=segments, col=col)


def ellipsoid(name, size, loc=(0, 0, 0), mat="MetalDark", segments=12, rings=6, col=None):
    """UV sphere scaled to (x, y, z) diameters (rounded hands, joints, pods)."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=0.5, location=loc)
    obj = bpy.context.object
    obj.name = name
    _link(obj, col)
    sx, sy, sz = size
    for v in obj.data.vertices:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz
    obj.data.materials.append(material(mat))
    for poly in obj.data.polygons:
        poly.use_smooth = False
    return obj


def wedge(name, size, loc=(0, 0, 0), rot=(0, 0, 0), mat="MetalDark", bevel=0.01, col=None):
    """Box tapered in X at the top: size = (bottom width, depth, height)."""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    _link(obj, col)
    sx, sy, sz = size
    for v in obj.data.vertices:
        v.co.x *= sx
        v.co.y *= sy
        v.co.z *= sz
        if v.co.z > 0:
            v.co.x *= 0.72
    return _finish(obj, mat, bevel, 1)


def c_jaw(name, width, height, thickness, loc=(0, 0, 0), mat="MetalDark", col=None):
    """C-shaped jaw opening toward -Y. Built from three bevelled blocks."""
    back = box(name + " Back", (thickness, height * 0.55, height), (loc[0], loc[1] + height * 0.35, loc[2]),
               mat=mat, bevel=0.008, col=col)
    top = box(name + " Top", (width, thickness, height * 0.3), (loc[0], loc[1], loc[2] + height * 0.35),
              mat=mat, bevel=0.008, col=col)
    bottom = box(name + " Bottom", (width, thickness, height * 0.3), (loc[0], loc[1], loc[2] - height * 0.35),
                 mat=mat, bevel=0.008, col=col)
    return [back, top, bottom]


# --------------------------------------------------------------------------- rigging
def make_armature(name, bones):
    """bones: list of (name, head, tail, parent_name or None, connect)."""
    arm_data = bpy.data.armatures.new(name)
    arm = bpy.data.objects.new(name, arm_data)
    bpy.context.scene.collection.objects.link(arm)
    _activate(arm)
    bpy.ops.object.mode_set(mode="EDIT")
    created = {}
    for bone_name, head, tail, parent_name, connect in bones:
        eb = arm_data.edit_bones.new(bone_name)
        eb.head = Vector(head)
        eb.tail = Vector(tail)
        if parent_name:
            eb.parent = created[parent_name]
            eb.use_connect = connect
        created[bone_name] = eb
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def assign_vertex_group(obj, bone_name):
    group = obj.vertex_groups.get(bone_name)
    if group is None:
        group = obj.vertex_groups.new(name=bone_name)
    group.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")


def join_meshes(objects, name):
    objects = [o for o in objects if o is not None]
    if not objects:
        raise ValueError("No meshes to join for %s" % name)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    joined = bpy.context.object
    joined.name = name
    joined.data.name = name
    return joined


def bind_rigid(mesh_obj, armature, group_to_bone):
    """Join parts, then bind each vertex to exactly one bone with weight 1."""
    for obj, bone in group_to_bone:
        assign_vertex_group(obj, bone)
    mesh = join_meshes([o for o, _ in group_to_bone], mesh_obj)
    mod = mesh.modifiers.new("Armature", "ARMATURE")
    mod.object = armature
    mesh.parent = armature
    mesh.matrix_parent_inverse = armature.matrix_world.inverted()
    return mesh


def bone_parent(arm, obj, bone_name):
    """Parent obj to a bone while keeping its current world transform as the rest pose."""
    world = obj.matrix_world.copy()
    bone = arm.data.bones[bone_name]
    pb = arm.pose.bones[bone_name]
    parent_matrix = arm.matrix_world @ pb.matrix @ Matrix.Translation((0.0, bone.length, 0.0))
    obj.parent = arm
    obj.parent_type = "BONE"
    obj.parent_bone = bone_name
    obj.matrix_parent_inverse = parent_matrix.inverted()
    obj.matrix_basis = world
    bpy.context.view_layer.update()


def socket(name, loc, parent=None, bone=None):
    """Empty socket at world position loc; optional object or bone parent."""
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_type = "PLAIN_AXES"
    empty.empty_display_size = 0.08
    bpy.context.scene.collection.objects.link(empty)
    empty.location = loc
    bpy.context.view_layer.update()
    if parent is not None:
        if bone:
            bone_parent(parent, empty, bone)
        else:
            empty.parent = parent
            empty.matrix_parent_inverse = parent.matrix_world.inverted()
    return empty


# --------------------------------------------------------------------------- animation
def local_rot(arm, bone_name, rx=0.0, ry=0.0, rz=0.0):
    """Pose quaternion for a rotation given in armature axes (degrees), in bone-local space."""
    pb = arm.pose.bones[bone_name]
    m = pb.bone.matrix_local.to_3x3()
    r = Euler((math.radians(rx), math.radians(ry), math.radians(rz)), "XYZ").to_matrix()
    return (m.inverted() @ r @ m).to_quaternion()


def local_loc(arm, bone_name, offset):
    """Pose-bone location for a translation given in armature axes."""
    pb = arm.pose.bones[bone_name]
    m = pb.bone.matrix_local.to_3x3()
    return m.inverted() @ Vector(offset)


def bake_action(arm, name, frames, pose_fn, bones, root_bone="root"):
    """Bake a clip by sampling pose_fn(frame) -> (rot_dict, root_offset) every frame.

    rot_dict maps bone name -> (rx, ry, rz) in degrees around armature axes.
    Every listed bone is keyed on every frame so each clip fully defines the pose.
    root_bone names the bone that receives root_offset (default "root").
    """
    if arm.animation_data is None:
        arm.animation_data_create()
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data.action = act
    try:
        act.use_frame_range = True
        act.frame_start = 0
        act.frame_end = frames
    except (AttributeError, TypeError):
        pass
    prev = {}
    for f in range(frames + 1):
        rots, root_off = pose_fn(f)
        for bone in bones:
            rx, ry, rz = rots.get(bone, (0.0, 0.0, 0.0))
            pb = arm.pose.bones[bone]
            pb.rotation_mode = "QUATERNION"
            q = local_rot(arm, bone, rx, ry, rz)
            if bone in prev and prev[bone].dot(q) < 0.0:
                q.negate()
            prev[bone] = q.copy()
            pb.rotation_quaternion = q
            pb.keyframe_insert("rotation_quaternion", frame=f)
        pb = arm.pose.bones[root_bone]
        pb.location = local_loc(arm, root_bone, root_off)
        pb.keyframe_insert("location", frame=f)
    print("BAKED_ACTION", name, frames)
    return act


def reset_pose(arm):
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)


# --------------------------------------------------------------------------- export / validate
def model_stats(mesh_objects, armature=None):
    tris = 0
    verts = 0
    for obj in mesh_objects:
        me = obj.data
        me.calc_loop_triangles()
        tris += len(me.loop_triangles)
        verts += len(me.vertices)
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    for obj in mesh_objects:
        for corner in obj.bound_box:
            p = obj.matrix_world @ Vector(corner)
            mins.x = min(mins.x, p.x); mins.y = min(mins.y, p.y); mins.z = min(mins.z, p.z)
            maxs.x = max(maxs.x, p.x); maxs.y = max(maxs.y, p.y); maxs.z = max(maxs.z, p.z)
    size = maxs - mins
    return {
        "triangles": tris,
        "vertices": verts,
        "boundsMin": tuple(round(v, 4) for v in mins),
        "boundsMax": tuple(round(v, 4) for v in maxs),
        "size": tuple(round(v, 4) for v in size),
        "height": round(size.z, 4),
        "bones": len(armature.data.bones) if armature else 0,
        "materials": sorted({m.name for o in mesh_objects for m in o.data.materials if m}),
    }


def triangulate(mesh_obj):
    me = mesh_obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(me)
    bm.free()
    me.update()


def weighted_normals(mesh_obj):
    mod = mesh_obj.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
    mod.keep_sharp = True
    _activate(mesh_obj)
    bpy.ops.object.modifier_apply(modifier=mod.name)


def export_fbx(name, objects, path=None):
    ensure_dirs()
    path = path or os.path.join(EXPORT_DIR, name + ".fbx")
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    if objects:
        bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"ARMATURE", "MESH", "EMPTY"},
        bake_anim=True,
        bake_anim_use_all_actions=True,
        add_leaf_bones=False,
    )
    print("EXPORTED", path)
    return path


def save_blend(name, path=None):
    ensure_dirs()
    path = path or os.path.join(MODELS_DIR, name + ".blend")
    bpy.ops.wm.save_as_mainfile(filepath=path)
    print("SAVED", path)
    return path


# --------------------------------------------------------------------------- preview render
def _look_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def setup_studio():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.world = bpy.data.worlds.new("Studio")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.012, 0.015, 0.020, 1.0)
    bg.inputs[1].default_value = 1.0

    # ground
    bpy.ops.mesh.primitive_plane_add(size=24, location=(0, 0, -0.005))
    ground = bpy.context.object
    ground.name = "Preview Ground"
    ground.data.materials.append(material("Floor"))

    def area(name, loc, energy, size, color=(1, 1, 1)):
        light_data = bpy.data.lights.new(name, "AREA")
        light_data.energy = energy
        light_data.shape = "DISK"
        light_data.size = size
        light_data.color = color
        light = bpy.data.objects.new(name, light_data)
        bpy.context.scene.collection.objects.link(light)
        light.location = loc
        _look_at(light, (0, 0, 1.0))
        return light

    area("Key", (3.2, -4.2, 5.0), 700, 4.0)
    area("Fill", (-4.0, -2.0, 2.6), 240, 3.0, (0.55, 0.75, 1.0))
    area("Rim", (0.0, 4.0, 4.2), 420, 3.0, (0.4, 0.9, 1.0))

    cam_data = bpy.data.cameras.new("Preview Camera")
    cam = bpy.data.objects.new("Preview Camera", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    scene.camera = cam
    cam_data.sensor_fit = "VERTICAL"
    return cam


def _set_vertical_fov(cam, fov_deg):
    """Match Unity, where Camera.fieldOfView is the vertical field of view."""
    cam.data.sensor_fit = "VERTICAL"
    cam.data.angle = math.radians(fov_deg)


def render_view(cam, name, view, target, size, out_dir, fov_deg=None, distance=None):
    """Render one preview.

    Ortho sheets: front, back, side (character's right side), top.
    Perspective: three_quarter (auto framed), game (45 deg FOV, 55 deg pitch,
    10 m away), fp (80 deg FOV, eye height 1.45 m, 10 m away).
    """
    scene = bpy.context.scene
    center = Vector(target)
    size = Vector(size)
    aspect = float(scene.render.resolution_x) / float(scene.render.resolution_y)

    if view in ("front", "back", "side", "top"):
        cam.data.type = "ORTHO"
        cam.data.sensor_fit = "AUTO"
        if view in ("front", "back"):
            width, height = size.x, size.z
        elif view == "side":
            width, height = size.y, size.z
        else:
            width, height = size.x, size.y
        # ortho_scale spans the larger image dimension (width for 16:9).
        cam.data.ortho_scale = max(width, height * aspect) * 1.12
        dist = max(size) * 4.0 + 2.0
        if view == "front":
            cam.location = Vector((center.x, center.y - dist, center.z))
        elif view == "back":
            cam.location = Vector((center.x, center.y + dist, center.z))
        elif view == "side":
            # Character's right side (-X) so forward (-Y) points screen-right.
            cam.location = Vector((center.x - dist, center.y, center.z))
        else:
            cam.location = Vector((center.x, center.y, center.z + dist))
        _look_at(cam, center)
        if view == "top":
            cam.rotation_euler = (0.0, 0.0, 0.0)
    else:
        cam.data.type = "PERSP"
        if view == "three_quarter":
            _set_vertical_fov(cam, fov_deg or 45.0)
            vfov = math.radians(fov_deg or 45.0)
            hfov = 2.0 * math.atan(math.tan(vfov * 0.5) * aspect)
            radius = size.length * 0.5
            dist = (distance or (radius / math.sin(min(vfov, hfov) * 0.5) * 1.12))
            direction = Vector((-0.62, -0.72, 0.42)).normalized()
            cam.location = center + direction * dist
            _look_at(cam, center)
        elif view == "game":
            # Third-person arena camera: 45 deg vertical FOV, 55 deg pitch.
            _set_vertical_fov(cam, fov_deg or 45.0)
            d = distance or 10.0
            pitch = math.radians(55.0)
            cam.location = center + Vector((0.0, -math.cos(pitch), math.sin(pitch))) * d
            _look_at(cam, center)
        elif view == "fp":
            # First-person eye height 1.45 m, world camera 80 deg vertical FOV.
            _set_vertical_fov(cam, fov_deg or 80.0)
            d = distance or 10.0
            cam.location = Vector((center.x, center.y - d, 1.45))
            _look_at(cam, center)
        else:
            raise ValueError("Unknown preview view: %r" % (view,))

    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, "%s_%s.png" % (name, view))
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("PREVIEW", path)
    return path


def render_set(model_name, center, size, out_dir=None, views=("front", "side", "back", "top",
                                                             "three_quarter", "game", "fp")):
    ensure_dirs()
    out_dir = out_dir or os.path.join(PREVIEW_DIR, model_name)
    cam = bpy.context.scene.camera
    if cam is None:
        cam = setup_studio()
    for view in views:
        render_view(cam, model_name, view, center, size, out_dir)
    # 320x180 readability checks for the game and first-person views
    bpy.context.scene.render.resolution_x = 320
    bpy.context.scene.render.resolution_y = 180
    for view in ("game", "fp"):
        if view in views:
            render_view(cam, model_name + "_320", view, center, size, out_dir)
    bpy.context.scene.render.resolution_x = 1280
    bpy.context.scene.render.resolution_y = 720
    return out_dir

"""Export test: a 1 m arrow.

The arrow points -Y in Blender (character forward), so it should point +Z in
Unity. Total length is exactly 1.0 m from tail to tip. This checks scale,
facing and material names before any character work.

Run:
    blender --background --factory-startup --python ArtSource/scripts/test_arrow.py
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import common as C  # noqa: E402


def build():
    C.new_scene("TestArrow")
    parts = []

    # Tail at y=+0.50, tip at y=-0.50. Shaft runs most of the length.
    parts.append(C.cylinder("Shaft", 0.04, 0.85, loc=(0.0, 0.075, 0.0),
                            rot=(math.radians(90), 0.0, 0.0),
                            mat="MetalMid", vertices=10, bevel=0.0))
    # Head cone: base at y=-0.35, tip at y=-0.50.
    parts.append(C.cone("Head", 0.13, 0.0, 0.15, loc=(0.0, -0.425, 0.0),
                        rot=(math.radians(90), 0.0, 0.0),
                        mat="MetalDark", vertices=10, bevel=0.0))
    # Collar between shaft and head.
    parts.append(C.cylinder("Collar", 0.07, 0.03, loc=(0.0, -0.335, 0.0),
                            rot=(math.radians(90), 0.0, 0.0),
                            mat="MetalDark", vertices=10, bevel=0.0))
    # Two fins at the tail, in the XZ plane.
    for side in (-1, 1):
        parts.append(C.box("Fin %s" % ("L" if side < 0 else "R"),
                           (0.006, 0.17, 0.07),
                           (side * 0.035, 0.395, 0.0),
                           mat="Orange", bevel=0.0))

    # Facing markers for the Unity import test.
    tip = C.socket("Tip", (0.0, -0.5, 0.0))
    tail = C.socket("Tail", (0.0, 0.5, 0.0))
    up = C.socket("Up", (0.0, 0.0, 0.5))

    stats = C.model_stats(parts)
    print("STATS", stats)
    print("ARROW_LENGTH", round(stats["size"][1], 4), "m along Y (Blender forward)")

    C.save_blend("TestArrow")
    C.export_fbx("TestArrow", parts + [tip, tail, up])

    # The arrow's axis sits at z=0, so lift it above the preview ground.
    for obj in parts + [tip, tail, up]:
        obj.location.z += 0.08

    C.setup_studio()
    C.render_set("TestArrow", (0.0, 0.0, 0.0), Vector((0.3, 1.0, 0.3)),
                 views=("front", "side", "top", "three_quarter"))
    print("ARROW_OK")


if __name__ == "__main__":
    build()

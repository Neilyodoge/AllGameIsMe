"""Inspect a Wayfinder USD file in background Blender without changing it."""

import json
import sys
from pathlib import Path

import bpy
from mathutils import Vector

arguments = sys.argv[sys.argv.index("--") + 1:]
source = Path(arguments[0]).resolve()
name_filter = arguments[1] if len(arguments) > 1 else ""
full_output = Path(arguments[2]).resolve() if len(arguments) > 2 else None
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.usd_import(filepath=str(source))
filtered_meshes = [obj for obj in bpy.data.objects if obj.type == "MESH" and name_filter in obj.name]
corners = [obj.matrix_world @ Vector(corner) for obj in filtered_meshes for corner in obj.bound_box]
report = {
    "source": str(source),
    "frames": [bpy.context.scene.frame_start, bpy.context.scene.frame_end],
    "objects": {kind: sum(obj.type == kind for obj in bpy.data.objects) for kind in {obj.type for obj in bpy.data.objects}},
    "filtered_mesh_count": len(filtered_meshes),
    "filtered_bounds": [[min(v[axis] for v in corners) for axis in range(3)],
                        [max(v[axis] for v in corners) for axis in range(3)]] if corners else None,
    "actions": [{"name": action.name, "range": list(action.frame_range)} for action in bpy.data.actions],
    "armatures": [{"name": obj.name, "action": obj.animation_data.action.name if obj.animation_data and obj.animation_data.action else None,
                   "bones": len(obj.data.bones)} for obj in bpy.data.objects if obj.type == "ARMATURE"],
    "meshes": [{"name": obj.name, "vertices": len(obj.data.vertices), "polygons": len(obj.data.polygons),
                "bounds": [[min((obj.matrix_world @ Vector(corner))[axis] for corner in obj.bound_box) for axis in range(3)],
                           [max((obj.matrix_world @ Vector(corner))[axis] for corner in obj.bound_box) for axis in range(3)]],
                "materials": [m.name if m else None for m in obj.data.materials]}
               for obj in bpy.data.objects if obj.type == "MESH" and name_filter in obj.name][:12],
}
print("WAYFINDER_INSPECT " + json.dumps(report, ensure_ascii=False), flush=True)
if full_output:
    full_output.parent.mkdir(parents=True, exist_ok=True)
    full_output.write_text(json.dumps({"source": str(source), "meters_per_unit": 0.01,
                                       "meshes": [{"name": obj.name,
                                                   "bounds": [[min((obj.matrix_world @ Vector(corner))[axis] for corner in obj.bound_box) for axis in range(3)],
                                                              [max((obj.matrix_world @ Vector(corner))[axis] for corner in obj.bound_box) for axis in range(3)]]}
                                                  for obj in filtered_meshes]}, indent=2), encoding="utf-8")

"""Diagnose one USD animation through Blender FBX export."""

from pathlib import Path
import sys

import bpy

source = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
destination = Path(sys.argv[sys.argv.index("--") + 2]).resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.usd_import(filepath=str(source))
for obj in bpy.data.objects:
    if obj.type == "ARMATURE":
        action = obj.animation_data.action if obj.animation_data else None
        print("ARMATURE", obj.name, "bones", len(obj.data.bones), "action", action.name if action else None,
              "slot", str(obj.animation_data.action_slot) if obj.animation_data else None,
              "range", tuple(action.frame_range) if action else None, flush=True)
print("ACTIONS", [action.name for action in bpy.data.actions], flush=True)
bpy.ops.export_scene.fbx(filepath=str(destination), use_selection=False, add_leaf_bones=False,
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_step=1, bake_anim_simplify_factor=0, path_mode="AUTO")
data = destination.read_bytes()
print("FBX", len(data), "AnimationStack", data.count(b"AnimationStack"),
      "AnimationCurve", data.count(b"AnimationCurve"), flush=True)

"""Convert a selected Wayfinder ActorX PSA action to an animation FBX in Blender."""

from __future__ import annotations

import math
import sys
from pathlib import Path

import bpy


args = sys.argv[sys.argv.index("--") + 1 :]
psa = Path(args[0]).resolve()
target = Path(args[1]).resolve()
rig_fbx = Path(args[2]).resolve()
addon_root = Path(args[3]).resolve()
library = Path(args[4]).resolve()
sys.path[:0] = [str(addon_root), str(library)]

import io_scene_psk_psa  # noqa: E402


bpy.ops.wm.read_factory_settings(use_empty=True)
io_scene_psk_psa.register()
bpy.ops.import_scene.fbx(filepath=str(rig_fbx), use_anim=False)
armatures = [obj for obj in bpy.data.objects if obj.type == "ARMATURE"]
if len(armatures) != 1:
    raise RuntimeError(f"Expected one source skeleton, found {len(armatures)}")
armature = armatures[0]
bpy.ops.object.select_all(action="DESELECT")
armature.select_set(True)
bpy.context.view_layer.objects.active = armature
if bpy.ops.psa.import_all(filepath=str(psa)) != {"FINISHED"}:
    raise RuntimeError(f"Could not import {psa}")
actions = list(bpy.data.actions)
if len(actions) != 1:
    raise RuntimeError(f"Expected one PSA action, found {[action.name for action in actions]}")
action = actions[0]
armature.animation_data_create()
armature.animation_data.action = action
# The original USD FBX keeps this transform above Bone_X_Root. Unity animation
# bindings include its name, so retain the same parent path in the PSA fallback.
armature.name = "Male_Med_Base_Skeleton"
root = bpy.data.objects.new("WayfinderAnimationRoot", None)
bpy.context.collection.objects.link(root)
armature.parent = root
bpy.context.scene.frame_start = math.floor(action.frame_range[0])
bpy.context.scene.frame_end = math.ceil(action.frame_range[1])
target.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
armature.select_set(True)
bpy.context.view_layer.objects.active = armature
bpy.ops.export_scene.fbx(
    filepath=str(target),
    use_selection=True,
    object_types={"ARMATURE", "EMPTY"},
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_actions=False,
    bake_anim_use_nla_strips=False,
    bake_anim_step=1,
    bake_anim_simplify_factor=0,
)
if b"AnimationStack" not in target.read_bytes():
    raise RuntimeError("FBX has no animation stack")
print(f"WAYFINDER_PSA {psa.name} -> {target.name}; bones={len(armature.data.bones)} "
      f"frames={bpy.context.scene.frame_end - bpy.context.scene.frame_start + 1}", flush=True)

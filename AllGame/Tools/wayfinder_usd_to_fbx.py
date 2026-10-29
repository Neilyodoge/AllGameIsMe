"""Blender background converter for selected Wayfinder USD exports.

Usage: blender -b --python Tools/wayfinder_usd_to_fbx.py -- <source> <target> <meshes|animations|map> [limit]
"""

from __future__ import annotations

import json
import sys
import traceback
from pathlib import Path

import bpy


arguments = sys.argv[sys.argv.index("--") + 1:]
source = Path(arguments[0]).resolve()
target = Path(arguments[1]).resolve()
mode = arguments[2]
is_animation = mode in {"animations", "animation_list"}
list_file = Path(arguments[3]).resolve() if mode in {"list", "animation_list"} else None
limit_index = 4 if list_file else 3
limit = int(arguments[limit_index]) if len(arguments) > limit_index else 0


def selected(path: Path) -> bool:
    text = path.as_posix()
    if mode == "meshes":
        return "/Wayfinders/" in text and "/Base/Mesh/" in text
    if mode == "animations":
        return "/Characters/" in text and "/Animations/" in text
    if mode == "map":
        return "/Maps/World/Highlands/Overland/" in text and (
            path.stem.startswith("Highlands_OL01_")
            or path.stem in {"Highlands_Landscape_01", "Highlands_Lighting_01"}
        )
    if mode == "foliage":
        return "/Maps/World/Highlands/Overland/" in text and path.stem == "Highlands_Foliage"
    raise ValueError(f"Unknown mode: {mode}")


if list_file:
    files = [source / line.strip() for line in list_file.read_text(encoding="utf-8").splitlines() if line.strip()]
    if not all(path.is_file() and path.resolve().is_relative_to(source) for path in files):
        raise ValueError("Mesh prototype list contains a missing file or an external path")
else:
    files = [path for path in sorted(source.rglob("*.usda")) if selected(path)]
if limit:
    files = files[:limit]
result = []
for number, path in enumerate(files, 1):
    relative = path.relative_to(source)
    output = (target / relative).with_suffix(".fbx")
    output.parent.mkdir(parents=True, exist_ok=True)
    try:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.usd_import(filepath=str(path))
        counts = {}
        for obj in bpy.data.objects:
            counts[obj.type] = counts.get(obj.type, 0) + 1
        if not bpy.data.objects:
            raise ValueError("USD imported no objects")
        bpy.ops.export_scene.fbx(
            filepath=str(output),
            use_selection=False,
            add_leaf_bones=False,
            bake_anim=is_animation,
            bake_anim_use_all_actions=is_animation,
            bake_anim_use_nla_strips=False,
            bake_anim_step=1,
            bake_anim_simplify_factor=0,
            path_mode="COPY",
            embed_textures=not is_animation,
        )
        if is_animation and b"AnimationStack" not in output.read_bytes():
            raise ValueError("FBX has no animation stack")
        result.append({"source": str(relative), "fbx": str(output.relative_to(target)),
                       "objects": counts, "actions": len(bpy.data.actions), "ok": True})
        print(f"{number}/{len(files)} OK {relative} {counts}", flush=True)
    except Exception as error:
        result.append({"source": str(relative), "ok": False, "error": str(error)})
        print(f"{number}/{len(files)} FAILED {relative}: {error}", flush=True)
        traceback.print_exc()

target.mkdir(parents=True, exist_ok=True)
report_name = f"{mode}_{list_file.stem}_conversion_report.json" if list_file else f"{mode}_conversion_report.json"
(target / report_name).write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(f"Converted {sum(row['ok'] for row in result)}/{len(result)} {mode} files")

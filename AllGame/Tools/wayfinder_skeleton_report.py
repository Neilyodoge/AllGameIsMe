"""Compare exported character mesh and motion skeleton joint paths."""

from pathlib import Path
import re

base = Path("RecoveredArt/Wayfinder/ConvertedUSD/Characters/Atlas/Content/Characters/Wayfinders")
for character, mesh_name, idle_name in (
    ("Niss", "Niss_Base01", "Niss_NC_Idle"),
    ("Wingrave", "Wingrave_Base", "Cr_NC_Idle"),
):
    mesh = base / character / "Base" / "Mesh" / f"{mesh_name}.usda"
    animation = base / character / "Animations" / f"{idle_name}.usda"
    if not animation.exists():
        print(f"{character}: idle missing {animation}")
        continue
    paths = []
    for path in (mesh, animation):
        source = path.read_text(encoding="utf-8")
        match = re.search(r"uniform token\[\] joints = \[(.*?)\]", source, re.S)
        paths.append(set(re.findall(r'"([^"]+)"', match.group(1))))
    mesh_paths, animation_paths = paths
    print(f"{character}: mesh={len(mesh_paths)} animation={len(animation_paths)} matching={len(mesh_paths & animation_paths)}")
    print("  mesh only:", sorted(mesh_paths - animation_paths)[:15])
    print("  animation only:", sorted(animation_paths - mesh_paths)[:15])

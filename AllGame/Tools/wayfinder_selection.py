"""Prepare the requested two-character / one-map Wayfinder conversion lists."""

from __future__ import annotations

import csv
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
MANIFEST = ROOT / "RecoveredArt/Wayfinder/Raw/wayfinder_source_manifest.csv"
INDEX = ROOT / "RecoveredArt/Wayfinder/Index"

with MANIFEST.open(encoding="utf-8", newline="") as file:
    paths = {row["pak_path"] for row in csv.DictReader(file)}

animation_prefixes = (
    "Atlas/Content/Characters/Wayfinders/Niss/Animations/",
    "Atlas/Content/Characters/Wayfinders/Wingrave/Animations/",
    "Atlas/Content/Characters/Player_Male/Animations/",
    "Atlas/Content/Characters/PlayerCore/Animations/",
)
animations = sorted(
    path for path in paths
    if path.endswith(".uasset") and path.startswith(animation_prefixes)
)

mesh_names = (
    "Niss/Base/Mesh/Niss_Base01",
    "Niss/Base/Mesh/Niss_Base01_Gear",
    "Niss/Base/Mesh/Niss_Base01_Head",
    "Niss/Base/Mesh/Niss_Base01_Helm",
    "Niss/Base/Mesh/Niss_Base01_Belt",
    "Niss/Base/Mesh/Niss_Base01_Pants",
    "Wingrave/Base/Mesh/Wingrave_Base",
    "Wingrave/Base/Mesh/Wingrave_Base_Gear01",
    "Wingrave/Base/Mesh/Wingrave_Base_Gloves01",
    "Wingrave/Base/Mesh/Wingrave_Base_Helm01",
    "Wingrave/Base/Mesh/Wingrave_Base_Shoulders01",
)
meshes = []
for name in mesh_names:
    path = "Atlas/Content/Characters/Wayfinders/" + name + ".uasset"
    if path not in paths:
        raise FileNotFoundError(path)
    meshes.append(path)

world_dir = "Atlas/Content/Maps/World/Highlands/Overland/"
map_names = (
    "Highlands_OL01_Art",
    "Highlands_OL01_Design",
    "Highlands_OL01_Encounters",
    "Highlands_OL01_Events",
    "Highlands_OL01_Interior",
    "Highlands_OL01_Quests",
    "Highlands_Landscape_01",
    "Highlands_Lighting_01",
    "Highlands_Foliage",
    "Highlands_Collision/Highlands_OL01_Collision",
)
maps = []
for name in map_names:
    path = world_dir + name + ".umap"
    if path not in paths:
        raise FileNotFoundError(path)
    maps.append(path)

INDEX.mkdir(parents=True, exist_ok=True)
for name, selected in (("character_meshes.txt", meshes), ("animations.txt", animations), ("highlands_ol01.txt", maps)):
    (INDEX / name).write_text("\n".join(selected) + "\n", encoding="utf-8")
    print(f"{name}: {len(selected)} packages")

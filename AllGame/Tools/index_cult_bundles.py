"""Index CAB names for only the selected home and Darkwood boss room bundles."""

from __future__ import annotations

import gc
import json
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from cult_catalog import BUNDLES, Catalog
import original_typetree  # registers local UnityPy path
import UnityPy

PROJECT = Path(__file__).resolve().parent.parent
REPORT = PROJECT / "Assets/_CultOfTheLambStudy/Documentation/Source/bundle_index.json"
TARGETS = [
    "Assets/Scenes/Base Biome 1.unity",
    "Assets/Scenes/Dungeon1.unity",
    "Assets/_Rooms/Boss Room Dungeon 1_1.prefab",
    "Assets/_Rooms/BossRoomAssets/Boss Room Dungeon 1_1 Assets.prefab",
    "Assets/Resources_moved/Prefabs/Units/PlayerPrefab.prefab",
]


def main():
    catalog = Catalog()
    targets = {path: catalog.resolve(path) for path in TARGETS}
    names = sorted({bundle for entry in targets.values() for bundle in entry["bundles"]})
    mapping = {}
    for index, name in enumerate(names, 1):
        environment = UnityPy.load(str(BUNDLES / name))
        for container in environment.files.values():
            for cab in container.files:
                if cab.upper().startswith("CAB-"):
                    mapping[cab.split(".")[0].lower()] = name
        del environment
        if index % 25 == 0:
            gc.collect()
            print(f"Indexed {index}/{len(names)} selected bundles", flush=True)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps({"targets": targets, "cabToBundle": mapping},
                                 ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Indexed {len(names)} bundles, {len(mapping)} CAB names -> {REPORT}")


if __name__ == "__main__":
    main()

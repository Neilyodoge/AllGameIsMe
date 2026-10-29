"""Selectively restore the original Lamb and Darkwood humanoid Spine data."""

from __future__ import annotations

import hashlib
import json
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from cult_catalog import BUNDLES, Catalog
import original_typetree  # registers the local UnityPy dependency
import UnityPy

PROJECT = Path(__file__).resolve().parent.parent
OUTPUT = PROJECT / "Assets/_CultOfTheLambStudy/Art/Spine"
REPORT = PROJECT / "Assets/_CultOfTheLambStudy/Documentation/Source/spine_manifest.json"
GROUPS = {
    "Player": (
        "Assets/Art/Spine/Player/Player.asset",
        "Assets/Art/Spine/Player/player-main_Atlas.asset",
        "Assets/Art/Spine/Player/player-main.skel.bytes",
        "Assets/Art/Spine/Player/player-main.png",
    ),
    "HumanEnemy": (
        "Assets/Art/Spine/Enemies/Human Enemies/Human Enemy.asset",
        "Assets/Art/Spine/Enemies/Human Enemies/Human_Atlas.asset",
        "Assets/Art/Spine/Enemies/Human Enemies/Human.skel.bytes",
        "Assets/Art/Spine/Enemies/Human Enemies/Human.png",
    ),
    "ForestWormBoss": (
        "Assets/Art/Spine/Enemies/ForestWormBoss/ForestWormBoss.asset",
        "Assets/Art/Spine/Enemies/ForestWormBoss/ForestWormBoss_Atlas.asset",
        "Assets/Art/Spine/Enemies/ForestWormBoss/ForestWormBoss.skel.bytes",
        "Assets/Art/Spine/Enemies/ForestWormBoss/ForestWormBoss.png",
    ),
}


def read_asset(catalog: Catalog, path: str):
    location = catalog.resolve(path)
    bundle_path = BUNDLES / location["main_bundle"]
    environment = UnityPy.load(str(bundle_path))
    container = next(obj.read_typetree()["m_Container"] for obj in environment.objects
                     if obj.type.name == "AssetBundle")
    ids = [item[1]["asset"]["m_PathID"] for item in container if item[0] == path]
    if len(ids) != 1:
        raise ValueError(f"Expected one original object for {path}, got {ids}")
    reader = next(obj for obj in environment.objects if obj.path_id == ids[0])
    return location, environment, reader


def write_bytes(group: str, name: str, payload: bytes, source: dict, path_id: int):
    target = OUTPUT / group / name
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_bytes(payload)
    return {
        "source": source["asset"], "bundle": source["main_bundle"],
        "pathId": str(path_id), "output": target.relative_to(PROJECT).as_posix(),
        "bytes": len(payload), "sha256": hashlib.sha256(payload).hexdigest(),
    }


def main():
    catalog = Catalog()
    results = {}
    for group, (data_path, atlas_path, skel_path, image_path) in GROUPS.items():
        records = []
        data_location, _, data_reader = read_asset(catalog, data_path)
        data = data_reader.read_typetree()
        records.append({"source": data_path, "bundle": data_location["main_bundle"],
                        "pathId": str(data_reader.path_id), "type": "SkeletonDataAsset"})
        atlas_location, atlas_environment, atlas_reader = read_asset(catalog, atlas_path)
        atlas = atlas_reader.read_typetree()
        pointer = atlas["atlasFile"]
        if pointer["m_FileID"] != 0:
            raise ValueError(f"External Spine atlas text needs explicit resolution: {atlas_path}")
        text_reader = next(obj for obj in atlas_environment.objects
                           if obj.path_id == pointer["m_PathID"])
        atlas_text = text_reader.read().m_Script
        records.append(write_bytes(group, Path(atlas_path).stem + ".atlas.txt",
                                   atlas_text.encode("utf-8", "surrogateescape"),
                                   atlas_location, text_reader.path_id))
        skel_location, _, skel_reader = read_asset(catalog, skel_path)
        skel = skel_reader.read().m_Script
        records.append(write_bytes(group, Path(skel_path).name,
                                   skel.encode("utf-8", "surrogateescape"),
                                   skel_location, skel_reader.path_id))
        image_location, _, image_reader = read_asset(catalog, image_path)
        target = OUTPUT / group / Path(image_path).name
        target.parent.mkdir(parents=True, exist_ok=True)
        image_reader.read().image.save(target)
        payload = target.read_bytes()
        records.append({"source": image_path, "bundle": image_location["main_bundle"],
                        "pathId": str(image_reader.path_id),
                        "output": target.relative_to(PROJECT).as_posix(),
                        "bytes": len(payload), "sha256": hashlib.sha256(payload).hexdigest()})
        results[group] = {
            "scale": data.get("scale"),
            "animationMixes": len(data.get("fromAnimation", [])),
            "skeletonVersionHint": "3.8.99",
            "assets": records,
        }
        print(group, [(item["source"], item.get("bytes")) for item in records])
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding="utf-8")
    print("Manifest:", REPORT)


if __name__ == "__main__":
    main()

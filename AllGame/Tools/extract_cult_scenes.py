"""Extract the selected Cult of the Lamb home and Darkwood boss-room source.

Keep every source transform, but mark its effective active state. Only referenced
sprites and meshes are decoded. This is an import format, not a claim that the
original shaders, particles, scripts, or procedural room generation are restored.
"""

from __future__ import annotations

from collections import Counter, defaultdict
import gc
import json
from pathlib import Path
import re
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import original_typetree  # registers local UnityPy
import UnityPy
from PIL import Image

from cult_catalog import BUNDLES, Catalog, DATA

PROJECT = Path(__file__).resolve().parent.parent
ROOT = PROJECT / "Assets/_CultOfTheLambStudy"
SOURCE = ROOT / "Documentation/Source"
ART = ROOT / "Art/OriginalScenes"
CAB_RE = re.compile(r"CAB-[0-9a-f]+", re.I)
TARGETS = (
    ("家园", "Assets/Scenes/Base Biome 1.unity", "Room", 82730),
    ("家园入口", "Assets/Scenes/Base Biome 1.unity", "Door Room", 99929),
    ("家园神殿扩展", "Assets/Scenes/Base Biome 1.unity", "DLC Shrine Room", 87276),
    ("黑暗森林首领房资源", "Assets/_Rooms/BossRoomAssets/Boss Room Dungeon 1_1 Assets.prefab",
     "Boss Room Dungeon 1_1 Assets", None),
    ("黑暗森林首领房", "Assets/_Rooms/Boss Room Dungeon 1_1.prefab",
     "Boss Room Dungeon 1_1", None),
)


def ref_key(reader, ref):
    if not ref or not ref.get("m_PathID"):
        return ""
    file_id, path_id = ref["m_FileID"], ref["m_PathID"]
    if file_id == 0:
        cab = reader.assets_file.name.lower()
    else:
        path = reader.assets_file.externals[file_id - 1].path
        cab = path.replace("\\", "/").split("/")[-1].lower()
    return f"{cab}_{path_id}"


def vector(v, fields):
    return [float(v[k]) for k in fields]


def collect(label, path, root_name, root_id, catalog):
    resolved = catalog.resolve(path)
    env = UnityPy.load(str(BUNDLES / resolved["main_bundle"]))
    objects = env.objects
    gos = {o.path_id: o.read_typetree() for o in objects if o.type.name == "GameObject"}
    transforms = {o.path_id: o.read_typetree() for o in objects if o.type.name == "Transform"}
    if root_id is None:
        matches = [p for p, t in transforms.items()
                   if gos.get(t["m_GameObject"]["m_PathID"], {}).get("m_Name") == root_name]
        if len(matches) != 1:
            raise ValueError(f"{path}: expected one {root_name}, found {len(matches)}")
        root_id = matches[0]
    if root_id not in transforms:
        raise ValueError(f"{path}: source root {root_id} missing")

    nodes, by_go = [], {}
    stack = [(root_id, "", True)]
    while stack:
        pid, parent, inherited_active = stack.pop()
        t = transforms.get(pid)
        if not t:
            continue
        go_id = t["m_GameObject"]["m_PathID"]
        g = gos.get(go_id)
        if not g:
            continue
        active = inherited_active and bool(g.get("m_IsActive", True))
        node = {
            "id": str(pid), "gameObjectId": str(go_id), "parent": parent,
            "name": g["m_Name"], "selfActive": bool(g.get("m_IsActive", True)),
            "active": active, "layer": g.get("m_Layer", 0),
            "position": vector(t["m_LocalPosition"], "xyz"),
            "rotation": vector(t["m_LocalRotation"], "xyzw"),
            "scale": vector(t["m_LocalScale"], "xyz"),
        }
        nodes.append(node)
        by_go[go_id] = node
        stack.extend((child["m_PathID"], str(pid), active)
                     for child in reversed(t.get("m_Children", [])))

    refs = defaultdict(lambda: {"kind": "", "source": []})
    counts = Counter()
    for obj in objects:
        typ = obj.type.name
        if typ not in ("SpriteRenderer", "MeshRenderer", "MeshFilter", "BoxCollider2D",
                       "CircleCollider2D", "PolygonCollider2D", "Camera", "Light"):
            continue
        data = obj.read_typetree()
        node = by_go.get(data.get("m_GameObject", {}).get("m_PathID"))
        if node is None:
            continue
        counts[typ] += 1
        if typ == "SpriteRenderer":
            key = ref_key(obj, data.get("m_Sprite"))
            node["sprite"] = {
                "key": key, "enabled": data.get("m_Enabled", True),
                "color": vector(data["m_Color"], "rgba"),
                "flipX": data.get("m_FlipX", False), "flipY": data.get("m_FlipY", False),
                "sortingLayerId": data.get("m_SortingLayerID", 0) & 0xffffffff,
                "sortingOrder": data.get("m_SortingOrder", 0),
                "drawMode": data.get("m_DrawMode", 0),
                "size": vector(data.get("m_Size", {"x": 1, "y": 1}), "xy"),
                "material": ref_key(obj, (data.get("m_Materials") or [{}])[0]),
                "shadowCastingMode": data.get("m_CastShadows", 0),
                "receiveShadows": bool(data.get("m_ReceiveShadows", False)),
            }
            if key:
                refs[key]["kind"] = "Sprite"
                refs[key]["source"].append(f"{path}/SpriteRenderer/{obj.path_id}")
        elif typ == "MeshFilter":
            key = ref_key(obj, data.get("m_Mesh"))
            node["mesh"] = key
            if key and not key.startswith("unity default resources_"):
                refs[key]["kind"] = "Mesh"
                refs[key]["source"].append(f"{path}/MeshFilter/{obj.path_id}")
        elif typ == "MeshRenderer":
            node["meshRenderer"] = {
                "enabled": data.get("m_Enabled", True),
                "materials": [ref_key(obj, p) for p in data.get("m_Materials", [])],
                "sortingLayerId": data.get("m_SortingLayerID", 0) & 0xffffffff,
                "sortingOrder": data.get("m_SortingOrder", 0),
                "shadowCastingMode": data.get("m_CastShadows", 0),
                "receiveShadows": bool(data.get("m_ReceiveShadows", False)),
            }
        elif typ.endswith("Collider2D"):
            shape = {"type": typ, "enabled": data.get("m_Enabled", True),
                     "isTrigger": data.get("m_IsTrigger", False)}
            for source_name, output_name in (("m_Offset", "offset"), ("m_Size", "size")):
                if source_name in data:
                    shape[output_name] = vector(data[source_name], "xy")
            if "m_Radius" in data:
                shape["radius"] = data["m_Radius"]
            node.setdefault("colliders", []).append(shape)
        elif typ == "Camera":
            node["camera"] = {
                "enabled": data.get("m_Enabled", True),
                "orthographic": data.get("orthographic", False),
                "orthographicSize": data.get("orthographic size", 5),
                "fieldOfView": data.get("field of view", 60),
                "clearFlags": data.get("m_ClearFlags", 1),
                "background": vector(data.get("m_BackGroundColor", {"r": 0, "g": 0, "b": 0, "a": 1}), "rgba"),
            }
        elif typ == "Light":
            node["light"] = {"enabled": data.get("m_Enabled", True),
                             "type": data.get("m_Type", 0),
                             "color": vector(data["m_Color"], "rgba"),
                             "intensity": data.get("m_Intensity", 1),
                             "range": data.get("m_Range", 10)}
    result = {"label": label, "sourceAsset": path, "bundle": resolved["main_bundle"],
              "rootTransform": str(root_id), "nodes": nodes,
              "stats": {"allNodes": len(nodes), "activeNodes": sum(n["active"] for n in nodes),
                        "components": dict(counts)}}
    return result, dict(refs)


def export_assets(all_refs, index):
    grouped = defaultdict(list)
    missing = []
    for key, record in all_refs.items():
        cab, path_id = key.rsplit("_", 1)
        base_cab = CAB_RE.search(cab)
        bundle = index["cabToBundle"].get(base_cab.group(0).lower()) if base_cab else None
        if bundle:
            grouped[bundle].append((key, int(path_id), record))
        else:
            missing.append({"key": key, "reason": "CAB missing from selected bundle index"})
    exported = {}
    for number, (bundle, group) in enumerate(grouped.items(), 1):
        env = UnityPy.load(str(BUNDLES / bundle))
        objs = {}
        for obj in env.objects:
            objs[(obj.assets_file.name.lower(), obj.path_id)] = obj
        loaded = {bundle}
        for key, path_id, record in group:
            cab = key.rsplit("_", 1)[0]
            obj = objs.get((cab, path_id))
            if obj is None:
                missing.append({"key": key, "bundle": bundle, "reason": "pathID missing"})
                continue
            try:
                asset = obj.read()
                if record["kind"] == "Sprite":
                    tree = obj.read_typetree()
                    for attempt in range(8):
                        try:
                            image = asset.image
                            break
                        except FileNotFoundError as exc:
                            dependent = CAB_RE.search(str(exc))
                            extra = index["cabToBundle"].get(dependent.group(0).lower()) if dependent else None
                            if not extra or extra in loaded:
                                raise
                            env.load_file(str(BUNDLES / extra))
                            loaded.add(extra)
                    else:
                        raise ValueError("Sprite texture dependency chain exceeded 8 bundles")
                    if image is None:
                        raise ValueError("Sprite image unavailable")
                    width, height = round(tree["m_Rect"]["width"]), round(tree["m_Rect"]["height"])
                    if image.size != (width, height):
                        full = Image.new("RGBA", (width, height))
                        offset = tree["m_RD"]["textureRectOffset"]
                        left, bottom = round(offset["x"]), round(offset["y"])
                        full.paste(image, (left, height - image.height - bottom))
                        image = full
                    output = ART / "Sprites" / f"{key}.png"
                    output.parent.mkdir(parents=True, exist_ok=True)
                    image.save(output)
                    metadata = {"pixelsPerUnit": tree["m_PixelsToUnits"],
                                "pivot": vector(tree["m_Pivot"], "xy"),
                                "border": vector(tree["m_Border"], "xyzw"),
                                "rect": [width, height]}
                elif record["kind"] == "Mesh":
                    geometry = asset.export("obj")
                    if not geometry:
                        raise ValueError("Mesh export empty")
                    output = ART / "Meshes" / f"{key}.obj"
                    output.parent.mkdir(parents=True, exist_ok=True)
                    output.write_text(geometry, encoding="utf-8")
                    metadata = {"subMeshes": len(asset.m_SubMeshes)}
                else:
                    continue
                exported[key] = {"kind": record["kind"], "name": asset.m_Name,
                                 "bundle": bundle, "pathId": str(path_id),
                                 "output": output.relative_to(PROJECT).as_posix(),
                                 "source": record["source"], **metadata}
            except Exception as exc:
                missing.append({"key": key, "bundle": bundle, "reason": str(exc)[:300]})
        del env
        if number % 10 == 0:
            gc.collect()
            print(f"Decoded {number}/{len(grouped)} source bundles", flush=True)
    return exported, missing


def main():
    catalog = Catalog()
    index = json.loads((SOURCE / "bundle_index.json").read_text(encoding="utf-8"))
    tag_env = UnityPy.load(str(DATA / "globalgamemanagers"))
    layers = next(o.read_typetree()["m_SortingLayers"] for o in tag_env.objects
                  if o.type.name == "TagManager")
    all_refs = defaultdict(lambda: {"kind": "", "source": []})
    for label, path, root_name, root_id in TARGETS:
        result, refs = collect(label, path, root_name, root_id, catalog)
        output = SOURCE / f"{label}_hierarchy.json"
        output.write_text(json.dumps(result, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
        for key, record in refs.items():
            all_refs[key]["kind"] = record["kind"]
            all_refs[key]["source"].extend(record["source"])
        print(f"{label}: {result['stats']['activeNodes']} active / {result['stats']['allNodes']} nodes, "
              f"{len(refs)} referenced art assets", flush=True)
    exported, missing = export_assets(all_refs, index)
    report = {"sortingLayers": layers, "assets": exported,
              "assetList": [{"key": key, **asset} for key, asset in exported.items()],
              "missing": missing,
              "totals": {"references": len(all_refs), "exported": len(exported), "missing": len(missing)}}
    (SOURCE / "scene_art_manifest.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(report["totals"])


if __name__ == "__main__":
    main()

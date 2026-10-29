"""Extract Duckov's first playable guide level and its companion scene.

The existing source-scene extractor handles the shared Unity serialization.
This wrapper gives Duckov its own asset namespace and also records TerrainData.
"""

from __future__ import annotations

import importlib.util
import json
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SOURCE = Path(r"D:\game\steam\steamapps\common\Escape from Duckov\Duckov_Data")
ASSET_ROOT = Path("Assets/_DuckovStudy")
MANIFEST_DIR = ROOT / ASSET_ROOT / "OriginalScenes/Manifests"
SCENES = ((23, "Assets/Scenes/Level_Guide/Level_Guide_1.unity"),
          (25, "Assets/Scenes/Level_Guide/Level_Guide_Main.unity"))

spec = importlib.util.spec_from_file_location(
    "original_scene_extractor", ROOT / "Tools/extract_original_scenes.py")
module = importlib.util.module_from_spec(spec)
assert spec.loader is not None
spec.loader.exec_module(module)
module.ASSET_ROOT = ASSET_ROOT


class DuckovExtractor(module.Extractor):
    def renderer(self, component, mesh_pointer) -> dict:
        if component.type.name == "SkinnedMeshRenderer":
            return {"skinned": True}
        return super().renderer(component, mesh_pointer)


def terrain_data(extractor: module.Extractor, scene_index: int) -> list[dict]:
    env = module.UnityPy.load(str(SOURCE / f"level{scene_index}"))
    result: list[dict] = []
    for obj in list(env.objects):
        if obj.type.name != "Terrain":
            continue
        terrain = obj.read()
        source = terrain.m_TerrainData.read()
        heights = source.m_Heightmap
        terrain_path = (ASSET_ROOT / "OriginalScenes/SourceData/Terrains" /
                        f"{source.object_reader.assets_file.name}_{source.object_reader.path_id}.heights")
        destination = ROOT / terrain_path
        destination.parent.mkdir(parents=True, exist_ok=True)
        destination.write_bytes(struct.pack(f"<{len(heights.m_Heights)}H",
                                            *heights.m_Heights))
        layers = []
        for pointer in source.m_SplatDatabase.m_TerrainLayers:
            layer = pointer.read()
            layers.append({
                "name": layer.m_Name,
                "source": layer.object_reader.assets_file.name,
                "pathId": str(layer.object_reader.path_id),
                "diffuse": extractor.save_texture(layer.m_DiffuseTexture),
                "normal": extractor.save_texture(layer.m_NormalMapTexture),
                "mask": extractor.save_texture(layer.m_MaskMapTexture),
                "tileSize": [float(layer.m_TileSize.x), float(layer.m_TileSize.y)],
                "tileOffset": [float(layer.m_TileOffset.x), float(layer.m_TileOffset.y)],
                "metallic": float(layer.m_Metallic),
                "smoothness": float(layer.m_Smoothness),
            })
        result.append({
            "gameObject": int(terrain.m_GameObject.path_id),
            "name": source.m_Name,
            "source": source.object_reader.assets_file.name,
            "pathId": str(source.object_reader.path_id),
            "resolution": int(heights.m_Resolution),
            "size": [(heights.m_Resolution - 1) * float(heights.m_Scale.x),
                     float(heights.m_Scale.y),
                     (heights.m_Resolution - 1) * float(heights.m_Scale.z)],
            "heights": terrain_path.as_posix(),
            "alphaTextures": [extractor.save_texture(pointer)
                              for pointer in source.m_SplatDatabase.m_AlphaTextures],
            "layers": layers,
            "drawHeightmap": bool(terrain.m_DrawHeightmap),
            "enabled": bool(terrain.m_Enabled),
            "material": extractor.save_material(terrain.m_MaterialTemplate),
        })
    return result


def main() -> None:
    if not SOURCE.is_dir():
        raise FileNotFoundError(SOURCE)
    MANIFEST_DIR.mkdir(parents=True, exist_ok=True)
    extractor = DuckovExtractor(ROOT)
    index = []
    for scene_index, source_path in SCENES:
        scene = extractor.scene(SOURCE, scene_index, source_path)
        # This scope contains only environment art; keep the source hierarchy
        # but omit character skins and their mesh/material references.
        for node in scene["nodes"]:
            if node.get("renderer", {}).get("skinned"):
                node.pop("renderer")
                node.pop("hasRenderer", None)
        scene["terrains"] = terrain_data(extractor, scene_index)
        scene["stats"]["renderers"] = sum("renderer" in node for node in scene["nodes"])
        path = MANIFEST_DIR / f"level{scene_index}.json"
        path.write_text(json.dumps(scene, ensure_ascii=False, separators=(",", ":")),
                        encoding="utf-8")
        index.append({"index": scene_index, "name": scene["name"],
                      "source": source_path,
                      "manifest": path.relative_to(ROOT).as_posix(),
                      **scene["stats"]})
        print(f"level{scene_index}: {scene['stats']}; terrains={len(scene['terrains'])}",
              flush=True)
    for material in extractor.materials.values():
        if material["shaderName"].startswith("SodaCraft/SodaLit"):
            colors = {entry["property"]: entry["value"]
                      for entry in material["colorProperties"]}
            material["baseColor"] = colors.get("_Tint", material["baseColor"])
            floats = {entry["property"]: entry["value"]
                      for entry in material["floatProperties"]}
            material["cutoff"] = floats.get("_AlphaCutoff", material["cutoff"])
    catalog = {"version": 1, "scenes": index,
               "meshes": list(extractor.meshes.values()),
               "textures": list(extractor.textures.values()),
               "textureArrays": list(extractor.texture_arrays.values()),
               "lightmaps": list(extractor.lightmaps.values()),
               "materials": list(extractor.materials.values()),
               "failures": extractor.failures, "skipped": extractor.skipped}
    (MANIFEST_DIR / "catalog.json").write_text(
        json.dumps(catalog, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"catalog: {len(index)} scenes, {len(extractor.meshes)} meshes, "
          f"{len(extractor.textures)} textures, {len(extractor.materials)} materials, "
          f"{len(extractor.failures)} failures", flush=True)
    if extractor.failures:
        raise RuntimeError("Duckov source extraction has failures; inspect catalog.json")


if __name__ == "__main__":
    main()

"""Bake OL01 landscape color from the game's weightmaps and material textures.

The selected UMap stores 36 landscape components and their weightmap channels.
The original material instance supplies the diffuse texture and tiling for each
layer. This reconstructs base color only; the original shader remains distinct.
"""

from __future__ import annotations

import argparse
import json
import re
from pathlib import Path

import numpy as np
from PIL import Image


PROJECT = Path(__file__).resolve().parent.parent
WEIGHTS_ROOT = PROJECT / "Temp/WayfinderTools/LandscapeInspect"
WEIGHTS = WEIGHTS_ROOT / "landscape_weights.json"
MATERIAL_LOG = PROJECT / "Logs/wayfinder_terrain_material_inspect.log"
TEXTURES_ROOT = PROJECT / "RecoveredArt/Wayfinder/ConvertedUSD/TerrainLayers"
OUTPUT = PROJECT / "Assets/_WayfinderStudy/Art/TerrainBaked"


def srgb_to_linear(color: np.ndarray) -> np.ndarray:
    color = color.astype(np.float32) / 255.0
    return np.where(color <= 0.04045, color / 12.92, ((color + 0.055) / 1.055) ** 2.4)


def linear_to_srgb(color: np.ndarray) -> np.ndarray:
    color = np.clip(color, 0.0, 1.0)
    color = np.where(color <= 0.0031308, color * 12.92, 1.055 * color ** (1.0 / 2.4) - 0.055)
    return np.round(color * 255.0).astype(np.uint8)


def source_parameters() -> tuple[dict[int, Path], dict[int, float]]:
    text = MATERIAL_LOG.read_text(encoding="utf-8")
    albedo: dict[int, Path] = {}
    tiling: dict[int, float] = {}
    for number, path in re.findall(r"ITEM (\d+)\.BaseGround_Albedo: Texture2D'([^']+)'", text):
        package = path.rsplit(".", 1)[0]
        albedo[int(number)] = TEXTURES_ROOT / (package + ".png")
    for number, value in re.findall(r"ITEM (\d+)\.Tilling: ([0-9.]+)", text):
        tiling[int(number)] = float(value)
    if not albedo or any(not path.is_file() for path in albedo.values()):
        missing = [str(path) for path in albedo.values() if not path.is_file()]
        raise FileNotFoundError("Missing source albedo: " + ", ".join(missing))
    return albedo, tiling


def layer_index(name: str) -> int | None:
    match = re.search(r"/(BaseGround|Layer\d+)(?:_Snow)?_LayerInfo\.", name)
    if match is None:
        return None
    value = match.group(1)
    return 0 if value == "BaseGround" else int(value[5:])


def sample_tiled(texture: np.ndarray, x: np.ndarray, y: np.ndarray, tiling: float) -> np.ndarray:
    height, width = texture.shape[:2]
    u = np.mod(x * tiling, 1.0) * width
    v = np.mod(y * tiling, 1.0) * height
    x0 = np.floor(u).astype(np.int32) % width
    y0 = np.floor(v).astype(np.int32) % height
    x1 = (x0 + 1) % width
    y1 = (y0 + 1) % height
    dx = (u - np.floor(u))[..., None]
    dy = (v - np.floor(v))[..., None]
    upper = texture[y0, x0] * (1.0 - dx) + texture[y0, x1] * dx
    lower = texture[y1, x0] * (1.0 - dx) + texture[y1, x1] * dx
    return upper * (1.0 - dy) + lower * dy


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--resolution", type=int, default=1024)
    parser.add_argument("--limit", type=int, default=0)
    args = parser.parse_args()
    if args.resolution < 256 or args.resolution > 2048:
        raise ValueError("resolution must be between 256 and 2048")

    components = json.loads(WEIGHTS.read_text(encoding="utf-8"))
    albedo, tiling = source_parameters()
    OUTPUT.mkdir(parents=True, exist_ok=True)
    source_cache: dict[int, np.ndarray] = {}
    weight_cache: dict[str, np.ndarray] = {}
    dimension = args.resolution
    grid = (np.arange(dimension, dtype=np.float32) + 0.5) * 254.0 / dimension
    rows: list[dict[str, object]] = []
    for component in components[: args.limit or None]:
        name = component["name"]
        x = grid[None, :] + float(component["sectionX"])
        y = grid[:, None] + float(component["sectionY"])
        result = np.zeros((dimension, dimension, 3), dtype=np.float32)
        total = np.zeros((dimension, dimension), dtype=np.float32)
        used_layers: list[int] = []
        for layer in component["layers"]:
            index = layer_index(layer["name"])
            if index is None or index not in albedo:
                continue
            texture_name = component["textures"][layer["textureIndex"]].rsplit(".", 1)[-1]
            if texture_name not in weight_cache:
                image = WEIGHTS_ROOT / (
                    "Atlas/Content/Maps/World/Highlands/Overland/Highlands_Landscape_01/"
                    "PersistentLevel/Landscape1/" + texture_name + ".png"
                )
                weight_cache[texture_name] = np.asarray(Image.open(image).convert("RGBA"))
            channel = weight_cache[texture_name][:, :, layer["channel"]]
            if not np.any(channel):
                continue
            mask = np.asarray(
                Image.fromarray(channel).resize((dimension, dimension), Image.Resampling.BILINEAR),
                dtype=np.float32,
            ) / 255.0
            if index not in source_cache:
                source_cache[index] = srgb_to_linear(np.asarray(Image.open(albedo[index]).convert("RGB")))
            result += sample_tiled(source_cache[index], x, y, tiling.get(index, 0.15)) * mask[..., None]
            total += mask
            used_layers.append(index)
        if not used_layers:
            raise ValueError(name + " has no usable original layers")
        empty = total < 0.001
        total[empty] = 1.0
        if np.any(empty):
            if 0 not in source_cache:
                source_cache[0] = srgb_to_linear(np.asarray(Image.open(albedo[0]).convert("RGB")))
            fallback = sample_tiled(source_cache[0], x, y, tiling.get(0, 0.15))
            result[empty] = fallback[empty]
        color = linear_to_srgb(result / total[..., None])
        # PIL's top row is Unity texture V=1; the source's first row is UV V=0.
        output = OUTPUT / (name + ".png")
        Image.fromarray(np.flipud(color), "RGB").save(output, compress_level=4)
        rows.append({"component": name, "layers": sorted(set(used_layers)), "file": str(output)})
        print(f"{len(rows)}/{len(components)} {name}: {len(used_layers)} source layers")

    report = {
        "sourceMap": "Highlands_Landscape_01.umap",
        "sourceMaterial": "MI_Highland_Terrain_01",
        "resolution": dimension,
        "components": rows,
        "note": "Base color reconstructed from original diffuse layers and weightmaps; shader, normals and lighting remain incomplete.",
    }
    (OUTPUT / "terrain_bake_report.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8"
    )


if __name__ == "__main__":
    main()

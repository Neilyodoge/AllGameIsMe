"""Keep original foliage instances that overlap Highlands OL01 terrain tiles.

Output positions are original USD centimetres in a compact float32 binary file.
Each record is position XYZ, orientation WXYZ, and scale XYZ. The manifest
retains the original prototype path and source point-instancer name.
"""

from __future__ import annotations

import json
from pathlib import Path
import re
import struct


root = Path("RecoveredArt/Wayfinder/ConvertedUSD/Maps").resolve()
overland = root / "Atlas/Content/Maps/World/Highlands/Overland"
index = Path("RecoveredArt/Wayfinder/Index")
tiles = json.loads((index / "highlands_ol01_terrain_tiles.json").read_text(encoding="utf-8"))["meshes"]
margin_m = 25.0
rectangles = [(t["bounds"][0][0] - margin_m, t["bounds"][1][0] + margin_m,
               t["bounds"][0][1] - margin_m, t["bounds"][1][1] + margin_m)
              for t in tiles]


def within_tiles(x_cm: float, y_cm: float) -> bool:
    x, y = x_cm / 100.0, y_cm / 100.0
    return any(left <= x <= right and bottom <= y <= top
               for left, right, bottom, top in rectangles)


def tuples(segment: str, declaration: str, width: int) -> list[tuple[float, ...]]:
    match = re.search(re.escape(declaration) + r"\s*=\s*\[(.*?)\]", segment, re.S)
    if not match:
        return []
    result = []
    for value in re.findall(r"\(([^()]*)\)", match.group(1)):
        parts = tuple(float(piece.strip()) for piece in value.split(","))
        if len(parts) != width:
            raise ValueError(f"Expected {width} values in {declaration}: {value[:100]}")
        result.append(parts)
    return result


groups = []
total_input = total_kept = 0
binary_path = index / "highlands_ol01_foliage.bytes"
manifest_path = index / "highlands_ol01_foliage.json"
prototypes_path = index / "highlands_ol01_foliage_prototypes.txt"
with binary_path.open("wb") as output:
    for source in (overland / "Highlands_Landscape_01.usda", overland / "Highlands_Foliage.usda"):
        content = source.read_text(encoding="utf-8")
        markers = list(re.finditer(r'\bdef PointInstancer "([^"]+)"', content))
        for number, marker in enumerate(markers):
            end = markers[number + 1].start() if number + 1 < len(markers) else len(content)
            segment = content[marker.start():end]
            positions = tuples(segment, "point3f[] positions", 3)
            orientations = tuples(segment, "quath[] orientations", 4)
            scales = tuples(segment, "float3[] scales", 3)
            if not positions:
                continue
            if len(positions) != len(orientations) or len(positions) != len(scales):
                raise ValueError(f"Mismatched instance arrays: {source.name}/{marker.group(1)}")
            reference = re.search(r"@([^@]+\.usda)@", segment)
            if not reference:
                raise ValueError(f"No mesh prototype: {source.name}/{marker.group(1)}")
            prototype = (source.parent / reference.group(1)).resolve()
            if not prototype.is_file() or not prototype.is_relative_to(root):
                raise FileNotFoundError(f"Missing mesh prototype: {prototype}")
            offset = total_kept
            selected = [(position, orientation, scale)
                        for position, orientation, scale in zip(positions, orientations, scales)
                        if within_tiles(position[0], position[1])]
            selected.sort(key=lambda item: (int(item[0][0] // 10000), int(item[0][1] // 10000)))
            for position, orientation, scale in selected:
                output.write(struct.pack("<10f", *position, *orientation, *scale))
                total_kept += 1
            total_input += len(positions)
            if total_kept > offset:
                groups.append({"source": str(source.relative_to(root)).replace("\\", "/"),
                               "instancer": marker.group(1),
                               "prototype": str(prototype.relative_to(root)).replace("\\", "/"),
                               "offset": offset, "count": total_kept - offset,
                               "source_count": len(positions)})

prototypes = sorted({row["prototype"] for row in groups})
prototypes_path.write_text("\n".join(prototypes) + "\n", encoding="utf-8")
manifest = {"source_units": "centimetres", "margin_m": margin_m,
            "terrain_tiles": len(tiles), "input_instances": total_input,
            "kept_instances": total_kept, "groups": groups,
            "binary": binary_path.name, "prototypes": len(prototypes)}
manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
print(f"OL01 foliage: {total_kept}/{total_input} instances, {len(groups)} groups, {len(prototypes)} mesh prototypes")

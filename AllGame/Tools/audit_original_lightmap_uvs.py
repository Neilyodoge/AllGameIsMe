"""Audit original static-batch UV2 against serialized renderer atlas rectangles."""
import argparse
import json
import struct
import sys
from collections import defaultdict
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "Temp/PythonDeps"))
import numpy as np


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=Path.cwd())
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    root = args.project / "Assets/_BlackveilStudy/OriginalScenes"
    groups = defaultdict(list)
    for scene in sorted((root / "Manifests").glob("level*.json")):
        for node in json.loads(scene.read_text(encoding="utf-8"))["nodes"]:
            record = node.get("renderer", {})
            if record.get("staticFirst", -1) >= 0 and record.get("lightmapIndex", -1) >= 0:
                groups[record["mesh"]].append((scene.stem, node["name"], record))
    report = {"staticMeshes": 0, "sourceFiles": len(groups), "maxRoundTripError": 0.0,
              "outsideAtlasRect": 0, "examples": []}
    for path, records in groups.items():
        binary = path.replace("/Art/OriginalScenes/Meshes/", "/OriginalScenes/SourceData/Meshes/").replace(".obj", ".meshbin")
        raw = (args.project / binary).read_bytes()
        magic, count, submeshes, flags = struct.unpack_from("<4sIII", raw)
        if magic != b"BVM1" or not flags & 4:
            raise ValueError(f"Source UV2 unavailable: {binary}")
        offset = 16 + count * 12
        for flag, components in ((1, 3), (2, 2), (4, 2), (8, 4), (16, 4)):
            if flags & flag:
                if flag == 4:
                    uv2 = np.frombuffer(raw, dtype="<f4", count=count * 2, offset=offset).reshape(count, 2)
                offset += count * components * 4
        triangles = []
        for sub in range(submeshes):
            size = struct.unpack_from("<I", raw, offset)[0]
            offset += 4
            triangles.append(np.frombuffer(raw, dtype="<u4", count=size, offset=offset))
            offset += size * 4
        for scene, name, record in records:
            ids = np.concatenate(triangles[record["staticFirst"]:record["staticFirst"] + record["staticCount"]])
            atlas = uv2[ids]
            if not len(atlas):
                continue
            st = np.array(record["lightmapOffset"], dtype=np.float32)
            if np.any(np.abs(st[:2]) < 1e-8):
                raise ValueError(f"Zero lightmap scale: {scene} {name}")
            local = (atlas - st[2:]) / st[:2]
            restored = local * st[:2] + st[2:]
            report["staticMeshes"] += 1
            report["maxRoundTripError"] = max(report["maxRoundTripError"], float(np.max(np.abs(restored - atlas))))
            if local.min() < -0.03 or local.max() > 1.03:
                report["outsideAtlasRect"] += 1
            if len(report["examples"]) < 10:
                report["examples"].append({"scene": scene, "name": name,
                    "atlasMin": atlas.min(0).tolist(), "atlasMax": atlas.max(0).tolist(),
                    "sourceLightmapST": st.tolist(), "localMin": local.min(0).tolist(),
                    "localMax": local.max(0).tolist()})
    rendered = json.dumps(report, indent=2)
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(rendered, encoding="utf-8")
    print(rendered)


if __name__ == "__main__":
    main()

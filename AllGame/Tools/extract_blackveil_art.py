"""Export visual assets from a local Raiders of Blackveil Unity build.

Requires UnityPy (`python -m pip install UnityPy`). Exports are kept outside
Unity's Assets folder so the editor does not import thousands of study files.
"""

from __future__ import annotations

import argparse
import csv
import json
import re
import sys
import time
from collections import Counter
from pathlib import Path

import UnityPy


KINDS = {"Texture2D": "Textures", "Sprite": "Sprites", "Mesh": "Meshes"}
BAD_CHARS = re.compile(r'[<>:"/\\|?*\x00-\x1f]')


def safe_name(name: str) -> str:
    cleaned = BAD_CHARS.sub("_", name).strip(" .")
    return (cleaned or "unnamed")[:120]


def source_files(data_dir: Path) -> list[Path]:
    return sorted(
        p
        for p in data_dir.iterdir()
        if p.name.endswith(".assets") or re.fullmatch(r"level\d+", p.name)
    )


def export_one(obj, destination: Path) -> dict[str, object]:
    kind = obj.type.name
    name = obj.peek_name() or f"unnamed_{obj.path_id}"
    extension = ".obj" if kind == "Mesh" else ".png"
    target = destination / KINDS[kind] / safe_name(obj.assets_file.name) / (
        f"{safe_name(name)}__{obj.path_id}{extension}"
    )
    target.parent.mkdir(parents=True, exist_ok=True)
    row: dict[str, object] = {
        "source": obj.assets_file.name,
        "type": kind,
        "path_id": obj.path_id,
        "name": name,
        "output": str(target.relative_to(destination)),
    }
    if target.is_file() and target.stat().st_size:
        row["status"] = "existing"
        return row

    data = obj.read()
    if kind == "Mesh":
        mesh_text = data.export("obj")
        if not isinstance(mesh_text, str) or not mesh_text:
            row["status"] = "skipped_empty"
            row["output"] = ""
            return row
        target.write_text(mesh_text, encoding="utf-8")
    else:
        if data.m_Width <= 0 or data.m_Height <= 0:
            row["status"] = "skipped_empty"
            row["output"] = ""
            return row
        try:
            image = data.image
        except (ValueError, KeyError):
            if kind != "Texture2D" or int(data.m_TextureFormat) != 9:
                raise
            # Unity TextureFormat.R16: save the first mip as a 16-bit PNG.
            import numpy as np
            from PIL import Image

            expected = data.m_Width * data.m_Height * 2
            pixels = np.frombuffer(data.get_image_data()[:expected], dtype="<u2")
            if pixels.size != data.m_Width * data.m_Height:
                raise ValueError("R16 pixel buffer has an unexpected size")
            image = Image.fromarray(pixels.reshape(data.m_Height, data.m_Width))
            image = image.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
        if image is None:
            raise ValueError("image decoder returned no image")
        image.save(target, "PNG")
        row["width"], row["height"] = image.size
    row["status"] = "exported"
    row["bytes"] = target.stat().st_size
    return row


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--data", type=Path, required=True, help="Path to RoB_Data")
    parser.add_argument("--output", type=Path, required=True, help="Export folder outside Assets")
    parser.add_argument("--limit", type=int, default=0, help="Limit per type for a smoke test")
    args = parser.parse_args()
    data_dir = args.data.resolve()
    output = args.output.resolve()
    if not data_dir.is_dir():
        parser.error(f"not a directory: {data_dir}")
    output.mkdir(parents=True, exist_ok=True)

    counts: Counter[str] = Counter()
    skipped: Counter[str] = Counter()
    failures: list[dict[str, object]] = []
    start = time.monotonic()
    manifest = output / "manifest.csv"
    fields = ["source", "type", "path_id", "name", "output", "status", "width", "height", "bytes", "error"]
    with manifest.open("w", newline="", encoding="utf-8-sig") as handle:
        writer = csv.DictWriter(handle, fieldnames=fields)
        writer.writeheader()
        for index, path in enumerate(source_files(data_dir), start=1):
            try:
                env = UnityPy.load(str(path))
                for obj in env.objects:
                    kind = obj.type.name
                    if kind not in KINDS:
                        continue
                    if args.limit and counts[kind] >= args.limit:
                        continue
                    try:
                        row = export_one(obj, output)
                        if row["status"] == "skipped_empty":
                            skipped[kind] += 1
                        else:
                            counts[kind] += 1
                    except Exception as exc:
                        row = {
                            "source": path.name,
                            "type": kind,
                            "path_id": obj.path_id,
                            "name": obj.peek_name(),
                            "status": "failed",
                            "error": str(exc)[:500],
                        }
                        failures.append(row)
                    writer.writerow(row)
                handle.flush()
                print(f"[{index}] {path.name}: {dict(counts)}", flush=True)
            except Exception as exc:
                failures.append({"source": path.name, "error": str(exc)[:500]})
                print(f"[{index}] {path.name}: ERROR {exc}", file=sys.stderr, flush=True)

    summary = {
        "source": str(data_dir),
        "output": str(output),
        "counts": dict(counts),
        "skipped_empty": dict(skipped),
        "failure_count": len(failures),
        "failures": failures,
        "elapsed_seconds": round(time.monotonic() - start, 1),
    }
    (output / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({k: v for k, v in summary.items() if k != "failures"}, ensure_ascii=False), flush=True)
    return 0 if not failures else 2


if __name__ == "__main__":
    raise SystemExit(main())

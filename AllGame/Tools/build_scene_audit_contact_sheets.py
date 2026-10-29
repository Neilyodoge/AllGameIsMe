"""Build compact contact sheets from AuditOriginalSceneViews output."""

import argparse
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageStat


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--audit", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()

    scenes = json.loads((args.audit / "report.json").read_text(encoding="utf-8"))["scenes"]
    if len(scenes) != 73 or any(scene["error"] for scene in scenes):
        raise ValueError("The 73-scene audit is incomplete")
    groups: dict[str, list[dict]] = {}
    for scene in scenes:
        name = scene["scene"]
        group = next((prefix for prefix in ("MF", "HO", "GL", "GB")
                      if name.startswith(prefix + "_")), "Other")
        groups.setdefault(group, []).append(scene)

    args.output.mkdir(parents=True, exist_ok=True)
    width, image_height, label_height, columns = 360, 203, 30, 4
    for group, entries in groups.items():
        rows = (len(entries) + columns - 1) // columns
        sheet = Image.new("RGB", (width * columns, rows * (image_height + label_height)),
                          (25, 28, 32))
        draw = ImageDraw.Draw(sheet)
        for position, entry in enumerate(entries):
            filename = f"level{entry['index']:02}_{entry['scene']}.png"
            image_path = args.audit / filename
            with Image.open(image_path) as original:
                if entry["index"] != 0 and max(ImageStat.Stat(original).stddev) < 1:
                    raise ValueError(f"Flat or graphics-disabled scene capture: {filename}")
                preview = original.convert("RGB").resize((width, image_height),
                                                              Image.Resampling.LANCZOS)
            x = position % columns * width
            y = position // columns * (image_height + label_height)
            sheet.paste(preview, (x, y))
            draw.text((x + 7, y + image_height + 7),
                      f"{entry['index']:02} {entry['scene']}", fill=(235, 238, 242))
        sheet.save(args.output / f"contact_{group}.png")
        print(f"{group}: {len(entries)} scenes")


if __name__ == "__main__":
    main()

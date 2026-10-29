"""Restore the game's own Simplified Chinese NotoSansSC font for study UI."""
from __future__ import annotations

import hashlib
import json
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import original_typetree
import UnityPy
from cult_catalog import BUNDLES, Catalog

PROJECT = Path(__file__).resolve().parent.parent
SOURCE = "Assets/Resources_moved/Fonts/LocalisedFonts/Chinese(Simplified)/NotoSansSC-Regular.otf"
DEST = PROJECT / "Assets/_CultOfTheLambStudy/Art/Fonts/NotoSansSC-Regular.otf"
MANIFEST = PROJECT / "Assets/_CultOfTheLambStudy/Documentation/Source/font_manifest.json"


def main():
    location = Catalog().resolve(SOURCE)
    env = UnityPy.load(str(BUNDLES / location["main_bundle"]))
    matches = [(obj, obj.read_typetree()) for obj in env.objects if obj.type.name == "Font"]
    reader, font = next((obj, tree) for obj, tree in matches
                        if tree["m_Name"] == "NotoSansSC-Regular")
    payload = bytes(font["m_FontData"])
    if payload[:4] != b"OTTO":
        raise ValueError("Source font is not an OpenType font")
    DEST.parent.mkdir(parents=True, exist_ok=True)
    DEST.write_bytes(payload)
    record = {"source": SOURCE, "bundle": location["main_bundle"],
              "pathId": str(reader.path_id), "output": DEST.relative_to(PROJECT).as_posix(),
              "bytes": len(payload), "sha256": hashlib.sha256(payload).hexdigest()}
    MANIFEST.write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
    print(record)


if __name__ == "__main__":
    main()

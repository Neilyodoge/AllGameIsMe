"""Stage the selected Wayfinder FBX, textures and provenance for Unity Editor.

Files are hard-linked on the same volume to avoid another multi-gigabyte copy.
Unity treats them as normal local assets; removing RecoveredArt does not remove
the Unity path. Run this after USD-to-FBX conversion has finished.
"""

from __future__ import annotations

import json
import os
import filecmp
from pathlib import Path
import shutil


project = Path(__file__).resolve().parent.parent
fbx = project / "RecoveredArt/Wayfinder/ConvertedFBX"
usd = project / "RecoveredArt/Wayfinder/ConvertedUSD"
index = project / "RecoveredArt/Wayfinder/Index"
assets = project / "Assets/_WayfinderStudy"
art = assets / "Art"
stage = project / "Temp/WayfinderArtStage"
target = art if art.exists() else stage
target.mkdir(parents=True, exist_ok=True)


def linked_copy(source: Path, destination: Path) -> bool:
    destination.parent.mkdir(parents=True, exist_ok=True)
    if destination.exists() and destination.stat().st_size == source.stat().st_size:
        return False
    if destination.exists():
        destination.unlink()
    try:
        os.link(source, destination)
    except OSError:
        shutil.copy2(source, destination)
    return True


records = []
for source in sorted(fbx.rglob("*.fbx")):
    records.append((source, source.relative_to(fbx)))
for subdir in ("Characters", "Maps"):
    for source in sorted((usd / subdir).rglob("*")):
        if source.suffix.lower() in {".png", ".hdr", ".json"} and source.name != "blendspaces.json":
            records.append((source, source.relative_to(usd / subdir)))

created = 0
bytes_total = 0
seen = set()
for number, (source, relative) in enumerate(records, 1):
    if relative in seen:
        existing = target / relative
        if existing.exists() and not filecmp.cmp(existing, source, shallow=False):
            raise ValueError(f"Conflicting source for {relative}")
        continue
    seen.add(relative)
    destination = target / relative
    created += linked_copy(source, destination)
    bytes_total += source.stat().st_size
    if number % 500 == 0:
        print(f"Staged {number}/{len(records)} files", flush=True)

if target == stage:
    art.parent.mkdir(parents=True, exist_ok=True)
    stage.rename(art)

documentation = assets / "Documentation/Source"
for name in ("highlands_ol01_terrain_tiles.json", "highlands_ol01_foliage.json",
             "highlands_ol01_foliage.bytes", "highlands_ol01_foliage_prototypes.txt"):
    linked_copy(index / name, documentation / name)
linked_copy(usd / "Characters/blendspaces.json", documentation / "blendspaces.json")
summary = {"files": len(seen), "new_links_or_copies": created,
           "source_bytes": bytes_total, "assets_root": str(art.relative_to(project))}
(documentation / "staging_report.json").write_text(json.dumps(summary, indent=2), encoding="utf-8")
print(json.dumps(summary, indent=2), flush=True)

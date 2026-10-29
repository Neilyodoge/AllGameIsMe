"""Share Wayfinder study inputs with the existing isolated Unity validation project.

Usage: python Tools/sync_wayfinder_validation.py push|pull
Push creates hard links for large source assets. Pull copies generated Unity
metadata, materials, prefabs, and the scene back to the working project.
"""

from __future__ import annotations

import os
from pathlib import Path
import shutil
import sys
import filecmp


project = Path(__file__).resolve().parent.parent
validation = project / "Temp/RaidCampaignValidation"
assert validation.is_dir() and (validation / "ProjectSettings/ProjectVersion.txt").is_file()
direction = sys.argv[1]
if direction == "push":
    source = project / "Assets/_WayfinderStudy"
    target = validation / "Assets/_WayfinderStudy"
elif direction == "pull":
    source = validation / "Assets/_WayfinderStudy"
    target = project / "Assets/_WayfinderStudy"
else:
    raise ValueError("Use push or pull")

count = 0
for path in source.rglob("*"):
    if not path.is_file():
        continue
    relative = path.relative_to(source)
    if direction == "push" and path.suffix == ".meta":
        continue  # The validation project owns GUIDs used by its generated prefabs.
    if direction == "pull" and relative.parts[0] == "Art" and path.suffix != ".meta":
        if not (relative.parts[:3] == ("Art", "TerrainBaked", "Meshes") and path.suffix == ".asset"):
            continue
    output = target / relative
    output.parent.mkdir(parents=True, exist_ok=True)
    if output.exists() and filecmp.cmp(path, output, shallow=False):
        continue
    if output.exists():
        output.unlink()
    if direction == "push":
        try:
            os.link(path, output)
        except OSError:
            shutil.copy2(path, output)
    else:
        shutil.copy2(path, output)
    count += 1
print(f"Wayfinder validation {direction}: {count} files")

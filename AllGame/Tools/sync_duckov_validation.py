"""Push Duckov inputs to the isolated Unity project or pull validated outputs.

Usage: python Tools/sync_duckov_validation.py push|pull
"""

from __future__ import annotations

import filecmp
import os
from pathlib import Path
import shutil
import sys

project = Path(__file__).resolve().parent.parent
validation = project / "Temp/DuckovValidation"
assert (validation / "ProjectSettings/ProjectVersion.txt").is_file()
direction = sys.argv[1]
if direction not in ("push", "pull"):
    raise ValueError("Use push or pull")
source = (project if direction == "push" else validation) / "Assets/_DuckovStudy"
target = (validation if direction == "push" else project) / "Assets/_DuckovStudy"
count = 0
for path in source.rglob("*"):
    if not path.is_file():
        continue
    relative = path.relative_to(source)
    if direction == "push" and path.suffix == ".meta":
        continue
    if direction == "pull" and relative.parts[0] == "Art" and path.suffix not in (".mat", ".meta"):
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
print(f"Duckov validation {direction}: {count} files")

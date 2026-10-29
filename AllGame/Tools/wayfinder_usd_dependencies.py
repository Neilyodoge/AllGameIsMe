"""Audit referenced files reachable from the selected Wayfinder map USD layers."""

from collections import Counter, deque
from pathlib import Path
import re

root = Path("RecoveredArt/Wayfinder/ConvertedUSD/Maps").resolve()
overland = root / "Atlas/Content/Maps/World/Highlands/Overland"
starts = sorted(overland.glob("Highlands_OL01_*.usda"))
starts += [overland / "Highlands_Landscape_01.usda", overland / "Highlands_Lighting_01.usda"]
seen = set()
missing = Counter()
queue = deque(starts)
while queue:
    path = queue.popleft().resolve()
    if path in seen or not path.exists():
        continue
    seen.add(path)
    content = path.read_text(encoding="utf-8", errors="replace")
    for link in re.findall(r"@([^@]+)@", content):
        target = (path.parent / link).resolve()
        if target.exists() and target.suffix == ".usda":
            queue.append(target)
        elif not target.exists():
            missing[str(target.relative_to(root)) if target.is_relative_to(root) else str(target)] += 1
print(f"visited={len(seen)} missing_unique={len(missing)} missing_refs={sum(missing.values())}")
for path, count in missing.most_common(30):
    print(f"{count:5} {path}")

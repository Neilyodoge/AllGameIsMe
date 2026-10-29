"""Split selected USD animation files across background Blender workers."""

from pathlib import Path

root = Path("RecoveredArt/Wayfinder/ConvertedUSD/Characters")
destination = Path("Temp/WayfinderTools")
files = [path.relative_to(root) for path in sorted(root.rglob("*.usda"))
         if "/Characters/" in path.as_posix() and "/Animations/" in path.as_posix()]
workers = 4
for worker in range(workers):
    part = files[worker::workers]
    target = destination / f"animation_chunk_{worker}.txt"
    target.write_text("\n".join(path.as_posix() for path in part) + "\n", encoding="utf-8")
    print(target, len(part))

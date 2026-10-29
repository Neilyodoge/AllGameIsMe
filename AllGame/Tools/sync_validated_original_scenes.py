"""Copy the validated source-scene artifacts into the main Unity project.

The sync copies only assets named by the extraction catalog. Existing OBJ,
material, and texture GUIDs must match, because the rebuilt prefabs reference
them by GUID. It never deletes files from either project.
"""

from __future__ import annotations

import argparse
import json
import re
import shutil
from pathlib import Path


CATALOG = Path("Assets/_BlackveilStudy/OriginalScenes/Manifests/catalog.json")
ART = Path("Assets/_BlackveilStudy")
GUID = re.compile(r"^guid:\s*([0-9a-f]+)", re.MULTILINE)


def guid(path: Path) -> str:
    meta = Path(str(path) + ".meta")
    if not meta.is_file():
        return ""
    match = GUID.search(meta.read_text(encoding="utf-8"))
    return match.group(1) if match else ""


def checked(root: Path, relative: Path) -> Path:
    absolute = (root / relative).resolve()
    if not absolute.is_relative_to(root):
        raise ValueError(f"Path escapes project root: {relative}")
    return absolute


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--validation", type=Path, required=True)
    parser.add_argument("--project", type=Path, required=True)
    parser.add_argument("--apply", action="store_true",
                        help="Copy after the complete preflight succeeds")
    args = parser.parse_args()
    source = args.validation.resolve()
    target = args.project.resolve()
    if source == target:
        parser.error("validation and project paths must differ")
    if not checked(source, CATALOG).is_file():
        parser.error("validation catalog is missing")
    if not (target / "Assets/_BlackveilStudy").is_dir():
        parser.error("target is not the Blackveil study project")
    catalog = json.loads(checked(source, CATALOG).read_text(encoding="utf-8"))
    if len(catalog["scenes"]) != 73 or catalog["failures"]:
        parser.error("validation catalog is incomplete")

    shared = [Path(record["path"]) for kind in ("meshes", "materials", "textures")
              for record in catalog[kind]]
    errors = []
    for relative in shared:
        a, b = checked(source, relative), checked(target, relative)
        if not a.is_file() or not b.is_file():
            errors.append(f"shared asset is missing: {relative}")
        elif guid(a) != guid(b):
            errors.append(f"shared asset GUID differs: {relative}")

    # Each item is (source-relative, destination-relative, copy source meta).
    items: list[tuple[Path, Path, bool]] = []

    def add(relative: Path, destination: Path | None = None,
            source_meta: bool = False) -> None:
        items.append((relative, destination or relative, source_meta))

    add(CATALOG)
    for scene in catalog["scenes"]:
        index = scene["index"]
        add(Path(scene["manifest"]))
        baked = ART / f"OriginalScenes/BakedMeshes/level{index}.asset"
        if checked(source, baked).is_file():
            add(baked, source_meta=True)
        add(ART / f"OriginalScenes/Resources/OriginalScenes/level{index}.prefab")
    for record in catalog["meshes"]:
        binary = record.get("binary")
        if not binary:
            continue
        add(Path(binary), source_meta=True)
        asset = binary.replace("/SourceData/Meshes/", "/SourceMeshes/")
        asset = asset.replace(".meshbin", ".asset")
        add(Path(asset), source_meta=True)
    for record in catalog["lightmaps"]:
        add(Path(record["path"]), source_meta=True)
    for record in catalog["materials"]:
        add(Path(record["path"]))
    for name in ("OriginalSceneLighting", "OriginalLightmapBinding"):
        relative = ART / f"Scripts/Runtime/{name}.cs"
        # The source C# is edited directly in the main project. Only its
        # matching Unity GUID needs to come from the validated prefab build.
        src_script = checked(source, relative)
        dst_script = checked(target, relative)
        if (not src_script.is_file() or not dst_script.is_file() or
                src_script.read_bytes() != dst_script.read_bytes()):
            errors.append(f"runtime script differs: {relative}")
        else:
            add(Path(str(relative) + ".meta"))
    add(ART / "Scenes/黑纱掠袭demo.unity")
    add(ART / "Documentation/original_scene_build_report.json")
    add(Path("Logs/campaign_play_validation_latest.json"),
        ART / "Documentation/campaign_play_validation.json")
    add(Path("Logs/OriginalSceneAudit/report.json"),
        ART / "Documentation/original_scene_visual_audit.json")
    for group in ("MF", "HO", "GL", "GB", "Other"):
        add(Path(f"Logs/OriginalSceneAudit/contact_{group}.png"),
            ART / f"Documentation/SceneAudit/contact_{group}.png")

    for relative, destination, use_source_meta in items:
        original = checked(source, relative)
        checked(target, destination)
        if not original.is_file():
            errors.append(f"validated artifact is missing: {relative}")
        if use_source_meta and not Path(str(original) + ".meta").is_file():
            errors.append(f"validated asset meta is missing: {relative}")
    if errors:
        for error in errors[:30]:
            print(error)
        raise SystemExit(f"Preflight failed with {len(errors)} issue(s)")

    total = sum(checked(source, item[0]).stat().st_size for item in items)
    print(f"Preflight passed: {len(items)} files, {total / (1024**3):.2f} GiB")
    if not args.apply:
        print("Dry run; pass --apply to copy the validated artifacts")
        return 0
    for relative, destination, use_source_meta in items:
        original = checked(source, relative)
        output = checked(target, destination)
        output.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(original, output)
        if use_source_meta:
            shutil.copy2(Path(str(original) + ".meta"),
                         Path(str(output) + ".meta"))
    print("Validated source scenes synchronized")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

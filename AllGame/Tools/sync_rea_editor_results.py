"""Sync validated REA rendering assets into the Editor project, preserving GUIDs.

Does not delete files, overwrite source scripts, rebuild prefabs, or build a player.
Defaults to a dry run. Both projects must contain the same source catalog.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import shutil
from pathlib import Path

ROOT = Path("Assets/_BlackveilStudy")
CATALOG = ROOT / "OriginalScenes/Manifests/catalog.json"


def digest(path: Path) -> str:
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def guid(meta: Path) -> str:
    match = re.search(r"^guid:\s*([0-9a-f]+)", meta.read_text(encoding="utf-8"), re.M)
    if not match:
        raise ValueError(f"Invalid Unity meta: {meta}")
    return match.group(1)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--validation", required=True, type=Path)
    parser.add_argument("--project", required=True, type=Path)
    parser.add_argument("--apply", action="store_true")
    args = parser.parse_args()
    source, target = args.validation.resolve(), args.project.resolve()
    if source == target or digest(source / CATALOG) != digest(target / CATALOG):
        raise ValueError("Distinct projects with identical catalogs are required")
    catalog = json.loads((source / CATALOG).read_text(encoding="utf-8"))
    audit = json.loads((source / "Logs/OriginalSceneAudit/report.json").read_text(encoding="utf-8"))
    controls = json.loads((source / ROOT / "Documentation/controls_validation.json").read_text(encoding="utf-8"))
    editor = json.loads((source / ROOT / "Documentation/rea_editor_validation.json").read_text(encoding="utf-8"))
    campaign = json.loads((source / "Logs/campaign_play_validation_latest.json").read_text(encoding="utf-8"))
    if len(audit["scenes"]) != 73 or any(s["error"] for s in audit["scenes"]):
        raise ValueError("A complete GPU scene audit is required")
    if (not editor["passed"] or editor["graphicsDevice"] != "Direct3D11" or
            not controls["passed"] or not campaign["passed"] or campaign["roomsVisited"] != 114):
        raise ValueError("Control and campaign validation must pass")
    lobby = next(s for s in audit["scenes"] if s["index"] == 10)
    if lobby.get("cameraFov") != 28 or lobby.get("cameraNearClip") != 20:
        raise ValueError("Scene audit does not contain the restored lobby lens")

    copies: dict[Path, Path] = {}

    def add(relative: Path, destination: Path | None = None, with_meta: bool = True) -> None:
        destination = destination or relative
        src, dst = (source / relative).resolve(), (target / destination).resolve()
        if not src.is_relative_to(source) or not dst.is_relative_to(target):
            raise ValueError("Asset path escapes its project")
        if not src.is_file():
            raise FileNotFoundError(src)
        copies[dst] = src
        if with_meta:
            sm, dm = Path(str(src) + ".meta"), Path(str(dst) + ".meta")
            if not sm.is_file():
                raise FileNotFoundError(sm)
            if dm.is_file() and guid(sm) != guid(dm):
                raise ValueError(f"Existing GUID differs: {destination}")
            copies[dm] = sm

    for record in catalog["materials"] + catalog["textures"]:
        add(Path(record["path"]))
    for scene in catalog["scenes"]:
        path = ROOT / f"OriginalScenes/BakedMeshes/level{scene['index']}.asset"
        if (source / path).is_file():
            add(path)
    for record in catalog["textureArrays"]:
        raw = Path(record["path"])
        add(raw)
        asset = Path(raw.as_posix().replace("SourceData/TextureArrays", "TextureArrays").replace(".bytes", ".asset"))
        if (source / asset).is_file():
            add(asset)
    # New scripts/shaders were edited in the main project. Copy only their
    # generated GUIDs after verifying that the tested source bytes are identical.
    for folder in ("Editor", "Scripts", "Shaders"):
        for src in (source / ROOT / folder).rglob("*"):
            if not src.is_file() or src.suffix == ".meta":
                continue
            relative = src.relative_to(source)
            dst = target / relative
            if not dst.is_file() or digest(src) != digest(dst):
                raise ValueError(f"Tested source differs from main project: {relative}")
            sm, dm = Path(str(src) + ".meta"), Path(str(dst) + ".meta")
            if dm.is_file() and guid(sm) != guid(dm):
                raise ValueError(f"Source GUID differs: {relative}")
            copies[dm] = sm
    add(Path("Logs/OriginalSceneAudit/report.json"), ROOT / "Documentation/original_scene_visual_audit.json", False)
    add(Path("Logs/campaign_play_validation_latest.json"), ROOT / "Documentation/campaign_play_validation.json", False)
    add(ROOT / "Documentation/controls_validation.json", with_meta=False)
    add(ROOT / "Documentation/rea_editor_validation.json", with_meta=False)
    add(ROOT / "Documentation/original_lightmap_uv_restore_report.json", with_meta=False)
    for group in ("MF", "HO", "GL", "GB", "Other"):
        add(Path(f"Logs/SceneAuditContact/contact_{group}.png"), ROOT / f"Documentation/SceneAudit/contact_{group}.png", False)
    changed = {dst: src for dst, src in copies.items() if not dst.exists() or digest(dst) != digest(src)}
    size = sum(src.stat().st_size for src in changed.values())
    print(f"Preflight passed: {len(copies)} files checked; {len(changed)} changed ({size / 1024**2:.1f} MiB)")
    if not args.apply:
        print("Dry run; use --apply to copy")
        return
    for dst, src in changed.items():
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dst)
        if digest(dst) != digest(src):
            raise IOError(f"Copy verification failed: {dst}")
    print("Validated Editor assets synchronized and SHA-256 verified; no player built")


if __name__ == "__main__":
    main()

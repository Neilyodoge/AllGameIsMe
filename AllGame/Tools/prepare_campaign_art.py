"""Copy selected recovered character art into the playable Unity campaign.

This keeps the full RecoveredArt export outside Unity's import pipeline while
making the six champions, thirteen enemy roles, and Beatrice's summoned plant
available as static meshes.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import shutil
from pathlib import Path


CHAMPION_MESHES = (
    "resources.assets/Ironhorn__1939.obj",
    "resources.assets/Shameleon__2035.obj",
    "resources.assets/Beatrice_OG__2145.obj",
    "resources.assets/Blaze__1952.obj",
    "resources.assets/Foxley_Model__1969.obj",
    "resources.assets/Angelle_Model__1995.obj",
)

CHAMPION_TEXTURES = (
    "resources.assets/Ironhorn_B__1736.png",
    "resources.assets/Shameleon_B__827.png",
    "resources.assets/Beatrice_B__1288.png",
    "resources.assets/Blaze_Cloth01_B__842.png",
    "sharedassets0.assets/Foxley__820.png",
    "resources.assets/Angelle_B__967.png",
)

ENEMY_MESHES = (
    "sharedassets0.assets/SousChef__1141.obj",
    "sharedassets0.assets/Book_Model__1023.obj",
    "sharedassets0.assets/Enforcer__1077.obj",
    "resources.assets/Sow__1987.obj",
    "sharedassets0.assets/SapMite__1160.obj",
    "sharedassets0.assets/ShooterPlant_FinalMesh__1031.obj",
    "sharedassets0.assets/Rat Ghost__1093.obj",
    "sharedassets0.assets/Drillbot_FinalMesh__1092.obj",
    "sharedassets0.assets/SniperFinalMesh__944.obj",
    "sharedassets0.assets/HealingBook__1076.obj",
    "sharedassets0.assets/Enemy_Baker__1022.obj",
    "resources.assets/Quincy_Final__2106.obj",
    "resources.assets/Warden_Proxy__2135.obj",
)

ENEMY_TEXTURES = (
    "sharedassets0.assets/SousChef_B__825.png",
    "sharedassets0.assets/BookFire_B__895.png",
    "sharedassets0.assets/Enforcer_B__904.png",
    "resources.assets/Sow_B__1080.png",
    "sharedassets0.assets/Sapmite_B__689.png",
    "sharedassets0.assets/Shooterplant_B__770.png",
    "sharedassets0.assets/RatGhost__728.png",
    "sharedassets0.assets/DrillBot_B__846.png",
    "sharedassets0.assets/Sniper_B__690.png",
    "sharedassets0.assets/HealingBook_B__822.png",
    "sharedassets0.assets/BakerBot_B__675.png",
    "resources.assets/Quincy_B__1584.png",
    None,
)

SUMMON_MESHES = (
    "resources.assets/Maneater__2031.obj",
    "sharedassets0.assets/Beatrice_LotusFlower__951.obj",
)
SUMMON_TEXTURES = (
    "resources.assets/Beatrice_Maneater_Diffuse__741.png",
    "sharedassets0.assets/Beatrice_LotusFlower_Diffuse_Heal__678.png",
)

# Visible campaign surfaces, portals, effects and menu chrome. Keep their
# source asset file in the manifest so similarly named exports stay distinct.
RUNTIME_ART = (
    ("mesh", "sharedassets5.assets/Floor_8x8_4__28.obj"),
    ("mesh", "sharedassets7.assets/BrickWall_16x16__36.obj"),
    ("mesh", "sharedassets25.assets/Hard_Wall_1__16.obj"),
    ("mesh", "sharedassets46.assets/GL_LowerWall_16m_A__118.obj"),
    ("mesh", "sharedassets24.assets/Boreal_Forest_01_A__80.obj"),
    ("mesh", "sharedassets47.assets/GL_Column_4m_A__19.obj"),
    ("mesh", "sharedassets24.assets/ExitGate__76.obj"),
    ("mesh", "sharedassets0.assets/Arrow_Proxy_Projectile_Mesh__1147.obj"),
    ("mesh", "resources.assets/Circle_Full__2129.obj"),
    ("texture", "sharedassets7.assets/MeatTiles_B__16.png"),
    ("texture", "sharedassets2.assets/MF_BrickWall_B__52.png"),
    ("texture", "sharedassets24.assets/HO_GrassFloor_B__53.png"),
    ("texture", "sharedassets24.assets/HO_Cement_B__44.png"),
    ("texture", "sharedassets24.assets/Boreal_Forest_01_B__28.png"),
    ("texture", "sharedassets46.assets/GL_CastleRuinFloor_B__51.png"),
    ("texture", "sharedassets46.assets/GL_CastleRuinWall_B__77.png"),
    ("texture", "sharedassets46.assets/GL_Columns_B__85.png"),
    ("texture", "sharedassets46.assets/GL_LvlExit_B__65.png"),
    ("texture", "sharedassets0.assets/portal_ring_twisty__915.png"),
    ("texture", "resources.assets/Telegraph_Circle__977.png"),
    ("texture", "resources.assets/fireball2__1121.png"),
    ("texture", "resources.assets/Wooden_Section_Bullet__1555.png"),
    ("texture", "resources.assets/HPBar_AbovePlayer_Frame__1440.png"),
    ("texture", "resources.assets/HPBar_AbovePlayer_Bandage_Pattern__855.png"),
    ("sprite", "resources.assets/Panel_ESC_BG__3129.png"),
    ("sprite", "resources.assets/Buttons_Primary_Default__3144.png"),
    ("sprite", "resources.assets/Buttons_Primary_Hover__3117.png"),
    ("sprite", "resources.assets/Buttons_Primary_Disabled__3097.png"),
    ("sprite", "resources.assets/Card_Items_BG_Common__3156.png"),
    ("sprite", "resources.assets/PerkSelection_PrimaryBanner_BG__3166.png"),
)


def same_file(source: Path, destination: Path) -> bool:
    if not destination.exists() or source.stat().st_size != destination.stat().st_size:
        return False
    def digest(path: Path) -> bytes:
        value = hashlib.sha256()
        with path.open("rb") as stream:
            for chunk in iter(lambda: stream.read(1024 * 1024), b""):
                value.update(chunk)
        return value.digest()
    return digest(source) == digest(destination)


def path_id(path: Path) -> int:
    return int(path.stem.rsplit("__", 1)[1])


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=Path("."))
    parser.add_argument("--source", type=Path)
    arguments = parser.parse_args()
    project = arguments.project.resolve()
    source = (arguments.source or project / "RecoveredArt").resolve()
    if not (project / "Assets" / "_BlackveilStudy").is_dir():
        raise SystemExit(f"Unity study project not found: {project}")
    if not (source / "Meshes").is_dir() or not (source / "Textures").is_dir():
        raise SystemExit(f"Recovered art export not found: {source}")

    destination_root = project / "Assets" / "_BlackveilStudy" / "Art"
    manifest: dict[str, object] = {
        "source": str(source), "champions": [], "enemies": [], "summons": [],
        "runtime_art": [],
    }
    copied = 0
    for group, meshes, textures in (
        ("champions", CHAMPION_MESHES, CHAMPION_TEXTURES),
        ("enemies", ENEMY_MESHES, ENEMY_TEXTURES),
        ("summons", SUMMON_MESHES, SUMMON_TEXTURES),
    ):
        for index, (mesh_name, texture_name) in enumerate(zip(meshes, textures)):
            mesh_source = source / "Meshes" / mesh_name
            mesh_destination = destination_root / "Meshes" / "Campaign" / mesh_source.name
            if not mesh_source.is_file():
                raise FileNotFoundError(mesh_source)
            mesh_destination.parent.mkdir(parents=True, exist_ok=True)
            if not same_file(mesh_source, mesh_destination):
                shutil.copy2(mesh_source, mesh_destination)
                copied += 1
            texture_destination = None
            if texture_name is not None:
                texture_source = source / "Textures" / texture_name
                texture_destination = destination_root / "Textures" / "Campaign" / texture_source.name
                if not texture_source.is_file():
                    raise FileNotFoundError(texture_source)
                texture_destination.parent.mkdir(parents=True, exist_ok=True)
                if not same_file(texture_source, texture_destination):
                    shutil.copy2(texture_source, texture_destination)
                    copied += 1
            manifest[group].append({
                "index": index,
                "mesh": mesh_destination.relative_to(project).as_posix(),
                "texture": texture_destination.relative_to(project).as_posix()
                if texture_destination else None,
                "source_mesh": mesh_name,
                "source_texture": texture_name,
                "mesh_path_id": path_id(mesh_source),
                "texture_path_id": path_id(texture_source)
                if texture_name is not None else None,
            })
    for kind, name in RUNTIME_ART:
        source_folder = {"mesh": "Meshes", "texture": "Textures", "sprite": "Sprites"}[kind]
        destination_folder = {
            "mesh": "Meshes/CampaignEnvironment",
            "texture": "Textures/CampaignEnvironment",
            "sprite": "UI/Campaign",
        }[kind]
        asset_source = source / source_folder / name
        asset_destination = destination_root / destination_folder / asset_source.name
        if not asset_source.is_file():
            raise FileNotFoundError(asset_source)
        asset_destination.parent.mkdir(parents=True, exist_ok=True)
        if not same_file(asset_source, asset_destination):
            shutil.copy2(asset_source, asset_destination)
            copied += 1
        manifest["runtime_art"].append({
            "kind": kind,
            "asset": asset_destination.relative_to(project).as_posix(),
            "source": f"{source_folder}/{name}",
            "path_id": path_id(asset_source),
        })
    manifest_path = project / "Assets" / "_BlackveilStudy" / "Documentation" / "campaign_art_manifest.json"
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Campaign art ready: {len(CHAMPION_MESHES)} champions, {len(ENEMY_MESHES)} enemies, {len(SUMMON_MESHES)} summons, {len(RUNTIME_ART)} runtime art assets, {copied} copied files")


if __name__ == "__main__":
    main()

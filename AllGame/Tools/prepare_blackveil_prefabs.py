"""Prepare a small, inspectable set of Raiders of Blackveil art study prefabs.

This reads the game's Unity resources.assets with UnityPy and exports mesh and
texture files plus an import manifest. Unity's editor script creates the
materials and prefab assets from that manifest.
"""

from __future__ import annotations

import argparse
import json
import re
from pathlib import Path

import UnityPy


PREFABS = {
    "BarrelDestructable": "Destructibles",
    "BarrelExplosive": "Traps",
    "PipeBarrier": "Environment",
    "PressurePlate": "Traps",
    "FirepitCauldron": "Environment",
    "Cannon_A": "Props",
    "Vase1": "Props",
    "Vase2": "Props",
}
UI_PREFIXES = (
    "Class_Fluid_SingleItem_",
    "Dialogue_Character_",
    "RaidMap_Biome",
    "EndScreen_",
)
BAD_CHARS = re.compile(r'[<>:"/\\|?*\x00-\x1f]')
ASSET_ROOT = "Assets/_BlackveilStudy"


def safe_name(value: str) -> str:
    return (BAD_CHARS.sub("_", value).strip(" .") or "unnamed")[:100]


def object_file(obj, folder: str, extension: str) -> str:
    filename = f"{safe_name(obj.assets_file.name)}__{safe_name(obj.peek_name())}__{obj.path_id}.{extension}"
    return f"{ASSET_ROOT}/Art/{folder}/{filename}"


def save_texture(texture, project_root: Path, folder: str) -> str:
    obj = texture.object_reader
    asset_path = object_file(obj, folder, "png")
    target = project_root / asset_path
    target.parent.mkdir(parents=True, exist_ok=True)
    if not target.exists():
        image = texture.image
        if image is None:
            raise ValueError(f"could not decode {texture.m_Name}")
        image.save(target, "PNG")
    return asset_path


def material_record(material, project_root: Path) -> dict[str, object]:
    obj = material.object_reader
    properties = material.m_SavedProperties
    textures = dict(properties.m_TexEnvs)
    colors = dict(properties.m_Colors)
    color = next(
        (colors[key] for key in ("_BaseColour", "_BaseColor", "_Color") if key in colors),
        None,
    )
    rgba = [float(color.r), float(color.g), float(color.b), 1.0] if color else [1.0] * 4

    def texture_path(keys: tuple[str, ...]) -> str:
        for key in keys:
            entry = textures.get(key)
            if entry and entry.m_Texture.path_id:
                try:
                    return save_texture(entry.m_Texture.read(), project_root, "Textures")
                except Exception:
                    continue
        return ""

    return {
        "name": material.m_Name,
        "assetPath": object_file(obj, "Materials", "mat"),
        "baseTexturePath": texture_path(("_B", "_BaseMap", "_MainTex")),
        "normalTexturePath": texture_path(("_N", "_BumpMap")),
        "color": rgba,
    }


def save_mesh_for_unity(mesh, target: Path) -> None:
    """Use OBJ material groups so Unity preserves the source submesh slots."""
    lines = mesh.export("obj").splitlines()
    group_pattern = re.compile(rf"^g {re.escape(mesh.m_Name)}_(\d+)$")
    slots = set()
    converted = []
    for line in lines:
        match = group_pattern.match(line)
        if match:
            index = int(match.group(1))
            slots.add(index)
            converted.append(f"usemtl slot_{index}")
        else:
            converted.append(line)
    if slots != set(range(len(mesh.m_SubMeshes))):
        raise ValueError(f"unexpected OBJ groups for {mesh.m_Name}: {sorted(slots)}")
    converted.insert(0, f"mtllib {target.with_suffix('.mtl').name}")
    target.write_text("\n".join(converted) + "\n", encoding="utf-8")
    target.with_suffix(".mtl").write_text(
        "\n".join(f"newmtl slot_{index}\nKd 1 1 1" for index in sorted(slots)) + "\n",
        encoding="utf-8",
    )


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--data", type=Path, required=True, help="Path to RoB_Data")
    parser.add_argument("--project", type=Path, required=True, help="Path to Unity project")
    args = parser.parse_args()
    project = args.project.resolve()
    resource = args.data.resolve() / "resources.assets"
    env = UnityPy.load(str(resource))
    gameobjects = {
        obj.peek_name(): obj for obj in env.objects
        if obj.type.name == "GameObject" and obj.peek_name() in PREFABS
    }
    missing = set(PREFABS) - set(gameobjects)
    if missing:
        raise RuntimeError(f"GameObjects not found: {sorted(missing)}")

    entries: list[dict[str, object]] = []
    for name, category in PREFABS.items():
        gameobject = gameobjects[name].read()
        mesh = None
        renderer = None
        transform = None
        for component in gameobject.m_Component:
            component_type = component.component.type.name
            if component_type == "MeshFilter":
                mesh = component.component.read().m_Mesh.read()
            elif component_type == "MeshRenderer":
                renderer = component.component.read()
            elif component_type == "Transform":
                transform = component.component.read()
        if mesh is None or renderer is None or transform is None:
            raise RuntimeError(f"{name} lacks a readable mesh, renderer, or transform")
        mesh_path = object_file(mesh.object_reader, "Meshes", "obj")
        mesh_target = project / mesh_path
        mesh_target.parent.mkdir(parents=True, exist_ok=True)
        save_mesh_for_unity(mesh, mesh_target)
        materials = [material_record(pointer.read(), project) for pointer in renderer.m_Materials]
        entries.append({
            "name": name,
            "category": category,
            "sourcePathId": str(gameobjects[name].path_id),
            "meshPath": mesh_path,
            "materials": materials,
            "scale": [
                float(transform.m_LocalScale.x),
                float(transform.m_LocalScale.y),
                float(transform.m_LocalScale.z),
            ],
            "rotation": [
                float(transform.m_LocalRotation.x),
                float(transform.m_LocalRotation.y),
                float(transform.m_LocalRotation.z),
                float(transform.m_LocalRotation.w),
            ],
        })
        print(f"Prepared {name}: {mesh.m_Name}, {len(materials)} materials", flush=True)

    ui: list[str] = []
    for obj in env.objects:
        if obj.type.name != "Texture2D" or not obj.peek_name().startswith(UI_PREFIXES):
            continue
        try:
            ui.append(save_texture(obj.read(), project, "UI"))
        except Exception as exc:
            print(f"UI texture failed: {obj.peek_name()}: {exc}", flush=True)

    manifest = {
        "source": str(resource),
        "unityVersion": "2022.3.62f3",
        "prefabs": entries,
        "uiTextures": ui,
    }
    target = project / ASSET_ROOT / "Documentation" / "import_manifest.json"
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Prepared {len(entries)} prefabs, {len(ui)} UI textures: {target}", flush=True)


if __name__ == "__main__":
    main()

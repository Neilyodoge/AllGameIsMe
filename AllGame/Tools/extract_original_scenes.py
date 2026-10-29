"""Extract the original Unity scene hierarchy and its referenced scene art.

The output is an intermediate, source-addressed import format. It preserves
all Transform objects, renderer references, static-batch submesh ranges,
lightmap references, lights, and primitive/mesh colliders. It does not claim
to recreate original scripts, shaders, particles, or animation.
"""

from __future__ import annotations

import argparse
import json
import re
import sys
import struct
from array import array
from pathlib import Path

try:
    import UnityPy
except ModuleNotFoundError:
    sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "Temp" / "PythonDeps"))
    import UnityPy

from UnityPy.helpers.MeshHelper import MeshHandler


ASSET_ROOT = Path("Assets/_BlackveilStudy")
BAD_CHARS = re.compile(r"[^A-Za-z0-9_.-]")
BASE_KEYS = ("_B", "_BaseMap", "_MainTex", "_BaseColorMap", "_BaseTexture")
NORMAL_KEYS = ("_N", "_BumpMap", "_NormalMap")
EMISSION_KEYS = ("_E", "_EmissionMap")


def asset_source(reader) -> str:
    return BAD_CHARS.sub("_", reader.assets_file.name)


def asset_path(reader, kind: str, extension: str) -> str:
    return (ASSET_ROOT / "Art" / "OriginalScenes" / kind /
            asset_source(reader) / f"{reader.path_id}.{extension}").as_posix()


def vec3(value) -> list[float]:
    return [float(value.x), float(value.y), float(value.z)]


def quat(value) -> list[float]:
    return [float(value.x), float(value.y), float(value.z), float(value.w)]


def color(value) -> list[float]:
    return [float(value.r), float(value.g), float(value.b), float(value.a)]


def pointer_data(pointer):
    if pointer is None or not pointer.path_id:
        return None
    return pointer.read()


class Extractor:
    def __init__(self, project: Path):
        self.project = project
        self.meshes: dict[str, dict] = {}
        self.textures: dict[str, dict] = {}
        self.texture_arrays: dict[str, dict] = {}
        self.lightmaps: dict[str, dict] = {}
        self.materials: dict[str, dict] = {}
        self.failures: list[dict] = []
        self.skipped: list[dict] = []

    def save_mesh_binary(self, mesh, record: dict) -> None:
        path = (ASSET_ROOT / "OriginalScenes" / "SourceData" / "Meshes" /
                asset_source(mesh.object_reader) /
                f"{mesh.object_reader.path_id}.meshbin").as_posix()
        target = self.project / path
        if target.is_file() and target.stat().st_size:
            record["binary"] = path
            return
        handler = MeshHandler(mesh)
        handler.process()
        count = len(handler.m_Vertices or [])
        triangles = handler.get_triangles()
        if count == 0 or len(triangles) != len(mesh.m_SubMeshes):
            raise ValueError("mesh binary has missing vertices or submeshes")
        channels = ((1, handler.m_Normals, 3),
                    (2, handler.m_UV0, 2),
                    (4, handler.m_UV1, 2),
                    (8, handler.m_Tangents, 4),
                    (16, handler.m_Colors, 4))
        flags = sum(flag for flag, values, _ in channels if values and len(values) == count)
        target.parent.mkdir(parents=True, exist_ok=True)
        with target.open("wb") as stream:
            stream.write(struct.pack("<4sIII", b"BVM1", count, len(triangles), flags))

            def write_floats(values, components):
                data = array("f", (float(value[i]) for value in values
                                   for i in range(components)))
                if sys.byteorder != "little":
                    data.byteswap()
                data.tofile(stream)

            write_floats(handler.m_Vertices, 3)
            for flag, values, components in channels:
                if flags & flag:
                    write_floats(values, components)
            for group in triangles:
                stream.write(struct.pack("<I", len(group) * 3))
                indices = array("I", (int(index) for face in group for index in face))
                if sys.byteorder != "little":
                    indices.byteswap()
                indices.tofile(stream)
        record["binary"] = path
        record["uv2"] = bool(flags & 4)

    def save_mesh(self, pointer, require_binary: bool = False) -> str:
        mesh = pointer_data(pointer)
        if mesh is None:
            return ""
        reader = mesh.object_reader
        path = asset_path(reader, "Meshes", "obj")
        if path in self.meshes:
            if require_binary and "binary" not in self.meshes[path]:
                try:
                    self.save_mesh_binary(mesh, self.meshes[path])
                except Exception as exc:
                    self.skipped.append({"asset": path, "reason":
                                         f"binary mesh unavailable: {exc}"[:300]})
            return path
        record = {"path": path, "source": reader.assets_file.name,
                  "pathId": str(reader.path_id), "name": mesh.m_Name,
                  "subMeshes": len(mesh.m_SubMeshes)}
        self.meshes[path] = record
        target = self.project / path
        if target.is_file() and target.stat().st_size:
            if require_binary:
                try:
                    self.save_mesh_binary(mesh, record)
                except Exception as exc:
                    self.skipped.append({"asset": path, "reason":
                                         f"binary mesh unavailable: {exc}"[:300]})
            return path
        try:
            if not mesh.m_SubMeshes:
                self.skipped.append({"asset": path, "reason": "mesh has no submeshes"})
                self.meshes.pop(path, None)
                return ""
            exported = mesh.export("obj")
            if not isinstance(exported, str) or not exported:
                self.skipped.append({"asset": path, "reason": "no exportable static geometry"})
                self.meshes.pop(path, None)
                return ""
            lines = exported.splitlines()
            pattern = re.compile(rf"^g {re.escape(mesh.m_Name)}_(\d+)$")
            slots = set()
            output = [f"mtllib {target.stem}.mtl"]
            for line in lines:
                match = pattern.match(line)
                if match:
                    slot = int(match.group(1))
                    slots.add(slot)
                    output.append(f"usemtl slot_{slot}")
                else:
                    output.append(line)
            if slots != set(range(len(mesh.m_SubMeshes))):
                raise ValueError(f"OBJ submesh groups {sorted(slots)} do not match source")
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_text("\n".join(output) + "\n", encoding="utf-8")
            target.with_suffix(".mtl").write_text(
                "\n".join(f"newmtl slot_{slot}\nKd 1 1 1" for slot in sorted(slots)) + "\n",
                encoding="utf-8")
        except Exception as exc:
            self.failures.append({"asset": path, "error": str(exc)[:300]})
            self.meshes.pop(path, None)
            return ""
        if require_binary:
            try:
                self.save_mesh_binary(mesh, record)
            except Exception as exc:
                self.skipped.append({"asset": path, "reason":
                                     f"binary mesh unavailable: {exc}"[:300]})
        return path

    def save_lightmap(self, pointer) -> str:
        texture = pointer_data(pointer)
        if texture is None or texture.object_reader.type.name != "Texture2D":
            return ""
        reader = texture.object_reader
        source_format = int(texture.m_TextureFormat)
        is_raw = source_format in (24, 25) and int(texture.m_MipCount) == 1
        path = asset_path(reader, "Lightmaps", "bytes" if is_raw else "png")
        if path in self.lightmaps:
            return path
        target = self.project / path
        try:
            if not target.is_file() or not target.stat().st_size:
                target.parent.mkdir(parents=True, exist_ok=True)
                if is_raw:
                    # Unity's source BC6H lightmaps contain HDR radiance.
                    # Preserve GPU blocks verbatim for Texture2D.LoadRawTextureData.
                    raw = texture.get_image_data()
                    width, height = int(texture.m_Width), int(texture.m_Height)
                    expected = ((width + 3) // 4) * ((height + 3) // 4) * 16
                    if len(raw) != expected:
                        raise ValueError("compressed lightmap size is unexpected")
                    target.write_bytes(raw)
                else:
                    image = texture.image
                    if image is None:
                        raise ValueError("lightmap image is unavailable")
                    image.save(target, "PNG")
            self.lightmaps[path] = {"path": path,
                                    "source": reader.assets_file.name,
                                    "pathId": str(reader.path_id),
                                    "name": texture.m_Name,
                                    "format": source_format,
                                    "width": int(texture.m_Width),
                                    "height": int(texture.m_Height)}
        except Exception as exc:
            self.failures.append({"asset": path, "error": str(exc)[:300]})
            return ""
        return path

    def save_texture(self, pointer) -> str:
        texture = pointer_data(pointer)
        if texture is None or texture.object_reader.type.name != "Texture2D":
            return ""
        reader = texture.object_reader
        path = asset_path(reader, "Textures", "png")
        if path in self.textures:
            return path
        target = self.project / path
        try:
            if not target.is_file() or not target.stat().st_size:
                try:
                    image = texture.image
                except (ValueError, KeyError):
                    if int(texture.m_TextureFormat) != 9:
                        raise
                    import numpy as np
                    from PIL import Image
                    pixels = np.frombuffer(texture.get_image_data()[:
                        texture.m_Width * texture.m_Height * 2], dtype="<u2")
                    if pixels.size != texture.m_Width * texture.m_Height:
                        raise ValueError("R16 pixel buffer has unexpected size")
                    image = Image.fromarray(pixels.reshape(texture.m_Height, texture.m_Width))
                    image = image.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
                if image is None:
                    raise ValueError("texture image is unavailable")
                target.parent.mkdir(parents=True, exist_ok=True)
                image.save(target, "PNG")
            self.textures[path] = {"path": path, "source": reader.assets_file.name,
                                   "pathId": str(reader.path_id), "name": texture.m_Name}
        except Exception as exc:
            self.failures.append({"asset": path, "error": str(exc)[:300]})
            return ""
        return path

    def save_texture_array(self, pointer) -> dict | None:
        texture = pointer_data(pointer)
        if texture is None or texture.object_reader.type.name != "Texture2DArray":
            return None
        reader = texture.object_reader
        path = (ASSET_ROOT / "OriginalScenes" / "SourceData" / "TextureArrays" /
                asset_source(reader) / f"{reader.path_id}.bytes").as_posix()
        if path in self.texture_arrays:
            return self.texture_arrays[path]
        from UnityPy.helpers.ResourceReader import get_resource_data
        raw = texture.image_data
        if not raw:
            stream = texture.m_StreamData
            raw = get_resource_data(stream.path, reader.assets_file, stream.offset, stream.size)
        if len(raw) != texture.m_DataSize:
            raise ValueError(f"Texture2DArray byte count mismatch: {path}")
        target = self.project / path
        target.parent.mkdir(parents=True, exist_ok=True)
        if not target.exists() or target.read_bytes() != raw:
            target.write_bytes(raw)
        settings = texture.m_TextureSettings
        record = {"path": path, "source": reader.assets_file.name,
                  "pathId": str(reader.path_id), "name": texture.m_Name,
                  "width": texture.m_Width, "height": texture.m_Height,
                  "depth": texture.m_Depth, "mipCount": texture.m_MipCount,
                  "graphicsFormat": texture.m_Format, "dataSize": texture.m_DataSize,
                  "filterMode": settings.m_FilterMode, "aniso": settings.m_Aniso,
                  "wrapU": settings.m_WrapU, "wrapV": settings.m_WrapV,
                  "mipBias": settings.m_MipBias}
        self.texture_arrays[path] = record
        return record

    def save_material(self, pointer) -> str:
        material = pointer_data(pointer)
        if material is None:
            return ""
        reader = material.object_reader
        path = asset_path(reader, "Materials", "mat")
        if path in self.materials:
            return path
        props = material.m_SavedProperties
        tex_envs = dict(props.m_TexEnvs)
        colors = dict(props.m_Colors)
        floats = dict(props.m_Floats)
        shader = pointer_data(material.m_Shader)
        shader_name = shader.m_ParsedForm.m_Name if shader is not None else ""

        # The saved material can use Unity's Vector2f for scale/offset.
        def selected_texture2(keys):
            for key in keys:
                env = tex_envs.get(key)
                if env and env.m_Texture.path_id:
                    return {"path": self.save_texture(env.m_Texture),
                            "scale": [float(env.m_Scale.x), float(env.m_Scale.y)],
                            "offset": [float(env.m_Offset.x), float(env.m_Offset.y)]}
            return {"path": "", "scale": [1.0, 1.0], "offset": [0.0, 0.0]}

        source_master = shader_name == "RogueRush/RR_MasterShader"
        source_splat = shader_name == "RogueRush/RR_MasterShader_Splatmap"
        base = selected_texture2(("_B",) if source_master or source_splat else BASE_KEYS)
        if not base["path"] and not source_master and not source_splat:
            for key, env in tex_envs.items():
                if (key in NORMAL_KEYS or key in EMISSION_KEYS or key == "_P" or
                        "mask" in key.lower() or "splat" in key.lower()):
                    continue
                if env.m_Texture.path_id and env.m_Texture.read().object_reader.type.name == "Texture2D":
                    base = selected_texture2((key,))
                    break
        color_keys = ("_Color",) if source_master or source_splat else ("_BaseColor", "_Color", "_BaseColour")
        base_color = next((colors[key] for key in color_keys
                           if key in colors), None)
        smoothness = float(floats.get("_Smoothness", 0.5))
        metallic = float(floats.get("_Metallic", 0.0))
        packed = tex_envs.get("_P")
        if source_master and (packed is None or not packed.m_Texture.path_id) and not floats.get("_Use_Vert_Colour_as_P", 0):
            # The original shader declares _P=white, with additive RGB adjustments.
            # Saved _Smoothness/_Metallic values are stale properties from another shader.
            smoothness = 1.0 - min(1.0, max(0.0, 1.0 + float(floats.get("_Roughness_Multiply", 0))))
            metallic = min(1.0, max(0.0, 1.0 + float(floats.get("_Metalness_Multiply", 0))))
        if material.m_Name.startswith("FX_GraphicSmoke") and "_ColorA" in colors:
            # This procedural smoke has no base texture. Its source color
            # starts transparent; treating it as opaque Lit covers the room.
            base_color = colors["_ColorA"]
        if material.m_Name.startswith("FX_FakeFog") and "Vector4_CE1B3CBF" in colors:
            # The source ShaderGraph uses this saved color as the fog tint.
            # URP/Lit otherwise draws the texture at full white opacity.
            base_color = colors["Vector4_CE1B3CBF"]
        emission_color = colors.get("_EmissionColor")
        transparent = (int(material.m_CustomRenderQueue) >= 3000 or
                       float(floats.get("_Surface", floats.get("_SurfaceType", 0))) > 0.5)
        record = {
            "path": path, "source": reader.assets_file.name, "pathId": str(reader.path_id),
            "name": material.m_Name, "renderQueue": int(material.m_CustomRenderQueue),
            "shaderName": shader_name,
            "floatProperties": [{"property": key, "value": float(value)}
                                for key, value in floats.items()],
            "colorProperties": [{"property": key, "value": color(value)}
                                for key, value in colors.items()],
            "arrayBindings": [{"property": key, "texture": self.save_texture_array(env.m_Texture)}
                              for key, env in tex_envs.items() if env.m_Texture.path_id
                              and env.m_Texture.read().object_reader.type.name == "Texture2DArray"],
            "splat": selected_texture2(("_SplatMap",)),
            "transparent": transparent,
            "srcBlend": int(floats.get("_SrcBlend", 5)),
            "dstBlend": int(floats.get("_DstBlend", 10)),
            "base": base, "normal": selected_texture2(("_N",) if source_master else NORMAL_KEYS),
            "emission": selected_texture2(("_E",) if source_master else EMISSION_KEYS),
            "baseColor": color(base_color) if base_color else [1.0, 1.0, 1.0, 1.0],
            "emissionColor": color(emission_color) if emission_color else [0.0, 0.0, 0.0, 1.0],
            "cutoff": float(floats.get("_Cutoff", 0.5)),
            "alphaClip": float(floats.get("_AlphaClip", 0.0)) > 0.5,
            "smoothness": smoothness, "metallic": metallic,
            "cull": int(floats.get("_Cull", 2.0)),
            "textureBindings": [{"property": key,
                                 "type": env.m_Texture.read().object_reader.type.name,
                                 "source": env.m_Texture.read().object_reader.assets_file.name,
                                 "pathId": str(env.m_Texture.read().object_reader.path_id)}
                                for key, env in tex_envs.items() if env.m_Texture.path_id
                                and env.m_Texture.read().object_reader.type.name in ("Texture2D", "Texture2DArray")],
        }
        self.materials[path] = record
        return path

    def renderer(self, component, mesh_pointer) -> dict:
        renderer = component.read()
        batch = renderer.m_StaticBatchInfo if hasattr(renderer, "m_StaticBatchInfo") else None
        lightmap_index = int(getattr(renderer, "m_LightmapIndex", 65535))
        lightmap_offset = getattr(renderer, "m_LightmapTilingOffset", None)
        lightmapped = 0 <= lightmap_index < 65535
        return {
            "mesh": self.save_mesh(mesh_pointer, require_binary=lightmapped),
            "materials": [self.save_material(ptr) for ptr in renderer.m_Materials],
            "enabled": bool(renderer.m_Enabled),
            "castShadows": int(renderer.m_CastShadows),
            "receiveShadows": bool(renderer.m_ReceiveShadows),
            "staticFirst": int(batch.firstSubMesh) if batch and batch.subMeshCount else -1,
            "staticCount": int(batch.subMeshCount) if batch else 0,
            "skinned": component.type.name == "SkinnedMeshRenderer",
            "lightmapIndex": lightmap_index if lightmapped else -1,
            "lightmapOffset": [float(lightmap_offset.x), float(lightmap_offset.y),
                               float(lightmap_offset.z), float(lightmap_offset.w)]
                              if lightmapped and lightmap_offset else [1.0, 1.0, 0.0, 0.0],
        }

    def collider(self, pointer) -> dict:
        value = pointer.read()
        kind = pointer.type.name
        record = {"kind": kind, "enabled": bool(value.m_Enabled),
                  "trigger": bool(value.m_IsTrigger)}
        if hasattr(value, "m_Center"):
            record["center"] = vec3(value.m_Center)
        if kind == "BoxCollider":
            record["size"] = vec3(value.m_Size)
        elif kind == "SphereCollider":
            record["radius"] = float(value.m_Radius)
        elif kind == "CapsuleCollider":
            record.update(radius=float(value.m_Radius), height=float(value.m_Height),
                          direction=int(value.m_Direction))
        elif kind == "MeshCollider":
            record.update(mesh=self.save_mesh(value.m_Mesh), convex=bool(value.m_Convex))
        return record

    def scene(self, data: Path, index: int, original_path: str) -> dict:
        env = UnityPy.load(str(data / f"level{index}"))
        # Resolving a lightmap pointer can load a sharedassets file into env.
        # Freeze the level's object list first so those dependencies never
        # become duplicate scene GameObjects with colliding local path IDs.
        scene_objects = list(env.objects)
        lightmap_settings = next((obj.read() for obj in scene_objects
                                  if obj.type.name == "LightmapSettings"), None)
        render_settings = next((obj.read() for obj in scene_objects
                                if obj.type.name == "RenderSettings"), None)
        lightmaps = []
        if lightmap_settings:
            for entry in lightmap_settings.m_Lightmaps:
                color_path = self.save_lightmap(entry.m_Lightmap)
                direction_path = self.save_lightmap(entry.m_DirLightmap)
                color_data = self.lightmaps.get(color_path, {})
                direction_data = self.lightmaps.get(direction_path, {})
                lightmaps.append({"color": color_path,
                                  "direction": direction_path,
                                  "width": color_data.get("width", 0),
                                  "height": color_data.get("height", 0),
                                  "colorFormat": color_data.get("format", 0),
                                  "directionFormat": direction_data.get("format", 0)})
        lighting = {"lightmaps": lightmaps}
        if render_settings:
            probe = render_settings.m_AmbientProbe
            lighting.update({
                "ambientMode": int(render_settings.m_AmbientMode),
                "ambientSkyColor": color(render_settings.m_AmbientSkyColor),
                "ambientEquatorColor": color(render_settings.m_AmbientEquatorColor),
                "ambientGroundColor": color(render_settings.m_AmbientGroundColor),
                "ambientProbe": [float(getattr(probe,
                                 f"sh__{i}_" if i < 10 else f"sh_{i}_"))
                                 for i in range(27)] if probe else [],
                "fog": bool(render_settings.m_Fog),
                "fogColor": color(render_settings.m_FogColor),
                "fogDensity": float(render_settings.m_FogDensity),
                "fogMode": int(render_settings.m_FogMode),
                "fogStart": float(render_settings.m_LinearFogStart),
                "fogEnd": float(render_settings.m_LinearFogEnd),
            })
        objects = [obj for obj in scene_objects if obj.type.name == "GameObject"]
        transform_owner = {
            obj.path_id: obj.read().m_GameObject.path_id
            for obj in scene_objects if obj.type.name in ("Transform", "RectTransform")
        }
        nodes = []
        for obj in objects:
            go = obj.read()
            components = {}
            colliders = []
            for entry in go.m_Component:
                pointer = entry.component
                if pointer.type.name in ("BoxCollider", "SphereCollider", "CapsuleCollider", "MeshCollider"):
                    colliders.append(pointer)
                else:
                    components[pointer.type.name] = pointer
            transform_ptr = components.get("Transform") or components.get("RectTransform")
            if transform_ptr is None:
                continue
            tr = transform_ptr.read()
            parent = transform_owner.get(tr.m_Father.path_id, 0) if tr.m_Father else 0
            node = {
                "id": int(obj.path_id), "parent": int(parent), "name": go.m_Name,
                "active": bool(go.m_IsActive), "layer": int(go.m_Layer),
                "position": vec3(tr.m_LocalPosition),
                "rotation": quat(tr.m_LocalRotation),
                "scale": vec3(tr.m_LocalScale),
            }
            mesh_filter = components.get("MeshFilter")
            mesh_renderer = components.get("MeshRenderer")
            skinned = components.get("SkinnedMeshRenderer")
            if mesh_filter and mesh_renderer:
                node["renderer"] = self.renderer(mesh_renderer, mesh_filter.read().m_Mesh)
                node["hasRenderer"] = True
            elif skinned:
                node["renderer"] = self.renderer(skinned, skinned.read().m_Mesh)
                node["hasRenderer"] = True
            if "Light" in components:
                light = components["Light"].read()
                node["light"] = {
                    "type": int(light.m_Type), "enabled": bool(light.m_Enabled),
                    "color": color(light.m_Color), "intensity": float(light.m_Intensity),
                    "range": float(light.m_Range), "spotAngle": float(light.m_SpotAngle),
                    "innerSpotAngle": float(light.m_InnerSpotAngle),
                    "shadows": int(light.m_Shadows.m_Type),
                }
                node["hasLight"] = True
            if colliders:
                node["colliders"] = [self.collider(ptr) for ptr in colliders]
            nodes.append(node)
        return {"index": index, "source": original_path,
                "name": Path(original_path).stem, "lighting": lighting,
                "nodes": nodes,
                "stats": {"gameObjects": len(objects), "transforms": len(nodes),
                          "renderers": sum("renderer" in node for node in nodes),
                          "lights": sum("light" in node for node in nodes),
                          "colliders": sum(len(node.get("colliders", [])) for node in nodes)}}


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--data", type=Path, required=True)
    parser.add_argument("--project", type=Path, required=True)
    parser.add_argument("--levels", type=int, nargs="*", help="Optional level indices for inspection")
    parser.add_argument("--materials-only", action="store_true",
                        help="Refresh material metadata and arrays in the existing catalog; preserve scenes")
    args = parser.parse_args()
    data = args.data.resolve()
    project = args.project.resolve()
    if not (project / "Assets" / "_BlackveilStudy").is_dir():
        parser.error("project does not contain Assets/_BlackveilStudy")
    if args.materials_only:
        catalog_path = project / ASSET_ROOT / "OriginalScenes" / "Manifests" / "catalog.json"
        catalog = json.loads(catalog_path.read_text(encoding="utf-8"))
        extractor = Extractor(project)
        environments = {}
        for entry in catalog["materials"]:
            source = entry["source"]
            if source not in environments:
                environments[source] = UnityPy.load(str(data / source))
            env = environments[source]
            reader = next(obj for obj in env.objects
                          if obj.assets_file.name == source and obj.path_id == int(entry["pathId"]))
            extractor.save_material(reader)
        if extractor.failures:
            print(json.dumps(extractor.failures, indent=2), file=sys.stderr)
            return 2
        catalog["materials"] = list(extractor.materials.values())
        textures = {entry["path"]: entry for entry in catalog.get("textures", [])}
        textures.update(extractor.textures)
        catalog["textures"] = list(textures.values())
        catalog["textureArrays"] = list(extractor.texture_arrays.values())
        catalog["version"] = 2
        catalog_path.write_text(json.dumps(catalog, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
        print(f"Refreshed {len(extractor.materials)} materials, {len(extractor.texture_arrays)} texture arrays", flush=True)
        return 0
    settings = UnityPy.load(str(data / "globalgamemanagers"))
    build_settings = next(obj.read() for obj in settings.objects
                          if obj.type.name == "BuildSettings")
    selected = args.levels if args.levels is not None else list(range(len(build_settings.scenes)))
    extractor = Extractor(project)
    manifest_dir = project / ASSET_ROOT / "OriginalScenes" / "Manifests"
    manifest_dir.mkdir(parents=True, exist_ok=True)
    scene_index = []
    for index in selected:
        if index == 23:  # Cutscene_Intro is outside the requested scope.
            continue
        source = build_settings.scenes[index]
        try:
            record = extractor.scene(data, index, source)
            path = manifest_dir / f"level{index}.json"
            path.write_text(json.dumps(record, ensure_ascii=False, separators=(",", ":")),
                            encoding="utf-8")
            scene_index.append({"index": index, "name": record["name"],
                                "source": source, "manifest": path.relative_to(project).as_posix(),
                                **record["stats"]})
            print(f"level{index} {record['name']}: {record['stats']}", flush=True)
        except Exception as exc:
            extractor.failures.append({"scene": index, "error": str(exc)[:500]})
            print(f"level{index} FAILED: {exc}", file=sys.stderr, flush=True)
    catalog = {"version": 1, "scenes": scene_index,
               "meshes": list(extractor.meshes.values()),
               "textures": list(extractor.textures.values()),
               "textureArrays": list(extractor.texture_arrays.values()),
               "lightmaps": list(extractor.lightmaps.values()),
               "materials": list(extractor.materials.values()),
               "failures": extractor.failures, "skipped": extractor.skipped}
    catalog_path = manifest_dir / "catalog.json"
    catalog_path.write_text(json.dumps(catalog, ensure_ascii=False, separators=(",", ":")),
                            encoding="utf-8")
    print(f"catalog: {len(scene_index)} scenes, {len(extractor.meshes)} meshes, "
          f"{len(extractor.textures)} textures, {len(extractor.lightmaps)} lightmaps, "
          f"{len(extractor.materials)} materials, "
          f"{len(extractor.failures)} failures, {len(extractor.skipped)} skipped", flush=True)
    return 0 if not extractor.failures else 2


if __name__ == "__main__":
    raise SystemExit(main())

"""Extract source camera and character control parameters without executing game code."""

import argparse
import hashlib
import json
from pathlib import Path

from original_typetree import create_generator, read_behaviour, read_behaviour_prefix
import UnityPy


def vector(value):
    return [float(value.x), float(value.y), float(value.z)]


def rotation(value):
    return [float(value.x), float(value.y), float(value.z), float(value.w)]


def extract(data: Path):
    source = data / "resources.assets"
    env = UnityPy.load(str(source))
    objects = list(env.objects)
    generator = create_generator(data, env.file.unity_version)
    game_objects = {obj.path_id: obj.read() for obj in objects if obj.type.name == "GameObject"}
    transforms = {obj.path_id: obj.read() for obj in objects if obj.type.name == "Transform"}
    owners = {tr.m_GameObject.path_id: key for key, tr in transforms.items()}
    script_cache = {}

    def object_path(go_id):
        names = []
        visited = set()
        while go_id in game_objects and go_id not in visited:
            visited.add(go_id)
            names.append(game_objects[go_id].m_Name)
            tr = transforms.get(owners.get(go_id))
            if not tr or not tr.m_Father.path_id:
                break
            parent = transforms.get(tr.m_Father.path_id)
            if parent is None:
                break
            go_id = parent.m_GameObject.path_id
        return "/".join(reversed(names))

    result = {"source": str(source), "unityVersion": env.file.unity_version,
              "sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
              "method": "UnityPy + managed-assembly TypeTreeGenerator; strict full-byte decoding",
              "cameras": [], "controls": [], "networkConfig": None, "errors": []}
    for obj in objects:
        if obj.type.name == "Camera":
            camera = obj.read()
            go_id = camera.m_GameObject.path_id
            tr = transforms[owners[go_id]]
            result["cameras"].append({
                "pathId": obj.path_id, "objectPath": object_path(go_id), "type": "UnityEngine.Camera",
                "position": vector(tr.m_LocalPosition), "rotation": rotation(tr.m_LocalRotation),
                "values": {"fieldOfView": float(camera.field_of_view),
                           "nearClip": float(camera.near_clip_plane),
                           "farClip": float(camera.far_clip_plane),
                           "cullingMask": int(camera.m_CullingMask.m_Bits)}})
            continue
        if obj.type.name != "MonoBehaviour":
            continue
        head = obj.parse_monobehaviour_head()
        script_key = (head.m_Script.m_FileID, head.m_Script.path_id)
        if script_key not in script_cache:
            script = head.m_Script.read()
            script_cache[script_key] = ".".join(filter(None, (script.m_Namespace, script.m_ClassName)))
        name = script_cache[script_key]
        go_id = head.m_GameObject.path_id
        path = object_path(go_id)
        if name == "Fusion.NetworkProjectConfigAsset":
            full_name, values, consumed = read_behaviour_prefix(obj, generator, "Config")
            result["networkConfig"] = {
                "pathId": obj.path_id, "type": full_name,
                "method": "Explicit Config prefix only; subsequent managed prefab registry not decoded",
                "decodedByteRange": [0, consumed], "totalBytes": obj.byte_size,
                "values": values["Config"]}
            continue
        is_camera = name.startswith("Cinemachine.") and "PlayerCameras" in path
        is_control = (name == "RR.Game.Stats.Movement" or name.endswith("DashAbility") or
                      (name.startswith("RR.Game.Character.NetworkChampion") and
                       path in {"Blaze", "Beatrice", "Foxley", "Ironhorn", "Angelle", "Shameleon"}))
        if not is_camera and not is_control:
            continue
        try:
            full_name, values = read_behaviour(obj, generator)
            values.pop("m_Script", None)
            values.pop("m_GameObject", None)
            tr = transforms.get(owners.get(go_id))
            item = {"pathId": obj.path_id, "objectPath": path, "type": full_name,
                    "position": vector(tr.m_LocalPosition) if tr else None,
                    "rotation": rotation(tr.m_LocalRotation) if tr else None, "values": values}
            follow_ref = values.get("m_Follow", {})
            if isinstance(follow_ref, dict) and follow_ref.get("m_FileID") == 0:
                follow_tr = transforms.get(follow_ref.get("m_PathID"))
                if follow_tr:
                    item["followTarget"] = {
                        "pathId": follow_ref["m_PathID"],
                        "objectPath": object_path(follow_tr.m_GameObject.path_id),
                        "position": vector(follow_tr.m_LocalPosition),
                        "rotation": rotation(follow_tr.m_LocalRotation)}
            result["cameras" if is_camera else "controls"].append(item)
        except Exception as error:
            result["errors"].append({"pathId": obj.path_id, "objectPath": path,
                                     "type": name, "error": str(error)})
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--data", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = extract(args.data)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"{len(result['cameras'])} camera components; {len(result['controls'])} control components; "
          f"{len(result['errors'])} decode errors")


if __name__ == "__main__":
    main()

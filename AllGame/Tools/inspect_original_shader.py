"""Inspect original shader bytecode and material properties without target execution."""
import argparse
import ctypes
import hashlib
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "Temp/PythonDeps"))
import UnityPy
from UnityPy.helpers.CompressionHelper import decompress_lz4
from UnityPy.export.ShaderConverter import ShaderProgram
from UnityPy.streams import EndianBinaryReader


def disassemble(code):
    compiler = ctypes.WinDLL("d3dcompiler_47.dll")
    blob = ctypes.c_void_p()
    function = compiler.D3DDisassemble
    function.argtypes = [ctypes.c_void_p, ctypes.c_size_t, ctypes.c_uint,
                         ctypes.c_char_p, ctypes.POINTER(ctypes.c_void_p)]
    function.restype = ctypes.c_long
    status = function(code, len(code), 0, None, ctypes.byref(blob))
    if status < 0:
        raise OSError(f"D3DDisassemble failed {status:#x}")
    table = ctypes.cast(blob, ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
    pointer = ctypes.WINFUNCTYPE(ctypes.c_void_p, ctypes.c_void_p)(table[3])(blob)
    size = ctypes.WINFUNCTYPE(ctypes.c_size_t, ctypes.c_void_p)(table[4])(blob)
    result = ctypes.string_at(pointer, size).decode("utf-8", errors="replace")
    ctypes.WINFUNCTYPE(ctypes.c_ulong, ctypes.c_void_p)(table[2])(blob)
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--data", type=Path, required=True)
    parser.add_argument("--asset", required=True)
    parser.add_argument("--material", type=int, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    env = UnityPy.load(str(args.data / args.asset))
    material = next(o.read() for o in list(env.objects) if o.path_id == args.material)
    shader = material.m_Shader.read()
    args.output.mkdir(parents=True, exist_ok=True)
    metadata = {"material": material.m_Name, "source": args.asset,
                "pathId": args.material, "shader": shader.m_ParsedForm.m_Name,
                "floats": dict(material.m_SavedProperties.m_Floats),
                "colors": {k: [v.r, v.g, v.b, v.a]
                           for k, v in material.m_SavedProperties.m_Colors},
                "textures": [{"property": k, "pathId": v.m_Texture.path_id,
                    "source": v.m_Texture.read().object_reader.assets_file.name,
                    "name": v.m_Texture.read().m_Name,
                    "type": v.m_Texture.type.name}
                    for k, v in material.m_SavedProperties.m_TexEnvs if v.m_Texture.path_id],
                "programs": []}
    index = shader.platforms.index(4)
    offset = shader.offsets[index][0]
    packed = bytes(shader.compressedBlob)[offset:offset + shader.compressedLengths[index][0]]
    decoded = decompress_lz4(packed, shader.decompressedLengths[index][0])
    program = ShaderProgram(EndianBinaryReader(decoded, endian="<"), shader.object_reader.version)
    for i, sub in enumerate(program.m_SubPrograms):
        if "Pixel" not in sub.m_ProgramType.name:
            continue
        code = bytes(sub.m_ProgramCode)
        start = code.find(b"DXBC")
        if start < 0:
            continue
        code = code[start:]
        keywords = sub.m_Keywords
        # Keep all variant identities; material-only surface math can be read from
        # the first two variants, without dumping megabytes of lighting variants.
        metadata["programs"].append({"index": i, "keywords": keywords,
                                      "sha256": hashlib.sha256(code).hexdigest()})
        if len(metadata["programs"]) <= 2:
            (args.output / f"pixel_{i}.asm").write_text(disassemble(code), encoding="utf-8")
    (args.output / "material_shader.json").write_text(json.dumps(metadata, indent=2), encoding="utf-8")
    # Resource and cbuffer bindings contain the property names stripped from DXBC.
    passes = []
    for ss in shader.m_ParsedForm.m_SubShaders:
        for ps in ss.m_Passes:
            passes.append(repr(ps))
    (args.output / "bindings.txt").write_text("\n".join(passes), encoding="utf-8")
    print(material.m_Name, shader.m_ParsedForm.m_Name, len(metadata["programs"]), "pixel variants")


if __name__ == "__main__":
    main()

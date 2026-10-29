"""Compile terrain D3D11 HLSL against local URP headers without launching Unity."""
import ctypes as C
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parent.parent
buffers = {}
paths = {}
OPEN = C.WINFUNCTYPE(C.c_long, C.c_void_p, C.c_int, C.c_char_p, C.c_void_p,
                    C.POINTER(C.c_void_p), C.POINTER(C.c_uint))
CLOSE = C.WINFUNCTYPE(C.c_long, C.c_void_p, C.c_void_p)


@OPEN
def open_include(this, kind, name, parent, output, length):
    try:
        value = name.decode()
        if value.startswith("Packages/"):
            _, package, rest = value.split("/", 2)
            directory = next((ROOT / "Library/PackageCache").glob(package + "@*"))
            path = directory / rest
        else:
            path = paths[parent].parent / value
        data = path.read_bytes()
        buffer = C.create_string_buffer(data)
        address = C.addressof(buffer)
        buffers[address] = buffer
        paths[address] = path
        output[0] = address
        length[0] = len(data)
        return 0
    except Exception as exc:
        print("INCLUDE ERROR", name, exc)
        return -2147467259


@CLOSE
def close_include(this, data):
    return 0


def blob_text(blob):
    if not blob.value:
        return ""
    vtable = C.cast(blob, C.POINTER(C.POINTER(C.c_void_p))).contents
    pointer = C.WINFUNCTYPE(C.c_void_p, C.c_void_p)(vtable[3])(blob)
    size = C.WINFUNCTYPE(C.c_size_t, C.c_void_p)(vtable[4])(blob)
    text = C.string_at(pointer, size).decode(errors="replace")
    C.WINFUNCTYPE(C.c_ulong, C.c_void_p)(vtable[2])(blob)
    return text


def main():
    shader = ROOT / "Assets/_BlackveilStudy/Shaders/OriginalTerrainSplatmap.shader"
    code = shader.read_text().split("HLSLPROGRAM", 1)[1].split("ENDHLSL", 1)[0]
    code = re.sub(r"^\s*#pragma.*$", "", code, flags=re.MULTILINE)
    table = (C.c_void_p * 2)(C.cast(open_include, C.c_void_p), C.cast(close_include, C.c_void_p))
    interface = C.c_void_p(C.addressof(table))
    compiler = C.WinDLL("d3dcompiler_47.dll").D3DCompile
    compiler.argtypes = [C.c_void_p, C.c_size_t, C.c_char_p, C.c_void_p, C.c_void_p,
                        C.c_char_p, C.c_char_p, C.c_uint, C.c_uint,
                        C.POINTER(C.c_void_p), C.POINTER(C.c_void_p)]
    compiler.restype = C.c_long
    variants = {"base": [], "lightmap": ["LIGHTMAP_ON", "DIRLIGHTMAP_COMBINED"],
                "forward_plus": ["_FORWARD_PLUS", "_MAIN_LIGHT_SHADOWS", "_ADDITIONAL_LIGHT_SHADOWS"]}
    failed = False
    for variant, keywords in variants.items():
        for entry, target, stage in [("TerrainVertex", "vs_5_0", "SHADER_STAGE_VERTEX"),
                                     ("TerrainFragment", "ps_5_0", "SHADER_STAGE_FRAGMENT")]:
            prefix = "#define SHADER_API_D3D11 1\n#define UNITY_COMPILER_HLSL 1\n#define SHADER_TARGET 45\n#define UNITY_VERSION 202230\n"
            prefix += "\n".join("#define " + define + " 1" for define in [stage, *keywords]) + "\n"
            source = (prefix + code).encode()
            output, errors = C.c_void_p(), C.c_void_p()
            result = compiler(source, len(source), str(shader).encode(), None, C.byref(interface),
                entry.encode(), target.encode(), 1 << 12, 0, C.byref(output), C.byref(errors))
            print(variant, entry, result, blob_text(errors))
            if output.value:
                vtable = C.cast(output, C.POINTER(C.POINTER(C.c_void_p))).contents
                C.WINFUNCTYPE(C.c_ulong, C.c_void_p)(vtable[2])(output)
            failed |= result < 0
    return 1 if failed else 0


if __name__ == "__main__":
    raise SystemExit(main())

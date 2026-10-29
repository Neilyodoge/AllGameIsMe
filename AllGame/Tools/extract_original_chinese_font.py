"""Export the original build's NotoSansSC-Regular font for Chinese runtime UI."""
import argparse
import hashlib
import sys
from pathlib import Path


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--data", type=Path, required=True, help="Original RoB_Data folder")
    parser.add_argument("--project", type=Path, required=True, help="Unity project root")
    args = parser.parse_args()
    sys.path.insert(0, str(args.project / "Temp/PythonDeps"))
    import UnityPy

    source = args.data / "sharedassets0.assets"
    env = UnityPy.load(str(source))
    original = next(obj for obj in env.objects if obj.path_id == 2113 and obj.type.name == "Font")
    font = original.read()
    if font.m_Name != "NotoSansSC-Regular":
        raise ValueError("Unexpected original Font at path_id 2113")
    data = bytes(font.m_FontData)
    if len(data) != 10560616 or data[:4] != b"\x00\x01\x00\x00":
        raise ValueError("Original Chinese font data is incomplete")
    target = args.project / "Assets/_BlackveilStudy/Resources/Fonts/NotoSansSC-Regular.ttf"
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.exists() and target.read_bytes() != data:
        raise ValueError(f"Existing font differs: {target}")
    target.write_bytes(data)
    print(f"{target}: {len(data)} bytes, SHA-256 {hashlib.sha256(data).hexdigest()}, source sharedassets0.assets/2113")


if __name__ == "__main__":
    main()

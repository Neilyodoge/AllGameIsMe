"""Extract the guide scene's original post-process LUT without other game assets."""

from pathlib import Path
import sys

PROJECT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(PROJECT / "Tools"))
import original_typetree  # noqa: F401 - registers the bundled UnityPy path
import UnityPy

SOURCE = Path(r"D:\game\steam\steamapps\common\Escape from Duckov\Duckov_Data")
OUTPUT = (PROJECT / "Assets/_DuckovStudy/Art/OriginalScenes/Textures"
          / "sharedassets0.assets/36.png")

environment = UnityPy.load(str(SOURCE / "sharedassets0.assets"))
assets = next(iter(environment.files.values()))
texture = assets.objects[36].read()
if texture.m_Name != "LUT_VisionX" or texture.m_Width != 1024 or texture.m_Height != 32:
    raise ValueError("Unexpected source LUT; inspect sharedassets0.assets path_id 36")
OUTPUT.parent.mkdir(parents=True, exist_ok=True)
texture.image.save(OUTPUT)
print(f"Extracted {texture.m_Name}: sharedassets0.assets/36 -> {OUTPUT}")

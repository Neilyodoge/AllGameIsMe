"""Reproducible visual restoration after extract_cult_scenes.py/extract_cult_spine.py."""
import hashlib
import json
import shutil
import subprocess
import sys
from pathlib import Path
from cult_catalog import DATA

ROOT = Path(__file__).resolve().parent.parent
if __name__ == '__main__':
    for script in ['inspect_cult_render_source.py','restore_cult_dynamic_render.py',
                   'restore_cult_spriteshapes.py','prepare_cult_render_bindings.py',
                   'stage_cult_post_shaders.py']:
        subprocess.run([sys.executable,'-X','utf8',str(ROOT/'Tools'/script)],check=True,cwd=ROOT)
    folder = ROOT/'Assets/Plugins/CultSpriteShape'
    folder.mkdir(exist_ok=True,parents=True)
    deps = []
    for name in ['Unity.2D.Common.Runtime.dll','Unity.2D.SpriteShape.Runtime.dll']:
        src = DATA/'Managed'/name
        shutil.copy2(src,folder/name)
        deps.append({'file':name,'source':str(src),'sha256':hashlib.sha256(src.read_bytes()).hexdigest()})
    (ROOT/'Assets/_CultOfTheLambStudy/Documentation/Source/original_runtime_dependencies.json').write_text(
        json.dumps(deps,indent=2),encoding='utf-8')

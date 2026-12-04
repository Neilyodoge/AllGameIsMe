"""Reproducible selective Gujian3 recovery. Run from the Unity project root."""
import sys,json,urllib.request,hashlib,xml.etree.ElementTree as ET
from pathlib import Path
from zfs_source import ROOT,WORK,catalog,extract

def main():
 reference=WORK/'Reference/src_GuJian3Tool_Program.cs';reference.parent.mkdir(parents=True,exist_ok=True)
 if not reference.exists():
  urllib.request.urlretrieve('https://raw.githubusercontent.com/Kaplas80/GuJian3Manager/main/src/GuJian3Tool/Program.cs',reference)
 from xxx_data import xml
 entries=catalog();original=ROOT/'RecoveredArt/Gujian3/Original';source='asset/maps/m02/elems.xxx';text=xml(source);(WORK/'m02_elems.xml').write_text(text,encoding='utf8')
 scene=ET.fromstring(text);avatar=ET.fromstring(xml('asset/avatar/actor1_default.avatar'))
 names={source,'asset/maps/m02/params.xml','asset/avatar/actor1_default.avatar','asset/characters/actor1/actor1.hks'}
 names.update('asset/'+node.text.replace('\\','/') for node in scene.find('files'))
 names.update('asset/'+node.get('file') for node in avatar if node.get('file'))
 manifest=[]
 for name in sorted(names):
  p=extract(name,original,entries);manifest.append(dict(source=name,**entries[name],size=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
 (WORK/'selected_sources.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
 import prepare_assets
 import convert_cubes
 print('Ready for Gujian3Importer in Unity Editor. No game installation files were modified.')
if __name__=='__main__':main()

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace AllGame.SinkingStar.Editor {
[InitializeOnLoad]
internal static class GalleryFullResolution {
 [Serializable] class Entry {public string name;public int pack,offset,length,size;}
 [Serializable] class Index {public Entry[] entries;}
 static readonly string directory=Path.GetFullPath("Reconstruction/OrderOfTheSinkingStar/原尺寸纹理库");
 static Dictionary<string,Entry> entries; static Dictionary<string,SinkingStarGallery.Raw> maps;
 static MeshRenderer active;static Texture2D texture;
 static GalleryFullResolution(){Selection.selectionChanged+=Selected;AssemblyReloadEvents.beforeAssemblyReload+=Clear;EditorSceneManager.sceneClosing+=(s,r)=>{if(active && active.gameObject.scene==s)Clear();};}
 public static string Status {get;private set;}
 public static string ActiveName=>active?active.name:"";
 static void Clear(){if(active)active.SetPropertyBlock(null);active=null;if(texture)UnityEngine.Object.DestroyImmediate(texture);texture=null;Status=null;}
 public static void Selected(){
  var g=Selection.activeGameObject;Clear();if(!g||g.scene.path!=SinkingStarGallery.PathName)return;
  var renderer=g.GetComponent<MeshRenderer>();if(!renderer||!renderer.sharedMaterial||renderer.sharedMaterial.shader.name!="AllGame/SinkingStar/LookDev/Raw"||renderer.sharedMaterial.GetFloat("_Sign")>.5f)return;
  try{
   if(entries==null){entries=JsonUtility.FromJson<Index>(File.ReadAllText(Path.Combine(directory,"index.json"))).entries.ToDictionary(x=>x.name);maps=SinkingStarGallery.Read().raw.ToDictionary(x=>x.name);}
   if(!entries.TryGetValue(g.name,out var e)||!maps.TryGetValue(g.name,out var map))return;
   byte[] bytes=new byte[e.size];using(var f=File.OpenRead(Path.Combine(directory,"maps-"+e.pack.ToString("D3")+".bin"))){f.Position=e.offset;
    using(var z=new DeflateStream(f,CompressionMode.Decompress)){int read=0;while(read<bytes.Length){int n=z.Read(bytes,read,bytes.Length-read);if(n==0)throw new EndOfStreamException(g.name);read+=n;}}
   }
   var format=map.fmt==0?TextureFormat.DXT1:map.fmt==1?TextureFormat.DXT5:map.fmt==2?TextureFormat.BC4:map.fmt==3?TextureFormat.BC5:TextureFormat.RGBA32;
   if(!SystemInfo.SupportsTextureFormat(format))throw new NotSupportedException(format.ToString());
   texture=new Texture2D(map.width,map.height,format,false,map.fmt==2||map.fmt==3){name=g.name+" · 原尺寸",hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
   texture.LoadRawTextureData(bytes);texture.Apply(false,true);
   var r=SinkingStarGallery.Rect(map.slot);var block=new MaterialPropertyBlock();block.SetTexture("_Page",texture);
   block.SetVector("_SourceUV",new Vector4(1/r.x,-1/r.y,-r.z/r.x,1+r.w/r.y));block.SetFloat("_SourceKind",map.fmt==2?1:map.fmt==3?2:0);active=renderer;active.SetPropertyBlock(block);
   Status="已显示原尺寸  "+map.width+" × "+map.height;SceneView.RepaintAll();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
  }catch(Exception ex){Clear();Status="原尺寸未载入："+ex.Message;Debug.LogWarning(Status);}
 }
}
}

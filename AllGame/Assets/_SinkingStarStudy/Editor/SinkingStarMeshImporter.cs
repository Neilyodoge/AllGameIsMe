using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.AssetImporters;
namespace AllGame.SinkingStar.Editor {
 [ScriptedImporter(2,"ssmesh")]
 public sealed class SinkingStarMeshImporter : ScriptedImporter {
  public override void OnImportAsset(AssetImportContext ctx){
   using(var b=new BinaryReader(new BufferedStream(File.OpenRead(ctx.assetPath)))){
    uint sig=b.ReadUInt32();bool full=sig==0x324d5353;if(!full&&sig!=0x314d5353)throw new InvalidDataException("Mesh header");
    int v=b.ReadInt32(),i=b.ReadInt32(),s=b.ReadInt32();if(v<1||i<1||s<1||16L+(full?56L:20L)*v+4L*i+4L*s!=b.BaseStream.Length)throw new InvalidDataException("Mesh size");
    var pos=new Vector3[v];var uv=new Vector2[v];var idx=new int[i];for(int j=0;j<v;j++)pos[j]=V3(b);for(int j=0;j<v;j++)uv[j]=V2(b);
    for(int j=0;j<i;j+=3){idx[j]=b.ReadInt32();idx[j+2]=b.ReadInt32();idx[j+1]=b.ReadInt32();}
    var m=new Mesh{name=Path.GetFileNameWithoutExtension(ctx.assetPath),indexFormat=v>65535?IndexFormat.UInt32:IndexFormat.UInt16};m.vertices=pos;m.uv=uv;m.subMeshCount=s;
    int at=0;for(int j=0;j<s;j++){int count=b.ReadInt32();m.SetIndices(idx,at,count,MeshTopology.Triangles,j,false);at+=count;}if(at!=i)throw new InvalidDataException("Indices");
    if(full){var ns=new Vector3[v];var ts=new Vector4[v];var uv2=new Vector2[v];var cols=new Color32[v]; for(int j=0;j<v;j++)ns[j]=V3(b).normalized;for(int j=0;j<v;j++){var t=V3(b).normalized;ts[j]=new Vector4(t.x,t.y,t.z,1);} for(int j=0;j<v;j++)uv2[j]=V2(b);for(int j=0;j<v;j++)cols[j]=new Color32(b.ReadByte(),b.ReadByte(),b.ReadByte(),b.ReadByte());m.normals=ns;m.tangents=ts;m.uv2=uv2;m.colors32=cols;}
    else m.RecalculateNormals();m.RecalculateBounds();ctx.AddObjectToAsset("mesh",m);ctx.SetMainObject(m);
   }
  }
  private static Vector3 V3(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
  private static Vector2 V2(BinaryReader r)=>new Vector2(r.ReadSingle(),r.ReadSingle());
 }
 [ScriptedImporter(1,"sstable")]
 public sealed class SinkingStarLookupImporter:ScriptedImporter {
  public override void OnImportAsset(AssetImportContext ctx){
   using(var b=new BinaryReader(File.OpenRead(ctx.assetPath))){uint sig=b.ReadUInt32();int w=b.ReadInt32(),h=b.ReadInt32();bool paint=sig==0x31544e50;if(!paint&&sig!=0x31524448)throw new InvalidDataException();
    var tex=new Texture2D(w,h,paint?TextureFormat.RGBA32:TextureFormat.BC6H,false,true){name=Path.GetFileNameWithoutExtension(ctx.assetPath),wrapMode=TextureWrapMode.Clamp,filterMode=paint?FilterMode.Point:FilterMode.Bilinear};
    tex.LoadRawTextureData(b.ReadBytes((int)(b.BaseStream.Length-b.BaseStream.Position)));tex.Apply(false,true);ctx.AddObjectToAsset("lookup",tex);ctx.SetMainObject(tex);}
  }
 }
 internal sealed class SurfaceTextureImporter:UnityEditor.AssetPostprocessor{
  private void OnPreprocessTexture(){if(!assetPath.StartsWith("Assets/_SinkingStarStudy/Textures/Lin_"))return;var t=(UnityEditor.TextureImporter)assetImporter;t.sRGBTexture=false;t.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed;}
 }
}

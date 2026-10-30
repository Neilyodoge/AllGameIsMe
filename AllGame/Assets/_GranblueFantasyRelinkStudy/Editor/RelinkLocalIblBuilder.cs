using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace GranblueStudy {
public static class RelinkLocalIblBuilder {
 const string Root="Assets/_GranblueFantasyRelinkStudy";
 [MenuItem("碧蓝幻想/对照/恢复弗尔卡烘焙局部环境光")]
 public static void Apply(){
  if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=RelinkFolcaBuilder.ScenePath)throw new InvalidOperationException("请先打开弗尔卡主城。");
  var rows=JObject.Parse(File.ReadAllText(Root+"/Documentation/Folca/local_ibl.json"))["probes"].Where(r=>(string)r["scene"]=="layout/pc00/redtown_localibl_00.scene.json").ToArray();
  var obj=UnityEngine.Object.FindObjectOfType<RelinkLocalIbl>();if(!obj)obj=new GameObject("弗尔卡·原版烘焙局部环境光").AddComponent<RelinkLocalIbl>();
  obj.irradiance=Array(rows,"diffuse");obj.specular=Array(rows,"specular");
  obj.brdf=Brdf();
  obj.probes=rows.Select((r,i)=>{
   var a=r["worldMatrix"].Values<float>().ToArray();var m=new Matrix4x4(new Vector4(a[0],a[1],a[2],a[3]),new Vector4(a[4],a[5],a[6],a[7]),new Vector4(a[8],a[9],a[10],a[11]),new Vector4(a[12],a[13],a[14],a[15]));
   var inv=m.inverse;var color=r["diffuse"].Values<float>().ToArray();var spec=r["specular"].Values<float>().ToArray();float intensity=(float)r["intensity"],specIntensity=intensity*(float)r["specularIntensity"];
   return new RelinkLocalIbl.Probe{inverseX=inv.GetRow(0),inverseY=inv.GetRow(1),inverseZ=inv.GetRow(2),centerAndSlice=new Vector4(a[12],a[13],a[14],i),diffuseAndBlend=new Vector4(color[0]*intensity,color[1]*intensity,color[2]*intensity,(float)r["blend"]),specularAndRoughness=new Vector4(color[0]*spec[0]*specIntensity,color[1]*spec[1]*specIntensity,color[2]*spec[2]*specIntensity,(float)r["roughnessOffset"])};
  }).ToArray();
  obj.Rebuild();EditorUtility.SetDirty(obj);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(obj.gameObject.scene);AssetDatabase.SaveAssets();
 }
 static Texture2D Brdf(){
  string path=Root+"/Rendering/弗尔卡·原版BRDF.asset";var current=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(current)return current;
  var bytes=File.ReadAllBytes(Root+"/Art/LocalIBL/brdf.dds.bytes");
  int width=BitConverter.ToInt32(bytes,16),height=BitConverter.ToInt32(bytes,12);
  if(BitConverter.ToInt32(bytes,128)!=28||bytes.Length!=148+width*height*4)throw new InvalidDataException("BRDF 必须为原版 RGBA8 DDS");
  var pixels=new byte[width*height*4];Buffer.BlockCopy(bytes,148,pixels,0,pixels.Length);
  // Raw row order preserves the source numeric UV convention (Y = 1 - roughness).
  var tex=new Texture2D(width,height,TextureFormat.RGBA32,false,true){name="弗尔卡·原版BRDF",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
  tex.LoadRawTextureData(pixels);tex.Apply(false,true);AssetDatabase.CreateAsset(tex,path);return tex;
 }
 static CubemapArray Array(JToken[] rows,string role){
  string path=Root+"/Rendering/弗尔卡·局部环境光_"+role+".asset";var current=AssetDatabase.LoadAssetAtPath<CubemapArray>(path);if(current&&current.cubemapCount==rows.Length)return current;
  var first=File.ReadAllBytes((string)rows[0][role+"File"]);int size=BitConverter.ToInt32(first,16),mips=BitConverter.ToInt32(first,28);
  var array=new CubemapArray(size,rows.Length,TextureFormat.BC6H,mips>1){name="弗尔卡·原版局部环境光_"+role,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
  for(int index=0;index<rows.Length;index++){
   var bytes=File.ReadAllBytes((string)rows[index][role+"File"]);
   if(BitConverter.ToInt32(bytes,128)!=95||BitConverter.ToInt32(bytes,16)!=size||BitConverter.ToInt32(bytes,28)!=mips)throw new InvalidDataException("局部 IBL 格式不一致");
   int offset=148;
   for(int face=0;face<6;face++)for(int mip=0;mip<mips;mip++){
    int w=Mathf.Max(1,size>>mip),length=Mathf.Max(1,(w+3)/4)*Mathf.Max(1,(w+3)/4)*16;
    var data=new byte[length];Buffer.BlockCopy(bytes,offset,data,0,length);array.SetPixelData(data,mip,(CubemapFace)face,index);offset+=length;
   }
  }
  array.Apply(false,false);if(current){EditorUtility.CopySerialized(array,current);UnityEngine.Object.DestroyImmediate(array);return current;}
  AssetDatabase.CreateAsset(array,path);return array;
 }
}
}

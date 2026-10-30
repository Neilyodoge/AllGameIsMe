using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
namespace GranblueStudy {
public static class RelinkSourceMaterials {
 const string Root="Assets/_GranblueFantasyRelinkStudy";
 // MMat shadow_type=0 explicitly excludes the material from source shadow rendering.
 public static int ApplySourceShadowFlags(){
  int count=0;
  var data=JObject.Parse(File.ReadAllText(Root+"/Documentation/Folca/unity_import.json"));
  foreach(var row in data["materials"]){
   var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Art/Materials/"+(string)row["name"]+".mat");
   if(!material)continue;
   if(((int)row["shader"]==4||(int)row["shader"]==6)&&material.shader.name=="Universal Render Pipeline/Lit")material.shader=Shader.Find("GranblueStudy/SourceCharacterLit");
   bool cast=(int)row["shader"]==27 || (int)row["shadow"]!=0;
   // URP Lit's ShaderGUI restores its ShadowCaster after reload unless the shader
   // exposes _CastShadows. This wrapper retains the exact URP property/pass layout.
   if(!cast&&material.shader.name=="Universal Render Pipeline/Lit")material.shader=Shader.Find("GranblueStudy/SourceLitShadowControl");
   if(material.HasProperty("_CastShadows"))material.SetFloat("_CastShadows",cast?1:0);
   if(material.GetShaderPassEnabled("ShadowCaster")==cast){EditorUtility.SetDirty(material);continue;}
   material.SetShaderPassEnabled("ShadowCaster",cast);EditorUtility.SetDirty(material);count++;
  }
  return count;
 }
 static float F(JToken p,string name,float fallback=0){return p[name]!=null?(float)p[name]:fallback;}
 static Vector4 V(JToken p,string name,Vector4 fallback){var a=p[name] as JArray;if(a==null)return fallback;var x=a.Values<float>().ToArray();return new Vector4(x.Length>0?x[0]:0,x.Length>1?x[1]:0,x.Length>2?x[2]:0,x.Length>3?x[3]:0);}
 static Texture2D Texture(JToken t,string hash){string path=(string)t[hash];return string.IsNullOrEmpty(path)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
 static void Tex(Material m,string prop,JToken t,string hash){m.SetTexture(prop,Texture(t,hash));}
 [MenuItem("碧蓝幻想/恢复原版环境材质参数")]
 public static int Apply(){
  string path=Root+"/Documentation/Folca/render_materials.json";if(!File.Exists(path))return 0;
  var rows=JArray.Parse(File.ReadAllText(path));var shader=Shader.Find("GranblueStudy/SourceEnvironment");if(!shader)throw new Exception("缺少原版环境材质 Shader");
  int count=0;foreach(var row in rows){
   var m=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Art/Materials/"+(string)row["name"]+".mat");if(!m)continue;
   int kind=(int)row["kind"];var p=row["parameters"];var t=row["textures"];
   if(kind==5){ApplyMetal(m,p,t);EditorUtility.SetDirty(m);count++;continue;}
   if(kind==19){
    m.shader=shader;m.shaderKeywords=Array.Empty<string>();m.enableInstancing=true;
    bool alpha=(bool)row["alphaClip"];m.SetFloat("_AlphaClip",alpha?1:0);m.SetFloat("_Cutoff",alpha?.5f:0);
    m.SetFloat("_Cull",F(p,"g_TwoSided")>.5f?0:2);m.SetFloat("_Layered",0);
    m.SetFloat("_FlipBackNormal",F(p,"g_IsBackFaceReverseNormal"));m.SetFloat("_UseVertexOcclusion",0);
    m.SetFloat("_UseUV2",F(p,"g_UV2Use"));
    // The source overrides RGB only. Alpha must still come from the original foliage texture.
    Tex(m,"_BaseMap",t,"3f2b4d59");Tex(m,"_BumpMap",t,"adba7c37");Tex(m,"_SourceMask",t,"63c1ed71");
    m.SetVector("_Uv0",new Vector4(1,1,0,0));m.SetVector("_MapScale",new Vector4(1,1,1,0));m.SetVector("_Scroll",Vector4.zero);
    var color=V(p,"g_AlbedoColor",Vector4.one);m.SetVector("_BaseColor",new Vector4(color.x,color.y,color.z,1));
    m.SetVector("_BaseOverrides",new Vector4(F(p,"g_bAlbedoOverWrite"),F(p,"g_bMetalicOverWrite"),0,F(p,"g_UseNormalMap")));
    m.SetVector("_MaterialValues",new Vector4(0,1,0,1));
    m.renderQueue=alpha?2450:2000;if(alpha)m.EnableKeyword("_ALPHATEST_ON");
    EditorUtility.SetDirty(m);count++;continue;
   }
   bool layered=kind==22||kind==23;m.shader=shader;m.SetFloat("_UseUV2",0);m.shaderKeywords=Array.Empty<string>();m.enableInstancing=true;m.SetFloat("_Layered",layered?1:0);
   m.SetVector("_WetParams",new Vector4(F(p,"g_IsWet"),F(p,"g_WetVetexColorIndex",3),F(p,"g_WetAlbedo",1),F(p,"g_Wetroughness",1)));
   m.SetFloat("_WetNormal",F(p,"g_WetNormal",1));
   bool clip=(bool)row["alphaClip"];m.SetFloat("_AlphaClip",clip?1:0);m.SetFloat("_Cutoff",clip?(kind==26?.5f:.3f):0);m.SetFloat("_Cull",(bool)row["twoSided"]?0:2);m.renderQueue=clip?2450:2000;if(clip)m.EnableKeyword("_ALPHATEST_ON");
   string suffix=layered?"0":"";Tex(m,"_BaseMap",t,layered?"7d82ddea":"3f2b4d59");Tex(m,"_BumpMap",t,layered?"b55d7961":"adba7c37");Tex(m,"_SourceMask",t,layered?"ae860ab0":"63c1ed71");
   Vector4 uv0=V(p,layered?"g_UVTile0":"g_UV1Tile",Vector4.one);uv0.z=F(p,layered?"g_UVRotateAngle0":"g_UV1RotateAngle");uv0.w=F(p,"g_IsUseWorldUV"+suffix);m.SetVector("_Uv0",uv0);
   var w0=V(p,"g_WorldUVTile"+suffix,Vector4.one);var w1=V(p,"g_WorldUVTile1",Vector4.one);m.SetVector("_WorldUV",new Vector4(w0.x,w0.y,w1.x,w1.y));
   var scroll=V(p,layered?"g_UVScrollSpeed1":"g_UV1ScrollSpeed",Vector4.zero);m.SetVector("_Scroll",layered?new Vector4(0,0,scroll.x,scroll.y):new Vector4(scroll.x,scroll.y,0,0));
   m.SetVector("_MapScale",layered?new Vector4(1,1,1,0):new Vector4(1+F(p,"g_UVTile_Albedo"),1+F(p,"g_UVTile_Normal"),1+F(p,"g_UVTile_MRO"),0));
   var c0=V(p,"g_OverrideAlbedoColor"+suffix,Vector4.one);m.SetVector("_BaseColor",new Vector4(c0.x,c0.y,c0.z,1));
   m.SetVector("_BaseOverrides",new Vector4(F(p,"g_IsOverrideAlbedo"+suffix),F(p,"g_IsUseOverrideMetallic"+suffix),F(p,"g_IsUseOverrideRoughness"+suffix),layered?1:F(p,"g_UseNormalMap")));
   m.SetFloat("_UseVertexOcclusion",F(p,"g_UseVertexOcclusion"));m.SetFloat("_FlipBackNormal",F(p,"g_InvertBackFaceNormal"));
   m.SetVector("_MaterialValues",new Vector4(layered?0:F(p,"g_OverrideMetallicValue"),F(p,"g_OverrideRoughnessValue"+suffix),0,F(p,"g_OverrideRoughnessValue1")));
   if(layered){
    Tex(m,"_LayerMap",t,"8fc0a070");Tex(m,"_LayerNormal",t,"fb542b74");Tex(m,"_LayerMask",t,"3069db65");
    var uv1=V(p,"g_UVTile1",Vector4.one);uv1.z=F(p,"g_UVRotateAngle1");uv1.w=F(p,"g_IsUseWorldUV1");m.SetVector("_Uv1",uv1);
    var c1=V(p,"g_OverrideAlbedoColor1",Vector4.one);m.SetVector("_LayerColor",new Vector4(c1.x,c1.y,c1.z,1));
    m.SetVector("_LayerOverrides",new Vector4(F(p,"g_IsOverrideAlbedo1"),F(p,"g_IsUseOverrideMetallic1"),F(p,"g_IsUseOverrideRoughness1"),1));
    m.SetVector("_BlendParams",new Vector4(F(p,"g_VertexColorIndex0"),F(p,"g_IsOcclusionAlpha0"),kind==23?0:F(p,"g_BaldRate0"),F(p,"g_BlendRatePower0",1)));
    m.SetVector("_UpBlend",new Vector4(F(p,"g_IsUpNormalAlpha0"),F(p,"g_UpNormalAlpha_Power0",1),F(p,"g_UseForceNormal0"),F(p,"g_NormalForce0",.5f)));
   }
   EditorUtility.SetDirty(m);count++;
  }
  ApplySourceShadowFlags();AssetDatabase.SaveAssets();return count;
 }
 static void ApplyMetal(Material m,JToken p,JToken t){
  m.shader=Shader.Find("GranblueStudy/SourceCharacterMetal");m.shaderKeywords=Array.Empty<string>();m.enableInstancing=true;
  Tex(m,"_BaseMap",t,"3f2b4d59");Tex(m,"_BumpMap",t,"adba7c37");Tex(m,"_MaskMap",t,"847a6cbd");Tex(m,"_Mask2",t,"6137ba13");Tex(m,"_SpecularLut",t,"69df53a1");Tex(m,"_EmissionMap",t,"5cdf6e8f");
  m.SetVector("_HatchingColor",V(p,"g_HatchingColor",Vector4.zero));
  var v=V(p,"g_VariationMulAlbedoColor",Vector4.one);v.w=F(p,"g_VariationMulRoughness",1);m.SetVector("_Variation0",v);
  v=V(p,"g_VariationMulAlbedoColor2",Vector4.one);v.w=F(p,"g_VariationMulRoughness2",1);m.SetVector("_Variation1",v);
  m.SetVector("_SourceFlags",new Vector4(F(p,"g_VariationEnable"),F(p,"g_EnableHatching"),F(p,"g_EnableSpecularColor"),F(p,"g_EnableFlatNormal")));
  m.SetVector("_RimEmission",new Vector4(F(p,"g_EnableRimLight"),F(p,"g_RimLightIntensity",1),F(p,"g_EnableEmissive"),F(p,"g_EmissiveIntensity",1)));
 }
}
}


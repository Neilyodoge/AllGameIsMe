using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class Gujian3MaterialRestore
{
    private const string Root=Gujian3Importer.Root;
    private const string Manifest="Reconstruction/Gujian3/Work/Converted/models.json";
    public const string ShaderName="Gujian3/原版材质适配";
    private static readonly Dictionary<string,string> Paths=new Dictionary<string,string>();
    private static string TexturePath(string stem)
    {
        if(Paths.TryGetValue(stem,out var path))return path;
        path=Directory.GetFiles(Root+"/Art/Textures",stem+"_*.png").SingleOrDefault()?.Replace('\\','/');
        if(path!=null)Paths[stem]=path;
        return path;
    }
    private static Texture2D Texture(string stem) {string p=TexturePath(stem);return p==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(p);}
    private static int Kind(Gujian3Importer.Model model,Gujian3Importer.MaterialData source)
    {
        string n=source.name.ToLowerInvariant();
        if(n.Contains("g3_eyeblend"))return 5;
        if(n.Contains("g3_eye>"))return 4;
        if(n.Contains("g3_hair"))return 3;
        if(n.Contains("g3_skin") || n.Contains("actor1_mouth"))return 2;
        if(n.Contains("g3_cloth"))return 1;
        return model.name.StartsWith("sword") || model.name.StartsWith("dagger")?6:0;
    }
    public static void ConfigureMaterial(Material mat,Gujian3Importer.Model model,int index)
    {
        var source=model.materials[index];int kind=Kind(model,source);var shader=Shader.Find(ShaderName);if(shader==null)throw new Exception("古剑三专用 Shader 未导入");
        mat.shader=shader;mat.shaderKeywords=Array.Empty<string>();mat.enableInstancing=true;
        mat.SetFloat("_SurfaceKind",kind);mat.SetColor("_BaseColor",Color.white);
        mat.SetFloat("_HasNormal",0);mat.SetFloat("_HasMaterial",0);mat.SetFloat("_HasSpec",0);mat.SetFloat("_HasEyeTextures",0);
        for(int k=0;k<source.maps.Length;k++)
        {
            if(string.IsNullOrEmpty(source.maps[k]))continue;var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(source.maps[k]);
            switch(source.roles[k])
            {
                case "d":mat.SetTexture("_BaseMap",tex);break;
                case "n":mat.SetTexture("_BumpMap",tex);mat.SetFloat("_HasNormal",tex!=null?1:0);break;
                case "m":mat.SetTexture("_MaterialMap",tex);mat.SetFloat("_HasMaterial",tex!=null?1:0);break;
                case "s":mat.SetTexture("_SpecMask",tex);mat.SetFloat("_HasSpec",tex!=null?1:0);break;
            }
        }
        mat.SetFloat("_BumpScale",1);mat.SetFloat("_Smoothness",.2f);mat.SetFloat("_GlossScale",1);mat.SetFloat("_SpecularScale",1);
        mat.SetFloat("_BaseColorPower",1);mat.SetFloat("_SSSScale",kind==2?1:0);mat.SetColor("_SubsurfaceColor",new Color(1,.45f,.3f,1));mat.SetFloat("_FuzzScale",1);
        mat.SetFloat("_HairBrightness",2);mat.SetFloat("_HairGloss",.65f);mat.SetFloat("_HairSpecular",1);mat.SetFloat("_HairBacklit",3);mat.SetFloat("_HairScatter",1);mat.SetFloat("_HairMipBias",-1);
        if(kind==3)mat.SetTexture("_StrandMap",Texture("T_HairStrandNoise"));
        mat.SetFloat("_AlphaClip",kind==3 || kind==1?1:0);mat.SetFloat("_Cutoff",kind==3?.05f:.1f);mat.SetFloat("_AlphaToMask",kind==3?1:0);
        mat.SetFloat("_Cull",kind==1 || kind==3 || kind==5?0:2);mat.SetFloat("_SrcBlend",1);mat.SetFloat("_DstBlend",0);mat.SetFloat("_ZWrite",1);
        mat.renderQueue=kind==3 || kind==1?2450:2000;mat.SetOverrideTag("RenderType",kind==3 || kind==1?"TransparentCutout":"Opaque");
        mat.SetShaderPassEnabled("ShadowCaster",kind!=5);mat.SetShaderPassEnabled("DepthOnly",kind!=5);mat.SetShaderPassEnabled("DepthNormals",kind!=5);
        if(kind==4)
        {
            mat.SetTexture("_IrisMap",Texture("eye_iris_001"));mat.SetTexture("_ScleraMap",Texture("eye_sclera_001"));mat.SetTexture("_EyeAO",Texture("T_FemaleEyeAOMask"));
            mat.SetFloat("_HasEyeTextures",mat.GetTexture("_IrisMap") && mat.GetTexture("_ScleraMap") && mat.GetTexture("_EyeAO")?1:0);mat.SetFloat("_IrisRadius",.125f);mat.SetFloat("_PupilScale",.9f);mat.SetFloat("_IrisBrightness",source.name.Contains("right")?1.1f:1.01f);
            mat.SetFloat("_LimbusScale",source.name.Contains("right")?1.01f:1.025f);mat.SetFloat("_EyeHeight",.5f);mat.SetFloat("_EyeAOScale",1);
            mat.SetTexture("_BumpMap",Texture("T_Eye_Wet_Normal"));mat.SetFloat("_HasNormal",mat.GetTexture("_BumpMap")?1:0);mat.SetFloat("_BumpScale",.2f);
        }
        if(kind==5)
        {
            mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);mat.SetFloat("_ZWrite",0);mat.SetFloat("_AlphaClip",0);
            mat.renderQueue=source.name.Contains("order-2")?2998:2999;mat.SetOverrideTag("RenderType","Transparent");
        }
        EditorUtility.SetDirty(mat);
    }
    public static int ConfigureTextureImports(Gujian3Importer.Models models)
    {
        var imports=new Dictionary<string,string>();
        foreach(var model in models.models)foreach(var mat in model.materials)for(int j=0;j<mat.maps.Length;j++)if(!string.IsNullOrEmpty(mat.maps[j]))imports[mat.maps[j]]=mat.roles[j];
        void Add(string stem,string role){var p=TexturePath(stem);if(p!=null)imports[p]=role;}
        Add("T_HairStrandNoise","m"); Add("T_Eye_Wet_Normal","n"); Add("T_FemaleEyeAOMask","m");
        Add("eye_iris_001","d"); Add("eye_sclera_001","d");
        int changed=0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach(var entry in imports)
            {
                var imp=AssetImporter.GetAtPath(entry.Key) as TextureImporter;if(imp==null)continue;
                bool normal=entry.Value=="n",data=entry.Value=="m" || entry.Value=="s";
                bool need=imp.sRGBTexture!=(entry.Value=="d") || imp.textureType!=(normal?TextureImporterType.NormalMap:TextureImporterType.Default) || (data&&imp.alphaIsTransparency);
                need|=normal&&!imp.flipGreenChannel || !imp.mipmapEnabled || imp.maxTextureSize!=4096 || imp.anisoLevel!=4 || imp.textureCompression!=TextureImporterCompression.CompressedHQ;
                if(!need)continue;
                imp.maxTextureSize=4096;imp.anisoLevel=4;imp.textureCompression=TextureImporterCompression.CompressedHQ;
                imp.alphaSource=TextureImporterAlphaSource.FromInput;changed++;
                imp.sRGBTexture=entry.Value=="d";imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;imp.alphaIsTransparency=entry.Value=="d";
                imp.mipmapEnabled=true;if(normal)imp.flipGreenChannel=true;imp.SaveAndReimport();
            }
        }finally{AssetDatabase.StopAssetEditing();}
        return changed;
    }
    [MenuItem("游戏样例/古剑奇谭三/还原原版材质")]
    public static void Apply() {Debug.Log(ApplyAll());}
    public static string ApplyAll()
    {
        var models=JsonUtility.FromJson<Gujian3Importer.Models>(File.ReadAllText(Manifest));int count=0;var categories=new int[7];
        var shader=Shader.Find(ShaderName);
        if(shader==null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("古剑三 Shader 编译未通过");
        ConfigureTextureImports(models);
        foreach(var model in models.models)for(int j=0;j<model.materials.Length;j++)
        {
            string path=Root+"/Art/Materials/"+model.name+"_"+j+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null)continue;
            ConfigureMaterial(mat,model,j);count++;categories[Kind(model,model.materials[j])]++;
        }
        AssetDatabase.SaveAssets();return "Applied "+count+" original-source materials; categories="+string.Join(",",categories);
    }
}

using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Xml.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class Gujian3Environment
{
    private const string Root=Gujian3Importer.Root;
    private const string Work="Reconstruction/Gujian3/Work/Converted";
    [Serializable] public class CubeData {public string name,file; public int size; public float[] mean;}
    [Serializable] public class CubeList {public CubeData[] cubes;}
    private static float[] Numbers(string value) {return value.Split(',').Select(s=>float.Parse(s,CultureInfo.InvariantCulture)).ToArray();}
    public static string Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!=Gujian3Importer.ScenePath)throw new Exception("不是古剑三场景");
        var cubeList=JsonUtility.FromJson<CubeList>(File.ReadAllText(Work+"/cubes.json"));
        foreach(var d in cubeList.cubes)
        {
            string path=Root+"/Rendering/"+d.name+".cubemap";if(AssetDatabase.LoadAssetAtPath<Cubemap>(path)!=null)continue;
            using(var reader=new BinaryReader(File.OpenRead(Work+"/"+d.file)))
            {
                reader.ReadBytes(4);int size=reader.ReadInt32();var cube=new Cubemap(size,TextureFormat.RGBAHalf,true){name=d.name};
                for(int face=0;face<6;face++) {var colors=new Color[size*size];for(int k=0;k<colors.Length;k++)colors[k]=new Color(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());cube.SetPixels(colors,(CubemapFace)face);}
                cube.Apply(true,false);AssetDatabase.CreateAsset(cube,path);
            }
        }
        var data=JsonUtility.FromJson<Gujian3Importer.SceneData>(File.ReadAllText(Work+"/scene.json"));Vector3 origin=Gujian3Importer.V(data.origin)*.01f;
        var prior=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="原版环境反射探针");if(prior!=null)UnityEngine.Object.DestroyImmediate(prior);
        var probeRoot=new GameObject("原版环境反射探针");var xml=XDocument.Load("Reconstruction/Gujian3/Work/m02_elems.xml");
        int count=0;
        foreach(var node in xml.Root.Element("ibls").Elements("ibl"))
        {
            float[] pos=Numbers((string)node.Attribute("pos"));string key="ref_"+string.Join("_",pos.Select(v=>v.ToString("F2",CultureInfo.InvariantCulture)));
            var cube=AssetDatabase.LoadAssetAtPath<Cubemap>(Root+"/Rendering/"+key+".cubemap");if(cube==null)continue;
            var g=new GameObject(key);g.transform.SetParent(probeRoot.transform,false);g.transform.position=Gujian3Importer.V(pos)*.01f-origin;
            var probe=g.AddComponent<ReflectionProbe>();probe.mode=ReflectionProbeMode.Custom;probe.customBakedTexture=cube;probe.size=Gujian3Importer.V(Numbers((string)node.Attribute("boxsizes")))*.01f;probe.boxProjection=true;probe.intensity=1.25f;probe.blendDistance=2;probe.importance=count==0?0:2;count++;
        }
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(Root+"/Rendering/ref_2033.30_-1733.39_44667.91.cubemap");RenderSettings.reflectionIntensity=1.25f;
        var irradiance=cubeList.cubes.First(d=>d.name=="irr_9367.77_-1948.11_43577.13");
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(irradiance.mean[0],irradiance.mean[1],irradiance.mean[2]).gamma*1.295f;
        var renderData=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/_RenderingProfiles/Gujian3/Gujian3-Renderer.asset");
        if(!renderData.rendererFeatures.Any(f=>f != null && f.GetType().Name == "DecalRendererFeature"))
        {
            var feature=(ScriptableRendererFeature)ScriptableObject.CreateInstance("DecalRendererFeature");feature.name="原版地图贴花";AssetDatabase.AddObjectToAsset(feature,renderData);renderData.rendererFeatures.Add(feature);feature.Create();EditorUtility.SetDirty(renderData);
            var so=new SerializedObject(renderData);var list=so.FindProperty("m_RendererFeatureMap");list.arraySize=renderData.rendererFeatures.Count;
            for(int i=0;i<renderData.rendererFeatures.Count;i++){AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderData.rendererFeatures[i],out string guid,out long localId);list.GetArrayElementAtIndex(i).longValue=localId;}so.ApplyModifiedPropertiesWithoutUndo();renderData.SetDirty();
        }
        var decalPrior=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="原版贴花·442处");if(decalPrior!=null)UnityEngine.Object.DestroyImmediate(decalPrior);
        var decalRoot=new GameObject("原版贴花·442处");var decalShader=AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.universal/Shaders/Decal.shadergraph");int dc=0;
        foreach(var d in data.decals)
        {
            if(string.IsNullOrEmpty(d.texture))continue;
            string matPath=Root+"/Art/Materials/贴花_"+Path.GetFileNameWithoutExtension(d.texture)+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(mat==null)
            {
                mat=new Material(decalShader){name=Path.GetFileNameWithoutExtension(d.texture)};mat.SetTexture("Base_Map",AssetDatabase.LoadAssetAtPath<Texture2D>(d.texture));mat.SetFloat("Normal_Blend",0);AssetDatabase.CreateAsset(mat,matPath);
            }
            var g=new GameObject("原版贴花_"+dc++);g.transform.SetParent(decalRoot.transform,false);
            g.transform.position=Gujian3Importer.V(d.position)*.01f-origin+Vector3.up*.1f;g.transform.rotation=Quaternion.Euler(90-d.rotation[1],-d.rotation[0],d.rotation[2]);
            var projector=g.AddComponent<DecalProjector>();projector.material=mat;projector.size=new Vector3(d.scale[0],d.scale[1],d.scale[2])*.01f;projector.pivot=new Vector3(0,0,projector.size.z*.4f);projector.drawDistance=200;projector.fadeFactor=d.opacity;
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return "Source reflection probes="+count+"; source decals="+dc;
    }
}

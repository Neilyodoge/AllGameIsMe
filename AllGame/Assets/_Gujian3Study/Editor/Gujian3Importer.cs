using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Gujian3Study;
public static class Gujian3Importer
{
    public const string Root = "Assets/_Gujian3Study";
    public const string ScenePath = Root + "/Scenes/古剑奇谭三·遗迹与北洛.unity";
    private const string Work = "Reconstruction/Gujian3/Work/Converted";
    [Serializable] public class MaterialData { public string name; public string[] maps,roles,textures; }
    [Serializable] public class Bone { public string name; public int parent; public float[] position,rotation,inversePosition,inverseRotation; }
    [Serializable] public class Submesh { public int start,count,material,node,lod; }
    [Serializable] public class Model { public string name,source; public int vertexCount,indexCount; public float[] bounds; public MaterialData[] materials; public Submesh[] submeshes; public Bone[] bones; }
    [Serializable] public class Models { public Model[] models; }
    [Serializable] public class Instance { public int index; public string model,source,type; public float[] position,rotation,scale,boundsMin,boundsMax; public bool shadow; }
    [Serializable] public class LightData { public float[] position,rotation,color; public float intensity,range,angle; public int type; public bool shadow; }
    [Serializable] public class DecalData { public float[] position,rotation,scale,color; public float opacity; public string texture; }
    [Serializable] public class SceneData { public Instance[] instances; public LightData[] lights; public DecalData[] decals; public float[] origin; }
    private static Models ReadModels() { return JsonUtility.FromJson<Models>(File.ReadAllText(Work+"/models.json")); }
    public static Vector3 V(float[] a) { return new Vector3(a[0],a[2],a[1]); }
    public static Quaternion Q(float[] a) { return new Quaternion(-a[0],-a[2],-a[1],a[3]).normalized; }
    private static string MeshPath(Model m,int lod) { return Root+"/Art/Meshes/"+m.name+"_LOD"+lod+".asset"; }
    private static string MaterialPath(Model m,int index) { return Root+"/Art/Materials/"+m.name+"_"+index+".mat"; }
    private static void SaveAsset(UnityEngine.Object value,string path)
    {
        var old=AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
        if(old==null) AssetDatabase.CreateAsset(value,path);
        else { EditorUtility.CopySerialized(value,old); EditorUtility.SetDirty(old); if(old is Mesh mesh){mesh.vertices=mesh.vertices;mesh.normals=mesh.normals;mesh.uv=mesh.uv;mesh.tangents=mesh.tangents;for(int j=0;j<mesh.subMeshCount;j++)mesh.SetTriangles(mesh.GetTriangles(j),j);mesh.UploadMeshData(false);} UnityEngine.Object.DestroyImmediate(value); }
    }
    public static string ImportModels(int offset,int count)
    {
        var all=ReadModels().models; int end=Math.Min(all.Length,offset+count); int imported=0;
        for(int i=offset;i<end;i++) { ImportModel(all[i]); imported++; }
        AssetDatabase.SaveAssets(); return "Imported "+imported+" models; next="+end+" / "+all.Length;
    }
    private static void ImportModel(Model m)
    {
        Vector3[] vertices,normals; Vector2[] uv; Color32[] colors; int[] indices; BoneWeight[] weights;
        using(var reader=new BinaryReader(File.OpenRead(Work+"/"+m.name+".bin")))
        {
            if(new string(reader.ReadChars(4))!="GJM1") throw new InvalidDataException(m.name);
            int nv=reader.ReadInt32(),ni=reader.ReadInt32(),nw=reader.ReadInt32();
            vertices=new Vector3[nv]; normals=new Vector3[nv]; uv=new Vector2[nv]; colors=new Color32[nv]; weights=new BoneWeight[nw];
            for(int j=0;j<nv;j++)
            {
                float x=reader.ReadSingle(),y=reader.ReadSingle(),z=reader.ReadSingle(); vertices[j]=new Vector3(x,z,y)*.01f;
                x=reader.ReadSingle();y=reader.ReadSingle();z=reader.ReadSingle(); normals[j]=new Vector3(x,z,y).normalized;
                uv[j]=new Vector2(reader.ReadSingle(),1-reader.ReadSingle()); colors[j]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
            }
            indices=new int[ni];for(int j=0;j<ni;j++)indices[j]=reader.ReadInt32();
            for(int j=0;j<nw;j++)
            {
                int n=reader.ReadByte();var b=new int[4];var w=new float[4];float sum=0;
                for(int k=0;k<n;k++) {b[k]=reader.ReadUInt16();w[k]=reader.ReadSingle();sum+=w[k];}
                weights[j]=new BoneWeight {boneIndex0=b[0],boneIndex1=b[1],boneIndex2=b[2],boneIndex3=b[3],weight0=w[0]/sum,weight1=w[1]/sum,weight2=w[2]/sum,weight3=w[3]/sum};
            }
        }
        foreach(int lod in m.submeshes.Select(s=>s.lod).Distinct())
        {
            var mesh=new Mesh {name=m.name+"_LOD"+lod,indexFormat=IndexFormat.UInt32};
            mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.colors32=colors;
            var subs=m.submeshes.Where(s=>s.lod==lod).ToArray();mesh.subMeshCount=subs.Length;
            for(int j=0;j<subs.Length;j++) {var ids=new int[subs[j].count];Array.Copy(indices,subs[j].start,ids,0,ids.Length);for(int k=0;k<ids.Length;k+=3){int swap=ids[k+1];ids[k+1]=ids[k+2];ids[k+2]=swap;}mesh.SetTriangles(ids,j,false);}
            if(weights.Length>0)
            {
                mesh.boneWeights=weights;mesh.bindposes=m.bones.Select(b=>Matrix4x4.TRS(V(b.inversePosition)*.01f,Quaternion.Inverse(Q(b.inverseRotation)),Vector3.one)).ToArray();
            }
            mesh.RecalculateBounds();mesh.RecalculateTangents();SaveAsset(mesh,MeshPath(m,lod));
        }
        for(int j=0;j<m.materials.Length;j++)
        {
            var mat=new Material(Shader.Find(Gujian3MaterialRestore.ShaderName)){name=m.materials[j].name};
            Gujian3MaterialRestore.ConfigureMaterial(mat,m,j);
            SaveAsset(mat,MaterialPath(m,j));
        }
    }
    public static string ConfigureTextures()
    {
        return "Configured "+Gujian3MaterialRestore.ConfigureTextureImports(ReadModels())+" texture imports";
    }
    private static Material[] Materials(Model m,int lod) {return m.submeshes.Where(s=>s.lod==lod).Select(s=>AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(m,s.material))).ToArray();}
    public static string MakeModelPrefabs()
    {
        foreach(var m in ReadModels().models.Where(m=>!m.name.StartsWith("actor1")))
        {
            var go=new GameObject(m.name);var lods=new List<LOD>();
            foreach(int level in m.submeshes.Select(s=>s.lod).Distinct().OrderBy(x=>x))
            {
                var part=new GameObject("LOD"+level);part.transform.SetParent(go.transform,false);
                part.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(m,level));
                var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterials=Materials(m,level);
                lods.Add(new LOD(level==0?.12f:level==1?.055f:level==2?.018f:.002f,new Renderer[]{renderer}));
            }
            var group=go.AddComponent<LODGroup>();group.SetLODs(lods.ToArray());group.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(go,Root+"/Prefabs/"+m.name+".prefab");UnityEngine.Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();return "Model prefabs saved";
    }
    public static string MakeCharacter()
    {
        var models=ReadModels().models;var parts=new[]{"actor1_morphface","actor1_default_body","actor1_default_skin","actor1_default_head"}.Select(name=>models.Single(m=>m.name==name)).ToArray();
        var go=new GameObject("北洛·原版角色");var rig=new GameObject("原版骨架");rig.transform.SetParent(go.transform,false);
        var lookup=new Dictionary<string,Transform>();
        foreach(var m in parts)
        {
            for(int j=0;j<m.bones.Length;j++)
            {
                var b=m.bones[j];if(lookup.ContainsKey(b.name))continue;
                var tr=new GameObject(b.name).transform;tr.SetParent(b.parent<0?rig.transform:lookup[m.bones[b.parent].name],false);
                tr.localPosition=V(b.position)*.01f;tr.localRotation=Quaternion.Inverse(Q(b.rotation));lookup.Add(b.name,tr);
            }
        }
        foreach(var m in parts)
        {
            var part=new GameObject(m.name);part.transform.SetParent(go.transform,false);var skin=part.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(m,0));skin.sharedMaterials=Materials(m,0);
            skin.bones=m.bones.Select(b=>lookup[b.name]).ToArray();skin.rootBone=rig.transform;skin.localBounds=skin.sharedMesh.bounds;skin.updateWhenOffscreen=true;
            skin.quality=SkinQuality.Bone4;
        }
        if(lookup.TryGetValue("*weapon_jian",out var anchor))
        {
            var weapon=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/sword_003a.prefab"));
            weapon.transform.SetParent(anchor,false);weapon.transform.localPosition=new Vector3(0,-.2814f,0);weapon.name="原版佩剑";
        }
        PrefabUtility.SaveAsPrefabAsset(go,Root+"/Prefabs/北洛·原版角色.prefab");UnityEngine.Object.DestroyImmediate(go);return "Original Beiluo prefab saved; bones="+lookup.Count;
    }
    public static string BuildScene()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("当前场景有未保存编辑，未切换。");
        var data=JsonUtility.FromJson<SceneData>(File.ReadAllText(Work+"/scene.json"));var models=ReadModels().models.ToDictionary(m=>m.name);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);Vector3 origin=V(data.origin)*.01f;
        var root=new GameObject("m02·原版静态布局");var effects=new GameObject("原版特效位置·尚未转换PopcornFX");effects.SetActive(false);int instances=0;
        foreach(var d in data.instances)
        {
            if(d.type!="staticmesh")
            {
                var marker=new GameObject(d.model+"_"+d.index);marker.transform.SetParent(effects.transform,false);marker.transform.position=V(d.position)*.01f-origin;continue;
            }
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+d.model+".prefab");if(prefab==null)throw new Exception("Missing "+d.model);
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);obj.name=d.model+"_"+d.index;obj.transform.SetParent(root.transform,false);
            obj.transform.SetPositionAndRotation(V(d.position)*.01f-origin,Q(d.rotation));obj.transform.localScale=V(d.scale);
            var source=obj.AddComponent<GujianSourceObject>();source.source=d.source;source.sourceInstance=d.index;source.sourcePosition=new Vector3(d.position[0],d.position[1],d.position[2]);source.sourceRotation=new Quaternion(d.rotation[0],d.rotation[1],d.rotation[2],d.rotation[3]);source.sourceScale=new Vector3(d.scale[0],d.scale[1],d.scale[2]);
            foreach(var renderer in obj.GetComponentsInChildren<MeshRenderer>())renderer.shadowCastingMode=d.shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
            var mf=obj.transform.GetChild(0).GetComponent<MeshFilter>();if(mf!=null && (V(d.boundsMax)-V(d.boundsMin)).magnitude<30000)obj.transform.GetChild(0).gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
            instances++;
        }
        var lightRoot=new GameObject("原版灯光·28盏");foreach(var d in data.lights)
        {
            var g=new GameObject("原版局部灯");g.transform.SetParent(lightRoot.transform,false);g.transform.position=V(d.position)*.01f-origin;
            var l=g.AddComponent<Light>();l.type=d.type==1?LightType.Point:LightType.Spot;l.range=d.range;l.color=new Color(d.color[0],d.color[1],d.color[2]);l.intensity=d.intensity;l.spotAngle=d.angle;l.shadows=d.shadow?LightShadows.Soft:LightShadows.None;
        }
        var sunObj=new GameObject("原版方向光");var sun=sunObj.AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(126/255f,180/255f,234/255f);sun.intensity=1.232f;sun.shadows=LightShadows.Soft;sun.shadowBias=.03f;sun.shadowNormalBias=.2f;sunObj.transform.rotation=Quaternion.Euler(49.894f,180,0);RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.2f,.32f,.45f);RenderSettings.ambientEquatorColor=new Color(.1f,.19f,.3f);RenderSettings.ambientGroundColor=new Color(.055f,.09f,.14f);
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.055f,.13f,.23f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.004f;
        var character=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/北洛·原版角色.prefab"),scene);
        Physics.SyncTransforms();Vector3 spawn=new Vector3(0,0,60);
        if(Physics.Raycast(new Vector3(0,300,60),Vector3.down,out RaycastHit hit,600))spawn=hit.point;
        character.transform.position=spawn+Vector3.up*.03f;character.transform.rotation=Quaternion.Euler(0,180,0);
        var cameraObj=new GameObject("主摄像机");cameraObj.tag="MainCamera";var cam=cameraObj.AddComponent<Camera>();cam.fieldOfView=55;cam.nearClipPlane=.05f;cam.farClipPlane=3000;cam.backgroundColor=RenderSettings.fogColor;cam.clearFlags=CameraClearFlags.SolidColor;cameraObj.AddComponent<AudioListener>();
        cameraObj.transform.position=spawn+new Vector3(1.5f,1.6f,3.5f);cameraObj.transform.LookAt(spawn+Vector3.up*1.2f);
        cameraObj.AddComponent<GujianSceneViewer>().SetCharacter(character.transform);
        var cd=cam.GetUniversalAdditionalCameraData();cd.renderPostProcessing=true;cd.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;cd.antialiasingQuality=AntialiasingQuality.High;
        var volumeObj=new GameObject("古剑三·独立后期");var volume=volumeObj.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=MakeVolume();
        GameRenderConfigurationSwitcher.SwitchGujian3();
        EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
        return "Saved "+ScenePath+"; original instances="+instances+"; spawn="+spawn;
    }
    private static VolumeProfile MakeVolume()
    {
        string path=Root+"/Rendering/古剑三·遗迹后期.asset";var old=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);if(old!=null)return old;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);
        var tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.Neutral);
        var bloom=profile.Add<Bloom>();bloom.threshold.Override(.35f);bloom.intensity.Override(.35f);bloom.scatter.Override(.65f);
        var color=profile.Add<ColorAdjustments>();color.postExposure.Override(1.5f);color.contrast.Override(5);color.saturation.Override(0);
        foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();return profile;
    }
    [MenuItem("游戏样例/古剑奇谭三/打开遗迹与北洛")]
    public static void OpenScene() {if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GranblueStudy {
[ExecuteAlways]
public sealed class RelinkLocalIbl : MonoBehaviour {
 [Serializable] public struct Probe {
  public Vector4 inverseX,inverseY,inverseZ,centerAndSlice,diffuseAndBlend,specularAndRoughness;
 }
 public CubemapArray irradiance,specular;
 public Texture2D brdf;
 public Probe[] probes=Array.Empty<Probe>();
 [Tooltip("烘焙局部 IBL 的 HDR 单位校准；目前与主光同为 0.04，原版运行单位仍待核实")]
 public float intensityScale=.04f;
 ComputeBuffer buffer;
 static readonly Dictionary<int,int> cameraScenes=new Dictionary<int,int>();
 static readonly HashSet<RelinkLocalIbl> active=new HashSet<RelinkLocalIbl>();
 // Hidden comparison cameras have no scene; explicitly inherit the source camera's lighting context.
 public static void RegisterComparisonCamera(Camera camera,Camera source){cameraScenes[camera.GetInstanceID()]=source.gameObject.scene.handle;BindCamera(camera);}
 public static void UnregisterComparisonCamera(Camera camera){cameraScenes.Remove(camera.GetInstanceID());}
 public static bool CameraMatchesScene(Camera camera,int sceneHandle){
  int handle=cameraScenes.TryGetValue(camera.GetInstanceID(),out var registered)?registered:camera.gameObject.scene.handle;
  if(camera.cameraType==CameraType.SceneView)handle=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
  return camera.cameraType!=CameraType.Preview&&handle==sceneHandle;
 }
 public static void BindCamera(Camera camera){
  Shader.SetGlobalInt("_RelinkIblCount",0);
  foreach(var lighting in active)if(lighting&&lighting.isActiveAndEnabled&&lighting.Bind(camera))break;
 }
 void OnEnable(){Rebuild();if(active.Count==0)RenderPipelineManager.beginCameraRendering+=BeginCamera;active.Add(this);}
 void OnDisable(){active.Remove(this);if(active.Count==0)RenderPipelineManager.beginCameraRendering-=BeginCamera;Shader.SetGlobalInt("_RelinkIblCount",0);buffer?.Release();buffer=null;}
 void OnValidate(){if(isActiveAndEnabled)Rebuild();}
 public void Rebuild(){
  buffer?.Release();buffer=null;
  if(probes==null||probes.Length==0||!irradiance||!specular||!brdf){Shader.SetGlobalInt("_RelinkIblCount",0);return;}
  buffer=new ComputeBuffer(probes.Length,6*16);buffer.SetData(probes);
 }
 static void BeginCamera(ScriptableRenderContext context,Camera camera){
  BindCamera(camera);
 }
 bool Bind(Camera camera){
  int sceneHandle=cameraScenes.TryGetValue(camera.GetInstanceID(),out var registered)?registered:camera.gameObject.scene.handle;
  if(camera.cameraType==CameraType.SceneView)sceneHandle=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
  bool use=buffer!=null&&sceneHandle==gameObject.scene.handle&&camera.cameraType!=CameraType.Preview;
  if(!use)return false;
  Shader.SetGlobalInt("_RelinkIblCount",probes.Length);
  Shader.SetGlobalBuffer("_RelinkIblProbes",buffer);Shader.SetGlobalTexture("_RelinkIrradiance",irradiance);Shader.SetGlobalTexture("_RelinkSpecular",specular);
  Shader.SetGlobalTexture("_RelinkBrdf",brdf);
  Shader.SetGlobalFloat("_RelinkIblScale",intensityScale);Shader.SetGlobalFloat("_RelinkIblMips",specular.mipmapCount-1);
  return true;
 }
}
}

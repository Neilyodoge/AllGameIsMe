using System;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GranblueStudy {
public static class RelinkFolcaComparison {
 [MenuItem("碧蓝幻想/对照/保存当前 Scene 视角渲染")]
 public static void CaptureSceneView() { Capture("Logs/Granblue/弗尔卡·用户对齐视角.png"); }
 [MenuItem("碧蓝幻想/对照/保存当前 Game 视角渲染")]
 public static void CaptureGameView() { Capture("Logs/Granblue/弗尔卡·Game对照.png",1920,1080,false); }
 public static string Capture(string path, int width=1814, int height=976, bool useSceneView=true) {
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.path!=RelinkFolcaBuilder.ScenePath) throw new InvalidOperationException("请先打开弗尔卡主城。");
  var view=SceneView.lastActiveSceneView;
  var main=Camera.main;
  if(!main || (useSceneView && !view)) throw new InvalidOperationException("需要有效的对照镜头。");
  var sourceCamera=useSceneView?view.camera:main;
  var go=new GameObject("临时·对照截图") { hideFlags=HideFlags.HideAndDontSave };
  var previous=RenderTexture.active;
  RenderTexture rt=null;
  Texture2D pixels=null;
  try {
   var camera=go.AddComponent<Camera>();camera.CopyFrom(main);camera.enabled=false;
   camera.transform.SetPositionAndRotation(sourceCamera.transform.position,sourceCamera.transform.rotation);
   camera.fieldOfView=sourceCamera.fieldOfView;camera.aspect=(float)width/height;
   var src=main.GetComponent<UniversalAdditionalCameraData>();
   if(src) EditorUtility.CopySerialized(src,go.AddComponent<UniversalAdditionalCameraData>());
   rt=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
   camera.targetTexture=rt;RelinkLocalIbl.RegisterComparisonCamera(camera,main);camera.Render();RenderTexture.active=rt;
   pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
   pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
   Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,pixels.EncodeToPNG());
   var position=camera.transform.position;var rotation=camera.transform.eulerAngles;
   File.WriteAllText(Path.ChangeExtension(path,".json"),JsonConvert.SerializeObject(new {
    scene=scene.path, capturedUtc=DateTime.UtcNow.ToString("O"),
    cameraPosition=new[]{position.x,position.y,position.z},cameraEuler=new[]{rotation.x,rotation.y,rotation.z},
    verticalFov=camera.fieldOfView,width,height,source=useSceneView?"User-aligned SceneView; main camera rendering settings":"Game camera; main camera rendering settings",
    note="Matching reference framing still requires visual verification."
   },Formatting.Indented));
  } finally {
   var captureCamera=go.GetComponent<Camera>();if(captureCamera)RelinkLocalIbl.UnregisterComparisonCamera(captureCamera);
   if(main)RelinkLocalIbl.BindCamera(main);
   RenderTexture.active=previous;
   if(pixels) UnityEngine.Object.DestroyImmediate(pixels);
   if(rt){rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
   UnityEngine.Object.DestroyImmediate(go);
  }
  return path;
 }
}
}

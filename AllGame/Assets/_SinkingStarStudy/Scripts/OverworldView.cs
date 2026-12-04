using UnityEngine;
namespace AllGame.SinkingStar{
 [ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(Camera))]
 public sealed class OverworldView:MonoBehaviour{
  private Camera _camera;private void OnEnable(){_camera=GetComponent<Camera>();Update();}
  private void Update(){if(!_camera)return;float a=_camera.targetTexture?(float)_camera.targetTexture.width/_camera.targetTexture.height:(float)Screen.width/Mathf.Max(1,Screen.height);const float target=16f/9f;var r=a>target?new Rect((1-target/a)*.5f,0,target/a,1):new Rect(0,(1-a/target)*.5f,1,a/target);if(_camera.rect!=r)_camera.rect=r;}
 }
}

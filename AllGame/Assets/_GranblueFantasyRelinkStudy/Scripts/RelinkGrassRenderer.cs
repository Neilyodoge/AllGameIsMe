using UnityEngine;
using UnityEngine.Rendering;

namespace GranblueStudy {
[ExecuteAlways,DisallowMultipleComponent]
public sealed class RelinkGrassRenderer:MonoBehaviour {
 public RelinkGrassData data;
 [InspectorName("草叶风摆")] public bool animateWind=true;
 [System.NonSerialized] public int lastVisibleInstances,lastDrawCalls;
 MaterialPropertyBlock[] blocks;
 RelinkGrassData boundData;
 readonly Plane[] planes=new Plane[6];
 void OnEnable(){RenderPipelineManager.beginCameraRendering+=Draw;}
 void OnDisable(){RenderPipelineManager.beginCameraRendering-=Draw;blocks=null;boundData=null;}
 void OnValidate(){blocks=null;}
 public void Rebuild(){blocks=null;}
 void Draw(ScriptableRenderContext context,Camera camera){
  if(!data||!camera||camera.cameraType==CameraType.Preview)return;
  if(!RelinkLocalIbl.CameraMatchesScene(camera,gameObject.scene.handle))return;
  if(blocks==null||boundData!=data||blocks.Length!=data.batches.Length){
   boundData=data;blocks=new MaterialPropertyBlock[data.batches.Length];
   for(int i=0;i<blocks.Length;i++){var b=data.batches[i];var p=new MaterialPropertyBlock();p.SetVectorArray("_GrassColor",b.colors);p.SetVectorArray("_PaintColor",b.paintColors);blocks[i]=p;}
  }
  GeometryUtility.CalculateFrustumPlanes(camera,planes);lastVisibleInstances=0;lastDrawCalls=0;
  for(int i=0;i<data.batches.Length;i++){
   var b=data.batches[i];if(!b.mesh||!b.material||b.matrices.Length==0||!GeometryUtility.TestPlanesAABB(planes,b.bounds))continue;
   blocks[i].SetFloat("_WindEnabled",animateWind?1:0);
   Graphics.DrawMeshInstanced(b.mesh,0,b.material,b.matrices,b.matrices.Length,blocks[i],ShadowCastingMode.Off,true,gameObject.layer,camera,LightProbeUsage.Off);
   lastVisibleInstances+=b.matrices.Length;lastDrawCalls++;
  }
 }
}
}

using UnityEngine;
using UnityEngine.Rendering;
namespace GranblueStudy {
[ExecuteAlways]
public sealed class RelinkSourceEnvironment : MonoBehaviour {
 [Tooltip("原版环境立方体拟合系数，按 R/G/B 各九项排列")]
 public float[] coefficients=new float[27];
 [Tooltip("原版天空 EV +2；系数已包含曝光单位换算")]
 public float environmentEv=2;
 void OnEnable(){Apply();}
 void OnValidate(){Apply();}
 public void Apply(){
  if(coefficients==null||coefficients.Length!=27)return;
  var probe=new SphericalHarmonicsL2();float scale=Mathf.Pow(2,environmentEv);
  for(int channel=0;channel<3;channel++)for(int i=0;i<9;i++)probe[channel,i]=coefficients[channel*9+i]*scale;
  RenderSettings.ambientMode=AmbientMode.Custom;RenderSettings.ambientProbe=probe;
 }
}
}

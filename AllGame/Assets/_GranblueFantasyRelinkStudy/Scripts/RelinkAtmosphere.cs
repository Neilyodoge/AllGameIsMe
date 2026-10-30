using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GranblueStudy {
[Serializable, VolumeComponentMenu("碧蓝幻想/原版雾与色调")]
public sealed class RelinkAtmosphere : VolumeComponent, IPostProcessComponent {
 public BoolParameter enableSourcePass=new BoolParameter(false);
 public Vector4Parameter fogColor=new Vector4Parameter(new Vector4(.060000021f,.2400063f,.600000024f,.666666687f));
 public FloatParameter fogIntensity=new FloatParameter(5);
 [Tooltip("雾的 HDR 输出校准系数；原版 shader 直接输出 intensity × color")]
 public FloatParameter lightUnitScale=new FloatParameter(1);
 [Tooltip("距离、百分比强度、左切线、右切线；来自 redtown_00.ccomp")]
 public Vector4Parameter keyNear=new Vector4Parameter(new Vector4(50,0,0,.1f));
 public Vector4Parameter keyMiddle=new Vector4Parameter(new Vector4(364.166687f,23.79999f,-.1f,.2333333f));
 public Vector4Parameter keyFar=new Vector4Parameter(new Vector4(1500,100,-.2333333f,.15625f));
 public BoolParameter sourceTonemap=new BoolParameter(true);
 [Tooltip("固定曝光校准值；原版自动曝光的运行值尚未读取")]
 public MinFloatParameter exposureScale=new MinFloatParameter(4,.001f);
 public bool IsActive()=>enableSourcePass.value;
 public bool IsTileCompatible()=>false;
}
}

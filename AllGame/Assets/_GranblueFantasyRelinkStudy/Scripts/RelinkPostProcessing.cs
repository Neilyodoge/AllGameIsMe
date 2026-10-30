using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GranblueStudy {
[Serializable,VolumeComponentMenu("碧蓝幻想/独立调色与后处理")]
public sealed class RelinkPostProcessing : VolumeComponent,IPostProcessComponent {
 [InspectorName("启用调色与色调映射")] public BoolParameter enabledEffect=new BoolParameter(false);
 [InspectorName("原版色调映射")] public BoolParameter tonemap=new BoolParameter(true);
 [InspectorName("调色强度")] public ClampedFloatParameter grading=new ClampedFloatParameter(1,0,1);
 [InspectorName("曝光倍数"),Tooltip("固定曝光校准；原版自动曝光尚未恢复")]
 public MinFloatParameter exposure=new MinFloatParameter(14,.001f);
 [InspectorName("源光照单位")] public MinFloatParameter sourceUnit=new MinFloatParameter(.04f,.00001f);
 [InspectorName("近景：对比度／色相／饱和度增量／亮度")]
 public Vector4Parameter nearSettings=new Vector4Parameter(new Vector4(1.13f,0,.02f,1));
 [InspectorName("远景：对比度／色相／饱和度增量／亮度")]
 public Vector4Parameter farSettings=new Vector4Parameter(new Vector4(1.05f,0,0,.93f));
 [InspectorName("近景淡出／远景淡入距离")]
 public Vector4Parameter distances=new Vector4Parameter(new Vector4(0,15,15,60));
 [InspectorName("近景原版曲线")] public TextureParameter nearCurves=new TextureParameter(null);
 [InspectorName("远景原版曲线")] public TextureParameter farCurves=new TextureParameter(null);
 [InspectorName("调色影响天空")] public BoolParameter affectSky=new BoolParameter(false);
 public bool IsActive()=>enabledEffect.value;
 public bool IsTileCompatible()=>false;
}
}

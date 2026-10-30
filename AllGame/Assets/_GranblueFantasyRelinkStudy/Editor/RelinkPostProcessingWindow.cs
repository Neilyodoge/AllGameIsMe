using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GranblueStudy {
public sealed class RelinkPostProcessingWindow:EditorWindow {
 Vector2 scroll;
 [SerializeField] float previousGrading=1;
 [MenuItem("碧蓝幻想/调色与后处理/打开调色面板")]
 [MenuItem("游戏渲染/碧蓝幻想调色与后处理")]
 public static void Open()=>GetWindow<RelinkPostProcessingWindow>("弗尔卡·调色与后处理");
 void OnGUI(){
  var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(RelinkPostProcessingSetup.ProfilePath);
  if(!profile){if(GUILayout.Button("建立独立调色配置"))RelinkPostProcessingSetup.Install();return;}
  EditorGUILayout.ObjectField("独立配置",profile,typeof(VolumeProfile),false);
  EditorGUILayout.HelpBox("调色、曝光和泛光单独保存，修改后自动保存到配置。关闭调色对比会保留基础色调映射。",MessageType.Info);
  if(!profile.TryGet<RelinkPostProcessing>(out var post)||!profile.TryGet<Bloom>(out var bloom))return;
  scroll=EditorGUILayout.BeginScrollView(scroll);
  var so=new SerializedObject(post);so.Update();
  Draw(so,"enabledEffect","启用调色与色调映射");Draw(so,"tonemap","原版色调映射");Draw(so,"exposure","曝光倍数",.001f);Draw(so,"grading","调色强度",0,1);
  EditorGUILayout.Space();EditorGUILayout.LabelField("原版近景与远景调色",EditorStyles.boldLabel);
  Vector(so,"nearSettings","近景");Vector(so,"farSettings","远景");
  Draw(so,"distances","近景淡出／远景淡入距离");Draw(so,"affectSky","调色影响天空");
  if(so.ApplyModifiedProperties())Save(post);
  var bs=new SerializedObject(bloom);bs.Update();EditorGUILayout.Space();EditorGUILayout.LabelField("泛光 Bloom",EditorStyles.boldLabel);
  Draw(bs,"active","启用泛光");Draw(bs,"intensity","泛光强度",0);Draw(bs,"threshold","泛光阈值",0);Draw(bs,"scatter","泛光扩散",0,1);
  if(bs.ApplyModifiedProperties())Save(bloom);
  if(profile.TryGet<Vignette>(out var vignette)){var vs=new SerializedObject(vignette);vs.Update();EditorGUILayout.Space();EditorGUILayout.LabelField("可选暗角",EditorStyles.boldLabel);Draw(vs,"active","启用暗角");Draw(vs,"intensity","暗角强度",0,1);Draw(vs,"smoothness","暗角柔和度",.01f,1);if(vs.ApplyModifiedProperties())Save(vignette);}
  EditorGUILayout.Space();
  if(GUILayout.Button(post.grading.value>0?"关闭调色，对比基础画面":"恢复调色")){Undo.RecordObject(post,"切换原版调色");if(post.grading.value>0){previousGrading=post.grading.value;post.grading.Override(0);}else post.grading.Override(previousGrading>0?previousGrading:1);Save(post);}
  if(GUILayout.Button("在 Project 中选中独立配置")){Selection.activeObject=profile;EditorGUIUtility.PingObject(profile);}
  if(GUILayout.Button("恢复原版参数与当前曝光校准")){Undo.RecordObjects(profile.components.ToArray(),"恢复弗尔卡调色");RelinkPostProcessingSetup.Defaults(profile);SceneView.RepaintAll();EditorApplication.QueuePlayerLoopUpdate();}
  EditorGUILayout.HelpBox("近远景曲线来自原版。Bloom 使用 URP 近似；自动曝光尚未恢复。其他效果可在配置的 Add Override 中添加。",MessageType.None);
  EditorGUILayout.EndScrollView();
 }
 static void Draw(SerializedObject so,string field,string label,float min=float.NaN,float max=float.NaN){
  var p=so.FindProperty(field);var value=p.propertyType==SerializedPropertyType.Generic?p.FindPropertyRelative("m_Value"):p;
  EditorGUI.BeginChangeCheck();EditorGUILayout.PropertyField(value,new GUIContent(label),true);
  if(EditorGUI.EndChangeCheck()){
   if(value.propertyType==SerializedPropertyType.Float){float v=value.floatValue;if(!float.IsNaN(min))v=Mathf.Max(min,v);if(!float.IsNaN(max))v=Mathf.Min(max,v);value.floatValue=v;}
   if(value!=p)p.FindPropertyRelative("m_OverrideState").boolValue=true;
  }
 }
 static void Vector(SerializedObject so,string field,string label){var p=so.FindProperty(field).FindPropertyRelative("m_Value");var v=p.vector4Value;EditorGUILayout.LabelField(label);v.x=EditorGUILayout.Slider("对比度",v.x,.5f,1.5f);v.y=EditorGUILayout.Slider("色相偏移",v.y,-.5f,.5f);v.z=EditorGUILayout.Slider("饱和度增量",v.z,-1,1);v.w=EditorGUILayout.Slider("亮度",v.w,.1f,2);p.vector4Value=v;}
 static void Save(Object target){EditorUtility.SetDirty(target);AssetDatabase.SaveAssetIfDirty(target);EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();}
}
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace AllGame.SinkingStar.Editor {
public class GalleryNavigator : EditorWindow {
 Transform root,area;SinkingStarGallery.Plan plan;SinkingStarGallery.Catalog data;
 Dictionary<string,Material> mats;
 int index,variant,page,channel;bool gameFollows=true;string search="";Vector2 scroll;
 [MenuItem("工具/沉星之序/材质展厅导航")]public static void ShowGallery(){var w=GetWindow<GalleryNavigator>("材质展厅导航");w.minSize=new Vector2(370,390);w.Open();}
 [InitializeOnLoadMethod]static void OpenHook(){EditorSceneManager.sceneOpened+=(s,m)=>{if(s.path!=SinkingStarGallery.PathName)return;Shader.SetGlobalFloat("_SSLookdevCh",0);EditorApplication.delayCall+=()=>{if(s.isLoaded){var t=s.GetRootGameObjects()[0].transform;if(t.GetComponentInChildren<Camera>().transform.eulerAngles.x<70)return;SinkingStarGallery.Frame(SinkingStarGallery.Home(t),6.65f);}};};}
 void Open(){var s=SceneManager.GetSceneByPath(SinkingStarGallery.PathName);if(!s.IsValid()||!s.isLoaded)s=EditorSceneManager.OpenScene(SinkingStarGallery.PathName,OpenSceneMode.Additive);SceneManager.SetActiveScene(s);Map();Changed();if(area&&Selection.activeTransform&&Selection.activeTransform.IsChildOf(area))Locate(Card.position,3.48f);else Home();}
 void Map(){var s=SceneManager.GetSceneByPath(SinkingStarGallery.PathName);if(!s.IsValid()||!s.isLoaded)return;root=s.GetRootGameObjects()[0].transform;area=root.Find("连续材质展区");if(!area)return;data=SinkingStarGallery.Read();plan=SinkingStarGallery.ReadPlan();mats=AssetDatabase.LoadAllAssetsAtPath(SinkingStarGallery.Library).OfType<Material>().ToDictionary(m=>m.name);}
 void OnEnable(){Selection.selectionChanged+=Changed;}
 void OnDisable(){Selection.selectionChanged-=Changed;}
 void Changed(){if(!area)return;var t=Selection.activeTransform;while(t&&t.parent!=area)t=t.parent;if(t&&index!=t.GetSiblingIndex()){index=t.GetSiblingIndex();Sync();}Repaint();}
 Transform Card=>area.GetChild(index); SinkingStarGallery.Family F=>plan.families[index];
 void Sync(){variant=0;page=0;if(F.variants.Length==0)return;string name=Card.Find("效果").GetChild(0).GetComponent<Renderer>().sharedMaterial.name;int j=Array.FindIndex(F.variants,id=>"样片 "+data.samples[id].name==name);variant=Math.Max(0,j);}
 void Locate(Vector3 p,float s){SinkingStarGallery.Frame(p,s);if(gameFollows)SinkingStarGallery.Aim(root.GetComponentInChildren<Camera>(),p,s);}
 void Home(){if(area)Locate(SinkingStarGallery.Home(root),6.65f);}
 void Go(int i){index=i;Sync();Display();Selection.activeTransform=Card;Locate(Card.position,3.48f);}
 int[] Order(){if(F.variants.Length==0)return F.maps;int j=F.variants[variant];var s=data.samples[j];var l=plan.looks[j];return new[]{s.a,l.mix,s.n,s.tint,s.b,s.nB,s.tintB,l.cm,s.opacity}.Concat(F.maps).Where(i=>i>=0).Distinct().ToArray();}
 void Display(){var ord=Order();page=Mathf.Clamp(page,0,Mathf.Max(0,(ord.Length-1)/4));var inputs=Card.Find("关联贴图");var visible=ord.Skip(page*4).Take(4).ToList();
  foreach(Transform t in inputs){int n=visible.IndexOf(int.Parse(t.name));if(n>=0)t.localPosition=new Vector3(SinkingStarGallery.SlotX(n),0,0);t.gameObject.SetActive(n>=0);}
  if(F.variants.Length>0){var hero=Card.Find("效果").GetChild(0);string s=data.samples[F.variants[variant]].name;hero.name=s;hero.GetComponent<MeshRenderer>().sharedMaterial=mats["样片 "+s];}
  SceneView.RepaintAll();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
 }
 void OnGUI(){
  if(!root)Map();if(!area){if(GUILayout.Button("打开材质展区"))Open();return;}
  scroll=EditorGUILayout.BeginScrollView(scroll);EditorGUILayout.LabelField("沉星之序  /  连续材质展区",EditorStyles.boldLabel);
  using(new EditorGUILayout.HorizontalScope()){if(GUILayout.Button("入口总览"))Home();gameFollows=GUILayout.Toggle(gameFollows,"Game 镜头跟随");}
  if(GUILayout.Button("查看荷花与石头模型"))SinkingStarGallery.ShowModels();
  search=EditorGUILayout.TextField("按材质或贴图名搜索",search);
  if(!string.IsNullOrWhiteSpace(search)){bool Has(string s)=>s.IndexOf(search.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
   int shown=0;for(int z=0;z<plan.families.Length&&shown<12;z++){var f=plan.families[z];int hit=Array.FindIndex(f.maps,i=>Has(data.raw[i].name));int look=Array.FindIndex(f.variants,i=>Has(data.samples[i].name));if(!Has(f.key)&&!Has(f.label)&&hit<0&&look<0)continue;shown++;
    if(GUILayout.Button(f.label+" · "+f.key)){Go(z);if(look>=0)variant=look;page=hit>=0?Array.IndexOf(Order(),f.maps[hit])/4:0;Display();}}
  }
  EditorGUILayout.Space();using(new EditorGUILayout.HorizontalScope()){if(GUILayout.Button("上一组"))Go((index-1+area.childCount)%area.childCount);if(GUILayout.Button((index+1)+" / "+area.childCount+"  定位"))Go(index);if(GUILayout.Button("下一组"))Go((index+1)%area.childCount);}
  EditorGUILayout.SelectableLabel(F.key,GUILayout.Height(19));
  var models=Card.Find("原版模型");if(models){bool use=GUILayout.Toggle(models.gameObject.activeSelf,"显示原版模型（关闭可对照平面）");if(use!=models.gameObject.activeSelf){models.gameObject.SetActive(use);Card.Find("效果").gameObject.SetActive(!use);}}
  if(F.variants.Length>0){EditorGUI.BeginChangeCheck();variant=EditorGUILayout.Popup("游戏材质变体",variant,F.variants.Select(i=>data.samples[i].name).ToArray());if(EditorGUI.EndChangeCheck()){page=0;if(models){models.gameObject.SetActive(false);Card.Find("效果").gameObject.SetActive(true);}Display();}
   EditorGUILayout.HelpBox("颜色来源："+plan.looks[F.variants[variant]].reason,MessageType.None);}
  int pages=Mathf.Max(1,(F.maps.Length+3)/4);using(new EditorGUILayout.HorizontalScope()){
   using(new EditorGUI.DisabledScope(page==0))if(GUILayout.Button("前四张")){page--;Display();}
   GUILayout.Label("关联贴图  "+(page+1)+" / "+pages);
   using(new EditorGUI.DisabledScope(page+1>=pages))if(GUILayout.Button("后四张")){page++;Display();}
  }
  EditorGUILayout.Space();EditorGUILayout.LabelField("原图通道（不影响着色效果）");EditorGUI.BeginChangeCheck();channel=GUILayout.Toolbar((int)Shader.GetGlobalFloat("_SSLookdevCh"),new[]{"RGB","R","G","B","Alpha"});if(EditorGUI.EndChangeCheck()){Shader.SetGlobalFloat("_SSLookdevCh",channel);UnityEditorInternal.InternalEditorUtility.RepaintAllViews();}
  var t=Selection.activeTransform;if(t&&t.gameObject.scene.path==SinkingStarGallery.PathName){EditorGUILayout.SelectableLabel(t.name,GUILayout.Height(20));if(GalleryFullResolution.ActiveName==t.name)GUILayout.Label(GalleryFullResolution.Status);}
  EditorGUILayout.EndScrollView();
 }
}
}


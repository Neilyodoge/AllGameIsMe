using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WayfinderStudy.Editor
{
    /// <summary>Samples every imported original motion on the assembled character in Scene view.</summary>
    public sealed class WayfinderMotionBrowser : EditorWindow
    {
        private const string Art = "Assets/_WayfinderStudy/Art/Atlas/Content/Characters";
        private string[] paths = Array.Empty<string>();
        private string search = "";
        private int character;
        private Vector2 scroll;
        private AnimationClip selectedClip;
        private float time;

        [MenuItem("Wayfinder Study/原版动作浏览器")]
        private static void Open()
        {
            GetWindow<WayfinderMotionBrowser>("原版动作浏览器");
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void OnDisable()
        {
            if (AnimationMode.InAnimationMode())
                AnimationMode.StopAnimationMode();
        }

        private void Refresh()
        {
            string absolute = Path.Combine(Directory.GetParent(Application.dataPath).FullName, Art);
            paths = Directory.Exists(absolute)
                ? Directory.GetFiles(absolute, "*.fbx", SearchOption.AllDirectories)
                    .Where(path => path.Replace('\\', '/').Contains("/Animations/"))
                    .Select(path => "Assets" + path.Substring(Application.dataPath.Length).Replace('\\', '/'))
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray()
                : Array.Empty<string>();
        }

        private void OnGUI()
        {
            GUILayout.Label($"已导入原版动作：{paths.Length} 个", EditorStyles.boldLabel);
            character = EditorGUILayout.Popup("预览角色", character, new[] { "温格瑞夫", "妮丝" });
            search = EditorGUILayout.TextField("搜索原版动作名", search);
            if (GUILayout.Button("刷新动作列表")) Refresh();
            if (selectedClip != null)
            {
                GUILayout.Label("当前动作：" + selectedClip.name);
                float nextTime = EditorGUILayout.Slider("预览时间", time, 0, Mathf.Max(0.01f, selectedClip.length));
                if (!Mathf.Approximately(nextTime, time))
                {
                    time = nextTime;
                    Sample();
                }
                if (GUILayout.Button("停止预览"))
                {
                    selectedClip = null;
                    if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
                }
            }
            string specific = character == 0 ? "/Wayfinders/Wingrave/" : "/Wayfinders/Niss/";
            var filtered = paths.Where(path =>
                    (path.Contains(specific) || path.Contains("/Player_Male/Animations/")) &&
                    (string.IsNullOrEmpty(search) || Path.GetFileNameWithoutExtension(path)
                        .IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
                .Take(250).ToArray();
            GUILayout.Label($"匹配 {filtered.Length} 项（最多显示 250 项，可继续输入名称筛选）");
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (string path in filtered)
            {
                if (!GUILayout.Button(Path.GetFileNameWithoutExtension(path), EditorStyles.linkLabel)) continue;
                selectedClip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .FirstOrDefault(clip => !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
                time = 0;
                Sample();
            }
            EditorGUILayout.EndScrollView();
        }

        private void Sample()
        {
            if (selectedClip == null) return;
            GameObject target = GameObject.Find(character == 0 ? "温格瑞夫" : "妮丝");
            if (target == null)
            {
                ShowNotification(new GUIContent("请先打开《寻路者·初期高地》场景。"));
                return;
            }
            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
            AnimationMode.SampleAnimationClip(target, selectedClip, time);
            SceneView.RepaintAll();
        }
    }
}

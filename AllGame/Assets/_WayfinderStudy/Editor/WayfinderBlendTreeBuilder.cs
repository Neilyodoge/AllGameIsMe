using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace WayfinderStudy.Editor
{
    /// <summary>Recreates the selected Unreal BlendSpace sample layouts in Unity.</summary>
    public static class WayfinderBlendTreeBuilder
    {
        private const string Root = "Assets/_WayfinderStudy";
        private const string Art = Root + "/Art/";

        [Serializable] private sealed class Collection { public BlendData[] items; }
        [Serializable] private sealed class BlendData
        {
            public string path;
            public string type;
            public Axis[] axes;
            public Sample[] samples;
        }
        [Serializable] private sealed class Axis { public string name; public float min; public float max; }
        [Serializable] private sealed class Sample
        {
            public string animation;
            public float x;
            public float y;
            public float rate;
        }

        [MenuItem("Wayfinder Study/重建原版混合动作")]
        public static void Build()
        {
            string source = Root + "/Documentation/Source/blendspaces.json";
            TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(source);
            if (json == null) throw new FileNotFoundException(source);
            Collection collection = JsonUtility.FromJson<Collection>("{\"items\":" + json.text + "}");
            int trees = 0;
            int samples = 0;
            var missing = new List<string>();
            foreach (string character in new[] { "温格瑞夫", "妮丝" })
            {
                string controllerPath = Root + "/Prefabs/Characters/" + character + ".controller";
                AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) throw new FileNotFoundException(controllerPath);
                foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states.ToArray())
                {
                    if (!(child.state.motion is BlendTree previous)) continue;
                    controller.layers[0].stateMachine.RemoveState(child.state);
                    UnityEngine.Object.DestroyImmediate(previous, true);
                }
                foreach (BlendData blend in collection.items)
                {
                    string specific = character == "温格瑞夫" ? "/Wayfinders/Wingrave/" : "/Wayfinders/Niss/";
                    if (!blend.path.Contains("/Player_Male/") && !blend.path.Contains(specific)) continue;
                    if (blend.axes == null || blend.axes.Length == 0 || blend.samples == null) continue;
                    string first = string.IsNullOrWhiteSpace(blend.axes[0].name) ? "横向速度" : blend.axes[0].name;
                    string second = blend.axes.Length > 1 && !string.IsNullOrWhiteSpace(blend.axes[1].name)
                        ? blend.axes[1].name : "纵向速度";
                    AddFloatParameter(controller, first);
                    if (blend.axes.Length > 1) AddFloatParameter(controller, second);
                    var tree = new BlendTree
                    {
                        name = blend.path.Substring(blend.path.LastIndexOf('/') + 1).Replace('.', '_'),
                        blendType = blend.axes.Length > 1 ? BlendTreeType.FreeformCartesian2D : BlendTreeType.Simple1D,
                        blendParameter = first,
                        blendParameterY = second,
                        useAutomaticThresholds = false
                    };
                    AssetDatabase.AddObjectToAsset(tree, controller);
                    foreach (Sample sample in blend.samples)
                    {
                        if (string.IsNullOrEmpty(sample.animation)) continue;
                        string package = sample.animation.Split('.')[0];
                        string path = Art + package + ".fbx";
                        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                            .FirstOrDefault(asset => !asset.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
                        if (clip == null) { missing.Add(blend.path + " -> " + sample.animation); continue; }
                        if (blend.axes.Length > 1) tree.AddChild(clip, new Vector2(sample.x, sample.y));
                        else tree.AddChild(clip, sample.x);
                        samples++;
                    }
                    if (tree.children.Length == 0)
                    {
                        UnityEngine.Object.DestroyImmediate(tree, true);
                        continue;
                    }
                    AnimatorState state = controller.layers[0].stateMachine.AddState(tree.name);
                    state.motion = tree;
                    trees++;
                }
                EditorUtility.SetDirty(controller);
            }
            AssetDatabase.SaveAssets();
            string report = Root + "/Documentation/Source/blendtree_build_report.txt";
            File.WriteAllLines(Path.Combine(Directory.GetParent(Application.dataPath).FullName, report),
                new[] { $"Unity BlendTrees: {trees}", $"Linked samples: {samples}", $"Missing samples: {missing.Count}" }.Concat(missing),
                Encoding.UTF8);
            AssetDatabase.Refresh();
            Debug.Log($"Wayfinder 原版混合动作：{trees} 棵 BlendTree，{samples} 个样本，缺少 {missing.Count} 个样本。");
        }

        private static void AddFloatParameter(AnimatorController controller, string name)
        {
            if (!controller.parameters.Any(parameter => parameter.name == name))
                controller.AddParameter(name, AnimatorControllerParameterType.Float);
        }
    }
}

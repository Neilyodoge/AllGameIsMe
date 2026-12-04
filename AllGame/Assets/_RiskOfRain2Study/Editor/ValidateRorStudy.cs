using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RiskOfRainStudy
{
    public static class ValidateRorStudy
    {
        [MenuItem("雨中冒险2/验证来源随机与动画")]
        static void ValidateMenu() => Debug.Log(Validate());
        public static string Validate()
        {
            var layout = Object.FindObjectOfType<RorLayoutRandomizer>();
            if (layout == null) throw new Exception("请先打开展示场景");
            int oldSeed = layout.seed;
            var signatures = new HashSet<string>();
            // Test against the original RNG assembly, rather than a second copy of our implementation.
            var assembly = System.Reflection.Assembly.LoadFile(@"D:\game\steam\steamapps\common\Risk of Rain 2\Risk of Rain 2_Data\Managed\HGCSharpUtils.dll");
            var type = assembly.GetType("Xoroshiro128Plus", true); var range = type.GetMethod("RangeInt");
            int rngChecks = 0;
            try
            {
                for (int seed = 0; seed < 1024; seed++)
                {
                    layout.seed = seed; layout.Apply(); string first = layout.Signature(); layout.Apply();
                    if (first != layout.Signature()) throw new Exception("重复种子不一致"); signatures.Add(first);
                    object original = Activator.CreateInstance(type, new object[] { (ulong)seed });
                    foreach (var g in layout.groups)
                    {
                        int n = (int)range.Invoke(original, new object[] { g.min, g.max + 1 });
                        int[] indices = Enumerable.Range(0, g.objects.Length).ToArray();
                        for (int i = indices.Length - 1; i > 0; i--) { int j = (int)range.Invoke(original, new object[] { 0, i + 1 }); int temp = indices[i]; indices[i] = indices[j]; indices[j] = temp; }
                        for (int i = 0; i < indices.Length; i++) { if (g.objects[indices[i]].activeSelf != (i < n)) throw new Exception("与原版随机序列不匹配：" + seed); rngChecks++; }
                        foreach (var e in layout.enableEvents) if (e.owner.activeInHierarchy && e.target.activeSelf != e.active) throw new Exception("原版桥梁事件未应用");
                    }
                }
            }
            finally { layout.seed = oldSeed; layout.Apply(); }
            int clipsChecked = 0, samples = 0, bindings = 0;
            var motion = new List<object>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { BuildRorStudy.Root + "/Prefabs" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var source = prefab.GetComponent<RorEnemyDemo>(); if (source == null) continue;
                var instance = Object.Instantiate(prefab); instance.hideFlags = HideFlags.HideAndDontSave;
                var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>(); var baked = new Mesh();
                try
                {
                    var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { BuildRorStudy.Root + "/Generated/Animations" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => Path.GetFileName(p).StartsWith(source.kind + "_")).Select(AssetDatabase.LoadAssetAtPath<AnimationClip>);
                    foreach (var clip in clips)
                    {
                        foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                        {
                            if (!string.IsNullOrEmpty(binding.path) && instance.transform.Find(binding.path) == null) throw new Exception("骨骼路径缺失：" + clip.name + ": " + binding.path);
                            bindings++;
                        }
                        float maxBounds = 0, movement = 0; Vector3[] first = null;
                        for (int i = 0; i <= 8; i++)
                        {
                            clip.SampleAnimation(instance, clip.length * i / 8); skin.BakeMesh(baked); var vertices = baked.vertices;
                            if (first == null) first = vertices;
                            for (int v = 0; v < vertices.Length; v++)
                            {
                                if (float.IsNaN(vertices[v].sqrMagnitude) || float.IsInfinity(vertices[v].sqrMagnitude)) throw new Exception("骨骼产生非法顶点：" + clip.name);
                                movement = Mathf.Max(movement, (vertices[v] - first[v]).magnitude);
                            }
                            maxBounds = Mathf.Max(maxBounds, baked.bounds.size.magnitude); samples++;
                        }
                        if (maxBounds > skin.sharedMesh.bounds.size.magnitude * 8) throw new Exception("蒙皮飞散：" + clip.name);
                        motion.Add(new { kind = source.kind, clip = clip.name, maxBounds, movement }); clipsChecked++;
                    }
                }
                finally { Object.DestroyImmediate(baked); Object.DestroyImmediate(instance); }
            }
            var all = Object.FindObjectsOfType<Renderer>(true).Where(r => r.gameObject.scene.IsValid()).ToArray();
            int badMaterials = all.Count(r => r.sharedMaterials.Any(m => m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || !m.shader.isSupported));
            if (badMaterials != 0) throw new Exception("材质／Shader异常：" + badMaterials);
            var report = new { rngChecks, seeds = 1024, visibleSelections = signatures.Count, clipsChecked, samples, bindings, badMaterials, motion };
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            Directory.CreateDirectory("Logs/RiskOfRain2"); File.WriteAllText("Logs/RiskOfRain2/validation.json", json);
            return Newtonsoft.Json.JsonConvert.SerializeObject(new { rngChecks, seeds = 1024, visibleSelections = signatures.Count, clipsChecked, samples, bindings, badMaterials });
        }
    }
}

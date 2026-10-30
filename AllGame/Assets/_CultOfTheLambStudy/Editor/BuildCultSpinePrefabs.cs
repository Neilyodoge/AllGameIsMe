using System;
using System.IO;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CultOfTheLambStudy
{
    public sealed class CultSpineTextureImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_CultOfTheLambStudy/Art/Spine/",
                StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
        }
    }

    public static class BuildCultSpinePrefabs
    {
        private const string Root = "Assets/_CultOfTheLambStudy";
        private const string Art = Root + "/Art/Spine/";
        private const string Prefabs = Root + "/Prefabs/Characters/";

        private struct Entry
        {
            public string folder, atlas, skeleton, image, output, animation;
            public Entry(string folder, string atlas, string skeleton, string image,
                string output, string animation)
            {
                this.folder = folder; this.atlas = atlas; this.skeleton = skeleton;
                this.image = image; this.output = output; this.animation = animation;
            }
        }

        private static readonly Entry[] Entries = {
            new Entry("Player", "player-main_Atlas.atlas.txt", "player-main.skel.bytes",
                "player-main.png", "圣羊", "idle"),
            new Entry("HumanEnemy", "Human_Atlas.atlas.txt", "Human.skel.bytes",
                "Human.png", "黑暗森林·人形敌人", "idle"),
            new Entry("ForestWormBoss", "ForestWormBoss_Atlas.atlas.txt", "ForestWormBoss.skel.bytes",
                "ForestWormBoss.png", "黑暗森林·森林蠕虫首领", "idle")
        };

        [MenuItem("咩咩启示录研究/重建原版 Spine 角色")]
        public static void Build()
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                Prefabs));
            foreach (Entry entry in Entries) BuildOne(entry);
            AssetDatabase.SaveAssets();
            Debug.Log("原版 Spine 角色 prefab 已重建。 ");
        }

        private static void BuildOne(Entry entry)
        {
            string root = Art + entry.folder + "/";
            var atlasText = Load<TextAsset>(root + entry.atlas);
            var skeletonText = Load<TextAsset>(root + entry.skeleton);
            var texture = Load<Texture2D>(root + entry.image);
            string assetRoot = Prefabs + entry.folder + "/";
            Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                assetRoot));
            string materialPath = assetRoot + "OriginalAtlas.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) throw new InvalidOperationException("Sprites/Default Shader 不可用");
                material = new Material(shader) { name = entry.output + "·原版图集" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            string atlasPath = assetRoot + "OriginalAtlas.asset";
            var atlas = AssetDatabase.LoadAssetAtPath<SpineAtlasAsset>(atlasPath);
            if (atlas == null)
            {
                atlas = ScriptableObject.CreateInstance<SpineAtlasAsset>();
                atlas.name = entry.output + "·图集";
                AssetDatabase.CreateAsset(atlas, atlasPath);
            }
            atlas.atlasFile = atlasText;
            atlas.materials = new[] { material };
            atlas.Clear();
            EditorUtility.SetDirty(atlas);
            string skeletonPath = assetRoot + "OriginalSkeleton.asset";
            var skeleton = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(skeletonPath);
            if (skeleton == null)
            {
                skeleton = ScriptableObject.CreateInstance<SkeletonDataAsset>();
                skeleton.name = entry.output + "·原版动作";
                AssetDatabase.CreateAsset(skeleton, skeletonPath);
            }
            skeleton.atlasAssets = new AtlasAssetBase[] { atlas };
            skeleton.skeletonJSON = skeletonText;
            skeleton.scale = 0.005f;
            skeleton.Clear();
            EditorUtility.SetDirty(skeleton);
            var parsed = skeleton.GetSkeletonData(false);
            if (parsed == null || parsed.Animations.Count == 0)
                throw new InvalidDataException(entry.folder + " Spine 动画解析失败");
            var go = new GameObject(entry.output);
            try
            {
                var visual = new GameObject("原版骨骼显示");
                visual.transform.SetParent(go.transform, false);
                visual.transform.localRotation = Quaternion.Euler(-60, 0, 0);
                visual.layer = entry.folder == "Player" ? 14 : entry.folder == "ForestWormBoss" ? 11 : 9;
                var animation = visual.AddComponent<SkeletonAnimation>();
                animation.skeletonDataAsset = skeleton;
                animation.initialSkinName = entry.folder == "Player" ? "Lamb_0" :
                    entry.folder == "ForestWormBoss" ? "Normal" : "default";
                animation.loop = true;
                animation.zSpacing = entry.folder == "Player" ? -0.0005f :
                    entry.folder == "ForestWormBoss" ? -0.0008f : -0.0033f;
                animation.Initialize(true);
                animation.AnimationName = parsed.FindAnimation(entry.animation) != null ?
                    entry.animation : parsed.Animations.Items[0].Name;
                if (!animation.valid) throw new InvalidDataException(entry.folder + " Spine 渲染初始化失败");
                var originalMaterial = go.AddComponent<CultSpineOriginalMaterial>();
                originalMaterial.group = entry.folder;
                originalMaterial.Apply();
                animation.Update(0);
                animation.LateUpdate();
                PrefabUtility.SaveAsPrefabAsset(go, assetRoot + entry.output + ".prefab");
                Debug.Log(entry.output + "：" + parsed.Animations.Count + " 段原版 Spine 动画");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException("原版动画资源缺失：" + path);
            return asset;
        }

        [MenuItem("咩咩启示录研究/导出原版动作名称")]
        public static void DumpAnimationNames()
        {
            string project = Directory.GetParent(Application.dataPath).FullName;
            string folder = Path.Combine(project, "Logs/CultBuild");
            Directory.CreateDirectory(folder);
            foreach (Entry entry in Entries)
            {
                var asset = Load<SkeletonDataAsset>(Prefabs + entry.folder + "/OriginalSkeleton.asset");
                var data = asset.GetSkeletonData(false);
                var names = new string[data.Animations.Count];
                for (int i = 0; i < names.Length; i++) names[i] = data.Animations.Items[i].Name;
                File.WriteAllLines(Path.Combine(folder, entry.folder + "Animations.txt"), names);
            }
        }

        [MenuItem("咩咩启示录研究/创建动作预览场景")]
        public static void BuildAnimationPreview()
        {
            Build();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            for (int i = 0; i < Entries.Length; i++)
            {
                Entry entry = Entries[i];
                var prefab = Load<GameObject>(Prefabs + entry.folder + "/" + entry.output + ".prefab");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = new Vector3(i == 0 ? -2f : 2f, -1f, 0f);
            }
            var cameraObject = new GameObject("动作预览镜头");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.13f, 0.18f);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.AddComponent<AudioListener>();
            string scenePath = Root + "/Scenes/圣羊与敌人动作预览.unity";
            Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                Root + "/Scenes"));
            EditorSceneManager.SaveScene(scene, scenePath);
        }
    }
}

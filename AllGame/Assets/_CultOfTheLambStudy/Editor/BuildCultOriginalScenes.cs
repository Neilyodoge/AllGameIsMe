using System;
using System.Collections.Generic;
using System.IO;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace CultOfTheLambStudy
{
    [Serializable] internal class SourceArtIndex
    {
        public SourceLayer[] sortingLayers;
        public SourceArt[] assetList;
    }
    [Serializable] internal class SourceLayer { public string name; public long uniqueID; }
    [Serializable] internal class SourceArt
    {
        public string key, kind, output;
        public float pixelsPerUnit;
        public float[] pivot, border;
    }
    [Serializable] internal class SourceHierarchy { public string label, sourceAsset, bundle; public SourceNode[] nodes; }
    [Serializable] internal class SourceNode
    {
        public string id, parent, name, mesh;
        public bool active, normalActive;
        public int layer;
        public SourceSeason season;
        public float[] position, rotation, scale, worldEuler;
        public SourceSprite sprite;
        public SourceMeshRenderer meshRenderer;
        public SourceMeshRenderer shapeRenderer;
        public SourceShape shape;
        public SourceCollider[] colliders;
        public SourceLight light;
    }
    [Serializable] internal class SourceSeason
    {
        public bool activateOnWinter, disableOnWinter, onlyWinterMode, useRenderer;
    }
    [Serializable] internal class SourceSprite
    {
        public string key, material;
        public bool enabled, flipX, flipY;
        public float[] color, size;
        public long sortingLayerId;
        public int sortingOrder, drawMode;
        public int shadowCastingMode;
        public bool receiveShadows;
    }
    [Serializable] internal class SourceMeshRenderer
    {
        public bool enabled;
        public string[] materials;
        public long sortingLayerId;
        public int sortingOrder;
        public int shadowCastingMode;
        public bool receiveShadows;
    }
    [Serializable] internal class SourceCollider
    {
        public string type;
        public bool enabled, isTrigger;
        public float[] offset, size;
        public float radius;
    }
    [Serializable] internal class SourceLight
    {
        public bool enabled;
        public int type;
        public float[] color;
        public float intensity, range;
    }

    public static class BuildCultOriginalScenes
    {
        private const string Root = "Assets/_CultOfTheLambStudy";
        private const string Source = Root + "/Documentation/Source/";
        private const string PrefabFolder = Root + "/Prefabs/OriginalScenes/";
        private const string SceneFolder = Root + "/Scenes/";
        private static readonly Dictionary<int, Mesh> Builtin = new Dictionary<int, Mesh>();
        private static readonly Dictionary<string, SourceArt> Art = new Dictionary<string, SourceArt>();
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static readonly HashSet<long> ValidLayerIds = new HashSet<long>();
        private static int missingSprites, missingMeshes, spriteRenderers, meshRenderers, colliders;
        private static readonly List<CultRendererBinding> Bindings = new List<CultRendererBinding>();

        public static void RebuildAndAudit()
        {
            Build();
            AuditCultScenes.Run();
        }

        [MenuItem("咩咩启示录研究/重建原版家园与首领房")]
        public static void Build()
        {
            Art.Clear(); Sprites.Clear(); Meshes.Clear(); ValidLayerIds.Clear();
            missingSprites = missingMeshes = spriteRenderers = meshRenderers = colliders = 0;
            GameRenderConfigurationSwitcher.SwitchCult();
            CultMaterialTextureImport.ConfigureAll();
            CultOriginalMaterials.ValidateAll();
            BuildCultSpinePrefabs.Build();
            var index = Read<SourceArtIndex>(Source + "scene_art_manifest.json");
            EnsureSortingLayers(index.sortingLayers);
            AssetDatabase.SaveAssets();
            foreach (var layer in index.sortingLayers) ValidLayerIds.Add(layer.uniqueID);
            foreach (SourceArt item in index.assetList) Art[item.key] = item;
            ImportSprites(index.assetList);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildCultSpriteShapes.Prepare(Art);
            EnsureFolder(PrefabFolder);
            EnsureFolder(SceneFolder);
            var home = BuildPrefab("家园_hierarchy.json", "家园·原版中心区域.prefab");
            var door = BuildPrefab("家园入口_hierarchy.json", "家园·原版入口.prefab");
            var shrine = BuildPrefab("家园神殿扩展_hierarchy.json", "家园·原版神殿扩展.prefab");
            var bossAssets = BuildPrefab("黑暗森林首领房资源_hierarchy.json", "黑暗森林首领房·原版资源.prefab");
            var bossRoom = BuildPrefab("黑暗森林首领房_hierarchy.json", "黑暗森林首领房·原版房间.prefab");
            BuildScene("家园", home, door, shrine);
            BuildScene("战斗", bossRoom, bossAssets);
            AssetDatabase.SaveAssets();
            string report = "原版层级构建：SpriteRenderer=" + spriteRenderers +
                            "，MeshRenderer=" + meshRenderers + "，Collider2D=" + colliders +
                            "，缺失 Sprite=" + missingSprites + "，缺失 Mesh=" + missingMeshes + ".\n";
            string project = Directory.GetParent(Application.dataPath).FullName;
            string log = Path.Combine(project, "Logs/CultBuild/scene_build_report.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            File.WriteAllText(log, report);
            if (missingSprites > 0 || missingMeshes > 0)
                throw new InvalidDataException(report);
            Debug.Log(report);
        }

        private static GameObject BuildPrefab(string sourceFile, string outputFile)
        {
            var data = Read<SourceHierarchy>(Source + sourceFile);
            Bindings.Clear();
            var root = new GameObject(data.label + "（原版层级）");
            var created = new Dictionary<string, GameObject>(data.nodes.Length);
            int enabledCount = 0;
            foreach (var node in data.nodes)
            {
                if (!node.normalActive) continue;
                var go = new GameObject(node.name);
                go.layer = node.layer;
                if (node.parent.Length > 0 && created.TryGetValue(node.parent, out var parent))
                    go.transform.SetParent(parent.transform, false);
                else
                    go.transform.SetParent(root.transform, false);
                go.transform.localPosition = V3(node.position);
                go.transform.localRotation = new Quaternion(node.rotation[0], node.rotation[1],
                                                            node.rotation[2], node.rotation[3]);
                go.transform.localScale = V3(node.scale);
                if (node.worldEuler != null) go.transform.rotation = Quaternion.Euler(V3(node.worldEuler));
                created[node.id] = go;
                enabledCount++;
                AddSprite(go, node.sprite, node.season);
                AddMesh(go, node.mesh, node.meshRenderer, node.season);
                var shapeBinding = BuildCultSpriteShapes.Add(go, node.shape, node.shapeRenderer);
                if (shapeBinding != null) Bindings.Add(shapeBinding);
                AddColliders(go, node.colliders);
                AddLight(go, node.light);
            }
            var binding = root.AddComponent<CultOriginalRenderBindings>();
            binding.bindings = Bindings.ToArray();
            binding.Apply();
            string path = PrefabFolder + outputFile;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            if (prefab == null) throw new InvalidDataException("Prefab 保存失败：" + path);
            Debug.Log(data.label + "：从原版层级创建 " + enabledCount + " 个启用物件");
            return prefab;
        }

        private static void AddSprite(GameObject go, SourceSprite source, SourceSeason season)
        {
            if (source == null || source.color == null) return;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.enabled = season != null && season.useRenderer ? season.disableOnWinter : source.enabled;
            if (!string.IsNullOrEmpty(source.key))
            {
                if (!Sprites.TryGetValue(source.key, out var sprite))
                {
                    if (Art.TryGetValue(source.key, out var art))
                        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(art.output);
                    Sprites[source.key] = sprite;
                }
                renderer.sprite = sprite;
                if (sprite == null) missingSprites++;
            }
            renderer.color = C(source.color);
            renderer.shadowCastingMode = (ShadowCastingMode)source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            if (!string.IsNullOrEmpty(source.material))
                Bindings.Add(new CultRendererBinding { renderer = renderer,
                    materialKeys = new[] { source.material }, sourceEnabled = renderer.enabled });
            renderer.flipX = source.flipX;
            renderer.flipY = source.flipY;
            renderer.sortingLayerID = ValidLayerIds.Contains(source.sortingLayerId) ?
                                      unchecked((int)source.sortingLayerId) : 0;
            renderer.sortingOrder = source.sortingOrder;
            if (source.drawMode == 1) renderer.drawMode = SpriteDrawMode.Sliced;
            if (source.drawMode == 2) renderer.drawMode = SpriteDrawMode.Tiled;
            if (source.drawMode != 0 && source.size != null)
                renderer.size = new Vector2(source.size[0], source.size[1]);
            spriteRenderers++;
        }

        private static void AddMesh(GameObject go, string key, SourceMeshRenderer source, SourceSeason season)
        {
            if (source != null && source.materials == null) source = null;
            if (string.IsNullOrEmpty(key) && source == null) return;
            if (go.GetComponent<SpriteRenderer>() != null)
            {
                var meshChild = new GameObject("原版网格层");
                meshChild.layer = go.layer;
                meshChild.transform.SetParent(go.transform, false);
                go = meshChild;
            }
            Mesh mesh = null;
            if (!string.IsNullOrEmpty(key))
            {
                if (key.StartsWith("unity default resources_", StringComparison.Ordinal))
                {
                    int pathId = int.Parse(key.Substring("unity default resources_".Length));
                    mesh = GetBuiltinMesh(pathId);
                }
                else
                {
                    if (!Meshes.TryGetValue(key, out mesh))
                    {
                        if (Art.TryGetValue(key, out var art))
                            mesh = AssetDatabase.LoadAssetAtPath<Mesh>(art.output);
                        Meshes[key] = mesh;
                    }
                }
                if (mesh == null) missingMeshes++;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
            }
            if (source != null)
            {
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.enabled = season != null && season.useRenderer ? season.disableOnWinter : source.enabled;
                renderer.shadowCastingMode = (ShadowCastingMode)source.shadowCastingMode;
                renderer.receiveShadows = source.receiveShadows;
                Bindings.Add(new CultRendererBinding { renderer = renderer,
                    materialKeys = source.materials, sourceEnabled = renderer.enabled });
                renderer.sortingLayerID = ValidLayerIds.Contains(source.sortingLayerId) ?
                                          unchecked((int)source.sortingLayerId) : 0;
                renderer.sortingOrder = source.sortingOrder;
                meshRenderers++;
            }
        }

        [MenuItem("咩咩启示录研究/恢复原版材质绑定")]
        public static void HideUnrestoredMeshEffects()
        {
            foreach (string file in new[] {
                "家园·原版中心区域.prefab", "家园·原版入口.prefab",
                "家园·原版神殿扩展.prefab", "黑暗森林首领房·原版资源.prefab",
                "黑暗森林首领房·原版房间.prefab" })
            {
                string path = PrefabFolder + file;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var binding in root.GetComponentsInChildren<CultOriginalRenderBindings>(true))
                        binding.Apply();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
        }

        private static Mesh GetBuiltinMesh(int pathId)
        {
            if (Builtin.TryGetValue(pathId, out var mesh)) return mesh;
            PrimitiveType type;
            switch (pathId)
            {
                case 10200: type = PrimitiveType.Capsule; break;
                case 10202: type = PrimitiveType.Cube; break;
                case 10206: type = PrimitiveType.Cylinder; break;
                case 10207: type = PrimitiveType.Sphere; break;
                case 10209: type = PrimitiveType.Plane; break;
                case 10210: type = PrimitiveType.Quad; break;
                default: return null;
            }
            var primitive = GameObject.CreatePrimitive(type);
            mesh = primitive.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(primitive);
            Builtin[pathId] = mesh;
            return mesh;
        }

        private static void AddColliders(GameObject go, SourceCollider[] source)
        {
            if (source == null) return;
            foreach (var item in source)
            {
                Collider2D collider = null;
                if (item.type == "BoxCollider2D")
                {
                    var box = go.AddComponent<BoxCollider2D>();
                    if (item.size != null) box.size = new Vector2(item.size[0], item.size[1]);
                    collider = box;
                }
                else if (item.type == "CircleCollider2D")
                {
                    var circle = go.AddComponent<CircleCollider2D>();
                    circle.radius = item.radius;
                    collider = circle;
                }
                if (collider == null) continue;
                collider.enabled = item.enabled;
                collider.isTrigger = item.isTrigger;
                if (item.offset != null) collider.offset = new Vector2(item.offset[0], item.offset[1]);
                colliders++;
            }
        }

        private static void AddLight(GameObject go, SourceLight source)
        {
            if (source == null || source.color == null) return;
            var light = go.AddComponent<Light>();
            light.enabled = source.enabled;
            light.type = source.type == 0 ? LightType.Spot :
                         source.type == 1 ? LightType.Directional : LightType.Point;
            light.color = C(source.color);
            light.intensity = source.intensity;
            light.range = source.range;
        }

        private static void BuildScene(string kind, params GameObject[] prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var prefab in prefabs) PrefabUtility.InstantiatePrefab(prefab);
            // Native RenderSettings and Sun/Moon_Dirlight from the selected source scenes.
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.212f, 0.227f, 0.259f);
            RenderSettings.ambientIntensity = 1;
            var sun = new GameObject("原版日月主光").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Color.white;
            sun.intensity = 1;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0;
            sun.shadowNearPlane = 0.2f;
            sun.transform.rotation = kind == "家园" ?
                new Quaternion(-0.21388407f, 0.18913028f, -0.63485366f, 0.71794444f) :
                new Quaternion(-0.13052596f, 0, 0, 0.99144495f);
            RenderSettings.sun = sun;
            var cameraGo = new GameObject("主镜头");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.rotation = Quaternion.Euler(-45, 0, 0);
            var camera = cameraGo.AddComponent<Camera>();
            camera.fieldOfView = 60;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100;
            camera.cullingMask = 564657975;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.depthTextureMode = DepthTextureMode.Depth;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = kind == "家园" ? new Color(0.13f, 0.10f, 0.18f) :
                                     new Color(0.07f, 0.08f, 0.12f);
            cameraGo.AddComponent<AudioListener>();
            var lighting = cameraGo.AddComponent<CultOriginalLighting>();
            lighting.kind = kind == "家园" ? "home" : "battle";
            lighting.mainLight = sun;
            lighting.Apply();
            cameraGo.AddComponent<CultOriginalStencilLighting>();
            cameraGo.AddComponent<CultOriginalColorGrading>();
            string playerPath = Root + "/Prefabs/Characters/Player/圣羊.prefab";
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(playerPath);
            if (player != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(player);
                instance.transform.position = kind == "家园" ?
                    new Vector3(-0.10000023f, 7.33f, -2) : new Vector3(0, -2, -1);
            }
            if (kind == "战斗")
            {
                var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(
                    Root + "/Prefabs/Characters/ForestWormBoss/黑暗森林·森林蠕虫首领.prefab");
                if (enemy != null)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(enemy);
                    instance.transform.position = new Vector3(-0.09f, 0.4478104f, 0);
                }
            }
            WireCurrentScene(kind == "家园");
            string path = SceneFolder + (kind == "家园" ? "咩咩启示录·家园.unity" : "咩咩启示录·黑暗森林战斗.unity");
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("场景已创建：" + path);
        }

        [MenuItem("咩咩启示录研究/接入战斗与家园操作")]
        public static void WireExistingScenes()
        {
            foreach (bool home in new[] { true, false })
            {
                string path = SceneFolder + (home ? "咩咩启示录·家园.unity" :
                                              "咩咩启示录·黑暗森林战斗.unity");
                Scene scene = EditorSceneManager.OpenScene(path);
                WireCurrentScene(home);
                EditorSceneManager.SaveScene(scene, path);
            }
            AssetDatabase.SaveAssets();
        }

        private static void WireCurrentScene(bool home)
        {
            GameObject playerObject = GameObject.Find("圣羊");
            if (playerObject == null) throw new InvalidDataException("圣羊 prefab 未在场景中");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(playerObject);
            var player = playerObject.GetComponent<CultStudyPlayer>() ??
                         playerObject.AddComponent<CultStudyPlayer>();
            player.home = home;
            CultStudyHome homeLogic = null;
            CultStudyBoss boss = null;
            if (home)
            {
                GameObject homeRoot = GameObject.Find("家园·原版中心区域");
                if (homeRoot == null) throw new InvalidDataException("原版家园层级未在场景中");
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(homeRoot);
                homeLogic = homeRoot.GetComponent<CultStudyHome>() ??
                            homeRoot.AddComponent<CultStudyHome>();
                player.homeLogic = homeLogic;
            }
            else
            {
                GameObject obsoleteEnemy = GameObject.Find("黑暗森林·人形敌人");
                if (obsoleteEnemy != null) UnityEngine.Object.DestroyImmediate(obsoleteEnemy);
                GameObject bossObject = GameObject.Find("黑暗森林·森林蠕虫首领");
                if (bossObject == null)
                {
                    var sourceBoss = AssetDatabase.LoadAssetAtPath<GameObject>(
                        Root + "/Prefabs/Characters/ForestWormBoss/黑暗森林·森林蠕虫首领.prefab");
                    if (sourceBoss == null) throw new InvalidDataException("原版首领 prefab 未导入");
                    bossObject = (GameObject)PrefabUtility.InstantiatePrefab(sourceBoss);
                    bossObject.transform.position = new Vector3(-0.09f, 0.4478104f, 0);
                }
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(bossObject);
                boss = bossObject.GetComponent<CultStudyBoss>() ??
                       bossObject.AddComponent<CultStudyBoss>();
                boss.player = player;
                player.boss = boss;
            }
            var camera = Camera.main;
            if (camera == null) throw new InvalidDataException("场景主镜头缺失");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(camera.gameObject);
            var follow = camera.GetComponent<CultStudyCamera>() ??
                         camera.gameObject.AddComponent<CultStudyCamera>();
            follow.target = player.transform;
            follow.SnapToTarget();
            var hudObject = GameObject.Find("中文战斗与家园界面") ?? new GameObject("中文战斗与家园界面");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(hudObject);
            var hud = hudObject.GetComponent<CultStudyHud>() ?? hudObject.AddComponent<CultStudyHud>();
            hud.home = home;
            hud.player = player;
            hud.boss = boss;
            hud.homeLogic = homeLogic;
            hud.chineseFont = AssetDatabase.LoadAssetAtPath<Font>(
                Root + "/Art/Fonts/NotoSansSC-Regular.otf");
            if (hud.chineseFont == null) throw new FileNotFoundException("原版简体中文字体缺失");
        }

        private static void ImportSprites(SourceArt[] assets)
        {
            foreach (var art in assets)
            {
                if (art.kind != "Sprite") continue;
                var importer = AssetImporter.GetAtPath(art.output) as TextureImporter;
                if (importer == null) continue;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                var pivot = new Vector2(art.pivot[0], art.pivot[1]);
                var border = new Vector4(art.border[0], art.border[1], art.border[2], art.border[3]);
                if (importer.textureType == TextureImporterType.Sprite &&
                    importer.spriteImportMode == SpriteImportMode.Single &&
                    settings.spriteAlignment == (int)SpriteAlignment.Custom && settings.spritePivot == pivot &&
                    importer.spritePixelsPerUnit == art.pixelsPerUnit && importer.spriteBorder == border &&
                    !importer.mipmapEnabled && importer.alphaIsTransparency &&
                    importer.textureCompression == TextureImporterCompression.Uncompressed) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = art.pixelsPerUnit;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                importer.spriteBorder = new Vector4(art.border[0], art.border[1],
                                                    art.border[2], art.border[3]);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureSortingLayers(SourceLayer[] source)
        {
            var manager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var serialized = new SerializedObject(manager);
            var layers = serialized.FindProperty("m_SortingLayers");
            bool defaultOnly = layers.arraySize == 1 &&
                               layers.GetArrayElementAtIndex(0).FindPropertyRelative("uniqueID").longValue == 0;
            if (defaultOnly) layers.ClearArray();
            var ids = new HashSet<long>();
            for (int i = 0; i < layers.arraySize; i++)
                ids.Add(layers.GetArrayElementAtIndex(i).FindPropertyRelative("uniqueID").longValue);
            foreach (var sourceLayer in source)
            {
                if (!ids.Add(sourceLayer.uniqueID)) continue;
                int index = layers.arraySize;
                layers.InsertArrayElementAtIndex(index);
                var item = layers.GetArrayElementAtIndex(index);
                item.FindPropertyRelative("name").stringValue = sourceLayer.name;
                item.FindPropertyRelative("uniqueID").longValue = sourceLayer.uniqueID;
                item.FindPropertyRelative("locked").intValue = 0;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);
        }

        private static T Read<T>(string path) => JsonUtility.FromJson<T>(File.ReadAllText(path));
        private static Vector3 V3(float[] v) => new Vector3(v[0], v[1], v[2]);
        private static Color C(float[] v) => new Color(v[0], v[1], v[2], v[3]);
        private static void EnsureFolder(string path) => Directory.CreateDirectory(
            Path.Combine(Directory.GetParent(Application.dataPath).FullName, path));
    }
}

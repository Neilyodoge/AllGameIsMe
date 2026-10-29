using System;
using System.Collections.Generic;
using System.IO;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;

namespace DuckovStudy
{
    public sealed class DuckovSceneMeshImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (assetPath != "Assets/_DuckovStudy/Art/OriginalScenes/Textures/sharedassets0.assets/36.png")
                return;
            var importer = (TextureImporter)assetImporter;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/_DuckovStudy/Art/OriginalScenes/Meshes/",
                StringComparison.Ordinal)) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
        }
    }

    /// <summary>Rebuilds inspectable scene prefabs from the original level manifests.</summary>
    public static class BuildDuckovOriginalScenes
    {
        private const string Root = "Assets/_DuckovStudy";
        private const string CatalogPath = Root + "/OriginalScenes/Manifests/catalog.json";
        private const string ManifestRoot = Root + "/OriginalScenes/Manifests/";
        private const string PrefabRoot = Root + "/OriginalScenes/Resources/OriginalScenes/";
        private const string BakedRoot = Root + "/OriginalScenes/BakedMeshes/";

        [Serializable] private sealed class Catalog
        {
            public SceneIndex[] scenes;
            public MeshIndex[] meshes;
            public MaterialData[] materials;
        }

        [Serializable] private sealed class SceneIndex
        {
            public int index;
            public string name;
            public string source;
            public int gameObjects;
            public int transforms;
            public int renderers;
            public int lights;
            public int colliders;
        }

        [Serializable] private sealed class MeshIndex
        {
            public string path;
            public string binary;
            public int subMeshes;
        }

        [Serializable] private sealed class TextureSlot
        {
            public string path;
            public float[] scale;
            public float[] offset;
        }

        [Serializable] private sealed class MaterialData
        {
            public string path;
            public string name;
            public string shaderName;
            public FloatProperty[] floatProperties;
            public ColorProperty[] colorProperties;
            public ArrayBinding[] arrayBindings;
            public TextureSlot splat;
            public int renderQueue;
            public bool transparent;
            public int srcBlend;
            public int dstBlend;
            public TextureSlot @base;
            public TextureSlot normal;
            public TextureSlot emission;
            public float[] baseColor;
            public float[] emissionColor;
            public float cutoff;
            public bool alphaClip;
            public float smoothness;
            public float metallic;
            public int cull;
        }

        [Serializable] private sealed class FloatProperty { public string property; public float value; }
        [Serializable] private sealed class ColorProperty { public string property; public float[] value; }
        [Serializable] private sealed class ArrayBinding { public string property; public TextureArrayData texture; }
        [Serializable] private sealed class TextureArrayData
        {
            public string path;
            public string name;
            public int width, height, depth, mipCount, graphicsFormat, dataSize;
            public int filterMode, aniso, wrapU, wrapV;
            public float mipBias;
        }

        [Serializable] private sealed class SceneData
        {
            public int index;
            public string source;
            public string name;
            public LightingData lighting;
            public NodeData[] nodes;
            public TerrainRecord[] terrains;
        }

        [Serializable] private sealed class TerrainRecord
        {
            public int gameObject;
            public string name;
            public int resolution;
            public float[] size;
            public string heights;
            public string[] alphaTextures;
            public TerrainLayerRecord[] layers;
            public bool drawHeightmap;
            public bool enabled;
        }

        [Serializable] private sealed class TerrainLayerRecord
        {
            public string name;
            public string diffuse;
            public string normal;
            public string mask;
            public float[] tileSize;
            public float[] tileOffset;
            public float metallic;
            public float smoothness;
        }

        [Serializable] private sealed class LightingData
        {
            public LightmapData[] lightmaps;
            public int ambientMode;
            public float[] ambientSkyColor;
            public float[] ambientEquatorColor;
            public float[] ambientGroundColor;
            public float[] ambientProbe;
            public bool fog;
            public float[] fogColor;
            public float fogDensity;
            public int fogMode;
            public float fogStart;
            public float fogEnd;
        }

        [Serializable] private sealed class LightmapData
        {
            public string color;
            public string direction;
            public int width;
            public int height;
            public int colorFormat;
            public int directionFormat;
        }

        [Serializable] private sealed class NodeData
        {
            public int id;
            public int parent;
            public string name;
            public bool active;
            public int layer;
            public float[] position;
            public float[] rotation;
            public float[] scale;
            public bool hasRenderer;
            public RenderData renderer;
            public bool hasLight;
            public LightData light;
            public ColliderData[] colliders;
        }

        [Serializable] private sealed class RenderData
        {
            public string mesh;
            public string[] materials;
            public bool enabled;
            public int castShadows;
            public bool receiveShadows;
            public int staticFirst;
            public int staticCount;
            public bool skinned;
            public int lightmapIndex = -1;
            public float[] lightmapOffset;
        }

        [Serializable] private sealed class LightData
        {
            public int type;
            public bool enabled;
            public float[] color;
            public float intensity;
            public float range;
            public float spotAngle;
            public float innerSpotAngle;
            public int shadows;
        }

        [Serializable] private sealed class ColliderData
        {
            public string kind;
            public bool enabled;
            public bool trigger;
            public float[] center;
            public float[] size;
            public float radius;
            public float height;
            public int direction;
            public string mesh;
            public bool convex;
        }

        [Serializable] private sealed class BuildReport
        {
            public int buildIndex;
            public string scene;
            public int sourceObjects;
            public int importedObjects;
            public int sourceRenderers;
            public int importedRenderers;
            public int sourceLights;
            public int importedLights;
            public int sourceColliders;
            public int importedColliders;
            public string[] issues;
        }

        [MenuItem("Duckov Study/重建初始教学关卡")]
        public static void BuildInitial()
        {
            BuildSelected(new[] { 23, 25 });
            AssembleInitialScene();
        }

        [MenuItem("Duckov Study/Original Scenes/Refresh Source Materials")]
        public static void BuildMaterialsOnly()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Catalog catalog = JsonUtility.FromJson<Catalog>(
                File.ReadAllText(ProjectFile(CatalogPath)));
            if (catalog == null || catalog.materials == null)
                throw new InvalidDataException("Original scene catalog is incomplete");
            BuildMaterials(catalog.materials);
            AssetDatabase.SaveAssets();
            Debug.Log("Refreshed " + catalog.materials.Length + " source materials");
        }

        [MenuItem("Duckov Study/Original Scenes/Restore Source Rendering")]
        public static void RestoreRendering()
        {
            BuildMaterialsOnly();
            RestoreStaticLightmapUvs();
        }

        [MenuItem("Duckov Study/Original Scenes/Restore Static Lightmap UVs")]
        public static void RestoreStaticLightmapUvs()
        {
            Catalog catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(ProjectFile(CatalogPath)));
            var report = new LightmapRestoreReport();
            var skipped = new List<string>();
            var previousIssues = new Dictionary<int, string[]>();
            string buildReportPath = ProjectFile(Root + "/Documentation/original_scene_build_report.json");
            if (File.Exists(buildReportPath))
            {
                ReportWrapper previous = JsonUtility.FromJson<ReportWrapper>(File.ReadAllText(buildReportPath));
                if (previous != null && previous.scenes != null)
                    foreach (BuildReport sceneReport in previous.scenes)
                        previousIssues[sceneReport.buildIndex] = sceneReport.issues ?? Array.Empty<string>();
            }
            foreach (SceneIndex scene in catalog.scenes)
            {
                string bakedPath = BakedRoot + "level" + scene.index + ".asset";
                var baked = new Dictionary<string, Mesh>();
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(bakedPath))
                    if (asset is Mesh mesh) baked[mesh.name] = mesh;
                SceneData data = JsonUtility.FromJson<SceneData>(File.ReadAllText(
                    ProjectFile(ManifestRoot + "level" + scene.index + ".json")));
                previousIssues.TryGetValue(scene.index, out string[] issues);
                // Unity renames the main Mesh asset to the filename (levelN), while
                // subassets retain SourceObject_ID. Reproduce the original build order
                // to identify that first mesh; never silently discard a missing mesh.
                Mesh primary = AssetDatabase.LoadMainAssetAtPath(bakedPath) as Mesh;
                foreach (NodeData candidate in data.nodes)
                {
                    RenderData sourceRecord = candidate.renderer;
                    if (!candidate.hasRenderer || sourceRecord == null || sourceRecord.staticFirst < 0 ||
                        sourceRecord.staticCount < 1 || KnownRendererSkip(candidate, issues) != null) continue;
                    string expectedName = "SourceObject_" + candidate.id;
                    if (!baked.ContainsKey(expectedName) && primary != null &&
                        primary.name == "level" + scene.index)
                    {
                        baked[expectedName] = primary;
                        report.primaryMeshAliases++;
                    }
                    break;
                }
                foreach (NodeData node in data.nodes)
                {
                    RenderData record = node.renderer;
                    if (!node.hasRenderer || record == null || record.staticFirst < 0 ||
                        record.staticCount < 1 || record.lightmapIndex < 0) continue;
                    string context = "level" + scene.index + " (" + scene.name + "), node " +
                        node.id + " (" + node.name + ")";
                    string knownSkip = KnownRendererSkip(node, issues);
                    if (knownSkip != null)
                    {
                        skipped.Add(context + ": " + knownSkip);
                        continue;
                    }
                    if (!baked.TryGetValue("SourceObject_" + node.id, out Mesh target))
                        throw new InvalidDataException("Source static mesh is missing: " + context +
                            "; expected SourceObject_" + node.id + " in " + bakedPath);
                    Mesh source = LoadMesh(record.mesh);
                    if (source == null || source.uv2.Length != source.vertexCount)
                        throw new InvalidDataException("Original lightmap UVs are missing: " + context + "; " + record.mesh);
                    if (record.staticFirst + record.staticCount > source.subMeshCount)
                        throw new InvalidDataException("Source static submesh range is invalid: " + context);
                    var sourceUv = source.uv2;
                    var seen = new HashSet<int>();
                    var uv = new List<Vector2>();
                    Vector4 st = ReadLightmapOffset(record);
                    if (Mathf.Abs(st.x) < 1e-8f || Mathf.Abs(st.y) < 1e-8f)
                        throw new InvalidDataException("Source lightmap scale is zero: " + context);
                    for (int sub = record.staticFirst; sub < record.staticFirst + record.staticCount; sub++)
                        foreach (int vertex in source.GetTriangles(sub))
                            if (seen.Add(vertex))
                                uv.Add(new Vector2((sourceUv[vertex].x - st.z) / st.x,
                                    (sourceUv[vertex].y - st.w) / st.y));
                    if (uv.Count != target.vertexCount)
                        throw new InvalidDataException("Static mesh vertex count differs: " + context);
                    // Always derive from the original source mesh, so repeated refreshes are safe.
                    target.SetUVs(1, uv);
                    EditorUtility.SetDirty(target);
                    report.restored++;
                }
            }
            AssetDatabase.SaveAssets();
            report.skipped = skipped.ToArray();
            string restoreReportPath = Root + "/Documentation/original_lightmap_uv_restore_report.json";
            EnsureDirectory(restoreReportPath);
            File.WriteAllText(ProjectFile(restoreReportPath), JsonUtility.ToJson(report, true));
            AssetDatabase.ImportAsset(restoreReportPath);
            Debug.Log("Restored original lightmap UV transform for " + report.restored +
                " static meshes; resolved " + report.primaryMeshAliases + " main mesh names; " +
                "skipped " + skipped.Count + " previously documented unavailable renderers");
        }

        [Serializable] private sealed class LightmapRestoreReport
        {
            public int restored;
            public int primaryMeshAliases;
            public string[] skipped;
        }

        private static string KnownRendererSkip(NodeData node, string[] previousIssues)
        {
            if (string.IsNullOrEmpty(node.renderer.mesh)) return "manifest has no exportable mesh";
            if (previousIssues != null)
                foreach (string issue in previousIssues)
                    if (issue == "object " + node.id + " has no exportable mesh" ||
                        issue == "object " + node.id + " static batch range is invalid" ||
                        issue.StartsWith("object " + node.id + " mesh import failed: ", StringComparison.Ordinal))
                        return "previous scene build: " + issue;
            return null;
        }

        private static void BuildSelected(int[] selection)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (!File.Exists(ProjectFile(CatalogPath)))
                throw new FileNotFoundException("Run Tools/extract_original_scenes.py first", CatalogPath);
            Catalog catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(ProjectFile(CatalogPath)));
            if (catalog == null || catalog.scenes == null || catalog.meshes == null ||
                catalog.materials == null)
                throw new InvalidDataException("Original scene catalog is incomplete");
            ConfigureMeshes(catalog.meshes);
            BuildMaterials(catalog.materials);
            var reports = new List<BuildReport>();
            foreach (SceneIndex scene in catalog.scenes)
            {
                if (selection != null && Array.IndexOf(selection, scene.index) < 0)
                    continue;
                reports.Add(BuildScene(scene));
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureDirectory(Root + "/Documentation/original_scene_build_report.json");
            File.WriteAllText(ProjectFile(Root + "/Documentation/original_scene_build_report.json"),
                JsonUtility.ToJson(new ReportWrapper { scenes = reports.ToArray() }, true));
            AssetDatabase.ImportAsset(Root + "/Documentation/original_scene_build_report.json");
            Debug.Log("Built " + reports.Count + " original scene prefab(s)");
        }

        [Serializable] private sealed class ReportWrapper { public BuildReport[] scenes; }

        private static void ConfigureMeshes(MeshIndex[] meshes)
        {
            foreach (MeshIndex record in meshes)
            {
                if (!string.IsNullOrEmpty(record.binary))
                    BuildBinaryMesh(record.binary);
                ModelImporter importer = AssetImporter.GetAtPath(record.path) as ModelImporter;
                if (importer == null)
                    throw new InvalidDataException("Source mesh is missing: " + record.path);
                if (importer.isReadable &&
                    importer.materialImportMode == ModelImporterMaterialImportMode.None)
                    continue;
                importer.isReadable = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
        }

        private static string BinaryAssetPath(string binary) =>
            binary.Replace("/SourceData/Meshes/", "/SourceMeshes/")
                .Replace(".meshbin", ".asset");

        private static void BuildBinaryMesh(string binary)
        {
            string path = BinaryAssetPath(binary);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) return;
            EnsureDirectory(path);
            using (var stream = new FileStream(ProjectFile(binary), FileMode.Open, FileAccess.Read))
            using (var reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt32() != 0x314D5642)
                    throw new InvalidDataException("Invalid source mesh binary: " + binary);
                int vertexCount = reader.ReadInt32();
                int subMeshCount = reader.ReadInt32();
                int flags = reader.ReadInt32();
                if (vertexCount < 1 || vertexCount > 10000000 ||
                    subMeshCount < 1 || subMeshCount > 10000)
                    throw new InvalidDataException("Invalid source mesh size: " + binary);
                var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
                if (vertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;
                var vertices = new Vector3[vertexCount];
                for (int i = 0; i < vertexCount; i++)
                    vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                mesh.vertices = vertices;
                if ((flags & 1) != 0)
                {
                    var normals = new Vector3[vertexCount];
                    for (int i = 0; i < vertexCount; i++)
                        normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    mesh.normals = normals;
                }
                for (int channel = 0; channel < 2; channel++)
                {
                    int bit = channel == 0 ? 2 : 4;
                    if ((flags & bit) == 0) continue;
                    var uv = new Vector2[vertexCount];
                    for (int i = 0; i < vertexCount; i++)
                        uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    mesh.SetUVs(channel, new List<Vector2>(uv));
                }
                if ((flags & 8) != 0)
                {
                    var tangents = new Vector4[vertexCount];
                    for (int i = 0; i < vertexCount; i++)
                        tangents[i] = new Vector4(reader.ReadSingle(), reader.ReadSingle(),
                            reader.ReadSingle(), reader.ReadSingle());
                    mesh.tangents = tangents;
                }
                if ((flags & 16) != 0)
                {
                    var colors = new Color[vertexCount];
                    for (int i = 0; i < vertexCount; i++)
                        colors[i] = new Color(reader.ReadSingle(), reader.ReadSingle(),
                            reader.ReadSingle(), reader.ReadSingle());
                    mesh.colors = colors;
                }
                mesh.subMeshCount = subMeshCount;
                for (int sub = 0; sub < subMeshCount; sub++)
                {
                    int count = reader.ReadInt32();
                    if (count < 0 || count % 3 != 0 || count > 30000000)
                        throw new InvalidDataException("Invalid source mesh triangles: " + binary);
                    var triangles = new int[count];
                    for (int i = 0; i < count; i++) triangles[i] = reader.ReadInt32();
                    mesh.SetTriangles(triangles, sub, false);
                }
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
            }
        }

        private static void BuildMaterials(MaterialData[] records)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null)
                throw new InvalidDataException("URP/Lit shader is unavailable");
            foreach (MaterialData record in records)
            {
                bool terrain = false;
                Shader sourceShader = record.shaderName == "ZeroPoint" || record.shaderName.Contains("Unlit") ?
                    Shader.Find("Universal Render Pipeline/Unlit") : shader;
                if (sourceShader == null)
                    throw new InvalidDataException("Source terrain shader is unavailable");
                if (terrain)
                {
                    var shaderMessages = new List<string>();
                    foreach (var message in ShaderUtil.GetShaderMessages(sourceShader))
                        shaderMessages.Add(message.severity + " " + message.platform + " " +
                            message.file + ":" + message.line + " " + message.message);
                    if (ShaderUtil.ShaderHasError(sourceShader) || !sourceShader.isSupported)
                        throw new InvalidDataException("Source terrain shader is unsupported on " +
                            SystemInfo.graphicsDeviceType + ": " + string.Join("\n", shaderMessages));
                }
                EnsureDirectory(record.path);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(record.path);
                if (material == null)
                {
                    material = new Material(sourceShader);
                    AssetDatabase.CreateAsset(material, record.path);
                }
                material.shader = sourceShader;
                material.name = Path.GetFileNameWithoutExtension(record.path);
                if (record.shaderName == "ZeroPoint")
                {
                    // The original procedural light volume has no albedo texture.
                    // An opaque fallback would cover the entire guide map with spheres.
                    material.SetColor("_BaseColor", Color.clear);
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.renderQueue = 3000;
                    EditorUtility.SetDirty(material);
                    continue;
                }
                if (terrain)
                {
                    ApplyTerrainMaterial(material, record);
                    EditorUtility.SetDirty(material);
                    continue;
                }
                material.SetColor("_BaseColor", ReadColor(record.baseColor, Color.white));
                material.SetFloat("_Smoothness", Mathf.Clamp01(record.smoothness));
                material.SetFloat("_Metallic", Mathf.Clamp01(record.metallic));
                material.SetFloat("_Cull", record.cull);
                ApplyTexture(material, "_BaseMap", record.@base, false);
                ApplyTexture(material, "_BumpMap", record.normal, true);
                if (record.normal != null && !string.IsNullOrEmpty(record.normal.path))
                    material.EnableKeyword("_NORMALMAP");
                ApplyTexture(material, "_EmissionMap", record.emission, false);
                Color emission = ReadColor(record.emissionColor, Color.black);
                material.SetColor("_EmissionColor", emission);
                if (emission.maxColorComponent > 0.001f ||
                    record.emission != null && !string.IsNullOrEmpty(record.emission.path))
                    material.EnableKeyword("_EMISSION");
                else
                    material.DisableKeyword("_EMISSION");
                material.SetFloat("_AlphaClip", record.alphaClip ? 1f : 0f);
                material.SetFloat("_Cutoff", record.cutoff);
                if (record.alphaClip) material.EnableKeyword("_ALPHATEST_ON");
                else material.DisableKeyword("_ALPHATEST_ON");
                if (record.transparent || record.renderQueue >= 3000)
                {
                    material.SetFloat("_Surface", 1f);
                    // URP's material validator rebuilds blend factors from _Blend.
                    // PreserveSpecular would turn source alpha blending into premultiplication.
                    int blend = record.srcBlend == (int)BlendMode.SrcAlpha &&
                        record.dstBlend == (int)BlendMode.One ? 2 :
                        record.srcBlend == (int)BlendMode.One &&
                        record.dstBlend == (int)BlendMode.OneMinusSrcAlpha ? 1 : 0;
                    material.SetFloat("_Blend", blend);
                    material.SetFloat("_BlendModePreserveSpecular", 0f);
                    material.SetFloat("_SrcBlend", record.srcBlend);
                    material.SetFloat("_DstBlend", record.dstBlend);
                    material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                    material.SetFloat("_DstBlendAlpha", record.dstBlend);
                    material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    if (blend == 1) material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    else material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                }
                else
                {
                    material.SetFloat("_Surface", 0f);
                    material.SetFloat("_SrcBlend", (float)BlendMode.One);
                    material.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    material.SetFloat("_ZWrite", 1f);
                    material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                material.renderQueue = record.renderQueue > 0 ? record.renderQueue :
                    record.transparent ? 3000 : -1;
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }

        private static void ApplyTerrainMaterial(Material material, MaterialData record)
        {
            material.shaderKeywords = Array.Empty<string>();
            if (record.floatProperties != null)
                foreach (FloatProperty property in record.floatProperties)
                    if (material.HasProperty(property.property))
                        material.SetFloat(property.property, property.value);
            if (record.colorProperties != null)
                foreach (ColorProperty property in record.colorProperties)
                    if (material.HasProperty(property.property))
                        material.SetColor(property.property, ReadColor(property.value, Color.white));
            if (record.arrayBindings == null || record.arrayBindings.Length < 3)
                throw new InvalidDataException("Source terrain arrays are missing: " + record.path);
            foreach (ArrayBinding binding in record.arrayBindings)
                if (material.HasProperty(binding.property))
                    material.SetTexture(binding.property, BuildTextureArray(binding.texture));
            ApplyTexture(material, "_SplatMap", record.splat, false);
            // Source mask is linear data, even though its misleading name includes Normal.
            if (record.splat != null && !string.IsNullOrEmpty(record.splat.path))
            {
                var importer = AssetImporter.GetAtPath(record.splat.path) as TextureImporter;
                if (importer != null && (importer.sRGBTexture || importer.textureType != TextureImporterType.Default))
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = false;
                    importer.SaveAndReimport();
                }
            }
            material.renderQueue = record.renderQueue > 0 ? record.renderQueue : -1;
        }

        private static Texture2DArray BuildTextureArray(TextureArrayData source)
        {
            if (source == null || source.depth < 4 || source.width < 1 || source.height < 1)
                throw new InvalidDataException("Invalid source terrain array");
            string path = source.path.Replace("/SourceData/TextureArrays/", "/TextureArrays/")
                .Replace(".bytes", ".asset");
            Texture2DArray existing = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            if (existing != null && existing.width == source.width && existing.height == source.height &&
                existing.depth == source.depth && (int)existing.graphicsFormat == source.graphicsFormat &&
                existing.mipmapCount == source.mipCount) return existing;
            byte[] bytes = File.ReadAllBytes(ProjectFile(source.path));
            if (bytes.Length != source.dataSize || bytes.Length % source.depth != 0)
                throw new InvalidDataException("Source terrain array bytes are incomplete: " + source.path);
            var format = (GraphicsFormat)source.graphicsFormat;
            var flags = source.mipCount > 1 ? TextureCreationFlags.MipChain : TextureCreationFlags.None;
            var texture = new Texture2DArray(source.width, source.height, source.depth,
                format, flags, source.mipCount)
            {
                name = source.name,
                filterMode = (FilterMode)source.filterMode,
                anisoLevel = source.aniso,
                wrapModeU = (TextureWrapMode)source.wrapU,
                wrapModeV = (TextureWrapMode)source.wrapV,
                mipMapBias = source.mipBias
            };
            int sliceSize = bytes.Length / source.depth;
            for (int layer = 0; layer < source.depth; layer++)
            {
                int offset = layer * sliceSize;
                for (int mip = 0; mip < source.mipCount; mip++)
                {
                    int width = Math.Max(1, source.width >> mip), height = Math.Max(1, source.height >> mip);
                    int blockWidth = (int)GraphicsFormatUtility.GetBlockWidth(format);
                    int blockHeight = (int)GraphicsFormatUtility.GetBlockHeight(format);
                    int size = ((width + blockWidth - 1) / blockWidth) *
                        ((height + blockHeight - 1) / blockHeight) * (int)GraphicsFormatUtility.GetBlockSize(format);
                    if (offset + size > (layer + 1) * sliceSize)
                        throw new InvalidDataException("Source terrain array mip data is incomplete: " + source.path);
                    texture.SetPixelData(bytes, mip, layer, offset);
                    offset += size;
                }
                if (offset != (layer + 1) * sliceSize)
                    throw new InvalidDataException("Source terrain array contains unexpected mip data: " + source.path);
            }
            texture.Apply(false, true);
            EnsureDirectory(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(texture, existing);
                UnityEngine.Object.DestroyImmediate(texture);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        private static void ApplyTexture(Material material, string property,
            TextureSlot slot, bool normal)
        {
            if (slot == null || string.IsNullOrEmpty(slot.path))
            {
                material.SetTexture(property, null);
                return;
            }
            if (normal)
            {
                TextureImporter importer = AssetImporter.GetAtPath(slot.path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
            }
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(slot.path);
            if (texture == null)
                throw new InvalidDataException("Source texture is missing: " + slot.path);
            material.SetTexture(property, texture);
            if (slot.scale != null && slot.scale.Length == 2)
                material.SetTextureScale(property, new Vector2(slot.scale[0], slot.scale[1]));
            if (slot.offset != null && slot.offset.Length == 2)
                material.SetTextureOffset(property, new Vector2(slot.offset[0], slot.offset[1]));
        }

        private static BuildReport BuildScene(SceneIndex index)
        {
            string manifestPath = ManifestRoot + "level" + index.index + ".json";
            SceneData data = JsonUtility.FromJson<SceneData>(File.ReadAllText(ProjectFile(manifestPath)));
            if (data == null || data.nodes == null || data.index != index.index)
                throw new InvalidDataException("Source scene manifest is invalid: " + manifestPath);
            string prefabPath = PrefabRoot + "level" + index.index + ".prefab";
            string bakedPath = BakedRoot + "level" + index.index + ".asset";
            EnsureDirectory(prefabPath);
            EnsureDirectory(bakedPath);
            AssetDatabase.DeleteAsset(prefabPath);
            AssetDatabase.DeleteAsset(bakedPath);
            var root = new GameObject("Original " + data.name);
            root.AddComponent<OriginalSceneDescriptor>().SetSource(
                data.index, data.source, data.nodes.Length);
            if (data.lighting != null)
                AddSceneLighting(root, data.lighting);
            var lookup = new Dictionary<int, GameObject>(data.nodes.Length);
            var report = new BuildReport { buildIndex = data.index, scene = data.name,
                sourceObjects = index.transforms, sourceRenderers = index.renderers,
                sourceLights = index.lights, sourceColliders = index.colliders };
            var issues = new List<string>();
            bool firstBakedMesh = true;
            try
            {
                foreach (NodeData node in data.nodes)
                    lookup.Add(node.id, new GameObject(node.name));
                foreach (NodeData node in data.nodes)
                {
                    GameObject go = lookup[node.id];
                    go.layer = Mathf.Clamp(node.layer, 0, 31);
                    Transform parent = lookup.TryGetValue(node.parent, out GameObject owner) ?
                        owner.transform : root.transform;
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = ReadVector(node.position, Vector3.zero);
                    go.transform.localRotation = ReadRotation(node.rotation);
                    go.transform.localScale = ReadVector(node.scale, Vector3.one);
                }
                foreach (NodeData node in data.nodes)
                {
                    GameObject go = lookup[node.id];
                    if (node.hasRenderer)
                        AddRenderer(go, node.renderer, bakedPath, ref firstBakedMesh,
                            report, issues, node.id);
                    if (node.hasLight)
                    {
                        AddLight(go, node.light);
                        report.importedLights++;
                    }
                    if (node.colliders != null)
                        foreach (ColliderData collider in node.colliders)
                            if (AddCollider(go, collider, issues, node.id))
                                report.importedColliders++;
                    go.SetActive(node.active);
                }
                if (data.terrains != null)
                    foreach (TerrainRecord terrain in data.terrains)
                        AddTerrain(lookup, data.index, terrain);
                report.importedObjects = lookup.Count;
                if (report.importedObjects != report.sourceObjects)
                    issues.Add("source object count differs from imported Transform count");
                if (report.importedLights != report.sourceLights)
                    issues.Add("source light count differs from imported light count");
                report.issues = issues.ToArray();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
            Debug.Log("Built original scene level" + index.index + ": " +
                report.importedObjects + " objects, " + report.importedRenderers +
                " renderers, " + issues.Count + " issues");
            return report;
        }

        private static void AddTerrain(Dictionary<int, GameObject> lookup, int sceneIndex,
            TerrainRecord source)
        {
            if (!lookup.TryGetValue(source.gameObject, out GameObject go))
                throw new InvalidDataException("Source Terrain GameObject is missing: " + source.gameObject);
            byte[] bytes = File.ReadAllBytes(ProjectFile(source.heights));
            int resolution = source.resolution;
            if (resolution < 33 || bytes.Length != resolution * resolution * 2)
                throw new InvalidDataException("Source Terrain heightmap is invalid: " + source.heights);
            string dataPath = Root + "/OriginalScenes/TerrainData/level" + sceneIndex + ".asset";
            EnsureDirectory(dataPath);
            AssetDatabase.DeleteAsset(dataPath);
            var data = new TerrainData { heightmapResolution = resolution,
                size = ReadVector(source.size, new Vector3(1000f, 600f, 1000f)) };
            var heights = new float[resolution, resolution];
            for (int y = 0; y < resolution; y++)
                for (int x = 0; x < resolution; x++)
                    heights[y, x] = BitConverter.ToUInt16(bytes, (y * resolution + x) * 2) / 65535f;
            data.SetHeights(0, 0, heights);
            var layers = new TerrainLayer[source.layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                TerrainLayerRecord record = source.layers[i];
                string layerPath = Root + "/OriginalScenes/TerrainLayers/level" + sceneIndex +
                    "_" + i + ".terrainlayer";
                EnsureDirectory(layerPath);
                AssetDatabase.DeleteAsset(layerPath);
                var layer = new TerrainLayer {
                    name = record.name,
                    diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(record.diffuse),
                    normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(record.normal),
                    maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(record.mask),
                    tileSize = ReadVector2(record.tileSize, Vector2.one),
                    tileOffset = ReadVector2(record.tileOffset, Vector2.zero),
                    metallic = record.metallic,
                    smoothness = record.smoothness,
                };
                AssetDatabase.CreateAsset(layer, layerPath);
                layers[i] = layer;
            }
            data.terrainLayers = layers;
            if (source.alphaTextures != null && source.alphaTextures.Length > 0)
            {
                string alphaPath = source.alphaTextures[0];
                TextureImporter importer = AssetImporter.GetAtPath(alphaPath) as TextureImporter;
                if (importer == null) throw new InvalidDataException("Terrain alpha texture missing: " + alphaPath);
                if (!importer.isReadable || importer.sRGBTexture)
                {
                    importer.isReadable = true;
                    importer.sRGBTexture = false;
                    importer.SaveAndReimport();
                }
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(alphaPath);
                data.alphamapResolution = texture.width;
                Color[] pixels = texture.GetPixels();
                var weights = new float[texture.height, texture.width, layers.Length];
                for (int y = 0; y < texture.height; y++)
                    for (int x = 0; x < texture.width; x++)
                    {
                        Color color = pixels[y * texture.width + x];
                        float[] channels = { color.r, color.g, color.b, color.a };
                        float sum = 0f;
                        for (int i = 0; i < layers.Length; i++) sum += channels[i];
                        for (int i = 0; i < layers.Length; i++)
                            weights[y, x, i] = sum > 0.00001f ? channels[i] / sum : (i == 0 ? 1f : 0f);
                    }
                data.SetAlphamaps(0, 0, weights);
            }
            AssetDatabase.CreateAsset(data, dataPath);
            var component = go.AddComponent<Terrain>();
            component.terrainData = data;
            component.drawHeightmap = source.drawHeightmap;
            component.enabled = source.enabled;
            go.AddComponent<TerrainCollider>().terrainData = data;
        }

        private static void AddSceneLighting(GameObject root, LightingData source)
        {
            int count = source.lightmaps != null ? source.lightmaps.Length : 0;
            var lightmaps = new OriginalLightmapSource[count];
            for (int i = 0; i < count; i++)
            {
                LightmapData record = source.lightmaps[i];
                var lightmap = new OriginalLightmapSource {
                    width = record.width, height = record.height,
                    colorFormat = record.colorFormat,
                    directionFormat = record.directionFormat,
                };
                LoadLightmap(record.color, out lightmap.color, out lightmap.colorRaw);
                LoadLightmap(record.direction, out lightmap.direction,
                    out lightmap.directionRaw);
                lightmaps[i] = lightmap;
            }
            root.AddComponent<OriginalSceneLighting>().SetSource(lightmaps,
                source.ambientMode, ReadColor(source.ambientSkyColor, Color.gray),
                ReadColor(source.ambientEquatorColor, Color.gray),
                ReadColor(source.ambientGroundColor, Color.gray),
                source.ambientProbe, source.fog,
                ReadColor(source.fogColor, Color.gray), source.fogDensity,
                source.fogMode, source.fogStart, source.fogEnd);
        }

        private static void LoadLightmap(string path,
            out Texture2D texture, out TextAsset raw)
        {
            texture = null;
            raw = null;
            if (string.IsNullOrEmpty(path)) return;
            if (path.EndsWith(".bytes", StringComparison.OrdinalIgnoreCase))
            {
                raw = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (raw == null)
                    throw new InvalidDataException("Source lightmap bytes are missing: " + path);
                return;
            }
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidDataException("Source lightmap is missing: " + path);
            if (importer.textureType != TextureImporterType.Lightmap ||
                importer.sRGBTexture ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.maxTextureSize < 8192)
            {
                importer.textureType = TextureImporterType.Lightmap;
                importer.sRGBTexture = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 8192;
                importer.SaveAndReimport();
            }
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
                throw new InvalidDataException("Source lightmap import failed: " + path);
        }

        private static void AddRenderer(GameObject go, RenderData record,
            string bakedPath, ref bool firstBakedMesh, BuildReport report,
            List<string> issues, int id)
        {
            if (string.IsNullOrEmpty(record.mesh))
            {
                issues.Add("object " + id + " has no exportable mesh");
                return;
            }
            Mesh source = LoadMesh(record.mesh);
            if (source == null)
            {
                issues.Add("object " + id + " mesh import failed: " + record.mesh);
                return;
            }
            Mesh mesh = source;
            if (record.staticFirst >= 0 && record.staticCount > 0)
            {
                mesh = SliceStaticMesh(source, record.staticFirst, record.staticCount,
                    go.transform.worldToLocalMatrix, go.transform.localToWorldMatrix,
                    ReadLightmapOffset(record));
                if (mesh == null)
                {
                    issues.Add("object " + id + " static batch range is invalid");
                    return;
                }
                mesh.name = "SourceObject_" + id;
                if (firstBakedMesh)
                {
                    AssetDatabase.CreateAsset(mesh, bakedPath);
                    firstBakedMesh = false;
                }
                else AssetDatabase.AddObjectToAsset(mesh, bakedPath);
            }
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            var materials = new Material[record.materials != null ? record.materials.Length : 0];
            for (int slot = 0; slot < materials.Length; slot++)
                materials[slot] = AssetDatabase.LoadAssetAtPath<Material>(record.materials[slot]);
            renderer.sharedMaterials = materials;
            renderer.enabled = record.enabled;
            renderer.shadowCastingMode = (ShadowCastingMode)Mathf.Clamp(record.castShadows, 0, 3);
            renderer.receiveShadows = record.receiveShadows;
            if (record.lightmapIndex >= 0)
            {
                Vector4 offset = ReadLightmapOffset(record);
                go.AddComponent<OriginalLightmapBinding>().SetSource(
                    record.lightmapIndex, offset);
            }
            // Unity deliberately renders extra materials over the final submesh.
            if (mesh.subMeshCount > materials.Length)
                issues.Add("object " + id + " submesh/material count " +
                    mesh.subMeshCount + "/" + materials.Length);
            report.importedRenderers++;
        }

        private static Vector4 ReadLightmapOffset(RenderData record) =>
            record.lightmapIndex >= 0 && record.lightmapOffset != null && record.lightmapOffset.Length == 4 ?
                new Vector4(record.lightmapOffset[0], record.lightmapOffset[1],
                    record.lightmapOffset[2], record.lightmapOffset[3]) : new Vector4(1f, 1f, 0f, 0f);

        private static Mesh SliceStaticMesh(Mesh source, int first, int count,
            Matrix4x4 worldToLocal, Matrix4x4 localToWorld, Vector4 lightmapOffset)
        {
            if (first < 0 || count < 1 || first + count > source.subMeshCount)
                return null;
            Vector3[] sourceVertices = source.vertices;
            Vector3[] sourceNormals = source.normals;
            Vector2[] sourceUv = source.uv;
            Vector2[] sourceUv2 = source.uv2;
            Vector4[] sourceTangents = source.tangents;
            Color[] sourceColors = source.colors;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var uv2 = new List<Vector2>();
            var tangents = new List<Vector4>();
            var colors = new List<Color>();
            var indexMap = new Dictionary<int, int>();
            var triangles = new List<int[]>(count);
            for (int sub = first; sub < first + count; sub++)
            {
                int[] original = source.GetTriangles(sub);
                int[] remapped = new int[original.Length];
                for (int i = 0; i < original.Length; i++)
                {
                    int oldIndex = original[i];
                    if (!indexMap.TryGetValue(oldIndex, out int newIndex))
                    {
                        newIndex = vertices.Count;
                        indexMap.Add(oldIndex, newIndex);
                        vertices.Add(worldToLocal.MultiplyPoint3x4(sourceVertices[oldIndex]));
                        if (sourceNormals.Length == sourceVertices.Length)
                            normals.Add(localToWorld.transpose.MultiplyVector(
                                sourceNormals[oldIndex]).normalized);
                        if (sourceUv.Length == sourceVertices.Length)
                            uv.Add(sourceUv[oldIndex]);
                        if (sourceUv2.Length == sourceVertices.Length)
                        {
                            // Unity's static batching has already baked LightmapST into UV2.
                            // Restore the mesh-local UV before the renderer applies the original ST.
                            if (Mathf.Abs(lightmapOffset.x) < 1e-8f || Mathf.Abs(lightmapOffset.y) < 1e-8f)
                                throw new InvalidDataException("Source lightmap scale is zero");
                            Vector2 atlasUv = sourceUv2[oldIndex];
                            uv2.Add(new Vector2((atlasUv.x - lightmapOffset.z) / lightmapOffset.x,
                                (atlasUv.y - lightmapOffset.w) / lightmapOffset.y));
                        }
                        if (sourceTangents.Length == sourceVertices.Length)
                        {
                            Vector3 direction = worldToLocal.MultiplyVector(sourceTangents[oldIndex]);
                            direction.Normalize();
                            tangents.Add(new Vector4(direction.x, direction.y, direction.z,
                                sourceTangents[oldIndex].w));
                        }
                        if (sourceColors.Length == sourceVertices.Length)
                            colors.Add(sourceColors[oldIndex]);
                    }
                    remapped[i] = newIndex;
                }
                triangles.Add(remapped);
            }
            var result = new Mesh();
            if (vertices.Count > 65535)
                result.indexFormat = IndexFormat.UInt32;
            result.SetVertices(vertices);
            result.subMeshCount = count;
            for (int sub = 0; sub < count; sub++)
                result.SetTriangles(triangles[sub], sub, false);
            if (normals.Count == vertices.Count) result.SetNormals(normals);
            else result.RecalculateNormals();
            if (uv.Count == vertices.Count) result.SetUVs(0, uv);
            if (uv2.Count == vertices.Count) result.SetUVs(1, uv2);
            if (tangents.Count == vertices.Count) result.SetTangents(tangents);
            if (colors.Count == vertices.Count) result.SetColors(colors);
            result.RecalculateBounds();
            return result;
        }

        private static Mesh LoadMesh(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string binaryAsset = path.Replace("/Art/OriginalScenes/Meshes/",
                "/OriginalScenes/SourceMeshes/").Replace(".obj", ".asset");
            Mesh restored = AssetDatabase.LoadAssetAtPath<Mesh>(binaryAsset);
            if (restored != null) return restored;
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            MeshFilter filter = model != null ? model.GetComponentInChildren<MeshFilter>() : null;
            return filter != null ? filter.sharedMesh : AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        private static void AddLight(GameObject go, LightData source)
        {
            Light light = go.AddComponent<Light>();
            light.type = source.type == 0 ? LightType.Spot :
                source.type == 1 ? LightType.Directional : LightType.Point;
            light.enabled = source.enabled;
            light.color = ReadColor(source.color, Color.white);
            light.intensity = source.intensity;
            light.range = source.range;
            if (light.type == LightType.Spot)
            {
                light.spotAngle = source.spotAngle;
                light.innerSpotAngle = source.innerSpotAngle;
            }
            light.shadows = (LightShadows)Mathf.Clamp(source.shadows, 0, 2);
        }

        private static bool AddCollider(GameObject go, ColliderData source,
            List<string> issues, int id)
        {
            Collider collider;
            switch (source.kind)
            {
                case "BoxCollider":
                    BoxCollider box = go.AddComponent<BoxCollider>();
                    box.center = ReadVector(source.center, Vector3.zero);
                    box.size = ReadVector(source.size, Vector3.one);
                    collider = box;
                    break;
                case "SphereCollider":
                    SphereCollider sphere = go.AddComponent<SphereCollider>();
                    sphere.center = ReadVector(source.center, Vector3.zero);
                    sphere.radius = source.radius;
                    collider = sphere;
                    break;
                case "CapsuleCollider":
                    CapsuleCollider capsule = go.AddComponent<CapsuleCollider>();
                    capsule.center = ReadVector(source.center, Vector3.zero);
                    capsule.radius = source.radius;
                    capsule.height = source.height;
                    capsule.direction = source.direction;
                    collider = capsule;
                    break;
                case "MeshCollider":
                    Mesh mesh = LoadMesh(source.mesh);
                    if (mesh == null && !string.IsNullOrEmpty(source.mesh))
                        issues.Add("object " + id + " MeshCollider mesh is missing");
                    MeshCollider meshCollider = go.AddComponent<MeshCollider>();
                    meshCollider.sharedMesh = mesh;
                    meshCollider.convex = source.convex || source.trigger;
                    collider = meshCollider;
                    break;
                default:
                    return false;
            }
            collider.enabled = source.enabled;
            collider.isTrigger = source.trigger;
            return true;
        }

        private static Vector3 ReadVector(float[] value, Vector3 fallback) =>
            value != null && value.Length >= 3 ?
                new Vector3(value[0], value[1], value[2]) : fallback;

        private static Vector2 ReadVector2(float[] value, Vector2 fallback) =>
            value != null && value.Length >= 2 ?
                new Vector2(value[0], value[1]) : fallback;

        private static void AssembleInitialScene()
        {
            string mainPath = PrefabRoot + "level25.prefab";
            string guidePath = PrefabRoot + "level23.prefab";
            GameObject mainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(mainPath);
            GameObject guidePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(guidePath);
            if (mainPrefab == null || guidePrefab == null)
                throw new InvalidDataException("Duckov guide scene prefabs were not generated");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject main = (GameObject)PrefabUtility.InstantiatePrefab(mainPrefab);
            GameObject guide = (GameObject)PrefabUtility.InstantiatePrefab(guidePrefab);
            main.name = "教学关卡·全局设置";
            guide.name = "教学关卡·原版地图";
            OriginalSceneLighting lighting = main.GetComponent<OriginalSceneLighting>();
            if (lighting != null) lighting.Apply();
            Transform start = Array.Find(guide.GetComponentsInChildren<Transform>(true),
                transform => transform.name == "StartPoint_1");
            Vector3 focus = start != null ? start.position : new Vector3(483f, 0f, 97f);
            var cameraObject = new GameObject("教学关卡预览镜头（待原版对照）");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 300f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.2f, 0.3f, 0.5f);
            cameraObject.transform.position = focus + new Vector3(0f, 100f, -40f);
            cameraObject.transform.LookAt(focus);
            cameraObject.AddComponent<AudioListener>();
            string scenePath = Root + "/Scenes/逃离鸭科夫·教学关卡.unity";
            EnsureDirectory(scenePath);
            if (!EditorSceneManager.SaveScene(scene, scenePath))
                throw new IOException("Could not save Duckov guide scene: " + scenePath);
            AssetDatabase.SaveAssets();
            RestoreDuckovRendering.ApplyToInitialScene();
            Debug.Log("Duckov initial guide scene saved: " + scenePath);
        }

        private static Quaternion ReadRotation(float[] value) =>
            value != null && value.Length >= 4 ?
                new Quaternion(value[0], value[1], value[2], value[3]) : Quaternion.identity;

        private static Color ReadColor(float[] value, Color fallback) =>
            value != null && value.Length >= 4 ?
                new Color(value[0], value[1], value[2], value[3]) : fallback;

        private static void EnsureDirectory(string path)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(ProjectFile(directory));
        }

        private static string ProjectFile(string assetPath)
        {
            string project = Path.GetDirectoryName(Application.dataPath);
            if (string.IsNullOrEmpty(project))
                throw new InvalidOperationException("Unity project directory is unavailable");
            return Path.Combine(project, assetPath);
        }
    }
}

using System;
using System.IO;
using System.Linq;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BlackveilStudy
{
    /// <summary>Creates linked Unity prefabs and a runtime visual catalog from selected OBJ exports.</summary>
    public static class BuildRaidVisualCatalog
    {
        private const string Root = "Assets/_BlackveilStudy";
        private const string MeshRoot = Root + "/Art/Meshes/Campaign/";
        private const string TextureRoot = Root + "/Art/Textures/Campaign/";
        private const string RuntimeMeshRoot = Root + "/Art/Meshes/CampaignEnvironment/";
        private const string RuntimeTextureRoot = Root + "/Art/Textures/CampaignEnvironment/";
        private const string RuntimeUiRoot = Root + "/Art/UI/Campaign/";
        private const string MaterialRoot = Root + "/Art/Materials/Campaign/";
        private const string CatalogPath = Root + "/Resources/RaidVisualCatalog.asset";

        private static readonly string[] ChampionNames =
            { "Ironhorn", "Shameleon", "Beatrice", "Blaze", "Foxley", "Angelle" };
        private static readonly string[] ChampionMeshFiles =
            { "Ironhorn__1939.obj", "Shameleon__2035.obj", "Beatrice_OG__2145.obj",
              "Blaze__1952.obj", "Foxley_Model__1969.obj", "Angelle_Model__1995.obj" };
        private static readonly string[] ChampionTextureFiles =
            { "Ironhorn_B__1736.png", "Shameleon_B__827.png", "Beatrice_B__1288.png",
              "Blaze_Cloth01_B__842.png", "Foxley__820.png", "Angelle_B__967.png" };

        private static readonly string[] EnemyNames =
        {
            "Servant", "CursedBook", "Enforcer", "Boss", "SapMite", "ShooterPlant",
            "RatGhost", "DrillBot", "Sniper", "HealerBook", "BakerBot",
            "QuincyBoss", "WardenBoss"
        };
        private static readonly string[] EnemyMeshFiles =
        {
            "SousChef__1141.obj", "Book_Model__1023.obj", "Enforcer__1077.obj",
            "Sow__1987.obj", "SapMite__1160.obj", "ShooterPlant_FinalMesh__1031.obj",
            "Rat Ghost__1093.obj", "Drillbot_FinalMesh__1092.obj", "SniperFinalMesh__944.obj",
            "HealingBook__1076.obj", "Enemy_Baker__1022.obj", "Quincy_Final__2106.obj",
            "Warden_Proxy__2135.obj"
        };
        private static readonly string[] EnemyTextureFiles =
        {
            "SousChef_B__825.png", "BookFire_B__895.png", "Enforcer_B__904.png",
            "Sow_B__1080.png", "Sapmite_B__689.png", "Shooterplant_B__770.png",
            "RatGhost__728.png", "DrillBot_B__846.png", "Sniper_B__690.png",
            "HealingBook_B__822.png", "BakerBot_B__675.png", "Quincy_B__1584.png", null
        };
        private static readonly bool[] EnemyZUp =
            { true, true, false, true, true, true, true, false, false, true, true, false, true };

        [MenuItem("Blackveil Study/Rebuild Campaign Art Prefabs")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureDirectory(CatalogPath);
            EnsureDirectory(MaterialRoot + "placeholder.mat");
            Mesh[] championMeshes = new Mesh[ChampionNames.Length];
            Texture2D[] championTextures = new Texture2D[ChampionNames.Length];
            Mesh[] enemyMeshes = new Mesh[EnemyNames.Length];
            Texture2D[] enemyTextures = new Texture2D[EnemyNames.Length];
            for (int index = 0; index < ChampionNames.Length; index++)
            {
                championMeshes[index] = LoadMesh(ChampionMeshFiles[index]);
                championTextures[index] = LoadTexture(ChampionTextureFiles[index]);
                Material material = GetMaterial(ChampionNames[index], championTextures[index], Color.white);
                SaveArtPrefab(Root + "/Prefabs/Characters/Champions/" + ChampionNames[index] +
                    "Art.prefab", championMeshes[index], material, true, 1.9f, 2.4f);
            }
            for (int index = 0; index < EnemyNames.Length; index++)
            {
                enemyMeshes[index] = LoadMesh(EnemyMeshFiles[index]);
                enemyTextures[index] = EnemyTextureFiles[index] != null ?
                    LoadTexture(EnemyTextureFiles[index]) : null;
                Material material = GetMaterial(EnemyNames[index], enemyTextures[index],
                    EnemyTextureFiles[index] == null ? new Color(0.55f, 0.37f, 0.76f) : Color.white);
                bool boss = index == (int)RaidEnemy.Kind.Boss ||
                    index == (int)RaidEnemy.Kind.QuincyBoss ||
                    index == (int)RaidEnemy.Kind.WardenBoss;
                SaveArtPrefab(Root + "/Prefabs/Enemies/" + EnemyNames[index] + "Art.prefab",
                    enemyMeshes[index], material, EnemyZUp[index], boss ? 2.9f : 1.9f,
                    boss ? 3.2f : 2.3f);
            }
            Mesh maneaterMesh = LoadMesh("Maneater__2031.obj");
            Texture2D maneaterTexture = LoadTexture("Beatrice_Maneater_Diffuse__741.png");
            Material maneaterMaterial = GetMaterial("BeatriceManeater", maneaterTexture, Color.white);
            SaveArtPrefab(Root + "/Prefabs/Characters/Summons/BeatriceManeaterArt.prefab",
                maneaterMesh, maneaterMaterial, true, 2.5f, 2.7f);
            Mesh lotusMesh = LoadMesh("Beatrice_LotusFlower__951.obj");
            Texture2D lotusTexture = LoadTexture("Beatrice_LotusFlower_Diffuse_Heal__678.png");
            Material lotusMaterial = GetMaterial("BeatriceLotus", lotusTexture, Color.white);
            SaveArtPrefab(Root + "/Prefabs/Characters/Summons/BeatriceLotusArt.prefab",
                lotusMesh, lotusMaterial, true, 1.2f, 2.2f);
            RaidVisualCatalog catalog = AssetDatabase.LoadAssetAtPath<RaidVisualCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<RaidVisualCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.Assign(championMeshes, championTextures,
                enemyMeshes, enemyTextures, EnemyZUp.ToArray(),
                maneaterMesh, maneaterTexture, lotusMesh, lotusTexture);
            catalog.AssignPresentation(
                LoadAsset<Mesh>(RuntimeMeshRoot + "Arrow_Proxy_Projectile_Mesh__1147.obj"),
                LoadAsset<Mesh>(RuntimeMeshRoot + "Circle_Full__2129.obj"),
                LoadAsset<Texture2D>(RuntimeTextureRoot + "Wooden_Section_Bullet__1555.png"),
                LoadAsset<Texture2D>(RuntimeTextureRoot + "fireball2__1121.png"),
                LoadAsset<Texture2D>(RuntimeTextureRoot + "Telegraph_Circle__977.png"),
                LoadAsset<Texture2D>(RuntimeTextureRoot + "portal_ring_twisty__915.png"),
                LoadAsset<Texture2D>(RuntimeUiRoot + "Panel_ESC_BG__3129.png"),
                LoadAsset<Texture2D>(RuntimeUiRoot + "Buttons_Primary_Default__3144.png"),
                LoadAsset<Texture2D>(RuntimeUiRoot + "Buttons_Primary_Hover__3117.png"),
                LoadAsset<Texture2D>(RuntimeUiRoot + "Buttons_Primary_Disabled__3097.png"),
                LoadAsset<Texture2D>(RuntimeTextureRoot + "HPBar_AbovePlayer_Frame__1440.png"),
                LoadAsset<Texture2D>(RuntimeTextureRoot + "HPBar_AbovePlayer_Bandage_Pattern__855.png"));
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Blackveil campaign art ready: 6 champion, 13 enemy and 2 ability prefabs");
        }

        private static Mesh LoadMesh(string file)
        {
            string path = MeshRoot + file;
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path) ??
                AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
            if (mesh == null)
                throw new FileNotFoundException("Campaign mesh was not imported", path);
            return mesh;
        }

        private static Texture2D LoadTexture(string file)
        {
            string path = TextureRoot + file;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
                throw new FileNotFoundException("Campaign colour texture was not imported", path);
            return texture;
        }

        private static T LoadAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null && typeof(T) == typeof(Mesh))
                asset = AssetDatabase.LoadAllAssetsAtPath(path).OfType<T>().FirstOrDefault();
            if (asset == null)
                throw new FileNotFoundException("Original campaign art was not imported", path);
            return asset;
        }

        private static Material GetMaterial(string name, Texture2D texture, Color tint)
        {
            string path = MaterialRoot + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = tint;
            material.SetColor("_BaseColor", tint);
            material.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SaveArtPrefab(string path, Mesh mesh, Material material,
            bool zUp, float height, float width)
        {
            EnsureDirectory(path);
            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                GameObject visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                visual.AddComponent<MeshFilter>().sharedMesh = mesh;
                visual.AddComponent<MeshRenderer>().sharedMaterial = material;
                RaidVisualCatalog.FitMesh(visual.transform, mesh, zUp, height, width);
                visual.transform.localPosition += Vector3.up * (height * 0.5f);
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                    throw new IOException("Could not save art prefab: " + path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void EnsureDirectory(string assetPath)
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            if (projectRoot == null)
                throw new InvalidOperationException("Unity project root is unavailable");
            string directory = Path.GetDirectoryName(assetPath);
            if (directory != null)
                Directory.CreateDirectory(Path.Combine(projectRoot, directory));
        }
    }
}

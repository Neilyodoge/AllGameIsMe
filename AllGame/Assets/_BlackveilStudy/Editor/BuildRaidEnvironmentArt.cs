using System;
using System.IO;
using System.Linq;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BlackveilStudy
{
    /// <summary>Places recovered level meshes over the prototype's invisible collision shell.</summary>
    public static class BuildRaidEnvironmentArt
    {
        private const string Root = "Assets/_BlackveilStudy/Art";
        private const string MeshRoot = Root + "/Meshes/CampaignEnvironment/";
        private const string TextureRoot = Root + "/Textures/CampaignEnvironment/";
        private const string MaterialRoot = Root + "/Materials/CampaignEnvironment/";

        private static readonly string[] FloorMaps =
        {
            "MeatTiles_B__16.png", "HO_GrassFloor_B__53.png",
            "GL_CastleRuinFloor_B__51.png"
        };
        private static readonly string[] WallMeshes =
        {
            "BrickWall_16x16__36.obj", "Hard_Wall_1__16.obj",
            "GL_LowerWall_16m_A__118.obj"
        };
        private static readonly string[] WallMaps =
        {
            "MF_BrickWall_B__52.png", "HO_Cement_B__44.png",
            "GL_CastleRuinWall_B__77.png"
        };
        private static readonly string[] BiomeNames =
            { "Meat Factory", "Harvest Operation", "Ghoulag" };

        public static GameObject[] Build(Transform environment, Transform meatDecorations)
        {
            Mesh floorMesh = LoadMesh("Floor_8x8_4__28.obj");
            GameObject[] roots = new GameObject[3];
            for (int biome = 0; biome < roots.Length; biome++)
            {
                GameObject root = new GameObject(BiomeNames[biome] + " Original Art");
                root.transform.SetParent(environment, false);
                roots[biome] = root;
                Material floorMaterial = GetMaterial(BiomeNames[biome] + " Floor",
                    FloorMaps[biome]);
                Material wallMaterial = GetMaterial(BiomeNames[biome] + " Wall",
                    WallMaps[biome]);
                BuildFloor(root.transform, floorMesh, floorMaterial);
                BuildWalls(root.transform, LoadMesh(WallMeshes[biome]),
                    wallMaterial, biome == 0);
                if (biome == 1)
                    AddProp(root.transform, "Boreal_Forest_01_A__80.obj",
                        "Boreal_Forest_01_B__28.png", "Harvest Tree",
                        new Vector3(-11f, 0f, 10f), 4.5f, 4f);
                if (biome == 2)
                    AddProp(root.transform, "GL_Column_4m_A__19.obj",
                        "GL_Columns_B__85.png", "Ghoulag Column",
                        new Vector3(-11f, 0f, 10f), 4f, 3f);
                root.SetActive(biome == 0);
            }
            if (meatDecorations != null)
                meatDecorations.SetParent(roots[0].transform, true);
            HideCollisionShell(environment);
            return roots;
        }

        public static Renderer AddPortalVisual(Transform portal)
        {
            Mesh circle = LoadMesh("Circle_Full__2129.obj");
            Material ringMaterial = GetMaterial("Portal Ring",
                "portal_ring_twisty__915.png", true);
            GameObject ring = RaidOriginalArt.MeshVisual("Original Portal Ring", portal,
                circle, ringMaterial);
            ring.transform.localPosition = Vector3.up * 0.035f;
            ring.transform.localScale = new Vector3(0.12f, 1f, 0.12f);

            Mesh gate = LoadMesh("ExitGate__76.obj");
            Material gateMaterial = GetMaterial("Exit Gate",
                "GL_LvlExit_B__65.png");
            GameObject gateObject = RaidOriginalArt.MeshVisual("Original Exit Gate", portal,
                gate, gateMaterial);
            RaidVisualCatalog.FitMesh(gateObject.transform, gate, false, 2.7f, 2.6f);
            gateObject.transform.localPosition += new Vector3(0f, 1.35f, 0.85f);
            return ring.GetComponent<Renderer>();
        }

        private static void BuildFloor(Transform parent, Mesh mesh, Material material)
        {
            for (int x = 0; x < 4; x++)
            for (int z = 0; z < 4; z++)
            {
                GameObject tile = RaidOriginalArt.MeshVisual("Original Floor Tile", parent,
                    mesh, material);
                tile.transform.localPosition = new Vector3(-10.5f + x * 7f,
                    0.012f, -10.5f + z * 7f);
                tile.transform.localScale = new Vector3(0.875f, 1f, 0.875f);
            }
        }

        private static void BuildWalls(Transform parent, Mesh mesh, Material material,
            bool meshLengthAlongZ)
        {
            AddWallRun(parent, mesh, material, meshLengthAlongZ,
                new Vector3(0f, 1.25f, -14.25f), 28.5f, false);
            AddWallRun(parent, mesh, material, meshLengthAlongZ,
                new Vector3(-14.25f, 1.25f, 0f), 28.5f, true);
            AddWallRun(parent, mesh, material, meshLengthAlongZ,
                new Vector3(14.25f, 1.25f, 0f), 28.5f, true);
            AddWallRun(parent, mesh, material, meshLengthAlongZ,
                new Vector3(-9.35f, 1.25f, 14.25f), 10.3f, false);
            AddWallRun(parent, mesh, material, meshLengthAlongZ,
                new Vector3(9.35f, 1.25f, 14.25f), 10.3f, false);
            AddWallRun(parent, mesh, material, meshLengthAlongZ,
                new Vector3(0f, 1.25f, 15.4f), 9f, false);
        }

        private static void AddWallRun(Transform parent, Mesh mesh, Material material,
            bool lengthAlongZ, Vector3 center, float runLength, bool worldAlongZ)
        {
            float nativeLength = lengthAlongZ ? mesh.bounds.size.z : mesh.bounds.size.x;
            int pieces = Mathf.Max(1, Mathf.CeilToInt(runLength / nativeLength));
            float pieceLength = runLength / pieces;
            Quaternion rotation = Quaternion.Euler(0f,
                lengthAlongZ == worldAlongZ ? 0f : 90f, 0f);
            for (int index = 0; index < pieces; index++)
            {
                float offset = (index + 0.5f) * pieceLength - runLength * 0.5f;
                Vector3 targetCenter = center + (worldAlongZ ? Vector3.forward :
                    Vector3.right) * offset;
                GameObject wall = RaidOriginalArt.MeshVisual("Original Wall", parent,
                    mesh, material);
                Vector3 scale = new Vector3(1f, 2.5f / mesh.bounds.size.y, 1f);
                if (lengthAlongZ) scale.z = pieceLength / nativeLength;
                else scale.x = pieceLength / nativeLength;
                wall.transform.localScale = scale;
                wall.transform.localRotation = rotation;
                wall.transform.localPosition = targetCenter -
                    rotation * Vector3.Scale(mesh.bounds.center, scale);
            }
        }

        private static void AddProp(Transform parent, string meshFile,
            string textureFile, string name, Vector3 position, float height,
            float width)
        {
            Mesh mesh = LoadMesh(meshFile);
            Material material = GetMaterial(name, textureFile);
            GameObject prop = RaidOriginalArt.MeshVisual(name, parent, mesh, material);
            RaidVisualCatalog.FitMesh(prop.transform, mesh, false, height, width);
            prop.transform.localPosition += position + Vector3.up * height * 0.5f;
        }

        private static void HideCollisionShell(Transform environment)
        {
            string[] names =
            {
                "Floor", "South Wall", "West Wall", "East Wall", "North Wall Left",
                "North Wall Right", "Exit Backstop", "Center Strip", "Cross Strip"
            };
            foreach (string name in names)
            {
                Transform target = environment.Find(name);
                if (target != null && target.TryGetComponent(out Renderer renderer))
                    renderer.enabled = false;
            }
        }

        private static Mesh LoadMesh(string file)
        {
            string path = MeshRoot + file;
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path) ??
                AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
            if (mesh == null)
                throw new FileNotFoundException("Original level mesh was not imported", path);
            return mesh;
        }

        private static Material GetMaterial(string name, string textureFile,
            bool transparent = false)
        {
            string texturePath = TextureRoot + textureFile;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
                throw new FileNotFoundException("Original level texture was not imported", texturePath);
            Directory.CreateDirectory(Path.Combine(
                Path.GetDirectoryName(Application.dataPath), MaterialRoot));
            string path = MaterialRoot + name.Replace(' ', '_') + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = RaidOriginalArt.Material(texture, Color.white, transparent,
                    !transparent);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
                EditorUtility.SetDirty(material);
            }
            return material;
        }
    }
}

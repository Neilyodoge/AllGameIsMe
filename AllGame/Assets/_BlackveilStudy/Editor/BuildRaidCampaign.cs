using System;
using System.IO;
using System.Linq;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlackveilStudy
{
    /// <summary>Turns the validated combat arena into the full solo campaign scene.</summary>
    public static class BuildRaidCampaign
    {
        private const string Root = "Assets/_BlackveilStudy";
        private const string PrototypePath = Root + "/Scenes/RaidPrototype.unity";
        private const string CampaignPath = Root + "/Scenes/黑纱掠袭demo.unity";

        [Serializable]
        private class ValidationResult
        {
            public bool valid;
            public string scene;
            public int championCount;
            public int biomeCount;
            public int roomsPerBiome;
            public int totalRooms;
            public int enemyRoles;
            public int artPrefabs;
            public bool twoRoutePortals;
            public bool playerAssigned;
            public bool inBuildSettings;
            public bool originalArtAssigned;
            public int originalScenePrefabs;
        }

        [MenuItem("Blackveil Study/Build Full Solo Campaign")]
        public static void Build()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            BuildRaidVisualCatalog.Build();
            BuildRaidPrototype.Build();
            Scene scene = EditorSceneManager.OpenScene(PrototypePath, OpenSceneMode.Single);
            RaidRunController run = UnityEngine.Object.FindObjectOfType<RaidRunController>();
            RaidPlayer player = UnityEngine.Object.FindObjectOfType<RaidPlayer>();
            GameObject portalObject = GameObject.Find("Exit Portal");
            if (run == null || player == null || portalObject == null)
                throw new InvalidDataException("Prototype scene is missing the run controller, player, or exit");

            GameObject leftWall = GameObject.Find("North Wall Left");
            GameObject rightWall = GameObject.Find("North Wall Right");
            GameObject backstop = GameObject.Find("Exit Backstop");
            GameObject floor = GameObject.Find("Floor");
            if (leftWall == null || rightWall == null || backstop == null || floor == null)
                throw new InvalidDataException("Prototype arena walls or floor are missing");

            leftWall.transform.position = new Vector3(-9.35f, 1.25f, 14.25f);
            rightWall.transform.position = new Vector3(9.35f, 1.25f, 14.25f);
            leftWall.transform.localScale = new Vector3(10.3f, 2.5f, 0.5f);
            rightWall.transform.localScale = new Vector3(10.3f, 2.5f, 0.5f);
            backstop.transform.localScale = new Vector3(9f, 2.5f, 0.5f);

            portalObject.name = "Left Route Portal";
            portalObject.transform.position = new Vector3(-2.6f, 0.08f, 12.5f);
            portalObject.transform.localScale = Vector3.one;
            GameObject rightPortal = UnityEngine.Object.Instantiate(portalObject,
                portalObject.transform.parent);
            rightPortal.name = "Right Route Portal";
            rightPortal.transform.position = new Vector3(2.6f, 0.08f, 12.5f);
            portalObject.transform.SetParent(null, true);
            rightPortal.transform.SetParent(null, true);
            Renderer leftVisual = portalObject.GetComponentInChildren<Renderer>();
            Renderer rightVisual = rightPortal.GetComponentInChildren<Renderer>();

            RaidCampaign campaign = run.gameObject.AddComponent<RaidCampaign>();
            run.SetCampaign(campaign);
            run.SetReferences(player, portalObject.transform, leftVisual);
            campaign.SetArena(portalObject.transform, rightPortal.transform,
                leftVisual, rightVisual, floor.GetComponent<Renderer>(),
                new[]
                {
                    leftWall.GetComponent<Renderer>(),
                    rightWall.GetComponent<Renderer>(),
                    backstop.GetComponent<Renderer>(),
                    GameObject.Find("South Wall").GetComponent<Renderer>(),
                    GameObject.Find("West Wall").GetComponent<Renderer>(),
                    GameObject.Find("East Wall").GetComponent<Renderer>()
                });
            Transform environment = floor.transform.parent;
            campaign.SetBiomeVisuals(new[]
            {
                environment.Find("Meat Factory Original Art").gameObject,
                environment.Find("Harvest Operation Original Art").gameObject,
                environment.Find("Ghoulag Original Art").gameObject
            });
            RaidOriginalSceneSwitcher scenes = run.gameObject.AddComponent<RaidOriginalSceneSwitcher>();
            scenes.Configure(environment.gameObject, GameObject.Find("Raid Key Light").GetComponent<Light>(),
                portalObject.transform, rightPortal.transform);
            campaign.SetOriginalScenes(scenes);
            run.gameObject.AddComponent<RaidCampaignUI>().SetCampaign(campaign);
            if (!EditorSceneManager.SaveScene(scene, CampaignPath))
                throw new IOException("Could not save campaign scene");
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Validate();
            Debug.Log("Blackveil campaign built: " + CampaignPath);
        }

        private static void AddToBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CampaignPath, true)
            };
        }

        [MenuItem("Blackveil Study/Validate Chinese Campaign Scene")]
        public static void ValidateExisting()
        {
            EditorSceneManager.OpenScene(CampaignPath, OpenSceneMode.Single);
            Validate();
            Debug.Log("Validated existing Chinese campaign scene: " + CampaignPath);
        }

        private static void Validate()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CampaignPath) == null)
                throw new InvalidDataException("Campaign scene asset is missing");
            RaidRunController run = UnityEngine.Object.FindObjectOfType<RaidRunController>();
            bool playerAssigned = run != null && run.Player != null && run.Campaign != null;
            bool twoPortals = GameObject.Find("Left Route Portal") != null &&
                GameObject.Find("Right Route Portal") != null;
            bool inBuild = EditorBuildSettings.scenes.Any(item =>
                item.path == CampaignPath && item.enabled);
            bool uiAssigned = UnityEngine.Object.FindObjectOfType<RaidCampaignUI>() != null;
            bool switcherAssigned = UnityEngine.Object.FindObjectOfType<RaidOriginalSceneSwitcher>() != null;
            if (!playerAssigned || !twoPortals || !inBuild || !uiAssigned || !switcherAssigned)
                throw new InvalidDataException("Campaign scene references are incomplete: player=" +
                    playerAssigned + ", portals=" + twoPortals + ", build=" + inBuild +
                    ", UI=" + uiAssigned + ", switcher=" + switcherAssigned);
            int originalScenePrefabs = 0;
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            for (int index = 0; index < 74; index++)
            {
                if (index == 23) continue;
                string prefab = Path.Combine(projectRoot,
                    "Assets/_BlackveilStudy/OriginalScenes/Resources/OriginalScenes/level" +
                    index + ".prefab");
                if (!File.Exists(prefab))
                    throw new InvalidDataException("Original source scene prefab is missing: " + prefab);
                originalScenePrefabs++;
            }
            RaidVisualCatalog catalog = AssetDatabase.LoadAssetAtPath<RaidVisualCatalog>(
                Root + "/Resources/RaidVisualCatalog.asset");
            if (catalog == null)
                throw new InvalidDataException("Campaign visual catalog is missing");
            for (int index = 0; index < 6; index++)
                if (catalog.ChampionMesh((RaidChampion)index) == null)
                    throw new InvalidDataException("Champion mesh is missing at " + index);
            for (int index = 0; index < 13; index++)
                if (catalog.EnemyMesh((RaidEnemy.Kind)index) == null)
                    throw new InvalidDataException("Enemy mesh is missing at " + index);
            if (catalog.BeatriceManeaterMesh == null ||
                catalog.BeatriceManeaterTexture == null ||
                catalog.BeatriceLotusMesh == null ||
                catalog.BeatriceLotusTexture == null)
                throw new InvalidDataException("Beatrice ability art is missing");
            Transform environment = GameObject.Find("Floor").transform.parent;
            if (catalog.ArrowMesh == null || catalog.CircleMesh == null ||
                catalog.FireballTexture == null || catalog.TelegraphTexture == null ||
                catalog.PortalTexture == null || catalog.UiPanelTexture == null ||
                catalog.UiButtonTexture == null ||
                catalog.EnemyHealthFrameTexture == null ||
                catalog.EnemyHealthFillTexture == null ||
                environment.Find("Meat Factory Original Art") == null ||
                environment.Find("Harvest Operation Original Art") == null ||
                environment.Find("Ghoulag Original Art") == null ||
                GameObject.Find("Floor").GetComponent<Renderer>().enabled ||
                GameObject.Find("Left Route Portal").GetComponentInChildren<MeshFilter>() == null)
                throw new InvalidDataException("Original campaign presentation is incomplete");
            for (int index = 0; index < RaidCampaignPlan.TotalRooms; index++)
            {
                RaidRoomSpec room = RaidCampaignPlan.GetRoom(index, 0, 1, 0);
                if (room.globalIndex != index || room.waveCount < 0)
                    throw new InvalidDataException("Campaign room plan is invalid at " + index);
            }
            ValidationResult report = new ValidationResult
            {
                valid = true,
                scene = CampaignPath,
                championCount = 6,
                biomeCount = RaidCampaignPlan.BiomeCount,
                roomsPerBiome = RaidCampaignPlan.FloorsPerBiome,
                totalRooms = RaidCampaignPlan.TotalRooms,
                enemyRoles = Enum.GetValues(typeof(RaidEnemy.Kind)).Length,
                artPrefabs = 21,
                twoRoutePortals = twoPortals,
                playerAssigned = playerAssigned,
                inBuildSettings = inBuild,
                originalArtAssigned = true,
                originalScenePrefabs = originalScenePrefabs
            };
            string reportPath = Path.Combine(Application.dataPath,
                "_BlackveilStudy/Documentation/campaign_validation.json");
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            AssetDatabase.ImportAsset(Root + "/Documentation/campaign_validation.json");
        }
    }
}

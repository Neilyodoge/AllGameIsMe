using System;
using System.IO;
using System.Reflection;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BlackveilStudy
{
    /// <summary>Runs the complete solo campaign flow in Play Mode without input or visible windows.</summary>
    [InitializeOnLoad]
    public static class ValidateRaidCampaignPlayMode
    {
        private const string ScenePath = "Assets/_BlackveilStudy/Scenes/黑纱掠袭demo.unity";
        private const string StageKey = "BlackveilStudy.CampaignSmoke.Stage";
        private const string ExitKey = "BlackveilStudy.CampaignSmoke.ExitCode";
        private const string SaveEnvironmentKey = "BlackveilStudy.CampaignSmoke.PreviousSaveDirectory";

        [Serializable]
        private sealed class Report
        {
            public bool passed;
            public int runsCompleted;
            public int roomsVisited;
            public int combatRooms;
            public int serviceRooms;
            public int eliteRooms;
            public int enemiesDefeated;
            public bool resumeValidated;
            public bool championCombatValidated;
            public bool runModifiersValidated;
            public bool bossPatternsValidated;
            public bool originalScenesValidated;
            public string error;
        }

        static ValidateRaidCampaignPlayMode()
        {
            EditorApplication.update += OnEditorUpdate;
        }

        [MenuItem("Blackveil Study/Run Campaign Play Mode Smoke Test")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play Mode before starting the campaign smoke test");
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetString(SaveEnvironmentKey,
                Environment.GetEnvironmentVariable("BLACKVEIL_STUDY_SAVE_DIR") ?? "");
            string project = Path.GetDirectoryName(Application.dataPath);
            Environment.SetEnvironmentVariable("BLACKVEIL_STUDY_SAVE_DIR",
                Path.Combine(project, "Logs/SmokeTestSaves", Guid.NewGuid().ToString("N")));
            SessionState.SetInt(StageKey, 1);
            SessionState.SetInt(ExitKey, 1);
            EditorApplication.isPlaying = true;
        }

        private static void OnEditorUpdate()
        {
            int stage = SessionState.GetInt(StageKey, 0);
            if (stage == 0)
                return;
            if (stage == 1)
            {
                if (!EditorApplication.isPlaying)
                    return;
                RaidCampaign campaign = UnityEngine.Object.FindObjectOfType<RaidCampaign>();
                if (campaign == null || campaign.Profile == null)
                    return;
                SessionState.SetInt(StageKey, 2);
                Report report = new Report();
                try
                {
                    Simulate(report, campaign);
                    report.passed = true;
                    SessionState.SetInt(ExitKey, 0);
                    Debug.Log("Blackveil campaign Play Mode smoke test passed: " +
                        report.runsCompleted + " runs, " + report.roomsVisited + " rooms");
                }
                catch (Exception error)
                {
                    report.error = error.ToString();
                    Debug.LogError("Blackveil campaign Play Mode smoke test failed: " + error);
                }
                WriteReport(report);
                EditorApplication.isPlaying = false;
            }
            else if (stage == 2 && !EditorApplication.isPlaying)
            {
                int code = SessionState.GetInt(ExitKey, 1);
                SessionState.SetInt(StageKey, 0);
                string previousSaveDirectory = SessionState.GetString(SaveEnvironmentKey, "");
                Environment.SetEnvironmentVariable("BLACKVEIL_STUDY_SAVE_DIR",
                    string.IsNullOrEmpty(previousSaveDirectory) ? null : previousSaveDirectory);
                SessionState.EraseString(SaveEnvironmentKey);
                if (Application.isBatchMode)
                    EditorApplication.Exit(code);
            }
        }

        private static void Simulate(Report report, RaidCampaign campaign)
        {
            Require(campaign.Phase == RaidRunController.RunPhase.Lobby, "Lobby did not open");
            RaidOriginalSceneSwitcher sceneSwitcher =
                campaign.GetComponent<RaidOriginalSceneSwitcher>();
            Require(sceneSwitcher != null && sceneSwitcher.CurrentScene != null &&
                sceneSwitcher.CurrentScene.BuildIndex == 10,
                "Original airship lobby scene did not load");
            Require(Camera.main != null && Mathf.Abs(Camera.main.fieldOfView - 28f) < 0.001f &&
                Mathf.Abs(Camera.main.nearClipPlane - 20f) < 0.001f,
                "Original lobby lens was not applied during scene switching");
            RaidVisualCatalog catalog = RaidVisualCatalog.Instance;
            Require(catalog != null, "Visual catalog did not load in Play Mode");
            for (int champion = 0; champion < 6; champion++)
            {
                campaign.Player.SelectChampion((RaidChampion)champion);
                Require(campaign.Player.Champion == (RaidChampion)champion &&
                    catalog.ChampionMesh((RaidChampion)champion) != null,
                    "Champion selection or visual is missing at " + champion);
            }
            ValidateChampionCombat(report, campaign, catalog);
            ValidateRunModifiers(report, campaign);
            ValidateBossPatterns(report, campaign);
            MethodInfo spawnWave = typeof(RaidCampaign).GetMethod("SpawnWave",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(spawnWave != null, "Wave generator is missing");
            Require(RaidCampaignPlan.GetRoom(4, 0, 1234, 0).kind == RaidRoomKind.Smuggler &&
                RaidCampaignPlan.GetRoom(5, 0, 1234, 0).kind == RaidRoomKind.MiniBoss &&
                RaidCampaignPlan.GetRoom(5, 1, 1234, 0).kind == RaidRoomKind.Combat,
                "Smuggler and mini boss routes do not match the progression plan");
            SimulateRun(report, campaign, spawnWave, RaidChampion.Blaze, 0, true, true);
            campaign.ReturnToLobby();
            campaign.SetDifficulty(2);
            SimulateRun(report, campaign, spawnWave, RaidChampion.Ironhorn, 1, false, false);
            Require(report.roomsVisited == RaidCampaignPlan.TotalRooms * 2,
                "The two campaign routes did not visit 114 rooms");
            report.originalScenesValidated = true;
        }

        private static void ValidateChampionCombat(Report report,
            RaidCampaign campaign, RaidVisualCatalog catalog)
        {
            MethodInfo melee = typeof(RaidPlayer).GetMethod("MeleeArc",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(melee != null, "Melee combo attack is missing");
            campaign.ChooseChampion(RaidChampion.Shameleon);
            RaidEnemy target = RaidEnemy.Active.Find(enemy => enemy != null && enemy.IsAlive);
            Require(target != null, "Melee validation has no target");
            RaidPlayer player = campaign.Player;
            player.TeleportToSceneSpawn(target.GroundPosition + Vector3.back * 1.4f);
            target.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            Vector3 toward = target.Center - player.Center;
            toward.y = 0f;
            float before = target.Health;
            int hits = (int)melee.Invoke(player,
                new object[] { toward.normalized, 2f, 10f, true });
            Require(hits > 0 && target.Health <= before - 15.9f,
                "Shameleon melee backstab did not deal damage");
            target.ApplyRoot(3f);
            Require(target.IsRooted, "Beatrice root status did not apply");
            campaign.ReturnToLobby();

            campaign.ChooseChampion(RaidChampion.Beatrice);
            target = RaidEnemy.Active.Find(enemy => enemy != null && enemy.IsAlive);
            Require(target != null, "Summon validation has no target");
            before = target.Health;
            RaidRunController run = campaign.GetComponent<RaidRunController>();
            RaidPlantSummon plant = RaidPlantSummon.Spawn(run, campaign.Player,
                target.GroundPosition + Vector3.back);
            MeshFilter visual = plant.GetComponentInChildren<MeshFilter>();
            Require(visual != null && visual.sharedMesh == catalog.BeatriceManeaterMesh,
                "Beatrice summon mesh was not linked");
            Require(plant.TryAttack() && target.Health < before,
                "Beatrice summon did not attack its target");
            RaidLotusFlower lotus = RaidLotusFlower.Spawn(run, campaign.Player,
                campaign.Player.GroundPosition, 0f);
            visual = lotus.GetComponentInChildren<MeshFilter>();
            Require(visual != null && visual.sharedMesh == catalog.BeatriceLotusMesh,
                "Beatrice lotus mesh was not linked");
            Require(lotus.TryBloom() && campaign.Player.EffectiveArmor >
                campaign.Player.Armor, "Beatrice lotus did not grant armor");
            float healthBefore = campaign.Player.Health;
            campaign.Player.TakeDamage(20f);
            Require(campaign.Player.Health > healthBefore - 20f,
                "Lotus armor did not reduce incoming damage");
            campaign.ReturnToLobby();
            report.championCombatValidated = true;
        }

        private static void ValidateRunModifiers(Report report, RaidCampaign campaign)
        {
            campaign.ChooseChampion(RaidChampion.Beatrice);
            RaidRunController run = campaign.GetComponent<RaidRunController>();
            RaidPlayer player = campaign.Player;
            player.ApplyCampaignReward(RaidRewardKind.Piercing);
            Require(player.PierceCount == 1, "Piercing reward was not applied");
            RaidEnemy near = run.SpawnCampaignEnemy(RaidEnemy.Kind.Servant,
                new Vector3(11.5f, 0f, -1f), 1f);
            RaidEnemy far = run.SpawnCampaignEnemy(RaidEnemy.Kind.Servant,
                new Vector3(11.5f, 0f, 1f), 1f);
            float nearHealth = near.Health;
            float farHealth = far.Health;
            Vector3 start = new Vector3(11.5f, 1f, -3f);
            RaidProjectile projectile = RaidProjectile.Spawn(run, start,
                Vector3.forward, true, 5f);
            MethodInfo hitTest = typeof(RaidProjectile).GetMethod("ResolvePlayerHits",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(hitTest != null, "Projectile hit resolver is missing");
            hitTest.Invoke(projectile, new object[]
                { start, new Vector3(11.5f, 1f, 3f) });
            Require(near.Health < nearHealth && far.Health < farHealth,
                "Piercing projectile did not hit both enemies");
            campaign.ReturnToLobby();

            campaign.ChooseChampion(RaidChampion.Blaze);
            player = campaign.Player;
            player.ApplyCampaignReward(RaidRewardKind.Thorns);
            player.ApplyCampaignReward(RaidRewardKind.Bounty);
            player.ApplyCampaignReward(RaidRewardKind.DashBurst);
            RaidCampaignCheckpoint checkpoint = new RaidCampaignCheckpoint();
            player.WriteCheckpoint(checkpoint);
            player.ResetForRun();
            player.RestoreCheckpoint(checkpoint);
            Require(player.ThornsFraction > 0f && player.BonusGoldOnKill == 3 &&
                player.DashBurstStacks == 1, "Run modifiers did not survive checkpoint restore");
            RaidEnemy target = RaidEnemy.Active.Find(enemy => enemy != null && enemy.IsAlive);
            Require(target != null, "Run modifier validation has no target");
            int goldBefore = campaign.Gold;
            target.TakeDamage(100000f, Vector3.forward);
            Require(campaign.Gold >= goldBefore + 5,
                "Bounty did not add gold to enemy loot");
            target = RaidEnemy.Active.Find(enemy => enemy != null && enemy.IsAlive);
            Require(target != null, "Thorns validation has no target");
            player.TeleportToSceneSpawn(target.GroundPosition + Vector3.back * 1.4f);
            float healthBefore = target.Health;
            player.TakeDamage(20f);
            Require(target.Health < healthBefore,
                "Thorns did not reflect damage to a nearby enemy");
            player.ResetForRun();
            player.ApplyCampaignReward(RaidRewardKind.SecondWind);
            player.TakeDamage(100000f);
            Require(player.IsAlive && player.ReviveCharges == 0 &&
                campaign.Phase == RaidRunController.RunPhase.Combat,
                "Second Wind did not rescue the player from lethal damage");
            campaign.ReturnToLobby();
            report.runModifiersValidated = true;
        }

        private static void ValidateBossPatterns(Report report, RaidCampaign campaign)
        {
            MethodInfo resolve = typeof(RaidEnemy).GetMethod("ResolveAttack",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(resolve != null, "Boss attack resolver is missing");
            RaidEnemy.Kind[] bosses =
                { RaidEnemy.Kind.Boss, RaidEnemy.Kind.QuincyBoss, RaidEnemy.Kind.WardenBoss };
            foreach (RaidEnemy.Kind kind in bosses)
            {
                campaign.ChooseChampion(RaidChampion.Blaze);
                RaidRunController run = campaign.GetComponent<RaidRunController>();
                RaidEnemy boss = run.SpawnCampaignEnemy(kind,
                    new Vector3(0f, 0f, 5f), 1f);
                boss.TakeDamage(boss.Health * 0.55f, Vector3.forward);
                Require(boss.IsAlive && boss.IsEnraged,
                    "Boss did not enter its half-health phase: " + kind);
                int hazardsBefore = UnityEngine.Object.FindObjectsOfType<RaidHazard>().Length;
                int enemiesBefore = RaidEnemy.Active.Count;
                int shotsBefore = UnityEngine.Object.FindObjectsOfType<RaidProjectile>().Length;
                for (int attack = 0; attack < 3; attack++)
                    resolve.Invoke(boss, new object[] { Vector3.back, 5f });
                if (kind == RaidEnemy.Kind.Boss)
                    Require(UnityEngine.Object.FindObjectsOfType<RaidHazard>().Length >
                        hazardsBefore, "Meat Factory boss did not create a fire zone");
                else if (kind == RaidEnemy.Kind.QuincyBoss)
                    Require(UnityEngine.Object.FindObjectsOfType<RaidHazard>().Length >
                        hazardsBefore && RaidEnemy.Active.Count >= enemiesBefore + 2,
                        "Harvest boss did not create sap and minions");
                else
                    Require(UnityEngine.Object.FindObjectsOfType<RaidProjectile>().Length >=
                        shotsBefore + 7, "Ghoulag boss did not fire a fan volley");
                campaign.ReturnToLobby();
            }
            report.bossPatternsValidated = true;
        }

        private static void SimulateRun(Report report, RaidCampaign campaign,
            MethodInfo spawnWave, RaidChampion champion, int route,
            bool ambushMysteries, bool verifyResume)
        {
            campaign.ChooseChampion(champion);
            for (int index = 0; index < RaidCampaignPlan.TotalRooms; index++)
            {
                RaidRoomSpec room = campaign.CurrentRoom;
                Require(room != null && room.globalIndex == index,
                    "Wrong campaign room at index " + index);
                if (verifyResume && index == 1)
                {
                    campaign.ReturnToLobby();
                    Require(campaign.CanContinue, "Checkpoint was not saved");
                    campaign.ContinueRun();
                    room = campaign.CurrentRoom;
                    Require(room != null && room.globalIndex == index,
                        "Checkpoint did not restore the current room");
                    report.resumeValidated = true;
                }
                RaidOriginalSceneSwitcher source =
                    campaign.GetComponent<RaidOriginalSceneSwitcher>();
                OriginalSceneDescriptor descriptor = source != null ? source.CurrentScene : null;
                string biomeFolder = room.biome == RaidBiome.MeatFactory ?
                    "01_Meat_Factory_Scenes" : room.biome == RaidBiome.HarvestOperation ?
                    "02_Harvest_Operation" : "03_Ghoulag";
                Require(source != null && source.Loaded && descriptor != null &&
                    descriptor.SourceScene.Contains(biomeFolder) &&
                    descriptor.SourceObjectCount > 100,
                    "Original room scene did not load at " + index);
                Require(Camera.main != null && Mathf.Abs(Camera.main.fieldOfView - 30f) < 0.001f &&
                    Mathf.Abs(Camera.main.nearClipPlane - 0.3f) < 0.001f &&
                    Mathf.Abs(Camera.main.farClipPlane - 600f) < 0.001f,
                    "Combat lens did not replace the lobby lens at " + index);
                report.roomsVisited++;
                if (room.kind == RaidRoomKind.Elite)
                    report.eliteRooms++;
                if (room.kind == RaidRoomKind.Shop || room.kind == RaidRoomKind.Smuggler)
                {
                    report.serviceRooms++;
                    Require(campaign.Phase == RaidRunController.RunPhase.Shop,
                        "Shop phase did not open at " + index);
                    Require(campaign.ShopStock[0] != campaign.ShopStock[1] &&
                        campaign.ShopStock[0] != campaign.ShopStock[2] &&
                        campaign.ShopStock[1] != campaign.ShopStock[2],
                        "Shop offered duplicate items at " + index);
                    campaign.BuyShopItem(0);
                    campaign.LeaveServiceRoom();
                }
                else if (room.kind == RaidRoomKind.Healing)
                {
                    report.serviceRooms++;
                    Require(campaign.Phase == RaidRunController.RunPhase.Healing,
                        "Healing phase did not open at " + index);
                    campaign.TakeHealing();
                }
                else if (room.kind == RaidRoomKind.Mystery)
                {
                    report.serviceRooms++;
                    Require(campaign.Phase == RaidRunController.RunPhase.Mystery,
                        "Mystery phase did not open at " + index);
                    campaign.ChooseMystery(ambushMysteries ? 0 : 1);
                    if (ambushMysteries)
                        ClearCombatRoom(report, campaign, room, spawnWave, index);
                }
                else
                {
                    report.combatRooms++;
                    ClearCombatRoom(report, campaign, room, spawnWave, index);
                }
                if (index == RaidCampaignPlan.TotalRooms - 1)
                    break;
                Require(campaign.Phase == RaidRunController.RunPhase.Exit,
                    "Exit did not unlock at " + index);
                campaign.AdvanceFromPortal(route);
            }
            Require(campaign.Phase == RaidRunController.RunPhase.Victory,
                "Final biome did not end in victory");
            report.runsCompleted++;
        }

        private static void ClearCombatRoom(Report report, RaidCampaign campaign,
            RaidRoomSpec room, MethodInfo spawnWave, int index)
        {
            for (int wave = 1; wave <= room.waveCount; wave++)
            {
                Require(campaign.Phase == RaidRunController.RunPhase.Combat,
                    "Combat phase ended early at " + index);
                Require(campaign.Wave == wave, "Wave index mismatch at " + index);
                RaidEnemy[] enemies = RaidEnemy.Active.ToArray();
                int living = 0;
                foreach (RaidEnemy enemy in enemies)
                {
                    if (enemy != null && enemy.IsAlive)
                    {
                        living++;
                        enemy.TakeDamage(1000000f, Vector3.forward);
                    }
                }
                Require(living > 0, "Wave spawned no living enemies at " + index);
                report.enemiesDefeated += living;
                if (wave < room.waveCount)
                    spawnWave.Invoke(campaign, null);
                else
                    campaign.Tick();
            }
            if (index < RaidCampaignPlan.TotalRooms - 1)
            {
                Require(campaign.Phase == RaidRunController.RunPhase.Reward,
                    "Reward phase did not open at " + index);
                Require(campaign.Rewards[0] != campaign.Rewards[1] &&
                    campaign.Rewards[0] != campaign.Rewards[2] &&
                    campaign.Rewards[1] != campaign.Rewards[2],
                    "Room offered duplicate rewards at " + index);
                campaign.ChooseReward(0);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void WriteReport(Report report)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            if (root == null) return;
            string path = Path.Combine(root, "Logs/campaign_play_validation_latest.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
        }
    }
}

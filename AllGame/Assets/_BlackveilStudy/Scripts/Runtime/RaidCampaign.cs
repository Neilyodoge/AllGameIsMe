using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Offline 57-room campaign built on the combat slice.</summary>
    [RequireComponent(typeof(RaidRunController))]
    public sealed class RaidCampaign : MonoBehaviour
    {
        [SerializeField] private Transform leftPortal;
        [SerializeField] private Transform rightPortal;
        [SerializeField] private Renderer leftPortalRenderer;
        [SerializeField] private Renderer rightPortalRenderer;
        [SerializeField] private Renderer floorRenderer;
        [SerializeField] private Renderer[] wallRenderers;
        [SerializeField] private GameObject[] biomeVisuals;
        [SerializeField] private RaidOriginalSceneSwitcher originalScenes;

        private RaidRunController run;
        private RaidRoomSpec current;
        private RaidCampaignProfile profile;
        private Material floorMaterial;
        private Material rightPortalMaterial;
        private Material[] wallMaterials;
        private readonly List<string> perks = new List<string>();
        private readonly List<string> equipment = new List<string>();
        private readonly RaidRewardKind[] rewards = new RaidRewardKind[3];
        private readonly RaidRewardKind[] shopStock = new RaidRewardKind[3];
        private readonly int[] shopPrices = new int[3];
        private readonly bool[] shopSold = new bool[3];
        private int seed;
        private int globalIndex;
        private int route;
        private int difficulty;
        private int gold;
        private int kills;
        private int roomsCleared;
        private int wave;
        private bool waitingForWave;
        private bool paused;
        private bool inventoryOpen;
        private bool canContinue;
        private float nextWaveAt;

        public RaidRunController.RunPhase Phase => run != null ? run.Phase : RaidRunController.RunPhase.Lobby;
        public RaidPlayer Player => run != null ? run.Player : null;
        public RaidRoomSpec CurrentRoom => current;
        public RaidCampaignProfile Profile => profile;
        public IReadOnlyList<string> Perks => perks;
        public IReadOnlyList<string> Equipment => equipment;
        public RaidRewardKind[] Rewards => rewards;
        public RaidRewardKind[] ShopStock => shopStock;
        public int[] ShopPrices => shopPrices;
        public bool[] ShopSold => shopSold;
        public int Gold => gold;
        public int Kills => kills;
        public int RoomsCleared => roomsCleared;
        public int Wave => wave;
        public int Difficulty => difficulty;
        public bool WaitingForWave => waitingForWave;
        public bool Paused => paused;
        public bool InventoryOpen => inventoryOpen;
        public bool CanContinue => canContinue;

        public void SetArena(Transform left, Transform right, Renderer leftVisual,
            Renderer rightVisual, Renderer floor, Renderer[] walls)
        {
            leftPortal = left;
            rightPortal = right;
            leftPortalRenderer = leftVisual;
            rightPortalRenderer = rightVisual;
            floorRenderer = floor;
            wallRenderers = walls;
        }

        public void SetBiomeVisuals(GameObject[] visuals)
        {
            biomeVisuals = visuals;
        }

        public void SetOriginalScenes(RaidOriginalSceneSwitcher value)
        {
            originalScenes = value;
        }

        public void Initialize(RaidRunController owner)
        {
            run = owner;
            profile = RaidCampaignSave.LoadProfile();
            canContinue = RaidCampaignSave.LoadCheckpoint() != null;
            if (Player != null)
                Player.ResetForRun();
            if (floorRenderer != null)
                floorMaterial = floorRenderer.material;
            if (rightPortalRenderer != null)
                rightPortalMaterial = rightPortalRenderer.material;
            if (wallRenderers != null)
            {
                wallMaterials = new Material[wallRenderers.Length];
                for (int index = 0; index < wallRenderers.Length; index++)
                    wallMaterials[index] = wallRenderers[index] != null ? wallRenderers[index].material : null;
            }
            SetPhase(RaidRunController.RunPhase.Lobby);
            if (originalScenes != null) originalScenes.EnterLobby(Player);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (floorMaterial != null) Destroy(floorMaterial);
            if (rightPortalMaterial != null) Destroy(rightPortalMaterial);
            if (wallMaterials != null)
            {
                foreach (Material material in wallMaterials)
                    if (material != null) Destroy(material);
            }
        }

        public void Tick()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && Phase != RaidRunController.RunPhase.Lobby &&
                Phase != RaidRunController.RunPhase.Defeat &&
                Phase != RaidRunController.RunPhase.Victory)
                TogglePause();
            if (paused) return;

            if (Phase == RaidRunController.RunPhase.Lobby)
            {
                for (int index = 0; index < 6; index++)
                {
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + index)))
                        ChooseChampion((RaidChampion)index);
                }
                if (Input.GetKeyDown(KeyCode.Return)) ContinueRun();
                return;
            }
            if (Input.GetKeyDown(KeyCode.I))
                inventoryOpen = !inventoryOpen;
            if (Phase == RaidRunController.RunPhase.Defeat ||
                Phase == RaidRunController.RunPhase.Victory)
            {
                if (Input.GetKeyDown(KeyCode.R)) ReturnToLobby();
                return;
            }
            if (Phase == RaidRunController.RunPhase.Reward)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) ChooseReward(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) ChooseReward(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) ChooseReward(2);
                return;
            }
            if (Phase == RaidRunController.RunPhase.Shop)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) BuyShopItem(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) BuyShopItem(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) BuyShopItem(2);
                if (Input.GetKeyDown(KeyCode.F)) LeaveServiceRoom();
                return;
            }
            if (Phase == RaidRunController.RunPhase.Healing)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) TakeHealing();
                if (Input.GetKeyDown(KeyCode.F)) LeaveServiceRoom();
                return;
            }
            if (Phase == RaidRunController.RunPhase.Mystery)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) ChooseMystery(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) ChooseMystery(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) ChooseMystery(2);
                return;
            }
            if (Phase == RaidRunController.RunPhase.Exit)
            {
                if (Input.GetKeyDown(KeyCode.F))
                {
                    if (NearPortal(leftPortal)) AdvanceFromPortal(0);
                    else if (NearPortal(rightPortal)) AdvanceFromPortal(1);
                }
                else if (Input.GetKeyDown(KeyCode.G) && NearPortal(rightPortal))
                    AdvanceFromPortal(1);
                return;
            }
            if (Phase != RaidRunController.RunPhase.Combat || run.CampaignEnemyCount() != 0)
                return;
            if (waitingForWave)
            {
                if (Time.time >= nextWaveAt) SpawnWave();
            }
            else if (wave >= current.waveCount)
            {
                FinishCombatRoom();
            }
            else
            {
                waitingForWave = true;
                nextWaveAt = Time.time + 1.25f;
            }
        }

        public void SetDifficulty(int value)
        {
            if (Phase == RaidRunController.RunPhase.Lobby)
                difficulty = Mathf.Clamp(value, 0, 2);
        }

        public int MetaUpgradeCost(int slot)
        {
            int rank = slot == 0 ? profile.vitalityRank :
                slot == 1 ? profile.powerRank : profile.fortuneRank;
            return (40 + slot * 10) * (rank + 1);
        }

        public void BuyMetaUpgrade(int slot)
        {
            if (Phase != RaidRunController.RunPhase.Lobby || profile == null ||
                slot < 0 || slot > 2)
                return;
            int rank = slot == 0 ? profile.vitalityRank :
                slot == 1 ? profile.powerRank : profile.fortuneRank;
            int price = MetaUpgradeCost(slot);
            if (rank >= 5 || profile.metaCurrency < price)
                return;
            profile.metaCurrency -= price;
            if (slot == 0) profile.vitalityRank++;
            else if (slot == 1) profile.powerRank++;
            else profile.fortuneRank++;
            RaidCampaignSave.SaveProfile(profile);
        }

        public void ChooseChampion(RaidChampion choice)
        {
            if (Phase != RaidRunController.RunPhase.Lobby || Player == null)
                return;
            RaidCampaignSave.ClearCheckpoint();
            canContinue = false;
            seed = UnityEngine.Random.Range(1, int.MaxValue);
            globalIndex = 0;
            route = 0;
            gold = Mathf.Max(0, profile.fortuneRank) * 15;
            kills = roomsCleared = 0;
            perks.Clear();
            equipment.Clear();
            profile.totalRuns++;
            RaidCampaignSave.SaveProfile(profile);
            Player.SelectChampion(choice);
            Player.ApplyMetaBonuses(profile.vitalityRank, profile.powerRank);
            EnterRoom();
        }

        public void ContinueRun()
        {
            if (Phase != RaidRunController.RunPhase.Lobby || Player == null)
                return;
            RaidCampaignCheckpoint save = RaidCampaignSave.LoadCheckpoint();
            if (save == null) return;
            canContinue = true;
            seed = save.seed;
            globalIndex = save.globalIndex;
            route = save.route;
            difficulty = Mathf.Clamp(save.difficulty, 0, 2);
            gold = Mathf.Max(0, save.gold);
            kills = Mathf.Max(0, save.kills);
            roomsCleared = Mathf.Max(0, save.roomsCleared);
            perks.Clear();
            equipment.Clear();
            if (save.perks != null) perks.AddRange(save.perks);
            if (save.equipment != null) equipment.AddRange(save.equipment);
            Player.RestoreCheckpoint(save);
            EnterRoom();
        }

        public void EnemyDefeated(RaidEnemy enemy)
        {
            if (Phase != RaidRunController.RunPhase.Combat)
                return;
            kills++;
            gold += enemy.EnemyKind == RaidEnemy.Kind.Boss ||
                enemy.EnemyKind == RaidEnemy.Kind.QuincyBoss ||
                enemy.EnemyKind == RaidEnemy.Kind.WardenBoss ? 35 :
                enemy.EnemyKind == RaidEnemy.Kind.Enforcer ||
                enemy.EnemyKind == RaidEnemy.Kind.BakerBot ? 5 : 2;
            if (Player != null)
                gold += Player.BonusGoldOnKill;
            if (Player != null) Player.OnEnemyKill();
        }

        public void PlayerDefeated()
        {
            if (Phase == RaidRunController.RunPhase.Defeat ||
                Phase == RaidRunController.RunPhase.Victory)
                return;
            profile.metaCurrency += gold / 5 + roomsCleared * 2;
            profile.bestRoom = Mathf.Max(profile.bestRoom, globalIndex + 1);
            RaidCampaignSave.SaveProfile(profile);
            RaidCampaignSave.ClearCheckpoint();
            canContinue = false;
            SetPhase(RaidRunController.RunPhase.Defeat);
        }

        public void ChooseReward(int choice)
        {
            if (Phase != RaidRunController.RunPhase.Reward || choice < 0 || choice >= rewards.Length)
                return;
            ApplyReward(rewards[choice], false);
            SetPhase(RaidRunController.RunPhase.Exit);
        }

        public void BuyShopItem(int choice)
        {
            if (Phase != RaidRunController.RunPhase.Shop || choice < 0 || choice >= shopStock.Length ||
                shopSold[choice] || gold < shopPrices[choice])
                return;
            gold -= shopPrices[choice];
            shopSold[choice] = true;
            ApplyReward(shopStock[choice], true);
        }

        public void TakeHealing()
        {
            if (Phase != RaidRunController.RunPhase.Healing || Player == null)
                return;
            Player.Heal(Player.MaxHealth * 0.55f);
            SetPhase(RaidRunController.RunPhase.Exit);
        }

        public void ChooseMystery(int choice)
        {
            if (Phase != RaidRunController.RunPhase.Mystery)
                return;
            if (choice == 0)
            {
                SetPhase(RaidRunController.RunPhase.Combat);
                SpawnWave();
            }
            else if (choice == 1)
            {
                gold += 25 + current.floor * 2;
                SetPhase(RaidRunController.RunPhase.Exit);
            }
            else if (choice == 2)
            {
                System.Random random = new System.Random(seed + globalIndex * 91);
                if (random.NextDouble() < 0.5)
                {
                    gold += 60 + current.floor * 3;
                    ApplyReward(RaidRewardKind.Bounty, false);
                }
                else
                {
                    gold = Mathf.Max(0, gold - 25);
                }
                SetPhase(RaidRunController.RunPhase.Exit);
            }
        }

        public void LeaveServiceRoom()
        {
            if (Phase == RaidRunController.RunPhase.Shop ||
                Phase == RaidRunController.RunPhase.Healing)
                SetPhase(RaidRunController.RunPhase.Exit);
        }

        public void AdvanceFromPortal(int portal)
        {
            if (Phase != RaidRunController.RunPhase.Exit ||
                globalIndex + 1 >= RaidCampaignPlan.TotalRooms)
                return;
            globalIndex++;
            route = Mathf.Clamp(portal, 0, 1);
            EnterRoom();
        }

        public RaidRoomSpec NextChoice(int portal)
        {
            return globalIndex + 1 < RaidCampaignPlan.TotalRooms ?
                RaidCampaignPlan.GetRoom(globalIndex + 1, portal, seed, difficulty) : null;
        }

        public void TogglePause()
        {
            if (Phase == RaidRunController.RunPhase.Lobby ||
                Phase == RaidRunController.RunPhase.Defeat ||
                Phase == RaidRunController.RunPhase.Victory)
                return;
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        public void ReturnToLobby()
        {
            paused = false;
            Time.timeScale = 1f;
            run.ClearCampaignCombatants();
            ClearHazards();
            current = null;
            inventoryOpen = false;
            if (Player != null) Player.ResetForRun();
            if (originalScenes != null) originalScenes.EnterLobby(Player);
            profile = RaidCampaignSave.LoadProfile();
            canContinue = RaidCampaignSave.LoadCheckpoint() != null;
            SetPhase(RaidRunController.RunPhase.Lobby);
        }

        private bool NearPortal(Transform portal)
        {
            if (portal == null || Player == null) return false;
            Vector3 a = portal.position;
            Vector3 b = Player.transform.position;
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) < 2.1f;
        }

        private void EnterRoom()
        {
            run.ClearCampaignCombatants();
            ClearHazards();
            current = RaidCampaignPlan.GetRoom(globalIndex, route, seed, difficulty);
            wave = 0;
            waitingForWave = false;
            if (originalScenes != null)
                originalScenes.EnterRoom(current, seed, route, Player);
            else if (Player != null)
                Player.TeleportToStart();
            ApplyBiomePalette(current.biome);
            switch (current.kind)
            {
                case RaidRoomKind.Shop:
                case RaidRoomKind.Smuggler:
                    GenerateShopStock();
                    SetPhase(RaidRunController.RunPhase.Shop);
                    break;
                case RaidRoomKind.Healing:
                    SetPhase(RaidRunController.RunPhase.Healing);
                    break;
                case RaidRoomKind.Mystery:
                    SetPhase(RaidRunController.RunPhase.Mystery);
                    break;
                default:
                    SetPhase(RaidRunController.RunPhase.Combat);
                    SpawnWave();
                    break;
            }
            SaveCheckpoint();
        }

        private void SpawnWave()
        {
            waitingForWave = false;
            wave++;
            System.Random random = new System.Random(seed ^ (globalIndex * 7919) ^ (wave * 193));
            if (current.kind == RaidRoomKind.BiomeBoss)
            {
                RaidEnemy.Kind boss = current.biome == RaidBiome.MeatFactory ? RaidEnemy.Kind.Boss :
                    current.biome == RaidBiome.HarvestOperation ? RaidEnemy.Kind.QuincyBoss :
                    RaidEnemy.Kind.WardenBoss;
                run.SpawnCampaignEnemy(boss, originalScenes != null && originalScenes.Loaded ?
                    originalScenes.BossSpawn() : new Vector3(0f, 0f, 8f), current.enemyScale);
                SpawnSupport(random, 2);
            }
            else if (current.kind == RaidRoomKind.MidBoss ||
                current.kind == RaidRoomKind.MiniBoss)
            {
                RaidEnemy.Kind boss = current.kind == RaidRoomKind.MidBoss ?
                    RaidEnemy.Kind.Boss : current.biome == RaidBiome.MeatFactory ?
                    RaidEnemy.Kind.BakerBot : current.biome == RaidBiome.HarvestOperation ?
                    RaidEnemy.Kind.DrillBot : RaidEnemy.Kind.Enforcer;
                run.SpawnCampaignEnemy(boss, originalScenes != null && originalScenes.Loaded ?
                    originalScenes.BossSpawn() : new Vector3(0f, 0f, 8f),
                    current.enemyScale * (current.kind == RaidRoomKind.MiniBoss ? 1.55f : 1.1f));
                SpawnSupport(random, current.kind == RaidRoomKind.MidBoss ? 3 : 2);
            }
            else
            {
                int count = current.kind == RaidRoomKind.Mystery ? 7 :
                    Mathf.Clamp(3 + current.floor / 4 + (current.kind == RaidRoomKind.Elite ? 2 : 0),
                        3, 9);
                SpawnSupport(random, count);
                if (current.kind == RaidRoomKind.Elite)
                    run.SpawnCampaignEnemy(RaidEnemy.Kind.Enforcer,
                        originalScenes != null && originalScenes.Loaded ?
                            originalScenes.BossSpawn() : new Vector3(0f, 0f, 8f),
                        current.enemyScale * 1.2f);
            }
            if (wave == 1 && current.floor >= 3 &&
                current.kind != RaidRoomKind.BiomeBoss)
                SpawnHazards(random);
        }

        private void SpawnSupport(System.Random random, int count)
        {
            RaidEnemy.Kind[] pool = current.biome == RaidBiome.MeatFactory ?
                new[] { RaidEnemy.Kind.Servant, RaidEnemy.Kind.CursedBook,
                    RaidEnemy.Kind.Enforcer, RaidEnemy.Kind.DrillBot } :
                current.biome == RaidBiome.HarvestOperation ?
                new[] { RaidEnemy.Kind.SapMite, RaidEnemy.Kind.ShooterPlant,
                    RaidEnemy.Kind.DrillBot, RaidEnemy.Kind.HealerBook } :
                new[] { RaidEnemy.Kind.RatGhost, RaidEnemy.Kind.CursedBook,
                    RaidEnemy.Kind.Sniper, RaidEnemy.Kind.HealerBook };
            for (int index = 0; index < count; index++)
            {
                float angle = Mathf.PI * 2f * (index + 0.25f) / count +
                    (float)random.NextDouble() * 0.45f;
                float distance = 7.5f + (float)random.NextDouble() * 2.5f;
                Vector3 position = originalScenes != null && originalScenes.Loaded ?
                    originalScenes.SupportSpawn(index, random) :
                    new Vector3(Mathf.Cos(angle) * distance, 0f,
                        Mathf.Sin(angle) * distance);
                RaidEnemy.Kind kind = pool[random.Next(pool.Length)];
                if (current.floor < 3 && (kind == RaidEnemy.Kind.Enforcer ||
                    kind == RaidEnemy.Kind.DrillBot || kind == RaidEnemy.Kind.HealerBook))
                    kind = pool[0];
                run.SpawnCampaignEnemy(kind, position, current.enemyScale);
            }
        }

        private void SpawnHazards(System.Random random)
        {
            int count = current.kind == RaidRoomKind.Elite ? 2 : 1;
            Color color = current.biome == RaidBiome.MeatFactory ?
                new Color(0.95f, 0.25f, 0.08f) :
                current.biome == RaidBiome.HarvestOperation ?
                new Color(0.38f, 0.8f, 0.13f) : new Color(0.63f, 0.3f, 0.9f);
            for (int index = 0; index < count; index++)
            {
                float x = index == 0 ? -5f : 5f;
                float z = random.Next(0, 2) == 0 ? -4f : 4f;
                Vector3 position = originalScenes != null && originalScenes.Loaded ?
                    originalScenes.SupportSpawn(index, random) : new Vector3(x, 0f, z);
                RaidHazard.Spawn(run, position, 1.6f,
                    7f + current.floor * 0.35f, color);
            }
        }

        private static void ClearHazards()
        {
            foreach (RaidHazard hazard in FindObjectsOfType<RaidHazard>())
            {
                hazard.gameObject.SetActive(false);
                Destroy(hazard.gameObject);
            }
        }

        private void FinishCombatRoom()
        {
            roomsCleared++;
            gold += 12 + current.floor * 2;
            profile.bestRoom = Mathf.Max(profile.bestRoom, globalIndex + 1);
            RaidCampaignSave.SaveProfile(profile);
            ClearHazards();
            if (globalIndex == RaidCampaignPlan.TotalRooms - 1)
            {
                profile.victories++;
                profile.metaCurrency += 100 + gold / 2;
                RaidCampaignSave.SaveProfile(profile);
                RaidCampaignSave.ClearCheckpoint();
                canContinue = false;
                SetPhase(RaidRunController.RunPhase.Victory);
                return;
            }
            GenerateRewards();
            SetPhase(RaidRunController.RunPhase.Reward);
        }

        private void GenerateRewards()
        {
            System.Random random = new System.Random(seed ^ (globalIndex * 1657) ^ kills);
            bool premiumRoom = current.kind == RaidRoomKind.Elite ||
                current.kind == RaidRoomKind.MiniBoss ||
                current.kind == RaidRoomKind.MidBoss ||
                current.kind == RaidRoomKind.BiomeBoss;
            List<RaidRewardKind> pool = new List<RaidRewardKind>();
            foreach (RaidRewardKind kind in Enum.GetValues(typeof(RaidRewardKind)))
            {
                if (kind == RaidRewardKind.SecondWind && !premiumRoom)
                    continue;
                if (Player == null || Player.CanBenefitFromReward(kind))
                    pool.Add(kind);
            }
            for (int index = 0; index < rewards.Length; index++)
            {
                int choice = random.Next(pool.Count);
                rewards[index] = pool[choice];
                pool.RemoveAt(choice);
            }
        }

        private void GenerateShopStock()
        {
            System.Random random = new System.Random(seed ^ (globalIndex * 3319));
            List<RaidRewardKind> pool = new List<RaidRewardKind>();
            foreach (RaidRewardKind kind in Enum.GetValues(typeof(RaidRewardKind)))
                if (kind != RaidRewardKind.Gold &&
                    (Player == null || Player.CanBenefitFromReward(kind)))
                    pool.Add(kind);
            for (int index = 0; index < shopStock.Length; index++)
            {
                int choice = random.Next(pool.Count);
                shopStock[index] = pool[choice];
                pool.RemoveAt(choice);
                int basePrice = 35 + current.floor * 4 + index * 22;
                float premium = shopStock[index] == RaidRewardKind.SecondWind ? 1.8f :
                    shopStock[index] >= RaidRewardKind.Cooldown ? 1.3f : 1f;
                shopPrices[index] = Mathf.RoundToInt(basePrice * premium *
                    (current.kind == RaidRoomKind.Smuggler ? 0.8f : 1f));
                shopSold[index] = false;
            }
        }

        private void ApplyReward(RaidRewardKind reward, bool fromShop)
        {
            if (reward == RaidRewardKind.Gold)
            {
                gold += 28 + current.floor * 3;
                return;
            }
            if (Player == null) return;
            Player.ApplyCampaignReward(reward);
            string label = RaidChineseText.Reward(reward);
            if (fromShop)
                equipment.Add(label + " · 装备");
            else
                perks.Add(label + " · 增益");
        }

        private void SaveCheckpoint()
        {
            if (Player == null || current == null) return;
            RaidCampaignCheckpoint checkpoint = new RaidCampaignCheckpoint
            {
                seed = seed,
                globalIndex = globalIndex,
                route = route,
                difficulty = difficulty,
                gold = gold,
                kills = kills,
                roomsCleared = roomsCleared,
                perks = perks.ToArray(),
                equipment = equipment.ToArray()
            };
            Player.WriteCheckpoint(checkpoint);
            RaidCampaignSave.SaveCheckpoint(checkpoint);
            canContinue = true;
        }

        private void SetPhase(RaidRunController.RunPhase value)
        {
            run.SetCampaignPhase(value);
            UpdatePortals();
        }

        private void UpdatePortals()
        {
            Color locked = new Color(0.25f, 0.2f, 0.29f);
            if (leftPortalRenderer != null)
                leftPortalRenderer.material.color = Phase == RaidRunController.RunPhase.Exit ?
                    new Color(0.13f, 0.94f, 0.73f) : locked;
            if (rightPortalMaterial != null)
                rightPortalMaterial.color = Phase == RaidRunController.RunPhase.Exit ?
                    new Color(0.96f, 0.66f, 0.2f) : locked;
        }

        private void ApplyBiomePalette(RaidBiome biome)
        {
            if (biomeVisuals != null)
                for (int index = 0; index < biomeVisuals.Length; index++)
                    if (biomeVisuals[index] != null)
                        biomeVisuals[index].SetActive(index == (int)biome);
            Color floor = biome == RaidBiome.MeatFactory ? new Color(0.16f, 0.17f, 0.19f) :
                biome == RaidBiome.HarvestOperation ? new Color(0.16f, 0.24f, 0.16f) :
                new Color(0.19f, 0.16f, 0.25f);
            Color wall = biome == RaidBiome.MeatFactory ? new Color(0.37f, 0.28f, 0.24f) :
                biome == RaidBiome.HarvestOperation ? new Color(0.27f, 0.4f, 0.22f) :
                new Color(0.31f, 0.25f, 0.42f);
            if (floorMaterial != null) floorMaterial.color = floor;
            if (wallMaterials != null)
                foreach (Material material in wallMaterials)
                    if (material != null) material.color = wall;
            if (originalScenes == null || !originalScenes.Loaded ||
                originalScenes.CurrentScene == null ||
                originalScenes.CurrentScene.GetComponent<OriginalSceneLighting>() == null)
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = Color.Lerp(floor, Color.white, 0.27f);
            }
        }
    }
}

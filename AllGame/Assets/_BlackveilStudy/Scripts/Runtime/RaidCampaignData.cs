using System;
using System.IO;
using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    public enum RaidChampion { Ironhorn, Shameleon, Beatrice, Blaze, Foxley, Angelle }
    public enum RaidBiome { MeatFactory, HarvestOperation, Ghoulag }
    public enum RaidRoomKind { Beginner, Combat, Elite, MiniBoss, MidBoss, BiomeBoss, Shop, Healing, Mystery, Smuggler }
    public enum RaidRewardKind
    {
        Vitality, Power, Tempo, Armor, Critical, Skill, Gold, Leech, MaxEnergy,
        Cooldown, Piercing, Thorns, SecondWind, Bounty, DashBurst
    }

    [Serializable]
    public sealed class RaidRoomSpec
    {
        public int globalIndex;
        public int floor;
        public RaidBiome biome;
        public RaidRoomKind kind;
        public int waveCount;
        public float enemyScale;

        public string Label => RaidChineseText.Biome(biome) + " " + floor + "/19  |  " +
            RaidChineseText.Room(kind);
    }

    /// <summary>Deterministic campaign layout with the original game's biome and room categories.</summary>
    public static class RaidCampaignPlan
    {
        public const int FloorsPerBiome = 19;
        public const int BiomeCount = 3;
        public const int TotalRooms = FloorsPerBiome * BiomeCount;

        public static RaidRoomSpec GetRoom(int globalIndex, int route, int seed, int difficulty)
        {
            if (globalIndex < 0 || globalIndex >= TotalRooms)
                throw new ArgumentOutOfRangeException(nameof(globalIndex));
            int floor = globalIndex % FloorsPerBiome + 1;
            RaidBiome biome = (RaidBiome)(globalIndex / FloorsPerBiome);
            RaidRoomKind kind = RoomKind(floor, route, unchecked(seed + globalIndex * 17));
            int waveCount = kind == RaidRoomKind.Shop || kind == RaidRoomKind.Healing ||
                kind == RaidRoomKind.Smuggler ? 0 :
                kind == RaidRoomKind.BiomeBoss || kind == RaidRoomKind.MiniBoss ||
                kind == RaidRoomKind.MidBoss ? 1 : kind == RaidRoomKind.Mystery ? 1 :
                floor > 12 ? 3 : 2;
            return new RaidRoomSpec
            {
                globalIndex = globalIndex,
                floor = floor,
                biome = biome,
                kind = kind,
                waveCount = waveCount,
                enemyScale = 1f + (int)biome * 0.58f + (floor - 1) * 0.055f +
                    difficulty * 0.32f + (kind == RaidRoomKind.Elite ? 0.28f : 0f)
            };
        }

        public static RaidRoomKind RoomKind(int floor, int route, int seed)
        {
            if (floor == 1) return RaidRoomKind.Beginner;
            if (floor == 5 || floor == 16) return RaidRoomKind.Smuggler;
            if (floor == 6 || floor == 17)
                return route == 0 ? RaidRoomKind.MiniBoss : RaidRoomKind.Combat;
            if (floor == 10) return RaidRoomKind.MidBoss;
            if (floor == 19) return RaidRoomKind.BiomeBoss;
            if (floor == 7 || floor == 14)
                return route == 0 ? RaidRoomKind.Shop : RaidRoomKind.Combat;
            if (floor == 9 || floor == 15)
                return route == 0 ? RaidRoomKind.Healing : RaidRoomKind.Combat;
            if (floor == 8 || floor == 12 || floor == 18)
                return route == 0 ? RaidRoomKind.Mystery : RaidRoomKind.Combat;
            if (route == 1 && floor > 2 &&
                (unchecked((uint)seed * 2654435761u) % 4u) != 0u)
                return RaidRoomKind.Elite;
            return RaidRoomKind.Combat;
        }
    }

    [Serializable]
    public sealed class RaidCampaignCheckpoint
    {
        public int version = 1;
        public int seed;
        public int globalIndex;
        public int route;
        public int champion;
        public int difficulty;
        public int gold;
        public int kills;
        public int roomsCleared;
        public float health;
        public float maxHealth;
        public float attackDamage;
        public float moveSpeed;
        public float attackInterval;
        public float armor;
        public float criticalChance;
        public float leech;
        public float skillPower;
        public float ultimateCooldownFactor = 1f;
        public float abilityCooldownFactor = 1f;
        public int pierceCount;
        public float thornsFraction;
        public int reviveCharges;
        public int bountyGold;
        public int dashBurstStacks;
        public string[] equipment = new string[0];
        public string[] perks = new string[0];
    }

    [Serializable]
    public sealed class RaidCampaignProfile
    {
        public int version = 1;
        public int totalRuns;
        public int victories;
        public int bestRoom;
        public int metaCurrency;
        public int vitalityRank;
        public int powerRank;
        public int fortuneRank;
    }

    /// <summary>Local checkpoint and permanent profile for the offline campaign.</summary>
    public static class RaidCampaignSave
    {
        private static string Folder
        {
            get
            {
                string testDirectory = Environment.GetEnvironmentVariable("BLACKVEIL_STUDY_SAVE_DIR");
                return !string.IsNullOrEmpty(testDirectory) ? testDirectory :
                    Path.Combine(Application.persistentDataPath, "BlackveilStudy");
            }
        }
        private static string CheckpointPath => Path.Combine(Folder, "campaign_checkpoint.json");
        private static string ProfilePath => Path.Combine(Folder, "campaign_profile.json");

        public static bool HasCheckpoint => File.Exists(CheckpointPath);

        public static RaidCampaignCheckpoint LoadCheckpoint()
        {
            try
            {
                if (!File.Exists(CheckpointPath)) return null;
                RaidCampaignCheckpoint result = JsonUtility.FromJson<RaidCampaignCheckpoint>(
                    File.ReadAllText(CheckpointPath));
                return result != null && result.version == 1 &&
                    result.globalIndex >= 0 && result.globalIndex < RaidCampaignPlan.TotalRooms ?
                    result : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not load raid checkpoint: " + error.Message);
                return null;
            }
        }

        public static void SaveCheckpoint(RaidCampaignCheckpoint checkpoint)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(CheckpointPath, JsonUtility.ToJson(checkpoint, true));
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not save raid checkpoint: " + error.Message);
            }
        }

        public static void ClearCheckpoint()
        {
            try
            {
                if (File.Exists(CheckpointPath)) File.Delete(CheckpointPath);
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not clear raid checkpoint: " + error.Message);
            }
        }

        public static RaidCampaignProfile LoadProfile()
        {
            try
            {
                if (File.Exists(ProfilePath))
                {
                    RaidCampaignProfile result = JsonUtility.FromJson<RaidCampaignProfile>(
                        File.ReadAllText(ProfilePath));
                    if (result != null && result.version == 1) return result;
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not load raid profile: " + error.Message);
            }
            return new RaidCampaignProfile();
        }

        public static void SaveProfile(RaidCampaignProfile profile)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(ProfilePath, JsonUtility.ToJson(profile, true));
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not save raid profile: " + error.Message);
            }
        }
    }
}

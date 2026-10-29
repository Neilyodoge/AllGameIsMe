using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Loads the restored source room in place of the prototype arena.</summary>
    public sealed class RaidOriginalSceneSwitcher : MonoBehaviour
    {
        [SerializeField] private GameObject prototypeArena;
        [SerializeField] private Light prototypeLight;
        [SerializeField] private Transform leftPortal;
        [SerializeField] private Transform rightPortal;

        private GameObject instance;
        private readonly List<Vector3> spawnAreas = new List<Vector3>();
        private Vector3 bossSpawn;
        private Vector3 playerSpawn;
        private bool hasBossSpawn;
        private bool hasPlayerSpawn;
        private bool loaded;

        public bool Loaded => loaded;
        public OriginalSceneDescriptor CurrentScene =>
            instance != null ? instance.GetComponent<OriginalSceneDescriptor>() : null;

        public void Configure(GameObject arena, Light keyLight, Transform left, Transform right)
        {
            prototypeArena = arena;
            prototypeLight = keyLight;
            leftPortal = left;
            rightPortal = right;
        }

        public void EnterLobby(RaidPlayer player)
        {
            if (Load(10)) PlacePlayer(player);
        }

        public void EnterRoom(RaidRoomSpec room, int seed, int route, RaidPlayer player)
        {
            int index = SourceLevel(room, seed, route);
            if (Load(index)) PlacePlayer(player);
        }

        public Vector3 SupportSpawn(int slot, System.Random random)
        {
            if (spawnAreas.Count == 0)
            {
                float angle = (slot + 0.25f) * Mathf.PI * 0.5f;
                return new Vector3(Mathf.Cos(angle) * 8f, 0f,
                    Mathf.Sin(angle) * 8f);
            }
            uint value = unchecked((uint)(slot * 37 + random.Next()));
            int index = (int)(value % (uint)spawnAreas.Count);
            return spawnAreas[index];
        }

        public Vector3 BossSpawn() => hasBossSpawn ? bossSpawn :
            SupportSpawn(0, new System.Random(1));

        private bool Load(int sourceIndex)
        {
            if (instance != null)
            {
                // The batch smoke test visits 114 rooms in one Editor update.
                if (Application.isEditor && Application.isBatchMode)
                    DestroyImmediate(instance);
                else
                    Destroy(instance);
                instance = null;
            }
            spawnAreas.Clear();
            hasBossSpawn = hasPlayerSpawn = false;
            GameObject prefab = Resources.Load<GameObject>("OriginalScenes/level" + sourceIndex);
            if (prefab == null)
            {
                loaded = false;
                if (prototypeArena != null) prototypeArena.SetActive(true);
                if (prototypeLight != null) prototypeLight.enabled = true;
                Debug.LogError("Original source scene level" + sourceIndex +
                    " is missing. Build source scene prefabs before play.");
                return false;
            }
            instance = Instantiate(prefab);
            instance.name = prefab.name;
            loaded = true;
            if (prototypeArena != null) prototypeArena.SetActive(false);
            if (prototypeLight != null) prototypeLight.enabled = false;
            OriginalSceneLighting lighting = instance.GetComponent<OriginalSceneLighting>();
            if (lighting != null) lighting.Apply();
            Vector3 exit = Vector3.zero;
            bool hasExit = false;
            foreach (Transform item in instance.GetComponentsInChildren<Transform>(true))
            {
                if (item.name == "PlayerSpawnPoint0" &&
                    item.parent != null && item.parent.name == "PlayerSpawnPoints")
                {
                    playerSpawn = item.position;
                    hasPlayerSpawn = true;
                }
                else if (item.name == "BossSpawnPos")
                {
                    bossSpawn = item.position;
                    hasBossSpawn = true;
                }
                else if (item.name.StartsWith("SpawnArea", StringComparison.Ordinal) &&
                    item.parent != null && item.parent.name == "EnemySpawnAreas")
                    spawnAreas.Add(item.position);
                else if (item.name == "DoorSpawnPoint" &&
                    item.parent != null && item.parent.name == "DoorSpawnPoints")
                {
                    exit = item.position;
                    hasExit = true;
                }
            }
            if (hasExit)
            {
                if (leftPortal != null) leftPortal.position = exit;
                if (rightPortal != null) rightPortal.position = exit;
            }
            if (leftPortal != null)
                foreach (Renderer visual in leftPortal.GetComponentsInChildren<Renderer>(true))
                    visual.enabled = false;
            if (rightPortal != null)
                foreach (Renderer visual in rightPortal.GetComponentsInChildren<Renderer>(true))
                    visual.enabled = false;
            if (!hasPlayerSpawn || (sourceIndex != 10 && !hasExit))
                Debug.LogWarning("Source scene level" + sourceIndex +
                    " lacks a player or door spawn marker");
            return true;
        }

        private void PlacePlayer(RaidPlayer player)
        {
            if (player == null || !hasPlayerSpawn) return;
            player.TeleportToSceneSpawn(playerSpawn);
            Camera camera = Camera.main;
            if (camera != null)
            {
                RaidCamera follow = camera.GetComponent<RaidCamera>();
                if (follow != null)
                {
                    if (CurrentScene != null) follow.SetSourceScene(CurrentScene.BuildIndex);
                    follow.SnapToTarget();
                }
            }
        }

        private static int Pick(int[] choices, int key)
        {
            uint value = unchecked((uint)key);
            return choices[(int)(value % (uint)choices.Length)];
        }

        public static int SourceLevel(RaidRoomSpec room, int seed, int route)
        {
            int key = unchecked(seed + room.globalIndex * 7793 + route * 217);
            switch (room.biome)
            {
                case RaidBiome.MeatFactory:
                    switch (room.kind)
                    {
                        case RaidRoomKind.BiomeBoss: return 1;
                        case RaidRoomKind.MidBoss: return 4;
                        case RaidRoomKind.MiniBoss: return Pick(new[] { 12, 13 }, key);
                        case RaidRoomKind.Shop: return 2;
                        case RaidRoomKind.Healing: return 3;
                        case RaidRoomKind.Smuggler: return 20;
                        case RaidRoomKind.Mystery: return Pick(new[] { 11, 21, 42, 43, 65, 71 }, key);
                        case RaidRoomKind.Beginner: return Pick(new[] { 6, 14, 16 }, key);
                        default: return Pick(new[] { 5, 7, 8, 15, 17, 18, 19 }, key);
                    }
                case RaidBiome.HarvestOperation:
                    switch (room.kind)
                    {
                        case RaidRoomKind.BiomeBoss: return 9;
                        case RaidRoomKind.MidBoss:
                        case RaidRoomKind.MiniBoss: return 41;
                        case RaidRoomKind.Shop: return 36;
                        case RaidRoomKind.Healing: return 37;
                        case RaidRoomKind.Smuggler: return 40;
                        case RaidRoomKind.Mystery: return Pick(new[] { 38, 39, 44, 45, 70, 72 }, key);
                        case RaidRoomKind.Beginner: return Pick(new[] { 24, 25, 26, 34 }, key);
                        default: return Pick(new[] { 27, 28, 29, 30, 31, 32, 33, 35 }, key);
                    }
                default:
                    switch (room.kind)
                    {
                        case RaidRoomKind.BiomeBoss: return 58;
                        case RaidRoomKind.MidBoss:
                        case RaidRoomKind.MiniBoss: return 49;
                        case RaidRoomKind.Shop: return 56;
                        case RaidRoomKind.Healing: return 54;
                        case RaidRoomKind.Smuggler: return 57;
                        case RaidRoomKind.Mystery: return Pick(new[] { 55, 66, 67, 68, 69, 73 }, key);
                        case RaidRoomKind.Beginner: return Pick(new[] { 46, 50, 51, 52, 53 }, key);
                        default: return Pick(new[] { 47, 48, 59, 60, 61, 62, 63, 64 }, key);
                    }
            }
        }
    }
}

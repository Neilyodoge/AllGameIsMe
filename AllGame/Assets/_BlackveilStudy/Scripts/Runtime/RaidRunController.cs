using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Three-room solo run: two waves, reward, and exit in each room.</summary>
    public sealed class RaidRunController : MonoBehaviour
    {
        public enum RunPhase { Combat, Reward, Exit, Defeat, Victory, Lobby, Shop, Healing, Mystery }

        [SerializeField] private RaidPlayer player;
        [SerializeField] private Transform exitPortal;
        [SerializeField] private Renderer exitRenderer;
        [SerializeField] private RaidCampaign campaign;

        private Material exitMaterial;
        private int room;
        private int wave;
        private int kills;
        private bool waitingForWave;
        private float nextWaveAt;

        public RunPhase Phase { get; private set; }
        public RaidPlayer Player => player;
        public int Room => room;
        public int Wave => wave;
        public int Kills => kills;
        public RaidCampaign Campaign => campaign;

        public void SetReferences(RaidPlayer target, Transform exit, Renderer visual)
        {
            player = target;
            exitPortal = exit;
            exitRenderer = visual;
        }

        public void SetCampaign(RaidCampaign value)
        {
            campaign = value;
        }

        public void SetCampaignPhase(RunPhase value)
        {
            Phase = value;
            UpdateExitColor();
        }

        public void ClearCampaignCombatants()
        {
            ClearCombatants();
        }

        public int CampaignEnemyCount()
        {
            return LivingEnemyCount();
        }

        public RaidEnemy SpawnCampaignEnemy(RaidEnemy.Kind kind, Vector3 groundPosition, float scale)
        {
            return RaidEnemy.Spawn(this, kind, groundPosition, scale);
        }

        private void Start()
        {
            if (exitRenderer != null)
            {
                exitMaterial = new Material(exitRenderer.sharedMaterial);
                exitRenderer.material = exitMaterial;
            }
            if (campaign != null)
                campaign.Initialize(this);
            else
                ResetRun();
        }

        private void OnDestroy()
        {
            if (exitMaterial != null)
                Destroy(exitMaterial);
        }

        private void Update()
        {
            if (campaign != null)
            {
                campaign.Tick();
                return;
            }
            if (Phase == RunPhase.Defeat || Phase == RunPhase.Victory)
            {
                if (Input.GetKeyDown(KeyCode.R))
                    ResetRun();
                return;
            }

            if (Phase == RunPhase.Reward)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) ChooseReward(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) ChooseReward(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) ChooseReward(2);
                return;
            }

            if (Phase == RunPhase.Combat && LivingEnemyCount() == 0)
            {
                if (!waitingForWave)
                {
                    if (wave >= 2)
                    {
                        Phase = room >= 3 ? RunPhase.Victory : RunPhase.Reward;
                        UpdateExitColor();
                    }
                    else
                    {
                        waitingForWave = true;
                        nextWaveAt = Time.time + 1.2f;
                    }
                }
                else if (Time.time >= nextWaveAt)
                {
                    SpawnWave();
                }
            }

            if (Phase == RunPhase.Exit && exitPortal != null && player != null &&
                Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z),
                    new Vector2(exitPortal.position.x, exitPortal.position.z)) < 2.3f &&
                Input.GetKeyDown(KeyCode.F))
                StartRoom(room + 1);
        }

        public void EnemyDefeated(RaidEnemy enemy)
        {
            if (campaign != null)
            {
                campaign.EnemyDefeated(enemy);
                return;
            }
            if (Phase == RunPhase.Combat)
                kills++;
        }

        public void PlayerDefeated()
        {
            if (campaign != null)
            {
                campaign.PlayerDefeated();
                return;
            }
            Phase = RunPhase.Defeat;
            UpdateExitColor();
        }

        private void ResetRun()
        {
            ClearCombatants();
            kills = 0;
            if (player != null)
                player.ResetForRun();
            StartRoom(1);
        }

        private void StartRoom(int number)
        {
            ClearCombatants();
            room = number;
            wave = 0;
            waitingForWave = false;
            Phase = RunPhase.Combat;
            if (player != null)
                player.TeleportToStart();
            UpdateExitColor();
            SpawnWave();
        }

        private static void ClearCombatants()
        {
            foreach (RaidEnemy enemy in FindObjectsOfType<RaidEnemy>())
            {
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
            RaidEnemy.Active.Clear();
            foreach (RaidEnemyOrbit projectile in FindObjectsOfType<RaidEnemyOrbit>())
            {
                projectile.gameObject.SetActive(false);
                Destroy(projectile.gameObject);
            }
            foreach (RaidProjectile projectile in FindObjectsOfType<RaidProjectile>())
            {
                projectile.gameObject.SetActive(false);
                Destroy(projectile.gameObject);
            }
            foreach (RaidPlantSummon summon in FindObjectsOfType<RaidPlantSummon>())
            {
                summon.gameObject.SetActive(false);
                Destroy(summon.gameObject);
            }
            foreach (RaidLotusFlower flower in FindObjectsOfType<RaidLotusFlower>())
            {
                flower.gameObject.SetActive(false);
                Destroy(flower.gameObject);
            }
        }

        private static int LivingEnemyCount()
        {
            int count = 0;
            foreach (RaidEnemy enemy in RaidEnemy.Active)
            {
                if (enemy != null && enemy.IsAlive)
                    count++;
            }
            return count;
        }

        private void SpawnWave()
        {
            waitingForWave = false;
            wave++;
            if (room == 1 && wave == 1)
            {
                Spawn(RaidEnemy.Kind.Servant, -6f, 6f);
                Spawn(RaidEnemy.Kind.Servant, 0f, 8f);
                Spawn(RaidEnemy.Kind.Servant, 6f, 6f);
                Spawn(RaidEnemy.Kind.CursedBook, 0f, -8f);
            }
            else if (room == 1)
            {
                Spawn(RaidEnemy.Kind.Enforcer, 0f, 8f);
                Spawn(RaidEnemy.Kind.Servant, -7f, 5f);
                Spawn(RaidEnemy.Kind.Servant, 7f, 5f);
                Spawn(RaidEnemy.Kind.CursedBook, 0f, -8f);
            }
            else if (room == 2 && wave == 1)
            {
                Spawn(RaidEnemy.Kind.Servant, -7f, 7f);
                Spawn(RaidEnemy.Kind.Servant, 7f, 7f);
                Spawn(RaidEnemy.Kind.CursedBook, -8f, -5f);
                Spawn(RaidEnemy.Kind.CursedBook, 8f, -5f);
            }
            else if (room == 2)
            {
                Spawn(RaidEnemy.Kind.Enforcer, -6f, 7f);
                Spawn(RaidEnemy.Kind.Enforcer, 6f, 7f);
                Spawn(RaidEnemy.Kind.Servant, -8f, -5f);
                Spawn(RaidEnemy.Kind.Servant, 8f, -5f);
            }
            else if (wave == 1)
            {
                Spawn(RaidEnemy.Kind.Enforcer, 0f, 8f);
                Spawn(RaidEnemy.Kind.Servant, -7f, 6f);
                Spawn(RaidEnemy.Kind.Servant, 7f, 6f);
                Spawn(RaidEnemy.Kind.CursedBook, -6f, -7f);
                Spawn(RaidEnemy.Kind.CursedBook, 6f, -7f);
            }
            else
            {
                Spawn(RaidEnemy.Kind.Boss, 0f, 8f);
                Spawn(RaidEnemy.Kind.Servant, -7f, 5f);
                Spawn(RaidEnemy.Kind.Servant, 7f, 5f);
            }
        }

        private void Spawn(RaidEnemy.Kind kind, float x, float z)
        {
            RaidEnemy.Spawn(this, kind, new Vector3(x, 0f, z));
        }

        private void ChooseReward(int choice)
        {
            if (Phase != RunPhase.Reward || player == null)
                return;
            player.ApplyReward(choice);
            Phase = RunPhase.Exit;
            UpdateExitColor();
        }

        private void UpdateExitColor()
        {
            if (exitMaterial == null)
                return;
            exitMaterial.color = Phase == RunPhase.Exit ? new Color(0.12f, 1f, 0.76f) :
                Phase == RunPhase.Victory ? new Color(1f, 0.8f, 0.22f) :
                new Color(0.26f, 0.2f, 0.3f);
        }

        private void OnGUI()
        {
            if (campaign != null)
                return;
            if (player == null)
                return;

            RaidCampaignUI.ApplyOriginalArtSkin();

            GUI.Box(new Rect(12f, 12f, 330f, 132f), "黑纱掠袭 · 单人战斗");
            GUI.Label(new Rect(25f, 38f, 300f, 22f),
                "房间 " + room + "/3   波次 " + wave + "/2   击败 " + kills);
            GUI.Label(new Rect(25f, 60f, 300f, 22f),
                "生命 " + Mathf.CeilToInt(player.Health) + "/" + Mathf.CeilToInt(player.MaxHealth) +
                "   伤害 " + Mathf.RoundToInt(player.AttackDamage));
            GUI.Label(new Rect(25f, 82f, 300f, 22f),
                "冲刺 " + Cooldown(player.DashCooldown) + "   Q " +
                Cooldown(player.SunStrikeCooldown) + "   E " +
                Cooldown(player.BlastWaveCooldown));
            GUI.Label(new Rect(25f, 105f, 305f, 22f),
                "WASD 移动  |  鼠标瞄准/攻击  |  Shift 冲刺");

            if (Phase == RunPhase.Reward)
            {
                float left = Screen.width * 0.5f - 230f;
                float top = Screen.height * 0.5f - 105f;
                GUI.Box(new Rect(left, top, 460f, 210f), "房间已清理 · 选择一项强化");
                if (GUI.Button(new Rect(left + 25f, top + 40f, 410f, 42f),
                    "1  活力：生命上限 +30，治疗 40"))
                    ChooseReward(0);
                if (GUI.Button(new Rect(left + 25f, top + 88f, 410f, 42f),
                    "2  力量：攻击伤害 +5"))
                    ChooseReward(1);
                if (GUI.Button(new Rect(left + 25f, top + 136f, 410f, 42f),
                    "3  迅捷：移动与攻击更快"))
                    ChooseReward(2);
            }
            else if (Phase == RunPhase.Exit)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 210f, 15f, 420f, 32f),
                    "出口已解锁。前往北侧传送门并按 F。");
            }
            else if (Phase == RunPhase.Defeat || Phase == RunPhase.Victory)
            {
                string title = Phase == RunPhase.Victory ? "挑战完成" : "挑战失败";
                GUI.Box(new Rect(Screen.width * 0.5f - 170f,
                    Screen.height * 0.5f - 45f, 340f, 90f),
                    title + "\n\n按 R 开始新的一局");
            }
            else if (waitingForWave)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 100f, 15f, 200f, 32f),
                    "下一波敌人即将到来……");
            }
        }

        private static string Cooldown(float remaining)
        {
            return remaining <= 0f ? "就绪" : remaining.ToString("0.0") + "秒";
        }
    }
}

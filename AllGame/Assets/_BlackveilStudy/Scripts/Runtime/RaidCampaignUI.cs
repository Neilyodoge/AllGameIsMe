using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Minimal in-game presentation for campaign menus, route choices and stats.</summary>
    public sealed class RaidCampaignUI : MonoBehaviour
    {
        [SerializeField] private RaidCampaign campaign;
        private Vector2 inventoryScroll;
        private static Font chineseFont;

        public void SetCampaign(RaidCampaign value)
        {
            campaign = value;
        }

        private void Awake()
        {
            if (campaign == null)
                campaign = GetComponent<RaidCampaign>();
        }

        private void OnGUI()
        {
            if (campaign == null)
                return;
            ApplyOriginalArtSkin();
            if (campaign.Phase == RaidRunController.RunPhase.Lobby)
            {
                DrawLobby();
                return;
            }
            DrawHud();
            if (campaign.InventoryOpen)
                DrawInventory();
            if (campaign.Paused)
            {
                DrawPause();
                return;
            }
            switch (campaign.Phase)
            {
                case RaidRunController.RunPhase.Reward: DrawReward(); break;
                case RaidRunController.RunPhase.Shop: DrawShop(); break;
                case RaidRunController.RunPhase.Healing: DrawHealing(); break;
                case RaidRunController.RunPhase.Mystery: DrawMystery(); break;
                case RaidRunController.RunPhase.Exit: DrawExit(); break;
                case RaidRunController.RunPhase.Defeat: DrawEnding(false); break;
                case RaidRunController.RunPhase.Victory: DrawEnding(true); break;
                case RaidRunController.RunPhase.Combat:
                    if (campaign.WaitingForWave)
                        GUI.Box(new Rect(Screen.width * 0.5f - 110f, 15f, 220f, 32f),
                            "下一波敌人即将到来……");
                    break;
            }
        }

        public static void ApplyOriginalArtSkin()
        {
            if (chineseFont == null)
                chineseFont = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
            if (chineseFont == null)
                throw new System.InvalidOperationException("原版简体中文字体缺失：NotoSansSC-Regular");
            RaidVisualCatalog art = RaidOriginalArt.RequireCatalog();
            if (art.UiPanelTexture == null || art.UiButtonTexture == null ||
                art.UiButtonHoverTexture == null || art.UiButtonDisabledTexture == null)
                throw new System.InvalidOperationException("Original campaign UI art is missing");
            GUI.skin.box.normal.background = art.UiPanelTexture;
            GUI.skin.box.border = new RectOffset(24, 24, 24, 24);
            GUI.skin.box.normal.textColor = new Color(0.95f, 0.9f, 0.78f);
            GUI.skin.button.normal.background = art.UiButtonTexture;
            GUI.skin.button.hover.background = art.UiButtonHoverTexture;
            GUI.skin.button.active.background = art.UiButtonHoverTexture;
            GUI.skin.button.border = new RectOffset(12, 12, 12, 12);
            GUI.skin.button.normal.textColor = Color.white;
            GUI.skin.button.hover.textColor = Color.white;
            GUI.skin.button.active.textColor = Color.white;
            GUI.skin.label.normal.textColor = new Color(0.96f, 0.93f, 0.86f);
            GUI.skin.font = chineseFont;
            GUI.skin.box.fontSize = 16;
            GUI.skin.button.fontSize = 14;
            GUI.skin.label.fontSize = 14;
        }

        private void DrawLobby()
        {
            float left = Screen.width * 0.5f - 320f;
            float top = Screen.height * 0.5f - 280f;
            GUI.Box(new Rect(left, top, 640f, 560f), "黑纱掠袭 · 单人战役");
            GUI.Label(new Rect(left + 28f, top + 30f, 590f, 34f),
                "选择六名英雄之一，挑战三个区域共 57 个房间。");
            RaidCampaignProfile profile = campaign.Profile;
            if (profile != null)
                GUI.Label(new Rect(left + 28f, top + 56f, 590f, 25f),
                    "局数 " + profile.totalRuns + "   通关 " + profile.victories +
                    "   最远房间 " + profile.bestRoom + "   传承币 " + profile.metaCurrency);
            GUI.Label(new Rect(left + 28f, top + 85f, 100f, 24f), "难度：");
            for (int index = 0; index < 3; index++)
            {
                string name = index == 0 ? "普通" : index == 1 ? "困难" : "噩梦";
                GUI.enabled = campaign.Difficulty != index;
                if (GUI.Button(new Rect(left + 125f + index * 155f, top + 82f, 145f, 30f), name))
                    campaign.SetDifficulty(index);
            }
            GUI.enabled = true;

            for (int index = 0; index < 6; index++)
            {
                RaidChampion champion = (RaidChampion)index;
                float x = left + 28f + (index % 2) * 298f;
                float y = top + 130f + (index / 2) * 75f;
                string label = (index + 1) + "  " + RaidChineseText.Champion(champion) +
                    "\n" + ChampionDescription(champion);
                if (GUI.Button(new Rect(x, y, 280f, 63f), label))
                    campaign.ChooseChampion(champion);
            }
            if (profile != null)
            {
                int[] ranks = { profile.vitalityRank, profile.powerRank, profile.fortuneRank };
                string[] labels = { "永久生命", "永久伤害", "初始金币" };
                for (int index = 0; index < 3; index++)
                {
                    int cost = campaign.MetaUpgradeCost(index);
                    GUI.enabled = ranks[index] < 5 && profile.metaCurrency >= cost;
                    if (GUI.Button(new Rect(left + 28f + index * 198f,
                        top + 355f, 188f, 61f),
                        labels[index] + "  " + ranks[index] + "/5\n消耗 " + cost + " 传承币"))
                        campaign.BuyMetaUpgrade(index);
                }
                GUI.enabled = true;
            }
            GUI.enabled = campaign.CanContinue;
            if (GUI.Button(new Rect(left + 28f, top + 435f, 584f, 42f),
                "继续已保存的房间  (回车)"))
                campaign.ContinueRun();
            GUI.enabled = true;
            GUI.Label(new Rect(left + 28f, top + 497f, 585f, 32f),
                "WASD 移动  |  鼠标攻击  |  Shift 冲刺  |  Q/E 技能  |  R 终极技能");
        }

        private void DrawHud()
        {
            RaidRoomSpec room = campaign.CurrentRoom;
            RaidPlayer player = campaign.Player;
            if (room == null || player == null)
                return;
            GUI.Box(new Rect(12f, 12f, 394f, 177f), "黑纱掠袭 · 战役");
            GUI.Label(new Rect(25f, 37f, 372f, 22f),
                RaidChineseText.Champion(player.Champion) + "   " + room.Label +
                "   (" + (room.globalIndex + 1) + "/57)");
            GUI.Label(new Rect(25f, 60f, 372f, 22f),
                "生命 " + Mathf.CeilToInt(player.Health) + "/" + Mathf.CeilToInt(player.MaxHealth) +
                "   金币 " + campaign.Gold + "   击败 " + campaign.Kills);
            GUI.Label(new Rect(25f, 83f, 372f, 22f),
                "波次 " + campaign.Wave + "/" + room.waveCount +
                "   伤害 " + Mathf.RoundToInt(player.AttackDamage) +
                "   护甲 " + Mathf.RoundToInt(player.EffectiveArmor * 100f) + "%");
            GUI.Label(new Rect(25f, 106f, 372f, 22f),
                "冲刺 " + player.DashCharges + "/2" +
                (player.DashCharges == 0 ? " " + Cooldown(player.DashCooldown) : "") + "   Q " +
                Cooldown(player.SunStrikeCooldown) + "   E " +
                Cooldown(player.BlastWaveCooldown) + "   R " +
                Cooldown(player.UltimateCooldown));
            GUI.Label(new Rect(25f, 129f, 372f, 22f),
                "WASD 移动   鼠标/J 攻击   Shift 冲刺   F 交互");
            GUI.Label(new Rect(25f, 151f, 372f, 22f),
                "I 背包   Esc 暂停   复起 " + player.ReviveCharges +
                "   穿透 " + player.PierceCount);
        }

        private void DrawReward()
        {
            float left = Screen.width * 0.5f - 252f;
            float top = Screen.height * 0.5f - 148f;
            GUI.Box(new Rect(left, top, 504f, 296f), "房间已清理 · 选择一项奖励");
            for (int index = 0; index < 3; index++)
            {
                RaidRewardKind reward = campaign.Rewards[index];
                if (GUI.Button(new Rect(left + 25f, top + 42f + index * 72f, 454f, 61f),
                    (index + 1) + "  " + RewardDescription(reward)))
                    campaign.ChooseReward(index);
            }
        }

        private void DrawShop()
        {
            float left = Screen.width * 0.5f - 270f;
            float top = Screen.height * 0.5f - 167f;
            string title = campaign.CurrentRoom != null &&
                campaign.CurrentRoom.kind == RaidRoomKind.Smuggler ?
                "走私商人" : "商店";
            GUI.Box(new Rect(left, top, 540f, 334f), title + "  |  金币 " + campaign.Gold);
            for (int index = 0; index < 3; index++)
            {
                GUI.enabled = !campaign.ShopSold[index] &&
                    campaign.Gold >= campaign.ShopPrices[index];
                string text = campaign.ShopSold[index] ? "已售出" :
                    campaign.ShopPrices[index] + " 金币";
                if (GUI.Button(new Rect(left + 25f, top + 42f + index * 72f, 490f, 61f),
                    (index + 1) + "  " + RewardDescription(campaign.ShopStock[index]) +
                    "\n" + text))
                    campaign.BuyShopItem(index);
            }
            GUI.enabled = true;
            if (GUI.Button(new Rect(left + 25f, top + 268f, 490f, 37f), "离开商店  (F)"))
                campaign.LeaveServiceRoom();
        }

        private void DrawHealing()
        {
            float left = Screen.width * 0.5f - 210f;
            float top = Screen.height * 0.5f - 98f;
            GUI.Box(new Rect(left, top, 420f, 196f), "治疗房");
            if (GUI.Button(new Rect(left + 25f, top + 45f, 370f, 48f),
                "1  恢复最大生命值的 55%"))
                campaign.TakeHealing();
            if (GUI.Button(new Rect(left + 25f, top + 112f, 370f, 48f),
                "不治疗，直接离开  (F)"))
                campaign.LeaveServiceRoom();
        }

        private void DrawMystery()
        {
            float left = Screen.width * 0.5f - 250f;
            float top = Screen.height * 0.5f - 145f;
            GUI.Box(new Rect(left, top, 500f, 290f), "谜题房");
            if (GUI.Button(new Rect(left + 25f, top + 40f, 450f, 60f),
                "1  迎战伏击，获取奖励"))
                campaign.ChooseMystery(0);
            if (GUI.Button(new Rect(left + 25f, top + 110f, 450f, 60f),
                "2  稳妥地取得一袋金币"))
                campaign.ChooseMystery(1);
            if (GUI.Button(new Rect(left + 25f, top + 180f, 450f, 60f),
                "3  赌一把：获得大量金币或损失 25 金币"))
                campaign.ChooseMystery(2);
        }

        private void DrawExit()
        {
            RaidRoomSpec left = campaign.NextChoice(0);
            RaidRoomSpec right = campaign.NextChoice(1);
            string leftName = left == null ? "终点" : RaidChineseText.Room(left.kind);
            string rightName = right == null ? "终点" : RaidChineseText.Room(right.kind);
            GUI.Box(new Rect(Screen.width * 0.5f - 292f, 12f, 584f, 61f),
                "出口已解锁  |  到出口按 F 走左路，按 G 走右路\n" +
                "左路：" + leftName + "                     右路：" + rightName);
        }

        private void DrawEnding(bool won)
        {
            float left = Screen.width * 0.5f - 220f;
            float top = Screen.height * 0.5f - 115f;
            GUI.Box(new Rect(left, top, 440f, 230f),
                won ? "三个区域全部通关" : "挑战失败");
            GUI.Label(new Rect(left + 30f, top + 55f, 380f, 32f),
                "通过房间 " + campaign.RoomsCleared +
                "   击败敌人 " + campaign.Kills);
            GUI.Label(new Rect(left + 30f, top + 88f, 380f, 32f),
                "传承币 " + campaign.Profile.metaCurrency);
            if (GUI.Button(new Rect(left + 30f, top + 150f, 380f, 43f),
                "返回英雄选择  (R)"))
                campaign.ReturnToLobby();
        }

        private void DrawPause()
        {
            float left = Screen.width * 0.5f - 180f;
            float top = Screen.height * 0.5f - 95f;
            GUI.Box(new Rect(left, top, 360f, 190f), "游戏已暂停");
            if (GUI.Button(new Rect(left + 25f, top + 47f, 310f, 44f), "继续游戏  (Esc)"))
                campaign.TogglePause();
            if (GUI.Button(new Rect(left + 25f, top + 108f, 310f, 44f),
                "返回大厅（从房间起点继续）"))
                campaign.ReturnToLobby();
        }

        private void DrawInventory()
        {
            float left = Screen.width - 294f;
            GUI.Box(new Rect(left, 12f, 282f, 410f), "本局背包  |  按 I 关闭");
            float perkTop = 32f + campaign.Equipment.Count * 23f;
            float contentHeight = Mathf.Max(362f,
                perkTop + 36f + campaign.Perks.Count * 23f);
            inventoryScroll = GUI.BeginScrollView(
                new Rect(left + 12f, 42f, 258f, 365f), inventoryScroll,
                new Rect(0f, 0f, 238f, contentHeight));
            GUI.Label(new Rect(2f, 0f, 230f, 22f),
                "装备（" + campaign.Equipment.Count + "）");
            int row = 0;
            foreach (string item in campaign.Equipment)
            {
                GUI.Label(new Rect(2f, 24f + row * 23f, 230f, 22f),
                    RaidChineseText.InventoryItem(item));
                row++;
            }
            GUI.Label(new Rect(2f, perkTop, 230f, 22f),
                "增益（" + campaign.Perks.Count + "）");
            row = 0;
            foreach (string item in campaign.Perks)
            {
                GUI.Label(new Rect(2f, perkTop + 24f + row * 23f, 230f, 22f),
                    RaidChineseText.InventoryItem(item));
                row++;
            }
            GUI.EndScrollView();
        }

        private static string ChampionDescription(RaidChampion champion)
        {
            switch (champion)
            {
                case RaidChampion.Ironhorn: return "重甲近战斗士";
                case RaidChampion.Shameleon: return "背刺与瞬移";
                case RaidChampion.Beatrice: return "缠绕、莲花与食人植物";
                case RaidChampion.Foxley: return "精准远程输出";
                case RaidChampion.Angelle: return "光辉近战与治疗";
                default: return "火焰弹与范围伤害";
            }
        }

        private static string RewardDescription(RaidRewardKind kind)
        {
            switch (kind)
            {
                case RaidRewardKind.Vitality: return "活力：生命上限 +25，治疗 35";
                case RaidRewardKind.Power: return "力量：攻击伤害 +4";
                case RaidRewardKind.Tempo: return "迅捷：移动与攻击更快";
                case RaidRewardKind.Armor: return "护甲：受到的伤害减少 9%";
                case RaidRewardKind.Critical: return "暴击：暴击率 +8%";
                case RaidRewardKind.Skill: return "技能强化：技能伤害 +22%";
                case RaidRewardKind.Gold: return "金币：获得一袋金币";
                case RaidRewardKind.Leech: return "汲取：每次击杀后恢复生命";
                case RaidRewardKind.MaxEnergy: return "终极技能：缩短终极技能冷却";
                case RaidRewardKind.Cooldown: return "专注：缩短 Q、E 技能冷却";
                case RaidRewardKind.Piercing: return "穿透：弹体额外穿过 1 名敌人";
                case RaidRewardKind.Thorns: return "荆棘：向附近敌人反弹 30% 伤害";
                case RaidRewardKind.SecondWind: return "再起：抵挡一次致命伤害";
                case RaidRewardKind.Bounty: return "赏金：每击败一名敌人获得 3 金币";
                case RaidRewardKind.DashBurst: return "冲刺冲击：冲刺时伤害附近敌人";
                default: return RaidChineseText.Reward(kind);
            }
        }

        private static string Cooldown(float seconds)
        {
            return seconds <= 0f ? "就绪" : seconds.ToString("0.0") + "秒";
        }
    }
}

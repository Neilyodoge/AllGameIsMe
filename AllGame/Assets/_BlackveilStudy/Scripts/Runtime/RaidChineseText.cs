using System;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Chinese player-facing names; enum and save identifiers remain stable.</summary>
    public static class RaidChineseText
    {
        public static string Champion(RaidChampion value)
        {
            switch (value)
            {
                case RaidChampion.Ironhorn: return "铁角";
                case RaidChampion.Shameleon: return "影蜥";
                case RaidChampion.Beatrice: return "碧翠丝";
                case RaidChampion.Blaze: return "布雷兹";
                case RaidChampion.Foxley: return "福克斯利";
                case RaidChampion.Angelle: return "安洁尔";
                default: return "未知英雄";
            }
        }

        public static string Biome(RaidBiome value)
        {
            switch (value)
            {
                case RaidBiome.MeatFactory: return "肉类工厂";
                case RaidBiome.HarvestOperation: return "收割行动";
                case RaidBiome.Ghoulag: return "古拉格";
                default: return "未知区域";
            }
        }

        public static string Room(RaidRoomKind value)
        {
            switch (value)
            {
                case RaidRoomKind.Beginner: return "初始房";
                case RaidRoomKind.Combat: return "战斗房";
                case RaidRoomKind.Elite: return "精英房";
                case RaidRoomKind.MiniBoss: return "小头目房";
                case RaidRoomKind.MidBoss: return "中途头目房";
                case RaidRoomKind.BiomeBoss: return "区域首领房";
                case RaidRoomKind.Shop: return "商店";
                case RaidRoomKind.Healing: return "治疗房";
                case RaidRoomKind.Mystery: return "谜题房";
                case RaidRoomKind.Smuggler: return "走私商人";
                default: return "未知房间";
            }
        }

        public static string Reward(RaidRewardKind value)
        {
            switch (value)
            {
                case RaidRewardKind.Vitality: return "活力";
                case RaidRewardKind.Power: return "力量";
                case RaidRewardKind.Tempo: return "迅捷";
                case RaidRewardKind.Armor: return "护甲";
                case RaidRewardKind.Critical: return "暴击";
                case RaidRewardKind.Skill: return "技能强化";
                case RaidRewardKind.Gold: return "金币";
                case RaidRewardKind.Leech: return "汲取";
                case RaidRewardKind.MaxEnergy: return "终极技能";
                case RaidRewardKind.Cooldown: return "专注";
                case RaidRewardKind.Piercing: return "穿透";
                case RaidRewardKind.Thorns: return "荆棘";
                case RaidRewardKind.SecondWind: return "再起";
                case RaidRewardKind.Bounty: return "赏金";
                case RaidRewardKind.DashBurst: return "冲刺冲击";
                default: return "未知奖励";
            }
        }

        public static string InventoryItem(string saved)
        {
            if (string.IsNullOrEmpty(saved)) return "";
            foreach (RaidRewardKind value in Enum.GetValues(typeof(RaidRewardKind)))
            {
                string prefix = value.ToString();
                if (saved == prefix + " equipment") return Reward(value) + " · 装备";
                if (saved == prefix + " perk") return Reward(value) + " · 增益";
            }
            return saved;
        }
    }
}

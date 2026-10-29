using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

namespace CultOfTheLambStudy
{
    public sealed class CultStudyHud : MonoBehaviour
    {
        public bool home;
        public CultStudyPlayer player;
        public CultStudyBoss boss;
        public CultStudyHome homeLogic;
        public Font chineseFont;
        private GUIStyle label, heading;

        private void OnGUI()
        {
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { font = chineseFont, fontSize = 20 };
                label.normal.textColor = Color.white;
                heading = new GUIStyle(label) { fontSize = 26, fontStyle = FontStyle.Bold };
            }
            if (player == null) return;
            GUILayout.BeginArea(new Rect(24, 18, 600, 180));
            GUILayout.Label(home ? "家园" : "黑暗森林 · 首领战", heading);
            GUILayout.Label("生命  " + player.Hearts + " / " + player.maxHearts, label);
            if (home && homeLogic != null)
                GUILayout.Label("第 " + homeLogic.day + " 天    木材 " + homeLogic.wood +
                                "    信仰 " + homeLogic.devotion, label);
            if (!home && boss != null)
                GUILayout.Label("首领  " + boss.Health + " / " + boss.maxHealth +
                                "    阶段 " + boss.Phase, label);
            GUILayout.Label(home ? "WASD 移动  ·  空格闪避  ·  E 互动" :
                            "WASD 移动  ·  空格闪避  ·  鼠标左键 / J 攻击", label);
            if (player.Defeated) GUILayout.Label("战斗失败", heading);
            if (!home && boss != null && boss.Defeated) GUILayout.Label("战斗胜利", heading);
            GUILayout.EndArea();
        }
    }
}

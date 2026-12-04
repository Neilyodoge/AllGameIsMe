using UnityEngine;

namespace RiskOfRainStudy
{
    public sealed class RorStudyShowcase : MonoBehaviour
    {
        public RorLayoutRandomizer layout;
        public RorEnemyDemo[] enemies;
        public Camera view;
        public Transform[] viewpoints;
        public Font chineseFont;
        int selected;
        string seedText = "42";
        bool ui = true;
        Vector2 look, scroll;
        float speed = 1;
        void Start() { Application.runInBackground = true; seedText = layout.seed.ToString(); look = new Vector2(view.transform.eulerAngles.y, view.transform.eulerAngles.x); }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab)) ui = !ui;
            if (!Input.GetMouseButton(1)) return;
            look += new Vector2(Input.GetAxisRaw("Mouse X"), -Input.GetAxisRaw("Mouse Y")) * 2;
            look.y = Mathf.Clamp(look.y, -89, 89);
            view.transform.rotation = Quaternion.Euler(look.y, look.x, 0);
            Vector3 delta = new Vector3(Input.GetAxisRaw("Horizontal"), (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0), Input.GetAxisRaw("Vertical"));
            view.transform.position += view.transform.TransformDirection(delta) * (Input.GetKey(KeyCode.LeftShift) ? 60 : 15) * Time.deltaTime;
        }
        public void Focus(Vector3 point, float distance = 10)
        { view.transform.position = point + new Vector3(0, distance * .35f, distance); view.transform.LookAt(point + Vector3.up); look = new Vector2(view.transform.eulerAngles.y, view.transform.eulerAngles.x); }
        void OnGUI()
        {
            if (!ui) return;
            GUI.skin.font = chineseFont;
            GUI.skin.label.fontSize = 16; GUI.skin.button.fontSize = 15; GUI.skin.toggle.fontSize = 15; GUI.skin.textField.fontSize = 16;
            GUILayout.BeginArea(new Rect(14, 14, 335, Screen.height - 28), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("雨中冒险2 · 远方栖木");
            GUILayout.Label("手工地图 + 预设开关组 + 节点布置");
            GUILayout.Label("布局种子（独立于原版整局种子）");
            seedText = GUILayout.TextField(seedText);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("应用") && int.TryParse(seedText, out int seed)) { layout.seed = seed; layout.Apply(); }
            if (GUILayout.Button("下一个")) { layout.seed++; seedText = layout.seed.ToString(); layout.Apply(); }
            GUILayout.EndHorizontal();
            GUILayout.Label(layout.selection);
            GUILayout.Label("地面节点 " + layout.groundNodes.Length + " · 空中节点 " + layout.airNodes.Length);
            GUILayout.BeginHorizontal();
            string[] titles = { "桥梁", "下层门", "全景" };
            for (int i = 0; i < viewpoints.Length; i++) if (GUILayout.Button(titles[i]))
            { view.transform.SetPositionAndRotation(viewpoints[i].position, viewpoints[i].rotation); look = new Vector2(view.transform.eulerAngles.y, view.transform.eulerAngles.x); }
            GUILayout.EndHorizontal();
            GUILayout.Space(12);
            GUILayout.Label("原版骨骼动作 · 重建展示状态机");
            selected = GUILayout.SelectionGrid(selected, new[] { "甲虫", "蜥蜴", "小精灵" }, 3);
            var enemy = enemies[selected];
            if (GUILayout.Button("聚焦所选小怪")) Focus(enemy.transform.position, selected == 1 ? 9 : 7);
            GUILayout.Label("当前状态：" + enemy.StateLabel());
            GUILayout.BeginHorizontal();
            string[] commands = { "Spawn", "Idle", "Move", "Attack", "Bite", "Hurt", "Death", "Reset" };
            string[] labels = { "出场", "待机", "移动", "攻击", "撕咬", "受击", "死亡", "重置" };
            for (int i = 0; i < commands.Length; i++)
            { if (i == 4) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); } GUI.enabled = commands[i] != "Bite" || enemy.kind == "lemurian"; if (GUILayout.Button(labels[i])) enemy.Command(commands[i]); }
            GUI.enabled = true; GUILayout.EndHorizontal();
            enemy.autoDemo = GUILayout.Toggle(enemy.autoDemo, "自动轮播（每 6 秒切换）");
            GUILayout.Label("播放速度 " + speed.ToString("0.0") + " 倍");
            speed = GUILayout.HorizontalSlider(speed, .1f, 2); foreach (var e in enemies) e.animator.speed = speed;
            GUILayout.Space(10); GUILayout.Label("按住右键 + WASD 飞行，Q/E 升降\nShift 加速，Tab 隐藏面板");
            GUILayout.Label("范围：布局随机与动画演示。\n不含完整刷怪导演、伤害和原版特效。\n小精灵死亡隐藏模型，没有死亡骨骼片段。");
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }
    }
}

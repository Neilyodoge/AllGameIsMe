using UnityEngine;

namespace RiskOfRainStudy
{
    public sealed class RorEnemyDemo : MonoBehaviour
    {
        public string label, kind;
        public Animator animator;
        public Renderer[] bodies;
        public bool autoDemo;
        float elapsed;
        int step;
        bool dead;
        static readonly string[] Commands = { "Spawn", "Move", "Idle", "Attack", "Hurt", "Death", "Reset" };
        public void Command(string command)
        {
            dead = command == "Death";
            if (command == "Reset") { foreach (var r in bodies) r.enabled = true; animator.Rebind(); animator.Update(0); return; }
            foreach (var c in Commands) if (c != "Reset") animator.ResetTrigger(c);
            animator.ResetTrigger("Bite");
            if (command == "Death" && kind == "wisp") foreach (var r in bodies) r.enabled = false;
            else { foreach (var r in bodies) r.enabled = true; animator.SetTrigger(command); }
        }
        void Update()
        {
            if (!autoDemo) { elapsed = 0; return; }
            elapsed += Time.deltaTime;
            if (elapsed > 6) { elapsed = 0; Command(Commands[step++ % Commands.Length]); }
        }
        public string StateLabel()
        {
            if (dead) return "已死亡";
            var s = animator.GetCurrentAnimatorStateInfo(0);
            string[] ids = { "Spawn", "Idle", "Move", "Attack", "Charge", "Fire", "Hurt", "Death", "Bite" };
            string[] labels = { "出场", "待机", "移动", "顶撞", "蓄力", "发射", "受击", "死亡", "撕咬" };
            for (int i = 0; i < ids.Length; i++) if (s.IsName(ids[i])) return labels[i];
            return "切换中";
        }
    }
}

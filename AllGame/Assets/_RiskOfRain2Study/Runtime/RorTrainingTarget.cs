using UnityEngine;

namespace RiskOfRainStudy
{
    /// <summary>Stationary beetle using its original hurt/death/idle clips, with an automatic reset.</summary>
    public sealed class RorTrainingTarget : MonoBehaviour
    {
        public Animator animator;
        public Renderer[] bodies;
        public float maxHealth = 240, resetDelay = 2, flashDuration = .09f;
        public Vector3 aimOffset = new Vector3(0, 1, 0);
        public float Health { get; private set; }
        public float TotalDamage { get; private set; }
        public int Defeats { get; private set; }
        public bool Dead => Health <= 0;
        public Vector3 AimPoint => transform.TransformPoint(aimOffset);
        private float resetAt, flashUntil, nextHurt;
        private MaterialPropertyBlock block;
        private struct Number { public Vector3 position; public float damage, time; }
        private readonly Number[] numbers = new Number[16];
        private int numberIndex;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private void Awake() { block = new MaterialPropertyBlock(); ResetTarget(true); }
        public bool ApplyHit(float amount, Vector3 point)
        {
            if (Dead || amount <= 0) return false;
            float applied = Mathf.Min(amount, Health); Health -= applied; TotalDamage += applied;
            numbers[numberIndex++ % numbers.Length] = new Number { position = point, damage = applied, time = Time.time };
            flashUntil = Time.time + flashDuration;
            if (Dead) { Defeats++; resetAt = Time.time + resetDelay; animator.Play("Death", 0, 0); }
            else if (Time.time >= nextHurt) { animator.Play("Hurt", 0, 0); nextHurt = Time.time + .4f; }
            return true;
        }
        private void Update()
        {
            if (Dead && Time.time >= resetAt) ResetTarget(false);
            foreach (var body in bodies)
            {
                block.Clear();
                if (Time.time < flashUntil) block.SetColor(BaseColor, new Color(3, 2.4f, 1.4f));
                body.SetPropertyBlock(block);
            }
        }
        public void ResetTarget(bool clearStatistics)
        {
            Health = maxHealth; flashUntil = 0; nextHurt = 0; animator.Rebind(); animator.Play("Idle", 0, 0); animator.Update(0);
            if (clearStatistics) { TotalDamage = 0; Defeats = 0; for (int i = 0; i < numbers.Length; i++) numbers[i] = default; }
        }
        public void DrawHud(Camera view, float scale, GUIStyle label, GUIStyle number)
        {
            Vector3 screen = view.WorldToScreenPoint(AimPoint + Vector3.up * 1.5f);
            if (screen.z > 0)
            {
                float x = screen.x / scale, y = (Screen.height - screen.y) / scale;
                GUI.Box(new Rect(x - 110, y - 35, 220, 65), GUIContent.none);
                GUI.Label(new Rect(x - 105, y - 33, 210, 28), Dead ? "木桩已击倒 · 即将重置" : $"甲虫木桩   {Health:0}/{maxHealth:0}", label);
                GUI.color = new Color(.12f, .14f, .16f); GUI.DrawTexture(new Rect(x - 98, y + 3, 196, 9), Texture2D.whiteTexture);
                GUI.color = new Color(.72f, .84f, .3f); GUI.DrawTexture(new Rect(x - 98, y + 3, 196 * Health / maxHealth, 9), Texture2D.whiteTexture); GUI.color = Color.white;
            }
            for (int i = 0; i < numbers.Length; i++)
            {
                Number n = numbers[i]; float age = Time.time - n.time;
                if (n.damage <= 0 || age > .8f) continue;
                Vector3 p = view.WorldToScreenPoint(n.position + Vector3.up * (.6f + age * 1.5f)); if (p.z <= 0) continue;
                GUI.color = new Color(1, .88f, .38f, 1 - age / .8f);
                GUI.Label(new Rect(p.x / scale - 35 + (i % 3 - 1) * 16, (Screen.height - p.y) / scale - 22, 70, 40), n.damage.ToString("0"), number);
            }
            GUI.color = Color.white;
        }
    }
}

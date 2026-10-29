using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Telegraphed floor hazard used by the three campaign biomes.</summary>
    public sealed class RaidHazard : MonoBehaviour
    {
        private RaidRunController run;
        private Material material;
        private Color baseColor;
        private float radius;
        private float damage;
        private float nextPulseAt;

        public static RaidHazard Spawn(RaidRunController owner, Vector3 position,
            float areaRadius, float pulseDamage, Color color)
        {
            RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
            GameObject ring = RaidOriginalArt.GroundCircle("Raid Hazard",
                position + Vector3.up * 0.055f, areaRadius,
                catalog.TelegraphTexture,
                new Color(color.r, color.g, color.b, 0.55f));
            ring.name = "Raid Hazard";
            RaidHazard hazard = ring.AddComponent<RaidHazard>();
            hazard.run = owner;
            hazard.radius = areaRadius;
            hazard.damage = pulseDamage;
            hazard.baseColor = new Color(color.r, color.g, color.b, 0.55f);
            hazard.nextPulseAt = Time.time + 1.2f;
            hazard.material = ring.GetComponentInChildren<Renderer>().sharedMaterial;
            return hazard;
        }

        private void Update()
        {
            if (run == null || run.Phase != RaidRunController.RunPhase.Combat ||
                run.Player == null || !run.Player.IsAlive)
                return;
            if (run.Campaign != null && run.Campaign.Paused)
                return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            material.color = Color.Lerp(baseColor * 0.35f, baseColor, pulse);
            if (Time.time < nextPulseAt)
                return;
            nextPulseAt = Time.time + 1.2f;
            Vector3 player = run.Player.transform.position;
            if (Vector2.Distance(new Vector2(transform.position.x, transform.position.z),
                new Vector2(player.x, player.z)) <= radius + 0.4f)
                run.Player.TakeDamage(damage);
        }

        private void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}

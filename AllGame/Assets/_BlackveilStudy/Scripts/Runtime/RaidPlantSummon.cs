using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Beatrice's stationary man eater: seeks enemies and bites while combat lasts.</summary>
    public sealed class RaidPlantSummon : MonoBehaviour
    {
        private RaidRunController run;
        private RaidPlayer caster;
        private Material visualMaterial;
        private float expiresAt;
        private float nextAttackAt;

        public static RaidPlantSummon Spawn(RaidRunController owner, RaidPlayer source,
            Vector3 groundPosition)
        {
            GameObject root = new GameObject("Beatrice Man Eater");
            root.transform.position = groundPosition;
            RaidPlantSummon summon = root.AddComponent<RaidPlantSummon>();
            summon.run = owner;
            summon.caster = source;
            summon.expiresAt = Time.time + 14f;
            summon.nextAttackAt = Time.time;

            RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = catalog.BeatriceManeaterMesh;
            MeshRenderer renderer = visual.AddComponent<MeshRenderer>();
            RaidVisualCatalog.FitMesh(visual.transform,
                catalog.BeatriceManeaterMesh, true, 2.5f, 2.7f);
            visual.transform.localPosition += Vector3.up * 1.25f;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ??
                Shader.Find("Standard");
            summon.visualMaterial = new Material(shader);
            summon.visualMaterial.color = Color.white;
            summon.visualMaterial.SetTexture("_BaseMap", catalog.BeatriceManeaterTexture);
            renderer.sharedMaterial = summon.visualMaterial;
            return summon;
        }

        private void OnDestroy()
        {
            if (visualMaterial != null)
                Destroy(visualMaterial);
        }

        private void Update()
        {
            if (run == null || caster == null || !caster.IsAlive ||
                run.Phase != RaidRunController.RunPhase.Combat || Time.time >= expiresAt)
            {
                Destroy(gameObject);
                return;
            }
            if (run.Campaign != null && run.Campaign.Paused)
                return;
            TryAttack();
        }

        public bool TryAttack()
        {
            if (run == null || caster == null || !caster.IsAlive ||
                run.Phase != RaidRunController.RunPhase.Combat || Time.time < nextAttackAt)
                return false;
            RaidEnemy target = null;
            float closest = 5.5f;
            foreach (RaidEnemy enemy in RaidEnemy.Active)
            {
                if (enemy == null || !enemy.IsAlive)
                    continue;
                Vector3 delta = enemy.Center - transform.position;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance < closest)
                {
                    closest = distance;
                    target = enemy;
                }
            }
            if (target == null)
                return false;
            Vector3 direction = target.Center - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction.normalized);
            target.TakeDamage(caster.AttackDamage * caster.SkillPower * 1.35f,
                direction.normalized);
            nextAttackAt = Time.time + 1.15f;
            return true;
        }
    }
}

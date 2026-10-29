using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Beatrice's lotus blooms after a delay and grants nearby allies an armor plate.</summary>
    public sealed class RaidLotusFlower : MonoBehaviour
    {
        private RaidRunController run;
        private RaidPlayer caster;
        private Material visualMaterial;
        private float bloomAt;
        private float expiresAt;
        private bool bloomed;

        public static RaidLotusFlower Spawn(RaidRunController owner, RaidPlayer source,
            Vector3 groundPosition, float bloomDelay = 0.8f)
        {
            GameObject root = new GameObject("Beatrice Lotus Flower");
            root.transform.position = groundPosition;
            RaidLotusFlower flower = root.AddComponent<RaidLotusFlower>();
            flower.run = owner;
            flower.caster = source;
            flower.bloomAt = Time.time + Mathf.Max(0f, bloomDelay);
            flower.expiresAt = flower.bloomAt + 3f;

            RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = catalog.BeatriceLotusMesh;
            MeshRenderer renderer = visual.AddComponent<MeshRenderer>();
            RaidVisualCatalog.FitMesh(visual.transform,
                catalog.BeatriceLotusMesh, true, 1.2f, 2.2f);
            visual.transform.localPosition += Vector3.up * 0.6f;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ??
                Shader.Find("Standard");
            flower.visualMaterial = new Material(shader);
            flower.visualMaterial.color = Color.white;
            flower.visualMaterial.SetTexture("_BaseMap", catalog.BeatriceLotusTexture);
            renderer.sharedMaterial = flower.visualMaterial;
            return flower;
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
            TryBloom();
        }

        public bool TryBloom()
        {
            if (bloomed || run == null || caster == null ||
                run.Phase != RaidRunController.RunPhase.Combat || Time.time < bloomAt)
                return false;
            bloomed = true;
            if (visualMaterial != null)
                visualMaterial.color = new Color(0.62f, 1f, 0.83f);
            if (Vector2.Distance(new Vector2(caster.Center.x, caster.Center.z),
                new Vector2(transform.position.x, transform.position.z)) <= 3.3f)
                caster.ApplyArmorPlate(0.25f, 8f);
            return true;
        }
    }
}

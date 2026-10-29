using System.Collections.Generic;
using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Small straight projectile used by both sides in the raid slice.</summary>
    public sealed class RaidProjectile : MonoBehaviour
    {
        private static Material playerMaterial;
        private static Material enemyMaterial;

        private RaidRunController run;
        private Vector3 direction;
        private bool fromPlayer;
        private float damage;
        private float speed;
        private float expiresAt;
        private int remainingPierces;
        private readonly HashSet<int> hitEnemies = new HashSet<int>();

        public static RaidProjectile Spawn(RaidRunController owner, Vector3 position, Vector3 travelDirection,
            bool playerShot, float hitDamage, float travelSpeed = 17f)
        {
            RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
            GameObject ball = new GameObject(playerShot ? "Champion Projectile" : "Enemy Projectile");
            ball.name = playerShot ? "Blaze Bolt" : "Enemy Bolt";
            ball.transform.position = position;
            ball.transform.localScale = Vector3.one * (playerShot ? 0.034f : 0.24f);
            if (!playerShot)
                ball.transform.rotation = Quaternion.FromToRotation(Vector3.up,
                    travelDirection.normalized);
            ball.AddComponent<MeshFilter>().sharedMesh = playerShot ?
                catalog.CircleMesh : catalog.ArrowMesh;
            ball.AddComponent<MeshRenderer>().sharedMaterial = GetMaterial(playerShot);

            RaidProjectile projectile = ball.AddComponent<RaidProjectile>();
            projectile.run = owner;
            projectile.direction = travelDirection.normalized;
            projectile.fromPlayer = playerShot;
            projectile.damage = hitDamage;
            projectile.speed = travelSpeed;
            projectile.expiresAt = Time.time + 3f;
            projectile.remainingPierces = playerShot && owner != null && owner.Player != null ?
                owner.Player.PierceCount : 0;
            return projectile;
        }

        private static Material GetMaterial(bool playerShot)
        {
            Material result = playerShot ? playerMaterial : enemyMaterial;
            if (result != null)
                return result;
            RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
            result = RaidOriginalArt.Material(playerShot ? catalog.FireballTexture :
                catalog.ArrowTexture, playerShot ? new Color(1f, 0.55f, 0.16f) :
                Color.white, playerShot);
            if (playerShot)
                playerMaterial = result;
            else
                enemyMaterial = result;
            return result;
        }

        private void Update()
        {
            if (run != null && run.Campaign != null && run.Campaign.Paused)
                return;
            if (run == null || run.Phase != RaidRunController.RunPhase.Combat || Time.time >= expiresAt)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 start = transform.position;
            Vector3 end = start + direction * (speed * Time.deltaTime);
            if (fromPlayer)
            {
                if (ResolvePlayerHits(start, end))
                    return;
            }
            else if (run.Player != null && run.Player.IsAlive &&
                DistanceToSegment(run.Player.Center, start, end) <= 0.7f)
            {
                run.Player.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            transform.position = end;
            if (Mathf.Abs(end.x) > 16.5f || Mathf.Abs(end.z) > 16.5f)
                Destroy(gameObject);
        }

        private bool ResolvePlayerHits(Vector3 start, Vector3 end)
        {
            for (int index = RaidEnemy.Active.Count - 1; index >= 0; index--)
            {
                RaidEnemy enemy = RaidEnemy.Active[index];
                if (enemy == null || !enemy.IsAlive ||
                    hitEnemies.Contains(enemy.GetInstanceID()) ||
                    DistanceToSegment(enemy.Center, start, end) > enemy.HitRadius + 0.18f)
                    continue;
                hitEnemies.Add(enemy.GetInstanceID());
                enemy.TakeDamage(damage, direction);
                if (remainingPierces <= 0)
                {
                    Destroy(gameObject);
                    return true;
                }
                remainingPierces--;
            }
            return false;
        }

        private static float DistanceToSegment(Vector3 point, Vector3 start, Vector3 end)
        {
            Vector3 segment = end - start;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared < 0.0001f)
                return Vector3.Distance(point, start);
            float t = Mathf.Clamp01(Vector3.Dot(point - start, segment) / lengthSquared);
            return Vector3.Distance(point, start + t * segment);
        }
    }
}

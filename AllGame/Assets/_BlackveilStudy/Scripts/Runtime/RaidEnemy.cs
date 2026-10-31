using System.Collections.Generic;
using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Campaign enemies; selected kinds use original rig and NPC phase profiles.</summary>
    public sealed class RaidEnemy : MonoBehaviour
    {
        public enum Kind
        {
            Servant, CursedBook, Enforcer, Boss,
            SapMite, ShooterPlant, RatGhost, DrillBot, Sniper, HealerBook,
            BakerBot, QuincyBoss, WardenBoss
        }

        public static readonly List<RaidEnemy> Active = new List<RaidEnemy>();

        private RaidRunController run;
        private CharacterController motor;
        private Renderer visual;
        private Material visualMaterial;
        private Kind kind;
        private Color baseColor;
        private Vector3 knockback;
        private float health;
        private float maxHealth;
        private float moveSpeed;
        private float attackDamage;
        private float attackRange;
        private float attackInterval;
        private float nextAttackAt;
        private float windupEndsAt;
        private float flashEndsAt;
        private float rootedUntil;
        private int attackCount;
        private bool windingUp;
        private bool alive;
        private bool enraged;
        private RaidEnemyMotion sourceMotion;
        public RaidEnemyMotion SourceMotion => sourceMotion;
        public float SourceDamageMultiplier { get; private set; } = 1f;

        public bool IsAlive => alive;
        public bool IsEnraged => enraged;
        public float Health => health;
        public bool IsRooted => Time.time < rootedUntil;
        private bool IsBoss => kind == Kind.Boss || kind == Kind.QuincyBoss || kind == Kind.WardenBoss;
        public Vector3 Center => sourceMotion != null ? transform.TransformPoint(motor.center) :
            transform.position + Vector3.up * (IsBoss ? 0.25f : 0f);
        public Vector3 GroundPosition => transform.position + Vector3.up *
            (motor != null ? motor.center.y - motor.height * 0.5f : 0f);
        public float HitRadius => sourceMotion != null ? motor.radius : IsBoss ? 1.3f : 0.65f;
        public Kind EnemyKind => kind;

        public void ApplyRoot(float seconds)
        {
            rootedUntil = Mathf.Max(rootedUntil, Time.time + Mathf.Max(0f, seconds));
        }

        public bool IsBehindTarget(Vector3 attackerPosition)
        {
            Vector3 towardAttacker = attackerPosition - transform.position;
            towardAttacker.y = 0f;
            return towardAttacker.sqrMagnitude > 0.01f &&
                Vector3.Dot(transform.forward, towardAttacker.normalized) < -0.4f;
        }

        public static RaidEnemy Spawn(RaidRunController owner, Kind enemyKind,
            Vector3 groundPosition, float difficultyScale = 1f)
        {
            RaidEnemyMotionProfile original = RaidEnemyMotionProfile.Load(enemyKind);
            if (original != null) return SpawnOriginal(owner, original, groundPosition, difficultyScale);
            bool boss = enemyKind == Kind.Boss || enemyKind == Kind.QuincyBoss ||
                enemyKind == Kind.WardenBoss;
            float height = boss ? 3.1f : 2f;
            GameObject root = new GameObject(enemyKind.ToString());
            root.transform.position = groundPosition + Vector3.up * (height * 0.5f);
            CharacterController controller = root.AddComponent<CharacterController>();
            controller.center = Vector3.zero;
            controller.height = height;
            controller.radius = boss ? 1.05f : 0.55f;
            controller.stepOffset = 0.25f;

            RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
            Mesh originalMesh = catalog.EnemyMesh(enemyKind);
            if (originalMesh == null)
                throw new System.InvalidOperationException("Original enemy mesh is missing: " + enemyKind);
            GameObject body = new GameObject("Visual");
            body.name = "Visual";
            body.transform.SetParent(root.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = originalMesh;
            body.AddComponent<MeshRenderer>();

            RaidEnemy enemy = root.AddComponent<RaidEnemy>();
            enemy.run = owner;
            enemy.motor = controller;
            enemy.visual = body.GetComponent<Renderer>();
            enemy.Configure(enemyKind, difficultyScale);
            return enemy;
        }

        private static RaidEnemy SpawnOriginal(RaidRunController owner, RaidEnemyMotionProfile profile,
            Vector3 groundPosition, float difficultyScale)
        {
            var root = new GameObject(profile.displayName);
            root.transform.position = groundPosition;
            var controller = root.AddComponent<CharacterController>();
            controller.radius = profile.capsuleRadius; controller.height = profile.capsuleHeight;
            controller.center = profile.capsuleCenter; controller.stepOffset = 0.25f;
            var visualRoot = Instantiate(profile.visualPrefab, root.transform, false);
            var rig = visualRoot.GetComponent<RaidEnemyRig>();
            var enemy = root.AddComponent<RaidEnemy>();
            enemy.kind = profile.kind; enemy.run = owner; enemy.motor = controller;
            enemy.visual = rig.body; enemy.alive = true;
            enemy.maxHealth = profile.tuning.health * Mathf.Max(0.5f,difficultyScale); enemy.health = enemy.maxHealth;
            enemy.SourceDamageMultiplier = 1 + (Mathf.Max(0.5f,difficultyScale)-1)*0.55f;
            enemy.sourceMotion = root.AddComponent<RaidEnemyMotion>();
            enemy.sourceMotion.Initialize(enemy,owner,profile,rig);
            return enemy;
        }

        internal Vector3 ConsumeSourceKnockback(float deltaTime)
        {
            Vector3 value = knockback;
            knockback = Vector3.MoveTowards(knockback,Vector3.zero,18f*deltaTime);
            return value;
        }

        private void Configure(Kind enemyKind, float difficultyScale)
        {
            kind = enemyKind;
            switch (kind)
            {
                case Kind.CursedBook:
                    maxHealth = 22f; moveSpeed = 2.6f; attackDamage = 7f;
                    attackRange = 8f; attackInterval = 2.1f;
                    baseColor = new Color(0.46f, 0.19f, 0.76f);
                    break;
                case Kind.Enforcer:
                    maxHealth = 72f; moveSpeed = 2.65f; attackDamage = 15f;
                    attackRange = 2f; attackInterval = 1.75f;
                    baseColor = new Color(0.7f, 0.18f, 0.12f);
                    break;
                case Kind.Boss:
                    maxHealth = 260f; moveSpeed = 2.15f; attackDamage = 17f;
                    attackRange = 3.1f; attackInterval = 2.3f;
                    baseColor = new Color(0.64f, 0.12f, 0.18f);
                    break;
                case Kind.SapMite:
                    maxHealth = 19f; moveSpeed = 4.25f; attackDamage = 6f;
                    attackRange = 1.4f; attackInterval = 1.15f;
                    baseColor = new Color(0.51f, 0.75f, 0.18f);
                    break;
                case Kind.ShooterPlant:
                    maxHealth = 31f; moveSpeed = 1.9f; attackDamage = 9f;
                    attackRange = 8.5f; attackInterval = 2.15f;
                    baseColor = new Color(0.2f, 0.59f, 0.29f);
                    break;
                case Kind.RatGhost:
                    maxHealth = 33f; moveSpeed = 3.8f; attackDamage = 10f;
                    attackRange = 1.55f; attackInterval = 1.5f;
                    baseColor = new Color(0.62f, 0.66f, 0.75f);
                    break;
                case Kind.DrillBot:
                    maxHealth = 76f; moveSpeed = 2.55f; attackDamage = 14f;
                    attackRange = 1.9f; attackInterval = 1.8f;
                    baseColor = new Color(0.54f, 0.47f, 0.27f);
                    break;
                case Kind.Sniper:
                    maxHealth = 38f; moveSpeed = 2.2f; attackDamage = 14f;
                    attackRange = 10.5f; attackInterval = 2.7f;
                    baseColor = new Color(0.38f, 0.52f, 0.81f);
                    break;
                case Kind.HealerBook:
                    maxHealth = 42f; moveSpeed = 2.25f; attackDamage = 5f;
                    attackRange = 8f; attackInterval = 2.9f;
                    baseColor = new Color(0.55f, 0.41f, 0.82f);
                    break;
                case Kind.BakerBot:
                    maxHealth = 105f; moveSpeed = 2.7f; attackDamage = 17f;
                    attackRange = 2.2f; attackInterval = 1.9f;
                    baseColor = new Color(0.83f, 0.35f, 0.17f);
                    break;
                case Kind.QuincyBoss:
                    maxHealth = 390f; moveSpeed = 2.35f; attackDamage = 19f;
                    attackRange = 3.2f; attackInterval = 2.25f;
                    baseColor = new Color(0.28f, 0.62f, 0.14f);
                    break;
                case Kind.WardenBoss:
                    maxHealth = 460f; moveSpeed = 2.55f; attackDamage = 21f;
                    attackRange = 3.4f; attackInterval = 2.15f;
                    baseColor = new Color(0.43f, 0.29f, 0.67f);
                    break;
                default:
                    maxHealth = 32f; moveSpeed = 3.15f; attackDamage = 9f;
                    attackRange = 1.7f; attackInterval = 1.35f;
                    baseColor = new Color(0.54f, 0.5f, 0.39f);
                    break;
            }
            difficultyScale = Mathf.Max(0.5f, difficultyScale);
            maxHealth *= difficultyScale;
            attackDamage *= 1f + (difficultyScale - 1f) * 0.55f;
            health = maxHealth;
            alive = true;
            nextAttackAt = Time.time + 1f;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            visualMaterial = new Material(shader);
            visualMaterial.color = baseColor;
            visual.sharedMaterial = visualMaterial;
            RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
            Mesh mesh = catalog.EnemyMesh(kind);
            RaidVisualCatalog.FitMesh(visual.transform, mesh,
                catalog.EnemyNeedsZUp(kind), IsBoss ? 2.9f : 1.9f,
                IsBoss ? 3.2f : 2.3f);
            Texture2D texture = catalog.EnemyTexture(kind);
            if (texture != null)
            {
                visualMaterial.SetTexture("_BaseMap", texture);
                baseColor = Color.white;
                visualMaterial.color = baseColor;
            }
        }

        private void OnEnable()
        {
            if (!Active.Contains(this))
                Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void OnDestroy()
        {
            if (visualMaterial != null)
                Destroy(visualMaterial);
        }

        private void Update()
        {
            if (sourceMotion != null) { sourceMotion.Advance(Time.deltaTime); return; }
            if (!alive || run == null || run.Phase != RaidRunController.RunPhase.Combat ||
                run.Player == null || !run.Player.IsAlive)
                return;
            if (run.Campaign != null && run.Campaign.Paused)
                return;

            if (visualMaterial != null)
                visualMaterial.color = Time.time < flashEndsAt ?
                    new Color(1f, 0.32f, 0.28f) :
                    windingUp ? new Color(1f, 0.78f, 0.25f) : baseColor;

            Vector3 toPlayer = run.Player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 toward = distance > 0.01f ? toPlayer / distance : Vector3.forward;
            if (windingUp)
            {
                if (Time.time >= windupEndsAt)
                {
                    windingUp = false;
                    ResolveAttack(toward, distance);
                    nextAttackAt = Time.time + attackInterval;
                }
            }
            else if (distance <= attackRange && Time.time >= nextAttackAt)
            {
                windingUp = true;
                windupEndsAt = Time.time + (IsBoss ? 0.75f : 0.45f);
            }

            Vector3 movement = Vector3.zero;
            if (Time.time < rootedUntil)
                movement = Vector3.zero;
            else if (!windingUp && distance > attackRange * 0.85f)
                movement = toward * moveSpeed;
            else if ((kind == Kind.CursedBook || kind == Kind.ShooterPlant ||
                kind == Kind.Sniper || kind == Kind.HealerBook) && distance < 4.5f)
                movement = -toward * moveSpeed * 0.6f;
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * Time.deltaTime);
            motor.Move((movement + knockback + Vector3.down * 0.5f) * Time.deltaTime);
            if (toward.sqrMagnitude > 0.1f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(toward), 10f * Time.deltaTime);
        }

        private void ResolveAttack(Vector3 toward, float distance)
        {
            attackCount++;
            if (kind == Kind.CursedBook || kind == Kind.ShooterPlant || kind == Kind.Sniper)
            {
                RaidProjectile.Spawn(run, Center, toward, false, attackDamage,
                    kind == Kind.Sniper ? 15f : 9f);
            }
            else if (kind == Kind.HealerBook)
            {
                RaidEnemy weakest = null;
                float missing = 0f;
                foreach (RaidEnemy candidate in Active)
                {
                    if (candidate == null || candidate == this || !candidate.IsAlive)
                        continue;
                    float candidateMissing = candidate.maxHealth - candidate.health;
                    if (candidateMissing > missing &&
                        Vector3.Distance(candidate.Center, Center) < 7f)
                    {
                        missing = candidateMissing;
                        weakest = candidate;
                    }
                }
                if (weakest != null)
                    weakest.health = Mathf.Min(weakest.maxHealth, weakest.health + 18f);
                else
                    RaidProjectile.Spawn(run, Center, toward, false, attackDamage, 9f);
            }
            else if (IsBoss)
            {
                ResolveBossAttack(toward, distance);
            }
            else if (distance <= attackRange + 0.65f)
            {
                run.Player.TakeDamage(attackDamage);
            }
        }

        private void ResolveBossAttack(Vector3 toward, float distance)
        {
            if (kind == Kind.Boss)
            {
                if (attackCount % 3 == 0)
                    RaidHazard.Spawn(run, run.Player.GroundPosition, 2.2f,
                        attackDamage * 0.68f, new Color(0.95f, 0.27f, 0.1f));
                else if (attackCount % 2 == 0)
                    RadialVolley(10, 0.48f, 8f);
                else if (distance <= attackRange + 0.65f)
                    run.Player.TakeDamage(attackDamage);
            }
            else if (kind == Kind.QuincyBoss)
            {
                if (attackCount % 3 == 0)
                {
                    RaidHazard.Spawn(run, run.Player.GroundPosition, 2.35f,
                        attackDamage * 0.6f, new Color(0.38f, 0.83f, 0.15f));
                    for (int index = -1; index <= 1; index += 2)
                        run.SpawnCampaignEnemy(Kind.SapMite,
                            GroundPosition + Vector3.right * (index * 2.4f), 1f);
                }
                else if (attackCount % 2 == 0)
                    RadialVolley(10, 0.45f, 8f);
                else
                    FanVolley(toward, 3, 16f, 0.62f, 10f);
            }
            else if (kind == Kind.WardenBoss)
            {
                if (attackCount % 3 == 0)
                    FanVolley(toward, 7, 12f, 0.58f, 13f);
                else if (attackCount % 2 == 0)
                    RadialVolley(14, 0.42f, 9f);
                else if (distance <= attackRange + 0.65f)
                    run.Player.TakeDamage(attackDamage);
            }
        }

        private void RadialVolley(int count, float multiplier, float speed)
        {
            for (int shot = 0; shot < count; shot++)
            {
                float angle = shot * Mathf.PI * 2f / count +
                    (attackCount % 2 == 0 ? 0.18f : 0f);
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                RaidProjectile.Spawn(run, GroundPosition + Vector3.up,
                    direction, false, attackDamage * multiplier, speed);
            }
        }

        private void FanVolley(Vector3 forward, int count, float spreadDegrees,
            float multiplier, float speed)
        {
            for (int shot = 0; shot < count; shot++)
            {
                float angle = (shot - (count - 1) * 0.5f) * spreadDegrees;
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * forward;
                RaidProjectile.Spawn(run, GroundPosition + Vector3.up,
                    direction, false, attackDamage * multiplier, speed);
            }
        }

        public void TakeDamage(float amount, Vector3 pushDirection)
        {
            if (!alive || amount <= 0f)
                return;
            health = Mathf.Max(0f, health - amount);
            if (IsBoss && !enraged && health > 0f && health <= maxHealth * 0.5f)
            {
                enraged = true;
                moveSpeed *= 1.2f;
                attackInterval *= 0.75f;
                attackDamage *= 1.2f;
                baseColor = Color.Lerp(baseColor, new Color(1f, 0.26f, 0.2f), 0.4f);
            }
            flashEndsAt = Time.time + 0.13f;
            if (sourceMotion != null) sourceMotion.Hit();
            pushDirection.y = 0f;
            knockback += pushDirection.normalized * (IsBoss ? 1.5f : 5f);
            if (health <= 0f)
            {
                alive = false;
                if (run != null) run.EnemyDefeated(this);
                if (sourceMotion != null) sourceMotion.Die();
                else Destroy(gameObject);
            }
        }

        private void OnGUI()
        {
            if (!alive || kind == Kind.Servant || kind == Kind.SapMite || Camera.main == null)
                return;
            Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.5f);
            if (screen.z <= 0f)
                return;
            RaidVisualCatalog art = RaidOriginalArt.RequireCatalog();
            Rect background = new Rect(screen.x - 33f, Screen.height - screen.y, 66f, 17f);
            float fraction = Mathf.Clamp01(health / maxHealth);
            GUI.color = IsBoss ? new Color(1f, 0.43f, 0.39f) :
                new Color(0.83f, 0.61f, 1f);
            GUI.DrawTextureWithTexCoords(new Rect(background.x + 8f,
                background.y + 6f, 49f * fraction, 5f),
                art.EnemyHealthFillTexture, new Rect(0f, 0f, fraction, 1f));
            GUI.color = Color.white;
            GUI.DrawTexture(background, art.EnemyHealthFrameTexture);
        }
    }
}

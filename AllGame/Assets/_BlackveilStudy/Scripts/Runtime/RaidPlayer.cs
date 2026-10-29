using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Local controls shared by the combat prototype and six-champion campaign.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class RaidPlayer : MonoBehaviour
    {
        // Source: ten animation frames, two Fusion ticks per frame, 64 Hz simulation.
        private const float DashDuration = 20f / 64f;

        [SerializeField] private RaidRunController run;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private float movementTurnSpeed = 2000f;
        [SerializeField] private float abilityTurnSpeed = 3000f;
        [SerializeField] private float abilityGracePeriod = 3f;

        private CharacterController motor;
        private Material bodyMaterial;
        private Vector3 facing = Vector3.forward;
        private Vector3 dashDirection;
        private float health;
        private float maxHealth = 100f;
        private float attackDamage = 12f;
        private float moveSpeed = 9f;
        private float attackInterval = 0.58f;
        private float armor;
        private float armorPlateBonus;
        private float armorPlateUntil;
        private float criticalChance;
        private float leech;
        private float skillPower = 1f;
        private float ultimateCooldownFactor = 1f;
        private float abilityCooldownFactor = 1f;
        private int pierceCount;
        private float thornsFraction;
        private int reviveCharges;
        private int bountyGold;
        private int dashBurstStacks;
        private float nextBurstAt;
        private float nextShotAt;
        private float nextDashAt;
        private float dashEndsAt;
        private int dashCharges = 2;
        private bool dashChargePending;
        private float invulnerableUntil;
        private float nextSunStrikeAt;
        private float nextBlastWaveAt;
        private float nextUltimateAt;
        private float damageFlashUntil;
        private float aimGraceUntil;
        private int shotsRemaining;
        private RaidChampion champion = RaidChampion.Blaze;
        private bool usingOriginalTexture;

        public bool IsAlive => health > 0f;
        public Vector3 Center => transform.position;
        // This prototype's pivot is at the capsule center; source champions use a foot pivot.
        public Vector3 GroundPosition
        {
            get
            {
                if (motor == null) motor = GetComponent<CharacterController>();
                Vector3 foot = motor.center - Vector3.up * (motor.height * 0.5f);
                return transform.TransformPoint(foot);
            }
        }
        public float Health => health;
        public float MaxHealth => maxHealth;
        public float AttackDamage => attackDamage;
        public float MoveSpeed => moveSpeed;
        public float AttackInterval => attackInterval;
        public float Armor => armor;
        public float EffectiveArmor => Mathf.Min(0.75f,
            armor + (Time.time < armorPlateUntil ? armorPlateBonus : 0f));
        public float CriticalChance => criticalChance;
        public float Leech => leech;
        public float SkillPower => skillPower;
        public int PierceCount => pierceCount;
        public float ThornsFraction => thornsFraction;
        public int ReviveCharges => reviveCharges;
        public int BonusGoldOnKill => bountyGold;
        public int DashBurstStacks => dashBurstStacks;
        public RaidChampion Champion => champion;
        public int DashCharges => dashCharges;
        public float DashCooldown => dashCharges > 0 ? 0f : Mathf.Max(0f, nextDashAt - Time.time);
        public float SunStrikeCooldown => Mathf.Max(0f, nextSunStrikeAt - Time.time);
        public float BlastWaveCooldown => Mathf.Max(0f, nextBlastWaveAt - Time.time);
        public float UltimateCooldown => Mathf.Max(0f, nextUltimateAt - Time.time);

        public void SetReferences(RaidRunController owner, Renderer visual)
        {
            run = owner;
            bodyRenderer = visual;
        }

        private void Awake()
        {
            motor = GetComponent<CharacterController>();
            if (bodyRenderer != null)
            {
                bodyMaterial = new Material(bodyRenderer.sharedMaterial);
                bodyRenderer.material = bodyMaterial;
            }
        }

        private void OnDestroy()
        {
            if (bodyMaterial != null)
                Destroy(bodyMaterial);
        }

        public void ResetForRun()
        {
            if (motor == null)
                motor = GetComponent<CharacterController>();
            TeleportToStart();
            facing = Vector3.forward;
            maxHealth = champion == RaidChampion.Ironhorn ? 145f :
                champion == RaidChampion.Angelle ? 92f : 100f;
            health = maxHealth;
            attackDamage = champion == RaidChampion.Foxley ? 19f :
                champion == RaidChampion.Ironhorn ? 17f : 12f;
            // Source champion Movement components: Shameleon 54389; others 51983/52052/52746/54388/54444.
            moveSpeed = champion == RaidChampion.Shameleon ? 10f : 9f;
            attackInterval = champion == RaidChampion.Foxley ? 0.78f :
                champion == RaidChampion.Shameleon ? 0.44f : 0.58f;
            armor = champion == RaidChampion.Ironhorn ? 0.16f : 0f;
            armorPlateBonus = armorPlateUntil = 0f;
            criticalChance = champion == RaidChampion.Foxley ? 0.13f : 0.05f;
            leech = 0f;
            skillPower = 1f;
            ultimateCooldownFactor = 1f;
            abilityCooldownFactor = 1f;
            pierceCount = reviveCharges = bountyGold = dashBurstStacks = 0;
            thornsFraction = 0f;
            nextBurstAt = nextShotAt = nextDashAt = dashEndsAt = 0f;
            dashCharges = 2;
            dashChargePending = false;
            nextSunStrikeAt = nextBlastWaveAt = nextUltimateAt = invulnerableUntil = 0f;
            aimGraceUntil = 0f;
            shotsRemaining = 0;
            ApplyChampionVisual();
        }

        public void SelectChampion(RaidChampion value)
        {
            champion = value;
            ResetForRun();
        }

        public void TeleportToStart()
        {
            TeleportToSceneSpawn(Vector3.zero);
            transform.rotation = Quaternion.identity;
        }

        public void TeleportToSceneSpawn(Vector3 groundPosition)
        {
            if (motor == null)
                motor = GetComponent<CharacterController>();
            float pivotHeight = transform.position.y - GroundPosition.y;
            bool wasEnabled = motor.enabled;
            motor.enabled = false;
            transform.position = groundPosition + Vector3.up * pivotHeight;
            motor.enabled = wasEnabled;
        }

        private void Update()
        {
            if (run == null || !IsAlive)
                return;
            if (run.Campaign != null && run.Campaign.Paused)
                return;

            UpdateDashRecharge(Time.time);

            if (bodyMaterial != null)
                bodyMaterial.color = Time.time < damageFlashUntil ?
                    new Color(1f, 0.28f, 0.25f) :
                    Time.time < dashEndsAt ? new Color(0.3f, 0.9f, 1f) :
                    usingOriginalTexture ? Color.white : ChampionColor(champion);

            bool canMove = run.Phase == RaidRunController.RunPhase.Combat ||
                run.Phase == RaidRunController.RunPhase.Exit;
            if (!canMove)
                return;

            Vector3 movement = ReadMovement();
            Vector3 aim = AimDirection();
            bool performedAction = false;

            if (run.Phase == RaidRunController.RunPhase.Combat)
            {
                if ((Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.Space)) &&
                    dashCharges > 0 && !dashChargePending)
                {
                    dashDirection = movement.sqrMagnitude > 0.01f ? movement.normalized :
                        transform.forward;
                    dashEndsAt = Time.time + DashDuration;
                    dashChargePending = true;
                    shotsRemaining = 0;
                    invulnerableUntil = Mathf.Max(invulnerableUntil, dashEndsAt);
                    if (dashBurstStacks > 0)
                        DamageArea(Center, 2.2f, dashBurstStacks * 0.55f,
                            ChampionColor(champion));
                }

                if (!dashChargePending && Input.GetKeyDown(KeyCode.Q) && Time.time >= nextSunStrikeAt)
                {
                    SunStrike();
                    performedAction = true;
                }
                if (!dashChargePending && Input.GetKeyDown(KeyCode.E) && Time.time >= nextBlastWaveAt)
                {
                    BlastWave();
                    performedAction = true;
                }
                if (!dashChargePending && Input.GetKeyDown(KeyCode.R) && Time.time >= nextUltimateAt &&
                    run.Campaign != null)
                {
                    Ultimate();
                    performedAction = true;
                }
                if (!dashChargePending && (Input.GetMouseButton(0) || Input.GetKey(KeyCode.J)) &&
                    shotsRemaining == 0 && Time.time >= nextBurstAt)
                {
                    shotsRemaining = champion == RaidChampion.Blaze ||
                        champion == RaidChampion.Shameleon ||
                        champion == RaidChampion.Angelle ? 3 : 1;
                    nextShotAt = Time.time;
                    nextBurstAt = Time.time + attackInterval;
                }
                if (shotsRemaining > 0 && Time.time >= nextShotAt)
                {
                    FireShot();
                    performedAction = true;
                    shotsRemaining--;
                    nextShotAt = Time.time + 0.09f;
                }
            }
            else
            {
                shotsRemaining = 0;
            }

            bool dashing = Time.time < dashEndsAt;
            bool activeAttack = performedAction || shotsRemaining > 0;
            if (activeAttack) aimGraceUntil = Time.time + abilityGracePeriod;
            facing = RaidControlMath.Facing(transform.forward, movement, aim,
                Time.time < aimGraceUntil, dashing, dashDirection);
            float dashStep = dashing ? Mathf.Min(Time.deltaTime, dashEndsAt - Time.time) : 0f;
            Vector3 step = dashDirection * (30f * dashStep) +
                movement * (moveSpeed * (Time.deltaTime - dashStep));
            motor.Move(step + Vector3.down * (2f * Time.deltaTime));
            if (facing.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Euler(0f, RaidControlMath.TurnYaw(
                    transform.eulerAngles.y, facing,
                    activeAttack || dashing ? abilityTurnSpeed : movementTurnSpeed,
                    Time.deltaTime), 0f);
        }

        private void UpdateDashRecharge(float now)
        {
            // ChampionAbilityWithCooldown consumes a charge when leaving InAction.
            if (dashChargePending && now >= dashEndsAt)
            {
                dashChargePending = false;
                if (dashCharges == 2) nextDashAt = dashEndsAt + 4f;
                dashCharges--;
            }
            while (dashCharges < 2 && now >= nextDashAt)
            {
                dashCharges++;
                nextDashAt = dashCharges < 2 ? nextDashAt + 4f : 0f;
            }
        }

        private static Vector3 ReadMovement()
        {
            float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) -
                (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float z = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) -
                (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            return RaidControlMath.Movement(new Vector2(x, z));
        }

        private Vector3 AimPoint()
        {
            Camera camera = Camera.main;
            if (camera == null)
                return GroundPosition + facing * 5f;
            Ray ray = camera.ScreenPointToRay(Input.mousePosition);
            return RaidControlMath.TryGroundAim(ray, GroundPosition.y, out Vector3 point) ?
                point : GroundPosition + facing * 5f;
        }

        private Vector3 AimDirection()
        {
            Vector3 direction = AimPoint() - transform.position;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.01f ? direction.normalized : facing;
        }

        private void FireShot()
        {
            Vector3 direction = AimDirection();
            float damage = attackDamage * (Random.value < criticalChance ? 1.7f : 1f);
            if (champion == RaidChampion.Ironhorn)
            {
                for (int index = RaidEnemy.Active.Count - 1; index >= 0; index--)
                {
                    RaidEnemy enemy = RaidEnemy.Active[index];
                    if (enemy == null || !enemy.IsAlive)
                        continue;
                    Vector3 toEnemy = enemy.Center - Center;
                    toEnemy.y = 0f;
                    if (toEnemy.magnitude <= 2.3f + enemy.HitRadius &&
                        Vector3.Dot(direction, toEnemy.normalized) > 0.45f)
                        enemy.TakeDamage(damage * 1.35f, direction);
                }
                ShowArea(new Vector3(Center.x + direction.x, GroundPosition.y + 0.05f,
                    Center.z + direction.z), 1.1f, ChampionColor(champion));
                return;
            }
            if (champion == RaidChampion.Shameleon)
            {
                bool finisher = shotsRemaining == 1;
                MeleeArc(direction, finisher ? 2.55f : 2.05f,
                    damage * (finisher ? 1.45f : 0.85f), true);
                return;
            }
            if (champion == RaidChampion.Foxley)
            {
                RaidProjectile.Spawn(run, Center + direction * 0.7f, direction,
                    true, damage * 1.35f, 29f);
                return;
            }
            if (champion == RaidChampion.Angelle)
            {
                bool finisher = shotsRemaining == 1;
                int hits = MeleeArc(direction, finisher ? 2.85f : 2.15f,
                    damage * (finisher ? 1.4f : 0.8f), false);
                if (finisher && hits > 0)
                    Heal(3f * hits);
                return;
            }
            RaidProjectile.Spawn(run, Center + direction * 0.7f, direction,
                true, damage, champion == RaidChampion.Beatrice ? 17f : 21f);
        }

        private int MeleeArc(Vector3 direction, float reach, float damage,
            bool canBackstab)
        {
            int hits = 0;
            for (int index = RaidEnemy.Active.Count - 1; index >= 0; index--)
            {
                RaidEnemy enemy = RaidEnemy.Active[index];
                if (enemy == null || !enemy.IsAlive)
                    continue;
                Vector3 toEnemy = enemy.Center - Center;
                toEnemy.y = 0f;
                float distance = toEnemy.magnitude;
                if (distance > reach + enemy.HitRadius ||
                    distance > 0.01f && Vector3.Dot(direction, toEnemy / distance) < 0.36f)
                    continue;
                float hitDamage = canBackstab && enemy.IsBehindTarget(Center) ?
                    damage * 1.6f : damage;
                enemy.TakeDamage(hitDamage, direction);
                hits++;
            }
            ShowArea(new Vector3(Center.x + direction.x * reach * 0.55f,
                GroundPosition.y + 0.05f, Center.z + direction.z * reach * 0.55f),
                reach * 0.55f, ChampionColor(champion));
            return hits;
        }

        private void SunStrike()
        {
            nextSunStrikeAt = Time.time + 5.5f * abilityCooldownFactor;
            Vector3 target = ClampedAimPoint(champion == RaidChampion.Shameleon ? 6f : 9f);
            switch (champion)
            {
                case RaidChampion.Ironhorn:
                    invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.75f);
                    DamageArea(Center, 2.6f, 2f, ChampionColor(champion));
                    break;
                case RaidChampion.Shameleon:
                    TeleportTo(target);
                    invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.28f);
                    DamageArea(Center, 2.1f, 2.1f, ChampionColor(champion));
                    break;
                case RaidChampion.Beatrice:
                    DamageArea(target, 2.4f, 1.65f, ChampionColor(champion), 3f);
                    break;
                case RaidChampion.Foxley:
                    DamageArea(target, 1.8f, 3.5f, ChampionColor(champion));
                    break;
                case RaidChampion.Angelle:
                    Heal(28f);
                    DamageArea(Center, 2.7f, 1.35f, ChampionColor(champion));
                    break;
                default:
                    DamageArea(target, 2.6f, 2.4f, ChampionColor(champion));
                    break;
            }
        }

        private Vector3 ClampedAimPoint(float range)
        {
            return RaidControlMath.TargetWithinRange(GroundPosition, AimPoint(), range);
        }

        private void DamageArea(Vector3 target, float radius, float multiplier,
            Color color, float rootSeconds = 0f)
        {
            for (int index = RaidEnemy.Active.Count - 1; index >= 0; index--)
            {
                RaidEnemy enemy = RaidEnemy.Active[index];
                if (enemy != null && enemy.IsAlive &&
                    Vector2.Distance(new Vector2(enemy.Center.x, enemy.Center.z),
                        new Vector2(target.x, target.z)) <= radius + enemy.HitRadius)
                {
                    enemy.TakeDamage(attackDamage * multiplier * skillPower,
                        (enemy.Center - target).normalized);
                    if (rootSeconds > 0f)
                        enemy.ApplyRoot(rootSeconds);
                }
            }
            ShowArea(new Vector3(target.x, GroundPosition.y + 0.08f, target.z), radius, color);
        }

        private void BlastWave()
        {
            nextBlastWaveAt = Time.time + 7.5f * abilityCooldownFactor;
            switch (champion)
            {
                case RaidChampion.Ironhorn:
                    invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 1.2f);
                    DamageArea(Center, 3f, 1.3f, ChampionColor(champion));
                    break;
                case RaidChampion.Shameleon:
                    DamageArea(ClampedAimPoint(7f), 2.9f, 1.8f, ChampionColor(champion));
                    break;
                case RaidChampion.Beatrice:
                    RaidLotusFlower.Spawn(run, this, ClampedAimPoint(8f));
                    break;
                case RaidChampion.Foxley:
                    FanVolley(7, 1.1f);
                    break;
                case RaidChampion.Angelle:
                    Heal(15f);
                    invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.65f);
                    DamageArea(Center, 3.3f, 1.5f, ChampionColor(champion));
                    break;
                default:
                    DamageArea(Center, 3.8f, 1.6f, new Color(0.28f, 0.76f, 1f));
                    break;
            }
        }

        private void Ultimate()
        {
            nextUltimateAt = Time.time + 28f * ultimateCooldownFactor;
            if (champion == RaidChampion.Beatrice)
            {
                RaidPlantSummon.Spawn(run, this, ClampedAimPoint(9f));
                invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.35f);
                return;
            }
            DamageArea(Center, 6f, champion == RaidChampion.Ironhorn ? 3.5f : 4.3f,
                ChampionColor(champion));
            if (champion == RaidChampion.Angelle)
                Heal(32f);
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.8f);
        }

        private void RadialVolley(int count, float multiplier)
        {
            for (int shot = 0; shot < count; shot++)
            {
                float angle = shot * Mathf.PI * 2f / count;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                RaidProjectile.Spawn(run, Center + direction * 0.7f, direction,
                    true, attackDamage * multiplier * skillPower, 19f);
            }
        }

        private void FanVolley(int count, float multiplier)
        {
            Vector3 direction = AimDirection();
            for (int shot = 0; shot < count; shot++)
            {
                float angle = (shot - (count - 1) * 0.5f) * 9f;
                Vector3 spread = Quaternion.Euler(0f, angle, 0f) * direction;
                RaidProjectile.Spawn(run, Center + spread * 0.7f, spread,
                    true, attackDamage * multiplier * skillPower, 24f);
            }
        }

        private void TeleportTo(Vector3 target)
        {
            TeleportToSceneSpawn(target);
        }

        private void ApplyChampionVisual()
        {
            RaidVisualCatalog catalog = RaidVisualCatalog.Instance;
            if (catalog == null || bodyRenderer == null)
                throw new System.InvalidOperationException("Original champion visual is not available");
            Mesh mesh = catalog.ChampionMesh(champion);
            if (mesh == null)
                throw new System.InvalidOperationException("Original champion mesh is missing: " + champion);
            RaidVisualCatalog.FitMesh(bodyRenderer.transform, mesh, true, 1.9f, 2.4f);
            Texture2D texture = catalog.ChampionTexture(champion);
            if (texture == null)
                throw new System.InvalidOperationException("Original champion texture is missing: " + champion);
            usingOriginalTexture = texture != null;
            if (bodyMaterial != null)
                bodyMaterial.SetTexture("_BaseMap", texture);
        }

        public static Color ChampionColor(RaidChampion value)
        {
            switch (value)
            {
                case RaidChampion.Ironhorn: return new Color(0.72f, 0.36f, 0.18f);
                case RaidChampion.Shameleon: return new Color(0.22f, 0.77f, 0.48f);
                case RaidChampion.Beatrice: return new Color(0.65f, 0.48f, 0.9f);
                case RaidChampion.Foxley: return new Color(0.94f, 0.72f, 0.27f);
                case RaidChampion.Angelle: return new Color(0.87f, 0.91f, 0.98f);
                default: return new Color(1f, 0.46f, 0.1f);
            }
        }

        private static void ShowArea(Vector3 position, float radius, Color color)
        {
            RaidVisualCatalog catalog = RaidOriginalArt.RequireCatalog();
            GameObject effect = RaidOriginalArt.GroundCircle("Skill Impact",
                position + Vector3.up * 0.05f, radius,
                catalog.PortalTexture, new Color(color.r, color.g, color.b, 0.65f));
            Material material = effect.GetComponentInChildren<Renderer>().sharedMaterial;
            Destroy(effect, 0.32f);
            Destroy(material, 0.33f);
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive || run == null || run.Phase != RaidRunController.RunPhase.Combat ||
                Time.time < invulnerableUntil)
                return;
            float damageTaken = Mathf.Max(0f, amount) * (1f - EffectiveArmor);
            health = Mathf.Max(0f, health - damageTaken);
            damageFlashUntil = Time.time + 0.14f;
            invulnerableUntil = Time.time + 0.45f;
            if (!IsAlive)
            {
                if (reviveCharges > 0)
                {
                    reviveCharges--;
                    health = Mathf.Max(1f, maxHealth * 0.3f);
                    invulnerableUntil = Time.time + 1.8f;
                    return;
                }
                run.PlayerDefeated();
                return;
            }
            if (thornsFraction > 0f)
            {
                for (int index = RaidEnemy.Active.Count - 1; index >= 0; index--)
                {
                    RaidEnemy enemy = RaidEnemy.Active[index];
                    if (enemy != null && enemy.IsAlive &&
                        Vector2.Distance(new Vector2(enemy.Center.x, enemy.Center.z),
                            new Vector2(Center.x, Center.z)) < 3f + enemy.HitRadius)
                        enemy.TakeDamage(damageTaken * thornsFraction,
                            (enemy.Center - Center).normalized);
                }
            }
        }

        public void Heal(float amount)
        {
            if (IsAlive)
                health = Mathf.Min(maxHealth, health + Mathf.Max(0f, amount));
        }

        public void ApplyArmorPlate(float bonus, float duration)
        {
            if (!IsAlive) return;
            armorPlateBonus = Mathf.Max(armorPlateBonus, Mathf.Max(0f, bonus));
            armorPlateUntil = Mathf.Max(armorPlateUntil,
                Time.time + Mathf.Max(0f, duration));
        }

        public void OnEnemyKill()
        {
            if (leech > 0f)
                Heal(maxHealth * leech);
        }

        public void ApplyMetaBonuses(int vitalityRank, int powerRank)
        {
            maxHealth += Mathf.Max(0, vitalityRank) * 8f;
            health = maxHealth;
            attackDamage += Mathf.Max(0, powerRank) * 1.5f;
        }

        public void ApplyCampaignReward(RaidRewardKind reward)
        {
            switch (reward)
            {
                case RaidRewardKind.Vitality:
                    maxHealth += 25f;
                    Heal(35f);
                    break;
                case RaidRewardKind.Power:
                    attackDamage += 4f;
                    break;
                case RaidRewardKind.Tempo:
                    moveSpeed += 0.55f;
                    attackInterval = Mathf.Max(0.28f, attackInterval - 0.07f);
                    break;
                case RaidRewardKind.Armor:
                    armor = Mathf.Min(0.55f, armor + 0.09f);
                    break;
                case RaidRewardKind.Critical:
                    criticalChance = Mathf.Min(0.65f, criticalChance + 0.08f);
                    break;
                case RaidRewardKind.Skill:
                    skillPower += 0.22f;
                    break;
                case RaidRewardKind.Leech:
                    leech = Mathf.Min(0.14f, leech + 0.025f);
                    break;
                case RaidRewardKind.MaxEnergy:
                    ultimateCooldownFactor = Mathf.Max(0.5f, ultimateCooldownFactor - 0.12f);
                    break;
                case RaidRewardKind.Cooldown:
                    abilityCooldownFactor = Mathf.Max(0.55f,
                        abilityCooldownFactor - 0.12f);
                    break;
                case RaidRewardKind.Piercing:
                    pierceCount = Mathf.Min(2, pierceCount + 1);
                    break;
                case RaidRewardKind.Thorns:
                    thornsFraction = Mathf.Min(1f, thornsFraction + 0.3f);
                    break;
                case RaidRewardKind.SecondWind:
                    reviveCharges = 1;
                    break;
                case RaidRewardKind.Bounty:
                    bountyGold = Mathf.Min(12, bountyGold + 3);
                    break;
                case RaidRewardKind.DashBurst:
                    dashBurstStacks = Mathf.Min(3, dashBurstStacks + 1);
                    break;
            }
        }

        public bool CanBenefitFromReward(RaidRewardKind reward)
        {
            switch (reward)
            {
                case RaidRewardKind.Armor: return armor < 0.55f;
                case RaidRewardKind.Critical: return criticalChance < 0.65f;
                case RaidRewardKind.Leech: return leech < 0.14f;
                case RaidRewardKind.MaxEnergy: return ultimateCooldownFactor > 0.5f;
                case RaidRewardKind.Cooldown: return abilityCooldownFactor > 0.55f;
                case RaidRewardKind.Piercing:
                    return champion != RaidChampion.Ironhorn &&
                        champion != RaidChampion.Shameleon &&
                        champion != RaidChampion.Angelle && pierceCount < 2;
                case RaidRewardKind.Thorns: return thornsFraction < 1f;
                case RaidRewardKind.SecondWind: return reviveCharges == 0;
                case RaidRewardKind.Bounty: return bountyGold < 12;
                case RaidRewardKind.DashBurst: return dashBurstStacks < 3;
                default: return true;
            }
        }

        public void WriteCheckpoint(RaidCampaignCheckpoint checkpoint)
        {
            checkpoint.champion = (int)champion;
            checkpoint.health = health;
            checkpoint.maxHealth = maxHealth;
            checkpoint.attackDamage = attackDamage;
            checkpoint.moveSpeed = moveSpeed;
            checkpoint.attackInterval = attackInterval;
            checkpoint.armor = armor;
            checkpoint.criticalChance = criticalChance;
            checkpoint.leech = leech;
            checkpoint.skillPower = skillPower;
            checkpoint.ultimateCooldownFactor = ultimateCooldownFactor;
            checkpoint.abilityCooldownFactor = abilityCooldownFactor;
            checkpoint.pierceCount = pierceCount;
            checkpoint.thornsFraction = thornsFraction;
            checkpoint.reviveCharges = reviveCharges;
            checkpoint.bountyGold = bountyGold;
            checkpoint.dashBurstStacks = dashBurstStacks;
        }

        public void RestoreCheckpoint(RaidCampaignCheckpoint checkpoint)
        {
            champion = (RaidChampion)Mathf.Clamp(checkpoint.champion, 0, 5);
            ResetForRun();
            maxHealth = Mathf.Max(1f, checkpoint.maxHealth);
            health = Mathf.Clamp(checkpoint.health, 1f, maxHealth);
            attackDamage = Mathf.Max(1f, checkpoint.attackDamage);
            moveSpeed = Mathf.Max(2f, checkpoint.moveSpeed);
            attackInterval = Mathf.Clamp(checkpoint.attackInterval, 0.28f, 1.2f);
            armor = Mathf.Clamp(checkpoint.armor, 0f, 0.55f);
            criticalChance = Mathf.Clamp(checkpoint.criticalChance, 0f, 0.65f);
            leech = Mathf.Clamp(checkpoint.leech, 0f, 0.14f);
            skillPower = Mathf.Max(1f, checkpoint.skillPower);
            ultimateCooldownFactor = checkpoint.ultimateCooldownFactor <= 0f ? 1f :
                Mathf.Clamp(checkpoint.ultimateCooldownFactor, 0.5f, 1f);
            abilityCooldownFactor = checkpoint.abilityCooldownFactor <= 0f ? 1f :
                Mathf.Clamp(checkpoint.abilityCooldownFactor, 0.55f, 1f);
            pierceCount = Mathf.Clamp(checkpoint.pierceCount, 0, 2);
            thornsFraction = Mathf.Clamp(checkpoint.thornsFraction, 0f, 1f);
            reviveCharges = Mathf.Clamp(checkpoint.reviveCharges, 0, 1);
            bountyGold = Mathf.Clamp(checkpoint.bountyGold, 0, 12);
            dashBurstStacks = Mathf.Clamp(checkpoint.dashBurstStacks, 0, 3);
        }

        public void ApplyReward(int choice)
        {
            switch (choice)
            {
                case 0:
                    maxHealth += 30f;
                    health = Mathf.Min(maxHealth, health + 40f);
                    break;
                case 1:
                    attackDamage += 5f;
                    break;
                case 2:
                    moveSpeed += 0.8f;
                    attackInterval = Mathf.Max(0.34f, attackInterval - 0.1f);
                    break;
            }
        }
    }
}

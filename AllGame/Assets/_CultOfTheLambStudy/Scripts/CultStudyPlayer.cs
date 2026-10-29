using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

namespace CultOfTheLambStudy
{
    public sealed class CultStudyPlayer : MonoBehaviour
    {
        public bool home;
        public CultStudyBoss boss;
        public CultStudyHome homeLogic;
        public int maxHearts = 4;
        public float runSpeed = 5.5f;
        public float dodgeSpeed = 12f;
        public float dodgeDuration = 0.3f;
        public float dodgeDelay = 0.3f;

        public int Hearts { get; private set; }
        public bool Defeated => Hearts <= 0;

        private SkeletonAnimation skeleton;
        private Rigidbody2D body;
        private Vector2 input, facing = Vector2.down, dodgeDirection;
        private float dodgeEnd, nextDodge, nextAttack, invulnerableUntil, attackLock;
        private int combo;
        private string currentAnimation;

        private void Awake()
        {
            Hearts = maxHearts;
            skeleton = GetComponentInChildren<SkeletonAnimation>();
            body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var hitbox = gameObject.AddComponent<CircleCollider2D>();
            hitbox.radius = 0.28f;
            hitbox.offset = new Vector2(0, 0.25f);
            Play("idle", true);
        }

        private void Update()
        {
            if (Defeated) return;
            input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1);
            if (input.sqrMagnitude > 0.09f && Time.time >= dodgeEnd)
                facing = input.normalized;
            if (Input.GetKeyDown(KeyCode.Space) && Time.time >= nextDodge)
            {
                dodgeDirection = input.sqrMagnitude > 0.09f ? input.normalized : facing;
                dodgeEnd = Time.time + dodgeDuration;
                nextDodge = dodgeEnd + dodgeDelay;
                invulnerableUntil = dodgeEnd;
                Play(FacingAnimation("roll"), false);
            }
            if (!home && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J)) &&
                Time.time >= nextAttack && Time.time >= dodgeEnd)
                StartCoroutine(Attack());
            if (home && Input.GetKeyDown(KeyCode.E) && Time.time >= attackLock && homeLogic != null)
                homeLogic.Interact(this);
            if (Time.time >= dodgeEnd && Time.time >= attackLock)
            {
                string target = input.sqrMagnitude > 0.09f ? FacingAnimation("run") :
                                facing.y > 0.45f ? "idle-up" : "idle";
                Play(target, true);
            }
        }

        private void FixedUpdate()
        {
            if (Defeated) return;
            Vector2 direction = Time.time < dodgeEnd ? dodgeDirection : input;
            float speed = Time.time < dodgeEnd ? dodgeSpeed :
                          Time.time < attackLock ? 0 : runSpeed;
            body.MovePosition(body.position + direction * speed * Time.fixedDeltaTime);
        }

        private IEnumerator Attack()
        {
            combo = (combo % 3) + 1;
            string name = "attack-combo" + combo;
            float duration = 0.37f;
            attackLock = Time.time + duration;
            nextAttack = Time.time + duration * 0.8f;
            Play(name, false);
            yield return new WaitForSeconds(0.16f);
            if (boss != null && !boss.Defeated)
            {
                Vector2 toBoss = boss.transform.position - transform.position;
                if (toBoss.magnitude <= 1.75f && Vector2.Dot(facing, toBoss.normalized) > -0.15f)
                    boss.ReceiveHit(1);
            }
        }

        public void PlayAction(string animation, float lockSeconds)
        {
            attackLock = Time.time + lockSeconds;
            Play(animation, false);
        }

        public void ReceiveHit(int damage)
        {
            if (Defeated || Time.time < invulnerableUntil) return;
            Hearts = Mathf.Max(0, Hearts - damage);
            invulnerableUntil = Time.time + 0.7f;
            attackLock = Time.time + 0.28f;
            Play(Defeated ? "die" : "hurt", false);
        }

        private string FacingAnimation(string root)
        {
            if (facing.y > 0.5f) return root + "-up";
            if (facing.y < -0.5f) return root + "-down";
            return root == "run" ? "run-horizontal" : root;
        }

        private void Play(string animation, bool loop)
        {
            if (skeleton == null || (currentAnimation == animation && loop)) return;
            var data = skeleton.skeletonDataAsset.GetSkeletonData(false);
            if (data.FindAnimation(animation) == null) animation = "idle";
            if (data.FindAnimation(animation) == null) return;
            skeleton.AnimationState.SetAnimation(0, animation, loop);
            currentAnimation = animation;
        }
    }

    /// <summary>Three phase worm boss with source animation names and health thresholds.</summary>
}

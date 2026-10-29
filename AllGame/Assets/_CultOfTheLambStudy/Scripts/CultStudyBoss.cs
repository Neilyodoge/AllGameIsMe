using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

namespace CultOfTheLambStudy
{
    public sealed class CultStudyBoss : MonoBehaviour
    {
        public CultStudyPlayer player;
        public int maxHealth = 30;
        public float phaseTwoThreshold = 0.6f;
        public float phaseThreeThreshold = 0.3f;
        public int Health { get; private set; }
        public int Phase => Health > maxHealth * phaseTwoThreshold ? 1 :
                            Health > maxHealth * phaseThreeThreshold ? 2 : 3;
        public bool Defeated => Health <= 0;

        private SkeletonAnimation skeleton;
        private float nextVulnerable;
        private Vector3 origin;

        private void Awake()
        {
            Health = maxHealth;
            origin = transform.position;
            skeleton = GetComponentInChildren<SkeletonAnimation>();
            var hitbox = gameObject.AddComponent<CircleCollider2D>();
            hitbox.radius = 0.85f;
            hitbox.isTrigger = true;
            Play("idle", true);
        }

        private void Start() => StartCoroutine(Behaviour());

        public void ReceiveHit(int damage)
        {
            if (Defeated || Time.time < nextVulnerable) return;
            Health = Mathf.Max(0, Health - damage);
            nextVulnerable = Time.time + 0.18f;
            if (Defeated)
            {
                StopAllCoroutines();
                Play("die", false);
                return;
            }
            Play("hurt", false);
        }

        private IEnumerator Behaviour()
        {
            Play("intro", false);
            yield return new WaitForSeconds(2f);
            int step = 0;
            while (!Defeated)
            {
                int phase = Phase;
                if (phase == 1 || step % 3 == 0)
                    yield return TunnelMove();
                if (phase == 3 && step % 2 == 0)
                    yield return HeadSmash();
                else if (phase >= 2 && step % 2 == 0)
                    yield return JumpDive();
                else
                    yield return TrunkStrike();
                step++;
                yield return new WaitForSeconds(phase == 1 ? 1.1f : 0.65f);
            }
        }

        private IEnumerator TunnelMove()
        {
            Play("move-out", false);
            yield return new WaitForSeconds(0.4f);
            if (player != null && !player.Defeated)
            {
                Vector3 destination = player.transform.position;
                destination.z = origin.z;
                transform.position = Vector3.MoveTowards(origin, destination, 3f);
            }
            Play("move-in", false);
            yield return new WaitForSeconds(0.4f);
        }

        private IEnumerator TrunkStrike()
        {
            Play("trunk-strike", false);
            yield return new WaitForSeconds(0.65f);
            HitPlayer(1.5f);
            yield return new WaitForSeconds(0.35f);
            Play("idle", true);
        }

        private IEnumerator JumpDive()
        {
            Play("jump", false);
            yield return new WaitForSeconds(0.65f);
            Play("dive", false);
            yield return new WaitForSeconds(0.32f);
            HitPlayer(1.7f);
            yield return new WaitForSeconds(0.6f);
            Play("idle", true);
        }

        private IEnumerator HeadSmash()
        {
            yield return new WaitForSeconds(2f); // source anticipation field
            Play("head-smash", false);
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(i == 0 ? 0.5f : 0.6f);
                HitPlayer(2f);
            }
            Play("idle", true);
        }

        private void HitPlayer(float range)
        {
            if (player != null && !player.Defeated &&
                Vector2.Distance(transform.position, player.transform.position) <= range)
                player.ReceiveHit(1);
        }

        private void Play(string animation, bool loop)
        {
            if (skeleton == null) return;
            var data = skeleton.skeletonDataAsset.GetSkeletonData(false);
            if (data.FindAnimation(animation) == null) return;
            skeleton.AnimationState.SetAnimation(0, animation, loop);
        }
    }
}

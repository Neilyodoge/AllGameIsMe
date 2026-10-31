using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Original fixed-origin expanding orbit: r = r0 + speed*t, angle = angle0 + angularSpeed*t.</summary>
    public sealed class RaidEnemyOrbit : MonoBehaviour
    {
        RaidRunController run;
        RaidEnemyMotionProfile.Tuning data;
        Vector3 origin;
        float age, angle, damageMultiplier;
        ParticleSystem[] particles;
        bool wasPaused, touchingPlayer;
        bool[] resumeParticle;

        public static Vector3 Evaluate(Vector3 origin,float angle,float degrees,float radius,float speed,float time)
        {
            float a=angle+degrees*Mathf.Deg2Rad*time;
            return origin+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(radius+speed*time);
        }

        public static void Spawn(RaidRunController owner,Vector3 ground,Vector3 forward,RaidEnemyMotionProfile profile,float multiplier)
        {
            var prefab=Resources.Load<GameObject>("BlackveilEnemies/诅咒魔书·旋转弹幕");
            if (prefab==null) throw new System.InvalidOperationException("缺少诅咒魔书原版弹幕 prefab");
            var d=profile.tuning;
            float start=Mathf.Atan2(forward.z,forward.x)+d.orbitOrientation*Mathf.Deg2Rad;
            for (int i=0;i<d.projectileCount;i++)
            {
                var go=Instantiate(prefab);
                var shot=go.AddComponent<RaidEnemyOrbit>(); shot.run=owner;shot.data=d;
                shot.origin=ground+Vector3.up*d.orbitHeight;shot.angle=start+i*Mathf.PI*2/d.projectileCount;
                shot.damageMultiplier=multiplier;
                go.transform.position=Evaluate(shot.origin,shot.angle,d.orbitDegrees,d.orbitRadius,d.orbitSpeed,0);
                shot.particles=go.GetComponentsInChildren<ParticleSystem>();
                shot.resumeParticle=new bool[shot.particles.Length];
                foreach(var ps in shot.particles) if(ps.main.playOnAwake && !ps.isPlaying)ps.Play(false);
            }
        }

        void Update()
        {
            bool paused=run!=null && run.Campaign!=null && run.Campaign.Paused;
            if (paused!=wasPaused)
            {
                for(int i=0;i<particles.Length;i++)
                {
                    if(paused) { resumeParticle[i]=particles[i].isPlaying; if(resumeParticle[i])particles[i].Pause(false); }
                    else if(resumeParticle[i])particles[i].Play(false);
                }
                wasPaused=paused;
            }
            if(paused)return;
            if(run==null || run.Phase!=RaidRunController.RunPhase.Combat || age>=data.activeTime) { Destroy(gameObject);return; }
            Vector3 before=transform.position; age+=Time.deltaTime;
            Vector3 next=Evaluate(origin,angle,data.orbitDegrees,data.orbitRadius,data.orbitSpeed,age);
            Vector3 delta=next-before;
            bool contact=false;
            foreach (RaycastHit hit in Physics.SphereCastAll(before,data.projectileRadius,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
            {
                if(hit.collider.GetComponentInParent<RaidEnemy>()!=null)continue;
                var player=hit.collider.GetComponentInParent<RaidPlayer>();
                if(player!=null)
                {
                    contact=true;
                    if(!touchingPlayer)player.TakeDamage(data.damage*damageMultiplier);
                }
                else { Destroy(gameObject);return; }
            }
            touchingPlayer=contact;
            transform.position=next;
            if(delta.sqrMagnitude>0.00001f)transform.rotation=Quaternion.LookRotation(delta);
        }
    }
}

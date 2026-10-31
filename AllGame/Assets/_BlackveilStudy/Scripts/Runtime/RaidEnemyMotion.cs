using UnityEngine;
using UnityEngine.AI;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Offline adapter for the three original NPC phase machines, stepped at Fusion's 64 Hz.</summary>
    public sealed class RaidEnemyMotion : MonoBehaviour
    {
        public enum MotionState { PreSpawn, Spawn, Idle, Chase, Windup, Strike, Active, Recovery, Reposition, Dead }
        public const float Tick = 1f / 64f;
        public MotionState State { get; private set; }
        public int AttackStarts { get; private set; }
        public int HitChecks { get; private set; }
        public RaidEnemyMotionProfile Profile { get; private set; }
        public RaidEnemyRig Rig { get; private set; }
        RaidEnemy enemy;
        RaidRunController run;
        CharacterController motor;
        RaidEnemyMotionProfile.Tuning data;
        float accumulator, cooldown, phaseElapsed, verticalSpeed, moveProgress, nextDamage, stuckTime;
        int ticksLeft, strikeIndex;
        bool spinStopped, hitParameter;
        Vector3 spinDirection, destination;
        NavMeshPath path;
        readonly Collider[] hits = new Collider[32];
        float pathRefresh;
        int pathCorner;

        public bool IsWindingUp => State == MotionState.Windup;
        bool CombatRunning => run != null && run.Phase == RaidRunController.RunPhase.Combat &&
            run.Player != null && run.Player.IsAlive && (run.Campaign == null || !run.Campaign.Paused);

        public void Initialize(RaidEnemy actor, RaidRunController owner, RaidEnemyMotionProfile profile, RaidEnemyRig rig)
        {
            enemy=actor; run=owner; Profile=profile; data=profile.tuning; Rig=rig;
            motor=GetComponent<CharacterController>();
            path=new NavMeshPath();
            hitParameter=System.Array.Exists(Rig.animator.parameters,p=>p.name=="OnHit");
            cooldown=data.startCooldown ? data.cooldown : 0;
            SetState(MotionState.PreSpawn,data.preSpawnTime);
        }

        public void Advance(float deltaTime)
        {
            bool advance=State==MotionState.Dead ? run == null || run.Campaign == null || !run.Campaign.Paused : CombatRunning;
            Rig.animator.speed=advance ? 1 : 0;
            if (!advance) return;
            accumulator+=Mathf.Min(deltaTime,0.25f);
            while (accumulator>=Tick) { accumulator-=Tick; SimulateTick(); }
        }

        void SetState(MotionState state,float duration=0)
        {
            State=state; ticksLeft=Mathf.Max(1,Mathf.CeilToInt(duration/Tick)); phaseElapsed=0;
        }

        void SimulateTick()
        {
            cooldown=Mathf.Max(0,cooldown-Tick); phaseElapsed+=Tick; ticksLeft--;
            if (State==MotionState.Dead)
            {
                if (ticksLeft<=0) Destroy(gameObject);
                return;
            }
            Vector3 toTarget=run.Player.GroundPosition-enemy.GroundPosition; toTarget.y=0;
            Vector3 toward=toTarget.sqrMagnitude>0.0001f ? toTarget.normalized : transform.forward;
            float distance=Mathf.Max(0,toTarget.magnitude-motor.radius-PlayerRadius());
            Vector3 velocity=Vector3.zero;
            switch (State)
            {
                case MotionState.PreSpawn:
                    if (ticksLeft<=0) { Rig.animator.SetTrigger("Spawn"); SetState(MotionState.Spawn,data.spawnTime); }
                    break;
                case MotionState.Spawn:
                    if (ticksLeft<=0) SetState(MotionState.Idle,data.idleTime);
                    break;
                case MotionState.Idle:
                    if (ticksLeft<=0) SetState(MotionState.Chase);
                    break;
                case MotionState.Chase:
                    Face(toward,distance<=data.range ? data.prepareTurn : data.moveTurn);
                    if (distance<=data.range && cooldown<=0 && Vector3.Angle(transform.forward,toward)<=data.angle && ClearSight(run.Player.Center))
                        BeginAttack();
                    else if (distance>data.range*0.9f) velocity=Navigate(run.Player.GroundPosition)*data.speed;
                    break;
                case MotionState.Windup:
                    if (enemy.EnemyKind==RaidEnemy.Kind.SapMite) Face(toward,data.aimSpeed);
                    if (ticksLeft<=0)
                    {
                        if (enemy.EnemyKind==RaidEnemy.Kind.SapMite)
                        {
                            Rig.animator.SetBool("BasicAttack",false);
                            SetState(MotionState.Strike,data.strikes[strikeIndex].attackTime);
                        }
                        else
                        {
                            SetState(MotionState.Active,data.activeTime); nextDamage=0; spinStopped=false; spinDirection=toward;
                            if (enemy.EnemyKind==RaidEnemy.Kind.CursedBook)
                            {
                                Rig.animator.SetBool("Special",false);
                                RaidEnemyOrbit.Spawn(run,enemy.GroundPosition,transform.forward,Profile,enemy.SourceDamageMultiplier);
                            }
                        }
                    }
                    break;
                case MotionState.Strike:
                    var strike=data.strikes[strikeIndex];
                    if (strike.lungeDuration>0 && phaseElapsed<=strike.lungeDuration) velocity=transform.forward*(strike.lungeDistance/strike.lungeDuration);
                    if (ticksLeft<=0)
                    {
                        DamageVolume(strike.damageMultiplier,strike.angle);
                        strikeIndex++;
                        if (strikeIndex<data.strikes.Length) SetState(MotionState.Windup,data.strikes[strikeIndex].windup);
                        else SetState(MotionState.Recovery,data.recovery);
                    }
                    break;
                case MotionState.Active:
                    if (enemy.EnemyKind==RaidEnemy.Kind.Servant)
                    {
                        if (distance<=data.stopDistance) spinStopped=true;
                        else if (distance>data.stopDistance+data.resumeDistance) spinStopped=false;
                        spinDirection=Vector3.RotateTowards(spinDirection,toward,data.homingDegrees*Mathf.Deg2Rad*Tick,0);
                        if (!spinStopped) velocity=spinDirection*(data.speed*data.spinSpeedMultiplier);
                        if (phaseElapsed>=nextDamage)
                        { DamageVolume(1,360); nextDamage=phaseElapsed+data.damageInterval; }
                    }
                    if (ticksLeft<=0)
                    {
                        if (enemy.EnemyKind==RaidEnemy.Kind.Servant) Rig.animator.SetBool("Spin",false);
                        SetState(MotionState.Recovery,data.recovery);
                    }
                    break;
                case MotionState.Recovery:
                    if (ticksLeft<=0)
                    {
                        cooldown=data.cooldown;
                        destination=ChooseReposition(-toward); pathRefresh=0; stuckTime=0;
                        SetState(MotionState.Reposition);
                    }
                    break;
                case MotionState.Reposition:
                    Vector3 away=destination-enemy.GroundPosition; away.y=0;
                    if (away.magnitude<0.25f || stuckTime>0.65f || phaseElapsed>4)
                        SetState(MotionState.Idle,data.idleTime);
                    else { velocity=Navigate(destination)*data.speed; Face(velocity,data.moveTurn); }
                    break;
            }
            if (enemy.IsRooted) velocity=Vector3.zero;
            // Motion intent is blocked by the room's original colliders; never teleport to a target.
            Vector3 before=transform.position;
            verticalSpeed=motor.isGrounded ? -2f : Mathf.Max(-25f,verticalSpeed-9.81f*Tick);
            if (motor.enabled) motor.Move((velocity+enemy.ConsumeSourceKnockback(Tick)+Vector3.up*verticalSpeed)*Tick);
            Vector3 actual=transform.position-before; actual.y=0;
            if (velocity.sqrMagnitude>1 && actual.magnitude<Tick*0.05f) stuckTime+=Tick; else stuckTime=0;
            bool locomotion=State==MotionState.Chase || State==MotionState.Reposition;
            moveProgress=Mathf.Clamp01(actual.magnitude/(Mathf.Max(0.001f,data.speed)*Tick));
            Rig.animator.SetFloat("Movement",locomotion ? moveProgress : 0,data.animDampTime,Tick);
        }

        void BeginAttack()
        {
            AttackStarts++; strikeIndex=0;
            string parameter=enemy.EnemyKind==RaidEnemy.Kind.SapMite ? "BasicAttack" : enemy.EnemyKind==RaidEnemy.Kind.Servant ? "Spin" : "Special";
            Rig.animator.SetBool(parameter,true);
            SetState(MotionState.Windup,enemy.EnemyKind==RaidEnemy.Kind.SapMite ? data.strikes[0].windup : data.windup);
        }

        void Face(Vector3 direction,float speed)
        {
            direction.y=0;
            if (direction.sqrMagnitude>0.0001f && speed>0)
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),speed*Tick);
        }

        Vector3 Navigate(Vector3 target)
        {
            pathRefresh-=Tick;
            if (pathRefresh<=0)
            {
                pathRefresh=0.35f; pathCorner=1; path.ClearCorners();
                if (NavMesh.SamplePosition(enemy.GroundPosition,out var start,1,NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(target,out var end,1,NavMesh.AllAreas))
                    NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path);
            }
            var corners=path.corners;
            if (corners.Length>1)
            {
                while (pathCorner<corners.Length-1 && Vector3.Distance(enemy.GroundPosition,corners[pathCorner])<0.4f) pathCorner++;
                target=corners[Mathf.Min(pathCorner,corners.Length-1)];
            }
            Vector3 direction=target-enemy.GroundPosition; direction.y=0;
            return direction.sqrMagnitude<0.001f ? Vector3.zero : direction.normalized;
        }

        Vector3 ChooseReposition(Vector3 away)
        {
            for (int i=0;i<10;i++)
            {
                Vector3 direction=Quaternion.Euler(0,Random.Range(-80f,80f),0)*away;
                Vector3 target=enemy.GroundPosition+direction*data.repositionDistance;
                if (NavMesh.SamplePosition(target,out var nav,0.5f,NavMesh.AllAreas)) return nav.position;
                if (ClearSight(target+Vector3.up*1.5f) && Physics.Raycast(target+Vector3.up*2,Vector3.down,3,~0,QueryTriggerInteraction.Ignore)) return target;
            }
            return enemy.GroundPosition;
        }

        bool ClearSight(Vector3 target)
        {
            Vector3 from=enemy.GroundPosition+Vector3.up*1.5f;
            foreach (RaycastHit hit in Physics.RaycastAll(from,target-from,Vector3.Distance(from,target),~0,QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(transform) && hit.collider.GetComponentInParent<RaidEnemy>()==null &&
                    hit.collider.GetComponentInParent<RaidPlayer>()==null) return false;
            return true;
        }

        float PlayerRadius() { var cc=run.Player.GetComponent<CharacterController>(); return cc!=null ? cc.radius : 0.5f; }

        void DamageVolume(float multiplier,float angle)
        {
            HitChecks++;
            if (data.hitNode<0 || run.Player==null || !run.Player.IsAlive) return;
            Transform volume=Rig.nodes[data.hitNode]; Vector3 scale=volume.localScale;
            int count=data.hitBox ? Physics.OverlapBoxNonAlloc(volume.position,scale*0.5f,hits,volume.rotation,~0,QueryTriggerInteraction.Ignore) :
                Physics.OverlapSphereNonAlloc(volume.position,scale.x*0.5f,hits,~0,QueryTriggerInteraction.Ignore);
            for (int i=0;i<count;i++)
            {
                if (hits[i].GetComponentInParent<RaidPlayer>()!=run.Player) continue;
                Vector3 delta=run.Player.GroundPosition-volume.position; delta.y=0;
                float allowance=Mathf.Atan2(PlayerRadius(),Mathf.Max(0.001f,delta.magnitude))*Mathf.Rad2Deg;
                if (angle>0 && angle<360 && Vector3.Angle(transform.forward,delta)>angle*0.5f+allowance) continue;
                if (ClearSight(run.Player.Center)) run.Player.TakeDamage(data.damage*multiplier*enemy.SourceDamageMultiplier);
                break;
            }
        }

        public void Hit()
        {
            if (hitParameter && State!=MotionState.Dead) Rig.animator.SetTrigger("OnHit");
        }

        public void Die()
        {
            Rig.animator.SetBool("Dead",true);
            motor.enabled=false;
            SetState(MotionState.Dead,data.deathTime);
        }
    }
}

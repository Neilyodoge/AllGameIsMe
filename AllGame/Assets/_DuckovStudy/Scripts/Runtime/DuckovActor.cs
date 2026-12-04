using System;
using UnityEngine;
using UnityEngine.AI;

namespace DuckovStudy
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class DuckovActor : MonoBehaviour
    {
        public DuckovCombatWorld world;
        public bool player;
        public bool meleeOnly;
        public string displayName = "鸭鸭";
        public Transform visual;
        public Animator animator;
        public Transform weaponSocket;
        public Renderer[] bodyRenderers;
        public DuckovWeaponDefinition[] weapons;
        public GameObject hitEffect;
        public GameObject deathEffect;
        public GameObject meleeGraphic;
        public float maxHealth = 40;
        public float walkSpeed = 4, runSpeed = 6, walkAcceleration = 50, runAcceleration = 70;
        public float turnSpeed = 200, aimTurnSpeed = 1200;
        public float dashSpeed = 10, dashTime = .5f, dashCooldown = .5f, dashCost = 10;
        public AnimationCurve dashCurve;
        public float staminaMax = 100, staminaDrain = 7, staminaRecover = 20, staminaDelay = 1.5f;
        public float sightDistance = 16, sightAngle = 100, reactionTime = .6f, shootDelay = .5f;
        public Vector2 burstTime = new Vector2(.45f,.9f), burstPause = new Vector2(1,1.5f);
        public float damageMultiplier = 1, patrolRadius = 4, forgetTime = 8;
        public float meleeRange = 1.5f, meleeDamage = 12, meleeCooldown = 1.1f;
        public float meleeDuration = .5f, meleeDamageTime = .12f;
        public float activationDistance = 28;
        public bool automaticAI = true;

        public float Health { get; private set; }
        public float Stamina { get; private set; }
        public bool Dead => Health <= 0;
        public bool Reloading => reloadRemaining > 0;
        public bool Dashing => dashRemaining > 0;
        public int Ammo => magazines != null && magazines.Length > 0 ? magazines[weaponIndex] : 0;
        public int Reserve => reserves != null && reserves.Length > 0 ? reserves[weaponIndex] : 0;
        public int ShotsFired { get; private set; }
        public int HitsTaken { get; private set; }
        public float ReloadProgress => Reloading && Weapon ? 1-reloadRemaining/Weapon.reloadTime : 0;
        public DuckovWeaponDefinition Weapon => weapons != null && weapons.Length > 0 ? weapons[weaponIndex] : null;
        public Vector3 AimPoint { get; private set; }
        public Vector3 Velocity => controller ? controller.velocity : Vector3.zero;
        public string State { get; private set; } = "待机";

        private CharacterController controller;
        private Vector3 velocity, dashDirection, home, patrolPoint;
        private Quaternion initialVisualRotation;
        private float verticalSpeed, dashRemaining, nextDash, lastStaminaUse, reloadRemaining, nextShot, scatterValue;
        private float hurtValue, deathTime, aiTimer, nextPath, lastSeen, meleeTimer, nextMelee;
        private bool meleeApplied, aiEngaged, aiBurst, looted;
        private int weaponIndex;
        private int[] magazines, reserves;
        private GameObject[] gunObjects;
        private Transform[] muzzles;
        private ParticleSystem[][] shellEffects;
        private NavMeshPath navPath;
        private int corner;
        private MaterialPropertyBlock block;
        private readonly RaycastHit[] rayHits = new RaycastHit[32];
        private static readonly int SpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int XHash = Animator.StringToHash("MoveDirX");
        private static readonly int YHash = Animator.StringToHash("MoveDirY");

        private void Awake()
        {
            controller=GetComponent<CharacterController>();block=new MaterialPropertyBlock();navPath=new NavMeshPath();
            Health=maxHealth;Stamina=staminaMax;home=transform.position;patrolPoint=home;
            initialVisualRotation=visual.localRotation;
            int count=weapons?.Length??0;magazines=new int[count];reserves=new int[count];gunObjects=new GameObject[count];muzzles=new Transform[count];shellEffects=new ParticleSystem[count][];
            for(int i=0;i<count;i++)
            {
                magazines[i]=weapons[i].capacity;reserves[i]=weapons[i].initialReserve;
                gunObjects[i]=Instantiate(weapons[i].graphic,weaponSocket);gunObjects[i].transform.localPosition=Vector3.zero;gunObjects[i].transform.localRotation=Quaternion.identity;
                shellEffects[i]=gunObjects[i].GetComponentsInChildren<ParticleSystem>(true);
                foreach(var ps in shellEffects[i]) {ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.playOnAwake=false;var emission=ps.emission;emission.rateOverTime=0;emission.rateOverDistance=0;}
                foreach(Transform t in gunObjects[i].GetComponentsInChildren<Transform>(true)) if(t.name=="Muzzle") {muzzles[i]=t;break;}
                gunObjects[i].SetActive(!meleeOnly && i==0);
            }
            if(meleeOnly && meleeGraphic) {var g=Instantiate(meleeGraphic,weaponSocket);g.transform.localPosition=Vector3.zero;g.transform.localRotation=Quaternion.identity;}
            scatterValue=Weapon?Weapon.scatter:0;
        }

        private void Update()
        {
            float dt=Time.deltaTime;
            if(Dead)
            {
                State="已倒下";deathTime+=dt;
                visual.localRotation=Quaternion.Slerp(initialVisualRotation,initialVisualRotation*Quaternion.Euler(0,0,80),Mathf.Clamp01(deathTime*3));
                return;
            }
            if(world && world.Finished) {Animate(Vector3.zero,false,false);return;}
            if(reloadRemaining>0)
            {
                reloadRemaining-=dt;
                if(reloadRemaining<=0) {int count=Mathf.Min(Weapon.capacity-Ammo,Reserve);magazines[weaponIndex]+=count;reserves[weaponIndex]-=count;}
            }
            if(Time.time-lastStaminaUse>staminaDelay)Stamina=Mathf.Min(staminaMax,Stamina+staminaRecover*dt);
            hurtValue=Mathf.MoveTowards(hurtValue,0,dt*8);
            foreach(Renderer r in bodyRenderers) {r.GetPropertyBlock(block);block.SetFloat("_HurtValue",hurtValue);r.SetPropertyBlock(block);}
            if(Weapon)scatterValue=Mathf.MoveTowards(scatterValue,Weapon.scatter,Weapon.scatterRecover*dt);
            Vector3 move=Vector3.zero;bool sprint=false,ads=false,fire=false;
            if(player && world && !world.ExternalControl)
            {
                Camera camera=world.viewCamera;
                Vector3 forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
                Vector3 right=Vector3.ProjectOnPlane(camera.transform.right,Vector3.up).normalized;
                move=Vector3.ClampMagnitude(forward*Input.GetAxisRaw("Vertical")+right*Input.GetAxisRaw("Horizontal"),1);
                ads=Input.GetMouseButton(1);sprint=Input.GetKey(KeyCode.LeftShift)&&!ads&&Stamina>1;
                Ray ray=camera.ScreenPointToRay(Input.mousePosition);
                Plane plane=new Plane(Vector3.up,transform.position+Vector3.up*.75f);
                if(plane.Raycast(ray,out float distance))AimPoint=ray.GetPoint(distance);
                if(Input.GetKeyDown(KeyCode.Space))TryDash(move);
                if(Input.GetKeyDown(KeyCode.R))TryReload();
                if(Input.GetKeyDown(KeyCode.Alpha1))SwitchWeapon(0);
                if(Input.GetKeyDown(KeyCode.Alpha2))SwitchWeapon(1);
                fire=Weapon && (Weapon.automatic?Input.GetMouseButton(0):Input.GetMouseButtonDown(0));
                if(Input.GetKeyDown(KeyCode.E))world.Interact();
            }
            else if(!player && automaticAI && world && world.player && !world.player.Dead)AI(ref move,ref fire,dt);
            if(player && world && world.ExternalControl) {move=world.TestMove;AimPoint=world.TestAim;ads=world.TestAds;sprint=world.TestSprint;fire=world.TestFire;}
            StepMove(move,sprint,ads,dt);
            if(fire)TryFire(AimPoint,ads);
            TickMelee(dt);
            State=Dashing?"翻滚":Reloading?"换弹":meleeTimer>0?"近战攻击":move.sqrMagnitude>.01f?(sprint?"奔跑":"移动"):aiEngaged?"警戒":"待机";
            Animate(move,sprint,ads);
        }

        private void StepMove(Vector3 move,bool sprint,bool ads,float dt)
        {
            float speed=(sprint?runSpeed:walkSpeed)*(Weapon&&!meleeOnly?Weapon.moveMultiplier:1);
            if(ads&&Weapon)speed*=Weapon.adsMoveMultiplier;
            if(sprint&&move.sqrMagnitude>.01f) {Stamina=Mathf.Max(0,Stamina-staminaDrain*dt);lastStaminaUse=Time.time;}
            if(Dashing)
            {
                float progress=1-dashRemaining/dashTime;dashRemaining=Mathf.Max(0,dashRemaining-dt);
                velocity=dashDirection*dashSpeed*(dashCurve!=null?dashCurve.Evaluate(progress):1);
            }
            else velocity=Vector3.MoveTowards(velocity,move*speed,(sprint?runAcceleration:walkAcceleration)*dt);
            if(controller.isGrounded&&verticalSpeed<0)verticalSpeed=-2;else verticalSpeed-=20*dt;
            controller.Move((velocity+Vector3.up*verticalSpeed)*dt);
            Vector3 look=Dashing?dashDirection:(sprint?move:AimPoint-transform.position);look.y=0;
            if(look.sqrMagnitude>.04f)visual.rotation=Quaternion.RotateTowards(visual.rotation,Quaternion.LookRotation(look),(sprint?turnSpeed:aimTurnSpeed)*dt);
        }

        private void Animate(Vector3 move,bool sprint,bool ads)
        {
            if(!animator)return;
            Vector3 local=visual.InverseTransformDirection(controller?controller.velocity:move);local.y=0;
            animator.SetFloat(SpeedHash,Mathf.Clamp01(local.magnitude/Mathf.Max(.01f,walkSpeed)),.08f,Time.deltaTime);
            Vector3 direction=local.sqrMagnitude>.001f?local.normalized:Vector3.forward;
            animator.SetFloat(XHash,direction.x,.08f,Time.deltaTime);animator.SetFloat(YHash,direction.z,.08f,Time.deltaTime);
            animator.SetBool("Dashing",Dashing);animator.SetBool("GunReady",!meleeOnly&&!Reloading&&Ammo>0&&!sprint);
            animator.SetLayerWeight(1,Dashing||meleeOnly||meleeTimer>0?0:1);
            animator.SetFloat("Gait",sprint?1.5f:1);
        }

        public bool TryDash(Vector3 direction)
        {
            if(Dead||Dashing||Time.time<nextDash||Stamina<dashCost)return false;
            Stamina-=dashCost;lastStaminaUse=Time.time;dashRemaining=dashTime;nextDash=Time.time+dashTime+dashCooldown;
            dashDirection=direction.sqrMagnitude>.001f?direction.normalized:visual.forward;reloadRemaining=0;return true;
        }

        public bool TryReload()
        {
            if(Dead||Dashing||Reloading||!Weapon||Ammo>=Weapon.capacity||Reserve<=0)return false;
            reloadRemaining=Weapon.reloadTime;return true;
        }

        public void SwitchWeapon(int index)
        {
            if(Dead||Dashing||index<0||index>=weapons.Length||index==weaponIndex)return;
            reloadRemaining=0;gunObjects[weaponIndex].SetActive(false);weaponIndex=index;gunObjects[index].SetActive(true);scatterValue=Weapon.scatter;
        }

        public bool TryFire(Vector3 target,bool ads=false)
        {
            if(meleeOnly) {TryMelee();return false;}
            if(Dead||Dashing||Reloading||!Weapon||Time.time<nextShot)return false;
            if(Ammo<=0) {if(!player)TryReload();return false;}
            Vector3 origin=muzzles[weaponIndex]?muzzles[weaponIndex].position:transform.position+Vector3.up*.75f;
            Vector3 direction=target-origin;direction.y=0;if(direction.sqrMagnitude<.001f)direction=visual.forward;direction.Normalize();
            // Original spread is scalar * ScatterFactor in degrees; ADS uses its own factor.
            float cone=ads?Weapon.adsScatter*Weapon.adsScatterFactor:scatterValue*Weapon.scatterFactor;
            direction=Quaternion.AngleAxis(UnityEngine.Random.Range(-cone,cone)*.5f,Vector3.up)*direction;
            if(!player)direction=Quaternion.AngleAxis(UnityEngine.Random.Range(-2f,2f),Vector3.up)*direction;
            nextShot=Time.time+1/Mathf.Max(.1f,Weapon.shotsPerSecond);magazines[weaponIndex]--;ShotsFired++;
            scatterValue=Mathf.Min(Weapon.maxScatter,scatterValue+Weapon.scatterGrow);
            world.SpawnBullet(this,origin,direction,Weapon);
            foreach(var ps in shellEffects[weaponIndex])ps.Emit(1);
            if(Weapon.muzzleEffect)world.SpawnEffect(Weapon.muzzleEffect,origin,Quaternion.LookRotation(direction),1.5f);
            world.NotifyShot(this);return true;
        }

        private void TryMelee()
        {
            if(Dead||Dashing||Time.time<nextMelee||meleeTimer>0)return;
            nextMelee=Time.time+meleeCooldown;meleeTimer=meleeDuration;meleeApplied=false;
            animator.SetTrigger("Attack");
        }

        private void TickMelee(float dt)
        {
            if(meleeTimer<=0)return;meleeTimer-=dt;
            if(!meleeApplied&&meleeDuration-meleeTimer>=meleeDamageTime)
            {
                meleeApplied=true;var target=world.player;
                if(target&&!target.Dead&&Vector3.Distance(transform.position,target.transform.position)<meleeRange&&HasLineOfSight(target))target.TakeDamage(meleeDamage*damageMultiplier,this,target.transform.position+Vector3.up*.7f);
            }
        }

        private void AI(ref Vector3 move,ref bool fire,float dt)
        {
            var target=world.player;float distance=Vector3.Distance(transform.position,target.transform.position);
            if(distance>activationDistance&&!aiEngaged)return;
            Vector3 towards=target.transform.position-transform.position;bool sees=distance<sightDistance&&HasLineOfSight(target)&&(aiEngaged||Vector3.Angle(visual.forward,towards)<sightAngle*.5f||distance<3);
            if(sees)
            {
                lastSeen=Time.time;AimPoint=target.transform.position+Vector3.up*.75f;
                if(!aiEngaged){aiEngaged=true;aiTimer=reactionTime+shootDelay;aiBurst=false;}
            }
            if(aiEngaged&&Time.time-lastSeen>forgetTime)aiEngaged=false;
            if(aiEngaged)
            {
                if(distance>(meleeOnly?meleeRange*.85f:Mathf.Min(Weapon.range*.6f,10))||!sees)move=PathDirection(target.transform.position);
                else
                {
                    aiTimer-=dt;
                    if(meleeOnly)fire=true;
                    else if(aiTimer<=0){aiBurst=!aiBurst;aiTimer=aiBurst?UnityEngine.Random.Range(burstTime.x,burstTime.y):UnityEngine.Random.Range(burstPause.x,burstPause.y);}
                    if(!meleeOnly)fire=aiBurst;
                    if(!meleeOnly&&Ammo<=0)TryReload();
                }
            }
            else
            {
                if((patrolPoint-transform.position).sqrMagnitude<1)
                {
                    aiTimer-=dt;if(aiTimer>0)return;aiTimer=UnityEngine.Random.Range(1,3);
                    Vector2 r=UnityEngine.Random.insideUnitCircle*patrolRadius;
                    if(NavMesh.SamplePosition(home+new Vector3(r.x,0,r.y),out NavMeshHit h,3,NavMesh.AllAreas))patrolPoint=h.position;
                }
                move=PathDirection(patrolPoint);AimPoint=transform.position+move*3;
            }
        }

        private Vector3 PathDirection(Vector3 target)
        {
            if(Time.time>nextPath)
            {
                nextPath=Time.time+.6f;corner=1;
                if(NavMesh.SamplePosition(transform.position,out NavMeshHit from,2,NavMesh.AllAreas)&&NavMesh.SamplePosition(target,out NavMeshHit to,3,NavMesh.AllAreas))NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,navPath);
            }
            Vector3[] corners=navPath.corners;
            if(corners.Length<2)return Vector3.zero;
            while(corner<corners.Length-1&&Vector3.Distance(transform.position,corners[corner])<.55f)corner++;
            Vector3 d=corners[Mathf.Min(corner,corners.Length-1)]-transform.position;d.y=0;return d.normalized;
        }

        public bool HasLineOfSight(DuckovActor target)
        {
            Vector3 from=transform.position+Vector3.up*.75f;Vector3 d=target.transform.position+Vector3.up*.75f-from;
            int n=Physics.RaycastNonAlloc(from,d.normalized,rayHits,d.magnitude,world.sightLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++) {var c=rayHits[i].collider;if(c.transform.IsChildOf(transform)||c.transform.IsChildOf(target.transform))continue;return false;}
            return true;
        }

        public void Alert(Vector3 position)
        {
            if(Dead)return;
            if(!aiEngaged)aiTimer=reactionTime+shootDelay;
            aiEngaged=true;lastSeen=Time.time;AimPoint=position;
        }

        public void TakeDamage(float amount,DuckovActor source,Vector3 hit)
        {
            if(Dead||amount<=0)return;Health=Mathf.Max(0,Health-amount);HitsTaken++;hurtValue=1;
            if(hitEffect&&world)world.SpawnEffect(hitEffect,hit,Quaternion.identity,2);
            if(source&&!player)Alert(source.transform.position);
            if(Dead)
            {
                reloadRemaining=0;dashRemaining=0;velocity=Vector3.zero;controller.enabled=false;animator.enabled=false;
                if(deathEffect&&world)world.SpawnEffect(deathEffect,hit,Quaternion.identity,3);
                world?.OnActorDied(this);
            }
        }

        public bool Loot(DuckovActor recipient)
        {
            if(!Dead||looted)return false;looted=true;
            for(int i=0;i<recipient.reserves.Length;i++)recipient.reserves[i]+=i==0?30:13;
            recipient.Health=Mathf.Min(recipient.maxHealth,recipient.Health+10);return true;
        }

        public void Teleport(Vector3 position)
        {
            controller.enabled=false;transform.position=position;controller.enabled=!Dead;verticalSpeed=0;velocity=Vector3.zero;nextPath=0;
        }
    }
}

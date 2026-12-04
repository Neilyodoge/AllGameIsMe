using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace DuckovStudy
{
    public static class ValidateDuckovCombat
    {
        private static DuckovCombatWorld world;
        private static DuckovActor player,target;
        private static JObject report;
        private static JArray checks;
        private static Vector3 start,direction,fixture,wallStart,wallDirection;
        private static RaycastHit wallHit;
        private static int impacts,hitsBefore;
        private static Quaternion doorRotation;
        private static DuckovDoor door;
        private static float until;
        private static int step,ammo,reserve;

        [MenuItem("鸭科夫/静默验证角色与战斗（运行模式）")]
        public static void Begin()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("此验证在运行模式执行，结束后可退出，不会保存测试站位。");
            world=UnityEngine.Object.FindObjectOfType<DuckovCombatWorld>();player=world.player;target=world.enemies.First(e=>!e.meleeOnly);
            foreach(var e in world.enemies)e.automaticAI=false;
            world.ExternalControl=true;world.TestFire=false;world.TestMove=Vector3.zero;
            report=new JObject { ["scene"]=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,["time"]=DateTime.Now.ToString("s"),["checks"]=checks=new JArray() };
            Check("角色引用和原始蒙皮",player.animator&&player.bodyRenderers.OfType<SkinnedMeshRenderer>().All(s=>s.sharedMesh.bindposes.Length==s.bones.Length),"允许源数据中没有权重的两个空骨骼槽");
            Check("原版动作和持枪状态机",player.animator.runtimeAnimatorController.animationClips.Length>=8);
            Check("原版中文字体已绑定",world.interfaceFont&&world.interfaceFont.name=="ResourceHanRoundedCN-Medium");
            var flash=UnityEngine.Object.Instantiate(player.weapons[1].muzzleEffect);
            foreach(var ps in flash.GetComponentsInChildren<ParticleSystem>())ps.Simulate(.02f,false,true);
            Check("原版枪口爆发粒子实际生成",flash.GetComponentsInChildren<ParticleSystem>().Sum(p=>p.particleCount)>0);
            UnityEngine.Object.DestroyImmediate(flash);
            var shell=player.visual.GetComponentsInChildren<ParticleSystemRenderer>(true).Where(p=>p.renderMode==ParticleSystemRenderMode.Mesh).ToArray();
            Check("弹壳粒子原网格引用",shell.Length>0&&shell.All(p=>p.mesh));
            Check("原版光体参数已绑定",world.GetComponent<DuckovOriginalLights>().lights.Length==43&&Shader.GetGlobalInt("_DuckovLightCount")>0);
            fixture=FindCorridor(player.transform.position,out direction);player.Teleport(fixture);Physics.SyncTransforms();
            report["fixture"]=fixture.ToString("F3");report["direction"]=direction.ToString("F3");
            start=fixture;world.TestAim=start+direction*5;world.TestMove=direction;step=0;until=Time.time+1;
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        }

        private static Vector3 FindCorridor(Vector3 origin,out Vector3 heading)
        {
            var mesh=NavMesh.CalculateTriangulation();
            var candidates=Enumerable.Range(0,mesh.indices.Length/3).Select(i=>(mesh.vertices[mesh.indices[i*3]]+mesh.vertices[mesh.indices[i*3+1]]+mesh.vertices[mesh.indices[i*3+2]])/3).Prepend(origin);
            foreach(var p in candidates.OrderBy(p=>(p-origin).sqrMagnitude))
            {
                if(Mathf.Abs(p.y-origin.y)>.3f)continue;
                for(int a=0;a<16;a++)
                {
                    var d=Quaternion.Euler(0,a*22.5f,0)*Vector3.forward;
                    if(NavMesh.Raycast(p,p+d*9,out _,NavMesh.AllAreas))continue;
                    bool blocked=false;
                    for(float t=0;t<=9;t+=.4f)
                    {
                        var q=p+d*t;
                        if(Physics.CheckCapsule(q+Vector3.up*.4f,q+Vector3.up*.8f,.32f,world.sightLayers,QueryTriggerInteraction.Ignore)){blocked=true;break;}
                    }
                    if(!blocked){heading=d;return p+Vector3.up*.04f;}
                }
            }
            throw new InvalidOperationException("原版可走区找不到9米无遮挡测试路线");
        }

        private static bool FindWall()
        {
            for(int a=0;a<32;a++)
            {
                Vector3 d=Quaternion.Euler(0,a*11.25f,0)*Vector3.forward;
                if(!Physics.Raycast(fixture+Vector3.up*.6f,d,out var hit,18,world.sightLayers,QueryTriggerInteraction.Ignore)||hit.distance<2||Mathf.Abs(hit.normal.y)>.1f)continue;
                Vector3 from=hit.point-d*1.2f;from.y=fixture.y;
                if(Physics.CheckCapsule(from+Vector3.up*.35f,from+Vector3.up*.75f,.3f,world.sightLayers,QueryTriggerInteraction.Ignore))continue;
                wallHit=hit;wallStart=from;wallDirection=d;return true;
            }
            return false;
        }

        private static void Check(string name,bool passed,string detail="") {checks.Add(new JObject {["name"]=name,["passed"]=passed,["detail"]=detail});}
        private static void Tick()
        {
            if(!EditorApplication.isPlaying||!world) {EditorApplication.update-=Tick;return;}
            if((step==6&&player.HitsTaken>0)||(step==7&&player.HitsTaken>hitsBefore))until=Time.time;
            if(Time.time<until)return;
            try
            {
                switch(step++)
                {
                    case 0:
                        float walk=Vector3.Distance(player.transform.position,start);Check("步行与地面碰撞",walk>2&&walk<4.5f&&Mathf.Abs(player.transform.position.y-start.y)<.4f,walk.ToString("F3")+" 米");
                        Check("移动动画正在混合",player.animator.GetFloat("MoveSpeed")>.1f);world.TestMove=Vector3.zero;start=player.transform.position;Check("翻滚输入与体力消耗",player.TryDash(direction)&&player.Stamina<=90);until=Time.time+.65f;break;
                    case 1:
                        float dash=Vector3.Distance(player.transform.position,start);Check("翻滚位移和结束",dash>1&&!player.Dashing,dash.ToString("F3")+" 米");
                        player.Teleport(fixture);player.SwitchWeapon(1);ammo=player.Ammo;reserve=player.Reserve;world.TestAim=player.transform.position+direction*4;until=Time.time+.2f;break;
                    case 2:
                        Check("射击扣弹",player.TryFire(world.TestAim,true)&&player.Ammo==ammo-1);Check("换弹开始",player.TryReload());Check("换弹中禁止射击",!player.TryFire(world.TestAim));until=Time.time+1.3f;break;
                    case 3:
                        Check("换弹时长和弹药守恒",!player.Reloading&&player.Ammo==ammo&&player.Reserve==reserve-1,$"弹匣 {player.Ammo} / 储备 {player.Reserve}");
                        var pos=player.transform.position+direction*4;target.Teleport(pos);target.meleeOnly=false;target.damageMultiplier=1;world.TestAim=target.transform.position+Vector3.up*.75f;player.SwitchWeapon(0);world.TestAds=true;until=Time.time+.3f;break;
                    case 4:
                        Check("无遮挡视线",player.HasLineOfSight(target));world.TestFire=true;until=Time.time+1.6f;break;
                    case 5:
                        world.TestFire=false;Check("弹道命中与敌人死亡",world.ProjectileHits>0&&target.Dead,$"命中 {world.ProjectileHits}，目标生命 {target.Health}");
                        Check("尸体搜索只结算一次",target.Loot(player)&&!target.Loot(player));
                        var enemy=world.enemies.First(e=>!e.Dead&&!e.meleeOnly);enemy.Teleport(player.transform.position+direction*4);enemy.damageMultiplier=.1f;enemy.automaticAI=true;enemy.Alert(player.transform.position);until=Time.time+5;break;
                    case 6:
                        Check("敌人发现、射击和玩家受伤",player.HitsTaken>0,"玩家受击 "+player.HitsTaken+" 次");
                        foreach(var e in world.enemies)e.automaticAI=false;
                        var melee=world.enemies.First(e=>e.meleeOnly);melee.Teleport(fixture+direction*1.1f);melee.automaticAI=true;melee.Alert(player.transform.position);hitsBefore=player.HitsTaken;until=Time.time+1;break;
                    case 7:
                        Check("近战守卫挥击与伤害窗口",player.HitsTaken>hitsBefore,"伤害延迟 "+world.enemies.First(e=>e.meleeOnly).meleeDamageTime+" 秒");
                        foreach(var e in world.enemies)e.automaticAI=false;
                        if(!FindWall())throw new InvalidOperationException("找不到可验证的原版实体墙面");
                        player.Teleport(wallStart);world.TestAim=wallHit.point+wallDirection*4;world.TestMove=wallDirection;until=Time.time+1;break;
                    case 8:
                        Check("实体墙阻止角色穿透",Vector3.Dot(player.transform.position-wallStart,wallDirection)<1.2f,player.transform.position.ToString("F3"));
                        world.TestMove=Vector3.zero;player.Teleport(wallStart);Check("墙体弹道测试前玩家存活",!player.Dead);impacts=world.WorldImpacts;world.TestFire=true;until=Time.time+.7f;break;
                    case 9:
                        world.TestFire=false;Check("高速弹道被实体墙截断",world.WorldImpacts>impacts,wallHit.collider.name+" / "+(world.WorldImpacts-impacts)+" 次撞墙");
                        door=world.doors.First(d=>d.name=="Pfb_School_Door_03");doorRotation=door.leaf.localRotation;
                        player.Teleport(door.transform.position+Vector3.up*.04f);world.Interact();until=Time.time+.7f;break;
                    case 10:
                        Check("E交互打开原版门叶",door.Open&&Quaternion.Angle(doorRotation,door.leaf.localRotation)>80);
                        world.Interact();until=Time.time+.7f;break;
                    case 11:
                        Check("再次交互关闭门叶",!door.Open&&Quaternion.Angle(doorRotation,door.leaf.localRotation)<1);
                        player.TakeDamage(1000,target,player.transform.position+Vector3.up);
                        Check("死亡后禁止移动操作与射击",player.Dead&&!player.TryDash(Vector3.forward)&&!player.TryFire(Vector3.forward));
                        Check("导航已烘焙",NavMesh.CalculateTriangulation().indices.Length>0);
                        report["passed"]=checks.All(c=>c["passed"].Value<bool>());report["projectileHits"]=world.ProjectileHits;report["worldImpacts"]=world.WorldImpacts;
                        File.WriteAllText("Assets/_DuckovStudy/Documentation/combat_playmode_audit.json",report.ToString());
                        EditorApplication.update-=Tick;Debug.Log("鸭科夫静默战斗验证完成："+report["passed"]);break;
                }
            }
            catch(Exception exception)
            {
                report["error"]=exception.ToString();report["passed"]=false;File.WriteAllText("Assets/_DuckovStudy/Documentation/combat_playmode_audit.json",report.ToString());EditorApplication.update-=Tick;Debug.LogException(exception);
            }
        }
    }
}

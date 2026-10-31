using System;
using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Independent study room. No campaign, progression, or save-file access.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class RaidEnemyShowcase : MonoBehaviour
    {
        public enum DisplayAction { Idle, Move, Attack, Stunned, Death }
        [Serializable]
        public sealed class Exhibit
        {
            public RaidEnemyMotionProfile profile;
            public Transform stand;
            public RaidEnemyRig rig;
            public AnimationClip idle, move, attack, stunned, death, spinLoop, spinExit;
        }

        public Exhibit[] exhibits;
        public RaidRunController run;
        public RaidPlayer player;
        public Camera view;
        public RaidCamera follow;
        public Transform overview;
        public Transform playerStart;
        public OriginalSceneLighting lighting;
        public bool automaticHealing = true;
        public bool IsCombat { get; private set; }
        public DisplayAction CurrentAction { get; private set; }
        public int LivingCount
        {
            get
            {
                int count=0;
                foreach(var actor in opponents)if(actor!=null && actor.IsAlive)count++;
                return count;
            }
        }
        readonly RaidEnemy[] opponents = new RaidEnemy[3];
        float displayTime;
        static readonly string[] ActionNames = {"待机", "移动", "攻击", "受控", "死亡"};

        void Start()
        {
            if (lighting != null) lighting.Apply();
            // A disabled run controller is the combat API adapter; it must not start its own waves.
            run.enabled=false;
            player.SetReferences(run,player.GetComponentInChildren<Renderer>());
            run.SetReferences(player,null,null);
            SetCombat(false);
        }

        public void SetCombat(bool combat)
        {
            run.SetCampaignPhase(RaidRunController.RunPhase.Exit);
            ClearOpponents();
            IsCombat=combat;
            for(int i=0;i<exhibits.Length;i++)exhibits[i].rig.gameObject.SetActive(!combat);
            player.gameObject.SetActive(combat);
            if(combat)
            {
                player.ResetForRun();
                player.TeleportToSceneSpawn(playerStart.position);
                player.enabled=true;
                run.SetCampaignPhase(RaidRunController.RunPhase.Combat);
                for(int i=0;i<exhibits.Length;i++)
                {
                    opponents[i]=RaidEnemy.Spawn(run,exhibits[i].profile.kind,exhibits[i].stand.position);
                    opponents[i].transform.SetParent(transform,true);
                    opponents[i].transform.rotation=exhibits[i].stand.rotation;
                }
                follow.SetTarget(player.transform);
            }
            else
            {
                follow.SetTarget(overview);
                SelectAction(DisplayAction.Idle);
            }
            follow.SnapToTarget();
            if(!combat)view.fieldOfView=24f;
        }

        void ClearOpponents()
        {
            for(int i=0;i<opponents.Length;i++)
                if(opponents[i]!=null)
                {
                    opponents[i].gameObject.SetActive(false);
                    Destroy(opponents[i].gameObject);opponents[i]=null;
                }
            // This dedicated room owns every projectile/summon in its scene.
            foreach(var shot in FindObjectsOfType<RaidEnemyOrbit>())
                if(shot.gameObject.scene==gameObject.scene){shot.gameObject.SetActive(false);Destroy(shot.gameObject);}
            foreach(var shot in FindObjectsOfType<RaidProjectile>())
                if(shot.gameObject.scene==gameObject.scene){shot.gameObject.SetActive(false);Destroy(shot.gameObject);}
            foreach(var summon in FindObjectsOfType<RaidPlantSummon>())
                if(summon.gameObject.scene==gameObject.scene){summon.gameObject.SetActive(false);Destroy(summon.gameObject);}
        }

        public void SelectAction(DisplayAction action)
        {
            CurrentAction=action;displayTime=0;SampleDisplay(0);
        }

        public void SampleDisplay(float time)
        {
            foreach(var exhibit in exhibits)
            {
                exhibit.rig.animator.enabled=false;
                AnimationClip clip=CurrentAction==DisplayAction.Move ? exhibit.move :
                    CurrentAction==DisplayAction.Attack ? exhibit.attack :
                    CurrentAction==DisplayAction.Stunned ? exhibit.stunned :
                    CurrentAction==DisplayAction.Death ? exhibit.death : exhibit.idle;
                float sample=time;
                if(CurrentAction==DisplayAction.Attack && exhibit.spinLoop!=null)
                {
                    float enter=exhibit.profile.tuning.windup;
                    float spin=exhibit.profile.tuning.activeTime;
                    float exit=exhibit.profile.tuning.recovery;
                    sample=Mathf.Repeat(time,enter+spin+exit+0.65f);
                    if(sample>=enter+spin+exit){clip=exhibit.idle;sample-=enter+spin+exit;}
                    else if(sample>=enter+spin){clip=exhibit.spinExit;sample-=enter+spin;}
                    else if(sample>=enter){clip=exhibit.spinLoop;sample-=enter;}
                }
                if(clip==null)continue;
                sample=CurrentAction==DisplayAction.Death ? Mathf.Min(sample,Mathf.Max(0,clip.length-0.001f)) : Mathf.Repeat(sample,Mathf.Max(0.001f,clip.length));
                clip.SampleAnimation(exhibit.rig.animator.gameObject,sample);
            }
        }

        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Backspace))SetCombat(IsCombat);
            if(Input.GetKeyDown(KeyCode.Tab))SetCombat(!IsCombat);
            if(!IsCombat)
            {
                for(int i=0;i<ActionNames.Length;i++)
                    if(Input.GetKeyDown(KeyCode.Alpha1+i))SelectAction((DisplayAction)i);
                displayTime+=Time.deltaTime;SampleDisplay(displayTime);
            }
            else
            {
                if(automaticHealing && player.IsAlive)player.Heal(player.MaxHealth);
                Vector2 pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
                // Prevent an interface click from also firing the champion's weapon.
                float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                player.enabled=pointer.y>94*scale && pointer.y<Screen.height-78*scale;
            }
        }

        void OnGUI()
        {
            RaidCampaignUI.ApplyOriginalArtSkin();
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            Matrix4x4 previous=GUI.matrix;GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,Vector3.one*scale);
            float width=Screen.width/scale, height=Screen.height/scale;
            GUI.Box(new Rect(16,12,width-32,78),"");
            GUI.Label(new Rect(36,22,390,26),"黑纱掠袭 · 小怪动作展示");
            GUI.Label(new Rect(36,51,440,25),IsCombat ? "三怪对战 · 剩余 "+LivingCount+" / 3" : "原版小型工厂 · 三种小怪 / 27 段动作");
            if(GUI.Button(new Rect(width-530,29,145,39),"动作展示"))SetCombat(false);
            if(GUI.Button(new Rect(width-373,29,145,39),"三怪对战"))SetCombat(true);
            if(GUI.Button(new Rect(width-216,29,180,39),"重置当前模式"))SetCombat(IsCombat);
            GUI.Box(new Rect(16,height-74,width-32,62),"");
            if(!IsCombat)
            {
                for(int i=0;i<ActionNames.Length;i++)
                    if(GUI.Button(new Rect(34+i*130,height-62,120,37),
                        (CurrentAction==(DisplayAction)i ? "● " : "")+(i+1)+" "+ActionNames[i]))SelectAction((DisplayAction)i);
                GUI.Label(new Rect(720,height-53,450,26),"Tab 切换模式 · Backspace 重置");
                foreach(var exhibit in exhibits)
                {
                    Vector3 screen=view.WorldToScreenPoint(exhibit.stand.position);
                    if(screen.z<=0)continue;
                    GUI.Box(new Rect(screen.x/scale-60,(Screen.height-screen.y)/scale+16,120,31),exhibit.profile.displayName);
                }
            }
            else
            {
                GUI.Label(new Rect(34,height-61,900,24),"WASD 移动 · 左键/J 普攻 · Q/E 技能 · 空格/Shift 闪避 · Tab 返回展示");
                GUI.Label(new Rect(34,height-37,900,22),player.IsAlive ? "生命 "+Mathf.CeilToInt(player.Health)+" / "+Mathf.CeilToInt(player.MaxHealth)+"    Backspace 重置" : "角色已倒下，点击重置当前模式继续试玩。");
                if(GUI.Button(new Rect(width-210,height-61,175,35),automaticHealing ? "自动回血：开" : "自动回血：关"))automaticHealing=!automaticHealing;
                if(LivingCount==0)GUI.Box(new Rect(width*0.5f-150,110,300,38),"三种小怪已击败 · 可重置再次试玩");
            }
            GUI.matrix=previous;
        }
    }
}

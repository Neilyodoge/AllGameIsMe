using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DuckovStudy
{
    public sealed class DuckovCombatWorld : MonoBehaviour
    {
        public DuckovActor player;
        public DuckovActor[] enemies;
        public DuckovDoor[] doors;
        public Camera viewCamera;
        public Volume sceneVolume;
        public Font interfaceFont;
        public NavMeshData navigation;
        public LayerMask projectileLayers, sightLayers;
        public float cameraPitch = 80, cameraYaw = -30, cameraDistance = 53, cameraDamping = .08f;
        public float lookAhead = 1.5f;
        public bool ExternalControl { get; set; }
        public Vector3 TestMove, TestAim;
        public bool TestFire, TestAds, TestSprint;
        public bool Finished => player && player.Dead;
        public int Defeated { get; private set; }
        public int ProjectileHits { get; private set; }
        public int WorldImpacts { get; private set; }
        public string Message { get; private set; } = "穿过仓库，消灭前方守卫";

        private NavMeshDataInstance navInstance;
        private Vector3 cameraTarget, cameraVelocity;
        private DepthOfField depth;
        private Font font;
        private GUIStyle textStyle, titleStyle;
        private bool previousRunInBackground;
        private readonly List<Shot> shots = new List<Shot>(64);
        private readonly RaycastHit[] hits = new RaycastHit[64];
        private sealed class Shot
        {
            public DuckovActor owner;
            public DuckovWeaponDefinition weapon;
            public Vector3 position, direction;
            public float remaining;
            public GameObject graphic;
        }

        private void Awake()
        {
            previousRunInBackground=Application.runInBackground;Application.runInBackground=true;
            if(navigation)navInstance=NavMesh.AddNavMeshData(navigation);
            cameraTarget=player.transform.position+Vector3.up*.5f;
            if(sceneVolume&&sceneVolume.profile)sceneVolume.profile.TryGet(out depth);
            font=interfaceFont;
        }

        private void OnDestroy()
        {
            Application.runInBackground=previousRunInBackground;
            if(navInstance.valid)navInstance.Remove();
        }

        private void Update()
        {
            if(player.Dead)Message="你已倒下 · 按回车重新开始";
            if(Input.GetKeyDown(KeyCode.Return))Restart();
            StepProjectiles(Time.deltaTime);
        }

        private void LateUpdate()
        {
            if(!player||!viewCamera)return;
            Vector3 aim=player.AimPoint-player.transform.position;aim.y=0;
            Vector3 focus=player.transform.position+Vector3.up*.5f+Vector3.ClampMagnitude(aim*.05f,lookAhead);
            cameraTarget=Vector3.SmoothDamp(cameraTarget,focus,ref cameraVelocity,cameraDamping);
            Quaternion rotation=Quaternion.Euler(cameraPitch,cameraYaw,0);
            viewCamera.transform.SetPositionAndRotation(cameraTarget-rotation*Vector3.forward*cameraDistance,rotation);
            if(depth!=null)depth.focusDistance.value=Vector3.Distance(viewCamera.transform.position,player.transform.position+Vector3.up*.7f)-.3f;
        }

        public void SpawnBullet(DuckovActor owner,Vector3 origin,Vector3 direction,DuckovWeaponDefinition weapon)
        {
            // The original bullets advance in world units per second; a swept cast
            // across every travelled segment prevents tunnelling through thin walls.
            var s=new Shot {owner=owner,weapon=weapon,position=origin,direction=direction,remaining=weapon.range};
            if(weapon.projectileGraphic)s.graphic=Instantiate(weapon.projectileGraphic,origin,Quaternion.LookRotation(direction),transform);
            shots.Add(s);
        }

        private void StepProjectiles(float dt)
        {
            for(int i=shots.Count-1;i>=0;i--)
            {
                Shot s=shots[i];float distance=Mathf.Min(s.remaining,s.weapon.bulletSpeed*dt);
                int count=Physics.SphereCastNonAlloc(s.position,.01f,s.direction,hits,distance,projectileLayers,QueryTriggerInteraction.Ignore);
                float nearest=float.PositiveInfinity;int index=-1;
                for(int j=0;j<count;j++)
                {
                    var c=hits[j].collider;if(c.transform.IsChildOf(s.owner.transform))continue;
                    if(hits[j].distance<nearest){nearest=hits[j].distance;index=j;}
                }
                if(index>=0)
                {
                    var h=hits[index];var actor=h.collider.GetComponentInParent<DuckovActor>();
                    if(actor && actor.player!=s.owner.player) {actor.TakeDamage(s.weapon.damage*s.owner.damageMultiplier,s.owner,h.point);ProjectileHits++;}
                    else WorldImpacts++;
                    s.position=h.point;s.remaining=0;
                }
                else {s.position+=s.direction*distance;s.remaining-=distance;}
                if(s.graphic)s.graphic.transform.position=s.position;
                if(s.remaining<=0)
                {
                    if(s.graphic)Destroy(s.graphic,.15f);shots.RemoveAt(i);
                }
            }
        }

        public void SpawnEffect(GameObject prefab,Vector3 position,Quaternion rotation,float seconds)
        {
            if(!prefab)return;var go=Instantiate(prefab,position,rotation,transform);
            foreach(var p in go.GetComponentsInChildren<ParticleSystem>())p.Play();Destroy(go,seconds);
        }

        public void NotifyShot(DuckovActor shooter)
        {
            if(!shooter.player)return;
            foreach(var enemy in enemies)if(enemy&&!enemy.Dead&&Vector3.Distance(enemy.transform.position,shooter.transform.position)<20)enemy.Alert(shooter.transform.position);
        }

        public void OnActorDied(DuckovActor actor)
        {
            if(!actor.player){Defeated++;Message=$"已击败 {actor.displayName} · 靠近后按 E 补充弹药";}
            if(Defeated>=enemies.Length)Message="仓库战斗完成 · 按回车重新开始";
        }

        public void Interact()
        {
            foreach(var actor in enemies)
                if(actor&&actor.Dead&&Vector3.Distance(player.transform.position,actor.transform.position)<2.5f&&actor.Loot(player)) {Message="已补充弹药，恢复少量生命";return;}
            foreach(var door in doors)
                if(door&&Vector3.Distance(player.transform.position,door.transform.position)<3){door.Toggle();Message=door.Open?"门已打开":"门已关闭";return;}
        }

        public void Restart()
        {
            #if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,new LoadSceneParameters(LoadSceneMode.Single));
            #else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            #endif
        }

        private void OnGUI()
        {
            if(!player)return;
            if(textStyle==null) {textStyle=new GUIStyle(GUI.skin.label){font=font,fontSize=17};textStyle.normal.textColor=new Color(.94f,.95f,.92f);titleStyle=new GUIStyle(textStyle){fontSize=23,fontStyle=FontStyle.Bold};}
            float scale=Mathf.Max(.65f,Screen.height/900f);GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.color=new Color(.055f,.065f,.06f,.88f);GUI.DrawTexture(new Rect(18,h-125,445,107),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(32,h-117,420,30),$"生命 {Mathf.CeilToInt(player.Health)} / {player.maxHealth:0}    体力 {player.Stamina:0}",titleStyle);
            GUI.Label(new Rect(32,h-80,420,30),player.Weapon?$"{player.Weapon.displayName}    {player.Ammo} / {player.Reserve}    {(player.Reloading?"换弹中…":player.State)}":"未持枪",textStyle);
            GUI.Label(new Rect(32,h-49,420,25),$"守卫 {Defeated} / {enemies.Length}",textStyle);
            GUI.Label(new Rect(24,18,w-40,30),"逃离鸭科夫 · 仓库教学战斗",titleStyle);
            GUI.Label(new Rect(24,52,w-40,30),Message,textStyle);
            GUI.Label(new Rect(24,80,w-40,26),"WASD 移动  ·  Shift 奔跑  ·  空格翻滚  ·  左键射击 / 右键瞄准  ·  R 换弹  ·  1 / 2 切枪  ·  E 开门 / 搜索",textStyle);
            Vector2 mouse=Input.mousePosition;float x=mouse.x/scale,y=(Screen.height-mouse.y)/scale;
            GUI.color=Color.white;GUI.DrawTexture(new Rect(x-7,y,5,1),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(x+3,y,5,1),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(x,y-7,1,5),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(x,y+3,1,5),Texture2D.whiteTexture);
            GUI.matrix=Matrix4x4.identity;
        }
    }
}

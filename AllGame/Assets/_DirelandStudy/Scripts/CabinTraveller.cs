using UnityEngine;
using UnityEngine.UI;

namespace DirelandStudy {
[RequireComponent(typeof(CharacterController))]
public sealed class CabinTraveller : MonoBehaviour {
 public Camera view;
 public Transform body,leftLeg,rightLeg,shield,sword,door,merchant;
 public Text prompt,equipment;
 public RectTransform mapMarker,slotMark;
 public Vector3 spawn;public float facing=48;
 CharacterController motor;float phase,vertical,swing,hintTime,doorAngle;
 bool open; int slot;string message;
 static readonly string[] Tools={"弯刃","矿镐","石锤","短剑","木斧","药瓶","空栏","火把"};
 void Awake(){motor=GetComponent<CharacterController>();}
 public void ResetSpot(){motor.enabled=false;transform.position=spawn;motor.enabled=true;vertical=0;phase=0;body.localRotation=Quaternion.Euler(0,facing,0);}
 public void MoveStep(Vector2 input,float dt,bool guard=false){
  Vector3 f=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized,r=Vector3.Cross(Vector3.up,f);
  var d=Vector3.ClampMagnitude(f*input.y+r*input.x,1);
  if(d.sqrMagnitude>.001f){var target=Quaternion.LookRotation(-d);body.rotation=Quaternion.RotateTowards(body.rotation,target,dt*580);phase+=dt*(guard?6:10);}
  if(motor.isGrounded && vertical<0)vertical=-1.6f;vertical=Mathf.Max(vertical-15*dt,-9);
  motor.Move((d*(guard?1.18f:2.35f)+Vector3.up*vertical)*dt);
  if(transform.position.y<-1.1f)ResetSpot();
  float gait=Mathf.Sin(phase)*d.magnitude;
  leftLeg.localRotation=Quaternion.Euler(gait*24,0,0);rightLeg.localRotation=Quaternion.Euler(-gait*24,0,0);
  float arc=swing>0?Mathf.Sin(Mathf.Clamp01(1-swing/.33f)*Mathf.PI):0;
  shield.localRotation=Quaternion.Euler(guard? -66:-gait*14,guard?-22:0,0);
  sword.localRotation=Quaternion.Euler(gait*15-arc*78,-arc*39,-arc*20);
 }
 public void Interact(){
  float doorD=Vector3.Distance(transform.position,door.position+new Vector3(.38f,0,0));
  if(doorD<1.4f){if(open && Vector3.Distance(transform.position,door.position+new Vector3(.38f,0,.27f))<.76f){Say("退开一步，再关门。");return;}open=!open;Say(open?"卧室门已打开":"卧室门已关上");}
  else if(Vector3.Distance(transform.position,merchant.position)<1.52f)Say("旅商：火还亮着，进来歇脚吧。");
 }
 public void Say(string s){message=s;hintTime=2.3f;}
 void Update(){
  float dt=Mathf.Min(Time.deltaTime,.09f);
  if(Input.GetKeyDown(KeyCode.R))ResetSpot();
  if(Input.GetKeyDown(KeyCode.E))Interact();
  bool guard=Input.GetKey(KeyCode.LeftShift)||Input.GetMouseButton(1);
  if(Input.GetMouseButtonDown(0)&&swing<=0&&!guard)swing=.33f;
  swing=Mathf.Max(0,swing-dt);hintTime-=dt;
  for(int j=0;j<8;j++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+j)))slot=j;
  float scroll=Input.mouseScrollDelta.y;if(scroll!=0)slot=(slot+(scroll>0?7:1))%8;
  Vector2 input=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));MoveStep(input,dt,guard);
  doorAngle=Mathf.MoveTowards(doorAngle,open?-94:0,dt*195);door.localRotation=Quaternion.Euler(0,doorAngle,0);
  if(equipment)equipment.text=Tools[slot];if(slotMark)slotMark.anchoredPosition=new Vector2(-147+slot*37,0);
  if(mapMarker)mapMarker.anchoredPosition=new Vector2(48+transform.position.x*6.8f,20+transform.position.z*6.8f);
  if(prompt){bool reach=Vector3.Distance(transform.position,merchant.position)<1.52f;
   bool atDoor=Vector3.Distance(transform.position,door.position+new Vector3(.38f,0,0))<1.4f;
   prompt.text=hintTime>0?message:atDoor?(open?"E  关门":"E  开门"):reach?"E  与旅商交谈":"";}
 }
}}

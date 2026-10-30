using UnityEngine;
namespace GranblueStudy {
[RequireComponent(typeof(CharacterController))]
public sealed class RelinkStudyPlayer : MonoBehaviour {
 public Transform visual; public Camera view; public Animation motion; public float walkSpeed=3.2f,runSpeed=6.2f; public string idle="0000",walk="0010",run="0020";
 public float cameraDistance=4.8f,targetHeight=1.8f,initialYaw=50,initialPitch=18;public bool captureOnStart=true;
 Vector3 velocity,spawn; float yaw,pitch; bool captured;
 void Start(){spawn=transform.position;yaw=initialYaw;pitch=initialPitch;SetCursor(captureOnStart);}
 void SetCursor(bool value){captured=value;Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!value;}
 void OnDisable(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 void Update(){
  if(Input.GetKeyDown(KeyCode.Escape))SetCursor(!captured);
  if(Input.GetKeyDown(KeyCode.R)){var c=GetComponent<CharacterController>();c.enabled=false;transform.position=spawn;velocity=Vector3.zero;c.enabled=true;}
  if(!captured)return;
  yaw+=Input.GetAxis("Mouse X")*3f;pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*3f,-20,65);
  Vector3 move=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),1);
  var cc=GetComponent<CharacterController>();if(cc.isGrounded&&velocity.y<0)velocity.y=-2;
  if(cc.isGrounded&&Input.GetKeyDown(KeyCode.Space))velocity.y=5;velocity.y-=18*Time.deltaTime;
  bool fast=Input.GetKey(KeyCode.LeftShift);cc.Move((move*(fast?runSpeed:walkSpeed)+velocity)*Time.deltaTime);
  if(move.sqrMagnitude>.01f)visual.rotation=Quaternion.Slerp(visual.rotation,Quaternion.LookRotation(move),1-Mathf.Exp(-12*Time.deltaTime));
  var clip=move.sqrMagnitude<.01f?idle:(fast?run:walk);if(motion&&motion.GetClip(clip)&&!motion.IsPlaying(clip))motion.CrossFade(clip,.18f);
  if(transform.position.y<spawn.y-40){cc.enabled=false;transform.position=spawn;velocity=Vector3.zero;cc.enabled=true;}
 }
 void LateUpdate(){if(!view)return;var focus=transform.position+Vector3.up*targetHeight;var rotation=Quaternion.Euler(pitch,yaw,0);var offset=rotation*Vector3.back*cameraDistance;float distance=offset.magnitude;
  if(Physics.SphereCast(focus,.18f,offset.normalized,out var hit,distance,1,QueryTriggerInteraction.Ignore))distance=Mathf.Max(.6f,hit.distance-.12f);
  view.transform.SetPositionAndRotation(focus+offset.normalized*distance,rotation);
 }
}
}

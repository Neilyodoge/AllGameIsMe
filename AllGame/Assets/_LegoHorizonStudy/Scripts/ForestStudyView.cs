using UnityEngine;
namespace LegoHorizonStudy {
public sealed class ForestStudyView:MonoBehaviour{
 public Animation machine; public Transform[] views; public float[] verticalFields;
 int active; Vector3 offset;
 public void View(int i){if(views==null||i<0||i>=views.Length)return;active=i;offset=Vector3.zero;transform.SetPositionAndRotation(views[i].position,views[i].rotation);GetComponent<Camera>().fieldOfView=verticalFields[i];}
 void Update(){
 if(Input.GetKeyDown(KeyCode.Tab))View((active+1)%views.Length);
 if(Input.GetKeyDown(KeyCode.Alpha1))machine.CrossFade("待机",.15f);
 if(Input.GetKeyDown(KeyCode.Alpha2))machine.CrossFade("警觉",.15f);
 if(Input.GetKeyDown(KeyCode.Alpha3))machine.CrossFade("冲锋",.15f);
 var f=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;var r=Vector3.Cross(Vector3.up,f);
 var move=f*((Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0))+r*((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0));
 offset+=Vector3.ClampMagnitude(move,1)*Time.deltaTime*(Input.GetKey(KeyCode.LeftShift)?10:4);
 transform.position=views[active].position+offset;
 }}
}

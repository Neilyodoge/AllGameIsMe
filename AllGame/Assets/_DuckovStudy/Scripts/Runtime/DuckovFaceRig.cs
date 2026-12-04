using UnityEngine;

namespace DuckovStudy
{
    public sealed class DuckovFaceRig : MonoBehaviour
    {
        public Transform head,forehead,hair,leftWing,rightWing,leftHand,rightHand;
        public float foreheadHeight=.07f,foreheadRound=1,headScale=1;
        private void LateUpdate()
        {
            if(forehead){forehead.localPosition=Vector3.up*(.19f+foreheadHeight);forehead.localScale=new Vector3(1,foreheadRound,1);}
            if(head)head.localScale=Vector3.one*headScale;
            if(hair&&forehead)hair.localPosition=forehead.localPosition;
            if(leftWing&&leftHand)leftWing.SetPositionAndRotation(leftHand.position,leftHand.rotation);
            if(rightWing&&rightHand)rightWing.SetPositionAndRotation(rightHand.position,rightHand.rotation);
        }
    }
}

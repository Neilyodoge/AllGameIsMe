using UnityEngine;

namespace DuckovStudy
{
    public sealed class DuckovDoor : MonoBehaviour
    {
        public Transform leaf;
        public Vector3 openEuler = new Vector3(0,90,0);
        public bool Open { get; private set; }
        private Quaternion closed;
        private void Awake() {if(!leaf)leaf=transform;closed=leaf.localRotation;}
        private void Update() {leaf.localRotation=Quaternion.RotateTowards(leaf.localRotation,Open?closed*Quaternion.Euler(openEuler):closed,180*Time.deltaTime);}
        public void Toggle() {Open=!Open;}
    }
}

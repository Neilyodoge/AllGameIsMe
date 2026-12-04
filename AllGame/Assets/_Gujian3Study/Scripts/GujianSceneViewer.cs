using UnityEngine;
namespace Gujian3Study
{
    // Observer only: original character movement/combat is outside this asset study.
    public sealed class GujianSceneViewer : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 8f;
        [SerializeField] private float lookSpeed = 2f;
        [SerializeField] private Transform character;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        public void SetCharacter(Transform value) { character = value; }
        private void Awake() { initialPosition = transform.position; initialRotation = transform.rotation; }
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab)) { transform.position = new Vector3(100,150,-160); transform.LookAt(new Vector3(-50,-35,40)); }
            if (Input.GetKeyDown(KeyCode.Home)) { transform.SetPositionAndRotation(initialPosition, initialRotation); }
            if (Input.GetKeyDown(KeyCode.F) && character != null)
            {
                transform.position = character.position + character.forward * -3.4f + Vector3.up * 1.45f;
                transform.LookAt(character.position + Vector3.up * 1.25f);
            }
            if (!Input.GetMouseButton(1)) return;
            Vector3 angles = transform.eulerAngles;
            angles.x -= Input.GetAxisRaw("Mouse Y") * lookSpeed;
            angles.y += Input.GetAxisRaw("Mouse X") * lookSpeed;
            transform.eulerAngles = angles;
            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
            if (Input.GetKey(KeyCode.E)) input.y += 1;
            if (Input.GetKey(KeyCode.Q)) input.y -= 1;
            transform.position += transform.TransformDirection(input) * (moveSpeed * (Input.GetKey(KeyCode.LeftShift)?3:1) * Time.unscaledDeltaTime);
        }
    }
}

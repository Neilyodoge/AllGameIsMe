using UnityEngine;

// Opening state of the Whirling fan. The tie is a child of the blade hub.
[DisallowMultipleComponent]
public sealed class DiscoCeilingFan : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 180f;
    public void Configure(float sourceSpeed) { degreesPerSecond = sourceSpeed; }
    private void Update() { transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.Self); }
}

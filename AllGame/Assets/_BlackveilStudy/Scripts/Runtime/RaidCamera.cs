using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Perspective follow camera based on the original champion camera prefab.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RaidCamera : MonoBehaviour
    {
        // resources.assets: Blaze Camera_Normal 54179 / Camera_Lobby 50568.
        public static readonly Vector3 SourceOffset = new Vector3(-27f, 50.71f, -27f);
        public static readonly Quaternion SourceRotation = new Quaternion(
            0.409215182f, 0.343096972f, -0.169502482f, 0.828309298f);
        public const float SourceDamping = 0.75f;

        [SerializeField] private Transform target;
        [SerializeField] private int sourceSceneIndex = 6;
        private RaidPlayer player;
        private Camera view;

        private Vector3 FollowAnchor => player != null ? player.GroundPosition : target.position;

        private void Awake()
        {
            view = GetComponent<Camera>();
            if (target != null) player = target.GetComponent<RaidPlayer>();
            ApplySourceLens(view, sourceSceneIndex);
        }

        public void SetSourceScene(int index)
        {
            sourceSceneIndex = index;
            if (view == null) view = GetComponent<Camera>();
            ApplySourceLens(view, sourceSceneIndex);
        }

        public void SetTarget(Transform value)
        {
            target = value;
            player = target != null ? target.GetComponent<RaidPlayer>() : null;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null)
                return;
            if (view == null) view = GetComponent<Camera>();
            ConfigurePreview(view, FollowAnchor, sourceSceneIndex);
        }

        private void LateUpdate()
        {
            if (target == null)
                return;
            transform.position = ComputeFollowPosition(transform.position, FollowAnchor, Time.deltaTime);
            // Source virtual cameras have no LookAt/Aim component. Their orientation
            // stays fixed even while the WorldSpace Transposer lags behind movement.
            transform.rotation = SourceRotation;
        }

        public static void ConfigurePreview(Camera camera, Vector3 focus, int sceneIndex)
        {
            ApplySourceLens(camera, sceneIndex);
            camera.transform.SetPositionAndRotation(focus + SourceOffset, SourceRotation);
        }

        private static void ApplySourceLens(Camera camera, int sceneIndex)
        {
            bool lobby = sceneIndex == 10;
            camera.orthographic = false;
            camera.fieldOfView = lobby ? 28f : 30f;
            camera.nearClipPlane = lobby ? 20f : 0.3f;
            camera.farClipPlane = lobby ? 2300f : 600f;
        }

        public static Vector3 ComputeFollowPosition(Vector3 current, Vector3 anchor, float deltaTime)
        {
            Vector3 displacement = anchor + SourceOffset - current;
            return current + new Vector3(Damp(displacement.x, deltaTime),
                Damp(displacement.y, deltaTime), Damp(displacement.z, deltaTime));
        }

        private static float Damp(float displacement, float deltaTime)
        {
            // Cinemachine.Utility.Damper: damping time means 99% convergence.
            if (Mathf.Abs(displacement) < 0.0001f) return displacement;
            if (deltaTime < 0.0001f) return 0f;
            return displacement * (1f - Mathf.Exp(-4.6051702f * deltaTime / SourceDamping));
        }
    }
}

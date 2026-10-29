using System;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BlackveilStudy
{
    public static class ValidateRaidCamera
    {
        [MenuItem("Blackveil Study/Validation/Validate Source Camera")]
        public static void Run()
        {
            var cameraObject = new GameObject("Camera Validation");
            var targetObject = new GameObject("Camera Validation Target");
            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                RaidCamera follow = cameraObject.AddComponent<RaidCamera>();
                Vector3 focus = new Vector3(13f, -4f, 22f);
                targetObject.transform.position = focus;
                follow.SetTarget(targetObject.transform);
                Require(Vector3.Distance(camera.transform.position, focus + RaidCamera.SourceOffset) < 0.0001f,
                    "Follow camera did not snap to the source offset");
                Require(Quaternion.Angle(camera.transform.rotation, RaidCamera.SourceRotation) < 0.01f,
                    "Follow camera did not keep the serialized source rotation");
                Require(Mathf.Abs(camera.transform.eulerAngles.x - 52.582123f) < 0.001f,
                    "Source quaternion no longer matches the original camera pitch");
                CheckLens(camera, 30f, 0.3f, 600f);
                follow.SetSourceScene(10);
                CheckLens(camera, 28f, 20f, 2300f);
                RaidCamera.ConfigurePreview(camera, focus, 22);
                CheckLens(camera, 30f, 0.3f, 600f);

                Vector3 start = focus + RaidCamera.SourceOffset + new Vector3(10f, -8f, 6f);
                Vector3 at30 = Advance(start, focus, 30, 30f);
                Vector3 at120 = Advance(start, focus, 120, 120f);
                Require(Vector3.Distance(at30, at120) < 0.0002f,
                    "Camera damping depends on render frame rate");
                Vector3 converged = RaidCamera.ComputeFollowPosition(start, focus, RaidCamera.SourceDamping);
                Require(Mathf.Abs(Vector3.Distance(converged, focus + RaidCamera.SourceOffset) /
                    Vector3.Distance(start, focus + RaidCamera.SourceOffset) - 0.01f) < 0.00001f,
                    "Source damping must remove 99 percent of displacement in 0.75 seconds");
                Require(Vector3.Distance(RaidCamera.ComputeFollowPosition(start, focus, 0f), start) < 0.0001f,
                    "Paused camera moved despite zero delta time");
                Debug.Log("Source camera validation passed: lenses, fixed source rotation, snap, 99% damping and frame-rate invariance.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(targetObject);
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static Vector3 Advance(Vector3 current, Vector3 focus, int frames, float frameRate)
        {
            for (int i = 0; i < frames; i++)
                current = RaidCamera.ComputeFollowPosition(current, focus, 1f / frameRate);
            return current;
        }

        private static void CheckLens(Camera camera, float fov, float near, float far)
        {
            Require(!camera.orthographic && Mathf.Abs(camera.fieldOfView - fov) < 0.0001f &&
                Mathf.Abs(camera.nearClipPlane - near) < 0.0001f &&
                Mathf.Abs(camera.farClipPlane - far) < 0.0001f, "Source camera lens mismatch");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}

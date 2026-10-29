using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DuckovStudy
{
    /// <summary>Restores the guide scene's serialized source camera and morning look.</summary>
    public static class RestoreDuckovRendering
    {
        private const string ScenePath = "Assets/_DuckovStudy/Scenes/逃离鸭科夫·教学关卡.unity";

        [MenuItem("Duckov Study/恢复教学关卡原版镜头与后期")]
        public static void ApplyToInitialScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var roots = scene.GetRootGameObjects();
            var camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault(value => value.CompareTag("MainCamera"));
            if (camera == null) throw new InvalidOperationException("教学关卡缺少主镜头");
            var guide = roots.FirstOrDefault(root => root.name == "教学关卡·原版地图");
            if (guide == null) throw new InvalidOperationException("教学关卡缺少原版地图层级");
            var start = guide.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(value => value.name == "StartPoint_1");
            Vector3 focus = start != null ? start.position : new Vector3(483f, 0f, 97f);

            // level25 / MainVirtualCamera: 20 degree FOV. The active TopDownVolume
            // controls the camera arm at pitch 80, yaw -30 and distance 53.
            camera.gameObject.name = "教学关卡·原版俯视镜头";
            camera.orthographic = false;
            camera.fieldOfView = 20f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 300f;
            camera.allowHDR = true;
            camera.allowMSAA = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.21293165f, 0.2366655f, 0.2735849f, 0f);
            float pitch = 80f * Mathf.Deg2Rad;
            Vector3 arm = new Vector3(0f, Mathf.Sin(pitch) * 53f,
                -Mathf.Cos(pitch) * 53f);
            camera.transform.position = focus + Quaternion.Euler(0f, -30f, 0f) * arm;
            camera.transform.LookAt(focus);
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = (AntialiasingMode)3; // source level25 camera path_id 164
            cameraData.dithering = true;
            cameraData.stopNaN = true;
            cameraData.requiresDepthTexture = true;
            cameraData.requiresColorTexture = true;

            var volumeObject = roots.FirstOrDefault(root => root.name == "教学关卡·原版全局后期");
            if (volumeObject == null) volumeObject = new GameObject("教学关卡·原版全局后期");
            var volume = volumeObject.GetComponent<Volume>();
            if (volume == null) volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.weight = 1f;
            volume.sharedProfile = GameRenderConfigurationSwitcher.EnsureDuckovVolume();
            // CinemachineVolumeSettings tracks its focus target at runtime. The
            // serialized 2.69 m DOF value is replaced by target distance.
            if (volume.sharedProfile.TryGet(out DepthOfField depth))
            {
                depth.focusDistance.Override(Vector3.Distance(camera.transform.position, focus) - 0.3f);
                EditorUtility.SetDirty(depth);
            }

            // resources.assets/Volume_Morning_Warehouse path_id 76415, active LookDevVolume.
            // The source overrides the level23 directional light at runtime.
            var sun = guide.GetComponentsInChildren<Light>(true)
                .FirstOrDefault(light => light.type == LightType.Directional);
            if (sun != null)
            {
                sun.color = new Color(1f, 0.9023794f, 0.7971698f, 1f);
                sun.intensity = 2.5f;
                sun.transform.rotation = Quaternion.Euler(59f, 121f, 0f);
                sun.shadows = LightShadows.Soft;
                RenderSettings.sun = sun;
            }
            RenderSettings.fog = false; // source LookDevVolume disables SunFogTD
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68182623f, 0.7683675f, 0.8867924f);
            RenderSettings.ambientEquatorColor = new Color(0.8867924f, 0.7738519f, 0.74875396f);
            RenderSettings.ambientGroundColor = new Color(0.6792453f, 0.39492494f, 0.26593092f);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("教学关卡场景保存失败");
            AssetDatabase.SaveAssets();
            Debug.Log("已恢复鸭科夫教学关卡镜头、早晨光照与全局后期。 ");
        }
    }
}

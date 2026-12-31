using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlanetStudy.Editor
{
    public static class PlanetSceneBuilder
    {
        private const string SceneDir = "Assets/_PlanetStudy/Scenes";
        private const string ScenePath = "Assets/_PlanetStudy/Scenes/星布谷地·当前帧还原.unity";

        [MenuItem("Planet Study/构建星布谷地实机画面还原场景")]
        public static void BuildScene()
        {
            if (!Directory.Exists(SceneDir))
            {
                Directory.CreateDirectory(SceneDir);
                AssetDatabase.Refresh();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "星布谷地·当前帧还原";

            // 1. Shaders & Materials
            var toonShader = Shader.Find("AllGame/Planet/StylizedToon");
            var grassShader = Shader.Find("AllGame/Planet/StylizedGrass");
            var skyShader = Shader.Find("AllGame/Planet/StylizedSkybox");

            if (toonShader == null) toonShader = Shader.Find("Universal Render Pipeline/Lit");
            if (grassShader == null) grassShader = Shader.Find("Universal Render Pipeline/Lit");

            // Skybox Material
            Material skyMat = null;
            if (skyShader != null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, "Assets/_PlanetStudy/Materials/Planet_Skybox.mat");
                RenderSettings.skybox = skyMat;
            }

            // Environment Lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.65f, 0.85f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.70f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.50f, 0.40f);

            // Height Fog
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.fogColor = new Color(0.62f, 0.85f, 0.78f);

            // 2. Main Directional Light (Sun)
            var lightGo = new GameObject("Directional Light (Sun)");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.98f, 0.90f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(38f, 42f, 0f); // Top-right forward lighting matching screenshot

            // 3. Camera Setup matching screenshot
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.transform.position = new Vector3(0f, 1.8f, -4.2f);
            camGo.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

            // 4. Ground Terrain (Curved Stylized Green Slope)
            var groundGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            groundGo.name = "Curved_Ground";
            groundGo.transform.position = new Vector3(0f, 0f, 15f);
            groundGo.transform.localScale = new Vector3(12f, 1f, 12f);
            var groundMat = new Material(grassShader);
            AssetDatabase.CreateAsset(groundMat, "Assets/_PlanetStudy/Materials/Planet_Ground.mat");
            groundGo.GetComponent<Renderer>().sharedMaterial = groundMat;

            // 5. Stylized Trees (Right side foliage & trunk)
            var treeRoot = new GameObject("Foliage_Trees");
            for (int i = 0; i < 3; i++)
            {
                var tree = new GameObject($"Tree_{i}");
                tree.transform.parent = treeRoot.transform;
                tree.transform.position = new Vector3(3.5f + i * 2.2f, 0f, 4.0f + i * 3.5f);

                // Trunk
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "Trunk";
                trunk.transform.parent = tree.transform;
                trunk.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                trunk.transform.localScale = new Vector3(0.5f, 1.6f, 0.5f);
                var trunkMat = new Material(toonShader);
                trunkMat.SetColor("_BaseColor", new Color(0.48f, 0.32f, 0.22f));
                trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

                // Leaves (Spherical puffy clusters)
                var leavesMat = new Material(toonShader);
                leavesMat.SetColor("_BaseColor", new Color(0.18f, 0.52f, 0.32f));
                leavesMat.SetColor("_ShadowColor", new Color(0.10f, 0.35f, 0.25f));

                for (int c = 0; c < 4; c++)
                {
                    var cluster = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    cluster.name = $"LeafCluster_{c}";
                    cluster.transform.parent = tree.transform;
                    float angle = c * 90f * Mathf.Deg2Rad;
                    cluster.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.8f, 3.2f + (c % 2) * 0.5f, Mathf.Sin(angle) * 0.8f);
                    cluster.transform.localScale = Vector3.one * (1.6f + (c % 2) * 0.4f);
                    cluster.GetComponent<Renderer>().sharedMaterial = leavesMat;
                }
            }

            // 6. Character Placeholder (2.5-head Chibi avatar matching screenshot pose & colors)
            var charRoot = new GameObject("Player_Character");
            charRoot.transform.position = new Vector3(0f, 0f, 0f);

            // Head (Chibi large round head)
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.parent = charRoot.transform;
            head.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            head.transform.localScale = new Vector3(0.72f, 0.70f, 0.68f);
            var headMat = new Material(toonShader);
            headMat.SetColor("_BaseColor", new Color(1.0f, 0.92f, 0.88f)); // Anime skin tone
            headMat.SetColor("_ShadowColor", new Color(0.92f, 0.80f, 0.78f));
            head.GetComponent<Renderer>().sharedMaterial = headMat;

            // Hair (Brown bob hairstyle)
            var hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hair.name = "Hair";
            hair.transform.parent = charRoot.transform;
            hair.transform.localPosition = new Vector3(0f, 1.35f, -0.05f);
            hair.transform.localScale = new Vector3(0.82f, 0.75f, 0.78f);
            var hairMat = new Material(toonShader);
            hairMat.SetColor("_BaseColor", new Color(0.45f, 0.28f, 0.20f)); // Tea-brown hair
            hairMat.SetColor("_ShadowColor", new Color(0.32f, 0.18f, 0.12f));
            hair.GetComponent<Renderer>().sharedMaterial = hairMat;

            // Torso (Cyan/Blue-grey knit vest over white sport sweater)
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body_Vest";
            body.transform.parent = charRoot.transform;
            body.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            body.transform.localScale = new Vector3(0.42f, 0.42f, 0.35f);
            var bodyMat = new Material(toonShader);
            bodyMat.SetColor("_BaseColor", new Color(0.35f, 0.48f, 0.55f)); // Cyan-grey knit vest
            bodyMat.SetColor("_ShadowColor", new Color(0.22f, 0.32f, 0.38f));
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            // Legs (Black tights & dark skirt)
            var skirt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            skirt.name = "Skirt";
            skirt.transform.parent = charRoot.transform;
            skirt.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            skirt.transform.localScale = new Vector3(0.45f, 0.12f, 0.42f);
            var skirtMat = new Material(toonShader);
            skirtMat.SetColor("_BaseColor", new Color(0.18f, 0.20f, 0.24f));
            skirt.GetComponent<Renderer>().sharedMaterial = skirtMat;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[PlanetSceneBuilder] 星布谷地还原场景已成功生成至: {ScenePath}");
        }
    }
}

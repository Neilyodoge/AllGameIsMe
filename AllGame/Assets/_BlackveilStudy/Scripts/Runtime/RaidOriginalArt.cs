using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Creates runtime visuals from meshes and images extracted from the game build.</summary>
    public static class RaidOriginalArt
    {
        public static RaidVisualCatalog RequireCatalog()
        {
            RaidVisualCatalog catalog = RaidVisualCatalog.Instance;
            if (catalog == null)
                throw new InvalidOperationException("RaidVisualCatalog with original art is required");
            return catalog;
        }

        public static GameObject MeshVisual(string name, Transform parent, Mesh mesh,
            Material material)
        {
            if (mesh == null || material == null)
                throw new InvalidOperationException("Original mesh and material are required: " + name);
            GameObject visual = new GameObject(name);
            visual.transform.SetParent(parent, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            visual.AddComponent<MeshRenderer>().sharedMaterial = material;
            return visual;
        }

        public static Material Material(Texture2D texture, Color tint,
            bool transparent = false, bool lit = false)
        {
            if (texture == null)
                throw new InvalidOperationException("Original texture is required");
            Shader shader = lit ? Shader.Find("Universal Render Pipeline/Lit") :
                Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find(lit ? "Standard" : "Unlit/Transparent");
            Material material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.color = tint;
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            return material;
        }

        public static GameObject GroundCircle(string name, Vector3 position,
            float radius, Texture2D texture, Color tint)
        {
            RaidVisualCatalog catalog = RequireCatalog();
            GameObject root = new GameObject(name);
            root.transform.position = position;
            Material material = Material(texture, tint, true);
            MeshVisual("Original Circle VFX", root.transform, catalog.CircleMesh, material)
                .transform.localScale = new Vector3(radius / 10f, 1f, radius / 10f);
            return root;
        }
    }
}

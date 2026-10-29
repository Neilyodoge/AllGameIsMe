using System;
using UnityEngine;

namespace CultOfTheLambStudy
{
    [Serializable] public sealed class CultRendererBinding
    {
        public Renderer renderer;
        public string[] materialKeys;
        public bool sourceEnabled;
    }

    [ExecuteAlways, DefaultExecutionOrder(-10000)]
    public sealed class CultOriginalRenderBindings : MonoBehaviour
    {
        public CultRendererBinding[] bindings = Array.Empty<CultRendererBinding>();
        private void OnEnable() { if (bindings.Length > 0) Apply(); }

        public void Apply()
        {
            CultOriginalMaterials.SetSourceGlobals();
            foreach (var binding in bindings)
            {
                if (binding.renderer == null) continue;
                var materials = new Material[binding.materialKeys.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = CultOriginalMaterials.Get(binding.materialKeys[i]);
                binding.renderer.sharedMaterials = materials;
                binding.renderer.enabled = binding.sourceEnabled;
            }
        }
    }
}

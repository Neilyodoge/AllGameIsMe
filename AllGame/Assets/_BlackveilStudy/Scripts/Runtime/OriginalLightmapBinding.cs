using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Prefab-safe storage for the source renderer's baked UV transform.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class OriginalLightmapBinding : MonoBehaviour
    {
        [SerializeField] private int index = -1;
        [SerializeField] private Vector4 scaleOffset = new Vector4(1f, 1f, 0f, 0f);

        public void SetSource(int sourceIndex, Vector4 sourceOffset)
        {
            index = sourceIndex;
            scaleOffset = sourceOffset;
        }

        public void Apply()
        {
            if (index < 0) return;
            MeshRenderer renderer = GetComponent<MeshRenderer>();
            renderer.lightmapIndex = index;
            renderer.lightmapScaleOffset = scaleOffset;
        }
    }
}

using System;
using UnityEngine;

namespace DuckovStudy
{
    // SodaPointLight forward contribution, reconstructed from globalgamemanagers.assets/89 DXBC.
    // Evaluated against this game's surfaces so ForwardOnly objects also receive the light.
    [ExecuteAlways]
    public sealed class DuckovOriginalLights : MonoBehaviour
    {
        [Serializable]
        public struct SourceLight
        {
            public int sourcePathId;
            public Transform volume;
            public Color color;
            public float hardness, fallOff;
            public bool environmentTint;
        }

        public SourceLight[] lights = Array.Empty<SourceLight>();
        public Color environmentTint = Color.white;
        private const int Capacity = 64;
        private readonly Matrix4x4[] matrices = new Matrix4x4[Capacity];
        private readonly Vector4[] positions = new Vector4[Capacity];
        private readonly Vector4[] colors = new Vector4[Capacity];
        private readonly Vector4[] parameters = new Vector4[Capacity];

        private void OnEnable() { Refresh(); }
        private void OnDisable() { Shader.SetGlobalInt("_DuckovLightCount",0); }
        private void OnValidate() { Refresh(); }

        public void Refresh()
        {
            int count=0;
            foreach(var light in lights)
            {
                if(!light.volume||!light.volume.gameObject.activeInHierarchy||count>=Capacity)continue;
                matrices[count]=light.volume.worldToLocalMatrix;
                positions[count]=light.volume.position;
                colors[count]=light.color;
                parameters[count]=new Vector4(light.hardness,light.fallOff,light.environmentTint?1:0,0);
                count++;
            }
            Shader.SetGlobalMatrixArray("_DuckovLightMatrices",matrices);
            Shader.SetGlobalVectorArray("_DuckovLightPositions",positions);
            Shader.SetGlobalVectorArray("_DuckovLightColors",colors);
            Shader.SetGlobalVectorArray("_DuckovLightParameters",parameters);
            Shader.SetGlobalColor("_DuckovLightEnvironment",environmentTint);
            Shader.SetGlobalInt("_DuckovLightCount",count);
        }
    }
}

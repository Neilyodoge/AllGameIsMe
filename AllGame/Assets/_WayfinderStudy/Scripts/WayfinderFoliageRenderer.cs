using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace WayfinderStudy
{
    /// <summary>Draws original Highlands point instances without creating 145,000 GameObjects.</summary>
    [ExecuteAlways]
    public sealed class WayfinderFoliageRenderer : MonoBehaviour
    {
        [Serializable]
        public sealed class Group
        {
            public string source;
            public Mesh mesh;
            public Material[] materials;
            public int offset;
            public int count;
        }

        public TextAsset originalTransforms;
        public Group[] groups = Array.Empty<Group>();

        private sealed class Batch
        {
            public Matrix4x4[] matrices;
            public int count;
        }

        private List<Batch>[] batches;

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Draw;
            Rebuild();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            batches = null;
        }

        private void OnValidate()
        {
            batches = null;
        }

        private void Rebuild()
        {
            if (originalTransforms == null || groups == null)
                return;
            byte[] bytes = originalTransforms.bytes;
            if (bytes.Length % 40 != 0)
                throw new InvalidDataException("OL01 植被变换数据长度不正确。");
            batches = new List<Batch>[groups.Length];
            using (var reader = new BinaryReader(new MemoryStream(bytes, false)))
            {
                for (int groupIndex = 0; groupIndex < groups.Length; groupIndex++)
                {
                    Group group = groups[groupIndex];
                    var list = new List<Batch>();
                    batches[groupIndex] = list;
                    if (group == null || group.mesh == null || group.count <= 0)
                        continue;
                    if ((long)(group.offset + group.count) * 40 > bytes.Length)
                        throw new InvalidDataException("OL01 植被组超出了原版变换数据范围。");
                    reader.BaseStream.Position = (long)group.offset * 40;
                    int remaining = group.count;
                    while (remaining > 0)
                    {
                        int count = Mathf.Min(1023, remaining);
                        var batch = new Batch { matrices = new Matrix4x4[count], count = count };
                        for (int i = 0; i < count; i++)
                        {
                            float x = reader.ReadSingle();
                            float y = reader.ReadSingle();
                            float z = reader.ReadSingle();
                            float w = reader.ReadSingle();
                            float qx = reader.ReadSingle();
                            float qy = reader.ReadSingle();
                            float qz = reader.ReadSingle();
                            float sx = reader.ReadSingle();
                            float sy = reader.ReadSingle();
                            float sz = reader.ReadSingle();
                            // USD is Z-up in centimetres. Unity is Y-up in metres.
                            var position = new Vector3(x * 0.01f, z * 0.01f, y * 0.01f);
                            var rotation = new Quaternion(-qx, -qz, -qy, w);
                            // The source stores quantized quaternions. Unity's TRS requires unit length.
                            float rotationLength = Mathf.Sqrt(rotation.x * rotation.x + rotation.y * rotation.y +
                                rotation.z * rotation.z + rotation.w * rotation.w);
                            if (rotationLength > 0.0001f)
                            {
                                float inverseLength = 1f / rotationLength;
                                rotation.x *= inverseLength;
                                rotation.y *= inverseLength;
                                rotation.z *= inverseLength;
                                rotation.w *= inverseLength;
                            }
                            else rotation = Quaternion.identity;
                            var scale = new Vector3(sx, sz, sy);
                            batch.matrices[i] = transform.localToWorldMatrix * Matrix4x4.TRS(position, rotation, scale);
                        }
                        list.Add(batch);
                        remaining -= count;
                    }
                }
            }
        }

        private void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (!isActiveAndEnabled || camera == null || originalTransforms == null || groups == null)
                return;
            if (batches == null || batches.Length != groups.Length)
                Rebuild();
            if (batches == null)
                return;
            for (int i = 0; i < groups.Length; i++)
            {
                Group group = groups[i];
                if (group == null || group.mesh == null || group.materials == null)
                    continue;
                for (int submesh = 0; submesh < group.mesh.subMeshCount && submesh < group.materials.Length; submesh++)
                {
                    Material material = group.materials[submesh];
                    if (material == null || !material.enableInstancing)
                        continue;
                    foreach (Batch batch in batches[i])
                        Graphics.DrawMeshInstanced(group.mesh, submesh, material, batch.matrices, batch.count,
                            null, ShadowCastingMode.On, true, gameObject.layer, camera);
                }
            }
        }
    }
}

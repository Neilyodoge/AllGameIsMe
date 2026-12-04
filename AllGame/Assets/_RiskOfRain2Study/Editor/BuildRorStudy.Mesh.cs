using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
namespace RiskOfRainStudy { public static partial class BuildRorStudy {
        static Mesh ReadBinaryMesh(string binary)
        {
            string path = Generated + "/Meshes/" + Name(binary) + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var stream = new FileStream(binary, FileMode.Open, FileAccess.Read))
            using (var reader = new BinaryReader(stream))
            {
                if (reader.ReadUInt32() != 0x314D5642)
                    throw new InvalidDataException("Invalid source mesh binary: " + binary);
                int vertexCount = reader.ReadInt32();
                int subMeshCount = reader.ReadInt32();
                int flags = reader.ReadInt32();
                if (vertexCount < 1 || vertexCount > 10000000 ||
                    subMeshCount < 1 || subMeshCount > 10000)
                    throw new InvalidDataException("Invalid source mesh size: " + binary);
                var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
                if (vertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;
                var vertices = new Vector3[vertexCount];
                for (int i = 0; i < vertexCount; i++)
                    vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                mesh.vertices = vertices;
                if ((flags & 1) != 0)
                {
                    var normals = new Vector3[vertexCount];
                    for (int i = 0; i < vertexCount; i++)
                        normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    mesh.normals = normals;
                }
                for (int channel = 0; channel < 2; channel++)
                {
                    int bit = channel == 0 ? 2 : 4;
                    if ((flags & bit) == 0) continue;
                    var uv = new Vector2[vertexCount];
                    for (int i = 0; i < vertexCount; i++)
                        uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    mesh.SetUVs(channel, new List<Vector2>(uv));
                }
                if ((flags & 8) != 0)
                {
                    var tangents = new Vector4[vertexCount];
                    for (int i = 0; i < vertexCount; i++)
                        tangents[i] = new Vector4(reader.ReadSingle(), reader.ReadSingle(),
                            reader.ReadSingle(), reader.ReadSingle());
                    mesh.tangents = tangents;
                }
                if ((flags & 16) != 0)
                {
                    var colors = new Color[vertexCount];
                    for (int i = 0; i < vertexCount; i++)
                        colors[i] = new Color(reader.ReadSingle(), reader.ReadSingle(),
                            reader.ReadSingle(), reader.ReadSingle());
                    mesh.colors = colors;
                }
                mesh.subMeshCount = subMeshCount;
                for (int sub = 0; sub < subMeshCount; sub++)
                {
                    int count = reader.ReadInt32();
                    if (count < 0 || count % 3 != 0 || count > 30000000)
                        throw new InvalidDataException("Invalid source mesh triangles: " + binary);
                    var triangles = new int[count];
                    for (int i = 0; i < count; i++) triangles[i] = reader.ReadInt32();
                    mesh.SetTriangles(triangles, sub, false);
                }
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
        }
        private static Mesh SliceStaticMesh(Mesh source, int first, int count,
            Matrix4x4 worldToLocal, Matrix4x4 localToWorld, Vector4 lightmapOffset)
        {
            if (first < 0 || count < 1 || first + count > source.subMeshCount)
                return null;
            Vector3[] sourceVertices = source.vertices;
            Vector3[] sourceNormals = source.normals;
            Vector2[] sourceUv = source.uv;
            Vector2[] sourceUv2 = source.uv2;
            Vector4[] sourceTangents = source.tangents;
            Color[] sourceColors = source.colors;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var uv2 = new List<Vector2>();
            var tangents = new List<Vector4>();
            var colors = new List<Color>();
            var indexMap = new Dictionary<int, int>();
            var triangles = new List<int[]>(count);
            for (int sub = first; sub < first + count; sub++)
            {
                int[] original = source.GetTriangles(sub);
                int[] remapped = new int[original.Length];
                for (int i = 0; i < original.Length; i++)
                {
                    int oldIndex = original[i];
                    if (!indexMap.TryGetValue(oldIndex, out int newIndex))
                    {
                        newIndex = vertices.Count;
                        indexMap.Add(oldIndex, newIndex);
                        vertices.Add(worldToLocal.MultiplyPoint3x4(sourceVertices[oldIndex]));
                        if (sourceNormals.Length == sourceVertices.Length)
                            normals.Add(localToWorld.transpose.MultiplyVector(
                                sourceNormals[oldIndex]).normalized);
                        if (sourceUv.Length == sourceVertices.Length)
                            uv.Add(sourceUv[oldIndex]);
                        if (sourceUv2.Length == sourceVertices.Length)
                        {
                            // Unity's static batching has already baked LightmapST into UV2.
                            // Restore the mesh-local UV before the renderer applies the original ST.
                            if (Mathf.Abs(lightmapOffset.x) < 1e-8f || Mathf.Abs(lightmapOffset.y) < 1e-8f)
                                throw new InvalidDataException("Source lightmap scale is zero");
                            Vector2 atlasUv = sourceUv2[oldIndex];
                            uv2.Add(new Vector2((atlasUv.x - lightmapOffset.z) / lightmapOffset.x,
                                (atlasUv.y - lightmapOffset.w) / lightmapOffset.y));
                        }
                        if (sourceTangents.Length == sourceVertices.Length)
                        {
                            Vector3 direction = worldToLocal.MultiplyVector(sourceTangents[oldIndex]);
                            direction.Normalize();
                            tangents.Add(new Vector4(direction.x, direction.y, direction.z,
                                sourceTangents[oldIndex].w));
                        }
                        if (sourceColors.Length == sourceVertices.Length)
                            colors.Add(sourceColors[oldIndex]);
                    }
                    remapped[i] = newIndex;
                }
                triangles.Add(remapped);
            }
            var result = new Mesh();
            if (vertices.Count > 65535)
                result.indexFormat = IndexFormat.UInt32;
            result.SetVertices(vertices);
            result.subMeshCount = count;
            for (int sub = 0; sub < count; sub++)
                result.SetTriangles(triangles[sub], sub, false);
            if (normals.Count == vertices.Count) result.SetNormals(normals);
            else result.RecalculateNormals();
            if (uv.Count == vertices.Count) result.SetUVs(0, uv);
            if (uv2.Count == vertices.Count) result.SetUVs(1, uv2);
            if (tangents.Count == vertices.Count) result.SetTangents(tangents);
            if (colors.Count == vertices.Count) result.SetColors(colors);
            result.RecalculateBounds();
            return result;
        }
}}

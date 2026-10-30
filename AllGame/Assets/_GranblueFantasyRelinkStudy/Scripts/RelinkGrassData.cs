using System;
using UnityEngine;

namespace GranblueStudy {
[CreateAssetMenu(menuName="碧蓝幻想/原版草地实例")]
public sealed class RelinkGrassData:ScriptableObject {
 public string sourceFile,sourceSha256;
 public int disabledSourceInstances;
 public Batch[] batches=Array.Empty<Batch>();
 [Serializable] public sealed class Batch {
  public string sourceGroup,model;
  public Mesh mesh;
  public Material material;
  public Bounds bounds;
  public Matrix4x4[] matrices;
  public Vector4[] colors,paintColors;
  public int[] sourceIndices;
 }
}
}

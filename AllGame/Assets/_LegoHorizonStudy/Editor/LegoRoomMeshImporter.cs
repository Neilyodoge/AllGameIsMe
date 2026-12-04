using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace LegoHorizonStudy.Editor {
[ScriptedImporter(2,"lhmesh")]
public sealed class LegoRoomMeshImporter : ScriptedImporter {
 static float[] Floats(BinaryReader r,int n){var v=new float[n];Buffer.BlockCopy(r.ReadBytes(n*4),0,v,0,n*4);return v;}
 public override void OnImportAsset(AssetImportContext ctx){
 using(var r=new BinaryReader(File.OpenRead(ctx.assetPath))){
 if(r.ReadInt32()!=2)throw new InvalidDataException(ctx.assetPath);
 int parts=r.ReadInt32();bool skin=r.ReadInt32()!=0;
 var bricks=new List<Vector2>();var pos=new List<Vector3>();var nor=new List<Vector3>();var uv=new List<Vector2>();var col=new List<Color32>();var weights=new List<BoneWeight>();var indices=new List<int[]>();
 for(int k=0;k<parts;k++){
 int n=r.ReadInt32(),ic=r.ReadInt32(),offset=pos.Count;
 var p=Floats(r,n*3);var no=Floats(r,n*3);var u=Floats(r,n*2);var c=r.ReadBytes(n*4);
 for(int i=0;i<n;i++){int j=i*3;pos.Add(new Vector3(p[j],p[j+1],p[j+2]));nor.Add(new Vector3(no[j],no[j+1],no[j+2]));uv.Add(new Vector2(u[2*i],u[2*i+1]));col.Add(new Color32(c[i*4],c[i*4+1],c[i*4+2],c[i*4+3]));}
 var ix=new int[ic];Buffer.BlockCopy(r.ReadBytes(ic*4),0,ix,0,ic*4);for(int i=0;i<ic;i++)ix[i]+=offset;indices.Add(ix);var brick=Floats(r,n);foreach(float id in brick)bricks.Add(new Vector2(id,0));
 if(skin){var b=new ushort[n*4];Buffer.BlockCopy(r.ReadBytes(n*8),0,b,0,n*8);var w=Floats(r,n*4);for(int i=0;i<n;i++){int j=4*i;weights.Add(new BoneWeight{boneIndex0=b[j],boneIndex1=b[j+1],boneIndex2=b[j+2],boneIndex3=b[j+3],weight0=w[j],weight1=w[j+1],weight2=w[j+2],weight3=w[j+3]});}}
 }
 var mesh=new Mesh{name=Path.GetFileNameWithoutExtension(ctx.assetPath),indexFormat=pos.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
 mesh.SetVertices(pos);mesh.SetNormals(nor);mesh.SetUVs(0,uv);mesh.SetUVs(1,bricks);mesh.SetColors(col);mesh.subMeshCount=parts;
 for(int i=0;i<parts;i++)mesh.SetTriangles(indices[i],i,false);
 if(skin){int n=r.ReadInt32();var bind=new Matrix4x4[n];for(int k=0;k<n;k++)for(int i=0;i<4;i++)for(int j=0;j<4;j++)bind[k][i,j]=r.ReadSingle();mesh.bindposes=bind;mesh.boneWeights=weights.ToArray();}
 mesh.RecalculateBounds();ctx.AddObjectToAsset("geometry",mesh);ctx.SetMainObject(mesh);
 }}
}}

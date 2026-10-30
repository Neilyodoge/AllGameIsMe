using UnityEditor;
namespace GranblueStudy {
// Configure source files before their first import to avoid a second full import pass.
public sealed class RelinkAssetPostprocessor:AssetPostprocessor {
 void OnPreprocessModel(){if(!assetPath.StartsWith("Assets/_GranblueFantasyRelinkStudy"+"/Art/"))return;var m=(ModelImporter)assetImporter;m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;m.animationType=ModelImporterAnimationType.Legacy;m.importAnimation=assetPath.Contains("/Motions/");m.preserveHierarchy=true;m.isReadable=true;m.importCameras=false;m.importLights=false;m.animationCompression=ModelImporterAnimationCompression.Off;m.importNormals=ModelImporterNormals.Import;m.importTangents=ModelImporterTangents.CalculateMikk;}
 void OnPreprocessTexture(){if(!assetPath.StartsWith("Assets/_GranblueFantasyRelinkStudy"+"/Art/Textures/"))return;var t=(TextureImporter)assetImporter;bool normal=assetPath.Contains("_nrml")||assetPath.Contains("_nrm");bool data=normal||assetPath.Contains("_msk")||assetPath.Contains("mask")||assetPath.Contains("_mro")||assetPath.Contains("lut");t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;t.sRGBTexture=!data;t.mipmapEnabled=true;t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.CompressedHQ;t.alphaSource=TextureImporterAlphaSource.FromInput;t.flipGreenChannel=normal;}
}
}

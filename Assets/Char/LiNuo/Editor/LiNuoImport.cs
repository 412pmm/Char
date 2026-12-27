using UnityEngine;
using UnityEditor;
namespace Char.Rendering.Editor
{
    // 限制到本案例，其他角色可以按相同贴图约定设置自己的导入参数。
    sealed class LiNuoImport : AssetPostprocessor
    {
        const string Root = "Assets/Char/LiNuo/";
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root+"Textures/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            bool ramp = assetPath.EndsWith("_RD.png");
            t.sRGBTexture = ramp || assetPath.EndsWith("_D.png");
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = false;
            t.mipmapEnabled = !ramp;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
        }
        void OnPreprocessModel()
        {
            if (assetPath != Root+"Model/LiNuo.fbx") return;
            var m = (ModelImporter)assetImporter;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.importBlendShapes = true;
            m.importBlendShapeNormals = ModelImporterNormals.None;
            m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.Generic;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }
    }
}
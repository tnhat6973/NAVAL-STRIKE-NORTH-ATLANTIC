#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class NavalTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Textures/")) return;
        var importer=(TextureImporter)assetImporter;
        importer.mipmapEnabled=true;
        importer.wrapMode=TextureWrapMode.Repeat;
        importer.anisoLevel=6;
        importer.maxTextureSize=2048; // 4K original maps retained; change to 4096 for maximum detail on strong GPUs.
        importer.textureCompression=TextureImporterCompression.CompressedHQ;
        if (assetPath.EndsWith("_normal.png"))
        {
            importer.textureType=TextureImporterType.NormalMap;
            importer.sRGBTexture=false;
        }
        else
        {
            importer.textureType=TextureImporterType.Default;
            importer.sRGBTexture=!assetPath.EndsWith("_metallic.png");
        }
    }
}
#endif

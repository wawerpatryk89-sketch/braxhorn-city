using UnityEditor;
using UnityEngine;

public sealed class BraxArena2Import : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BraxArena2Blender.Src,System.StringComparison.Ordinal)) return;
        var t=(TextureImporter)assetImporter;
        bool n=assetPath.EndsWith("_NormalGL.jpg"),a=assetPath.EndsWith("_Mask.png"),siatka=assetPath.EndsWith("/wire.png");
        t.textureType=n?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.sRGBTexture=!n && !a;
        t.wrapMode=TextureWrapMode.Repeat;
        t.filterMode=FilterMode.Trilinear;
        t.anisoLevel=4;
        t.isReadable=false;
        t.maxTextureSize=1024;
        t.mipmapEnabled=true;
        t.streamingMipmaps=true;
        if (siatka)
        {
            t.alphaIsTransparency=true;
            t.mipMapsPreserveCoverage=true;
            t.alphaTestReferenceValue=.29f;
        }
        var p=t.GetPlatformTextureSettings("Android");
        p.overridden=true;
        p.maxTextureSize=1024;
        p.format=n || a || siatka ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC2_RGB4;
        p.compressionQuality=100;
        t.SetPlatformTextureSettings(p);
    }
}

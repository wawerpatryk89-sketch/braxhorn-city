using System;
using UnityEditor;

// Same owner GIF, framing and Android compression as Miasto Mistrzów 8cbdff56.
// Only this premultiplied sheet needs custom UVs and must retain edge colours.
public sealed class BraxObozOgniskoImport : AssetPostprocessor
{
    public const string Atlas = "Assets/Source/Prywatne/Oboz/Ognisko/ogien_klatki.png";
    public override int GetPostprocessOrder() => 200; // after BraxObozImport
    public override uint GetVersion() => 1;
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Equals(Atlas, StringComparison.Ordinal)) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.textureShape = TextureImporterShape.Texture2D;
        t.sRGBTexture = true;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = false;
        t.mipmapEnabled = true;
        t.streamingMipmaps = false; // UVs are remapped in the shader
        t.isReadable = false;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.filterMode = UnityEngine.FilterMode.Trilinear;
        t.npotScale = TextureImporterNPOTScale.None;
        t.maxTextureSize = 1024;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        var android = t.GetPlatformTextureSettings("Android");
        android.name = "Android";
        android.overridden = true;
        android.maxTextureSize = 1024;
        android.format = TextureImporterFormat.ASTC_5x5;
        android.compressionQuality = 100;
        t.SetPlatformTextureSettings(android);
    }
}

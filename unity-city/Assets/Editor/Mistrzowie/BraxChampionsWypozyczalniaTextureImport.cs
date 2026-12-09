using System;
using UnityEditor;

// The rental office's pictures of our boats (BraxChampionsWypozyczalnia.ObrazyLodzi; owner 9.12.2026 18:13 "obrazki ... jakie mamy
// łodzie i motorówki. Jachty"): photographs rendered from the marina's own models (unity-tools/mistrzowie/wypozyczalnia/
// obrazy_lodzi.py), 1536 x 1024. Prints on a wall: sRGB, mipmapped with a little anisotropy (seen at an angle across the room),
// clamped, kept at their size (no power-of-two rescale), ASTC 6x6 on Android (~0.6 MB each with the mips).
public sealed class BraxChampionsWypozyczalniaTextureImport : AssetPostprocessor
{
    public const string Folder = "Assets/Source/Mistrzowie/Wypozyczalnia/";
    public override uint GetVersion() => 1;
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(Folder, StringComparison.Ordinal)) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.textureShape = TextureImporterShape.Texture2D;
        t.sRGBTexture = true;
        t.mipmapEnabled = true;
        t.isReadable = false;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.anisoLevel = 4;
        t.npotScale = TextureImporterNPOTScale.None;
        t.maxTextureSize = 2048;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        var android = t.GetPlatformTextureSettings("Android");
        android.name = "Android";
        android.overridden = true;
        android.maxTextureSize = 2048;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.compressionQuality = 100;
        t.SetPlatformTextureSettings(android);
    }
}

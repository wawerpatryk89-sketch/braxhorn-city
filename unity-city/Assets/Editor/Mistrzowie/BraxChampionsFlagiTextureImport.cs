using System;
using UnityEditor;

// The city's flags (BraxChampionsFlagi; owner 9.12.2026 19:47 "każda flaga ma powiewać"): cloth pictures seen from both sides at
// every angle while they wave - sRGB, mipmapped, anisotropy 4, clamped (no bleed from the opposite edge at the hoist), their
// alpha kept (a swallowtail may cut one), no power-of-two rescale, at most 1024 on Android (a flag is metres, not a wall),
// ASTC 6x6.
public sealed class BraxChampionsFlagiTextureImport : AssetPostprocessor
{
    public const string Folder = BraxChampionsFlagi.Folder;
    // 10.12 the owner's own flags (his encrypted pack braxhorn-mistrzowie-flagi-20261210, staged by install_owner_media.py)
    public const string Wlasne = BraxChampionsFlagi.Wlasne;
    public override uint GetVersion() => 2;
    void OnPreprocessTexture()
    {
        string p = assetPath.Replace('\\', '/');
        if (!p.StartsWith(Folder, StringComparison.Ordinal) && !p.StartsWith(Wlasne, StringComparison.Ordinal)) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.textureShape = TextureImporterShape.Texture2D;
        t.sRGBTexture = true;
        t.mipmapEnabled = true;
        t.isReadable = false;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.anisoLevel = 4;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.npotScale = TextureImporterNPOTScale.None;
        t.maxTextureSize = 2048;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        var android = t.GetPlatformTextureSettings("Android");
        android.name = "Android";
        android.overridden = true;
        android.maxTextureSize = 1024;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.compressionQuality = 100;
        t.SetPlatformTextureSettings(android);
    }
}

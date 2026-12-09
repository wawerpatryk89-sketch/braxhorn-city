using System;
using UnityEditor;

// The beach fire's flames (BraxChampionsOgnisko, Braxhorn/Ognisko): the owner's own fire (9.12.2026 17:26, his animated GIF)
// as a 4 x 3 flipbook, 960 x 960, his flames keyed off his white ground and PREMULTIPLIED (unity-tools/mistrzowie/ognisko/
// ogien_wlasciciela.py; installed from the encrypted pack braxhorn-mistrzowie-ognisko-20261209 by install_owner_media.py).
// sRGB, its alpha as it is (not "alpha is transparency": the colour under a thin edge is already its light), mipmapped
// (calm from afar), clamped (each frame its own cell), kept at full size, ASTC 5x5 on Android (~0.5 MB).
public sealed class BraxChampionsOgniskoTextureImport : AssetPostprocessor
{
    public const string Folder = "Assets/Source/Mistrzowie/OgniskoWlasciciel/";
    public override uint GetVersion() => 1;
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(Folder, StringComparison.Ordinal)) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.textureShape = TextureImporterShape.Texture2D;
        t.sRGBTexture = true;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = false;
        t.mipmapEnabled = true;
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

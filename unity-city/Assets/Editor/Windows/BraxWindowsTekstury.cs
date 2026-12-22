#if BRAX_WINDOWS
using UnityEditor;
using UnityEngine;

// TEKSTURY NA KOMPUTER (właściciel 22.12.2026: „wszystkie tekstury zajebiste”). Ograniczenia rozmiaru wykonawcy są tylko dla Androida, więc komputer dostaje
// pełny rozmiar. Tu dochodzi najlepsza kompresja kart PC (BC7: bez kostek i schodków na przejściach barw, BC5 dla wypukłości). Rodzaju tekstury nie zmieniamy.
public sealed class BraxWindowsTekstury : AssetPostprocessor
{
    public override int GetPostprocessOrder() => 900;      // po ustawieniach wykonawcy
    public override uint GetVersion() => 1;

    void OnPreprocessTexture()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 || !(assetImporter is TextureImporter t) || assetPath.StartsWith("Assets/Windows/")) return;
        if (t.textureShape != TextureImporterShape.Texture2D || t.textureCompression == TextureImporterCompression.Uncompressed || t.isReadable) return;
        bool wyp = t.textureType == TextureImporterType.NormalMap; if (!wyp && t.textureType != TextureImporterType.Default) return;
        var p = t.GetPlatformTextureSettings("Standalone"); if (p.overridden) return;
        p.name = "Standalone"; p.overridden = true; p.maxTextureSize = t.maxTextureSize; p.format = wyp ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7; p.compressionQuality = (int)TextureCompressionQuality.Fast; t.SetPlatformTextureSettings(p);
    }
}
#endif

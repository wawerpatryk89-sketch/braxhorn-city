using System;
using UnityEditor;

// Mapy kierowcy w oryginalnych 2048 px (napis BRAXHORN na koszuli musi być czytelny); jak u kucharki.
public sealed class BraxObozKierowcaImport : AssetPostprocessor
{
    const string Root = "Assets/Source/Rocketbox/Avatars/Male_Adult_14/";
    public override int GetPostprocessOrder() => 211;
    public override uint GetVersion() => 1;
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 2048;
        foreach (var platform in new[] { "Android", "WebGL" })
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            settings.name = platform; settings.overridden = true; settings.maxTextureSize = 2048;
            importer.SetPlatformTextureSettings(settings);
        }
    }
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
        var importer = (ModelImporter)assetImporter;
        importer.importBlendShapes = true;
    }
}

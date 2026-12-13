using System;
using UnityEditor;

// Original Rocketbox chef maps are 2048 px. The shared city importer runs
// first; override only this owner's camp chef, preserving those source pixels.
public sealed class BraxObozChefImport : AssetPostprocessor
{
    const string Root="Assets/Source/Rocketbox/Avatars/Chef_Female_01/";
    public override int GetPostprocessOrder()=>210;
    public override uint GetVersion()=>1;

    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith(Root,StringComparison.Ordinal))return;
        var importer=(TextureImporter)assetImporter;
        importer.maxTextureSize=2048;
        foreach(var platform in new[]{"Android","WebGL"})
        {
            var settings=importer.GetPlatformTextureSettings(platform);
            settings.name=platform;settings.overridden=true;settings.maxTextureSize=2048;
            importer.SetPlatformTextureSettings(settings);
        }
    }
}

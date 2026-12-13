using System;
using UnityEditor;
using UnityEngine;

namespace Braxhorn.Arrival
{
    // Scoped to the isolated film source folder. Original camp/game importers are not loaded.
    public sealed class ArrivalSourceImport : AssetPostprocessor
    {
        const string Root = "Assets/ArrivalSource/";
        public override uint GetVersion() => 1;
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var m = (ModelImporter)assetImporter;
            bool trainer = assetPath.StartsWith(Root + "Trainer/", StringComparison.Ordinal);
            bool driver = assetPath.StartsWith(Root + "Driver/", StringComparison.Ordinal);
            if (!trainer && !driver) return;
            bool animation = assetPath.Contains("/Animations/");
            m.globalScale = 1; m.useFileScale = true;
            m.importCameras = false; m.importLights = false;
            m.importAnimation = animation; m.optimizeGameObjects = false;
            m.isReadable = true; m.importBlendShapes = trainer;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.resampleCurves = true; m.animationCompression = ModelImporterAnimationCompression.Off;
            if (trainer)
            {
                // Same approved Humanoid setup as BraxObozImport; target is the original trainer V4.
                m.animationType = ModelImporterAnimationType.Human;
                m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.importTangents = ModelImporterTangents.CalculateMikk;
            }
            else
            {
                // Rocketbox driver and its male seated take share the identical Bip01 hierarchy.
                m.animationType = ModelImporterAnimationType.Legacy;
                m.materialImportMode = animation ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                m.materialLocation = ModelImporterMaterialLocation.InPrefab;
            }
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var t = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileName(assetPath).ToLowerInvariant();
            bool normal = n.Contains("normal"), alpha = n.Contains("opacity");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !(normal || n.Contains("roughness") || n.Contains("metallic"));
            t.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            t.alphaIsTransparency = alpha; t.maxTextureSize = 4096;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.mipmapEnabled = true; t.anisoLevel = 4; t.isReadable = false;
        }
    }
}

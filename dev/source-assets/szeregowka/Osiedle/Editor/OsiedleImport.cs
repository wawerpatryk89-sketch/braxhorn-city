using UnityEditor;
using UnityEngine;

namespace Osiedle.Edytor
{
    /// <summary>Ustawienia importu modeli i tekstur z folderu Osiedle.</summary>
    public class OsiedleImport : AssetPostprocessor
    {
        /// <summary>Znacznik w polu userData: plik ma już nasze ustawienia importu.</summary>
        public const string Znacznik = "osiedle1";
        bool Nasze { get { return assetPath.Replace('\\', '/').Contains("/Osiedle/"); } }

        void OnPreprocessModel()
        {
            if (!Nasze) return;
            var m = (ModelImporter)assetImporter;
            if (m.userData != Znacznik) m.globalScale = 1f;
            m.userData = Znacznik; m.useFileScale = true; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None;
            m.importCameras = false; m.importLights = false; m.importBlendShapes = false; m.addCollider = false; m.isReadable = true;
            m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk;
#if UNITY_2019_3_OR_NEWER
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
#endif
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }

        void OnPreprocessTexture()
        {
            if (!Nasze) return;
            var t = (TextureImporter)assetImporter; string p = assetPath.ToLowerInvariant();
            t.userData = Znacznik; t.maxTextureSize = 2048; t.anisoLevel = 8; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Repeat;
            if (p.EndsWith("_n.jpg")) t.textureType = TextureImporterType.NormalMap;
            else if (p.EndsWith("_m.png")) { t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; }
            else { t.textureType = TextureImporterType.Default; t.sRGBTexture = true; if (p.EndsWith("_a.png")) t.alphaIsTransparency = true; }
            if (p.Contains("blat_kamienny")) t.wrapMode = TextureWrapMode.Mirror;
        }
    }
}

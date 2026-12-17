using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BraxWawerFloraMaterialy
{
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Materials";
    const string ShaderPath = "Assets/Mistrzowie/BraxWawerFlora.shader";
    internal const string Zrodlo = "Assets/Source/Mistrzowie/WawerFlora/";
    internal static readonly int[] Id = { 11, 12, 30, 31, 32, 33 };

    internal static string Mapa(int id)
    {
        switch (id)
        {
            case 11: return "TreeLeaf.png";
            case 12: return "Needles.png";
            case 30: return "jolcham_oak_bark_01_Diffuse_2k.jpg";
            case 31: return "pine_bark_Diffuse_2k.jpg";
            case 32: return "Birch.jpg";
            case 33: return "sakura_bark_Diffuse_2k.jpg";
            default: throw new ArgumentOutOfRangeException(nameof(id), id, "Wawer, nieznany materiał drzewa");
        }
    }
    internal static float Prog(int id) => id == 11 ? .35f : id == 12 ? .31f : 0f;

    // Generator przechowuje wspólne referencje dla wszystkich instancji danego typu.
    public static Material Daj(int id)
    {
        string plik = Zrodlo + Mapa(id);
        var mapa = AssetDatabase.LoadAssetAtPath<Texture2D>(plik);
        if (!mapa || mapa.mipmapCount <= 1)
            throw new InvalidOperationException("Wawer, sprawdź import i mipmapy " + plik);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (!shader || shader.name != "Braxhorn/WawerFlora" || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Wawer, sprawdź shader " + ShaderPath);
        BraxChampionsMeshBatch.Folder(Folder);
        string nazwa = "wawer_flora_" + id;
        string cel = Folder + "/" + nazwa + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(cel);
        bool nowy = !mat;
        if (nowy) mat = new Material(shader);
        else if (mat.shader != shader) mat.shader = shader;
        bool lisc = id == 11 || id == 12;
        mat.name = nazwa;
        mat.enableInstancing = true;
        mat.SetTexture("_MainTex", mapa);
        mat.SetFloat("_Cutoff", Prog(id));
        mat.SetFloat("_Leaf", lisc ? 1f : 0f);
        mat.SetFloat("_Cull", (float)(lisc ? CullMode.Off : CullMode.Back));
        mat.renderQueue = (int)(lisc ? RenderQueue.AlphaTest : RenderQueue.Geometry);
        mat.SetOverrideTag("RenderType", lisc ? "TransparentCutout" : "Opaque");
        if (nowy) AssetDatabase.CreateAsset(mat, cel);
        else EditorUtility.SetDirty(mat);
        return mat;
    }
}

// Wyłącznie sześć map z lokalnego katalogu rancza. Nie zmienia innych importów.
public sealed class BraxWawerFloraImport : AssetPostprocessor
{
    public override uint GetVersion() => 1;
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BraxWawerFloraMaterialy.Zrodlo, StringComparison.Ordinal)) return;
        foreach (int id in BraxWawerFloraMaterialy.Id)
        {
            if (assetPath != BraxWawerFloraMaterialy.Zrodlo + BraxWawerFloraMaterialy.Mapa(id)) continue;
            var t = (TextureImporter)assetImporter;
            bool lisc = id == 11 || id == 12;
            t.textureType = TextureImporterType.Default;
            t.textureShape = TextureImporterShape.Texture2D;
            t.sRGBTexture = true;
            t.alphaSource = lisc ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            t.alphaIsTransparency = lisc;
            t.mipmapEnabled = true;
            t.mipMapsPreserveCoverage = lisc;
            if (lisc) t.alphaTestReferenceValue = BraxWawerFloraMaterialy.Prog(id);
            t.npotScale = TextureImporterNPOTScale.None;
            t.wrapMode = lisc ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = lisc ? 2 : 4;
            t.isReadable = false;
            t.streamingMipmaps = false;
            t.maxTextureSize = id == 30 ? 4096 : 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            var a = t.GetPlatformTextureSettings("Android");
            a.name = "Android";
            a.overridden = true;
            a.maxTextureSize = t.maxTextureSize;
            a.format = TextureImporterFormat.ASTC_6x6;
            a.compressionQuality = 100;
            t.SetPlatformTextureSettings(a);
            return;
        }
    }
}

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Owner 7.12 (the Estate moves into Miasto Mistrzów): "I tak samo panoramę. Panoramę tak też do nas zabrać, bo tamtą
// usunąć pizdu i tą zabrać, bo tu u nas się nie nadaje panorama do niczego."
//
// TAKEN: the Estate's panorama - mountains from a real 360 photo (Poly Haven CC0 "Alps Field", the same photo as round
// the Estate). unity-tools/mistrzowie/panorama_miasta.py cuts the city's own strip out of it: the land side only, from the
// valley with the snowy peak and the village with the church (our west), over the long forested ridge (north-west, north)
// and the rocky hill with the tower (north-east) to the valley with the snowy ridge (east). At both ends the mountains come
// down to nothing at the coast: over the sea the horizon stays open. No city silhouette (the Estate's strip has "our city
// behind the tunnel" painted in - inside the city it would make no sense).
// REMOVED: the city's own panorama of 10.11 - the coarse 3D mountain ridges 2-13 km away (BraxChampionsHorizon.FarHeight,
// the "mountains" term). The near land stays: the coast, the headlands, the low hills, the sea to the horizon.
// KEPT: the sky the owner chose on 17.11 (HDR "sunflowers"); the new sky shader (Braxhorn/ChampionsNieboPanorama) draws
// it with the numbers of Unity's Skybox/Panoramic and puts the mountains over it. The water and the glass go on reflecting
// that sky only (no mountains in the reflections).
//
// Without the strip (the photo not fetched, the shader missing or broken) nothing is lost: the sky as before and the 3D
// ridges stay, one DO POPRAWKI line in the build log.
public static class BraxChampionsPanorama
{
    public const string Gory = "Assets/Source/Mistrzowie/Sky/panorama_gory.png";
    public const string Opis = "Assets/Source/Mistrzowie/Sky/panorama_gory.json";
    public const string ShaderName = "Braxhorn/ChampionsNieboPanorama";
    public const string MaterialPath = "Assets/PlayableGenerated/Mistrzowie/Materials/champions_niebo_panorama.mat";
    // the mountains stand on a cylinder round the city's centre: 12 km (world metres) - walking or flying over the city they
    // shift as a landscape that far does; the camera is always inside (the region's far corner is 1.3 km from the centre)
    public const float Promien = 12000f, PoziomHoryzontu = 0f;
    public const float Jasnosc = 1f, Nasycenie = 1f;
    // the air: at the horizon the mountains pale into the scene's fog colour (the far land and the sea end in it), gone by
    // 7 degrees up; above it a light haze of distance on the whole range
    public const float MglaHoryzont = .8f, MglaZasieg = 7f, MglaDal = .2f;
    public const int Wersja = 1;

    [Serializable]
    class Info
    {
        public int wersja, szerokosc, wysokosc;
        public float azymut_od, azymut_szer, elewacja_dol, elewacja_gora, linia_max_st, linia_srednia_lad_st;
        public string zrodlo;
    }

    static bool? zeZdjecia;
    // true when the mountains come from the photo: BraxChampionsHorizon then leaves its 3D ridges out. Asked once per Unity
    // process (the far land asks for every vertex). The sky is made before the far land (BraxChampionsExplorer.AddDaylight),
    // so a strip that could not be put in the sky (Create returned null) keeps the 3D ridges.
    public static bool ZeZdjecia
    {
        get
        {
            if (zeZdjecia == null) zeZdjecia = File.Exists(Gory) && File.Exists(Opis) && Shader.Find(ShaderName) != null;
            return zeZdjecia.Value;
        }
    }

    // the region's sky with the mountains over it, or null (the plain HDR sky and the 3D ridges stay)
    public static Material Create(Material hdrSky)
    {
        var m = Zrob(hdrSky);
        zeZdjecia = m != null;
        return m;
    }

    static Material Zrob(Material hdrSky)
    {
        if (!hdrSky) return null;
        if (!File.Exists(Gory) || !File.Exists(Opis))
        {
            BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_BRAK " + Gory + " (unity-tools/mistrzowie/panorama_miasta.py): niebo bez gór ze zdjęcia, zostają stare góry 3D");
            return null;
        }
        var shader = Shader.Find(ShaderName);
        if (!shader || ShaderUtil.ShaderHasError(shader))
        {
            BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_SHADER " + ShaderName + (shader ? " ma błąd" : " brak") + ": niebo bez gór ze zdjęcia");
            return null;
        }
        var info = new Info();
        try { JsonUtility.FromJsonOverwrite(File.ReadAllText(Opis), info); }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_OPIS " + Opis + ": " + e.Message); return null; }
        if (info.wersja != Wersja || info.azymut_szer <= 0f || info.elewacja_gora <= info.elewacja_dol)
        {
            BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_OPIS " + Opis + ": wersja " + info.wersja + " (potrzebna " + Wersja + ") albo zły zakres");
            return null;
        }
        AssetDatabase.ImportAsset(Gory, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(Gory) as TextureImporter;
        if (imp == null) { BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_IMPORT " + Gory); return null; }
        // the sky is always magnified on screen: no mip maps (a global mip limit on the phone must not blur it), full width
        imp.textureType = TextureImporterType.Default; imp.textureShape = TextureImporterShape.Texture2D;
        imp.npotScale = TextureImporterNPOTScale.None; imp.sRGBTexture = true;
        imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = false;
        imp.mipmapEnabled = false; imp.isReadable = false;
        imp.wrapModeU = TextureWrapMode.Clamp; imp.wrapModeV = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Bilinear;
        imp.maxTextureSize = 4096; imp.textureCompression = TextureImporterCompression.CompressedHQ;
        foreach (var platform in new[] { "Android", "iPhone" })
        {
            var s = imp.GetPlatformTextureSettings(platform);
            s.name = platform; s.overridden = true; s.maxTextureSize = 4096; s.format = TextureImporterFormat.ASTC_4x4;
            imp.SetPlatformTextureSettings(s);
        }
        imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Gory);
        if (!tex) { BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_IMPORT " + Gory); return null; }

        float k = BraxClaudeOsiedle.K;
        var m = new Material(shader) { name = "Champions sky + mountain panorama | " + hdrSky.name };
        // the sky itself: the same texture and numbers as the Skybox/Panoramic material (BraxChampionsSky)
        m.SetTexture("_MainTex", hdrSky.GetTexture("_MainTex"));
        if (hdrSky.HasProperty("_Tint")) m.SetColor("_Tint", hdrSky.GetColor("_Tint"));
        m.SetFloat("_Exposure", hdrSky.GetFloat("_Exposure"));
        m.SetFloat("_Rotation", hdrSky.GetFloat("_Rotation"));
        m.SetTexture("_Gory", tex); m.SetFloat("_GoryJest", 1f);
        m.SetVector("_GorySrodek", new Vector4(BraxChampionsHorizon.CentreX * k, PoziomHoryzontu, BraxChampionsHorizon.CentreZ * k, 0f));
        m.SetFloat("_GoryPromien", Promien);
        m.SetVector("_GoryZakres", new Vector4(info.azymut_od, info.azymut_szer, info.elewacja_dol, info.elewacja_gora));
        m.SetFloat("_GoryJasnosc", Jasnosc); m.SetFloat("_GoryNasycenie", Nasycenie);
        m.SetColor("_MglaKolor", BraxChampionsHorizon.Fog);
        m.SetFloat("_MglaHoryzont", MglaHoryzont); m.SetFloat("_MglaZasieg", MglaZasieg); m.SetFloat("_MglaDal", MglaDal);
        var old = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (old) { EditorUtility.CopySerialized(m, old); UnityEngine.Object.DestroyImmediate(m); m = old; EditorUtility.SetDirty(m); }
        else AssetDatabase.CreateAsset(m, MaterialPath);
        Debug.Log("MISTRZOWIE_PANORAMA góry ze zdjęcia: " + info.zrodlo + " " + tex.width + "x" + tex.height + " azymut " + info.azymut_od + "°+" + info.azymut_szer +
                  "° elewacja " + info.elewacja_dol + "…" + info.elewacja_gora + "° linia gór do " + info.linia_max_st + "° (średnio " + info.linia_srednia_lad_st +
                  "°) walec " + Promien + " m; stare góry 3D usunięte; niebo bez zmian (" + hdrSky.name + ")");
        return m;
    }
}

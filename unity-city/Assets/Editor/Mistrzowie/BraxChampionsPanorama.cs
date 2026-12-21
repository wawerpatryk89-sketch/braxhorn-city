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
// Without the strip (the photo not fetched) the sky has no mountains and the 3D ridges stay; without the shader the plain
// HDR sky stays as before. One DO POPRAWKI line in the build log either way.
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
    // Owner 7.12 21:50 ("A my tam słońce w ogóle mamy? Gdzieś za chmurami jest?", "A może zrobić, że chmury się zmieniają ...
    // co jakiś czas? ... bo się przesuwają?"). The photo's own sun (sunflowers_puresky: equirect u .6005, 43.0 deg up,
    // measured in the .hdr: a clear disc 0.65 deg across, not behind a cloud) stood east-south-east while the region's light
    // (BraxCityMaterials.SunDirection) comes from the south-west. The sky shader now draws the sun where the light comes
    // from; a cloud over it dims the disc by SloZaChmura. The clouds drift round the sky (Chmury degrees a second: once
    // round in 120 minutes) from a start set by the real clock (BraxChampionsNiebo). The photo's own sun and its glow do
    // not travel with them: within SlonceZamiana degrees of it the shader shows the photo's opposite side.
    public const float Chmury = .05f, SlonceU = .6005f, SlonceElewacja = 43f, SlonceZamiana = 50f;
    public const float SloRozmiar = 1.1f, SloPoswiata = .55f, SloZaChmura = .85f;
    public static readonly Color SloKolor = new Color(1f, .97f, .88f);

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
    // so a strip that could not be put in the sky keeps the 3D ridges.
    public static bool ZeZdjecia
    {
        get
        {
            if (zeZdjecia == null) zeZdjecia = File.Exists(Gory) && File.Exists(Opis) && Shader.Find(ShaderName) != null;
            return zeZdjecia.Value;
        }
    }

    /// <summary>the photo's own sun as a direction in the photo (Skybox/Panoramic: u = .5 - atan2(z, x) / 360)</summary>
    public static Vector3 SlonceZdjecia
    {
        get
        {
            float dl = (.5f - SlonceU) * 2f * Mathf.PI, el = SlonceElewacja * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(dl) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(dl) * Mathf.Cos(el));
        }
    }

    // the region's sky: the HDR sky with the sun drawn where the light comes from, drifting clouds and (with the photo
    // strip) the mountains over it; null without the shader (the plain HDR sky stays, the 3D ridges too)
    public static Material Create(Material hdrSky)
    {
        zeZdjecia = false;
        if (!hdrSky) return null;
        var shader = Shader.Find(ShaderName);
        if (!shader || ShaderUtil.ShaderHasError(shader))
        {
            BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_SHADER " + ShaderName + (shader ? " ma błąd" : " brak") + ": zwykłe niebo, bez gór ze zdjęcia, bez słońca w kierunku światła i bez ruchu chmur");
            return null;
        }
        var m = new Material(shader) { name = "Champions sky + sun + mountain panorama | " + hdrSky.name };
        // the sky itself: the same texture and numbers as the Skybox/Panoramic material (BraxChampionsSky)
        m.SetTexture("_MainTex", hdrSky.GetTexture("_MainTex"));
        if (hdrSky.HasProperty("_Tint")) m.SetColor("_Tint", hdrSky.GetColor("_Tint"));
        m.SetFloat("_Exposure", hdrSky.GetFloat("_Exposure"));
        m.SetFloat("_Rotation", hdrSky.GetFloat("_Rotation"));
        // the sun and the clouds
        var s = SlonceZdjecia;
        m.SetFloat("_SloJest", 1f); m.SetVector("_SlonceZdjecia", new Vector4(s.x, s.y, s.z, Mathf.Cos(SlonceZamiana * Mathf.Deg2Rad)));
        m.SetFloat("_SloRozmiar", SloRozmiar); m.SetColor("_SloKolor", SloKolor); m.SetFloat("_SloPoswiata", SloPoswiata); m.SetFloat("_SloZaChmura", SloZaChmura);
        m.SetFloat("_Chmury", Chmury); m.SetFloat("_ChmuryFaza", 0f);
        m.SetColor("_MglaKolor", BraxChampionsHorizon.Fog);
        m.SetFloat("_MglaHoryzont", MglaHoryzont); m.SetFloat("_MglaZasieg", MglaZasieg); m.SetFloat("_MglaDal", MglaDal);
        m.SetFloat("_GoryJest", 0f); m.SetFloat("_GoryJasnosc", Jasnosc); m.SetFloat("_GoryNasycenie", Nasycenie);
        string gory = GoryZeZdjecia(m);
        zeZdjecia = gory != null;
        var old = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (old) { EditorUtility.CopySerialized(m, old); UnityEngine.Object.DestroyImmediate(m); m = old; EditorUtility.SetDirty(m); }
        else AssetDatabase.CreateAsset(m, MaterialPath);
        Debug.Log("MISTRZOWIE_PANORAMA niebo bez zmian (" + hdrSky.name + "), słońce rysowane w kierunku światła, chmury " + Chmury + " st./s; " +
                  (gory != null ? "góry ze zdjęcia: " + gory + "; stare góry 3D usunięte" : "BEZ gór ze zdjęcia, stare góry 3D zostają"));
        return m;
    }

    // the photo strip of the mountains into the sky material; its description, or null (then no mountains in the sky)
    static string GoryZeZdjecia(Material m)
    {
        if (!File.Exists(Gory) || !File.Exists(Opis))
        {
            BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_BRAK " + Gory + " (unity-tools/mistrzowie/panorama_miasta.py): niebo bez gór ze zdjęcia, zostają stare góry 3D");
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
            var ps = imp.GetPlatformTextureSettings(platform);
            ps.name = platform; ps.overridden = true; ps.maxTextureSize = 4096; ps.format = TextureImporterFormat.ASTC_4x4;
            imp.SetPlatformTextureSettings(ps);
        }
        imp.SaveAndReimport();
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Gory);
        if (!tex) { BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_IMPORT " + Gory); return null; }
        float k = BraxClaudeOsiedle.K;
        m.SetTexture("_Gory", tex); m.SetFloat("_GoryJest", 1f);
        m.SetVector("_GorySrodek", new Vector4(BraxChampionsHorizon.CentreX * k, PoziomHoryzontu, BraxChampionsHorizon.CentreZ * k, 0f));
        m.SetFloat("_GoryPromien", Promien);
        m.SetVector("_GoryZakres", new Vector4(info.azymut_od, info.azymut_szer, info.elewacja_dol, info.elewacja_gora));
        return info.zrodlo + " " + tex.width + "x" + tex.height + " azymut " + info.azymut_od + "°+" + info.azymut_szer + "° elewacja " + info.elewacja_dol + "…" +
               info.elewacja_gora + "° linia gór do " + info.linia_max_st + "° (średnio " + info.linia_srednia_lad_st + "°) walec " + Promien + " m";
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// MIASTO R1 — OSIEDLE BYDGOSKIE przy M. Skłodowskiej-Curie (23.11.2026, od nowa po poprzednim wykonawcy).
/// Właściciel 14:46–15:38: „zobacz, na czym stanęły prace… po naszemu”, „bierz mapę, budynki od nowa”, „nic nie rób na oko”,
/// wzór 32a przyjęty: „zrób wszystko podobne, cały teren”.
///
/// Geometrię liczy unity-tools/claude/osiedle_bdg/osiedle.py (wieżowce 28a–34a, bloki 28–38, garaże, bar mleczny z muralem
/// Zawiszy, pawilony, teren z OSM) i zapisuje do gen/osiedle.bin (BYD2: nagłówek JSON z paletą + siatki budynek × materiał,
/// metry). Ten plik tylko wczytuje, przelicza metry na jednostki gry (× K, punkt zerowy (−145,9; 508,8)) i daje materiały
/// z palety: tekstury z listy właściciela (Poly Haven, ZASADY 5.8) z barwą docelową, naklejki (graffiti, napisy, mural) jako
/// tekstury wypieczone na UV2, okna — shader Braxhorn/BydgoszczOkno (pokój za szybą z UV2), trawa — trawa rejonu.
///
/// WŁĄCZONE 23.11 wieczorem (właściciel 19:50–19:56: teren i infrastruktura, dwa wjazdy z miasta, plan przyjęty): granica
/// północna miasta odsunięta za osiedle (BraxMiastoGranice.Z1), pas lasu i wjazdy są w siatce osiedla (z ≥ 162 j.).
/// Stare supermarkety miasta usunięte — wnętrze sklepu stoi w markecie osiedla (SklepFront, BraxSupermarket.WOsiedlu).
/// Trawa 3D: z maski trawnika (gen/osiedle_trawa_maska.bin → BraxClaudeTrawaMaska), nie z limitu kęp miasta.
///
/// 24.11 (właściciel: „najpierw Stary Rynek”, potem jeden build): STARY RYNEK, Mostowa, Focha, spichrze i Brda — drugi plik
/// BYD2 z unity-tools/claude/rynek_bdg/rynek.py (gen/rynek.bin, punkty, maska trawy), ten sam wczytywacz i paleta. Punkt
/// zerowy Rynku (−328,5; 1481,35 — 2.12: o 75 m dalej od szpitala, pas na całą Długą): okno x −872…−121,5 (granica miasta X0), z 897…1688 — od szwu z osiedlem (ulica wzdłuż
/// szwu i łączniki do dróg osiedla są w siatce Rynku) do nowej północnej granicy (BraxMiastoGranice.Z1). Figura linoskoczka
/// nad Brdą z paczki szyfrowanej braxhorn-sklep-bydgoszcz-linoskoczek-01 (model właściciela, 15 tys. trójkątów).
/// </summary>
public static class BraxBydgoszcz
{
    public static readonly bool Wlaczone = true;
    // Hala sklepu (BraxSupermarket, 28 × 20 m × K) w markecie przy Skłodowskiej: środek frontu hali 4,8 m za najdłuższą
    // elewacją od parkingu, na osi wejścia „26” — 25.11 20:29 (właściciel: „wejście, gdzie jest”, zdjęcie m25): drzwi w osi
    // przeszklenia, 9,65 m od zachodniego końca frontu (osiedle_bdg/ogolny.py MARKET_WEJSCIE_B), posadzka +0,12 m × K.
    // Wartości liczy test_r1_bydgoszcz_32a.py (test_sklep_w_markecie) z obrysu OSM — przy zmianie danych test pokaże nowe.
    public static readonly Vector3 SklepFront = new Vector3(-401.50f, .12f * 1.294f + .03f, 507.70f);
    public const float SklepYaw = 165.1f;
    public static readonly Vector2 PunktZerowy = new Vector2(-145.9f, 508.8f);
    public static readonly Vector2 PunktZerowyRynku = new Vector2(-328.5f, 1481.35f);   // rynek_bdg/dane/rynek_rzut.json: gra_a
    const string Plik = "unity-tools/claude/osiedle_bdg/gen/osiedle.bin";
    const string PlikRynku = "unity-tools/claude/rynek_bdg/gen/rynek.bin";
    const string WodaPortu = "Assets/PlayableGenerated/CityRebuildWater/HarbourWater.mat";
    const string Naklejki = "Assets/Source/Claude/Bydgoszcz/";
    static readonly string[] KioskNoca = { "kp_wystawa", "kp_szyld" };      // kiosk Ruchu: naklejki świecące nocą (BraxLampyNoc)
    const string Prywatne = "Assets/Source/Prywatne/Miasto/bydgoszcz_mural/";
    const string PrywatneSzyldy = "Assets/Source/Prywatne/Miasto/bydgoszcz_szyldy/";
    static readonly string[] SzyldyWlasciciela = { "szyld_zabka", "szyld_market" };
    // 10.12 (właściciel 02:41–02:47: „tak ma z przodu wyglądać… szyldy masz 1 do 1”): naklejki frontu marketu z jego plików —
    // paczka szyfrowana braxhorn-sklep-bydgoszcz-market-01 (osiedle_bdg/market_szyldy_wzor.py prywatne); bez klucza Naklejki
    const string PrywatneMarket = "Assets/Source/Prywatne/Miasto/bydgoszcz_market/";
    static readonly string[] SzyldyMarketu = { "baner_f1", "baner_f2", "baner_f3", "baner_f4", "baner_f5", "baner_przychodnia", "szyld_przychodnia",
                                               "szyld_wieza", "market_witamy", "przychodnia_drzwi_szyld", "przychodnia_gabinety" };
    // 30.11 18:23: mural GOLDEN DRAGON (plik właściciela) — paczka braxhorn-sklep-bydgoszcz-golden-dragon-01; bez klucza napis z kodu (Naklejki)
    const string PrywatneGoldenDragon = "Assets/Source/Prywatne/Miasto/bydgoszcz_golden_dragon/";
    // 1.12 01:26: mural z niskiego bloku Wyszyńskiego 5 (plik właściciela, zdjęcia p53, p55) — paczka
    // braxhorn-sklep-bydgoszcz-mural-wysz5-01; bez klucza mural z kodu (Naklejki/napis_mural_wysz5.png)
    const string PrywatneMuralWysz5 = "Assets/Source/Prywatne/Miasto/bydgoszcz_mural_wysz5/";
    // 2.12 (MIASTO R1, właściciel 16:59–19:56): mural za Starym Rynkiem 15 od Podwala (pw_mural) i 7 postaci muzyków z fasady
    // klubu przy Kręta 3 (ej_*) — pliki właściciela, paczka szyfrowana braxhorn-sklep-bydgoszcz-podwale-01; bez klucza: ściana
    // w barwie tynku, a postaci pominięte (nie białe płyty)
    const string PrywatnePodwale = "Assets/Source/Prywatne/Miasto/bydgoszcz_podwale/";
    const string Pokoje = "Assets/Source/Claude/Osiedle/detail/pokoje.png";
    static float K => BraxClaudeOsiedle.K;
    static string Out => BraxRegion.Out + "/Bydgoszcz";

    [Serializable] class Mat { public string tex; public string wlasna; public string brud; public float m; public float[] kol; public float[] tint; public float szorst; public float metal; public string nakl; public string alfa; public bool okno; public string gra; public string woda; public float emisja; public float przezr; public string brud_uv2; }

    static string Sciezka(string plik = Plik)
    {
        foreach (var p in new[] { plik, "../" + plik }) if (File.Exists(p)) return p;
        return null;
    }

    /// <summary>Plik obok pliku BYD2 (punkty, akcje, maska trawy): gen/&lt;przedrostek&gt;_&lt;nazwa&gt;.</summary>
    static string Obok(string bin, string przedrostek, string nazwa) => Path.Combine(Path.GetDirectoryName(bin) ?? "", przedrostek + "_" + nazwa);

    static Material rzeka; static bool rzekaProba;

    /// <summary>Brda (24.11): kopia materiału wody portu (HarbourWater — fale, odbicia nieba) z małą falą i stałą głębokością
    /// 2,2 m (bez mapy dna zatoki, która rzeki nie obejmuje), dno mułowe. Bez wody portu — ciemna gładka tafla z palety.</summary>
    static Material Rzeka(string nazwa)
    {
        if (rzekaProba) return rzeka; rzekaProba = true;
        var baza = AssetDatabase.LoadAssetAtPath<Material>(WodaPortu);
        if (!baza) { BraxRegion.Note("Bydgoszcz: brak " + WodaPortu + " — Brda jako gładka tafla z palety"); return null; }
        var m = new Material(baza) { name = "Bydgoszcz: " + nazwa + " (woda rzeki)" };
        if (m.HasProperty("_SwellStrength")) m.SetFloat("_SwellStrength", .12f);
        if (m.HasProperty("_DnoTex")) m.SetTexture("_DnoTex", null);          // domyślna „white” = głębokość _DnoMax wszędzie
        if (m.HasProperty("_DnoMax")) m.SetFloat("_DnoMax", 2.2f * K);
        if (m.HasProperty("_DnoKolor")) m.SetColor("_DnoKolor", new Color(.42f, .38f, .30f, 1f));
        BraxZapisAssetu.Utworz(m, Out + "/brda_woda.mat");
        return rzeka = m;
    }

    static string Tekst(BinaryReader r) { int n = r.ReadInt32(); return Encoding.UTF8.GetString(r.ReadBytes(n)); }

    static Texture2D Obraz(string sciezka, bool srgb = true)
    {
        if (!File.Exists(sciezka)) return null;
        var imp = AssetImporter.GetAtPath(sciezka) as TextureImporter;
        if (!imp)
        {
            AssetDatabase.ImportAsset(sciezka, ImportAssetOptions.ForceSynchronousImport);
            imp = AssetImporter.GetAtPath(sciezka) as TextureImporter;
        }
        if (imp && (imp.textureType != TextureImporterType.Default || imp.textureShape != TextureImporterShape.Texture2D ||
                    imp.sRGBTexture != srgb || imp.maxTextureSize > 2048 || !imp.mipmapEnabled))
        {
            imp.textureType = TextureImporterType.Default; imp.textureShape = TextureImporterShape.Texture2D;
            imp.sRGBTexture = srgb; imp.maxTextureSize = Mathf.Min(2048, imp.maxTextureSize);
            imp.mipmapEnabled = true; imp.alphaIsTransparency = srgb;
            imp.textureCompression = TextureImporterCompression.Compressed;
            AssetDatabase.WriteImportSettingsIfDirty(sciezka);
            AssetDatabase.ImportAsset(sciezka, ImportAssetOptions.ForceSynchronousImport);
        }
        return BraxRegion.TeksturaRaz(sciezka);
    }

    /// <summary>8.12 („w grze się nie pokazuje ten napis”): naklejka leży na UV2 (0..1 na całym polu), a strumieniowanie mipmap
    /// liczy potrzebny poziom z UV1, a przy przekroczonym budżecie tekstur (R1: 1600 MB tekstur przy budżecie 640 MB) może zdjąć do 2 poziomów
    /// (BraxGrafika: MaxLevelReduction 2) — napis 1160 px robi się wtedy 290 px, na NISKIEJ o kolejną połowę (nie zmierzone na telefonie). Napisy, szyldy i murale
    /// dostają pierwszeństwo +2 (Unity: priorytet działa też jak przesunięcie o tyle poziomów w górę) — zostają ostre; tekstur
    /// naklejek jest ok. 40 MP, czyli kilkadziesiąt MB nawet w pełnej rozdzielczości.</summary>
    internal const int PierwszenstwoNapisu = 2;
    static void NapisOstry(Texture kopia, bool szyld = false)
    {
        string p = kopia ? AssetDatabase.GetAssetPath(kopia) : null;
        if (string.IsNullOrEmpty(p)) return;
        if (AssetImporter.GetAtPath(p) is TextureImporter imp &&
            (imp.streamingMipmapsPriority != PierwszenstwoNapisu || (szyld && imp.wrapMode != TextureWrapMode.Clamp)))
        {
            if (szyld) imp.wrapMode = TextureWrapMode.Clamp;
            imp.streamingMipmapsPriority = PierwszenstwoNapisu; imp.SaveAndReimport();
        }
    }

    /// <summary>Wartości z pliku są w sRGB (0..1, mogą przekraczać 1 — tekstura ciemniejsza od barwy docelowej).</summary>
    static Color C(float[] v) => v == null || v.Length < 3 ? Color.white : new Color(v[0], v[1], v[2], 1f);

    static readonly Dictionary<string, Material> okna = new Dictionary<string, Material>();

    static Material Okno(bool meble)
    {
        string klucz = meble ? "mieszkanie" : "klatka";
        if (okna.TryGetValue(klucz, out var m) && m) return m;
        var sh = Shader.Find("Braxhorn/BydgoszczOkno");
        var atlas = BraxRegion.TeksturaRaz(Pokoje);
        if (!sh || ShaderUtil.ShaderHasError(sh))
        {
            Debug.LogWarning("BRAXHORN_OKNA_R1 brak lub błąd shadera BydgoszczOkno, użyto szyby przyciemnianej");
            m = BraxRegionMeble.Gladki("Bydgoszcz: szyba (bez pokoju)", new Color(.10f, .13f, .15f), .1f, .5f);
        }
        else
        {
            m = new Material(sh) { name = "Bydgoszcz: okno " + klucz };
            if (atlas) m.SetTexture("_Rooms", atlas);
            else BraxRegion.Note("Bydgoszcz: brak atlasu pokoi — zachowano szybę, odbicia i wnętrze bez mebli");
            m.SetFloat("_Meble", meble && atlas ? 1f : 0f);
            m.SetFloat("_CellW", (meble ? 2.6f : 1.8f) * K); m.SetFloat("_CellH", 2.7f * K); m.SetFloat("_Depth", 3.6f * K);
            // Horyzont powstaje po Bydgoszczy. Oba etapy używają tego samego zasobu panoramy R1.
            var panorama = BraxRegion.TeksturaRaz(BraxRegionHoryzont.PanoramaMiasta);
            if (panorama) m.SetTexture("_NieboTex", panorama);
            else Debug.LogWarning("BRAXHORN_OKNA_R1 brak panoramy R1, odbicie z oświetlenia otoczenia");
            m.SetFloat("_MaPanorame", panorama ? 1f : 0f);
            m.SetFloat("_NieboObrot", -Mathf.PI * .5f);
            m.SetFloat("_F0", .04f); m.SetFloat("_RoomLight", .42f);
            m.SetFloat("_Firanki", .36f); m.SetFloat("_Curtains", .45f);
            m.enableInstancing = true;
            BraxZapisAssetu.Utworz(m, Out + "/okno_" + klucz + ".mat");
        }
        okna[klucz] = m; return m;
    }

    static readonly HashSet<string> TynkiOsiedla = new HashSet<string> {
        "medieval_wall_01", "white_rough_plaster", "rough_concrete", "preconcrete_wall_001",
        "rough_plaster_broken", "red_plaster_weathered", "blue_plaster_weathered",
        "blue_plaster_wall", "rough_plaster_brick", "rough_plaster_brick_02", "rough_plaster_03"
    };

    static string ZapasSkanu(string skan)
    {
        // Wyłącznie odpowiedniki z już pobieranych zestawów. Nie zmieniaj
        // ani kostki placu, ani materiałów znaków, murali, metalu i szkła.
        switch (skan)
        {
            case "white_stucco": return "white_rough_plaster";
            case "white_rough_plaster":
            case "plastered_wall_02":
            case "plastered_wall_05":
            case "painted_plaster_wall": return "white_stucco";
            case "rough_concrete": return "preconcrete_wall_001";
            case "preconcrete_wall_001":
            case "painted_concrete_02":
            case "brushed_concrete_04": return "rough_concrete";
            case "large_floor_tiles_02": return "granite_tile";
            default: return TynkiOsiedla.Contains(skan) ? "white_rough_plaster" : null;
        }
    }

    static Material SkanTynku(string n, Mat d, Color kolor)
    {
        // Plik na dysku nie gwarantuje wczytania wszystkich trzech map przez Unity.
        // Przy zamianie przelicz kolor z charakterystyki naprawdę użytego skanu.
        var zapas = ZapasSkanu(d.tex);
        foreach (var id in new[] { d.tex, zapas })
        {
            if (string.IsNullOrEmpty(id) || !BraxRegion.PelnyZestaw(id)) continue;
            try
            {
                var skan = BraxRegion.Pbr(n, d.m * K, kolor, id);
                if (!BraxR1Wykonczenia.Pelny(skan)) continue;
                if (id != d.tex)
                {
                    Debug.LogWarning("BRAXHORN_R1_PBR zastępczy skan " + n + " " + d.tex + " -> " + id);
                    d.tex = id;
                }
                return skan;
            }
            catch (Exception ex) { BraxRegion.Note("Bydgoszcz: nie udało się wczytać skanu " + id + " dla " + n + " — " + ex.Message); }
        }
        return BraxRegionMeble.Tex(n, d.m, kolor, d.szorst, d.tex);
    }

    static Material Material(string nazwa, Mat d, bool osiedle)
    {
        // W starszym BYD2 market_szklo ma flagę okna, chociaż nie zawiera
        // współrzędnych pokoju. Na elewacji wyświetlał się jeden piksel zasłony.
        if (BraxR1Szklo.Powlekane(nazwa) && string.IsNullOrEmpty(d.tex) && string.IsNullOrEmpty(d.nakl) && d.przezr <= 0f)
            return BraxR1Szklo.Ustaw(BraxRegionMeble.Gladki("Bydgoszcz: " + nazwa, C(d.tint), d.szorst, d.metal), false);
        if (d.okno || nazwa == "okno" || nazwa == "okno_klatka") return Okno(nazwa == "okno");
        if (nazwa == "ogien_beczki")
        {
            var shader = Shader.Find("Braxhorn/PlomienBeczki");
            if (!shader) { BraxRegion.Note("Bydgoszcz: brak shadera płomienia w zaułku Łużyckiej"); return null; }
            var plomien = new Material(shader) { name = "Łużycka — płomień w beczce" };
            BraxZapisAssetu.Utworz(plomien, Out + "/ogien_beczki.mat");
            return plomien;
        }
        if (d.gra == "BraxRegionTrawa") return BraxRegionTrawa.Material;
        if (!string.IsNullOrEmpty(d.woda)) { var w = Rzeka(nazwa); if (w) return w; }
        string n = "Bydgoszcz: " + nazwa;
        // BYD2 zapisuje materiał żywopłotu jako własny obraz, bez nazwy skanu Poly Haven.
        if (d.wlasna == "zywoplot_lisc.png")
        {
            var liscie = Obraz(Naklejki + d.wlasna);
            if (!liscie)
            {
                Debug.LogWarning("DO POPRAWKI R1 brak tekstury żywopłotu " + nazwa);
                return BraxRegionMeble.Gladki(n, new Color32(62,89,37,255), d.szorst);
            }
            var zielen = BraxCityMaterials.Textured(n, liscie, null, null, 1f / (Mathf.Max(.1f,d.m) * K));
            zielen.SetColor("_Color", C(d.tint));
            zielen.SetFloat("_Roughness", d.szorst);
            zielen.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(zielen);
            return zielen;
        }
        if (!string.IsNullOrEmpty(d.nakl))
        {
            // naklejka wypieczona na barwie ściany (osiedle_bdg/tekstury_32a.py: wypiecz), na UV2; relief tynku z UV1
            // 25.11 (właściciel 20:09–20:11): szyldy z jego plików (sklep w 38B, market) — paczka szyfrowana
            // braxhorn-sklep-bydgoszcz-szyldy-01 -> PrywatneSzyldy; bez klucza: płyta w barwie z palety (poniżej)
            string plik = (nazwa == "mural_zawisza" ? Prywatne : nazwa == "gd_mural" ? PrywatneGoldenDragon : nazwa == "napis_mural_wysz5" ? PrywatneMuralWysz5
                           : nazwa == "pw_mural" ? PrywatnePodwale
                           : System.Array.IndexOf(SzyldyWlasciciela, nazwa) >= 0 ? PrywatneSzyldy : Naklejki) + nazwa + ".png";
            // 10.12 (właściciel 02:41–02:47): front marketu wg jego wzoru — banery i szyldy z jego plików z paczki szyfrowanej
            // braxhorn-sklep-bydgoszcz-market-01; bez klucza jawny zamiennik z Naklejki (bez nazw sieci i firm)
            if (nazwa == "znak_tabl" && d.nakl == "znak_tabl_rower.png") plik = Naklejki + d.nakl;
            if (nazwa.StartsWith("st_nr_", StringComparison.Ordinal)) plik = BraxR1Zuzel.Katalog + "numery/" + d.nakl;
            bool market = System.Array.IndexOf(SzyldyMarketu, nazwa) >= 0;
            bool szyld = market || nazwa.StartsWith("st_nr_", StringComparison.Ordinal) || nazwa == "szyld_market" || nazwa == "st_baner_klub" || nazwa == "st_szyld_klub";
            if (market && File.Exists(PrywatneMarket + nazwa + ".png")) plik = PrywatneMarket + nazwa + ".png";
            var t = Obraz(plik);
            if (!t && szyld && File.Exists(plik))
            {
                AssetDatabase.ImportAsset(plik, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                t = AssetDatabase.LoadAssetAtPath<Texture2D>(plik);
            }
            if (!t && market && plik != Naklejki + nazwa + ".png")
            {
                Debug.LogWarning("BRAXHORN_SZYLD nie udał się import " + plik + ", próba wariantu zapasowego");
                plik = Naklejki + nazwa + ".png";
                t = Obraz(plik);
            }
            if (!t && (nazwa == "gd_mural" || nazwa == "napis_mural_wysz5")) t = Obraz(Naklejki + nazwa + ".png");
            if (!t)
            {
                BraxRegion.Note("Bydgoszcz: brak naklejki " + plik + " — ściana w barwie tynku");
                return BraxRegionMeble.Gladki(n, C(d.kol == null ? null : new[] { d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f }), .95f);
            }
            var m = BraxCityMaterials.Textured(n, t, null, null, 1f);
            m.SetFloat("_MainTex_texCoord", 1f); m.SetTextureScale("_MainTex", Vector2.one);
            m.SetFloat("_Roughness", d.szorst); m.SetFloat("_Metallic", 0f);
            // Tylko pięć pól malowanych na tynku wieżowców. Napis zajmuje UV2 całego
            // pola, a normalna i szorstkość zachowują metrową skalę sąsiedniej ściany.
            if (nazwa == "napis_28a" || nazwa == "napis_30a" || nazwa == "napis_32a" ||
                nazwa == "napis_34a" || nazwa == "graffiti_32a")
            {
                var tynk = SkanTynku("Tynk pod napisem " + d.tex, d, Color.white);
                m.SetFloat("_BumpScale", 1.15f);
                foreach (var slot in new[] { "_BumpMap", "_ARM", "_OcclusionMap" })
                    if (tynk && tynk.HasProperty(slot) && tynk.GetTexture(slot))
                    {
                        m.SetTexture(slot, tynk.GetTexture(slot));
                        m.SetTextureScale(slot, tynk.GetTextureScale(slot));
                    }
                foreach (var pole in new[] { "_NormalEncoding", "_UseARMForAO", "_OcclusionStrength" })
                    if (tynk && tynk.HasProperty(pole)) m.SetFloat(pole, tynk.GetFloat(pole));
                if (!m.GetTexture("_BumpMap") || !m.GetTexture("_ARM"))
                    BraxRegion.Note("Bydgoszcz: niepełny skan tynku " + d.tex + " dla " + nazwa);
            }
            if (szyld)
            {
                // Płyta i grafika leżą 25 mm od siebie. Osobny offset jest zachowywany przez BraxRegionFlicker.
                m.SetFloat("_OffsetFactor", -1f);
                m.SetFloat("_OffsetUnits", -3f);
                NapisOstry(m.GetTexture("_MainTex"), true);
                var obraz = m.GetTexture("_MainTex");
                if (!obraz) Debug.LogWarning("BRAXHORN_SZYLD brak kopii " + nazwa);
                else Debug.Log("BRAXHORN_SZYLD " + nazwa + " " + obraz.width + "x" + obraz.height + " " + plik);
                EditorUtility.SetDirty(m);
            }
            else NapisOstry(m.GetTexture("_MainTex"));
            if (market)
            {
                // Widok z parkingu: znak na wieży jest 3 cm od tynku. Bez cienia na licu i redukcji UV.
                if (m.HasProperty("_AmbientIntensity")) m.SetFloat("_AmbientIntensity", .88f);
                if (m.HasProperty("_Cull")) m.SetFloat("_Cull", (float)CullMode.Off);
                EditorUtility.SetDirty(m);
            }
            if (System.Array.IndexOf(KioskNoca, nazwa) >= 0)
            {
                // kiosk Ruchu (24.11): wystawa i szyld świecą nocą własnym obrazem — mapa emisji = naklejka (UV2),
                // barwa emisji 0 w dzień (shader pomija), nocą ustawia ją BraxLampyNoc
                m.SetTexture("_EmissionMap", t); m.SetFloat("_EmissionMap_texCoord", 1f); m.SetTextureScale("_EmissionMap", Vector2.one);
                m.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
        if (!string.IsNullOrEmpty(d.alfa))
        {
            bool prywatnaPostac = nazwa.StartsWith("ej_");
            var t = Obraz((prywatnaPostac ? PrywatnePodwale : Naklejki) + d.alfa);
            if (!t && prywatnaPostac)
            {
                BraxRegion.Note("Bydgoszcz: brak postaci " + PrywatnePodwale + d.alfa + " (paczka braxhorn-sklep-bydgoszcz-podwale-01) — pominięta");
                return null;
            }
            if (t)
            {
                var m = BraxCityMaterials.Textured(n, t, null, null, 1f / K);
                m.SetFloat("_Cutoff", .5f); m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cull", 0f);
                m.renderQueue = (int)RenderQueue.AlphaTest; m.SetOverrideTag("RenderType", "TransparentCutout");
                m.SetFloat("_Roughness", d.szorst); m.SetFloat("_Metallic", d.metal); m.SetColor("_Color", C(d.tint));
                EditorUtility.SetDirty(m);
                return m;
            }
        }
        // 24.11: świecące diody (balkon z DJ-em na Rynku) — sama emisja, bez światła czasu rzeczywistego; pulsuje BraxPulsSwiatla
        if (d.emisja > 0f) return BraxRegionMeble.Swiecacy(n, C(d.tint), d.emisja);
        // 25.11 (właściciel 15:43, wiata „to nie jest wiata”): szkło wolnostojące (wiaty) przezroczyste — alfa z palety
        if (d.przezr > 0f && string.IsNullOrEmpty(d.tex))
        {
            var c = C(d.tint); c.a = Mathf.Clamp(d.przezr, .05f, .95f);
            var mg = BraxRegionMeble.Gladki(n, c, d.szorst, d.metal);
            // 9.12 (właściciel 06:32: „żeby odbijały światło tak jak on tam robi”): szkło jak w banku Miasta Mistrzów —
            // odbicie nieba 0,6 (Fresnel w CityStaticPBR), szyby gładkie
            if (mg && mg.HasProperty("_ReflectionStrength")) { mg.SetFloat("_ReflectionStrength", .6f); EditorUtility.SetDirty(mg); }
            if (mg && (nazwa == "st_szklo" || nazwa == "mk_szyba" || nazwa == "market_szyba") && mg.HasProperty("_Cull"))
            {
                mg.SetFloat("_Cull", (float)CullMode.Off);
                EditorUtility.SetDirty(mg);
            }
            if (BraxR1Szklo.Przezroczyste(nazwa))
                return BraxR1Szklo.Ustaw(mg, true, mieszane: nazwa == "mk_szyba");
            return mg;
        }
        if (!string.IsNullOrEmpty(d.tex))
        {
            // Park maszyn. Skan z odpadającym tynkiem był powielony w każdym boksie.
            // Tylko ściany warsztatu, ta sama barwa i wymiary. Podłoga i pas ochronny bez zmian.
            if (osiedle && (nazwa == "st_park_sciana" || nazwa == "st_pawilon") && BraxRegion.PelnyZestaw("white_stucco"))
                d.tex = "white_stucco";
            if (osiedle && nazwa == "st_pawilon") d.m = 1.5f;
            if (osiedle && (nazwa == "st_tynk_klub" || nazwa == "st_front_tryb" || nazwa == "st_front_szary")) d.m = 2f;
            if (nazwa == "d76_wn_sciana" || nazwa == "d76_wn_sufit" || nazwa == "p38_sufit" ||
                nazwa == "gd_sciana_czarna" || nazwa == "gd_sciana_jasna" || nazwa == "gd_sufit" ||
                nazwa == "mo_lodziarnia_sufit") d.m = 1.5f;
            Color kolorTynku;
            bool maKolor = osiedle ? BraxR1Barwa.KolorOsiedla(nazwa, out kolorTynku)
                                    : BraxR1Kamienice.Kolor(nazwa, out kolorTynku);
            bool tynkElewacji = (osiedle || maKolor) && d.szorst >= .8f && d.metal < .05f &&
                (TynkiOsiedla.Contains(d.tex) || (nazwa == "st_park_sciana" && d.tex == "white_stucco"));
            // Pakiet regionu zawiera kolor + normalną + ARM. Starsze zestawy osiedla
            // mają gładkość w innym pliku i przy wspólnej nazwie mogły przesłonić pełny skan.
            bool powierzchniaBudynku = nazwa == "st_beton_trybuny" || nazwa == "st_dach" ||
                nazwa == "st_dach_spod" || nazwa == "st_pawilon" || nazwa == "st_schody" ||
                nazwa == "st_tynk_klub" || nazwa == "st_front_szary" || nazwa == "st_front_tryb" ||
                nazwa == "st_hol" || nazwa == "st_park_posadzka" ||
                nazwa.Contains("sciana") || nazwa.Contains("sufit") || nazwa.Contains("elewacja") ||
                nazwa.Contains("podbitka") || nazwa == "market_bialy" || nazwa == "strop";
            var mt = tynkElewacji || powierzchniaBudynku ? SkanTynku(n, d, C(d.tint))
                : BraxRegionMeble.Tex(n, d.m, C(d.tint), d.szorst, d.tex);
            if (osiedle && nazwa == "st_murawa" && !BraxR1Wykonczenia.Pelny(mt) &&
                BraxRegion.PelnyZestaw("sparse_grass"))
            {
                // Murawa stadionu i miniżużla. Nie zmieniamy barwy zapisanej w BYD2.
                try
                {
                    var trawa = BraxRegion.Pbr(n, 2f * K, C(d.tint), "sparse_grass");
                    if (BraxR1Wykonczenia.Pelny(trawa))
                    {
                        mt = trawa;
                        d.tex = "sparse_grass";
                        Debug.LogWarning("BRAXHORN_R1_PBR murawa z rezerwowego skanu sparse_grass");
                    }
                }
                catch (Exception ex) { BraxRegion.Note("R1 rezerwa murawy — " + ex.Message); }
            }
            if ((tynkElewacji || powierzchniaBudynku) && mt)
            {
                if (maKolor) BraxR1Barwa.Ustaw(mt, d.tex, kolorTynku);
                if ((tynkElewacji || d.metal < .05f) && mt.HasProperty("_BumpScale")) mt.SetFloat("_BumpScale", 1.15f);
                EditorUtility.SetDirty(mt);
                if (!mt.GetTexture("_BumpMap") || !mt.GetTexture("_ARM"))
                    BraxRegion.Note("Bydgoszcz: niepełna normalna lub mapa szorstkości " + d.tex + " dla " + nazwa);
            }
            if (osiedle && !maKolor && mt) BraxR1Barwa.Detal(mt, nazwa, d.tex, d.kol);
            if (!osiedle && !maKolor && mt) BraxR1Barwa.DetalRynku(mt, nazwa, d.tex, d.kol);
            if (mt && d.metal > 0 && nazwa.StartsWith("st_", StringComparison.Ordinal))
            {
                mt.SetFloat("_Metallic", d.metal);
                EditorUtility.SetDirty(mt);
            }
            // Lokalne ustawienia Rynku pozostają m.in. na chronionej płycie placu.
            if (!osiedle && !tynkElewacji && mt && d.szorst >= .55f && d.metal < .25f && mt.HasProperty("_AmbientIntensity"))
            {
                mt.SetFloat("_AmbientIntensity", .80f);
                if (mt.HasProperty("_OcclusionStrength")) mt.SetFloat("_OcclusionStrength", .70f);
                EditorUtility.SetDirty(mt);
            }
            // 9.12 (właściciel: „ma być widać upływ czasu”; Długa 76): mapa zabrudzeń fasady na UV2 (rynek_bdg/brud.py) — mnoży barwę
            // skanu w shaderze (słowo _BRAX_BRUD); bez pliku: czysty skan + DO POPRAWKI w logu
            // Starsze bloki mają już zapisane niezerowe wyspy UV2 i nazwę "brud".
            if (osiedle && string.IsNullOrEmpty(d.brud_uv2) &&
                (nazwa.StartsWith("pole_a_", StringComparison.Ordinal) ||
                 nazwa.StartsWith("pole_b_", StringComparison.Ordinal) ||
                 nazwa.StartsWith("szczyt4_", StringComparison.Ordinal)) &&
                (d.brud == "brud_32a_wejscie.png" || d.brud == "brud_32a_slepa.png"))
                d.brud_uv2 = d.brud;
            if (mt && !string.IsNullOrEmpty(d.brud_uv2))
            {
                var tb = Obraz(Naklejki + d.brud_uv2);
                if (tb) { mt.SetTexture("_BrudTex", tb); mt.SetFloat("_Brud", 1f); mt.EnableKeyword("_BRAX_BRUD"); EditorUtility.SetDirty(mt); }
                else BraxRegion.Note("Bydgoszcz: DO POPRAWKI — brak mapy zabrudzeń " + Naklejki + d.brud_uv2 + " dla „" + nazwa + "” (czysty skan)");
            }
            return mt;
        }
        return BraxRegionMeble.Gladki(n, C(d.tint), d.szorst, d.metal);
    }

    static bool Kolizja(string mat) =>
        !(mat == "ogien_beczki" || mat.StartsWith("okno") || mat.StartsWith("balustrada") || mat == "pcv" || mat == "opaska" || mat == "parapet" || mat == "stal" ||
          mat == "stal_balustrada" || mat == "rura_gaz" || mat == "linia_biala" || mat == "lampa" || mat == "tabliczka" || mat == "domofon" ||
          mat == "kratka" || mat == "obrobka" || mat == "szyba_drzwi" || mat == "szyba_piwnica" || mat.StartsWith("dj_") || mat == "kp_alu" ||   // kiosk Ruchu: daszek, zastrzały, półki — bez kolizji (bryła ma)
          mat.StartsWith("ej_") || mat == "kub_folia" || mat.StartsWith("pz_ros_") || mat == "pw_kwiaty" || mat == "pw_bambus" || mat == "pw_trawa_ozd" || mat == "pw_drzewko" ||   // 1.12: karty roślin Rynku (pnie i donice mają kolizję)
          mat == "st_siatka" ||   // 8.12: siatka bramek na murawie stadionu żużlowego (słupki mają kolizję)
          mat.StartsWith("rynna") ||   // 8.12: rynny i rury spustowe (rynny.py) — rura 10 cm przy ścianie nie zatrzymuje gracza
          mat == "st_tasma" || mat.StartsWith("st_swiatlo") || mat.StartsWith("st_wykl"));   // 9.12: taśmy startowe (ruchome) i klosze świateł toru

    /// <summary>Folder zasobów z rodzicami (AssetDatabase.CreateFolder + dysk). Build 45304516914 (24.11): CreateAsset w nieistniejącym
    /// ClaudeRegion/Bydgoszcz rzucił wyjątek na pierwszej siatce — osiedle i Stary Rynek nie weszły do świata.</summary>
    internal static void Folder(string sciezka)
    {
        sciezka = sciezka.Replace('\\', '/').TrimEnd('/');
        if (string.IsNullOrEmpty(sciezka) || sciezka == "Assets" || AssetDatabase.IsValidFolder(sciezka)) return;
        string rodzic = (Path.GetDirectoryName(sciezka) ?? "Assets").Replace('\\', '/'), nazwa = Path.GetFileName(sciezka);
        Folder(rodzic);
        if (!AssetDatabase.IsValidFolder(sciezka)) AssetDatabase.CreateFolder(rodzic, nazwa);
        if (!Directory.Exists(sciezka)) Directory.CreateDirectory(sciezka);
    }

    public static void Apply(Transform cityRoot)
    {
        okna.Clear(); rzeka = null; rzekaProba = false;
        Folder(Out); Folder(Out + "/Rynek");
        // każda część osobno: błąd osiedla nie zatrzymuje Rynku (i odwrotnie) — w logu DO POPRAWKI z przyczyną
        Bezpiecznie("osiedle: pas południowy (źródło miasta wycięte)", () => PasPoludniowy(cityRoot));
        Bezpiecznie("osiedle", () => { Wczytaj(cityRoot, Plik, PunktZerowy, "BYDGOSZCZ osiedle Skłodowskiej-Curie", "osiedle", Out); return 1; });
    }

    // Każdy obszar ma własny strumień BYD2. Rynek może ruszyć w świeżym procesie po wczytaniu zapisu.
    public static void Rynek(Transform cityRoot)
    {
        Folder(Out); Folder(Out + "/Rynek");
        Bezpiecznie("Stary Rynek", () => { Wczytaj(cityRoot, PlikRynku, PunktZerowyRynku, "BYDGOSZCZ Stary Rynek (Mostowa, Focha, Brda)", "rynek", Out + "/Rynek"); return 1; });
        Bezpiecznie("tramwaj T2 Starego Rynku", () => BraxRynekTramwajT2.Buduj(cityRoot));     // 9.12: T2 po torach Bernardyńskiej
        Bezpiecznie("tor i najazdy T2", () => BraxTramR1.TorT2(cityRoot));
        Bezpiecznie("tramwaj T-R1 przez osiedle", () => BraxTramR1.Buduj(cityRoot));
    }

    // 30.11 (właściciel 21:01–23:28: Pestalozziego, ulica do Wyszyńskiego i Wyszyńskiego 5 ze zdjęć 1:1, dwie drogi z R1):
    // osiedle schodzi na południe od z 180 (osiedle_bdg teren.POLUDNIE, BraxMiastoGranice.OsiedlePoludnieX0 / AlejaPnKoniecZ).
    // Zasada właściciela 11:00 — najpierw zdjąć stare: geometria i kolizje źródłowego miasta w pasie wycięte; inne obiekty
    // miasta w pasie tylko wypisane w logu (BRAXHORN_BYDGOSZCZ_PAS_PLD) — do przeglądu po buildzie, bez usuwania na ślepo.
    public static readonly Rect[] PasPoludniowyGra =
    {
        Rect.MinMaxRect(BraxMiastoGranice.OsiedlePoludnieX0, 156f, -262f, BraxMiastoGranice.Z1Miasta),
        Rect.MinMaxRect(-262f, 126f, -152f, BraxMiastoGranice.Z1Miasta),
        Rect.MinMaxRect(-152f, BraxMiastoGranice.AlejaPnKoniecZ, -100f, BraxMiastoGranice.Z1Miasta),
        Rect.MinMaxRect(-100f, 126f, 28.8f, BraxMiastoGranice.Z1Miasta),
    };

    static int PasPoludniowy(Transform cityRoot)
    {
        BraxNabrzeze.Przygotuj();
        int k = 0;
        foreach (var r in PasPoludniowyGra)
        {
            var b = new Bounds(new Vector3(r.center.x, 25f, r.center.y), new Vector3(r.width, 70f, r.height));
            BraxNabrzeze.Wytnij(b, "osiedle pas płd. " + (++k));
        }
        // 1.12 (build 46568984407, log PAS_PLD: w pasie 728 obiektów miasta — kępy trawy, krzewy, kwiaty, drzewa z
        // BraxRegionVegetation, stawiane przed osiedlem): zieleń miasta w pasie stała na ulicach, parkingach i budynkach osiedla
        // Pestalozziego — zdjęta (właściciel 30.11, 21:03: „jeżeli coś jest dalej tam w bok, to trzeba to usunąć”). Egzemplarz =
        // obiekt „Zieleń: …” (z LOD-ami w środku) i jego kolizja „Zieleń: … kolizja”; o tym, czy jest w pasie, decyduje środek.
        var zielen = new List<GameObject>();
        foreach (var tr in cityRoot.GetComponentsInChildren<Transform>(true))
        {
            if (!tr || !tr.name.StartsWith("Zieleń:", StringComparison.Ordinal)) continue;
            if (tr.parent && tr.parent.name.StartsWith("Zieleń:", StringComparison.Ordinal)) continue;   // tylko korzeń egzemplarza
            Vector3 c = tr.position;
            var rs = tr.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0) { var bb = rs[0].bounds; foreach (var q in rs) bb.Encapsulate(q.bounds); c = bb.center; }
            else { var col = tr.GetComponent<Collider>(); if (col) c = col.bounds.center; }
            foreach (var r in PasPoludniowyGra)
                if (r.Contains(new Vector2(c.x, c.z))) { zielen.Add(tr.gameObject); break; }
        }
        foreach (var go in zielen) if (go) UnityEngine.Object.DestroyImmediate(go);
        var lista = new List<string>();
        var rodzaje = new Dictionary<string, int>();
        foreach (var rr in cityRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (!rr || !rr.enabled) continue;
            var c = rr.bounds.center;
            foreach (var r in PasPoludniowyGra)
                if (r.Contains(new Vector2(c.x, c.z)) && c.y > -5f)
                {
                    string rodz = rr.transform.parent ? rr.transform.parent.name : rr.name;
                    lista.Add(rodz + "/" + rr.name);
                    rodzaje[rodz] = (rodzaje.TryGetValue(rodz, out int n0) ? n0 : 0) + 1;
                    break;
                }
        }
        var top = new List<string>();
        foreach (var kv in rodzaje) top.Add(kv.Value + "× " + kv.Key);
        top.Sort((x, y) => int.Parse(y.Substring(0, y.IndexOf('×'))).CompareTo(int.Parse(x.Substring(0, x.IndexOf('×')))));
        Debug.Log("BRAXHORN_BYDGOSZCZ_PAS_PLD wycięto źródło w " + PasPoludniowyGra.Length + " prostokątach; zieleni miasta zdjęto: " + zielen.Count +
                  "; zostało obiektów miasta w pasie: " + lista.Count + (top.Count > 0 ? " — rodzaje: " + string.Join("; ", top.GetRange(0, Mathf.Min(30, top.Count))) : ""));
        return lista.Count;
    }

    static int Bezpiecznie(string co, Func<int> f)
    {
        try { return f(); }
        catch (Exception e) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_BYDGOSZCZ " + co + ": " + e); BraxRegion.Note("Bydgoszcz: " + co + " — BŁĄD " + e.Message); return 0; }
    }

    /// <summary>Jeden plik BYD2 (osiedle albo Stary Rynek): siatki × materiał w metrach → jednostki gry od punktu zerowego,
    /// drzewa, modele właściciela i akcje z plików obok (&lt;przedrostek&gt;_punkty.json, _akcje.json), maska trawy 3D.</summary>
    static void Wczytaj(Transform cityRoot, string plikBin, Vector2 zero, string nazwaKorzenia, string przedrostek, string katalogSiatek)
    {
        string sciezka = Sciezka(plikBin);
        if (sciezka == null) { BraxRegion.Note("Bydgoszcz: brak pliku " + plikBin + " — " + przedrostek + " pominięte"); return; }
        bool mieszkania = przedrostek == "osiedle" && BraxR1BlokiDane.Dostepne(sciezka);
        if (przedrostek == "osiedle" && !mieszkania && BraxRejonBuildu.EtapamiR1)
            throw new InvalidDataException("R1: wymagane bieżące pliki Bartodziejów i stadionu");
        if (przedrostek == "osiedle" && !mieszkania)
            Debug.LogWarning("DO POPRAWKI R1 – brak zgodnych danych Bartodziejów. Wczytano bazowe osiedle.");
        if (plikBin == PlikRynku)
        {
            // Pasuje wyłącznie geometria opracowana z bieżącego źródła.
            string katalog = Path.GetDirectoryName(sciezka);
            string nowy = Path.Combine(katalog, "rynek_dziedzince.bin");
            string podpis = Path.ChangeExtension(nowy, ".sha256");
            try
            {
                if (File.Exists(nowy) && File.Exists(podpis))
                {
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                    using (var wejscie = File.OpenRead(sciezka))
                    {
                        string skrot = BitConverter.ToString(sha.ComputeHash(wejscie)).Replace("-", "");
                        if (string.Equals(skrot, File.ReadAllText(podpis).Trim(), StringComparison.OrdinalIgnoreCase))
                            sciezka = nowy;
                    }
                }
            }
            catch (Exception e) { BraxRegion.Note("Kontrola podwórzy " + e.Message); }
            if (sciezka != nowy && BraxRejonBuildu.EtapamiR1)
                throw new InvalidDataException("R1: wymagany Rynek z nowymi dziedzińcami");
            if (sciezka != nowy) Debug.LogWarning("DO POPRAWKI R1 brak aktualnej siatki podwórzy, użyto bazy Rynku");
            else Debug.Log("BRAX_R1_RYNEK otwarte dziedzińce BYD2");
        }
        Folder(katalogSiatek);
        var root = BraxRegion.Root(cityRoot, nazwaKorzenia);
        var grupy = new Dictionary<string, Transform>();
        Transform Grupa(string g)
        {
            string klucz = g.Split('#')[0];
            if (!grupy.TryGetValue(klucz, out var t)) { t = new GameObject(klucz).transform; t.SetParent(root, false); grupy[klucz] = t; }
            return t;
        }
        Vector3 Swiat(float x, float y, float z) => new Vector3(zero.x + x * K, y * K, zero.y + z * K);
        int siatek = 0, trojkatow = 0, kolizji = 0, bledowZapisu = 0;
        int poprawioneUV = 0, poprawioneStyczne = 0;
        var maty = new Dictionary<string, Material>();
        var napisy = new HashSet<Material>();      // 8.12: materiały z napisem / szyldem (naklejka) — grupa z napisem widoczna jak budynek (Zasiegi)
        // 10.12 (audyt bolidu 48451123164): każda siatka zapisywana osobno = osobne odświeżenie bazy zasobów (~0,3 s) — Stary Rynek
        // 7805 siatek = 46 min z 57 kroku. Siatki zbierane i zapisywane razem (jeden import) po wczytaniu pliku, jak „utrwalenie siatek”.
        var doZapisu = new List<KeyValuePair<Mesh, string>>();
        using (var plik = File.OpenRead(sciezka))
        using (var gz = new GZipStream(plik, CompressionMode.Decompress))
        using (var bufor = new BufferedStream(gz, 256 * 1024))
        {
            using (var daneBYD = new BinaryReader(bufor))
            {
                if (Encoding.ASCII.GetString(daneBYD.ReadBytes(4)) != "BYD2") { BraxRegion.Note("Bydgoszcz: inny format pliku " + plikBin + " — pominięty"); return; }
                string naglowek = Encoding.UTF8.GetString(daneBYD.ReadBytes(daneBYD.ReadInt32()));
                var paleta = Paleta(naglowek);
                int ns = daneBYD.ReadInt32();
                if (mieszkania && ns != 2551 && BraxRejonBuildu.EtapamiR1)
                    throw new InvalidDataException("R1: podmiana stadionu wymaga właściwej bazy Sportowej");
                var rekordy = BraxR1StadionDane.Rekordy(daneBYD, ns, sciezka);
                if (mieszkania) rekordy = BraxR1BlokiDane.Polacz(rekordy, sciezka);
                foreach (var r in rekordy)
                {
                    string g = Tekst(r), mn = Tekst(r);
                    bool asfaltSieci = (mn == "asfalt" || mn == "asfalt_parking" || mn == "sor_jezdnia") && !g.StartsWith("teren_plac_chroniony");
                    // Dwa słowniki BYD2. Chroniony plac, Długa i kostka na jezdniach zachowują własne materiały.
                    bool piesze = mn == "dl_chodnik" || mn == "pw_chodnik" || g.StartsWith("teren#", StringComparison.Ordinal) &&
                        ((przedrostek == "osiedle" && (mn == "kostka" || mn == "kraweznik" || mn == "asfalt_czerwony")) ||
                         (przedrostek == "rynek" && (mn == "kostka" || mn == "krawoznik" || mn == "droga_rowerowa")));
                    string kluczMatu = asfaltSieci || piesze ? "R1/" + mn : mn;
                    int nv = r.ReadInt32(), ni = r.ReadInt32();
                    var v = new Vector3[nv]; var n = new Vector3[nv]; var tg = new Vector4[nv]; var uv = new Vector2[nv]; var uv2 = new Vector2[nv];
                    for (int i = 0; i < nv; i++)
                    {
                        v[i] = Swiat(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        n[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        tg[i] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()) * K;      // metry -> jednostki gry (kafel tekstury = metry × K)
                        // Jedno położenie ziarna na styku osiedla, Rynku, mostu i ulicy miejskiej.
                        // Boki i podstopnice zachowują rozwinięcie pionowe. Rzut XZ spłaszczyłby fakturę.
                        if ((asfaltSieci || piesze) && n[i].y > .9f)
                        {
                            uv[i] = new Vector2(v[i].x, v[i].z);
                            var styczna = Vector3.Cross(n[i], Vector3.forward).normalized;
                            tg[i] = new Vector4(styczna.x, styczna.y, styczna.z, -1f);
                        }
                        uv2[i] = new Vector2(r.ReadSingle(), r.ReadSingle());         // pokój za szybą / naklejka 0..1
                    }
                    var idx = new int[ni]; for (int i = 0; i < ni; i++) idx[i] = (int)r.ReadUInt32();
                    BraxTramR1.Przeszkody(przedrostek, g, mn, v, n, tg);
                    if (mn == "okno" || mn == "okno_klatka") BraxR1SzybyUV.Popraw(v, n, uv2, idx);
                    if (przedrostek == "rynek") poprawioneUV += BraxR1Kamienice.NaprawUV(g, mn, v, n, tg, uv, idx);
                    if (przedrostek == "rynek") poprawioneUV += BraxR1ScianyUV.Popraw(g, mn, v, n, tg, uv, uv2, idx);
                    if (przedrostek == "osiedle" && g.StartsWith("stadion#", StringComparison.Ordinal))
                        poprawioneUV += BraxR1StadionUV.Popraw(g, mn, v, n, uv, Swiat(-631.857f, 0f, 199.947f), idx);
                    if (!maty.TryGetValue(kluczMatu, out var mat))
                    {
                        paleta.TryGetValue(mn, out var d);
                        mat = asfaltSieci ? BraxMiastoDrogi.Wspolny() : null;
                        if (piesze)
                            mat = (mn == "kostka" || mn == "dl_chodnik" || mn == "pw_chodnik") ? BraxMiastoDrogi.Chodnik() :
                                  (mn == "kraweznik" || mn == "krawoznik") ? BraxMiastoDrogi.Kraweznik() : BraxMiastoDrogi.Rowerowy();
                        if (!mat) mat = Material(mn, d ?? new Mat { kol = new[] { 200f, 200f, 200f }, szorst = .9f }, przedrostek == "osiedle");
                        maty[kluczMatu] = mat;
                        if (mat && d != null && !string.IsNullOrEmpty(d.nakl)) napisy.Add(mat);
                    }
                    if (nv == 0 || ni == 0 || !mat) continue;
                    var mesh = new Mesh { name = "Bydgoszcz " + g + " " + mn, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                    // Szyldy nie mają mapy normalnej w metrach. Także w UV0 daj 0..1 dla mipmap
                    // i dla wariantu materiału po scaleniu. UV2 zachowuje kanał używany przez CityStaticPBR.
                    if (System.Array.IndexOf(SzyldyMarketu, mn) >= 0 || mn == "szyld_market" ||
                        mn == "st_szyld_klub" || mn == "st_baner_klub" || mn.StartsWith("st_nr_", StringComparison.Ordinal)) uv = uv2;
                    mesh.vertices = v; mesh.normals = n; mesh.tangents = tg; mesh.uv = uv; mesh.uv2 = uv2;
                    mesh.SetTriangles(idx, 0); mesh.RecalculateBounds();
                    if (przedrostek == "osiedle" && (mn != "mk_szyba" || mat.IsKeywordEnabled("_BRAX_R1_SZKLO")))
                        BraxR1SzybyUV.Tafle(mesh, g, mn, v, n, idx, K);
                    if (przedrostek == "osiedle" && !asfaltSieci && !piesze && !ReferenceEquals(uv, uv2))
                        poprawioneStyczne += BraxR1StyczneOsiedla.Popraw(mesh, mat, v, n, tg, uv, idx);
                    else if (przedrostek == "rynek" && !g.StartsWith("teren", StringComparison.Ordinal) && !ReferenceEquals(uv, uv2))
                        poprawioneStyczne += BraxR1StyczneOsiedla.Popraw(mesh, mat, v, n, tg, uv, idx);
                    bool jestPlomieniem = mn == "ogien_beczki";
                    if (jestPlomieniem)
                    {
                        var obrys = mesh.bounds;
                        obrys.Expand(new Vector3(0, 0, .55f * K));
                        mesh.bounds = obrys;
                    }
                    doZapisu.Add(new KeyValuePair<Mesh, string>(mesh, katalogSiatek + "/" + g.Replace('#', '_') + "_" + mn + ".asset"));
                    var go = new GameObject(g + " [" + mn + "]"); go.transform.SetParent(Grupa(g), false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
                    if (przedrostek == "osiedle" && g == "o1#0" && paleta.TryGetValue(mn, out var odcienSklepu) && odcienSklepu != null)
                        BraxSupermarket.WykonczPowierzchnie(mn, mesh, mr, odcienSklepu.kol);
                    mr.shadowCastingMode = mn.StartsWith("okno") || g.StartsWith("teren") ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    bool szyldMarketu = System.Array.IndexOf(SzyldyMarketu, mn) >= 0;
                    if (szyldMarketu || jestPlomieniem || mn == "st_szklo") mr.shadowCastingMode = ShadowCastingMode.Off;
                    if (BraxR1Szklo.Przezroczyste(mn)) mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = !szyldMarketu && !jestPlomieniem;
                    if (mn == "trawa") BraxRegionTrawa.Teren(mr, false, false);   // kępy z maski (TrawaMaska), nie z limitu miasta
                    // 10.12 (właściciel 22:38: „mówiłem, kolizja białych pasów” — zgłoszone 3.12): asfalt i parking mają wycięte dziury pod
                    // liniami (teren.py: ASF = JEZ − LIN, przeciw migotaniu), a linia była bez kolizji — w kolizji jezdni zostawały szczeliny
                    // dokładnie pod pasami, motor wpadał w krawędź. Linia NA TERENIE (płaska, równo z jezdnią) dostaje kolizję i domyka
                    // jezdnię; litery i napisy z tego materiału na ścianach (inne grupy) jak dotąd bez kolizji.
                    if (Kolizja(mn) || (mn == "linia_biala" && g.StartsWith("teren"))) { go.AddComponent<MeshCollider>().sharedMesh = mesh; kolizji++; }
                    GameObjectUtility.SetStaticEditorFlags(go, jestPlomieniem ? StaticEditorFlags.OccludeeStatic : (StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic));
                    siatek++; trojkatow += ni / 3;
                }
            }
        }
        if (przedrostek == "osiedle") BraxMiastoDrogi.ProgiOsiedla(root);
        if (mieszkania)
        {
            var domy = new GameObject("R1 Mieszkania i wyjścia na dach");
            domy.transform.SetParent(root, false);
            domy.transform.localPosition = new Vector3(zero.x, 0f, zero.y);
            domy.transform.localScale = Vector3.one * K;
            var katalog = domy.AddComponent<BraxDomyR1>();
            katalog.shaderLokali = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline
                ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            if (!katalog.shaderLokali) Debug.LogError("BRAX R1 brak shadera dla mieszkań");
        }
        var tZapis = DateTime.UtcNow;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var kv in doZapisu)
                try { BraxZapisAssetu.Utworz(kv.Key, kv.Value); }
                catch (Exception e) { if (bledowZapisu++ < 5) Debug.LogWarning("DO POPRAWKI: BRAXHORN_BYDGOSZCZ zapis siatki " + kv.Value + ": " + e.Message); }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        int barwy = 0;
        foreach (var m in maty.Values)
            if (m && m.IsKeywordEnabled("_BRAX_R1_TYNK")) barwy++;
        Debug.Log("BRAXHORN_R1_POWIERZCHNIE " + przedrostek + " materialy=" + barwy +
                  " poprawioneUV=" + poprawioneUV + " poprawioneStyczne=" + poprawioneStyczne);
        Debug.Log("BRAXHORN_BYDGOSZCZ_ZAPIS " + przedrostek + ": siatek " + doZapisu.Count + " zapisanych razem w " + Math.Round((DateTime.UtcNow - tZapis).TotalSeconds) + " s (błędów " + bledowZapisu + ")");
        string punkty = Obok(sciezka, przedrostek, "punkty.json");
        int barier = Bezpiecznie(przedrostek + " bariery", () => Bariery(root, Swiat, punkty));
        int drzew = Bezpiecznie(przedrostek + " drzewa", () => Drzewa(root, Swiat, punkty));
        int modeli = Bezpiecznie(przedrostek + " modele właściciela", () => ModeleWlasciciela(root, Swiat, punkty));
        // 9.12: motory żużlowe właściciela w boksach parku maszyn (punkty „zuzel_motory” — tylko plik osiedla ze stadionem)
        Bezpiecznie(przedrostek + " żużel", () => BraxR1Zuzel.Postaw(root, Swiat, punkty));
        void Remont(string id)
        {
            int Wstaw() => BraxR1Remont.Dodaj(id, root, katalogSiatek, grupy, maty);
            if (!BraxRejonBuildu.EtapamiR1) { Bezpiecznie("R1 Blender " + id, Wstaw); return; }
            // Nie pozwól zapisać jako ukończonego etapu bez wymaganej podmiany.
            if (Wstaw() <= 0) throw new InvalidDataException("R1: brak bieżącego modelu " + id);
        }
        // Przed podpięciem napędu. Tylko kompletna belka zastępuje bazową grupę.
        if (przedrostek == "osiedle") Remont("start");
        // 9.12: linia startu — taśmy maszyny startowej, światła i wymiary toru dla biegu (punkty „zuzel_tor”)
        Bezpiecznie(przedrostek + " żużel start", () => BraxR1Zuzel.Start(root, Swiat, punkty));
        Bezpiecznie(przedrostek + " żużel kaski", () => BraxR1Zuzel.Kaski(root, Swiat, punkty));
        Bezpiecznie(przedrostek + " światła wnętrz", () => Swiatla(root, Swiat, punkty));
        int muzyk = Bezpiecznie(przedrostek + " muzyka", () => Muzyka(root, Swiat, punkty, maty, katalogSiatek));
        // 10.12: kolumny BRAXHORN AUDIO właściciela (balkon z DJ-em, maszty toru) — po muzyce (membrany w rytm, kolumny jako głośniki sali)
        Bezpiecznie(przedrostek + " głośniki", () => BraxR1Glosniki.Postaw(root, Swiat, punkty));
        // 24.11 doba (noc i dzień): klosze latarni Rynku i lampy osiedla świecą nocą (BraxLampyNoc; poziom z BraxObrazRejonu)
        int lamp = Bezpiecznie(przedrostek + " lampy nocą", () =>
        {
            var l = new List<Material>();
            foreach (var nazwa in new[] { "klosz", "lampa" }) if (maty.TryGetValue(nazwa, out var lm) && lm) l.Add(lm);
            if (l.Count == 0) return 0;
            var ln = new GameObject("Bydgoszcz: lampy nocą").AddComponent<BraxLampyNoc>(); ln.transform.SetParent(root, false);
            ln.materialy = l.ToArray();
            var kioskMaty = new List<Material>();
            foreach (var nazwaK in KioskNoca) if (maty.TryGetValue(nazwaK, out var kioskMat) && kioskMat) kioskMaty.Add(kioskMat);
            if (kioskMaty.Count > 0)
            {
                var kioskNoc = new GameObject("Bydgoszcz: kioski nocą").AddComponent<BraxLampyNoc>(); kioskNoc.transform.SetParent(root, false);
                kioskNoc.materialy = kioskMaty.ToArray(); kioskNoc.barwa = new Color(1f, .93f, .8f); kioskNoc.moc = .75f;
            }
            return l.Count + kioskMaty.Count;
        });
        int akcji = Bezpiecznie(przedrostek + " akcje", () => Akcje(root, Swiat, Obok(sciezka, przedrostek, "akcje.json")));
        Bezpiecznie(przedrostek + " maska trawy", () => { TrawaMaska(root, Obok(sciezka, przedrostek, "trawa_maska.bin"), katalogSiatek); return 1; });
        if (przedrostek == "rynek")
        {
            Remont("rynek");
            Remont("brzegi");
            Remont("zaulek");
        }
        if (przedrostek == "osiedle")
        {
            Remont("jurasza");
            Remont("pasaz");
        }
        if (mieszkania)
        {
            Remont("osiedle");
            Remont("pawilon");
            Remont("piwnice");
        }
        int lodow = Bezpiecznie(przedrostek + " LOD", () => Zasiegi(root, napisy));
        Debug.Log("BRAXHORN_BYDGOSZCZ_" + przedrostek.ToUpperInvariant() + " siatek=" + siatek + " trojkatow=" + trojkatow + " kolizji=" + kolizji + " materialow=" + maty.Count +
                  " drzew=" + drzew + " modeli_wlasciciela=" + modeli + " muzyki=" + muzyk + " lamp_noca=" + lamp + " akcji=" + akcji + " barier=" + barier + " lod=" + lodow + " bledow_zapisu=" + bledowZapisu + " punkt_zerowy=(" + zero.x + "; " + zero.y + ")");
    }

    /// <summary>Niewidzialne ściany (punkty.json → "bariery": [x0, z0, x1, z1, y0, y1], metry): Brda ucięta granicą miasta —
    /// tam nie ma muru nabrzeża, a płot granicy stoi na poziomie bulwaru; ściana od dna do 3 m nad bulwarem.</summary>
    static int Bariery(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"bariery\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int e = json.IndexOf("]]", a, StringComparison.Ordinal); if (e < 0) return 0;
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        var kol = new GameObject("Bydgoszcz: bariery (brzeg rzeki na granicy)").transform; kol.SetParent(root, false);
        int n = 0;
        foreach (var wpis in json.Substring(a, e - a).Split('['))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 6) continue;
            var v = new float[6]; bool ok = true;
            for (int k = 0; k < 6; k++) ok &= float.TryParse(pola[k].Trim().Trim(']', ' '), fs, ci, out v[k]);
            if (!ok) continue;
            Vector3 p0 = swiat(v[0], v[4], v[1]), p1 = swiat(v[2], v[4], v[3]); float h = (v[5] - v[4]) * K;
            var d = p1 - p0; d.y = 0f; float L = d.magnitude; if (L < .05f) continue;
            var bc = new GameObject("bariera").AddComponent<BoxCollider>(); bc.transform.SetParent(kol, false);
            bc.transform.position = (p0 + p1) * .5f + Vector3.up * h * .5f; bc.transform.rotation = Quaternion.LookRotation(d / L, Vector3.up);
            bc.size = new Vector3(.4f, h, L + .4f); n++;
        }
        return n;
    }

    /// <summary>Budżet kadru na telefonie (ZASADY 10.2, 800 tys./kadr): każda grupa osiedla (budynek, wyposażenie, budki) dostaje
    /// LODGroup z jednym poziomem i odcięciem po wielkości na ekranie — drobne rzeczy znikają z daleka, budynki dopiero przy
    /// horyzoncie; teren zawsze. Drzewa mają własne LOD.</summary>
    /// <remarks>8.12, 22:46–22:49 właściciel: „Na balkonie, na Starym Rynku. Brak napisu, miał być napis… w grze się nie pokazuje”.
    /// Policzone z rynek.bin: cały balkon DJ (płyta, balustrada, baner, konsoleta) to grupa „wyposazenie_balkon_dj” o wymiarze
    /// 3,14 m — jako „drobne” (próg 0,035) znikała w całości 86 m × lodBias od kamery: NISKA 60 m, ŚREDNIA 108 m (kąt 55°), a
    /// BraxZasiegDrobnych nie wydłużał zasięgu, bo promień w górę ze środka grupy trafia w gzyms kamienicy 6,75 m wyżej (uznawał
    /// balkon za wnętrze). Zasada: grupa, która niesie napis / szyld (materiał z naklejką), i każdy balkon na elewacji są
    /// architekturą — próg jak budynek (0,008), widać je tak daleko jak kamienicę.</remarks>
    internal static bool JakBudynek(string grupa, bool maNapis) => maNapis || grupa.StartsWith("wyposazenie_balkon");

    static int Zasiegi(Transform root, HashSet<Material> napisy = null)
    {
        int n = 0;
        foreach (Transform g in root)
        {
            if (!g || g.name.StartsWith("teren") || g.GetComponent<LODGroup>() || g.GetComponent<BraxClaudeMuzyka>()) continue;   // lasery: 45 m, ruchome
            var rs = g.GetComponentsInChildren<MeshRenderer>(true); if (rs.Length == 0) continue;
            bool maNapis = false;
            if (napisy != null) foreach (var r in rs) if (r && r.sharedMaterial && napisy.Contains(r.sharedMaterial)) { maNapis = true; break; }
            bool drobne = (g.name.StartsWith("wyposazenie") || g.name.StartsWith("budki") || g.name.StartsWith("zielen")) && !JakBudynek(g.name, maNapis);
            var lod = g.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(drobne ? .035f : .008f, rs) }); lod.fadeMode = LODFadeMode.None; lod.RecalculateBounds(); n++;
        }
        return n;
    }

    /// <summary>Maska trawnika (osiedle.py: zapisz_maske_trawy) → zasób BraxClaudeTrawaMaska; kępy dokłada krok trawnika miasta.</summary>
    static void TrawaMaska(Transform root, string p, string katalog)
    {
        if (!File.Exists(p)) { BraxRegion.Note("Bydgoszcz: brak maski trawnika " + p + " — trawniki bez kęp 3D"); return; }
        using (var gz = new GZipStream(File.OpenRead(p), CompressionMode.Decompress))
        using (var ms = new MemoryStream()) { gz.CopyTo(ms); var b = ms.ToArray();
            if (b.Length < 28 || Encoding.ASCII.GetString(b, 0, 4) != "BTM1") { BraxRegion.Note("Bydgoszcz: zła maska trawnika"); return; }
            var m = ScriptableObject.CreateInstance<BraxClaudeTrawaMaska>();
            m.poczatek = new Vector2(BitConverter.ToSingle(b, 4), BitConverter.ToSingle(b, 8)); m.krok = BitConverter.ToSingle(b, 12);
            m.y = BitConverter.ToSingle(b, 16); m.szer = BitConverter.ToInt32(b, 20); m.wys = BitConverter.ToInt32(b, 24);
            m.bity = new byte[b.Length - 28]; Array.Copy(b, 28, m.bity, 0, m.bity.Length);
            BraxZapisAssetu.Utworz(m, katalog + "/trawa_maska.asset");
            BraxRegionTrawa.MaskaKep(root, m);
            Debug.Log("BRAXHORN_BYDGOSZCZ_TRAWA maska " + m.szer + " × " + m.wys + " krok " + m.krok.ToString("F2") + " y " + m.y.ToString("F3")); }
    }

    /// <summary>Paleta z nagłówka BYD2 (JsonUtility nie czyta słowników — prosty podział na wpisy materiałów).</summary>
    static Dictionary<string, Mat> Paleta(string json)
    {
        var wynik = new Dictionary<string, Mat>();
        int a = json.IndexOf("\"materialy\"", StringComparison.Ordinal);
        if (a < 0) return wynik;
        int i = json.IndexOf('{', a) + 1, glebokosc = 0, start = -1; string klucz = null;
        for (; i < json.Length; i++)
        {
            char c = json[i];
            if (glebokosc == 0 && c == '"' && klucz == null)
            {
                int e = json.IndexOf('"', i + 1); klucz = json.Substring(i + 1, e - i - 1); i = e; continue;
            }
            if (c == '{') { if (glebokosc == 0) start = i; glebokosc++; }
            else if (c == '}')
            {
                if (glebokosc == 0) break;
                glebokosc--;
                if (glebokosc == 0 && klucz != null)
                {
                    try { wynik[klucz] = JsonUtility.FromJson<Mat>(json.Substring(start, i - start + 1)); } catch (Exception) { }
                    klucz = null;
                }
            }
        }
        return wynik;
    }

    // plac_rynku.py definiuje 8 m łącznie z osobnym cokołem 1,448 m oraz 3,6 m dla studzienki.
    // Po odcięciu podstawy w modelu zostały niewykorzystane wierzchołki. Ich granice zaniżają podstawę.
    static bool UstawFigureRynku(GameObject o, bool pomnik, float poziomRynku, float metr)
    {
        Bounds bryla = new Bounds();
        bool pierwszy = true;
        foreach (var mf in o.GetComponentsInChildren<MeshFilter>())
        {
            var siatka = mf.sharedMesh;
            if (!siatka) continue;
            var doModelu = o.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var v = siatka.vertices;
            for (int i = 0; i < siatka.subMeshCount; i++)
            {
                if (siatka.GetTopology(i) != MeshTopology.Triangles) continue;
                foreach (int indeks in siatka.GetIndices(i))
                {
                    var punkt = doModelu.MultiplyPoint3x4(v[indeks]);
                    if (pierwszy) { bryla = new Bounds(punkt, Vector3.zero); pierwszy = false; }
                    else bryla.Encapsulate(punkt);
                }
            }
        }
        float wysokosc = Mathf.Abs(o.transform.TransformVector(Vector3.up * bryla.size.y).y);
        if (pierwszy || wysokosc < .0001f) return false;
        float cokol = pomnik ? 1.448f : 0f;
        float rozmiar = (pomnik ? 8f : 3.6f) - cokol;
        o.transform.localScale *= rozmiar * metr / wysokosc;
        float spod = o.transform.TransformPoint(Vector3.up * bryla.min.y).y;
        o.transform.position += Vector3.up * (poziomRynku + cokol * metr - spod);
        var kolizja = o.AddComponent<BoxCollider>();
        kolizja.center = bryla.center;
        kolizja.size = bryla.size;
        Debug.Log("BRAXHORN_R1_FIGURA " + o.name + " wysokosc_m=" + rozmiar + " cokol_m=" + cokol);
        return true;
    }

    /// <summary>Modele właściciela z paczek szyfrowanych (osiedle_punkty.json → "modele": [paczka, plik, x, z, kier_x, kier_z],
    /// metry osiedla). 23.11, 22:44: bus z bosną (jego model Tripo, bez logo firm) na parkingu przed marketem przy zapiekankach.
    /// Model w metrach (BraxMiastoAssety.Postaw skaluje × K); glTFast odbija x, więc kabina (−x w glTF) jest lokalnie +x:
    /// yaw = atan2(−kier_z, kier_x) ustawia kabinę wzdłuż kier, a bok z okienkiem (+z) w stronę parkingu. Bez paczki — pomija.</summary>
    static int ModeleWlasciciela(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"modele\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int e = json.IndexOf("]]", a, StringComparison.Ordinal);              // tylko lista „modele” (kolejne klucze — nie)
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        int licz = 0;
        foreach (var wpis in json.Substring(a, (e > a ? e + 2 : json.Length) - a).Split(new[] { "[" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 6) continue;
            for (int k = 0; k < pola.Length; k++) pola[k] = pola[k].Trim().Trim('"', ' ', ']', '}', '\n', '\r');
            string paczka = pola[0], plik = pola[1];
            if (!float.TryParse(pola[2], fs, ci, out float x) || !float.TryParse(pola[3], fs, ci, out float z) ||
                !float.TryParse(pola[4], fs, ci, out float kx) || !float.TryParse(pola[5], fs, ci, out float kz)) continue;
            // 7. pole (opcjonalne): wysokość w metrach — figura linoskoczka na linie nad Brdą (rynek_punkty.json)
            float y = pola.Length > 6 && float.TryParse(pola[6], fs, ci, out float yy) ? yy : 0f;
            // 8. pole (opcjonalne, 9.12 — właściciel: „ten posąg… co wisi, to trochę większego bym zrobił, bo mało słabo
            // widoczny jest”): skala figury; stopy i tak stają na linie (niżej)
            float skalaM = pola.Length > 7 && float.TryParse(pola[7], fs, ci, out float sk) && sk > .1f ? Mathf.Clamp(sk, .25f, 4f) : 1f;
            var m = BraxMiastoAssety.Jest(paczka) ? BraxMiastoAssety.Model(paczka, plik) : null;
            if (!m) { BraxRegion.Note("Bydgoszcz: brak paczki " + paczka + "/" + plik + " — miejsce bez modelu"); continue; }
            float yaw = Mathf.Atan2(-kz, kx) * Mathf.Rad2Deg;
            var o = BraxMiastoAssety.Postaw(root, m, "Bydgoszcz: model właściciela · " + plik, swiat(x, y, z), yaw, skalaM, true, true);
            if (!o) continue;
            if (paczka == "bydgoszcz_rynek_figury" && (plik == "pomnik_walki" || plik == "studzienka"))
            {
                if (UstawFigureRynku(o, plik == "pomnik_walki", swiat(x, .12f, z).y, K))
                {
                    licz++;
                    continue;
                }
                Debug.LogWarning("BRAXHORN_R1_FIGURA brak geometrii trójkątów w " + plik);
            }
            if (y > 0f)                       // 2.12 (właściciel 01:56: „wisi za wysoko”): stopy figury na linie, bez względu na punkt zerowy modelu
            {
                var bb = BraxRegion.Bounds(o); float dy = swiat(x, y, z).y - bb.min.y;
                if (bb.size.y > .1f) o.transform.position += Vector3.up * dy;
                Debug.Log("BRAXHORN_LINOSKOCZEK " + plik + " wys=" + bb.size.y.ToString("F2") + " przesuniecie=" + dy.ToString("F2") + " lina=" + y.ToString("F2"));
            }
            // kolizja: prostopadłościan z granic siatek w układzie modelu (nie z AABB świata — model jest obrócony)
            bool jest = false; var lb = new Bounds();
            foreach (var mf in o.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh) continue; var mb = mf.sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    var lp = o.transform.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!jest) { lb = new Bounds(lp, Vector3.zero); jest = true; } else lb.Encapsulate(lp);
                }
            }
            if (jest) { var kol = o.AddComponent<BoxCollider>(); kol.center = lb.center; kol.size = lb.size; }
            licz++;
        }
        return licz;
    }

    /// <summary>Światła wnętrz (osiedle_punkty.json → "swiatla": [x, y, z, moc, zasięg], metry osiedla). 30.11, 17:36 właściciel:
    /// salka bokserska GOLDEN DRAGON przy Skłodowskiej 18 (osiedle_bdg/golden_dragon.py) — ciepłe światło opraw pod sufitem.
    /// Punktowe, bez cieni, liczone w wierzchołkach (zasada BraxClaudeBezSwiecenia); ściany sali mają wierzchołki co ~1,6 m.</summary>
    static int Swiatla(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"swiatla\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int e = json.IndexOf("]]", a, StringComparison.Ordinal);
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        int licz = 0;
        foreach (var wpis in json.Substring(a, (e > a ? e + 2 : json.Length) - a).Split(new[] { "[" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 5) continue;
            for (int k = 0; k < pola.Length; k++) pola[k] = pola[k].Trim().Trim('"', ' ', ']', '}', '\n', '\r');
            if (!float.TryParse(pola[0], fs, ci, out float x) || !float.TryParse(pola[1], fs, ci, out float y) || !float.TryParse(pola[2], fs, ci, out float z) ||
                !float.TryParse(pola[3], fs, ci, out float moc) || !float.TryParse(pola[4], fs, ci, out float zasieg)) continue;
            var l = new GameObject("Bydgoszcz: światło wnętrza " + licz).AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.position = swiat(x, y, z);
            l.type = LightType.Point; l.color = new Color(1f, .93f, .82f); l.intensity = moc; l.range = zasieg * K;
            l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForceVertex;
            licz++;
        }
        return licz;
    }

    /// <summary>Muzyka z głośników w świecie (punkty.json → "muzyka": [plik, x0, z0, x1, z1, wys, głośność, g1x, g1y, g1z, g2x, g2y,
    /// g2z, materiał świateł, bpm, faza], metry). 24.11, 14:09 właściciel: balkon z DJ-em na Starym Rynku — „sprzęt DJ, głośniki
    /// i muzyka leci”. BraxClaudeMuzyka (jak dyskoteka osiedla): „sala” = plac przed kamienicą (pełne pasmo, głośniej przy
    /// kolumnach), dalej zza budynków stłumiona; suwak muzyki z ustawień działa (BraxUstawienia). Diody pulsują w rytm.</summary>
    const string SetBalkonu = "Assets/Source/Prywatne/Miasto/bydgoszcz_balkon_dj/chometowo_club_mix_2003_cd1.ogg";
    const string SetBalkonuMapa = "Assets/Source/Prywatne/Miasto/bydgoszcz_balkon_dj/uderzenia.json";
    const float SetBalkonuBpm = 139.7f;                    // mediana tempa seta (poza zakresem mapy)

    /// <summary>Czasy uderzeń z pliku {"bpm":…, "uderzenia":[t0, t1, …]} (s od początku seta) albo null.</summary>
    static float[] MapaUderzen(string p)
    {
        if (!File.Exists(p)) return null;
        string j = File.ReadAllText(p); int a = j.IndexOf("\"uderzenia\"", StringComparison.Ordinal);
        if (a < 0) return null;
        int o = j.IndexOf('[', a), z = j.IndexOf(']', o + 1); if (o < 0 || z < 0) return null;
        var ci = System.Globalization.CultureInfo.InvariantCulture; var l = new List<float>();
        foreach (var s in j.Substring(o + 1, z - o - 1).Split(','))
            if (float.TryParse(s.Trim(), System.Globalization.NumberStyles.Float, ci, out float t)) l.Add(t);
        return l.Count > 1 ? l.ToArray() : null;
    }

    static int Muzyka(Transform root, Func<float, float, float, Vector3> swiat, string p, Dictionary<string, Material> maty, string katalog)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"muzyka\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int e = json.IndexOf("]]", a, StringComparison.Ordinal); if (e < 0) return 0;
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        int licz = 0;
        foreach (var wpis in json.Substring(a, e + 2 - a).Split(new[] { "[" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 13) continue;
            for (int k = 0; k < pola.Length; k++) pola[k] = pola[k].Trim().Trim('"', ' ', ']', '}', '\n', '\r');
            var v = new float[13]; bool ok = true;
            for (int k = 1; k < 13; k++) ok &= float.TryParse(pola[k], fs, ci, out v[k]);
            if (!ok) continue;
            string sciezka = "Assets/Claude/Audio/" + pola[0];
            // 24.11, 22:04 właściciel: „tego seta puść na balkonie na starym rynku” — set z prywatnej paczki (odszyfrowany w CI);
            // bez paczki/klucza gra dotychczasowy utwór. Set ma 71 min — jakość Vorbis 0,3 (ok. 60 MB w APK), mapa uderzeń z paczki.
            float[] mapa = null; bool zSetu = File.Exists(SetBalkonu);
            if (zSetu) { sciezka = SetBalkonu; mapa = MapaUderzen(SetBalkonuMapa); }
            if (!File.Exists(sciezka)) { BraxRegion.Note("Bydgoszcz: brak utworu " + sciezka + " — balkon bez muzyki"); continue; }
            // 10.12 (bolid 48451123164: runner zamknięty o 05:25:30 w trakcie „Start importing …chometowo_club_mix_2003_cd1.ogg”, po 3 h
            // generowania): jawne AssetDatabase.ImportAsset importuje plik od nowa także wtedy, gdy jest już zaimportowany (w tym samym
            // logu set był importowany 2 × po 79 s na starcie) — 71-min set dekodowany przy pełnej pamięci edytora zabijał build.
            // Teraz: set (i każdy utwór już wczytywalny) bez ponownego importu i bez SaveAndReimport w tym miejscu; set ma ustawienia
            // od pierwszego importu (BraxPrywatnaMuzykaImport). Gdyby setu nie było jako klipu — balkon gra utwór domyślny.
            if (!AssetDatabase.LoadAssetAtPath<AudioClip>(sciezka))
            {
                if (zSetu)
                {
                    BraxRegion.Note("Bydgoszcz: set z paczki nie zaimportował się na starcie buildu — balkon gra utwór domyślny (bez importu 71 min teraz)");
                    zSetu = false; mapa = null; sciezka = "Assets/Claude/Audio/" + pola[0];
                    if (!File.Exists(sciezka)) continue;
                }
                AssetDatabase.ImportAsset(sciezka, ImportAssetOptions.ForceSynchronousImport);
            }
            float jakosc = zSetu ? BraxPrywatnaMuzykaImport.JakoscSetu : .6f;   // 10.12: set ma te ustawienia od pierwszego importu (bez reimportu)
            if (!zSetu && AssetImporter.GetAtPath(sciezka) is AudioImporter imp)
            {
                var st = imp.defaultSampleSettings;                       // strumień z pliku (telefon: bez całego utworu w RAM)
                if (st.loadType != AudioClipLoadType.Streaming || st.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(st.quality - jakosc) > .01f)
                {
                    st.loadType = AudioClipLoadType.Streaming; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = jakosc;
                    imp.defaultSampleSettings = st; imp.loadInBackground = true; imp.SaveAndReimport();
                }
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(sciezka);
            if (!clip) { BraxRegion.Note("Bydgoszcz: utwór " + sciezka + " się nie wczytał"); continue; }
            Vector3 c0 = swiat(v[1], 0f, v[2]), c1 = swiat(v[3], v[5], v[4]);
            var b = new Bounds(); b.SetMinMax(Vector3.Min(c0, c1), Vector3.Max(c0, c1));
            var go = new GameObject("Bydgoszcz: muzyka · balkon DJ"); go.transform.SetParent(root, false); go.transform.position = b.center;
            var mz = go.AddComponent<BraxClaudeMuzyka>();
            mz.utwor = clip; mz.wnetrze = b; mz.glosnosc = Mathf.Clamp(v[6], .05f, 1f); mz.wygaszenie = 3f; mz.zasiegZewn = 40f * K;
            mz.glosniki = new[] { swiat(v[7], v[8], v[9]), swiat(v[10], v[11], v[12]) };
            if (pola.Length >= 16 && maty.TryGetValue(pola[13], out var led) && led)
            {
                var puls = go.AddComponent<BraxPulsSwiatla>(); puls.material = led;
                if (float.TryParse(pola[14], fs, ci, out float bpm)) puls.bpm = bpm;
                if (float.TryParse(pola[15], fs, ci, out float faza)) puls.faza = faza;
                if (mapa != null) { puls.mapa = mapa; puls.faza = 0f; puls.bpm = SetBalkonuBpm; }
            }
            // 24.11, 14:40 właściciel: „daj lasery, że w nocy będą odpalać, ruszające się i migające” — dwie głowice na narożnikach
            // balustrady (pola 16–21), kierunek frontu (22–23); wachlarze promieni (shader klubu NOVA: addytywny, bez głębi)
            var l = new float[8]; bool okL = pola.Length >= 24;
            for (int k = 0; okL && k < 8; k++) okL &= float.TryParse(pola[16 + k], fs, ci, out l[k]);
            if (okL)
            {
                var promien = Wachlarz("laser_balkonu_wachlarz", 7, 44f, 45f * K, .012f * K, .14f * K, katalog);
                var piv = new List<Transform>();
                for (int i = 0; i < 2 && promien; i++)
                {
                    var lm = LaserMaterial("laser_balkonu_" + (i + 1), i == 0 ? new Color(.15f, 1f, .25f) : new Color(1f, .15f, .7f), katalog);
                    if (!lm) break;
                    var t = new GameObject("laser balkonu " + (i + 1)).transform; t.SetParent(go.transform, true);
                    t.position = swiat(l[i * 3], l[i * 3 + 1], l[i * 3 + 2]);
                    t.rotation = Quaternion.LookRotation(new Vector3(l[6], 0f, l[7]), Vector3.up);
                    var w = new GameObject("wachlarz promieni"); w.transform.SetParent(t, false);
                    w.AddComponent<MeshFilter>().sharedMesh = promien;
                    var wr = w.AddComponent<MeshRenderer>(); wr.sharedMaterial = lm; wr.shadowCastingMode = ShadowCastingMode.Off; wr.receiveShadows = false;
                    piv.Add(t);
                }
                if (piv.Count > 0)
                {
                    var las = go.AddComponent<BraxLaseryBalkonu>(); las.lasery = piv.ToArray(); las.bpm = float.TryParse(pola[14], fs, ci, out float bl) ? bl : 138f;
                    if (float.TryParse(pola[15], fs, ci, out float fl)) las.faza = fl;
                    if (mapa != null) { las.mapa = mapa; las.faza = 0f; las.bpm = SetBalkonuBpm; }
                }
            }
            licz++;
            Debug.Log("BRAXHORN_BYDGOSZCZ_MUZYKA " + clip.name + " " + clip.length.ToString("F0") + " s, plac " + b.size + ", głośniki " + mz.glosniki.Length
                      + (zSetu ? ", set z paczki prywatnej, uderzeń w mapie " + (mapa != null ? mapa.Length : 0) : ", utwór domyślny"));
        }
        return licz;
    }

    /// <summary>Wachlarz promieni lasera (jak w klubie NOVA): każdy promień = dwa skrzyżowane pasy od głowicy (uv.y 0 → 1 wzdłuż),
    /// rozpiętość w stopniach wokół osi pionowej, jednostki gry.</summary>
    static Mesh Wachlarz(string nazwa, int ile, float rozp, float dl, float w0, float w1, string katalog)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
        for (int i = 0; i < ile; i++)
        {
            float a = ile == 1 ? 0f : Mathf.Lerp(-rozp * .5f, rozp * .5f, i / (float)(ile - 1));
            var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            foreach (var bok in new[] { Vector3.Cross(Vector3.up, d).normalized, Vector3.up })
            {
                int k = v.Count;
                v.Add(-bok * w0); v.Add(bok * w0); v.Add(d * dl + bok * w1); v.Add(d * dl - bok * w1);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
                tr.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
        }
        var m = new Mesh { name = "Bydgoszcz " + nazwa }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
        try { BraxZapisAssetu.Utworz(m, katalog + "/" + nazwa + ".asset"); } catch (Exception e) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_BYDGOSZCZ laser: " + e.Message); }
        return m;
    }

    static Material LaserMaterial(string nazwa, Color c, string katalog)
    {
        var sh = Shader.Find("Braxhorn/WnetrzaPromien");
        if (!sh) { BraxRegion.Note("Bydgoszcz: brak shadera Braxhorn/WnetrzaPromien — balkon bez laserów"); return null; }
        var m = new Material(sh) { name = "Bydgoszcz: " + nazwa };
        m.SetColor("_Tint", c); m.SetFloat("_Moc", 1.6f);
        try { BraxZapisAssetu.Utworz(m, katalog + "/" + nazwa + ".mat"); } catch (Exception e) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_BYDGOSZCZ laser: " + e.Message); }
        return m;
    }

    [Serializable] class AkcjaJ { public string id, etykieta, odpowiedz, mowca; public float x, y, z, promien = 1.7f, kier_x, kier_z; }
    [Serializable] class AkcjeJ { public AkcjaJ[] akcje; }

    /// <summary>Punkty akcji osiedla (osiedle_akcje.json, metry): 24.11 00:16 — bus z bosną: „KUP BOSNĘ” przy okienku i miejsce
    /// sprzedawcy za ladą (znacznik z kierunkiem twarzą do okienka — dla obsady, gdy ludzie będą włączeni, i dla pracy gracza).</summary>
    static int Akcje(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        var dane = JsonUtility.FromJson<AkcjeJ>(File.ReadAllText(p));
        if (dane == null || dane.akcje == null) return 0;
        int n = 0; var wg = new Dictionary<string, BraxPunktAkcji>();
        foreach (var a in dane.akcje)
        {
            var pos = swiat(a.x, a.y, a.z);
            var pk = BraxMiastoA.Akcja(root, a.id, a.etykieta, a.odpowiedz, pos, a.promien * K);
            if (!pk) continue;
            if (a.kier_x != 0f || a.kier_z != 0f) pk.transform.rotation = Quaternion.LookRotation(new Vector3(a.kier_x, 0f, a.kier_z), Vector3.up);
            wg[a.id] = pk; n++;
        }
        foreach (var a in dane.akcje)                                   // dymek kupna nad sprzedawcą (punkt obsady)
            if (!string.IsNullOrEmpty(a.mowca) && wg.TryGetValue(a.id, out var pk) && wg.TryGetValue(a.mowca, out var m)) pk.mowca = m.transform;
        return n;
    }

    public const float ZakopanieDrzewa = .25f;   // m (7.12) — pień w gruncie
    /// <summary>Drzewa z osiedle_punkty.json — modele z biblioteki właściciela (drzewo_verdant, las_sosna_a).</summary>
    static int Drzewa(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"drzewa\"", StringComparison.Ordinal), b = json.IndexOf("\"latarnie\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        string czesc = json.Substring(a, (b > a ? b : json.Length) - a);
        int licz = 0;
        foreach (var wpis in czesc.Split('['))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 3) continue;
            if (!float.TryParse(pola[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x)) continue;
            if (!float.TryParse(pola[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float z)) continue;
            string typ = pola[2].Trim().Trim(']', '"', ' ', '}');
            // 2.12 (rynek_bdg/teren_wys.py): czwarte pole — wysokość podstawy w metrach (taras, nabrzeże dolne, Grodzka)
            float y0 = .08f;
            if (pola.Length > 3 && float.TryParse(pola[3].Trim().Trim(']', '}', ' '), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float yy)) y0 = yy;
            // 8.12 (właściciel 22:50–23:01: „te twoje drzewa to są do wywalenia… Daj tam jakieś inne drzewa, normalne, prawdziwe”,
            // „Chodziło o drzewa koło tego urzędu”): piąte pole — wysokość w metrach, szóste — szerokość względem naturalnej.
            // Typ wl_* = drzewo z paczki właściciela (BraxR1DrzewaWlasciciela: iglaki Conifers BOTD, brzozy R3DWorks);
            // typ krzew_* = krzew 3D z biblioteki (Poly Haven). Bez paczki: model 3D z biblioteki — nigdy karta.
            var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
            float hPole = 0f, szer = 1f;
            if (pola.Length > 4 && float.TryParse(pola[4].Trim().Trim(']', '}', ' '), fs, ci, out float hh)) hPole = hh;
            if (pola.Length > 5 && float.TryParse(pola[5].Trim().Trim(']', '}', ' '), fs, ci, out float ss)) szer = ss;
            var pos = swiat(x, y0, z);
            // Przystanek przy końcu T-R1. Ten sam model na wolnym fragmencie trawnika.
            if (Mathf.Abs(pos.x + 84.26678f) < .3f && Mathf.Abs(pos.z - 870.78356f) < .3f)
                pos = new Vector3(-82.5f, pos.y, 865f);
            float yaw = (licz * 137.5f) % 360f;
            // 8.12, 23:49 właściciel: „Drzewa mają być realistyczne, nie muszą być takie same jak na zdjęciach, ale mają być
            // realne, proste” — KAŻDE drzewo z punktów (Stare Miasto, osiedle, stadion), nie tylko park urzędu, to model z jego
            // paczki: duże → duża brzoza 13 m, średnie → brzoza 9 m, młode → brzoza 5,5 m, iglaste → świerk 14 / 9 m na
            // przemian. Dawne drzewa (pień + korona z kart-gałązek) zostają tylko jako zamiennik, gdy paczki nie ma.
            bool zPunktu = typ.StartsWith("wl_", StringComparison.Ordinal);
            string typWl = zPunktu ? typ : BraxR1DrzewaWlasciciela.Zamiast(typ, licz);
            if (typWl != null)
            {
                float hWl = hPole > 0f ? hPole : BraxR1DrzewaWlasciciela.WysokoscDomyslna(typ, typWl);
                var d = BraxR1DrzewaWlasciciela.Posadz(root, typWl, pos, hWl, yaw, szer);
                if (d)
                {
                    var kw = new GameObject("Bydgoszcz: pień kolizja").AddComponent<CapsuleCollider>(); kw.transform.SetParent(root, false);
                    kw.transform.position = pos + Vector3.up * 1.5f; kw.radius = .3f; kw.height = 3f;
                    BraxRegionTrawa.Drzewo(pos);
                    licz++; continue;
                }
                if (zPunktu) typ = BraxR1DrzewaWlasciciela.ToBrzoza(typ) ? "mlode" : "iglaste";
            }
            bool krzew = typ.StartsWith("krzew_", StringComparison.Ordinal);
            // 23.11 wieczorem (właściciel: „zwróć uwagę na drzewa”): młode = las_drzewko (tree_small_02 na telefon), liściaste =
            // pień drzewo_verdant + korona z kart-gałązek drzewo_klaster (bez płaskich trójkątnych liści), iglaste = las_sosna_a
            string id = krzew ? typ : typ == "iglaste" ? "las_sosna_a" : typ == "mlode" ? "las_drzewko" : "drzewo_verdant";
            float h = hPole > 0f ? hPole : typ == "duze" ? 13f : typ == "srednie" ? 9f : typ == "mlode" ? 5.5f : krzew ? 1.5f : 14f;
            var src = krzew ? (typ == "krzew_niski" ? BraxRegion.Model("shrub_03", "shrub_01", "park_shrub") : BraxRegion.Model("shrub_02", "shrub_04", "park_shrub"))
                            : BraxRegion.Model(id);
            if (!src) continue;
            var o = BraxRegion.Put(root, src, "Bydgoszcz: " + id, pos, yaw, 1f, false);
            if (!o) continue;
            if (krzew) { } else if (id == "drzewo_verdant") Korona(o, licz & 1); else BraxRegion.TreeLods(o);
            float wys = 0f; foreach (var rr in o.GetComponentsInChildren<Renderer>()) wys = Mathf.Max(wys, rr.bounds.max.y - pos.y);
            if (wys > .01f) { float f = h * K / wys; o.transform.localScale *= f; o.transform.position = pos + (o.transform.position - pos) * f; }
            // 7.12 (właściciel: „drzewa są źle wsadzone, bo nie są zakopane w ziemi”): pień 25 cm w gruncie — podstawa pnia nie
            // wisi nad trawnikiem, krawężnikiem ani na lekkim spadku (log BRAXHORN_UZIEMIENIE: 767 roślin opuszczanych, 308 bez gruntu)
            o.transform.position -= Vector3.up * ((krzew ? .06f : ZakopanieDrzewa) * K);
            if (!krzew)
            {
                var kol = new GameObject("Bydgoszcz: pień kolizja").AddComponent<CapsuleCollider>(); kol.transform.SetParent(root, false);
                kol.transform.position = pos + Vector3.up * 1.5f; kol.radius = .3f; kol.height = 3f;
            }
            BraxRegionTrawa.Drzewo(pos);
            licz++;
        }
        if (BraxR1DrzewaWlasciciela.Posadzone > 0)
            Debug.Log("BRAXHORN_R1_DRZEWA " + Path.GetFileName(p) + ": drzew właściciela razem " + BraxR1DrzewaWlasciciela.Posadzone + " (iglaków " + BraxR1DrzewaWlasciciela.Iglakow + ", brzóz " + BraxR1DrzewaWlasciciela.Brzoz + ")");
        BraxR1DrzewaWlasciciela.Sprzataj();
        return licz;
    }

    // Korona z kart-gałązek (unity-tools/claude/drzewo_klaster.py; te same zasoby i shader co drzewa osiedla R2, kod własny —
    // nie ruszamy cudzego rejonu). Siatki liscie_0..3 mają ten sam układ współrzędnych co liście drzewo_verdant.
    const string KlasterDir = "Assets/Source/Claude/Osiedle/models/drzewo_klaster/";
    static Mesh[] klLiscie; static Material[] klMat; static bool klProba;

    static bool KlasterWczytaj()
    {
        if (klMat != null) return true;
        if (klProba) return false; klProba = true;
        string glb = KlasterDir + "drzewo_klaster.glb", atlas = KlasterDir + "galazki.png";
        if (!File.Exists(glb) || !File.Exists(atlas)) { BraxRegion.Note("Bydgoszcz: brak drzewo_klaster — korony z liści drzewo_verdant"); return false; }
        AssetDatabase.ImportAsset(glb, ImportAssetOptions.ForceSynchronousImport);
        var siatki = new List<Mesh>(); foreach (var a in AssetDatabase.LoadAllAssetsAtPath(glb)) if (a is Mesh m) siatki.Add(m);
        Mesh M(string n) { foreach (var m in siatki) if (m.name == n) return m; return null; }
        klLiscie = new[] { M("liscie_0"), M("liscie_1"), M("liscie_2"), M("liscie_3") };
        foreach (var m in klLiscie) if (!m) { klLiscie = null; BraxRegion.Note("Bydgoszcz: drzewo_klaster bez liscie_0..3"); return false; }
        var imp = AssetImporter.GetAtPath(atlas) as TextureImporter;
        if (imp)
        {
            imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = .45f;
            imp.wrapMode = TextureWrapMode.Clamp; imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(atlas); var sh = Shader.Find("Braxhorn/OsiedleLiscie");
        if (!tex || !sh) { BraxRegion.Note("Bydgoszcz: brak atlasu gałązek albo shadera OsiedleLiscie"); return false; }
        var b = klLiscie[0].bounds; klMat = new Material[2];
        var ziel = new[] { (new Color(.310f, .522f, .147f), new Color(.408f, .553f, .164f)), (new Color(.36f, .50f, .15f), new Color(.30f, .47f, .13f)) };
        for (int v = 0; v < 2; v++)
        {
            var m = new Material(sh) { name = "Bydgoszcz: liście drzew (gałązki) " + v, enableInstancing = true, mainTexture = tex };
            m.SetColor("_Leaf", ziel[v].Item1); m.SetColor("_Leaf2", ziel[v].Item2); m.SetFloat("_InnerDark", .35f); m.SetFloat("_Recolor", .85f);
            m.SetFloat("_MeanGamma", .10993f); m.SetFloat("_MeanLinear", .014248f); m.SetFloat("_Cutoff", .45f);
            m.SetVector("_Center", b.center + new Vector3(0, b.extents.y * .15f, 0)); m.SetVector("_Radius", b.extents);
            BraxZapisAssetu.Utworz(m, Out + "/liscie_galazki_" + v + ".mat"); klMat[v] = m;
        }
        return true;
    }

    static void Korona(GameObject o, int odmiana)
    {
        if (!KlasterWczytaj()) { BraxRegion.TreeLods(o); return; }
        Renderer pien = null; var lv = new Renderer[4];
        foreach (var r in o.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name == "pien") pien = r;
            for (int k = 0; k < 4; k++) if (r.name == "liscie_" + k || (r.transform.parent && r.transform.parent.name == "liscie_" + k)) { if (!lv[k]) lv[k] = r; }
        }
        if (!pien || !lv[0]) { BraxRegion.TreeLods(o); return; }
        var lods = new List<LOD>(); float[] prog = { .40f, .18f, .075f, .012f };
        for (int k = 0; k < 4; k++)
        {
            var r = lv[k];
            if (!r) { if (k < 3) continue; var g = new GameObject("liscie_3"); g.transform.SetParent(lv[0].transform.parent, false);
                g.transform.localPosition = lv[0].transform.localPosition; g.transform.localRotation = lv[0].transform.localRotation; g.transform.localScale = lv[0].transform.localScale;
                g.AddComponent<MeshFilter>(); r = g.AddComponent<MeshRenderer>(); }
            var mf = r.GetComponent<MeshFilter>(); if (!mf) continue;
            mf.sharedMesh = klLiscie[k]; r.sharedMaterial = klMat[odmiana & 1];
            r.shadowCastingMode = k <= 1 ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true;
            lods.Add(new LOD(prog[k], new[] { pien, r }));
        }
        var lod = o.GetComponent<LODGroup>(); if (!lod) lod = o.AddComponent<LODGroup>();
        lod.SetLODs(lods.ToArray()); lod.fadeMode = LODFadeMode.CrossFade; lod.animateCrossFading = true; lod.RecalculateBounds();
    }
}

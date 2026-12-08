using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// MIASTO R1 — DRZEWA WŁAŚCICIELA (paczka Asset Store z 7.12.2026: iglaki Forst Conifers [BOTD], brzozy R3DWorks).
// 8.12.2026, 22:50 właściciel: „te twoje drzewa to są do wywalenia… Daj tam jakieś inne drzewa, normalne, prawdziwe”;
// 23:01: „Chodziło o drzewa koło tego urzędu” — park przed Urzędem Miasta na Starym Rynku stał z rysowanych kart
// (pierzeja_zach.drzewo: śliwa-serce, świerk-trójkąt). Karty wyleciały; w tych samych miejscach stają modele 3D z paczki
// właściciela, tak jak stawia je Miasto Mistrzów (BraxChampionsDrzewaWlasciciela — ten sam sposób, kod własny R1).
//
// Skąd pliki: unity-tools/claude/r1_drzewa_wlasciciela.py rozpakowuje w CI zaszyfrowaną paczkę
// braxhorn-assetstore-roslinnosc-01 na ścieżki Assets/Forst/… i Assets/R3DWorks/… (w .gitignore; licencja Asset Store —
// w repo tylko zaszyfrowane). Bez klucza / paczki: Posadz zwraca null, a BraxBydgoszcz.Drzewa stawia w tym miejscu model 3D
// z biblioteki (jodła, młode drzewo) — nigdy kartę.
//
// IGLAKI: gotowe prefaby dla wbudowanego potoku renderowania (shadery CTI z paczki, 2 poziomy szczegółów + billboard),
// stawiane bez przeróbek. BRZOZY: materiały paczki są dla URP, więc drzewo składane jest z oryginalnych siatek i tekstur
// z materiałem gry (Braxhorn/R1Drzewo), tekstury 4K importowane w 2K, poziomy szczegółów z siatek pliku; duża brzoza
// zaczyna od trzeciego poziomu (19 tys. trójkątów — pierwsze dwa mają 67 i 45 tys.), krzyż z kart z pliku tylko na daleko.
public static class BraxR1DrzewaWlasciciela
{
    static float K => BraxClaudeOsiedle.K;
    public const string Katalog = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/";
    public const string BrzozyKatalog = "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/";
    public const string ShaderDrzewa = "Braxhorn/R1Drzewo";
    public const float ProgAlfy = .17f, KartaPonizej = .09f, ZnikaPonizej = .012f;
    // telefon (R1 jest na granicy pamięci): kolor liści i kory 2K, mapa normalnych 1K, karty na daleko 1K
    public const int TeksturaMaks = 2048, TeksturaNormalne = 1024, TeksturaKarty = 1024, KartaTrojkatow = 100;
    public static int Posadzone, Iglakow, Brzoz;
    static bool ostrzezono;
    static readonly Dictionary<string, GameObject> wzory = new Dictionary<string, GameObject>();

    /// <summary>Gatunek z punktów generatora (rynek_punkty.json „drzewa”, typ wl_*) → plik źródłowy w paczce.</summary>
    public static string Zrodlo(string typ)
    {
        switch (typ)
        {
            case "wl_swierk": return "PF Conifer Medium BOTD";
            case "wl_swierk_wysoki": return "PF Conifer Tall BOTD";
            case "wl_tuja": return "PF Conifer Small BOTD";
            case "wl_cis": return "PF Conifer Medium BOTD";
            case "wl_brzoza": return "birch_medium_001";
            case "wl_brzoza_duza": return "birch_big_002";
            default: return null;
        }
    }
    public static bool ToBrzoza(string typ) => typ != null && typ.StartsWith("wl_brzoza", StringComparison.Ordinal);

    /// <summary>8.12, 23:49 („Drzewa mają być realistyczne… realne, proste”): dawny typ drzewa z punktów (duze / srednie /
    /// mlode / iglaste) → drzewo z paczki właściciela; krzewy i nieznane typy — null (bez zmian).</summary>
    public static string Zamiast(string typ, int nr)
    {
        switch (typ)
        {
            case "duze": return "wl_brzoza_duza";
            case "srednie": return "wl_brzoza";
            case "mlode": return "wl_brzoza";
            case "iglaste": return (nr & 1) == 0 ? "wl_swierk_wysoki" : "wl_swierk";
            default: return null;
        }
    }

    /// <summary>Wysokość (m), gdy punkt jej nie podaje: jak dawne drzewa tego typu (13 / 9 / 5,5 m; świerk 14 albo 9 m).</summary>
    public static float WysokoscDomyslna(string typ, string typWl) =>
        typ == "duze" ? 13f : typ == "srednie" ? 9f : typ == "mlode" ? 5.5f : typWl == "wl_swierk_wysoki" ? 14f : typWl == "wl_swierk" ? 9f : 9f;
    /// <summary>Od którego poziomu szczegółów pliku zaczyna telefon (duża brzoza: 0 i 1 mają 67 i 45 tys. trójkątów).</summary>
    public static int OdPoziomu(string plik) => plik == "birch_big_002" ? 2 : 0;

    static string Fbx(string n) => BrzozyKatalog + n + "/" + n + ".fbx";
    static string Tekstura(string n, string co) => BrzozyKatalog + n + "/" + n + ".fbm/" + n + co + ".png";
    public static bool JestIglak(string n) => File.Exists(Katalog + n + ".prefab");
    public static bool JestBrzoza(string n) => File.Exists(Fbx(n)) && File.Exists(Tekstura(n, "_Color"));
    static string Mat => BraxRegion.Out + "/DrzewaWlasciciela";

    static Texture2D Obraz(string path, bool normalne, int maks)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); imp = AssetImporter.GetAtPath(path) as TextureImporter; }
        if (imp == null) return null;
        imp.textureType = normalne ? TextureImporterType.NormalMap : TextureImporterType.Default; imp.sRGBTexture = !normalne;
        imp.maxTextureSize = maks; imp.mipmapEnabled = true; imp.anisoLevel = 4; imp.wrapMode = TextureWrapMode.Repeat;
        if (!normalne)
        {
            // liście z alfą: mipmapy trzymają pokrycie przy progu wycięcia — korony z daleka nie chudną i nie migoczą
            imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = true;
            imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = ProgAlfy;
        }
        imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MaterialBrzozy(string n, bool karta)
    {
        var kolor = Obraz(Tekstura(n, karta ? "_Billboard_Color" : "_Color"), false, karta ? TeksturaKarty : TeksturaMaks);
        if (!kolor) throw new InvalidOperationException("brak tekstury koloru brzozy " + n);
        string np = Tekstura(n, karta ? "_Billboard_Normal" : "_Normal");
        var normalne = File.Exists(np) ? Obraz(np, true, karta ? TeksturaKarty : TeksturaNormalne) : null;
        var shader = Shader.Find(ShaderDrzewa); bool wlasny = shader && !ShaderUtil.ShaderHasError(shader);
        if (!wlasny)
        {
            Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_DRZEWA shader " + ShaderDrzewa + (shader ? " ma błąd" : " brak") + " — brzoza " + n + " na Standard z wycięciem (liście widać z jednej strony)");
            shader = Shader.Find("Standard");
        }
        var m = new Material(shader) { name = "R1 brzoza właściciela " + n + (karta ? " (karta na daleko)" : ""), mainTexture = kolor, enableInstancing = true };
        m.SetFloat("_Cutoff", ProgAlfy); m.SetFloat("_Glossiness", .08f);
        if (normalne) { m.SetTexture("_BumpMap", normalne); m.EnableKeyword("_NORMALMAP"); }
        if (!wlasny) { m.SetFloat("_Mode", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450; }
        BraxBydgoszcz.Folder(Mat);
        BraxZapisAssetu.Utworz(m, Mat + "/drzewo_" + n + (karta ? "_karta" : "") + ".mat");
        return m;
    }

    // wzór brzozy: siatki pliku od najgęstszej, ostatnia (krzyż z kart) na daleko; telefon zaczyna od poziomu odPoziomu
    static GameObject WzorBrzozy(string n, int odPoziomu)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx(n));
        if (!src) throw new InvalidOperationException("brak modelu brzozy " + n);
        var d = Object.Instantiate(src); d.name = "R1 brzoza właściciela " + n + " (wzór)";
        if (PrefabUtility.IsPartOfPrefabInstance(d)) PrefabUtility.UnpackPrefabInstance(d, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        var siatki = d.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && f.GetComponent<MeshRenderer>()).OrderByDescending(f => f.sharedMesh.triangles.Length).ToList();
        if (siatki.Count < 2) { Object.DestroyImmediate(d); throw new InvalidOperationException("brzoza " + n + ": w pliku " + siatki.Count + " siatek, potrzebne poziomy szczegółów i karta"); }
        var karta = siatki[siatki.Count - 1]; bool jestKarta = karta.sharedMesh.triangles.Length / 3 <= KartaTrojkatow;
        var poziomy = siatki.Take(jestKarta ? siatki.Count - 1 : siatki.Count).Skip(Mathf.Min(odPoziomu, siatki.Count - (jestKarta ? 2 : 1))).ToList();
        foreach (var f in siatki.Where(f => !poziomy.Contains(f) && !(jestKarta && f == karta)).ToArray()) Object.DestroyImmediate(f.gameObject);
        Material lisc = MaterialBrzozy(n, false), daleko = jestKarta ? MaterialBrzozy(n, true) : null;
        var lody = new List<LOD>();
        for (int i = 0; i < poziomy.Count; i++)
        {
            var r = poziomy[i].GetComponent<MeshRenderer>(); r.enabled = true; poziomy[i].gameObject.SetActive(true);
            r.sharedMaterials = Enumerable.Repeat(lisc, poziomy[i].sharedMesh.subMeshCount).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true;
            // przejścia: najgęstszy poziom tylko z bliska, potem po równo w dół do karty
            lody.Add(new LOD(Mathf.Lerp(.45f, KartaPonizej, (i + 1f) / poziomy.Count), new Renderer[] { r }));
        }
        if (jestKarta)
        {
            var r = karta.GetComponent<MeshRenderer>(); r.enabled = true; karta.gameObject.SetActive(true);
            r.sharedMaterials = Enumerable.Repeat(daleko, karta.sharedMesh.subMeshCount).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off;
            lody.Add(new LOD(ZnikaPonizej, new Renderer[] { r }));
        }
        var grupa = d.GetComponent<LODGroup>(); if (!grupa) grupa = d.AddComponent<LODGroup>();
        grupa.fadeMode = LODFadeMode.None; grupa.SetLODs(lody.ToArray()); grupa.RecalculateBounds();
        Debug.Log("BRAXHORN_R1_DRZEWA brzoza " + n + ": poziomy " + string.Join(" / ", poziomy.Select(f => (f.sharedMesh.triangles.Length / 3).ToString())) + " trójkątów" + (jestKarta ? " + karta na daleko" : ""));
        return d;
    }

    static GameObject Wzor(string typ)
    {
        string plik = Zrodlo(typ); if (plik == null) return null;
        if (wzory.TryGetValue(plik, out var w) && w) return w;
        if (ToBrzoza(typ))
        {
            if (!JestBrzoza(plik)) return null;
            try { w = WzorBrzozy(plik, OdPoziomu(plik)); }
            catch (Exception e) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_DRZEWA brzoza " + plik + ": " + e.Message); w = null; }
        }
        else w = JestIglak(plik) ? AssetDatabase.LoadAssetAtPath<GameObject>(Katalog + plik + ".prefab") : null;
        if (w) wzory[plik] = w;
        return w;
    }

    /// <summary>Wysokość drzewa nad podstawą (same siatki — billboard ma własne, umowne granice).</summary>
    static float Wysokosc(GameObject o, float y0)
    {
        float wys = 0f;
        foreach (var r in o.GetComponentsInChildren<MeshRenderer>(true)) wys = Mathf.Max(wys, r.bounds.max.y - y0);
        return wys;
    }

    /// <summary>Niejednolita skala (tuja wąska, cis szeroki): billboard z paczki nie zna takiej skali — poziom z billboardem
    /// odpada, ostatni poziom siatki zostaje do końca zasięgu.</summary>
    static void BezBillboardu(GameObject o)
    {
        var g = o.GetComponent<LODGroup>(); if (!g) return;
        var lody = g.GetLODs().Where(l => l.renderers != null && l.renderers.Length > 0 && !l.renderers.Any(r => r is BillboardRenderer)).ToArray();
        if (lody.Length == 0 || lody.Length == g.lodCount) return;
        lody[lody.Length - 1].screenRelativeTransitionHeight = ZnikaPonizej;
        foreach (var b in o.GetComponentsInChildren<BillboardRenderer>(true)) { if (b.gameObject != o) Object.DestroyImmediate(b.gameObject); else Object.DestroyImmediate(b); }
        g.SetLODs(lody); g.RecalculateBounds();
    }

    /// <summary>Stawia drzewo właściciela: typ wl_* z punktów, pos — podstawa pnia w świecie gry, wysM — docelowa wysokość
    /// w metrach, szer — szerokość względem naturalnej (1 = bez zmian). Zwraca null, gdy paczki nie ma (wołający stawia
    /// zamiennik 3D z biblioteki).</summary>
    public static GameObject Posadz(Transform root, string typ, Vector3 pos, float wysM, float yaw, float szer = 1f)
    {
        var wzor = Wzor(typ);
        if (!wzor)
        {
            if (!ostrzezono) BraxRegion.Note("Bydgoszcz: brak drzew właściciela (paczka braxhorn-assetstore-roslinnosc-01, unity-tools/claude/r1_drzewa_wlasciciela.py) — w ich miejscu modele 3D z biblioteki");
            ostrzezono = true; return null;
        }
        var d = Object.Instantiate(wzor, root);
        d.name = "Bydgoszcz: drzewo właściciela · " + Zrodlo(typ) + " (" + typ + ")";
        d.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        float wys = Wysokosc(d, pos.y);
        if (wys < .05f) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_DRZEWA " + typ + " bez siatek — pominięte"); Object.DestroyImmediate(d); return null; }
        float f = wysM > 0f ? wysM * K / wys : K; szer = Mathf.Clamp(szer, .3f, 2.5f);
        var s = d.transform.localScale; d.transform.localScale = new Vector3(s.x * f * szer, s.y * f, s.z * f * szer);
        if (Mathf.Abs(szer - 1f) > .05f) BezBillboardu(d);
        d.transform.position = pos - Vector3.up * (BraxBydgoszcz.ZakopanieDrzewa * K);          // pień 25 cm w gruncie (7.12)
        foreach (var t in d.GetComponentsInChildren<Transform>(true))
        {
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);                                // poziomy szczegółów
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);                  // skrypty paczki nie są wypakowywane
        }
        Posadzone++; if (ToBrzoza(typ)) Brzoz++; else Iglakow++;
        return d;
    }

    /// <summary>Po posadzeniu wszystkich drzew pliku punktów: wzory brzóz (obiekty sceny) znikają, zostają kopie.</summary>
    public static void Sprzataj()
    {
        foreach (var kv in wzory.ToArray())
            if (kv.Value && !EditorUtility.IsPersistent(kv.Value)) Object.DestroyImmediate(kv.Value);
        wzory.Clear();
    }
}

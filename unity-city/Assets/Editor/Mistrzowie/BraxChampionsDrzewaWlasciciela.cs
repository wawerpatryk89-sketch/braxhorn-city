using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// DRZEWA WŁAŚCICIELA w Mieście Mistrzów (właściciel 7.12.2026 18:49: "R1 dostał drzewa i takie inne rzeczy ... będziesz też
// powstawiasz ... bardziej palmy, ale wiadomo, jakieś drzewka też możesz zrobić"; 22:36: "Wysyłam ci drzewa, tylko
// akceptujemy modele, które są dobrej jakości").
//
// Z dwóch przysłanych paczek Unity przyjęte na teraz są IGLAKI (Forst - Conifers [BOTD]): cztery drzewa 8-28 m, po dwa
// poziomy szczegółów (2-6 tys. trójkątów) i billboard na daleko, tekstury 2K, gotowe prefaby dla wbudowanego potoku
// renderowania (shadery CTI w paczce) - stawiane takie, jakie są, bez przeróbek. Wracają w buildzie z zaszyfrowanej paczki
// (unity-tools/mistrzowie/drzewa_wlasciciela.py) na swoje ścieżki Assets/Forst/..., bez skryptów paczki (drzewa ich nie
// potrzebują; wiatr CTI bez skryptu stoi).
// BRZOZY (R3DWorks - Riverside Plants; R1 dostało te same dwie paczki, właściciel 22:48-22:50): modele dobrej jakości,
// ale ich materiały są zrobione dla innego potoku renderowania (URP) - w tej grze byłyby różowe. Dlatego brzozy są
// składane tu z oryginalnych siatek i tekstur: materiał gry (Braxhorn/ChampionsDrzewo: wycięcie alfą, obie strony, światło
// i cienie gry), tekstury 4K importowane w 2K (telefon), poziomy szczegółów z siatek pliku. Duża brzoza ma w pliku 67 i 45
// tys. trójkątów na dwóch pierwszych poziomach - na telefonie zaczyna od trzeciego (19 tys.); średnia 18 tys. / 5 tys.;
// mała 0.5 tys.; na daleko krzyż z dwóch kart z pliku. Trzcina i liście mniszka z tej paczki jeszcze nie są stawiane.
//
// Gdzie: las mieszany na trawniku obu przeniesionych osiedli domów za ich płotami - pas za domami (głównie iglaki) i dwa
// pasy boczne (głównie brzozy): tło dla domów, osłona od pustego horyzontu. Rozstaw 14 m z losowym przesunięciem, co
// trzecie miejsce puste; ten sam układ w każdym buildzie (stałe ziarno). Każde drzewo ma kolizję pnia.
// Bez paczek nie ma tych drzew (bez zamienników): DO POPRAWKI DRZEWA_WLASCICIELA w logu.
public static class BraxChampionsDrzewaWlasciciela
{
    static float K => BraxClaudeOsiedle.K;
    public const string Katalog = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/";
    public static readonly string[] Iglaki = { "PF Conifer Tall BOTD", "PF Conifer Medium BOTD", "PF Conifer Small BOTD", "PF Conifer Bare BOTD" };
    public static readonly float[] Udzial = { .30f, .35f, .22f, .13f };
    // metry: rozstaw, losowe przesunięcie, odstęp od płotu osiedla i od brzegu trawnika; skala drzewa (x K)
    public const float Rozstaw = 14f, Rozrzut = 3.5f, OdPlotu = 5f, OdBrzegu = 7f, SkalaOd = .85f, SkalaDo = 1.1f, Puste = .3f;
    public const float PienPromien = .3f, PienWysokosc = 4f, Trawnik = -.02f;                 // BraxClaudeOsiedle: trawnik osiedla
    public static int Posadzone;
    static bool ostrzezono;

    public static bool Zrodla => Iglaki.All(n => File.Exists(Katalog + n + ".prefab"));

    // ---------------------------------------------------------------- brzozy
    public const string BrzozyKatalog = "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/";
    public const string ShaderDrzewa = "Braxhorn/ChampionsDrzewo";
    // plik, od którego poziomu szczegółów zaczyna telefon, udział wśród brzóz
    public static readonly string[] Brzozy = { "birch_big_002", "birch_medium_001", "birch_small_001" };
    public static readonly int[] BrzozaOdPoziomu = { 2, 0, 0 };
    public static readonly float[] BrzozaUdzial = { .25f, .5f, .25f };
    public const float BrzozyZaDomami = .25f, BrzozyPoBokach = .7f, ProgAlfy = .17f, KartaPonizej = .09f, ZnikaPonizej = .012f;
    public const int TeksturaMaks = 2048, KartaTrojkatow = 100;
    const string Mat = "Assets/PlayableGenerated/Mistrzowie/Materials";
    static string Fbx(string n) => BrzozyKatalog + n + "/" + n + ".fbx";
    static string Tekstura(string n, string co) => BrzozyKatalog + n + "/" + n + ".fbm/" + n + co + ".png";
    public static bool ZrodlaBrzoz => Brzozy.All(n => File.Exists(Fbx(n)) && File.Exists(Tekstura(n, "_Color")) && File.Exists(Tekstura(n, "_Billboard_Color")));

    static Texture2D Obraz(string path, bool normalne)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); imp = AssetImporter.GetAtPath(path) as TextureImporter; }
        if (imp == null) return null;
        imp.textureType = normalne ? TextureImporterType.NormalMap : TextureImporterType.Default; imp.sRGBTexture = !normalne;
        imp.maxTextureSize = TeksturaMaks; imp.mipmapEnabled = true; imp.anisoLevel = 4; imp.wrapMode = TextureWrapMode.Repeat;
        if (!normalne)
        {
            // liście z alfą: mipmapy trzymają pokrycie przy progu wycięcia - korony z daleka nie chudną i nie migoczą
            imp.alphaSource = TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = true;
            imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = ProgAlfy;
        }
        imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MaterialBrzozy(string n, bool karta)
    {
        var kolor = Obraz(Tekstura(n, karta ? "_Billboard_Color" : "_Color"), false);
        if (!kolor) throw new InvalidOperationException("brak tekstury koloru brzozy " + n);
        string np = Tekstura(n, karta ? "_Billboard_Normal" : "_Normal");
        var normalne = File.Exists(np) ? Obraz(np, true) : null;
        var shader = Shader.Find(ShaderDrzewa); bool wlasny = shader && !ShaderUtil.ShaderHasError(shader);
        if (!wlasny)
        {
            BraxBuildQuality.Warn("DO POPRAWKI DRZEWA_WLASCICIELA shader " + ShaderDrzewa + (shader ? " ma błąd" : " brak") + " - brzoza " + n + " na Standard z wycięciem (liście widać z jednej strony)");
            shader = Shader.Find("Standard");
        }
        var m = new Material(shader) { name = "Brzoza właściciela " + n + (karta ? " (karta na daleko)" : ""), mainTexture = kolor, enableInstancing = true };
        m.SetFloat("_Cutoff", ProgAlfy); m.SetFloat("_Glossiness", .08f);
        if (normalne) { m.SetTexture("_BumpMap", normalne); m.EnableKeyword("_NORMALMAP"); }
        if (!wlasny) { m.SetFloat("_Mode", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450; }
        Directory.CreateDirectory(Mat);
        string path = Mat + "/drzewo_" + n + (karta ? "_karta" : "") + ".mat";
        var old = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (old) { EditorUtility.CopySerialized(m, old); Object.DestroyImmediate(m); EditorUtility.SetDirty(old); return old; }
        AssetDatabase.CreateAsset(m, path); return m;
    }

    // wzór brzozy: siatki pliku od najgęstszej, ostatnia (krzyż z kart) na daleko; telefon zaczyna od poziomu odPoziomu
    static GameObject WzorBrzozy(string n, int odPoziomu)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx(n));
        if (!src) throw new InvalidOperationException("brak modelu brzozy " + n);
        var d = Object.Instantiate(src); d.name = "Brzoza właściciela " + n;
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
            // przejścia: najgęstszy poziom tylko z bliska, potem po równo w dół do karty
            lody.Add(new LOD(Mathf.Lerp(.45f, KartaPonizej, (i + 1f) / poziomy.Count), new Renderer[] { r }));
        }
        if (jestKarta)
        {
            var r = karta.GetComponent<MeshRenderer>(); r.enabled = true; karta.gameObject.SetActive(true);
            r.sharedMaterials = Enumerable.Repeat(daleko, karta.sharedMesh.subMeshCount).ToArray(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lody.Add(new LOD(ZnikaPonizej, new Renderer[] { r }));
        }
        var grupa = d.GetComponent<LODGroup>(); if (!grupa) grupa = d.AddComponent<LODGroup>();
        grupa.fadeMode = LODFadeMode.None; grupa.SetLODs(lody.ToArray()); grupa.RecalculateBounds();
        var b = new Bounds(d.transform.position, Vector3.zero); foreach (var f in poziomy) b.Encapsulate(f.GetComponent<MeshRenderer>().bounds);
        if (b.size.y < 1.5f || b.size.y > 40f) BraxBuildQuality.Warn("DO POPRAWKI DRZEWA_WLASCICIELA brzoza " + n + " ma " + b.size.y.ToString("F1") + " m wysokości - sprawdzić skalę pliku");
        Debug.Log("MISTRZOWIE_DRZEWA_WLASCICIELA brzoza " + n + ": poziomy " + string.Join(" / ", poziomy.Select(f => (f.sharedMesh.triangles.Length / 3).ToString())) + " trójkątów" + (jestKarta ? " + karta" : "") + ", wysokość " + b.size.y.ToString("F1") + " m");
        return d;
    }

    /// <summary>pasy lasu we współrzędnych Osiedla (x0, x1, z0, z1): za domami i po obu bokach osiedla</summary>
    public static IEnumerable<Vector4> Pasy(float polTerenu, float zapasTerenu)
    {
        float pol = BraxClaudeOsiedle.OsiedlePolX, tyl = BraxClaudeOsiedle.OsiedleSouthZ, brama = BraxClaudeOsiedle.LaczeOsiedla;
        yield return new Vector4(-polTerenu + OdBrzegu, polTerenu - OdBrzegu, tyl - zapasTerenu + OdBrzegu, tyl - OdPlotu);
        yield return new Vector4(-polTerenu + OdBrzegu, -pol - OdPlotu, tyl - OdPlotu, brama - 10f);
        yield return new Vector4(pol + OdPlotu, polTerenu - OdBrzegu, tyl - OdPlotu, brama - 10f);
    }

    /// <summary>Las mieszany na trawniku przeniesionego osiedla; osiedle = korzeń części (obrót i przesunięcie jak NaSwiat).</summary>
    public static int LasOsiedla(Transform osiedle, Vector3 przesuniecie, float obrot, float polTerenu, float zapasTerenu, int ziarno, string nazwa)
    {
        bool iglaki = Zrodla, brzozy = ZrodlaBrzoz;
        if (!iglaki || !brzozy)
        {
            if (!ostrzezono) BraxBuildQuality.Warn("DO POPRAWKI DRZEWA_WLASCICIELA brak " + (!iglaki && !brzozy ? "iglaków i brzóz" : !iglaki ? "iglaków" : "brzóz") + " właściciela (paczki braxhorn-mistrzowie-drzewa-iglaki-20261207 / -brzozy-zrodla-20261207, unity-tools/mistrzowie/drzewa_wlasciciela.py) - bez tych drzew przy osiedlach, bez zamienników");
            ostrzezono = true;
            if (!iglaki && !brzozy) return 0;
        }
        var wzory = iglaki ? Iglaki.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Katalog + n + ".prefab")).ToArray() : new GameObject[0];
        if (wzory.Any(w => !w)) { BraxBuildQuality.Warn("DO POPRAWKI DRZEWA_WLASCICIELA " + nazwa + ": prefab iglaka się nie zaimportował"); iglaki = false; }
        var wzoryBrzoz = new GameObject[Brzozy.Length];
        if (brzozy)
            try { for (int i = 0; i < Brzozy.Length; i++) wzoryBrzoz[i] = WzorBrzozy(Brzozy[i], BrzozaOdPoziomu[i]); }
            catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI DRZEWA_WLASCICIELA " + nazwa + " brzozy: " + e.Message); brzozy = false; }
        var las = new GameObject("Las mieszany (drzewa właściciela: iglaki Conifers BOTD, brzozy R3DWorks) | " + nazwa).transform; las.SetParent(osiedle, false);
        las.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var los = new System.Random(ziarno); int n = 0, nb = 0, pasNr = 0; var ile = new int[Iglaki.Length];
        float R() => (float)los.NextDouble();
        int Wybierz(float[] udzial, float ktory) { int k = 0; for (float suma = udzial[0]; k < udzial.Length - 1 && ktory > suma; suma += udzial[++k]) { } return k; }
        foreach (var pas in Pasy(polTerenu, zapasTerenu))
        {
            float udzialBrzoz = pasNr++ == 0 ? BrzozyZaDomami : BrzozyPoBokach;
            for (float x = pas.x + Rozstaw * .5f; x < pas.y; x += Rozstaw)
                for (float z = pas.z + Rozstaw * .5f; z < pas.w; z += Rozstaw)
                {
                    float dx = (R() * 2f - 1f) * Rozrzut, dz = (R() * 2f - 1f) * Rozrzut, ktory = R(), skala = Mathf.Lerp(SkalaOd, SkalaDo, R()), yaw = R() * 360f, gatunek = R();
                    if (R() < Puste) continue;
                    bool brzoza = brzozy && (!iglaki || gatunek < udzialBrzoz);
                    if (!brzoza && !iglaki) continue;
                    float px = Mathf.Clamp(x + dx, pas.x, pas.y), pz = Mathf.Clamp(z + dz, pas.z, pas.w);
                    var w = BraxClaudeOsiedle.NaSwiat(px, pz, obrot, przesuniecie);
                    int k = brzoza ? Wybierz(BrzozaUdzial, ktory) : Wybierz(Udzial, ktory);
                    var d = Object.Instantiate(brzoza ? wzoryBrzoz[k] : wzory[k], las);
                    d.name = (brzoza ? "Brzoza " + Brzozy[k] : Iglaki[k]) + " " + (n + nb + 1);
                    d.transform.SetPositionAndRotation(new Vector3(w.x, przesuniecie.y + Trawnik, w.y), Quaternion.Euler(0f, yaw, 0f));
                    d.transform.localScale = d.transform.localScale * (K * skala);
                    var pien = d.AddComponent<CapsuleCollider>(); pien.direction = 1; pien.radius = PienPromien / Mathf.Max(.01f, d.transform.localScale.y / (K * skala));
                    pien.height = PienWysokosc / Mathf.Max(.01f, d.transform.localScale.y / (K * skala)); pien.center = new Vector3(0f, pien.height * .5f, 0f);
                    foreach (var t in d.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);   // poziomy szczegółów
                    if (brzoza) nb++; else { ile[k]++; n++; }
                }
        }
        foreach (var w in wzoryBrzoz) if (w) Object.DestroyImmediate(w);
        Posadzone += n + nb;
        Debug.Log("MISTRZOWIE_DRZEWA_WLASCICIELA " + nazwa + ": iglaków " + n + " (" + string.Join(", ", Iglaki.Select((s, i) => s.Replace("PF Conifer ", "").Replace(" BOTD", "") + " " + ile[i])) + "), brzóz " + nb + ", rozstaw " + Rozstaw + " m");
        return n + nb;
    }
}

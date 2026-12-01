using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// OBÓZ — nowe części (właściciel 30.11.2026, 23:18–23:31): trzy areny (klatka pod wiatą, ring w hali, arena leśna),
/// plac 9 zadań przy bieżni, płot dookoła byka na rondzie, wojskowe wnętrza domków.
///
/// Geometrię liczy unity-tools/oboz/nowe/oboz_nowe.py (python3 oboz_nowe.py gen gra gen/srednie.json) i zapisuje
/// gen/czesci/&lt;część&gt;.bin (format BYD2 z MIASTA R1: nagłówek JSON z paletą + siatki część × materiał, metry obozu
/// przed K). Ten plik tylko wczytuje, mnoży przez K jak P() w BraxObozEnvironment, robi materiały z tekstur Poly Haven
/// (pobiera je pobierz_do_unity.py w CI) z barwą z palety, kolizje, napisy stanowisk i modele z biblioteki właściciela.
/// Podgląd tych samych trójkątów: unity-tools/oboz/nowe/podglad.html.
///
/// Arena 1 stoi w miejscu dzisiejszego oktagonu (0, −5) — zamiana tylko po zgodzie właściciela (AGENTS: nic nie usuwamy
/// bez listy i akceptacji), stąd Arena1ZamiastOktagonu. Wnętrza domków: decyzja właściciela, czy zastępują jego łóżka,
/// szafki i aneks, czy tylko je uzupełniają — do tego czasu DomkiWojskowe = false.
/// </summary>
public static class BraxObozNowe
{
    public static readonly bool Arena1ZamiastOktagonu = false;
    public static readonly bool DomkiWojskowe = false;
    public static readonly string[] CzesciDomyslne = { "byk", "arena2", "arena3", "zadania" };

    const float K = BraxObozBagAssembly.K;
    const string Gen = "unity-tools/oboz/nowe/gen/";
    const string Tekstury = "Assets/Source/Public/Oboz/nowe/";
    const string Wyjscie = "Assets/PlayableGenerated/Oboz/Environment/Nowe";
    static readonly HashSet<string> BezKolizji = new HashSet<string> { "flaga_bordo", "szyba", "koc_wojskowy", "lampa_klosz", "dywan_bordo" };

    [Serializable] public class Mat { public string tex; public float m; public float[] kol; public float[] tint; public float szorst; public float metal; public string alfa; public float przezr; public float emisja; }

    static readonly Dictionary<string, Material> materialy = new Dictionary<string, Material>();

    static string Plik(string rel)
    {
        foreach (var p in new[] { rel, "../" + rel }) if (File.Exists(p)) return p;
        return null;
    }

    /// <summary>Wszystkie części włączone flagami. Każda osobno: błąd jednej nie zatrzymuje reszty (jak Optional).</summary>
    public static void Buduj(Transform root)
    {
        var czesci = new List<string>(CzesciDomyslne);
        if (Arena1ZamiastOktagonu) czesci.Insert(1, "arena1");
        if (DomkiWojskowe) czesci.Add("domki");
        if (!AssetDatabase.IsValidFolder(Wyjscie)) { Directory.CreateDirectory(Wyjscie); AssetDatabase.Refresh(); }
        foreach (var c in czesci)
        {
            try { Czesc(root, c); }
            catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: część " + c + " pominięta — " + e); }
        }
        try { Modele(root, czesci); } catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: modele biblioteki — " + e); }
        try { Napisy(root, czesci); } catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: napisy stanowisk — " + e); }
        try { Gracz(root); } catch (Exception e) { BraxBuildQuality.Warn("OBÓZ NOWE: panel zawodnika / sen w domkach — " + e); }
    }

    // Domki obozu (te same co BraxObozEnvironment.Cabin): nazwa, x, z w metrach.
    static readonly (string nazwa, float x, float z)[] Domki = { ("Domek 1", -60, -18), ("Domek 2", -60, -36), ("Domek 3", -42, -18), ("Domek 4", -42, -36) };

    /// <summary>Panel zawodnika (statystyki, energia, ciosy) i „ŚPIJ” w środku każdego domku.</summary>
    static void Gracz(Transform root)
    {
        var t = new GameObject("OBÓZ NOWE · zawodnik").transform;
        t.SetParent(root, false);
        t.gameObject.AddComponent<BraxStatystykiHud>();
        foreach (var d in Domki)
        {
            var go = new GameObject("Sen · " + d.nazwa);
            go.transform.SetParent(t, false);
            go.transform.position = new Vector3(d.x, 0f, d.z) * K;
            go.AddComponent<BraxObozSen>().promien = 2.7f * K;     // wnętrze 5,8 × 7,8 m: tylko w środku, nie pod ścianą z zewnątrz
        }
    }

    static string Tekst(BinaryReader r) { int n = r.ReadInt32(); return Encoding.UTF8.GetString(r.ReadBytes(n)); }

    public static Transform Czesc(Transform root, string nazwa)
    {
        string plik = Plik(Gen + "czesci/" + nazwa + ".bin");
        if (plik == null) throw new FileNotFoundException("Brak " + Gen + "czesci/" + nazwa + ".bin");
        var t = new GameObject("OBÓZ NOWE · " + nazwa).transform;
        t.SetParent(root, false);
        try { Wczytaj(t, plik, nazwa); }
        catch { UnityEngine.Object.DestroyImmediate(t.gameObject); throw; }     // pół-zbudowana część znika w całości
        return t;
    }

    static void Wczytaj(Transform t, string plik, string nazwa)
    {
        using (var f = File.OpenRead(plik))
        using (var gz = new GZipStream(f, CompressionMode.Decompress))
        using (var r = new BinaryReader(gz))
        {
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BYD2") throw new InvalidDataException("Inny format: " + plik);
            int nh = r.ReadInt32();
            var naglowek = Encoding.UTF8.GetString(r.ReadBytes(nh));
            var pal = Paleta(naglowek);
            int n = r.ReadInt32(); int tri = 0;
            for (int i = 0; i < n; i++)
            {
                string grupa = Tekst(r), mat = Tekst(r);
                int nv = r.ReadInt32(), ni = r.ReadInt32();
                var v = new Vector3[nv]; var no = new Vector3[nv]; var ta = new Vector4[nv]; var uv = new Vector2[nv]; var uv1 = new Vector2[nv];
                for (int k = 0; k < nv; k++)
                {
                    v[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) * K;
                    no[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    ta[k] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    uv1[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                }
                var idx = new int[ni];
                for (int k = 0; k < ni; k++) idx[k] = (int)r.ReadUInt32();
                tri += ni / 3;
                var mesh = new Mesh { name = "Obóz nowe · " + grupa + " · " + mat };
                if (nv > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = v; mesh.normals = no; mesh.tangents = ta; mesh.uv = uv; mesh.uv2 = uv1;
                mesh.triangles = idx; mesh.RecalculateBounds();
                mesh = BraxObozStableMesh.Save(mesh);
                var go = new GameObject(grupa + " · " + mat);
                go.transform.SetParent(t, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                pal.TryGetValue(mat, out var d);
                mr.sharedMaterial = Material(mat, d);
                if (mat == "siatka_klatki" || mat == "szyba") mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (!BezKolizji.Contains(mat)) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                bool przezroczysty = mat == "siatka_klatki" || mat == "szyba";      // siatka i szyba niczego nie zasłaniają
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
                    (przezroczysty ? (StaticEditorFlags)0 : StaticEditorFlags.OccluderStatic));
            }
            Debug.Log("BRAXHORN_OBOZ_NOWE czesc=" + nazwa + " siatki=" + n + " trojkaty=" + tri);
        }
    }

    /// <summary>Paleta z nagłówka BYD2 ({"materialy": {nazwa: {...}}, ...}). JsonUtility nie czyta słowników, więc
    /// słownik materiałów jest rozbierany po kluczach najwyższego poziomu.</summary>
    static Dictionary<string, Mat> Paleta(string json)
    {
        var wynik = new Dictionary<string, Mat>();
        int s = json.IndexOf("\"materialy\"", StringComparison.Ordinal);
        if (s < 0) return wynik;
        int i = json.IndexOf('{', s) + 1;
        while (i > 0 && i < json.Length)
        {
            while (i < json.Length && (char.IsWhiteSpace(json[i]) || json[i] == ',')) i++;
            if (i >= json.Length || json[i] == '}') break;
            int k0 = json.IndexOf('"', i), k1 = json.IndexOf('"', k0 + 1);
            string klucz = json.Substring(k0 + 1, k1 - k0 - 1);
            int o0 = json.IndexOf('{', k1), gl = 0, o1 = o0;
            for (; o1 < json.Length; o1++) { if (json[o1] == '{') gl++; else if (json[o1] == '}' && --gl == 0) break; }
            wynik[klucz] = JsonUtility.FromJson<Mat>(json.Substring(o0, o1 - o0 + 1));
            i = o1 + 1;
        }
        return wynik;
    }

    static Texture2D Mapa(string sciezka, string rola)
    {
        var imp = AssetImporter.GetAtPath(sciezka) as TextureImporter;
        if (!imp) return null;
        if (BraxObozMaterials.ConfigurePublicMap(imp, rola)) imp.SaveAndReimport();
        AssetDatabase.ImportAsset(sciezka, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(sciezka);
    }

    /// <summary>Standard: kolor Poly Haven × barwa z palety (tint, sRGB), normalna GL, gładkość = 1 − szorstkość.
    /// Siatka klatki: maska drutu (gen/siatka_klatki.png) w trybie Fade — z daleka półprzezroczysta jak prawdziwa siatka.</summary>
    static Material Material(string nazwa, Mat d)
    {
        if (materialy.TryGetValue(nazwa, out var gotowy) && gotowy) return gotowy;
        var m = new Material(Shader.Find("Standard")) { name = "Obóz nowe / " + nazwa, enableInstancing = true };
        if (d == null) { BraxBuildQuality.Warn("OBÓZ NOWE: brak materiału " + nazwa + " w palecie"); d = new Mat { kol = new float[] { 128, 128, 128 }, szorst = 1 }; }
        var tint = d.tint != null && d.tint.Length >= 3 ? new Color(d.tint[0], d.tint[1], d.tint[2], 1f)
                 : d.kol != null && d.kol.Length >= 3 ? new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f, 1f) : Color.white;
        m.SetFloat("_Glossiness", Mathf.Clamp01(1f - d.szorst));
        m.SetFloat("_Metallic", Mathf.Clamp01(d.metal));
        if (!string.IsNullOrEmpty(d.alfa))
        {
            string src = Plik(Gen + d.alfa), cel = Wyjscie + "/" + d.alfa;
            if (src != null && !File.Exists(cel)) { File.Copy(src, cel); AssetDatabase.ImportAsset(cel, ImportAssetOptions.ForceSynchronousImport); }
            var imp = AssetImporter.GetAtPath(cel) as TextureImporter;
            if (imp)
            {
                // maska drutu: ASTC 4×4 (cienkie druty i alfa bez rozmycia), mipmapy z zachowaniem pokrycia, bez kopii do odczytu
                imp.alphaIsTransparency = true; imp.mipmapEnabled = true; imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = .4f;
                imp.wrapMode = TextureWrapMode.Repeat; imp.isReadable = false; imp.textureCompression = TextureImporterCompression.CompressedHQ;
                var android = imp.GetPlatformTextureSettings("Android");
                android.name = "Android"; android.overridden = true; android.maxTextureSize = 2048;
                android.format = TextureImporterFormat.ASTC_4x4; android.compressionQuality = 90;
                imp.SetPlatformTextureSettings(android);
                imp.SaveAndReimport();
            }
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(cel);
            m.color = new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f, 1f);
            m.SetFloat("_Mode", 2); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_Cull", 0);
        }
        else if (!string.IsNullOrEmpty(d.tex))
        {
            var kolor = Mapa(Tekstury + d.tex + "/Color.jpg", "Color");
            var norm = Mapa(Tekstury + d.tex + "/NormalGL.jpg", "NormalGL");
            if (!kolor) BraxBuildQuality.Warn("OBÓZ NOWE: brak tekstury Poly Haven " + d.tex + " (pobierz_do_unity.py) — " + nazwa + " w barwie z palety");
            m.mainTexture = kolor; m.color = kolor ? tint : new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f, 1f);
            if (norm) { m.SetTexture("_BumpMap", norm); m.EnableKeyword("_NORMALMAP"); }
            float kafel = d.m > 0 ? d.m : 1f;
            m.mainTextureScale = Vector2.one / kafel;
        }
        else
        {
            m.color = new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f, d.przezr > 0 ? d.przezr : 1f);

            if (d.przezr > 0)
            {
                m.SetFloat("_Mode", 3); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent");
            }
        }
        if (d.emisja > 0)
        {
            // 1.12 klosze lamp nad ringiem: świecą same (bez światła czasu rzeczywistego — zero kosztu na telefonie)
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", new Color(d.kol[0] / 255f, d.kol[1] / 255f, d.kol[2] / 255f) * d.emisja);
        }
        string sciezka = Wyjscie + "/" + nazwa + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(sciezka)) AssetDatabase.DeleteAsset(sciezka);
        AssetDatabase.CreateAsset(m, sciezka);
        materialy[nazwa] = m;
        return m;
    }

    [Serializable] class Model { public string plik; public string pakiet; public string cel; public float[] pos; public float yaw; public float skala; public string opis; public string czesc; }
    [Serializable] class Akcja
    {
        public string id; public float[] pos; public string napis; public string opis; public string czesc;
        // 1.12 napisy turnieju (hala ringu): sam napis, bez stanowiska; yaw/pochyl = obrót Unity, szer × wys w metrach
        public bool tylko; public float yaw, pochyl, szer, wys; public float[] kolor;
    }
    [Serializable] class Punkty { public Model[] modele; public Akcja[] akcje; }

    static Punkty WczytajPunkty()
    {
        string p = Plik(Gen + "punkty_gra.json");
        return p == null ? new Punkty() : JsonUtility.FromJson<Punkty>(File.ReadAllText(p, Encoding.UTF8));
    }

    /// <summary>Modele z biblioteki właściciela (paczki braxhorn-sklep-* → Assets/Source/Prywatne/Miasto/&lt;cel&gt;/,
    /// install_sklep_modele.py). Gdy paczki w buildzie obozu nie ma — ostrzeżenie, bez zastępstwa z kostek.</summary>
    static void Modele(Transform root, List<string> czesci)
    {
        var pkt = WczytajPunkty(); if (pkt.modele == null) return;
        int ok = 0, brak = 0;
        foreach (var md in pkt.modele)
        {
            if (!czesci.Contains(md.czesc) || string.IsNullOrEmpty(md.cel)) continue;
            string cel = md.cel;
            string sciezka = "Assets/Source/Prywatne/Miasto/" + cel + "/" + md.plik;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(sciezka);
            if (!src) { brak++; continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            go.name = "Biblioteka · " + md.opis;
            go.transform.SetParent(root.Find("OBÓZ NOWE · " + md.czesc) ?? root, false);
            go.transform.localRotation = Quaternion.Euler(0, -md.yaw, 0);
            go.transform.localScale = Vector3.one * K * (md.skala > 0 ? md.skala : 1f);
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
            var cel3 = new Vector3(md.pos[0], md.pos[1], md.pos[2]) * K;
            go.transform.position += cel3 - new Vector3(b.center.x, b.min.y, b.center.z);
            ok++;
        }
        if (brak > 0) BraxBuildQuality.Warn("OBÓZ NOWE: " + brak + " modeli biblioteki właściciela nie ma w buildzie obozu (paczki braxhorn-sklep-* trzeba rozpakować w CI obozu) — postawione: " + ok);
    }

    /// <summary>Napisy na tablicach stanowisk i znacznik treningu (BraxObozTrainingStation — gracza podpina BraxObozActors).</summary>
    static void Napisy(Transform root, List<string> czesci)
    {
        var pkt = WczytajPunkty(); if (pkt.akcje == null) return;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach (var a in pkt.akcje)
        {
            if (!czesci.Contains(a.czesc)) continue;
            var p = new Vector3(a.pos[0], a.pos[1], a.pos[2]) * K;
            if (string.IsNullOrEmpty(a.napis)) continue;
            var parent = root.Find("OBÓZ NOWE · " + a.czesc) ?? root;
            if (a.tylko) { SamNapis(parent, a, p, font); continue; }
            var go = new GameObject("Napis · " + a.napis);
            go.transform.SetParent(parent, false);
            // 1.12: pos = środek PRZEDNIEJ ściany deski (deska stoi przed słupami). Napis 8 mm przed deską,
            // shader napisów obozu ma przesunięcie głębi — bez migotania i bez słupów w literach.
            go.transform.position = p + new Vector3(-.008f * K, 0, 0);
            go.transform.rotation = Quaternion.Euler(0, 90, 0);            // tablica od zachodu, patrzy na obóz (−x)
            var tm = go.AddComponent<TextMesh>();
            tm.font = font; tm.text = Wiersze(a.napis, 12); tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center; tm.fontSize = 64; tm.characterSize = .26f * K * 10 / 64; tm.color = new Color(.92f, .88f, .74f);
            Dopasuj(tm, 1.74f * K, .74f * K);
            go.GetComponent<MeshRenderer>().sharedMaterial = BraxObozMaterials.SignText(font);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<BraxCitySignText>();
            var st = new GameObject("Stanowisko · " + a.napis);
            st.transform.SetParent(parent, false);
            st.transform.position = p + new Vector3(5.74f * K, -1.75f * K, 0);   // środek maty (deska 14 cm przed osią słupów)
            var s = st.AddComponent<BraxObozTrainingStation>();
            s.label = a.napis; s.footprint = new Vector2(10f, 8f) * K; s.placZadan = true;
        }
    }

    /// <summary>Sam napis (tablice turnieju, podium, logo na płótnie): TextMesh na powierzchni, 8 mm w stronę widza.</summary>
    static void SamNapis(Transform parent, Akcja a, Vector3 p, Font font)
    {
        var go = new GameObject("Napis · " + a.napis.Replace("|", " "));
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(a.pochyl, a.yaw, 0);
        go.transform.position = p + go.transform.rotation * Vector3.back * (.008f * K);
        var tm = go.AddComponent<TextMesh>();
        tm.font = font; tm.text = a.napis.Replace("|", "\n"); tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.fontSize = 64; tm.characterSize = Mathf.Max(.05f, a.wys) * K * 10 / 64;
        tm.color = a.kolor != null && a.kolor.Length >= 3 ? new Color(a.kolor[0], a.kolor[1], a.kolor[2]) : new Color(.93f, .89f, .76f);
        Dopasuj(tm, Mathf.Max(.1f, a.szer) * K, Mathf.Max(.05f, a.wys) * K);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = BraxObozMaterials.SignText(font);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<BraxCitySignText>();
    }

    /// <summary>Podział napisu na wiersze po słowach (najwyżej <paramref name="max"/> znaków w wierszu).</summary>
    static string Wiersze(string napis, int max)
    {
        var wiersze = new List<string>(); string w = "";
        foreach (var slowo in napis.Split(' '))
        {
            if (w.Length > 0 && w.Length + 1 + slowo.Length > max) { wiersze.Add(w); w = slowo; }
            else w = w.Length > 0 ? w + " " + slowo : slowo;
        }
        if (w.Length > 0) wiersze.Add(w);
        return string.Join("\n", wiersze);
    }

    /// <summary>Zmniejsza napis tak, by najszerszy wiersz i wszystkie wiersze zmieściły się na desce (pomiar glifów).</summary>
    static void Dopasuj(TextMesh tm, float szerokosc, float wysokosc)
    {
        tm.font.RequestCharactersInTexture(tm.text, tm.fontSize, tm.fontStyle);
        float najszerszy = 0; var wiersze = tm.text.Split('\n');
        foreach (var wiersz in wiersze)
        {
            float w = 0;
            foreach (char ch in wiersz) if (tm.font.GetCharacterInfo(ch, out var glif, tm.fontSize, tm.fontStyle)) w += glif.advance;
            najszerszy = Mathf.Max(najszerszy, w);
        }
        float linia = tm.fontSize * 1.15f * tm.lineSpacing;
        float naSzer = najszerszy > 0 ? szerokosc * 10f / najszerszy : tm.characterSize;
        float naWys = wysokosc * 10f / Mathf.Max(1f, linia * wiersze.Length);
        tm.characterSize = Mathf.Min(tm.characterSize, naSzer, naWys);
    }
}

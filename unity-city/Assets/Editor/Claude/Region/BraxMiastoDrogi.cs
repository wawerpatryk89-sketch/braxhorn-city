// MIASTO R1 — porządek dróg na całej scenie miasta (7.12.2026, uwagi właściciela z gry, APK a4ba703):
//   „Drogi jezdne do samochodów zrób najlepiej z asfaltu. Wszystkie.” · „Asfalt ma być czarny, prawdziwy asfalt.”
//   „miasto R1, jak się łączy z osiedlem, to ma być cały czas ciąg tego samego asfaltu, a nie jakieś inne”
//   „Pasy wszystkie na drogach kolizję… posprawdzaj wszędzie, czy nie ma blokad na drogach”
// Jeden przebieg po gotowej scenie (przed kontrolami i podziałem na kwadraty):
//   1) każdy materiał jezdni (nazwa z „asfalt” / „asphalt” / „jezdni”), poza wyjątkami (linie wypalone w teksturze, czerwony asfalt
//      rowerowy, chodniki, boiska, fawela) → JEDEN wspólny materiał „R1: asfalt jezdni” — skan Poly Haven asphalt_track, 2 m na
//      powtórzenie (UV jezdni w metrach), barwa skanu bez rozjaśniania (ciemnografitowy asfalt), matowy;
//   2) cienkie obiekty farby drogowej (pasy, zebry, linie, strzałki; wysokość < 4,5 cm) bez kolizji — jezdnia pod spodem ma własną;
//   3) raport: ile podmienionych, jakie materiały zostały (do kontroli w logu), ile kolizji farby zdjętych, lista nazw.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BraxMiastoDrogi
{
    static readonly string[] Jezdnia = { "asfalt", "asphalt", "jezdni" };
    static readonly string[] BezZmian = { "lini", "czerwon", "rower", "chodnik", "boisk", "kort", "bieżn", "biezn", "fawela", "brudny", "spękany",
                                          "kostka_jezdnia", "farba", "paint", "ziemi", "tunel", "guma", "rubber", "sala", "mata", "podłog", "podlog" };
    static readonly string[] Farba = { "farba", "paint", "pasy", "pas ", "zebr", "lini", "oznakow", "strzał", "strzal", "przejści", "przejsci" };

    static readonly string[] Nawierzchnia = { "ulica", "droga", "chodnik", "teren", "plac", "parking", "trawnik", "kostka", "bruk", "płyt", "plyt", "most" };

    static Material wspolny, chodnik, kraweznik, rowerowy;

    // W oryginalnym fundamencie MM #115 UV są w metrach. Tutaj UV0
    // powierzchni ma jednostki sceny. Przeliczamy skalę przy materiale tylko raz.
    static Material Skan(string nazwa, string slug, float metry, Color kolor)
    {
        try
        {
            var m = BraxRegion.Pbr("R1: " + nazwa, metry * BraxClaudeOsiedle.K, kolor, slug);
            if (m && m.GetTexture("_MainTex") && m.GetTexture("_BumpMap") && m.GetTexture("_ARM"))
            {
                // BraxCityMaterials.Textured ustawia wspólne UV i ARM za roughness, metal, AO.
                m.SetFloat("_VertexTint", 0f);
                EditorUtility.SetDirty(m);
                Debug.Log("BRAXHORN_R1_NAWIERZCHNIA " + nazwa + " " + slug + " m=" + metry +
                          " rozmiar=" + m.GetTexture("_MainTex").width);
                return m;
            }
            Debug.LogWarning("BRAXHORN_R1_NAWIERZCHNIA niepełny zestaw " + slug + ", używam poprzedniej nawierzchni");
        }
        catch (Exception e) { Debug.LogWarning("BRAXHORN_R1_NAWIERZCHNIA " + slug + " " + e.Message); }
        return null;
    }

    internal static Material Chodnik() => chodnik ? chodnik :
        (chodnik = Skan("chodnik osiedla", "concrete_pavement_02", 1.8f, Color.white));
    internal static Material Kraweznik() => kraweznik ? kraweznik :
        (kraweznik = Skan("krawężnik betonowy", "concrete_wall_001", 2f, Color.white));
    internal static Material Rowerowy() => rowerowy ? rowerowy :
        (rowerowy = Skan("czerwony asfalt rowerowy", "clean_asphalt", 2f, new Color(.74f, .12f, .16f, 1f)));

    // Normalizację jasności stosujemy wyłącznie do skanu awaryjnego.
    public const float PrzyciemnijDo = .27f;

    internal static Material Wspolny()
    {
        if (wspolny) return wspolny;
        wspolny = Skan("asfalt jezdni", "asphalt_track", 2f, Color.white);
        if (wspolny) return wspolny;
        // Brak danych podczas importu nie może pozostawić pustych ulic.
        try { wspolny = BraxCityArchitecture.SurfaceTexture("R1: asfalt jezdni (jak ulica główna Miasta B)", "clean_asphalt", "clean_asphalt_diff_2k.jpg", 2.1f); }
        catch (Exception) { wspolny = null; }
        if (!wspolny && BraxRegion.HasTexture("clean_asphalt"))
        {
            try { wspolny = BraxRegion.Pbr("R1: asfalt jezdni", 2.1f, null, "clean_asphalt"); }
            catch (Exception ex) { BraxRegion.Note("R1: brak pełnego skanu asfaltu — " + ex.Message); }
        }
        if (!wspolny)
        {
            BraxRegion.Note("R1: niedostępny clean_asphalt — wspólny zapasowy asphalt_04 w całej sieci");
            try { wspolny = BraxRegionMeble.Tex("R1: asfalt jezdni (jak ulica główna Miasta B)", 3.0f, new Color(.55f, .55f, .55f), .92f, "asphalt_04"); }
            catch (Exception) { wspolny = null; }
        }
        if (wspolny && wspolny.HasProperty("_Roughness")) wspolny.SetFloat("_Roughness", Mathf.Max(.8f, wspolny.GetFloat("_Roughness")));
        // „asfalt ma być czarny”: barwa materiału tak, żeby średnia skanu × barwa = 0,27 sRGB (ok. 69/255, ciemnografitowy asfalt
        // na zdjęciach), niezależnie od jasności pliku (na zrzutach z gry jezdnie wychodziły jasnoszare, „lawendowe”)
        if (wspolny && PrzyciemnijDo > 0f)
        {
            float sr = SredniaSrgb(wspolny.mainTexture), k = sr > .02f ? Mathf.Clamp(PrzyciemnijDo / sr, .25f, 1.5f) : 1f;
            var c = new Color(k, k, k * 1.01f, 1f);
            if (wspolny.HasProperty("_Color")) wspolny.SetColor("_Color", c);
            if (wspolny.HasProperty("_BaseColor")) wspolny.SetColor("_BaseColor", c);
            Debug.Log("BRAXHORN_DROGI_R1 asfalt: średnia skanu sRGB " + sr.ToString("F3") + " → barwa " + k.ToString("F3"));
            EditorUtility.SetDirty(wspolny);
        }
        if (wspolny && (!wspolny.GetTexture("_BumpMap") || !wspolny.GetTexture("_ARM")))
            BraxRegion.Note("R1: sprawdź asfalt w scenie — brak normalnej lub mapy szorstkości");
        return wspolny;
    }

    static float SredniaSrgb(Texture t)
    {
        try
        {
            string sc = t ? AssetDatabase.GetAssetPath(t) : null;
            if (string.IsNullOrEmpty(sc) || !System.IO.File.Exists(sc)) return 0f;
            var tx = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tx.LoadImage(System.IO.File.ReadAllBytes(sc))) { UnityEngine.Object.DestroyImmediate(tx); return 0f; }
            var px = tx.GetPixels32(); double suma = 0; int n = 0;
            for (int i = 0; i < px.Length; i += 97) { suma += (.2126 * px[i].r + .7152 * px[i].g + .0722 * px[i].b) / 255.0; n++; }
            UnityEngine.Object.DestroyImmediate(tx);
            return n > 0 ? (float)(suma / n) : 0f;
        }
        catch (Exception) { return 0f; }
    }

    static bool Zawiera(string s, string[] slowa) { foreach (var w in slowa) if (s.Contains(w)) return true; return false; }

    public static void Zastosuj(Scene scene)
    {
        var mat = Wspolny();
        int podmienione = 0, rendererow = 0, kolizjeFarby = 0;
        var zostaly = new Dictionary<string, int>(); var nazwyFarby = new Dictionary<string, int>();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith("teren_plac_chroniony", StringComparison.Ordinal)) continue;
                var ms = r.sharedMaterials; bool zm = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i]; if (!m || m == mat) continue;
                    string n = m.name.ToLowerInvariant();
                    if (!Zawiera(n, Jezdnia)) continue;
                    if (Zawiera(n, BezZmian) || !mat) { zostaly[m.name] = (zostaly.TryGetValue(m.name, out var k) ? k : 0) + 1; continue; }
                    ms[i] = mat; zm = true; podmienione++;
                }
                if (zm) { r.sharedMaterials = ms; rendererow++; }
            }
            foreach (var c in root.GetComponentsInChildren<Collider>(true))
            {
                if (!c || c.isTrigger) continue;
                var b = c.bounds; if (b.size.y >= .045f || b.size.x < .05f && b.size.z < .05f) continue;
                string n = c.gameObject.name.ToLowerInvariant();
                var r = c.GetComponent<Renderer>();
                if (r && r.sharedMaterial) n += " " + r.sharedMaterial.name.ToLowerInvariant();
                // nawierzchnia (płaska siatka jezdni, chodnika, terenu — także „asfalt z liniami w teksturze”) zostaje z kolizją
                if (!Zawiera(n, Farba) || Zawiera(n, Jezdnia) || Zawiera(n, Nawierzchnia)) continue;
                nazwyFarby[c.gameObject.name] = (nazwyFarby.TryGetValue(c.gameObject.name, out var k) ? k : 0) + 1;
                UnityEngine.Object.DestroyImmediate(c); kolizjeFarby++;
            }
        }
        Debug.Log("BRAXHORN_DROGI_R1 asfalt wspólny=" + (mat ? mat.name : "BRAK (DO POPRAWKI)") + " podmienionych slotów " + podmienione + " w " + rendererow +
                  " rendererach; kolizje farby zdjęte " + kolizjeFarby + " (" + string.Join(", ", nazwyFarby.OrderByDescending(p => p.Value).Take(15).Select(p => p.Key + " ×" + p.Value)) + ")");
        Debug.Log("BRAXHORN_DROGI_R1 materiały „asfalt/jezdnia” bez zmiany (wyjątki — do kontroli): " +
                  string.Join(", ", zostaly.OrderByDescending(p => p.Value).Take(25).Select(p => p.Key + " ×" + p.Value)));
    }

    // BYD2 zawiera również dolne płyty schodów i posadzkę Golden Dragon.
    // Tylko przy identycznym poziomie i dodatnim polu wspólnym odejmujemy
    // ich ślad od nawierzchni. Stopnie, ściany, krawężniki i białe linie zostają.
    // Obliczenia dotyczą współrzędnych sceny, przed zapisem i podziałem na strefy.
    readonly struct Punkt
    {
        public readonly double x, z;
        public Punkt(Vector3 p) { x = p.x; z = p.z; }
        public Punkt(Punkt a, Punkt b, double t) { x = a.x + (b.x - a.x) * t; z = a.z + (b.z - a.z) * t; }
    }

    static double Strona(Punkt a, Punkt b, Punkt c) =>
        (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);

    readonly struct Prog
    {
        public readonly Punkt a, b, c;
        public readonly float y, x0, x1, z0, z1;
        public Prog(Vector3 u, Vector3 v, Vector3 w)
        {
            a = new Punkt(u); b = new Punkt(v); c = new Punkt(w); y = u.y;
            x0 = Math.Min(u.x, Math.Min(v.x, w.x)); x1 = Math.Max(u.x, Math.Max(v.x, w.x));
            z0 = Math.Min(u.z, Math.Min(v.z, w.z)); z1 = Math.Max(u.z, Math.Max(v.z, w.z));
        }
        public bool Kandydat(Prog p) => y == p.y && x1 > p.x0 && x0 < p.x1 && z1 > p.z0 && z0 < p.z1;
    }

    static double Pole(List<Punkt> p)
    {
        double suma = 0;
        for (int i = 2; i < p.Count; i++) suma += Strona(p[0], p[i - 1], p[i]);
        return Math.Abs(suma) * .5;
    }

    // Górna ściana ma ujemny wyznacznik XZ. Kolejno odcinamy wypukłe
    // fragmenty po zewnętrznej stronie trzech krawędzi progu.
    static void Odejmij(List<Punkt> p, Prog prog, List<List<Punkt>> wynik)
    {
        int start = wynik.Count;
        var srodek = p;
        for (int k = 0; k < 3; k++)
        {
            var a = k == 0 ? prog.a : k == 1 ? prog.b : prog.c;
            var b = k == 0 ? prog.b : k == 1 ? prog.c : prog.a;
            var wew = new List<Punkt>(srodek.Count + 1);
            var zew = new List<Punkt>(srodek.Count + 1);
            var u = srodek[srodek.Count - 1];
            double du = Strona(a, b, u);
            foreach (var w in srodek)
            {
                double dw = Strona(a, b, w);
                if (du * dw < 0)
                {
                    var q = new Punkt(u, w, du / (du - dw));
                    wew.Add(q); zew.Add(q);
                }
                if (dw <= 0) wew.Add(w);
                if (dw >= 0) zew.Add(w);
                u = w; du = dw;
            }
            if (Pole(wew) < 1e-9)
            {
                wynik.RemoveRange(start, wynik.Count - start);
                wynik.Add(p);
                return;
            }
            if (Pole(zew) > 1e-9) wynik.Add(zew);
            srodek = wew;
        }
    }

    static bool Gora(Vector3 a, Vector3 b, Vector3 c) =>
        a.y == b.y && a.y == c.y && Strona(new Punkt(a), new Punkt(b), new Punkt(c)) < -1e-9;

    static void Przytnij(MeshFilter filtr, List<Prog> progi)
    {
        var mesh = filtr.sharedMesh;
        var v = new List<Vector3>(mesh.vertices);
        var n = new List<Vector3>(mesh.normals);
        var t = new List<Vector4>(mesh.tangents);
        var uv = new List<Vector2>(mesh.uv);
        var uv2 = new List<Vector2>(mesh.uv2);
        if (n.Count != v.Count || t.Count != v.Count || uv.Count != v.Count || uv2.Count != v.Count) return;
        int[] idx = mesh.triangles;
        var nowe = new List<int>(idx.Length);
        int zmiany = 0;
        for (int i = 0; i < idx.Length; i += 3)
        {
            int ia = idx[i], ib = idx[i + 1], ic = idx[i + 2];
            var a = v[ia]; var b = v[ib]; var c = v[ic];
            List<List<Punkt>> czesci = null;
            var tri = new Prog(a, b, c);
            if (Gora(a, b, c))
            {
                foreach (var p in progi)
                {
                    if (!tri.Kandydat(p)) continue;
                    if (czesci == null) czesci = new List<List<Punkt>> { new List<Punkt> { tri.a, tri.b, tri.c } };
                    var reszta = new List<List<Punkt>>();
                    foreach (var q in czesci) Odejmij(q, p, reszta);
                    czesci = reszta;
                    if (czesci.Count == 0) break;
                }
            }
            if (czesci == null || (czesci.Count == 1 && czesci[0].Count == 3 &&
                Math.Abs(2 * Pole(czesci[0]) + Strona(tri.a, tri.b, tri.c)) < 1e-9))
            {
                nowe.Add(ia); nowe.Add(ib); nowe.Add(ic);
                continue;
            }
            zmiany++;
            double mian = Strona(tri.a, tri.b, tri.c);
            foreach (var q in czesci)
            {
                int pierwszy = v.Count;
                foreach (var w in q)
                {
                    float u = (float)(Strona(tri.c, tri.a, w) / mian);
                    float s = (float)(Strona(tri.a, tri.b, w) / mian);
                    v.Add(new Vector3((float)w.x, a.y, (float)w.z));
                    // Poziome płyty BYD2 mają stałą normalną i styczną. UV0 i UV2
                    // interpolujemy także dla kostki jezdni z lokalnym rozwinięciem.
                    n.Add(n[ia]); t.Add(t[ia]);
                    uv.Add(uv[ia] + (uv[ib] - uv[ia]) * u + (uv[ic] - uv[ia]) * s);
                    uv2.Add(uv2[ia] + (uv2[ib] - uv2[ia]) * u + (uv2[ic] - uv2[ia]) * s);
                }
                for (int k = pierwszy + 2; k < v.Count; k++)
                    if (Gora(v[pierwszy], v[k - 1], v[k]))
                    {
                        nowe.Add(pierwszy); nowe.Add(k - 1); nowe.Add(k);
                    }
            }
        }
        if (zmiany == 0 || nowe.Count == 0) return;
        if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(t);
        mesh.SetUVs(0, uv); mesh.SetUVs(1, uv2);
        mesh.SetTriangles(nowe, 0);
        var kol = filtr.GetComponent<MeshCollider>();
        if (kol && kol.sharedMesh == mesh) { kol.sharedMesh = null; kol.sharedMesh = mesh; }
        Debug.Log("BRAX_R1_PROGI " + mesh.name + " przeciete=" + zmiany + " trojkaty=" + nowe.Count / 3);
    }

    internal static void ProgiOsiedla(Transform root)
    {
        var progi = new List<Prog>();
        var teren = new List<MeshFilter>();
        foreach (var filtr in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = filtr.sharedMesh;
            if (!m || m.subMeshCount != 1 || !m.name.StartsWith("Bydgoszcz ", StringComparison.Ordinal)) continue;
            int i = m.name.LastIndexOf(' ');
            string rodzaj = m.name.Substring(i + 1);
            if (m.name.StartsWith("Bydgoszcz teren#", StringComparison.Ordinal))
            {
                if (rodzaj == "kostka" || rodzaj == "asfalt" || rodzaj == "kostka_jezdnia") teren.Add(filtr);
            }
            else if ((rodzaj == "beton_schody" || rodzaj == "gd_podloga") && filtr.GetComponent<MeshCollider>())
            {
                var v = m.vertices; var indeksy = m.triangles;
                for (int j = 0; j < indeksy.Length; j += 3)
                {
                    var a = v[indeksy[j]]; var b = v[indeksy[j + 1]]; var c = v[indeksy[j + 2]];
                    if (Gora(a, b, c)) progi.Add(new Prog(a, b, c));
                }
            }
        }
        foreach (var filtr in teren) Przytnij(filtr, progi);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Kopie sektorów i budynków działają jak BraxChampionsPodzial.ZDaleka.
// Łączymy tylko indeksy użyte do wyszukania spójnych części. Wierzchołki
// wybranych powierzchni, szwy UV i atrybuty pozostają takie jak w źródle.
// Limit maxTris obejmuje również szyldy i ostatnie poziomy LOD.
public static class BraxClaudeZDaleka
{
    public const float MinRozmiar = 2.5f;
    public static long Suma, SumaWierzcholkow; public static int Obszary;
    public static string Podsumowanie() => "obszarów " + Obszary + ", trójkątów " + Suma + ", wierzchołków " + SumaWierzcholkow;
    const int MaxTrisLodNaObiekt = 1500;
    const float Spaw = .001f, Smuklosc = 25f;

    struct Zrodlo
    {
        public Renderer r;
        public Mesh m;
        public Matrix4x4 l2w;
        public bool dokladne, szyld, alfa, front;
        public Transform okna;
        public int tris;
    }

    // Brak listy oznacza cały renderer. Indeksy odnoszą się do oryginalnej podsiatki.
    sealed class Kawalek
    {
        public int zrodlo, tris;
        public float rozmiar;
        public Vector3 srodek;
        public bool szyld;
        public List<(int sub, int j)> trojkaty;
    }

    sealed class Kubel
    {
        public Material mat;
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector4> t = new List<Vector4>();
        public readonly List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>();
        public readonly List<Color32> c = new List<Color32>();
        public readonly List<int> i = new List<int>();
        public List<Vector2> znaki;
        public List<Vector4> pieczone;
    }

    sealed class Dane
    {
        public Vector3[] v, n; public Vector4[] t; public Vector2[] uv, uv2; public Color32[] c; public int[][] sub;
        public List<Vector2> znaki;
        public List<Vector4> pieczone;
    }

    static bool Pomin(Renderer r)
    {
        // stare sylwetki z daleka (pudła, teren wyspy) — zastępowane przez tę kopię, nie kopiowane do niej
        return r.GetComponentInParent<BraxSylwetkiZDaleka>(true) || r.GetComponentInParent<BraxWyspaDaleko>(true)
            || r.GetComponentInParent<BraxDzielnicaZDaleka>(true) || r.GetComponentInParent<BraxObszarZDaleka>(true)
            // rzeczy w ruchu (auta, tramwaj, ludzie, animowane) — w kopii stałyby zamrożone w miejscu startu
            || r.GetComponentInParent<Rigidbody>(true) || r.GetComponentInParent<Animator>(true)
            || r.GetComponentInParent<BraxAuto>(true) || r.GetComponentInParent<BraxRuchAut>(true) || r.GetComponentInParent<BraxTramT1>(true) || r.GetComponentInParent<BraxPieszy>(true)
            // Nie kopiuj samego słupka po odrzuceniu małej tarczy. Cały znak jest na warstwie 20.
            || r.name.StartsWith("Znak: słupek", StringComparison.Ordinal) || r.name == "Znak: obejmy"
            || r.GetComponentInParent<BraxMieszkaniec>(true) || r.GetComponentInParent<BraxVessel>(true);
    }

    // Pojedynczy baner ma tylko dwa trójkąty. Ocal jego UV i materiał, bez
    // zwiększania budżetu na geometrię całego obszaru.
    static bool Szyld(Material m) => m
        && (m.name.StartsWith("Bydgoszcz:", StringComparison.Ordinal)
            || m.name.StartsWith("Bydgoszcz__", StringComparison.Ordinal)) // SafeName po ponownym imporcie .mat
        && m.HasProperty("_MainTex_texCoord") && m.GetFloat("_MainTex_texCoord") > .5f && m.GetTexture("_MainTex");

    static bool Alfa(Material m)
    {
        if (!m) return false;
        int q = m.renderQueue;
        if (q >= 2450 && q < 3000) return true;
        if (m.IsKeywordEnabled("_ALPHATEST_ON")) return true;
        string s = m.shader ? m.shader.name : "";
        return m.HasProperty("_Cutoff") && (s.IndexOf("leaf", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("foliage", StringComparison.OrdinalIgnoreCase) >= 0
            || s.IndexOf("tree", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("cutout", StringComparison.OrdinalIgnoreCase) >= 0
            || s.IndexOf("nature", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("grass", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    static int Tris(Mesh m) { long s = 0; for (int i = 0; i < m.subMeshCount; i++) s += m.GetIndexCount(i) / 3; return (int)Math.Min(s, int.MaxValue); }

    // Otwory w tynku, osadzenie, rama PCV, szkło i parapet są osobnymi
    // siatkami. Dla jednej bryły pobierz komplet, bez odrzucania samej ramy.
    static bool Okno(Renderer r)
    {
        string nazwa = r.name;
        return nazwa.EndsWith(" [pcv]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [okno]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [okno_klatka]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [opaska]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [b40_opaska]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [parapet]", StringComparison.Ordinal)
            // Market o1. Po podziale na pojedyncze płytki i ramy każda
            // z nich jest mniejsza niż MinRozmiar, a tworzą cały front.
            || nazwa.EndsWith(" [market_plytki_front]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [market_rama]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [market_rama_okna]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [market_szklo]", StringComparison.Ordinal)
            || nazwa.EndsWith(" [rama_ciemna]", StringComparison.Ordinal);
    }

    static bool Napis(Renderer r)
    {
        int poziom = 0;
        for (var t = r.transform; t && poziom < 3; t = t.parent, poziom++)
            if (t.name.IndexOf("szyld", StringComparison.OrdinalIgnoreCase) >= 0 ||
                t.name.IndexOf("napis 3D", StringComparison.OrdinalIgnoreCase) >= 0 ||
                t.name.IndexOf("baner", StringComparison.OrdinalIgnoreCase) >= 0 ||
                t.name.IndexOf("| 3D letters", StringComparison.Ordinal) >= 0) return true;
        return false;
    }

    static List<Zrodlo> Zbierz(List<Transform> wezly, out int pominieteMale)
    {
        pominieteMale = 0;
        var res = new List<Zrodlo>();
        var wLod = new HashSet<Renderer>(); var ostatni = new HashSet<Renderer>();
        foreach (var w in wezly)
            foreach (var g in w.GetComponentsInChildren<LODGroup>(true))
            {
                if (!g.gameObject.activeInHierarchy || !g.enabled) continue;
                var lods = g.GetLODs();
                foreach (var l in lods) foreach (var r in l.renderers) if (r) wLod.Add(r);
                for (int k = lods.Length - 1; k >= 0; k--)
                {
                    var rs = lods[k].renderers.Where(r => r).ToArray();
                    if (rs.Length == 0) continue;
                    foreach (var r in rs) ostatni.Add(r);
                    break;
                }
            }
        var widziane = new HashSet<MeshRenderer>();
        foreach (var w in wezly)
            foreach (var r in w.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || !widziane.Add(r) || Pomin(r)) continue;
                bool lod = wLod.Contains(r);
                if (lod && !ostatni.Contains(r)) continue;
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var mats = r.sharedMaterials;
                if (mats.Length == 0 || mats.All(m => !m)) continue;
                if (mats.Any(m => m && m.HasProperty("_FadeEnd") && m.HasProperty("_FadeStart"))) continue;
                var sz = r.bounds.size;
                float rozmiar = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
                int tris = Tris(mf.sharedMesh);
                var okna = lod && Okno(r) ? r.transform.parent : null;
                bool szyld = !okna && ((tris <= 64 && mats.Any(Szyld)) || Napis(r));
                bool front = !okna && BraxR1WarstwyDrobne.FrontPortowej(r);
                if (!okna && rozmiar < (szyld ? .2f * BraxClaudeOsiedle.K : front ? .6f : MinRozmiar)) { pominieteMale++; continue; }
                // Duży LOD trafia do analizy spójnych części, tak jak w Mieście Mistrzów.
                bool alfa = mats.Any(Alfa);
                bool dokladne = okna != null || (front && tris <= 256) || ((lod || szyld || alfa) && tris <= MaxTrisLodNaObiekt);
                res.Add(new Zrodlo { r = r, m = mf.sharedMesh, l2w = r.transform.localToWorldMatrix,
                    dokladne = dokladne, front = front, szyld = szyld, alfa = alfa, okna = okna, tris = tris });
            }
        return res;
    }

    const int MaxWierzcholkowWSchowku = 30000;
    static Dane Czytaj(Mesh m, Dictionary<Mesh, Dane> cache)
    {
        if (cache.TryGetValue(m, out var d)) return d;
        d = new Dane { v = m.vertices, n = m.normals, t = m.tangents, uv = m.uv, uv2 = m.uv2, c = m.colors32, sub = new int[m.subMeshCount][] };
        for (int s = 0; s < m.subMeshCount; s++)
            d.sub[s] = m.GetTopology(s) == MeshTopology.Triangles ? m.GetTriangles(s) : new int[0];
        if (m.HasVertexAttribute(VertexAttribute.TexCoord2))
        {
            d.znaki = new List<Vector2>(); m.GetUVs(2, d.znaki);
        }
        d.pieczone = Oswietlenie(m);
        if (d.v.Length <= MaxWierzcholkowWSchowku && cache.Count < 256) cache[m] = d;
        return d;
    }

    // Wspólne narożniki wyznaczają spójność. Podział materiałów i szwy
    // pozostają nienaruszone, ponieważ do bufora wyjściowego idą indeksy źródła.
    static int Korzen(int[] r, int i)
    {
        while (r[i] != i) { r[i] = r[r[i]]; i = r[i]; }
        return i;
    }

    static float Wielkosc(Vector3 sz)
    {
        float a = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
        float c = Mathf.Min(sz.x, Mathf.Min(sz.y, sz.z));
        return Mathf.Min(a, Smuklosc * (sz.x + sz.y + sz.z - a - c));
    }

    static void Kawalki(Zrodlo z, int zi, List<Kawalek> wynik)
    {
        if (z.dokladne)
        {
            wynik.Add(new Kawalek { zrodlo = zi, tris = z.tris, rozmiar = Wielkosc(z.r.bounds.size), srodek = z.r.bounds.center, szyld = z.szyld });
            return;
        }
        var v = z.m.vertices;
        var rodzic = new int[v.Length];
        var spaw = new Dictionary<(int, int, int), int>(v.Length);
        for (int i = 0; i < v.Length; i++)
        {
            var p = v[i] = z.l2w.MultiplyPoint3x4(v[i]);
            var key = (Mathf.RoundToInt(p.x / Spaw), Mathf.RoundToInt(p.y / Spaw), Mathf.RoundToInt(p.z / Spaw));
            if (spaw.TryGetValue(key, out int j)) rodzic[i] = j;
            else { spaw[key] = i; rodzic[i] = i; }
        }
        var sub = new int[z.m.subMeshCount][];
        for (int s = 0; s < sub.Length; s++)
        {
            if (z.m.GetTopology(s) != MeshTopology.Triangles) continue;
            var t = sub[s] = z.m.GetTriangles(s);
            for (int j = 0; j + 2 < t.Length; j += 3)
            {
                int a = Korzen(rodzic, t[j]);
                rodzic[Korzen(rodzic, t[j + 1])] = a;
                rodzic[Korzen(rodzic, t[j + 2])] = a;
            }
        }
        var obrys = new Dictionary<int, Bounds>();
        for (int i = 0; i < v.Length; i++)
        {
            int root = Korzen(rodzic, i);
            if (obrys.TryGetValue(root, out var b)) b.Encapsulate(v[i]);
            else b = new Bounds(v[i], Vector3.zero);
            obrys[root] = b;
        }
        var wybrane = new Dictionary<int, Kawalek>();
        foreach (var para in obrys)
        {
            float wymiar = Wielkosc(para.Value.size);
            if (wymiar < (z.szyld ? .2f * BraxClaudeOsiedle.K : z.front ? .6f : MinRozmiar)) continue;
            wybrane.Add(para.Key, new Kawalek { zrodlo = zi, rozmiar = wymiar, srodek = para.Value.center, szyld = z.szyld, trojkaty = new List<(int, int)>() });
        }
        for (int s = 0; s < sub.Length; s++)
        {
            var t = sub[s]; if (t == null) continue;
            for (int j = 0; j + 2 < t.Length; j += 3)
            {
                if (!wybrane.TryGetValue(Korzen(rodzic, t[j]), out var k)) continue;
                if (k.tris++ == 0) wynik.Add(k);
                k.trojkaty.Add((s, j));
            }
        }
    }

    // Pełne okna jednego budynku wchodzą jako całość. Szyldy otrzymują
    // pierwszeństwo wewnątrz limitu sektora. Niewykorzystana pula wraca do brył.
    static List<Kawalek> Wybierz(List<Zrodlo> zr, List<Kawalek> wszystkie, int limit, out int pominieteOkna)
    {
        var wynik = new List<Kawalek>(); int wolne = limit;
        int naSzyldy = limit / 4;
        foreach (var k in wszystkie.Where(k => k.szyld).OrderByDescending(k => k.rozmiar))
        {
            if (k.tris > naSzyldy) continue;
            wynik.Add(k); wolne -= k.tris; naSzyldy -= k.tris;
        }
        // Pula liści i innych wycięć alfa nie może zająć ponad 1/3 sektora.
        int naAlfe = limit / 3;
        // Przy takim samym rozmiarze pierwszeństwo ma elewacja przed liśćmi.
        float Priorytet(Kawalek k) => (zr[k.zrodlo].alfa ? .5f : 1f) *
            (zr[k.zrodlo].front ? 2f : 1f) * k.rozmiar / Mathf.Sqrt(Mathf.Max(1f, k.tris / 1500f));
        var okna = wszystkie.Where(k => zr[k.zrodlo].okna != null).GroupBy(k => zr[k.zrodlo].okna)
            .Select(g => (czesci: g.ToList(), priorytet: g.Max(k => k.rozmiar) * .5f, tris: g.Sum(k => k.tris)));
        // Najpierw po jednej dużej powierzchni w każdym zabudowanym fragmencie.
        // Jeden wysoki budynek nie powinien wyczerpać puli, zanim dojdziemy do końca ulicy.
        var bryly = wszystkie.Where(k => !k.szyld && !zr[k.zrodlo].okna).ToList();
        var pokrycie = new HashSet<Kawalek>(bryly.Where(k => !zr[k.zrodlo].alfa && k.rozmiar >= MinRozmiar && k.tris <= limit / 20)
            .GroupBy(k => (Mathf.FloorToInt(k.srodek.x / 25f), Mathf.FloorToInt(k.srodek.z / 25f)))
            .Select(g => g.OrderByDescending(Priorytet).First()));
        var zwykle = bryly.Select(k => (czesci: new List<Kawalek> { k },
            priorytet: pokrycie.Contains(k) ? float.MaxValue : Priorytet(k), tris: k.tris));
        pominieteOkna = 0;
        foreach (var zestaw in zwykle.Concat(okna).OrderByDescending(x => x.priorytet))
        {
            var z = zr[zestaw.czesci[0].zrodlo];
            bool alfa = z.alfa && !z.okna;
            if (zestaw.tris > wolne || (alfa && zestaw.tris > naAlfe))
            {
                if (z.okna) pominieteOkna++;
                continue;
            }
            wynik.AddRange(zestaw.czesci);
            wolne -= zestaw.tris;
            if (alfa) naAlfe -= zestaw.tris;
        }
        return wynik;
    }

    // CityStaticPBR poza UV0 i UV1 czyta oznakowanie jezdni z TEXCOORD2
    // oraz zacienienie ze znacznikami 2718 w TEXCOORD3 lub TEXCOORD7.
    static List<Vector4> Oswietlenie(Mesh m)
    {
        List<Vector4> wynik = null;
        foreach (int kanal in new[] { 3, 7 })
        {
            var typ = kanal == 3 ? VertexAttribute.TexCoord3 : VertexAttribute.TexCoord7;
            if (!m.HasVertexAttribute(typ) || m.GetVertexAttributeDimension(typ) != 4) continue;
            var tmp = new List<Vector4>(); m.GetUVs(kanal, tmp);
            for (int i = 0; i < tmp.Count; i++)
            {
                var p = tmp[i];
                if (p.z < .99f || Mathf.Abs(p.w - 2718f) > .1f) continue;
                if (wynik == null) wynik = new List<Vector4>(new Vector4[tmp.Count]);
                wynik[i] = p;
            }
        }
        return wynik;
    }

    static void Dopisz<T>(ref List<T> cel, int poprzednie, List<T> dane, int i) where T : struct
    {
        if (cel == null && dane == null) return;
        if (cel == null) cel = new List<T>(new T[poprzednie]);
        cel.Add(dane != null ? dane[i] : default);
    }

    static void Polacz<T>(ref List<T> cel, int poprzednie, List<T> dane, int n) where T : struct
    {
        if (cel == null && dane == null) return;
        if (cel == null) cel = new List<T>(new T[poprzednie]);
        if (dane != null) cel.AddRange(dane);
        else cel.AddRange(new T[n]);
    }

    static Dictionary<Material, Kubel> Zloz(List<Zrodlo> zr, List<Kawalek> wybrane)
    {
        var kub = new Dictionary<Material, Kubel>();
        var cache = new Dictionary<Mesh, Dane>();
        foreach (var grupa in wybrane.GroupBy(k => k.zrodlo))
        {
            var z = zr[grupa.Key]; var d = Czytaj(z.m, cache);
            var mats = z.r.sharedMaterials;
            var l2w = z.l2w; bool odwroc = l2w.determinant < 0f;
            var normalne = l2w.inverse.transpose;
            int nv = d.v.Length;
            bool maN = d.n.Length == nv, maT = d.t.Length == nv, maUv = d.uv.Length == nv, maUv2 = d.uv2.Length == nv, maC = d.c.Length == nv;
            var idx = new Dictionary<(Kubel, int), int>();
            int Wez(Kubel k, int i)
            {
                if (idx.TryGetValue((k, i), out int w)) return w;
                w = k.v.Count; idx[(k, i)] = w;
                k.v.Add(l2w.MultiplyPoint3x4(d.v[i]));
                k.n.Add(maN ? normalne.MultiplyVector(d.n[i]).normalized : Vector3.up);
                if (maT) { var t = d.t[i]; var tw = l2w.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized; k.t.Add(new Vector4(tw.x, tw.y, tw.z, odwroc ? -t.w : t.w)); }
                else k.t.Add(new Vector4(1, 0, 0, 1));
                k.uv.Add(maUv ? d.uv[i] : Vector2.zero); k.uv2.Add(maUv2 ? d.uv2[i] : Vector2.zero);
                k.c.Add(maC ? d.c[i] : new Color32(255, 255, 255, 255));
                Dopisz(ref k.znaki, w, d.znaki, i);
                Dopisz(ref k.pieczone, w, d.pieczone, i);
                return w;
            }
            void Dodaj(int s, int j)
            {
                var mat = s < mats.Length ? mats[s] : null;
                if (!mat) return;
                if (!kub.TryGetValue(mat, out var k)) { k = new Kubel { mat = mat }; kub[mat] = k; }
                var tri = d.sub[s];
                if (tri[j] == tri[j + 1] || tri[j + 1] == tri[j + 2] || tri[j] == tri[j + 2]) return;
                int a = Wez(k, tri[j]), b = Wez(k, tri[j + 1]), c = Wez(k, tri[j + 2]);
                k.i.Add(a); k.i.Add(odwroc ? c : b); k.i.Add(odwroc ? b : c);
            }
            foreach (var k in grupa)
            {
                if (k.trojkaty != null) { foreach (var t in k.trojkaty) Dodaj(t.sub, t.j); continue; }
                for (int s = 0; s < d.sub.Length; s++)
                    for (int j = 0; j + 2 < d.sub[s].Length; j += 3) Dodaj(s, j);
            }
        }
        return kub;
    }

    // Sprawdź to, co rzeczywiście zostało zapisane. Siatka po imporcie jest tylko na GPU.
    public static bool PoprawnaKopia(GameObject g, string scena)
    {
        var zd = g.GetComponent<BraxObszarZDaleka>();
        var mf = g.GetComponent<MeshFilter>();
        var r = g.GetComponent<MeshRenderer>();
        if (!zd || zd.scena != scena || !zd.enabled || !g.activeInHierarchy ||
            !mf || !mf.sharedMesh || !r || !r.enabled || r.forceRenderingOff ||
            zd.renderery == null || !zd.renderery.Contains(r)) return false;
        Mesh m = mf.sharedMesh;
        var mat = r.sharedMaterials;
        if (m.vertexCount < 3 || m.bounds.size.sqrMagnitude <= 0f ||
            m.subMeshCount == 0 || mat.Length != m.subMeshCount) return false;
        for (int i = 0; i < m.subMeshCount; i++)
            if (!mat[i] || m.GetIndexCount(i) < 3) return false;
        return true;
    }

    /// <summary>Buduje siatkę widoczną przed załadowaniem sceny obszaru. Parametr komorka zachowany dla wywołań R1.</summary>
    public static GameObject Utworz(Scene main, string scena, List<Transform> wezly, float komorka, int maxTris, string folder)
    {
        var zr = Zbierz(wezly, out int male);
        if (zr.Count == 0 || maxTris <= 0) { Debug.Log("BRAXHORN_Z_DALEKA " + scena + ": brak dużych brył lub budżetu — bez kopii"); return null; }
        long zrodloTris = zr.Sum(z => (long)z.tris);
        var kawalki = new List<Kawalek>();
        for (int zi = 0; zi < zr.Count; zi++) Kawalki(zr[zi], zi, kawalki);
        var wybrane = Wybierz(zr, kawalki, maxTris, out int bezOkien);
        if (bezOkien > 0) Debug.LogWarning("BRAXHORN_Z_DALEKA " + scena + ": poza budżetem kompletów okien " + bezOkien);
        if (wybrane.Sum(k => (long)k.tris) > maxTris) throw new InvalidOperationException("Limit trójkątów HLOD: " + scena);
        var kubly = Zloz(zr, wybrane).Values.Where(k => k.i.Count >= 3).ToList();
        if (kubly.Count == 0) { Debug.LogWarning("BRAXHORN_Z_DALEKA " + scena + ": brak powierzchni po wyborze — bez kopii"); return null; }
        var mesh = new Mesh { name = "Z daleka: " + scena };
        int nv = kubly.Sum(k => k.v.Count);
        mesh.indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        var V = new List<Vector3>(nv); var N = new List<Vector3>(nv); var T = new List<Vector4>(nv); var U = new List<Vector2>(nv); var U2 = new List<Vector2>(nv); var C = new List<Color32>(nv);
        List<Vector2> znaki = null; List<Vector4> pieczone = null;
        var subs = new List<int[]>();
        foreach (var k in kubly)
        {
            int o = V.Count;
            Polacz(ref znaki, o, k.znaki, k.v.Count);
            Polacz(ref pieczone, o, k.pieczone, k.v.Count);
            V.AddRange(k.v); N.AddRange(k.n); T.AddRange(k.t); U.AddRange(k.uv); U2.AddRange(k.uv2); C.AddRange(k.c);
            var ii = new int[k.i.Count]; for (int j = 0; j < ii.Length; j++) ii[j] = k.i[j] + o;
            subs.Add(ii);
        }
        mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTangents(T); mesh.SetUVs(0, U); mesh.SetUVs(1, U2); mesh.SetColors(C);
        if (znaki != null) mesh.SetUVs(2, znaki);
        if (pieczone != null) mesh.SetUVs(3, pieczone);
        mesh.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s, false);
        mesh.RecalculateBounds();
        string dir = folder + "/ZDaleka";
        Directory.CreateDirectory(dir); AssetDatabase.Refresh();
        string path = BraxZapisAssetu.Utworz(mesh, AssetDatabase.GenerateUniqueAssetPath(dir + "/" + scena + ".asset"));
        // tylko GPU: bez kopii siatki w pamięci CPU telefonu (nikt jej nie czyta w grze)
        var zap = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!zap) zap = mesh;
        var so = new SerializedObject(zap); var pr = so.FindProperty("m_IsReadable");
        if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(zap); AssetDatabase.SaveAssets(); }

        var root = main.GetRootGameObjects().FirstOrDefault(g => g.name == "CLAUDE z daleka (obszary)");
        if (!root) { root = new GameObject("CLAUDE z daleka (obszary)"); SceneManager.MoveGameObjectToScene(root, main); root.transform.position = Vector3.zero; }
        var go = new GameObject("Z daleka: " + scena);
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = zap;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = kubly.Select(k => k.mat).ToArray();
        mr.shadowCastingMode = ShadowCastingMode.On;   // zasada 1 D: cienie zawsze (rzucane tylko w zasięgu cieni trybu)
        mr.receiveShadows = true;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        var zd = go.AddComponent<BraxObszarZDaleka>(); zd.scena = scena; zd.renderery = new Renderer[] { mr };
        long koniec = subs.Sum(x => (long)x.Length / 3);
        Suma += koniec; SumaWierzcholkow += nv; Obszary++;
        Debug.Log("BRAXHORN_Z_DALEKA " + scena + ": brył " + zr.Count + " (trójkątów źródła " + zrodloTris + ") → " + koniec + " trójkątów, wierzchołków " + nv +
                  ", materiałów " + kubly.Count + ", części " + wybrane.Count + "/" + kawalki.Count +
                  ", pominięte drobne " + male + ", limit " + maxTris + ", poza limitem kompletów okien " + bezOkien + ", plik " + path);
        return go;
    }
}

// Sprawdź scenę końcową, również kiedy grę pakuje się z wcześniej zapisanego świata.
// Nigdy nie chowaj ubytku w widoku pod liczbą kopii z innych sektorów.
internal sealed class BraxR1KontrolaPanoramy : UnityEditor.Build.IProcessSceneWithReport
{
    public int callbackOrder => -1000;
    public void OnProcessScene(Scene scene, UnityEditor.Build.Reporting.BuildReport report)
    {
        if (report == null || scene.name != "BraxhornCity") return;
        var korzenie = scene.GetRootGameObjects();
        var kopie = korzenie.SelectMany(g => g.GetComponentsInChildren<BraxObszarZDaleka>(true)).ToLookup(z => z.scena);
        int sprawdzone = 0;
        var bledy = new List<string>();
        foreach (var pola in korzenie.SelectMany(g => g.GetComponentsInChildren<BraxObszary>(true)))
        foreach (var o in pola.obszary)
        {
            if (o == null || o.wnetrze || string.IsNullOrEmpty(o.scena) ||
                !o.scena.StartsWith("BraxhornCity_", StringComparison.Ordinal)) continue;
            sprawdzone++;
            var zestaw = kopie[o.scena];
            if (zestaw.Count() != 1 || !BraxClaudeZDaleka.PoprawnaKopia(zestaw.First().gameObject, o.scena))
                bledy.Add(o.scena);
        }
        if (bledy.Count > 0) throw new UnityEditor.Build.BuildFailedException(
            "BRAX_R1_PANORAMA brak jednej poprawnej kopii, wymagana ponowna generacja sektora: " + string.Join(", ", bledy));
        Debug.Log("BRAX_R1_PANORAMA poprawne kopie scen zewnętrznych: " + sprawdzone);
    }
}

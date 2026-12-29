#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ROŚLINY WYSPY RYSUJE KARTA (26.12.2026: na terenie Unity 55 tysięcy sztuk zjadało procesor i gra szła 14 klatek). Teren zostaje tylko z pniami do zderzeń.
[DefaultExecutionOrder(300)]
public sealed class BraxRoslinyMM : MonoBehaviour
{
    public BraxRoslinySpis spis; public float zasiegCieni = 210f; public static float CienDokladny = 34f, CienKrotnosc = 34f; public static bool Cienie = true, Obraz = true, Liczenie = true; public static BraxRoslinyMM Jest { get; private set; }
    struct Rodz { public Vector4 odl, inne; public uint a, b, c, d; }
    sealed class Rys { public int rodzaj, poziom, sub, klucz; public Mesh siatka, pelna; public int swiatlo = -1; public Material mat; public MaterialPropertyBlock mpb; }
    sealed class Kratka { public Bounds b; }
    ComputeShader cs; GraphicsBuffer bSzt, bRodz, bWid, bWidC, bLicz, bLiczC, bKl, bKlC, bArg, bArgC, bWidM, bLiczM, bKlM, bArgM; readonly List<Rys> rysM = new List<Rys>(), rys = new List<Rys>(), rysC = new List<Rys>(); List<Kratka>[] kratki; int kLicz, kRoz, kZer; readonly Plane[] pl = new Plane[6]; readonly Vector4[] plv = new Vector4[6]; Vector4[] sh = new Vector4[7]; bool[] jest, jestC; Terrain teren; float staryZasieg, staraTrawa; Vector4[] sztuki_; BraxRoslinySpis.Rodzaj[] rodzaje_;
    static readonly int IdPoz = Shader.PropertyToID("_BraxOkoPoz"), IdOko = Shader.PropertyToID("_BraxOkoGracz"), IdBaza = Shader.PropertyToID("_BraxBaza"), IdWid = Shader.PropertyToID("_BraxWidac"), IdSzt = Shader.PropertyToID("_BraxSztuki"); static readonly int[] IdSH = { Shader.PropertyToID("unity_SHAr"), Shader.PropertyToID("unity_SHAg"), Shader.PropertyToID("unity_SHAb"), Shader.PropertyToID("unity_SHBr"), Shader.PropertyToID("unity_SHBg"), Shader.PropertyToID("unity_SHBb"), Shader.PropertyToID("unity_SHC") };
    readonly Dictionary<(Material, int), Material> kopie = new Dictionary<(Material, int), Material>();
    /// <summary>ile rysowań poszło w ostatniej klatce (obraz, cienie)</summary>
    public static Vector2Int Rysowan { get; private set; }

    /// <summary>dla pilota: ile sztuk karta naprawdę wybrała do obrazu i do cieni (czyta z karty, więc tylko na żądanie)</summary>
    public static string Opis()
    {
        if (!Jest || Jest.bArg == null) return "nie działa"; int[] Suma(GraphicsBuffer ar, List<Rys> l) { var a = new uint[l.Count * 5]; ar.GetData(a); var w = new int[7]; for (int i = 0; i < l.Count; i++) { int n = (int)a[i * 5 + 1]; if (l[i].sub == 0) w[l[i].poziom] += n; w[6] += (int)((long)n * a[i * 5] / 3000L); } return w; }
        var q0 = Jest; string dg = ""; try { var ku = new uint[q0.rodzaje_.Length * LP]; q0.bLicz.GetData(ku); long su = 0; foreach (var x in ku) su += x; var ar0 = new uint[10]; q0.bArg.GetData(ar0, 0, 0, 10); var wi = new uint[4]; q0.bWid.GetData(wi, 0, 0, 4); int kp = q0.cs.FindKernel("Proba"); using (var bw = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 10, 16)) { q0.cs.SetBuffer(kp, "_Wynik", bw); q0.cs.SetBuffer(kp, "_Sztuki", q0.bSzt); q0.cs.SetBuffer(kp, "_Rodzaje", q0.bRodz); q0.cs.Dispatch(kp, 1, 1, 1); var w = new Vector4[10]; bw.GetData(w); dg = " | licznik " + su + ", rozkazy " + string.Join(",", ar0) + ", widać " + string.Join(",", wi) + ", obsługa " + q0.cs.IsSupported(q0.kLicz) + q0.cs.IsSupported(q0.kRoz) + q0.cs.IsSupported(q0.kZer) + ", karta dostała " + string.Join(" ", System.Array.ConvertAll(w, x => x.ToString("F1"))); } } catch (System.Exception e) { dg = " | próba: " + e.Message; }
        { var k = Camera.main; var oko = k.transform.position; int na = 0, da = 0; for (int i = 0; i < q0.sztuki_.Length; i += 2) { var a = q0.sztuki_[i]; var r = q0.rodzaje_[(int)(q0.sztuki_[i + 1].y + .5f)]; float d = Vector3.Distance(new Vector3(a.x, a.y, a.z), oko); if (d < 210f) na++; if (d < Mathf.Max(r.odl.z, r.koniec) * a.w) da++; } dg += " | procesor liczy: bliżej niż 210 " + na + ", w zasięgu " + da; }
        string Kto(GraphicsBuffer ar, List<Rys> l) { var a = new uint[l.Count * 5]; ar.GetData(a); var kto = new List<(double t, string n)>(); var pz = new double[LP]; for (int i = 0; i < l.Count; i++) { double t = (double)a[i * 5 + 1] * a[i * 5] / 3e3; pz[l[i].poziom] += t; kto.Add((t, Jest.rodzaje_[l[i].rodzaj].nazwa + "/" + l[i].poziom + " " + a[i * 5 + 1] + "x" + a[i * 5] / 3)); } kto.Sort((x, y) => y.t.CompareTo(x.t)); string w = " trójkąty wg poziomów (tys.) " + string.Join(" ", System.Array.ConvertAll(pz, x => x.ToString("F0"))) + "; najwięcej: "; for (int i = 0; i < 10 && i < kto.Count; i++) w += kto[i].n + " = " + kto[i].t.ToString("F0") + ", "; return w; }
        dg += " | pustych zleceń " + Puste(Jest.bArg, Jest.rys, Jest.jest) + " i cieni " + Puste(Jest.bArgC, Jest.rysC, Jest.jestC) + " | zasłanianie " + (Jest.zasl ? "działa" : "nie działa") + " |" + Kto(Jest.bArg, Jest.rys) + " | cienie" + Kto(Jest.bArgC, Jest.rysC); var o = Suma(Jest.bArg, Jest.rys); var c = Suma(Jest.bArgC, Jest.rysC); return "obraz: blisko " + o[0] + ", średnio " + o[1] + ", daleko " + o[2] + ", bardzo daleko " + o[3] + ", średnio dalej " + o[4] + ", trójkątów " + o[6] + " tys. | cienie: " + c[1] + " + " + c[2] + " + " + c[3] + ", trójkątów " + c[6] + " tys. | zleceń " + Rysowan + dg;
    }

    static int Puste(GraphicsBuffer ar, List<Rys> l, bool[] je) { var a = new uint[l.Count * 5]; ar.GetData(a); int n = 0; for (int i = 0; i < l.Count; i++) if (a[i * 5 + 1] == 0 && je[l[i].rodzaj * LP + l[i].poziom]) n++; return n; }
    void OnEnable()
    {
        Jest = this; cs = Resources.Load<ComputeShader>("Wyspa/Rosliny"); if (!spis || spis.rodzaje == null || !cs || !SystemInfo.supportsComputeShaders) { Debug.LogWarning("BRAX_ROSLINY karta ich nie narysuje, zostają na terenie"); enabled = false; return; }
        teren = FindAnyObjectByType<Terrain>(); Trawy(); int n = sztuki_.Length / 2, m = rodzaje_.Length; bSzt = new GraphicsBuffer(GraphicsBuffer.Target.Structured, n * 2, 16); bSzt.SetData(sztuki_); bRodz = new GraphicsBuffer(GraphicsBuffer.Target.Structured, m, 48); Rodzaje();
        bWid = new GraphicsBuffer(GraphicsBuffer.Target.Structured, n * LP, 4); bWidC = new GraphicsBuffer(GraphicsBuffer.Target.Structured, n * LP, 4); bLicz = new GraphicsBuffer(GraphicsBuffer.Target.Structured, m * LP, 4); bLiczC = new GraphicsBuffer(GraphicsBuffer.Target.Structured, m * LP, 4);
        Zbierz(rys, false, bWid, out bKl, out bArg); Zbierz(rysC, true, bWidC, out bKlC, out bArgC); ZwarteOpis = "siatek " + zwarte.Count + ", bez zmian " + zwPominiete + ", dane " + (zwPrzed >> 20) + " MB → " + (zwPo >> 20) + " MB"; Debug.Log("BRAX_ROSLINY zwarte siatki: " + ZwarteOpis); Ruch(); Kratki(); jest = new bool[m * LP]; jestC = new bool[m * LP]; kLicz = cs.FindKernel("Licz"); kZer = cs.FindKernel("Zeruj"); Droga();
        if (droga < 0) { enabled = false; return; } if (rysM.Count > 0) { int sz = GraphicsBuffer.IndirectDrawIndexedArgs.size; var I = GraphicsBuffer.Target.IndirectArguments; bArgM = new GraphicsBuffer(droga == 0 ? I : droga == 1 ? I | GraphicsBuffer.Target.Structured : droga == 2 ? I | GraphicsBuffer.Target.Raw : I | GraphicsBuffer.Target.CopyDestination, rysM.Count, sz); bArgM.SetData(daneM); if (droga == 3) { bPosM = new GraphicsBuffer(GraphicsBuffer.Target.Structured | GraphicsBuffer.Target.CopySource, rysM.Count, sz); bPosM.SetData(daneM); } } if (teren) { staryZasieg = teren.treeDistance; teren.treeDistance = 0f; staraTrawa = teren.detailObjectDistance; if (trawy > 0) teren.detailObjectDistance = 0f; } Debug.Log("BRAX_ROSLINY na karcie: sztuk " + n + ", rodzajów " + m + ", traw " + trawy + ", rysowań najwyżej " + rys.Count + " i cieni " + rysC.Count);
    }
    // trawa: te same kępy, które Unity rozkłada z map gęstości, ale z trzema poziomami dokładności. Na terenie każda kępa do 90 j. miała po 1200 trójkątów, razem ok. 8 mln i połowa czasu karty na sawannie (pomiar 26.12, 22:48: z trawą 40, bez niej 77 kl/s)
    int trawy; void Trawy()
    {
        rodzaje_ = new BraxRoslinySpis.Rodzaj[spis.rodzaje.Length]; bool sa = false; for (int i = 0; i < rodzaje_.Length; i++) { var q = spis.rodzaje[i]; rodzaje_[i] = new BraxRoslinySpis.Rodzaj { nazwa = q.nazwa, poziomy = q.poziomy, odl = q.odl, srodek = q.srodek, koniec = q.koniec, pierwszy = q.pierwszy, ile = q.ile, cien = q.cien, detal = q.detal, sredni = q.sredni, pol = q.pol }; sa |= q.detal >= 0; } sztuki_ = spis.sztuki; trawy = 0; if (!sa || !teren) return;
        var d = teren.terrainData; var p0 = teren.transform.position; int pat = d.detailPatchCount; var l = new List<Vector4>(1 << 21); l.AddRange(spis.sztuki); for (int i = 0; i < rodzaje_.Length; i++)
        {
            var q = rodzaje_[i]; if (q.detal < 0) continue; q.pierwszy = l.Count / 2; for (int y = 0; y < pat; y++) for (int x = 0; x < pat; x++) { var t = d.ComputeDetailInstanceTransforms(x, y, q.detal, 1f, out _); for (int k = 0; k < t.Length; k++) { l.Add(new Vector4(p0.x + t[k].posX, p0.y + t[k].posY, p0.z + t[k].posZ, (t[k].scaleXZ + t[k].scaleY) * .5f)); l.Add(new Vector4(t[k].rotationY, i, 0f, 0f)); } } q.ile = l.Count / 2 - q.pierwszy; trawy += q.ile;
        }
        sztuki_ = l.ToArray();
    }
    // bufor rozkazów: cztery sposoby, bierze pierwszy, który na tej karcie naprawdę zapisuje liczbę sztuk (26.12: zapis bajtowy przepadał bez żadnego błędu)
    readonly List<GraphicsBuffer.IndirectDrawIndexedArgs> dane = new List<GraphicsBuffer.IndirectDrawIndexedArgs>(), daneC = new List<GraphicsBuffer.IndirectDrawIndexedArgs>(); GraphicsBuffer bPos, bPosC; int droga = -1;
    void Droga()
    {
        var I = GraphicsBuffer.Target.IndirectArguments; int sz = GraphicsBuffer.IndirectDrawIndexedArgs.size, m = rodzaje_.Length; string wy = ""; var jed = new uint[m * LP]; for (int i = 0; i < jed.Length; i++) jed[i] = 7; bLicz.SetData(jed);
        for (int d = 0; d < 4; d++)
        {
            try
            {
                var cel = d == 0 ? I : d == 1 ? I | GraphicsBuffer.Target.Structured : d == 2 ? I | GraphicsBuffer.Target.Raw : I | GraphicsBuffer.Target.CopyDestination; bArg = new GraphicsBuffer(cel, dane.Count, sz); bArg.SetData(dane); bArgC = new GraphicsBuffer(cel, Mathf.Max(1, daneC.Count), sz); if (daneC.Count > 0) bArgC.SetData(daneC);
                if (d == 3) { bPos = new GraphicsBuffer(GraphicsBuffer.Target.Structured | GraphicsBuffer.Target.CopySource, dane.Count, sz); bPos.SetData(dane); bPosC = new GraphicsBuffer(GraphicsBuffer.Target.Structured | GraphicsBuffer.Target.CopySource, Mathf.Max(1, daneC.Count), sz); if (daneC.Count > 0) bPosC.SetData(daneC); }
                kRoz = cs.FindKernel(d == 0 ? "RozkazyT" : d == 2 ? "Rozkazy" : "RozkazyS"); cs.SetInt("_IleKluczy", dane.Count); cs.SetBuffer(kRoz, "_Licznik", bLicz); cs.SetBuffer(kRoz, "_Klucze", bKl); cs.SetBuffer(kRoz, d == 0 ? "_ArgsT" : d == 2 ? "_Args" : "_ArgsS", d == 3 ? bPos : bArg); cs.Dispatch(kRoz, (dane.Count + 63) / 64, 1, 1); if (d == 3) Graphics.CopyBuffer(bPos, bArg);
                var od = new uint[dane.Count * 5]; bArg.GetData(od); int ok = 0; for (int i = 0; i < dane.Count; i++) if (od[i * 5 + 1] == 7 && od[i * 5] == dane[i].indexCountPerInstance) ok++; wy += d + ": " + ok + "/" + dane.Count + "  "; if (ok == dane.Count) { droga = d; break; }
            }
            catch (System.Exception e) { wy += d + ": " + e.Message + "  "; }
            bArg?.Release(); bArgC?.Release(); bPos?.Release(); bPosC?.Release(); bArg = bArgC = bPos = bPosC = null;
        }
        Debug.Log("BRAX_ROSLINY bufor rozkazów, droga " + droga + " (" + wy + ")");
    }
    // TE SAME DRZEWA, LŻEJSZY ZAPIS (właściciel 29.12.2026, 17:02: 50 klatek w ciężkich miejscach, jakość bez zmian). Karta czyta na klatkę kilkanaście milionów wierzchołków po 48 bajtów. Miejsce zostaje dokładne, a obrazek, normalna i styczna mieszczą się w 12 bajtach zamiast 36.
    // Miejsce i obrazek leżą osobno, bo cień i głębia nie potrzebują reszty. Trójkąty te same, tylko ułożone tak, żeby karta nie liczyła wierzchołka dwa razy.
    /// <summary>lżejszy średni poziom drzew: włączony albo nie, do porównania w grze (pilot: rosl:srednie 0/1)</summary>
    public static bool Srednie { get => srednie_; set { srednie_ = value; if (Jest && Jest.bRodz != null) Jest.Rodzaje(); } } static bool srednie_ = true; float Pol(BraxRoslinySpis.Rodzaj q) => srednie_ && q.sredni != null && q.sredni.siatka ? q.pol : 0f;
    void Rodzaje() { var r = new Rodz[rodzaje_.Length]; for (int i = 0; i < r.Length; i++) { var q = rodzaje_[i]; r[i] = new Rodz { odl = q.odl, inne = new Vector4(q.srodek, q.cien ? 1f : 0f, q.koniec, Pol(q)), a = (uint)q.pierwszy, b = (uint)q.ile }; } bRodz.SetData(r); }
    const int LP = 5;      // ile poziomów: 0 z bliska, 1 średni, 4 średni dalej (lżejszy, za połową drogi), 2 daleki, 3 bardzo daleki
    public static bool Zwarte = true; public static string ZwarteOpis = "-"; readonly Dictionary<Mesh, Mesh> zwarte = new Dictionary<Mesh, Mesh>(); long zwPrzed, zwPo; int zwPominiete;
    static sbyte S8(float v) { return (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f); }
    struct W0 { public Vector3 p; public ushort u, v; } struct W0f { public Vector3 p; public Vector2 uv; } struct W1 { public sbyte nx, ny, nz, nw, tx, ty, tz, tw; }
    Mesh Zwarta(Mesh z, int poziom)
    {
        if (zwarte.TryGetValue(z, out var gotowa)) return gotowa; zwarte[z] = z; int n = z.vertexCount; bool pasuje = z.isReadable && n > 0 && z.vertexBufferCount > 0; long rozm = 0; for (int i = 0; i < z.vertexBufferCount; i++) rozm += (long)z.GetVertexBufferStride(i) * n;
        foreach (var at in z.GetVertexAttributes()) if (at.attribute != VertexAttribute.Position && at.attribute != VertexAttribute.Normal && at.attribute != VertexAttribute.Tangent && at.attribute != VertexAttribute.TexCoord0) pasuje = false;
        for (int k = 0; k < z.subMeshCount; k++) if (z.GetTopology(k) != MeshTopology.Triangles) pasuje = false; if (!pasuje) { zwPominiete++; zwPrzed += rozm; zwPo += rozm; return z; }
        var v = z.vertices; var no = z.normals; var ta = z.tangents; var uv = z.uv; if (no.Length != n || uv.Length != n) { zwPominiete++; zwPrzed += rozm; zwPo += rozm; return z; } bool wZakresie = true; foreach (var q in uv) if (q.x < 0f || q.y < 0f || q.x > 1f || q.y > 1f) { wZakresie = false; break; }
        var m = new Mesh { name = z.name + " zwarta", hideFlags = HideFlags.HideAndDontSave, indexFormat = z.indexFormat };
        m.SetVertexBufferParams(n, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4, 1), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4, 1), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, wZakresie ? VertexAttributeFormat.UNorm16 : VertexAttributeFormat.Float32, 2, 0));
        const MeshUpdateFlags F = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; if (wZakresie) { var a = new W0[n]; for (int i = 0; i < n; i++) a[i] = new W0 { p = v[i], u = (ushort)Mathf.RoundToInt(uv[i].x * 65535f), v = (ushort)Mathf.RoundToInt(uv[i].y * 65535f) }; m.SetVertexBufferData(a, 0, 0, n, 0, F); } else { var a = new W0f[n]; for (int i = 0; i < n; i++) a[i] = new W0f { p = v[i], uv = uv[i] }; m.SetVertexBufferData(a, 0, 0, n, 0, F); }
        { var a = new W1[n]; bool jt = ta.Length == n; for (int i = 0; i < n; i++) { var q = no[i].normalized; var t = jt ? ta[i] : new Vector4(1f, 0f, 0f, 1f); a[i] = new W1 { nx = S8(q.x), ny = S8(q.y), nz = S8(q.z), tx = S8(t.x), ty = S8(t.y), tz = S8(t.z), tw = S8(t.w) }; } m.SetVertexBufferData(a, 0, 0, n, 1, F); }
        m.subMeshCount = z.subMeshCount; for (int k = 0; k < z.subMeshCount; k++) m.SetTriangles(z.GetTriangles(k), k, false); m.bounds = z.bounds; m.OptimizeIndexBuffers(); m.OptimizeReorderVertexBuffer(); m.UploadMeshData(true); zwPrzed += rozm; for (int i = 0; i < m.vertexBufferCount; i++) zwPo += (long)m.GetVertexBufferStride(i) * n; return zwarte[z] = m;
    }
    void Zbierz(List<Rys> l, bool cien, GraphicsBuffer wid, out GraphicsBuffer kl, out GraphicsBuffer ar)
    {
        l.Clear(); var kk = new List<uint>(); var da = new List<GraphicsBuffer.IndirectDrawIndexedArgs>(); var kolej = new int[rodzaje_.Length]; for (int i = 0; i < kolej.Length; i++) kolej[i] = i; System.Array.Sort(kolej, (x, y) => rodzaje_[y].odl.w.CompareTo(rodzaje_[x].odl.w)); foreach (int i in kolej)
        {
            var q = rodzaje_[i]; if (cien && !q.cien) continue; for (int p = cien ? 1 : 0; p < (cien ? 4 : LP); p++)
            {
                var z = p == 4 ? q.pol > 0f ? q.sredni : null : p < q.poziomy.Length ? q.poziomy[p] : null; if (z == null || !z.siatka) continue; for (int s = 0; s < z.siatka.subMeshCount && s < z.mat.Length; s++)
                {
                    if (!z.mat[s]) continue; if (!kopie.TryGetValue((z.mat[s], p), out var mk)) { mk = new Material(z.mat[s]) { hideFlags = HideFlags.HideAndDontSave, enableInstancing = false }; mk.EnableKeyword("BRAX_POSREDNIO"); /* najbliższe rośliny idą pierwsze, przed ziemią: zasłaniają resztę, zanim karta policzy jej piksele */ mk.renderQueue = p == 0 ? 1980 : p == 1 ? 1985 : p == 4 ? 1987 : 2440 + p * 5; kopie[(z.mat[s], p)] = mk; }
                    var b = new MaterialPropertyBlock(); b.SetFloat(IdBaza, q.pierwszy * LP + p * q.ile); b.SetBuffer(IdWid, wid); b.SetBuffer(IdSzt, bSzt); var zw = Zwarta(z.siatka, p); l.Add(new Rys { rodzaj = i, poziom = p, sub = s, klucz = l.Count, siatka = zw, pelna = z.siatka, mat = mk, mpb = b }); kk.Add((uint)(i * LP + p)); da.Add(new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = zw.GetIndexCount(s), instanceCount = 0, startIndex = zw.GetIndexStart(s), baseVertexIndex = zw.GetBaseVertex(s), startInstance = 0 });
                }
            }
        }
        kl = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Max(1, kk.Count), 4); kl.SetData(kk); (cien ? daneC : dane).Clear(); (cien ? daneC : dane).AddRange(da); ar = null;
    }
    // ruch najbliższych roślin dla wygładzania obrazu: osobna, krótka lista (dwa najdokładniejsze poziomy, do kilku metrów od kamery)
    public static bool Ruchy = true; public static bool Glebia1 = true; /* listek zasłonięty nie liczy światła */ public static float RuchBlisko = 31f; static readonly string[] nieruchome = { "s_skala", "s_klif", "kamie", "kamyk", "muszl", "koral", "skala_", "s_nadb", "gabka", "liscie" };
    void Ruch()
    {
        var sh = Shader.Find("Braxhorn/WyspaRoslinaRuch"); if (!sh || !sh.isSupported) return; int n = sztuki_.Length / 2, m = rodzaje_.Length; bWidM = new GraphicsBuffer(GraphicsBuffer.Target.Structured, n * LP, 4); bLiczM = new GraphicsBuffer(GraphicsBuffer.Target.Structured, m * LP, 4); var da = new List<GraphicsBuffer.IndirectDrawIndexedArgs>(); var kk = new List<uint>();
        foreach (var r in rys) { if (r.poziom > 1 || System.Array.Exists(nieruchome, x => rodzaje_[r.rodzaj].nazwa.StartsWith(x))) continue; var q = rodzaje_[r.rodzaj]; var z = q.poziomy[r.poziom]; var mk = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; mk.CopyPropertiesFromMaterial(z.mat[r.sub]); mk.shader = sh; ruchMat.Add(mk); var b = new MaterialPropertyBlock(); b.SetFloat(IdBaza, q.pierwszy * LP + r.poziom * q.ile); b.SetBuffer(IdWid, bWidM); b.SetBuffer(IdSzt, bSzt); rysM.Add(new Rys { rodzaj = r.rodzaj, poziom = r.poziom, sub = r.sub, klucz = rysM.Count, siatka = r.siatka, pelna = r.pelna, mat = mk, mpb = b }); kk.Add((uint)(r.rodzaj * LP + r.poziom)); da.Add(new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = r.siatka.GetIndexCount(r.sub), instanceCount = 0, startIndex = r.siatka.GetIndexStart(r.sub), baseVertexIndex = r.siatka.GetBaseVertex(r.sub), startInstance = 0 }); }
        if (rysM.Count == 0) return; bKlM = new GraphicsBuffer(GraphicsBuffer.Target.Structured, kk.Count, 4); bKlM.SetData(kk); daneM.AddRange(da);
    }
    readonly List<Material> ruchMat = new List<Material>(); readonly List<GraphicsBuffer.IndirectDrawIndexedArgs> daneM = new List<GraphicsBuffer.IndirectDrawIndexedArgs>(); GraphicsBuffer bPosM; bool ruchGotowy;
    public void RysujRuch(RasterCommandBuffer c) { if (!ruchGotowy) return; foreach (var r in rysM) if (jest[r.rodzaj * LP + r.poziom]) c.DrawMeshInstancedIndirect(Zwarte ? r.siatka : r.pelna, r.sub, r.mat, 0, bArgM, r.klucz * GraphicsBuffer.IndirectDrawIndexedArgs.size, r.mpb); }
    // kratki po 70 j.: procesor sprawdza tylko, czy dany rodzaj w ogóle jest w zasięgu, żeby nie zlecać pustych rysowań
    void Kratki()
    {
        kratki = new List<Kratka>[rodzaje_.Length]; for (int i = 0; i < kratki.Length; i++) { var q = rodzaje_[i]; var d = new Dictionary<Vector2Int, Kratka>(); for (int k = q.pierwszy; k < q.pierwszy + q.ile; k++) { var a = sztuki_[k * 2]; var c = new Vector2Int(Mathf.FloorToInt(a.x / 70f), Mathf.FloorToInt(a.z / 70f)); var b = new Bounds(new Vector3(a.x, a.y + q.srodek * a.w, a.z), Vector3.one * (2f * q.odl.w * a.w)); if (!d.TryGetValue(c, out var o)) d[c] = new Kratka { b = b }; else o.b.Encapsulate(b); } kratki[i] = new List<Kratka>(d.Values); }
    }
    readonly Vector4[] shOst = new Vector4[7]; int swiatloNr;      // te same siedem liczb wpisywane co klatkę do 570 zleceń zabierało procesorowi milisekundę
    void Otoczenie()
    {
        // niebo, horyzont i ziemia zamienione na harmoniki, żeby roślina miała to samo światło co reszta świata
        Color s = RenderSettings.ambientSkyColor.linear, e = RenderSettings.ambientEquatorColor.linear, g = RenderSettings.ambientGroundColor.linear; for (int i = 0; i < 3; i++) { float c1 = (s[i] - g[i]) * .5f, q = (s[i] + g[i]) * .5f - e[i]; sh[i] = new Vector4(0f, c1, 0f, e[i] + q * .5f); sh[3 + i] = new Vector4(0f, 0f, -q * .5f, 0f); sh[6][i] = -q * .5f; } sh[6].w = 1f; for (int i = 0; i < 7; i++) if ((sh[i] - shOst[i]).sqrMagnitude > 1e-7f) { for (int j = 0; j < 7; j++) shOst[j] = sh[j]; swiatloNr++; break; }
    }
    void LateUpdate()
    {
        var k = Camera.main; if (!k) return; Otoczenie(); var o = k.transform.position; Shader.SetGlobalVector(IdPoz, new Vector4(o.x, o.y, o.z, Glebia1 ? 1f : 0f)); { var gr = BraxChampionsGry.Gracz; var gl = gr ? gr.transform.position + Vector3.up * 1.9f : o; float dg = (gl - o).magnitude; Shader.SetGlobalVector(IdOko, new Vector4(gl.x, gl.y, gl.z, gr && gr.enabled && gr.view == k && dg > .6f && dg < 14f ? 1f : 0f)); } GeometryUtility.CalculateFrustumPlanes(k, pl); for (int i = 0; i < 6; i++) plv[i] = new Vector4(pl[i].normal.x, pl[i].normal.y, pl[i].normal.z, pl[i].distance); float mn = Mathf.Clamp(QualitySettings.lodBias, .6f, 1.6f), cien = Mathf.Min(zasiegCieni, QualitySettings.shadowDistance > 1f ? 260f : zasiegCieni); System.Array.Clear(jest, 0, jest.Length); System.Array.Clear(jestC, 0, jestC.Length);
        for (int i = 0; i < kratki.Length; i++) { var q = rodzaje_[i]; foreach (var c in kratki[i]) { float bl = Mathf.Sqrt(c.b.SqrDistance(o)), da = bl + c.b.size.magnitude, s0 = .62f * mn, s1 = 1.95f * mn; bool cz = q.koniec > q.odl.z; if (bl > (cz ? q.koniec : q.odl.z) * s1) continue; if (q.cien && bl < cien) { if (bl < CienDokladny * 1.55f + 45f) jestC[i * LP + 1] = true; if (da > CienDokladny) jestC[i * LP + 2] = true; if (cz && da > q.odl.z * s0) jestC[i * LP + 3] = true; } if (!GeometryUtility.TestPlanesAABB(pl, c.b)) continue; if (bl < q.odl.x * s1) jest[i * LP] = true; float pol = Pol(q); if (bl < (pol > 0f ? pol : q.odl.y) * s1 && da > q.odl.x * s0) jest[i * LP + 1] = true; if (pol > 0f && bl < q.odl.y * s1 && da > pol * s0) jest[i * LP + 4] = true; if (bl < q.odl.z * s1 && da > q.odl.y * s0) jest[i * LP + 2] = true; if (cz && da > q.odl.z * s0) jest[i * LP + 3] = true; } }
        if (Liczenie) { Policz(0, bWid, bLicz, bKl, bArg, rys.Count, o, mn, cien); Policz(1, bWidC, bLiczC, bKlC, bArgC, rysC.Count, o, mn, cien); ruchGotowy = Ruchy && rysM.Count > 0; if (ruchGotowy) Policz(2, bWidM, bLiczM, bKlM, bArgM, rysM.Count, o, mn, cien); }
        var caly = new Bounds(o, Vector3.one * 6000f); int a1 = 0, a2 = 0; foreach (var r in rys) if (Obraz && jest[r.rodzaj * LP + r.poziom]) { Rysuj(r, bArg, caly, ShadowCastingMode.Off); a1++; } var bC = new Bounds(o, Vector3.one * (cien * 2f)); /* dokładny cień bliskich roślin szedł do wszystkich czterech części mapy, także tych na 260 m */ foreach (var r in rysC) if (Cienie && jestC[r.rodzaj * LP + r.poziom]) { float rw = rodzaje_[r.rodzaj].odl.w * 1.4f; Rysuj(r, bArgC, r.poziom == 1 ? new Bounds(o, Vector3.one * (2f * ((CienDokladny * .4f + rw) * 1.55f + rw + 2f))) : bC, ShadowCastingMode.ShadowsOnly); a2++; } Rysowan = new Vector2Int(a1, a2);
    }
    // zasłanianie: piramidę głębi robi BraxWarstwaWody po narysowaniu klatki, tu idzie do wyboru roślin w następnej
    public const int GlebiaIle = 43680; public static bool Zaslanianie = true; public GraphicsBuffer Glebia { get; private set; } public ComputeShader Licznik => cs; Matrix4x4 stWidok; Vector4 stRzut; Vector3 stOko; int stKlatka = -9; bool zasl; Light slonce;
    public void PoKlatce(Camera k, Matrix4x4 widok, Matrix4x4 rzut) { stWidok = widok; stRzut = new Vector4(rzut.m00, rzut.m11, 0f, 0f); stOko = k.transform.position; stKlatka = Time.frameCount; }
    /// <summary>dla pilota: siatka głębi do obrazka</summary>
    public float[] CzytajGlebie() { if (Glebia == null) return null; var t = new float[GlebiaIle]; Glebia.GetData(t); return t; }
    void Policz(int tryb, GraphicsBuffer wid, GraphicsBuffer lic, GraphicsBuffer kl, GraphicsBuffer ar, int ile, Vector3 o, float mn, float bl)
    {
        int n = sztuki_.Length / 2, m = rodzaje_.Length; cs.SetInt("_Ile", n); cs.SetInt("_IleRoz", m); cs.SetInt("_IleKluczy", ile); bool cien = tryb == 1; cs.SetInt("_Cien", tryb); cs.SetFloat("_Mnoz", mn); cs.SetFloat("_Blisko", tryb == 2 ? RuchBlisko : bl); cs.SetFloat("_CienDokladny", CienDokladny); cs.SetFloat("_CienKrotnosc", CienKrotnosc); cs.SetVector("_Oko", o); cs.SetVectorArray("_Plaszcz", plv);
        if (Glebia == null) Glebia = new GraphicsBuffer(GraphicsBuffer.Target.Structured, GlebiaIle, 4); if (tryb == 0) zasl = Zaslanianie && Time.frameCount - stKlatka <= 1 && (o - stOko).sqrMagnitude < 6f; cs.SetInt("_Zasl", !cien && zasl ? 1 : 0); cs.SetBuffer(kLicz, "_Glebia", Glebia); cs.SetMatrix("_StWidok", stWidok); cs.SetVector("_StRzut", stRzut);
        if (cien) { if (!slonce || !slonce.isActiveAndEnabled) { slonce = RenderSettings.sun; if (!slonce) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional && (!slonce || l.intensity > slonce.intensity)) slonce = l; } var sd = slonce ? slonce.transform.forward : Vector3.down; cs.SetVector("_Slonce", new Vector4(sd.x, sd.y, sd.z, 2.6f / Mathf.Max(.12f, -sd.y))); }
        cs.SetBuffer(kZer, "_Licznik", lic); cs.Dispatch(kZer, (m * LP + 63) / 64, 1, 1); cs.SetBuffer(kLicz, "_Sztuki", bSzt); cs.SetBuffer(kLicz, "_Rodzaje", bRodz); cs.SetBuffer(kLicz, "_Widac", wid); cs.SetBuffer(kLicz, "_Licznik", lic); cs.Dispatch(kLicz, (n + 63) / 64, 1, 1); cs.SetBuffer(kRoz, "_Licznik", lic); cs.SetBuffer(kRoz, "_Klucze", kl); var cel = droga == 3 ? tryb == 2 ? bPosM : cien ? bPosC : bPos : ar; cs.SetBuffer(kRoz, droga == 0 ? "_ArgsT" : droga == 2 ? "_Args" : "_ArgsS", cel); cs.Dispatch(kRoz, (ile + 63) / 64, 1, 1); if (droga == 3) Graphics.CopyBuffer(cel, ar);
    }
    void Rysuj(Rys r, GraphicsBuffer ar, Bounds b, ShadowCastingMode c)
    {
        if (r.swiatlo != swiatloNr) { r.swiatlo = swiatloNr; for (int i = 0; i < 7; i++) r.mpb.SetVector(IdSH[i], sh[i]); } var p = new RenderParams(r.mat) { worldBounds = b, matProps = r.mpb, shadowCastingMode = c, receiveShadows = true, layer = gameObject.layer, lightProbeUsage = LightProbeUsage.CustomProvided }; Graphics.RenderMeshIndirect(p, Zwarte ? r.siatka : r.pelna, ar, 1, r.klucz);
    }
    void OnDisable()
    {
        if (Jest == this) Jest = null; foreach (var b in new[] { bSzt, bRodz, bWid, bWidC, bLicz, bLiczC, bKl, bKlC, bArg, bArgC, bPos, bPosC, Glebia, bWidM, bLiczM, bKlM, bArgM, bPosM }) b?.Release(); bSzt = null; Glebia = null; stKlatka = -9; foreach (var m in kopie.Values) if (m) Destroy(m); kopie.Clear(); foreach (var q in zwarte) if (q.Value && q.Value != q.Key) Destroy(q.Value); zwarte.Clear(); zwPrzed = zwPo = 0; zwPominiete = 0; rys.Clear(); rysC.Clear(); rysM.Clear(); daneM.Clear(); foreach (var m in ruchMat) if (m) Destroy(m); ruchMat.Clear(); ruchGotowy = false; if (teren) { teren.treeDistance = staryZasieg; teren.detailObjectDistance = staraTrawa; }
    }
}
#endif

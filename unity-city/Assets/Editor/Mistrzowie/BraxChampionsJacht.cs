using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// MIASTO MISTRZÓW 5.12 — the yachts one walks on (owner after APK 88: "te jachty jak wskakuję na dolny pokład kolizji nie ma",
// "drabinka zrobiona na drugi pokład gdzie jest ster i ustawić prawidłowo kamerę jak Brax steruje jachtem", "zrób jachty sam
// porządnie, drabinka albo schody zrób na górę, rób tak, żeby to było jak powinno być").
// The owner's yacht.glb (Sketchfab "Yacht", Sergei, CC BY 4.0) is one 8 534-triangle shell: swim platform 0.99 m over her
// waterline with real steps up to the main aft deck (2.23), an upper aft deck (4.83) over it, the flybridge (6.92) over
// that under a hardtop (9.8). It has NO stairs between the main deck and the upper decks (its two stair "wedges" at the
// main deck's sides stop 0.6 m under the closed upper deck: a 70-degree face at their foot), no helm and no console - the
// old seat was on the curved visor OUTSIDE the flybridge's screen (the camera was out there too). Here, once per build
// (the shell is shared by the 15 yachts; measured on the GLB first - another model: a warning and only her colliders):
//  - the shell's copy (jacht_poklady.asset) with stair wells cut exactly in the upper deck (both sides, over the model's
//    own wells) and in the flybridge (its middle, aft), the two wedges taken out; it is her mesh and her MeshCollider -
//    every deck, step, wall and rail of the model is solid (a kinematic body: she moves with the helm);
//  - real stairs (teak treads with a nosing, white risers and stringers, steel handrails, a 38-40 degree ramp collider
//    under the treads, 11 risers of 23.6 cm / 9 of 23.3 cm - under the player's 27.8 cm step): main deck -> upper deck at
//    both sides, upper deck -> flybridge in its middle; white trims round the cut wells, steel railings (1 m, colliding)
//    round them on the deck above, open only where the stair arrives;
//  - the helm on the flybridge's front behind its screen: a white console with a graphite dash and two screens, a steel
//    and leather wheel on its column that turns with the helm, the hands on its rim at 10 and 2; a helm chair (white
//    leather, steel pedestal and footrest) - Brax's hips on its cushion, in his own Driving clip (BraxVessel.ZaSterem);
//  - a teak gangway from her swim platform to the main pontoon 1 m behind her stern (out at her berth, in under way).
// All in the boat's frame (x across, symmetric; z from her middle, bow +z; y over her waterline), metres x K.
public static class BraxChampionsJacht
{
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static float K => BraxClaudeOsiedle.K;
    // her decks (m over the waterline), measured on yacht.glb (test_jacht_poklady_20261205 reads the GLB itself)
    public const float Platforma = .989f, Glowny = 2.233f, Gorny = 4.825f, GornySpod = 4.637f, Fly = 6.921f, FlySpod = 6.85f;
    // the model's own stair wells at the main deck's sides (both): their wedge goes, the stair A comes, the well is cut above
    public const float StudniaX0 = 2.33f, StudniaX1 = 3.09f, KlinZ0 = -14.503f, KlinZ1 = -12.603f;
    public const float SchodyAZ0 = -15.003f, SchodyABieg = .285f; public const int SchodyAStopnie = 11;
    public static float SchodyAGora => SchodyAZ0 + SchodyABieg * (SchodyAStopnie - 1);
    public const float OtworAZ0 = -14.603f;
    // stair B in the middle of the upper aft deck, up into the flybridge
    public const float SchodyBX = .43f, SchodyBZ0 = -13.853f, SchodyBBieg = .30f; public const int SchodyBStopnie = 9;
    public static float SchodyBGora => SchodyBZ0 + SchodyBBieg * (SchodyBStopnie - 1);
    public const float OtworBX = .48f, OtworBZ0 = -14.003f;
    // the helm at the flybridge's front (its floor ends at z 2.25 against the curved screen; the hardtop's edge at z .25)
    public const float KonsolaZ0 = 1.547f, KonsolaZ1 = 2.197f, KonsolaPol = .75f, KoloY = 7.80f, KoloZ = 1.447f, KoloR = .28f, KoloPochyl = 22f;
    public const float FotelZ = .827f, Poduszka = .63f;
    public static float BiodraY => Fly + Poduszka + .11f;                 // the hip joints 11 cm over the cushion
    // the gangway: from her swim platform's aft edge 1.7 m aft (the main pontoon lies 1 m behind her stern)
    public const float TrapZ0 = -20.05f, TrapZ1 = -21.75f, TrapPol = .40f;
    public static int Uzbrojone;
    static Mesh ciety, cietyZ;
    static Material teak, biel, stal, grafit, skora, ekran;

    struct Wz { public Vector3 p, n, j; public Vector2 uv; public Vector4 t; }
    static Wz Lerp(Wz a, Wz b, float s) => new Wz { p = Vector3.Lerp(a.p, b.p, s), n = Vector3.Lerp(a.n, b.n, s), j = Vector3.Lerp(a.j, b.j, s), uv = Vector2.Lerp(a.uv, b.uv, s), t = Vector4.Lerp(a.t, b.t, s) };

    // a convex polygon cut to where f >= 0 (Sutherland-Hodgman)
    static List<Wz> Tnij(List<Wz> poly, Func<Vector3, float> f)
    {
        var o = new List<Wz>();
        for (int i = 0; i < poly.Count; i++)
        {
            Wz a = poly[i], b = poly[(i + 1) % poly.Count];
            float fa = f(a.j), fb = f(b.j);
            if (fa >= 0f) o.Add(a);
            if ((fa >= 0f) != (fb >= 0f)) o.Add(Lerp(a, b, fa / (fa - fb)));
        }
        return o;
    }

    // a cut: the slab's faces (all three corners in [y0, y1]) inside the rectangle go, the ones over its edge are clipped
    sealed class Otwor { public float x0, x1, z0, z1, y0, y1; }

    static Mesh Ciety(Mesh src, Matrix4x4 doJ, List<Otwor> otwory, out int usuniete, out int przyciete)
    {
        usuniete = przyciete = 0;
        var v = src.vertices; var n = src.normals; var uv = src.uv; var tg = src.tangents;
        if (v.Length == 0) return null;
        bool hn = n.Length == v.Length, huv = uv.Length == v.Length, ht = tg.Length == v.Length;
        Wz W(int i) => new Wz { p = v[i], n = hn ? n[i] : Vector3.up, uv = huv ? uv[i] : Vector2.zero, t = ht ? tg[i] : Vector4.zero, j = doJ.MultiplyPoint3x4(v[i]) };
        var pos = new List<Vector3>(v.Length); var nrm = new List<Vector3>(v.Length); var uvs = new List<Vector2>(v.Length); var tan = new List<Vector4>(v.Length);
        for (int i = 0; i < v.Length; i++) { var w = W(i); pos.Add(w.p); nrm.Add(w.n); uvs.Add(w.uv); tan.Add(w.t); }
        int Dodaj(Wz w) { pos.Add(w.p); nrm.Add(w.n.sqrMagnitude > 1e-8f ? w.n.normalized : Vector3.up); uvs.Add(w.uv); tan.Add(w.t); return pos.Count - 1; }
        var sub = new List<int>[src.subMeshCount];
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var t = src.GetTriangles(s); var o = new List<int>(t.Length);
            for (int k = 0; k + 2 < t.Length; k += 3)
            {
                Wz a = W(t[k]), b = W(t[k + 1]), c = W(t[k + 2]);
                // the model's two stair wedges (between their side walls, which stay)
                var cen = (a.j + b.j + c.j) / 3f; var fn = Vector3.Cross(b.j - a.j, c.j - a.j);
                float ax = Mathf.Abs(cen.x);
                if (ax > StudniaX0 - .03f && ax < StudniaX1 + .03f && cen.z > KlinZ0 && cen.z < KlinZ1 && cen.y > Glowny + .02f && cen.y < GornySpod - .02f &&
                    fn.sqrMagnitude > 1e-12f && Mathf.Abs(fn.normalized.x) < .7f) { usuniete++; continue; }
                Otwor hit = null;
                foreach (var q in otwory)
                {
                    if (a.j.y < q.y0 || a.j.y > q.y1 || b.j.y < q.y0 || b.j.y > q.y1 || c.j.y < q.y0 || c.j.y > q.y1) continue;
                    float mx0 = Mathf.Min(a.j.x, Mathf.Min(b.j.x, c.j.x)), mx1 = Mathf.Max(a.j.x, Mathf.Max(b.j.x, c.j.x));
                    float mz0 = Mathf.Min(a.j.z, Mathf.Min(b.j.z, c.j.z)), mz1 = Mathf.Max(a.j.z, Mathf.Max(b.j.z, c.j.z));
                    if (mx1 <= q.x0 || mx0 >= q.x1 || mz1 <= q.z0 || mz0 >= q.z1) continue;
                    hit = q; break;
                }
                if (hit == null) { o.Add(t[k]); o.Add(t[k + 1]); o.Add(t[k + 2]); continue; }
                przyciete++;
                var tri = new List<Wz> { a, b, c }; var q2 = hit;
                // what is outside the rectangle: four convex parts (left, right, and between them in front and behind)
                var czesci = new[]
                {
                    Tnij(tri, j => q2.x0 - j.x),
                    Tnij(tri, j => j.x - q2.x1),
                    Tnij(Tnij(Tnij(tri, j => j.x - q2.x0), j => q2.x1 - j.x), j => q2.z0 - j.z),
                    Tnij(Tnij(Tnij(tri, j => j.x - q2.x0), j => q2.x1 - j.x), j => j.z - q2.z1),
                };
                foreach (var pg in czesci)
                {
                    if (pg.Count < 3) continue;
                    int i0 = Dodaj(pg[0]);
                    for (int i = 1; i + 1 < pg.Count; i++) { o.Add(i0); o.Add(Dodaj(pg[i])); o.Add(Dodaj(pg[i + 1])); }
                }
            }
            sub[s] = o;
        }
        var m = new Mesh { name = src.name + " | pokłady: studnie schodów", indexFormat = IndexFormat.UInt32 };
        m.SetVertices(pos); if (hn) m.SetNormals(nrm); if (huv) m.SetUVs(0, uvs); if (ht) m.SetTangents(tan);
        m.subMeshCount = src.subMeshCount;
        for (int s = 0; s < sub.Length; s++) m.SetTriangles(sub[s], s);
        m.RecalculateBounds();
        return m;
    }

    static void Materialy()
    {
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        if (!teak) teak = BraxChampionsFoundation.SourceMaterial("jacht_schody_teak", "teak_veneer", 1.2f, Color.white);
        biel = BraxChampionsHarbour.PedestalWhite; stal = BraxChampionsHarbour.Steel; grafit = BraxChampionsHarbour.Graphite;
        if (!skora) skora = BraxChampionsHarbour.Surface("jacht_fotel_skora_biala", new Color(.93f, .91f, .88f), .45f, 0f);
        if (!ekran) ekran = BraxChampionsHarbour.Surface("jacht_konsola_ekran", new Color(.02f, .03f, .05f), .12f, 0f, new Color(.05f, .13f, .22f));
    }

    static Transform Kolizja(Transform kol, string nazwa, Vector3 srodekJ, Vector3 rozmiarJ, Quaternion obrot)
    {
        var g = new GameObject(nazwa).transform; g.SetParent(kol, false);
        g.localPosition = srodekJ * K; g.localRotation = obrot;
        g.gameObject.AddComponent<BoxCollider>().size = rozmiarJ * K;
        return g;
    }

    // a stair climbing along +z: n risers from y0 (the floor at z0 - bieg) to y1 (the deck it arrives on, at its last riser),
    // between x0 and x1 - teak treads with a 3 cm nosing, white risers, white stringers both sides, steel handrails
    static void Schody(BraxChampionsMeshBatch m, Transform kol, string nazwa, float x0, float x1, float y0, float y1, float z0, float bieg, int n)
    {
        float rise = (y1 - y0) / n, zTop = z0 + bieg * (n - 1);
        for (int k = 0; k < n; k++)
        {
            float y = y0 + rise * (k + 1), z = z0 + bieg * k;
            m.BoxMinMax(biel, x0 + .01f, x1 - .01f, y - rise, y - .03f, z - .015f, z + .005f);                        // riser
            if (k < n - 1) m.BoxMinMax(teak, x0, x1, y - .035f, y, z - .03f, z + bieg - .002f);                         // tread
        }
        // the pitch line (the treads' nosings) from the floor one run before the first riser to the deck at the last
        var a = new Vector3(0, y0, z0 - bieg); var b = new Vector3(0, y1, zTop);
        var d = (b - a); float len = d.magnitude; var dir = d / len; var rot = Quaternion.LookRotation(dir, Vector3.up);
        var perp = rot * Vector3.up;
        foreach (float x in new[] { x0 - .018f, x1 + .018f })
        {
            // the stringer: a white board 30 cm deep under the pitch line, 3 cm thick
            var c = (a + b) * .5f + new Vector3(x, 0, 0) - perp * .10f;
            m.Box(biel, c, new Vector3(.03f, .30f, len + .10f), rot);
            // the handrail 0.9 m over the pitch line, on a post at each end
            float hx = x < (x0 + x1) * .5f ? x - .02f : x + .02f;
            var ra = a + new Vector3(hx, .9f, bieg * .5f); var rb = b + new Vector3(hx, .9f, -bieg * .3f);
            m.Tube(stal, ra, rb, .022f, 10);
            m.Tube(stal, new Vector3(hx, ra.y - .9f, ra.z), ra, .018f, 8);
            m.Tube(stal, new Vector3(hx, rb.y - .9f, rb.z), rb, .018f, 8);
        }
        // the ramp the player walks (under the treads' nosings, 38-40 degrees: under the controller's 48)
        Kolizja(kol, nazwa + " | schody (kolizja)", (a + b) * .5f + new Vector3((x0 + x1) * .5f, 0, 0) - perp * .05f, new Vector3(x1 - x0, .10f, len), rot);
    }

    // a white trim round a cut well (inside it, from the slab's underside to 3 mm over its top) and a 1 m steel railing on
    // the deck round it - except along its arrival edge (the stair's top, at z1)
    static void Studnia(BraxChampionsMeshBatch m, Transform kol, string nazwa, float x0, float x1, float z0, float z1, float spod, float gora)
    {
        m.BoxMinMax(biel, x0, x0 + .02f, spod - .01f, gora + .003f, z0, z1);
        m.BoxMinMax(biel, x1 - .02f, x1, spod - .01f, gora + .003f, z0, z1);
        m.BoxMinMax(biel, x0 + .02f, x1 - .02f, spod - .01f, gora + .003f, z0, z0 + .02f);
        float y = gora;
        void Reling(Vector3 p0, Vector3 p1)
        {
            float l = Vector3.Distance(p0, p1); int slupki = Mathf.Max(1, Mathf.CeilToInt(l / .8f));
            for (int i = 0; i <= slupki; i++) { var p = Vector3.Lerp(p0, p1, (float)i / slupki); m.Tube(stal, p, p + Vector3.up * 1f, .02f, 8); }
            m.Tube(stal, p0 + Vector3.up * 1f, p1 + Vector3.up * 1f, .024f, 10);
            m.Tube(stal, p0 + Vector3.up * .5f, p1 + Vector3.up * .5f, .014f, 8);
            var c = (p0 + p1) * .5f + Vector3.up * .5f; var dd = p1 - p0;
            Kolizja(kol, nazwa + " | reling (kolizja)", c, new Vector3(.06f, 1f, dd.magnitude), Quaternion.LookRotation(dd.normalized, Vector3.up));
        }
        Reling(new Vector3(x0 - .03f, y, z1 - .05f), new Vector3(x0 - .03f, y, z0 - .03f));
        Reling(new Vector3(x0 - .03f, y, z0 - .03f), new Vector3(x1 + .03f, y, z0 - .03f));
        Reling(new Vector3(x1 + .03f, y, z0 - .03f), new Vector3(x1 + .03f, y, z1 - .05f));
    }

    static void Konsola(BraxChampionsMeshBatch m, Transform kol)
    {
        float y0 = Fly;
        m.RoundedBoxMinMax(biel, -KonsolaPol, KonsolaPol, y0, y0 + .90f, KonsolaZ0, KonsolaZ1, .04f);
        m.Box(grafit, new Vector3(0, y0 + .93f, (KonsolaZ0 + KonsolaZ1) * .5f), new Vector3(KonsolaPol * 2f + .02f, .06f, KonsolaZ1 - KonsolaZ0 + .02f));
        foreach (float sx in new[] { -.36f, .36f })
        {
            var c = new Vector3(sx, y0 + 1.10f, KonsolaZ0 + .30f); var r = Quaternion.Euler(-28f, 0, 0);
            m.Box(grafit, c + r * new Vector3(0, 0, .012f), new Vector3(.52f, .32f, .02f), r);              // bezel
            m.Box(ekran, c, new Vector3(.48f, .28f, .01f), r);                                               // screen
        }
        for (int i = 0; i < 2; i++) m.Tube(stal, new Vector3(.52f + i * .07f, y0 + .96f, KonsolaZ0 + .22f), new Vector3(.52f + i * .07f, y0 + 1.10f, KonsolaZ0 + .16f), .012f, 8);   // throttles
        m.Tube(stal, new Vector3(0, KoloY, KoloZ + .02f), new Vector3(0, y0 + .80f, KonsolaZ0 + .02f), .028f, 10);                                // the wheel's column
        Kolizja(kol, "JACHT | konsola sternika (kolizja)", new Vector3(0, y0 + .5f, (KonsolaZ0 + KonsolaZ1) * .5f), new Vector3(KonsolaPol * 2f, 1f, KonsolaZ1 - KonsolaZ0), Quaternion.identity);
    }

    static void Fotel(BraxChampionsMeshBatch m, Transform kol)
    {
        float y0 = Fly, z = FotelZ;
        m.Cylinder(stal, new Vector3(0, y0, z - .03f), .22f, .02f, 20);                                     // base
        m.Cylinder(stal, new Vector3(0, y0 + .02f, z - .03f), .055f, Poduszka - .12f, 14);                  // pedestal
        for (int i = 0; i < 10; i++)
        {   // the footrest ring, 30 cm over the floor
            float a0 = i * Mathf.PI * 2f / 10f, a1 = (i + 1) * Mathf.PI * 2f / 10f;
            m.Tube(stal, new Vector3(Mathf.Sin(a0) * .21f, y0 + .30f, z - .03f + Mathf.Cos(a0) * .21f), new Vector3(Mathf.Sin(a1) * .21f, y0 + .30f, z - .03f + Mathf.Cos(a1) * .21f), .013f, 6);
        }
        m.Tube(stal, new Vector3(0, y0 + .30f, z - .03f), new Vector3(0, y0 + .30f, z + .18f), .012f, 6);
        m.RoundedBox(skora, new Vector3(0, y0 + Poduszka - .05f, z), new Vector3(.56f, .10f, .50f), .04f);                               // cushion
        m.RoundedBox(skora, new Vector3(0, y0 + Poduszka + .30f, z - .29f), new Vector3(.56f, .55f, .09f), .04f, Quaternion.Euler(-12f, 0, 0));  // back
        foreach (float sx in new[] { -.31f, .31f }) m.RoundedBox(skora, new Vector3(sx, y0 + Poduszka + .16f, z - .06f), new Vector3(.07f, .06f, .38f), .02f);
        // the pedestal only: the camera behind his head passes over it
        Kolizja(kol, "JACHT | fotel sternika (kolizja)", new Vector3(0, y0 + Poduszka * .5f, z - .03f), new Vector3(.25f, Poduszka, .25f), Quaternion.identity);
    }

    static Transform Kolo(Transform root, out Transform lewa, out Transform prawa)
    {
        // its frame: forward toward the bow (away from the helmsman), the top tipped 22 degrees forward
        var kolo = new GameObject("JACHT | koło sterowe (kręci się ze sterem)").transform; kolo.SetParent(root, false);
        kolo.localPosition = new Vector3(0, KoloY, KoloZ) * K;
        kolo.localRotation = Quaternion.LookRotation(new Vector3(0, -Mathf.Sin(KoloPochyl * Mathf.Deg2Rad), Mathf.Cos(KoloPochyl * Mathf.Deg2Rad)), Vector3.up);
        var m = new BraxChampionsMeshBatch();
        for (int i = 0; i < 28; i++)
        {
            float a0 = i * Mathf.PI * 2f / 28f, a1 = (i + 1) * Mathf.PI * 2f / 28f;
            m.Tube(skora, new Vector3(Mathf.Cos(a0) * KoloR, Mathf.Sin(a0) * KoloR, 0), new Vector3(Mathf.Cos(a1) * KoloR, Mathf.Sin(a1) * KoloR, 0), .021f, 8);
        }
        foreach (float a in new[] { 90f, 210f, 330f }) m.Tube(stal, Vector3.zero, new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0) * (KoloR - .015f), .012f, 8);
        m.Cylinder(stal, new Vector3(0, 0, -.03f), .05f, .06f, 16, Quaternion.Euler(90f, 0, 0), true, true);
        m.Build(kolo, "koło", Out + "/Meshes/Harbour", false);
        // the hands on the rim at 10 and 2, the wrists 7 cm toward the helmsman (the palm closes round the rim)
        Transform Chwyt(string nazwa, float s)
        {
            var g = new GameObject(nazwa).transform; g.SetParent(kolo, false);
            g.localPosition = new Vector3(s * KoloR * .866f, KoloR * .5f, -.07f) * K; return g;
        }
        lewa = Chwyt("JACHT: lewa dłoń na kole", -1f); prawa = Chwyt("JACHT: prawa dłoń na kole", 1f);
        return kolo;
    }

    static GameObject Trap(Transform root)
    {
        var g = new GameObject("JACHT | trap z platformy rufowej (przy kei)"); g.transform.SetParent(root, false);
        var m = new BraxChampionsMeshBatch();
        float yA = Platforma + .03f, yB = Platforma - .05f;
        var a = new Vector3(0, yA, TrapZ0); var b = new Vector3(0, yB, TrapZ1); var d = b - a; var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
        m.Box(teak, (a + b) * .5f - rot * Vector3.up * .025f, new Vector3(TrapPol * 2f, .05f, d.magnitude), rot);
        foreach (float sx in new[] { -TrapPol, TrapPol })
        {
            var ra = a + new Vector3(sx, .85f, 0); var rb = b + new Vector3(sx, .85f, 0);
            m.Tube(stal, ra, rb, .016f, 8);
            m.Tube(stal, a + new Vector3(sx, 0, 0), ra, .014f, 6); m.Tube(stal, b + new Vector3(sx, 0, 0), rb, .014f, 6);
            m.Tube(stal, Vector3.Lerp(a, b, .5f) + new Vector3(sx, 0, 0), Vector3.Lerp(ra, rb, .5f), .012f, 6);
        }
        m.Build(g.transform, "trap", Out + "/Meshes/Harbour", false);
        Kolizja(g.transform, "trap (kolizja)", (a + b) * .5f - rot * Vector3.up * .05f, new Vector3(TrapPol * 2f, .10f, d.magnitude), rot);
        return g;
    }

    /// <summary>The yacht's decks, stairs, helm and gangway (once per build the shell is cut). False: the model is not the
    /// measured one - she keeps her old helm, gets only her colliders.</summary>
    public static bool Uzbroj(GameObject model, Transform root, BraxVessel vessel)
    {
        var mf = model.GetComponentsInChildren<MeshFilter>(true).Where(x => x.sharedMesh).OrderByDescending(x => x.sharedMesh.vertexCount).FirstOrDefault();
        if (!mf) { BraxBuildQuality.Warn("DO POPRAWKI JACHT " + root.name + ": no mesh in the model"); return false; }
        var rb = root.GetComponent<Rigidbody>(); if (!rb) rb = root.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        // the boat's frame / K from the mesh's own (she may already lie turned to her berth)
        var doJ = Matrix4x4.Scale(Vector3.one / K) * root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        var src = mf.sharedMesh;
        // measured first: the swim platform, the main, upper and flybridge decks where the work goes
        var tmp = mf.gameObject.AddComponent<MeshCollider>(); tmp.sharedMesh = src; Physics.SyncTransforms();
        float Poklad(float x, float z, float spodziewany)
        {
            var o = root.TransformPoint(new Vector3(x, 30f, z) * K);
            float best = float.NaN;
            foreach (var h in Physics.RaycastAll(o, -root.up, 60f * K, ~0, QueryTriggerInteraction.Collide))
            {
                if (h.collider != tmp) continue;
                float y = root.InverseTransformPoint(h.point).y / K;
                if (float.IsNaN(best) || Mathf.Abs(y - spodziewany) < Mathf.Abs(best - spodziewany)) best = y;
            }
            return best;
        }
        var pomiary = new[] { (0f, -19.8f, Platforma), (2.0f, -15.25f, Glowny), (-2.0f, -15.25f, Glowny), (2.0f, -11.0f, Gorny), (0f, -7.0f, Fly), (0f, 1.25f, Fly) };
        var zle = new List<string>();
        foreach (var (x, z, y) in pomiary) { float zm = Poklad(x, z, y); if (float.IsNaN(zm) || Mathf.Abs(zm - y) > .06f) zle.Add("(" + x + "," + z + ") " + y + "->" + zm); }
        UnityEngine.Object.DestroyImmediate(tmp);
        if (zle.Count > 0)
        {
            BraxBuildQuality.Warn("DO POPRAWKI JACHT " + root.name + ": the model is not the measured yacht.glb (" + string.Join("; ", zle) + ") - colliders only, no stairs or helm");
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh = src;
            return false;
        }
        // the shell with its stair wells (once: the 15 yachts share it)
        if (!ciety || cietyZ != src)
        {
            var otwory = new List<Otwor>
            {
                new Otwor { x0 = -StudniaX1, x1 = -StudniaX0, z0 = OtworAZ0, z1 = SchodyAGora, y0 = GornySpod - .05f, y1 = Gorny + .04f },
                new Otwor { x0 = StudniaX0, x1 = StudniaX1, z0 = OtworAZ0, z1 = SchodyAGora, y0 = GornySpod - .05f, y1 = Gorny + .04f },
                new Otwor { x0 = -OtworBX, x1 = OtworBX, z0 = OtworBZ0, z1 = SchodyBGora, y0 = FlySpod - .05f, y1 = Fly + .03f },
            };
            ciety = Ciety(src, doJ, otwory, out int usuniete, out int przyciete);
            if (!ciety) { BraxBuildQuality.Warn("DO POPRAWKI JACHT: the shell's mesh is unreadable - colliders only"); mf.gameObject.AddComponent<MeshCollider>().sharedMesh = src; return false; }
            BraxChampionsMeshBatch.Folder(Out + "/Meshes/Harbour");
            string path = Out + "/Meshes/Harbour/jacht_poklady.asset";
            AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(ciety, path);
            cietyZ = src;
            Debug.Log("MISTRZOWIE_JACHT_KADLUB " + src.name + " triangles " + src.triangles.Length / 3 + " -> " + ciety.triangles.Length / 3 + " wedgesOut=" + usuniete + " clipped=" + przyciete);
        }
        mf.sharedMesh = ciety;
        mf.gameObject.AddComponent<MeshCollider>().sharedMesh = ciety;
        Materialy();
        // the stairs, the wells' trims and railings, the helm, the gangway
        var kol = new GameObject("JACHT | kolizje schodów, relingów i steru").transform; kol.SetParent(root, false);
        var m = new BraxChampionsMeshBatch();
        foreach (float s in new[] { -1f, 1f })
        {
            float xa = s < 0 ? -StudniaX1 + .05f : StudniaX0 + .05f, xb = s < 0 ? -StudniaX0 - .05f : StudniaX1 - .05f;
            Schody(m, kol, "JACHT | schody pokład główny - górny " + (s < 0 ? "lewe" : "prawe"), xa, xb, Glowny, Gorny, SchodyAZ0, SchodyABieg, SchodyAStopnie);
            Studnia(m, kol, "JACHT | studnia schodów " + (s < 0 ? "lewa" : "prawa"), s < 0 ? -StudniaX1 : StudniaX0, s < 0 ? -StudniaX0 : StudniaX1, OtworAZ0, SchodyAGora, GornySpod, Gorny);
        }
        Schody(m, kol, "JACHT | schody pokład górny - flybridge", -SchodyBX, SchodyBX, Gorny, Fly, SchodyBZ0, SchodyBBieg, SchodyBStopnie);
        Studnia(m, kol, "JACHT | studnia schodów flybridge", -OtworBX, OtworBX, OtworBZ0, SchodyBGora, FlySpod, Fly);
        Konsola(m, kol);
        Fotel(m, kol);
        m.Build(root, "JACHT | schody, relingi studni, stanowisko sternika", Out + "/Meshes/Harbour", false);
        var koloT = Kolo(root, out var lewa, out var prawa);
        var trap = Trap(root);
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("JACHT", StringComparison.Ordinal) || r.transform.IsChildOf(koloT) || r.transform.IsChildOf(trap.transform)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; }
        // the helm: his hips on the cushion, his hands on the rim; STERUJ behind the chair, he stands up beside it
        vessel.pokladChodzony = true; vessel.hipsSeat = true;
        vessel.seat = new Vector3(0, BiodraY, FotelZ + .03f) * K;
        vessel.wejscie = new Vector3(0, Fly, FotelZ - .70f) * K;
        vessel.wyjscie = new Vector3(.80f, Fly + .02f, FotelZ) * K;
        vessel.kolo = koloT; vessel.leftGrip = lewa; vessel.rightGrip = prawa; vessel.trap = trap; vessel.kolysanie = .12f;
        Uzbrojone++;
        return true;
    }
}

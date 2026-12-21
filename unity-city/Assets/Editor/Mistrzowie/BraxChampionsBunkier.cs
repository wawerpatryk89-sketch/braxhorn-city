using System;
using System.Collections.Generic;
using UnityEngine;
using T = BraxChampionsTorKladow;
using W = BraxWnetrzaKit;

/// <summary>
/// THE CLASSICS' BUNKER under the quad track's hill (owner 24.11.2026 23:09-23:13: "Musimy zrobić jakąś miejscówę dla tych
/// klasyków. Tak bardziej trochę ukrytą ... Albo w podziemiu"; his pick "Bunkier w górce przy torze", "ładny, oświetlony pod
/// ziemią, z wjazdem", the entrance "A: ukryty od lasu"). Hidden from the track and the paddock:
///   - a forest road (asphalt, 7 m) from the paddock's west edge (x -160) along z 958 to the site's west fence, south inside it
///     (x -499, 5 m from the fence, 12 m from the woods' trail) and down into a cut in the hill's west flank;
///   - the cut: a concrete floor between concrete retaining walls that grow with the hill (their tops under the forest's
///     floor), ending at the portal's headwall, where the hill stands over 6 m above the floor;
///   - a tunnel (6 x 4.5 m) east under the hill into the hall: 52 x 30 m, 6 m high, its roof 1.5 m+ under the ground (the
///     woods' trail rides over it), lit (LED strips along its ceiling, lamps), steel beams across its span, the bays painted;
///   - the owner's classics in two rows facing the aisle (BraxChampionsKlasyki: the cars and trucks driveable out through the
///     tunnel, the motorcycles on their stands).
/// The track's ground (BraxChampionsTorKladow.Grunt) sinks under the cut's floor, the far land under it too; the forest keeps
/// off the road and the cut (BraxChampionsLasKladow.Wolne).
/// </summary>
public static class BraxChampionsBunkier
{
    static float K => BraxClaudeOsiedle.K;
    // the road's line (x, z): from the paddock's west edge (PX0 -160; it began at the freestyle zone, removed 30.11 15:38 -
    // owner "Go") west along z 958, 43 m clear of the track, south inside the west fence (x -504),
    // into the cut; the portal's x found on the hill (where it stands PortalNad over the floor)
    // The constant-radius corner leaves a full verge between the road and the fence.
    // Use the same centreline for asphalt, collider, paint, kerbs, shoulders and lamps.
    const float PromienZakretu = 29.5f;
    const float OsPrzyPlocie = T.X0 + T.FenceInset + 10f;
    static readonly Vector2 PoczatekWykopu = new Vector2(OsPrzyPlocie, 846f);
    static readonly Vector2[] Wezly = { new Vector2(OsPrzyPlocie, 958f - PromienZakretu),
        new Vector2(OsPrzyPlocie, 862f), PoczatekWykopu, new Vector2(-490f, 820f),
        new Vector2(-478f, 812.5f), new Vector2(-470f, 812f) };
    // The seven-metre approach narrows to the existing six-metre cutting and tunnel.
    // the cut: its floor 6 m, the terrain's cells out over 5.5 m each side (BraxChampionsTorKladow.Teren), its walls' caps
    // to 7.4 m (over the cells' halves: 1.25 x sqrt 2), the portal's headwall 6.6 m deep over the tunnel's mouth
    public const float DrogaPol = 3.5f, WykopPol = 3f, Sciana = 2.5f, Czapa = 7.4f, Tunel = 6f, TunelH = 4.5f, PortalNad = 6.6f, Glowica = 6.6f;
    // owner 30.11 01:05: "konkretne biuro … i konkretny bunkier na te auta" - the hall 14 m longer east: the cars to CarX1, then
    // the PRL office (north) and the workshop (south) with his models (BraxChampionsBunkierWnetrze)
    public const float HallX0 = -445f, HallX1 = -379f, HallZ0 = 797f, HallZ1 = 827f, HallH = 6f, Strop = .4f, OsZ = 812f, CarX1 = -395f;
    const float Krok = .5f;

    static List<Vector2> p; static List<float> s, y; static float sD, sF, podloga = float.NaN, portalX;
    static Dictionary<long, List<int>> siatka;
    public static float Podloga { get { Przygotuj(); return podloga; } }
    public static float PortalX { get { Przygotuj(); return portalX; } }

    static Vector2 CR(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - 3f * c + d - a) * t3);
    }
    static long Klucz(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

    /// <summary>The line sampled every 0.5 m (a Catmull-Rom spline through the knots, then straight east from the last into
    /// the hill to the portal), the floor's height and the road's along it.</summary>
    static void Przygotuj()
    {
        if (p != null) return;
        var w = new List<Vector2>(Wezly);
        p = new List<Vector2>(); s = new List<float>();
        float startLuku = OsPrzyPlocie + PromienZakretu;
        for (float x = T.PX0; x > startLuku; x -= Krok) p.Add(new Vector2(x, 958f));
        int luk = Mathf.CeilToInt(.5f * Mathf.PI * PromienZakretu / Krok);
        for (int i = 0; i < luk; i++)
        {
            float kat = .5f * Mathf.PI * i / luk;
            p.Add(new Vector2(startLuku - PromienZakretu * Mathf.Sin(kat),
                958f - PromienZakretu * (1f - Mathf.Cos(kat))));
        }
        for (int i = 0; i + 1 < w.Count; i++)
        {
            Vector2 a = w[Mathf.Max(i - 1, 0)], b = w[i], c = w[i + 1], d = w[Mathf.Min(i + 2, w.Count - 1)];
            int n = Mathf.Max(2, Mathf.CeilToInt((c - b).magnitude / Krok));
            for (int k = 0; k < n; k++) p.Add(CR(a, b, c, d, k / (float)n));
        }
        p.Add(w[w.Count - 1]);
        int iD = 0; float best = 1e9f;
        for (int i = 0; i < p.Count; i++) { float dd = (p[i] - PoczatekWykopu).sqrMagnitude; if (dd < best) { best = dd; iD = i; } }
        // the floor: half a metre under the ground where the cut starts - lower if the hall would not lie 1.5 m under the
        // ground (the trail over it, its cuts); the portal where the hill first stands PortalNad over it
        float yD = T.Grunt(p[iD].x, p[iD].y, out _, false);
        float nad = float.PositiveInfinity;
        for (float x = HallX0 - 2f; x <= HallX1 + 2f; x += 2f)
            for (float z = HallZ0 - 2f; z <= HallZ1 + 2f; z += 2f) nad = Mathf.Min(nad, T.Grunt(x, z, out _, false));
        podloga = Mathf.Min(yD - .5f, nad - (HallH + Strop + 1.5f));
        var ost = Wezly[Wezly.Length - 1];
        portalX = HallX0 - Glowica - 4f;
        for (float x = ost.x; x < HallX0 - Glowica - 4f; x += .5f)
            if (T.Grunt(x, OsZ, out _, false) - podloga >= PortalNad) { portalX = x; break; }
        for (float x = ost.x + .5f; x <= portalX + Glowica + 1e-3f; x += Krok) p.Add(new Vector2(x, OsZ));
        float acc = 0f; s.Add(0f);
        for (int i = 1; i < p.Count; i++) { acc += (p[i] - p[i - 1]).magnitude; s.Add(acc); }
        sD = s[iD];
        int iF = p.FindIndex(q => q.y == OsZ && q.x >= portalX - 1e-3f); sF = iF >= 0 ? s[iF] : acc;
        // the road's height: the ground's own (smoothed over 10 m), down to the floor over its last stretch (at most 9 %)
        var nat = new float[p.Count];
        for (int i = 0; i < p.Count; i++) nat[i] = T.Grunt(p[i].x, p[i].y, out _, false);
        y = new List<float>(p.Count);
        float spad = Mathf.Max(15f, (nat[iD] - podloga) / .09f);
        for (int i = 0; i < p.Count; i++)
        {
            float sum = 0f; int c = 0;
            for (int k = Mathf.Max(0, i - 10); k <= Mathf.Min(p.Count - 1, i + 10); k++) { sum += nat[k]; c++; }
            float yy = s[i] >= sD ? podloga : Mathf.Lerp(sum / c, podloga, T.Smooth(sD - spad, sD, s[i]));
            // flush with the paddock's asphalt where it leaves it (over its first 14 m)
            yy = Mathf.Lerp(T.PaddockY - .02f, yy, T.Smooth(0f, 14f, T.DoPaddocku(p[i].x, p[i].y)));
            y.Add(yy);
        }
        siatka = new Dictionary<long, List<int>>();
        for (int i = 0; i < p.Count; i++)
        {
            long k = Klucz(Mathf.FloorToInt(p[i].x / 8f), Mathf.FloorToInt(p[i].y / 8f));
            if (!siatka.TryGetValue(k, out var l)) siatka[k] = l = new List<int>();
            l.Add(i);
        }
    }

    /// <summary>The nearest point of the line: its length along (s), the signed offset across (left +), the road's height.</summary>
    public static bool Najblizszy(float x, float z, float zasieg, out float sw, out float off, out float yd)
    {
        sw = off = yd = 0f;
        if (x < -520f || x > T.PX0 + 20f || z < 790f || z > 980f) return false;
        Przygotuj();
        int cx = Mathf.FloorToInt(x / 8f), cz = Mathf.FloorToInt(z / 8f), r = Mathf.CeilToInt(zasieg / 8f); int bi = -1; float bd = zasieg * zasieg;
        for (int a = -r; a <= r; a++)
            for (int b = -r; b <= r; b++)
                if (siatka.TryGetValue(Klucz(cx + a, cz + b), out var l))
                    foreach (int i in l) { float dd = (p[i].x - x) * (p[i].x - x) + (p[i].y - z) * (p[i].y - z); if (dd < bd) { bd = dd; bi = i; } }
        if (bi < 0) return false;
        int j = Mathf.Min(bi, p.Count - 2); if (bi > 0 && j == bi) { var q0 = new Vector2(x, z); if ((q0 - p[bi - 1]).sqrMagnitude < (q0 - p[Mathf.Min(bi + 1, p.Count - 1)]).sqrMagnitude) j = bi - 1; }
        Vector2 A = p[j], B = p[j + 1], d = B - A; float L = d.magnitude; if (L < 1e-5f) return false;
        var u = d / L; var q = new Vector2(x, z) - A; float t = Mathf.Clamp(Vector2.Dot(q, u), 0f, L);
        sw = s[j] + t; off = u.x * q.y - u.y * q.x; yd = Mathf.Lerp(y[j], y[j + 1], t / L);
        return true;
    }

    /// <summary>A terrain cell whose centre is here is left out (BraxChampionsTorKladow.Teren): the cut's floor and walls and
    /// the portal's headwall stand in the hole, their caps over its edges.</summary>
    public static bool Dziura(float x, float z)
    {
        if (!Najblizszy(x, z, 10f, out float sw, out float off, out _)) return false;
        return sw >= sD && sw <= sF + Glowica - 2f && Mathf.Abs(off) < WykopPol + Sciana;
    }
    /// <summary>Round the bunker (its cut, tunnel and hall, 50 m more: the far land's cells are up to 44 m here) the far land
    /// goes under the floor - none of it ever crosses the tunnel or the hall. Not in the site's rim band.</summary>
    public static bool Strefa(float x, float z) => x > -505f && x < HallX1 + 50f && z > HallZ0 - 50f && z < 896f;

    /// <summary>5.12 (owner, APK 88: "stajnia PRL jest zasypany wjazd", "zasypana droga jest przed wjazdem do tunelu"): the far
    /// land's surface as it is drawn (BraxChampionsHorizon.Lad, the press already set) checked over the road from 15 m before the
    /// cut to the portal, across the floor's width: how many points it lies over the road by more than 5 cm, the most and
    /// where. Its cells are up to 44 m here, the press stops at x -505 (the rim band, Strefa) only 6 m west of the road's axis -
    /// a cell from the rim to the cut can lie over the floor. A measurement only: nothing in the world changes.</summary>
    public static int DalekiLadNadDroga(out float maks, out Vector2 gdzie)
    {
        Przygotuj();
        int n = 0; maks = 0f; gdzie = Vector2.zero;
        for (int i = 0; i < p.Count; i++)
        {
            if (s[i] < sD - 15f || s[i] > sF) continue;
            Vector2 kier = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
            var wpoprzek = new Vector2(-kier.y, kier.x);
            for (float o = -WykopPol; o <= WykopPol + 1e-3f; o += 1f)
            {
                var q = p[i] + wpoprzek * o;
                float lad = BraxChampionsHorizon.Lad(q.x, q.y);
                if (float.IsNegativeInfinity(lad)) continue;
                float nad = lad - y[i];
                if (nad <= .05f) continue;
                n++;
                if (nad > maks) { maks = nad; gdzie = q; }
            }
        }
        return n;
    }

    // The original six-metre portal stays in place. The last twelve metres of the
    // access road taper into it, including its markings, kerbs and shoulders.
    public static float PolSzerokosci(float odleglosc) =>
        Mathf.Lerp(DrogaPol, WykopPol, T.Smooth(sD - 12f, sD, odleglosc));

    /// <summary>The ground there for BraxChampionsTorKladow.Grunt along the forest road: NaN = the bunker leaves it; else the
    /// height (the road's bed 0.3 m under its gravel, the banks to the land 6 m out).</summary>
    public static float Grunt(float x, float z, float h)
    {
        if (!Najblizszy(x, z, DrogaPol + 8f, out float sw, out float off, out float yd)) return float.NaN;
        float e = Mathf.Abs(off), pol = PolSzerokosci(sw);
        // Lower both ends of the 2.5 m cells crossing the first cut. A single
        // uncut corner otherwise draws a triangle across the tunnel entrance.
        if (sw >= sD - 4f && sw <= sF + 3f && e <= WykopPol + 3.6f)
            return Mathf.Min(h, yd - .45f);
        if (sw > sD) return float.NaN;
        if (e < pol + 9f) return Mathf.Lerp(Mathf.Min(yd - .36f, h), h, T.Smooth(0f, 6f, e - pol - 3f));
        return float.NaN;
    }
    /// <summary>The forest keeps off: the road (its verge 4 m), the cut and round the portal.</summary>
    public static bool Wolne(float x, float z)
    {
        if (!Najblizszy(x, z, 14f, out float sw, out float off, out _)) return false;
        return Mathf.Abs(off) < DrogaPol + 4f || (sw >= sD - 6f && Mathf.Abs(off) < Czapa + 4f);
    }

    // ---------------------------------------------------------------- the build
    // owner 30.11 01:18: "każda tekstura, każda ściana ma mieć teksturę, płytki, glazury, wszystko … żeby nie było lipy" - every
    // surface a Poly Haven scan from the region's set (prepare_assets.py), none a plain colour: the road asphalt with granite
    // kerbs, the cut's walls board-marked concrete, the portal clad in stone, the hall grey stone floor tiles, white glazed tiles
    // to 1.4 m under whitewashed brick, a concrete soffit, the steel textured metal
    internal static Material beton, scianaWykopu, portal, asfalt, kraweznik, posadzka, glazura, cegla, sufit, stal, linie, brama, fascia, pobocze;
    static BraxChampionsMeshBatch napisy, malowanie;
    static float tunelX;
    public static int Trojkaty, Klasykow;
    static Vector3 S(float x, float yy, float z) => new Vector3(x, yy, z) * K;
    public const float Glazura = 1.4f;
    /// <summary>The widest the name over the portal may be: the cut's clear width less 0.5 m each side.</summary>
    public const float NapisSzer = 2f * WykopPol - 1f;

    public static void Zbuduj(Transform g)
    {
        Przygotuj();
        napisy = new BraxChampionsMeshBatch(); malowanie = new BraxChampionsMeshBatch(); Lamp = 0;
        beton = BraxChampionsFoundation.SourceMaterial("bunkier_beton", "concrete_wall_008", 2.6f, new Color(1.02f, 1.01f, .99f));
        scianaWykopu = BraxChampionsFoundation.SourceMaterial("bunkier_wykop", "concrete_wall_009", 3.0f, new Color(1.04f, 1.03f, 1.01f));
        portal = BraxChampionsFoundation.SourceMaterial("bunkier_portal", "rustic_stone_wall", 1.52f, Color.white);
        // owner 30.11 15:07 (the review photos: "jak ta droga wygląda … to ma być naprawdę premium", "wykończenie … asfalty, pasy"):
        // Clean Asphalt drawn 3 m wide (its scan is 2.1 m) read as a flat grey sheet - the road and the cut's floor are now Asphalt
        // Pit Lane at its real 2 m (a dark wearing course, its aggregate and its rolled patches seen), cooled to a neutral graphite
        asfalt = T.asfalt ? T.asfalt : BraxChampionsFoundation.SourceMaterial("tor_kladow_asfalt", "asphalt_pit_lane", 2.0f, new Color(.94f, .97f, 1.03f));   // the Quad Park's own (one asphalt from the city to the gate)
        kraweznik = BraxChampionsFoundation.SourceMaterial("bunkier_kraweznik", "granite_tile_03", 1.0f, new Color(1.05f, 1.05f, 1.05f));
        posadzka = BraxChampionsFoundation.SourceMaterial("bunkier_posadzka", "large_floor_tiles_02", 2.4f, new Color(1.0f, 1.0f, 1.02f));   // 80 cm grey stone tiles (a garage floor read brown, oil-stained)
        glazura = BraxChampionsFoundation.SourceMaterial("bunkier_glazura", "long_white_tiles", 1.27f, Color.white);
        cegla = BraxChampionsFoundation.SourceMaterial("bunkier_cegla", "whitewashed_brick", 2.0f, new Color(1.02f, 1.02f, 1.0f));
        sufit = BraxChampionsFoundation.SourceMaterial("bunkier_strop", "concrete_wall_008", 3.0f, new Color(.66f, .66f, .68f));
        // the gate's leaves: graphite ribbed steel in a steel frame (they were two plain dark slabs); the band over the mouth that
        // carries the name: graphite facade panels with their joints (the Quad Park's)
        brama = BraxChampionsFoundation.SourceMaterial("bunkier_brama", "painted_metal_shutter", 2f, new Color(.36f, .36f, .38f));
        // the road's verges: rolled forest gravel (the shoulders, not the road - that stays asphalt)
        pobocze = BraxChampionsFoundation.SourceMaterial("bunkier_pobocze", "gravel_ground_01", 3f, new Color(.92f, .9f, .86f));
        fascia = BraxChampionsFoundation.SourceMaterial("bunkier_fascia", "concrete_tile_facade", 2.09f, new Color(1.1f, 1.1f, 1.1f));
        stal = BraxChampionsFoundation.LibraryMetal("bunkier_stal", new Color(.16f, .16f, .17f));
        linie = BraxChampionsHarbour.Surface("bunkier_linie", new Color(.95f, .76f, .10f), .55f, 0f);
        foreach (var m in new[] { posadzka, glazura, cegla, sufit, linie, stal }) BraxChampionsInteriorLight.Apply(m, .9f);
        var grupa = new GameObject("TOR DO KŁADÓW | STAJNIA PRL - bunkier klasyków (pod górką, wjazd od lasu)").transform; grupa.SetParent(g, false);
        Droga(grupa);
        bool wn = W.Wnetrze; W.Wnetrze = false;
        Wykop();
        W.Wnetrze = true; W.Otoczenie = 1f;
        Hala(grupa);
        W.Wnetrze = wn;
        Klasyki(grupa);
        W.Wnetrze = true; W.Otoczenie = 1f;
        BraxChampionsBunkierWnetrze.Zbuduj(grupa);
        W.Wnetrze = wn;
        BraxChampionsLetters3D.Build(napisy, grupa, "STAJNIA PRL", K);
        if (!malowanie.Empty) malowanie.Build(grupa, "BUNKIER | wjazd (linie na asfalcie, latarnie)", T.Folder, true, K);
        float nad = float.PositiveInfinity;
        for (float x = HallX0; x <= HallX1; x += 2f) for (float z = HallZ0; z <= HallZ1; z += 2f) nad = Mathf.Min(nad, T.Grunt(x, z, out _, false));
        Debug.Log("MISTRZOWIE_BUNKIER floor=" + Podloga.ToString("F2") + " portalX=" + PortalX.ToString("F1") + " road=" + sD.ToString("F0") +
                  "m road_w=" + (2f * DrogaPol) + "m lamps=" + Lamp + " cut=" + (sF - sD).ToString("F0") + "m tunnel=" + (HallX0 - PortalX).ToString("F0") + "m hall=" + (HallX1 - HallX0) + "x" + (HallZ1 - HallZ0) +
                  "m ground over the hall >= " + (nad - Podloga - HallH - Strop).ToString("F1") + "m classics=" + Klasykow + " tri=" + Trojkaty);
        if (nad - Podloga - HallH - Strop < 1f) BraxBuildQuality.Warn("DO POPRAWKI BUNKIER: the hall's roof lies " + (nad - Podloga - HallH - Strop).ToString("F1") + " m under the ground");
    }

    // the road in: asphalt 7 m wide (owner 30.11 01:03: "Wjazd do bunkra ma być normalnie zrobiony … ma być normalny asfalt
    // wylany"; it was gravel standing 0.3 m proud like a slab), granite kerbs 0.3 m either side 0.13 m over it, its skirts down
    // 0.45 m (the banks meet it 0.12 m under), to the cut's floor
    static void Droga(Transform g)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        var kv = new List<Vector3>(); var kn = new List<Vector3>(); var ku = new List<Vector2>(); var kt = new List<int>();
        int iD = s.FindIndex(q => q >= sD);
        for (int i = 0; i <= iD; i++)
        {
            int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, p.Count - 1);
            var d = (p[b] - p[a]).normalized; var l = new Vector2(-d.y, d.x);
            float ya = y[b], yb = y[a], dl = Mathf.Max(.01f, s[b] - s[a]);
            var nn = new Vector3(-d.x * (ya - yb) / dl, 1f, -d.y * (ya - yb) / dl).normalized;
            foreach (float o in new[] { -PolSzerokosci(s[i]), PolSzerokosci(s[i]) }) { var q = p[i] + l * o; v.Add(S(q.x, y[i] + .02f, q.y)); n.Add(nn); uv.Add(new Vector2(o, s[i]) * K); }
            foreach (float o in new[] { -PolSzerokosci(s[i]), PolSzerokosci(s[i]) }) { var q = p[i] + l * o; v.Add(S(q.x, y[i] - .45f, q.y)); n.Add(new Vector3(l.x, 0f, l.y) * Mathf.Sign(o)); uv.Add(new Vector2(o, s[i] - .45f) * K); }
            // the kerbs: per side the road's edge at the asphalt, its top inner and outer edge, its outer foot
            foreach (float sg in new[] { -1f, 1f })
            {
                Vector2 qi = p[i] + l * sg * PolSzerokosci(s[i]), qo = p[i] + l * sg * (PolSzerokosci(s[i]) + .3f);
                var na = new Vector3(l.x, 0f, l.y) * -sg;
                kv.Add(S(qi.x, y[i] + .02f, qi.y)); kn.Add(na); ku.Add(new Vector2(s[i], 0f) * K);
                kv.Add(S(qi.x, y[i] + .15f, qi.y)); kn.Add(Vector3.up); ku.Add(new Vector2(s[i], .13f) * K);
                kv.Add(S(qo.x, y[i] + .15f, qo.y)); kn.Add(Vector3.up); ku.Add(new Vector2(s[i], .43f) * K);
                kv.Add(S(qo.x, y[i] - .30f, qo.y)); kn.Add(-na); ku.Add(new Vector2(s[i], .88f) * K);
            }
        }
        var top = new List<int>(); var bok = new List<int>();
        for (int i = 0; i < iD; i++)
        {
            int a = i * 4, c = a + 4;
            top.AddRange(new[] { a, a + 1, c, c, a + 1, c + 1 });
            bok.AddRange(new[] { a, c, a + 2, c, c + 2, a + 2, a + 1, a + 3, c + 1, c + 1, a + 3, c + 3 });
            for (int sd = 0; sd < 2; sd++)
                for (int k = 0; k < 3; k++)
                {
                    int A = i * 8 + sd * 4 + k, C = A + 8;
                    // both sides: the kerb's faces are seen from the road and from the verge
                    kt.AddRange(new[] { A, C, A + 1, C, C + 1, A + 1, A, A + 1, C, C, A + 1, C + 1 });
                }
        }
        // the top faces up (the winding checked on its first triangle); the skirts both ways (seen from the banks)
        var e0 = v[4] - v[0]; var e1 = v[1] - v[0];
        if (Vector3.Cross(e1, e0).y < 0f) for (int k = 0; k + 2 < top.Count; k += 3) { int x = top[k + 1]; top[k + 1] = top[k + 2]; top[k + 2] = x; }
        t.AddRange(top); t.AddRange(bok);
        for (int k = 0; k + 2 < bok.Count; k += 3) { t.Add(bok[k]); t.Add(bok[k + 2]); t.Add(bok[k + 1]); }
        T.Zapisz(g, "BUNKIER | wjazd (asfalt) | kolizja", "bunkier_droga", v.ToArray(), n.ToArray(), uv.ToArray(), t, asfalt, true);
        T.Zapisz(g, "BUNKIER | wjazd (krawężniki granitowe)", "bunkier_krawezniki", kv.ToArray(), kn.ToArray(), ku.ToArray(), kt, kraweznik, false);
        Pobocza(g, iD);
        Linie(iD);
        Latarnie(iD);
    }

    // the road's gravel shoulders (owner 30.11 15:07, the road's photo: "jak ta droga wygląda"; the kerb stood straight out of
    // the forest's needles): 1.6 m of gravel each side from 4 cm under the kerb's top down into the ground (its outer edge 12 cm
    // under it - the forest's floor closes over it), from the paddock to where the cut's walls start
    static void Pobocza(Transform g, int iD)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        int iK = Mathf.Max(1, s.FindIndex(q => q >= sD - 2f)); if (iK > iD) iK = iD;
        const float szer = 1.6f;
        for (int i = 0; i <= iK; i++)
        {
            int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, p.Count - 1);
            var d = (p[b] - p[a]).normalized; var l = new Vector2(-d.y, d.x);
            foreach (float sg in new[] { -1f, 1f })
            {
                Vector2 qi = p[i] + l * sg * (PolSzerokosci(s[i]) + .3f), qo = p[i] + l * sg * (PolSzerokosci(s[i]) + .3f + szer);
                float yi = y[i] + .11f, yo = Mathf.Clamp(T.Grunt(qo.x, qo.y) - .12f, y[i] - .6f, y[i] + .5f);
                var nn = new Vector3(l.x * sg * (yi - yo) / szer, 1f, l.y * sg * (yi - yo) / szer).normalized;
                v.Add(S(qi.x, yi, qi.y)); n.Add(nn); uv.Add(new Vector2(sg * (PolSzerokosci(s[i]) + .3f), s[i]) * K);
                v.Add(S(qo.x, yo, qo.y)); n.Add(nn); uv.Add(new Vector2(sg * (PolSzerokosci(s[i]) + .3f + szer), s[i]) * K);
            }
        }
        for (int i = 0; i < iK; i++)
        {
            int a = i * 4, c = a + 4;
            // the right side (sg -1: inner a, outer a+1) and the left (inner a+2, outer a+3), both facing up
            t.AddRange(new[] { a + 1, a, c, a + 1, c, c + 1 });
            t.AddRange(new[] { a + 2, a + 3, c + 2, a + 3, c + 3, c + 2 });
        }
        if (v.Count >= 8)
        {
            // facing up (the winding checked on each side's first triangle, as the road's top)
            for (int side = 0; side < 2; side++)
            {
                int k0 = side * 6; Vector3 A = v[t[k0]], B = v[t[k0 + 1]], C = v[t[k0 + 2]];
                if (Vector3.Cross(B - A, C - A).y < 0f)
                    for (int k = side * 6; k + 5 < t.Count; k += 12)
                        for (int q = k; q < k + 6; q += 3) { int x = t[q + 1]; t[q + 1] = t[q + 2]; t[q + 2] = x; }
            }
            T.Zapisz(g, "BUNKIER | wjazd (pobocza żwirowe)", "bunkier_pobocza", v.ToArray(), n.ToArray(), uv.ToArray(), t, pobocze, false);
        }
        PoboczaKolizja(g, iK);
    }

    // 7.12 (owner, APK 95, his phone's video: "kładem, jak wypadnę z ulicy, jak jadę na PRL, to już nie mogę wjechać … kolizja
    // jest jakaś, że nie wjadę"): the kerbs and the gravel shoulders were drawn only. Under them the ground lies 0.36 m under
    // the asphalt (Grunt), so a quad or a car off the road rode in UNDER the gravel, against the asphalt's 0.47 m skirt - a
    // wall nobody sees - and a quad leaving the road fell off that edge and rolled over.
    // The collider of what is drawn, one strip each side along the same line and the same heights as the kerbs (Droga) and the
    // shoulders (Pobocza): the kerb's face on the road's side, its top, its 4 cm step down to the gravel and the gravel bank out
    // to its edge under the forest's floor. Every face turned outward (checked per triangle). Nothing drawn changes.
    static void PoboczaKolizja(Transform g, int iK)
    {
        var v = new List<Vector3>(); var t = new List<int>(); var lw = new List<Vector2>();
        const float szer = 1.6f; const int ile = 5;
        var rzedy = new List<int>();
        for (int i = 0; i <= iK; i += 2) rzedy.Add(i);                       // every metre (the line is sampled every 0.5 m)
        if (rzedy.Count == 0 || rzedy[rzedy.Count - 1] != iK) rzedy.Add(iK);
        foreach (int i in rzedy)
        {
            int a = Mathf.Max(i - 1, 0), b = Mathf.Min(i + 1, p.Count - 1);
            var d = (p[b] - p[a]).normalized; var l = new Vector2(-d.y, d.x);
            lw.Add(l);
            foreach (float sg in new[] { -1f, 1f })
            {
                float pol = PolSzerokosci(s[i]);
                Vector2 qa = p[i] + l * sg * pol, qk = p[i] + l * sg * (pol + .3f), qo = p[i] + l * sg * (pol + .3f + szer);
                float yo = Mathf.Clamp(T.Grunt(qo.x, qo.y) - .12f, y[i] - .6f, y[i] + .5f);
                v.Add(S(qa.x, y[i] + .02f, qa.y));                          // the asphalt's edge
                v.Add(S(qa.x, y[i] + .15f, qa.y));                          // the kerb's top on the road's side
                v.Add(S(qk.x, y[i] + .15f, qk.y));                          // the kerb's top on the verge's side
                v.Add(S(qk.x, y[i] + .11f, qk.y));                          // the gravel at the kerb
                v.Add(S(qo.x, yo, qo.y));                                   // the gravel's outer edge
            }
        }
        void Trojkat(int a0, int a1, int a2, Vector3 ku)
        {
            if (Vector3.Dot(Vector3.Cross(v[a1] - v[a0], v[a2] - v[a0]), ku) < 0f) { int x = a1; a1 = a2; a2 = x; }
            t.Add(a0); t.Add(a1); t.Add(a2);
        }
        for (int r = 0; r + 1 < rzedy.Count; r++)
            for (int sd = 0; sd < 2; sd++)
            {
                float sg = sd == 0 ? -1f : 1f;
                var odDrogi = new Vector3(lw[r].x, 0f, lw[r].y) * sg;       // away from the road on this side
                for (int k = 0; k + 1 < ile; k++)
                {
                    int A = (r * 2 + sd) * ile + k, C = A + 2 * ile;
                    // the kerb's face looks at the road, its step at the verge, its top and the gravel up
                    var ku = k == 0 ? -odDrogi : k == 2 ? odDrogi : Vector3.up;
                    Trojkat(A, A + 1, C, ku); Trojkat(C, A + 1, C + 1, ku);
                }
            }
        T.ZapiszKolizje(g, "BUNKIER | wjazd (krawężniki i pobocza) | kolizja", "bunkier_pobocza_kolizja", v, t);
    }

    // the road's lamps (owner 30.11 16:11 "wszystko … idealnie"): the Quad Park road's own - a 7.5 m steel column, its arm 1.4 m
    // over the road, a graphite LED head - every 25 m on the road's left (south, then east: the forest's side) from 10 m out of the paddock to
    // where the cut's walls start, 0.6 m past the kerb, each its collider
    static void Latarnie(int iD)
    {
        int iK = Mathf.Max(1, s.FindIndex(q => q >= sD - 4f)); if (iK > iD) iK = iD;
        for (float sw = 10f; sw < s[iK]; sw += 25f)
        {
            int i = s.FindIndex(q => q >= sw); if (i < 1) continue;
            var d = (p[Mathf.Min(i + 1, p.Count - 1)] - p[i - 1]).normalized; var l = new Vector2(-d.y, d.x);
            var q = p[i] + l * (PolSzerokosci(s[i]) + .3f + .6f); float ly = T.Grunt(q.x, q.y);
            var dol = new Vector3(q.x, ly, q.y); var ku = new Vector3(-l.x, 0f, -l.y);
            malowanie.Cylinder(T.stal, dol, .08f, 7.5f, 10);
            malowanie.Tube(T.stal, dol + Vector3.up * 7.45f, dol + Vector3.up * 7.6f + ku * 1.4f, .05f, 8);
            var g = dol + Vector3.up * 7.58f + ku * 1.5f; var obr = Quaternion.LookRotation(ku);
            malowanie.Box(T.czern, g, new Vector3(.5f, .16f, .8f), obr);
            malowanie.Box(T.led, g - Vector3.up * .09f, new Vector3(.4f, .02f, .7f), obr);
            W.Kolizja(S(dol.x, ly + 3.75f, dol.z), new Vector3(.2f, 7.5f, .2f) * K, Quaternion.identity);
            Lamp++;
        }
    }
    public static int Lamp;

    // the road's lines (owner 30.11 15:07-15:08: "asfalty … pasy, nie pasy … wszystko"), painted as the Quad Park's own road:
    // white edges 0.3 m in, 12 cm wide, and a dashed centre (3 m line, 3 m gap) from the paddock to the cut; in the cut the
    // edges alone, 0.3 m off its walls, to the gate. Paint 8 mm over the asphalt (the car park's lines' height)
    static void Linie(int iD)
    {
        const float linia = .12f;
        int iF = s.FindIndex(q => q >= sF - .6f); if (iF < 0) iF = p.Count - 1;
        Vector2 Lw(int i) { var d0 = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; return new Vector2(-d0.y, d0.x); }
        // the edge marking follows the same taper as the kerb and the asphalt
        float Bok(int i) => PolSzerokosci(s[i]) - .3f;
        float Wys(int i) => (s[i] >= sD ? Podloga : y[i] + .02f) + .008f;
        void Pas(int i, int j, float o0, float o1)
        {
            Vector2 la = Lw(i), lb = Lw(j);
            Vector2 a0 = p[i] + la * o0, a1 = p[i] + la * o1, b0 = p[j] + lb * o0, b1 = p[j] + lb * o1;
            // (back right, back left, front left, front right): facing up
            malowanie.Quad(T.biel, new Vector3(a0.x, Wys(i), a0.y), new Vector3(a1.x, Wys(i), a1.y), new Vector3(b1.x, Wys(j), b1.y), new Vector3(b0.x, Wys(j), b0.y));
        }
        for (int i = 1; i + 2 <= iF; i += 2)
        {
            int j = i + 2;
            float ba = Bok(i), bb = Bok(j);
            // each edge: o0 the right of o1 (the offsets rise to the left)
            {
                Vector2 la = Lw(i), lb = Lw(j);
                foreach (float sg in new[] { -1f, 1f })
                {
                    float a0 = sg * ba - linia * .5f, a1 = sg * ba + linia * .5f, b0 = sg * bb - linia * .5f, b1 = sg * bb + linia * .5f;
                    Vector2 A0 = p[i] + la * a0, A1 = p[i] + la * a1, B0 = p[j] + lb * b0, B1 = p[j] + lb * b1;
                    malowanie.Quad(T.biel, new Vector3(A0.x, Wys(i), A0.y), new Vector3(A1.x, Wys(i), A1.y), new Vector3(B1.x, Wys(j), B1.y), new Vector3(B0.x, Wys(j), B0.y));
                }
            }
            if (s[j] < sD - 6f && Mathf.Repeat(s[i], 6f) < 3f) Pas(i, j, -linia * .5f, linia * .5f);
        }
    }

    // the cut: its floor, its walls (inner faces up to the ground, a 0.4 m coping, the forest's floor on the cap behind -
    // 10 cm under the ground where the terrain's kept cells lie over it, the cap seen only in the hole), the portal's
    // headwall over the tunnel's mouth, its open steel gate
    static float Wierzch(Vector2 q) => Math.Max(T.Grunt(q.x, q.y), Podloga + .3f) - .1f;
    static void Wykop()
    {
        // to the headwall's face (0.4 m before the portal's line: the tunnel's floor starts there - no two floors on one plane)
        int i0 = Mathf.Max(0, s.FindIndex(q => q >= sD - 2f)), i1 = s.FindIndex(q => q >= sF - .4f); if (i1 < 0) i1 = p.Count - 1;
        tunelX = p[i1].x;                                                       // the tunnel's floor starts exactly there
        // each sample's own across (the mean of its two segments): the neighbouring pieces share their edges round the bend
        // (on the straight into the hill exactly across x: the floor's last edge meets the tunnel's edge to edge)
        float xProsta = Wezly[Wezly.Length - 1].x - 1e-3f;
        Vector2 Lw(int i) { if (p[i].x >= xProsta && Mathf.Abs(p[i].y - OsZ) < 1e-4f) return new Vector2(0f, 1f); var d0 = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; return new Vector2(-d0.y, d0.x); }
        for (int i = i0; i < i1; i++)
        {
            Vector2 a = p[i], b = p[i + 1], d = (b - a).normalized, la = Lw(i), lb = Lw(i + 1);
            if (i + 1 == i1) { b = new Vector2(tunelX, OsZ); lb = new Vector2(0f, 1f); }      // square on the tunnel's floor
            Quad(asfalt, a - la * WykopPol, a + la * WykopPol, b + lb * WykopPol, b - lb * WykopPol, Podloga, true);
            foreach (float sg in new[] { -1f, 1f })
            {
                Vector2 wa = a + la * WykopPol * sg, wb = b + lb * WykopPol * sg, ka = a + la * (WykopPol + .4f) * sg, kb = b + lb * (WykopPol + .4f) * sg;
                Vector2 ca = a + la * Czapa * sg, cb = b + lb * Czapa * sg;
                float ta = Wierzch(wa) + .1f, tb = Wierzch(wb) + .1f;
                Sciana4(scianaWykopu, wa, wb, Podloga, Podloga, ta, tb, sg > 0f);         // its face toward the road
                Gora(beton, wa, wb, kb, ka, ta, tb, tb, ta);
                Gora(T.sciolka, ka, kb, cb, ca, Wierzch(ka), Wierzch(kb), Wierzch(cb), Wierzch(ca));
                Sciana4(T.sciolka, ca, cb, Wierzch(ca) - 1.5f, Wierzch(cb) - 1.5f, Wierzch(ca), Wierzch(cb), sg < 0f);   // a skirt under the cap's edge, outward
                W.Kolizja(S((wa.x + wb.x + ca.x + cb.x) * .25f, (Podloga + Mathf.Max(ta, tb)) * .5f, (wa.y + wb.y + ca.y + cb.y) * .25f),
                          new Vector3(Czapa - WykopPol, Mathf.Max(ta, tb) - Podloga, (b - a).magnitude + .05f) * K, Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)));
            }
        }
        for (int i = i0; i < i1; i += 8)
        {
            int j = Mathf.Min(i + 8, i1); var a = p[i]; var b = p[j]; var d = b - a;
            if (d.sqrMagnitude < 1e-4f) continue;
            W.Kolizja(S((a.x + b.x) * .5f, Podloga - .15f, (a.y + b.y) * .5f), new Vector3(WykopPol * 2f, .3f, d.magnitude + .2f) * K, Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)));
        }
        // the cut's start: the walls' ends, down to the floor
        {
            var a = p[i0]; var d = (p[i0 + 1] - a).normalized; var l = new Vector2(-d.y, d.x);
            foreach (float sg in new[] { -1f, 1f })
            {
                Vector2 w0 = a + l * WykopPol * sg, w1 = a + l * Czapa * sg;
                Sciana4(scianaWykopu, w0, w1, Podloga - .3f, Podloga - .3f, Wierzch(w0) + .1f, Wierzch(w1), sg < 0f);   // facing the road coming in
            }
        }
        // the portal's headwall: over the tunnel's lintel to the ground, its sides down to the floor, Glowica deep
        float px = PortalX, x1 = px + Glowica, top = Math.Max(T.Grunt(px, OsZ), Podloga + TunelH + .6f) + .3f, hw = Czapa;
        W.MM(portal, (px - .4f) * K, x1 * K, (Podloga + TunelH + Strop) * K, top * K, (OsZ - Tunel * .5f - .5f) * K, (OsZ + Tunel * .5f + .5f) * K, true);
        foreach (float sg in new[] { -1f, 1f })
        {
            float z0 = OsZ + sg * (Tunel * .5f + .5f), z1 = OsZ + sg * hw;
            W.MM(portal, (px - .4f) * K, (px + .6f) * K, (Podloga - .3f) * K, top * K, Mathf.Min(z0, z1) * K, Mathf.Max(z0, z1) * K, true);
        }
        // its cap and the cut's caps round it: the forest's floor 10 cm under the ground
        Gora(T.sciolka, new Vector2(px + .6f, OsZ - hw), new Vector2(px + .6f, OsZ + hw), new Vector2(x1, OsZ + hw), new Vector2(x1, OsZ - hw),
             Wierzch(new Vector2(px + .6f, OsZ - hw)), Wierzch(new Vector2(px + .6f, OsZ + hw)), Wierzch(new Vector2(x1, OsZ + hw)), Wierzch(new Vector2(x1, OsZ - hw)));
        W.MM(beton, (px - .4f) * K, (px + .6f) * K, top * K, (top + .25f) * K, (OsZ - hw) * K, (OsZ + hw) * K);          // the coping
        // the steel gate's frame, open (its leaves folded back against the cut's walls)
        W.MM(stal, (px - .55f) * K, (px - .4f) * K, (Podloga) * K, (Podloga + TunelH) * K, (OsZ - Tunel * .5f - .2f) * K, (OsZ - Tunel * .5f) * K);
        W.MM(stal, (px - .55f) * K, (px - .4f) * K, (Podloga) * K, (Podloga + TunelH) * K, (OsZ + Tunel * .5f) * K, (OsZ + Tunel * .5f + .2f) * K);
        W.MM(stal, (px - .55f) * K, (px - .4f) * K, (Podloga + TunelH - .2f) * K, (Podloga + TunelH) * K, (OsZ - Tunel * .5f) * K, (OsZ + Tunel * .5f) * K);
        // each leaf (3 x 4.1 m): ribbed steel sheet in a steel frame - stiles, top, bottom and middle rails - 2 cm proud of the sheet
        foreach (float sg in new[] { -1f, 1f })
        {
            float lx0 = px - 3.6f, lx1 = px - .6f, ly0 = Podloga + .1f, ly1 = Podloga + TunelH - .3f;
            float za = OsZ + sg * (WykopPol - .10f), zb = OsZ + sg * (WykopPol - .04f), fa = OsZ + sg * (WykopPol - .13f), fb = OsZ + sg * (WykopPol - .02f);
            W.MM(brama, (lx0 + .12f) * K, (lx1 - .12f) * K, (ly0 + .12f) * K, (ly1 - .12f) * K, Mathf.Min(za, zb) * K, Mathf.Max(za, zb) * K);
            foreach (var (sx0, sx1) in new[] { (lx0, lx0 + .12f), (lx1 - .12f, lx1) })
                W.MM(stal, sx0 * K, sx1 * K, ly0 * K, ly1 * K, Mathf.Min(fa, fb) * K, Mathf.Max(fa, fb) * K);
            foreach (float ry in new[] { ly0, (ly0 + ly1) * .5f - .06f, ly1 - .12f })
                W.MM(stal, (lx0 + .12f) * K, (lx1 - .12f) * K, ry * K, (ry + .12f) * K, Mathf.Min(fa, fb) * K, Mathf.Max(fa, fb) * K);
        }
        // its name over the mouth: the region's 3D letters (yellow faces, black returns) on the headwall
        // (owner 30.11 15:07, the portal's photo: "zobacz w ogóle napis do bunkra, jak to w ogóle wygląda" - it was let run 8 m
        // wide over a 6 m cut: both its ends stood behind the cut's walls, "…UNKIER KLASY…". Now a graphite band from wall to
        // wall over the gate's frame carries it - brass letters, fitted 0.5 m clear of each wall)
        float fy0 = Podloga + TunelH, fy1 = fy0 + 1.25f;
        W.MM(fascia, (px - .55f) * K, (px - .4f) * K, fy0 * K, fy1 * K, (OsZ - WykopPol + .01f) * K, (OsZ + WykopPol - .01f) * K);
        W.MM(stal, (px - .57f) * K, (px - .4f) * K, (fy1 - .01f) * K, (fy1 + .05f) * K, (OsZ - WykopPol + .01f) * K, (OsZ + WykopPol - .01f) * K);   // its steel capping
        // (owner 2.12 03:23 "Tam trzeba stajnia nazwać. Stajnia PRL. Ma się nazywać ten bunkier z samochodami")
        BraxChampionsLetters3D.Text(napisy, T.zloto, T.czern, "STAJNIA PRL", new Vector3(px - .55f, fy0 + .4f, OsZ),
                                    BraxChampionsLetters3D.YawFacing(Vector3.left), .46f, .06f, .12f, NapisSzer);
    }

    // a quad on four points of the plan at its heights (the floor flat, a cap sloping); up = its face up
    static void Quad(Material m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float h, bool up)
    {
        Vector3 A = S(a.x, h, a.y), B = S(b.x, h, b.y), C = S(c.x, h, c.y), D = S(d.x, h, d.y);
        if (Vector3.Cross(B - A, C - A).y < 0f == up) W.Quad(m, A, D, C, B); else W.Quad(m, A, B, C, D);
        Trojkaty += 2;
    }
    static void Gora(Material m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float ha, float hb, float hc, float hd)
    {
        Vector3 A = S(a.x, ha, a.y), B = S(b.x, hb, b.y), C = S(c.x, hc, c.y), D = S(d.x, hd, d.y);
        if (Vector3.Cross(B - A, C - A).y < 0f) W.Quad(m, A, D, C, B); else W.Quad(m, A, B, C, D);
        Trojkaty += 2;
    }
    // a vertical face from a to b, bottom ya / yb, top ta / tb; its face toward the left of a->b unless prawa
    static void Sciana4(Material m, Vector2 a, Vector2 b, float ya, float yb, float ta, float tb, bool prawa)
    {
        Vector3 A = S(a.x, ya, a.y), B = S(b.x, yb, b.y), C = S(b.x, tb, b.y), D = S(a.x, ta, a.y);
        if (prawa) W.Quad(m, B, A, D, C); else W.Quad(m, A, B, C, D);
        Trojkaty += 2;
    }

    // a wall's run (x0..x1, z0..z1, its thickness in it): white glazed tiles to Glazura, whitewashed brick over them to y1, a steel
    // skirting at the floor; y from the floor f (the tunnel's mouth leaves a gap - two runs)
    static void Mur(float x0, float x1, float z0, float z1, float f, float y0, float y1)
    {
        if (y0 < Glazura) W.MM(glazura, x0 * K, x1 * K, (f + y0) * K, (f + Mathf.Min(y1, Glazura)) * K, z0 * K, z1 * K, true);
        if (y1 > Glazura) W.MM(cegla, x0 * K, x1 * K, (f + Mathf.Max(y0, Glazura)) * K, (f + y1) * K, z0 * K, z1 * K, true);
    }

    // the tunnel and the hall: a closed shell (no sun inside: the kit's interior flag), lit; every surface a real texture
    // (owner 30.11 01:18) - grey stone floor tiles, white glazed tiles under whitewashed brick, a concrete soffit, black steel
    static void Hala(Transform g)
    {
        // the tunnel: floor, walls, ceiling - from where the cut's floor ends to the hall's west wall's outer face (no two
        // faces on one plane: the cut's floor meets the tunnel's edge to edge, the wall over the mouth sits on its end)
        float f = Podloga, px = tunelX, hz = Tunel * .5f, sc = .5f, xk = HallX0 - sc;
        W.MM(posadzka, px * K, xk * K, (f - .3f) * K, f * K, (OsZ - hz) * K, (OsZ + hz) * K, true);
        // its walls finished as the hall's (owner 30.11 15:07 "wykończenie"; the smooth concrete read as plain paint): white glazed
        // tiles to 1.4 m, whitewashed brick over them, the black steel trim on the tiles' top
        Mur(px, xk, OsZ - hz - sc, OsZ - hz, f, 0f, TunelH);
        Mur(px, xk, OsZ + hz, OsZ + hz + sc, f, 0f, TunelH);
        foreach (float sg in new[] { -1f, 1f })
            W.MM(stal, px * K, xk * K, (f + Glazura - .02f) * K, (f + Glazura + .04f) * K, (OsZ + sg * (hz - .015f) - .015f) * K, (OsZ + sg * (hz - .015f) + .015f) * K);
        W.MM(sufit, px * K, xk * K, (f + TunelH) * K, (f + TunelH + Strop) * K, (OsZ - hz - sc) * K, (OsZ + hz + sc) * K, true);
        // the tunnel's walls: a black steel kick rail each side, LED strips along its ceiling
        foreach (float sg in new[] { -1f, 1f })
            W.MM(stal, px * K, xk * K, (f + .55f) * K, (f + .75f) * K, (OsZ + sg * (hz - .06f) - .04f) * K, (OsZ + sg * (hz - .06f) + .04f) * K);
        for (float x = px + 2f; x < xk - 1f; x += 5f) W.MM(T.led, (x - 1.2f) * K, (x + 1.2f) * K, (f + TunelH - .06f) * K, (f + TunelH) * K, (OsZ - .12f) * K, (OsZ + .12f) * K);
        // the hall: floor, the four walls (the tunnel's mouth in the west one), the ceiling
        // Światło przejazdu w murze ma grubość sc. Wcześniej ostatnie 50 cm nie miało podłoża.
        W.MM(posadzka, xk * K, HallX0 * K, (f - .3f) * K, f * K, (OsZ - hz) * K, (OsZ + hz) * K, true);
        W.MM(posadzka, HallX0 * K, HallX1 * K, (f - .3f) * K, f * K, HallZ0 * K, HallZ1 * K, true);
        Mur(HallX0 - sc, HallX0, HallZ0, OsZ - hz, f, 0f, HallH);
        Mur(HallX0 - sc, HallX0, OsZ + hz, HallZ1, f, 0f, HallH);
        W.MM(cegla, (HallX0 - sc) * K, HallX0 * K, (f + TunelH) * K, (f + HallH) * K, (OsZ - hz) * K, (OsZ + hz) * K, true);
        Mur(HallX1, HallX1 + sc, HallZ0 - sc, HallZ1 + sc, f, 0f, HallH);
        Mur(HallX0 - sc, HallX1 + sc, HallZ0 - sc, HallZ0, f, 0f, HallH);
        Mur(HallX0 - sc, HallX1 + sc, HallZ1, HallZ1 + sc, f, 0f, HallH);
        W.MM(sufit, (HallX0 - sc) * K, (HallX1 + sc) * K, (f + HallH) * K, (f + HallH + Strop) * K, (HallZ0 - sc) * K, (HallZ1 + sc) * K, true);
        // the tiles' top: a black steel trim along every wall; the tunnel's mouth framed in steel
        foreach (var (x0, x1, z0, z1) in new[] { (HallX0, HallX1, HallZ0, HallZ0 + .03f), (HallX0, HallX1, HallZ1 - .03f, HallZ1), (HallX1 - .03f, HallX1, HallZ0, HallZ1),
                                                 (HallX0, HallX0 + .03f, HallZ0, OsZ - hz), (HallX0, HallX0 + .03f, OsZ + hz, HallZ1) })
            W.MM(stal, x0 * K, x1 * K, (f + Glazura - .02f) * K, (f + Glazura + .04f) * K, z0 * K, z1 * K);
        W.MM(stal, HallX0 * K, (HallX0 + .12f) * K, (f + TunelH) * K, (f + TunelH + .25f) * K, (OsZ - hz - .25f) * K, (OsZ + hz + .25f) * K);
        W.MM(stal, HallX0 * K, (HallX0 + .12f) * K, f * K, (f + TunelH) * K, (OsZ - hz - .25f) * K, (OsZ - hz) * K);
        W.MM(stal, HallX0 * K, (HallX0 + .12f) * K, f * K, (f + TunelH) * K, (OsZ + hz) * K, (OsZ + hz + .25f) * K);
        // black steel beams across the span every 7 m on their columns along the walls, the LED strips along the hall between
        // them (three rows), the lamps over the cars
        for (float x = HallX0 + 3.5f; x < HallX1; x += 7f)
        {
            W.MM(stal, (x - .2f) * K, (x + .2f) * K, (f + HallH - .7f) * K, (f + HallH) * K, HallZ0 * K, HallZ1 * K);
            foreach (float z in new[] { HallZ0 + .2f, HallZ1 - .2f })
                W.MM(stal, (x - .18f) * K, (x + .18f) * K, f * K, (f + HallH - .7f) * K, (z - .2f) * K, (z + .2f) * K, true);
        }
        foreach (float z in new[] { HallZ0 + 6f, OsZ, HallZ1 - 6f })
            for (float x = HallX0 + 7f; x < HallX1 - 3f; x += 7f)
                W.MM(T.led, (x - 2.6f) * K, (x + 2.6f) * K, (f + HallH - .06f) * K, (f + HallH) * K, (z - .14f) * K, (z + .14f) * K);
        for (float x = HallX0 + 10f; x < CarX1; x += 20f)
            foreach (float z in new[] { HallZ0 + 8f, HallZ1 - 8f }) W.Lampa("bunkier lampa", S(x, f + HallH - 1f, z), 1.6f, 22f * K);
        W.Lampa("bunkier lampa tunelu", S((px + HallX0) * .5f, f + TunelH - .6f, OsZ), 1.2f, 14f * K);
        // the yellow lines: the aisle's edges along the cars (2 cm proud, no bottom: never on the floor's plane)
        foreach (float z in new[] { OsZ - 6f, OsZ + 6f })
            W.OBox(linie, S((HallX0 + CarX1) * .5f, f + .01f, z), new Vector3((CarX1 - HallX0 - 2f) * K, .02f * K, .12f * K), Quaternion.identity, false, true);
        // the name on the east wall, facing the tunnel - between the workshop and the office
        BraxChampionsLetters3D.Text(napisy, linie, T.czern, "STAJNIA PRL", new Vector3(HallX1, f + HallH - 1.9f, OsZ),
                                    BraxChampionsLetters3D.YawFacing(Vector3.left), .55f, .07f, .12f, 6.5f);
    }

    // the classics: two rows facing the aisle (z 812 +- 6), their fronts on the aisle's lines; the trucks first, the motorcycles last
    // (owner 25.11 02:15-02:46: his second and third sets join them - the vans, the Warszawa, the Trabants, the tuned 126p)
    // (owner 2.12 03:23 "ten Bosna ma zniknąć", 04:47 "Bosna wypierdala stamtąd, bo Bosna tam nie miała być": the BOSNA BAR van
    // - a today's van among the PRL classics - is gone from the hall)
    // (owner 2.12 21:09 "wypierdalasz wszystkie brzydkie samochody, z czarnymi szybami, wszystkie wypierdalasz. Wszystkie policyjne
    // do wywalenia idą na pewno. Tylko wchodzą z muzeum, motory i te, które są najładniejsze z moich": out of the hall - the three
    // MILICJA cars; every car with the dark painted glass (125p x3, Warszawa M20, both tuned Trabants, both dark Polonez, the
    // three tuned 126p); and the cars the audit's photos show worn, streaked or dented (126p, the yellow Syrena, the red Polonez,
    // the green 125p, the grey Polonez, the Nysa 522). Their models stay in the pack - only these two lists place a vehicle.
    // (owner 2.12 21:50, on the audit's photos: "Trabanty do wywalenia" - the Trabant 601 goes with the two tuned ones.)
    // Left: his two Star trucks and the Żuk (2.12 "zostają"), the blue Syrena (clear of the three reasons - his word decides),
    // all his motorcycles. The museum's cars and his new ones take the free bays when their packs are in.)
    public static readonly string[] Usuniete = { "nysa_milicja", "milicja", "polonez_milicja",
                                                 "fiat125p", "fiat125p_granat", "fiat125p_tuning_granat", "warszawa_m20", "trabant_tuning_braz", "trabant_tuning_czarny",
                                                 "polonez_caro_zielony", "polonez_tuning_bordo", "maluch_tuning_czerwony", "maluch_tuning_kremowy", "maluch_tuning_szary",
                                                 "maluch", "syrena", "polonez", "fiat125p_tuning", "polonez_tuning", "nysa_bus", "trabant" };
    // (owner 2.12 22:05-22:50 "kolejne samochody, które są zaakceptowane", "Nowe do stajni", 22:44 "te auta mają wejść tak, jak
    // teraz wyglądają": his cars made with GPT - the names ending _gpt, the pack pojazdy_stajnia_01, BraxChampionsStajniaAuta -
    // stand in the free bays: the Nysa MILICJA, the Fiat 125p, the Polonez Caro and the Syrena 105 with the trucks, both 126p
    // and both Trabants (23:13 the classic one) opposite, before the motorcycles.)
    static readonly string[] Poludnie = { "star_zielony", "star_pomaranczowy", "zuk_bus", "nysa_milicja_gpt", "fiat_125p_gpt", "polonez_caro_tuning_gpt",
                                          "syrena_105_gpt", "syrena_niebieska" };
    static readonly string[] Polnoc = { "maluch_classic_gpt", "maluch_tuning_gpt", "trabant_601_classic_gpt", "trabant_601_tuning_gpt",
                                        "junak", "jawa", "wsk", "romet", "komar", "osa" };
    // a vehicle of the rows: his GPT car (its own pack) or a classic of the classics' pack
    static bool Jego(string model) => BraxChampionsStajniaAuta.Ma(model);
    static Vector2 WymiarPojazdu(string model) => Jego(model) ? BraxChampionsStajniaAuta.Wymiar(model) : BraxChampionsKlasyki.Wymiar(model);
    static bool Motor(string model) => !Jego(model) && BraxChampionsKlasyki.Typ(model) == "motor";
    public static readonly List<Vector3> Miejsca = new List<Vector3>();
    public static readonly Dictionary<string, Vector3> Gdzie = new Dictionary<string, Vector3>();
    static void Klasyki(Transform g)
    {
        Klasykow = 0; Miejsca.Clear(); Gdzie.Clear();
        if (!BraxChampionsKlasyki.Jest && !BraxChampionsStajniaAuta.Jest) { Debug.Log("BRAXHORN_MIASTO_ASSETY bunkier: brak paczek " + BraxChampionsKlasyki.Paczka + " i " + BraxChampionsStajniaAuta.Paczka + " - hala bez pojazdów"); return; }
        foreach (var (rzad, polnoc) in new[] { (Poludnie, false), (Polnoc, true) })
        {
            // the bays spread evenly along the row (a collection's hall: room round each), each its vehicle's width + 1.5 m
            // (a motorcycle 1 m) - closer when the row would not fit, never under 0.9 m (0.5 m) between two vehicles
            var lista = new List<(string model, Vector2 wym, float szer)>();
            float dl = CarX1 - HallX0 - 4f, sumW = 0f, sumG = 0f;
            foreach (var model in rzad)
            {
                var wym = WymiarPojazdu(model); if (wym.x <= 0f) continue;
                lista.Add((model, wym, wym.y)); sumW += wym.y; sumG += Motor(model) ? 1.0f : 1.5f;
            }
            float k = sumG > 0f ? Mathf.Clamp((dl - sumW) / sumG, .6f, 1f) : 1f;
            for (int i = 0; i < lista.Count; i++)
                lista[i] = (lista[i].model, lista[i].wym, lista[i].wym.y + (Motor(lista[i].model) ? 1.0f : 1.5f) * k);
            float suma = 0f; foreach (var q in lista) suma += q.szer;
            float luz = lista.Count > 0 ? Mathf.Max(0f, (dl - suma) / lista.Count) : 0f, x = HallX0 + 2f;
            if (suma > dl) BraxBuildQuality.Warn("DO POPRAWKI BUNKIER: the row is " + suma.ToString("F1") + " m wide");
            foreach (var (model, wym, szer0) in lista)
            {
                float szer = szer0 + luz;
                float cx = x + szer * .5f; x += szer;
                // the front on the aisle's line: the south row faces north (+z), the north row south
                float cz = polnoc ? OsZ + 6f + wym.x * .5f : OsZ - 6f - wym.x * .5f;
                GameObject o = null;
                if (Jego(model))
                {
                    // his car: a fault of one car (a file missing in the pack) leaves its bay empty, the hall is built on
                    try { o = BraxChampionsStajniaAuta.Postaw(g, model, new Vector3(cx, Podloga, cz), polnoc ? 180f : 0f); }
                    catch (System.Exception e) { BraxBuildQuality.Warn("DO POPRAWKI STAJNIA_AUTO " + model + ": " + e.Message); }
                }
                else o = BraxChampionsKlasyki.Postaw(g, model, new Vector3(cx, Podloga, cz), polnoc ? 180f : 0f);
                if (o) { Klasykow++; Miejsca.Add(new Vector3(cx, Podloga, cz)); Gdzie[model] = new Vector3(cx, Podloga, cz); }
                // the bay's lines either side (2 cm proud, no bottom)
                foreach (float bx in new[] { cx - szer * .5f, cx + szer * .5f })
                    W.OBox(linie, S(bx, Podloga + .01f, polnoc ? OsZ + 6f + 2.6f : OsZ - 6f - 2.6f), new Vector3(.1f * K, .02f * K, 5.2f * K), Quaternion.identity, false, true);
            }
        }
    }
}

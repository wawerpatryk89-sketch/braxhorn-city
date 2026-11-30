using System.Collections.Generic;
using UnityEngine;
using T = BraxChampionsTorKladow;
using W = BraxWnetrzaKit;

/// <summary>BRAXHORN QUAD PARK - the paddock's building after the owner's site concept (the board of 30.11.2026 05:20
/// "BRAXHORN QUAD PARK / SITE CONCEPT": "Masz projekty ... plan mniej więcej, jak coś nie gra to zmień, tylko na lepsze").
/// One long black building along the car park's west side, its front to the car park (east), its south end to the start
/// straight, in the board's order from the track end:
///   - THE MAIN HALL (office): 24 x 13 m, glass from the floor to a black fascia with BRAXHORN and the mountain mark, the
///     entrance on the car park's middle aisle under a black canopy with a timber soffit; inside the reception before a
///     timber-slat brand wall, a lounge by the glass to the track, a timber ceiling, plants. On its roof THE VIP TERRACE:
///     timber decking, a glass balustrade 1.1 m with a teak handrail, a flat black pergola on slim columns over its north
///     half, lounges (teak sofas with bouclé cushions), a cantilever parasol, bar tables along the glass over the track.
///   - THE TIMBER TOWER: vertical teak slats, taller than the rest (the board's timber accent); through it the open stairs
///     up to the terrace (26 x 16.2 cm, 30 cm treads).
///   - THE RENTAL: a glass showroom - helmets on shelves, riding jackets on a rail, the counter - two of the quads standing
///     in its open front, ready to roll out.
///   - THE GARAGE: four bays with rolled-up doors, a quad in each on a rubber floor, numbers over the doors, steel bollards
///     at the piers.
/// The six quads of the fleet stand in the garage (1-4) and the rental's front (5, 6), facing out to the paddock - no
/// podiums (owner 30.11 01:15), floors flush with the asphalt (no step for the wheels or the feet).
/// Black ceramic cladding (Poly Haven Rectangular Facade Tiles), teak, Hinoki decking, terrazzo, marble, granite paving
/// before the front. Real sizes x K. Nothing glows (the owner's rule): warm point lights under the canopy and inside.</summary>
public static class BraxChampionsKlubKladow
{
    static float K => BraxClaudeOsiedle.K;
    // the building: back (west) and front (east); the paving before the front to the car park's islands
    public const float BX0 = -76f, BX1 = -63f, PlacX1 = -58.3f, PlacZ0 = 936.6f, PlacZ1 = 1001.4f;
    // the main hall with the VIP terrace on its roof (TH: the terrace's deck over the paddock)
    public const float HZ0 = 938f, HZ1 = 962f, TH = 4.2f, Szklo = 3.1f, Balustrada = 1.1f;
    public const float DrzwiZ = 945f, DrzwiW = 2.4f, DrzwiH = 2.6f;                  // the entrance: on the car park's aisle (z 942..948)
    // the timber tower with the stairs to the terrace: 26 risers, 25 treads of 30 cm rising to the west
    public const float WZ0 = 962f, WZ1 = 964.4f, WH = 7f, Stopien = .161538f, Bieg = .3f, SchodyX1 = -64.5f;
    public const int Stopni = 26;
    // the rental (six 2.6 m bays, the two middle ones open) and the garage (four 4.5 m bays)
    public const float RZ0 = 964.4f, RZ1 = 980f, RH = 3.8f, RModul = 2.6f, RX0 = -75f;
    public const float GZ0 = 982f, GZ1 = 1000f, GH = 4.2f, GModul = 4.5f, BramaW = 3.4f, BramaH = 3f, GX0 = -75f;
    public const float Posadzka = .04f;                                             // the floors over the asphalt: no step

    static Material granit, deski, teak, marmur, boucle, plotno, guma, szklo, szkloKlubu, elewacja, terrazzo;
    static void Materialy()
    {
        granit = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_granit", "granite_tile_04", 2f, new Color(1.02f, 1f, .98f));
        deski = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_deski", "hinoki_planks", 1.89f, Color.white);
        teak = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_teak", "teak_veneer", 1f, Color.white);
        marmur = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_marmur", "marble_01", 1.5f, Color.white);
        boucle = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_boucle", "curly_teddy_natural", .336f, Color.white);
        plotno = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_plotno", "terlenka", .266f, new Color(1.08f, 1.06f, 1.02f));
        guma = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_guma", "rubber_tiles", 1f, new Color(.55f, .55f, .57f));   // the garage's rubber floor
        szklo = BraxChampionsHarbour.Surface("tor_kladow_klub_szklo", new Color(.72f, .80f, .84f, .22f), .04f, 0f, null, true);
        szkloKlubu = BraxChampionsHarbour.Surface("tor_kladow_klub_szklo_okna", new Color(.45f, .52f, .56f, .24f), .03f, .2f, null, true);   // clear glazing: the inside shows
        elewacja = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_elewacja", "rectangular_facade_tiles", 1.2f, new Color(.55f, .55f, .57f));   // black ceramic cladding
        terrazzo = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_posadzka", "granite_tile_04", 2f, new Color(.5f, .5f, .52f));   // dark granite slabs (the board's floors)
    }

    public static int Klady, Siedzisk;
    static readonly Vector3[] miejsca = new Vector3[6];

    /// <summary>The paving, the main hall with the terrace, the timber tower with the stairs, the rental, the garage; the six quads.</summary>
    public static void Zbuduj(Transform g, BraxChampionsMeshBatch b, float y, BraxChampionsTorCzas czas, AudioClip wolne, AudioClip jazda)
    {
        Materialy();
        BraxChampionsLasKladow.Dodatkowe.Clear();
        BraxChampionsLasKladow.Dodatkowe.AddRange(T.DrzewaParkingu);                // the car park's islands' trees
        // the granite paving before the front: flush (3 cm over the asphalt - nothing coplanar, no step)
        b.BoxMinMax(granit, BX1, PlacX1, y - .08f, y + .03f, PlacZ0, PlacZ1);
        Hala(b, y);
        Taras(b, y + TH);
        Wieza(b, y);
        Wypozyczalnia(b, y);
        Garaz(b, y);
        Brama(b);
        // the quads: 1-4 in the garage, 5 and 6 in the rental's open front, all facing the paddock (east)
        Klady = 0;
        for (int i = 0; i < BraxChampionsKlady.Flota.Length && i < miejsca.Length; i++)
        {
            var f = BraxChampionsKlady.Flota[i];
            try
            {
                var go = BraxChampionsKlady.Postaw(g, f.model, f.kolor, f.napis, miejsca[i] * K, 90f, czas, wolne, jazda);
                if (go) Klady++;
            }
            catch (System.Exception e) { BraxBuildQuality.Warn("DO POPRAWKI TOR_KLADOW_KLAD " + f.napis + ": " + e.Message); }
        }
    }

    // ---------------------------------------------------------------- helpers
    static void Mur(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        b.BoxMinMax(m, x0, x1, y0, y1, z0, z1);
        W.KolizjaMM(x0 * K, x1 * K, y0 * K, y1 * K, z0 * K, z1 * K);
    }

    /// <summary>A glass wall along z at x (its outside to +x when front) from z0 to z1, y0..y1: black mullions every mod, a
    /// head rail; the bays whose middle lies in (o0, o1) left open (no glass, no collider) up to oh.</summary>
    static void SzkloZ(BraxChampionsMeshBatch b, float x, float z0, float z1, float y0, float y1, float mod, float o0 = 0f, float o1 = 0f, float oh = 0f)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / mod)); float m = (z1 - z0) / n;
        for (int i = 0; i <= n; i++)
        {
            float z = z0 + i * m;
            b.BoxMinMax(T.czern, x - .09f, x + .05f, y0, y1, z - .04f, z + .04f);
        }
        for (int i = 0; i < n; i++)
        {
            float a = z0 + i * m + .04f, e = z0 + (i + 1) * m - .04f, mid = (a + e) * .5f;
            bool otwarte = mid > o0 && mid < o1;
            if (otwarte)
            {
                b.BoxMinMax(T.czern, x - .09f, x + .05f, y0 + oh, y0 + oh + .08f, a, e);
                if (y1 - (y0 + oh + .08f) > .05f) b.BoxMinMax(szkloKlubu, x - .02f, x + .02f, y0 + oh + .08f, y1, a, e);
                W.KolizjaMM((x - .06f) * K, (x + .06f) * K, (y0 + oh) * K, y1 * K, a * K, e * K);
            }
            else
            {
                b.BoxMinMax(szkloKlubu, x - .02f, x + .02f, y0, y1, a, e);
                W.KolizjaMM((x - .06f) * K, (x + .06f) * K, y0 * K, y1 * K, a * K, e * K);
            }
        }
        b.BoxMinMax(T.czern, x - .1f, x + .06f, y1, y1 + .08f, z0 - .04f, z1 + .04f);
    }

    /// <summary>A glass wall along x at z (x0..x1), as SzkloZ.</summary>
    static void SzkloX(BraxChampionsMeshBatch b, float z, float x0, float x1, float y0, float y1, float mod)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / mod)); float m = (x1 - x0) / n;
        for (int i = 0; i <= n; i++) b.BoxMinMax(T.czern, x0 + i * m - .04f, x0 + i * m + .04f, y0, y1, z - .05f, z + .09f);
        for (int i = 0; i < n; i++) b.BoxMinMax(szkloKlubu, x0 + i * m + .04f, x0 + (i + 1) * m - .04f, y0, y1, z - .02f, z + .02f);
        b.BoxMinMax(T.czern, x0 - .04f, x1 + .04f, y1, y1 + .08f, z - .06f, z + .1f);
        W.KolizjaMM(x0 * K, x1 * K, y0 * K, y1 * K, (z - .06f) * K, (z + .06f) * K);
    }

    /// <summary>The BRAXHORN mountain mark (the board's logo: two peaks) on a wall, its middle at c, facing yaw (0: +z, 90: +x),
    /// w wide.</summary>
    internal static void Znak(BraxChampionsMeshBatch b, Material m, Vector3 c, float yaw, float w)
    {
        var q = Quaternion.Euler(0f, yaw, 0f); float s = w, t = .05f * w / .9f + .02f;
        var pts = new[] { new Vector2(-.5f, 0f), new Vector2(-.17f, .34f), new Vector2(.0f, .16f), new Vector2(.14f, .3f), new Vector2(.5f, 0f) };
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector2 a = pts[i] * s, e = pts[i + 1] * s, d = e - a; float len = d.magnitude + t * .6f, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var mid = (a + e) * .5f;
            b.Box(m, c + q * new Vector3(mid.x, mid.y, 0f), new Vector3(len, t, .03f), q * Quaternion.Euler(0f, 0f, ang));
        }
    }

    /// <summary>A black planter with a young pine (the forest's own cards).</summary>
    static int donic;
    static void Donica(BraxChampionsMeshBatch b, float px, float py, float pz, float h = .8f, float skala = 1.8f)
    {
        b.BoxMinMax(T.czern, px - .45f, px + .45f, py, py + h, pz - .45f, pz + .45f);
        b.BoxMinMax(T.sciolka, px - .4f, px + .4f, py + h, py + h + .02f, pz - .4f, pz + .4f);
        W.Kolizja(new Vector3(px, py + h * .5f, pz) * K, new Vector3(.9f, h, .9f) * K, Quaternion.identity);
        BraxChampionsLasKladow.Dodatkowe.Add(new BraxChampionsLasKladow.Drzewo { x = px, z = pz, y = py + h + .02f, karta = donic % 2 == 0 ? 7 : 6, skala = skala, obrot = 37f * donic, odcien = 0f });
        donic++;
    }

    static readonly Color[] kolory = { new Color(.75f, .06f, .05f), new Color(.08f, .2f, .65f), new Color(.92f, .92f, .9f), new Color(.6f, .85f, .08f), new Color(1f, .42f, .02f), new Color(.38f, .16f, .66f) };
    /// <summary>A riding helmet on a steel shelf on a wall at x (towards +x).</summary>
    static void Kask(BraxChampionsMeshBatch b, int i, float x, float ky, float kz)
    {
        var kask = BraxChampionsHarbour.Surface("tor_kladow_kask_" + (i % 6), kolory[i % 6], .25f, .1f);
        b.BoxMinMax(T.stal, x, x + .37f, ky - .03f, ky, kz - .2f, kz + .2f);
        b.Lathe(kask, new Vector3(x + .2f, ky, kz), new[] { new Vector2(0f, 0f), new Vector2(.15f, .02f), new Vector2(.16f, .14f), new Vector2(.11f, .26f), new Vector2(0f, .3f) }, 14);
        b.BoxMinMax(T.czern, x + .33f, x + .37f, ky + .1f, ky + .17f, kz - .11f, kz + .11f);                       // the visor
    }

    // ---------------------------------------------------------------- the gate
    public const float BramaX = -12f, BramaSwiatlo = 8.4f, BramaWys = 5.2f;
    /// <summary>The gate portal over the road, 4 m inside the fence (the board's black portal): two clad pillars with teak slats
    /// on their faces, a beam with the mark, BRAXHORN and QUAD PARK on both sides; 8.4 m clear between the pillars (the 6 m
    /// road and its kerbs), 5.2 m under the beam.</summary>
    static void Brama(BraxChampionsMeshBatch b)
    {
        float zc = T.DrogaZ, py = T.Droga(BramaX, zc, out _), half = BramaSwiatlo * .5f, sx = .7f, sw = 1.5f, bh = 1.5f;
        foreach (float sg in new[] { -1f, 1f })
        {
            float z0 = sg > 0 ? zc + half : zc - half - sw, z1 = z0 + sw, gy = Mathf.Min(T.Grunt(BramaX, z0), T.Grunt(BramaX, z1)) - .4f;
            Mur(b, elewacja, BramaX - sx, BramaX + sx, gy, py + BramaWys, z0, z1);
            foreach (float fx in new[] { BramaX - sx - .05f, BramaX + sx })                                            // the slats on both faces
                for (float z = z0 + .15f; z < z1 - .2f; z += .16f) b.BoxMinMax(teak, fx, fx + .05f, py + .3f, py + BramaWys - .1f, z, z + .08f);
        }
        b.BoxMinMax(T.czern, BramaX - sx - .08f, BramaX + sx + .08f, py + BramaWys, py + BramaWys + bh, zc - half - sw - .08f, zc + half + sw + .08f);
        foreach (var (fx, yaw) in new[] { (BramaX + sx + .09f, 90f), (BramaX - sx - .09f, -90f) })
        {
            Znak(b, T.zloto, new Vector3(fx, py + BramaWys + .98f, zc), yaw, 1.1f);
            BraxChampionsLetters3D.Text(b, T.biel, T.czern, "BRAXHORN", new Vector3(fx, py + BramaWys + .46f, zc), yaw, .4f, .04f, .22f, 0f);
            BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "QUAD PARK", new Vector3(fx, py + BramaWys + .14f, zc), yaw, .2f, .03f, .4f, 0f);
        }
    }

    // ---------------------------------------------------------------- the main hall (office)
    static void Hala(BraxChampionsMeshBatch b, float y)
    {
        float yf = y + Posadzka, yd = y + TH, ys = yd - .45f, yg = y + Szklo;
        b.BoxMinMax(terrazzo, BX0 + .2f, BX1 - .02f, y - .05f, yf, HZ0 + .02f, HZ1 - .2f);                           // the floor
        b.BoxMinMax(deski, BX0 + .2f, BX1 - .05f, ys - .03f, ys, HZ0 + .05f, HZ1 - .2f);                             // the timber ceiling
        // the roof slab (the terrace's deck on it), its black edge
        Mur(b, T.czern, BX0, BX1, yd - .4f, yd - .05f, HZ0, HZ1);
        // the front (east): glass to 3.1 m, the entrance on the aisle's axis, the black fascia over it with the name
        float d0 = DrzwiZ - DrzwiW * .5f, d1 = DrzwiZ + DrzwiW * .5f;
        SzkloZ(b, BX1 - .06f, HZ0 + .3f, d0, yf, yg, 2.1f);
        SzkloZ(b, BX1 - .06f, d1, HZ1 - .3f, yf, yg, 2.1f);
        b.BoxMinMax(T.czern, BX1 - .15f, BX1 - .01f, y + DrzwiH, yg + .08f, d0, d1);                                // the door's head
        W.KolizjaMM((BX1 - .15f) * K, BX1 * K, (y + DrzwiH) * K, yg * K, d0 * K, d1 * K);
        b.BoxMinMax(szkloKlubu, BX1 - .14f, BX1 - .11f, yf, y + DrzwiH, d0 - 1.1f, d0 + .1f);                       // the leaves slid open
        b.BoxMinMax(szkloKlubu, BX1 - .14f, BX1 - .11f, yf, y + DrzwiH, d1 - .1f, d1 + 1.1f);
        foreach (float zc in new[] { HZ0, HZ1 - .3f }) Mur(b, elewacja, BX1 - .3f, BX1, y, yg + .08f, zc, zc + .3f);   // the front's end piers
        b.BoxMinMax(elewacja, BX1 - .3f, BX1, yg + .08f, yd - .4f, HZ0, HZ1);                                       // the fascia
        BraxChampionsLetters3D.Text(b, T.biel, T.czern, "BRAXHORN", new Vector3(BX1 + .01f, yg + .24f, DrzwiZ), 90f, .42f, .04f, .22f, 0f);
        Znak(b, T.zloto, new Vector3(BX1 + .02f, yg + .74f, DrzwiZ), 90f, .8f);
        // the entrance canopy: a black box 2.4 m out, its timber soffit; two planters either side of the door
        b.BoxMinMax(T.czern, BX1, BX1 + 2.4f, y + 2.68f, y + 2.88f, d0 - 1.2f, d1 + 1.2f);
        b.BoxMinMax(deski, BX1 + .05f, BX1 + 2.35f, y + 2.65f, y + 2.68f, d0 - 1.15f, d1 + 1.15f);
        Donica(b, BX1 + .9f, y + .03f, d0 - 1.9f); Donica(b, BX1 + .9f, y + .03f, d1 + 1.9f);
        // the south end (to the start straight): glass too; the back (west) and the north wall: black cladding
        SzkloX(b, HZ0 + .06f, BX0 + .3f, BX1 - .3f, yf, yg, 2.07f);
        b.BoxMinMax(elewacja, BX0 + .3f, BX1 - .3f, yg + .08f, yd - .4f, HZ0, HZ0 + .3f);
        Mur(b, elewacja, BX0, BX0 + .3f, y, yd - .4f, HZ0, HZ1);
        Mur(b, elewacja, BX0 + .3f, BX1 - .3f, y, yd - .4f, HZ1 - .3f, HZ1);
        b.BoxMinMax(elewacja, BX0 + .3f, BX0 + .33f, yf, ys - .03f, HZ0 + .3f, HZ1 - .3f);                           // the back wall inside: black as outside
        b.BoxMinMax(elewacja, BX0 + .33f, BX1 - .3f, yf, ys - .03f, HZ1 - .33f, HZ1 - .3f);                          // the north wall inside
        // inside: the reception - a marble-topped teak desk facing the door, the brand wall behind it (teak slats on black,
        // BRAXHORN and the mark in gold)
        float rx = -70.2f;
        Mur(b, teak, rx - .35f, rx + .35f, yf, yf + 1.02f, DrzwiZ - 2.4f, DrzwiZ + 2.4f);
        b.BoxMinMax(marmur, rx - .45f, rx + .42f, yf + 1.02f, yf + 1.07f, DrzwiZ - 2.5f, DrzwiZ + 2.5f);
        float wx = -72.6f;
        Mur(b, T.czern, wx - .12f, wx, yf, ys - .03f, DrzwiZ - 3.6f, DrzwiZ + 3.6f);
        for (float z = DrzwiZ - 3.55f; z < DrzwiZ + 3.5f; z += .14f) b.BoxMinMax(teak, wx, wx + .04f, yf, ys - .03f, z, z + .07f);
        BraxChampionsLetters3D.Text(b, T.biel, T.czern, "BRAXHORN", new Vector3(wx + .05f, yf + 1.9f, DrzwiZ), 90f, .34f, .03f, .2f, 0f);
        Znak(b, T.zloto, new Vector3(wx + .06f, yf + 2.35f, DrzwiZ), 90f, .8f);
        W.Akcja("tor_kladow_recepcja", "RECEPCJA QUAD PARKU", "Witamy w BRAXHORN QUAD PARK. Kłady stoją w garażu i w wypożyczalni obok - wsiadaj i jedź na tor. Taras VIP: schodami w drewnianej wieży.",
                new Vector3(rx + 1.3f, yf, DrzwiZ) * K);
        // the lounge (the hall's north part, by the front glass): two sofas facing each other, two armchairs, a marble table, a rug;
        // by the south glass two armchairs facing the track
        float lz = 955.5f, lx = -68.5f;
        b.BoxMinMax(plotno, lx - 2.4f, lx + 2.4f, yf, yf + .012f, lz - 2f, lz + 2f);
        Sofa(b, new Vector3(lx, yf + .012f, lz + 1.35f), 0f, 2.1f);
        Sofa(b, new Vector3(lx, yf + .012f, lz - 1.35f), 180f, 2.1f);
        foreach (float sx in new[] { -1f, 1f }) Sofa(b, new Vector3(lx + sx * 2f, yf + .012f, lz), sx < 0 ? -90f : 90f, .85f);
        b.BoxMinMax(teak, lx - .55f, lx + .55f, yf + .012f, yf + .3f, lz - .35f, lz + .35f);
        b.BoxMinMax(marmur, lx - .6f, lx + .6f, yf + .3f, yf + .34f, lz - .4f, lz + .4f);
        W.KolizjaMM((lx - .6f) * K, (lx + .6f) * K, yf * K, (yf + .34f) * K, (lz - .4f) * K, (lz + .4f) * K);
        Sofa(b, new Vector3(-68.6f, yf, HZ0 + 2.2f), 0f, .85f); Sofa(b, new Vector3(-66.9f, yf, HZ0 + 2.2f), 0f, .85f);
        // a waiting bench and plants by the north wall; plants at the glass corners
        Sofa(b, new Vector3(-68f, yf, HZ1 - .85f), 0f, 2.1f);
        Donica(b, -64.2f, yf, HZ1 - 1f, .7f, 1.5f); Donica(b, -64.2f, yf, HZ0 + 1f, .7f, 1.5f); Donica(b, -74.6f, yf, HZ0 + 1f, .7f, 1.5f);
        foreach (float z in new[] { lz, DrzwiZ, HZ0 + 2.5f }) W.Lampa("TOR DO KŁADÓW | hala: lampa", new Vector3(-68.5f, ys - .3f, z) * K, 1.2f, 10f * K, new Color(1f, .9f, .76f));
        W.Lampa("TOR DO KŁADÓW | wejście: lampa pod daszkiem", new Vector3(BX1 + 1.2f, y + 2.4f, DrzwiZ) * K, 1.1f, 7f * K, new Color(1f, .88f, .7f));
    }

    // ---------------------------------------------------------------- the VIP terrace on the hall's roof
    static void Taras(BraxChampionsMeshBatch b, float yd)
    {
        float xm = (BX0 + BX1) * .5f;
        b.Box(deski, new Vector3(xm, yd - .025f, (HZ0 + HZ1) * .5f), new Vector3(BX1 - BX0 - .04f, .05f, HZ1 - HZ0 - .04f), Quaternion.identity, false);
        // the glass balustrade with its teak handrail: all round but the stairs' landing (the north edge's west 4 m)
        float hr = yd + Balustrada;
        void Odcinek(float x0, float x1, float z0, float z1, bool wzdluzX)
        {
            if (wzdluzX) b.BoxMinMax(szklo, x0 + .05f, x1 - .05f, yd, hr - .06f, (z0 + z1) * .5f - .01f, (z0 + z1) * .5f + .01f);
            else b.BoxMinMax(szklo, (x0 + x1) * .5f - .01f, (x0 + x1) * .5f + .01f, yd, hr - .06f, z0 + .05f, z1 - .05f);
            b.BoxMinMax(teak, x0, x1, hr - .06f, hr, z0, z1);
            W.Kolizja(new Vector3((x0 + x1) * .5f, yd + Balustrada * .5f, (z0 + z1) * .5f) * K, new Vector3(Mathf.Max(x1 - x0, .1f), Balustrada, Mathf.Max(z1 - z0, .1f)) * K, Quaternion.identity);
        }
        Odcinek(BX0, BX1, HZ0, HZ0 + .08f, true);                                        // over the track
        Odcinek(BX1 - .08f, BX1, HZ0 + .08f, HZ1 - .12f, false);                                // over the car park
        Odcinek(BX0, BX0 + .08f, HZ0 + .08f, HZ1, false);                                // the back
        // (the north edge: the timber tower's wall east of the stairs' landing, the landing itself open)
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "VIP", new Vector3(BX1 + .01f, yd - .33f, HZ1 - 2.2f), 90f, .2f, .02f, .2f, 0f);
        // the pergola over the north half: a flat black roof 2.9 m over the deck on six slim columns, its soffit timber
        float pz0 = HZ0 + 11f, pz1 = HZ1 - .6f, px0 = BX0 + .5f, px1 = BX1 - .5f, yp = yd + 2.9f;
        b.BoxMinMax(T.czern, px0 - .3f, px1 + .3f, yp, yp + .28f, pz0 - .3f, pz1 + .3f);
        b.BoxMinMax(deski, px0 - .2f, px1 + .2f, yp - .04f, yp, pz0 - .2f, pz1 + .2f);
        foreach (float cx in new[] { px0, px1 })
            foreach (float cz in new[] { pz0, (pz0 + pz1) * .5f, pz1 })
            {
                b.BoxMinMax(T.czern, cx - .08f, cx + .08f, yd, yp - .04f, cz - .08f, cz + .08f);
                W.Kolizja(new Vector3(cx, yd + 1.45f, cz) * K, new Vector3(.16f, 2.9f, .16f) * K, Quaternion.identity);
            }
        // under it: two lounges - a sofa to the track, two armchairs facing each other, a marble coffee table
        Siedzisk = 0;
        foreach (float z in new[] { pz0 + 2.6f, pz1 - 2.4f })
        {
            Sofa(b, new Vector3(xm, yd, z + 1.3f), 0f, 2.1f); Siedzisk += 3;
            Sofa(b, new Vector3(xm - 1.9f, yd, z - .4f), -90f, .85f); Sofa(b, new Vector3(xm + 1.9f, yd, z - .4f), 90f, .85f); Siedzisk += 2;
            b.BoxMinMax(teak, xm - .55f, xm + .55f, yd, yd + .3f, z - .7f, z - .1f);
            b.BoxMinMax(marmur, xm - .6f, xm + .6f, yd + .3f, yd + .34f, z - .75f, z - .05f);
            W.Kolizja(new Vector3(xm, yd + .17f, z - .4f) * K, new Vector3(1.2f, .34f, .7f) * K, Quaternion.identity);
        }
        // the open south half: a lounge under a cantilever parasol, bar tables with stools along the glass over the track
        {
            float z = HZ0 + 6.2f;
            Sofa(b, new Vector3(xm - 1f, yd, z + 1.3f), 0f, 2.1f); Siedzisk += 3;
            Sofa(b, new Vector3(xm - 2.9f, yd, z - .4f), -90f, .85f); Sofa(b, new Vector3(xm + .9f, yd, z - .4f), 90f, .85f); Siedzisk += 2;
            b.BoxMinMax(teak, xm - 1.55f, xm - .45f, yd, yd + .3f, z - .7f, z - .1f);
            b.BoxMinMax(marmur, xm - 1.6f, xm - .4f, yd + .3f, yd + .34f, z - .75f, z - .05f);
            W.Kolizja(new Vector3(xm - 1f, yd + .17f, z - .4f) * K, new Vector3(1.2f, .34f, .7f) * K, Quaternion.identity);
            Parasol(b, new Vector3(xm + 3.6f, yd, z + 2.3f), new Vector3(xm - 1f, yd, z + .2f));
        }
        foreach (float x in new[] { -74f, -71f, -68f, -65f })
        {
            float z = HZ0 + .8f;
            b.Cylinder(T.czern, new Vector3(x, yd, z), .26f, .03f, 20);
            b.Cylinder(T.czern, new Vector3(x, yd + .03f, z), .045f, 1.0f, 10);
            b.BoxMinMax(marmur, x - .35f, x + .35f, yd + 1.03f, yd + 1.06f, z - .35f, z + .35f);
            W.Kolizja(new Vector3(x, yd + .53f, z) * K, new Vector3(.7f, 1.06f, .7f) * K, Quaternion.identity);
            foreach (float sx in new[] { -.38f, .38f })
            {
                var s = new Vector3(x + sx, yd, z + .62f);
                b.Cylinder(T.czern, s, .2f, .025f, 16);
                b.Cylinder(T.czern, s + Vector3.up * .025f, .03f, .69f, 8);
                b.RoundedBox(teak, s + Vector3.up * .74f, new Vector3(.42f, .05f, .42f), .015f);
                b.RoundedBox(boucle, s + Vector3.up * .785f, new Vector3(.4f, .04f, .4f), .015f);
                Siedzisk++;
            }
        }
        // planters with young pines at the corners over the car park and the track
        Donica(b, BX1 - .7f, yd, HZ0 + 2.6f, .9f, 2f); Donica(b, BX1 - .7f, yd, HZ0 + 9.6f, .9f, 2f); Donica(b, BX0 + .7f, yd, HZ0 + 2.6f, .9f, 2f);
        W.Lampa("TOR DO KŁADÓW | taras VIP: lampa pod pergolą", new Vector3(xm, yp - .4f, (pz0 + pz1) * .5f) * K, 1.1f, 9f * K, new Color(1f, .88f, .7f));
    }

    // ---------------------------------------------------------------- the timber tower with the stairs to the terrace
    static void Wieza(BraxChampionsMeshBatch b, float y)
    {
        float yd = y + TH, yw = y + WH;
        // its roof and its back wall; the front: teak slats from 2.7 m up (the way in under them), slat piers either side
        Mur(b, T.czern, BX0, BX1 + .15f, yw - .25f, yw, WZ0, WZ1);
        Mur(b, elewacja, BX0, BX0 + .3f, y, yw - .25f, WZ0, WZ1);
        b.BoxMinMax(T.czern, BX1 - .1f, BX1 + .05f, y + 2.7f, yw - .25f, WZ0, WZ1);
        for (float z = WZ0 + .04f; z < WZ1 - .05f; z += .16f) b.BoxMinMax(teak, BX1 + .05f, BX1 + .13f, y + 2.7f, yw - .25f, z, z + .08f);
        foreach (float zc in new[] { WZ0, WZ1 - .2f })
        {
            Mur(b, T.czern, BX1 - .1f, BX1 + .05f, y, y + 2.7f, zc, zc + .2f);
            b.BoxMinMax(teak, BX1 + .05f, BX1 + .13f, y, y + 2.7f, zc + .02f, zc + .09f); b.BoxMinMax(teak, BX1 + .05f, BX1 + .13f, y, y + 2.7f, zc + .11f, zc + .18f);
        }
        // the hall's wall beside the stairs carries on up as the tower's south side over the terrace; the rental's side to the north
        Mur(b, elewacja, BX0 + 4f, BX1, yd, yw - .25f, WZ0 - .12f, WZ0);
        Mur(b, elewacja, BX0, BX1, y + RH, yw - .25f, WZ1, WZ1 + .12f);
        Mur(b, elewacja, BX0, RX0, y + RH - .35f, y + RH, WZ1, WZ1 + .12f);
        // the stairs: teak treads on two black stringers, rising west from x -64.5 to the landing; the walk up a ramp collider
        float dl = (Stopni - 1) * Bieg, xt = SchodyX1 - dl, z0 = WZ0 + .2f, z1 = WZ1 - .2f;
        for (int k = 0; k < Stopni - 1; k++)
        {
            float top = y + (k + 1) * Stopien, x1 = SchodyX1 - k * Bieg, x0 = x1 - Bieg;
            b.BoxMinMax(teak, x0, x1 + .02f, top - .05f, top, z0 + .08f, z1 - .08f);
        }
        var dol = new Vector3(SchodyX1, y, 0f); var gora = new Vector3(xt, yd, 0f); var kier = (gora - dol).normalized; float dlug = (gora - dol).magnitude;
        var obr = Quaternion.LookRotation(kier, Vector3.up);
        foreach (float sz in new[] { z0 + .04f, z1 - .04f })
        {
            b.Box(T.czern, new Vector3((SchodyX1 + xt) * .5f, (y + yd) * .5f - .12f, sz), new Vector3(.08f, .3f, dlug), obr);
            b.Tube(T.stal, new Vector3(SchodyX1, y + .95f, sz), new Vector3(xt, yd + .95f, sz), .025f, 8);
        }
        var srodekRampy = new Vector3((SchodyX1 + xt) * .5f, (y + yd) * .5f, (z0 + z1) * .5f) - obr * Vector3.up * .05f;
        W.Kolizja(srodekRampy * K, new Vector3(z1 - z0, .1f, dlug) * K, obr);
        // the landing at the terrace's level (its slab), open to the terrace on its south side
        Mur(b, T.czern, BX0 + .3f, xt, yd - .4f, yd - .05f, WZ0, WZ1);
        b.BoxMinMax(deski, BX0 + .3f, xt, yd - .05f, yd, WZ0, WZ1);
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "TARAS VIP", new Vector3(BX1 + .14f, y + 3.1f, (WZ0 + WZ1) * .5f), 90f, .2f, .02f, .16f, WZ1 - WZ0 - .5f);
    }

    // ---------------------------------------------------------------- the rental
    static void Wypozyczalnia(BraxChampionsMeshBatch b, float y)
    {
        float yf = y + Posadzka, yr = y + RH, ys = yr - .4f, yg = y + 2.9f;
        b.BoxMinMax(terrazzo, RX0 + .2f, BX1 - .02f, y - .05f, yf, RZ0 + .12f, RZ1 - .2f);
        b.BoxMinMax(deski, RX0 + .2f, BX1 - .05f, ys - .03f, ys, RZ0 + .12f, RZ1 - .2f);
        Mur(b, T.czern, RX0, BX1, yr - .35f, yr, RZ0, RZ1);                                                          // the roof
        // the front: six glass bays, the two middle ones open (the quads' way out); the black fascia with the name
        float o0 = RZ0 + 2 * RModul, o1 = RZ0 + 4 * RModul;
        SzkloZ(b, BX1 - .06f, RZ0 + .12f, RZ0 + 6 * RModul - .12f, yf, yg, (6 * RModul - .24f) / 6f, o0, o1, 2.75f);
        b.BoxMinMax(elewacja, BX1 - .3f, BX1, yg + .08f, yr - .35f, RZ0 + .12f, RZ1 - .3f);
        Mur(b, elewacja, BX0, BX1, y, yr - .35f, RZ0, RZ0 + .12f);                                                   // the south wall (the stairs' side)
        BraxChampionsLetters3D.Text(b, T.biel, T.czern, "WYPOŻYCZALNIA KŁADÓW", new Vector3(BX1 + .01f, yg + .22f, (RZ0 + RZ1) * .5f), 90f, .3f, .03f, .2f, RZ1 - RZ0 - 2f);
        // the back and the north wall: black cladding outside, teak inside
        Mur(b, elewacja, RX0, RX0 + .3f, y, yr - .35f, RZ0 + .12f, RZ1);
        Mur(b, elewacja, RX0 + .3f, BX1, y, yr - .35f, RZ1 - .3f, RZ1);
        b.BoxMinMax(teak, RX0 + .3f, RX0 + .33f, yf, ys - .03f, RZ0 + .12f, RZ1 - .3f);
        b.BoxMinMax(teak, RX0 + .33f, BX1 - .1f, yf, ys - .03f, RZ1 - .33f, RZ1 - .3f);
        // the helmet wall (the back): three rows of six on steel shelves; the riding jackets on a rail by the north wall
        for (int i = 0; i < 18; i++) Kask(b, i + i / 6, RX0 + .34f, yf + 1.0f + (i / 6) * .6f, RZ0 + 2.2f + (i % 6) * 1.25f);
        float jz = RZ1 - .75f;
        b.Tube(T.stal, new Vector3(RX0 + 1.2f, yf + 1.7f, jz), new Vector3(BX1 - 2.2f, yf + 1.7f, jz), .02f, 8);
        foreach (float px in new[] { RX0 + 1.2f, BX1 - 2.2f }) b.Cylinder(T.stal, new Vector3(px, yf, jz), .025f, 1.7f, 8);
        int nk = 0;
        for (float x = RX0 + 1.6f; x < BX1 - 2.5f; x += .55f)
        {
            var kurtka = BraxChampionsHarbour.Surface("tor_kladow_kurtka_" + (nk % 6), Color.Lerp(kolory[nk % 6], new Color(.06f, .06f, .07f), .45f), .7f, 0f);
            b.RoundedBox(kurtka, new Vector3(x, yf + 1.28f, jz), new Vector3(.12f, .75f, .5f), .05f);
            b.RoundedBox(T.czern, new Vector3(x, yf + 1.2f, jz - .32f), new Vector3(.1f, .6f, .16f), .04f);            // a sleeve
            nk++;
        }
        W.KolizjaMM((RX0 + 1.2f) * K, (BX1 - 2.2f) * K, yf * K, (yf + 1.75f) * K, (jz - .4f) * K, (jz + .3f) * K);
        // the counter (south part): teak, a marble top; a screen on it
        float cz = RZ0 + 1.6f;
        Mur(b, teak, -73f, -68.5f, yf, yf + 1.02f, cz - .3f, cz + .3f);
        b.BoxMinMax(marmur, -73.1f, -68.4f, yf + 1.02f, yf + 1.07f, cz - .38f, cz + .38f);
        b.BoxMinMax(T.czern, -71.2f, -70.6f, yf + 1.07f, yf + 1.5f, cz - .02f, cz + .02f);
        W.Akcja("tor_kladow_wypozyczalnia", "WYPOŻYCZALNIA KŁADÓW", "Kask z półki, kurtka z wieszaka - i na tor. Kłady 5 i 6 stoją tu w wejściu, 1-4 w garażu obok.", new Vector3(-70.8f, yf, cz + 1.2f) * K);
        // the two quads in the open front (5, 6), on rubber mats
        for (int i = 0; i < 2; i++)
        {
            float zq = o0 + RModul * (.5f + i), xq = BX1 - 2.6f;
            b.BoxMinMax(guma, xq - 1.4f, xq + 1.5f, yf, yf + .012f, zq - 1f, zq + 1f);
            miejsca[4 + i] = new Vector3(xq, yf + .012f, zq);
        }
        foreach (float z in new[] { RZ0 + 4f, RZ1 - 4.5f }) W.Lampa("TOR DO KŁADÓW | wypożyczalnia: lampa", new Vector3(-69f, ys - .3f, z) * K, 1.2f, 9f * K, new Color(1f, .9f, .76f));
    }

    // ---------------------------------------------------------------- the garage
    static void Garaz(BraxChampionsMeshBatch b, float y)
    {
        float yf = y + Posadzka, yr = y + GH;
        Mur(b, T.czern, GX0, BX1 + .25f, yr - .35f, yr, GZ0, GZ1);                                                   // the roof, 25 cm over the doors
        Mur(b, elewacja, GX0, GX0 + .3f, y, yr - .35f, GZ0, GZ1);                                                    // the back
        foreach (float zc in new[] { GZ0, GZ1 - .3f }) Mur(b, elewacja, GX0 + .3f, BX1 - .3f, y, yr - .35f, zc, zc + .3f);   // the ends
        b.BoxMinMax(guma, GX0 + .3f, BX1 - .02f, y - .05f, yf, GZ0 + .3f, GZ1 - .3f);
        b.BoxMinMax(elewacja, BX1 - .3f, BX1, y + BramaH + .45f, yr - .35f, GZ0, GZ1);                               // the band over the doors
        for (int i = 0; i < 4; i++)
        {
            float z0 = GZ0 + i * GModul, zc = z0 + GModul * .5f, d0 = zc - BramaW * .5f, d1 = zc + BramaW * .5f;
            // the piers either side of the door; the wall between the bays (full height)
            if (i == 0) Mur(b, elewacja, BX1 - .3f, BX1, y, y + BramaH + .45f, z0, d0);
            float nastepny = i < 3 ? zc + GModul - BramaW * .5f : GZ1;
            Mur(b, elewacja, BX1 - .3f, BX1, y, y + BramaH + .45f, d1, nastepny);
            if (i < 3) Mur(b, elewacja, GX0 + .3f, BX1 - .3f, y, yr - .35f, z0 + GModul - .08f, z0 + GModul + .08f);
            // the door rolled up: its steel box over the opening, the guide rails, the curtain's bottom lath showing
            b.BoxMinMax(T.stal, BX1 - .32f, BX1 - .02f, y + BramaH, y + BramaH + .45f, d0, d1);
            W.KolizjaMM((BX1 - .32f) * K, BX1 * K, (y + BramaH) * K, (y + BramaH + .45f) * K, d0 * K, d1 * K);
            foreach (float zr in new[] { d0, d1 - .06f }) b.BoxMinMax(T.stal, BX1 - .12f, BX1 - .04f, yf, y + BramaH, zr, zr + .06f);
            b.BoxMinMax(T.czern, BX1 - .1f, BX1 - .06f, y + BramaH - .12f, y + BramaH, d0 + .06f, d1 - .06f);
            BraxChampionsLetters3D.Text(b, T.zloto, T.czern, (i + 1).ToString(), new Vector3(BX1 + .01f, y + BramaH + .62f, zc), 90f, .3f, .03f, .14f, 0f);
            // the lamp over the door (a black fitting), a warm point in the bay
            b.BoxMinMax(T.czern, BX1, BX1 + .25f, y + BramaH + .5f, y + BramaH + .58f, zc - .3f, zc + .3f);
            W.Lampa("TOR DO KŁADÓW | garaż: lampa boksu " + (i + 1), new Vector3(BX1 - 4f, yr - .8f, zc) * K, 1.1f, 7f * K, new Color(1f, .88f, .7f));
            // inside: the bay's number on the back wall, a steel tool shelf
            BraxChampionsLetters3D.Text(b, T.zloto, T.czern, (i + 1).ToString(), new Vector3(GX0 + .31f, yf + 1.9f, zc), 90f, .5f, .03f, .14f, 0f);
            b.BoxMinMax(T.stal, GX0 + .3f, GX0 + .8f, yf + .9f, yf + .94f, zc - 1.4f, zc + 1.4f);
            b.BoxMinMax(T.stal, GX0 + .3f, GX0 + .8f, yf, yf + .9f, zc - 1.42f, zc - 1.38f); b.BoxMinMax(T.stal, GX0 + .3f, GX0 + .8f, yf, yf + .9f, zc + 1.38f, zc + 1.42f);
            miejsca[i] = new Vector3(BX1 - 3.4f, yf, zc);
        }
        // steel bollards before the piers (orange bands): the doors' corners guarded
        for (int i = 0; i <= 4; i++)
        {
            float z = Mathf.Clamp(GZ0 + i * GModul, GZ0 + .3f, GZ1 - .3f), x = BX1 + .6f;
            b.Cylinder(T.stal, new Vector3(x, y, z), .07f, .95f, 12);
            b.Cylinder(T.pomarancz, new Vector3(x, y + .7f, z), .075f, .12f, 12);
            W.Kolizja(new Vector3(x, y + .48f, z) * K, new Vector3(.16f, .95f, .16f) * K, Quaternion.identity);
        }
        BraxChampionsLetters3D.Text(b, T.biel, T.czern, "GARAŻ", new Vector3(BX1 + .26f, yr - .28f, (GZ0 + GZ1) * .5f), 90f, .2f, .02f, .3f, 0f);
    }

    /// <summary>A teak seat (a sofa of len m or an armchair), its back away from where it faces (yaw 0: facing -z), bouclé
    /// cushions: 85 cm deep, the seat 44 cm up, the back 80 cm, 10 cm teak arms.</summary>
    internal static void Sofa(BraxChampionsMeshBatch b, Vector3 c, float yaw, float len)
    {
        var q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float yy, float z) => c + q * new Vector3(x, yy, z);
        float hw = len * .5f;
        b.Box(teak, P(0f, .2f, 0f), new Vector3(len, .16f, .85f), q);                                   // the frame
        foreach (float sx in new[] { -1f, 1f })
        {
            b.Box(teak, P(sx * (hw - .05f), .36f, 0f), new Vector3(.1f, .48f, .85f), q);                // the arms
            foreach (float sz in new[] { -1f, 1f }) b.Box(teak, P(sx * (hw - .08f), .06f, sz * .34f), new Vector3(.08f, .12f, .08f), q);   // the feet
        }
        b.RoundedBox(boucle, P(0f, .36f, -.06f), new Vector3(len - .22f, .16f, .66f), .04f, q);         // the seat cushion
        b.RoundedBox(boucle, P(0f, .62f, .31f), new Vector3(len - .22f, .4f, .16f), .05f, q);           // the back cushion
        b.Box(teak, P(0f, .55f, .395f), new Vector3(len - .2f, .5f, .06f), q);                         // the back's teak
        W.Kolizja(P(0f, .4f, 0f) * K, new Vector3(len, .8f, .85f) * K, q);
    }

    /// <summary>A 3 x 3 m cantilever parasol: its weighted base and pole at p, the arm over to the canopy's centre c.</summary>
    static void Parasol(BraxChampionsMeshBatch b, Vector3 p, Vector3 c)
    {
        b.BoxMinMax(T.czern, p.x - .45f, p.x + .45f, p.y, p.y + .08f, p.z - .45f, p.z + .45f);
        b.Cylinder(T.czern, p + Vector3.up * .08f, .045f, 2.82f, 10);
        var szczyt = new Vector3(c.x, p.y + 2.85f, c.z); var ramie = new Vector3(p.x, p.y + 2.88f, p.z);
        b.Tube(T.czern, ramie, szczyt + Vector3.up * .03f, .035f, 8);
        float e = 1.5f, ye = p.y + 2.55f;
        var r = new[] { new Vector3(c.x - e, ye, c.z - e), new Vector3(c.x + e, ye, c.z - e), new Vector3(c.x + e, ye, c.z + e), new Vector3(c.x - e, ye, c.z + e) };
        for (int k = 0; k < 4; k++)
        {
            var a = r[k]; var d = r[(k + 1) % 4];
            b.Triangle(plotno, szczyt, d, a); b.Triangle(plotno, szczyt, a, d);                          // the canvas, both sides
            b.Quad(plotno, a, a - Vector3.up * .12f, d - Vector3.up * .12f, d); b.Quad(plotno, d, d - Vector3.up * .12f, a - Vector3.up * .12f, a);   // its valance
        }
        W.Kolizja(new Vector3(p.x, p.y + 1.45f, p.z) * K, new Vector3(.3f, 2.9f, .3f) * K, Quaternion.identity);
    }
}

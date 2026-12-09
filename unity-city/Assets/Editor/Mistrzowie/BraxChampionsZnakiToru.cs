using System.Collections.Generic;
using UnityEngine;
using T = BraxChampionsTorKladow;
using O = BraxChampionsOponyKladow;

/// <summary>THE QUAD TRACK'S DIRECTION SIGNS (owner 9.12.2026 11:28: "Jakieś oznakowanie, w którą stronę jechać, bo jak się
/// wypadnie z toru, to potem chyba nie wiadomo, w którą stronę jechać"; 12:15 after the track's review "rób dalej, rób jak
/// najlepiej"). What off-road courses put at their turns (course marking guides: the yellow and black directional arrow marks a
/// significant change of direction - a sharp turn; double-sided course markers: the right way on the face, the wrong way - a
/// cross - on the back): at every turn of 40 deg+ (the field, the start, the woods' bends and hairpins, the S-bends between the
/// field's bands) boards on the turn's OUTSIDE, where a rider coming at it looks - one for a turn under 100 deg, two under
/// 160, three round a hairpin - each turned to the line 15 m before it. A board 1.2 x 0.75 m (big enough to read from 50 m on
/// a phone), its foot 1 m over the ground and 0.9 m over the track's edge beside it (it stands below a raised track or a
/// berm), behind a tyre wall on its ledge, on a steel post: its face yellow lacquer with a black arrow pointing the way the
/// track turns, its back the bare aluminium panel (single-sided: in the S-bends and the woods' switchbacks a board's back faces
/// another part of the loop - a "wrong way" cross there showed a rider on the right way a cross; the wrong way is the HUD's).
/// No lettering (the region's rule against cheap letters, 10.11: an arrow is a picture). No colliders: course boards fold
/// under a quad, as the stakes do. Lacquers on Poly Haven's Leather White, as the track's orange stakes (owner 30.11: every surface a
/// material); the post the track's brushed steel.
/// And between them the CONES WITH THE WAY (owner 12:56: "I co jakiś czas powinien być jakiś pachołek stać z kierunkiem jazdy, wiesz
/// co chodzi, żeby się nie pomylić. A jak ktoś jedzie w złym kierunku, to zaraz będzie wiedział"): every 40 m along the loop, by
/// turns on its left and its right, just behind the stakes, an orange road cone (0.75 m, two white bands, a black rubber base) with
/// a small yellow board on its top turned ALONG the track, the black arrow on both its faces pointing the way the track runs - read
/// from the track's side (a rider coming back to it, the arrow tells him which way) and along it (against the arrows: the wrong
/// way); none within 20 m of a turn's board, on a tyre wall's ledge, by a log or in the ford, at the finish, the paddock, the lane
/// to the start.</summary>
public static class BraxChampionsZnakiToru
{
    public const float MinKat = 40f, TablicaW = 1.2f, TablicaH = .75f, Grubosc = .02f, Spod = 1f, NadTorem = .9f, Ramka = .02f;
    public const float ZaPoboczem = 1.6f, ZaOponami = 2.3f, Widz = 15f;   // past the shoulder; behind a wall (its 2.5 m ledge); the rider seeing it
    /// <summary>The boards: their foot, the way their face looks (to the rider coming), the turn left (else right), their
    /// board's lower edge over the foot.</summary>
    public static readonly List<(Vector3 p, Vector3 twarz, bool lewo, float spod)> Znaki = new List<(Vector3, Vector3, bool, float)>();
    public static int Ile, Zakretow, IlePacholkow;
    public const float PacholekCo = 40f, PacholekZa = .9f, OdTablic = 20f, PacholekH = .72f;
    /// <summary>The cones: their foot, the way the track runs there.</summary>
    public static readonly List<(Vector3 p, Vector3 kier)> Pacholki = new List<(Vector3, Vector3)>();

    /// <summary>The boards' places from the centre line alone (the ground only for their feet).</summary>
    public static List<(Vector3 p, Vector3 twarz, bool lewo, float spod)> Rozmiesc()
    {
        var o = T.Linia(); Znaki.Clear(); Zakretow = 0;
        foreach (var (a, b, sz, kat) in O.Zakrety())
        {
            if (kat < MinKat) continue;
            Zakretow++;
            bool lewo = o.kr[sz] > 0f; float u0 = lewo ? -1f : 1f;                     // the outside: right of a left turn
            int n = kat < 100f ? 1 : kat < 160f ? 2 : 3;
            // along the turn: the angle turned so far, each board where (k + 1/2) / n of it is done
            float sA = o.s[a], sB = o.s[b]; if (sB < sA) sB += o.dlugosc;
            for (int k = 0; k < n; k++)
            {
                float cel = kat * (k + .5f) / n, zrobione = 0f, s = sA;
                for (; s < sB; s += .5f)
                {
                    int j = T.Indeks(s);
                    zrobione += Mathf.Abs(o.kr[j]) * .5f * Mathf.Rad2Deg;
                    if (zrobione >= cel) break;
                }
                int i = T.Indeks(s);
                float off = O.Polka(i, u0) > .5f ? ZaOponami : ZaPoboczem;
                float u = u0 * (o.w[i] * .5f + T.Pobocze + off);
                var p = new Vector3(o.x[i] - o.tz[i] * u, 0f, o.z[i] + o.tx[i] * u);
                // never on another part of the loop (the S-bends, the woods' switchbacks): pulled in to 1 m past this shoulder
                if (OdInnych(p, s) < 1.5f) { u = u0 * (o.w[i] * .5f + T.Pobocze + 1f); p = new Vector3(o.x[i] - o.tz[i] * u, 0f, o.z[i] + o.tx[i] * u); if (OdInnych(p, s) < 1f) continue; }
                p.y = T.Grunt(p.x, p.z);
                // its face to the rider 15 m before it, on the centre line
                int r = T.Indeks(s - Widz);
                var twarz = new Vector3(o.x[r] - p.x, 0f, o.z[r] - p.z).normalized;
                // over the track's edge beside it (a raised track, a berm's lip): the rider sees it over them
                float spod = Mathf.Max(Spod, T.Tor(i, u0 * o.w[i] * .5f) + NadTorem - p.y);
                Znaki.Add((p, twarz, lewo, spod));
            }
        }
        return Znaki;
    }

    /// <summary>How far p is past the shoulder of the loop's parts more than 40 m from s along it.</summary>
    static float OdInnych(Vector3 p, float s)
    {
        var o = T.Linia(); float best = 1e9f;
        for (int j = 0; j < o.N; j += 4)
        {
            float ds = Mathf.Abs(o.s[j] - s); ds = Mathf.Min(ds, o.dlugosc - ds); if (ds < 40f) continue;
            float dx = p.x - o.x[j], dz = p.z - o.z[j], e = Mathf.Sqrt(dx * dx + dz * dz) - o.w[j] * .5f - T.Pobocze;
            if (e < best) best = e;
        }
        return best;
    }

    public static void Zbuduj(BraxChampionsMeshBatch b)
    {
        var zolty = BraxChampionsFoundation.SourceMaterial("tor_kladow_znak_zolty", "leather_white", .5f, new Color(1f, .8f, .04f));   // RAL 1023
        var czarny = BraxChampionsFoundation.SourceMaterial("tor_kladow_znak_czarny", "leather_white", .5f, new Color(.045f, .045f, .05f));
        Ile = 0;
        foreach (var (p, f, lewo, spod) in Rozmiesc())
        {
            var vr = Vector3.Cross(Vector3.up, -f).normalized;                       // the rider's right, looking at it
            var c = p + Vector3.up * (spod + TablicaH * .5f);
            // the board (a 2 cm aluminium panel, its edge the track's steel), its post behind it
            b.Box(T.stal, c, new Vector3(TablicaW, TablicaH, Grubosc), Quaternion.LookRotation(f));
            b.Cylinder(T.stal, p - f * (Grubosc * .5f + .04f) - Vector3.up * .3f, .035f, spod + TablicaH - .05f + .3f, 10);
            // the face: yellow, the black arrow pointing the turn's way
            var twarz = Obraz(b, c, vr, f, Grubosc * .5f + .002f, false);
            twarz(zolty, new[] { new Vector2(-TablicaW * .5f + Ramka, -TablicaH * .5f + Ramka), new Vector2(-TablicaW * .5f + Ramka, TablicaH * .5f - Ramka), new Vector2(TablicaW * .5f - Ramka, TablicaH * .5f - Ramka), new Vector2(TablicaW * .5f - Ramka, -TablicaH * .5f + Ramka) });
            var strzalka = Obraz(b, c, vr, f, Grubosc * .5f + .004f, lewo);
            const float W = TablicaW, H = TablicaH;
            strzalka(czarny, new[] { new Vector2(-.33f * W, -.11f * H), new Vector2(-.33f * W, .11f * H), new Vector2(.08f * W, .11f * H), new Vector2(.08f * W, -.11f * H) });
            strzalka(czarny, new[] { new Vector2(.055f * W, -.33f * H), new Vector2(.055f * W, .33f * H), new Vector2(.37f * W, 0f) });
            Ile++;
        }
        // the cones with the way between the turns' boards
        IlePacholkow = 0;
        foreach (var (p, kier) in RozmiescPacholki())
        {
            b.Box(czarny, p + Vector3.up * .015f, new Vector3(.38f, .03f, .38f), Quaternion.LookRotation(kier));      // the rubber base
            var stopa = p + Vector3.up * .03f;
            float R0 = .16f, R1 = .025f; float Rn(float h) => Mathf.Lerp(R0, R1, h / PacholekH);
            b.Cylinder(T.pomarancz, stopa, R0, PacholekH, 16, Quaternion.identity, true, false, R1);
            foreach (var (h0, h1) in new[] { (.30f, .40f), (.48f, .55f) })                                           // the white bands
                b.Cylinder(T.biel, stopa + Vector3.up * h0, Rn(h0) + .004f, h1 - h0, 16, Quaternion.identity, false, false, Rn(h1) + .004f);
            b.Cylinder(T.stal, stopa + Vector3.up * (PacholekH - .02f), .012f, .1f, 6);                              // the board's holder
            // the board along the track: both faces yellow, the arrow on each pointing the way the track runs
            const float W = .6f, H = .3f; var bok = Vector3.Cross(Vector3.up, kier).normalized;
            var c = stopa + Vector3.up * (PacholekH + .06f + H * .5f);
            b.Box(T.stal, c, new Vector3(W, H, .015f), Quaternion.LookRotation(bok));
            foreach (var f in new[] { bok, -bok })
            {
                var vr = Vector3.Cross(Vector3.up, -f).normalized; bool lustro = Vector3.Dot(kier, vr) < 0f;
                Obraz(b, c, vr, f, .0095f, false)(zolty, new[] { new Vector2(-W * .5f + .012f, -H * .5f + .012f), new Vector2(-W * .5f + .012f, H * .5f - .012f), new Vector2(W * .5f - .012f, H * .5f - .012f), new Vector2(W * .5f - .012f, -H * .5f + .012f) });
                var s2 = Obraz(b, c, vr, f, .0115f, lustro);
                s2(czarny, new[] { new Vector2(-.33f * W, -.11f * H), new Vector2(-.33f * W, .11f * H), new Vector2(.08f * W, .11f * H), new Vector2(.08f * W, -.11f * H) });
                s2(czarny, new[] { new Vector2(.055f * W, -.33f * H), new Vector2(.055f * W, .33f * H), new Vector2(.37f * W, 0f) });
            }
            IlePacholkow++;
        }
        Debug.Log("MISTRZOWIE_TOR_ZNAKI zakretow=" + Zakretow + " tablic=" + Ile + " pacholkow=" + IlePacholkow);
    }

    /// <summary>The cones' places: every 40 m along the loop, the sides by turns (after the turns' boards: kept 20 m off them).</summary>
    public static List<(Vector3 p, Vector3 kier)> RozmiescPacholki()
    {
        var o = T.Linia(); Pacholki.Clear(); int k = 0;
        for (float s = PacholekCo * .5f; s < o.dlugosc; s += PacholekCo, k++)
        {
            int i = T.Indeks(s); float u0 = k % 2 == 0 ? 1f : -1f;
            if (O.Polka(i, u0) > .1f) continue;                                                      // a tyre wall's ledge
            bool przeszkoda = false;
            foreach (var pr in T.Ulozone)
                if ((pr.typ == T.Typ.Klody || pr.typ == T.Typ.Brod) && s > pr.s0 - 4f && s < pr.s0 + pr.dl + 4f) przeszkoda = true;
            if (przeszkoda) continue;
            float u = u0 * (o.w[i] * .5f + T.Pobocze + PacholekZa);
            var p = new Vector3(o.x[i] - o.tz[i] * u, 0f, o.z[i] + o.tx[i] * u);
            if (Mathf.Abs(o.x[i] - T.MetaX) < 8f && o.z[i] > 905f) continue;                          // the finish line
            if (T.DoPaddocku(p.x, p.z) < 2f || T.DoWjazdu(p.x, p.z) < 2f) continue;                   // the paddock, the lane to the start
            if (OdInnych(p, s) < 1f) continue;
            bool blisko = false;
            foreach (var z in Znaki) if (new Vector2(z.p.x - p.x, z.p.z - p.z).magnitude < OdTablic) blisko = true;
            if (blisko) continue;
            p.y = T.Grunt(p.x, p.z);
            Pacholki.Add((p, new Vector3(o.tx[i], 0f, o.tz[i]).normalized));
        }
        return Pacholki;
    }

    /// <summary>Draws convex shapes given in the viewer's plane (x right, y up, clockwise as seen) on a board face: centre c,
    /// the viewer's right vr, the face's outward normal f, its depth before the centre; mirrored (x -> -x) for a left arrow.</summary>
    static System.Action<Material, Vector2[]> Obraz(BraxChampionsMeshBatch b, Vector3 c, Vector3 vr, Vector3 f, float glebokosc, bool lustro)
    {
        return (m, pts) =>
        {
            var w = new List<Vector3>();
            for (int k = 0; k < pts.Length; k++)
            {
                var q = pts[lustro ? pts.Length - 1 - k : k];                     // mirrored: the order reversed keeps it clockwise
                float x = lustro ? -q.x : q.x;
                w.Add(c + vr * x + Vector3.up * q.y + f * glebokosc);
            }
            if (w.Count == 4) b.Quad(m, w[0], w[1], w[2], w[3]);
            else for (int k = 1; k + 1 < w.Count; k++) b.Triangle(m, w[0], w[k], w[k + 1]);
        };
    }
}

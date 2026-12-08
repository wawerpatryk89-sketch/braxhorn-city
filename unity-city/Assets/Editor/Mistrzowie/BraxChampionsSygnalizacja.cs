using System.Collections.Generic;
using UnityEngine;

// MIASTO MISTRZÓW — SYGNALIZACJA ŚWIETLNA (właściciel 8.12.2026 22:03: "Na pewno trzeba uwzględnić tak, latarnie światła, znaki
// na ulicach").
//
// Every junction of the street grid with three or more approaches (sygnalizacja_ulic.py through Infrastructure.json `signals`:
// the six crossroads inside the city and the ten T-junctions on its edges; the four corners of the city are bends without
// lights). On each approach, as the estate's signals (BraxClaudeOsiedleSygnalizacja, the owner's "Urban City" picture):
//  - the stop line P-14 on the approach's lanes 26 from the junction's middle (painted by build_infrastructure, cut at the
//    tram rails like the zebras);
//  - a galvanised pole on the right, past the end of the zebra's ramp, 0.37 behind the kerb (PoleAlong / PoleSide - the
//    street lamps begin 27 from the junction, ~7 m away): a 3 x 200 mm signal head on the pole (bottom edge 2.2 m) and a
//    second one over the carriageway on a 6 m mast arm, both with black backing boards and white borders and a visor over
//    each lens; a pedestrian head on the pole looking across the road and a yellow push button towards the zebra;
//  - on the left (the side traffic leaves by) a 3 m pole with the pedestrian head for the other end of the zebra.
// The lenses of a junction are one small mesh per function (red / amber / green of the x axis and of the z axis, the red and
// the green men) and BraxSwiatloDrogowe swaps their material (lit / dark) through the city's one cycle (BraxTrafficCycle: the
// axes in turn, then all red and the pedestrians), every junction a few seconds off the next. Its stop zones hold the cars
// and walkers that use BraxStrefyZatrzymania. Sizes in metres / K (plan units).
public static class BraxChampionsSygnalizacja
{
    static float K => BraxClaudeOsiedle.K;
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Sygnalizacja";
    public const float PoleAlong = 25.3f, PoleSide = 10.55f, StopAlong = 26f, Y = .16f;
    public const float PrzesuniecieFazy = 7f;                 // s between one junction's cycle and the next one's
    static Material slup, czarny, szyba, bialy, zolty, czW, czO, zoW, zoO, ziW, ziO;
    public static int Skrzyzowan, Wlotow, GlowicPojazdy, GlowicPiesi, Slupow;

    static float M(float metry) => metry / K;

    static void Materialy()
    {
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        if (slup) return;
        slup = BraxChampionsHarbour.Surface("sygnalizacja_slup_ocynk", new Color(.58f, .60f, .62f), .45f, .75f);
        czarny = BraxChampionsHarbour.Surface("sygnalizacja_czarny_lakier", new Color(.035f, .035f, .04f), .55f, .25f);
        szyba = BraxChampionsHarbour.Surface("sygnalizacja_okno_ciemne", new Color(.02f, .02f, .025f), .9f, .1f);
        bialy = BraxChampionsHarbour.Surface("sygnalizacja_obwodka_biala", new Color(.92f, .92f, .90f), .5f, 0f);
        zolty = BraxChampionsHarbour.Surface("sygnalizacja_przycisk_zolty", new Color(.92f, .72f, .08f), .5f, .1f);
        czW = BraxChampionsHarbour.Surface("sygnalizacja_czerwone_swieci", new Color(1f, .07f, .04f), .2f, 0f, new Color(4f, .28f, .16f));
        czO = BraxChampionsHarbour.Surface("sygnalizacja_czerwone_zgaszone", new Color(.20f, .03f, .02f), .2f, 0f);
        zoW = BraxChampionsHarbour.Surface("sygnalizacja_zolte_swieci", new Color(1f, .6f, .04f), .2f, 0f, new Color(4f, 2.4f, .16f));
        zoO = BraxChampionsHarbour.Surface("sygnalizacja_zolte_zgaszone", new Color(.22f, .13f, .02f), .2f, 0f);
        ziW = BraxChampionsHarbour.Surface("sygnalizacja_zielone_swieci", new Color(.1f, 1f, .45f), .2f, 0f, new Color(.4f, 4f, 1.8f));
        ziO = BraxChampionsHarbour.Surface("sygnalizacja_zielone_zgaszone", new Color(.02f, .18f, .08f), .2f, 0f);
    }

    sealed class Szkla { public readonly BraxChampionsMeshBatch czA = new BraxChampionsMeshBatch(), zoA = new BraxChampionsMeshBatch(), ziA = new BraxChampionsMeshBatch(),
        czB = new BraxChampionsMeshBatch(), zoB = new BraxChampionsMeshBatch(), ziB = new BraxChampionsMeshBatch(), pCz = new BraxChampionsMeshBatch(), pZi = new BraxChampionsMeshBatch(); }

    public static Transform Zbuduj(Transform parent, BraxChampionsInfrastructure.SignalJunction[] skrzyzowania)
    {
        Materialy(); BraxChampionsMeshBatch.Folder(Folder);
        Skrzyzowan = Wlotow = GlowicPojazdy = GlowicPiesi = Slupow = 0;
        var root = new GameObject("MIASTO MISTRZÓW | SYGNALIZACJA ŚWIETLNA (owner 8.12)").transform; root.SetParent(parent, false);
        foreach (var j in skrzyzowania)
        {
            if (j.approaches == null || j.approaches.Length < 3) { BraxBuildQuality.Warn("DO POPRAWKI SYGNALIZACJA " + j.x + "," + j.z + ": mniej niż 3 wloty"); continue; }
            Skrzyzowanie(root, j);
        }
        Debug.Log("MISTRZOWIE_SYGNALIZACJA junctions=" + Skrzyzowan + " approaches=" + Wlotow + " vehicleHeads=" + GlowicPojazdy + " pedestrianHeads=" + GlowicPiesi
                  + " poles=" + Slupow + " (BraxSwiatloDrogowe, BraxTrafficCycle; stop lines painted by build_infrastructure)");
        return root;
    }

    static void Skrzyzowanie(Transform root, BraxChampionsInfrastructure.SignalJunction j)
    {
        var g = new GameObject("sygnalizacja " + j.x.ToString("0") + "," + j.z.ToString("0")).transform; g.SetParent(root, false);
        var kol = new GameObject("kolizje").transform; kol.SetParent(g, false);
        var b = new BraxChampionsMeshBatch(); var s = new Szkla();
        var stopS = new List<Vector3>(); var stopK = new List<Vector3>(); var stopO = new List<int>();
        var pS = new List<Vector3>(); var pK = new List<Vector3>();
        var J = new Vector3(j.x, 0f, j.z);
        foreach (var a in j.approaches)
        {
            var d = new Vector3(a.dx, 0f, a.dz).normalized;            // the direction of travel towards the junction
            var r = new Vector3(d.z, 0f, -d.x);                        // the driver's right
            int os = Mathf.Abs(d.x) > .5f ? 0 : 1;
            var u = J - d * PoleAlong;
            var P = u + r * PoleSide + Vector3.up * Y;                // the drivers' pole
            var Q = u - r * PoleSide + Vector3.up * Y;                // the walkers' pole across the road
            var doKierowcow = -d;
            // ---- the drivers' pole with its mast arm over the lanes
            Slup(b, kol, P, M(6.3f), M(.085f));
            var ramieKon = P + Vector3.up * M(6.0f) - r * (PoleSide - 5.0f);
            b.Tube(slup, P + Vector3.up * M(6.0f), ramieKon, M(.055f), 10);
            b.Tube(slup, P + Vector3.up * M(5.25f), Vector3.Lerp(P + Vector3.up * M(6.0f), ramieKon, .45f), M(.03f), 8);
            b.Cylinder(czarny, ramieKon - Vector3.up * M(.06f), M(.02f), M(.06f), 6, Quaternion.identity, false, false);
            GlowicaPojazdy(b, ramieKon - Vector3.up * M(.6f + .06f), doKierowcow, os, s);
            // ... and its own head at the kerb (the bracket and the board in front of the pole, nothing cuts it)
            b.Box(slup, P + doKierowcow * M(.1f) + Vector3.up * M(2.75f), new Vector3(M(.06f), M(.5f), M(.16f)), Quaternion.LookRotation(doKierowcow));
            GlowicaPojazdy(b, P + doKierowcow * (M(.085f) + M(.03f) + M(.205f)) + Vector3.up * M(2.75f), doKierowcow, os, s);
            // pedestrian head looking across the road, push button towards the zebra
            GlowicaPiesi(b, P - r * (M(.085f) + M(.03f) + M(.2f)) + Vector3.up * M(2.45f), -r, s);
            Przycisk(b, P + d * M(.12f) + Vector3.up * M(1.1f), d);
            // ---- the walkers' pole on the left
            Slup(b, kol, Q, M(3.0f), M(.06f));
            GlowicaPiesi(b, Q + r * (M(.06f) + M(.03f) + M(.2f)) + Vector3.up * M(2.45f), r, s);
            Przycisk(b, Q + d * M(.10f) + Vector3.up * M(1.1f), d);
            // stop zones: cars before the stop line on the approach lanes, walkers at both ends of the zebra
            stopS.Add((J - d * (StopAlong + 2.5f) + r * 5f) * K); stopK.Add(d); stopO.Add(os);
            pS.Add((J - d * 22f + r * 10.4f) * K); pK.Add(-r);
            pS.Add((J - d * 22f - r * 10.4f) * K); pK.Add(r);
            Wlotow++;
        }
        b.Build(g, "sygnalizacja " + j.x.ToString("0") + "," + j.z.ToString("0") + " | słupy i sygnalizatory", Folder, true);
        var sw = g.gameObject.AddComponent<BraxSwiatloDrogowe>();
        Renderer R(BraxChampionsMeshBatch m, string nazwa) => m.Empty ? null : m.Build(g, nazwa, Folder, false).GetComponentInChildren<MeshRenderer>();
        sw.czerwoneA = R(s.czA, "szkła czerwone (oś x)"); sw.zolteA = R(s.zoA, "szkła żółte (oś x)"); sw.zieloneA = R(s.ziA, "szkła zielone (oś x)");
        sw.czerwoneB = R(s.czB, "szkła czerwone (oś z)"); sw.zolteB = R(s.zoB, "szkła żółte (oś z)"); sw.zieloneB = R(s.ziB, "szkła zielone (oś z)");
        sw.pieszyCzerwony = R(s.pCz, "ludziki czerwone"); sw.pieszyZielony = R(s.pZi, "ludziki zielone");
        sw.czerwonyWl = czW; sw.czerwonyWyl = czO; sw.zoltyWl = zoW; sw.zoltyWyl = zoO; sw.zielonyWl = ziW; sw.zielonyWyl = ziO;
        sw.ludzikCzerwonyWl = czW; sw.ludzikCzerwonyWyl = czO; sw.ludzikZielonyWl = ziW; sw.ludzikZielonyWyl = ziO;
        sw.stopSrodek = stopS.ToArray(); sw.stopKierunek = stopK.ToArray(); sw.stopOs = stopO.ToArray();
        sw.pieszySrodek = pS.ToArray(); sw.pieszyKierunek = pK.ToArray();
        sw.stopPromien = 10f; sw.pieszyPromien = 1.8f;
        sw.przesuniecie = Skrzyzowan * PrzesuniecieFazy;
        Skrzyzowan++;
    }

    // galvanised pole: base plate, collar, shaft, black cap; a collider
    static void Slup(BraxChampionsMeshBatch b, Transform kol, Vector3 p, float h, float r)
    {
        b.Cylinder(slup, p, r * 2.2f, M(.05f), 12, Quaternion.identity, true, false);
        b.Cylinder(slup, p + Vector3.up * M(.05f), r * 1.35f, M(.35f), 12, Quaternion.identity, true, false);
        b.Cylinder(slup, p + Vector3.up * M(.4f), r, h - M(.4f), 12, Quaternion.identity, false, false);
        b.Cylinder(czarny, p + Vector3.up * h, r + M(.006f), M(.03f), 12, Quaternion.identity, true, false);
        BraxChampionsMeshBatch.Collider(kol, "słup sygnalizacji", p + Vector3.up * (h * .5f), new Vector3(r * 2.4f, h, r * 2.4f));
        Slupow++;
    }

    static void Przycisk(BraxChampionsMeshBatch b, Vector3 c, Vector3 f)
    {
        var q = Quaternion.LookRotation(f);
        b.Box(zolty, c, new Vector3(M(.12f), M(.2f), M(.1f)), q);
        b.Box(czarny, c + f * M(.051f) + Vector3.up * M(.02f), new Vector3(M(.07f), M(.07f), M(.004f)), q);
    }

    // vehicle head, 3 x 200 mm: c = the middle of the housing's face, f = where it looks (at the drivers)
    static void GlowicaPojazdy(BraxChampionsMeshBatch b, Vector3 c, Vector3 f, int os, Szkla s)
    {
        f.y = 0; f.Normalize(); var q = Quaternion.LookRotation(f); var R = Vector3.Cross(Vector3.up, f).normalized;
        b.Box(czarny, c - f * M(.1f), new Vector3(M(.32f), M(.98f), M(.2f)), q);
        var tb = c - f * M(.205f); float tw = M(.44f), th = M(1.1f), ob = M(.03f), tg = M(.015f);
        b.Box(czarny, tb, new Vector3(tw, th, tg), q);
        b.Box(bialy, tb + R * (tw * .5f + ob * .5f), new Vector3(ob, th + 2f * ob, tg), q); b.Box(bialy, tb - R * (tw * .5f + ob * .5f), new Vector3(ob, th + 2f * ob, tg), q);
        b.Box(bialy, tb + Vector3.up * (th * .5f + ob * .5f), new Vector3(tw, ob, tg), q); b.Box(bialy, tb - Vector3.up * (th * .5f + ob * .5f), new Vector3(tw, ob, tg), q);
        var sz = os == 0 ? new[] { s.czA, s.zoA, s.ziA } : new[] { s.czB, s.zoB, s.ziB };
        var mats = new[] { czO, zoO, ziO };                                           // the lenses start dark
        var w = Quaternion.FromToRotation(Vector3.up, f);
        for (int k = 0; k < 3; k++)
        {
            var lc = c + Vector3.up * M(.31f - k * .31f);
            sz[k].Cylinder(mats[k], lc + f * M(.001f), M(.1f), M(.01f), 20, w, true, false);
            b.Box(czarny, lc + Vector3.up * M(.118f) + f * M(.085f), new Vector3(M(.26f), M(.012f), M(.17f)), q);       // visor
        }
        GlowicPojazdy++;
    }

    // pedestrian head (two chambers): the red standing man above, the green walking man below; c = the face's middle
    static void GlowicaPiesi(BraxChampionsMeshBatch b, Vector3 c, Vector3 f, Szkla s)
    {
        f.y = 0; f.Normalize(); var q = Quaternion.LookRotation(f); var R = Vector3.Cross(Vector3.up, f).normalized; var U = Vector3.up;
        b.Box(czarny, c - f * M(.1f), new Vector3(M(.3f), M(.64f), M(.2f)), q);
        foreach (float dy in new[] { .16f, -.16f })
        {
            var oc = c + U * M(dy);
            b.Box(szyba, oc + f * M(.002f), new Vector3(M(.24f), M(.24f), M(.004f)), q);
            b.Box(czarny, oc + U * M(.135f) + f * M(.06f), new Vector3(M(.27f), M(.012f), M(.12f)), q);            // visor
            var o = oc + f * M(.006f);
            if (dy > 0)
            {   // standing
                Glowa(s.pCz, czO, o, R, U, f, 0f, .072f, .022f);
                Kreska(s.pCz, czO, o, R, U, f, 0f, .05f, 0f, -.01f, .056f);
                Kreska(s.pCz, czO, o, R, U, f, -.014f, -.01f, -.016f, -.09f, .02f); Kreska(s.pCz, czO, o, R, U, f, .014f, -.01f, .016f, -.09f, .02f);
                Kreska(s.pCz, czO, o, R, U, f, -.032f, .045f, -.036f, -.02f, .014f); Kreska(s.pCz, czO, o, R, U, f, .032f, .045f, .036f, -.02f, .014f);
            }
            else
            {   // walking
                Glowa(s.pZi, ziO, o, R, U, f, .012f, .072f, .02f);
                Kreska(s.pZi, ziO, o, R, U, f, .008f, .05f, -.004f, -.012f, .03f);
                Kreska(s.pZi, ziO, o, R, U, f, -.004f, -.012f, -.05f, -.088f, .018f); Kreska(s.pZi, ziO, o, R, U, f, -.004f, -.012f, .045f, -.085f, .018f);
                Kreska(s.pZi, ziO, o, R, U, f, .004f, .04f, -.045f, -.002f, .013f); Kreska(s.pZi, ziO, o, R, U, f, .004f, .04f, .05f, .01f, .013f);
            }
        }
        GlowicPiesi++;
    }

    static void Glowa(BraxChampionsMeshBatch m, Material mat, Vector3 o, Vector3 R, Vector3 U, Vector3 f, float x, float y, float r)
        => m.Cylinder(mat, o + R * M(x) + U * M(y), M(r), M(.004f), 12, Quaternion.FromToRotation(Vector3.up, f), true, false);

    // a stroke of the little man from (x0, y0) to (x1, y1) metres on the lens, w wide
    static void Kreska(BraxChampionsMeshBatch m, Material mat, Vector3 o, Vector3 R, Vector3 U, Vector3 f, float x0, float y0, float x1, float y1, float w)
    {
        var a = o + R * M(x0) + U * M(y0); var e = o + R * M(x1) + U * M(y1);
        var kier = e - a; float dl = kier.magnitude; if (dl < 1e-5f) return;
        m.Box(mat, (a + e) * .5f + f * M(.002f), new Vector3(M(w), dl, M(.004f)), Quaternion.LookRotation(f, kier / dl));
    }
}

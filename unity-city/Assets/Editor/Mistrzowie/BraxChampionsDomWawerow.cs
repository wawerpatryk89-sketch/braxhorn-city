using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// DOM RODZINY WAWERÓW in Miasto Mistrzów (owner 7.12.2026 17:59: "dom rodziny Wawer tak samo przenieść"; "Ale bez działki.
// Działka tam jest tragiczna. Tam trzeba działkę zaplanować nową"; 18:00, photo: "ten domek też jest ładny, tylko trzeba było
// dać mu tekstury na ściany"; 18:01: "Dom rodzinny Wawer gdzieś tam na wzgórzu"; 20:12, the plan's map: "A ten dom Wawerów
// ... przy drodze samej, bez podwórka, bez ogrodzenia?").
//
// THE HOUSE: the estate's own builder (BraxClaudeOsiedle.WawerHouse, not changed) builds the house together with its plot -
// the street fence, the gate, the drive, the hedge - in one function, so the house's part of it is copied here word for
// word (walls, windows, door, porch with its roof, awning, hipped roof, gutters, chimney; then the estate's own
// ElewacjaWawer: window surrounds, lanterns, the garden balcony) and the plot's part is left out. Changed: the walls'
// plaster (painted plaster one can see, the same peach); the address plate "Poznańska 2" is not hung (not this street).
// 8.12 (owner 20:26 "zrób użytkowy dom Wawrów"): the shell is hollow now, its windows open and glazed, its door opens, and
// a whole house stands inside it (BraxChampionsDomWawerowWnetrze: two floors, six rooms, the stair, working TVs, beds).
// THE NEW PLOT: a hill of its own north of road Z935 (x 300): from the region's edge 10 m of flat lawn, a grass slope 55 m
// long rising 3.2 m, a plateau 90 m deep; a stone skirt round it. The estate's stone-and-steel fence round a yard 76 x 54 m
// on the plateau, its gate on the drive; an asphalt drive 5 m wide between granite kerbs from the street mouth up the
// slope and through the gate to a herringbone forecourt before the porch; trees, hedges, flower beds, benches, lamps, a
// garden table behind the house. The house's front (its porch) faces south: the city.
public static partial class BraxClaudeOsiedle
{
    // the hill, in its own frame: x across (0 = the drive's axis), z north from the region's edge, y 0 = the plateau
    public const float WzgorzeW = 65f, WzgorzeA = 10f, WzgorzeB = 65f, WzgorzeD = 155f, WzgorzeH = 3.2f;
    public const float PodjazdPol = 2.5f;                                              // half the drive's asphalt
    public const float DzialkaX = 38f, DzialkaZ0 = 80f, DzialkaZ1 = 134f, BramaPol = 3.3f;   // the yard's fence and its gate
    public const float PlacZ0 = 95f, PlacZ1 = 102.5f, PlacPol = 9f;                     // the forecourt
    public const float DojsciePol = 2.6f;
    public static float GanekZ => DomFrontZ - 1.5f * K;                                // przednia krawędź dolnego stopnia
    public const float DomFrontZ = 108f;                                               // the house's front wall
    // Dom jest powiększony względem progu. Samo wzgórze i oś podjazdu zachowują skalę świata.
    public static float DomX0 => (52f - WawerDrzwiZ - .1f) * K;
    public static float DomX1 => (66f - WawerDrzwiZ + .1f) * K;
    public static float DomTylZ => DomFrontZ + 10f * K;
    // the estate's house: its front wall x -25.5, its door's middle z 61.55 (WawerHouse)
    public const float WawerFrontX = -25.5f, WawerDrzwiZ = 61.55f;
    /// <summary>the hill's surface over the plateau's level (0) at z north of the region's edge</summary>
    public static float WzgorzeY(float z) => z <= WzgorzeA ? -WzgorzeH : z >= WzgorzeB ? 0f : -WzgorzeH * (WzgorzeB - z) / (WzgorzeB - WzgorzeA);

    /// <summary>The Wawer family's house alone (the estate's coordinates: its front to +x), for the city.</summary>
    public static Transform DomWawerowDlaMiasta(string nazwa, Vector3 przesuniecie, float obrot)
    {
        return CzescDlaMiasta(nazwa, przesuniecie, obrot, () =>
        {
            group = "Dom rodziny Wawerów";
            DomWawerowBezDzialki();
        });
    }

    static void DomWawerowBezDzialki()
    {
        // ---------------- the estate's WawerHouse, the house's part ----------------
        // the walls: the same peach as on the estate, on a plaster one can see (owner 7.12 18:00: "ten domek też jest ładny, tylko
        // trzeba było dać mu tekstury na ściany" - the estate's fine stucco at 2.5 m a tile read as a flat colour)
        var peach = Pbr("tynk malowany brzoskwiniowy (dom Wawerów w mieście)", "painted_plaster_wall", 1.6f, new Color(.96f, .79f, .64f));
        if (peach.HasProperty("_BumpScale") && peach.GetTexture("_BumpMap")) { peach.SetFloat("_BumpScale", 1.6f); EditorUtility.SetDirty(peach); }
        var roof = Pbr("blachodachówka czerwona", "clay_roof_tiles_02", 2.2f, new Color(.86f, .36f, .25f), .85f);
        // 8.12 (owner 20:36 "Prawdziwe tekstury miało być"): every flat colour of the house a Poly Haven photo-scan, kept under
        // the estate's own names - ElewacjaWawer's balcony door, its bars and the gutters take them too (UV in metres: tile 1)
        Material Prawdziwa(string klucz, Material m) { if (m) { mats[klucz] = m; tile[m] = 1f; } return m; }
        var brown = Prawdziwa("okleina orzech (okna, drzwi, rynny)", BraxChampionsFoundation.SourceMaterial("wawer_orzech_okleina", "smoked_walnut_veneer", 1.4f, new Color(.85f, .80f, .75f)));
        Prawdziwa("przęsła płotu czarne", BraxChampionsFoundation.LibraryMetal("wawer_stal_czarna", new Color(.04f, .04f, .045f)));
        var glass = GlassClear;   // 8.12: real rooms behind the windows now - clear glass (was "a room behind the glass", build 14)
        var sill = Prawdziwa("parapet szary", BraxChampionsFoundation.Fotoskan("wawer_parapet_granit", "granite_tile", 1.0f, new Color(.62f, .62f, .60f), BraxChampionsFoundation.MeanGraniteTile));
        var soffit = Prawdziwa("podbitka brązowa", BraxChampionsFoundation.SourceMaterial("wawer_podbitka_orzech", "smoked_walnut_veneer", 1.4f, new Color(.90f, .85f, .80f)));
        var brick = Prawdziwa("cegła komina", BraxChampionsFoundation.SourceMaterial("wawer_komin_cegla", "medieval_red_brick", 1.6f, Color.white));
        var timber = Prawdziwa("drewno ganku", BraxChampionsFoundation.SourceMaterial("wawer_ganek_drewno", "oak_wood_planks", 1.2f, new Color(.62f, .48f, .38f)));
        var canvas = Prawdziwa("daszek okienny szary", BraxChampionsFoundation.Fotoskan("wawer_markiza_plotno", "hessian_230", .4f, new Color(.70f, .71f, .70f), BraxChampionsFoundation.MeanHessian));
        const float x0 = -35.5f, x1 = -25.5f, z0 = 52f, z1 = 66f, yb = .3f, yE = 5.6f, ov = .55f;   // parter + poddasze użytkowe na wysokiej ściance kolankowej (właściciel 21:03)
        // bryła: cokół, ściany (kolizja), gzyms pod okapem
        BoxMinMax(Prawdziwa("cokół brązowy", BraxChampionsFoundation.Fotoskan("wawer_cokol", "brushed_concrete", 2.5f, new Color(.24f, .16f, .11f), BraxChampionsFoundation.MeanBrushedConcrete)), x0 - .05f, x1 + .05f, 0f, yb + .1f, z0 - .05f, z1 + .05f, false);   // ze zdjęcia: ciemnobrązowy pas
        ScianyWawerow(peach);                                                                               // 8.12: hollow, the openings open
        // okna: rama brązowa, szyba, parapet; n = kierunek lica
        void Window(Vector3 c, Vector3 n, float w, float h, bool shutters)
        {
            var t = Vector3.Cross(Vector3.up, n).normalized; float yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            // 8.12: a real window in the wall's opening (w x h): the walnut frame 7 cm round it, 10 cm into the wall from its
            // face, the clear glass in it, the mullion (the room behind is real now)
            const float fw = .07f, fd = .10f;
            foreach (float sd in new[] { -1f, 1f }) OBox(brown, c - n * (fd * .5f) + t * sd * (w * .5f - fw * .5f), new Vector3(fw, h, fd), yaw);
            foreach (float sd in new[] { -1f, 1f }) OBox(brown, c - n * (fd * .5f) + Vector3.up * sd * (h * .5f - fw * .5f), new Vector3(w - 2f * fw, fw, fd), yaw);
            OBox(glass, c - n * .06f, new Vector3(w - 2f * fw, h - 2f * fw, .012f), yaw);
            if (w >= 1f) OBox(brown, c - n * .05f, new Vector3(.05f, h - 2f * fw, .06f), yaw);                     // słupek
            OBox(sill, c + n * .1f - Vector3.up * (h * .5f + .07f), new Vector3(w + .2f, .04f, .2f), yaw);
            if (shutters) foreach (float sd in new[] { -1f, 1f }) OBox(brown, c + n * .04f + t * sd * (w * .5f + .2f + w * .25f), new Vector3(w * .5f, h, .04f), yaw);
        }
        var front = Vector3.right; float fx = x1;
        foreach (float z in new[] { 53.6f, 56.2f, 58.8f }) Window(new Vector3(fx, 1.75f, z), front, 1.2f, 1.4f, false);
        Window(new Vector3(fx, 1.75f, 64.6f), front, 1.5f, 1.4f, false);
        // poddasze: małe okna tuż pod okapem (ze zdjęć: dwa z brązowymi okiennicami od ulicy, jedno z prawej)
        foreach (float z in new[] { 55.8f, 60.0f }) Window(new Vector3(fx, 4.95f, z), front, .8f, .62f, true);
        Window(new Vector3(fx, 4.95f, 64.8f), front, .8f, .62f, false);
        foreach (float z in new[] { 54.5f, 58.8f, 63.0f }) Window(new Vector3(x0, 1.75f, z), Vector3.left, 1.2f, 1.4f, false);
        foreach (float z in new[] { 56.0f, 62.0f }) Window(new Vector3(x0, 4.95f, z), Vector3.left, .8f, .62f, false);
        foreach (float x in new[] { -32.8f, -28.2f }) Window(new Vector3(x, 1.75f, z1), Vector3.forward, 1.1f, 1.3f, false);   // ściana od z0 bez okien (jak na zdjęciu)
        Window(new Vector3(-30.5f, 4.95f, z1), Vector3.forward, .8f, .62f, false);
        // drzwi wejściowe (brązowe, zamknięte) + tabliczki; jedna miara drzwi 1.2 × 2.6 m (właściciel 16:36), opaska drzwi
        // 8.12: the leaf is a real door in the opening now (BraxChampionsInteriorDoor in WnetrzeWawerow), the casing stays
        BoxMinMax(brown, fx, fx + .08f, yb + .1f, yb + .1f + 2.68f, 60.87f, 60.95f, false); BoxMinMax(brown, fx, fx + .08f, yb + .1f, yb + .1f + 2.68f, 62.15f, 62.23f, false);
        BoxMinMax(brown, fx, fx + .08f, yb + .1f + 2.6f, yb + .1f + 2.68f, 60.95f, 62.15f, false, true);
        // the family's plate by the door: the estate's picture when this region has it, else brass letters (a missing picture
        // would hang as a blank dark plate)
        if (File.Exists("Assets/Source/Claude/Osiedle/signs/rodzina_wawer.png")) Sign("rodzina_wawer", new Vector3(fx + .02f, 1.95f, 60.4f), .7f, .35f, Vector3.right, false);
        else Napis3D("WAWEROWIE", new Vector3(fx + .02f, 1.9f, 60.4f), Vector3.right, .10f, .012f, BraxChampionsFoundation.LibraryMetal("wawer_litery_mosiadz", new Color(.80f, .63f, .28f)), brown, .15f, .14f, true);
        // schody i ganek: 2 stopnie, daszek dwuspadowy z blachodachówki na dwóch słupkach, szczyt z drewna
        BoxMinMax(Concrete, fx, fx + 1.5f, 0f, .15f, 60.1f, 63.0f); BoxMinMax(Concrete, fx, fx + 1.0f, .15f, .3f, 60.3f, 62.8f);
        const float gx1 = -23.6f, ga = 59.9f, gb = 63.2f, gE = 2.75f, gR = 3.55f; float gm = (ga + gb) * .5f;
        var postGrey = Prawdziwa("słupek ganku szary", BraxChampionsFoundation.Fotoskan("wawer_slupek_ganku", "brushed_concrete", 2.5f, new Color(.45f, .45f, .44f), BraxChampionsFoundation.MeanBrushedConcrete));
        foreach (float z in new[] { ga + .15f, gb - .15f }) BoxMinMax(postGrey, gx1 + .05f, gx1 + .2f, 0f, gE, z - .07f, z + .07f, true);
        // pokrycie daszku (audyt F05 0:06–0:22: połacie bez grubości — z boku i od frontu daszek „znikał”, widać było samą
        // więźbę): na każdej połaci płyta blachodachówki 7 cm z okapem 20 cm i wysunięciem 25 cm przed słupki, gąsior;
        // pod spodem podbitka
        foreach (int sd in new[] { -1, 1 })
        {
            float ze = sd < 0 ? ga : gb;
            var pa = new Vector3(fx, gE, ze); var pb = new Vector3(gx1, gE, ze); var pc = new Vector3(gx1, gR, gm); var pd = new Vector3(fx, gR, gm);
            var nrm = Normal(pa, pb, pc, Vector3.up); Quad(soffit, pa, pb, pc, pd, -nrm);
            var fwd = (pd - pa).normalized; var rq = Quaternion.LookRotation(fwd, Vector3.up); var up = rq * Vector3.up;
            float xL = gx1 + .25f - fx, len = (pd - pa).magnitude + .2f;
            var mid = (pa + pd) * .5f - fwd * .1f + up * .04f; mid.x = fx + xL * .5f;
            OBoxQ(roof, mid, new Vector3(xL, .07f, len), rq);
        }
        BoxMinMax(roof, fx, gx1 + .25f, gR + .02f, gR + .12f, gm - .07f, gm + .07f, false);                       // gąsior
        // szczyt otwarty jak na zdjęciu: deski wiatrowe, belka, słupek środkowy i zastrzały (konstrukcja widoczna, w środku cień daszku)
        float rafter = Mathf.Sqrt((gm - ga) * (gm - ga) + (gR - gE) * (gR - gE)), ang = Mathf.Atan2(gR - gE, gm - ga) * Mathf.Rad2Deg;
        OBoxQ(timber, new Vector3(gx1 + .05f, (gE + gR) * .5f + .05f, (ga + gm) * .5f), new Vector3(.08f, .16f, rafter + .12f), Quaternion.Euler(-ang, 0, 0));
        OBoxQ(timber, new Vector3(gx1 + .05f, (gE + gR) * .5f + .05f, (gm + gb) * .5f), new Vector3(.08f, .16f, rafter + .12f), Quaternion.Euler(ang, 0, 0));
        BoxMinMax(timber, gx1, gx1 + .1f, gE - .12f, gE, ga, gb, false, true);                                     // belka
        BoxMinMax(timber, gx1, gx1 + .1f, gE, gR - .05f, gm - .05f, gm + .05f, false);                             // słupek środkowy
        foreach (int sd in new[] { -1, 1 }) OBoxQ(timber, new Vector3(gx1 + .05f, gE + (gR - gE) * .33f, gm + sd * (gm - ga) * .38f), new Vector3(.06f, .08f, (gm - ga) * .62f), Quaternion.Euler(sd * -30f, 0, 0));   // zastrzały
        // daszek nad oknem z prawej (od ulicy): mały, szary, ze spadkiem; obok okna brązowa okiennica
        { var a = new Vector3(fx, 2.78f, 63.75f); var b = new Vector3(fx, 2.78f, 65.45f); var c = new Vector3(fx + .62f, 2.55f, 65.45f); var d = new Vector3(fx + .62f, 2.55f, 63.75f);
          var nrm = Normal(a, b, c, Vector3.up); Quad(canvas, a, b, c, d, nrm); Quad(canvas, a, b, c, d, -nrm);
          BoxMinMax(canvas, fx + .6f, fx + .64f, 2.42f, 2.56f, 63.75f, 65.45f, false);
          // mocowanie markizy (audyt F05 0:06–0:22: wisiała w powietrzu): listwa na ścianie i dwa ramiona ukośne pod przednią krawędzią
          var steelA = Prawdziwa("stal markizy grafit", BraxChampionsFoundation.LibraryMetal("wawer_stal_markizy", new Color(.18f, .18f, .19f)));
          BoxMinMax(steelA, fx, fx + .05f, 2.74f, 2.84f, 63.7f, 65.5f, false, true);
          foreach (float z in new[] { 63.82f, 65.38f })
          {
              BoxMinMax(steelA, fx, fx + .03f, 2.05f, 2.2f, z - .04f, z + .04f, false);                                 // kotwa
              Tube(steelA, new Vector3(fx + .02f, 2.12f, z), new Vector3(fx + .6f, 2.54f, z), .018f, 6);                 // ramię
          }
          BoxMinMax(brown, fx + .02f, fx + .06f, 1.0f, 2.5f, 63.05f, 63.8f, false); }                                // okiennica przy oknie z prawej
        // dach czterospadowy 25° z okapem, kalenica wzdłuż z
        float rx0 = x0 - ov, rx1 = x1 + ov, rz0 = z0 - ov, rz1 = z1 + ov, half = (rx1 - rx0) * .5f, rise = half * Mathf.Tan(25f * Mathf.Deg2Rad), yR = yE + rise, xm = (rx0 + rx1) * .5f;
        Vector3 A = new Vector3(rx0, yE, rz0), Bc = new Vector3(rx1, yE, rz0), C = new Vector3(rx1, yE, rz1), D = new Vector3(rx0, yE, rz1), R0 = new Vector3(xm, yR, rz0 + half), R1 = new Vector3(xm, yR, rz1 - half);
        Quad(roof, Bc, C, R1, R0, Normal(Bc, C, R1, Vector3.up)); Quad(roof, D, A, R0, R1, Normal(D, A, R0, Vector3.up));
        Tri(roof, A, Bc, R0, Normal(A, Bc, R0, Vector3.up)); Tri(roof, C, D, R1, Normal(C, D, R1, Vector3.up));
        // 8.12: the soffit only under the eaves (it was one board over the whole house - the attic's floor at 2.1 m)
        BoxMinMax(soffit, rx0, x0, yE - .06f, yE, rz0, rz1, false, true); BoxMinMax(soffit, x1, rx1, yE - .06f, yE, rz0, rz1, false, true);
        BoxMinMax(soffit, x0, x1, yE - .06f, yE, rz0, z0, false, true); BoxMinMax(soffit, x0, x1, yE - .06f, yE, z1, rz1, false, true);
        roofBounds.Add(MinMax(rx0, rx1, yE - .2f, yR, rz0, rz1));                                   // korony drzew nie przez dach (PruneCrowns)
        foreach (var (a0, a1, b0, b1) in new[] { (rx0, rx1, rz0 - .12f, rz0), (rx0, rx1, rz1, rz1 + .12f), (rx0 - .12f, rx0, rz0, rz1), (rx1, rx1 + .12f, rz0, rz1) })
            BoxMinMax(brown, a0, a1, yE - .16f, yE - .02f, b0, b1, false, true);                                    // rynny
        foreach (var (cx, cz) in new[] { (x1 + .1f, z0 - .1f), (x1 + .1f, z1 + .1f), (x0 - .1f, z0 - .1f), (x0 - .1f, z1 + .1f) })
            Cylinder(brown, new Vector3(cx, 0f, cz), .055f, yE - .1f, 8, false, false);                                // rury spustowe
        BoxMinMax(brick, -31.9f, -31.2f, yE + 1.6f, yR + 1.0f, 55.2f, 55.9f, false); BoxMinMax(sill, -32.0f, -31.1f, yR + 1.0f, yR + 1.08f, 55.1f, 56.0f, false, true);
        // ---------------- in the city ----------------
        // the footing: the house and its porch stand on the plateau's lawn (2 cm under their own zero)
        BoxMinMax(Concrete, x0 - .05f, x1 + .05f, -.3f, 0f, z0 - .05f, z1 + .05f, false);
        BoxMinMax(Concrete, fx, gx1 + .3f, -.3f, 0f, 59.8f, 63.3f, false);
        // Rośliny należą do działki, aby ani ich rozmiar, ani wysokość nad ziemią nie zależały od skali domu.
        ElewacjaWawer();
        // 8.12: the house to live in (BraxChampionsDomWawerowWnetrze); a failure leaves the hollow house and says so
        try { WnetrzeWawerow(); }
        catch (Exception ex) { BraxWnetrzaKit.Zapisz("mistrzowie_dom_wawerow_czesc"); BraxBuildQuality.Warn("DO POPRAWKI DOM_WAWEROW_WNETRZE " + ex.GetType().Name + ": " + ex.Message); }
        rep.notes.Add("dom rodziny Wawerów w mieście: dom 10 × 14 m z dachem czterospadowym, ganek, markiza - bez starej działki (płot, brama, podjazd, szpaler tuj); w środku dom do mieszkania");
    }

    /// <summary>The house's new plot: the hill with its slope and plateau, the skirt, the drive from zUlica (the far edge of the
    /// city's sidewalk, negative: south of the region's edge) to the forecourt, the fenced yard and its garden. yMiasta: the
    /// city's lawn over the lower lawn's kerb level (0.14 = the estate's sidewalks).</summary>
    public static Transform WzgorzeWawerowDlaMiasta(string nazwa, Vector3 przesuniecie, float zUlica, float polPasa, float yMiasta)
    {
        return CzescDlaMiasta(nazwa, przesuniecie, 0f, () =>
        {
            const float wW = WzgorzeW, zA = WzgorzeA, zB = WzgorzeB, zD = WzgorzeD, wH = WzgorzeH, pP = PodjazdPol;
            float kw = polPasa - pP;                                                    // the drive's granite kerb
            // 8.12 (owner 20:36 "Prawdziwe tekstury miało być"): the fence's black bars in a real metal scan (the estate's name kept)
            var stal = BraxChampionsFoundation.LibraryMetal("wawer_stal_czarna", new Color(.04f, .04f, .045f));
            if (stal) { mats["przęsła płotu czarne"] = stal; tile[stal] = 1f; }
            // ---------------- the ground ----------------
            group = "Dom Wawerów / wzgórze";
            Top(Grass, -polPasa, polPasa, zUlica, 0f, -wH - .02f);                      // under the drive across the city's lawn
            Top(Grass, -wW, wW, 0f, zA, -wH - .02f);
            var nSkarpy = Vector3.Cross(new Vector3(1f, 0f, 0f), new Vector3(0f, wH, zB - zA)).normalized; if (nSkarpy.y < 0f) nSkarpy = -nSkarpy;
            for (float x = -wW; x < wW - .01f; x += 32.5f)
                Quad(Grass, new Vector3(x, -wH - .02f, zA), new Vector3(x + 32.5f, -wH - .02f, zA), new Vector3(x + 32.5f, -.02f, zB), new Vector3(x, -.02f, zB), nSkarpy);
            for (float z = zB; z < zD - .01f; z += 30f) Top(Grass, -wW, wW, z, Mathf.Min(z + 30f, zD), -.02f);
            // the stone skirt round it: from 1.5 m under the lower lawn up to the surface
            group = "Dom Wawerów / mur oporowy";
            float dol = -wH - 1.5f;
            foreach (int s in new[] { -1, 1 })
            {
                var n = new Vector3(s, 0f, 0f); float x = s * wW;
                Quad(Plinth, new Vector3(x, dol, 0f), new Vector3(x, dol, zA), new Vector3(x, -wH - .02f, zA), new Vector3(x, -wH - .02f, 0f), n);
                Quad(Plinth, new Vector3(x, dol, zA), new Vector3(x, dol, zB), new Vector3(x, -.02f, zB), new Vector3(x, -wH - .02f, zA), n);
                Quad(Plinth, new Vector3(x, dol, zB), new Vector3(x, dol, zD), new Vector3(x, -.02f, zD), new Vector3(x, -.02f, zB), n);
            }
            Quad(Plinth, new Vector3(-wW, dol, zD), new Vector3(wW, dol, zD), new Vector3(wW, -.02f, zD), new Vector3(-wW, -.02f, zD), Vector3.forward);
            // where the city's lawn (higher by the kerb) ends on the region's edge: a granite edging, not across the drive
            group = "Dom Wawerów / obrzeże";
            BoxMinMax(KerbStone, -wW, -polPasa, -wH - .35f, -wH + yMiasta, -.1f, 0f, false);
            BoxMinMax(KerbStone, polPasa, wW, -wH - .35f, -wH + yMiasta, -.1f, 0f, false);
            // ---------------- the floor ----------------
            void Podloga(string co, Vector3 c, Vector3 s, Quaternion q)
            {
                var f = new GameObject(co); f.transform.SetParent(colliders, false); f.transform.SetPositionAndRotation(c, q);
                f.AddComponent<BoxCollider>().size = s;
            }
            Podloga("podłoga dojazdu", new Vector3(0f, -wH - .15f, zUlica * .5f), new Vector3(polPasa * 2f, .3f, -zUlica), Quaternion.identity);
            Podloga("podłoga pod skarpą", new Vector3(0f, -wH - .15f, zA * .5f), new Vector3(wW * 2f, .3f, zA), Quaternion.identity);
            var wzdluz = new Vector3(0f, wH, zB - zA); var qS = Quaternion.LookRotation(wzdluz.normalized, nSkarpy);
            Podloga("podłoga skarpy", new Vector3(0f, -wH * .5f, (zA + zB) * .5f) - nSkarpy * .15f, new Vector3(wW * 2f, .3f, wzdluz.magnitude), qS);
            Podloga("podłoga plateau", new Vector3(0f, -.15f, (zB + zD) * .5f), new Vector3(wW * 2f, .3f, zD - zB), Quaternion.identity);
            // ---------------- the drive: 5 m of asphalt between granite kerbs, from the street to the forecourt ----------------
            group = "Dom Wawerów / podjazd";
            Top(Asphalt, -pP, pP, zUlica, zA, -wH + .03f);
            Quad(Asphalt, new Vector3(-pP, -wH + .03f, zA), new Vector3(pP, -wH + .03f, zA), new Vector3(pP, .03f, zB), new Vector3(-pP, .03f, zB), nSkarpy);
            Top(Asphalt, -pP, pP, zB, PlacZ0, .03f);
            // Poszerzenie z 5,00 do 7,20 j. u szczytu. Każdy pas przylega do łaty asfaltu
            // na tej samej wysokości. Zachodni krawężnik ma rzeczywistą przerwę przy parkingu.
            WawerPoszerzenie(nSkarpy);
            foreach (int s in new[] { -1, 1 })
            {
                float xa = s < 0 ? -polPasa : pP, xb = s < 0 ? -pP : polPasa;
                BoxMinMax(KerbStone, xa, xb, -wH - .35f, -wH + .14f, zUlica, zA, false);
                void Rant(float a, float b, float pocz, float kon)
                {
                    Vector3 P(float z, float w, float u, float h) => new Vector3(s * (w + u), WzgorzeY(z) + h, z);
                    Vector3 i0 = P(a, pocz, 0f, .14f), i1 = P(b, kon, 0f, .14f);
                    Vector3 o0 = P(a, pocz, kw, .14f), o1 = P(b, kon, kw, .14f);
                    Vector3 d = Vector3.down * .49f;
                    Quad(KerbStone, i0, o0, o1, i1, Vector3.up);
                    Quad(KerbStone, i0 + d, i0, i1, i1 + d, Vector3.left * s);
                    Quad(KerbStone, o0 + d, o0, o1, o1 + d, Vector3.right * s);
                    if (s < 0 && b == WawParkZ0) Quad(KerbStone, i1 + d, i1, o1, o1 + d, Vector3.forward);
                }
                Rant(zA, 47f, pP, pP);
                Rant(47f, 56f, pP, WawNajazdPol);
                Rant(56f, s < 0 ? WawParkZ0 : zB, WawNajazdPol, WawNajazdPol);
                if (s > 0) Rant(zB, 74f, WawNajazdPol, pP);
                BoxMinMax(KerbStone, xa, xb, -.35f, .14f, s < 0 ? WawParkRzad : 74f, PlacZ0, false);
            }
            // lamps up the drive (the estate's park lamp), both sides, every 18 m
            for (float z = 6f; z < DzialkaZ0 - 2f; z += 18f)
                foreach (int s in new[] { -1, 1 }) ParkLamp(new Vector3(s * (z == 60f ? 5.2f : polPasa + .9f), WzgorzeY(z) - .02f, z), s < 0 ? 90f : 270f);
            WawerParking(nSkarpy, qS);
            // ---------------- the yard: the estate's stone-and-steel fence, its gate on the drive ----------------
            group = "Dom Wawerów / ogrodzenie";
            FenceX(-DzialkaX, DzialkaX, DzialkaZ0, 1.6f, (-BramaPol, BramaPol)); FenceX(-DzialkaX, DzialkaX, DzialkaZ1, 1.6f);
            FenceZ(DzialkaZ0, DzialkaZ1, -DzialkaX, 1.6f, (88.85f, 92.15f)); FenceZ(DzialkaZ0, DzialkaZ1, DzialkaX, 1.6f);
            foreach (int s in new[] { -1, 1 }) Box(Plinth, new Vector3(s * BramaPol, 1.15f, DzialkaZ0), new Vector3(.62f, 2.3f, .62f));
            // the forecourt before the porch, a walk round the house to the garden
            group = "Dom Wawerów / plac i ogród";
            Top(Herring, -PlacPol, PlacPol, PlacZ0, PlacZ1, .045f);
            Top(Herring, -DojsciePol, DojsciePol, PlacZ1, GanekZ, .045f);
            BoxMinMax(KerbStone, PlacPol, PlacPol + .12f, -.2f, .07f, PlacZ0, PlacZ1, false);
            BoxMinMax(KerbStone, -PlacPol - .12f, -PlacPol, -.2f, .07f, PlacZ0, 97.7f, false);
            BoxMinMax(KerbStone, -PlacPol - .12f, -PlacPol, -.2f, .07f, 100.3f, PlacZ1, false);
            Top(Pavers, 7f, 9f, PlacZ1, 123.5f, .04f);
            Top(Pavers, -6f, 9f, 123.5f, 127.5f, .04f);
            WawerAlejka();
            // Drzewa w grupach. Otwarta strona po zachodniej stronie domu prowadzi ku gospodarstwu.
            WawerOgrod();
            for (float x = -DzialkaX + 2.5f; x < DzialkaX - 2f; x += 2.6f)
                if (Mathf.Abs(x) > BramaPol + 1.6f) Guard("żywopłot", () => Bush(new Vector3(x, -.02f, DzialkaZ0 + 1.3f), 1.7f, x * 23f));
            Guard("rabaty przy placu", () => { FlowerBed(-PlacPol - 3.6f, -PlacPol - .6f, PlacZ0 + .5f, 97.35f, 71, 0, 2, 4); FlowerBed(-PlacPol - 3.6f, -PlacPol - .6f, 100.65f, PlacZ1 - .5f, 73, 0, 2, 4); FlowerBed(PlacPol + .6f, PlacPol + 3.6f, PlacZ0 + .5f, PlacZ1 - .5f, 72, 1, 3); });
            Guard("ławki przy placu", () => { WawerLawka(new Vector3(-PlacPol + 1.2f, .045f, PlacZ0 + 1f), 0f); WawerLawka(new Vector3(PlacPol - 1.2f, .045f, PlacZ0 + 1f), 0f); });
            if (outdoorSet) Guard("stół ogrodowy na tarasie", () => Put(outdoorSet, new Vector3(1.5f, .04f, 125.5f), 0f, .03f, true));
            foreach (var (lx, lz) in new[] { (-PlacPol - 1f, PlacZ0 - 1f), (PlacPol + 1f, PlacZ0 - 1f), (10.4f, 126.15f) }) Guard("lampa w ogrodzie", () => ParkLamp(new Vector3(lx, -.02f, lz), 0f));
            WawerDojscieRodeo();
            WawerRodeo();
            WawerTrybuny();
            WawerParkPrzyDomu();
            // Osobno budowana bryła, ganek i balkon w skali świata.
            Hard(DomX0, DomX1, GanekZ - .9f, DomTylZ + 1.4f * K);
            // Kępy tylko w miejskiej masce 3D. Kwiaty nadal respektują ziemię pod drzewami.
            Guard("maska ziemi przy domu Wawerów", () => BuildSoilMask());
            Guard("kwiaty na wzgórzu Wawerów", () => FlowerPatches(-wW + .4f, wW - .4f, zB + .4f, zD - .4f));
        });
    }

    // Goście zjeżdżają w lewo przed prywatną bramą. Górne pole przy płocie jest płaskie,
    // tylko początek pasa manewrowego schodzi łagodnie z profilem istniejącego podjazdu.
    const float WawParkZ0 = 61.8f, WawParkRzad = 70.1f, WawParkKoniec = 78.1f;
    const float WawParkLewo = -38.8f, WawParkOs = -33f, WawParkSkok = 5.12f, WawParkLinia = .12f;
    const int WawParkIle = 4;

    const float WawNajazdPol = 3.6f;
    static void WawerPoszerzenie(Vector3 normalna)
    {
        // Po obu stronach zachowujemy pierwotny asfalt na osi. Dołożone kliny nie dublują jezdni.
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 P(float x, float z) => new Vector3(s * x, WzgorzeY(z) + .03f, z);
            Vector3 wew = P(PodjazdPol, 56f), zew = P(WawNajazdPol, 56f);
            Tri(Asphalt, P(PodjazdPol, 47f), wew, zew, normalna);
            float koniec = s < 0 ? WawParkZ0 : WzgorzeB;
            Quad(Asphalt, wew, zew, P(WawNajazdPol, koniec), P(PodjazdPol, koniec), normalna);
            if (s > 0) Tri(Asphalt, P(PodjazdPol, koniec), P(WawNajazdPol, koniec), P(PodjazdPol, 74f), Vector3.up);
        }
    }

    static void WawerParkingPodloze(Vector3 normalna)
    {
        const float lewo = WawParkLewo, prawo = -10.6f;
        float y0 = WzgorzeY(WawParkZ0) + .03f;
        Quad(Asphalt, new Vector3(lewo, y0, WawParkZ0), new Vector3(-PodjazdPol, y0, WawParkZ0),
            new Vector3(-PodjazdPol, .03f, WzgorzeB), new Vector3(lewo, .03f, WzgorzeB), normalna);
        Hard(lewo, -PodjazdPol, WawParkZ0, WzgorzeB);
        Top(Asphalt, lewo, -PodjazdPol, WzgorzeB, WawParkRzad, .03f);
        Top(Asphalt, lewo, prawo, WawParkRzad, WawParkKoniec, .03f);
        // Oddzielne dojście od czół samochodów, poza bramą rodziny, od zachodu ku rodeo.
        Top(Pavers, -41f, -10.6f, WawParkKoniec, 79.7f, .045f);
        Top(Pavers, -41f, -39.4f, 79.7f, 91.8f, .045f);
    }

    static void WawerParking(Vector3 normalna, Quaternion obrotSkarpy)
    {
        group = "Dom Wawerów / parking gości rodeo";
        WawerParkingPodloze(normalna);
        const float r = WawParkLinia * .5f, a = WawParkOs;
        const float y = .046f, z0 = WawParkRzad, z1 = WawParkKoniec;
        const float auto = BraxChampionsStandardParkowania.SzerokoscFlotyUnity;
        for (int i = 0; i <= WawParkIle; i++)
        {
            float x = a + i * WawParkSkok;
            if (i > 0 && !BraxChampionsStandardParkowania.Pasuje(x - WawParkSkok, WawParkLinia, x, WawParkLinia, auto))
                throw new InvalidOperationException("Za wąskie miejsce parkingowe przy domu Wawerów");
            Top(Paint, x - r, x + r, z0, z1, y);
        }
        // Koperta z lewej zostawia zapas na wycofanie z ostatniego stanowiska.
        for (int i = 0; i < 7; i++)
        {
            float od = i * 1.6f, p = Mathf.Max(0f, od - 5.1f), q = Mathf.Min(7.4f, od);
            if (q - p < .15f) continue;
            Vector3 U(float t, float dx) => new Vector3(WawParkLewo + .22f + od - t + dx, y, z0 + .3f + t);
            Quad(Paint, U(p, 0f), U(p, .14f), U(q, .14f), U(q, 0f), Vector3.up);
        }
        // Brzegi są poza polem manewrowym. Nie przykrywają jezdni ani dojścia.
        BoxMinMax(KerbStone, WawParkLewo - .18f, WawParkLewo, -.25f, .14f, WzgorzeB, z1, false);
        float dz = WzgorzeB - WawParkZ0, dh = -WzgorzeY(WawParkZ0);
        OBoxQ(KerbStone, new Vector3(WawParkLewo - .09f, -dh * .5f, WzgorzeB - dz * .5f) - normalna * .105f,
            new Vector3(.18f, .49f, Mathf.Sqrt(dz * dz + dh * dh)), obrotSkarpy);
        BoxMinMax(KerbStone, -10.6f, -10.42f, -.25f, .14f, z0, z1, false);
        // Znak P ma własny słupek poza otworem wjazdu. Wszystkie stanowiska zostają wolne.
        var metal = BraxChampionsFoundation.LibraryMetal("wawer_stal_czarna", new Color(.04f, .04f, .045f));
        if (!metal) metal = Plain("słupek parkingowy", new Color(.14f, .14f, .16f), .5f, .4f);
        Box(metal, new Vector3(-4.2f, 1.46f, 71.7f), new Vector3(.09f, 3.05f, .09f));
        Box(Paint, new Vector3(-4.2f, 2.7f, 71.61f), new Vector3(1.12f, 1.12f, .09f), false, true);
        Box(Plain("parking niebieski", new Color(.035f, .18f, .52f), .45f), new Vector3(-4.2f, 2.7f, 71.555f), new Vector3(1.03f, 1.03f, .02f), false, true);
        Napis3D("P", new Vector3(-4.2f, 2.34f, 71.545f), Vector3.back, .72f, .015f, Paint, metal, .10f, .10f, true);
        Debug.Log("MISTRZOWIE_WAWER_PARKING miejsca=" + WawParkIle + " swiatlo=" + (WawParkSkok - WawParkLinia).ToString("F2")
            + " wymagane=" + BraxChampionsStandardParkowania.Minimum(auto).ToString("F3") + " glebokosc=" + (z1 - z0).ToString("F2"));
    }

    // Rozgałęzienie prostej drogi na taras. Wspólne poprzeczne krawędzie kolejnych pól
    // zapewniają ciągłą nawierzchnię, bez nakładania kostki w łukach. Obydwa końce na x=9.
    static void WawerAlejka()
    {
        const float pol = .8f, y = .04f;
        var os = new Vector2[]
        {
            new Vector2(9f, 104.85f), new Vector2(12.2f, 104.9f), new Vector2(15.8f, 104.8f),
            new Vector2(20.6f, 103.8f), new Vector2(23.9f, 103.7f), new Vector2(26.8f, 105.6f),
            new Vector2(28.1f, 109.2f), new Vector2(28.1f, 112.4f), new Vector2(26.7f, 115.3f),
            new Vector2(23.7f, 117.9f), new Vector2(18.9f, 118.6f), new Vector2(14f, 119.7f),
            new Vector2(11.8f, 121.4f), new Vector2(9f, 121.95f)
        };
        var p = new List<Vector2>();
        for (int i = 0; i + 1 < os.Length; i++)
        {
            // Splajn Hermite'a z końcami prostopadłymi do głównego chodnika.
            Vector2 a = os[i], b = os[i + 1];
            Vector2 u = i == 0 ? Vector2.right * (b.x - a.x) : (b - os[i - 1]) * .5f;
            Vector2 v = i + 2 == os.Length ? Vector2.right * (b.x - a.x) : (os[i + 2] - a) * .5f;
            int n = Mathf.CeilToInt((b - a).magnitude / .6f);
            for (int j = 0; j < n; j++)
            {
                float t = (float)j / n, t2 = t * t;
                p.Add(a + (b - a) * (t2 * (3f - 2f * t)) + u * (t * (1f - t) * (1f - t)) - v * (t2 * (1f - t)));
            }
        }
        p.Add(os[os.Length - 1]);
        Vector3 lewa = default, prawa = default;
        for (int i = 0; i < p.Count; i++)
        {
            Vector2 d = i == 0 ? Vector2.right : i + 1 == p.Count ? Vector2.left : (p[i + 1] - p[i - 1]).normalized;
            Vector3 bok = new Vector3(-d.y, 0f, d.x) * pol, c = new Vector3(p[i].x, y, p[i].y);
            Vector3 l = c + bok, r = c - bok;
            if (i > 0)
            {
                Quad(Pavers, lewa, prawa, r, l, Vector3.up);
                Vector3 min = Vector3.Min(Vector3.Min(lewa, prawa), Vector3.Min(l, r));
                Vector3 max = Vector3.Max(Vector3.Max(lewa, prawa), Vector3.Max(l, r));
                Hard(min.x, max.x, min.z, max.z);
                Paved(min.x, max.x, min.z, max.z);
            }
            lewa = l;
            prawa = r;
        }
    }

    static void WawerOgrod()
    {
        int lisciaste = 0, iglaki = 0, krzewy = 0;
        // Wysokość liczona w punkcie sadzenia. Na skarpie zapas na spadek ziemi na szerokości pnia.
        Vector3 Grunt(float x, float z) => new Vector3(x, WzgorzeY(z) - .02f - (z > WzgorzeA && z < WzgorzeB ? .025f : 0f), z);
        void WawerIglak(float x, float z, float h, float w, bool swierk, float yaw)
        {
            var at = Grunt(x, z);
            int przed = rep.bushes;
            Conifer(at, h, w, swierk, yaw);
            if (rep.bushes <= przed) return;
            iglaki++;
            HardRound(at, 0f, w * .5f);
            if (swierk) Collider(at + Vector3.up * .6f, new Vector3(.32f, 1.2f, .32f));
        }
        // Tuje i świerk z dawnego ganku stoją poza powiększonymi stopniami, rabatami i placem.
        Guard("iglaki przy ganku", () =>
        {
            WawerIglak(-10.6f, 105.9f, 4.3f, 1.2f, false, 10f);
            WawerIglak(-3.75f, 106.1f, 3.8f, 1.1f, false, 70f);
            WawerIglak(4.6f, 105.95f, 4.6f, 1.3f, false, 130f);
            WawerIglak(-6.8f, 105f, 6.6f, 3.4f, true, 40f);
        });
        foreach (var (tx, tz, th) in new[]
        {
            // 8 drzew ogrodu oraz 2 przeniesione z obrysu powiększonego domu.
            (-31f, 87f, 8.5f), (31f, 87f, 9f), (-33f, 104f, 7.5f), (33f, 106f, 8f),
            (-30f, 124f, 9.5f), (28f, 128f, 8.5f), (-14f, 129f, 7f), (17f, 113f, 6.5f),
            (-18.8f, 116.9f, 9f), (-10.5f, 127.25f, 8.6f),
            // 5 nowych grup w ogrodzie (15 liściastych i 3 świerki poniżej).
            (-20.2f, 130f, 7.1f), (-17.7f, 124f, 8.4f), (-25f, 119.2f, 6.9f),
            (-7.8f, 130.4f, 7.2f), (2.4f, 129.6f, 6.2f), (6.9f, 131f, 7.5f),
            (12.6f, 130.2f, 7.7f), (22.8f, 130.4f, 7.2f), (17f, 125.2f, 6.2f),
            (33.1f, 124.6f, 7.1f), (29.3f, 119.8f, 6.8f), (34.5f, 115.4f, 6.4f),
            (29f, 93.8f, 6.4f), (34f, 96.7f, 7.3f), (24.4f, 88.4f, 6.6f),
            // Dojazd. Naprzemienne kępy po obu stronach, wolna oś widokowa i wszystkie latarnie.
            (-15.8f, 12.6f, 7.8f), (-10.8f, 17.4f, 6.3f), (-18.9f, 20.1f, 6.8f),
            (12.2f, 27.9f, 7.3f), (18.1f, 25.2f, 6.4f), (16.3f, 34.1f, 8.1f),
            (-12.6f, 44.7f, 7.6f), (-18.4f, 48.1f, 8.1f), (-10.8f, 51.3f, 6.3f),
            (16.6f, 53.2f, 7.5f), (11.6f, 60.1f, 6.8f), (20.3f, 62.4f, 7.7f)
        })
            Guard("drzewo przy domu Wawerów", () =>
            {
                var at = Grunt(tx, tz);
                var drzewo = Tree(at, th, tx * 11f + tz);
                if (!drzewo) return;
                // Rzeczywiste granice modelu po losowaniu korony i obrocie. Zachowaj zapas przy rynnach.
                var b = RB(drzewo);
                float zachod = DomX0 - .8f * K, polnoc = DomTylZ + .9f * K;
                if (tx < zachod && tz > DomFrontZ - 2f && tz <= polnoc && b.max.x > zachod)
                    drzewo.transform.localScale *= (zachod - tx) / (b.max.x - tx);
                else if (tz > polnoc && tx > zachod - 6f && tx < DomX1 + 6f && b.min.z < polnoc)
                    drzewo.transform.localScale *= (tz - polnoc) / (tz - b.min.z);
                HardRound(at, 0f, .36f);
                lisciaste++;
            });
        Guard("świerki za tarasem", () =>
        {
            WawerIglak(-24f, 126f, 8.1f, 3.8f, true, 211f);
            WawerIglak(-3.4f, 130.6f, 9.4f, 4f, true, 17f);
            WawerIglak(17.7f, 129.7f, 7.3f, 3.5f, true, 116f);
        });
        foreach (var (bx, bz, bw) in new[]
        {
            // Niższe dosadzenia od wewnętrznej strony pętli, za alejką i przy dojeździe.
            (13.1f, 107.7f, 1.4f), (14.8f, 108.5f, 1.8f), (16.8f, 108.2f, 1.3f),
            (26f, 99.8f, 1.8f), (27.7f, 99f, 1.5f), (28.9f, 100.4f, 1.2f),
            (31.4f, 111.9f, 1.6f), (32.6f, 110.6f, 1.4f), (31.8f, 114.1f, 1.3f),
            (19.1f, 121.3f, 1.6f), (21.3f, 122.1f, 1.9f), (22.9f, 121.8f, 1.1f),
            (13.2f, 124.6f, 1.4f), (14.3f, 126.1f, 1.6f),
            (-12.2f, 13.8f, 1.4f), (-13.7f, 14.9f, 1.8f), (13.8f, 30.5f, 1.8f), (12.3f, 31.9f, 1.4f),
            (-10.2f, 47.5f, 1.5f), (-12f, 48.6f, 1.8f), (14.7f, 58.2f, 1.6f), (15.9f, 59.6f, 1.4f)
        })
            Guard("krzewy przy domu Wawerów", () =>
            {
                Vector3 at = Grunt(bx, bz);
                if (!Bush(at, bw, bx * 23f + bz)) return;
                HardRound(at, 0f, bw * .5f);
                krzewy++;
            });
        Debug.Log($"MISTRZOWIE_WAWER_OGROD lisciaste={lisciaste}/37 iglaki={iglaki}/7 dodatkowe_krzewy={krzewy}/22");
        if (lisciaste != 37 || iglaki != 7 || krzewy != 22)
            BraxBuildQuality.Warn("DO POPRAWKI DOM_WAWEROW niepełna zieleń ogrodu i dojazdu");
    }
}

// The Wawer family's house on its hill north of road Z935: the street mouth, the two parts of the estate's generator (the hill
// with the yard; the house, turned to face the city and set on the plateau), the far land's press.
public static class BraxChampionsDomWawerow
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/DomWawerow";
    /// <summary>where the house's inside keeps its meshes (BraxClaudeOsiedle.WnetrzeWawerow)</summary>
    public static string Meshes => Folder;
    // plan units (layout.DOM_WAWEROW_*): the drive's axis on Z935, the road's north kerb, the sidewalk's far edge, the region's edge
    public const float DojazdX = 300f, KrawedzZ935 = 945f, ChodnikZ = 952f, RegionZ = 1000f;
    public const float ChodnikMiasta = .16f, ObrzezeWjazdu = .25f;
    public const float ObrotDomu = 90f;                                                // the estate's front (+x) to the world's south
    public const float DociskRant = 15f;                                               // the far land is pressed up to this far inside the hill's rim
    public const string Nazwa = "MIASTO MISTRZÓW | DOM RODZINY WAWERÓW", NazwaWjazdu = "MIASTO MISTRZÓW | WJAZD DO DOMU WAWERÓW";
    public static int Zbudowane;
    public static bool DociskUstawiony;

    /// <summary>half the street mouth and half the drive's strip in plan units: 5 m of asphalt between the 0.25 edging stones</summary>
    public static float PolWjazdu => BraxClaudeOsiedle.PodjazdPol / K + ObrzezeWjazdu;
    /// <summary>the hill's frame in the world: x 0 on the drive's axis, z 0 on the region's edge, y 0 the plateau (the lower lawn
    /// 2 cm + 0.14 under the city's sidewalk level, as the estates' lawns)</summary>
    public static Vector3 Wzgorze => new Vector3(DojazdX * K, ChodnikMiasta * K - BraxClaudeOsiedle.ChodnikPrzystanku + BraxClaudeOsiedle.WzgorzeH, RegionZ * K);
    /// <summary>the house turned a quarter turn (world x = this.x + K * estate z, world z = this.z - K * estate x): its door on the drive's
    /// axis, its front wall DomFrontZ north of the region's edge, its zero on the plateau</summary>
    public static Vector3 Dom => new Vector3(Wzgorze.x - K * BraxClaudeOsiedle.WawerDrzwiZ, Wzgorze.y, Wzgorze.z + BraxClaudeOsiedle.DomFrontZ + K * BraxClaudeOsiedle.WawerFrontX);
    public static float AsfaltY => Wzgorze.y - BraxClaudeOsiedle.WzgorzeH + BraxClaudeOsiedle.OsiedleAsfalt;

    /// <summary>The far land's press (plan units): 1 m under the hill's own surface, inside its rim by DociskRant - the rim itself
    /// lies under (or stands as a stone skirt over) the land that is left.</summary>
    public static float Docisk(float x, float z)
    {
        float lx = x * K - Wzgorze.x, lz = z * K - Wzgorze.z;
        if (Mathf.Abs(lx) >= BraxClaudeOsiedle.WzgorzeW - DociskRant || lz <= -45f || lz >= BraxClaudeOsiedle.WzgorzeD - DociskRant) return float.PositiveInfinity;
        return (Wzgorze.y + BraxClaudeOsiedle.WzgorzeY(lz) - .02f - 1f) / K;
    }

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane = 0; DociskUstawiony = false;
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var wjazd = new GameObject(NazwaWjazdu + " | ulica Z935, x 300 (owner 7.12)").transform; wjazd.SetParent(parent, false);
        var asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("wawer_wjazd_asfalt", "clean_asphalt", 2.1f, Color.white);
        var chodnik = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!chodnik) chodnik = BraxChampionsFoundation.SourceMaterial("wawer_wjazd_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        var kraweznik = BraxChampionsPromenadeFurniture.Kerb;
        if (!kraweznik) kraweznik = BraxChampionsFoundation.SourceMaterial("wawer_wjazd_granit", "granite_tile_03", 1.6f, new Color(.80f, .82f, .86f));
        BraxChampionsDriveMouth.Build(wjazd, new BraxChampionsDriveMouth.Spec
        {
            id = "DOM WAWERÓW street mouth (Z935 north sidewalk)", alongX = true, edge = KrawedzZ935, dir = 1f,
            u0 = DojazdX - PolWjazdu, u1 = DojazdX + PolWjazdu, R = 3f, depth = ChodnikZ - KrawedzZ935, topEnd = AsfaltY / K, unit = K, assetDir = Folder
        }, asfalt, chodnik, kraweznik);

        string brak = null;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla) brak = "brak źródeł osiedla (unity-tools/claude/fetch_osiedle.py nie pobrał tekstur i modeli)";
        else
            try
            {
                var g = BraxClaudeOsiedle.WzgorzeWawerowDlaMiasta(Nazwa + " (z osiedla, nowa działka; owner 7.12) | wzgórze, podjazd, ogrodzenie, ogród", Wzgorze,
                    (ChodnikZ - RegionZ) * K, PolWjazdu * K, BraxClaudeOsiedle.ChodnikPrzystanku);
                if (parent) g.SetParent(parent, true);
                BraxChampionsFoundation.Optional("Wawer | oryginalne drzewa", () => BraxWawerFloraBuild.Ustaw(g));
                BraxChampionsFoundation.Optional("Rodeo Wawer | pokaz", () => BraxChampionsPokazWawerBuild.Zbuduj(g));
                var uwagi = new List<string>(BraxClaudeOsiedle.UwagiCzesci);
                // the land goes under the hill before anything can fail on the house: the hill must not lie buried
                var poprzedni = BraxChampionsHorizon.Docisk;
                BraxChampionsHorizon.Docisk = (x, z) => Mathf.Min(poprzedni != null ? poprzedni(x, z) : float.PositiveInfinity, Docisk(x, z));
                DociskUstawiony = true;
                try
                {
                    var dom = BraxClaudeOsiedle.DomWawerowDlaMiasta("dom rodziny Wawerów (bryła z osiedla, tynk malowany)", Dom, ObrotDomu);
                    // Układ lokalny geometrii, wyposażenia, drzwi i kolizji pozostaje w metrach.
                    // Wartość Dom już kompensuje skalę względem środka wejścia, nie środka świata.
                    dom.localScale = Vector3.one * K;
                    dom.SetParent(g, true);
                    BraxChampionsFoundation.Optional("Wawer | odbicia szyb", () => BraxWawerSzybyBuild.Ustaw(g, dom));
                    Vector3 prog = dom.TransformPoint(new Vector3(BraxClaudeOsiedle.WawerFrontX, 0f, BraxClaudeOsiedle.WawerDrzwiZ));
                    if (Vector3.Distance(prog, Wzgorze + Vector3.forward * BraxClaudeOsiedle.DomFrontZ) > .005f)
                        throw new InvalidOperationException("Próg poza osią podjazdu Domu Wawerów");
                    uwagi.AddRange(BraxClaudeOsiedle.UwagiCzesci);
                    Zbudowane = 1;
                }
                catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI DOM_WAWEROW dom nie stanął (działka, ogrodzenie i podjazd są): " + ex.GetType().Name + ": " + ex.Message); }
                foreach (var u in uwagi)
                    if (u.StartsWith("BŁĄD") || u.StartsWith("brak") || u.Contains("nie zaimportował")) BraxBuildQuality.Warn("DO POPRAWKI DOM_WAWEROW " + u);
                Debug.Log("MISTRZOWIE_DOM_WAWEROW house=" + Zbudowane + " hill world x " + (Wzgorze.x - BraxClaudeOsiedle.WzgorzeW).ToString("F1") + ".." + (Wzgorze.x + BraxClaudeOsiedle.WzgorzeW).ToString("F1")
                          + " z " + Wzgorze.z.ToString("F1") + ".." + (Wzgorze.z + BraxClaudeOsiedle.WzgorzeD).ToString("F1") + " plateau y " + Wzgorze.y.ToString("F3") + " (+" + BraxClaudeOsiedle.WzgorzeH
                          + " m) drive from the sidewalk z " + (ChodnikZ * K).ToString("F1") + " asphalt y " + AsfaltY.ToString("F3") + " front wall z " + (Wzgorze.z + BraxClaudeOsiedle.DomFrontZ).ToString("F1"));
                return g;
            }
            catch (Exception ex) { brak = ex.GetType().Name + ": " + ex.Message; }
        BraxBuildQuality.Warn("DO POPRAWKI DOM_WAWEROW " + brak + " - domu i działki nie ma, za wjazdem z Z935 sam trawnik miasta");
        return BraxChampionsParkCentralny.TrawnikMiasta(parent, Nazwa + " | sam trawnik (nie zbudowano)", "dom_wawerow_trawnik_zastepczy",
            DojazdX - PolWjazdu, ChodnikZ, 2f * PolWjazdu, RegionZ - ChodnikZ);
    }
}

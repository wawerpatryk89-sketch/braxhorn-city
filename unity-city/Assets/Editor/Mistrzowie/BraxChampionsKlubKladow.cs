using System.Collections.Generic;
using UnityEngine;
using T = BraxChampionsTorKladow;
using W = BraxWnetrzaKit;

/// <summary>THE QUAD CLUB round the rental booth (owner 24.11.2026 19:31 "bardziej luksusowo ... koło tego wypożyczalni", his
/// picks "Kłady na podestach" + "Taras nad torem"; the models: the motorsport clubhouses and the paddock hospitality of MotoGP -
/// raised terraces over the track, floor-to-ceiling glass, timber, lounge seating facing it).
///   - The rental plaza before the booth: large granite tiles (Poly Haven Granite Tile 04, 2 m), the six quads in their stalls
///     (owner 30.11 01:15 "żadnych podestów, jakieś boksy"): rubber floors, timber partitions with steel caps, numbered back
///     walls, three either side of the walk to the booth's counter, the quads facing out to the paddock; under the canopy:
///     a 37 x 17 m flat black roof on five slim columns, its underside timber (Hinoki Planks), BRAXHORN QUAD CLUB in gold along
///     its front; the feather flags at its front corners.
///   - The VIP terrace over the start: 28 x 9 m, its deck 2.6 m up on black steel (the start gate right below it, the
///     motocross field beyond), the decking Hinoki Planks, a glass balustrade 1.1 m with a teak handrail (the building
///     code's 1.1 m for a terrace), open-riser stairs down its west side (16 x 16.25 cm, 30 cm treads); along the glass five marble-topped bar
///     tables with teak stools (facing the track), behind them three lounges - a teak sofa and two armchairs with bouclé
///     cushions (Poly Haven Curly Teddy Natural, the owner's list), a marble coffee table, a 3 x 3 m cantilever parasol (Terlenka
///     canvas) - and four planters with young pines (the forest's own cards); BRAXHORN VIP on its fascia.
/// Real sizes (outdoor lounge furniture: a 3-seat sofa 210 x 85 cm, seat 44 cm; a bar table 70 x 70 x 105; a stool seat 76),
/// x K as everything. Nothing glows (no LED lines: the owner's rule).</summary>
public static class BraxChampionsKlubKladow
{
    static float K => BraxClaudeOsiedle.K;
    // the plaza before the booth (the booth's plinth from z 995.9), its canopy
    public const float PlacX0 = -80f, PlacX1 = -44f, PlacZ0 = 976.5f, PlacZ1 = 995.8f, PlacH = .12f;
    public const float WiataH = 4.3f, WiataX0 = -80.5f, WiataX1 = -43.5f, WiataZ0 = 977.6f, WiataZ1 = 995.6f;
    // the rental's bays (owner 30.11 01:15 "kłady stoją na jakichś podestach, bez sensu, żadnych podestów, jakieś boksy"; 01:49
    // "kłady poustawiać gdzieś jako do wypożyczalni"): six stalls under the canopy, three either side of the walk to the
    // booth's counter, each 3.2 m wide and 4.2 m deep, the quad on its rubber floor facing out to the paddock; (30.11 02:29: the
    // office moved into the clubhouse under the terrace - the six stalls side by side, one timber wall behind them all)
    public const float BoksW = 3.2f, BoksD = 4.2f, BoksTylZ = 995.3f, BoksH = 1.25f, TylH = 3.4f, SrodekX = -62f, Przejscie = 0f;
    // the terrace over the start (the start gate at x -72 below it)
    // (30.11: a storey high over the clubhouse's ground floor - the rental office - not a deck on stilts)
    public const float TX0 = -91f, TX1 = -63f, TZ0 = 937.5f, TZ1 = 946.5f, TH = 3.6f, Balustrada = 1.1f;
    public const float SchodyZ0 = 940f, SchodyZ1 = 944f, Stopien = .163636f, Bieg = .3f;   // the stairs down its west side, 4 m wide
    public const int Stopni = 22;
    // the clubhouse's ground floor under the terrace (owner 30.11 02:29 "to biuro wypożyczalni … to jest kpina, to nie biuro";
    // 02:31 "popatrz na internecie": the motorsport clubhouses - Area 27, Ten Tenths - a dark clad two-storey box, floor-to-
    // ceiling glass under a deep timber soffit, the roof a terrace over the track): its walls 1.2 m in under the terrace's
    // front (a shaded porch along the track), 0.3 m in elsewhere; its entrance in the east end facing the car park
    public const float KX0 = TX0 + .3f, KX1 = TX1 - .3f, KZ0 = TZ0 + 1.2f, KZ1 = TZ1 - .3f, KDrzwiZ = 942f;

    static Material granit, deski, teak, marmur, boucle, plotno, guma, drewnoBoksu, szklo, szkloKlubu, elewacja, terrazzo, sufit;
    static void Materialy()
    {
        granit = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_granit", "granite_tile_04", 2f, new Color(1.02f, 1f, .98f));
        deski = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_deski", "hinoki_planks", 1.89f, Color.white);
        teak = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_teak", "teak_veneer", 1f, Color.white);
        marmur = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_marmur", "marble_01", 1.5f, Color.white);
        boucle = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_boucle", "curly_teddy_natural", .336f, Color.white);
        plotno = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_plotno", "terlenka", .266f, new Color(1.08f, 1.06f, 1.02f));
        guma = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_guma", "rubber_tiles", 1f, new Color(.55f, .55f, .57f));   // the stalls' rubber floor
        drewnoBoksu = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_boks", "hinoki_planks", 1.89f, Color.white);   // as the canopy's soffit
        szklo = BraxChampionsHarbour.Surface("tor_kladow_klub_szklo", new Color(.72f, .80f, .84f, .22f), .04f, 0f, null, true);
        szkloKlubu = BraxChampionsHarbour.Surface("tor_kladow_klub_szklo_okna", new Color(.30f, .36f, .40f, .38f), .03f, .2f, null, true);   // tinted glazing
        elewacja = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_elewacja", "rectangular_facade_tiles", 1.2f, Color.white);   // dark vertical ceramic cladding
        terrazzo = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_terrazzo", "terrazzo_tiles", 1.2f, Color.white);
        sufit = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_sufit", "white_stucco_02", 2f, new Color(1.05f, 1.04f, 1.02f));
    }

    public static int Klady;

    /// <summary>The plaza, the stalls with the six quads, the canopy, the flags; the terrace.</summary>
    public static void Zbuduj(Transform g, BraxChampionsMeshBatch b, float y, BraxChampionsTorCzas czas, AudioClip wolne, AudioClip jazda)
    {
        Materialy();
        BraxChampionsLasKladow.Dodatkowe.Clear();
        BraxChampionsLasKladow.Dodatkowe.AddRange(T.DrzewaParkingu);                // the car park's islands' trees
        Plac(g, b, y, czas, wolne, jazda);
        Taras(b, y);
    }

    // ---------------------------------------------------------------- the rental plaza
    static void Plac(Transform g, BraxChampionsMeshBatch b, float y, BraxChampionsTorCzas czas, AudioClip wolne, AudioClip jazda)
    {
        float yp = y + PlacH;
        b.BoxMinMax(granit, PlacX0, PlacX1, y - .08f, yp, PlacZ0, PlacZ1);
        W.Kolizja(new Vector3((PlacX0 + PlacX1) * .5f, (y - .08f + yp) * .5f, (PlacZ0 + PlacZ1) * .5f) * K, new Vector3(PlacX1 - PlacX0, PlacH + .08f, PlacZ1 - PlacZ0) * K, Quaternion.identity);
        // the six stalls: a rubber floor (Poly Haven Rubber Tiles) in a brushed steel edge, timber partitions (Hinoki Planks)
        // 1.25 m high with a steel cap, a back wall 2.6 m with the stall's number; the quad on the floor facing out
        var miejsca = new Vector3[BraxChampionsKlady.Flota.Length];
        float zt = BoksTylZ, zf = zt - BoksD;
        for (int i = 0; i < miejsca.Length; i++)
        {
            float x0 = i < 3 ? SrodekX - Przejscie * .5f - (3 - i) * BoksW : SrodekX + Przejscie * .5f + (i - 3) * BoksW, x1 = x0 + BoksW, xc = (x0 + x1) * .5f;
            b.BoxMinMax(guma, x0 + .06f, x1 - .06f, yp, yp + .02f, zf + .06f, zt - .06f);
            b.BoxMinMax(T.stal, x0 + .02f, x1 - .02f, yp, yp + .015f, zf, zf + .06f);                                   // the floor's front edge
            b.BoxMinMax(drewnoBoksu, x0, x1, yp, yp + TylH, zt - .1f, zt);                                             // the back wall
            b.BoxMinMax(T.stal, x0, x1, yp + TylH, yp + TylH + .05f, zt - .12f, zt + .02f);
            BraxChampionsLetters3D.Text(b, T.zloto, T.czern, (i + 1).ToString(), new Vector3(xc, yp + 1.55f, zt - .11f), 180f, .42f, .03f, .14f, 0f);
            W.Kolizja(new Vector3(xc, yp + TylH * .5f, zt - .05f) * K, new Vector3(BoksW, TylH, .1f) * K, Quaternion.identity);
            foreach (float xs in new[] { x0, x1 })
            {
                if (i != 0 && xs == x0) continue;                                                                         // shared partitions once
                b.BoxMinMax(drewnoBoksu, xs - .04f, xs + .04f, yp, yp + BoksH, zf, zt - .1f);
                b.BoxMinMax(T.stal, xs - .05f, xs + .05f, yp + BoksH, yp + BoksH + .04f, zf, zt - .1f);
                W.Kolizja(new Vector3(xs, yp + BoksH * .5f, (zf + zt - .1f) * .5f) * K, new Vector3(.1f, BoksH, BoksD - .1f) * K, Quaternion.identity);
            }
            miejsca[i] = new Vector3(xc, yp + .02f, zt - BoksD * .55f);
        }
        // the wall on either side of the stalls to the canopy's ends, BRAXHORN QUAD CLUB over the stalls
        float sx0 = SrodekX - 3 * BoksW, sx1 = SrodekX + 3 * BoksW;
        foreach (var (a0, a1) in new[] { (WiataX0 + .8f, sx0), (sx1, WiataX1 - .8f) })
        {
            b.BoxMinMax(drewnoBoksu, a0, a1, yp, yp + TylH, zt - .1f, zt);
            b.BoxMinMax(T.stal, a0, a1, yp + TylH, yp + TylH + .05f, zt - .12f, zt + .02f);
            W.Kolizja(new Vector3((a0 + a1) * .5f, yp + TylH * .5f, zt - .05f) * K, new Vector3(a1 - a0, TylH, .1f) * K, Quaternion.identity);
        }
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "BRAXHORN QUAD CLUB", new Vector3(SrodekX, yp + 2.6f, zt - .11f), 180f, .45f, .04f, .14f, 6 * BoksW - 1f);
        // the quads in them, facing the paddock
        Klady = 0;
        for (int i = 0; i < BraxChampionsKlady.Flota.Length; i++)
        {
            var f = BraxChampionsKlady.Flota[i];
            try
            {
                var go = BraxChampionsKlady.Postaw(g, f.model, f.kolor, f.napis, miejsca[i] * K, 180f, czas, wolne, jazda);
                if (go) Klady++;
            }
            catch (System.Exception e) { BraxBuildQuality.Warn("DO POPRAWKI TOR_KLADOW_KLAD " + f.napis + ": " + e.Message); }
        }
        // the canopy: a flat black roof (its fascia 45 cm), its underside timber inset 10 cm, on five slim columns
        float yw = y + WiataH;
        b.BoxMinMax(T.czern, WiataX0, WiataX1, yw, yw + .45f, WiataZ0, WiataZ1);
        b.BoxMinMax(deski, WiataX0 + .1f, WiataX1 - .1f, yw - .06f, yw - .01f, WiataZ0 + .1f, WiataZ1 - .1f);
        foreach (var (cx, cz) in new[] { (WiataX0 + 2f, WiataZ0 + .5f), (WiataX1 - 2f, WiataZ0 + .5f), (WiataX0 + 2f, WiataZ1 - .5f), (SrodekX, WiataZ1 - .5f), (WiataX1 - 2f, WiataZ1 - .5f) })
        {
            b.BoxMinMax(T.czern, cx - .12f, cx + .12f, yp, yw - .06f, cz - .12f, cz + .12f);
            W.Kolizja(new Vector3(cx, (yp + yw) * .5f, cz) * K, new Vector3(.24f, WiataH - PlacH, .24f) * K, Quaternion.identity);
        }
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "BRAXHORN QUAD CLUB", new Vector3(SrodekX, yw + .08f, WiataZ0 - .01f), 180f, .3f, .03f, .14f, WiataX1 - WiataX0 - 4f);
        // along the plaza's front, outside the stalls' way out: two planters with young pines and two teak benches
        int nd = 0;
        foreach (float px in new[] { -76.5f, -47.5f })
        {
            float pz = PlacZ0 + .9f;
            b.BoxMinMax(T.czern, px - .5f, px + .5f, yp, yp + .75f, pz - .5f, pz + .5f);
            b.BoxMinMax(T.sciolka, px - .44f, px + .44f, yp + .75f, yp + .77f, pz - .44f, pz + .44f);
            W.Kolizja(new Vector3(px, yp + .375f, pz) * K, new Vector3(1f, .75f, 1f) * K, Quaternion.identity);
            BraxChampionsLasKladow.Dodatkowe.Add(new BraxChampionsLasKladow.Drzewo { x = px, z = pz, y = yp + .77f, karta = nd % 2 == 0 ? 6 : 7, skala = 1.9f + .1f * nd, obrot = 53f * nd, odcien = 0f });
            nd++;
        }
        foreach (float bx in new[] { -73.5f, -50.5f })
        {
            float bz = PlacZ0 + .9f;
            b.BoxMinMax(T.czern, bx - 1.1f, bx - .95f, yp, yp + .42f, bz - .2f, bz + .2f); b.BoxMinMax(T.czern, bx + .95f, bx + 1.1f, yp, yp + .42f, bz - .2f, bz + .2f);
            b.BoxMinMax(teak, bx - 1.2f, bx + 1.2f, yp + .42f, yp + .47f, bz - .22f, bz + .22f);
            W.Kolizja(new Vector3(bx, yp + .24f, bz) * K, new Vector3(2.4f, .47f, .44f) * K, Quaternion.identity);
        }
        // the two feather flags at the plaza's front corners (black, gold edge, orange)
        foreach (float fx in new[] { PlacX0 - 1.5f, PlacX1 + .7f })
        {
            float fz = PlacZ0 - .8f;
            b.Cylinder(T.stal, new Vector3(fx, y, fz), .03f, 4.2f, 8);
            b.BoxMinMax(T.czern, fx, fx + .75f, y + 1.45f, y + 4.1f, fz - .02f, fz + .02f);
            b.BoxMinMax(T.zloto, fx + .75f, fx + .82f, y + 1.2f, y + 4.1f, fz - .03f, fz + .03f);
            b.BoxMinMax(T.pomarancz, fx, fx + .75f, y + 1.2f, y + 1.45f, fz - .03f, fz + .03f);
        }
    }

    // ---------------------------------------------------------------- the VIP terrace over the start
    public static int Siedzisk;
    static void Taras(BraxChampionsMeshBatch b, float y)
    {
        float yd = y + TH, xm = (TX0 + TX1) * .5f;
        // the deck: a black steel slab (its fascia) and the decking on it (no face under the decking: nothing coplanar)
        b.BoxMinMax(T.czern, TX0, TX1, yd - .4f, yd - .05f, TZ0, TZ1);
        b.Box(deski, new Vector3(xm, yd - .025f, (TZ0 + TZ1) * .5f), new Vector3(TX1 - TX0 - .04f, .05f, TZ1 - TZ0 - .04f), Quaternion.identity, false);
        W.Kolizja(new Vector3(xm, yd - .2f, (TZ0 + TZ1) * .5f) * K, new Vector3(TX1 - TX0, .4f, TZ1 - TZ0) * K, Quaternion.identity);
        // its front columns along the porch: 0.5 m square, clad as the walls
        foreach (float cx in new[] { TX0 + .35f, -84f, -77f, -70f, TX1 - .35f })
        {
            b.BoxMinMax(elewacja, cx - .25f, cx + .25f, y, yd - .4f, TZ0 + .1f, TZ0 + .6f);
            W.Kolizja(new Vector3(cx, y + (TH - .4f) * .5f, TZ0 + .35f) * K, new Vector3(.5f, TH - .4f, .5f) * K, Quaternion.identity);
        }
        b.BoxMinMax(deski, TX0 + .05f, TX1 - .05f, yd - .45f, yd - .41f, TZ0 + .05f, KZ0);                // the porch's timber soffit
        Klubowy(b, y, yd);
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "BRAXHORN VIP", new Vector3(xm, yd - .33f, TZ0 - .01f), 180f, .2f, .02f, .16f, 12f);
        // the glass balustrade with its teak handrail: the front full length, the sides between, the back either side of the stairs
        float hr = yd + Balustrada;
        void Odcinek(float x0, float x1, float z0, float z1, bool wzdluzX)
        {
            if (wzdluzX) { b.BoxMinMax(szklo, x0 + .05f, x1 - .05f, yd, hr - .06f, (z0 + z1) * .5f - .01f, (z0 + z1) * .5f + .01f); }
            else { b.BoxMinMax(szklo, (x0 + x1) * .5f - .01f, (x0 + x1) * .5f + .01f, yd, hr - .06f, z0 + .05f, z1 - .05f); }
            b.BoxMinMax(teak, x0, x1, hr - .06f, hr, z0, z1);
            W.Kolizja(new Vector3((x0 + x1) * .5f, yd + Balustrada * .5f, (z0 + z1) * .5f) * K, new Vector3(Mathf.Max(x1 - x0, .1f), Balustrada, Mathf.Max(z1 - z0, .1f)) * K, Quaternion.identity);
        }
        Odcinek(TX0, TX1, TZ0, TZ0 + .08f, true);
        Odcinek(TX0, TX1, TZ1 - .08f, TZ1, true);
        Odcinek(TX0, TX0 + .08f, TZ0 + .08f, SchodyZ0, false);
        Odcinek(TX0, TX0 + .08f, SchodyZ1, TZ1 - .08f, false);
        Odcinek(TX1 - .08f, TX1, TZ0 + .08f, TZ1 - .08f, false);
        // the stairs: open risers, teak treads on two black stringers, a teak handrail each side; the walk up a ramp collider
        // (16 risers, 15 treads: 4.5 m down to the west)
        float dl = (Stopni - 1) * Bieg;
        for (int k = 0; k < Stopni - 1; k++)
        {
            float top = y + (k + 1) * Stopien, x1 = TX0 - (Stopni - 2 - k) * Bieg, x0 = x1 - Bieg;
            b.BoxMinMax(teak, x0, x1, top - .05f, top, SchodyZ0 + .15f, SchodyZ1 - .15f);
        }
        var dol = new Vector3(TX0 - dl, y, 0f); var gora = new Vector3(TX0, yd, 0f); var kier = (gora - dol).normalized; float dlug = (gora - dol).magnitude;
        var obr = Quaternion.LookRotation(kier, Vector3.up);
        foreach (float sz in new[] { SchodyZ0 + .07f, SchodyZ1 - .07f })
        {
            var mid = new Vector3(TX0 - dl * .5f, (y + yd) * .5f - .12f, sz);
            b.Box(T.czern, mid, new Vector3(.1f, .3f, dlug), obr);
            b.Tube(teak, new Vector3(TX0 - dl, y + .9f, sz), new Vector3(TX0, yd + .9f, sz), .03f, 10);
            for (int k = 0; k <= 2; k++) { float t = k / 2f; var p = Vector3.Lerp(new Vector3(TX0 - dl + .15f, y, sz), new Vector3(TX0 - .15f, yd, sz), t); b.BoxMinMax(T.czern, p.x - .02f, p.x + .02f, p.y, p.y + .88f, sz - .02f, sz + .02f); }
        }
        var srodekRampy = new Vector3(TX0 - dl * .5f, (y + yd) * .5f, (SchodyZ0 + SchodyZ1) * .5f) - obr * Vector3.up * .05f;
        W.Kolizja(srodekRampy * K, new Vector3(SchodyZ1 - SchodyZ0, .1f, dlug) * K, obr);

        // along the glass: five bar tables, two stools each on the deck's side, facing the track
        Siedzisk = 0;
        foreach (float x in new[] { -88f, -82.4f, -76.8f, -71.2f, -65.6f })
        {
            float z = TZ0 + .75f;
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
        // three lounges: a teak sofa facing the track, two armchairs facing each other, a marble coffee table, a cantilever parasol
        foreach (float x in new[] { -85f, -77f, -69f })
        {
            Sofa(b, new Vector3(x, yd, 944.9f), 0f, 2.1f); Siedzisk += 3;
            Sofa(b, new Vector3(x - 1.75f, yd, 943.0f), -90f, .85f); Sofa(b, new Vector3(x + 1.75f, yd, 943.0f), 90f, .85f); Siedzisk += 2;   // facing each other
            b.BoxMinMax(teak, x - .55f, x + .55f, yd, yd + .3f, 942.7f, 943.3f);
            b.BoxMinMax(marmur, x - .6f, x + .6f, yd + .3f, yd + .34f, 942.65f, 943.35f);
            W.Kolizja(new Vector3(x, yd + .17f, 943f) * K, new Vector3(1.2f, .34f, .7f) * K, Quaternion.identity);
            Parasol(b, new Vector3(x + 2.1f, yd, 945.95f), new Vector3(x, yd, 943.4f));
        }
        // the four planters at the deck's corners, a young pine in each (the forest's own cards)
        int n = 0;
        foreach (var (px, pz) in new[] { (TX0 + .75f, TZ0 + .75f), (TX1 - .75f, TZ0 + .75f), (TX0 + .75f, TZ1 - .75f), (TX1 - .75f, TZ1 - .75f) })
        {
            b.BoxMinMax(T.czern, px - .5f, px + .5f, yd, yd + .9f, pz - .5f, pz + .5f);
            b.BoxMinMax(T.sciolka, px - .44f, px + .44f, yd + .9f, yd + .92f, pz - .44f, pz + .44f);
            W.Kolizja(new Vector3(px, yd + .45f, pz) * K, new Vector3(1f, .9f, 1f) * K, Quaternion.identity);
            BraxChampionsLasKladow.Dodatkowe.Add(new BraxChampionsLasKladow.Drzewo { x = px, z = pz, y = yd + .9f, karta = n % 2 == 0 ? 7 : 6, skala = 2f + .1f * n, obrot = 37f * n, odcien = 0f });
            n++;
        }
    }

    /// <summary>The clubhouse's ground floor: the quad rental's office (reception, the helmet wall, a lounge) behind floor-to-
    /// ceiling glass to the track and to the paddock, its ends clad (Rectangular Facade Tiles), the entrance in the east end under
    /// a steel canopy with WYPOŻYCZALNIA KŁADÓW over it; terrazzo, a white ceiling, warm lights.</summary>
    static void Klubowy(BraxChampionsMeshBatch b, float y, float yd)
    {
        float ys = yd - .42f, yg = 3.0f;                                                  // the ceiling; the glass to 3.0 m
        b.BoxMinMax(granit, KX0 - .1f, KX1 + 1.6f, y - .05f, y + .15f, KZ0 - .1f, KZ1 + .1f);   // its plinth, the step at the door
        b.BoxMinMax(terrazzo, KX0 + .2f, KX1 - .2f, y + .15f, y + .17f, KZ0 + .1f, KZ1 - .1f);
        b.BoxMinMax(sufit, KX0 + .2f, KX1 - .2f, ys - .02f, ys, KZ0 + .1f, KZ1 - .1f);
        // the long sides: glass between black mullions every 1.75 m, a clad band over it to the terrace's slab
        foreach (float zc in new[] { KZ0, KZ1 })
        {
            for (float x = KX0; x < KX1 - .01f; x += 1.75f)
            {
                float x1 = Mathf.Min(x + 1.75f, KX1);
                b.BoxMinMax(T.czern, x - .05f, x + .05f, y + .15f, y + yg, zc - .06f, zc + .06f);
                b.BoxMinMax(szkloKlubu, x + .05f, x1 - .05f, y + .17f, y + yg, zc - .02f, zc + .02f);
            }
            b.BoxMinMax(T.czern, KX1 - .05f, KX1, y + .15f, y + yg, zc - .06f, zc + .06f);
            b.BoxMinMax(T.czern, KX0, KX1, y + yg, y + yg + .08f, zc - .07f, zc + .07f);
            b.BoxMinMax(elewacja, KX0, KX1, y + yg + .08f, yd - .4f, zc - .1f, zc + .1f);
            W.Kolizja(new Vector3((KX0 + KX1) * .5f, y + 1.6f, zc) * K, new Vector3(KX1 - KX0, 3.2f, .12f) * K, Quaternion.identity);
        }
        // the ends: clad, the west one whole (the stairs beside it), the east one with the entrance (a 2.4 m glazed door)
        b.BoxMinMax(elewacja, KX0 - .25f, KX0, y + .15f, yd - .4f, KZ0 - .1f, KZ1 + .1f);
        W.Kolizja(new Vector3(KX0 - .125f, y + 1.6f, (KZ0 + KZ1) * .5f) * K, new Vector3(.25f, 3.2f, KZ1 - KZ0) * K, Quaternion.identity);
        float d0 = KDrzwiZ - 1.2f, d1 = KDrzwiZ + 1.2f;
        b.BoxMinMax(elewacja, KX1, KX1 + .25f, y + .15f, yd - .4f, KZ0 - .1f, d0);
        b.BoxMinMax(elewacja, KX1, KX1 + .25f, y + .15f, yd - .4f, d1, KZ1 + .1f);
        b.BoxMinMax(elewacja, KX1, KX1 + .25f, y + 2.6f, yd - .4f, d0, d1);
        foreach (var (z0, z1) in new[] { (KZ0, d0), (d1, KZ1) }) W.Kolizja(new Vector3(KX1 + .125f, y + 1.6f, (z0 + z1) * .5f) * K, new Vector3(.25f, 3.2f, z1 - z0) * K, Quaternion.identity);
        b.BoxMinMax(T.czern, KX1 + .02f, KX1 + .28f, y + 2.5f, y + 2.6f, d0 - .05f, d1 + .05f);                   // its frame
        foreach (float zf in new[] { d0 - .05f, d1 }) b.BoxMinMax(T.czern, KX1 + .02f, KX1 + .28f, y + .15f, y + 2.6f, zf, zf + .05f);
        b.BoxMinMax(szkloKlubu, KX1 - .1f, KX1 - .06f, y + .17f, y + 2.5f, d1 - .05f, d1 + 1.1f);                 // its leaf slid open
        // the entrance canopy: a black steel box 1.8 m out, its timber soffit; the name over it on the cladding
        b.BoxMinMax(T.czern, KX1 + .25f, KX1 + 2.05f, y + 2.75f, y + 3.15f, d0 - 1.0f, d1 + 1.0f);
        b.BoxMinMax(deski, KX1 + .3f, KX1 + 2.0f, y + 2.73f, y + 2.75f, d0 - .95f, d1 + .95f);
        BraxChampionsLetters3D.Text(b, T.biel, T.czern, "WYPOŻYCZALNIA KŁADÓW", new Vector3(KX1 + 2.06f, y + 2.83f, KDrzwiZ), 90f, .22f, .02f, .14f, d1 - d0 + 1.8f);
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "BRAXHORN QUAD PARK", new Vector3((KX0 + KX1) * .5f, y + yg + .3f, KZ1 + .11f), 0f, .42f, .04f, .14f, KX1 - KX0 - 4f);
        // two planters with young pines either side of the door
        int n = 0;
        foreach (float pz in new[] { d0 - 1.4f, d1 + 1.4f })
        {
            float px = KX1 + 1.1f;
            b.BoxMinMax(T.czern, px - .45f, px + .45f, y + .15f, y + .85f, pz - .45f, pz + .45f);
            b.BoxMinMax(T.sciolka, px - .4f, px + .4f, y + .85f, y + .87f, pz - .4f, pz + .4f);
            W.Kolizja(new Vector3(px, y + .5f, pz) * K, new Vector3(.9f, .7f, .9f) * K, Quaternion.identity);
            BraxChampionsLasKladow.Dodatkowe.Add(new BraxChampionsLasKladow.Drzewo { x = px, z = pz, y = y + .87f, karta = 7 - n, skala = 1.7f, obrot = 40f * n, odcien = 0f });
            n++;
        }
        // inside: the reception counter (timber, a marble top) facing the door, the helmet wall behind it on the west end, the
        // logo over the helmets; the lounge in the east half: two sofas and two armchairs round a marble table, a rug
        float cx = KX0 + 7.5f, cz = (KZ0 + KZ1) * .5f;
        b.BoxMinMax(drewnoBoksu, cx - .4f, cx + .4f, y + .17f, y + 1.05f, cz - 2.6f, cz + 2.6f);
        b.BoxMinMax(marmur, cx - .5f, cx + .45f, y + 1.05f, y + 1.1f, cz - 2.7f, cz + 2.7f);
        W.Kolizja(new Vector3(cx, y + .6f, cz) * K, new Vector3(.9f, 1f, 5.4f) * K, Quaternion.identity);
        b.BoxMinMax(drewnoBoksu, KX0 + .02f, KX0 + .06f, y + .17f, ys, KZ0 + .4f, KZ1 - .4f);                       // the west wall's timber
        Color[] kolory = { new Color(.75f, .06f, .05f), new Color(.08f, .2f, .65f), new Color(.92f, .92f, .9f), new Color(.6f, .85f, .08f), new Color(1f, .42f, .02f), new Color(.38f, .16f, .66f) };
        for (int i = 0; i < 12; i++)
        {
            var kask = BraxChampionsHarbour.Surface("tor_kladow_kask_" + (i % 6), kolory[i % 6], .25f, .1f);
            float kz = cz - 3.75f + (i % 6) * 1.5f, ky = y + (i < 6 ? 1.25f : 1.85f), kx = KX0 + .3f;
            b.BoxMinMax(T.stal, kx - .25f, kx + .12f, ky - .03f, ky, kz - .2f, kz + .2f);                          // its shelf
            b.Lathe(kask, new Vector3(kx, ky, kz), new[] { new Vector2(0f, 0f), new Vector2(.15f, .02f), new Vector2(.16f, .14f), new Vector2(.11f, .26f), new Vector2(0f, .3f) }, 14);
            b.BoxMinMax(T.czern, kx + .13f, kx + .17f, ky + .1f, ky + .17f, kz - .11f, kz + .11f);                   // the visor (towards the room)
        }
        BraxChampionsLetters3D.Text(b, T.zloto, T.czern, "BRAXHORN", new Vector3(KX0 + .08f, y + 2.5f, cz), 90f, .4f, .04f, .14f, 0f);
        float lx = KX1 - 6.5f;
        b.BoxMinMax(plotno, lx - 2f, lx + 2f, y + .17f, y + .18f, cz - 1.6f, cz + 1.6f);                                // the rug
        Sofa(b, new Vector3(lx, y + .17f, cz + 1.25f), 0f, 2.1f);                                                       // facing the track's glass
        Sofa(b, new Vector3(lx, y + .17f, cz - 1.25f), 180f, 2.1f);
        foreach (float sx in new[] { -1f, 1f }) Sofa(b, new Vector3(lx + sx * 1.9f, y + .17f, cz), sx < 0 ? -90f : 90f, .85f);
        b.BoxMinMax(teak, lx - .55f, lx + .55f, y + .17f, y + .47f, cz - .35f, cz + .35f);
        b.BoxMinMax(marmur, lx - .6f, lx + .6f, y + .47f, y + .51f, cz - .4f, cz + .4f);
        // its lights (two warm points under the ceiling)
        foreach (float x in new[] { cx, lx }) W.Lampa("TOR DO KŁADÓW | klub: biuro wypożyczalni lampa", new Vector3(x, ys - .3f, cz) * K, 1.2f, 9f * K, new Color(1f, .9f, .78f));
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

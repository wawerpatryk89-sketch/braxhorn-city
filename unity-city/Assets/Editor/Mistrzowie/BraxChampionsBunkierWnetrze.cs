using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using B = BraxChampionsBunkier;
using W = BraxWnetrzaKit;

/// <summary>
/// THE BUNKER'S OFFICE, WORKSHOP AND BAR (owner 30.11.2026 01:05: "Tu Ci podsyłam materiały, jakieś obrazy, dywany, biurka stare,
/// różne rzeczy … zrobisz konkretne biuro … i konkretny bunkier na te auta. Ma być zajebisty"; 01:18: "każda ściana ma mieć
/// teksturę, płytki, glazury … żeby nie było lipy"). The hall's east 14 m (BraxChampionsBunkier: the cars end at CarX1):
///   - THE OFFICE (north, 10 x 7 m, 3.4 m high): a PRL director's room behind a glazed cherry partition with its door to the
///     aisle - herringbone parquet, raised wooden panels to 2.2 m under warm plaster, a light ceiling with a cherry cornice; the owner's
///     desk with the office chair, the dial telephone, the tea glass and the ID card on it; the eagle, the PZPR sign and the
///     two posters (Cieślewicz, Starowieyski) on the north wall over a cherry sideboard with the Dorota radio; the tiled stove
///     in the corner; the oriental carpet with two 366 armchairs before the Neptun TV; the map of the voivodeships, the Zawisza
///     pennant and the Metron clock on the east wall; an old sofa, a small round table and a side table (Poly Haven, CC0);
///   - THE WORKSHOP (south, open to the aisle): anti-slip concrete, a steel workbench with a pegboard (the FSO plate, the
///     Belma badges), the tyre machine, the compressor, the oil dispenser, the engine on its stand, three stacks of tyres side
///     by side along the wall, the CPN jerrycans, the workshop signs, the ticket punch board, the bus stop sign; Poly Haven's
///     tool chest, vice, racks, drums, welding cart and a car under its cover so it is a working shop, not an empty floor;
///   - THE DISPLAY (before the office, owner 01:57 "na wystawkę", no bar): the Kujawiak figure on a cherry plinth, its sign over it;
///   - the militia uniform on its stand behind the militia Fiat.
/// The models: the owner's own (encrypted pack braxhorn-sklep-bunkier-01, unity-tools/mistrzowie/bunkier/przygotuj_bunkier.py:
/// real sizes, base centred on y = 0, front +z). No pack = the rooms stand finished, empty of his things (logged).
/// </summary>
public static class BraxChampionsBunkierWnetrze
{
    public const string Paczka = "wnetrze_bunkier_01";
    public const float OX0 = -389f, OZ0 = 819.5f, OH = 3.4f, DrzwiX0 = -387.4f, DrzwiX1 = -386.0f, DrzwiH = 2.3f;
    public const float WX1 = -393f, WZ1 = 808f;                                         // the workshop: x WX1..HallX1, z HallZ0..WZ1
    static float K => BraxClaudeOsiedle.K;
    static float F => B.Podloga;
    static Vector3 S(float x, float y, float z) => new Vector3(x, F + y, z) * K;
    public static int Postawione, Brakujace;

    [Serializable] sealed class Model { public string nazwa, plik; public float[] wym; }
    [Serializable] sealed class Katalog { public Model[] modele; }
    static Dictionary<string, Vector3> wym;
    static Vector3 Wym(string n)
    {
        if (wym == null)
        {
            wym = new Dictionary<string, Vector3>();
            string p = BraxMiastoAssety.Baza + Paczka + "/katalog.json";
            if (File.Exists(p))
                foreach (var m in JsonUtility.FromJson<Katalog>(File.ReadAllText(p)).modele ?? new Model[0])
                    if (m.wym != null && m.wym.Length == 3) wym[m.nazwa] = new Vector3(m.wym[0], m.wym[1], m.wym[2]);
        }
        return wym.TryGetValue(n, out var v) ? v : Vector3.zero;
    }

    static Transform grupa;
    /// <summary>The owner's model, its base's centre at (x, y, z) real metres over the floor, its front (+z) turned by yaw.</summary>
    static GameObject Postaw(string nazwa, float x, float y, float z, float yaw, bool kolizja = false, float pitch = 0f, float znika = .012f)
    {
        var src = BraxMiastoAssety.Model(Paczka, nazwa);
        if (!src) { Brakujace++; return null; }
        var o = BraxChampionsModel.Postaw(grupa, src, "BUNKIER | " + nazwa, S(x, y, z), yaw);
        if (!o) { Brakujace++; return null; }
        if (pitch != 0f) o.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        if (kolizja) BraxMiastoAssety.Kolizja(grupa, o, "BUNKIER | " + nazwa + " | kolizja");
        // the small things go when they are a speck on the screen (the hall is 74 m long)
        var lod = o.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(znika, o.GetComponentsInChildren<Renderer>(true)) });
        Postawione++;
        return o;
    }
    /// <summary>On a wall: its face at (x, z) (the wall's surface), its normal into the room, its bottom at y.</summary>
    static GameObject NaScianie(string nazwa, float x, float y, float z, Vector2 n)
    {
        float d = Wym(nazwa).z * .5f + .012f;
        return Postaw(nazwa, x + n.x * d, y, z + n.y * d, Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg);
    }

    static Material panel, tynk, parkiet, sufitBiura, wisnia, blacha, blatWarsztatu, antypo, granit, aksamit, chrom;

    public static void Zbuduj(Transform g)
    {
        Postawione = Brakujace = 0; wym = null;
        grupa = new GameObject("BUNKIER | biuro, warsztat, wystawka (rzeczy właściciela)").transform; grupa.SetParent(g, false);
        panel = BraxChampionsFoundation.SourceMaterial("bunkier_biuro_boazeria", "wooden_panels", 2.1f, Color.white);
        tynk = BraxChampionsFoundation.SourceMaterial("bunkier_biuro_tynk", "beige_wall_001", 2.0f, new Color(1.08f, 1.04f, .96f));
        parkiet = BraxChampionsFoundation.SourceMaterial("bunkier_biuro_parkiet", "herringbone_parquet", 1.8f, Color.white);
        sufitBiura = BraxChampionsFoundation.SourceMaterial("bunkier_biuro_sufit", "beige_wall_001", 2.0f, new Color(1.25f, 1.23f, 1.18f));
        wisnia = BraxChampionsFoundation.SourceMaterial("bunkier_wisnia", "lacquered_cherry_wood", 1.0f, Color.white);
        blacha = BraxChampionsFoundation.SourceMaterial("bunkier_warsztat_blacha", "blue_metal_plate", 1.2f, new Color(.62f, .70f, .64f));
        blatWarsztatu = BraxChampionsFoundation.SourceMaterial("bunkier_warsztat_blat", "wood_table", 1.5f, Color.white);
        antypo = BraxChampionsFoundation.SourceMaterial("bunkier_warsztat_posadzka", "anti_slip_concrete", 2.0f, new Color(1.0f, 1.0f, 1.02f));
        granit = BraxChampionsFoundation.LibraryMarble("bunkier_bar_blat", new Color(.26f, .27f, .27f), 1.0f);
        chrom = BraxChampionsFoundation.LibraryMetal("bunkier_wystawka_chrom", new Color(.82f, .82f, .84f));          // the posts' polished steel
        aksamit = BraxChampionsFoundation.SourceMaterial("bunkier_wystawka_aksamit", "velour_velvet", .5f, new Color(.62f, .06f, .07f));   // the display's rope
        foreach (var m in new[] { panel, tynk, parkiet, sufitBiura, wisnia, blacha, blatWarsztatu, antypo, granit }) BraxChampionsInteriorLight.Apply(m, .9f);
        Biuro();
        Warsztat();
        Wystawka();
        if (B.Gdzie.TryGetValue("milicja", out var mo))
            Postaw("mundur_milicji", mo.x, 0f, B.HallZ0 + .55f + Wym("mundur_milicji").z * .5f, 0f, true);
        Debug.Log("MISTRZOWIE_BUNKIER_WNETRZE models=" + Postawione + " missing=" + Brakujace + (Brakujace > 0 && Postawione == 0
                  ? " (pack " + Paczka + " not decrypted: the office and the workshop stand empty of the owner's things)" : ""));
        if (Brakujace > 0 && Postawione > 0) BraxBuildQuality.Warn("DO POPRAWKI BUNKIER: " + Brakujace + " of the owner's bunker models missing");
    }

    // ---------------------------------------------------------------- the office
    // its inner walls stand 0.42 m in from the hall's (the hall's columns behind them, not in the room)
    public const float Odsuniecie = .42f;
    static void Biuro()
    {
        float x0 = OX0, x1 = B.HallX1 - Odsuniecie, z0 = OZ0, z1 = B.HallZ1 - Odsuniecie;
        // the floor, the ceiling with its cornice, the walls: raised wooden panels to 2.2 m, warm plaster over them
        W.MM(parkiet, x0 * K, x1 * K, F * K, (F + .025f) * K, z0 * K, z1 * K);
        W.MM(sufitBiura, x0 * K, B.HallX1 * K, (F + OH) * K, (F + OH + .12f) * K, (z0 - .08f) * K, B.HallZ1 * K);
        W.MM(panel, x0 * K, x1 * K, F * K, (F + 2.2f) * K, z1 * K, (z1 + .06f) * K, true);
        W.MM(tynk, x0 * K, x1 * K, (F + 2.2f) * K, (F + OH) * K, (z1 + .02f) * K, (z1 + .06f) * K);
        W.MM(panel, x1 * K, (x1 + .06f) * K, F * K, (F + 2.2f) * K, z0 * K, z1 * K, true);
        W.MM(tynk, (x1 + .02f) * K, (x1 + .06f) * K, (F + 2.2f) * K, (F + OH) * K, z0 * K, z1 * K);
        W.MM(wisnia, x0 * K, x1 * K, (F + 2.18f) * K, (F + 2.26f) * K, (z1 - .03f) * K, z1 * K);                   // the panels' top rail
        W.MM(wisnia, (x1 - .03f) * K, x1 * K, (F + 2.18f) * K, (F + 2.26f) * K, z0 * K, z1 * K);
        W.MM(wisnia, x0 * K, x1 * K, (F + OH - .12f) * K, (F + OH) * K, (z1 - .1f) * K, z1 * K);                     // the cornice
        W.MM(wisnia, (x1 - .1f) * K, x1 * K, (F + OH - .12f) * K, (F + OH) * K, z0 * K, z1 * K);
        W.MM(wisnia, x0 * K, x1 * K, F * K, (F + .1f) * K, (z1 - .03f) * K, z1 * K);                                 // the skirting
        W.MM(wisnia, (x1 - .03f) * K, x1 * K, F * K, (F + .1f) * K, z0 * K, z1 * K);
        // the glazed partition: south (z0, the door in it) and west (x0)
        Przegroda(new Vector2(x0, z0), new Vector2(B.HallX1, z0), DrzwiX0, DrzwiX1);
        Przegroda(new Vector2(x0, z0), new Vector2(x0, B.HallZ1), float.NaN, float.NaN);
        // the lights: two ceiling fittings (opal discs) and their lamps
        foreach (float x in new[] { -386f, -381.5f })
        {
            W.MM(T_led, (x - .3f) * K, (x + .3f) * K, (F + OH - .05f) * K, (F + OH) * K, (823f - .3f) * K, (823f + .3f) * K);
            W.Lampa("bunkier biuro lampa", S(x, OH - .4f, 823f), 1.2f, 8f * K);
        }
        // the desk under the eagle, its chair, the telephone, the tea glass and the ID card on it
        Postaw("biurko", -383.0f, .025f, z1 - 2.05f, 0f, true);
        Postaw("krzeslo_biurowe", -383.0f, .025f, z1 - .95f, 90f, true);
        float blat = .025f + Mathf.Max(.70f, Wym("biurko").y);
        Postaw("telefon", -383.6f, blat, z1 - 2.15f, 0f, false, 0f, .006f);
        Postaw("szklanka_herbaty", -382.35f, blat, z1 - 2.2f, 0f, false, 0f, .004f);
        Postaw("dowod_osobisty", -382.9f, blat + Wym("dowod_osobisty").z * .5f, z1 - 2.05f, 12f, false, -90f, .004f);
        var pd = new Vector2(0f, -1f);
        NaScianie("orzel", -383.0f, 2.35f, z1, pd);
        NaScianie("tablica_pzpr", -380.9f, 1.75f, z1, pd);
        NaScianie("plakat_cieslewicz", -385.1f, 1.25f, z1, pd);
        NaScianie("plakat_glosy", -387.0f, 1.25f, z1, pd);
        // the stove in the north-west corner, its door to the room
        Postaw("piec_kaflowy", x0 + .72f, .025f, z1 - .72f, 135f, true);
        // the east wall: the sideboard with the radio, the map over it, the pennant; the Neptun TV with the clock over it
        var pe = new Vector2(-1f, 0f);
        W.MM(wisnia, (x1 - .48f) * K, x1 * K, F * K, (F + .8f) * K, 823.2f * K, 825.4f * K, true);                  // the sideboard
        W.MM(wisnia, (x1 - .51f) * K, x1 * K, (F + .8f) * K, (F + .83f) * K, 823.15f * K, 825.45f * K);
        Postaw("radio_dorota", x1 - .26f, .83f, 824.4f, -90f, false, 0f, .006f);
        NaScianie("mapa_wojewodztw", x1, 1.2f, 824.3f, pe);
        NaScianie("proporczyk_zawisza", x1, 1.55f, 826.05f, pe);
        var tv = Wym("telewizor_neptun");
        Postaw("telewizor_neptun", x1 - .04f - tv.z * .5f, .025f, 821.3f, -90f, true);
        NaScianie("zegar_metron", x1, 2.15f, 821.3f, pe);
        // the sitting corner on the carpet before it (owner 01:45: "dwa te fotele … taborety, jakieś sofy, takie te stare. Tam
        // przed nim jakiś mały stolik"): the old sofa facing the TV, a small round table before it, the two 366 armchairs either
        // side of the table facing each other, a little side table at the sofa's end
        Postaw("dywan", -383.4f, .025f, 821.3f, 90f, false, 0f, .02f);
        Postaw("sofa_stara", -384.95f, .035f, 821.3f, 90f, true);
        Postaw("stolik_kawowy", -383.35f, .035f, 821.3f, 0f, true);
        Postaw("fotel_366", -383.35f, .035f, 820.25f, -90f, true);
        Postaw("fotel_366", -383.35f, .035f, 822.35f, 90f, true);
        Postaw("stolik_boczny", -384.95f, .035f, 822.45f, 0f, true, 0f, .006f);
        // a wooden stool by the stove
        Postaw("taboret_drewniany", x0 + 1.75f, .025f, z1 - .75f, 20f, true, 0f, .006f);
        // a steel filing cabinet in the north-east corner
        W.MM(blacha, (x1 - .95f) * K, (x1 - .02f) * K, F * K, (F + 1.25f) * K, (z1 - .45f) * K, (z1 - .02f) * K, true);
    }

    static Material T_led => BraxChampionsTorKladow.led;
    static Material T_szyba => BraxChampionsTorKladow.szyba;

    /// <summary>A glazed partition from a to b (on x or on z), 0.14 m: a panelled base to 1.0 m, glass to 3.2 m between cherry
    /// mullions every 1.5 m, a cherry head to the ceiling; a door opening (from d0 to d1 along it, 2.3 m) where given.</summary>
    static void Przegroda(Vector2 a, Vector2 b, float d0, float d1)
    {
        bool wzdluzX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y);
        float u0 = wzdluzX ? a.x : a.y, u1 = wzdluzX ? b.x : b.y, c = wzdluzX ? a.y : a.x, h = .07f;
        void Box(Material m, float s0, float s1, float y0, float y1, float t, bool kol)
        {
            if (wzdluzX) W.MM(m, s0 * K, s1 * K, (F + y0) * K, (F + y1) * K, (c - t) * K, (c + t) * K, kol);
            else W.MM(m, (c - t) * K, (c + t) * K, (F + y0) * K, (F + y1) * K, s0 * K, s1 * K, kol);
        }
        var odcinki = new List<(float, float)>();
        if (float.IsNaN(d0)) odcinki.Add((u0, u1)); else { odcinki.Add((u0, d0)); odcinki.Add((d1, u1)); }
        foreach (var (s0, s1) in odcinki)
        {
            Box(panel, s0, s1, 0f, 1.0f, h, true);
            Box(wisnia, s0, s1, .98f, 1.04f, h + .02f, false);                    // the sill
            Box(T_szyba, s0, s1, 1.04f, 3.2f, .008f, true);
            int n = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 1.5f));
            for (int k = 0; k <= n; k++) { float s = Mathf.Lerp(s0, s1, k / (float)n); Box(wisnia, s - .04f, s + .04f, 1.0f, 3.2f, h, false); }
        }
        Box(wisnia, u0, u1, 3.2f, OH, h, true);                                      // the head, over the door too
        if (!float.IsNaN(d0))
        {
            Box(wisnia, d0, d1, DrzwiH, 3.2f, h, false);                            // over the door
            Box(wisnia, d0 - .08f, d0, 0f, DrzwiH, h + .02f, false);                // its frame
            Box(wisnia, d1, d1 + .08f, 0f, DrzwiH, h + .02f, false);
            Box(wisnia, d0, d1, DrzwiH - .08f, DrzwiH, h + .02f, false);
        }
    }

    // ---------------------------------------------------------------- the workshop
    static void Warsztat()
    {
        float x0 = WX1, x1 = B.HallX1, z0 = B.HallZ0, z1 = WZ1;
        W.MM(antypo, x0 * K, (x1 - .03f) * K, F * K, (F + .012f) * K, (z0 + .03f) * K, z1 * K);
        W.OBox(B.linie, S((x0 + x1) * .5f, .013f, z1 - .06f), new Vector3((x1 - x0) * K, .02f * K, .12f * K), Quaternion.identity, false, true);
        W.OBox(B.linie, S(x0 + .06f, .013f, (z0 + z1) * .5f), new Vector3(.12f * K, .02f * K, (z1 - z0) * K), Quaternion.identity, false, true);
        // the workbench between the hall's columns (x -392.5, -385.5): steel cabinets, a wooden top, the pegboard over it
        W.MM(blacha, -392.2f * K, -385.8f * K, F * K, (F + .85f) * K, (z0 + .05f) * K, (z0 + .8f) * K, true);
        W.MM(blatWarsztatu, -392.25f * K, -385.75f * K, (F + .85f) * K, (F + .9f) * K, (z0 + .03f) * K, (z0 + .85f) * K);
        W.MM(blacha, -392.2f * K, -385.8f * K, (F + 1.15f) * K, (F + 2.15f) * K, (z0 + .03f) * K, (z0 + .06f) * K);
        var pn = new Vector2(0f, 1f);
        NaScianie("tabliczka_fso", -387.4f, 1.45f, z0 + .06f, pn);
        NaScianie("emblematy_belma", -390.6f, 1.6f, z0 + .06f, pn);
        NaScianie("tablica_warsztat", -389.0f, 2.4f, z0 + .03f, pn);
        // the machines: the tyre machine, the compressor, the oil dispenser, the engine on its stand
        Postaw("maszyna_do_opon", -384.4f, .012f, z0 + .2f + Wym("maszyna_do_opon").z * .5f, 0f, true);
        Postaw("kompresor", -381.6f, .012f, z0 + .2f + Wym("kompresor").z * .5f, 0f, true);
        Postaw("dystrybutor_oleju", x1 - .3f - Wym("dystrybutor_oleju").z * .5f, .012f, 799.3f, -90f, true);
        Postaw("silnik_na_stojaku", -388.6f, .012f, 801.9f, 25f, true);
        // (Poly Haven, CC0) the parts trolley, a wooden stool at the bench; on the bench a tool chest, a vice, an oil tin; two
        // steel racks at the workshop's west edge, the welding cart by the tyre machine, two oil drums in the north-east
        // corner, a car under its cover waiting its turn
        Postaw("wozek_warsztatowy", -391.0f, .012f, 803.6f, 15f, true);
        Postaw("taboret_drewniany", -389.6f, .012f, 798.75f, -12f, true, 0f, .006f);
        Postaw("stolek_barowy", -387.9f, .012f, 798.6f, 10f, true, 0f, .006f);                                      // a high stool at the bench
        Postaw("skrzynka_narzedziowa", -386.55f, .9f, z0 + .47f, 0f, false, 0f, .006f);
        Postaw("imadlo", -391.45f, .9f, z0 + .55f, -8f, false, 0f, .004f);
        Postaw("puszka_oleju", -389.9f, .9f, z0 + .5f, 30f, false, 0f, .003f);
        Postaw("regal_metalowy", -392.62f, .012f, 799.2f, 90f, true);
        Postaw("regal_metalowy", -392.62f, .012f, 800.18f, 90f, true);
        Postaw("spawarka", -382.9f, .012f, 799.7f, -25f, true);
        Postaw("beczka_oleju", x1 - .38f, .012f, z1 - .65f, 0f, true);
        Postaw("beczka_oleju", x1 - .98f, .012f, z1 - .55f, 40f, true);
        Postaw("auto_pod_plandeka", -387.5f, .012f, 805.2f, 90f, true);
        // the tyres: two rows of three stacks side by side along the east wall (owner 01:19: "jedna na drugiej … obok siebie")
        var op = Wym("opony_stos"); float sz = op.x > 0f ? op.x : .8f, gl = op.z > 0f ? op.z : .8f;
        for (int r = 0; r < 2; r++)
            for (int i = 0; i < 3; i++) Postaw("opony_stos", x1 - .08f - gl * (.5f + r) - .02f * r, .012f, 800.75f + i * (sz + .02f), -90f + 17f * (i + r), true);
        // the CPN jerrycans by the east wall, the signs on the south wall, the punch board on the east wall
        Postaw("kanister_cpn", x1 - .1f - Wym("kanister_cpn").z * .5f, .012f, 804.9f, -90f, true, 0f, .006f);
        Postaw("kanister_cpn", x1 - .1f - Wym("kanister_cpn").z * .5f, .012f, 805.35f, -84f, true, 0f, .006f);
        NaScianie("tablica_rzeczy_niemozliwe", -381.8f, 1.85f, z0 + .03f, pn);
        NaScianie("tabliczka_przystanek", -380.1f, 2.15f, z0 + .03f, pn);
        NaScianie("tablica_kasowniki", x1 - .03f, .95f, 806.5f, new Vector2(-1f, 0f));
        W.Lampa("bunkier warsztat lampa", S(-386f, 4.6f, 802.3f), 1.4f, 12f * K);
    }

    // ---------------------------------------------------------------- the Kujawiak display
    // owner 01:57: no bar - the beer man and the beer sign are things on show ("na wystawkę"); 02:30 (it stood by a column in
    // a corner: "wybrał miejsce naprawdę najgorsze"): at the end of the aisle, on the hall's axis under KLASYKI BRAXHORN,
    // facing the tunnel - the first thing seen coming in, at the end of the walk between the cars. A cherry plinth with a
    // granite top, the sign on the wall over it, a velvet rope on two steel posts before it, a warm light on it.
    static void Wystawka()
    {
        float x1 = B.HallX1 - .25f, x0 = x1 - .8f, z0 = B.OsZ - .45f, z1 = B.OsZ + .45f, h = .95f, xc = (x0 + x1) * .5f;
        W.MM(wisnia, x0 * K, x1 * K, F * K, (F + h - .04f) * K, z0 * K, z1 * K, true);
        W.MM(granit, (x0 - .04f) * K, (x1 + .04f) * K, (F + h - .04f) * K, (F + h) * K, (z0 - .04f) * K, (z1 + .04f) * K);
        W.MM(B.stal, (x0 - .02f) * K, (x1 + .02f) * K, F * K, (F + .08f) * K, (z0 - .02f) * K, (z1 + .02f) * K);       // its plinth foot
        Postaw("kujawiak_figura", xc, h, B.OsZ, -90f, false, 0f, .006f);
        NaScianie("kujawiak_tabliczka", B.HallX1, 2.3f, B.OsZ, new Vector2(-1f, 0f));
        // the rope before it: two polished posts 0.95 m on round-ish bases, a red velvet rope sagging between them
        float xr = x0 - .9f, za = B.OsZ - 1.1f, zb = B.OsZ + 1.1f;
        foreach (float zs in new[] { za, zb })
        {
            W.MM(chrom, (xr - .15f) * K, (xr + .15f) * K, F * K, (F + .025f) * K, (zs - .15f) * K, (zs + .15f) * K);
            W.MM(chrom, (xr - .025f) * K, (xr + .025f) * K, F * K, (F + .95f) * K, (zs - .025f) * K, (zs + .025f) * K, true);
            W.MM(chrom, (xr - .04f) * K, (xr + .04f) * K, (F + .95f) * K, (F + 1.0f) * K, (zs - .04f) * K, (zs + .04f) * K);
        }
        Vector3 Lina(float t) => new Vector3(xr, .9f - .16f * 4f * t * (1f - t), Mathf.Lerp(za + .03f, zb - .03f, t));
        for (int k = 0; k < 12; k++)
        {
            var a0 = Lina(k / 12f); var a1 = Lina((k + 1) / 12f); var d = a1 - a0;
            W.OBox(aksamit, S((a0.x + a1.x) * .5f, (a0.y + a1.y) * .5f, (a0.z + a1.z) * .5f), new Vector3(.035f, .035f, d.magnitude + .004f) * K,
                   Quaternion.LookRotation(new Vector3(0f, d.y, d.z).normalized, Vector3.up));
        }
        W.Lampa("bunkier wystawka lampa", S(x0 - 1.2f, 3.4f, B.OsZ), 1.3f, 6f * K, new Color(1f, .86f, .66f));
    }
}

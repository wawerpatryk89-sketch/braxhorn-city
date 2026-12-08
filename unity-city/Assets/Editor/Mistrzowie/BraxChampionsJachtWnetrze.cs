using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using R = BraxChampionsRekwizyt;

// MIASTO MISTRZÓW 5.12 — THE YACHT'S SALON FROM CODE (owner: "Jacht zrób nam wzór z kodu, jak masz możliwość wykończyć z Poly
// Haven obicia itd. to zrób"). The owner's yacht.glb is a shell: its main deck salon (6.1 x 11 m behind the aft deck, the
// lobby with the side doors forward of it) is an empty hull from the keel to the flybridge, its panes painted grey in the
// atlas. BraxChampionsJacht cuts the panes out of the walls along the atlas' own rectangles (the frame stays as painted) and
// puts real glass in them, and the starboard aft pane becomes the doorway. Here, in the boat's frame (BraxChampionsJacht:
// x across, y over her waterline, z from her middle, bow +z; metres x K), what a 40 m motor yacht's salon has:
//  - a herringbone oak parquet on the main deck's level (no step at the door), a white ceiling with a soffit along the walls,
//    its warm LED cove and downlights; walnut wainscot under the windows, ivory leather panels round them, white reveals and
//    walnut sills; partitions in the aft corners (the side stairs to the upper deck run behind them); a walnut bulkhead
//    forward with the owner's cabin's double door (shut);
//  - the lounge: a bouclé sofa (BraxKatalog, the region's catalogue), two leather armchairs and plants (Poly Haven CC0, real
//    size), a coffee table, a wool rug, a reading lamp; a walnut credenza with the 65" BRAXHORN TV (BraxTelewizor: films and
//    the galas live); the dining: a walnut table for eight on steel pedestals, Poly Haven leather dining chairs, two pendants,
//    walnut sideboards with vases and wine; plants in the lobby;
//  - every seat a BraxSeat, every piece and wall solid, the ceiling solid for the camera; five warm lamps;
//  - the aft sliding door (glass in a white frame, steel handles): it opens as the player walks up (BraxDrzwiPrzesuwne).
// The walls and the ceiling cast the sun's shadow (the sun comes in through the glass only), the furniture does not. Built
// once (the first yacht) and copied to the others (shared meshes); BraxChampionsJachtSalon keeps the furniture only on the
// yachts near the camera, BraxChampionsWydajnosc the lamps (as every lamp of the region).
public static class BraxChampionsJachtWnetrze
{
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    const string Folder = Out + "/Meshes/Harbour/Salon";
    static float K => BraxClaudeOsiedle.K;
    public const string Nazwa = "SALON JACHTU | wnętrze pokładu głównego";
    public const float Podloga = BraxChampionsJacht.Glowny;                   // the aft deck's level: no step at the door
    public const float Obwod = 4.53f, Sufit = 4.58f;                         // the soffit along the walls, the ceiling's field
    public const float SalonX = 2.99f, HolX = 2.36f, Prog = -1.13f, Grodz = 1.03f, Naroze = -12.08f, Lamperia = 2.72f;
    public const float DrzwiZ = -12.095f, DrzwiPrzesuw = 1.982f;
    public const float JachtButelkaWys = .31f;                              // his bottles on the salon's credenza (8.12)
    // the panes on the side walls (the atlas rectangles' images, both sides: z0, z1, y0, y1) and the lobby's glass doors
    public static readonly float[,] Okna = { { -10.816f, -9.076f, 2.959f, 4.113f }, { -8.938f, -7.177f, 2.975f, 4.129f }, { -7.039f, -5.131f, 2.991f, 4.147f },
                                             { -4.972f, -2.998f, 2.756f, 4.166f }, { -2.820f, -1.439f, 3.028f, 4.179f } };
    public static readonly float[] OknoHol = { -.775f, .726f, 2.546f, 4.339f };
    // the shell's side wall (z, x at its corners) and its aft wall (|x|, z): the reveals reach the one, the floor ends at the other
    static readonly Vector2[] Bok = { new Vector2(-12.673f, 3.090f), new Vector2(-8.050f, 3.111f), new Vector2(-5.970f, 3.058f), new Vector2(-5.070f, 3.055f), new Vector2(-3.979f, 3.051f), new Vector2(-1.155f, 3.041f) };
    static readonly Vector2[] Rufa = { new Vector2(0f, -12.252f), new Vector2(1.415f, -12.190f), new Vector2(2.325f, -12.100f) };
    public static int Zbudowane, Skopiowane, Siedzen, Rekwizyty;
    static Transform wzor;
    static Material parkiet, orzech, kosc, sufit, biel, led, szyba;

    static float Lin(Vector2[] t, float x)
    {
        if (x <= t[0].x) return t[0].y;
        for (int i = 1; i < t.Length; i++) if (x <= t[i].x) return Mathf.Lerp(t[i - 1].y, t[i].y, (x - t[i - 1].x) / (t[i].x - t[i - 1].x));
        return t[t.Length - 1].y;
    }
    static float RufaZ(float x) => Lin(Rufa, Mathf.Abs(x));
    static float BokX(float z0, float z1) => Mathf.Min(Lin(Bok, z0), Mathf.Min(Lin(Bok, z1), Lin(Bok, (z0 + z1) * .5f)));

    static Material T(string id, string slug, float metres, Color tint, float ambient)
    {
        var m = BraxChampionsFoundation.SourceMaterial("jacht_salon_" + id, slug, metres, tint);
        BraxChampionsInteriorLight.Apply(m, ambient); return m;
    }
    static void Materialy()
    {
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        if (parkiet) return;
        parkiet = T("parkiet_jodelka", "herringbone_parquet", 1.8f, new Color(1.0f, .96f, .92f), BraxChampionsInteriorLight.Walls);
        orzech = T("orzech", "smoked_walnut_veneer", 1.4f, new Color(1.05f, .98f, .92f), BraxChampionsInteriorLight.Walls);
        kosc = T("skora_kosc_sloniowa", "leather_white", .5f, new Color(.97f, .94f, .88f), BraxChampionsInteriorLight.Walls);
        sufit = T("sufit", BraxChampionsFoundation.InteriorPaintSlug, 3.0f, BraxChampionsFoundation.PaintTint(new Color(1.04f, 1.04f, 1.06f)), BraxChampionsInteriorLight.Ceilings);
        biel = BraxChampionsHarbour.Surface("jacht_salon_lakier_bialy", new Color(.93f, .92f, .90f), .25f, 0f);
        BraxChampionsInteriorLight.Apply(biel, .9f);
        led = BraxChampionsHarbour.Surface("jacht_salon_led_cieply", new Color(1f, .95f, .86f), .3f, 0f, new Color(2.2f, 1.95f, 1.6f));
    }

    /// <summary>The salon's glass: tinted, smooth, reflecting the region's real sky (the towers' glass, Braxhorn/ChampionsPBR
    /// _SKY_GLASS) - blended, so the salon is seen through it and the sea from inside.</summary>
    public static Material Szyba()
    {
        if (szyba) return szyba;
        szyba = BraxChampionsHarbour.Surface("jacht_szyba_salonu", new Color(.09f, .11f, .12f, .40f), .04f, 0f, null, true);
        var niebo = AssetDatabase.LoadAssetAtPath<Texture2D>(BraxChampionsSky.Source);
        var sh = Shader.Find(BraxChampionsWiezowce.GlassShader);
        if (niebo && sh)
        {
            // the region's shader (the harbour's materials are moved to it only at the end of the scene): its keyword
            szyba.shader = sh; szyba.renderQueue = 3000; szyba.SetOverrideTag("RenderType", "Transparent");
            szyba.SetFloat("_Transparent", 1f); szyba.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); szyba.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            szyba.SetFloat("_ZWrite", 0f); szyba.SetFloat("_Cull", 0f);
            szyba.SetTexture("_SkyPanorama", niebo); szyba.SetFloat("_SkyRotation", BraxChampionsSky.Rotation);
            szyba.SetFloat("_SkyExposure", BraxChampionsSky.Exposure * .9834f);            // the skybox's own colour factor
            szyba.SetVector("_GlassF0", new Vector4(.13f, .14f, .15f, 1f));                // the blend keeps .4 of it: ~5 % as real glass
            szyba.SetFloat("_ReflectionStrength", 1f); szyba.SetFloat("_SkyGlass", 1f); szyba.EnableKeyword("_SKY_GLASS");
        }
        else BraxBuildQuality.Warn("DO POPRAWKI JACHT_SALON_SZKLO: sky panorama " + BraxChampionsSky.Source + " or shader " + BraxChampionsWiezowce.GlassShader + " missing - the glass reflects the broad sky only");
        EditorUtility.SetDirty(szyba);
        return szyba;
    }

    // ---------------------------------------------------------------- the door
    /// <summary>The aft sliding door in the shell's doorway (x DrzwiX0..DrzwiX1): a glass leaf in a white frame whose bottom
    /// rail is the sill the model painted there, steel bar handles both sides; it slides to port behind the fixed pane.
    /// przesuwne: false = it stays shut (the salon could not be built).</summary>
    public static void Drzwi(Transform root, bool przesuwne)
    {
        Materialy();
        float x0 = BraxChampionsJacht.DrzwiX0, x1 = BraxChampionsJacht.DrzwiX1, y0 = Podloga, y1 = BraxChampionsJacht.DrzwiGora, z = DrzwiZ;
        var srodek = new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, z);
        var d = new GameObject("SALON JACHTU | drzwi przesuwne z pokładu rufowego").transform; d.SetParent(root, false);
        d.localPosition = srodek * K;
        var skrzydlo = new GameObject("skrzydło (szkło w białej ramie)").transform; skrzydlo.SetParent(d, false);
        skrzydlo.localPosition = -srodek * K;
        var m = new BraxChampionsMeshBatch();
        float prog = BraxChampionsJacht.DrzwiProg - Podloga; const float rama = .04f, glebokosc = .02f;
        m.BoxMinMax(biel, x0, x1, y0, y0 + prog, z - glebokosc, z + glebokosc);                              // the bottom rail = the painted sill
        m.BoxMinMax(biel, x0, x1, y1 - .03f, y1, z - glebokosc, z + glebokosc);
        m.BoxMinMax(biel, x0, x0 + rama, y0 + prog, y1 - .03f, z - glebokosc, z + glebokosc);
        m.BoxMinMax(biel, x1 - rama, x1, y0 + prog, y1 - .03f, z - glebokosc, z + glebokosc);
        m.BoxMinMax(Szyba(), x0 + rama, x1 - rama, y0 + prog, y1 - .03f, z - .005f, z + .005f);
        // inside a 70 cm steel bar on two posts 45 mm off the leaf, outside a flush pull (the leaf slides behind the fixed pane,
        // where the bowed wall leaves no room for a bar), both by its port stile, the side it is pulled from
        {
            float zz = z + glebokosc + .045f, hx = x0 + .10f;
            m.Tube(BraxChampionsHarbour.Steel, new Vector3(hx, 2.95f, zz), new Vector3(hx, 3.65f, zz), .013f, 10);
            foreach (float hy in new[] { 3.0f, 3.6f }) m.Tube(BraxChampionsHarbour.Steel, new Vector3(hx, hy, z + glebokosc), new Vector3(hx, hy, zz), .008f, 8);
            m.RoundedBoxMinMax(BraxChampionsHarbour.Steel, hx - .015f, hx + .015f, 3.10f, 3.50f, z - glebokosc - .008f, z - glebokosc, .004f, 1);
        }
        m.Build(skrzydlo, "drzwi salonu", Folder, false);
        var kol = skrzydlo.gameObject.AddComponent<BoxCollider>();
        kol.center = srodek * K; kol.size = new Vector3(x1 - x0, y1 - y0, glebokosc * 2f) * K;
        foreach (var r in d.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; }
        if (!przesuwne) return;
        var dp = d.gameObject.AddComponent<BraxDrzwiPrzesuwne>();
        dp.etykieta = "JACHT · SALON"; dp.skrzydla = new[] { skrzydlo }; dp.przesuniecie = new[] { new Vector3(-DrzwiPrzesuw, 0f, 0f) * K };
        dp.blokady = new Collider[] { kol }; dp.promien = 2.2f * K; dp.czasRuchu = 1.1f;
    }

    // ---------------------------------------------------------------- the salon
    /// <summary>The salon of this yacht: built on the first one, a copy of it on the others (the meshes shared).</summary>
    public static void Salon(Transform root)
    {
        if (wzor)
        {
            var kopia = UnityEngine.Object.Instantiate(wzor.gameObject, root, false).transform;
            kopia.name = Nazwa; kopia.localPosition = Vector3.zero; kopia.localRotation = Quaternion.identity;
            foreach (var s in kopia.GetComponentsInChildren<BraxSeat>(true)) s.surfaceY = s.transform.position.y;   // the seat object is its surface point
            Drzwi(root, true);
            Skopiowane++;
            return;
        }
        Materialy();
        var g = new GameObject(Nazwa).transform; g.SetParent(root, false);
        var kolizje = new GameObject("SALON JACHTU | kolizje").transform; kolizje.SetParent(g, false);
        var siedzenia = new GameObject("SALON JACHTU | siedzenia").transform; siedzenia.SetParent(g, false);
        var rzeczy = new GameObject("SALON JACHTU | meble i wyposażenie").transform; rzeczy.SetParent(g, false);
        void Kol(string n, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var o = new GameObject(n).transform; o.SetParent(kolizje, false);
            o.localPosition = new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f) * K;
            o.gameObject.AddComponent<BoxCollider>().size = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)) * K;
        }
        void Siedz(Vector3 p, Vector3 f, string etykieta)
        {
            var o = new GameObject("Siedzisko: " + etykieta); o.transform.SetParent(siedzenia, false);
            o.transform.localPosition = p * K; o.transform.localRotation = Quaternion.LookRotation(new Vector3(f.x, 0f, f.z).normalized, Vector3.up);
            var s = o.AddComponent<BraxSeat>(); s.label = etykieta; s.surfaceY = o.transform.position.y; Siedzen++;
        }
        var b = new BraxChampionsMeshBatch();          // the shell of the room: it casts the sun's shadow
        var w = new BraxChampionsMeshBatch();          // the furniture and the details
        float F = Podloga;

        // ---- the floor: herringbone oak on the deck's level, its aft edge on the bowed aft wall (the deck outside not doubled)
        float Fp = F + .002f;
        void Podl(float xa, float xb, float za0, float zb0, float z1) => b.Quad(parkiet, new Vector3(xa, Fp, z1), new Vector3(xb, Fp, z1), new Vector3(xb, Fp, zb0), new Vector3(xa, Fp, za0));
        float[] xs = { -2.30f, -1.415f, 0f, 1.415f, 2.30f };
        for (int i = 0; i + 1 < xs.Length; i++) Podl(xs[i], xs[i + 1], RufaZ(xs[i]), RufaZ(xs[i + 1]), Prog);
        Podl(-SalonX, -2.30f, Naroze, Naroze, Prog); Podl(2.30f, SalonX, Naroze, Naroze, Prog);
        Podl(-HolX, HolX, Prog, Prog, Grodz);
        Kol("podłoga salonu", -SalonX, SalonX, F - .12f, F, Naroze, Prog); Kol("podłoga przy drzwiach", -2.30f, 2.30f, F - .12f, F, RufaZ(0f), Naroze);
        Kol("podłoga holu", -HolX, HolX, F - .12f, F, Prog, Grodz);

        // ---- the ceiling: its field at 4.58 (boxes: they cast the sun's shadow; their aft edges inside the bowed aft wall, nothing
        // shows outside it), the soffit (4.50) along the walls and the aft wall, the lobby lower; the cove LED on the soffit's
        // edge, downlights in it
        const float SofitRufy = -11.85f;
        b.BoxMinMax(sufit, -1.40f, 1.40f, Sufit, Sufit + .04f, -12.19f, Prog);
        foreach (float s in new[] { -1f, 1f })
        {
            b.BoxMinMax(sufit, s * 1.40f, s * 2.30f, Sufit, Sufit + .04f, -12.10f, Prog);
            b.BoxMinMax(sufit, s * 2.30f, s * SalonX, Sufit, Sufit + .04f, Naroze, Prog);
            b.BoxMinMax(sufit, s * 2.54f, s * SalonX, Obwod, Sufit, Naroze, Prog);
            b.BoxMinMax(sufit, s * 2.30f, s * 2.54f, Obwod, Sufit, -12.10f, SofitRufy);
            b.BoxMinMax(led, s * 2.532f, s * 2.540f, Obwod + .015f, Obwod + .035f, SofitRufy, Prog - .05f);
            for (float z = -11.55f; z < -1.4f; z += 1.30f) w.Cylinder(led, new Vector3(s * 2.77f, Obwod - .004f, z), .045f, .005f, 16, Quaternion.identity, false, true);
        }
        b.BoxMinMax(sufit, -HolX, HolX, Obwod, Sufit + .04f, Prog, Grodz);
        // the aft soffit: its underside from the bowed wall to SofitRufy, its face toward the room with the LED
        for (int i = 0; i + 1 < xs.Length; i++)
            b.Quad(sufit, new Vector3(xs[i], Obwod, RufaZ(xs[i])), new Vector3(xs[i + 1], Obwod, RufaZ(xs[i + 1])), new Vector3(xs[i + 1], Obwod, SofitRufy), new Vector3(xs[i], Obwod, SofitRufy));
        b.Quad(sufit, new Vector3(-2.54f, Obwod, SofitRufy), new Vector3(2.54f, Obwod, SofitRufy), new Vector3(2.54f, Sufit, SofitRufy), new Vector3(-2.54f, Sufit, SofitRufy));
        b.BoxMinMax(led, -2.50f, 2.50f, Obwod + .015f, Obwod + .035f, SofitRufy - .008f, SofitRufy);
        foreach (float x in new[] { -1.6f, -.5f, .5f, 1.6f }) w.Cylinder(led, new Vector3(x, Obwod - .004f, -12.04f), .045f, .005f, 16, Quaternion.identity, false, true);
        foreach (float x in new[] { -1.2f, 0f, 1.2f }) w.Cylinder(led, new Vector3(x, Obwod - .004f, -.05f), .045f, .005f, 16, Quaternion.identity, false, true);
        Kol("sufit", -SalonX, SalonX, Obwod, Sufit + .08f, -12.10f, Grodz); Kol("sufit przy drzwiach", -1.40f, 1.40f, Obwod, Sufit + .08f, -12.19f, -12.10f);

        // ---- the side walls: walnut wainscot, ivory leather round the windows, white reveals to the glass, walnut sills
        foreach (float s in new[] { -1f, 1f })
        {
            float xi = s * SalonX, xo = s * (SalonX + .02f);
            b.BoxMinMax(orzech, xi, xo, F, Lamperia, Naroze, Prog);
            w.BoxMinMax(BraxChampionsHarbour.Steel, s * (SalonX - .005f), xi, Lamperia - .005f, Lamperia + .005f, Naroze, Prog);
            var ciecia = new List<float> { Naroze, Prog };
            for (int i = 0; i < Okna.GetLength(0); i++) { ciecia.Add(Okna[i, 0] - .02f); ciecia.Add(Okna[i, 1] + .02f); }
            ciecia.Sort();
            for (int k = 0; k + 1 < ciecia.Count; k++)
            {
                float za = ciecia[k], zb = ciecia[k + 1]; if (zb - za < .001f) continue;
                int okno = -1; float zm = (za + zb) * .5f;
                for (int i = 0; i < Okna.GetLength(0); i++) if (zm > Okna[i, 0] - .02f && zm < Okna[i, 1] + .02f) okno = i;
                if (okno < 0) { b.BoxMinMax(kosc, xi, xo, Lamperia, Obwod, za, zb); continue; }
                float oy0 = Okna[okno, 2] - .02f, oy1 = Okna[okno, 3] + .02f;
                if (oy0 > Lamperia + .005f) b.BoxMinMax(kosc, xi, xo, Lamperia, oy0, za, zb);
                b.BoxMinMax(kosc, xi, xo, oy1, Obwod, za, zb);
            }
            for (int i = 0; i < Okna.GetLength(0); i++)
            {
                float z0 = Okna[i, 0] - .02f, z1 = Okna[i, 1] + .02f, y0 = Okna[i, 2] - .02f, y1 = Okna[i, 3] + .02f, xs1 = s * (BokX(z0, z1) - .004f);
                b.BoxMinMax(biel, xi, xs1, y1, y1 + .02f, z0, z1);                                                   // head
                b.BoxMinMax(biel, xi, xs1, y0, y1, z0 - .02f, z0); b.BoxMinMax(biel, xi, xs1, y0, y1, z1, z1 + .02f);   // jambs
                w.BoxMinMax(orzech, s * (SalonX - .04f), xs1, y0 - .025f, y0, z0 - .03f, z1 + .03f);                   // the sill
            }
            Kol("ściana salonu " + (s < 0 ? "lewa" : "prawa"), xi, s * 3.12f, F, Sufit + .08f, Naroze, Prog);
            // the step to the lobby (its forward wall) and the lobby's wall with the glass side door
            b.BoxMinMax(orzech, s * HolX, xi, F, Lamperia, Prog - .025f, Prog); b.BoxMinMax(kosc, s * HolX, xi, Lamperia, Obwod, Prog - .025f, Prog);
            Kol("ściana uskoku do holu " + (s < 0 ? "lewa" : "prawa"), s * HolX, xi, F, Sufit, Prog - .03f, Prog + .01f);
            float hi = s * HolX, ho = s * (HolX + .02f), dz0 = OknoHol[0] - .02f, dz1 = OknoHol[1] + .02f, dy0 = OknoHol[2] - .02f, dy1 = OknoHol[3] + .02f;
            b.BoxMinMax(orzech, hi, ho, F, Obwod, Prog, dz0); b.BoxMinMax(orzech, hi, ho, F, Obwod, dz1, Grodz);
            b.BoxMinMax(orzech, hi, ho, F, dy0, dz0, dz1); b.BoxMinMax(orzech, hi, ho, dy1, Obwod, dz0, dz1);
            float hs = s * (2.399f - .004f);
            b.BoxMinMax(biel, hi, hs, dy1, dy1 + .02f, dz0, dz1); b.BoxMinMax(biel, hi, hs, dy0 - .02f, dy0, dz0, dz1);
            b.BoxMinMax(biel, hi, hs, dy0, dy1, dz0 - .02f, dz0); b.BoxMinMax(biel, hi, hs, dy0, dy1, dz1, dz1 + .02f);
            Kol("ściana holu " + (s < 0 ? "lewa" : "prawa"), hi, s * 2.42f, F, Sufit, Prog, Grodz);
            // the aft corner: the side stairs to the upper deck behind it (their top riser at z -12.153)
            b.BoxMinMax(orzech, s * 2.30f, xi, F, Lamperia, Naroze - .02f, Naroze); b.BoxMinMax(kosc, s * 2.30f, xi, Lamperia, Obwod, Naroze - .02f, Naroze);
            Kol("narożnik przy schodach " + (s < 0 ? "lewy" : "prawy"), s * 2.30f, xi, F, Sufit, Naroze - .025f, Naroze);
        }

        // ---- the forward bulkhead: walnut panels, the owner's cabin's double door (shut), steel bar handles
        b.BoxMinMax(orzech, -HolX, HolX, F, Obwod, Grodz, Grodz + .03f);
        for (float x = -2.10f; x < 2.2f; x += .60f) if (Mathf.Abs(x) > .95f) w.BoxMinMax(BraxChampionsHarbour.Graphite, x - .002f, x + .002f, F + .12f, Obwod - .05f, Grodz - .001f, Grodz);
        w.BoxMinMax(BraxChampionsHarbour.Steel, -.88f, .88f, F, F + 2.18f, Grodz - .012f, Grodz);                // the door's frame
        foreach (float s in new[] { -1f, 1f })
        {
            w.RoundedBoxMinMax(orzech, s * .005f, s * .855f, F + .01f, F + 2.14f, Grodz - .035f, Grodz - .012f, .006f, 1);
            float hx = s * .09f;
            w.Tube(BraxChampionsHarbour.Steel, new Vector3(hx, F + .80f, Grodz - .085f), new Vector3(hx, F + 1.40f, Grodz - .085f), .012f, 10);
            foreach (float hy in new[] { F + .85f, F + 1.35f }) w.Tube(BraxChampionsHarbour.Steel, new Vector3(hx, hy, Grodz - .035f), new Vector3(hx, hy, Grodz - .085f), .008f, 8);
        }
        Kol("gródź dziobowa", -HolX, HolX, F, Sufit, Grodz - .04f, Grodz + .03f);

        // ---- the furniture: the region's catalogue and the Poly Haven pieces at their real size
        var ctx = new BraxKatalog.Ctx { m = w, root = rzeczy, cols = kolizje, unit = K, water = null, inst = rzeczy, seat = Siedz };
        GameObject Model(string sciezka, string nazwa, float x, float y, float z, float yaw, bool podSufit = false)
        {
            var o = R.Postaw(rzeczy, sciezka, "SALON JACHTU | " + nazwa, new Vector3(x, y, z), yaw, false, 1f, podSufit);
            if (o) Rekwizyty++;
            return o;
        }
        // the lounge: the sofa on the port wall facing the TV across the salon
        BraxKatalog.Rug(ctx, new Vector3(-1.35f, F, -8.30f), Vector3.forward, 3.2f, 3.8f, false);
        BraxKatalog.Sofa(ctx, new Vector3(-1.99f, F, -8.30f), Vector3.right, 2.6f, 1, "SOFA");
        BraxKatalog.CoffeeTable(ctx, new Vector3(-1.50f, F, -8.30f), Vector3.left, 1.2f, .65f);
        BraxKatalog.FloorLamp(ctx, new Vector3(-2.62f, F, -9.95f));
        foreach (var (z, yaw) in new[] { (-9.80f, 0f), (-6.80f, 180f) })
            if (Model(R.Fotel, "fotel skórzany", -1.25f, F, z, yaw))
            {
                Siedz(new Vector3(-1.25f, F + .42f, z + (yaw == 0f ? -.05f : .05f)), yaw == 0f ? Vector3.forward : Vector3.back, "FOTEL");
                Kol("fotel", -1.66f, -.84f, F, F + .80f, z - .48f, z + .48f);
            }
        // the credenza on the starboard wall and the TV on it
        Komoda(w, 2.54f, SalonX - .01f, -9.45f, -7.15f, Vector3.left);
        Kol("komoda RTV", 2.54f, SalonX, F, F + .50f, -9.45f, -7.15f);
        BraxKatalog.Tv(ctx, new Vector3(2.77f, F + .50f, -8.30f), Vector3.left, 65f, 2, true, "telewizor salonu jachtu");
        // the dining: a walnut table for eight on two steel pedestals, Poly Haven leather chairs, two pendants
        float sz0 = -4.75f, sz1 = -2.15f, sx = .525f, ys = F + .76f;
        w.RoundedBoxMinMax(orzech, -sx, sx, ys - .04f, ys, sz0, sz1, .015f, 2);
        foreach (float pz in new[] { sz0 + .55f, sz1 - .55f })
        {
            w.RoundedBoxMinMax(BraxChampionsHarbour.Steel, -.30f, .30f, F, F + .02f, pz - .22f, pz + .22f, .006f, 1);
            w.RoundedBoxMinMax(BraxChampionsHarbour.Steel, -.05f, .05f, F + .02f, ys - .06f, pz - .05f, pz + .05f, .008f, 1);
            w.RoundedBoxMinMax(BraxChampionsHarbour.Steel, -.36f, .36f, ys - .06f, ys - .04f, pz - .06f, pz + .06f, .006f, 1);
        }
        Kol("stół jadalny", -sx, sx, F, ys, sz0, sz1);
        var krzesla = new List<(float x, float z, float yaw)>();
        foreach (float z in new[] { -4.15f, -3.45f, -2.75f }) { krzesla.Add((-.86f, z, 90f)); krzesla.Add((.86f, z, -90f)); }
        krzesla.Add((0f, sz0 - .45f, 0f)); krzesla.Add((0f, sz1 + .45f, 180f));
        foreach (var (x, z, yaw) in krzesla)
            if (Model(R.Krzeslo, "krzesło jadalne", x, F, z, yaw))
            {
                var f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Siedz(new Vector3(x, F + .46f, z) - f * .04f, f, "KRZESŁO");
                Kol("krzesło", x - .25f, x + .25f, F, F + .90f, z - .25f, z + .25f);
            }
        foreach (float z in new[] { -4.05f, -2.85f }) Model(R.LampaWiszaca, "lampa nad stołem", 0f, Sufit, z, 0f, true);
        // the dining's sideboards: vases on the port one, wine on the starboard one
        Komoda(w, -SalonX + .01f, -2.54f, -4.70f, -2.55f, Vector3.right);
        Komoda(w, 2.54f, SalonX - .01f, -4.70f, -2.55f, Vector3.left);
        Kol("kredens lewy", -SalonX, -2.54f, F, F + .50f, -4.70f, -2.55f); Kol("kredens prawy", 2.54f, SalonX, F, F + .50f, -4.70f, -2.55f);
        Model("HotelSobczak/ceramic_vase_01/ceramic_vase_01_1k.gltf", "wazon", -2.76f, F + .50f, -4.20f, 20f);
        Model("HotelSobczak/ceramic_vase_02/ceramic_vase_02_1k.gltf", "wazon", -2.76f, F + .50f, -3.05f, -35f);
        // 8.12 (owner 20:18 "Alkochol ... wszędzie gdzie jest ma być ten mój prawdziwy"): his set on the credenza (where the four
        // Poly Haven wine bottles stood - they stay only when his pack is not here)
        if (!BraxChampionsAlkohol.Zestaw(rzeczy, new Vector3(2.78f, F + .50f, -4.05f) * K, Vector3.forward, JachtButelkaWys * K, "JACHT salon | kredens"))
            for (int i = 0; i < 4; i++) Model(R.Butelka(i), "wino", 2.78f, F + .50f, -4.25f + i * .13f, i * 37f);
        // plants: the aft port corner, beside the credenza, the lobby's two by the cabin's door
        foreach (var (sciezka, x, z) in new[] { (R.Roslina, -2.55f, -11.55f), (R.RoslinaNiska, 2.62f, -10.05f), (R.RoslinaNiska, -1.85f, .70f), (R.RoslinaNiska, 1.85f, .70f) })
            if (Model(sciezka, "roślina w donicy", x, F, z, x * 40f)) Kol("donica", x - .24f, x + .24f, F, F + .70f, z - .24f, z + .24f);

        // ---- the lamps: warm, the city's interior way (four per object, per pixel in ChampionsPBR)
        var lampy = new List<Light>();
        foreach (var p in new[] { new Vector3(1.0f, 4.30f, -11.40f), new Vector3(.5f, 4.30f, -9.50f), new Vector3(.5f, 4.30f, -7.00f), new Vector3(0f, 4.05f, -3.45f), new Vector3(0f, 4.30f, -.05f) })
        {
            var l = new GameObject("SALON JACHTU | lampa").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.localPosition = p * K;
            l.type = LightType.Point; l.range = 4.2f * K; l.intensity = 1.1f; l.color = new Color(1f, .86f, .72f);
            l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForceVertex; lampy.Add(l);
        }

        var sciany = b.Build(g, "SALON JACHTU | podłoga, ściany, sufit", Folder, true);
        w.Build(rzeczy, "SALON JACHTU | meble z kodu", Folder, false);
        foreach (var r in sciany.GetComponentsInChildren<Renderer>(true)) r.receiveShadows = true;
        var salon = g.gameObject.AddComponent<BraxChampionsJachtSalon>();
        salon.rzeczy = rzeczy.GetComponentsInChildren<Renderer>(true); salon.zasieg = 55f * K;   // the lamps: BraxChampionsWydajnosc
        foreach (var r in salon.rzeczy) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; }
        Drzwi(root, true);
        wzor = g; Zbudowane++;
        Debug.Log("MISTRZOWIE_JACHT_SALON " + root.name + " built: seats=" + Siedzen + " models=" + Rekwizyty + " lamps=" + lampy.Count +
                  " furniture renderers=" + salon.rzeczy.Length + " walls tri=" + sciany.GetComponentsInChildren<MeshFilter>(true).Sum(x => x.sharedMesh ? x.sharedMesh.triangles.Length / 3 : 0));
    }

    // a walnut credenza (45 cm deep, 50 high) along a wall: its body on a recessed black plinth, four push-to-open drawer
    // fronts with 4 mm shadow gaps; f = toward the room
    static void Komoda(BraxChampionsMeshBatch w, float x0, float x1, float z0, float z1, Vector3 f)
    {
        float F = Podloga, front = f.x < 0f ? x0 : x1, s = Mathf.Sign(f.x);
        w.BoxMinMax(BraxChampionsHarbour.Graphite, x0 + .04f, x1 - .04f, F, F + .08f, z0 + .04f, z1 - .04f);
        w.RoundedBoxMinMax(orzech, x0, x1, F + .08f, F + .50f, z0, z1, .008f, 1);
        float n = 4f, dl = (z1 - z0) / n;
        for (int i = 1; i < n; i++) { float z = z0 + i * dl; w.BoxMinMax(BraxChampionsHarbour.Graphite, front, front + s * .002f, F + .10f, F + .48f, z - .002f, z + .002f); }
        w.BoxMinMax(BraxChampionsHarbour.Graphite, front, front + s * .002f, F + .30f - .002f, F + .30f + .002f, z0 + .01f, z1 - .01f);
    }
}

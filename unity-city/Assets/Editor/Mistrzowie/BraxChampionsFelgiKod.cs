using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// MIASTO MISTRZÓW - alloy rims made in code (owner 30.11.2026 16:58, on the rims cut out of the collection's cars: "Te felgi
/// ogólnie to są tragiczne … do wywalenia wszystkie … Jeżeli potrafisz zrobić lepsze, różne modele, to zrób lepiej sam").
/// Twelve designs of a real 19" rim (8.5" wide): the barrel turned from its section (the lip, the bead seats, the drop well,
/// the inner barrel), the spokes lofted from the hub to the lip - concave (the hub set back behind the lip), crowned across,
/// flared where they meet the rim, single or paired, straight, twisted or crossed (a mesh) - the hub with five lug nuts and
/// the BRAXHORN cap; a deep dish (a turned bowl from the spokes' ends to the lip) and the bolts of a three-piece rim.
/// (owner 17:58 "Tych felg nie więcej rodzai? Popatrz na necie jakieś fajne": the year's styles - split spokes, mesh,
/// deep concave, deep dish with bolts, directional, forged six and seven spokes - as BRAXHORN's own designs, none a copy
/// of a maker's wheel.)
/// Brushed / powder-coated metal (the library's Metal048A scan in each finish), the lip polished.
/// Each design is built once (Szablon) at its own origin - the face plane z = 0, +z out of the face, the axis through
/// (0, 0) - and copied: the salon's rim wall and the configurator's car share the meshes.
/// </summary>
public static class BraxChampionsFelgiKod
{
    public struct Wzor
    {
        public string nazwa;            // in the configurator
        public int ramiona;             // the spokes (pairs when podwojne)
        public bool podwojne;           // each spoke a pair splitting from the hub (a Y)
        public float rozstaw;           // the pair's half spread at the lip (radians)
        public float skret;             // the turbine's twist from hub to lip (radians)
        public float szerPiasta, szerRant;   // the spoke's half width at the hub, at the lip (m)
        public float wklesl;            // the hub set back behind the lip (m): the concave face
        public float grubosc;           // the spoke's depth at the hub (m)
        public int kolor;               // 0 silver, 1 graphite, 2 black, 3 bronze, 4 titanium
        public bool poler;              // the lip polished (else in the face's colour)
        public bool toczona;            // the spokes' faces diamond-cut (polished), their sides in the colour
        public bool krzyz;              // a mesh: each pair's spokes twisted opposite ways, crossing their neighbours'
        public float miska, dno;        // a deep dish: the spokes end at radius `miska`, a bowl `dno` deep rises to the lip (m)
        public int sruby;               // the bolts of a three-piece rim round the lip (or round the dish)
    }

    public static readonly Wzor[] Wzory =
    {
        new Wzor { nazwa = "SPORT Y",   ramiona = 5,  podwojne = true,  rozstaw = .17f, skret = 0f,   szerPiasta = .015f, szerRant = .019f, wklesl = .048f, grubosc = .05f,  kolor = 0, poler = true, toczona = true },
        new Wzor { nazwa = "TURBINA",   ramiona = 7,  podwojne = false, rozstaw = 0f,   skret = .62f, szerPiasta = .015f, szerRant = .027f, wklesl = .034f, grubosc = .046f, kolor = 1, poler = false },
        new Wzor { nazwa = "CZARNE 5",  ramiona = 5,  podwojne = false, rozstaw = 0f,   skret = 0f,   szerPiasta = .024f, szerRant = .047f, wklesl = .062f, grubosc = .055f, kolor = 2, poler = true },
        new Wzor { nazwa = "SIATKA 10", ramiona = 10, podwojne = false, rozstaw = 0f,   skret = 0f,   szerPiasta = .0095f, szerRant = .016f, wklesl = .026f, grubosc = .04f, kolor = 3, poler = false },
        // owner 17:42 "Zrobisz jakąś felgę, szprychę taką zajebistą": twenty thin spokes in ten pairs, deep, diamond-cut
        new Wzor { nazwa = "BRAXHORN 20", ramiona = 10, podwojne = true, rozstaw = .052f, skret = 0f, szerPiasta = .0085f, szerRant = .0105f, wklesl = .052f, grubosc = .044f, kolor = 0, poler = true, toczona = true },
        new Wzor { nazwa = "RACING 6",  ramiona = 6,  podwojne = true,  rozstaw = .095f, skret = .12f, szerPiasta = .011f, szerRant = .014f, wklesl = .04f, grubosc = .045f, kolor = 4, poler = true  },
        // owner 17:58: six more (appended: a saved choice keeps its number)
        new Wzor { nazwa = "SPLIT 5",   ramiona = 5,  podwojne = true,  rozstaw = .075f, skret = 0f,  szerPiasta = .013f, szerRant = .016f, wklesl = .072f, grubosc = .052f, kolor = 1, poler = true, toczona = true },
        new Wzor { nazwa = "KRZYŻ 3P",  ramiona = 10, podwojne = true,  krzyz = true, rozstaw = 0f, skret = .5f, szerPiasta = .0065f, szerRant = .0085f, wklesl = .055f, grubosc = .04f, kolor = 0, poler = true, miska = .2f, dno = .03f, sruby = 30 },
        new Wzor { nazwa = "KIERUNEK",  ramiona = 10, podwojne = false, rozstaw = 0f,   skret = .95f, szerPiasta = .008f, szerRant = .021f, wklesl = .05f, grubosc = .042f, kolor = 2, poler = false, toczona = true },
        // (18:27 "Ta biała felga jakby odwrotnie": the deep bowl with short black spokes read as a rim's back - now a stepped
        // lip: a shallow polished step, long silver diamond-cut spokes reaching it, the bolts on the step)
        new Wzor { nazwa = "MISKA 8",   ramiona = 8,  podwojne = false, rozstaw = 0f,   skret = 0f,   szerPiasta = .014f, szerRant = .024f, wklesl = .066f, grubosc = .05f, kolor = 1, poler = true, toczona = true, miska = .198f, dno = .036f, sruby = 32 },
        new Wzor { nazwa = "FORGED 7",  ramiona = 7,  podwojne = true,  rozstaw = .042f, skret = 0f,  szerPiasta = .011f, szerRant = .013f, wklesl = .062f, grubosc = .048f, kolor = 4, poler = false },
        new Wzor { nazwa = "GT 6",      ramiona = 6,  podwojne = false, rozstaw = 0f,   skret = 0f,   szerPiasta = .021f, szerRant = .032f, wklesl = .058f, grubosc = .05f, kolor = 3, poler = false },
    };

    // the rim (m): the bead seat's radius (19"), the lip's outer radius, the width bead to bead, the hub
    public const float R = .2415f, Rl = .2575f, W = .216f, Rh = .075f, Pcd = .056f;
    public const int Boki = 56;                                     // the segments round the barrel

    static Material srebro, grafit, czern, braz, tytan, poler, beczka, nakretka, dekiel, czerwien, tarcza, kapsel, guma;
    // the BRAXHORN centre cap (owner 17:43 "to będzie nasz kapsel … dawaj na kapsel na nasze felgi"): his picture from his pack
    // (salon/felgi_wlasciciela.py, install_owner_media.py); without it the cap is plain black with a red ring
    public const string KapselPlik = "Assets/Source/Mistrzowie/SalonWlasciciel/felgi/kapsel_braxhorn.png";
    const float Rk = .032f;
    static Material Kapsel()
    {
        if (!File.Exists(KapselPlik)) return null;
        var ti = AssetImporter.GetAtPath(KapselPlik) as TextureImporter;
        if (ti)
        {
            bool dirty = false;
            if (ti.maxTextureSize != 512) { ti.maxTextureSize = 512; dirty = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(KapselPlik);
        if (!tex) return null;
        var m = BraxChampionsHarbour.Surface("felga_kapsel_braxhorn", Color.white, .35f, .35f);
        m.SetTexture("_MainTex", tex); EditorUtility.SetDirty(m);
        return m;
    }
    static void Materialy()
    {
        srebro = BraxChampionsFoundation.LibraryMetal("felga_srebro", new Color(.82f, .83f, .85f));
        grafit = BraxChampionsFoundation.LibraryMetal("felga_grafit", new Color(.25f, .26f, .28f));
        czern = BraxChampionsFoundation.LibraryMetal("felga_czern", new Color(.075f, .075f, .08f));
        braz = BraxChampionsFoundation.LibraryMetal("felga_braz", new Color(.66f, .47f, .22f));
        tytan = BraxChampionsFoundation.LibraryMetal("felga_tytan", new Color(.55f, .57f, .61f));
        poler = BraxChampionsFoundation.LibraryMetal("felga_poler", new Color(.95f, .95f, .96f));
        beczka = BraxChampionsFoundation.LibraryMetal("felga_beczka", new Color(.38f, .39f, .41f));
        nakretka = BraxChampionsFoundation.LibraryMetal("felga_nakretka", new Color(.74f, .75f, .77f));
        dekiel = BraxChampionsFoundation.LibraryMetal("felga_dekiel", new Color(.06f, .06f, .065f));
        czerwien = BraxChampionsFoundation.SourceMaterial("felga_czerwien", "leather_white", .3f, new Color(.80f, .04f, .05f));
        tarcza = BraxChampionsFoundation.LibraryMetal("felga_tarcza", new Color(.40f, .40f, .41f));               // the brake disc's cast iron
        kapsel = Kapsel();
        guma = BraxChampionsFoundation.Fotoskan("felga_opona", "rubberized_track", .35f, new Color(.07f, .07f, .075f), BraxChampionsFoundation.MeanRubberTrack);
        // the rims stand in the salon's hall: its interior light (not the street's)
        foreach (var m in new[] { srebro, grafit, czern, braz, tytan, poler, beczka, nakretka, dekiel, czerwien, tarcza, kapsel, guma })
            if (m) BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls);
        // Metal048A ma metaliczność z ARM. Odbicie otoczenia jest wtedy głównym źródłem koloru.
        // Te same materiały są używane na stojakach i w konfiguratorze. Nie zmieniamy opon.
        foreach(var m in new[] { srebro, grafit, czern, braz, tytan, poler, beczka, nakretka, dekiel, tarcza })
        {
            if(!m || !m.HasProperty("_ReflectionStrength") || !m.GetTexture("_ARM"))
                throw new System.InvalidOperationException("SALON | Brak materiału PBR felgi.");
            m.SetFloat("_VertexTint",0f);
            m.SetFloat("_ReflectionStrength",m==poler?1f:.92f);
            m.SetFloat("_Roughness",m==poler?.42f:.71f);
            m.SetFloat("_Metallic",m==czern || m==grafit?.52f:.84f);
            m.SetFloat("_OcclusionStrength",.65f);
            m.SetColor("_SkyColor",new Color(1f,.99f,.97f));
            m.SetColor("_GroundColor",new Color(.74f,.75f,.79f));
            EditorUtility.SetDirty(m);
        }
        if(new System.Collections.Generic.HashSet<Color>{srebro.color,grafit.color,czern.color,braz.color,tytan.color}.Count!=5)
            throw new System.InvalidOperationException("SALON | Błędna paleta wykończeń felg.");
    }
    public static Color Probka(int k) => Kolor(k).GetColor("_Color");
    static Material Kolor(int k) => k == 1 ? grafit : k == 2 ? czern : k == 3 ? braz : k == 4 ? tytan : srebro;

    /// <summary>Each design built once under parent at its origin (inactive: they are only copied), in world units (x unit);
    /// zTarcza: with the brake disc behind the hub (for a car: its own rim hidden, the disc goes with it).</summary>
    public static Transform[] Szablony(Transform parent, string folder, float unit, bool zTarcza = false)
    {
        Materialy();
        var kont = new GameObject("FELGI Z KODU | wzory (kopiowane)" + (zTarcza ? " z tarczą" : "")).transform; kont.SetParent(parent, false);
        kont.gameObject.SetActive(false);
        var t = new Transform[Wzory.Length];
        for (int k = 0; k < Wzory.Length; k++)
        {
            var b = new BraxChampionsMeshBatch();
            Zbuduj(b, k, Vector3.zero, Quaternion.identity, zTarcza);
            t[k] = b.Build(kont, "FELGA " + Wzory[k].nazwa + (zTarcza ? " z tarczą" : ""), folder, true, unit);
        }
        return t;
    }

    /// <summary>The configurator's tyres, one per rim size (inches): the car's own tyre's outer radius and width (nominal
    /// metres), from the bead of the code rim at that size (its 19" bead x size / 19) - a bigger rim, a lower sidewall. Each in
    /// the rims' frame (the rim's face plane z = 0, +z out, the tyre's outer face 1.5 cm before it). Inactive, copied.</summary>
    public static Transform[] Opony(Transform parent, string folder, float unit, float rOut, float szer, int[] cale)
    {
        if (!srebro) Materialy();
        var kont = new GameObject("FELGI Z KODU | opony (kopiowane)").transform; kont.SetParent(parent, false);
        kont.gameObject.SetActive(false);
        var t = new Transform[cale.Length];
        for (int k = 0; k < cale.Length; k++)
        {
            var b = new BraxChampionsMeshBatch();
            Opona(b, R * cale[k] / 19f, rOut, szer);
            t[k] = b.Build(kont, "OPONA " + cale[k] + "\"", folder, true, unit);
        }
        return t;
    }

    // a tyre's section turned round the axis: the bead on the rim, the sidewall bulging a little, the shoulders rounded,
    // the tread flat; the outer face at z = .015, the inner at .015 - szer
    public static void Opona(BraxChampionsMeshBatch b, float rIn, float rOut, float szer)
    {
        if (!srebro) Materialy();
        float z1 = .015f, z0 = z1 - szer, h = rOut - rIn, bulge = Mathf.Min(.012f, h * .12f), sh = Mathf.Min(.03f, h * .3f);
        var sek = new[]
        {
            new Vector2(rIn - .004f, z1 - .012f), new Vector2(rIn + h * .2f, z1 - .002f), new Vector2(rIn + h * .55f, z1 + bulge * .4f),
            new Vector2(rOut - sh, z1 - .004f), new Vector2(rOut - sh * .3f, z1 - sh * .5f), new Vector2(rOut, z1 - sh),
            new Vector2(rOut, z0 + sh), new Vector2(rOut - sh * .3f, z0 + sh * .5f), new Vector2(rOut - sh, z0 + .004f),
            new Vector2(rIn + h * .55f, z0 - bulge * .4f), new Vector2(rIn + h * .2f, z0 + .002f), new Vector2(rIn - .004f, z0 + .012f),
        };
        float pole = 0f; for (int i = 0; i < sek.Length; i++) { var a = sek[i]; var e = sek[(i + 1) % sek.Length]; pole += a.x * e.y - e.x * a.y; }
        for (int i = 0; i < sek.Length; i++)
        {
            Vector2 a = sek[i], e = sek[(i + 1) % sek.Length], d = e - a;
            var zew = (pole > 0f ? new Vector2(d.y, -d.x) : new Vector2(-d.y, d.x)).normalized;
            Obrot(b, guma, v => v, Quaternion.identity, a, e, zew);
        }
    }

    /// <summary>A copy of design k under parent: its face's centre at the local point p, its face looking along `twarz`, its
    /// lip's diameter `srednica` (world units; 0: the design's own 0.515 m x unit).</summary>
    public static GameObject Kopia(Transform[] szablony, int k, Transform parent, Vector3 p, Vector3 twarz, Vector3 gora, float skala, string nazwa)
    {
        var src = szablony[((k % szablony.Length) + szablony.Length) % szablony.Length];
        var o = UnityEngine.Object.Instantiate(src.gameObject, parent, false);
        o.name = nazwa; o.SetActive(true);
        o.transform.localPosition = p; o.transform.localRotation = Quaternion.LookRotation(twarz, gora);
        o.transform.localScale = Vector3.one * skala;
        return o;
    }

    /// <summary>The BRAXHORN badge on a car's body (owner 30.11 23:06 on his new cars: "I znaczek nasz dorobić"): his cap's
    /// picture (the bull, the name) on a shallow dome in a steel ring, its centre at c on the body, facing n, the picture's
    /// top to the car's roof; without his picture a black dome with a red ring, as the rims' cap. Nominal metres.</summary>
    public static void Znaczek(BraxChampionsMeshBatch b, Vector3 c, Vector3 n, float srednica)
    {
        if (!srebro) Materialy();
        n = n.normalized;
        var gora = Vector3.ProjectOnPlane(Vector3.up, n); if (gora.sqrMagnitude < 1e-4f) gora = Vector3.forward; gora = gora.normalized;
        var lewo = Vector3.Cross(gora, n).normalized;                                    // (seen from the face, +x is left: the rims' cap's frame)
        float R0 = srednica * .5f, Rk = R0 * .86f;
        Vector3 P(float x, float y, float z) => c + lewo * x + gora * y + n * z;
        float Z(float r) => .004f - .002f * (r / Rk) * (r / Rk);
        Vector2 U(float x, float y) => new Vector2(.5f - x / (2f * Rk), .5f + y / (2f * Rk));
        var lico = kapsel ? kapsel : czern;
        const int seg = 32, pier = 3;
        for (int j = 0; j < seg; j++)
        {
            float f0 = j * Mathf.PI * 2f / seg, f1 = (j + 1) * Mathf.PI * 2f / seg;
            Vector3 L(float rr, float f, float z) => P(Mathf.Cos(f) * rr, Mathf.Sin(f) * rr, z);
            Vector2 UV(float rr, float f) => U(Mathf.Cos(f) * rr, Mathf.Sin(f) * rr);
            // the steel ring: a bevel from the body up to the dome's edge
            b.TriangleUV(nakretka, L(Rk, f0, Z(Rk)), L(R0, f0, 0f), L(R0, f1, 0f), UV(Rk, f0), UV(Rk, f0), UV(Rk, f1));
            b.TriangleUV(nakretka, L(Rk, f0, Z(Rk)), L(R0, f1, 0f), L(Rk, f1, Z(Rk)), UV(Rk, f0), UV(Rk, f1), UV(Rk, f1));
            for (int r = 0; r < pier; r++)
            {
                float r0 = Rk * r / pier, r1 = Rk * (r + 1) / pier;
                var m = !kapsel && r == pier - 1 ? czerwien : lico;                      // (no picture: the red ring)
                if (r == 0) b.TriangleUV(m, L(0f, 0f, Z(0f)), L(r1, f0, Z(r1)), L(r1, f1, Z(r1)), UV(0f, 0f), UV(r1, f0), UV(r1, f1));
                else
                {
                    b.TriangleUV(m, L(r0, f0, Z(r0)), L(r1, f0, Z(r1)), L(r1, f1, Z(r1)), UV(r0, f0), UV(r1, f0), UV(r1, f1));
                    b.TriangleUV(m, L(r0, f0, Z(r0)), L(r1, f1, Z(r1)), L(r0, f1, Z(r0)), UV(r0, f0), UV(r1, f1), UV(r0, f1));
                }
            }
        }
    }

    /// <summary>Design k into the batch: the face plane's centre c, rot turning the rim's +z (out of its face) and +y.</summary>
    public static void Zbuduj(BraxChampionsMeshBatch b, int k, Vector3 c, Quaternion rot, bool zTarcza = false)
    {
        if (!srebro) Materialy();
        var w = Wzory[k];
        var twarz = Kolor(w.kolor);
        Vector3 T(Vector3 l) => c + rot * l;

        // ---- the barrel: its section (r, z) round the solid, the polished lip its first five edges
        var sek = new[]
        {
            new Vector2(R - .012f, -.013f), new Vector2(R - .009f, 0f), new Vector2(Rl - .006f, 0f), new Vector2(Rl - .001f, -.003f),
            new Vector2(Rl, -.008f), new Vector2(Rl, -.013f),
            new Vector2(R + .006f, -.018f), new Vector2(R, -.025f), new Vector2(R, -.05f), new Vector2(R - .027f, -.073f),
            new Vector2(R - .027f, -W + .05f), new Vector2(R, -W + .028f), new Vector2(R, -W + .009f), new Vector2(Rl - .007f, -W + .004f),
            new Vector2(Rl - .007f, -W - .007f), new Vector2(R - .014f, -W - .009f), new Vector2(R - .041f, -W + .03f),
            new Vector2(R - .041f, -.074f), new Vector2(R - .02f, -.04f),
        };
        float pole = 0f; for (int i = 0; i < sek.Length; i++) { var a = sek[i]; var e = sek[(i + 1) % sek.Length]; pole += a.x * e.y - e.x * a.y; }
        for (int i = 0; i < sek.Length; i++)
        {
            Vector2 a = sek[i], e = sek[(i + 1) % sek.Length], d = e - a;
            var zew = (pole > 0f ? new Vector2(d.y, -d.x) : new Vector2(-d.y, d.x)).normalized;    // out of the solid
            var m = i >= 1 && i <= 5 ? (w.poler ? poler : twarz) : i == 0 || i >= 15 ? twarz : beczka;
            Obrot(b, m, T, rot, a, e, zew);
        }
        // ---- the deep dish: a turned bowl from the spokes' ends up to the lip, polished (or in the face's colour); its back
        float zM = -w.dno;
        if (w.miska > 0f)
        {
            Vector2 a = new Vector2(w.miska, zM), e = new Vector2(R - .012f, -.013f), d = e - a;
            var mm = w.poler ? poler : twarz;
            Obrot(b, mm, T, rot, a, e, new Vector2(-d.y, d.x).normalized);
            Obrot(b, beczka, T, rot, a + new Vector2(0f, -.006f), e + new Vector2(0f, -.006f), new Vector2(d.y, -d.x).normalized);
            Obrot(b, mm, T, rot, a, a + new Vector2(0f, -.006f), new Vector2(-1f, 0f));                    // its inner edge
        }
        // ---- the bolts of a three-piece rim: domed, round the lip's face (or round the dish's foot)
        if (w.sruby > 0)
        {
            var osB = rot * Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < w.sruby; i++)
            {
                float f = i * Mathf.PI * 2f / w.sruby;
                float rb = w.miska > 0f ? w.miska + .012f : R - .002f;
                float zb = w.miska > 0f ? Mathf.Lerp(zM, -.013f, .012f / (R - .012f - w.miska)) : 0f;
                var p = new Vector3(Mathf.Cos(f) * rb, Mathf.Sin(f) * rb, zb - .001f);
                b.Cylinder(nakretka, T(p), .0042f, .0035f, 8, osB, true, false, .0028f);
            }
        }

        // ---- the hub: a turned boss set back behind the lip, the spokes rising out of its rounded edge
        float zH = -w.wklesl;
        var piasta = new[] { new Vector2(0f, zH + .004f), new Vector2(Rh - .012f, zH + .004f), new Vector2(Rh - .003f, zH - .002f), new Vector2(Rh, zH - .012f), new Vector2(Rh, zH - .07f), new Vector2(0f, zH - .07f) };
        for (int i = 0; i + 1 < piasta.Length; i++)
        {
            Vector2 a = piasta[i], e = piasta[i + 1], d = e - a;
            Obrot(b, twarz, T, rot, a, e, new Vector2(-d.y, d.x).normalized);           // (front, side, back: the left normal is out)
        }
        // the centre cap: his BRAXHORN cap (the bull, the name, the steel ring) on a shallow dome 64 mm, its edge steel; without
        // his picture black with a red ring. Five lug nuts (hexagonal, steel) on the 112 mm circle
        if (kapsel)
        {
            Obrot(b, nakretka, T, rot, new Vector2(Rk, zH + .009f), new Vector2(Rk, zH + .002f), Vector2.right);
            float Z(float r) => zH + .0115f - .0025f * (r / Rk) * (r / Rk);
            Vector2 U(float x, float yy) => new Vector2(.5f - x / (2f * Rk), .5f + yy / (2f * Rk));   // (seen from the face, +x is left)
            const int seg = 40, pier = 4;
            for (int j = 0; j < seg; j++)
            {
                float f0 = j * Mathf.PI * 2f / seg, f1 = (j + 1) * Mathf.PI * 2f / seg;
                for (int r = 0; r < pier; r++)
                {
                    float r0 = Rk * r / pier, r1 = Rk * (r + 1) / pier;
                    Vector3 L(float rr, float f) => new Vector3(Mathf.Cos(f) * rr, Mathf.Sin(f) * rr, Z(rr));
                    Vector2 UV(float rr, float f) => U(Mathf.Cos(f) * rr, Mathf.Sin(f) * rr);
                    if (r == 0) b.TriangleUV(kapsel, T(L(0f, 0f)), T(L(r1, f0)), T(L(r1, f1)), UV(0f, 0f), UV(r1, f0), UV(r1, f1));
                    else
                    {
                        b.TriangleUV(kapsel, T(L(r0, f0)), T(L(r1, f0)), T(L(r1, f1)), UV(r0, f0), UV(r1, f0), UV(r1, f1));
                        b.TriangleUV(kapsel, T(L(r0, f0)), T(L(r1, f1)), T(L(r0, f1)), UV(r0, f0), UV(r1, f1), UV(r0, f1));
                    }
                }
            }
        }
        else
        {
            var cap = new[] { new Vector2(0f, zH + .013f), new Vector2(.021f, zH + .0122f), new Vector2(.027f, zH + .0105f), new Vector2(.03f, zH + .007f), new Vector2(.03f, zH + .003f) };
            for (int i = 0; i + 1 < cap.Length; i++)
            {
                Vector2 a = cap[i], e = cap[i + 1], d = e - a;
                Obrot(b, i == 1 ? czerwien : dekiel, T, rot, a, e, new Vector2(-d.y, d.x).normalized);
            }
        }
        var osZ = rot * Quaternion.Euler(90f, 0f, 0f);
        for (int i = 0; i < 5; i++)
        {
            float f = Mathf.PI * .5f + i * Mathf.PI * 2f / 5f + Mathf.PI / 5f;
            var p = new Vector3(Mathf.Cos(f) * Pcd, Mathf.Sin(f) * Pcd, zH + .003f);
            b.Cylinder(beczka, T(p), .0125f, .0035f, 16, osZ, true);                                       // the seat
            b.Cylinder(nakretka, T(p + new Vector3(0f, 0f, .0035f)), .0098f, .0125f, 6, osZ, false);        // the nut
            b.Cylinder(nakretka, T(p + new Vector3(0f, 0f, .016f)), .0098f, .003f, 12, osZ, true, false, .0075f);   // its domed top
        }

        // ---- the brake disc behind the hub (on a car): 330 mm, 26 mm thick, its hat to the hub
        if (zTarcza)
        {
            float zt = zH - .075f;
            var t = new[] { new Vector2(.07f, zt + .005f), new Vector2(.165f, zt), new Vector2(.165f, zt - .026f), new Vector2(.07f, zt - .026f) };
            float pt = 0f; for (int i = 0; i < t.Length; i++) { var a = t[i]; var e = t[(i + 1) % t.Length]; pt += a.x * e.y - e.x * a.y; }
            for (int i = 0; i < t.Length; i++)
            {
                Vector2 a = t[i], e = t[(i + 1) % t.Length], d = e - a;
                Obrot(b, tarcza, T, rot, a, e, (pt > 0f ? new Vector2(d.y, -d.x) : new Vector2(-d.y, d.x)).normalized);
            }
        }

        // ---- the spokes
        int n = w.ramiona;
        for (int i = 0; i < n; i++)
        {
            float th = Mathf.PI * .5f + i * Mathf.PI * 2f / n;
            var lico = w.toczona ? poler : twarz;
            if (w.podwojne || w.krzyz) { Ramie(b, twarz, lico, T, w, th, -1f); Ramie(b, twarz, lico, T, w, th, 1f); }
            else Ramie(b, twarz, lico, T, w, th, 0f);
        }
    }

    // one edge (a -> e) of a section turned round the rim's axis: Boki quads, smooth round, crisp along the section
    static void Obrot(BraxChampionsMeshBatch b, Material m, Func<Vector3, Vector3> T, Quaternion rot, Vector2 a, Vector2 e, Vector2 zew)
    {
        if ((e - a).sqrMagnitude < 1e-10f) return;
        Vector3 P(float u, float v)
        {
            var q = Vector2.Lerp(a, e, u); float f = v * Mathf.PI * 2f;
            return T(new Vector3(Mathf.Cos(f) * q.x, Mathf.Sin(f) * q.x, q.y));
        }
        // the faces out of the solid: the derivatives' cross against the wanted normal at a cell's middle
        float u0 = .5f, v0 = .5f / Boki;
        var du = P(.6f, v0) - P(.4f, v0); var dv = P(u0, v0 + .2f / Boki) - P(u0, v0 - .2f / Boki);
        float f0 = v0 * Mathf.PI * 2f;
        var chce = rot * new Vector3(Mathf.Cos(f0) * zew.x, Mathf.Sin(f0) * zew.x, zew.y);
        b.Surface(m, P, 1, Boki, Vector3.Dot(Vector3.Cross(du, dv), chce) < 0f);
    }

    // a spoke from the hub to the lip; strona -1 / +1: the half of a pair, 0: a single spoke
    static void Ramie(BraxChampionsMeshBatch b, Material m, Material lico, Func<Vector3, Vector3> T, Wzor w, float th, float strona)
    {
        // (the root buried in the hub, the tip in the lip - or in the dish's foot)
        float r0 = .06f, r1 = w.miska > 0f ? w.miska + .006f : R - .006f;
        // a mesh's pair twisted opposite ways (each crossing its neighbours'), one a hair before the other where they cross
        float Kat(float v) => th + w.skret * v * (w.krzyz ? strona : 1f) + strona * (w.rozstaw * Mathf.Pow(v, .85f) + .004f);
        float Szer(float v) => Mathf.Lerp(w.szerPiasta, w.szerRant, Mathf.Pow(v, 1.2f)) + w.szerRant * .55f * Smooth(.8f, 1f, v);
        float zR = w.miska > 0f ? -w.dno + .004f : -.011f, dz = w.krzyz ? strona * .0025f : 0f;
        float Przod(float v) => zR + dz - (w.wklesl - .009f + zR + .011f) * Mathf.Pow(1f - v, 1.7f);
        float Grub(float v) => Mathf.Lerp(w.grubosc, .03f, v);
        float Garb(float u) => .0045f * (1f - u * u);                     // the face crowned across
        Vector3 Pkt(float u, float v, float z, float zwez)
        {
            float a = Kat(v), r = Mathf.Lerp(r0, r1, v), hw = Szer(v) * zwez;
            var er = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var et = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            return T(er * r + et * (u * hw) + new Vector3(0f, 0f, z));
        }
        Vector3 Os(float v) { float a = Kat(v); return new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f); }
        const int nv = 12;
        // the face, the two sides (drafted 12 % to the back), the back
        Pow(b, lico, (u, v) => { float uu = u * 2f - 1f; return Pkt(uu, v, Przod(v) + Garb(uu), 1f); }, 6, nv, Vector3.forward, T);
        foreach (float s in new[] { -1f, 1f })
            Pow(b, m, (u, v) => Pkt(s * (1f - .12f * u), v, Mathf.Lerp(Przod(v), Przod(v) - Grub(v), u), 1f), 2, nv, Os(.5f) * s, T);
        Pow(b, m, (u, v) => { float uu = u * 2f - 1f; return Pkt(uu * .88f, v, Przod(v) - Grub(v), 1f); }, 3, nv, Vector3.back, T);
    }

    // a lofted patch, its faces turned to the wanted side (local direction `chce` at its middle)
    static void Pow(BraxChampionsMeshBatch b, Material m, Func<float, float, Vector3> P, int nu, int nv, Vector3 chce, Func<Vector3, Vector3> T)
    {
        var du = P(.55f, .5f) - P(.45f, .5f); var dv = P(.5f, .55f) - P(.5f, .45f);
        var want = T(chce) - T(Vector3.zero);
        b.Surface(m, P, nu, nv, Vector3.Dot(Vector3.Cross(du, dv), want) < 0f);
    }

    static float Smooth(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }
}

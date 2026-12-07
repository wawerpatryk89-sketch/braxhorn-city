using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// THE ESTATE'S PARTS MOVED INTO MIASTO MISTRZÓW (owner 7.12.2026 17:56-18:05: "te wszystkie domki ... masz z osiedla
// przenieść do miasta mistrzów, żebyśmy nie musieli budować, bo osiedle będzie nieaktualne", "ten park ... on jest zajebisty
// ... najpierw zrób na park miejsce, żeby nie był gdzieś z tyłu", the map plan_przenosin.png: "No, pasuje").
//
// HOW: the estate is not copied and not rewritten - its own generator (BraxClaudeOsiedle, Assets/Editor/Claude, not changed
// by this file) builds the part exactly as on the estate, at the estate's own coordinates and in the estate's own metres
// (they are already Brax's: doors 1.25 x 2.65 m, a storey 3.4 m - NOT multiplied by K again), under a root of its own;
// then the whole root is moved to its place in the city. This file is one more part of that partial class only because the
// generator's tools (Park(), FenceX, Grass, Flush ...) are private to it.
//
// What a move has to carry by hand (everything else is a child of the root and goes with it):
//   - the 3D grass (BraxClaudeTrawa) draws its tufts from a table of WORLD positions - the table is moved;
//   - the lawn's soil mask (rings under the trees) is one picture addressed by world x/z - the part gets its own copy of
//     the picture and its own address (a later part would otherwise overwrite it).
// One part = one pass: the generator's maps (hard ground, paving, trees, batches, materials) are emptied first, as its own
// Apply() does - and the ones Apply() never had to empty because it ran once per editor.
// Nothing here was run in Unity when it was written (no Unity on the author's machine): see MISTRZOWIE_Z_OSIEDLA in the log.
public static partial class BraxClaudeOsiedle
{
    /// <summary>parts of the estate built for the city in this editor session</summary>
    public static int CzesciMiasta;
    /// <summary>what the last part reported (the generator's own notes: missing models, failed steps)</summary>
    public static readonly List<string> UwagiCzesci = new List<string>();
    public const string MaskaZiemi = "Assets/PlayableGenerated/ClaudeOsiedle/maska_ziemi.png";

    public static bool ZrodlaOsiedla => Directory.Exists(Tex) && Directory.Exists(Mdl);

    static Transform CzescDlaMiasta(string nazwa, Vector3 przesuniecie, Action budowa)
    {
        if (!Directory.Exists(Tex)) throw new Exception("brak tekstur osiedla (unity-tools/claude/fetch_osiedle.py)");
        Directory.CreateDirectory(Out); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        // the generator's state as at the start of its own Apply() ...
        rep = new Report(); gymHall = default; mats.Clear(); tile.Clear(); batches.Clear(); groups.Clear(); group = nazwa;
        saleDoors.Clear(); treeSpots.Clear(); trees.Clear(); roofBounds.Clear(); spodyStropow.Clear(); WyczyscElewacje();
        kepyKand.Clear(); lakaKand.Clear(); tennisFence = default; tennisLotX = default; soil = null; soilTex = null;
        grassMeanLin = Vector3.zero; grassLin = Vector4.one; pavedCells.Clear(); pavingSet = null;
        // ... and what a second pass in the same editor needs emptied too
        hardCells.Clear(); hardRound.Clear(); clumps.Clear(); plantMats.Clear(); sportTrawa.Clear(); grassMat = null;
        treeTried = bushTried = false; treeSrc = null; bushMesh = null;
        verdant = new Dictionary<string, MeshRenderer>();                          // the old estate scene is not here
        root = new GameObject(nazwa).transform;
        colliders = new GameObject("kolizje").transform; colliders.SetParent(root, false);
        outdoorSet = Model("outdoor_table_chair_set_01"); bench = Model("modular_street_seating"); parkLamp = Model("street_lamp_01");
        picnic = Model("wooden_picnic_table");
        flowers = new[] { Model("flower_empodium"), Model("periwinkle_plant"), Model("flower_ursinia"), Model("dandelion_01"), Model("flower_gazania") }.Where(g => g).ToArray();
        flowerSpecies = flowers.Select(g => PlantNodes(g)).Where(l => l.Count > 0).ToList(); flowerNodes = flowerSpecies.SelectMany(l => l).ToList();

        try
        {
            budowa();
            Flush();
            FlushClumps();
        }
        catch
        {
            // nothing half-built stays: the caller lays its own ground instead
            if (root) UnityEngine.Object.DestroyImmediate(root.gameObject);
            root = null; colliders = null; batches.Clear(); clumps.Clear();
            throw;
        }

        var czesc = root;
        czesc.position = przesuniecie;
        // the 3D grass: its table of world positions goes with the part
        int kepy = 0;
        foreach (var t in czesc.GetComponentsInChildren<BraxClaudeTrawa>(true))
        {
            if (!t.dane || t.dane.kepy == null) continue;
            for (int i = 0; i < t.dane.kepy.Length; i++) { var k = t.dane.kepy[i]; k.x += przesuniecie.x; k.y += przesuniecie.z; t.dane.kepy[i] = k; }
            if (t.dane.y != null) for (int i = 0; i < t.dane.y.Length; i++) t.dane.y[i] += przesuniecie.y;
            kepy += t.dane.kepy.Length; EditorUtility.SetDirty(t.dane);
        }
        // the lawn's soil mask: this part's own copy of the picture, addressed where the part now lies
        bool maska = false;
        if (grassMat && grassMat.HasProperty("_MaskRect"))
        {
            Texture2D kopia = null;
            if (soilTex && File.Exists(MaskaZiemi))
            {
                string cel = BraxZapisAssetu.Wolna(Out + "/maska_ziemi_miasto_" + CzesciMiasta + ".png");
                if (AssetDatabase.CopyAsset(MaskaZiemi, cel)) kopia = AssetDatabase.LoadAssetAtPath<Texture2D>(cel);
            }
            if (kopia)
            {
                grassMat.SetTexture("_Mask", kopia);
                grassMat.SetVector("_MaskRect", new Vector4(MaskX0 + przesuniecie.x, MaskZ0 + przesuniecie.z, 1f / (MaskW * MaskRes), 1f / (MaskH * MaskRes)));
                maska = true;
            }
            else grassMat.SetFloat("_SoilMix", 0f);                                // no rings rather than another part's rings in the wrong place
            EditorUtility.SetDirty(grassMat);
        }
        CzesciMiasta++;
        UwagiCzesci.Clear(); UwagiCzesci.AddRange(rep.notes);
        Debug.Log("MISTRZOWIE_Z_OSIEDLA " + nazwa + " move=" + przesuniecie.ToString("F3") + " meshes=" + rep.meshes + " triangles=" + rep.triangles
                  + " materials=" + mats.Count + " parkTrees=" + rep.parkTrees + " bushes=" + rep.bushes + " benches=" + rep.benches + " lamps=" + rep.lamps
                  + " bins=" + rep.bins + " tables=" + rep.tables + " flowerBeds=" + rep.flowerBeds + " tufts3D=" + kepy + " soilMask=" + maska
                  + " notes=" + rep.notes.Count + (rep.notes.Count > 0 ? " [" + string.Join(" | ", rep.notes.Take(40)) + "]" : ""));
        root = null; colliders = null;
        return czesc;
    }

    /// <summary>The estate's Park Centralny alone, for the city. The site in the estate's coordinates: x -polSzer..polSzer,
    /// z zPoludnie..zPolnoc (zPolnoc = where the gate alleys of Park() end, -100.05); yOtoczenia = the level of the city's
    /// sidewalk and lawn round the site in the park's own heights (the park's alleys lie at 0.03).</summary>
    public static Transform ParkCentralnyDlaMiasta(string nazwa, Vector3 przesuniecie, float zPoludnie, float zPolnoc, float polSzer, float yOtoczenia)
    {
        return CzescDlaMiasta(nazwa, przesuniecie, () =>
        {
            float plotS = ParkZ0 - .2f;                                            // the south fence: on the line of the estate's two gate pillars
            // the ground: lawn over the whole site (the foundation lays nothing there) and the floor
            group = "Park Centralny / podłoże";
            for (float z = zPoludnie; z < zPolnoc - .01f; z += 34f) Top(Grass, -polSzer, polSzer, z, Mathf.Min(z + 34f, zPolnoc), -.02f);
            var floor = new GameObject("podłoga parku"); floor.transform.SetParent(colliders, false);
            floor.transform.position = new Vector3(0, -.15f, (zPoludnie + zPolnoc) * .5f);
            floor.AddComponent<BoxCollider>().size = new Vector3(polSzer * 2f, .3f, zPolnoc - zPoludnie);
            // the fences: the estate's stone-and-steel fence with its three gates to the street (as towards estate A) ...
            group = "Park Centralny / ogrodzenie";
            FenceX(X0, X1, FenceA, 1.6f, (AxisX - 4f, AxisX + 4f), (28f, 32f), (51.6f, 55.4f));
            foreach (float gx in new[] { AxisX - 4.3f, AxisX + 4.3f, 27.7f, 32.3f, 51.3f, 55.7f }) Box(Plinth, new Vector3(gx, 1.15f, FenceA), new Vector3(.62f, 2.3f, .62f));
            Top(Slabs, 52f, 55f, -103.5f, zPolnoc, .05f);                          // the east gate's walk, out to the sidewalk (estate: to z -101)
            FenceZ(plotS, FenceA, X0 + .25f, 1.6f); FenceZ(plotS, FenceA, X1 - .25f, 1.6f);
            // ... and the same fence where the villas of estate B closed the park, its entry (the alley's width) left open
            FenceX(X0, X1, plotS, 1.6f, (AxisX - Half - .25f, AxisX + Half + .3f));
            foreach (float gx in new[] { AxisX - Half - .25f, AxisX + Half + .3f }) Box(Plinth, new Vector3(gx, 1.1f, plotS), new Vector3(.6f, 2.2f, .6f));
            Top(ParkPath, AxisX - Half, AxisX + Half, zPoludnie, ParkZ0, .035f);   // the south entry out to the site's edge
            // a granite edging round the site, its top at the city's level: the city's lawn and sidewalk end on stone, not on air
            group = "Park Centralny / obrzeże";
            const float e = .1f, e0 = -.35f;
            void Obrzeze(float x0, float x1, float z0, float z1) { if (x1 - x0 > .02f && z1 - z0 > .02f) BoxMinMax(KerbStone, x0, x1, e0, yOtoczenia, z0, z1, false); }
            void Bieg(float z0, float z1, params (float, float)[] przerwy)
            {
                float cur = -polSzer;
                foreach (var p in przerwy.OrderBy(q => q.Item1)) { Obrzeze(cur, p.Item1, z0, z1); cur = Mathf.Max(cur, p.Item2); }
                Obrzeze(cur, polSzer, z0, z1);
            }
            Bieg(zPolnoc - e, zPolnoc, (AxisX - 3.6f, AxisX + 3.6f), (28.4f, 31.6f), (52f, 55f));        // not under the three gate alleys
            Bieg(zPoludnie, zPoludnie + e, (AxisX - Half, AxisX + Half));
            Obrzeze(-polSzer, -polSzer + e, zPoludnie + e, zPolnoc - e); Obrzeze(polSzer - e, polSzer, zPoludnie + e, zPolnoc - e);
            // the park itself, by the estate's own code, and its guard's lodge at the main gate
            Park();
            Guard("stróżówka przy bramie parku", () => Guardhouse(AxisX - 7f, FenceA - 2.4f));
            // the 3D grass and the flowers on the lawns - last, as on the estate (after everything that takes ground)
            Guard("trawa 3D parku", () => GrassField(-polSzer + .3f, polSzer - .3f, zPoludnie + .3f, zPolnoc - .3f));
            Guard("kwiaty na trawnikach parku", () => FlowerPatches(-polSzer + .3f, polSzer - .3f, zPoludnie + .3f, zPolnoc - .3f));
        });
    }

    /// <summary>the estate's sidewalk level in the estate's heights: the shelter's own slab (top 0.12) lies 2 cm under it</summary>
    public const float ChodnikPrzystanku = .14f;

    /// <summary>The estate's bus shelters (Przystanek(): steel and glass shelter with its roof, bench, lidded bin, timetable
    /// and the sign D-15) at places of the city given in the WORLD's x / z: c = the shelter's middle, f = towards the road,
    /// znak = the sign's foot, lico = the sign's face. yChodnika = the city's sidewalk level in the world. The estate's
    /// yellow stop line is not painted (the city's bays have their own lines).</summary>
    public static Transform WiatyDlaMiasta(string nazwa, float yChodnika, IList<(Vector3 c, Vector3 f, Vector3 znak, Vector3 lico)> miejsca, out int postawione)
    {
        int n = 0;
        var t = CzescDlaMiasta(nazwa, new Vector3(0f, yChodnika - ChodnikPrzystanku, 0f), () =>
        {
            przystankiN = 0; koszeN = 0; znakiPostawione = 0; jezdnieKontrola.Clear();
            Physics.SyncTransforms();                                              // Przystanek() asks whether its place is free
            foreach (var m in miejsca) Przystanek(m.c, m.f, m.znak, m.lico, 0f, 0f, 0f, 0f, false);
            n = przystankiN;
        });
        postawione = n;
        return t;
    }
}

// PARK CENTRALNY in Miasto Mistrzów: the estate's park in the station's block, between the station D2 and road Z330, its
// three gates on the south sidewalk of Z330 (owner 7.12.2026 17:59 "najpierw zrób na park miejsce, żeby nie był gdzieś z
// tyłu", 18:03 "No, pasuje. A ten park ci tam wejdzie na pewno?" - the park is 228 x 48 m, the block's free land between the
// station's site (z 204) and the sidewalk (z 313) is 296 x 109 plan units = 383 x 141 m).
// The site (plan units, layout.PARK_SITE) is cut out of the foundation; everything on it is laid by the park.
public static class BraxChampionsParkCentralny
{
    static float K => BraxClaudeOsiedle.K;
    public const float SiteX0 = 146.9f, SiteZ0 = 273.9f, SiteW = 176.2f, SiteD = 39.1f;      // layout.PARK_SITE
    public const float SrodekX = SiteX0 + SiteW * .5f;                                        // 235: the middle of the block x 87..383
    public const float ChodnikMiasta = .16f;                                                  // layout.PAVING_Y (x K in the world)
    /// <summary>the estate's z at the site's north edge: where Park() ends its gate alleys (the sidewalk of estate A)</summary>
    public const float PolnocOsiedla = -100.05f;
    /// <summary>the park's alleys in the park's own heights: they meet the city's sidewalk level</summary>
    public const float PoziomAlei = .03f;
    /// <summary>what the estate's park needs: its fences at x +-113.75 and its south fence at z -150.2</summary>
    public const float PotrzebnaPolSzer = 114f, PotrzebnePoludnie = -150.5f;
    public const string Nazwa = "MIASTO MISTRZÓW | PARK CENTRALNY";
    public static int Zbudowane;

    /// <summary>where the estate's (x, y, z) of the park lands in the world</summary>
    public static Vector3 Przesuniecie => new Vector3(SrodekX * K, ChodnikMiasta * K - PoziomAlei, (SiteZ0 + SiteD) * K - PolnocOsiedla);

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane = 0;
        string brak = null;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla) brak = "brak źródeł osiedla (unity-tools/claude/fetch_osiedle.py nie pobrał tekstur i modeli)";
        else
            try { return Park(parent); }
            catch (Exception ex) { brak = ex.GetType().Name + ": " + ex.Message; }
        // the site is cut out of the foundation: without the park nobody may fall through it - the city's own lawn and a floor
        BraxBuildQuality.Warn("DO POPRAWKI PARK_CENTRALNY " + brak + " - parku nie ma, na jego działce sam trawnik miasta");
        return Trawnik(parent);
    }

    static Transform Park(Transform parent)
    {
        float polSzer = SiteW * K * .5f, zN = PolnocOsiedla, zS = zN - SiteD * K;
        if (polSzer < PotrzebnaPolSzer || zS > PotrzebnePoludnie)
            throw new InvalidOperationException("Park Centralny nie mieści się w wyciętej działce: pół szerokości " + polSzer.ToString("F2") + " m (trzeba " + PotrzebnaPolSzer + "), południe " + zS.ToString("F2") + " (trzeba " + PotrzebnePoludnie + ")");
        var d = Przesuniecie;
        var g = BraxClaudeOsiedle.ParkCentralnyDlaMiasta(Nazwa + " (z osiedla) | kwartał dworca przy Z330 (owner 7.12)", d, zS, zN, polSzer, PoziomAlei);
        if (parent) g.SetParent(parent, true);
        Zbudowane = 1;
        foreach (var u in BraxClaudeOsiedle.UwagiCzesci)
            if (u.StartsWith("BŁĄD") || u.StartsWith("brak") || u.Contains("bez kęp") || u.Contains("nie zaimportował"))
                BraxBuildQuality.Warn("DO POPRAWKI PARK_CENTRALNY " + u);
        Debug.Log("MISTRZOWIE_PARK_CENTRALNY site plan x " + SiteX0 + ".." + (SiteX0 + SiteW) + " z " + SiteZ0 + ".." + (SiteZ0 + SiteD)
                  + " world x " + (d.x - polSzer).ToString("F1") + ".." + (d.x + polSzer).ToString("F1") + " z " + (zS + d.z).ToString("F1") + ".." + (zN + d.z).ToString("F1")
                  + " alleys y " + (d.y + PoziomAlei).ToString("F3") + " (city sidewalk " + (ChodnikMiasta * K).ToString("F3") + ") gates on Z330's south sidewalk: 3");
        return g;
    }

    /// <summary>The site without the park: the city's lawn at the city's level and a floor under it.</summary>
    static Transform Trawnik(Transform parent)
    {
        const string folder = "Assets/PlayableGenerated/Mistrzowie/Park";
        Directory.CreateDirectory(folder); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var g = new GameObject(Nazwa + " | sam trawnik (parku nie zbudowano)").transform; g.SetParent(parent, false);
        float x0 = SiteX0 * K, x1 = (SiteX0 + SiteW) * K, z0 = SiteZ0 * K, z1 = (SiteZ0 + SiteD) * K, y = ChodnikMiasta * K;
        var mesh = new Mesh { name = "park centralny: trawnik zastępczy" };
        mesh.SetVertices(new List<Vector3> { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) });
        mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
        mesh.SetUVs(0, new List<Vector2> { new Vector2(SiteX0, SiteZ0), new Vector2(SiteX0, SiteZ0 + SiteD), new Vector2(SiteX0 + SiteW, SiteZ0 + SiteD), new Vector2(SiteX0 + SiteW, SiteZ0) });
        mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        BraxZapisAssetu.Utworz(mesh, folder + "/park_trawnik_zastepczy.asset");
        g.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var lawn = AssetDatabase.LoadAssetAtPath<Material>("Assets/PlayableGenerated/Mistrzowie/Materials/grass.mat");
        var r = g.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = lawn; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!lawn) BraxBuildQuality.Warn("DO POPRAWKI PARK_CENTRALNY trawnik zastępczy bez materiału trawy miasta (grass.mat)");
        var c = new GameObject("podłoga"); c.transform.SetParent(g, false); c.transform.position = new Vector3((x0 + x1) * .5f, y - .25f, (z0 + z1) * .5f);
        c.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, .5f, z1 - z0);
        return g;
    }
}

// THE ESTATE'S BUS SHELTERS at the city's bus stops (owner 7.12.2026 18:00, photo of the estate's stop: "te wiaty autobusowe
// chyba to są lepsze niż u nas ... może byś to zabrał"; 18:01 "wiaty autobusowe to wymień, te nasze wypierdol, daj te ... i
// też musi dać tam tę ławkę"). The city's own shelter is no longer built at the bus stops (build_infrastructure.py); the
// estate's stands in the same place on both sides of the road: 14.6 plan units off the road's axis, open to the road, its
// sign D-15 by the kerb at the end the buses leave by, facing the traffic that comes (as on the estate).
public static class BraxChampionsWiaty
{
    static float K => BraxClaudeOsiedle.K;
    /// <summary>layout.BUS_STOPS: id, x, z (plan units), the road's axis</summary>
    public static readonly (string id, float x, float z, char os)[] Przystanki =
    {
        ("U01", 70, 240, 'z'), ("U02", 70, 500, 'z'), ("U03", 70, 845, 'z'), ("U04", 685, 935, 'x'), ("U05", 1130, 845, 'z'), ("U06", 1130, 555, 'z'),
        ("U07", 1130, 180, 'z'), ("U08", 650, 70, 'x'), ("U09", 455, 70, 'x'), ("U10", 400, 550, 'z'), ("U11", 855, 650, 'x'), ("U12", 705, 330, 'x'),
        ("U13", 170, -70, 'x'), ("U14", 470, -70, 'x'), ("U15", 780, -70, 'x'), ("U16", 1080, -70, 'x'),
    };
    public const float OdOsi = 14.6f;                 // build_infrastructure.BUS_STOP_OFF (plan units)
    public const float Kraweznik = 10f;               // the road's edge, plan units off its axis (legacy_foundation.zone)
    public const float ChodnikMiasta = .16f;          // layout.PAVING_Y
    public const float ZnakZaKraweznikiem = .45f, ZnakWzdluz = 5.8f;     // the sign: metres behind the kerb, metres along the road from the shelter (estate: 5.8)
    public const string Nazwa = "MIASTO MISTRZÓW | WIATY PRZYSTANKÓW";
    public static int Postawione;

    /// <summary>the shelter's middle, its front (towards the road), the sign's foot and face - in the world</summary>
    public static (Vector3 c, Vector3 f, Vector3 znak, Vector3 lico) Miejsce(float x, float z, char os, int strona)
    {
        var n = os == 'x' ? new Vector3(0f, 0f, strona) : new Vector3(strona, 0f, 0f);          // from the road's axis to the shelter
        var jazda = Vector3.Cross(n, Vector3.up);                                               // the traffic on that side keeps the shelter on its right
        var os0 = new Vector3(x * K, 0f, z * K);
        return (os0 + n * (OdOsi * K), -n, os0 + n * (Kraweznik * K + ZnakZaKraweznikiem) + jazda * ZnakWzdluz, -jazda);
    }

    public static Transform Zbuduj(Transform parent)
    {
        Postawione = 0;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla)
        {
            BraxBuildQuality.Warn("DO POPRAWKI WIATY brak źródeł osiedla (unity-tools/claude/fetch_osiedle.py) - przystanki autobusowe bez wiat");
            return null;
        }
        var miejsca = new List<(Vector3, Vector3, Vector3, Vector3)>();
        foreach (var p in Przystanki) foreach (int strona in new[] { -1, 1 }) miejsca.Add(Miejsce(p.x, p.z, p.os, strona));
        var g = BraxClaudeOsiedle.WiatyDlaMiasta(Nazwa + " (z osiedla, owner 7.12) | wiata, ławka, kosz, znak D-15", ChodnikMiasta * K, miejsca, out int n);
        if (parent) g.SetParent(parent, true);
        Postawione = n;
        if (n != miejsca.Count)
            BraxBuildQuality.Warn("DO POPRAWKI WIATY postawiono " + n + " z " + miejsca.Count + " wiat (miejsce zajęte: " + string.Join(" | ", BraxClaudeOsiedle.UwagiCzesci.Where(u => u.StartsWith("przystanek"))) + ")");
        Debug.Log("MISTRZOWIE_WIATY shelters=" + n + "/" + miejsca.Count + " stops=" + Przystanki.Length + " (both sides) offAxis=" + (OdOsi * K).ToString("F2") + " m sidewalkY=" + (ChodnikMiasta * K).ToString("F3"));
        return g;
    }
}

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

    public static bool ZrodlaOsiedla => File.Exists(Tex + "white_stucco_02/albedo.jpg") && File.Exists(Tex + "large_grey_tiles/albedo.jpg")
        && File.Exists(Mdl + "metal_office_desk/metal_office_desk.gltf") && File.Exists(Mdl + "drzewo_verdant/drzewo_verdant.glb");

    static Transform CzescDlaMiasta(string nazwa, Vector3 przesuniecie, Action budowa) => CzescDlaMiasta(nazwa, przesuniecie, false, budowa);

    /// <summary>polObrotu: the part is turned half a turn round the vertical before the move (world = move - estate in x and
    /// z): what faced north on the estate faces south in the city.</summary>
    static Transform CzescDlaMiasta(string nazwa, Vector3 przesuniecie, bool polObrotu, Action budowa) => CzescDlaMiasta(nazwa, przesuniecie, polObrotu ? 180f : 0f, budowa);

    /// <summary>where the estate's point (x, z) lands in the world after a turn of obrot degrees round the vertical (Unity's
    /// own sense: 90 takes the estate's north, +z, to the world's east, +x) and the move</summary>
    public static Vector2 NaSwiat(float x, float z, float obrot, Vector3 przesuniecie)
    {
        float r = obrot * Mathf.Deg2Rad, c = Mathf.Cos(r), sn = Mathf.Sin(r);
        return new Vector2(przesuniecie.x + x * c + z * sn, przesuniecie.z - x * sn + z * c);
    }

    /// <summary>obrot: the part is turned by this many degrees (a multiple of 90) round the vertical before the move.</summary>
    static Transform CzescDlaMiasta(string nazwa, Vector3 przesuniecie, float obrot, Action budowa)
    {
        bool polObrotu = Mathf.Abs(Mathf.DeltaAngle(obrot, 180f)) < .5f, prosto = Mathf.Abs(Mathf.DeltaAngle(obrot, 0f)) < .5f;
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
        bool poprzedniTryb = przenosinyDoMiasta;
        try
        {
            przenosinyDoMiasta = true;
            root = new GameObject(nazwa).transform;
            colliders = new GameObject("kolizje").transform; colliders.SetParent(root, false);
            outdoorSet = Model("outdoor_table_chair_set_01"); bench = Model("modular_street_seating"); parkLamp = Model("street_lamp_01");
            picnic = Model("wooden_picnic_table");
            flowers = new[] { Model("flower_empodium"), Model("periwinkle_plant"), Model("flower_ursinia"), Model("dandelion_01"), Model("flower_gazania") }.Where(g => g).ToArray();
            flowerSpecies = flowers.Select(g => PlantNodes(g)).Where(l => l.Count > 0).ToList(); flowerNodes = flowerSpecies.SelectMany(l => l).ToList();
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
        finally { przenosinyDoMiasta = poprzedniTryb; }

        var czesc = root;
        czesc.SetPositionAndRotation(przesuniecie, Quaternion.Euler(0f, obrot, 0f));
        float znak = polObrotu ? -1f : 1f;
        // what the estate's runtime scripts keep in WORLD coordinates goes with the part: a box (its sides swap in a quarter
        // turn) and a point
        Bounds Przenies(Bounds b)
        {
            var c = NaSwiat(b.center.x, b.center.z, obrot, przesuniecie);
            bool cwierc = !prosto && !polObrotu;
            return new Bounds(new Vector3(c.x, b.center.y + przesuniecie.y, c.y), cwierc ? new Vector3(b.size.z, b.size.y, b.size.x) : b.size);
        }
        Vector3 PrzeniesPunkt(Vector3 v) { var c = NaSwiat(v.x, v.z, obrot, przesuniecie); return new Vector3(c.x, v.y + przesuniecie.y, c.y); }
        int pudla = 0;
        foreach (var g in czesc.GetComponentsInChildren<BraxClaudeGrajek>(true)) { g.dom = Przenies(g.dom); pudla++; }
        foreach (var g in czesc.GetComponentsInChildren<BraxClaudeMuzyka>(true))
        {
            g.wnetrze = Przenies(g.wnetrze); pudla++;
            if (g.glosniki != null) for (int i = 0; i < g.glosniki.Length; i++) g.glosniki[i] = PrzeniesPunkt(g.glosniki[i]);
        }
        foreach (var g in czesc.GetComponentsInChildren<BraxClaudeZasiegWnetrza>(true))
            if (g.sale != null) for (int i = 0; i < g.sale.Length; i++) { g.sale[i] = Przenies(g.sale[i]); pudla++; }
        // the ring's ropes (BraxLina: its ends and its "outside" are world coordinates, its mesh is built from them with the
        // object standing at the world's origin): the object back to the origin, the ends where the part now lies, the mesh anew
        int liny = 0;
        foreach (var l in czesc.GetComponentsInChildren<BraxLina>(true))
        {
            l.a = PrzeniesPunkt(l.a); l.b = PrzeniesPunkt(l.b); l.naZewnatrz = Quaternion.Euler(0f, obrot, 0f) * l.naZewnatrz;
            // BraxLina reaguje na wysokości transform.y + wysokosci[i]. Poziom sali uwzględnij raz także przy kontakcie.
            float poziomLiny = l.a.y;
            l.a.y = l.b.y = 0f;
            l.wysokosci = l.wysokosci.Select(y => y + poziomLiny).ToArray();
            l.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            l.Zbuduj();
            var siatka = l.GetComponent<MeshFilter>().sharedMesh;
            if (siatka) BraxZapisAssetu.Utworz(siatka, BraxZapisAssetu.Wolna(Out + "/liny_miasto_" + CzesciMiasta + "_" + liny + ".asset"));
            liny++;
        }
        // the 3D grass: its table of world positions goes with the part
        int kepy = 0;
        foreach (var t in czesc.GetComponentsInChildren<BraxClaudeTrawa>(true))
        {
            if (!t.dane || t.dane.kepy == null) continue;
            for (int i = 0; i < t.dane.kepy.Length; i++)
            {
                var k = t.dane.kepy[i]; var w = NaSwiat(k.x, k.y, obrot, przesuniecie); k.x = w.x; k.y = w.y; k.z += obrot;
                t.dane.kepy[i] = k;
            }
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
            // the mask is addressed along the world's own x and z: it can follow a half turn, not a quarter turn
            if (kopia && (prosto || polObrotu))
            {
                grassMat.SetTexture("_Mask", kopia);
                // the shader: uv = (world - rect.xy) * rect.zw; turned half a turn the estate's x / z run backwards in the world
                grassMat.SetVector("_MaskRect", new Vector4(przesuniecie.x + znak * MaskX0, przesuniecie.z + znak * MaskZ0, znak / (MaskW * MaskRes), znak / (MaskH * MaskRes)));
                maska = true;
            }
            else grassMat.SetFloat("_SoilMix", 0f);                                // no rings rather than another part's rings in the wrong place
            EditorUtility.SetDirty(grassMat);
        }
        CzesciMiasta++;
        UwagiCzesci.Clear(); UwagiCzesci.AddRange(rep.notes);
        Debug.Log("MISTRZOWIE_Z_OSIEDLA " + nazwa + " move=" + przesuniecie.ToString("F3") + " meshes=" + rep.meshes + " triangles=" + rep.triangles
                  + " materials=" + mats.Count + " parkTrees=" + rep.parkTrees + " bushes=" + rep.bushes + " benches=" + rep.benches + " lamps=" + rep.lamps
                  + " villas=" + rep.villas + " forSale=" + rep.forSale + " pools=" + rep.pools + " plotTrees=" + rep.plotTrees + " turn=" + obrot + " worldBoxesMoved=" + pudla + " ropesMoved=" + liny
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

    // estate B's layout, for the city's classes that place it (the estate's own constants are private)
    public const float OsiedleAxisX = AxisX, OsiedleParkZ0 = ParkZ0, OsiedleSouthZ = SouthZ, OsiedlePolX = X1, OsiedleJezdnia = Carriage;
    public const float OsiedlePolUlicy = Carriage + Kerb + Green + Walk;                 // Half: 6.7 m
    public const float OsiedleAsfalt = .03f;                                             // StreetX / StreetNS: the asphalt's top
    /// <summary>plots of one row overlap by this much: two neighbours' side fences (each 0.25 m inside its plot) fall on one line</summary>
    public const float ZakladkaDzialek = .5f;
    /// <summary>the line where the city's own lawn ends: 2 m before the rear fences of the north row (estate z)</summary>
    public const float LaczeOsiedla = ParkZ0 + 2f;

    /// <summary>AN ESTATE OF HOUSES for the city: estate B's own street with its sidewalks, zebra and gate pillars, the
    /// street from its gate out to zBrama (estate z: where the city's sidewalk is), the estate's stone fence round it, and
    /// 13 villas by the estate's own Villa() - every one of the three finished kinds (interior on two floors, furniture,
    /// pool, garage, the plate NA SPRZEDAŻ), 3 + 4 on the gate's side of the street, 6 on the far side. Built at estate B's
    /// own coordinates; turned half a turn in the city (the gate faces south). The ground: lawn x +-polTerenu from
    /// zapasTerenu behind the far fence to LaczeOsiedla, and under the street out to zBrama. yMiasta = the city's lawn in the
    /// estate's heights (0.14 = its sidewalks). domy: every house's own group (its own colliders inside). obrot: the turn
    /// (180: the gate to the south; 270: to the west). pierwszyDom: the first house's number - 1 (a second estate's houses
    /// are numbered on: other colours, other accent walls).</summary>
    public static Transform OsiedleDomowDlaMiasta(string nazwa, Vector3 przesuniecie, float zBrama, float polTerenu, float zapasTerenu, float yMiasta, List<Transform> domy,
                                                  float obrot = 180f, int pierwszyDom = 0)
    {
        return CzescDlaMiasta(nazwa, przesuniecie, obrot, () =>
        {
            var wspolne = colliders;
            // the furniture of the finished villas (the same models as on the estate; a missing one = that piece is not set)
            offDesk = Model("metal_office_desk"); offChair = Model("dining_chair_02"); offArm = Model("modern_arm_chair_01"); offSofa = Model("sofa_02");
            diningTable = Model("dining_table"); coffeeTable = Model("modern_coffee_table_01"); tvCabinet = Model("modern_wooden_cabinet");
            lounge = Model("mid_century_lounge_chair"); ottoman = Model("Ottoman_01"); plantPot = Model("potted_plant_04"); planterBox = Model("planter_box_01");
            sofaLux = Model("sofa_03"); console = Model("ClassicConsole_01"); vase = Model("ceramic_vase_02");
            fruitBowl = Model("wooden_bowl_02"); photoFrame = Model("standing_picture_frame_02"); firePit = Model("stone_fire_pit");
            nightstand = Model("ClassicNightstand_01"); crystalChandelier = Model("Chandelier_01");
            offLamp = Model("modern_ceiling_lamp_01"); offShelf = Model("drawer_cabinet"); offPads = Model("office_notepads"); offBoard = Model("standing_chalkboard_01");
            void Podloga(string co, float x0, float x1, float z0, float z1)
            {
                var f = new GameObject(co); f.transform.SetParent(wspolne, false); f.transform.position = new Vector3((x0 + x1) * .5f, -.15f, (z0 + z1) * .5f);
                f.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, .3f, z1 - z0);
            }
            // the ground: lawn (the far land is pressed under it), under the street to the city too (the foundation is cut there)
            group = "Osiedle domów / podłoże";
            Top(Grass, AxisX - Half, AxisX + Half, LaczeOsiedla, zBrama, -.02f);
            Podloga("podłoga dojazdu", AxisX - Half, AxisX + Half, LaczeOsiedla, zBrama);
            // where the city's lawn (higher by the estate's kerb) meets the estate's: a granite edging, not air
            group = "Osiedle domów / obrzeże";
            BoxMinMax(KerbStone, -polTerenu, AxisX - Half, -.35f, yMiasta, LaczeOsiedla - .1f, LaczeOsiedla, false);
            BoxMinMax(KerbStone, AxisX + Half, polTerenu, -.35f, yMiasta, LaczeOsiedla - .1f, LaczeOsiedla, false);
            // ... and across the street's two green strips where the street starts at the city's sidewalk
            foreach (int sd in new[] { -1, 1 })
                BoxMinMax(KerbStone, Mathf.Min(AxisX + sd * (Carriage + Kerb), AxisX + sd * (Carriage + Kerb + Green)), Mathf.Max(AxisX + sd * (Carriage + Kerb), AxisX + sd * (Carriage + Kerb + Green)),
                          -.35f, yMiasta, zBrama - .1f, zBrama, false);
            // the estate's stone-and-steel fence round it (as round estate B) and the two pillars of its gate
            group = "Osiedle domów / ogrodzenie";
            FenceZ(SouthZ, ParkZ0 - .3f, X0 + .25f, 1.6f); FenceZ(SouthZ, ParkZ0 - .3f, X1 - .25f, 1.6f); FenceX(X0, X1, SouthZ + .25f, 1.6f);
            foreach (float gx in new[] { AxisX - Half - .25f, AxisX + Half + .3f }) Box(Plinth, new Vector3(gx, 1.1f, ParkZ0 - .2f), new Vector3(.6f, 2.2f, .6f));
            // the streets exactly as on estate B, the one through the gate longer: out to the city
            group = "Osiedle domów / ulice";
            StreetX(X0 + .6f, X1 - .6f, StreetZ, AxisX);
            StreetNS(zBrama, StreetZ + Carriage, AxisX);
            Zebra(AxisX - Carriage, AxisX + Carriage, StreetZ + Carriage + .2f, StreetZ + Carriage + 3.2f, true);
            Zebra(AxisX + 9f, AxisX + 12f, StreetZ - Carriage, StreetZ + Carriage, false);
            foreach (int sd in new[] { -1, 1 })
                BoxMinMax(Pavers, AxisX + 8.6f, AxisX + 12.4f, 0, .14f, Mathf.Min(StreetZ + sd * (Carriage + Kerb), StreetZ + sd * (Carriage + Kerb + Green)), Mathf.Max(StreetZ + sd * (Carriage + Kerb), StreetZ + sd * (Carriage + Kerb + Green)));
            // the houses: each in a group of its own with its own colliders (the city reads each house on approach)
            float north = StreetZ + Half, south = StreetZ - Half; int nr = 0;
            void Rzad(float a, float b, int ile, float front, float dir)
            {
                float w = (b - a + (ile - 1) * ZakladkaDzialek) / ile;
                for (int k = 0; k < ile; k++)
                {
                    float u0 = a + k * (w - ZakladkaDzialek); int index = pierwszyDom + nr++;
                    string dom = "DOM " + (index + 1).ToString("00");
                    var gt = Group(dom); colliders = new GameObject("kolizje").transform; colliders.SetParent(gt, false);
                    int przed = rep.villas;
                    int przedSprzedaz = rep.forSale, przedBaseny = rep.pools;
                    Guard(dom, () => Villa(index, u0, u0 + w, front, dir, label: dom, forSale: true, leftFence: k == 0));
                    if (rep.villas == przed + 1) domy.Add(gt);
                    else
                    {
                        // Nie numeruj nieukończonego budynku i nie przenoś jego siatek podczas Flush().
                        foreach (var klucz in batches.Keys.Where(key => key.Item1 == dom).ToArray()) batches.Remove(klucz);
                        rep.forSale = przedSprzedaz; rep.pools = przedBaseny;
                        groups.Remove(dom);
                        domy.Add(null); // kolejny dom zachowa numer działki i poprawny identyfikator obszaru
                        UnityEngine.Object.DestroyImmediate(gt.gameObject);
                    }
                }
                colliders = wspolne;
            }
            Rzad(X0 + .6f, AxisX - Half, 3, north, 1f);
            Rzad(AxisX + Half, X1 - .6f, 4, north, 1f);
            Rzad(X0 + .6f, X1 - .6f, 6, south, -1f);
            colliders = wspolne;
            // Otwory powstają tylko po udanym zbudowaniu domu, przed obrotem całej dzielnicy.
            group = "Osiedle domów / podłoże";
            TerenOsiedla(domy, polTerenu, zapasTerenu, przesuniecie.y, Podloga);
            Guard("korony drzew z dala od domów", PruneCrowns);
            // the 3D grass and the flowers on the lawns inside the fences - last, as on the estate
            Guard("trawa 3D osiedla domów", () => GrassField(X0 + .4f, X1 - .4f, SouthZ + .4f, ParkZ0 - .4f));
            Guard("kwiaty na trawnikach osiedla domów", () => FlowerPatches(X0 + .4f, X1 - .4f, SouthZ + .4f, ParkZ0 - .4f));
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
        // owner 7.12 22:56 ("W parku fontannę ma zrobić, że ma prawdziwa woda pryskać"): the estate's scrolling sheets out,
        // real jets in (BraxChampionsFontannaWoda)
        BraxChampionsFoundation.Optional("Park Centralny: pryskająca woda fontanny", () => BraxChampionsFontannaWoda.Park(g));
        // owner 8.12 22:07 ("działające latarnie"): the park's lamps light at night (BraxChampionsLatarnieBudowa)
        BraxChampionsFoundation.Optional("Park Centralny: latarnie świecą nocą", () => { BraxChampionsLatarnieBudowa.ZOsiedla(g, "PARK_CENTRALNY"); });
        Debug.Log("MISTRZOWIE_PARK_CENTRALNY site plan x " + SiteX0 + ".." + (SiteX0 + SiteW) + " z " + SiteZ0 + ".." + (SiteZ0 + SiteD)
                  + " world x " + (d.x - polSzer).ToString("F1") + ".." + (d.x + polSzer).ToString("F1") + " z " + (zS + d.z).ToString("F1") + ".." + (zN + d.z).ToString("F1")
                  + " alleys y " + (d.y + PoziomAlei).ToString("F3") + " (city sidewalk " + (ChodnikMiasta * K).ToString("F3") + ") gates on Z330's south sidewalk: 3");
        return g;
    }

    /// <summary>The site without the park: the city's lawn at the city's level and a floor under it.</summary>
    static Transform Trawnik(Transform parent) => TrawnikMiasta(parent, Nazwa + " | sam trawnik (parku nie zbudowano)", "park_trawnik_zastepczy", SiteX0, SiteZ0, SiteW, SiteD);

    /// <summary>A rectangle cut out of the foundation (plan units) closed with the city's own lawn and a floor: what lies there
    /// when the estate's part for it could not be built.</summary>
    public static Transform TrawnikMiasta(Transform parent, string nazwa, string plik, float SiteX0, float SiteZ0, float SiteW, float SiteD)
    {
        const string folder = "Assets/PlayableGenerated/Mistrzowie/Park";
        Directory.CreateDirectory(folder); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var g = new GameObject(nazwa).transform; g.SetParent(parent, false);
        float x0 = SiteX0 * K, x1 = (SiteX0 + SiteW) * K, z0 = SiteZ0 * K, z1 = (SiteZ0 + SiteD) * K, y = ChodnikMiasta * K;
        var mesh = new Mesh { name = nazwa + ": trawnik zastępczy" };
        mesh.SetVertices(new List<Vector3> { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) });
        mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
        mesh.SetUVs(0, new List<Vector2> { new Vector2(SiteX0, SiteZ0), new Vector2(SiteX0, SiteZ0 + SiteD), new Vector2(SiteX0 + SiteW, SiteZ0 + SiteD), new Vector2(SiteX0 + SiteW, SiteZ0) });
        mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents();
        BraxZapisAssetu.Utworz(mesh, folder + "/" + plik + ".asset");
        g.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var lawn = AssetDatabase.LoadAssetAtPath<Material>("Assets/PlayableGenerated/Mistrzowie/Materials/grass.mat");
        var r = g.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = lawn; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (!lawn) BraxBuildQuality.Warn("DO POPRAWKI Z_OSIEDLA trawnik zastępczy bez materiału trawy miasta (grass.mat): " + nazwa);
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

// OSIEDLE PÓŁNOC: the estate's houses in Miasto Mistrzów (owner 7.12.2026 17:56-18:05: "te wszystkie domki ... masz z osiedla
// przenieść ... te domki z płotami, ze wszystkim", "to będzie online ... musi być więcej domków", "z tyłu gdzieś domki, albo
// gdzieś tam na tych wzgórzach ... żeby gdzieś na środku domki nie były", "trzeba poprowadzić drogi też do nich", "zrób
// dojazd i teren zrób ... tylko perfekcyjnie zrób drogi", the map plan_przenosin.png: "No, pasuje").
// North of road Z935, east of the villa's hill: 13 villas on estate B's own street (BraxClaudeOsiedle.OsiedleDomowDlaMiasta),
// turned to face the city. The way in: a street mouth in the north kerb of Z935 at x 980 (the city's kerb open, R 3 m arcs,
// the estate's 7 m carriageway between the mouth's edging stones), then the estate's own street with kerbs, green strips
// and sidewalks north across the city's lawn to the region's edge (z 1000) and on through the gate. Beyond the region's
// edge the estate lies on its own lawn; the far land (BraxChampionsHorizon) is pressed under it 45 m past its fences and
// rises round it as a bank. Every house is an area of its own (read on approach), the street, fences and lawn another.
public static class BraxChampionsOsiedlePolnoc
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/OsiedlePolnoc";
    // plan units (layout.OSIEDLE_POLNOC_*): the street's axis on Z935, the road's north kerb, the sidewalk's far edge, the region's edge
    public const float DojazdX = 980f, KrawedzZ935 = 945f, ChodnikZ = 952f, RegionZ = 1000f;
    public const float ChodnikMiasta = .16f;                                             // layout.PAVING_Y
    public const float ObrzezeWjazdu = .25f;                                             // BraxChampionsDriveMouth.Edging (plan units)
    // metres: the estate's lawn past its fences (buried under the far land's bank), and how far the far land is pressed
    public const float PolTerenu = 174f, ZapasTerenu = 60f, DociskZapas = 45f;
    public const int Domow = 13;
    public const string Nazwa = "MIASTO MISTRZÓW | OSIEDLE PÓŁNOC", NazwaDomu = "MIASTO MISTRZÓW | DOM PÓŁNOC ", NazwaWjazdu = "MIASTO MISTRZÓW | WJAZD NA OSIEDLE PÓŁNOC";
    public static int Zbudowane;
    /// <summary>Zbuduj added its press to BraxChampionsHorizon.Docisk (a function, not saved with the scene - the build's part 2
    /// adds it again in its own process, BraxChampionsBuild.DociskZCzesci1)</summary>
    public static bool DociskUstawiony;

    /// <summary>half the street mouth in plan units: the estate's 7 m carriageway lies between the mouth's edging stones</summary>
    public static float PolWjazdu => BraxClaudeOsiedle.OsiedleJezdnia / K + ObrzezeWjazdu;
    /// <summary>the estate turned half a turn: world = this - estate (x, z); the street's axis on x 980, the line where the
    /// city's lawn ends on the region's edge; the estate's sidewalks (0.14) on the city's sidewalk level</summary>
    public static Vector3 Przesuniecie => new Vector3(DojazdX * K + BraxClaudeOsiedle.OsiedleAxisX, ChodnikMiasta * K - BraxClaudeOsiedle.ChodnikPrzystanku, RegionZ * K + BraxClaudeOsiedle.LaczeOsiedla);
    /// <summary>the estate's z where its street reaches the far edge of the city's sidewalk</summary>
    public static float BramaOsiedla => Przesuniecie.z - ChodnikZ * K;
    /// <summary>the estate's asphalt in the world</summary>
    public static float AsfaltY => Przesuniecie.y + BraxClaudeOsiedle.OsiedleAsfalt;

    /// <summary>The far land's press (plan units, as BraxChampionsHorizon asks): under the estate and DociskZapas past its
    /// fences the coarse land lies 1 m under the estate's lawn - its coarse triangles (up to ~33 m) never rise through the
    /// lawn inside the fences.</summary>
    public static float Docisk(float x, float z)
    {
        var p = Przesuniecie; float wx = x * K, wz = z * K;
        if (Mathf.Abs(wx - p.x) >= BraxClaudeOsiedle.OsiedlePolX + DociskZapas) return float.PositiveInfinity;
        if (wz <= RegionZ * K - DociskZapas || wz >= p.z - BraxClaudeOsiedle.OsiedleSouthZ + DociskZapas) return float.PositiveInfinity;
        // Trójkąty dalekiego lądu pod tylnym rzędem muszą zmieścić się pod dnem basenów.
        if (wz > RegionZ * K + 15f) return (p.y + BraxClaudeOsiedle.DnoOsiedla - .4f) / K;
        return (p.y - .02f - 1f) / K;
    }

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane = 0; DociskUstawiony = false;
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        float polUlicy = BraxClaudeOsiedle.OsiedlePolUlicy / K;
        // the street mouth in Z935's north kerb: the city's own asphalt, paving and kerb; it stays in the main scene
        var wjazd = new GameObject(NazwaWjazdu + " | ulica Z935, x 980 (owner 7.12)").transform; wjazd.SetParent(parent, false);
        var asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("osiedle_wjazd_asfalt", "clean_asphalt", 2.1f, Color.white);
        var chodnik = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!chodnik) chodnik = BraxChampionsFoundation.SourceMaterial("osiedle_wjazd_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        var kraweznik = BraxChampionsPromenadeFurniture.Kerb;
        if (!kraweznik) kraweznik = BraxChampionsFoundation.SourceMaterial("osiedle_wjazd_granit", "granite_tile_03", 1.6f, new Color(.80f, .82f, .86f));
        BraxChampionsDriveMouth.Build(wjazd, new BraxChampionsDriveMouth.Spec
        {
            id = "OSIEDLE PÓŁNOC street mouth (Z935 north sidewalk)", alongX = true, edge = KrawedzZ935, dir = 1f,
            u0 = DojazdX - PolWjazdu, u1 = DojazdX + PolWjazdu, R = 3f, depth = ChodnikZ - KrawedzZ935, topEnd = AsfaltY / K, unit = K, assetDir = Folder
        }, asfalt, chodnik, kraweznik);

        string brak = null;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla) brak = "brak źródeł osiedla (unity-tools/claude/fetch_osiedle.py nie pobrał tekstur i modeli)";
        else
            try { return Osiedle(parent); }
            catch (Exception ex) { brak = ex.GetType().Name + ": " + ex.Message; }
        // the street's strip is cut out of the city's lawn: without the estate the lawn is closed again
        BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_POLNOC " + brak + " - domków nie ma, za wjazdem z Z935 sam trawnik miasta");
        return BraxChampionsParkCentralny.TrawnikMiasta(parent, Nazwa + " | sam trawnik (osiedla nie zbudowano)", "osiedle_polnoc_trawnik_zastepczy",
            DojazdX - polUlicy, ChodnikZ, 2f * polUlicy, RegionZ - ChodnikZ);
    }

    public static int Telewizory;
    public const float TelewizorCale = 55f;                 // 1.58 m of the world wide: the estate's own screen was 1.58 m
    public const string EkranOsiedla = "Osiedle: telewizor ekran", RamkaOsiedla = "Osiedle: telewizor ramka";

    /// <summary>The estate's villa hangs a TV made of two boxes (a frame, a dark screen) on its living room's accent wall. Here
    /// those two are taken out of the house and the city's own BRAXHORN TV (BraxKatalog.Tv: the picture, WŁĄCZ / WYŁĄCZ, the
    /// owner's films) hangs in the same place, at the same height, facing the same way. False: the house had no such TV.</summary>
    public static bool TelewizorMiasta(Transform dom, int nr)
    {
        MeshRenderer ekran = null, ramka = null;
        foreach (var r in dom.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!r.sharedMaterial) continue;
            if (r.sharedMaterial.name == EkranOsiedla) ekran = r; else if (r.sharedMaterial.name == RamkaOsiedla) ramka = r;
        }
        if (!ekran || !ramka) return false;
        Bounds e = ekran.bounds, f = ramka.bounds;
        // the wall's normal: the thin axis of the frame; the screen lies on the room's side of the frame
        bool wzdluzX = f.size.x < f.size.z;
        float znak = Mathf.Sign(wzdluzX ? e.center.x - f.center.x : e.center.z - f.center.z);
        var przod = (wzdluzX ? Vector3.right : Vector3.forward) * znak;
        // the estate's frame hangs 5 cm off the wall
        var sciana = new Vector3(f.center.x, e.center.y, f.center.z) - przod * ((wzdluzX ? f.extents.x : f.extents.z) + .05f);
        UnityEngine.Object.DestroyImmediate(ekran.gameObject); UnityEngine.Object.DestroyImmediate(ramka.gameObject);
        var kol = dom.Find("kolizje");
        var m = new BraxChampionsMeshBatch();
        var c = new BraxKatalog.Ctx { m = m, root = dom, cols = kol ? kol : dom, unit = K, water = null, inst = dom };
        BraxKatalog.Tv(c, dom.InverseTransformPoint(sciana) / K, dom.InverseTransformDirection(przod), TelewizorCale, nr % 4, false, dom.name.Split('|')[0].Trim() + " salon TV");
        m.Build(dom, "telewizor BRAXHORN w salonie (katalog miasta)", Folder, false, K);
        return true;
    }

    static Transform Osiedle(Transform parent)
    {
        var d = Przesuniecie; var domy = new List<Transform>();
        var g = BraxClaudeOsiedle.OsiedleDomowDlaMiasta(Nazwa + " (domki z osiedla, owner 7.12) | ulica, płoty, teren", d, BramaOsiedla, PolTerenu, ZapasTerenu,
            BraxClaudeOsiedle.ChodnikPrzystanku, domy);
        if (parent) g.SetParent(parent, true);
        // owner 7.12 22:36: his conifers on the estate's lawn behind its fences (BraxChampionsDrzewaWlasciciela)
        BraxChampionsDrzewaWlasciciela.LasOsiedla(g, d, 180f, PolTerenu, ZapasTerenu, 20261207, Nazwa);
        // every house a root of its own: an area of its own in the split (BraxChampionsPodzial)
        for (int i = 0; i < domy.Count; i++)
        {
            if (!domy[i]) continue;
            domy[i].SetParent(parent, true);
            domy[i].name = NazwaDomu + (i + 1).ToString("00") + " | willa z osiedla, wykończona w środku";
        }
        domy.RemoveAll(t => !t);
        Zbudowane = domy.Count;
        // the city's own TVs in the houses (owner 7.12 18:05: "telewizory nasze dać, musisz tam to wyjebać")
        Telewizory = 0;
        foreach (var dom in domy)
            try { if (TelewizorMiasta(dom, Telewizory)) Telewizory++; }
            catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_POLNOC telewizor w " + dom.name + ": " + ex.Message); }
        if (Telewizory != domy.Count) BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_POLNOC telewizory miasta w " + Telewizory + " z " + domy.Count + " domów (w pozostałych stoi telewizor z osiedla)");
        // 8.12 (owner 20:26 "wszystkie domy mają być funkcjonalne i urzytkowe", 20:36 "Prawdziwe tekstury miało być"): seats on
        // every sofa and chair, the bed to lie on, the flat colours in real Poly Haven textures (BraxChampionsDomyUzytkowe)
        BraxChampionsDomyUzytkowe.Uzbroj(domy, "OSIEDLE_POLNOC");
        // owner 8.12 22:07 ("działające latarnie"): the estate street's lamps light at night (BraxChampionsLatarnieBudowa)
        BraxChampionsFoundation.Optional("OSIEDLE_POLNOC: latarnie świecą nocą", () => { BraxChampionsLatarnieBudowa.ZOsiedla(g, "OSIEDLE_POLNOC"); });
        // the far land goes under the estate (with the villas' and the quad track's press)
        var poprzedni = BraxChampionsHorizon.Docisk;
        BraxChampionsHorizon.Docisk = (x, z) => Mathf.Min(poprzedni != null ? poprzedni(x, z) : float.PositiveInfinity, Docisk(x, z));
        DociskUstawiony = true;
        foreach (var u in BraxClaudeOsiedle.UwagiCzesci)
            if (u.StartsWith("BŁĄD") || u.StartsWith("brak") || u.Contains("bez kęp") || u.Contains("nie zaimportował"))
                BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_POLNOC " + u);
        if (domy.Count != Domow) BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_POLNOC domów " + domy.Count + " zamiast " + Domow);
        float pol = BraxClaudeOsiedle.OsiedlePolX;
        Debug.Log("MISTRZOWIE_OSIEDLE_POLNOC houses=" + domy.Count + " cityTVs=" + Telewizory + " fences world x " + (d.x - pol).ToString("F1") + ".." + (d.x + pol).ToString("F1")
                  + " z " + (d.z - BraxClaudeOsiedle.OsiedleParkZ0).ToString("F1") + ".." + (d.z - BraxClaudeOsiedle.OsiedleSouthZ).ToString("F1")
                  + " street axis x " + (DojazdX * K).ToString("F1") + " from the sidewalk z " + (ChodnikZ * K).ToString("F1") + " asphalt y " + AsfaltY.ToString("F3")
                  + " lawn y " + (d.y - .02f).ToString("F3") + " far_land_pressed=true (" + DociskZapas + " m past the fences)");
        return g;
    }
}

// OSIEDLE NAD MORZEM: 13 more of the estate's houses east of the city, along the coast north of the seafront villa (owner
// 7.12.2026 18:03: "I domki zrób tam, gdzie masz domki. To zrób wzdłuż jeszcze te domki, wzdłuż tej willi nad morzem, co
// jest. Wzdłuż. W tą stronę poleć z tymi domkami ... Tam trochę zrób i trochę tutaj zrób, porób drogi. Kurwa, tylko
// perfekcyjnie zrób drogi"; 18:05 "żeby było tak z tych dołków trochę więcej"; the map plan_wszystko.png).
// The same estate as OSIEDLE PÓŁNOC (BraxClaudeOsiedle.OsiedleDomowDlaMiasta), turned three quarters of a turn: its gate
// faces west, to the city; its houses are numbered 14..26 (other colours and accent walls than the north estate's). East
// of the region's edge (x 1200), its fences plan x 1201..1268, z 140..316 - 73 plan units north of the seafront villa's
// land. The way in: a street mouth in the east kerb of road X1130 at z 212.5 (10 plan units north of bus stop U07's bay),
// then the estate's street east across the city's lawn to the region's edge and through the gate.
// The lawn's soil rings under the trees are not drawn here (their mask cannot follow a quarter turn).
public static class BraxChampionsOsiedleMorze
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/OsiedleMorze";
    // plan units (layout.OSIEDLE_MORZE_*): the street's axis on X1130, the road's east kerb, the sidewalk's far edge, the region's edge
    public const float DojazdZ = 212.5f, KrawedzX1130 = 1140f, ChodnikX = 1147f, RegionX = 1200f;
    public const float ChodnikMiasta = .16f, ObrzezeWjazdu = .25f;
    public const float Obrot = 270f;                                                     // the estate's north (its gate) to the world's west
    // metres: the lawn past the side fences and past the far fence; how far the far land is pressed at the sides / beyond the far fence
    public const float PolTerenu = 159f, ZapasTerenu = 60f, DociskBok = 30f, DociskZapas = 45f;
    public const int Domow = 13, PierwszyDom = 13;
    public const string Nazwa = "MIASTO MISTRZÓW | OSIEDLE NAD MORZEM", NazwaDomu = "MIASTO MISTRZÓW | DOM MORZE ", NazwaWjazdu = "MIASTO MISTRZÓW | WJAZD NA OSIEDLE NAD MORZEM";
    public static int Zbudowane, Telewizory;
    public static bool DociskUstawiony;

    public static float PolWjazdu => BraxClaudeOsiedle.OsiedleJezdnia / K + ObrzezeWjazdu;
    /// <summary>world x = this.x - estate z; world z = this.z + estate x (the turn of 270 degrees): the line where the city's
    /// lawn ends on the region's edge, the street's axis on z 212.5</summary>
    public static Vector3 Przesuniecie => new Vector3(RegionX * K + BraxClaudeOsiedle.LaczeOsiedla, ChodnikMiasta * K - BraxClaudeOsiedle.ChodnikPrzystanku, DojazdZ * K - BraxClaudeOsiedle.OsiedleAxisX);
    /// <summary>the estate's z where its street reaches the far edge of the city's sidewalk</summary>
    public static float BramaOsiedla => Przesuniecie.x - ChodnikX * K;
    public static float AsfaltY => Przesuniecie.y + BraxClaudeOsiedle.OsiedleAsfalt;

    /// <summary>The far land's press (plan units): 1 m under the estate's lawn, DociskBok past its side fences and DociskZapas
    /// past its far fence.</summary>
    public static float Docisk(float x, float z)
    {
        var p = Przesuniecie; float wx = x * K, wz = z * K;
        if (Mathf.Abs(wz - p.z) >= BraxClaudeOsiedle.OsiedlePolX + DociskBok) return float.PositiveInfinity;
        if (wx <= RegionX * K - DociskZapas || wx >= p.x - BraxClaudeOsiedle.OsiedleSouthZ + DociskZapas) return float.PositiveInfinity;
        if (wx > RegionX * K + 15f) return (p.y + BraxClaudeOsiedle.DnoOsiedla - .4f) / K;
        return (p.y - .02f - 1f) / K;
    }

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane = Telewizory = 0; DociskUstawiony = false;
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        float polUlicy = BraxClaudeOsiedle.OsiedlePolUlicy / K;
        var wjazd = new GameObject(NazwaWjazdu + " | ulica X1130, z 212.5 (owner 7.12)").transform; wjazd.SetParent(parent, false);
        var asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("osiedle_wjazd_asfalt", "clean_asphalt", 2.1f, Color.white);
        var chodnik = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!chodnik) chodnik = BraxChampionsFoundation.SourceMaterial("osiedle_wjazd_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        var kraweznik = BraxChampionsPromenadeFurniture.Kerb;
        if (!kraweznik) kraweznik = BraxChampionsFoundation.SourceMaterial("osiedle_wjazd_granit", "granite_tile_03", 1.6f, new Color(.80f, .82f, .86f));
        BraxChampionsDriveMouth.Build(wjazd, new BraxChampionsDriveMouth.Spec
        {
            id = "OSIEDLE NAD MORZEM street mouth (X1130 east sidewalk)", alongX = false, edge = KrawedzX1130, dir = 1f,
            u0 = DojazdZ - PolWjazdu, u1 = DojazdZ + PolWjazdu, R = 3f, depth = ChodnikX - KrawedzX1130, topEnd = AsfaltY / K, unit = K, assetDir = Folder
        }, asfalt, chodnik, kraweznik);

        string brak = null;
        if (!BraxClaudeOsiedle.ZrodlaOsiedla) brak = "brak źródeł osiedla (unity-tools/claude/fetch_osiedle.py nie pobrał tekstur i modeli)";
        else
            try { return Osiedle(parent); }
            catch (Exception ex) { brak = ex.GetType().Name + ": " + ex.Message; }
        BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_MORZE " + brak + " - domków nie ma, za wjazdem z X1130 sam trawnik miasta");
        return BraxChampionsParkCentralny.TrawnikMiasta(parent, Nazwa + " | sam trawnik (osiedla nie zbudowano)", "osiedle_morze_trawnik_zastepczy",
            ChodnikX, DojazdZ - polUlicy, RegionX - ChodnikX, 2f * polUlicy);
    }

    static Transform Osiedle(Transform parent)
    {
        var d = Przesuniecie; var domy = new List<Transform>();
        var g = BraxClaudeOsiedle.OsiedleDomowDlaMiasta(Nazwa + " (domki z osiedla, owner 7.12) | ulica, płoty, teren", d, BramaOsiedla, PolTerenu, ZapasTerenu,
            BraxClaudeOsiedle.ChodnikPrzystanku, domy, Obrot, PierwszyDom);
        if (parent) g.SetParent(parent, true);
        // owner 7.12 22:36: his conifers on the estate's lawn behind its fences (BraxChampionsDrzewaWlasciciela)
        BraxChampionsDrzewaWlasciciela.LasOsiedla(g, d, Obrot, PolTerenu, ZapasTerenu, 20261208, Nazwa);
        for (int i = 0; i < domy.Count; i++)
        {
            if (!domy[i]) continue;
            domy[i].SetParent(parent, true);
            domy[i].name = NazwaDomu + (i + 1).ToString("00") + " | willa z osiedla, wykończona w środku";
        }
        domy.RemoveAll(t => !t);
        Zbudowane = domy.Count;
        foreach (var dom in domy)
            try { if (BraxChampionsOsiedlePolnoc.TelewizorMiasta(dom, PierwszyDom + Telewizory)) Telewizory++; }
            catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_MORZE telewizor w " + dom.name + ": " + ex.Message); }
        if (Telewizory != domy.Count) BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_MORZE telewizory miasta w " + Telewizory + " z " + domy.Count + " domów (w pozostałych stoi telewizor z osiedla)");
        // 8.12 (owner 20:26 "wszystkie domy mają być funkcjonalne i urzytkowe", 20:36 "Prawdziwe tekstury miało być"): seats on
        // every sofa and chair, the bed to lie on, the flat colours in real Poly Haven textures (BraxChampionsDomyUzytkowe)
        BraxChampionsDomyUzytkowe.Uzbroj(domy, "OSIEDLE_MORZE");
        // owner 8.12 22:07 ("działające latarnie"): the estate street's lamps light at night (BraxChampionsLatarnieBudowa)
        BraxChampionsFoundation.Optional("OSIEDLE_MORZE: latarnie świecą nocą", () => { BraxChampionsLatarnieBudowa.ZOsiedla(g, "OSIEDLE_MORZE"); });
        var poprzedni = BraxChampionsHorizon.Docisk;
        BraxChampionsHorizon.Docisk = (x, z) => Mathf.Min(poprzedni != null ? poprzedni(x, z) : float.PositiveInfinity, Docisk(x, z));
        DociskUstawiony = true;
        foreach (var u in BraxClaudeOsiedle.UwagiCzesci)
            if (u.StartsWith("BŁĄD") || u.StartsWith("brak") || u.Contains("bez kęp") || u.Contains("nie zaimportował"))
                BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_MORZE " + u);
        if (domy.Count != Domow) BraxBuildQuality.Warn("DO POPRAWKI OSIEDLE_MORZE domów " + domy.Count + " zamiast " + Domow);
        float pol = BraxClaudeOsiedle.OsiedlePolX;
        Debug.Log("MISTRZOWIE_OSIEDLE_MORZE houses=" + domy.Count + " cityTVs=" + Telewizory + " fences world x " + (d.x - BraxClaudeOsiedle.OsiedleParkZ0).ToString("F1") + ".."
                  + (d.x - BraxClaudeOsiedle.OsiedleSouthZ).ToString("F1") + " z " + (d.z - pol).ToString("F1") + ".." + (d.z + pol).ToString("F1")
                  + " street axis z " + (DojazdZ * K).ToString("F1") + " from the sidewalk x " + (ChodnikX * K).ToString("F1") + " asphalt y " + AsfaltY.ToString("F3")
                  + " far_land_pressed=true (" + DociskBok + " m at the sides, " + DociskZapas + " m past the far fence)");
        return g;
    }
}

// Kontrola po umieszczeniu i po odczycie zapisu. Liczniki generatora znikają przy wznowieniu Unity.
public static class BraxChampionsZOsiedla
{
    public static void SprawdzOsiedle(UnityEngine.SceneManagement.Scene scene)
    {
        Physics.SyncTransforms();
        var korzenie = scene.GetRootGameObjects();
        var braki = new List<string>();
        void Sprawdz(bool ok, string nazwa) { if (!ok) braki.Add(nazwa); }
        bool Widoczny(MeshRenderer r)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || !r.sharedMaterial) return false;
            var f = r.GetComponent<MeshFilter>();
            return f && f.sharedMesh && f.sharedMesh.vertexCount > 0;
        }
        bool Solidny(Collider c) => c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger
            && (!(c is MeshCollider mc) || (mc.sharedMesh && mc.sharedMesh.vertexCount > 0));

        // Nazwy trawników zastępczych też zaczynają się od nazwy działki.
        GameObject Dzialka(string prefix, Vector3 kotwica, float obrot, float wysokosc)
        {
            var trafienia = korzenie.Where(o => o.name.StartsWith(prefix, StringComparison.Ordinal)
                && o.activeInHierarchy && !o.name.Contains("sam trawnik")).ToArray();
            if (trafienia.Length != 1)
            {
                braki.Add(prefix + " — aktywnych obiektów " + trafienia.Length + "/1");
                return null;
            }
            var g = trafienia[0];
            Sprawdz(Vector3.Distance(g.transform.position, kotwica) < .05f &&
                Quaternion.Angle(g.transform.rotation, Quaternion.Euler(0f, obrot, 0f)) < .1f, prefix + " — położenie lub obrót");
            Sprawdz(g.GetComponentsInChildren<MeshRenderer>().Any(r => Widoczny(r) && r.bounds.size.y >= wysokosc), prefix + " — brak bryły");
            Sprawdz(g.GetComponentsInChildren<Collider>().Any(Solidny), prefix + " — brak kolizji");
            return g;
        }

        void Domy(string nazwa, string prefix, Vector3 gdzie, float obrot, int ile)
        {
            var teren = Dzialka(nazwa, gdzie, obrot, 1.5f);
            if (teren)
            {
                var podloze = teren.GetComponentsInChildren<BoxCollider>().Where(Solidny).ToArray();
                foreach (string co in new[] { "podłoga osiedla", "podłoga dojazdu" })
                    Sprawdz(podloze.Any(c => c.name == co), nazwa + " — " + co);
                foreach (string co in new[] { "Osiedle domów / ogrodzenie", "Osiedle domów / ulice" })
                    Sprawdz(teren.GetComponentsInChildren<MeshRenderer>().Any(r => Widoczny(r) && r.transform.parent.name == co), nazwa + " — " + co);
            }
            for (int i = 1; i <= ile; i++)
            {
                // Grupa domu zachowuje układ współrzędnych dzielnicy po odpięciu do streamingu.
                var dom = Dzialka(prefix + i.ToString("00") + " ", gdzie, obrot, 2.4f);
                if (!dom) continue;
                var pudla = dom.GetComponentsInChildren<BoxCollider>().Where(Solidny).ToArray();
                // FenceRun ma pełną kolizję 1,8 m z boku i z tyłu. Wspólna krawędź należy do sąsiada.
                Sprawdz(pudla.Count(c => Mathf.Abs(c.size.y - 1.8f) < .01f && Mathf.Max(c.size.x, c.size.z) > 20f) >= 2, dom.name + " — płot");
                Sprawdz(pudla.Any(c => c.size.y > 2.4f), dom.name + " — ściany");
                if (i >= 8) BraxClaudeOsiedle.SprawdzOgrod(dom, Sprawdz);
            }
        }
        Domy(BraxChampionsOsiedlePolnoc.Nazwa, BraxChampionsOsiedlePolnoc.NazwaDomu, BraxChampionsOsiedlePolnoc.Przesuniecie,
            180f, BraxChampionsOsiedlePolnoc.Domow);
        Domy(BraxChampionsOsiedleMorze.Nazwa, BraxChampionsOsiedleMorze.NazwaDomu, BraxChampionsOsiedleMorze.Przesuniecie,
            BraxChampionsOsiedleMorze.Obrot, BraxChampionsOsiedleMorze.Domow);

        var rodzina = Dzialka(BraxChampionsDomWawerow.Nazwa, BraxChampionsDomWawerow.Wzgorze, 0f, 2.4f);
        if (rodzina)
        {
            var dom = rodzina.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.StartsWith("dom rodziny Wawerów (", StringComparison.Ordinal));
            Sprawdz(dom && Vector3.Distance(dom.position, BraxChampionsDomWawerow.Dom) < .05f &&
                dom.GetComponentsInChildren<Collider>().Any(Solidny) && dom.GetComponentsInChildren<MeshRenderer>().Any(Widoczny), "Dom Wawerów — budynek na wzgórzu");
        }
        var park = Dzialka(BraxChampionsParkCentralny.Nazwa, BraxChampionsParkCentralny.Przesuniecie, 0f, 1.5f);
        if (park) Sprawdz(park.GetComponentsInChildren<BoxCollider>().Any(c => Solidny(c) && c.name == "podłoga parku"), "Park — grunt");
        var stacja = Dzialka(BraxChampionsStacjaPaliw.Nazwa, BraxChampionsStacjaPaliw.Przesuniecie, 180f, 2.4f);
        if (stacja) Sprawdz(stacja.GetComponentsInChildren<BraxChampionsMyjnia>().Any(m => m.portal && m.poziom && m.pion != null && m.pion.Length == 2), "Stacja — myjnia");

        var uslugi = Dzialka(BraxChampionsSzpitalPolicja.Nazwa, Vector3.zero, 0f, 2.4f);
        void Sluzba(string nazwa, Rect plac, int[] pietra)
        {
            if (!uslugi) return;
            var t = uslugi.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == "Wieżowiec " + nazwa);
            if (!t) { braki.Add(nazwa); return; }
            var wejscie = t.GetComponentInChildren<BraxDrzwiAutomatyczne>();
            Sprawdz(wejscie && wejscie.skrzydloL && wejscie.skrzydloP && Mathf.Abs(wejscie.transform.position.x - plac.center.x) < .1f
                && Mathf.Abs(wejscie.transform.position.z - plac.yMax) < .5f, nazwa + " — wejście od Z935");
            var winda = t.GetComponentInChildren<BraxWinda>();
            Sprawdz(winda && winda.kabina && winda.uzytkowe != null && pietra.All(i => i < winda.uzytkowe.Length && winda.uzytkowe[i]), nazwa + " — winda");
            foreach (int i in pietra)
            {
                var p = t.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name.StartsWith("Kondygnacja " + i + " ", StringComparison.Ordinal));
                Sprawdz(p && p.GetComponentsInChildren<MeshRenderer>().Any(Widoczny)
                    && p.GetComponentsInChildren<BoxCollider>().Any(c => c.name == "Posadzka kolizja" && Solidny(c)), nazwa + " — piętro " + i);
            }
        }
        bool uslugiR2 = uslugi && uslugi.name.Contains(" | Osiedle A,");
        if (uslugiR2)
        {
            void ZOsiedla(string id, Rect plac)
            {
                string problem = BraxChampionsSzpitalPolicja.SprawdzUsluge(uslugi.transform.Find("Osiedle A | " + id), plac, id);
                if (problem != null) braki.Add(problem);
            }
            ZOsiedla("szpital", BraxChampionsSzpitalPolicja.PlacSzpital);
            ZOsiedla("komisariat", BraxChampionsSzpitalPolicja.PlacPolicja);
        }
        else
        {
            if (uslugi) BraxBuildQuality.Warn("MISTRZOWIE_USLUGI_R1 — w scenie jest para rezerwowa z R1");
            Sluzba("SZPITAL MIEJSKI", BraxChampionsSzpitalPolicja.Szpital, new[] { 0, 1, 2, 3 });
            Sluzba("KOMISARIAT POLICJI", BraxChampionsSzpitalPolicja.Policja, new[] { 0, 1, 3 });
        }

        var arena = Dzialka(BraxChampionsHale.NazwaAreny, BraxChampionsHale.PrzesuniecieAreny, 180f, 7f);
        if (arena)
        {
            // Siedem ścian, w ósmym boku wejście.
            Sprawdz(arena.GetComponentsInChildren<BoxCollider>().Count(c => c.name == "kolizja siatki oktagonu" && Solidny(c)) == 7, "Arena 2 — siatka oktagonu");
            Sprawdz(arena.GetComponentsInChildren<MeshCollider>().Any(c => c.name == "kolizja podestu oktagonu" && Solidny(c)), "Arena 2 — podest");
        }
        void Klub(string nazwa, Vector3 gdzie, float obrot)
        {
            var g = Dzialka(nazwa, gdzie, obrot, 7f);
            if (!g) return;
            // Pięć odcinków po cztery liny, z przerwą na schodki. Każdy odcinek ma też własną kolizję.
            Sprawdz(g.GetComponentsInChildren<BraxLina>().Count(l => l.wysokosci != null && l.wysokosci.Length == 4) == 5
                && g.GetComponentsInChildren<BoxCollider>().Count(c => c.name.StartsWith("kolizja lin ", StringComparison.Ordinal) && Solidny(c)) == 5, nazwa + " — liny ringu");
            Sprawdz(g.GetComponentsInChildren<BraxWorek>().Count(w => w.GetComponentsInChildren<CapsuleCollider>().Any(Solidny)) == 6, nazwa + " — worki");
        }
        Klub(BraxChampionsHale.NazwaBoks1, BraxChampionsHale.PrzesuniecieBoks1, 90f);
        Klub(BraxChampionsHale.NazwaBoks2, BraxChampionsHale.PrzesuniecieBoks2, 0f);
        if (braki.Count == 0 && uslugiR2)
            Debug.Log("MISTRZOWIE_OSIEDLE_OK " + scene.name + " domy=13+13, dom Wawerów, park, stacja, szpital i komisariat R2, Arena 2 i obie sale");
        else if (braki.Count == 0)
            Debug.Log("MISTRZOWIE_OSIEDLE_ZASTEPCZE_R1 " + scene.name + " — szpital i komisariat z R1");
        else BraxBuildQuality.Issue(new InvalidOperationException("DO POPRAWKI MISTRZOWIE_OSIEDLE " + scene.name + " | " + string.Join(" | ", braki)));
    }
}

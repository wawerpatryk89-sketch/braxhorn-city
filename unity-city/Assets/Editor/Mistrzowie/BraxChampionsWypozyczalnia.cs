using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>THE MARINA'S RENTAL OF JET SKIS AND BOATS (owner 9.12.2026 14:42 "Wypożyczalnie skuterów wodnych i łodzi masz zrobić";
/// 15:4x where: "Oba w marinie" - by the port's pontoons). A floating rental office the way marinas have them: its own pontoon
/// at the jet skis' pontoon's east end (the same low deck, one walk from the skis' ramp), between the ten jet skis and the ten
/// Rivas, and on it a timber hut against the quay wall:
///  - 8 x 4.2 m, 2.9 m to its flat roof (0.6 m over the front), weathered grey timber boards (Poly Haven Wood Planks Grey) on
///    white-painted corner posts and frames, a graphite plinth;
///  - its service window to the water and the pontoon: 3.2 m wide, a teak counter, a navy canvas awning over it; the door at
///    its east end;
///  - over the window the name in the region's 3D letters (WYPOŻYCZALNIA SKUTERÓW I ŁODZI, white on graphite);
///  - life jackets on hooks along its west wall (Poly Haven Life Jacket, real size), a lamp over the window at night;
///  - the pontoon: brown deck boards (the beach's boardwalk), a black rubbing strip round it, grey floats under it; walkable.
/// Plan units (nominal metres); the pontoon at the jet skis' deck height (BraxChampionsHarbour.SkiPontoonY).</summary>
public static class BraxChampionsWypozyczalnia
{
    static float K => BraxClaudeOsiedle.K;
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Meshes/Harbour";
    public const float PX0 = 918.05f, PX1 = 936f, PZ0 = -158.5f, PZ1 = -150.25f;       // its pontoon (the skis' ends at x 918)
    public const float HX0 = 921.5f, HX1 = 929.5f, HZ0 = -154.6f, HZ1 = -150.45f;      // the hut (its back to the quay wall)
    public const float Sciana = 2.9f, Okno0 = 1.0f, Okno1 = 2.2f, OknoW = 3.2f, Drzwi = .95f;
    public const string Napis = "WYPOŻYCZALNIA SKUTERÓW I ŁODZI";
    public static int Kamizelek;

    public static void Zbuduj(Transform rodzic)
    {
        Kamizelek = 0;
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        var root = new GameObject("MARINA | wypożyczalnia skuterów wodnych i łodzi (pływający domek)").transform; root.SetParent(rodzic, false);
        var kol = new GameObject("kolizje").transform; kol.SetParent(root, false);
        var deski = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_poklad", "brown_planks_09", 1.0f, new Color(.94f, 1.08f, 1.18f));
        var szalowanie = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_deski", "wood_planks_grey", 1.6f, new Color(1.08f, 1.08f, 1.06f));
        var teak = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_lada", "teak_veneer", 1.0f, new Color(.95f, .95f, .95f));
        var biel = BraxChampionsHarbour.Surface("marina_wypozyczalnia_biel", new Color(.9f, .9f, .88f), .45f, 0f);
        var granat = BraxChampionsHarbour.Surface("marina_wypozyczalnia_markiza", new Color(.1f, .17f, .34f), .85f, 0f);
        var plywak = BraxChampionsHarbour.Surface("marina_wypozyczalnia_plywaki", new Color(.15f, .155f, .16f), .7f, 0f);   // grey-black plastic floats
        var graf = BraxChampionsHarbour.Graphite; var stal = BraxChampionsHarbour.Steel; var guma = BraxChampionsHarbour.Rubber;
        var m = new BraxChampionsMeshBatch();
        float y = BraxChampionsHarbour.SkiPontoonY;

        // the pontoon: deck, rubbing strip, floats; walkable
        m.BoxMinMax(deski, PX0, PX1, y - .12f, y, PZ0, PZ1);
        m.BoxMinMax(guma, PX0, PX1, y - .2f, y - .02f, PZ0 - .07f, PZ0);
        m.BoxMinMax(guma, PX1, PX1 + .07f, y - .2f, y - .02f, PZ0 - .07f, PZ1);
        for (float fx = PX0 + 1.2f; fx < PX1 - .8f; fx += 2.4f)
            foreach (float fz in new[] { PZ0 + 1.2f, (PZ0 + PZ1) * .5f, PZ1 - 1.2f })
                m.BoxMinMax(plywak, fx - .9f, fx + .9f, y - .62f, y - .12f, fz - .9f, fz + .9f);
        BraxChampionsMeshBatch.Collider(kol, "pomost wypożyczalni", new Vector3((PX0 + PX1) * .5f, y - .1f, (PZ0 + PZ1) * .5f), new Vector3(PX1 - PX0, .2f, PZ1 - PZ0));
        // cleats on its open edges
        foreach (float cx in new[] { PX0 + 4f, PX1 - 1f }) m.Box(stal, new Vector3(cx, y + .05f, PZ0 + .25f), new Vector3(.32f, .06f, .08f));

        // THE HUT: plinth, corner posts and frames white, the boards grey; its front (-z) has the window, the east end the door
        float yb = y, ys = y + Sciana, xc = (HX0 + HX1) * .5f;
        m.BoxMinMax(graf, HX0, HX1, yb, yb + .25f, HZ0, HZ1);
        // the walls' boards: back and west whole, the front round the window, the east round the door
        m.BoxMinMax(szalowanie, HX0, HX1, yb + .25f, ys, HZ1 - .1f, HZ1);                                    // back (to the quay wall)
        m.BoxMinMax(szalowanie, HX0, HX0 + .1f, yb + .25f, ys, HZ0, HZ1);                                    // west
        float w0 = xc - OknoW * .5f - .6f, w1 = w0 + OknoW;                                                 // the window, west of the middle
        m.BoxMinMax(szalowanie, HX0, w0, yb + .25f, ys, HZ0, HZ0 + .1f);
        m.BoxMinMax(szalowanie, w1, HX1, yb + .25f, ys, HZ0, HZ0 + .1f);
        m.BoxMinMax(szalowanie, w0, w1, yb + .25f, yb + Okno0, HZ0, HZ0 + .1f);
        m.BoxMinMax(szalowanie, w0, w1, yb + Okno1, ys, HZ0, HZ0 + .1f);
        float d0 = HZ0 + .7f, d1 = d0 + Drzwi;                                                              // the door in the east end
        m.BoxMinMax(szalowanie, HX1 - .1f, HX1, yb + .25f, ys, HZ0, d0);
        m.BoxMinMax(szalowanie, HX1 - .1f, HX1, yb + .25f, ys, d1, HZ1);
        m.BoxMinMax(szalowanie, HX1 - .1f, HX1, yb + 2.15f, ys, d0, d1);
        m.BoxMinMax(teak, HX1 - .06f, HX1 - .02f, yb + .02f, yb + 2.15f, d0 + .03f, d1 - .03f);           // the door leaf
        m.Box(stal, new Vector3(HX1 + .01f, yb + 1.05f, d1 - .15f), new Vector3(.03f, .3f, .03f));        // its handle
        // white corner posts and the window's frame, the fascia under the roof
        foreach (var (cx, cz) in new[] { (HX0, HZ0), (HX1, HZ0), (HX0, HZ1), (HX1, HZ1) })
            m.BoxMinMax(biel, cx - .07f, cx + .07f, yb, ys + .02f, cz - .07f, cz + .07f);
        m.BoxMinMax(biel, w0 - .06f, w1 + .06f, yb + Okno1, yb + Okno1 + .08f, HZ0 - .03f, HZ0 + .11f);
        m.BoxMinMax(biel, w0 - .06f, w0, yb + Okno0, yb + Okno1, HZ0 - .03f, HZ0 + .11f);
        m.BoxMinMax(biel, w1, w1 + .06f, yb + Okno0, yb + Okno1, HZ0 - .03f, HZ0 + .11f);
        m.BoxMinMax(biel, HX1 - .02f, HX1 + .03f, yb + .25f, yb + 2.2f, d0 - .06f, d0);
        m.BoxMinMax(biel, HX1 - .02f, HX1 + .03f, yb + .25f, yb + 2.2f, d1, d1 + .06f);
        m.BoxMinMax(biel, HX1 - .02f, HX1 + .03f, yb + 2.15f, yb + 2.21f, d0 - .06f, d1 + .06f);
        // the counter at the window (teak, inside and a shelf out), the floor inside, the ceiling
        m.BoxMinMax(teak, w0, w1, yb + Okno0 - .04f, yb + Okno0, HZ0 - .32f, HZ0 + .55f);
        m.BoxMinMax(deski, HX0 + .1f, HX1 - .1f, yb + .25f, yb + .27f, HZ0 + .1f, HZ1 - .1f);
        m.BoxMinMax(biel, HX0 + .1f, HX1 - .1f, ys - .04f, ys, HZ0 + .1f, HZ1 - .1f);
        // its inside lined white (what one sees through the window), a shelf of keys and a desk under the window
        m.BoxMinMax(biel, HX0 + .1f, HX1 - .1f, yb + .27f, ys - .04f, HZ1 - .14f, HZ1 - .1f);
        m.BoxMinMax(biel, HX0 + .1f, HX0 + .14f, yb + .27f, ys - .04f, HZ0 + .1f, HZ1 - .1f);
        m.BoxMinMax(biel, HX1 - .14f, HX1 - .1f, yb + .27f, ys - .04f, HZ0 + .1f, d0);
        m.BoxMinMax(biel, HX1 - .14f, HX1 - .1f, yb + .27f, ys - .04f, d1, HZ1 - .1f);
        m.BoxMinMax(biel, HX0 + .1f, HX1 - .1f, yb + .27f, yb + Okno0, HZ0 + .1f, HZ0 + .14f);
        m.BoxMinMax(teak, w0, w1, yb + .74f, yb + .78f, HZ0 + .14f, HZ0 + .75f);                           // the desk inside
        m.BoxMinMax(teak, w0 + .2f, w1 - .2f, yb + 1.55f, yb + 1.58f, HZ1 - .45f, HZ1 - .14f);             // the shelf on the back wall
        // the roof: a flat slab 0.6 m over the front, white fascia, graphite top
        m.BoxMinMax(graf, HX0 - .25f, HX1 + .25f, ys + .14f, ys + .2f, HZ0 - .6f, HZ1 + .02f);
        m.BoxMinMax(biel, HX0 - .25f, HX1 + .25f, ys, ys + .14f, HZ0 - .6f, HZ0 - .55f);
        m.BoxMinMax(biel, HX0 - .25f, HX0 - .2f, ys, ys + .14f, HZ0 - .6f, HZ1);
        m.BoxMinMax(biel, HX1 + .2f, HX1 + .25f, ys, ys + .14f, HZ0 - .6f, HZ1);
        m.BoxMinMax(szalowanie, HX0 - .2f, HX1 + .2f, ys - .01f, ys, HZ0 - .55f, HZ0);                  // its soffit over the window
        // the awning over the window: navy canvas on two steel arms, sloping out
        var a0 = new Vector3(w0 - .1f, yb + Okno1 + .12f, HZ0 - .02f); var a1 = new Vector3(w1 + .1f, yb + Okno1 + .12f, HZ0 - .02f);
        var b0 = new Vector3(w0 - .1f, yb + Okno1 - .28f, HZ0 - 1.05f); var b1 = new Vector3(w1 + .1f, yb + Okno1 - .28f, HZ0 - 1.05f);
        m.Quad(granat, b0, a0, a1, b1); m.Quad(granat, b1, a1, a0, b0);
        m.Quad(granat, b0, b1, b1 - Vector3.up * .18f, b0 - Vector3.up * .18f); m.Quad(granat, b0 - Vector3.up * .18f, b1 - Vector3.up * .18f, b1, b0);
        m.Tube(stal, a0 + Vector3.up * -.02f, b0, .015f, 6); m.Tube(stal, a1 + Vector3.up * -.02f, b1, .015f, 6);
        // its name over the window: a graphite band, white 3D letters
        float zn = HZ0 - .62f;
        m.BoxMinMax(graf, HX0 - .2f, HX1 + .2f, ys + .2f, ys + .62f, zn, zn + .06f);
        var bialeLitery = BraxChampionsHarbour.Surface("marina_wypozyczalnia_litery", new Color(.94f, .94f, .92f), .35f, 0f);
        BraxChampionsLetters3D.Text(m, bialeLitery, graf, Napis, new Vector3(xc, ys + .3f, zn - .005f), 180f, .2f, .02f, .1f, HX1 - HX0 + .1f);
        // the hooks' rail for the jackets on the west wall
        m.BoxMinMax(stal, HX0 - .06f, HX0, yb + 1.78f, yb + 1.82f, HZ0 + .3f, HZ1 - .3f);
        BraxChampionsMeshBatch.Collider(kol, "domek wypożyczalni", new Vector3(xc, yb + Sciana * .5f, (HZ0 + HZ1) * .5f), new Vector3(HX1 - HX0, Sciana, HZ1 - HZ0));
        m.Build(root, "wypożyczalnia: pomost i domek", Folder, true);

        // the life jackets on the west wall's hooks (Poly Haven, real size)
        for (int k = 0; k < 5; k++)
        {
            float z = HZ0 + .65f + k * .72f;
            Kamizelka(root, new Vector3(HX0 - .14f, yb + .95f, z), -90f, k);
        }
        // a lamp over the window, on at night (as the city's lamps)
        BraxChampionsLatarnieBudowa.Materialy();
        var sw = BraxChampionsLatarnieBudowa.Swiatlo(root, new Vector3(xc - .6f, ys - .2f, HZ0 - .9f), 9f, 1.4f, "wypożyczalnia: lampa nad okienkiem");
        var wn = BraxChampionsLatarnieBudowa.Swiatlo(root, new Vector3(xc - .6f, ys - .3f, (HZ0 + HZ1) * .5f), 5f, 1.1f, "wypożyczalnia: światło w środku");
        BraxChampionsLatarnieBudowa.Grupa(root.gameObject, new List<GameObject> { sw, wn }, false);
        Debug.Log("MISTRZOWIE_MARINA_WYPOZYCZALNIA pontoon x " + PX0 + ".." + PX1 + " z " + PZ0 + ".." + PZ1 + " hut 8x4.2 m, jackets=" + Kamizelek +
                  " (owner 9.12 \"Wypożyczalnie skuterów wodnych i łodzi\", \"Oba w marinie\")");
    }

    static void Kamizelka(Transform g, Vector3 p, float yaw, int k)
    {
        const string path = "Assets/Source/Mistrzowie/ArenaLobby/life_jacket/life_jacket_1k.gltf";
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI MARINA_WYPOZYCZALNIA: brak modelu " + path + " (prepare_arena_lobby_models.py) - bez kamizelek"); return; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return;
        go.name = "WYPOŻYCZALNIA | kamizelka ratunkowa " + (k + 1) + " | Poly Haven life_jacket CC0, real size"; go.transform.SetParent(g, false);
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
        go.transform.localScale = Vector3.one * K;
        go.transform.localPosition = p * K;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            go.transform.position += new Vector3(p.x * K - bb.center.x, p.y * K - bb.min.y, p.z * K - bb.center.z);
        }
        Kamizelek++;
    }
}

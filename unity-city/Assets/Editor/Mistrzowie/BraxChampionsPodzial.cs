using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// THE REGION SPLIT INTO AREA SCENES (owner 12.11.2026 20:46: "masz zobaczyć, jak miasto R1 jest zrobione, i zrobić tak
// samo ... jedna ta sama gra, tylko że podzielona"). The method is the city R1's (BraxClaudeObszary.Wydziel +
// BraxClaudeZDaleka by the R1 author, read on claude/miasto-opus-20261031 @ 0e92029), written for this region's own
// loader (BraxChampionsObszary, which loads through the APK's content bundles):
//   - every big building (hotel, arena, gallery + cinema, station, entertainment centre, casino, the four apartment
//     blocks, the aquapark) and every metro station leaves the exploration scene for a scene of its own;
//   - before it leaves, a far copy is made of its big surfaces (one mesh, the same materials, vertices clustered) and
//     stays in the main scene: the building is seen from any distance, the real one replaces the copy on approach;
//   - the ground, the streets, the waterfront, the boats, the car, the walking characters and the player stay.
// What makes it safe:
//   - an area leaves only if no saved reference crosses its border (every component's references are read first);
//     an area with such a reference stays in the main scene whole and is named in the log (A1_PODZIAL_SKIPPED);
//   - after the move Unity itself is asked (DetectCrossSceneReferences); a hit moves the area back;
//   - any error in one area leaves that area in the main scene; the build goes on with the rest.
public static partial class BraxChampionsPodzial
{
    public const string Folder = "Assets/PlayableGenerated/Mistrzowie/Obszary";
    const float MinRozmiar = 2.5f;
    const int MaxTrisLodNaObiekt = 1500;

    struct Plan { public string scena, poczatek, koniec, obrys; public float wczytaj, zwolnij; public int maxTris; public bool wnetrze; public string[] zostaw, grupy; }
    static Plan Strefa(string scena, string poczatek, float wczytaj = 150f, float zwolnij = 280f, int maxTris = 60000, string koniec = null)
        => new Plan { scena = scena, poczatek = poczatek, koniec = koniec, wczytaj = wczytaj, zwolnij = zwolnij, maxTris = maxTris };
    // 6.12 (owner: "z zewnątrz widać bryły tych ciężkich a jak się wchodzi do środka to ładuje się wnętrze"; "żeby nie było tak
    // że podejdę do budynku a w środku pusto"): A BUILDING'S INTERIOR AS AN AREA OF ITS OWN, as the big games stream interiors.
    // The building (its structure, facades, glass, roof, floors, the site) stays in its area (read at 150 m, the far copy
    // before); what stands inside its envelope - the shops and their goods, the cinema, the food court, the furniture, the
    // lamps - is its own scene, read when the player is near the facades (wczytaj: inside 30 m the tinted shop windows are
    // seen through, so the interior is there before they are) and let go when he is away (zwolnij). obrys: the children of
    // the building's root whose bounds are the envelope; zostaw: the children that never leave (the building, the site).
    // The interior has its own static preview. An interior that cannot leave whole (a reference across its
    // border that cannot be closed) stays in the building as before (A1_PODZIAL_SKIPPED).
    static Plan Wnetrze(string scena, string budynek, string obrys, string[] zostaw, float wczytaj, float zwolnij)
        => new Plan { scena = scena, poczatek = budynek, obrys = obrys, zostaw = zostaw, wczytaj = wczytaj, zwolnij = zwolnij, wnetrze = true };
    // ... or the building's own interior group(s) by name (the towers' "lobby (finished)", the apartments' "interior (finished,
    // empty)": their generators build the interior apart from the exterior already)
    static Plan WnetrzeGrup(string scena, string budynek, string[] grupy, float wczytaj = 30f, float zwolnij = 70f)
        => new Plan { scena = scena, poczatek = budynek, grupy = grupy, zostaw = new string[0], wczytaj = wczytaj, zwolnij = zwolnij, wnetrze = true };
    // 6.12 (owner: "Zawsze wczytuje się ten budynek tylko do którego chcę wejść, by wszystkie środki się nie wczytywały"): ONE
    // INTERIOR AT A TIME - the streamer (BraxChampionsObszary) lets the interior the player walks away from go before the next
    // one comes; the player standing in one keeps it.
    static readonly string[] Lobby = { "lobby (finished)" }, Mieszkania = { "interior (finished, empty)" };
    static readonly Plan[] Plany =
    {
        Strefa("Mistrzowie_T03_HotelSobczak", "T03 | HOTEL SOBCZAK", 150f, 280f, 80000),
        // 6.12 the gallery's interior before the gallery (it leaves the building first; the building's far copy is then the
        // building alone): read from 30 m of its facades - not at the salon or at PULS, its neighbours
        // (APK 93, owner: "galeria handlowa z zewnątrz tragedia" - its shop windows empty from 30 m: from 60 m now, let go at 100 m)
        Wnetrze("Mistrzowie_G1_Galeria_Wnetrze", "G1 | GALERIA", "G1 building | structure", new[] { "G1 building |", "G1 site |" }, 60f, 100f),
        Strefa("Mistrzowie_G1_Galeria", "G1 | GALERIA", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_A1_Arena_Wnetrze", "A1 | BRAXHORN CHAMPION ARENA",
            new[] { "A1 LOBBY | gallery of champions:", "A1 LOBBY | entrance lounges behind", "UPPER lounge | upright black leather sofa", "UPPER lounge | oak coffee table" }, 60f, 100f),
        Strefa("Mistrzowie_A1_Arena", "A1 | BRAXHORN CHAMPION ARENA", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_D2_Dworzec_Wnetrze", "D2 | DWORZEC",
            new[] { "D2 building | interior:" }, 60f, 100f),
        Strefa("Mistrzowie_D2_Dworzec", "D2 | DWORZEC", 150f, 280f, 80000),
        // 6.12 the entertainment centre's interior (bowling, billiards, games, bar - inside its shell) and the casino's (the
        // rotunda lobby and the gaming hall, which its generators hang under the shell by name)
        Wnetrze("Mistrzowie_E1_Rozrywka_Wnetrze", "E1 | CENTRUM ROZRYWKI", "E1 shell |", new[] { "E1 site |", "E1 shell |", "E1 signs |", "E1 B1 |", "kolizje" }, 30f, 70f),
        Strefa("Mistrzowie_E1_Rozrywka", "E1 | CENTRUM ROZRYWKI"),
        WnetrzeGrup("Mistrzowie_T11_Kasyno_Wnetrze", "T11 | KASYNO WAWER", new[] { "T11 casino hall |", "T11 rotunda lobby |" }),
        Strefa("Mistrzowie_T11_Kasyno", "T11 | KASYNO WAWER"),
        WnetrzeGrup("Mistrzowie_T04_Apartamenty_Wnetrze", "T04 | APARTAMENTY", Mieszkania),
        Strefa("Mistrzowie_T04_Apartamenty", "T04 | APARTAMENTY"),
        WnetrzeGrup("Mistrzowie_T05_Apartamenty_Wnetrze", "T05 | APARTAMENTY", Mieszkania),
        Strefa("Mistrzowie_T05_Apartamenty", "T05 | APARTAMENTY"),
        WnetrzeGrup("Mistrzowie_T06_Apartamenty_Wnetrze", "T06 | APARTAMENTY", Mieszkania),
        Strefa("Mistrzowie_T06_Apartamenty", "T06 | APARTAMENTY"),
        WnetrzeGrup("Mistrzowie_T07_Apartamenty_Wnetrze", "T07 | APARTAMENTY", Mieszkania),
        Strefa("Mistrzowie_T07_Apartamenty", "T07 | APARTAMENTY"),
        Strefa("Mistrzowie_Aquapark", "AQUAPARK BRAXHORN"),
        // 5.12 (owner, APK 88: "jak dochodzę do Club Puls albo salon Braxhorn wywala mnie z gry"): the discotheque PULS
        // (1.12) and the showroom BRAXHORN AUTO PREMIUM (30.11, its exhibits up to 160 k triangles each) were never on this
        // list - both stood whole in the main scene with every interior, car, mirror and light, all the time. Now read on
        // approach like every other big building, their far copies in their place. A reference across the border or a far
        // copy that cannot be made leaves the building in the main scene as before (A1_PODZIAL_SKIPPED in the log).
        Strefa("Mistrzowie_PULS_Dyskoteka", "MIASTO MISTRZÓW | DYSKOTEKA ", 150f, 280f, 80000),
        Strefa("Mistrzowie_Salon_BraxhornAuto", "MIASTO MISTRZÓW | SALON ", 150f, 280f, 80000),
        // 7.12 (owner: the estate's park moved into the city): its 190 trees, benches and 3D grass are read on approach like a
        // building; the far copy keeps its lawn, alleys and fences in sight
        Strefa("Mistrzowie_Park_Centralny", "MIASTO MISTRZÓW | PARK CENTRALNY", 150f, 280f, 60000),
        // 7.12 (owner: the estate's houses moved into the city, "to będzie online ... musi być więcej domków"): the estate
        // north of Z935 - its street, fences and lawn one area; every villa (two finished floors, furniture, pool) its own,
        // read from 90 m (its clear glass shows the rooms), its far copy before
        // X400 i Z650 mają własne sceny. Zjazdy pozostają przy drogach miasta.
        Strefa("Mistrzowie_Komisariat_X400", BraxSluzbyMM.Policja, 175f, 310f, 60000),
        Strefa("Mistrzowie_Szpital_Z650", BraxSluzbyMM.Szpital, 175f, 310f, 60000),
        // 7.12 the estate's petrol station with its car wash (its two street mouths stay in the main scene)
        Strefa("Mistrzowie_Stacja_Paliw", "MIASTO MISTRZÓW | STACJA PALIW", 150f, 280f, 60000),
        // 7.12 the estate's fight hall as Arena 2 and its boxing hall twice (BraxChampionsHale)
        Strefa("Mistrzowie_Arena_2", "MIASTO MISTRZÓW | ARENA 2", 180f, 320f, 90000),
        Strefa("Mistrzowie_Sala_Bokserska_1", "MIASTO MISTRZÓW | SALA BOKSERSKA 1", 150f, 280f, 70000),
        Strefa("Mistrzowie_Akademia_MMA", "MIASTO MISTRZÓW | AKADEMIA MMA", 150f, 280f, 70000),
        Strefa("Mistrzowie_Apartamenty_Perla", "MIASTO MISTRZÓW | APARTAMENTY Perla", 90f, 170f, 30000),
        Strefa("Mistrzowie_Apartamenty_Onice", "MIASTO MISTRZÓW | APARTAMENTY Onice", 90f, 170f, 30000),
        Strefa("Mistrzowie_Apartamenty_Ravello", "MIASTO MISTRZÓW | APARTAMENTY Ravello", 90f, 170f, 30000),
        Strefa("Mistrzowie_Apartamenty_Sora", "MIASTO MISTRZÓW | APARTAMENTY Sora", 90f, 170f, 30000),
        Strefa("Mistrzowie_Osiedle_Polnoc", "MIASTO MISTRZÓW | OSIEDLE PÓŁNOC", 150f, 280f, 60000),
        Strefa("Mistrzowie_Dom_Polnoc_01", "MIASTO MISTRZÓW | DOM PÓŁNOC 01 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_02", "MIASTO MISTRZÓW | DOM PÓŁNOC 02 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_03", "MIASTO MISTRZÓW | DOM PÓŁNOC 03 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_04", "MIASTO MISTRZÓW | DOM PÓŁNOC 04 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_05", "MIASTO MISTRZÓW | DOM PÓŁNOC 05 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_06", "MIASTO MISTRZÓW | DOM PÓŁNOC 06 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_07", "MIASTO MISTRZÓW | DOM PÓŁNOC 07 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_08", "MIASTO MISTRZÓW | DOM PÓŁNOC 08 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_09", "MIASTO MISTRZÓW | DOM PÓŁNOC 09 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_10", "MIASTO MISTRZÓW | DOM PÓŁNOC 10 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_11", "MIASTO MISTRZÓW | DOM PÓŁNOC 11 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_12", "MIASTO MISTRZÓW | DOM PÓŁNOC 12 ", 90f, 170f, 15000),
        Strefa("Mistrzowie_Dom_Polnoc_13", "MIASTO MISTRZÓW | DOM PÓŁNOC 13 ", 90f, 170f, 15000),
        // 7.12 the Wawer family's house on its hill north of Z935: the hill, the yard and the house one area
        Strefa("Mistrzowie_Dom_Wawerow", "MIASTO MISTRZÓW | DOM RODZINY WAWERÓW", 150f, 280f, 60000),
        // Każda posesja ma własny sterownik oraz sektor. Zjazdy zostają na ulicy.
        Strefa("Mistrzowie_X1130_V01", "MIASTO MISTRZÓW | WILLA X1130 V01", 120f, 220f, 30000),
        Strefa("Mistrzowie_X1130_V02", "MIASTO MISTRZÓW | WILLA X1130 V02", 120f, 220f, 30000),
        Strefa("Mistrzowie_X1130_V03", "MIASTO MISTRZÓW | WILLA X1130 V03", 120f, 220f, 30000),
        Strefa("Mistrzowie_X1130_V04", "MIASTO MISTRZÓW | WILLA X1130 V04", 120f, 220f, 30000),
        Strefa("Mistrzowie_X1130_V05", "MIASTO MISTRZÓW | WILLA X1130 V05", 120f, 220f, 30000),
        Strefa("Mistrzowie_X1130_V06", "MIASTO MISTRZÓW | WILLA X1130 V06", 120f, 220f, 30000),
        // downtown towers (16.11): seen from the whole region - the far copy stays, the finished lobby loads on approach
        // 6.12 their finished lobbies (and the SKY KASYNO up in T09) as interiors of their own, read at their doors
        WnetrzeGrup("Mistrzowie_T08_Wiezowiec_Wnetrze", "T08 | ", Lobby),
        Strefa("Mistrzowie_T08_Wiezowiec", "T08 | ", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_T09_BraxhornTower_Wnetrze", "T09 | ", Lobby),
        Strefa("Mistrzowie_T09_BraxhornTower", "T09 | ", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_T10_Wiezowiec_Wnetrze", "T10 | ", Lobby),
        Strefa("Mistrzowie_T10_Wiezowiec", "T10 | ", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_T12_Wiezowiec_Wnetrze", "T12 | ", Lobby),
        Strefa("Mistrzowie_T12_Wiezowiec", "T12 | ", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_T13_Wiezowiec_Wnetrze", "T13 | ", Lobby),
        Strefa("Mistrzowie_T13_Wiezowiec", "T13 | ", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_T15_Wiezowiec_Wnetrze", "T15 | ", Lobby),
        Strefa("Mistrzowie_T15_Wiezowiec", "T15 | ", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_T16_Wiezowiec_Wnetrze", "T16 | ", Lobby),
        Strefa("Mistrzowie_T16_Wiezowiec", "T16 | ", 150f, 280f, 80000),
        WnetrzeGrup("Mistrzowie_T19_Wiezowiec_Wnetrze", "T19 | ", Lobby),
        Strefa("Mistrzowie_T19_Wiezowiec", "T19 | ", 150f, 280f, 80000),
        Strefa("Mistrzowie_M1_Metro", "M1 | ", 120f, 250f, 30000, "| reused city metro"),
        Strefa("Mistrzowie_M2_Metro", "M2 | ", 120f, 250f, 30000, "| reused city metro"),
        Strefa("Mistrzowie_M3_Metro", "M3 | ", 120f, 250f, 30000, "| reused city metro"),
        Strefa("Mistrzowie_M4_Metro", "M4 | ", 120f, 250f, 30000, "| reused city metro"),
        Strefa("Mistrzowie_M5_Metro", "M5 | ", 120f, 250f, 30000, "| reused city metro"),
        Strefa("Mistrzowie_M6_Metro", "M6 | ", 120f, 250f, 30000, "| reused city metro"),
    };

    // never leave the main scene (the player must not vanish with an area; these move through several areas). The BRAXHORN
    // helicopter (16.11, it flies anywhere) before the car: its camera hook is a BraxChampionsCar child that goes with it
    static readonly Type[] Zostaja =
    {
        typeof(BraxGymPlayer), typeof(BraxCityWorld), typeof(AudioListener), typeof(BraxVessel), typeof(BraxChampionsHelikopter), typeof(BraxChampionsCar), typeof(BraxPieszy),
        typeof(BraxChampionsObszary), typeof(BraxChampionsObszarZDaleka), typeof(BraxChampionsWydajnosc), typeof(BraxChampionsVisualReview)
    };

    /// <summary>the area scenes saved by the last split (empty when the region was not split)</summary>
    public static string[] Sceny() => Directory.Exists(Folder)
        ? Directory.GetFiles(Folder, "Mistrzowie_*.unity").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToArray() : new string[0];

    /// <summary>Splits the saved exploration scene. Returns the number of area scenes. Never throws for one area's sake.</summary>
    public static int Podziel(string mainPath)
    {
        var t0 = DateTime.UtcNow;
        var main = EditorSceneManager.OpenScene(mainPath, OpenSceneMode.Single);
        if (All<BraxChampionsObszary>(main).Length != 0) throw new InvalidOperationException("The exploration scene is already split.");
        BraxChampionsMeshBatch.Folder(Folder);
        Wyczysc();                                                              // no area scene of an earlier run beside this one
        // the world's door table is not used (doors work through BraxCityDoor.All); a saved door there would tie its building to the main scene
        foreach (var w in All<BraxCityWorld>(main)) if (w.doors != null && w.doors.Length != 0) { w.doors = Array.Empty<BraxCityDoor>(); EditorUtility.SetDirty(w); }
        var krawedzie = Odwolania(main);
        var holderGo = new GameObject("MIASTO MISTRZÓW | obszary (doczytywanie w tle)");
        SceneManager.MoveGameObjectToScene(holderGo, main);
        var holder = holderGo.AddComponent<BraxChampionsObszary>();
        var lista = new List<BraxChampionsObszary.Obszar>(); int pominiete = 0; long daleko = 0;
        Rozpakowane = 0;
        foreach (var plan in Plany)
        {
            try
            {
                var wezly = plan.wnetrze ? WezlyWnetrza(main, plan, krawedzie) : Wezly(main, plan);
                if (wezly.Count == 0) { Debug.Log("A1_PODZIAL " + plan.scena + ": not in this scene"); continue; }
                var wejscia = plan.wnetrze ? Wejscia(main, plan) : Array.Empty<Vector3>();
                var o = Wydziel(main, plan, wezly, krawedzie, ref daleko);
                if (o != null && plan.wnetrze)
                    o.wejscia = wejscia.Where(p => o.granice.SqrDistance(p) <= o.wczytaj * o.wczytaj).ToArray();
                if (o != null) lista.Add(o); else pominiete++;
            }
            catch (Exception e) { pominiete++; Debug.LogWarning("A1_PODZIAL_SKIPPED " + plan.scena + ": " + e); }
            if (SceneManager.GetActiveScene() != main) SceneManager.SetActiveScene(main);
        }
        holder.obszary = lista.ToArray(); EditorUtility.SetDirty(holder);
        if (EditorSceneManager.DetectCrossSceneReferences(main)) Debug.LogWarning("A1_PODZIAL main scene reports cross-scene references after the split");
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(main)) throw new IOException("The split exploration scene was not saved.");
        int zostalo = main.GetRootGameObjects().Sum(g => g.GetComponentsInChildren<Transform>(true).Length);
        Debug.Log("A1_PODZIAL areas=" + lista.Count + " skipped=" + pominiete + " mainObjects=" + zostalo + " farTriangles=" + daleko + " unpackedInstances=" + Rozpakowane +
                  " t=" + (DateTime.UtcNow - t0).TotalSeconds.ToString("F0") + " s | " + string.Join(", ", lista.Select(x => x.scena)));
        return lista.Count;
    }

    /// <summary>removes every saved area scene and far copy (the region is then whole in the exploration scene, or re-split)</summary>
    public static void Wyczysc()
    {
        if (!Directory.Exists(Folder)) return;
        foreach (var f in Directory.GetFiles(Folder).Where(f => f.EndsWith(".unity") || f.EndsWith(".asset"))) AssetDatabase.DeleteAsset(f.Replace('\\', '/'));
    }

    static T[] All<T>(Scene s) where T : Component => s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

    static List<Transform> Wezly(Scene main, Plan plan)
    {
        var res = new List<Transform>();
        foreach (var root in main.GetRootGameObjects())
        {
            if (plan.koniec == null) { if (root.name.StartsWith(plan.poczatek, StringComparison.Ordinal)) res.Add(root.transform); continue; }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(plan.poczatek, StringComparison.Ordinal) && t.name.EndsWith(plan.koniec, StringComparison.Ordinal) && !res.Any(x => t.IsChildOf(x))) res.Add(t);
        }
        return res;
    }

    // 6.12 the interior's nodes (Plan.wnetrze): the children of the building's root inside its envelope (half a metre in from
    // the facades, under its top), never the ones named in zostaw; then the saved references made whole - a part of the
    // interior that points at a thing outside takes that thing in when it stands inside the envelope and is not a part of the
    // building (a seat under the colliders, a lamp), else that part stays in the building; a thing outside that points at a
    // part of the interior keeps that part in the building. What was given back is never taken again (it always ends).
    static List<Transform> WezlyWnetrza(Scene main, Plan plan, List<(GameObject z, GameObject d, string co)> krawedzie)
    {
        var res = new List<Transform>();
        var budynki = Wezly(main, new Plan { poczatek = plan.poczatek });
        if (budynki.Count == 0) { Debug.LogWarning("A1_PODZIAL_WNETRZE " + plan.scena + ": no building '" + plan.poczatek + "'"); return res; }
        var bud = new HashSet<Transform>(budynki);
        bool Grupa(Transform x) { if (plan.grupy != null) foreach (var g in plan.grupy) if (x.name.StartsWith(g, StringComparison.Ordinal)) return true; return false; }
        // by groups: the top-most nodes of those names anywhere in the building (the casino's hall hangs under its shell)
        var grupy = new List<Transform>();
        if (plan.grupy != null)
            foreach (var b0 in budynki)
                foreach (var t in b0.GetComponentsInChildren<Transform>(true))
                {
                    if (t == b0 || !Grupa(t)) continue;
                    bool podGrupa = false;
                    for (var r = t.parent; r && r != b0; r = r.parent) if (Grupa(r)) { podGrupa = true; break; }
                    if (!podGrupa) grupy.Add(t);
                }
        // the envelope: the building's own envelope children, or (by its groups) the groups themselves half a metre wider
        Bounds obrys = default; bool jest = false;
        if (plan.grupy != null) foreach (var g0 in grupy) Granice(g0, ref obrys, ref jest);
        else
            foreach (var b0 in budynki)
                foreach (Transform c in b0)
                    if (c.name.StartsWith(plan.obrys, StringComparison.Ordinal)) Granice(c, ref obrys, ref jest);
        if (!jest) { Debug.LogWarning("A1_PODZIAL_WNETRZE " + plan.scena + ": no envelope '" + (plan.grupy != null ? string.Join(", ", plan.grupy) : plan.obrys) + "' under " + budynki[0].name + " - the interior stays in its building"); return res; }
        var srodek = plan.grupy != null ? new Bounds(obrys.center, obrys.size + Vector3.one) : new Bounds(obrys.center, obrys.size - new Vector3(1f, 0f, 1f));
        if (plan.grupy != null) obrys = srodek;
        bool Zostaje(Transform x) { foreach (var pre in plan.zostaw) if (x.name.StartsWith(pre, StringComparison.Ordinal)) return true; return false; }
        bool Wewnatrz(Transform x)
        {
            Bounds b = default; bool any = false; Granice(x, ref b, ref any);
            foreach (var l in x.GetComponentsInChildren<Light>(true)) { if (!any) { b = new Bounds(l.transform.position, Vector3.zero); any = true; } else b.Encapsulate(l.transform.position); }
            if (!any) b = new Bounds(x.position, Vector3.zero);
            return b.min.x >= srodek.min.x && b.max.x <= srodek.max.x && b.min.z >= srodek.min.z && b.max.z <= srodek.max.z && b.max.y <= obrys.max.y - .3f;
        }
        var wybrane = new HashSet<Transform>(); var zakaz = new HashSet<Transform>();
        if (plan.grupy != null) foreach (var g0 in grupy) wybrane.Add(g0);
        else
            foreach (var b0 in budynki)
                foreach (Transform c in b0)
                    if (!Zostaje(c) && Wewnatrz(c)) wybrane.Add(c);
        Transform Wybrany(GameObject go) { for (var x = go ? go.transform : null; x; x = x.parent) if (wybrane.Contains(x)) return x; return null; }
        bool Zakazany(Transform x) { for (; x; x = x.parent) if (zakaz.Contains(x)) return true; return false; }
        Transform Dziecko(Transform x) { while (x && x.parent && !bud.Contains(x.parent)) x = x.parent; return x && x.parent && bud.Contains(x.parent) ? x : null; }
        void Oddaj(Transform x) { wybrane.Remove(x); zakaz.Add(x); }
        int dobrane = 0, oddane = 0;
        for (int przebieg = 0; przebieg < 64; przebieg++)
        {
            bool zmiana = false;
            foreach (var k in krawedzie)
            {
                if (!k.z || !k.d) continue;
                var wz = Wybrany(k.z); var wd = Wybrany(k.d);
                if ((wz != null) == (wd != null)) continue;
                if (wz != null)
                {
                    var dz = Dziecko(k.d.transform);
                    // (only an invisible thing is taken in - a collider, a seat, a lamp, an empty: never a piece of the building's look)
                    if (dz != null && !Zostaje(dz) && !Zakazany(k.d.transform) && Wewnatrz(k.d.transform) && k.d.GetComponentsInChildren<Renderer>(true).Length == 0) { wybrane.Add(k.d.transform); dobrane++; }
                    else { Oddaj(wz); oddane++; }
                }
                else { Oddaj(wd); oddane++; }
                zmiana = true;
            }
            if (!zmiana) break;
        }
        foreach (var x in wybrane)
        {
            bool podrzedny = false;
            for (var r = x.parent; r; r = r.parent) if (wybrane.Contains(r)) { podrzedny = true; break; }
            if (!podrzedny) res.Add(x);
        }
        Debug.Log("A1_PODZIAL_WNETRZE " + plan.scena + " of " + budynki[0].name + ": envelope " + obrys.min.ToString("F0") + ".." + obrys.max.ToString("F0") +
                  " parts=" + res.Count + " (taken in by references " + dobrane + ", kept in the building " + oddane + ")");
        return res;
    }

    // every saved reference from one scene object to another (owner object -> target object), read once
    static List<(GameObject z, GameObject d, string co)> Odwolania(Scene main)
    {
        var res = new List<(GameObject, GameObject, string)>();
        foreach (var root in main.GetRootGameObjects())
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (!c || c is Transform || c is MeshFilter || c is MeshRenderer || c is Collider || c is Light || c is Rigidbody) continue;
                var so = new SerializedObject(c); var it = so.GetIterator(); bool wejdz = true;
                while (it.Next(wejdz))
                {
                    wejdz = true;
                    if (it.propertyType == SerializedPropertyType.String) { wejdz = false; continue; }
                    if (it.isArray && it.arraySize > 0)
                    {
                        var e = it.GetArrayElementAtIndex(0).propertyType;      // long arrays of numbers are not walked
                        if (e != SerializedPropertyType.ObjectReference && e != SerializedPropertyType.Generic && e != SerializedPropertyType.ManagedReference) { wejdz = false; continue; }
                    }
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var v = it.objectReferenceValue; if (!v) continue;
                    GameObject cel = v as GameObject; if (!cel && v is Component vc) cel = vc.gameObject;
                    if (!cel || cel == c.gameObject || cel.scene != main) continue;
                    res.Add((c.gameObject, cel, c.GetType().Name + "." + it.propertyPath));
                }
            }
        Debug.Log("A1_PODZIAL references between scene objects: " + res.Count);
        return res;
    }

    // 6.12 (APK 93 log: the salon's bounds (0,0,0)..(1441,17,414), the aquapark's from (0,-5,0)): switched-off templates kept
    // at the world's origin (the code rims, the hidden pieces) stretched an area over half the region - the player stood "in"
    // the salon at PULS, so the salon, the aquapark and the gallery were all read there. Only what is on counts.
    static bool Granice(Transform t, ref Bounds b, ref bool any)
    {
        foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!r.gameObject.activeInHierarchy) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        foreach (var c in t.GetComponentsInChildren<Collider>(true)) { if (!c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy) continue; if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
        return any;
    }

    /// <summary>prefab instances unpacked for the split (the roots among the leaving nodes included)</summary>
    public static int Rozpakowane;
    static BraxChampionsObszary.Obszar Wydziel(Scene main, Plan plan, List<Transform> wezly, List<(GameObject z, GameObject d, string co)> krawedzie, ref long daleko)
    {
        // 1) what must stay is taken out of the leaving subtrees (to the main scene's root); a node that itself must stay, stays
        wezly.RemoveAll(w => Zostaja.Any(typ => w.GetComponent(typ)));
        foreach (var w in wezly.ToArray())
            foreach (var typ in Zostaja)
                foreach (var comp in w.GetComponentsInChildren(typ, true))
                {
                    var t = comp.transform;
                    if (t == w || !t) continue;
                    var poza = PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
                    if (poza && poza != t.gameObject) PrefabUtility.UnpackPrefabInstance(poza, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    t.SetParent(null, true);
                }
        if (wezly.Count == 0) { Debug.LogWarning("A1_PODZIAL_SKIPPED " + plan.scena + ": nothing may leave"); return null; }
        // a node inside a prefab instance cannot be re-parented: its instance is unpacked (the build expands instances anyway)
        // 7.12 (owner, APK 95: the game closed itself 150 m from the gallery; the APK 94 build log: "A1_PODZIAL_SKIPPED
        // Mistrzowie_G1_Galeria_Wnetrze: Unity found a cross-scene reference", 46 times "<no name> is referencing G1 | GALERIA"):
        // a node that IS an instance's root (the gallery's 46 potted plants, Prop(root, ...) = InstantiatePrefab under the
        // building's root) kept its instance record pointing at the parent it was taken from, so the whole interior was
        // moved back and the gallery stayed one area read whole (280 MB of bundle, over 1 GB of memory). Such a root is
        // unpacked as well: no instance record, no reference to the building left behind.
        foreach (var w in wezly)
        {
            var poza = PrefabUtility.GetOutermostPrefabInstanceRoot(w.gameObject);
            if (poza) { PrefabUtility.UnpackPrefabInstance(poza, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); Rozpakowane++; }
        }
        // 2) no saved reference may cross the border
        var wSrodku = new HashSet<GameObject>();
        foreach (var w in wezly) foreach (var t in w.GetComponentsInChildren<Transform>(true)) wSrodku.Add(t.gameObject);
        var przez = krawedzie.Where(k => k.z && k.d && wSrodku.Contains(k.z) != wSrodku.Contains(k.d)).ToList();
        if (przez.Count > 0)
        {
            Debug.LogWarning("A1_PODZIAL_SKIPPED " + plan.scena + ": " + przez.Count + " references cross its border, e.g. " +
                string.Join(" ; ", przez.Take(8).Select(k => k.z.name + " -[" + k.co + "]-> " + k.d.name)));
            return null;
        }
        // 3) the far copy from the same nodes, before they leave
        var meble = new HashSet<Renderer>();
        if (!plan.wnetrze)
        {
            try { meble = Meble(wezly, plan.scena); }
            catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI A1_DETALE " + plan.scena + " " + e.Message); }
        }
        GameObject kopia = null;
        if (!plan.wnetrze)
        {
            try { kopia = ZDaleka(main, plan.scena, wezly, meble, plan.maxTris, ref daleko); }
            catch (Exception e) { Debug.LogWarning("A1_PODZIAL far copy " + plan.scena + ": " + e.Message); }
        }
        else
        {
            kopia = SkanWnetrza(main, plan.scena, wezly, ref daleko);
            if (!kopia)
            {
                BraxBuildQuality.Warn("A1_SKAN " + plan.scena + " brak geometrii podglądu, wnętrze pozostaje w budynku");
                return null;
            }
        }
        // Underground stations can legitimately have no exterior mesh.
        if (!kopia && plan.koniec == null && !plan.wnetrze)
        {
            Debug.LogWarning("A1_PODZIAL_SKIPPED " + plan.scena + ": no far copy; building stays visible");
            return null;
        }
        if (kopia && !plan.wnetrze && plan.koniec == null) SkanSal(main, plan.scena, wezly, kopia, ref daleko);
        // 4) bounds and numbers
        Bounds gr = default; bool any = false; int siatki = 0, obiekty = wSrodku.Count;
        foreach (var w in wezly) { Granice(w, ref gr, ref any); siatki += w.GetComponentsInChildren<MeshFilter>(true).Length; }
        if (!any) { if (kopia) UnityEngine.Object.DestroyImmediate(kopia); Debug.LogWarning("A1_PODZIAL_SKIPPED " + plan.scena + ": no bounds"); return null; }
        // 5) the new scene, the move, Unity's own check, the save
        var rodzice = wezly.Select(w => w.parent).ToArray(); var kolejnosc = wezly.Select(w => w.GetSiblingIndex()).ToArray();
        var part = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        string path = Folder + "/" + plan.scena + ".unity"; bool zapisano = false; string powod = null;
        try
        {
            foreach (var w in wezly) w.SetParent(null, true);
            foreach (var w in wezly) SceneManager.MoveGameObjectToScene(w.gameObject, part);
            UstawDetale(part, meble, plan.scena);
            if (EditorSceneManager.DetectCrossSceneReferences(part) || EditorSceneManager.DetectCrossSceneReferences(main)) powod = "Unity found a cross-scene reference";
            else { zapisano = EditorSceneManager.SaveScene(part, path); if (!zapisano) powod = "scene save failed"; }
        }
        catch (Exception e) { powod = e.GetType().Name + " " + e.Message; }
        if (!zapisano)
        {
            // back where it was: the main scene is whole again
            for (int i = 0; i < wezly.Count; i++)
            {
                if (wezly[i].gameObject.scene == part) SceneManager.MoveGameObjectToScene(wezly[i].gameObject, main);
                if (wezly[i].parent != rodzice[i]) wezly[i].SetParent(rodzice[i], true);
                wezly[i].SetSiblingIndex(kolejnosc[i]);
            }
            EditorSceneManager.CloseScene(part, true); SceneManager.SetActiveScene(main);
            if (kopia) UnityEngine.Object.DestroyImmediate(kopia);
            Debug.LogWarning("A1_PODZIAL_SKIPPED " + plan.scena + ": " + powod + " (moved back)");
            // an interior that stays in its building makes the building the region's heaviest area again: named for the owner
            if (plan.wnetrze) BraxBuildQuality.Warn("DO POPRAWKI A1_PODZIAL_WNETRZE " + plan.scena + ": wnętrze nie oddzielone od budynku (" + powod + ") - budynek wczytuje się cały");
            return null;
        }
        EditorSceneManager.CloseScene(part, true); SceneManager.SetActiveScene(main);
        Debug.Log("A1_PODZIAL_AREA " + plan.scena + " objects=" + obiekty + " meshes=" + siatki + " bounds=" + gr.min.ToString("F0") + ".." + gr.max.ToString("F0") +
                  " load=" + plan.wczytaj + " release=" + plan.zwolnij + " farCopy=" + (kopia ? "yes" : "no") + " bytes=" + new FileInfo(path).Length);
        return new BraxChampionsObszary.Obszar { scena = plan.scena, granice = gr, wczytaj = plan.wczytaj, zwolnij = plan.zwolnij, wnetrze = plan.wnetrze };
    }

    // ================================================================ the far copy
    // Owner 13.11-16.11 ("wszystko migota", "rysuje się źle", "woda ma być w całym basenie, nie pasek wody"): the first far
    // copy (vertex clustering, the R1 author's BraxClaudeZDaleka) MOVED vertices onto a grid: thin triangles of a big
    // flat fill (the lagoon's water) collapsed into a strip, a tile coping and the water or a frame and its glass landed in
    // one plane and fought for depth, textures slid. Now nothing is moved: the copy is the building's own triangles,
    // only its big PIECES (a wall, a slab, a roof, a façade, the whole water of a pool) and none of the small ones (rails,
    // slats, chairs, goods). A piece = triangles joined by shared corners (positions welded to 1 mm); its size = the
    // longest side of its box, but at most 25x the second side (a 20 m rail 4 cm thick is not big, a façade fin is). The biggest pieces go
    // in first (a heavy one a little later) while the area's triangle budget lasts. Objects with a LODGroup give their last level as it is.
    struct Zrodlo { public Renderer r; public Mesh m; public Matrix4x4 l2w; public bool dokladne, znak, powloka, mebel; }
    sealed class Kubel
    {
        public Material mat;
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector4> t = new List<Vector4>();
        public List<Color> kolory;
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> i = new List<int>();
        public readonly Dictionary<long, int> mapa = new Dictionary<long, int>();
    }
    sealed class Dane { public Vector3[] v, n; public Vector4[] t; public Vector2[] uv; public Color[] kolory; public int[][] sub; }

    static bool Pomin(Renderer r, List<Transform> wezly)
    {
        if (r.GetComponentInParent<Rigidbody>(true) || r.GetComponentInParent<Animator>(true) || r.GetComponentInParent<Animation>(true)
            || r.GetComponentInParent<BraxChampionsObrot>(true) || r.GetComponentInParent<BraxChampionsD2Pociag>(true)) return true;
        // an interior drawn only from inside (rooms, halls, the underground station) is not part of the view from far
        var wn = r.GetComponentInParent<BraxWidocznoscWnetrza>(true);
        return wn && !wezly.Contains(wn.transform);
    }
    static bool Alfa(Material m)
    {
        if (!m) return false;
        int q = m.renderQueue;                                                  // cut-out only: glass is clustered like a wall
        return q >= 2450 && q < 3000 || m.IsKeywordEnabled("_ALPHATEST_ON");
    }
    // 7.12 (owner, APK 95: "galeria. Nie ma szyldów, nie ma nic. Tam widać jakby jakaś bryła stała zwykła"): THE SIGNS IN THE
    // COPY FROM FAR. The copy took the building's big pieces only - a piece under 2.5 m (MinKawalek) never, and every letter of
    // a sign is a piece of its own: GALERIA GŁÓWNA (2 m letters), BRAXHORN, CITY, MULTIPLEX were left out by the rule itself,
    // KINO (4.2 m) competed with 170 m walls for the triangles. From beyond 150 units the gallery was its bare walls, the
    // names came out of the air with the building's scene. Now a building's 3D lettering (BraxChampionsLetters3D: its objects
    // are named "... | 3D letters") and what its generator names a sign ("szyld") go into the copy first, from an allowance
    // of their own (a quarter of the area's triangles, 24 000 at least - never taken from the walls): a lettering whose
    // biggest letter stands MinZnak or more (signs read from the street; door numbers and room names are smaller), with its
    // small parts (accents) from MinZnakCzesc, the biggest letters first. Interiors drawn only from inside stay out (Pomin).
    const float MinZnak = .8f, MinZnakCzesc = .2f, ZnakiUdzial = .25f;
    const int ZnakiMin = 24000;
    internal static bool Znak(Renderer r)
    {
        int poziom = 0;
        for (var t = r.transform; t && poziom < 3; t = t.parent, poziom++)
        {
            string n = t.name;
            if (n.IndexOf("| 3D letters", StringComparison.Ordinal) >= 0 || n.IndexOf("szyld", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }
    static int Tris(Mesh m) { long s = 0; for (int i = 0; i < m.subMeshCount; i++) s += m.GetIndexCount(i) / 3; return (int)Math.Min(s, int.MaxValue); }

    // Nie dzielimy powiązanej logiki domu i nie wyłączamy całego modelu.
    // Węzły zbiorcze ze ścianami, otwory, elewacja i obiekty ruchome zostają.
    static readonly HashSet<string> Wyposazenie = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "TV_GAME", "MUSIC_GAME", "metal_office_desk", "dining_chair_02", "modern_arm_chair_01",
        "sofa_02", "sofa_03", "dining_table", "modern_coffee_table_01", "modern_wooden_cabinet",
        "mid_century_lounge_chair", "Ottoman_01", "Monika_12_roz", "Arco", "Nord", "Lente", "Bistro", "Rosso"
    };

    static HashSet<Renderer> Meble(List<Transform> wezly, string scena)
    {
        var res = new HashSet<Renderer>();
        bool wille = scena.StartsWith("Mistrzowie_X1130_", StringComparison.Ordinal);
        bool domy = scena.StartsWith("Mistrzowie_Dom_Polnoc_", StringComparison.Ordinal);
        bool wawer = scena == "Mistrzowie_Dom_Wawerow";
        if (!wille && !domy && !wawer) return res;
        foreach (var root in wezly)
        {
            // Korzystamy z punktów konkretnej willi, w jej rzeczywistej skali i obrocie.
            var punkty = new List<Vector3>();
            var dom = wille ? root.GetComponent<Braxhorn.Coast.BraxhornHome>() : null;
            if (dom && dom.configuration)
            {
                var dane = JsonUtility.FromJson<Braxhorn.Coast.BraxhornHome.Definition>(dom.configuration.text);
                if (dane?.points != null)
                    foreach (var pt in dane.points)
                        if (pt != null && pt.id != null && !pt.id.StartsWith("Lounger", StringComparison.Ordinal)
                            && pt.id != "GardenSeat" && (pt.kind == "Sofa" || pt.kind == "Chair" ||
                            pt.kind == "Eat" || pt.kind == "Wardrobe" || pt.kind == "Sleep" || pt.kind == "TV"))
                            punkty.Add(root.TransformPoint(pt.Anchor));
            }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds; var roz = b.size;
                bool wskazany = false;
                for (var t = r.transform; t && t != root; t = t.parent)
                {
                    if (Wyposazenie.Contains(t.name) || (wawer && t.name.StartsWith("DOM WAWERÓW | meble", StringComparison.Ordinal)))
                    { wskazany = true; break; }
                }
                // Nie kwalifikuj po samej pozycji. W pobliżu mebla mogą być szyba,
                // fragment ściany lub drzwi. Wymagaj też nazwy wyposażenia.
                if (!wskazany && wille && roz.y < 3f * BraxClaudeOsiedle.K && roz.sqrMagnitude < 36f)
                {
                    string n = r.name.ToLowerInvariant();
                    if (n.Contains("chair") || n.Contains("sofa") || n.Contains("couch") || n.Contains("wardrobe") ||
                        n.Contains("bed_") || n.Contains("table_") || n.Contains("fotel") || n.Contains("kanapa"))
                        foreach (var pt in punkty)
                            if (b.SqrDistance(pt) < 2.25f) { wskazany = true; break; }
                }
                if (wskazany && !r.GetComponentInParent<Rigidbody>(true) && !r.GetComponentInParent<Animator>(true))
                    res.Add(r);
            }
        }
        return res;
    }

    static void UstawDetale(Scene part, HashSet<Renderer> meble, string scena)
    {
        if (meble.Count == 0) return;
        var go = new GameObject("Wyposażenie | " + scena);
        SceneManager.MoveGameObjectToScene(go, part);
        var d = go.AddComponent<BraxChampionsDetaleWnetrza>();
        d.detale = meble.ToArray();
        d.granice = d.detale.Select(r => r.bounds).ToArray();
        d.promienie = d.granice.Select(b => Mathf.Clamp(38f + b.size.magnitude * 6f, 40f, 72f)).ToArray();
        Debug.Log("A1_DETALE " + scena + " renderers=" + d.detale.Length);
    }

    static List<Zrodlo> Zbierz(List<Transform> wezly, HashSet<Renderer> meble, bool skan = false)
    {
        var res = new List<Zrodlo>();
        var wLod = new HashSet<Renderer>(); var ostatni = new HashSet<Renderer>();
        foreach (var w in wezly)
            foreach (var g in w.GetComponentsInChildren<LODGroup>(true))
            {
                if (!g.gameObject.activeInHierarchy || !g.enabled) continue;
                var lods = g.GetLODs();
                foreach (var l in lods) foreach (var r in l.renderers) if (r) wLod.Add(r);
                for (int k = lods.Length - 1; k >= 0; k--)
                {
                    var rs = lods[k].renderers.Where(r => r).ToArray();
                    if (rs.Length == 0) continue;
                    foreach (var r in rs) ostatni.Add(r);
                    break;
                }
            }
        foreach (var w in wezly)
            foreach (var r in w.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Wyposażenie można pokazać tanio również w bryle bez oddzielnej sceny.
                if (!r.enabled || !r.gameObject.activeInHierarchy || Pomin(r, wezly)) continue;
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var mats = r.sharedMaterials;
                if (mats.Length == 0 || mats.All(m => !m)) continue;
                // Area proxies drop slender poles. Keep moving cloth and live TV in the detailed scene only.
                if (mats.Any(m => m && m.shader && (m.shader.name == "Braxhorn/MistrzowieFlagiMobile" ||
                    m.shader.name == "Braxhorn/MistrzowieFlagMobile" ||
                    m.shader.name == "Braxhorn/Mistrzowie/Telebim"))) continue;
                bool lod = wLod.Contains(r);
                if (lod && !ostatni.Contains(r)) continue;                       // nearer LOD levels are not seen from far
                if (skan && !mats.Any(m => m && m.renderQueue < 3000 && !Alfa(m))) continue;
                bool powloka = r.transform.parent && r.transform.parent.name == BraxChampionsAquapark.PowlokiZjezdzalni;
                var b = r.bounds;
                float minimum = Mathf.Min(MinRozmiar, MinimumSkanu * BraxClaudeOsiedle.K);
                if (!powloka && Mathf.Max(b.size.x, b.size.y, b.size.z) < minimum && !Znak(r)) continue;
                bool dokladne = lod || mats.Any(Alfa);
                if (dokladne && Tris(mf.sharedMesh) > MaxTrisLodNaObiekt) dokladne = false; // rank connected pieces within the same area budget
                res.Add(new Zrodlo { r = r, m = mf.sharedMesh, l2w = r.transform.localToWorldMatrix, dokladne = dokladne || powloka, powloka = powloka, mebel = meble.Contains(r), znak = Znak(r) });
            }
        return res;
    }

    static Dane Czytaj(Mesh m, Dictionary<Mesh, Dane> cache)
    {
        if (cache.TryGetValue(m, out var d)) return d;
        d = new Dane { v = m.vertices, n = m.normals, t = m.tangents, uv = m.uv, kolory = m.colors, sub = new int[m.subMeshCount][] };
        for (int s = 0; s < m.subMeshCount; s++) d.sub[s] = m.GetTopology(s) == MeshTopology.Triangles ? m.GetTriangles(s) : new int[0];
        if (d.v.Length <= 30000) cache[m] = d;                                  // big merged meshes are read when used and let go
        return d;
    }
    const float MinKawalek = 2.5f, Smuklosc = 25f, Spaw = .001f;
    sealed class Kawalek { public float wynik; public int zrodlo, piksele; public bool znak; public readonly List<int> sub = new List<int>(), tri = new List<int>(); }

    // Przy ograniczonym budżecie najpierw trzeba widzieć fasadę i dach.
    // Rzut dokładnych trójkątów z czterech boków i z góry. Bufory są wspólne
    // dla jednej strefy i istnieją tylko w edytorze. Głębia identyfikuje
    // powierzchnie na zewnątrz, nawet gdy meble i ściany dzielą jedną siatkę.
    sealed class Obrys
    {
        const int Bok = 96;
        readonly float[] glebia = new float[5 * Bok * Bok];
        readonly Kawalek[] widac = new Kawalek[5 * Bok * Bok];
        readonly Vector3 min, skala;
        public Obrys(Bounds b)
        {
            min = b.min;
            var s = b.size;
            skala = new Vector3(Bok / Mathf.Max(s.x, .01f), Bok / Mathf.Max(s.y, .01f), Bok / Mathf.Max(s.z, .01f));
        }
        void Zapisz(int i, float z, Kawalek k)
        {
            if (widac[i] != null && glebia[i] >= z) return;
            glebia[i] = z; widac[i] = k;
        }
        void Rzut(Vector3 a, Vector3 b, Vector3 c, int u, int v, int d, int strona, Kawalek k)
        {
            float x = a[u], y = a[v], bx = b[u] - x, by = b[v] - y, cx = c[u] - x, cy = c[v] - y;
            float det = bx * cy - by * cx;
            if (Mathf.Abs(det) < .00001f) return;
            int x0 = Mathf.Max(0, Mathf.CeilToInt(x + Mathf.Min(0f, Mathf.Min(bx, cx)) - .5f));
            int x1 = Mathf.Min(Bok - 1, Mathf.FloorToInt(x + Mathf.Max(0f, Mathf.Max(bx, cx)) - .5f));
            int y0 = Mathf.Max(0, Mathf.CeilToInt(y + Mathf.Min(0f, Mathf.Min(by, cy)) - .5f));
            int y1 = Mathf.Min(Bok - 1, Mathf.FloorToInt(y + Mathf.Max(0f, Mathf.Max(by, cy)) - .5f));
            for (int iy = y0; iy <= y1; iy++)
                for (int ix = x0; ix <= x1; ix++)
                {
                    float dx = ix + .5f - x, dy = iy + .5f - y;
                    float p = (dx * cy - dy * cx) / det, q = (bx * dy - by * dx) / det;
                    if (p < 0f || q < 0f || p + q > 1f) continue;
                    float z = a[d] + p * (b[d] - a[d]) + q * (c[d] - a[d]);
                    int i = (strona * Bok + iy) * Bok + ix;
                    Zapisz(i, z, k);
                    if (strona < 4) Zapisz(i + Bok * Bok, -z, k);
                }
        }
        public void Dodaj(Kawalek k, Dane dane, Vector3[] swiat)
        {
            for (int j = 0; j < k.tri.Count; j++)
            {
                var t = dane.sub[k.sub[j]]; int n = k.tri[j];
                var a = Vector3.Scale(swiat[t[n]] - min, skala);
                var b = Vector3.Scale(swiat[t[n + 1]] - min, skala);
                var c = Vector3.Scale(swiat[t[n + 2]] - min, skala);
                Rzut(a,b,c,0,1,2,0,k); Rzut(a,b,c,2,1,0,2,k); Rzut(a,b,c,0,2,1,4,k);
            }
        }
        public void Policz()
        {
            foreach (var k in widac) if (k != null) k.piksele++;
        }
    }

    static float Priorytet(Kawalek k)
    {
        // Widoczna powierzchnia na koszt. Nadal preferuj duże fragmenty i zachowaj
        // długie, cienkie krawędzie, które mogą trafić pomiędzy próbki.
        float koszt = Mathf.Sqrt(Mathf.Max(1f, k.tri.Count / 1500f));
        return (k.wynik + BraxClaudeOsiedle.K * 4f * Mathf.Sqrt(k.piksele)) / koszt;
    }

    static int Korzen(int[] r, int i) { while (r[i] != i) { r[i] = r[r[i]]; i = r[i]; } return i; }

    // the pieces of one source (world size of each); LOD last levels and light glass/cut-out objects are one piece kept first
    static void Kawalki(Zrodlo z, int zi, Dane d, List<Kawalek> wynik, Obrys obrys, bool skan = false, List<Kawalek> zaplecze = null)
    {
        int nv = d.v.Length; var l2w = z.l2w;
        var w = new Vector3[nv]; for (int i = 0; i < nv; i++) w[i] = l2w.MultiplyPoint3x4(d.v[i]);
        if (z.dokladne && !z.znak && !skan)
        {
            // 23.11 (owner: the gallery "znika, się źle pojawia"): these whole objects scored float.MaxValue and went in
            // before every wall - in G1 the last LOD levels of its shelves, goods and furniture filled the 80 000 triangles
            // (175 of 7658 pieces, log "smaller than 2.6e38 m left out"), so its copy from far was the shop fittings inside
            // and the building came out of the air at 150 m. Same for the four apartment blocks. Now they compete by
            // their real size like every other piece: walls, roofs and façades first.
            var k = new Kawalek { zrodlo = zi };
            Vector3 lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), hi = -lo;
            for (int s = 0; s < d.sub.Length; s++) for (int j = 0; j + 2 < d.sub[s].Length; j += 3)
            {
                k.sub.Add(s); k.tri.Add(j);
                for (int q = 0; q < 3; q++) { var p = w[d.sub[s][j + q]]; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            }
            if (k.tri.Count == 0) return;
            var sz = hi - lo;
            float e1 = Mathf.Max(sz.x, sz.y, sz.z), e3 = Mathf.Min(sz.x, sz.y, sz.z), e2 = sz.x + sz.y + sz.z - e1 - e3;
            k.wynik = Mathf.Min(e1, Smuklosc * e2);
            if (z.powloka || k.wynik >= MinKawalek * BraxClaudeOsiedle.K) { wynik.Add(k); obrys?.Dodaj(k, d, w); }
            else if (k.wynik >= MinimumSkanu * BraxClaudeOsiedle.K) zaplecze?.Add(k);
            return;
        }
        var r = new int[nv]; var spaw = new Dictionary<(int, int, int), int>(nv);
        for (int i = 0; i < nv; i++)
        {
            var key = (Mathf.RoundToInt(w[i].x / Spaw), Mathf.RoundToInt(w[i].y / Spaw), Mathf.RoundToInt(w[i].z / Spaw));
            if (spaw.TryGetValue(key, out int f)) r[i] = f; else { spaw[key] = i; r[i] = i; }
        }
        spaw = null;
        for (int s = 0; s < d.sub.Length; s++)
        {
            var t = d.sub[s];
            for (int j = 0; j + 2 < t.Length; j += 3)
            {
                int a = Korzen(r, t[j]), b = Korzen(r, t[j + 1]), c = Korzen(r, t[j + 2]);
                if (a != b) r[b] = a; c = Korzen(r, c); if (c != a) r[c] = a;
            }
        }
        var mn = new Dictionary<int, Vector3>(); var mx = new Dictionary<int, Vector3>(); var kaw = new Dictionary<int, Kawalek>();
        for (int s = 0; s < d.sub.Length; s++)
        {
            var t = d.sub[s];
            for (int j = 0; j + 2 < t.Length; j += 3)
            {
                int root = Korzen(r, t[j]);
                if (!kaw.TryGetValue(root, out var k)) { k = new Kawalek { zrodlo = zi }; kaw[root] = k; mn[root] = w[t[j]]; mx[root] = w[t[j]]; }
                k.sub.Add(s); k.tri.Add(j);
                for (int q = 0; q < 3; q++) { var p = w[t[j + q]]; mn[root] = Vector3.Min(mn[root], p); mx[root] = Vector3.Max(mx[root], p); }
            }
        }
        if (z.znak && !skan)
        {
            // a sign (7.12): its letters by their own size - all of them when its biggest letter is read from the street
            float najwiekszy = 0f;
            foreach (var e in kaw) { var sz = mx[e.Key] - mn[e.Key]; najwiekszy = Mathf.Max(najwiekszy, Mathf.Max(sz.x, sz.y, sz.z)); }
            if (najwiekszy >= MinZnak * BraxClaudeOsiedle.K)
            {
                foreach (var e in kaw)
                {
                    var sz = mx[e.Key] - mn[e.Key];
                    e.Value.wynik = Mathf.Max(sz.x, sz.y, sz.z);
                    if (e.Value.wynik >= MinZnakCzesc * BraxClaudeOsiedle.K) { e.Value.znak = true; wynik.Add(e.Value); }
                }
                return;
            }
        }
        foreach (var e in kaw)
        {
            var sz = mx[e.Key] - mn[e.Key];
            float e1 = Mathf.Max(sz.x, sz.y, sz.z), e3 = Mathf.Min(sz.x, sz.y, sz.z), e2 = sz.x + sz.y + sz.z - e1 - e3;
            e.Value.wynik = Mathf.Min(e1, Smuklosc * e2);
            if (skan)
            {
                if (e.Value.wynik >= MinimumSkanu * BraxClaudeOsiedle.K)
                {
                    wynik.Add(e.Value);
                    obrys?.Dodaj(e.Value, d, w);
                }
                continue;
            }
            if (e.Value.wynik >= MinKawalek * BraxClaudeOsiedle.K) { wynik.Add(e.Value); obrys?.Dodaj(e.Value, d, w); }
            else if (e.Value.wynik >= MinimumSkanu * BraxClaudeOsiedle.K) zaplecze?.Add(e.Value);
        }
    }

    // the kept pieces into one bucket per material: the source's own vertices, normals, tangents and UVs, unmoved
    static Dictionary<Material, Kubel> Zloz(List<Zrodlo> zr, List<Kawalek> wybrane, Dictionary<Mesh, Dane> cache, out long tris)
    {
        var kub = new Dictionary<Material, Kubel>(); tris = 0;
        foreach (var grupa in wybrane.GroupBy(k => k.zrodlo))
        {
            var z = zr[grupa.Key]; var d = Czytaj(z.m, cache); var mats = z.r.sharedMaterials; var l2w = z.l2w; bool odwroc = l2w.determinant < 0f;
            int nv = d.v.Length; bool maN = d.n.Length == nv, maT = d.t.Length == nv, maUv = d.uv.Length == nv;
            var normalne = l2w.inverse.transpose;
            bool maKolor = d.kolory.Length == nv;
            var idx = new Dictionary<(Kubel, int), int>();
            foreach (var k in grupa)
                for (int q = 0; q < k.tri.Count; q++)
                {
                    int s = k.sub[q]; var mat = s < mats.Length ? mats[s] : null; if (!mat) continue;
                    if (!kub.TryGetValue(mat, out var b)) { b = new Kubel { mat = mat }; kub[mat] = b; }
                    int Wez(int i)
                    {
                        if (idx.TryGetValue((b, i), out int x)) return x;
                        x = b.v.Count; idx[(b, i)] = x;
                        b.v.Add(l2w.MultiplyPoint3x4(d.v[i]));
                        b.n.Add(maN ? normalne.MultiplyVector(d.n[i]).normalized : Vector3.up);
                        if (maKolor && b.kolory == null) b.kolory = Enumerable.Repeat(Color.white, x).ToList();
                        if (b.kolory != null) b.kolory.Add(maKolor ? d.kolory[i] : Color.white);
                        if (maT) { var t = d.t[i]; var tw = l2w.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized; b.t.Add(new Vector4(tw.x, tw.y, tw.z, odwroc ? -t.w : t.w)); }
                        else b.t.Add(new Vector4(1, 0, 0, 1));
                        b.uv.Add(maUv ? d.uv[i] : Vector2.zero);
                        return x;
                    }
                    var tri = d.sub[s]; int j = k.tri[q];
                    int a0 = Wez(tri[j]), a1 = Wez(tri[j + 1]), a2 = Wez(tri[j + 2]);
                    if (odwroc) { b.i.Add(a0); b.i.Add(a2); b.i.Add(a1); } else { b.i.Add(a0); b.i.Add(a1); b.i.Add(a2); }
                    tris++;
                }
        }
        return kub;
    }

    static GameObject ZDaleka(Scene main, string scena, List<Transform> wezly, HashSet<Renderer> meble, int maxTris, ref long suma)
    {
        if (scena == "Mistrzowie_Aquapark" && wezly.Any(w => w.name.Contains("MM127 V10")))
            return WidokAquaparku(main, scena, wezly, ref suma);
        var zr = Zbierz(wezly, meble);
        if (zr.Count == 0) { Debug.Log("A1_Z_DALEKA " + scena + ": no big surfaces, no copy"); return null; }
        var cache = new Dictionary<Mesh, Dane>();
        long zrodlo = zr.Sum(z => (long)Tris(z.m));
        var kawalki = new List<Kawalek>();
        var granice = zr[0].r.bounds;
        foreach (var z in zr) granice.Encapsulate(z.r.bounds);
        var obrys = zrodlo > maxTris ? new Obrys(granice) : null;
        // Reserve complete slide skins within the same budget as walls and roofs.
        // The remaining details use the existing five-view coverage selection.
        var powloki = new List<Kawalek>();
        var zaplecze = new List<Kawalek>();
        for (int zi = 0; zi < zr.Count; zi++)
        {
            if (zr[zi].mebel) Kawalki(zr[zi], zi, Czytaj(zr[zi].m, cache), zaplecze, null, true);
            else Kawalki(zr[zi], zi, Czytaj(zr[zi].m, cache), zr[zi].powloka ? powloki : kawalki, obrys, false, zaplecze);
        }
        obrys?.Policz();
        // Whole connected pieces only. Keep all original UVs and materials.
        long suma0 = powloki.Sum(k => (long)k.tri.Count);
        if (scena == "Mistrzowie_Aquapark")
        {
            Debug.Log("A1_AQUAPARK_POWLOKI triangles=" + suma0 + "/" + maxTris);
            if (suma0 == 0 || suma0 > maxTris)
            {
                BraxBuildQuality.Warn("DO POPRAWKI A1_AQUAPARK_POWLOKI triangles=" + suma0 + "/" + maxTris);
                kawalki.AddRange(powloki);
                powloki.Clear();
                suma0 = 0;
            }
        }
        var wybrane = new List<Kawalek>(powloki); float prog = 0f;
        // the signs first, from their own allowance (7.12): the biggest letters first, a letter is never cut
        long znakiMax = Math.Max((long)(maxTris * ZnakiUdzial), ZnakiMin), znakiTris = 0; int znakow = 0, znakowPoza = 0;
        foreach (var k in kawalki.Where(k => k.znak).OrderByDescending(k => k.wynik))
        {
            if (znakiTris + k.tri.Count > znakiMax) { znakowPoza++; continue; }
            wybrane.Add(k); znakiTris += k.tri.Count; znakow++;
        }
        // Projected exterior coverage plus size, penalising triangle cost.

        foreach (var k in kawalki.Where(k => !k.znak).OrderByDescending(Priorytet))
        {
            if (suma0 + k.tri.Count > maxTris) { prog = Mathf.Max(prog, k.wynik); continue; }
            wybrane.Add(k); suma0 += k.tri.Count;
        }
        if (suma0 == 0 && !scena.EndsWith("_Metro", StringComparison.Ordinal))
        {
            BraxBuildQuality.Warn("DO POPRAWKI A1_OBRYS " + scena + " brak bryły w budżecie, zostawiam budynek w scenie");
            return null;
        }
        kawalki.AddRange(powloki);
        int pelny = kawalki.Sum(k => k.piksele), zewnetrzny = wybrane.Sum(k => k.piksele);
        if (pelny > 0)
        {
            Debug.Log("A1_OBRYS " + scena + " zachowane próbki=" + zewnetrzny + "/" + pelny);
            if (zewnetrzny < .95f * pelny)
                BraxBuildQuality.Warn("DO POPRAWKI A1_OBRYS " + scena + " zachowane próbki bryły " + zewnetrzny + "/" + pelny);
        }
        float uzyta = prog / BraxClaudeOsiedle.K;
        // Także budynki bez osobnej sceny wnętrza. Drobniejsze części tej samej
        // siatki mają osobny budżet, nigdy nie wypierają elewacji.
        Mesh wyposazenie = null;
        if (zaplecze.Count > 0 && !scena.EndsWith("_Metro", StringComparison.Ordinal))
            wyposazenie = Skan(scena + "_detale", zr, zaplecze, cache, LimitSkanu / 2);
        var kub = Zloz(zr, wybrane, cache, out long tris);
        cache.Clear();
        var kubly = kub.Values.Where(k => k.i.Count >= 3).ToList();
        if (kubly.Count == 0) { Debug.Log("A1_Z_DALEKA " + scena + ": no big pieces, no copy"); return null; }
        var mesh = new Mesh { name = "Z daleka: " + scena };
        int nv = kubly.Sum(k => k.v.Count);
        mesh.indexFormat = nv > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        var V = new List<Vector3>(nv); var N = new List<Vector3>(nv); var T = new List<Vector4>(nv); var U = new List<Vector2>(nv);
        var C = kubly.Any(b => b.kolory != null) ? new List<Color>(nv) : null;
        var subs = new List<int[]>();
        foreach (var k in kubly)
        {
            if (C != null)
            {
                if (k.kolory != null) C.AddRange(k.kolory);
                else C.AddRange(Enumerable.Repeat(Color.white, k.v.Count));
            }
            int o = V.Count; V.AddRange(k.v); N.AddRange(k.n); T.AddRange(k.t); U.AddRange(k.uv);
            var ii = new int[k.i.Count]; for (int j = 0; j < ii.Length; j++) ii[j] = k.i[j] + o;
            subs.Add(ii);
        }
        mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTangents(T); mesh.SetUVs(0, U);
        if (C != null) mesh.SetColors(C);
        mesh.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s, false);
        mesh.RecalculateUVDistributionMetrics();
        mesh.RecalculateBounds();
        string path = Folder + "/ZDaleka_" + scena + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        // GPU only: no second copy of the mesh in the phone's memory (nothing reads it in the game)
        var so = new SerializedObject(mesh); var pr = so.FindProperty("m_IsReadable");
        if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(mesh); }

        var root = main.GetRootGameObjects().FirstOrDefault(g => g.name == "MIASTO MISTRZÓW | obszary z daleka");
        if (!root) { root = new GameObject("MIASTO MISTRZÓW | obszary z daleka"); SceneManager.MoveGameObjectToScene(root, main); }
        var go = new GameObject("Z daleka: " + scena);
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = kubly.Select(k => k.mat).ToArray();
        mr.shadowCastingMode = ShadowCastingMode.On; mr.receiveShadows = true;
        mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        var zd = go.AddComponent<BraxChampionsObszarZDaleka>(); zd.scena = scena; zd.renderery = new Renderer[] { mr };
        if (wyposazenie)
        {
            zd.renderery = new Renderer[] { mr, PokazSkan(go.transform, wyposazenie) };
            suma += Tris(wyposazenie);
        }
        long koniec = subs.Sum(x => (long)x.Length / 3); suma += koniec;
        Debug.Log("A1_Z_DALEKA " + scena + ": surfaces " + zr.Count + " (source triangles " + zrodlo + ") -> " + koniec + " triangles, vertices " + nv +
                  ", materials " + kubly.Count + ", pieces " + wybrane.Count + "/" + kawalki.Count + (prog > 0f ? ", largest omitted " + uzyta.ToString("0.0") + " m" : ", all big pieces in") +
                  ", sign parts " + znakow + " (" + znakiTris + " triangles of " + znakiMax + (znakowPoza > 0 ? ", " + znakowPoza + " left out" : "") + ")");
        if (znakowPoza > 0) BraxBuildQuality.Warn("DO POPRAWKI A1_Z_DALEKA " + scena + ": " + znakowPoza + " sign parts did not fit the copy from far (" + znakiTris + " / " + znakiMax + " triangles)");
        return go;
    }
}

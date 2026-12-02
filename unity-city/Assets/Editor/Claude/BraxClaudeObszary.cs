using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// PODZIAŁ REJONÓW NA 2 OBSZARY (właściciel 1.11, 01:04–01:06: „miasto podzielić na dwa obszary tak samo osiedle…
// jak dojdę do granicy drugiej to dopiero się wczytać… tylko bez blokady… obszar nie może być większy niż 500”).
//   MIASTO:  scena BraxhornCity (siłownia, ulica, NOVA + mieszkanie Braxa, Nutrition, wieżowce, tyły, boiska, tunel)
//            + BraxhornCity_Nabrzeze (port, plaża, las za plażą, marina, metro, wyspa) — doczytywane przy podejściu.
//   OSIEDLE: scena BraxhornEstate (wjazd z tunelu, Poznańska z domem Wawerów, hala walk, kasyno, siłownia A — z > −102)
//            + BraxhornEstate_Poludnie (park, osiedle B, wille, sklepy, kort — wszystko w całości poniżej z = −102).
// Przenoszone są całe poddrzewa (odwołania wewnątrz zostają w jednej scenie). W scenie głównej zostają zawsze: gracz,
// kamery, świat (BraxCityWorld), łodzie (BraxVessel — gracz na łodzi nie może zniknąć z obszarem), windy, lada Nutrition,
// woda i słońce. Drzwi działają przez rejestr BraxCityDoor.All. Doczytywanie: BraxObszary (runtime).
public static class BraxClaudeObszary
{
    static readonly Type[] Zostaja = { typeof(BraxGymPlayer), typeof(BraxCityWorld), typeof(Camera), typeof(BraxObszary), typeof(BraxCityElevator), typeof(BraxVessel), typeof(BraxNutritionCounter), typeof(BraxObszarZDaleka), typeof(BraxTramT1) };   // 9.11: tramwaj T1 jeździ pętlą przez 2 kwadraty — zawsze w scenie głównej

    static bool MaZostajace(Transform t) => Zostaja.Any(z => t.GetComponentInChildren(z, true));

    static bool Granice(Transform t, out Bounds b)
    {
        b = default; bool any = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        foreach (var c in t.GetComponentsInChildren<Collider>(true)) { if (!c.enabled) continue; if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
        return any;
    }

    /// <summary>Węzły po nazwie (dokładnej albo początku), w dowolnym miejscu hierarchii sceny.</summary>
    public static List<Transform> PoNazwach(Scene scene, params string[] nazwy)
    {
        var res = new List<Transform>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (nazwy.Any(n => t.name == n || (n.EndsWith("*") && t.name.StartsWith(n.TrimEnd('*')))))
                    if (!res.Any(x => t.IsChildOf(x))) res.Add(t);
        return res;
    }

    /// <summary>Największe poddrzewa, których cała bryła (renderery + kolizje) mieści się w obszarze.</summary>
    public static List<Transform> WObszarze(Scene scene, Bounds obszar)
    {
        var res = new List<Transform>();
        void Zbierz(Transform t)
        {
            if (!Granice(t, out var b)) return;
            if (obszar.Contains(b.min) && obszar.Contains(b.max) && !MaZostajace(t) && !(t.GetComponent<Light>() && t.GetComponent<Light>().type == LightType.Directional))
            { res.Add(t); return; }
            if (!b.Intersects(obszar)) return;
            // 3.12 (MIASTO R1, audyt przed buildem): grupy Bydgoszczy (budynek / partia materiału z BraxBydgoszcz) leżące na linii
            // kwadratu nie mieściły się w żadnym kwadracie i zostawały w scenie startowej — 1,0 z 1,7 mln trójkątów Rynku (tak samo
            // padał build 13: za ciężka scena startowa). Grupa bez skryptów, nie większa niż 1,5 kwadratu, idzie w całości do
            // kwadratu, w którym leży jej środek (każdy środek w dokładnie jednym kwadracie). Teren, latarnie i inne grupy
            // rozciągnięte na cały Rynek zostają jak dotąd.
            if (t.parent && t.parent.name.StartsWith("BYDGOSZCZ ", StringComparison.Ordinal) && !MaZostajace(t)
                && b.size.x <= 225f && b.size.z <= 225f && !t.GetComponentInChildren<MonoBehaviour>(true))
            {
                var s = b.center;
                if (s.x >= obszar.min.x && s.x < obszar.max.x && s.z >= obszar.min.z && s.z < obszar.max.z) res.Add(t);
                return;
            }
            // Build 8: 64 drzewa (Verdant, LOD) na granicy osiedla — pień przeniesiony do obszaru, korona została
            // (LODGroup traci odwołanie między scenami → korona wisi w powietrzu, dopóki obszar się nie wczyta).
            // Obiekt z LODGroup jest niepodzielny: cały w obszarze albo cały zostaje.
            // 9.11 (z gałęzi bocznej, naprawa #97/#98 z 5.11): to samo dla KAŻDEGO poddrzewa ze skryptem (MonoBehaviour) — sterownik
            // sygnalizacji BraxSwiatloDrogowe zostawał w scenie głównej, a jego 3 szkła szły do kwadratu K_x-5_z0; po SaveScene
            // odwołania Renderer/Transform między scenami gasły. Całe poddrzewo w kwadracie → przenosi się razem (warunek wyżej),
            // inaczej zostaje w całości w scenie głównej. Zwykłe siatki dzielą się jak dotąd.
            if (t.GetComponent<LODGroup>() || t.GetComponent<MonoBehaviour>()) return;
            foreach (Transform c in t) Zbierz(c);
        }
        foreach (var root in scene.GetRootGameObjects()) Zbierz(root.transform);
        return res;
    }

    /// <summary>Przenosi węzły do nowej sceny (dodatkowej), zapisuje ją i dopisuje obszar do BraxObszary. Zwraca ścieżkę sceny albo null.</summary>
    /// 9.11: zDalekaKomorka > 0 — przed przeniesieniem powstaje kopia z daleka (BraxClaudeZDaleka) w scenie głównej, widoczna, dopóki
    /// obszar nie jest wczytany (domyślnie 0 = bez kopii; osiedle bez zmian).
    public static string Wydziel(Scene main, string nazwaSceny, List<Transform> wezly, float wczytaj, float zwolnij, string folder, float zDalekaKomorka = 0f, int zDalekaMaxTris = 100000)
    {
        wezly = wezly.Where(t => t).ToList();
        if (wezly.Count == 0) { Debug.LogWarning("DO POPRAWKI: obszar " + nazwaSceny + " — nic do przeniesienia"); return null; }
        // Build 7: „Cannot create a new scene additively with an untitled scene unsaved” — scena główna musi być już zapisana.
        if (string.IsNullOrEmpty(main.path)) throw new InvalidOperationException("Scena główna niezapisana — wywołaj Wydziel po SaveScene");
        // 1) zostające obiekty wyjęte z przenoszonych poddrzew (do korzenia sceny głównej)
        int zostawione = 0;
        foreach (var w in wezly.ToArray())
            foreach (var z in Zostaja)
                foreach (var comp in w.GetComponentsInChildren(z, true))
                {
                    var t = ((Component)comp).transform;
                    if (t == w) { wezly.Remove(w); continue; }
                    t.SetParent(null, true); zostawione++;
                }
        // 2) drzwi z przenoszonych poddrzew znikają z tablicy świata (działają przez rejestr BraxCityDoor.All)
        foreach (var world in main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BraxCityWorld>(true)))
            world.doors = world.doors.Where(d => d && !wezly.Any(w => d.transform.IsChildOf(w))).ToArray();
        // 2b) kopia z daleka z tych samych węzłów (zanim odejdą do sceny obszaru); błąd kopii nie blokuje podziału
        if (zDalekaKomorka > 0f)
        {
            try { BraxClaudeZDaleka.Utworz(main, nazwaSceny, wezly, zDalekaKomorka, zDalekaMaxTris, folder); }
            catch (Exception e) { Debug.LogWarning("DO POPRAWKI: kopia z daleka " + nazwaSceny + ": " + e); }
        }
        // 3) granice obszaru i statystyka
        Bounds gr = default; bool any = false; int rend = 0; long tris = 0;
        foreach (var w in wezly)
        {
            if (Granice(w, out var b)) { if (!any) { gr = b; any = true; } else gr.Encapsulate(b); }
            foreach (var mf in w.GetComponentsInChildren<MeshFilter>(true))
            {
                rend++;
                if (mf.sharedMesh) for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) tris += mf.sharedMesh.GetIndexCount(s) / 3;
            }
        }
        // nazwy przed zamknięciem sceny obszaru (build 8: MissingReferenceException przy dzienniku po CloseScene)
        string nazwy = string.Join(", ", wezly.Take(12).Select(w => w.name));
        // 4) nowa scena, przeniesienie, zapis
        foreach (var w in wezly) w.SetParent(null, true);
        var part = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        foreach (var w in wezly) SceneManager.MoveGameObjectToScene(w.gameObject, part);
        bool krzyzMain = EditorSceneManager.DetectCrossSceneReferences(main), krzyzPart = EditorSceneManager.DetectCrossSceneReferences(part);
        string path = folder + "/" + nazwaSceny + ".unity";
        if (!EditorSceneManager.SaveScene(part, path)) throw new Exception("Zapis sceny obszaru nieudany: " + path);
        EditorSceneManager.CloseScene(part, true);
        SceneManager.SetActiveScene(main);
        // 5) doczytywanie w scenie głównej
        var holder = main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BraxObszary>(true)).FirstOrDefault();
        if (!holder)
        {
            var g = new GameObject("BRAXHORN obszary (doczytywanie w tle)");
            SceneManager.MoveGameObjectToScene(g, main);
            holder = g.AddComponent<BraxObszary>();
        }
        var lista = holder.obszary.ToList();
        lista.Add(new BraxObszary.Obszar { scena = nazwaSceny, granice = gr, wczytaj = wczytaj, zwolnij = zwolnij });
        holder.obszary = lista.ToArray();
        EditorUtility.SetDirty(holder);
        if (!EditorSceneManager.SaveScene(main)) throw new Exception("Ponowny zapis sceny głównej nieudany: " + main.path);
        Debug.Log("BRAXHORN_OBSZAR " + nazwaSceny + ": poddrzew " + wezly.Count + ", siatek " + rend + ", trójkątów " + tris +
                  ", granice " + gr.min.ToString("F0") + " … " + gr.max.ToString("F0") + ", wczytaj " + wczytaj + " m / zwolnij " + zwolnij + " m" +
                  ", zostawione w scenie głównej " + zostawione + (krzyzMain || krzyzPart ? " — UWAGA: odwołania między scenami (wyzerowane przy zapisie)" : "") +
                  " | " + nazwy);
        return path;
    }
}

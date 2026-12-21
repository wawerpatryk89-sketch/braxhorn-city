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

    // 9.12 (właściciel 22:18–22:19: „najpierw się ładuje mieszkanie Braxa z klatką… potem przed wyjściem część znowu”): kontrola
    // odwołań między scenami jak w Mieście Mistrzów — obiekty wskazywane polami skryptów, które zawsze zostają w scenie głównej
    // (gracz: drzwi i worki siłowni, świat, windy, łodzie…), nie idą do kwadratów razem z okolicą; ich przodkowie dzielą się
    // dalej po dzieciach. Mieszkanie Braxa (start gry) zostaje w scenie głównej w całości.
    static int trzymaneScena = -1; static HashSet<Transform> trzymane = new HashSet<Transform>();
    static HashSet<Transform> Trzymane(Scene scene)
    {
        if (trzymaneScena == scene.handle) return trzymane;
        trzymaneScena = scene.handle; trzymane = new HashSet<Transform>();
        // każdy skrypt sceny ze wskazaniem POZA swoje poddrzewo: skrypt i wskazany obiekt zostają razem w scenie głównej
        // (nie rozjadą się między sceny — Unity zeruje takie pola przy zapisie); pomijane wskazania na duże korzenie (> 80)
        bool Maly(Transform x) => !Granice(x, out var bx) || (bx.size.x <= 80f && bx.size.z <= 80f);
        foreach (var root in scene.GetRootGameObjects())
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!c) continue;
                bool zostajacy = Zostaja.Any(z => z.IsInstanceOfType(c));
                var so = new SerializedObject(c); var it = so.GetIterator();
                while (it.NextVisible(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || !it.objectReferenceValue) continue;
                    var o = it.objectReferenceValue;
                    var tr = o is GameObject go ? go.transform : o is Component cc ? cc.transform : null;
                    if (!tr || tr.gameObject.scene != scene || tr.IsChildOf(c.transform) || !Maly(tr)) continue;
                    trzymane.Add(tr);
                    if (!zostajacy && Maly(c.transform)) trzymane.Add(c.transform);
                }
            }
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == BraxRegionBraxFlat.NazwaKorzenia) trzymane.Add(t);
        Debug.Log("BRAXHORN_OBSZARY_TRZYMANE w scenie głównej (wskazywane przez skrypty gracza, świata, wind…): " + trzymane.Count);
        return trzymane;
    }
    static bool Przodek(Transform t, HashSet<Transform> trz) { foreach (var r in trz) if (r != t && r.IsChildOf(t)) return true; return false; }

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
        var res = new List<Transform>(); var trz = Trzymane(scene);
        void Zbierz(Transform t)
        {
            if (trz.Contains(t)) return;                                   // 9.12: wskazywany przez skrypt sceny głównej / mieszkanie
            if (!Granice(t, out var b)) return;
            bool przodek = Przodek(t, trz);
            if (obszar.Contains(b.min) && obszar.Contains(b.max) && !MaZostajace(t) && !przodek && !(t.GetComponent<Light>() && t.GetComponent<Light>().type == LightType.Directional))
            { res.Add(t); return; }
            if (!b.Intersects(obszar)) return;
            // 3.12 (MIASTO R1, audyt przed buildem): grupy Bydgoszczy (budynek / partia materiału z BraxBydgoszcz) leżące na linii
            // kwadratu nie mieściły się w żadnym kwadracie i zostawały w scenie startowej — 1,0 z 1,7 mln trójkątów Rynku (tak samo
            // padał build 13: za ciężka scena startowa). Grupa bez skryptów, nie większa niż 1,5 kwadratu, idzie w całości do
            // kwadratu, w którym leży jej środek (każdy środek w dokładnie jednym kwadracie). Teren, latarnie i inne grupy
            // rozciągnięte na cały Rynek zostają jak dotąd.
            if (t.parent && t.parent.name.StartsWith("BYDGOSZCZ ", StringComparison.Ordinal) && !MaZostajace(t) && !przodek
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
            // Cały znak po jednej stronie podziału. Na granicy zostaw go w scenie głównej.
            if (t.Find("Znak: kolizja słupka")) return;
            foreach (Transform c in t) Zbierz(c);
        }
        foreach (var root in scene.GetRootGameObjects()) Zbierz(root.transform);
        return res;
    }

    /// <summary>Przenosi węzły do nowej sceny (dodatkowej), zapisuje ją i dopisuje obszar do BraxObszary. Zwraca ścieżkę sceny albo null.</summary>
    /// 9.11: zDalekaKomorka > 0 — przed przeniesieniem powstaje kopia z daleka (BraxClaudeZDaleka) w scenie głównej, widoczna, dopóki
    /// obszar nie jest wczytany (domyślnie 0 = bez kopii; osiedle bez zmian).
    public static string Wydziel(Scene main, string nazwaSceny, List<Transform> wezly, float wczytaj, float zwolnij, string folder, float zDalekaKomorka = 0f, int zDalekaMaxTris = 100000, bool wnetrze = false)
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
        // 2) Każda zewnętrzna scena R1 wymaga kopii w scenie głównej.
        bool zewnetrzeR1 = !wnetrze && nazwaSceny.StartsWith("BraxhornCity_", StringComparison.Ordinal);
        if (zewnetrzeR1 && zDalekaKomorka <= 0f)
        {
            Debug.LogWarning("BRAXHORN_R1_ZOSTAJE " + nazwaSceny + ": bez kopii nie wydzielam geometrii");
            return null;
        }
        // Sprawdź to przed zmianą listy drzwi świata. Wnętrza z założenia nie mają kopii.
        if (zDalekaKomorka > 0f)
        {
            GameObject kopia = null;
            try { kopia = BraxClaudeZDaleka.Utworz(main, nazwaSceny, wezly, zDalekaKomorka, zDalekaMaxTris, folder); }
            catch (Exception e) { Debug.LogWarning("DO POPRAWKI: kopia z daleka " + nazwaSceny + ": " + e); }
            if (kopia && !BraxClaudeZDaleka.PoprawnaKopia(kopia, nazwaSceny))
            {
                UnityEngine.Object.DestroyImmediate(kopia);
                kopia = null;
            }
            if (!kopia && nazwaSceny.StartsWith(BraxCityZoneRegistry.BuildingPrefix, StringComparison.Ordinal))
            {
                Debug.LogWarning("BRAXHORN_BUDYNEK_ZOSTAJE " + nazwaSceny + ": brak kopii z daleka");
                return null;
            }
            if (!kopia && zewnetrzeR1)
            {
                Debug.LogWarning("BRAXHORN_R1_ZOSTAJE " + nazwaSceny + ": brak prawidłowej siatki tła, zachowuję oryginał");
                return null;
            }
        }
        // Drzwi z przenoszonych poddrzew znikają z tablicy świata (działają przez rejestr BraxCityDoor.All)
        foreach (var world in main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BraxCityWorld>(true)))
            world.doors = world.doors.Where(d => d && !wezly.Any(w => d.transform.IsChildOf(w))).ToArray();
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
        // 8.12 (strażnik pamięci jak Miasto Mistrzów — BraxObszary): pamięć obszaru szacowana PRZED wczytaniem. Siatki obszaru
        // (rozmiar w pamięci wg Unity, każda raz) + tekstury jego materiałów (rozmiar po kompresji Androida: 2048 px ASTC 6×6 ≈
        // 0,45 bajta na piksel × 4/3 za mipmapy; strumieniowane wchodzą stopniowo, więc liczone w połowie). To szacunek — dziennik
        // sesji pokazuje obok niego, ile obszar zajął naprawdę („8 obszar wczytany … liczone … MB”).
        int kosztMb = KosztMb(wezly);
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
        if (BraxRegionBraxFlat.Zbudowane)                                 // 21.12: widok Portowej już z mieszkania Braxa
        { holder.startWnetrze = BraxRegionBraxFlat.MieszkanieObszar; holder.startKlatka = BraxRegionBraxFlat.KlatkaObszar; }
        var lista = holder.obszary.ToList();
        lista.Add(new BraxObszary.Obszar { scena = nazwaSceny, granice = gr, wczytaj = wczytaj, zwolnij = zwolnij, wnetrze = wnetrze, kosztMb = kosztMb });
        holder.obszary = lista.ToArray();
        EditorUtility.SetDirty(holder);
        if (!EditorSceneManager.SaveScene(main)) throw new Exception("Ponowny zapis sceny głównej nieudany: " + main.path);
        Debug.Log("BRAXHORN_OBSZAR " + nazwaSceny + ": poddrzew " + wezly.Count + ", siatek " + rend + ", trójkątów " + tris +
                  ", granice " + gr.min.ToString("F0") + " … " + gr.max.ToString("F0") + ", wczytaj " + wczytaj + " m / zwolnij " + zwolnij + " m" +
                  (wnetrze ? ", WNĘTRZE (jedno naraz)" : "") + ", pamięć liczona " + kosztMb + " MB" +
                  ", zostawione w scenie głównej " + zostawione + (krzyzMain || krzyzPart ? " — UWAGA: odwołania między scenami (wyzerowane przy zapisie)" : "") +
                  " | " + nazwy);
        return path;
    }

    /// <summary>8.12 — WNĘTRZE DUŻEGO BUDYNKU JAKO OSOBNY OBSZAR (właściciel 21:02–21:03: „duże obiekty wczytują się z zewnątrz
    /// bryły, a środek dopiero przy podejściu… tak jak sklep”; Miasto Mistrzów: BraxChampionsPodzial.Wnetrze). Bryła budynku zostaje
    /// w swoim kwadracie i jest widoczna z daleka; środek (podane węzły w całości) idzie do własnej sceny czytanej przy podejściu
    /// (domyślnie 35) i zwalnianej 80 od niego, bez kopii z daleka. BraxObszary trzyma naraz jedno wnętrze. Wywołać PRZED
    /// podziałem na kwadraty (środek wychodzi z budynku pierwszy). Zwraca ścieżkę sceny albo null.</summary>
    public static string Wnetrze(Scene main, string nazwa, List<Transform> wezly, string folder, float wczytaj = 35f, float zwolnij = 80f)
    {
        return Wydziel(main, BraxCityZoneRegistry.InteriorSceneName(nazwa), wezly, wczytaj, zwolnij, folder, 0f, 0, true);
    }

    /// <summary>10.12 — BUDYNKI, KTÓRE PO KWADRATACH ZOSTAŁY W SCENIE GŁÓWNEJ (właściciel 21:26–21:42: „całą mechanikę robisz taką
    /// jak jest z Miasta Mistrzów”, „tam bryła uproszczona stoi z daleka… duże budynki wczytują środek, jak się podchodzi”).
    /// Pomiar APK 0a912b9: scena główna (zawsze wczytana) miała 21,1 mln trójkątów — budynek ze skryptami (drzwi lokali) leżący
    /// na granicy kwadratu jest niepodzielny i zostawał w niej w całości (nowe dzielnice 1,27 mln, muzeum 1,07 mln, pierzeje alej).
    /// Jak BraxChampionsPodzial: każdy taki budynek idzie do własnej sceny (wczytaj 150, zwolnij 280 → w praktyce 210), w scenie
    /// głównej zostaje jego kopia z daleka (do 60 tys. trójkątów). Bezpiecznie jak u nich: budynek, w którym coś jest wskazywane
    /// przez skrypty spoza niego albo który ma obiekty zawsze zostające (gracz, świat, windy, łodzie), ZOSTAJE w scenie głównej
    /// i jest wypisany w logu. Wywołać PO podziale na kwadraty. Zwraca liczbę wydzielonych budynków.</summary>
    public static int BudynkiOsobno(Scene main, string folder, params string[] nazwy)
    {
        var trz = Trzymane(main); int n = 0, zostaly = 0; long trojkaty = 0; var zajete = new HashSet<string>();
        foreach (var t in PoNazwach(main, nazwy))
        {
            if (!t || t.gameObject.scene != main) continue;
            string co = t.name;
            try
            {
                if (!Granice(t, out var b) || b.size.x > 220f || b.size.z > 220f) continue;   // budynek, nie dzielnica
                long tris = 0;
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh) for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) tris += mf.sharedMesh.GetIndexCount(s) / 3;
                if (tris < 20000) continue;                                                   // drobne zostają
                if (trz.Contains(t) || Przodek(t, trz) || MaZostajace(t))
                { zostaly++; Debug.Log("BRAXHORN_BUDYNEK_ZOSTAJE w scenie głównej (odwołania skryptów albo obiekty zawsze zostające): " + co + ", trójkątów " + tris); continue; }
                string baza = "x" + Mathf.RoundToInt(b.center.x).ToString(System.Globalization.CultureInfo.InvariantCulture) + "_z" + Mathf.RoundToInt(b.center.z).ToString(System.Globalization.CultureInfo.InvariantCulture), nazwa = baza;
                for (int dod = 2; !zajete.Add(nazwa); dod++) nazwa = baza + "_" + dod;
                if (Wydziel(main, BraxCityZoneRegistry.BuildingSceneName(nazwa), new List<Transform> { t }, 150f, 280f, folder, .5f, 60000) != null) { n++; trojkaty += tris; }
            }
            catch (Exception e) { Debug.LogWarning("DO POPRAWKI: budynek jako osobny obszar (" + co + "): " + e.Message); }
        }
        Debug.Log("BRAXHORN_BUDYNKI_OSOBNO ze sceny głównej: " + n + " budynków, " + trojkaty + " trójkątów; zostało w scenie głównej " + zostaly);
        return n;
    }

    static int KosztMb(List<Transform> wezly)
    {
        long bajty = 0; var siatki = new HashSet<Mesh>(); var tekstury = new HashSet<Texture>();
        foreach (var w in wezly)
        {
            if (!w) continue;
            foreach (var mf in w.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh && siatki.Add(mf.sharedMesh)) bajty += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mf.sharedMesh);
            foreach (var smr in w.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh && siatki.Add(smr.sharedMesh)) bajty += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(smr.sharedMesh);
            foreach (var r in w.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (!m) continue;
                    foreach (int id in m.GetTexturePropertyNameIDs())
                    {
                        var t = m.GetTexture(id);
                        if (!t || !tekstury.Add(t)) continue;
                        long px = (long)Mathf.Min(t.width, 2048) * Mathf.Min(t.height, 2048);
                        bajty += px * 6 / 10 / 2;   // 0,45 B/px × 4/3 ≈ 0,6 B/px; połowa (strumieniowanie mipmap)
                    }
                }
        }
        return (int)Mathf.Max(1, bajty / (1024 * 1024));
    }
}

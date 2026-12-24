using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// PAMIĘĆ TELEFONU: ostatni krok na gotowym, podzielonym świecie, tuż przed pakowaniem danych (24.12.2026, właściciel:
// „wyrzuca mnie z gry z powodu pamięci RAM", „nie możemy popsuć jakości gry ani grafiki", „przy tych dużych obiektach zawsze").
//
// POMIAR (APK #142, pliki danych rozebrane na części; zrzuty z moto g86 8 GB i Edge 60 Pro 12 GB). Gra ginie przy samym
// wczytywaniu sceny głównej, RSS 8358 MB na Edge 60 Pro. Tekstury policzone z plików 3275 MB, na zrzucie 3249-3380 MB.
//   1. ok. 1750 MB tekstur, których scena nie używa. Odwołanie do części pliku modelu (siatka, materiał, ruch z .glb/.fbx)
//      dopisuje do wczytania także główny obiekt tego pliku (Scriptable Build Pipeline, FilterReferencedObjectIDs: „add just
//      the main representation"), czyli cały model z oryginalnymi, nieskompresowanymi obrazami. Dlatego skompresowane kopie
//      (BRAX_GLB_TEXTURES) nic na telefonie nie dawały. Tu każda używana część dostaje własny plik, a model wypada z danych.
//   2. ok. 1335 MB siatek trzymanych podwójnie (Read/Write). Poza listą z Rozpoznaj gra ich nie czyta.
//   3. ok. 1270 MB używanych tekstur bez Mipmap Streaming (zawsze w całości).
//   4. Obrazy o bokach innych niż potęga dwójki (2048 x 1976) z mipmapami zostają bez kompresji: 21,5 MB zamiast 2,5.
//   5. Static Batching powtórzonych siatek: galeria 601 MB, z tego 262 MB to kopie tego samego kształtu (jeden regał 2122
//      razy). Unity 6, „Batch static meshes at build time": te same siatki łączone statycznie zabierają dużo pamięci. Te
//      obiekty mają materiały z GPU Instancing, więc karta rysuje jeden kształt wiele razy.
//   6. ok. 160 MB: shader glTFast w 30 kopiach (BraxContentBuild: jeden wspólny wpis, zmiana w ci_machines.py).
// Wygląd się nie zmienia: te same siatki, te same obrazy, z bliska pełna rozdzielczość.
//
// Dwa własne uruchomienia Unity (KrokSceny, KrokObrazy). #144 robił to w procesie pakowania, który po samej kontroli materiałów
// ma już 19 GB na maszynie z 16 GB RAM: maszyna straciła łączność i przepadła razem z logiem.
//
// Ten plik leży poza Assets. Etap danych wkłada go do kopii projektu na maszynie (ci_machines.py), więc zapisany świat
// zostaje ważny i nic nie buduje się od nowa. Przy następnej pełnej budowie działa tak samo.
public static class BraxChampionsPamiec
{
    const string Korzen = "Assets/PlayableGenerated/Mistrzowie/Pamiec";
    const string PlikPlanu = "Library/brax-pamiec-obrazy.txt";
    const int MinutTekstur = 60, Partia = 24, MinPikseli = 256 * 256;
    const int Strumien = 1, Kompresja = 2, Boki = 4;
    // Unity 6, „Introduction to GPU instancing": siatek poniżej 256 wierzchołków nie opłaca się tak rysować
    const int MinWierzcholkow = 256, MinPowtorzen = 4, MinZbednych = 10000;
    static readonly string[] Modele = { ".glb", ".gltf", ".fbx", ".bxmma", ".bxp4", ".bxh4", ".obj", ".dae", ".blend" };

    // scripts that read a mesh of the model in play (sails, decks that get their collider in play, the pool, the fire): the
    // meshes under them keep Read/Write. test_pamiec_danych compares this list with the scripts of the game.
    static readonly HashSet<string> Czytajace = new HashSet<string>(StringComparer.Ordinal)
        { "BraxGymPlayer", "BraxZagleV6", "BraxShipKit", "BraxIsolaWater", "BraxIsolaFX", "BraxhornBoxingHall" };

    sealed class Zapis { public string plik; public long nr; public Object zywy; }
    static readonly Dictionary<string, Zapis> kopie = new Dictionary<string, Zapis>();       // "model guid:id" -> its copy
    static readonly Dictionary<string, List<string>> wPliku = new Dictionary<string, List<string>>();
    static readonly HashSet<string> doOdczytu = new HashSet<string>();                       // meshes that must stay readable
    static readonly HashSet<string> siatkiProjektu = new HashSet<string>();                  // .asset files with meshes in use
    static readonly HashSet<string> obrazy = new HashSet<string>(), obrazySkryptow = new HashSet<string>(), obrazyInne = new HashSet<string>();
    static int numer, kopieSiatek, kopieMaterialow, kopieRuchow, przepiete, zostaly, rozpakowane, bezLaczenia;
    static long bezLaczeniaWierzcholki;

    static bool Model(string path) => !string.IsNullOrEmpty(path) && Modele.Any(m => path.EndsWith(m, StringComparison.OrdinalIgnoreCase));

    static string Klucz(Object o) =>
        o && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string g, out long id) ? g + ":" + id : null;

    static IEnumerable<T> Wszystkie<T>(Scene s) where T : Component =>
        s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));

    // ================================================================ the two processes
    const string Stan = "Library/brax-pamiec-stan.txt", Znak = "Library/brax-pamiec-gotowe.txt";

    /// <summary>both steps finished on this copy of the project; the packing asks (BraxChampionsBuild, -braxPakuj)</summary>
    public static bool Gotowe => File.Exists(Znak);

    static string[] Lista() => new[] { BraxChampionsExplorer.ScenePath }.Concat(BraxChampionsPodzial.Sceny()).ToArray();

    static DateTime start;
    static void Pomiar(string co) =>
        Debug.Log("BRAX_PAMIEC " + co + " t=" + (DateTime.UtcNow - start).TotalSeconds.ToString("F0") + " s, Unity " + ProcesMb() + " MB");

    static void Uruchom(string nazwa, Action krok)
    {
        start = DateTime.UtcNow;
        try { krok(); Pomiar(nazwa + " gotowe"); }
        catch (Exception e)
        {
            Debug.Log("BRAX_PAMIEC " + nazwa + " PRZERWANE: " + e.GetType().Name + ": " + e.Message);
            Debug.LogException(e);
            EditorApplication.Exit(1);
            throw;
        }
    }

    static void Zwolnij()
    {
        EditorUtility.UnloadUnusedAssetsImmediate();
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
    }

    // ================================================================ nothing may disappear (owner, 24.12.2026)
    // What a scene holds, counted when it is first opened and again from the saved file at the end: objects, components,
    // shapes with their size, materials with their shader, colliders, and every filled field of the scripts.
    static readonly Dictionary<string, long[]> spis = new Dictionary<string, long[]>();
    static readonly string[] NazwySpisu = { "obiekty", "włączone", "siatki", "wierzchołki", "kolidery", "materiały", "obrazy", "nazwy", "składniki", "pola skryptów" };
    const int Rownych = 8;                  // the first eight must be the same; a script may only add components and fields
    static string Opis(long[] x) => string.Join(" ", x.Select((v, i) => NazwySpisu[i] + "=" + v));
    static bool Brakuje(long[] przed, long[] po) => przed.Where((v, i) => i < Rownych ? po[i] != v : po[i] < v).Any();

    static long[] Spis(Scene s)
    {
        long obiekty = 0, widoczne = 0, skladniki = 0, siatki = 0, wierzcholki = 0, kolidery = 0, materialy = 0, obrazow = 0, pola = 0, podpis = 0;
        foreach (var t in Wszystkie<Transform>(s)) { obiekty++; if (t.gameObject.activeSelf) widoczne++; podpis += Skrot(t.name); }
        foreach (var c in Wszystkie<Component>(s))
        {
            if (!c) continue;
            skladniki++;
            var m = c is MeshFilter f ? f.sharedMesh : c is SkinnedMeshRenderer sk ? sk.sharedMesh : c is MeshCollider mc ? mc.sharedMesh : null;
            if (m) { siatki++; wierzcholki += m.vertexCount; podpis += Skrot(m.name); if (c is MeshCollider) kolidery++; }
            if (c is Renderer r)
                foreach (var x in r.sharedMaterials)
                    if (x)
                    {
                        materialy++; podpis += Skrot(x.name + "|" + (x.shader ? x.shader.name : ""));
                        foreach (var o in Obrazy(x)) { obrazow++; podpis += Skrot(o); }        // every image, by its file
                    }
            if (!(c is MonoBehaviour) && !(c is Animation)) continue;
            using (var so = new SerializedObject(c))
            {
                var it = so.GetIterator(); bool wejdz = true;
                while (it.Next(wejdz))
                {
                    wejdz = it.propertyType != SerializedPropertyType.String;
                    if (wejdz && it.isArray && it.arraySize > 0)
                    {
                        var e = it.GetArrayElementAtIndex(0).propertyType;
                        wejdz = e == SerializedPropertyType.ObjectReference || e == SerializedPropertyType.Generic || e == SerializedPropertyType.ManagedReference;
                    }
                    // the links to the prefab end with the unpacking; everything else a script points at must stay
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceInstanceIDValue == 0 ||
                        it.name == "m_CorrespondingSourceObject" || it.name == "m_PrefabInstance" || it.name == "m_PrefabAsset") continue;
                    // a file by its path (nothing is loaded), an object of the scene by itself; a dead link is not a loss
                    if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(it.objectReferenceInstanceIDValue)) || it.objectReferenceValue) pola++;
                }
            }
        }
        return new[] { obiekty, widoczne, siatki, wierzcholki, kolidery, materialy, obrazow, podpis, skladniki, pola };
    }

    static long Skrot(string t) { long h = 1469598103934665603L; foreach (char c in t) h = unchecked((h ^ c) * 1099511628211L); return h & 0xffffffffL; }

    static void NicNieZniknelo(string[] sceny)
    {
        var bledy = new List<string>();
        foreach (var p in sceny)
        {
            obrazyMaterialu.Clear();
            var zapisana = EditorSceneManager.OpenScene(p, OpenSceneMode.Single);
            var po = Spis(zapisana);
            foreach (var l in Wszystkie<Light>(zapisana).Where(ZaMocna))
                bledy.Add(Path.GetFileNameWithoutExtension(p) + " | lampa świeci na całe miasto: " + l.name + " " + l.intensity + " / " + l.range + " m");
            if (Brakuje(spis[p], po)) bledy.Add(Path.GetFileNameWithoutExtension(p) + " | przed: " + Opis(spis[p]) + " | po: " + Opis(po));
            else if (p == sceny[0]) Debug.Log("BRAX_PAMIEC scena główna po zapisie: " + Opis(po));
            OddajObrazy(false);
            Zwolnij();
        }
        foreach (var b in bledy) Debug.Log("BRAX_PAMIEC NIE TAK " + b);
        if (bledy.Count > 0) throw new InvalidDataException("sceny inne niż przed zmianą albo ze złymi lampami: " + bledy.Count + " z " + sceny.Length);
        Pomiar("nic nie zniknęło, sceny porównane " + sceny.Length);
    }

    // ================================================================ lamps that came in with the models
    // Owner, 24.12.2026 (photo of #147): the whole city white on one side and black on the other. PanoramaV2.glb carries eight
    // lamps of Blender (KHR_lights_punctual, 1176-4273 candela) and glTFast gives a lamp without a range 100 000 m. A street lamp
    // of the game has 2.6, so each of the eight lit every surface of the whole city over a thousand times too much.
    // The lamps stay where they are and get the power and the reach of the game's own lamps (per object the four nearest).
    const float NajwyzszaMoc = 8f, NajdluzszyZasieg = 120f;
    static readonly (string nazwa, float moc, float zasieg)[] LampyModeli =
        { ("Kaskada", 2.2f, 14f), ("Wnętrze Sky Lounge", 1.8f, 12f), ("Taras huśtawek", 1.6f, 12f) };
    static bool ZaMocna(Light l) => l.type != LightType.Directional && (l.intensity > NajwyzszaMoc || l.range > NajdluzszyZasieg);

    static void Lampy(Scene s)
    {
        foreach (var l in Wszystkie<Light>(s).Where(ZaMocna).ToArray())
        {
            string byla = l.intensity.ToString("F0") + " / " + l.range.ToString("F0") + " m";
            var w = LampyModeli.FirstOrDefault(x => l.name.StartsWith(x.nazwa, StringComparison.Ordinal));
            l.intensity = w.nazwa != null ? w.moc : 2f; l.range = w.nazwa != null ? w.zasieg : 14f;
            l.renderMode = LightRenderMode.ForceVertex; l.shadows = LightShadows.None;
            EditorUtility.SetDirty(l);
            Debug.Log("BRAX_PAMIEC lampa z modelu " + l.name + " | " + byla + " -> " + l.intensity.ToString("F1") + " / " + l.range.ToString("F0") + " m | " + s.name);
        }
    }

    /// <summary>process 1: the scenes</summary>
    public static void KrokSceny() => Uruchom("sceny", () =>
    {
        if (File.Exists(Znak)) File.Delete(Znak);
        if (File.Exists(Stan)) File.Delete(Stan);
        Wierzcholki();                                                      // stops in the first minute when it cannot be set
        var sceny = Lista();
        // Every scene is read before the first change: a mesh one scene only draws can be a floor in another one. The main
        // scene is read when it is opened for its change: opening it costs the editor 14 GB, so it is opened once.
        for (int i = 1; i < sceny.Length; i++)
        {
            var s = EditorSceneManager.OpenScene(sceny[i], OpenSceneMode.Single);
            spis[sceny[i]] = Spis(s);
            Rozpoznaj(s);
            Zwolnij();
        }
        Pomiar("obszary przeczytane " + (sceny.Length - 1) + ", siatki do odczytu w grze " + doOdczytu.Count);
        for (numer = 0; numer < sceny.Length; numer++)
        {
            var s = EditorSceneManager.OpenScene(sceny[numer], OpenSceneMode.Single);
            if (numer == 0) { spis[sceny[0]] = Spis(s); Pomiar("scena główna otwarta, " + Opis(spis[sceny[0]])); Rozpoznaj(s); }
            Przepnij(s);
            Lampy(s);
            if (numer == 0) Pomiar("scena główna przepięta");
            Powtorzone(s);
            AssetDatabase.SaveAssets();                                     // the copies get their ids before the scene points at them
            EditorSceneManager.MarkSceneDirty(s);
            if (!EditorSceneManager.SaveScene(s)) throw new IOException("BRAX_PAMIEC scena niezapisana: " + sceny[numer]);
            foreach (var z in kopie.Values)
            {
                if (z.zywy && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(z.zywy, out string _, out long id)) z.nr = id;
                z.zywy = null;
            }
            obrazyMaterialu.Clear();
            OddajObrazy(numer == 0);
            if (numer == 0) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Zwolnij();
            Pomiar("scena " + (numer + 1) + "/" + sceny.Length + " " + Path.GetFileNameWithoutExtension(sceny[numer]));
        }
        Debug.Log("BRAX_PAMIEC modele: siatki=" + kopieSiatek + " materiały=" + kopieMaterialow + " ruchy=" + kopieRuchow + " odwołania=" + przepiete +
                  " bez zmian=" + zostaly + " instancje=" + rozpakowane);
        Debug.Log("BRAX_PAMIEC powtórzone siatki rysowane przez GPU Instancing: obiekty=" + bezLaczenia + " zbędne wierzchołki=" + bezLaczeniaWierzcholki);
        if (kopieSiatek == 0) throw new InvalidDataException("żadna siatka modelu nie dostała kopii");
        AssetDatabase.SaveAssets();
        NicNieZniknelo(sceny);
        File.WriteAllLines(Stan, Wiersze("D", doOdczytu).Concat(Wiersze("S", siatkiProjektu)).Concat(Wiersze("O", obrazy))
            .Concat(Wiersze("K", obrazySkryptow)).Concat(Wiersze("I", obrazyInne)));
    });

    /// <summary>process 2: the project's own meshes and the images, then the check</summary>
    public static void KrokObrazy() => Uruchom("obrazy", () =>
    {
        if (!File.Exists(Stan)) throw new FileNotFoundException("brak wyniku kroku scen", Stan);
        foreach (var w in File.ReadAllLines(Stan))
        {
            string v = w.Substring(2);
            (w[0] == 'D' ? doOdczytu : w[0] == 'S' ? siatkiProjektu : w[0] == 'O' ? obrazy : w[0] == 'K' ? obrazySkryptow : obrazyInne).Add(v);
        }
        try
        {
            SiatkiProjektu();
            Pomiar("siatki projektu");
            Tekstury();
            Kontrola(Lista());
        }
        finally { if (File.Exists(PlikPlanu)) File.Delete(PlikPlanu); plan = null; }
        AssetDatabase.SaveAssets();
        File.WriteAllText(Znak, DateTime.UtcNow.ToString("u"));
    });

    static IEnumerable<string> Wiersze(string znak, IEnumerable<string> z) =>
        z.Where(x => !string.IsNullOrEmpty(x)).OrderBy(x => x, StringComparer.Ordinal).Select(x => znak + "\t" + x);

    // ================================================================ vertex data
    // Unity packs the vertex channels of a mesh without Read/Write into half precision (Player Settings, Vertex Compression).
    // The default also packs UV0: the project lays its streets and walls in metres, half precision would shift those
    // textures. Only normals and tangents are packed (a quarter less memory, the light is the same); positions and every UV
    // stay in full precision. Bit = the vertex channel (position 0, normal 1, tangent 2, colour 3, UV0 4 ...).
    static void Wierzcholki()
    {
        const int normalneStyczne = 1 << 1 | 1 << 2;
        var ustawienia = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault(x => x is PlayerSettings);
        if (!ustawienia) throw new InvalidOperationException("BRAX_PAMIEC brak PlayerSettings");
        using (var so = new SerializedObject(ustawienia))
        {
            var p = so.FindProperty("VertexChannelCompressionMask");
            if (p == null) throw new InvalidOperationException("BRAX_PAMIEC brak VertexChannelCompressionMask");
            int przed = p.intValue;
            p.intValue = normalneStyczne;
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Update();
            if (so.FindProperty("VertexChannelCompressionMask").intValue != normalneStyczne) throw new InvalidOperationException("BRAX_PAMIEC maska wierzchołków bez zmian");
            Debug.Log("BRAX_PAMIEC kompresja wierzchołków " + przed + " -> " + normalneStyczne + " (normalne i styczne, UV pełne)");
        }
        EditorUtility.SetDirty(ustawienia);
        AssetDatabase.SaveAssets();
    }

    // ================================================================ which meshes must stay readable
    // Unity 6, Mesh.isReadable: a collider needs it for a negative scale, a skewed transform or its own cooking options;
    // particles read their mesh; and every mesh a script reads or gives to a new collider in play.
    static bool Prosty(Transform t)
    {
        var m = t.localToWorldMatrix;
        Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
        if (Vector3.Dot(Vector3.Cross(x, y), z) <= 0f) return false;
        x.Normalize(); y.Normalize(); z.Normalize();
        return Mathf.Abs(Vector3.Dot(x, y)) < .001f && Mathf.Abs(Vector3.Dot(x, z)) < .001f && Mathf.Abs(Vector3.Dot(y, z)) < .001f;
    }

    static void Zostaw(Mesh m) { var k = Klucz(m); if (k != null) doOdczytu.Add(k); }

    static void Rozpoznaj(Scene s)
    {
        const MeshColliderCookingOptions zwykle = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning |
            MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;
        foreach (var c in Wszystkie<MeshCollider>(s))
            if (c.sharedMesh && (c.cookingOptions != zwykle || !Prosty(c.transform))) Zostaw(c.sharedMesh);
        foreach (var g in Wszystkie<MonoBehaviour>(s))
        {
            if (!g || !Czytajace.Contains(g.GetType().Name)) continue;
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh) Zostaw(r.sharedMesh);
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) Zostaw(f.sharedMesh);
        }
        foreach (var p in Wszystkie<ParticleSystemRenderer>(s))
        {
            if (p.mesh) Zostaw(p.mesh);
            var ps = p.GetComponent<ParticleSystem>();
            if (ps && ps.shape.mesh) Zostaw(ps.shape.mesh);
        }
    }

    // ================================================================ parts of model files as files of their own
    // A container per model and per the first scene that uses the part: loading any part of an asset loads the asset, so the
    // main scene must not carry what only a building uses. The head is an empty mesh named as the file; the copies keep their
    // own names (the game finds sand, lamps and clips by name). A folder per scene = a bundle per scene (BraxContentBuild).
    static string Pojemnik(string guid)
    {
        string folder = Korzen + (numer == 0 ? "Miasto" + (Convert.ToInt32(guid.Substring(0, 1), 16) & 3) : numer.ToString("00"));
        return folder + "/" + guid + "_" + numer + ".asset";
    }

    static T Kopia<T>(T o) where T : Object
    {
        if (!o) return o;
        string zrodlo = AssetDatabase.GetAssetPath(o);
        if (!Model(zrodlo)) return o;
        if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string guid, out long id)) { zostaly++; return o; }
        string klucz = guid + ":" + id;
        if (kopie.TryGetValue(klucz, out var jest))
        {
            if (!jest.zywy) Wczytaj(jest.plik);
            if (jest.zywy is T gotowa && gotowa) { przepiete++; return gotowa; }
            throw new InvalidDataException("BRAX_PAMIEC kopia zniknęła: " + zrodlo + " " + o.name);
        }
        Object n;
        if (o is Mesh m)
        {
            n = Object.Instantiate(m);
            if (!doOdczytu.Contains(klucz)) BezOdczytu((Mesh)n);
            kopieSiatek++;
        }
        else if (o is Material mat) { n = new Material(mat); if (++kopieMaterialow % 8 == 0) OddajObrazy(false); }
        else if (o is AnimationClip klip) { n = Object.Instantiate(klip); kopieRuchow++; }
        else return o;
        n.name = o.name;
        n.hideFlags = HideFlags.None;
        string plik = Pojemnik(guid);
        if (!wPliku.TryGetValue(plik, out var lista))
        {
            BraxChampionsMeshBatch.Folder(Path.GetDirectoryName(plik).Replace('\\', '/'));
            AssetDatabase.CreateAsset(new Mesh { name = Path.GetFileNameWithoutExtension(plik) }, plik);
            wPliku[plik] = lista = new List<string>();
        }
        AssetDatabase.AddObjectToAsset(n, plik);
        kopie[klucz] = new Zapis { plik = plik, zywy = n };
        lista.Add(klucz);
        przepiete++;
        return (T)n;
    }

    static void Wczytaj(string plik)
    {
        var poNumerze = wPliku[plik].Select(k => kopie[k]).Where(z => !z.zywy).ToDictionary(z => z.nr);
        foreach (var x in AssetDatabase.LoadAllAssetsAtPath(plik))
            if (x && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(x, out string _, out long nr) && poNumerze.TryGetValue(nr, out var z)) z.zywy = x;
    }

    static void BezOdczytu(Mesh m)
    {
        using (var so = new SerializedObject(m))
        {
            var p = so.FindProperty("m_IsReadable");
            if (p == null || !p.boolValue) return;
            p.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(m);
    }

    // The names of a material's images, read from its saved slots. Material.GetTexture would load every one of them, and an
    // editor without a graphics card unpacks ASTC to RGBA32: #146 went from 4.6 to 39 GB in six minutes and was killed.
    static readonly Dictionary<int, string[]> obrazyMaterialu = new Dictionary<int, string[]>();
    static void Obrazy(Material m, HashSet<string> zbior) { if (m) foreach (var p in Obrazy(m)) zbior.Add(p); }
    static string[] Obrazy(Material m)
    {
        if (!obrazyMaterialu.TryGetValue(m.GetInstanceID(), out var nazwy))
        {
            var lista = new List<string>();
            using (var so = new SerializedObject(m))
            {
                var sloty = so.FindProperty("m_SavedProperties.m_TexEnvs");
                if (sloty == null) throw new InvalidDataException("materiał bez listy obrazów: " + m.name);
                for (int i = 0; i < sloty.arraySize; i++)
                {
                    var t = sloty.GetArrayElementAtIndex(i).FindPropertyRelative("second.m_Texture");
                    if (t == null) throw new InvalidDataException("materiał z nieznanym slotem obrazu: " + m.name);
                    if (t.objectReferenceInstanceIDValue == 0) continue;
                    string p = AssetDatabase.GetAssetPath(t.objectReferenceInstanceIDValue);
                    if (!string.IsNullOrEmpty(p)) lista.Add(p);
                }
            }
            obrazyMaterialu[m.GetInstanceID()] = nazwy = lista.ToArray();
        }
        return nazwy;
    }

    /// <summary>MB this Unity process holds, in RAM and in swap (Unity's own counter leaves part of it out)</summary>
    static long ProcesMb()
    {
        long kb = 0;
        if (File.Exists("/proc/self/status"))
            foreach (var l in File.ReadLines("/proc/self/status"))
                if (l.StartsWith("VmRSS:", StringComparison.Ordinal) || l.StartsWith("VmSwap:", StringComparison.Ordinal))
                    kb += long.Parse(l.Substring(l.IndexOf(':') + 1).Replace("kB", "").Trim());
        return kb >> 10;
    }

    // Images Unity loaded on its own (copying a material does) are given back at once; the scene keeps only their names.
    static long progObrazow = 9000;
    static void OddajObrazy(bool zawsze)
    {
        if (!zawsze && ProcesMb() < progObrazow) return;
        int n = 0; long przed = ProcesMb();
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
        {
            if (!t || !EditorUtility.IsPersistent(t) || EditorUtility.IsDirty(t)) continue;
            if (!AssetDatabase.GetAssetPath(t).StartsWith("Assets/", StringComparison.Ordinal)) continue;
            Resources.UnloadAsset(t);
            n++;
        }
        long mb = ProcesMb();
        progObrazow = Math.Max(9000, mb + 2000);
        if (n > 0) Pomiar("oddane obrazy " + n + ", było " + przed + " MB");
        if (mb > 20000 && !rozpisane) { rozpisane = true; Rozpisz(); }
    }

    // More than 20 GB with the images given back: the log says what holds it.
    static bool rozpisane;
    static void Rozpisz()
    {
        foreach (var g in Resources.FindObjectsOfTypeAll<Object>().Where(o => o).GroupBy(o => o.GetType().Name)
            .Select(g => (typ: g.Key, ile: g.Count(), mb: g.Sum(o => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o)) >> 20))
            .OrderByDescending(x => x.mb).Take(12))
            Debug.Log("BRAX_PAMIEC w pamięci " + g.typ + " " + g.ile + " szt. " + g.mb + " MB");
    }

    static void Przepnij(Scene s)
    {
        foreach (var t in Wszystkie<Transform>(s).ToArray())
            if (t && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
            {
                PrefabUtility.UnpackPrefabInstance(t.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                rozpakowane++;
            }
        var skladniki = Wszystkie<Component>(s).ToArray();
        int nr = 0, co = Math.Max(5000, skladniki.Length / 10);
        foreach (var c in skladniki)
        {
            if (++nr % 64 == 0) OddajObrazy(false);
            if (nr % co == 0) Pomiar("przepięte " + nr + "/" + skladniki.Length);
            if (!c || c is Transform) continue;
            if (c is MeshFilter f)
            {
                if (f.sharedMesh) { var n = Kopia(f.sharedMesh); if (n != f.sharedMesh) f.sharedMesh = n; Projektu(n); }
                continue;
            }
            if (c is MeshCollider mc)
            {
                if (mc.sharedMesh) { var n = Kopia(mc.sharedMesh); if (n != mc.sharedMesh) mc.sharedMesh = n; Projektu(n); }
                continue;
            }
            if (c is Collider || c is Rigidbody || c is AudioSource || c is LODGroup) continue;
            if (c is Renderer r)
            {
                bool zwykly = r is MeshRenderer || r is SkinnedMeshRenderer;
                if (r is SkinnedMeshRenderer sk && sk.sharedMesh) { var n = Kopia(sk.sharedMesh); if (n != sk.sharedMesh) sk.sharedMesh = n; Projektu(n); }
                var mats = r.sharedMaterials; bool zmiana = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    var n = Kopia(mats[i]);
                    if (n != mats[i]) { mats[i] = n; zmiana = true; }
                    Obrazy(n, zwykly ? obrazy : obrazyInne);
                }
                if (zmiana) r.sharedMaterials = mats;
                if (zwykly) continue;
            }
            Pola(c);
        }
        if (RenderSettings.skybox) Obrazy(RenderSettings.skybox, obrazyInne);
    }

    static void Projektu(Mesh m)
    {
        string p = AssetDatabase.GetAssetPath(m);
        if (!string.IsNullOrEmpty(p) && p.EndsWith(".asset", StringComparison.Ordinal) && !p.StartsWith(Korzen, StringComparison.Ordinal)) siatkiProjektu.Add(p);
    }

    // scripts, animations, particles, lights: every saved reference (lamps, screens and clips are switched through them)
    static void Pola(Component c)
    {
        using (var so = new SerializedObject(c))
        {
            var it = so.GetIterator(); bool wejdz = true, zmiana = false;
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
                // by its number first: asking for the object itself would load an image
                int nrObiektu = it.objectReferenceInstanceIDValue;
                string plik = nrObiektu == 0 ? null : AssetDatabase.GetAssetPath(nrObiektu);
                if (string.IsNullOrEmpty(plik)) continue;                       // nothing, or an object of the scene
                if (AssetImporter.GetAtPath(plik) is TextureImporter) { obrazyInne.Add(plik); continue; }
                var v = it.objectReferenceValue;
                if (!v || v is Texture) continue;
                Object n = v is Mesh m ? Kopia(m) : v is Material mat ? Kopia(mat) : v is AnimationClip k ? (Object)Kopia(k) : v;
                if (n is Material nm) Obrazy(nm, obrazySkryptow);
                if (n == v) continue;
                it.objectReferenceValue = n;
                zmiana = true;
            }
            if (zmiana) so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ================================================================ repeated shapes: drawn many times, kept once
    static void Powtorzone(Scene s)
    {
        var grupy = new Dictionary<(Mesh siatka, Material material, int ile), List<GameObject>>();
        foreach (var r in Wszystkie<MeshRenderer>(s))
        {
            if ((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) == 0) continue;
            var f = r.GetComponent<MeshFilter>();
            var m = f ? f.sharedMesh : null;
            if (!m || m.vertexCount < MinWierzcholkow) continue;
            var mats = r.sharedMaterials;
            if (mats.Length == 0 || mats.Any(x => !x || !x.enableInstancing)) continue;     // only where the phone already instances
            var klucz = (m, mats[0], mats.Length);
            if (!grupy.TryGetValue(klucz, out var lista)) grupy[klucz] = lista = new List<GameObject>();
            lista.Add(r.gameObject);
        }
        foreach (var g in grupy)
        {
            long zbedne = (long)(g.Value.Count - 1) * g.Key.siatka.vertexCount;
            if (g.Value.Count < MinPowtorzen || zbedne < MinZbednych) continue;
            foreach (var o in g.Value)
                GameObjectUtility.SetStaticEditorFlags(o, GameObjectUtility.GetStaticEditorFlags(o) & ~StaticEditorFlags.BatchingStatic);
            bezLaczenia += g.Value.Count; bezLaczeniaWierzcholki += zbedne;
        }
    }

    // ================================================================ meshes built by the project (.asset): no second copy
    static void SiatkiProjektu()
    {
        int zmienione = 0, zostawione = 0, nr = 0; long bajty = 0;
        foreach (string p in siatkiProjektu.OrderBy(x => x, StringComparer.Ordinal))
        {
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>())
            {
                if (doOdczytu.Contains(Klucz(m) ?? "")) { zostawione++; continue; }
                using (var so = new SerializedObject(m)) if (!(so.FindProperty("m_IsReadable")?.boolValue ?? false)) continue;
                bajty += (long)m.vertexCount * 44;
                BezOdczytu(m);
                zmienione++;
            }
            if (++nr % 200 == 0) { AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); }
        }
        AssetDatabase.SaveAssets();
        EditorUtility.UnloadUnusedAssetsImmediate();
        Debug.Log("BRAX_PAMIEC siatki projektu bez drugiej kopii " + zmienione + " (ok. " + (bajty >> 20) + " MB), do odczytu zostają " + zostawione);
    }

    // ================================================================ textures: compressed and streamed
    static bool Nieskompresowana(TextureFormat f) =>
        f == TextureFormat.RGBA32 || f == TextureFormat.ARGB32 || f == TextureFormat.RGB24 || f == TextureFormat.BGRA32;

    static long Rozmiar(Texture2D t) =>
        (long)(t.width * (double)t.height * (Nieskompresowana(t.format) ? (t.format == TextureFormat.RGB24 ? 3.0 : 4.0) : .45) * 4 / 3);

    static bool PotegaDwojki(int n) => n > 0 && (n & (n - 1)) == 0;

    // the owner's pictures, signs and flags, the player, and what a rule of the project keeps out of streaming on purpose
    // (9.11: "phone showed blocky/black murals"): always whole. Compressed ones stay as they are.
    static readonly string[] ZawszeOstre = { "wlasciciel", "mural", "owner", "szyld", "logo", "/e1/", "plakat", "/flagi", "plansze", "/grafiki/", "reklam",
        "tablica", "/player/", "arenatrophies", "wawerflora/", "grass_bermuda" };
    static readonly string[] BezZmian = { "morze_szum", "grass-soil-mask" };              // maps of numbers, not pictures

    static bool Zawiera(string p, string[] lista) => lista.Any(x => p.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0);

    static void Tekstury()
    {
        var t0 = DateTime.UtcNow;
        var lista = new List<(string p, int co, long rozmiar)>();
        var pliki = new List<string>();
        int nr = 0;
        foreach (string p in obrazy.Concat(obrazySkryptow).Distinct().Where(x => !string.IsNullOrEmpty(x) && !Model(x) && !obrazyInne.Contains(x) && !Zawiera(x, BezZmian)))
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (!t) continue;
            // the numbers are taken and the image goes back at once: unpacked it is up to 85 MB
            int w = t.width, h = t.height; bool pomin = t.mipmapCount <= 1 || t.filterMode == FilterMode.Point || (long)w * h < MinPikseli;
            bool strumien = t.streamingMipmaps, surowa = Nieskompresowana(t.format); long rozmiar = Rozmiar(t);
            Resources.UnloadAsset(t);
            if (++nr % 500 == 0) Pomiar("obrazy sprawdzone " + nr);
            if (pomin) continue;
            // Unity 6, Mipmap Streaming: a texture no renderer shows stays at its smallest level, so only those on meshes
            int co = obrazy.Contains(p) && !strumien && !Zawiera(p, ZawszeOstre) ? Strumien : 0;
            if (surowa) co |= Kompresja | (PotegaDwojki(w) && PotegaDwojki(h) ? 0 : Boki);
            if (co == 0) continue;
            if (AssetImporter.GetAtPath(p) is TextureImporter imp)
            {
                if (imp.textureType == TextureImporterType.Default || imp.textureType == TextureImporterType.NormalMap) lista.Add((p, co, rozmiar));
            }
            else if ((co & Kompresja) != 0 && p.EndsWith(".asset", StringComparison.Ordinal)) pliki.Add(p);
        }
        lista.Sort((a, b) => b.rozmiar.CompareTo(a.rozmiar));                       // the biggest first: the time is limited
        EditorUtility.UnloadUnusedAssetsImmediate();
        // Applied by the project's last import rule (BraxChampionsGlbOsobnoImport), never written into a .meta: a changed .meta
        // would import every model that uses the image again (glTFast, DependsOnSourceAsset).
        File.WriteAllLines(PlikPlanu, lista.Select(x => x.co + "\t" + x.p));
        plan = null;
        int zrobione = 0;
        for (int i = 0; i < lista.Count; i += Partia)
        {
            if ((DateTime.UtcNow - t0).TotalMinutes > MinutTekstur)
            {
                BraxBuildQuality.Warn("DO POPRAWKI BRAX_PAMIEC tekstury: koniec czasu, bez zmian zostaje " + (lista.Count - i) + " najmniejszych");
                break;
            }
            var czesc = lista.Skip(i).Take(Partia).ToArray();
            AssetDatabase.StartAssetEditing();
            try { foreach (var x in czesc) AssetDatabase.ImportAsset(x.p, ImportAssetOptions.ForceUpdate); }
            finally { AssetDatabase.StopAssetEditing(); }
            zrobione += czesc.Length;
            EditorUtility.UnloadUnusedAssetsImmediate();
            if (i / Partia % 5 == 4) Pomiar("obrazy przerobione " + zrobione + "/" + lista.Count);
        }
        int nadal = 0, bezStrumienia = 0; long przed = lista.Take(zrobione).Sum(x => x.rozmiar), po = 0;
        foreach (var x in lista.Take(zrobione))
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(x.p);
            if (!t) throw new InvalidDataException("BRAX_PAMIEC obraz zniknął po imporcie: " + x.p);
            po += Rozmiar(t);
            if (Nieskompresowana(t.format) && ++nadal <= 40) Debug.LogWarning("BRAX_PAMIEC nadal bez kompresji " + x.p + " " + t.width + "x" + t.height + " " + t.format);
            if ((x.co & Strumien) != 0 && !t.streamingMipmaps) bezStrumienia++;
            Resources.UnloadAsset(t);
        }
        EditorUtility.UnloadUnusedAssetsImmediate();
        int wAssetach = pliki.Count(Asset);
        Debug.Log("BRAX_PAMIEC tekstury " + zrobione + "/" + lista.Count + " pełny rozmiar " + (przed >> 20) + " -> " + (po >> 20) + " MB, nadal bez kompresji " + nadal +
                  ", nadal bez streamingu " + bezStrumienia + ", zapisane w .asset " + wAssetach + "/" + pliki.Count + " t=" + (DateTime.UtcNow - t0).TotalSeconds.ToString("F0") + " s");
        if (zrobione > 0 && nadal * 2 > lista.Take(zrobione).Count(x => (x.co & Kompresja) != 0))
            BraxBuildQuality.Warn("DO POPRAWKI BRAX_PAMIEC reguła importu nie zadziałała: " + nadal + " obrazów nadal bez kompresji");
    }

    static Dictionary<string, int> plan;
    // called by BraxChampionsGlbOsobnoImport after every other rule (order 1000); without a plan it changes nothing
    public static void Import(TextureImporter t, string p)
    {
        if (plan == null)
        {
            plan = new Dictionary<string, int>(StringComparer.Ordinal);
            if (File.Exists(PlikPlanu))
                foreach (var w in File.ReadAllLines(PlikPlanu)) { int i = w.IndexOf('\t'); if (i > 0) plan[w.Substring(i + 1)] = int.Parse(w.Substring(0, i)); }
        }
        if (!plan.TryGetValue(p.Replace('\\', '/'), out int co)) return;
        if ((co & Strumien) != 0) t.streamingMipmaps = true;
        if ((co & Kompresja) == 0) return;
        // Mipmaps and compression together need sides that are powers of two. Up, never down: no detail is lost.
        if ((co & Boki) != 0) t.npotScale = TextureImporterNPOTScale.ToLarger;
        if (t.textureCompression == TextureImporterCompression.Uncompressed) t.textureCompression = TextureImporterCompression.CompressedHQ;
        var a = t.GetPlatformTextureSettings("Android");
        if (!a.overridden) a.maxTextureSize = t.maxTextureSize;
        if (!a.overridden || !a.format.ToString().StartsWith("ASTC", StringComparison.Ordinal)) a.format = TextureImporterFormat.ASTC_4x4;
        a.name = "Android"; a.overridden = true;
        a.textureCompression = TextureImporterCompression.CompressedHQ; a.compressionQuality = 50;
        t.SetPlatformTextureSettings(a);
    }

    // a texture the project saved as an .asset (the quads' maps, 16 MB each): made readable, compressed, closed again
    static bool Asset(string p)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        if (!t || !PotegaDwojki(t.width) || !PotegaDwojki(t.height)) return false;
        bool byla = t.isReadable; int w = t.width, h = t.height, mip = t.mipmapCount;
        try
        {
            if (!byla)
            {
                Odczyt(t, true);
                AssetDatabase.SaveAssetIfDirty(t);
                Resources.UnloadAsset(t);
                t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (!t || !t.isReadable) return false;
            }
            var kopia = Object.Instantiate(t);
            EditorUtility.CompressTexture(kopia, TextureFormat.ASTC_4x4, TextureCompressionQuality.Normal);
            long bajty = 0;
            for (int i = 0; i < mip; i++) bajty += (long)((Math.Max(1, w >> i) + 3) / 4) * ((Math.Max(1, h >> i) + 3) / 4) * 16;
            bool ok = kopia.format == TextureFormat.ASTC_4x4 && kopia.width == w && kopia.height == h && kopia.mipmapCount == mip && kopia.GetRawTextureData().LongLength == bajty;
            if (ok) { string nazwa = t.name; EditorUtility.CopySerialized(kopia, t); t.name = nazwa; }
            Object.DestroyImmediate(kopia);
            return ok;
        }
        catch (Exception e) { Debug.LogWarning("BRAX_PAMIEC " + p + ": " + e.Message); return false; }
        finally
        {
            if (t) { Odczyt(t, byla); AssetDatabase.SaveAssetIfDirty(t); }
        }
    }

    static void Odczyt(Texture2D t, bool wlacz)
    {
        using (var so = new SerializedObject(t)) { so.FindProperty("m_IsReadable").boolValue = wlacz; so.ApplyModifiedPropertiesWithoutUndo(); }
        EditorUtility.SetDirty(t);
    }

    // The one thing that decides: no scene may still pull a whole model file in. Named in the log, never silent.
    static void Kontrola(string[] sceny)
    {
        var modele = AssetDatabase.GetDependencies(sceny, false).Where(Model).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var posrednio = AssetDatabase.GetDependencies(sceny, true).Where(Model).Except(modele).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        long mb = modele.Concat(posrednio).Where(File.Exists).Sum(x => new FileInfo(x).Length) >> 20;
        Debug.Log("BRAX_PAMIEC pliki modeli nadal w danych: wprost " + modele.Length + ", przez inne pliki " + posrednio.Length + " (" + mb + " MB)");
        foreach (var x in modele.Take(60)) Debug.Log("BRAX_PAMIEC nadal wprost " + x);
        foreach (var x in posrednio.Take(60)) Debug.Log("BRAX_PAMIEC nadal przez inny plik " + x);
        if (modele.Length > 60) BraxBuildQuality.Warn("DO POPRAWKI BRAX_PAMIEC sceny nadal trzymają " + modele.Length + " plików modeli");
    }
}

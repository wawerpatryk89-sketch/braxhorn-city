using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// STAJNIA PRL - the owner's own cars made with GPT (owner 2.12.2026 22:05 "kolejne samochody, które są zaakceptowane";
/// 22:44 "te auta mają wejść tak, jak teraz wyglądają"): the pack pojazdy_stajnia_01 - each car one .glb as he made it
/// (unity-tools/mistrzowie/klasyki/gpt/auto_gpt_do_gry.py: his body lighter with his colour and shape baked from his full
/// model, his wheels, his glass, his doors on their hinges; front +z, real metres, tyres on y = 0) and its far LOD.
/// Nothing is modelled or painted here: the car is placed, lit as the hall, set on the floor at its real length x K, and
/// made driveable with his own wheels (each wheel's node rolls, the front ones steer) and his own driver's door (its hinge
/// and the axis of his door animation, read by katalog_stajni.py into auta.json).
/// Its size: his cars are taller and wider than the pattern car at its real length (GPT's shape). The shape stays his; the
/// catalogue's length is the one that gives the car the pattern's real volume (auta.json "skala", 0.85-1), so the roof is
/// where it should be beside a person.
/// </summary>
public static class BraxChampionsStajniaAuta
{
    public const string Paczka = "pojazdy_stajnia_01";
    static float K => BraxClaudeOsiedle.K;

    [Serializable] sealed class Auto
    {
        public string plik, nazwa, wzor, drzwi;
        public float dlugosc, szerokosc, wysokosc, dach, skala, rozstawOsi, vmax, srednicaKola;
        public string[] kola, kolaPrzod;
        public float[] drzwiOs;
        public bool silnikTyl, kierowcaLewy;
        public int trojkaty, trojkatyLod1, trojkatyLod2;
    }
    [Serializable] sealed class Katalog { public string cel; public Auto[] auta; }

    /// <summary>5.12 (owner, APK 88: "w stajni auta jak się rysują, to opony są przez pewien czas źle narysowane, dopiero jak
    /// podejdę pod auto, opona się pokazuje"): the far level (_lod1, every part decimated to a quarter in Blender) had its own
    /// wheels cut down too - and they never rolled or steered. The far level now shows the full car's own four wheels (the
    /// same renderers as the near level, the ones that roll) and hides its decimated ones. Only when all four are found in
    /// both models; otherwise the level stays as it was (warned).</summary>
    static Renderer[] KolaZPelnego(Auto a, GameObject pelny, GameObject daleki)
    {
        var wszystkie = daleki.GetComponentsInChildren<Renderer>(true);
        if (a.kola == null || a.kola.Length != 4) return wszystkie;
        var bliskie = pelny.GetComponentsInChildren<Transform>(true);
        var dalekie = daleki.GetComponentsInChildren<Transform>(true);
        var kolaBliskie = new List<Renderer>(); var kolaDalekie = new List<Transform>();
        foreach (var nazwa in a.kola)
        {
            var kb = bliskie.FirstOrDefault(t => t && t.name == nazwa);
            var kd = dalekie.FirstOrDefault(t => t && t.name == nazwa);
            var rb = kb ? kb.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (!kb || !kd || rb.Length == 0)
            {
                BraxBuildQuality.Warn("DO POPRAWKI STAJNIA_AUTO_LOD1_KOLA " + a.nazwa + ": wheel " + nazwa + " not found in both models - the far level keeps its own wheels");
                return wszystkie;
            }
            kolaBliskie.AddRange(rb); kolaDalekie.Add(kd);
        }
        foreach (var ukryj in kolaDalekie) ukryj.gameObject.SetActive(false);
        return wszystkie.Where(x => !kolaDalekie.Any(k => x.transform.IsChildOf(k))).Concat(kolaBliskie).ToArray();
    }

    static string Lista => BraxMiastoAssety.Baza + Paczka + "/auta.json";
    public static bool Jest => BraxMiastoAssety.Jest(Paczka) && File.Exists(Lista);
    public static int Postawione, Jezdne, Trojkaty;
    static Katalog kat;
    static Katalog Kat()
    {
        if (kat != null) return kat;
        if (!File.Exists(Lista)) return null;
        kat = JsonUtility.FromJson<Katalog>(File.ReadAllText(Lista));
        return kat;
    }
    static Auto A(string plik) => Kat()?.auta?.FirstOrDefault(x => x.plik == plik);

    // the interiors' Poly Haven maps are one file for all the cars (_tekstury/_wspolne/): imported before any car's .glb, and
    // each .glb imported again after them once, so glTFast binds the project's compressed textures (BraxMiastoAssety.Model
    // does the same for the car's own folder)
    static bool wspolneGotowe;
    static readonly HashSet<string> odswiezone = new HashSet<string>();
    static void Wspolne(string glb)
    {
        string dir = BraxMiastoAssety.Baza + Paczka + "/_tekstury/_wspolne";
        if (!Directory.Exists(dir)) return;
        if (!wspolneGotowe) { AssetDatabase.ImportAsset(dir, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport); wspolneGotowe = true; }
        if (File.Exists(glb) && odswiezone.Add(glb)) AssetDatabase.ImportAsset(glb, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
    }

    /// <summary>True when the pack lists this car (the bunker's rows name both packs' vehicles).</summary>
    public static bool Ma(string plik) => A(plik) != null;
    /// <summary>The car's size in real metres (length, width) - the bunker's bays are laid by it; zero without the pack.</summary>
    public static Vector2 Wymiar(string plik) { var a = A(plik); return a == null ? Vector2.zero : new Vector2(a.dlugosc, a.szerokosc); }

    static void Swiatlo(GameObject car)
    {
        var done = new HashSet<Material>();
        foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m && done.Add(m) && m.HasProperty("_SkyColor")) BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls);
    }

    static Bounds Granice(IEnumerable<Renderer> rendery)
    {
        Bounds b = new Bounds(); bool jest = false;
        foreach (var r in rendery)
        {
            if (!r) continue;
            if (!jest) { b = r.bounds; jest = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    /// <summary>The owner's car at p (nominal metres; its tyres on p's height), facing yaw; driveable when its four wheels
    /// are found. Null without the pack.</summary>
    public static GameObject Postaw(Transform parent, string plik, Vector3 p, float yaw)
    {
        if (!Jest) { BraxMiastoAssety.Log("stajnia " + plik + ": brak paczki " + Paczka + " (KLUCZ w CI) - miejsce zostaje puste"); return null; }
        var a = A(plik);
        if (a == null) throw new InvalidOperationException("car not in the pack's list: " + plik);
        string path = BraxMiastoAssety.Baza + Paczka + "/" + plik + ".glb";
        // BraxMiastoAssety.Model: the car's images (_tekstury/<car>/) imported before its .glb, so glTFast takes the project's
        // compressed textures
        string tekstury = BraxMiastoAssety.Baza + Paczka + "/_tekstury/" + plik;
        if (Directory.Exists(tekstury)) AssetDatabase.ImportAsset(tekstury, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
        Wspolne(path);
        var source = BraxMiastoAssety.Model(Paczka, plik);
        if (!source) throw new InvalidOperationException("the owner's pack " + Paczka + " is not imported: " + path);

        var root = new GameObject("STAJNIA PRL | " + a.nazwa + " | " + a.wzor + " | model właściciela");
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(p * K, Quaternion.Euler(0f, yaw, 0f));
        var copy = UnityEngine.Object.Instantiate(source, root.transform, false);
        copy.name = "ORIGINAL " + plik + " GLB - the owner's car, mesh and maps as packed";
        copy.transform.localPosition = Vector3.zero; copy.transform.localRotation = Quaternion.identity;
        // his door clips stay in the file; nothing plays them by itself (the game opens the driver's door: BraxChampionsCar)
        foreach (var an in copy.GetComponentsInChildren<Animation>(true)) UnityEngine.Object.DestroyImmediate(an);
        foreach (var an in copy.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(an);
        BraxChampionsCarBuilder.ApplyCarPbr(copy);
        Swiatlo(copy);                                                               // lit as inside the hall
        Physics.SyncTransforms();
        var bounds = BraxChampionsCarBuilder.BoundsLocal(root.transform);
        if (bounds.size.z <= .01f || bounds.size.x <= .01f) throw new InvalidOperationException("invalid length/width: " + plik);
        copy.transform.localScale *= a.dlugosc * K / bounds.size.z;                   // its real length x K
        Physics.SyncTransforms();
        bounds = BraxChampionsCarBuilder.BoundsLocal(root.transform);
        copy.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);   // the tyres on the floor
        Physics.SyncTransforms();
        bounds = BraxChampionsCarBuilder.BoundsLocal(root.transform);

        // the far LODs (the same maps; owner 2.12 23:47 "żeby chodziło na telefonie płynnie"): the full car within ~6 m, the
        // light one (~28 k triangles) beyond, then nothing. A third level (_lod2) is used when the pack has one: at 8-9 k
        // triangles these many-part cars lost their glass, doors and wheels (photos 2.12), so none is packed now.
        var poziomy = new List<LOD> { new LOD(.2f, copy.GetComponentsInChildren<Renderer>(true)) };
        foreach (var (koncowka, prog) in new[] { ("_lod1", .07f), ("_lod2", .015f) })
        {
            string lodPath = BraxMiastoAssety.Baza + Paczka + "/" + plik + koncowka + ".glb";
            if (!File.Exists(lodPath))
            {
                if (koncowka == "_lod1") BraxBuildQuality.Warn("DO POPRAWKI STAJNIA_AUTO_LOD1 " + a.nazwa + ": " + lodPath + " missing - the car has no far LOD");
                continue;
            }
            Wspolne(lodPath);
            var lodSrc = BraxMiastoAssety.Model(Paczka, plik + koncowka);       // (its images are the car's own: imported above)
            if (!lodSrc) continue;
            var lod = UnityEngine.Object.Instantiate(lodSrc, root.transform, false);
            lod.name = koncowka.Substring(1).ToUpperInvariant() + " " + plik;
            lod.transform.localPosition = copy.transform.localPosition; lod.transform.localRotation = copy.transform.localRotation;
            lod.transform.localScale = copy.transform.localScale;
            foreach (var an in lod.GetComponentsInChildren<Animation>(true)) UnityEngine.Object.DestroyImmediate(an);
            foreach (var an in lod.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(an);
            BraxChampionsCarBuilder.ApplyCarPbr(lod); Swiatlo(lod);
            poziomy.Add(new LOD(prog, KolaZPelnego(a, copy, lod)));
        }
        if (poziomy.Count > 1)
        {
            // the last level ends where the car is no longer drawn (1.5 % of the screen's height), whichever levels came
            var ostatni = poziomy[poziomy.Count - 1]; poziomy[poziomy.Count - 1] = new LOD(.015f, ostatni.renderers);
            var grupa = root.AddComponent<LODGroup>();
            grupa.SetLODs(poziomy.ToArray());
            grupa.RecalculateBounds();
        }

        foreach (var c in root.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        var box = root.AddComponent<BoxCollider>(); box.center = bounds.center; box.size = bounds.size;
        Trojkaty += a.trojkaty; Postawione++;

        // his wheels: each wheel's own node (its meshes: tyre, tread, rim) under a fresh pair of pivots at the wheel's centre -
        // the hub steers (front), the wheel inside it rolls about the car's cross axis. The node itself is not turned.
        var wezly = copy.GetComponentsInChildren<Transform>(true);
        var toczace = new List<Transform>(); var skretne = new List<Transform>();
        bool kolaSa = a.kola != null && a.kola.Length == 4;
        if (kolaSa)
            foreach (var nazwa in a.kola)
            {
                var w = wezly.FirstOrDefault(t => t && t.name == nazwa);
                var rendery = w ? w.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                if (!w || rendery.Length == 0) { kolaSa = false; break; }
                var piasta = new GameObject("piasta " + nazwa).transform;
                piasta.SetParent(root.transform, false);
                piasta.position = Granice(rendery).center; piasta.rotation = root.transform.rotation;
                var kolo = new GameObject("koło " + nazwa).transform; kolo.SetParent(piasta, false);
                w.SetParent(kolo, true);
                toczace.Add(kolo);
                if (a.kolaPrzod != null && a.kolaPrzod.Contains(nazwa)) skretne.Add(piasta);
            }
        if (!kolaSa)
        {
            BraxBuildQuality.Warn("DO POPRAWKI STAJNIA_AUTO_KOLA " + a.nazwa + ": its four wheel nodes were not found - the car stands, it does not drive");
            Debug.Log("MISTRZOWIE_STAJNIA_AUTO " + a.nazwa + " tri=" + a.trojkaty + " stoi");
            return root;
        }

        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
        float strona = a.kierowcaLewy ? -1f : 1f;                                     // glTFast negates x: the car's left is Unity's -x
        var seat = new GameObject("fotel kierowcy").transform; seat.SetParent(root.transform, false);
        seat.localPosition = new Vector3(strona * a.szerokosc * .5f * .39f, Mathf.Clamp((a.dach > .5f ? a.dach : a.wysokosc) * .30f, .26f, 1.2f), a.dlugosc * .5f * .14f) * K;
        // 2.01: Nysa ma fotel nad przednią osią - wzór z długości sadzał milicjanta z tyłu, przy ławce (zmierzone: poduszka 1,07 m, z .76-1.38)
        if (plik == "nysa_milicja_gpt") seat.localPosition = new Vector3(strona * .47f, 1.12f, .93f) * K;
        var enter = new GameObject("podejście do drzwi kierowcy").transform; enter.SetParent(root.transform, false);
        enter.localPosition = new Vector3(strona * (a.szerokosc * .5f + .78f), .04f, seat.localPosition.z / K - .15f) * K;
        var car = root.AddComponent<BraxChampionsCar>();
        car.bodyCollider = box; car.driverSeat = seat; car.doorApproach = enter;
        // his driver's door on his hinge, opened about the axis of his own door animation; none found: no pretend door
        var zawias = string.IsNullOrEmpty(a.drzwi) ? null : wezly.FirstOrDefault(t => t && t.name == a.drzwi);
        bool os = a.drzwiOs != null && a.drzwiOs.Length == 3 && new Vector3(a.drzwiOs[0], a.drzwiOs[1], a.drzwiOs[2]).sqrMagnitude > .25f;
        car.doorHinge = zawias && os ? zawias : null;
        car.doorAxis = car.doorHinge ? new Vector3(a.drzwiOs[0], a.drzwiOs[1], a.drzwiOs[2]).normalized : Vector3.left;
        car.wheelbase = (a.rozstawOsi > .5f ? a.rozstawOsi : 2.5f) * K;
        car.worldScale = K;
        float v = a.vmax > 20f ? a.vmax : 120f;
        car.maxSpeed = v / 3.6f * K; car.reverseMaxSpeed = 25f / 3.6f * K;
        car.acceleration = (v >= 150f ? 8.5f : 5.5f) * K;
        car.braking = 10f * K; car.coastDecel = 4.5f * K;
        car.interactionRadius = 3.8f * K;
        var audio = new GameObject("BRAXHORN engine audio 3D anchor").transform; audio.SetParent(root.transform, false);
        audio.localPosition = new Vector3(0f, (a.dach > .5f ? a.dach : a.wysokosc) * .4f, a.dlugosc * (a.silnikTyl ? -.36f : .32f)) * K;
        car.engineAudioAnchor = audio;
        car.engineIdleClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineIdleAudio);
        car.engineRevClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineRevAudio);
        car.engineHighClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineHighAudio);
        car.rollingWheels = toczace.ToArray(); car.steeringWheels = skretne.ToArray();
        Jezdne++;
        Debug.Log("MISTRZOWIE_STAJNIA_AUTO " + a.nazwa + " (" + a.wzor + ") tri=" + a.trojkaty + " skala " + a.skala.ToString("F3") + " dł. " + a.dlugosc.ToString("F2") + " m jeździ: " + v + " km/h, rozstaw osi " + a.rozstawOsi.ToString("F2") +
                  " m, koła " + toczace.Count + " (skręcają " + skretne.Count + "), drzwi kierowcy " + (car.doorHinge ? a.drzwi : "brak"));
        return root;
    }
}

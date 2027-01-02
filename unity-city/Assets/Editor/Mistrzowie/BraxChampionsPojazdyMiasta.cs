using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// MIASTO MISTRZÓW - the city's service vehicles, driveable (owner 9.12.2026 22:10: "Policję stawiasz koło komisariatu. Ambulans
// stawiasz, kurwa, z 2 co najmniej. Ambulanse koło szpitala ... Autobus ... na razie autobusu nie musimy"; "A jeszcze był taki
// bus antyterrorystów ... też był dobry"; "trzeba zrobić postój taksówek ... Na razie jedną taksówkę wstać"; 22:11 "Taksówka
// niech się stoi na jakiś postój taksówek koło plaży ... z możliwością dojazdy dla mnie, będę chciał sobie jechać po mieście";
// "Drzwi się muszą otwierać ... Koła się muszą kręcić, kierownica też się musi kręcić"). His estate models (the encrypted pack
// braxhorn-sklep-pojazdy-miasta-01 -> pojazdy_miasta_01: unity-tools/mistrzowie/pojazdy/pojazdy_miasta.py and pojazdy_drzwi.py -
// front +z, real metres, the wheels on "Wheel FL/FR/RL/RR", the steering wheel on BX_Kierownica, the front doors cut on their
// shut lines onto BX_DoorPivot_FL/FR, LOD1), each a BraxChampionsCar as the salon's bought cars (BraxChampionsSalonSprzedaz.
// Dostarcz): the driver's door swings as he gets in, the wheels roll, the front ones steer, the steering wheel turns.
// BX 10002 patroluje miasto. Cztery wozy policji i dwie karetki stoją przodem do alei w X400 i przy SOR Z650.
// Taxi czeka w zatoce E1.
// Not run in Unity when it was written.
public static class BraxChampionsPojazdyMiasta
{
    public const string Paczka = "pojazdy_miasta_01", Prefix = "MIASTO | POJAZD SŁUŻBOWY | ";
    static float K => BraxClaudeOsiedle.K;
    public struct Pojazd
    {
        public string plik, nazwa; public float x, z, yaw, kmh, szer; public bool patrol;
    }
    // Plan × K. S01, S03, S05, S07 przy X400. SOR A01 i A03, środkowa wolna.
    public static readonly Pojazd[] Pojazdy =
    {
        new Pojazd { plik = "policja_bx10001", nazwa = "POLICJA BX 10001", x = 327.46f, z = 394f, yaw = 0f, kmh = 220f, szer = 2.11f },
        new Pojazd { plik = "policja_bx10002", nazwa = "POLICJA BX 10002", x = 1019.6f, z = 930f, yaw = 90f, kmh = 220f, szer = 2.11f, patrol = true },
        new Pojazd { plik = "policja_bx10002", nazwa = "POLICJA KOMBI (2)", x = 320.22f, z = 394f, yaw = 0f, kmh = 220f, szer = 2.11f },
        new Pojazd { plik = "spkp_bx10003", nazwa = "POLICJA SPKP BX 10003", x = 312.98f, z = 394f, yaw = 0f, kmh = 150f, szer = 2.54f },
        new Pojazd { plik = "spkp_bx10003", nazwa = "POLICJA SPKP (2)", x = 305.74f, z = 394f, yaw = 0f, kmh = 150f, szer = 2.54f },
        new Pojazd { plik = "ambulans_bx10004", nazwa = "AMBULANS BX 10004", x = 319.132f, z = 585.006f, yaw = 0f, kmh = 160f, szer = 2.5f },
        new Pojazd { plik = "ambulans_bx10004", nazwa = "AMBULANS BX 10004 (2)", x = 328.496f, z = 585.006f, yaw = 0f, kmh = 160f, szer = 2.5f },
        new Pojazd { plik = "taxi_bx10005", nazwa = "TAXI BX 10005", x = 540.5f, z = -60f + 1.5f, yaw = -90f, kmh = 190f, szer = 2.13f },
    };
    public static int Postawione, Brak, Drzwi, Kierownice, Lody;

    public static void Generate(Transform parent)
    {
        Postawione = Brak = Drzwi = Kierownice = Lody = 0;
        var opis = new List<string>();
        foreach (var p in Pojazdy)
        {
            try { if (Postaw(parent, p, out string o)) { Postawione++; opis.Add(o); } }
            catch (Exception e)
            {
                BraxBuildQuality.Warn("DO POPRAWKI POJAZDY_MIASTA " + p.nazwa + ": " + e.Message);
            }
        }
        if (Postawione != Pojazdy.Length || Brak != 0) BraxBuildQuality.Issue(new InvalidOperationException("Brak pojazdów służb lub taxi"));
        Debug.Log("MISTRZOWIE_POJAZDY_MIASTA placed=" + Postawione + "/" + Pojazdy.Length + " missing=" + Brak + " doors=" + Drzwi
            + " steeringWheels=" + Kierownice + " lod1=" + Lody + " | " + string.Join(" | ", opis));
    }

    static GameObject Postaw(Transform parent, Pojazd p, out string opis)
    {
        opis = "";
        var src = BraxMiastoAssety.Model(Paczka, p.plik);
        if (!src)
        {
            Brak++;
            BraxBuildQuality.Warn("DO POPRAWKI POJAZDY_MIASTA " + p.nazwa + ": brak " + p.plik + " (paczka braxhorn-sklep-pojazdy-miasta-01, install_sklep_modele.py)");
            return null;
        }
        var root = new GameObject(Prefix + p.nazwa + " | WORKING joystick vehicle");
        try { return Ustaw(root, parent, src, p, out opis); }
        catch { UnityEngine.Object.DestroyImmediate(root); throw; }
    }

    static GameObject Ustaw(GameObject root, Transform parent, GameObject src, Pojazd p, out string opis)
    {
        root.transform.SetParent(parent, false);
        // the road under it: of what a ray from above meets, the upward faces within half a metre of the road's level (not a
        // tree's crown, a lamp or a sign above it); the road's own level (0) if none
        Physics.SyncTransforms();
        var gora = new Vector3(p.x * K, 60f * K, p.z * K);
        var droga = Physics.RaycastAll(gora, Vector3.down, 80f * K, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => h.normal.y > .7f && Mathf.Abs(h.point.y) < .5f * K).Select(h => h.point.y).ToList();
        float y = droga.Count > 0 ? droga.Max() : 0f;
        if (!p.patrol && (p.plik.StartsWith("policja_") || p.plik.StartsWith("spkp_") || p.plik.StartsWith("ambulans_")))
        {
            var nazwa = p.plik.StartsWith("ambulans_") ? BraxSluzbyMM.Szpital : BraxSluzbyMM.Policja;
            var plac = root.scene.GetRootGameObjects().Single(o => o.name == nazwa).transform.Find("Nawierzchnia");
            if (!plac || !plac.GetComponent<MeshCollider>().Raycast(new Ray(gora, Vector3.down), out var grunt, 80f*K)
                || grunt.normal.y < .98f || Mathf.Abs(grunt.point.y-.16f*K) > .01f)
                throw new InvalidOperationException("Brak nawierzchni pod " + p.nazwa);
            y = grunt.point.y;
        }
        root.transform.position = new Vector3(p.x * K, y, p.z * K);
        root.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);
        var copy = UnityEngine.Object.Instantiate(src, root.transform, false);
        copy.name = "ORIGINAL " + p.plik + " (owner's estate model, pojazdy_miasta_01)";
        copy.transform.localPosition = Vector3.zero; copy.transform.localRotation = Quaternion.identity; copy.transform.localScale *= K;
        BraxAutaPoprawki.Zastosuj(copy.transform, p.plik);                             // 2.01: drzwi SPKP z poszyciem, progi radiowozów zostają w nadwoziu
        BraxChampionsCarBuilder.ApplyCarPbr(copy);
        foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; }
        Physics.SyncTransforms();
        var b = BraxChampionsCarBuilder.BoundsLocal(root.transform);
        if (!(b.size.z > b.size.x && b.size.z > 3.5f * K && b.size.z < 7f * K))
            throw new InvalidOperationException("not lying on its wheels at its size: " + b.size.ToString("F2"));
        // tyres on the road, the middle over the spot
        copy.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        Physics.SyncTransforms();
        b = BraxChampionsCarBuilder.BoundsLocal(root.transform);
        var wezly = copy.GetComponentsInChildren<Transform>(true);
        Transform W(string n) => wezly.FirstOrDefault(t => t.name == n);
        var kola = new[] { W("Wheel FL"), W("Wheel FR"), W("Wheel RL"), W("Wheel RR") };
        if (kola.Any(k => !k)) throw new InvalidOperationException("no wheel nodes Wheel FL/FR/RL/RR");
        foreach (var c in root.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        var box = root.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size;
        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
        // the driver on the LEFT: his hips 0.58 m under the steering wheel's centre and 0.50 m behind it (as measured on the
        // salon's cars), the door's approach beside the car
        var kier = W("BX_Kierownica");
        var seat = new GameObject("fotel kierowcy (lewy)").transform; seat.SetParent(root.transform, false);
        if (kier)
        {
            var k = root.transform.InverseTransformPoint(kier.position);
            seat.localPosition = new Vector3(k.x, k.y - .58f * K, k.z - .50f * K);
        }
        else seat.localPosition = new Vector3(-b.extents.x * .39f, b.min.y + Mathf.Clamp(b.size.y * .28f, .26f, .85f), b.extents.z * .14f);
        var wejscie = new GameObject("podejście do drzwi kierowcy").transform; wejscie.SetParent(root.transform, false);
        wejscie.localPosition = new Vector3(b.min.x - .78f * K, b.min.y + .04f, seat.localPosition.z - .15f * K);
        var car = root.AddComponent<BraxChampionsCar>();
        car.bodyCollider = box; car.driverSeat = seat; car.doorApproach = wejscie; car.doorAxis = Vector3.down;
        // the front doors on their hinges (the salon's rig, its own interaction off: the car swings the driver's door)
        BraxChampionsDrzwiSalonuBuild.Przygotuj(copy.transform, p.plik, false, K);
        var drzwi = copy.GetComponent<BraxChampionsDrzwiSalonu>();
        if (drzwi && drzwi.Dostepne) { car.doorHinge = drzwi.ZawiasKierowcy; drzwi.enabled = false; Drzwi++; }
        else BraxBuildQuality.Warn("DO POPRAWKI POJAZDY_MIASTA " + p.nazwa + ": bez drzwi na zawiasach (pojazdy_drzwi.py)");
        float przod = (root.transform.InverseTransformPoint(kola[0].position).z + root.transform.InverseTransformPoint(kola[1].position).z) * .5f;
        float tyl = (root.transform.InverseTransformPoint(kola[2].position).z + root.transform.InverseTransformPoint(kola[3].position).z) * .5f;
        car.wheelbase = przod - tyl > .5f * K ? przod - tyl : 2.7f * K; car.worldScale = K;
        car.maxSpeed = p.kmh / 3.6f * K; car.reverseMaxSpeed = 30f / 3.6f * K;
        car.acceleration = 7.5f * K; car.braking = 11f * K; car.coastDecel = 4.5f * K; car.interactionRadius = 3.8f * K;
        var dzwiek = new GameObject("silnik (dźwięk 3D)").transform; dzwiek.SetParent(root.transform, false);
        dzwiek.localPosition = new Vector3(0f, b.min.y + b.size.y * .36f, b.max.z - b.size.z * .18f);
        car.engineAudioAnchor = dzwiek;
        car.engineIdleClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineIdleAudio);
        car.engineRevClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineRevAudio);
        car.engineHighClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineHighAudio);
        car.rollingWheels = kola; car.steeringWheels = new[] { kola[0], kola[1] };
        if (kier) { car.kierownicaModelu = kier; Kierownice++; }
        else BraxBuildQuality.Warn("DO POPRAWKI POJAZDY_MIASTA " + p.nazwa + ": bez BX_Kierownica - kierownica się nie kręci");
        // the far LOD (every part to 30 %): LOD0 while it is a fifth of the screen, LOD1 to 1.5 %, then culled
        car.tylkoSPKP = p.plik == "spkp_bx10003";
        var lodSrc = BraxMiastoAssety.Model(Paczka, p.plik + "_lod1");
        if (lodSrc)
        {
            var lod = UnityEngine.Object.Instantiate(lodSrc, root.transform, false);
            lod.name = "LOD1 " + p.plik;
            lod.transform.localPosition = copy.transform.localPosition; lod.transform.localRotation = copy.transform.localRotation; lod.transform.localScale = copy.transform.localScale;
            BraxAutaPoprawki.Zastosuj(lod.transform, p.plik, "_lod1");                  // okrągłe koła radiowozów z daleka
            BraxChampionsCarBuilder.ApplyCarPbr(lod);
            foreach (var c in lod.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            var grupa = root.AddComponent<LODGroup>();
            grupa.SetLODs(new[] { new LOD(.2f, copy.GetComponentsInChildren<Renderer>(true)), new LOD(.015f, lod.GetComponentsInChildren<Renderer>(true)) });
            if (car.tylkoSPKP) PrzygotujSPKP(car, copy, lod);
            grupa.RecalculateBounds();
            Lody++;
        }
        else if (car.tylkoSPKP) throw new InvalidOperationException("SPKP: brak drugiego wariantu drzwi");
        else BraxBuildQuality.Warn("DO POPRAWKI POJAZDY_MIASTA " + p.nazwa + ": brak " + p.plik + "_lod1 - bez dalekiego LOD");
        opis = p.nazwa + " at (" + p.x + ", " + p.z + ") y=" + y.ToString("F2") + " size=" + b.size.ToString("F2") + " wheelbase=" + car.wheelbase.ToString("F2");
        if (p.patrol) BraxClaudeOsiedle.ObsadzPatrol(parent, car);
        return root;
    }

    // Eksport floty wypłaszcza hierarchię. Odzyskujemy wyłącznie 11 siatek z SlidingDoor_R
    // oryginału R5. Oba warianty LOD zachowują te same renderery i materiały.
    static void PrzygotujSPKP(BraxChampionsCar car, GameObject bliski, GameObject daleki)
    {
        string[] czesci = {
            "Drzwi P | Czarne tworzywo",
            "Drzwi P | Zderzak | ciemny grafit",
            "Płaszcz drzwi | Lakier | grafit metalik",
            "Płaszcz drzwi | Szyby przedziału | przyciemnione",
            "Płaszcz drzwi | Uszczelki EPDM",
            "Płaszcz drzwi | Wnęki | czerń",
            "Tłoczone poszycie 1 434.6",
            "Listwa ochronna 1 434.7",
            "Górna ramka szyby 1 453",
            "Dolna ramka szyby 1 453",
            "Podział tafli 1 717.6",
        };
        Transform Skrzydlo(GameObject model)
        {
            var wszystkie = model.GetComponentsInChildren<Transform>(true);
            var ruch = new GameObject("SlidingDoor_R " + model.name).transform;
            ruch.SetParent(car.transform, false);
            foreach (string nazwa in czesci)
            {
                var t = wszystkie.SingleOrDefault(o => o.name == nazwa && o.GetComponentInChildren<MeshRenderer>(true));
                if (!t) throw new InvalidOperationException("SPKP: brak elementu drzwi " + nazwa);
                foreach (var o in t.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(o.gameObject, 0);
                t.SetParent(ruch, true);
            }
            return ruch;
        }
        var bus = car.gameObject.AddComponent<BraxBusSPKP>();
        car.busSPKP = bus; bus.autoSPKP = car;
        // Zachowaj listę rendererów obu LOD przed przepięciem elementów.
        bus.drzwi = new[] { Skrzydlo(bliski), Skrzydlo(daleki) };
        // Środki tapicerki za kabiną (1+3+3), rzeczywista górna powierzchnia 1,322 m.
        var miejsca = new[] { new Vector2(-.57f,-.17f),
            new Vector2(-.57f,-1.14f), new Vector2(.19f,-1.14f), new Vector2(.64f,-1.14f),
            new Vector2(-.56f,-2.08f), new Vector2(0f,-2.08f), new Vector2(.56f,-2.08f) };
        bus.fotele = new Transform[miejsca.Length];
        for (int i = 0; i < miejsca.Length; i++)
        {
            var t = new GameObject("SPKP | fotel " + (i+1)).transform;
            t.SetParent(car.transform, false);
            t.localPosition = new Vector3(miejsca[i].x,1.322f,miejsca[i].y) * K;
            bus.fotele[i] = t;
        }
    }
}

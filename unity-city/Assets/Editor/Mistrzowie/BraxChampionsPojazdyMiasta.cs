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
// BX 10002 patrols the city. BX 10001 and the SPKP bus are parked on Z935 in front of the
// police station, the two ambulances in front of the hospital (both on Z935's south side, BraxChampionsSzpitalPolicja), the
// taxi in E1's taxi lay-by on road Z-70 across from the promenade and the beach (BraxChampionsE1.TaxiBay, its TAXI sign).
// Not run in Unity when it was written.
public static class BraxChampionsPojazdyMiasta
{
    public const string Paczka = "pojazdy_miasta_01", Prefix = "MIASTO | POJAZD SŁUŻBOWY | ";
    static float K => BraxClaudeOsiedle.K;
    public struct Pojazd
    {
        public string plik, nazwa; public float x, z, yaw, kmh, szer;
    }
    // plan units (x K = world); the kerb of Z935's south side at z 925 (its sidewalk 918-925 in front of the two buildings),
    // a car's centre its half width + 0.3 m off it, facing the lane's way (east: right-hand traffic); E1's bay: local z -47..-44
    // from E1's centre (530, -13) -> z -60..-57, the taxi facing west in the north lane of Z-70, by the TAXI sign (local x 10.5)
    public static readonly Pojazd[] Pojazdy =
    {
        new Pojazd { plik = "policja_bx10001", nazwa = "POLICJA BX 10001", x = 1013.5f, z = 925f + 1.06f + .3f, yaw = 90f, kmh = 220f, szer = 2.11f },
        new Pojazd { plik = "policja_bx10002", nazwa = "POLICJA BX 10002", x = 1019.6f, z = 930f, yaw = 90f, kmh = 220f, szer = 2.11f },
        new Pojazd { plik = "spkp_bx10003", nazwa = "POLICJA SPKP BX 10003", x = 1027.8f, z = 925f + 1.27f + .3f, yaw = 90f, kmh = 150f, szer = 2.54f },
        new Pojazd { plik = "ambulans_bx10004", nazwa = "AMBULANS BX 10004", x = 858.5f, z = 925f + 1.25f + .3f, yaw = 90f, kmh = 160f, szer = 2.5f },
        new Pojazd { plik = "ambulans_bx10004", nazwa = "AMBULANS BX 10004 (2)", x = 866.5f, z = 925f + 1.25f + .3f, yaw = 90f, kmh = 160f, szer = 2.5f },
        new Pojazd { plik = "taxi_bx10005", nazwa = "TAXI BX 10005", x = 540.5f, z = -60f + 1.5f, yaw = -90f, kmh = 190f, szer = 2.13f },
    };
    public static int Postawione, Brak, Drzwi, Kierownice, Lody;

    public static void Generate(Transform parent)
    {
        Postawione = Brak = Drzwi = Kierownice = Lody = 0;
        var opis = new List<string>();
        foreach (var p in Pojazdy)
        {
            GameObject root = null;
            try { root = Postaw(parent, p, out string o); if (root) { Postawione++; opis.Add(o); } }
            catch (Exception e)
            {
                if (root) UnityEngine.Object.DestroyImmediate(root);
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
        root.transform.SetParent(parent, false);
        // the road under it: of what a ray from above meets, the upward faces within half a metre of the road's level (not a
        // tree's crown, a lamp or a sign above it); the road's own level (0) if none
        Physics.SyncTransforms();
        var gora = new Vector3(p.x * K, 60f * K, p.z * K);
        var droga = Physics.RaycastAll(gora, Vector3.down, 80f * K, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => h.normal.y > .7f && Mathf.Abs(h.point.y) < .5f * K).Select(h => h.point.y).ToList();
        float y = droga.Count > 0 ? droga.Max() : 0f;
        root.transform.position = new Vector3(p.x * K, y, p.z * K);
        root.transform.rotation = Quaternion.Euler(0f, p.yaw, 0f);
        var copy = UnityEngine.Object.Instantiate(src, root.transform, false);
        copy.name = "ORIGINAL " + p.plik + " (owner's estate model, pojazdy_miasta_01)";
        copy.transform.localPosition = Vector3.zero; copy.transform.localRotation = Quaternion.identity; copy.transform.localScale *= K;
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
        var lodSrc = BraxMiastoAssety.Model(Paczka, p.plik + "_lod1");
        if (lodSrc)
        {
            var lod = UnityEngine.Object.Instantiate(lodSrc, root.transform, false);
            lod.name = "LOD1 " + p.plik;
            lod.transform.localPosition = copy.transform.localPosition; lod.transform.localRotation = copy.transform.localRotation; lod.transform.localScale = copy.transform.localScale;
            BraxChampionsCarBuilder.ApplyCarPbr(lod);
            foreach (var c in lod.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            var grupa = root.AddComponent<LODGroup>();
            grupa.SetLODs(new[] { new LOD(.2f, copy.GetComponentsInChildren<Renderer>(true)), new LOD(.015f, lod.GetComponentsInChildren<Renderer>(true)) });
            grupa.RecalculateBounds();
            Lody++;
        }
        else BraxBuildQuality.Warn("DO POPRAWKI POJAZDY_MIASTA " + p.nazwa + ": brak " + p.plik + "_lod1 - bez dalekiego LOD");
        opis = p.nazwa + " at (" + p.x + ", " + p.z + ") y=" + y.ToString("F2") + " size=" + b.size.ToString("F2") + " wheelbase=" + car.wheelbase.ToString("F2");
        if (p.plik == "policja_bx10002") BraxClaudeOsiedle.ObsadzPatrol(parent, car);
        return root;
    }
}

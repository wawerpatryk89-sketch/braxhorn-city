// Most do gry BRAXHORN (Miasto Mistrzów). Włącza go symbol BRAXHORN_MIASTO w Project Settings > Player > Scripting Define Symbols.
// Bez symbolu plik jest pusty, więc paczka działa też w projekcie bez skryptów gry.
#if BRAXHORN_MIASTO
using UnityEngine;

namespace Elektrocieplownia
{
    /// <summary>
    /// Ciężarówka jako zwykłe auto miasta: gracz wsiada przyciskiem AKCJA, siada na fotelu, otwiera drzwi i kręci kierownicą tak jak w pozostałych autach.
    /// Jedzie BraxChampionsCar, a CoalTruck dokłada naczepę, koła, światła, wycieraczki, wannę i dźwięki.
    /// Jak na wszystkich autach miasta kolizję z przeszkodami liczy sam ciągnik, naczepa jedzie jego śladem.
    /// </summary>
    [DefaultExecutionOrder(4)]
    [DisallowMultipleComponent]
    public sealed class CiezarowkaWMiescie : MonoBehaviour
    {
        public BraxChampionsCar car; public CoalTruck truck; public float predkosc; [Tooltip("Funkcje ciężarówki z pada: krzyżak, B, LB i Select. Wyłącz, jeśli miasto używa tych przycisków w aucie do czegoś innego.")] public bool funkcjeZPada = true; bool byl; float ostatnia;

        void Update()
        {
            bool jedzie = car.Driver && !car.Transitioning; if (jedzie && !byl) truck.silnik = true; if (!car.Driver && byl) { truck.silnik = false; truck.Klakson = false; } byl = jedzie || (byl && car.Driver);
            PlantInput.PadWlaczony = funkcjeZPada; if (jedzie) TruckKeys.Apply(truck, Time.deltaTime);
            float v = Mathf.Abs(car.Speed); truck.Hamuje = jedzie && (car.HandbrakeOn || v < ostatnia - 2.5f * car.worldScale * Time.deltaTime || v < .05f); ostatnia = v;
            car.maxSpeed = !truck.silnik ? 0f : truck.Lift > 2f ? 1.6f * car.worldScale : predkosc;
        }

        /// <param name="prefab">Ciezarowka_BRAXHORN.prefab</param>
        /// <param name="punkt">miejsce tylnej osi ciągnika na nawierzchni, w jednostkach świata</param>
        /// <param name="K">skala miasta, ta sama co przy innych autach (BraxClaudeOsiedle.K)</param>
        public static GameObject Postaw(GameObject prefab, Transform rodzic, Vector3 punkt, float yaw, float K)
        {
            var go = Instantiate(prefab); go.SetActive(false); go.name = "MIASTO | CIĘŻARÓWKA BRAXHORN"; var t = go.transform; t.SetParent(rodzic, false); t.localScale = Vector3.one * K; t.SetPositionAndRotation(punkt, Quaternion.Euler(0f, yaw, 0f));
            var wlasny = go.GetComponent<TruckDriver>(); if (wlasny) wlasny.enabled = false;
            var c = go.GetComponent<CoalTruck>(); c.autoRun = false; c.sterowaneZZewnatrz = true; c.silnik = false;
            // pudło sięga ziemi: auta miasta liczą z niego wysokość kół
            var box = go.GetComponent<BoxCollider>(); box.center = new Vector3(0f, 1.775f, 2.05f); box.size = new Vector3(2.5f, 3.55f, 6.2f);
            Transform fotel = null; foreach (Transform d in t) if (d.name == "ANCHOR_Kierowca") fotel = d;
            var wejscie = new GameObject("podejście do drzwi kierowcy").transform; wejscie.SetParent(t, false); wejscie.localPosition = new Vector3(-2.03f, .04f, 3.39f);
            var car = go.AddComponent<BraxChampionsCar>(); car.bodyCollider = box; car.driverSeat = fotel; car.doorApproach = wejscie; car.doorHinge = c.zawiasL; car.doorAxis = Vector3.down; car.kierownicaModelu = c.uchwytKierownicy;
            car.worldScale = K; car.wheelbase = 3.75f * K; car.maxSpeed = 90f / 3.6f * K; car.reverseMaxSpeed = 12f / 3.6f * K; car.acceleration = 1.7f * K; car.braking = 6f * K; car.coastDecel = .9f * K; car.interactionRadius = 3.8f * K;
            car.maxSteer = 34f; car.highSpeedSteerFactor = .16f; car.maxYawRate = car.lowSpeedYawRate = 32f; car.lateralGrip = 3.5f; car.steerRate = 1.1f; car.steerReturn = 1.7f; car.driftSteerBoost = car.driftLateralFactor = 1f; car.driftGrip = car.normalGrip;
            c.uchwytPelny = car.kierownicaObrot; c.skretPelny = car.maxSteer;
            var most = go.AddComponent<CiezarowkaWMiescie>(); most.car = car; most.truck = c; most.predkosc = car.maxSpeed; go.SetActive(true); return go;
        }
    }
}
#endif

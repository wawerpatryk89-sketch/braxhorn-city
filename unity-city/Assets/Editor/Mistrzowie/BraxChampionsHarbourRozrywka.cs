using System.Linq;
using UnityEngine;

public static partial class BraxChampionsHarbour
{
    // The original GLBs have a steel ladder at the bow end (+Z) of each basin.
    // The raised rims put four decks too low for the automatic pool-side scan.
    static int UzbrojBasenyStatku(Transform root, string model)
    {
        var strefy = root.GetComponentsInChildren<BraxChampionsPoolSwimVolume>(true);
        int liczba = 0;
        void Basen(string nazwa, float z, Vector3 wejscie, float rx, float rz, float lustro, float dno)
        {
            // A profile can list the two pools in either order. Use the geometry, not the index.
            var trafienia = strefy.Where(s => s && s.waterSurface &&
                Mathf.Abs(s.waterSurface.localPosition.z / K - z) < .25f)
                .OrderByDescending(s => s.waterSurface.localPosition.y).ToArray();
            // Older profiles sometimes omit shallow pools. The supplied GLBs already have
            // real basins. Use their measured water footprint and tiled floor in that case.
            BraxChampionsPoolSwimVolume strefa;
            if (trafienia.Length > 0) strefa = trafienia[0];
            else
            {
                var woda = new GameObject(nazwa + " | lustro wody").transform;
                woda.SetParent(root, false);
                woda.localPosition = new Vector3(0f, lustro, z) * K;
                var obszar = new GameObject(nazwa + " | strefa pływania").AddComponent<BoxCollider>();
                obszar.transform.SetParent(root, false);
                obszar.transform.localPosition = new Vector3(0f, (lustro + dno + .40f) * .5f, z) * K;
                obszar.size = new Vector3(rx * 2f - .7f, lustro - dno + .3f, rz * 2f - .7f) * K;
                obszar.isTrigger = true;
                strefa = obszar.gameObject.AddComponent<BraxChampionsPoolSwimVolume>();
                strefa.waterSurface = woda;
                strefa.basinId = model + "_glb_" + liczba;
                Baseny02++;
                Debug.LogWarning("MISTRZOWIE_BASEN_STATKU " + model + " | " + nazwa + " uzupełniony z pomiaru GLB");
            }
            // When an importer split the two faces of a water sheet, keep only the top.
            foreach (var kopia in trafienia.Skip(1))
            {
                if (kopia.waterSurface != strefa.waterSurface) UnityEngine.Object.DestroyImmediate(kopia.waterSurface.gameObject);
                UnityEngine.Object.DestroyImmediate(kopia.gameObject);
                Baseny02--;
            }
            liczba++;
            var pudlo = strefa.GetComponent<BoxCollider>();
            var tafla = strefa.waterSurface;
            // The profile's trigger stops 35 cm short of the inner rim on all sides.
            float krawedz = tafla.localPosition.z + pudlo.size.z * .5f + .35f * K;
            var drabinka = new GameObject(nazwa + " | drabinka").AddComponent<BraxChampionsBrzegBasenu>();
            drabinka.transform.SetParent(root, false);
            // In the shared climb animation the grip is at the water and the feet finish
            // on the teak beyond the steel rails. Lad() probes +/- .65 world units.
            float chwyt = Mathf.Min(tafla.localPosition.y + .16f * K, wejscie.y * K + .56f);
            drabinka.transform.localPosition = new Vector3(tafla.localPosition.x, chwyt, krawedz - .18f * K);
            drabinka.drabinka = true;
            drabinka.glab = 1.30f * K;
            drabinka.strefa = strefa;
            drabinka.tafla = tafla.position.y;
            var punkt = new GameObject(nazwa + " | wejście z pokładu").AddComponent<BraxBasenStatku>();
            punkt.transform.SetParent(root, false);
            punkt.transform.localPosition = wejscie * K;
            punkt.strefa = strefa;
            punkt.drabinka = drabinka;
            punkt.jednostka = K;
            punkt.jacuzzi = nazwa == "JACUZZI";
            // Enter within the trigger, away from the rim and existing ladder at the forward end.
            var cel = pudlo.transform.InverseTransformPoint(punkt.transform.position);
            var pol = pudlo.size * .5f;
            cel.x = Mathf.Clamp(cel.x, -pol.x + .72f * K, pol.x - .72f * K);
            cel.z = Mathf.Clamp(cel.z, -pol.z + .72f * K, pol.z - .72f * K);
            cel.y = -pol.y + .06f * K;
            punkt.wodaLokalnie = cel;
            Debug.Log("MISTRZOWIE_BASEN_STATKU " + model + " | " + nazwa + " wejście=" +
                      punkt.transform.position + " woda=" + punkt.woda + " drabinka=" + drabinka.transform.position);
        }
        if (model == "divina")
        {
            Basen("BASEN GŁÓWNY", 8.05f, new Vector3(5.25f, 26.27f, 11f), 3.625f, 9.075f, 26.9425f, 26.01f);
            Basen("BASEN RUFOWY", -27.95f, new Vector3(4.80f, 26.27f, -27f), 2.775f, 3.525f, 26.9425f, 26.01f);
        }
        else
        {
            Basen("BASEN INFINITY", -45.65f, new Vector3(0f, 5.90f, -39.40f), 3.185f, 4.635f, 5.8975f, 4.80f);
            Basen("BASEN NA TARASIE", -29.10f, new Vector3(3.50f, 12.70f, -29f), 2.085f, 2.735f, 13.3575f, 12.80f);
            Basen("JACUZZI", -1.60f, new Vector3(3.10f, 16.12f, -2.70f), 1.835f, 2.185f, 16.7575f, 16.20f);
        }
        return liczba;
    }
}

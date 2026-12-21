using UnityEngine;
using UnityEngine.SceneManagement;

// MIASTO R1 — DROBIAZGI NA WARSTWACH 20 / 21 + STEROWNIK WYDAJNOŚCI, 1:1 JAK MIASTO MISTRZÓW (właściciel 8.12 21:01–21:03).
// Przeniesione z BraxChampionsExplorer.SmallThingsLayers (gałąź Mistrzów, tylko odczyt): zwykły MeshRenderer na warstwie 0,
// bez własnej kolizji, bez Rigidbody i bez LODGroup wyżej — poniżej 4 m (× K) idzie na warstwę 20 (rysowana do 260 jednostek),
// poniżej 1,2 m na warstwę 21 (90 jednostek). Budynki, teren, duże siatki, drzewa, gracz (8), lustra (9) i pojazdy bez zmian.
// Zasięgi warstw pilnuje w grze BraxR1Wydajnosc (kula wokół kamery), razem z lampami i lustrami.
public static class BraxR1WarstwyDrobne
{
    const float K = 1.2944f;
    public const float ZasiegWSali = 60f;

    // Pas ulicy i lica sklepów. Żadnych produktów z wnętrz ani ruchomych obiektów.
    public static bool FrontPortowej(Renderer r)
    {
        Bounds b = r.bounds;
        if (b.center.x < -105f || b.center.x > 67f || b.center.z < 19f || b.center.z > 37.5f ||
            b.max.y < .1f || b.min.y > 80f) return false;
        string n = r.name;
        foreach (string slowo in ElementyFrontu)
            if (n.IndexOf(slowo, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }
    static readonly string[] ElementyFrontu = { "szyld", "kaseton", "baner", "napis 3D", "3D letters",
        "tabliczka adresowa", "tabliczka_adresowa", "witryna", "opaska", "okno", "window", "facade", "markiza" };

    public static void Zastosuj(Transform root)
    {
        Scene scena = root.gameObject.scene; int male = 0, drobne = 0, bezZmian = 0;
        foreach (var korzen in scena.GetRootGameObjects())
            foreach (var r in korzen.GetComponentsInChildren<MeshRenderer>(true))
            {
                var g = r.gameObject;
                if (g.layer != 0 || g.GetComponent<Collider>() || g.GetComponentInParent<Rigidbody>(true) || g.GetComponentInParent<LODGroup>(true)
                    || g.GetComponent<BraxGymPlanarMirror>() || g.GetComponent<BraxLustro>()) { bezZmian++; continue; }
                var size = r.bounds.size; float m = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (m <= 0f) continue;
                if (m >= .25f && m < 1.2f * K && FrontPortowej(r)) { g.layer = BraxR1Wydajnosc.WarstwaMale; male++; }
                else if (m < 1.2f * K) { g.layer = BraxR1Wydajnosc.WarstwaDrobne; drobne++; }
                else if (m < 4f * K) { g.layer = BraxR1Wydajnosc.WarstwaMale; male++; }
                else bezZmian++;
            }
        var w = new GameObject("CLAUDE wydajność R1: lampy, lustra, drobiazgi (jak Miasto Mistrzów)"); w.transform.SetParent(root, false);
        w.AddComponent<BraxR1Wydajnosc>();   // kamera = Camera.main w grze (kamera gracza)
        // SALA SIŁOWNI (właściciel 8.12 21:02: „u ciebie to w samej siłowni się już tnie”; 30.11: „w siłowni strasznie zamula”):
        // gra nie ma wypiekanego zasłaniania — kamera w zamkniętej sali rysowała za ścianami całe centrum i kopie z daleka aż po
        // zasięg trybu (220–700). Ten sam mechanizm, którym Osiedle naprawiło siłownię A (BraxClaudeZasiegWnetrza, 1.11: 9–14 kl./s):
        // kamera w pudle sali → zasięg 60 (przekątna sali 47 + widok przez wejście). Pudło sali = to samo, w którym słońce nie
        // rzuca cieni (BraxSlonceWnetrza z BraxGymBuild: x ±18,8, z −16,7…11,7, do 9,7). Po wyjściu z sali zasięg wraca.
        int sale = 0;
        var slonce = RenderSettings.sun; var sw = slonce ? slonce.GetComponent<BraxSlonceWnetrza>() : null;
        if (sw && sw.bezCieni != null && sw.bezCieni.Length > 0)
        {
            var zw = new GameObject("CLAUDE zasięg kamery w sali siłowni (BraxClaudeZasiegWnetrza)"); zw.transform.SetParent(root, false);
            var zc = zw.AddComponent<BraxClaudeZasiegWnetrza>(); zc.zasieg = ZasiegWSali; zc.sale = (Bounds[])sw.bezCieni.Clone(); sale = zc.sale.Length;
        }
        else Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_WARSTWY brak pudła sali siłowni (BraxSlonceWnetrza) — zasięg kamery w sali bez zmian");
        BraxRegion.Note("sala siłowni: zasięg kamery w środku " + ZasiegWSali + " (pudeł sali: " + sale + ")");
        BraxRegion.Note("wydajność R1 jak Mistrzowie: drobiazgi poniżej 4 m → warstwa 20 (" + male + ", do " + BraxR1Wydajnosc.ZasiegMale +
                        "), poniżej 1,2 m → warstwa 21 (" + drobne + ", do " + BraxR1Wydajnosc.ZasiegDrobne + "); bez zmian " + bezZmian +
                        "; sterownik lamp (zasięg + " + BraxR1Wydajnosc.ZapasLampy + ") i luster (jedno żywe, reszta kopia) w scenie");
        Debug.Log("BRAXHORN_R1_WARSTWY male=" + male + " drobne=" + drobne + " bez_zmian=" + bezZmian);
    }
}

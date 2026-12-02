using UnityEngine;

/// <summary>
/// Wgniecenie poduszki tarczy tajskiej pod ciosem (właściciel 2.12, 00:56: „delikatnie, żeby coś było widać”).
/// Skóra na przodzie tarczy ugina się w miejscu trafienia i od razu odbija. Działa na kopii siatki przodu poduszki
/// (oryginał ze sceny zostaje nietknięty); brzeg poduszki stoi w miejscu, więc tarcza nie zmienia obrysu.
/// Dołek ma płaskie dno (promień r0) i łagodny brzeg; tarcza o głębokość dołka wychodzi ciosowi naprzeciw
/// (BraxObozTarcze czyta Wysuniecie), więc pięść / stopa siedzi w dołku. Środek, promień i głębokość przychodzą
/// z danych policzonych na siatce Braxa — brzeg dołka nie wchodzi w kończynę (zasada blokady ciała).
/// Układ uchwytu tarczy: początek = uchwyt, +z = strona do uderzeń, +y wzdłuż przedramienia.
/// </summary>
public sealed class BraxObozWgniecenieTarczy : MonoBehaviour
{
    const float K = 1.294f;
    const float TylPoduszki = .035f * K;                              // w układzie uchwytu, świat
    const float Narastanie = BraxObozTarczeDane.WgnNarastanie, Powrot = BraxObozTarczeDane.WgnPowrot;   // sekundy

    MeshFilter filtr; Mesh siatka;
    Vector3[] baza, zywe, wUchwycie; Vector3[] normalneBazy;
    Vector3 kierunek;                 // −z uchwytu w układzie siatki
    Vector2 srodek; float glebokosc, dno, sigma, czas = -1f;

    /// <summary>O ile (metry Areny) tarcza ma teraz wyjść ciosowi naprzeciw = bieżąca głębokość dołka.</summary>
    public float Wysuniecie { get; private set; }
    /// <summary>Faza wgniecenia 0…1 (1 = najgłębiej).</summary>
    public float Faza { get; private set; }
    bool gotowe, bylo;

    public static BraxObozWgniecenieTarczy Dla(Transform tarcza)
    {
        if (!tarcza) return null;
        var w = tarcza.GetComponent<BraxObozWgniecenieTarczy>();
        return w ? w : tarcza.gameObject.AddComponent<BraxObozWgniecenieTarczy>();
    }

    void Przygotuj()
    {
        gotowe = true;
        // przód poduszki = siatka sięgająca najdalej w +z uchwytu (czerwona skóra); reszta tarczy jest sztywna
        float najdalej = 0f;
        foreach (var f in GetComponentsInChildren<MeshFilter>(true))
        {
            var m = f.sharedMesh; if (!m || !m.isReadable) continue;
            float z = transform.InverseTransformPoint(f.transform.TransformPoint(m.bounds.center)).z;
            float przod = z + m.bounds.extents.magnitude;
            if (z > TylPoduszki * .8f && przod > najdalej) { najdalej = przod; filtr = f; }
        }
        if (!filtr) return;
        siatka = Instantiate(filtr.sharedMesh); siatka.name = filtr.sharedMesh.name + " · wgniecenie"; siatka.MarkDynamic();
        baza = siatka.vertices; zywe = (Vector3[])baza.Clone(); normalneBazy = siatka.normals;
        wUchwycie = new Vector3[baza.Length];
        for (int i = 0; i < baza.Length; i++) wUchwycie[i] = transform.InverseTransformPoint(filtr.transform.TransformPoint(baza[i]));
        kierunek = filtr.transform.InverseTransformDirection(-transform.forward);
        kierunek *= 1f / Mathf.Max(1e-6f, filtr.transform.lossyScale.x);       // przesunięcie w jednostkach siatki
        filtr.sharedMesh = siatka;
    }

    /// <summary>Cios: środek dołka w układzie uchwytu tarczy, promień płaskiego dna, szerokość brzegu i głębokość —
    /// wszystko w metrach Areny (×K w świecie).</summary>
    public void Uderz(Vector2 srodekM, float dnoM, float sigmaM, float glebokoscM)
    {
        if (!gotowe) Przygotuj();
        if (!filtr || glebokoscM <= 0f) return;
        srodek = srodekM * K; dno = dnoM * K; sigma = Mathf.Max(.01f, sigmaM) * K; glebokosc = glebokoscM * K;
        czas = 0f; enabled = true;
    }

    void LateUpdate()
    {
        if (czas < 0f || !filtr) { enabled = false; return; }
        czas += Time.deltaTime;
        // szybko w głąb, potem skóra odbija z wygaszeniem
        float a = czas < Narastanie ? Mathf.SmoothStep(0f, 1f, czas / Narastanie)
                                    : Mathf.Exp(-(czas - Narastanie) / (Powrot * .35f));
        bool koniec = czas > Narastanie + Powrot;
        if (koniec) a = 0f;
        Faza = a; Wysuniecie = a * glebokosc / K;
        float odwr = 1f / (2f * sigma * sigma);
        for (int i = 0; i < baza.Length; i++)
        {
            var u = wUchwycie[i];
            float r = Mathf.Max(0f, Mathf.Sqrt((u.x - srodek.x) * (u.x - srodek.x) + (u.y - srodek.y) * (u.y - srodek.y)) - dno);
            // płaskie dno, łagodny brzeg; brzeg poduszki przy płycie stoi (dołek nie głębszy niż 80% pianki w tym miejscu)
            float d = Mathf.Min(a * glebokosc * Mathf.Exp(-r * r * odwr), Mathf.Max(0f, (u.z - TylPoduszki) * .8f));
            zywe[i] = baza[i] + kierunek * d;
        }
        siatka.vertices = zywe;
        if (koniec) { siatka.normals = normalneBazy; czas = -1f; enabled = false; }
        else siatka.RecalculateNormals();
        siatka.RecalculateBounds(); bylo = true;
    }

    void OnDisable()
    {
        if (bylo && siatka && baza != null && czas >= 0f) { siatka.vertices = baza; siatka.normals = normalneBazy; czas = -1f; }
        Faza = 0f; Wysuniecie = 0f;
    }

    void OnDestroy() { if (siatka) Destroy(siatka); }
}

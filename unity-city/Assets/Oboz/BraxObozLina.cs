using UnityEngine;

/// <summary>
/// OBÓZ — WSPINACZKA PO LINIE (właściciel 1.12, 21:23: „ten sznurek do góry, żeby wchodzić … taką animację dostaniemy?”).
/// W animacjach Braxa z Areny nie ma wspinania, więc ruch jest liczony z kodu na jego szkielecie (Mixamo):
///  • start minigry SIŁA na stanowisku „WSPINACZKA PO LINIE” → Brax podchodzi do liny i chwyta ją oburącz nad głową;
///  • każde „SZYBKO!” = przechwyt: niższa ręka sięga nad wyższą, Brax podciąga się wyżej (wysokość = postęp minigry,
///    do 3 m), nogi zgięte w kolanach oplatają linę;
///  • koniec minigry → Brax zjeżdża po linie na matę i wraca do zwykłego chodzenia.
/// Ręce i nogi ustawia dwukostkowe IK (ramię–przedramię–dłoń, udo–łydka–stopa) po pozie bazowej Areny — działa na
/// każdym szkielecie z tymi kośćmi, bez dodatkowych klipów. Kamera z boku liny jedzie w górę razem z Braxem.
/// </summary>
public sealed class BraxObozLina : MonoBehaviour
{
    public const float K = 1.294f;
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public Vector3 dol, gora;                      // lina (świat): punkt dolny i górny
    public string stanowisko = "WSPINACZK";
    public float maksWysokosc = 3f;                // m (przed K) — stopy najwyżej 3 m nad matą
    public bool Trwa { get; private set; }

    enum Faza { Brak, Wspinaczka, Zjazd }
    Faza faza;
    Transform ramieL, przedL, dlonL, ramieP, przedP, dlonP, udoL, lydkaL, stopaL, udoP, lydkaP, stopaP;
    float wys, celWys, przechwyt, chwytGorny, poczatekZjazdu, wysZjazdu;
    bool lewaWyzej;
    Vector3 przod, podloga;

    void OnEnable() { BraxMinigra.Rozpoczeta += Start_; BraxMinigra.Postep += Postep; BraxMinigra.Zakonczona += Koniec; }
    void OnDisable() { BraxMinigra.Rozpoczeta -= Start_; BraxMinigra.Postep -= Postep; BraxMinigra.Zakonczona -= Koniec; Zwolnij(); }

    void Start_(BraxMinigra.Rodzaj rodzaj, string tytul)
    {
        if (Trwa || rodzaj != BraxMinigra.Rodzaj.Sila || tytul == null || !tytul.Contains(stanowisko)) return;
        if (!brax || !brax.Gotowy || !gracz || !brax.poza) return;
        if (!Kosci()) { Debug.LogWarning("BRAXHORN_OBOZ_LINA brak kości Mixamo — wspinaczka bez ruchu"); return; }
        // Brax staje przodem do liny od strony, z której podszedł.
        var odLiny = gracz.transform.position - dol; odLiny.y = 0f;
        przod = odLiny.sqrMagnitude > 1e-4f ? -odLiny.normalized : Vector3.forward;
        podloga = Physics.Raycast(dol + Vector3.up * .5f * K, Vector3.down, out var hit, 2f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)
            ? hit.point : new Vector3(dol.x, gracz.transform.position.y, dol.z);
        wys = 0f; celWys = .15f * K; przechwyt = 1f; lewaWyzej = true; chwytGorny = 2.02f * K;
        Trwa = true; faza = Faza.Wspinaczka; brax.NaLinie = true; BraxMinigra.Kompakt = true;
        gracz.transform.rotation = Quaternion.LookRotation(przod);
    }

    void Postep(float p)
    {
        if (!Trwa || faza != Faza.Wspinaczka) return;
        float nowa = Mathf.Lerp(.15f, maksWysokosc, Mathf.Clamp01(p)) * K;
        if (nowa > celWys + .01f) { celWys = nowa; lewaWyzej = !lewaWyzej; przechwyt = 0f; }
    }

    void Koniec(float wynik)
    {
        if (!Trwa || faza != Faza.Wspinaczka) return;
        faza = Faza.Zjazd; poczatekZjazdu = Time.time; wysZjazdu = wys;
    }

    void Zwolnij()
    {
        if (!Trwa) return;
        Trwa = false; faza = Faza.Brak; BraxMinigra.Kompakt = false;
        if (brax) brax.NaLinie = false;
        if (gracz) gracz.TravelTo(podloga - przod * (.55f * K) + Vector3.up * .02f, Quaternion.LookRotation(-przod).eulerAngles.y);
    }

    bool Kosci()
    {
        if (ramieL) return true;
        var kosci = brax.poza.GetComponentsInChildren<Transform>(true);
        ramieL = Kosc(kosci, "mixamorigLeftArm"); przedL = Kosc(kosci, "mixamorigLeftForeArm"); dlonL = Kosc(kosci, "mixamorigLeftHand");
        ramieP = Kosc(kosci, "mixamorigRightArm"); przedP = Kosc(kosci, "mixamorigRightForeArm"); dlonP = Kosc(kosci, "mixamorigRightHand");
        udoL = Kosc(kosci, "mixamorigLeftUpLeg"); lydkaL = Kosc(kosci, "mixamorigLeftLeg"); stopaL = Kosc(kosci, "mixamorigLeftFoot");
        udoP = Kosc(kosci, "mixamorigRightUpLeg"); lydkaP = Kosc(kosci, "mixamorigRightLeg"); stopaP = Kosc(kosci, "mixamorigRightFoot");
        return ramieL && przedL && dlonL && ramieP && przedP && dlonP && udoL && lydkaL && stopaL && udoP && lydkaP && stopaP;
    }

    void LateUpdate()
    {
        if (!Trwa) return;
        if (!brax || !gracz || !brax.Gotowy) { Zwolnij(); return; }
        float dt = Time.deltaTime;
        if (faza == Faza.Zjazd)
        {
            float t = (Time.time - poczatekZjazdu) / 1.1f;
            celWys = wys = Mathf.Lerp(wysZjazdu, 0f, Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f) { Zwolnij(); return; }
        }
        else wys = Mathf.MoveTowards(wys, celWys, dt * 2.2f * K);                 // podciągnięcie ~2 m/s
        przechwyt = Mathf.MoveTowards(przechwyt, 1f, dt * 4.5f);

        // korzeń postaci: 25 cm przed liną, na wysokości wspinaczki
        var lina = new Vector3(dol.x, 0f, dol.z);
        var korzen = new Vector3(lina.x, podloga.y + wys, lina.z) - przod * (.27f * K);
        gracz.transform.position = korzen;
        gracz.transform.rotation = Quaternion.LookRotation(przod);
        brax.PozaRecznie("IDLE", .3);                                             // poza bazowa Areny, potem IK

        var prawo = Vector3.Cross(Vector3.up, przod);
        float yGorna = korzen.y + chwytGorny, yDolna = yGorna - .34f * K;
        // przechwyt: ręka, która ma być wyżej, jedzie po linie od dolnego chwytu do górnego (łuk od liny)
        float ruch = Mathf.SmoothStep(0f, 1f, przechwyt);
        float yL = lewaWyzej ? Mathf.Lerp(yDolna, yGorna, ruch) : yDolna;
        float yP = lewaWyzej ? yDolna : Mathf.Lerp(yDolna, yGorna, ruch);
        float odsuwL = lewaWyzej ? Mathf.Sin(ruch * Mathf.PI) * .12f * K : 0f, odsuwP = lewaWyzej ? 0f : Mathf.Sin(ruch * Mathf.PI) * .12f * K;
        var celL = new Vector3(lina.x, yL, lina.z) - prawo * .035f * K - przod * odsuwL;
        var celP = new Vector3(lina.x, yP, lina.z) + prawo * .035f * K - przod * odsuwP;
        IK(ramieL, przedL, dlonL, celL, -prawo - przod * .4f);
        IK(ramieP, przedP, dlonP, celP, prawo - przod * .4f);
        // nogi: kolana do przodu, stopy splecione na linie ~45 cm pod biodrami
        var stopy = new Vector3(lina.x, korzen.y + .42f * K, lina.z) - przod * .04f * K;
        IK(udoL, lydkaL, stopaL, stopy - prawo * .06f * K, przod + Vector3.up * .3f);
        IK(udoP, lydkaP, stopaP, stopy + prawo * .06f * K + Vector3.up * .08f * K, przod + Vector3.up * .3f);

        // kamera z boku liny, jedzie w górę razem z Braxem
        var kam = gracz.view;
        if (kam)
        {
            var cel = korzen + Vector3.up * 1.3f * K;
            var poz = cel + (prawo * 2.6f - przod * 2.9f + Vector3.up * .5f) * K;
            kam.transform.position = Vector3.Lerp(kam.transform.position, poz, 1f - Mathf.Exp(-dt * 6f));
            kam.transform.rotation = Quaternion.LookRotation(cel - kam.transform.position);
        }
    }

    static Transform Kosc(Transform[] kosci, string n) { foreach (var t in kosci) if (t.name == n) return t; return null; }

    /// <summary>Dwukostkowe IK bez znajomości osi kości: obrót kości tak, by wskazywały łokieć/kolano i cel.</summary>
    static void IK(Transform a, Transform b, Transform c, Vector3 cel, Vector3 biegun)
    {
        float la = Vector3.Distance(a.position, b.position), lb = Vector3.Distance(b.position, c.position);
        var doCelu = cel - a.position; float d = Mathf.Clamp(doCelu.magnitude, Mathf.Abs(la - lb) + 1e-3f, la + lb - 1e-3f);
        var kier = doCelu.normalized;
        var bok = biegun - kier * Vector3.Dot(biegun, kier);
        if (bok.sqrMagnitude < 1e-6f) bok = Vector3.Cross(kier, Vector3.right);
        bok.Normalize();
        float cosA = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
        var lokiec = a.position + kier * (cosA * la) + bok * (Mathf.Sqrt(1f - cosA * cosA) * la);
        a.rotation = Quaternion.FromToRotation(b.position - a.position, lokiec - a.position) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + kier * d - b.position) * b.rotation;
    }
}

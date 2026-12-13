using UnityEngine;
using U = BraxChampionsStanowisko.Ui;

// A seated, first-person meal. The same table UI, touch ownership, exit and floor checks as the showroom.
// Each ship has just one place setting. It is visible only at the chair actually occupied by the player.
public sealed class BraxStolowkaStatku : MonoBehaviour, IBraxStanowisko, IBraxStanowiskoBezKredytu
{
    public static readonly string[] Pliki = { "pizza", "hamburger", "frytki" };
    static readonly string[] Dania = { "PIZZA", "BURGER", "FRYTKI" };
    static readonly string[] Napoje = { "WODA", "SOK POMARAŃCZOWY", "SOK JABŁKOWY" };
    public string nazwa;
    public float skala = 1f;
    public BraxSeat[] miejsca;
    public Transform nakrycie, szklanka;
    public Transform[] dania;
    public MeshRenderer plyn;
    public Material[] napoje;

    enum Ruch { Brak, Jedzenie, Picie }
    Ruch ruch;
    int fotel = -1, danie = -1, napoj = -1;
    float poczatek;
    bool zjedzone, wypite;
    Vector3 Talerz => Vector3.up * (.017f * skala);
    Vector3 Szklo => new Vector3(.232f, 0, .192f) * skala;

    void OnEnable()
    {
        if (miejsca == null || !nakrycie || !szklanka || !plyn || dania == null || napoje == null ||
            dania.Length != Dania.Length || napoje.Length != Napoje.Length)
        {
            Debug.LogWarning("DO POPRAWKI STOŁÓWKA " + nazwa + " | niepełne wyposażenie");
            return;
        }
        for (int i = 0; i < miejsca.Length; i++)
            if (miejsca[i]) BraxChampionsStanowisko.Rejestruj(this, miejsca[i], i);
    }

    public string Tytul(int i) => nazwa + " · STOŁÓWKA";

    void Podaj(int i)
    {
        if (fotel == i) return;
        fotel = i;
        var krzeslo = miejsca[i].transform;
        // Both ships: cushion 51 cm, tabletop 79.75 cm above deck, 1.48 / 1.50 m to table centre.
        nakrycie.SetPositionAndRotation(krzeslo.position + (krzeslo.forward * .80f + krzeslo.up * .29f) * skala, krzeslo.rotation);
        danie = -1;
        for (int k = 0; k < dania.Length; k++)
            if (dania[k]) { WybierzDanie(k); break; }
        WybierzNapoj(0);
        nakrycie.gameObject.SetActive(true);
    }

    void WybierzDanie(int k)
    {
        if (danie >= 0) dania[danie].gameObject.SetActive(false);
        danie = k;
        zjedzone = false;
        dania[k].localPosition = Talerz;
        dania[k].gameObject.SetActive(true);
    }

    void WybierzNapoj(int k)
    {
        napoj = k;
        wypite = false;
        szklanka.localPosition = Szklo;
        szklanka.localRotation = Quaternion.identity;
        plyn.sharedMaterial = napoje[k];
        plyn.transform.localScale = Vector3.one;
        plyn.enabled = true;
    }

    public void Kadr(int i, Camera kamera, out Vector3 oko, out Quaternion obrot)
    {
        Podaj(i);
        oko = nakrycie.TransformPoint(new Vector3(0, .71f, -.64f) * skala);
        obrot = Quaternion.LookRotation(nakrycie.TransformPoint(new Vector3(.025f, .05f, -.055f) * skala) - oko, nakrycie.up);
        if (ruch == Ruch.Brak) return;
        bool je = ruch == Ruch.Jedzenie;
        float t = Mathf.Clamp01((Time.unscaledTime - poczatek) / (je ? 2.1f : 1.7f));
        float unies = Mathf.SmoothStep(0f, 1f, t / .39f);
        if (je)
        {
            // Bring the portion off the plate towards the player, below the first-person view.
            dania[danie].localPosition = Talerz + new Vector3(.035f, .43f, -.57f * unies) * (unies * skala);
            if (t >= .5f) dania[danie].gameObject.SetActive(false);
        }
        else
        {
            float doUst = unies * (1f - Mathf.SmoothStep(0f, 1f, (t - .64f) / .36f));
            szklanka.localPosition = Vector3.Lerp(Szklo, new Vector3(.07f, .41f, -.455f) * skala, doUst);
            float ubylo = Mathf.SmoothStep(0f, 1f, (t - .39f) / .25f);
            szklanka.localRotation = Quaternion.Euler(-40f * doUst * ubylo, 0f, 0f);
            plyn.transform.localScale = new Vector3(1f, Mathf.Max(.001f, 1f - ubylo), 1f);
            plyn.enabled = ubylo < 1f;
        }
        if (t < 1f) return;
        ruch = Ruch.Brak;
        if (je)
        {
            zjedzone = true;
            var energia = BraxFighterEnergy.Instance;
            if (energia && !energia.IsPaused) energia.Refill();
        }
        else wypite = true;
    }

    public void Panel(int i, U ui)
    {
        Podaj(i);
        var r = ui.dol;
        float p = Mathf.Max(3f, ui.s * .009f);
        float h = (r.height - 3f * p) * .5f, w = (r.width - 5f * p) * .25f;
        Rect Pole(int kol, int rzad) => new Rect(r.x + p + kol * (w + p), r.y + p + rzad * (h + p), w, h);
        bool wolny = ruch == Ruch.Brak;
        for (int k = 0; k < Dania.Length; k++)
            if (ui.Przycisk(Pole(k, 0), Dania[k], k == danie && !zjedzone ? U.Zielen : U.Granat, U.Krem, wolny && dania[k]))
                WybierzDanie(k);
        for (int k = 0; k < Napoje.Length; k++)
            if (ui.Przycisk(Pole(k, 1), Napoje[k], k == napoj && !wypite ? U.Zielen : U.Granat, U.Krem, wolny && napoje[k]))
                WybierzNapoj(k);
        string jedz = danie < 0 ? "BRAK DAŃ" : zjedzone ? "ZJEDZONE" : ruch == Ruch.Jedzenie ? "JESZ…" : "ZJEDZ";
        string pij = wypite ? "WYPITO" : ruch == Ruch.Picie ? "PIJESZ…" : "WYPIJ";
        if (ui.Przycisk(Pole(3, 0), jedz, U.Czerwien, U.Krem, wolny && danie >= 0 && !zjedzone, true))
        { ruch = Ruch.Jedzenie; poczatek = Time.unscaledTime; }
        if (ui.Przycisk(Pole(3, 1), pij, U.Czerwien, U.Krem, wolny && !wypite, true))
        { ruch = Ruch.Picie; poczatek = Time.unscaledTime; }
    }

    public void Wstal(int i)
    {
        ruch = Ruch.Brak;
        fotel = -1;
        if (nakrycie) nakrycie.gameObject.SetActive(false);
        foreach (var o in dania) if (o) o.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (fotel < 0) return;
        if (BraxChampionsStanowisko.Gra(this, fotel)) BraxChampionsStanowisko.Wstan();
        else Wstal(fotel);
    }
}

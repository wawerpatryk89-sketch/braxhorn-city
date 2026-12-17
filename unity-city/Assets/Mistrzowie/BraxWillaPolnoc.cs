using UnityEngine;

// Oględziny są lokalne dla prywatnego wydania. W zwykłej grze dostęp ustala rejestr własności.
// Przekazanie dostępu nie otwiera drzwi i nie zmienia oferty na sprzedaną podczas oględzin.
[DisallowMultipleComponent]
public sealed class BraxWillaPolnoc : MonoBehaviour, IBraxInterakcja
{
    public string idDomu;
    public string projekt;
    public int cale;
    public Vector3 srodekDzialki, polowaDzialki;
    public Transform mocowanieTV;
    public GameObject skrzydla, tabliczka;
    public Behaviour[] wyposazenie;

    [System.Serializable]
    public sealed class Drzwi
    {
        public Transform ruch;
        public Vector3 prog, zawias, przesuw, normalna;
        public float kat;
        [System.NonSerialized] public float faza;
        [System.NonSerialized] public bool otwarte;

        public void Ustaw(float p)
        {
            faza = p;
            if (!ruch) return;
            float f = p*p*(3f-2f*p);
            Quaternion q = Quaternion.Euler(0f, kat*f, 0f);
            ruch.localRotation = q;
            ruch.localPosition = zawias - q*zawias + przesuw*f;
        }

        public bool Blisko(Vector3 pozycja, float zasieg)
        {
            Vector3 d = pozycja - prog;
            return Mathf.Abs(d.y) < 1.32f && d.x*d.x + d.z*d.z <= zasieg*zasieg;
        }

        public void Krok(Vector3 pozycja, float dt)
        {
            if (!otwarte && faza <= 0f) return;
            if (otwarte && !Blisko(pozycja, 2.5f)) otwarte = false;
            Vector3 delta = pozycja - prog;
            float glebokosc = delta.x*normalna.x + delta.z*normalna.z;
            // Od strony zawiasu potrzebujemy miejsca na cały łuk.
            if (!otwarte && Blisko(pozycja, 2.0f) && glebokosc > -.56f &&
                glebokosc < (kat == 0f ? .56f : 1.67f)) return;
            float cel = otwarte ? 1f : 0f;
            if (faza != cel) Ustaw(Mathf.MoveTowards(faza, cel, dt * (kat == 0f ? 1.12f : 1.55f)));
        }
    }

    public Drzwi[] wejscia = new Drzwi[3];
    public bool NaSprzedaz { get; private set; } = true;
    public bool MaDostep { get; private set; }
    public bool Ogladanie { get; private set; }

    bool Komplet => skrzydla && tabliczka && wejscia != null && wejscia.Length == 3 &&
        wejscia[0]?.ruch && wejscia[1]?.ruch && wejscia[2]?.ruch;

    void Awake() => UstawStan(true, false);
    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        UstawStan(NaSprzedaz, MaDostep && !Ogladanie);
    }

    public void UstawStan(bool oferta, bool dostep)
    {
        NaSprzedaz = oferta;
        Ogladanie = false;
        MaDostep = !oferta && dostep && Komplet;
        if (skrzydla) skrzydla.SetActive(true);
        if (tabliczka) tabliczka.SetActive(oferta);
        if (wejscia != null)
            foreach (var d in wejscia)
                if (d != null) { d.otwarte = false; d.Ustaw(0f); }
        Wyposazenie(false);
    }

    void Wyposazenie(bool pietro)
    {
        if (wyposazenie == null) return;
        foreach (var b in wyposazenie)
        {
            if (!b) continue;
            bool gora = b is BraxSeat && b.transform.position.y - transform.position.y > 3f;
            bool aktywny = MaDostep && (b is BraxClaudeGrajek || gora == pietro);
            if (!aktywny && b.enabled && b is BraxClaudeGrajek stereo) stereo.ZakonczOgladanieWilli();
            if (b.enabled != aktywny) b.enabled = aktywny;
        }
    }

    int Wybor(Vector3 gracz)
    {
        if (!Komplet) return -1;
        var p = transform.InverseTransformPoint(gracz);
        if (!MaDostep)
        {
#if UNITY_EDITOR || BRAX_WAWER_WIZYTA
            if (NaSprzedaz && wejscia[0].Blisko(p, 1.85f)) return 0;
#endif
            return -1;
        }
        for (int i = 0; i < 3; ++i)
            if (wejscia[i].Blisko(p, i == 1 ? 2.3f : 1.85f)) return i;
        return -1;
    }

    public string Kontekst(Vector3 gracz)
    {
        int i = Wybor(gracz);
        if (i < 0) return "";
        if (!MaDostep) return "OTWÓRZ WILLĘ";
        return wejscia[i].otwarte ? "ZAMKNIJ DRZWI" : "OTWÓRZ DRZWI";
    }

    public bool Wykonaj(Vector3 gracz)
    {
        int i = Wybor(gracz);
        if (i < 0) return false;
#if UNITY_EDITOR || BRAX_WAWER_WIZYTA
        if (!MaDostep)
        {
            Ogladanie = MaDostep = true;
            Wyposazenie(false);
        }
#endif
        var d = wejscia[i];
        d.otwarte = !d.otwarte;
        return true;
    }

    void LateUpdate()
    {
        if (!MaDostep) return;
        var gracz = BraxChampionsGry.Gracz;
        if (!gracz) return;
        var p = transform.InverseTransformPoint(gracz.transform.position);
        // Po odejściu poza obrys domu i tarasów kończymy tylko sesję oględzin.
        var dxy = p - srodekDzialki;
        if (Ogladanie && (Mathf.Abs(dxy.x) > polowaDzialki.x || Mathf.Abs(dxy.z) > polowaDzialki.z))
        {
            UstawStan(true, false);
            return;
        }
        foreach (var d in wejscia) d.Krok(p, Time.deltaTime);
        if (!gracz.seat) Wyposazenie(p.y > 2.1f);
    }
}

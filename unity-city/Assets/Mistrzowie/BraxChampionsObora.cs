using System;
using UnityEngine;

// Trzy stanowiska na wzgórzu. Sterowanie ręczne jest dostępne z korytarza obsługi.
// Występ korzysta z tego samego napędu i tej samej blokady zamykania.
[DefaultExecutionOrder(9000)]
public sealed class BraxChampionsObora : MonoBehaviour
{
    [Serializable]
    sealed class Boks
    {
        public Transform wrota, panel, karmidlo, siano, poidlo, woda;
        public BoxCollider kolizja;
        public Vector3 dol, gora, paszaStart, wodaStart;
        [NonSerialized] public float ruch, pasza, zapas;
        [NonSerialized] public bool otworz, przerwano;
    }

    [SerializeField] Boks[] boksy = new Boks[3];
    readonly Transform[] byki = new Transform[3];
    public float skala = 2.33f / 1.8f;
    public float czasOtwarcia = 1.35f, czasZamkniecia = 1.50f;
    // Czas gry od pełnego do pustego przy obecności zwierzęcia, 0 wyłącza zużycie.
    public float sekundySiana = 480f, sekundyWody = 360f;
    [NonSerialized] public bool pokaz;
    BraxGymPlayer gracz;
    float znajdzZa;
    int panelGracza = -1;
    GUIStyle guzik, tekst;
    int rozmiar;
    static readonly string[] nazwy = { "BOKS 1", "BOKS 2", "BOKS 3" };

    // Wywołuje generator przed zapisem sceny. Nie przechowujemy odwołań do innych scen.
    public void UstawBoks(int i, Transform wrota, Vector3 otwarteLokalnie, Transform panel,
        Transform karmidlo, Transform siano, Transform poidlo, Transform woda)
    {
        if ((uint)i >= 3u) throw new ArgumentOutOfRangeException(nameof(i));
        if (!wrota || !wrota.parent || !panel || !karmidlo || !siano || !poidlo || !woda ||
            !(skala > 0f) || !(otwarteLokalnie.y > wrota.localPosition.y))
            throw new ArgumentException("Niepełne stanowisko obory " + (i+1));
        var box = wrota.GetComponentInChildren<BoxCollider>(true);
        if (!box || !box.enabled || box.isTrigger)
            throw new InvalidOperationException("Brak kolizji ruchomych wrót " + (i+1));
        boksy[i] = new Boks { wrota=wrota, panel=panel, karmidlo=karmidlo, siano=siano,
            poidlo=poidlo, woda=woda, kolizja=box, dol=wrota.localPosition, gora=otwarteLokalnie,
            paszaStart=siano.localPosition, wodaStart=woda.localPosition };
#if UNITY_EDITOR
        // Każda z tych grup ma własny klucz w Group / Flush. Nie unieruchamiaj jej w batchu.
        foreach (var element in new[] { wrota, siano, woda })
            foreach (var t in element.GetComponentsInChildren<Transform>(true))
                t.gameObject.isStatic = false;
#endif
    }

    public void ZarejestrujByka(int i, Transform byk)
    {
        if ((uint)i >= 3u) throw new ArgumentOutOfRangeException(nameof(i));
        byki[i] = byk;
    }

    bool Gotowy(int i)
    {
        if ((uint)i >= 3u || boksy == null || i >= boksy.Length) return false;
        var b = boksy[i];
        return b != null && b.wrota && b.wrota.parent && b.kolizja && b.kolizja.enabled &&
            !b.kolizja.isTrigger && b.panel && b.karmidlo && b.poidlo && b.siano && b.woda;
    }
    public bool Otwarte(int i) => Gotowy(i) && boksy[i].otworz && boksy[i].ruch >= 1f;
    public bool Zamkniete(int i) => Gotowy(i) && !boksy[i].otworz && boksy[i].ruch <= 0f;
    public float Siano(int i) => Gotowy(i) ? boksy[i].pasza : 0f;
    public float Woda(int i) => Gotowy(i) ? boksy[i].zapas : 0f;
    // Grupy geometrii są zapisane w lokalnym układzie wzgórza. Zmiana poziomu
    // zachowuje dno koryta y=0,269+0,104/2. Skala zmienia się tylko w pionie.
    static int Procent(float poziom) => poziom>0f ? Mathf.Max(1,Mathf.RoundToInt(poziom*100f)) : 0;
    void Poziom(Transform t, Vector3 poczatek, float zapas)
    {
        // Procenty są zaokrąglane tylko na panelu. Dodatnia skala chroni macierz
        // normalnych przy końcówce zapasu. Tafla i włókna należą do swoich grup.
        float h = Mathf.Clamp(zapas, .0001f, 1f);
        t.localScale = new Vector3(1f,h,1f);
        t.localPosition = poczatek + Vector3.up * (.321f * skala * (1f-h));
        bool widoczne = zapas > 0f;
        if (t.gameObject.activeSelf != widoczne) t.gameObject.SetActive(widoczne);
    }

    public bool Nakarm(int i)
    {
        if (!Gotowy(i)) return false;
        boksy[i].pasza = 1f;
        Poziom(boksy[i].siano,boksy[i].paszaStart,boksy[i].pasza);
        return true;
    }
    public bool Napoj(int i)
    {
        if (!Gotowy(i)) return false;
        boksy[i].zapas = 1f;
        Poziom(boksy[i].woda,boksy[i].wodaStart,boksy[i].zapas);
        return true;
    }

    // Odtwórz próg na wysokości podłoża także przy uniesionej bramie.
    static Vector3 OdProgu(Boks b, Vector3 p)
    {
        Vector3 delta = b.wrota.parent.TransformVector(b.wrota.localPosition - b.dol);
        var tr = b.kolizja.transform;
        Vector3 lokalny = tr.InverseTransformPoint(p + delta) - b.kolizja.center;
        return Vector3.Scale(lokalny, tr.lossyScale);
    }

    bool WSwietle(Boks b, Transform obiekt, float promien)
    {
        if (!obiekt || !obiekt.gameObject.activeInHierarchy) return false;
        Vector3 p = OdProgu(b, obiekt.position);
        Vector3 h = Vector3.Scale(b.kolizja.size, b.kolizja.transform.lossyScale) * .5f;
        if (Mathf.Abs(p.y) > Mathf.Abs(h.y) + promien) return false;
        float dx = Mathf.Max(0, Mathf.Abs(p.x) - Mathf.Abs(h.x));
        float dz = Mathf.Max(0, Mathf.Abs(p.z) - Mathf.Abs(h.z));
        return dx*dx + dz*dz <= promien*promien;
    }

    public bool Zajete(int i)
    {
        if (!Gotowy(i)) return true;
        var b = boksy[i];
        if (gracz && WSwietle(b, gracz.transform, .65f * skala)) return true;
        // Zasięg od kości Root obejmuje też rogi i ogon wszystkich trzech zwierząt.
        for (int j=0; j<3; j++) if (WSwietle(b, byki[j], 2.35f * skala)) return true;
        return false;
    }

    public bool UstawWrota(int i, bool otworz)
    {
        if (!Gotowy(i)) return false;
        var b = boksy[i];
        if (!otworz && Zajete(i))
        {
            if (b.ruch > 0f) b.otworz = true;
            b.przerwano = true;
            return false;
        }
        b.otworz = otworz;
        b.przerwano = false;
        return true;
    }

    void Start()
    {
        gracz = FindAnyObjectByType<BraxGymPlayer>();
        for (int i=0; i<3; i++) if (Gotowy(i))
        {
            var b=boksy[i];
            b.pasza=b.zapas=.5f;
            Poziom(b.siano,b.paszaStart,b.pasza);
            Poziom(b.woda,b.wodaStart,b.zapas);
        }
    }

    void Przesun(int i, Boks b, float dt)
    {
        // Po wejściu w światło opuszczanych wrót ponownie je unieś. Wymagaj nowego
        // zlecenia zamknięcia po zwolnieniu przejścia.
        if (!b.otworz && b.ruch > 0f && Zajete(i)) { b.otworz=true; b.przerwano=true; }
        float cel = b.otworz ? 1f : 0f;
        float ruch = Mathf.MoveTowards(b.ruch, cel, dt / Mathf.Max(.2f, b.otworz ? czasOtwarcia : czasZamkniecia));
        if (Mathf.Abs(cel-ruch)<.00001f) ruch=cel;
        if (ruch == b.ruch) return;
        b.ruch = ruch;
        b.wrota.localPosition = Vector3.Lerp(b.dol, b.gora, ruch*ruch*(3f - 2f*ruch));
    }

    void Zuzycie(int i, Boks b, float dt)
    {
        var byk = byki[i];
        if (!byk || !byk.gameObject.activeInHierarchy || b.ruch>0f || b.otworz || pokaz) return;
        var p = b.wrota.parent.InverseTransformPoint(byk.position);
        var st = b.wrota.parent.InverseTransformPoint(b.karmidlo.position);
        var prog = b.wrota.parent.InverseTransformPoint(b.kolizja.transform.TransformPoint(b.kolizja.center));
        if (Mathf.Abs(p.x-prog.x)>1.88f*skala || p.z<=prog.z || p.z>st.z+.55f*skala ||
            Mathf.Abs(p.y-prog.y)>2.2f*skala) return;
        if (sekundySiana>0f && b.pasza>0f)
        {
            b.pasza = Mathf.Max(0f,b.pasza-dt/sekundySiana);
            Poziom(b.siano,b.paszaStart,b.pasza);
        }
        if (sekundyWody>0f && b.zapas>0f)
        {
            b.zapas = Mathf.Max(0f,b.zapas-dt/sekundyWody);
            Poziom(b.woda,b.wodaStart,b.zapas);
        }
    }

    // Tylko pieszy w korytarzu za tym boksem. Bez aktywacji przez tylną ścianę
    // lub z wnętrza boksu. Współrzędne odnoszą się do lokalnego układu wzgórza.
    bool Obsluga => gracz && gracz.ready && !gracz.Wstrzymany && !gracz.Martwy &&
        !gracz.KoniecGry && !gracz.championsCar && !gracz.vessel && !gracz.seat;

    void LateUpdate()
    {
        panelGracza = -1;
        if (!gracz && Time.unscaledTime >= znajdzZa)
        {
            znajdzZa = Time.unscaledTime + 2f;
            gracz = FindAnyObjectByType<BraxGymPlayer>();
        }
        if (Time.deltaTime <= 0 || (gracz && gracz.Wstrzymany)) return;
        float dt = Mathf.Min(.1f, Time.deltaTime);
        bool pieszy = Obsluga;
        for (int i=0; i<3; i++)
        {
            if (!Gotowy(i)) continue;
            var b = boksy[i];
            Przesun(i, b, dt);
            Zuzycie(i, b, dt);
            if (!pieszy) continue;
            var root = b.wrota.parent;
            Vector3 d = root.InverseTransformPoint(gracz.transform.position) - root.InverseTransformPoint(b.panel.position);
            if (d.z>=0f && d.z<2.06f*skala && Mathf.Abs(d.y)<1.95f*skala &&
                Mathf.Abs(d.x-1.43f*skala)<1.90f*skala) panelGracza=i;
        }
    }

    void OnGUI()
    {
        int i = panelGracza;
        if (i<0 || !Gotowy(i) || !Obsluga) return;
        var b = boksy[i];
        var safe = Screen.safeArea;
        float h = Mathf.Min(safe.width, safe.height);
        float w = Mathf.Min(safe.width*.60f, h*1.33f);
        float a = safe.center.x - w*.5f, y = Screen.height - safe.yMax + h*.075f;
        int px = Mathf.Max(11,Mathf.RoundToInt(Mathf.Min(h*.028f,w*.027f)));
        if (guzik == null || rozmiar != px)
        {
            rozmiar = px;
            guzik = new GUIStyle(GUI.skin.button){alignment=TextAnchor.MiddleCenter,fontSize=px,fontStyle=FontStyle.Bold};
            tekst = new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=px};
        }
        bool blokada = Zajete(i);
        string status = pokaz ? "Pokaz • sterowanie automatyczne" : blokada ? "Przejście zajęte" :
            b.przerwano ? "Zamknięcie przerwane" : Otwarte(i) ? "Wrota otwarte" :
            Zamkniete(i) ? "Wrota zamknięte" : b.otworz ? "Otwieranie" : "Zamykanie";
        float linia=h*.065f;
        GUI.Box(new Rect(a,y,w,linia),nazwy[i]+"   •   "+status,tekst);
        y+=linia;
        float cz=w/3f;
        bool wl = GUI.enabled;
        GUI.enabled = wl && !pokaz && !(blokada && b.otworz);
        if (GUI.Button(new Rect(a,y,cz,h*.092f),b.otworz?"Zamknij":"Otwórz",guzik)) UstawWrota(i,!b.otworz);
        GUI.enabled = wl && b.pasza<.995f;
        if (GUI.Button(new Rect(a+cz,y,cz,h*.092f),"+ Siano "+Procent(b.pasza)+"%",guzik)) Nakarm(i);
        GUI.enabled = wl && b.zapas<.995f;
        if (GUI.Button(new Rect(a+cz*2f,y,cz,h*.092f),"+ Woda "+Procent(b.zapas)+"%",guzik)) Napoj(i);
        GUI.enabled = wl;
    }
}

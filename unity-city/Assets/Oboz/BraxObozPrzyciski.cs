using UnityEngine;

// Fingers are owned from touch-down until release. Read the pad before the
// action touches, including when both thumbs land on the very same frame.
[DefaultExecutionOrder(-90)]
public sealed class BraxObozPrzyciski : MonoBehaviour
{
    public const int P1=0, K1=1, Garda=2, Combo=3, Unik=4, Ile=5;
    static readonly string[] Napisy = { "PIĘŚĆ", "KOP", "BLOK", "SERIA", "UNIK" };
    static BraxObozPrzyciski inst;

    public BraxObozZawodnik zawodnik;
    public BraxObozWalka walka;
    public BraxGymPlayer gracz;
    public BraxObozPlanHud plan;
    public BraxWorek[] worki = System.Array.Empty<BraxWorek>();

    readonly Vector2[] srodek = new Vector2[Ile];      // ekran, y w górę
    readonly float[] promien = new float[Ile];
    readonly bool[] widoczny = new bool[Ile];
    readonly int[] palec = { -1, -1, -1, -1, -1 };
    Vector2 centrum, wychylenie;
    float zasieg;
    public static Vector2 Kierunek => inst && inst.ring && inst.aktywne ? inst.wychylenie : Vector2.zero;
    readonly float[] blysk = new float[Ile];
    int palecKierunku = -1;
    int ukW, ukH, ukWersja = -1; Rect ukSafe; bool ukRing;
    float s;
    bool aktywne, ring;
    bool ukUnik, ukComboWorki;

    public static bool Trzymany(int b) => inst && b >= 0 && b < Ile && inst.palec[b] >= 0;
    public static bool Aktywne => inst && inst.aktywne;

    void Awake() { inst = this; useGUILayout = false; }
    void OnEnable() { inst = this; BraxTouchControls.PunktZajety = Zajety; }
    void OnDisable()
    {
        if (BraxTouchControls.PunktZajety == (System.Func<Vector2, bool>)Zajety) BraxTouchControls.PunktZajety = null;
        BraxTouchControls.WlasneCiosy = false; BraxTouchControls.BezJoysticka = false;
        Puszczone(); aktywne=false;
        if (inst==this) inst=null;
    }
    void OnApplicationFocus(bool focus) { if (!focus) Puszczone(); }
    void OnApplicationPause(bool paused) { if (paused) Puszczone(); }

    // Dotyk na przyciskach walki, na panelu planu / zawodnika albo w czasie minigry nie rusza joysticka ani kamery.
    bool Zajety(Vector2 p)
    {
        if (Zaslona) return true;
        if (BraxMinigra.TarczeTrwaja) return BraxMinigra.DotykTarcz(p);
        if (BraxMinigra.TrasaTrwa) return BraxMinigra.DotykTrasy(p);
        if (BraxMinigra.Trwa) return true;
        if (BraxObozBieznia.Trwa) return BraxObozBieznia.ZajmujeDotyk(p);
        if (BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa) return true;
        if (plan && plan.Zajmuje(p)) return true;
        if (!(walka && walka.Aktywna) && (BraxDotyk.W(p, BraxStatystykiHud.Obszar) || BraxDotyk.W(p, BraxStatystykiHud.ObszarPanelu))) return true;
        if (walka && walka.Aktywna && walka.Zajmuje(p)) return true;
        return aktywne && Trafia(p) >= 0;
    }

    bool PieszoBezPojazdu => gracz && gracz.ready && !gracz.Paused && !gracz.vessel && !gracz.seat && !gracz.autoGracza;

    // ---------------- ZASŁONA WCZYTYWANIA (2.12 noc, film IMG_3339) ----------------
    // Dane Areny Braxa i Nyxy czytają się na telefonie kilka sekund po starcie sceny. Do tego czasu gracz nie widzi
    // sztywnych postaci w pozie spoczynkowej ani nie steruje — ekran mówi, co się dzieje. Nyxa ma 40 s, potem gra rusza
    // bez niej (błąd w dzienniku), a błąd danych Braxa jest pokazany na zasłonie zamiast zawieszenia gry.
    public const float NyxaMaksCzekania = 40f;
    BraxObozNyxa nyxa; bool nyxaSzukana;
    public static bool Wczytuje => inst && inst.Zaslona;
    bool Zaslona
    {
        get
        {
            if (!zawodnik || BraxEkranStartowy.Czeka) return false;
            if (!zawodnik.Gotowy) return true;
            if (!nyxaSzukana) { nyxaSzukana = true; nyxa = FindAnyObjectByType<BraxObozNyxa>(); }
            return nyxa && !nyxa.Gotowa && Time.timeSinceLevelLoad < NyxaMaksCzekania;
        }
    }
    void RysujZaslone()
    {
        GUI.depth = -5;   // nad HUD (0…6), pod menu pauzy (−10) i ekranem startowym (−50)
        float W = Screen.width, H = Screen.height, sk = Mathf.Min(W, H);
        var c0 = GUI.color; GUI.color = new Color(.02f, .03f, .02f, 1f);
        GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture); GUI.color = c0;
        string blad = zawodnik ? zawodnik.Blad : "";
        string tytul = string.IsNullOrEmpty(blad) ? "WCZYTUJĘ ZAWODNIKÓW" : "BŁĄD DANYCH BRAXA";
        int kropki = 1 + (int)(Time.unscaledTime * 2.5f) % 3;
        string opis = !string.IsNullOrEmpty(blad) ? blad
            : (zawodnik && zawodnik.Gotowy ? "BRAX GOTOWY · NYXA" : "BRAX · NYXA") + new string('.', kropki);
        BraxGui.Napis(new Rect(0f, H * .40f, W, sk * .08f), tytul, BraxGui.Styl(Mathf.RoundToInt(sk * .052f), true, TextAnchor.MiddleCenter), BraxGui.Akcent);
        BraxGui.Napis(new Rect(W * .1f, H * .40f + sk * .09f, W * .8f, sk * .07f), opis, BraxGui.Styl(Mathf.RoundToInt(sk * .03f), true, TextAnchor.MiddleCenter, true), BraxGui.Biel);
    }

    void Update()
    {
        bool nowyRing = walka && walka.Aktywna;
        if (nowyRing != ring) Puszczone();
        ring = nowyRing;
        bool wolny = zawodnik && zawodnik.Gotowy && !zawodnik.WRingu && PieszoBezPojazdu;
        bool teraz = (ring && gracz && !gracz.Paused && !walka.WynikNaEkranie) || wolny;
        if (BraxEkranStartowy.Czeka || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozBieznia.Trwa || BraxObozWahadlo.Trwa) teraz = false;
        if (teraz != aktywne) { aktywne = teraz; if (!teraz) Puszczone(); }
        // 2.12 noc (film IMG_3339): zanim Brax z Areny był gotowy, pokazywały się stare przyciski miasta (pięść, but, skok).
        // Obóz ma tylko własne przyciski walki — stare nigdy.
        BraxTouchControls.WlasneCiosy = true;
        BraxTouchControls.BezJoysticka = !BraxObozBieznia.Trwa && (ring || BraxMinigra.SeriaTrwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa);
        if (!aktywne) return;
        Uklad();
        if (ring) CzytajKierunek();
        for (int i=0;i<Input.touchCount;i++)
        {
            var t=Input.GetTouch(i);
            if (t.phase!=TouchPhase.Ended && t.phase!=TouchPhase.Canceled) continue;
            for (int b=0;b<Ile;b++) if (palec[b]==t.fingerId) palec[b]=-1;
        }
        for (int i=0;i<Input.touchCount;i++)
        {
            var t=Input.GetTouch(i);
            if (t.phase!=TouchPhase.Began || t.fingerId==palecKierunku) continue;
            int b=Trafia(t.position);
            if (b<0 || palec[b]>=0) continue;
            palec[b]=t.fingerId;
            blysk[b]=Time.unscaledTime+.13f;
            if(ring) walka.Nacisniety(b);
            else if(zawodnik)
            {
                switch (b)
                {
                    case P1: zawodnik.Uderz(false,gracz.KierunekObozu); break;
                    case K1: zawodnik.Uderz(true,gracz.KierunekObozu); break;
                    case Combo: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Combo); break;
                    case Unik: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Evade); break;
                }
            }
        }
        if (Input.touchCount==0) Puszczone();
        if (!ring && zawodnik && Application.isMobilePlatform)
        {
            zawodnik.Garda=Trzymany(Garda);
        }
    }
    void CzytajKierunek()
    {
        bool widocznyPalec=false;
        for(int i=0;i<Input.touchCount;i++)
        {
            var t=Input.GetTouch(i);
            if(t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled)continue;
            Vector2 d=(t.position-centrum)/Mathf.Max(1f,zasieg);
            if(palecKierunku<0 && t.phase==TouchPhase.Began && d.sqrMagnitude<=1.45f)
                palecKierunku=t.fingerId;
            if(palecKierunku!=t.fingerId)continue;
            widocznyPalec=true;
            wychylenie=d.sqrMagnitude<.035f ? Vector2.zero : Vector2.ClampMagnitude(d,1f);
        }
        if(!widocznyPalec){palecKierunku=-1;wychylenie=Vector2.zero;}
    }
    void Puszczone()
    {
        palecKierunku=-1;wychylenie=Vector2.zero;
        for (int b=0;b<Ile;b++) palec[b]=-1;
        if (zawodnik && Application.isMobilePlatform) zawodnik.Garda=false;
    }

    int Trafia(Vector2 p)
    {
        int best = -1; float bd = 1.15f;
        for (int b = 0; b < Ile; b++)
        {
            if (!widoczny[b]) continue;
            float d = (p - srodek[b]).magnitude / Mathf.Max(1f, promien[b]);
            if (d < bd) { bd = d; best = b; }
        }
        return best;
    }

    bool PrzyWorku()
    {
        var p = zawodnik.transform.position;
        foreach (var worek in worki)
        {
            if (!worek || !worek.isActiveAndEnabled) continue;
            Vector3 odstep = worek.transform.position - p;
            if (odstep.y >= worek.gora - 2f && odstep.y <= worek.dol + .5f &&
                odstep.x * odstep.x + odstep.z * odstep.z <= 2.5f * 2.5f) return true;
        }
        return false;
    }

    void Uklad()
    {
        var saG = BraxGui.BezpiecznyProstokat();
        int w = Screen.width, h = Screen.height, ver = BraxUstawienia.Wersja;
        bool unik = !ring && zawodnik && BraxObozWahadlo.Blisko(zawodnik.transform.position);
        bool comboWorki = !ring && zawodnik && zawodnik.Gotowy && zawodnik.HasClip("COMBO") && PrzyWorku();
        if (w==ukW && h==ukH && ver==ukWersja && saG==ukSafe && ring==ukRing && unik==ukUnik && comboWorki==ukComboWorki) return;
        ukW=w; ukH=h; ukWersja=ver; ukSafe=saG; ukRing=ring; ukUnik=unik; ukComboWorki=comboWorki;
        var sa = new Rect(saG.x,h-saG.yMax,saG.width,saG.height);
        s = Mathf.Min(sa.width,sa.height);
        float k = BraxUstawienia.SkalaPrzyciskow, m=s*.045f;
        float r = Mathf.Min(s*(ring?.078f:.062f)*k, s*.088f);
        float step=2.22f*r;
        var a = new Vector2(sa.xMax-m-r,sa.yMin+m+r);
        System.Array.Clear(widoczny,0,Ile);
        Ustaw(P1,a+new Vector2(-step,.20f*r),r);
        Ustaw(K1,a+new Vector2(0,.70f*r),r);
        Ustaw(Garda,a+new Vector2(-1.52f*r,2.36f*r),.91f*r);
        if(ring)
        {
            zasieg=1.72f*r;
            centrum=new Vector2(sa.xMin+m+zasieg,sa.yMin+m+zasieg);
            return;
        }
        // Extra gestures are available only beside the corresponding equipment.
        if(comboWorki)Ustaw(Combo,srodek[Garda]+Vector2.left*step,r*.78f);
        if(unik)Ustaw(Unik,srodek[Garda]+Vector2.up*step,r*.78f);
    }

    void Ustaw(int b, Vector2 c, float r) { srodek[b] = c; promien[b] = r; widoczny[b] = true; }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (Zaslona) { RysujZaslone(); return; }
        if (!aktywne) return;
        GUI.depth = 1;
        if (ring)
        {
            var c=new Vector2(centrum.x,Screen.height-centrum.y);
            BraxGui.PrzyciskKolowy(c,zasieg,null,false,BraxGui.Biel,.54f);
            var v=new Vector2(wychylenie.x,-wychylenie.y);
            BraxGui.PrzyciskKolowy(c+v*zasieg*.64f,zasieg*.36f,null,palecKierunku>=0,BraxGui.Akcent,.88f);
        }
        for (int b = 0; b < Ile; b++)
        {
            if (!widoczny[b]) continue;
            bool wc = palec[b] >= 0 || Time.unscaledTime < blysk[b];
            bool cios = b == P1 || b == K1 || b == Combo;
            var c = new Vector2(srodek[b].x, Screen.height - srodek[b].y);
            Color akcent = cios ? BraxGui.Trafienie : BraxGui.Akcent;
            bool reka = b == P1, noga = b == K1;
            float r = promien[b];
            BraxGui.PrzyciskKolowy(c, r, null, wc, akcent, .95f);
            if (reka || noga)
            {
                BraxGui.Kolo(c + Vector2.up * (.24f*r), .46f*r, reka ? BraxIkony.Piesc : BraxIkony.But, wc ? akcent : BraxGui.Biel);
                string sila = Napisy[b];
                BraxGui.Napis(new Rect(c.x-r,c.y+.17f*r,2f*r,.55f*r),sila,
                    BraxGui.Styl(Mathf.RoundToInt(r*.36f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
            }
            else
            {
                var st = BraxGui.Styl(Mathf.RoundToInt(r * (Napisy[b].Length > 4 ? .33f : .52f)), true, TextAnchor.MiddleCenter);
                BraxGui.Napis(new Rect(c.x-r,c.y-r,2f*r,2f*r),Napisy[b],st,BraxGui.Biel);
            }
        }
    }
}

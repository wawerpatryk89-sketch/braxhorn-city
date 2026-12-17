using UnityEngine;

// Obsługa dotyku Obozu. Zmiana miejsca zwalnia także przytrzymane przyciski.
[DefaultExecutionOrder(-90)]
public sealed class BraxObozPrzyciski : MonoBehaviour
{
    public const int P1=0,P2=1,K1=2,K2=3,Combo=4,Unik=5,Chwyt=6,Garda=7,Lewo=8,Prawo=9,Ile=10;
    static readonly string[] Napisy={"P1","P2","K1","K2","COMBO","U","CHWYT","GARDA","◀","▶"};
    readonly bool[] pressed=new bool[Ile];
    bool low;
    float guardStart;
    public static bool NiskiBlok=>inst && inst.low && Trzymany(Garda);
    static BraxObozPrzyciski inst;

    public BraxObozZawodnik zawodnik;
    public BraxObozWalka walka;
    public BraxGymPlayer gracz;
    public BraxObozPlanHud plan;
    public BraxWorek[] worki = System.Array.Empty<BraxWorek>();

    readonly Vector2[] srodek = new Vector2[Ile];      // ekran, y w górę
    readonly float[] promien = new float[Ile];
    readonly bool[] widoczny = new bool[Ile];
    readonly int[] palec = new int[Ile];
    readonly float[] blysk = new float[Ile];
    int palecKierunku = -1;
    int ukW, ukH, ukWersja = -1; Rect ukSafe; bool ukRing;
    float s;
    bool aktywne, ring;
    bool ukUnik, ukComboWorki;

    public static bool Trzymany(int b) => inst && b >= 0 && b < Ile && inst.palec[b] >= 0;
    public static bool Aktywne => inst && inst.aktywne;

    void Awake() { inst = this; useGUILayout = false; Puszczone(); }
    void OnEnable() { inst = this; BraxTouchControls.PunktZajety = Zajety; }
    void OnDisable()
    {
        if (BraxTouchControls.PunktZajety == (System.Func<Vector2, bool>)Zajety) BraxTouchControls.PunktZajety = null;
        BraxTouchControls.WlasneCiosy = false; BraxTouchControls.BezJoysticka = false;
        Puszczone(); aktywne=false;
    }
    void OnApplicationFocus(bool focus) { if (!focus) Puszczone(); }
    void OnApplicationPause(bool paused) { if (paused) Puszczone(); }

    // Dotyk na przyciskach walki, na panelu planu / zawodnika albo w czasie minigry nie rusza joysticka ani kamery.
    bool Zajety(Vector2 p)
    {
        if(gracz && gracz.BlokadaObozu)return true;
        if (BraxObozTrener.Rezyser&&BraxObozTrener.Rezyser.ZajmujePoleDnia(p))return true;
        if (BraxObozPodpowiedzi.Dotyk(p))return true;
        if (Zaslona) return true;
        if (BraxMinigra.TarczeTrwaja) return BraxMinigra.DotykTarcz(p);
        if (BraxMinigra.TrasaTrwa) return BraxMinigra.DotykTrasy(p);
        if (BraxMinigra.Trwa) return true;
        if (BraxObozWyscig.Trwa) return BraxObozWyscig.Dotyk(p);
        if (BraxObozBieznia.Trwa) return BraxObozBieznia.ZajmujeDotyk(p);
        if (BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa) return true;
        if (BraxObozPosilek.Zajmuje(p)) return true;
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
    bool CzekaNaKadr=>BraxObozTrener.Rezyser&&!BraxObozTrener.Rezyser.PierwszyKadr;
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
        if(!string.IsNullOrEmpty(blad))
            BraxGui.Napis(new Rect(W*.1f,H*.4f,W*.8f,sk*.12f),blad,BraxGui.Styl(Mathf.RoundToInt(sk*.03f),true,TextAnchor.MiddleCenter,true),BraxGui.Biel);
    }

    void Update()
    {
        if(CzekaNaKadr||gracz && gracz.BlokadaObozu)
        {
            Puszczone();aktywne=false;
            BraxTouchControls.WlasneCiosy=true;BraxTouchControls.BezJoysticka=true;
            return;
        }
        OdswiezPodejscieDoWorka();
        bool nowyRing = walka && walka.Aktywna;
        if (nowyRing != ring) Puszczone();
        ring = nowyRing;
        bool wolny = zawodnik && zawodnik.Gotowy && !zawodnik.WRingu && PieszoBezPojazdu;
        bool teraz = (ring && gracz && !gracz.Paused && !walka.WynikNaEkranie) || wolny;
        if (BraxEkranStartowy.Czeka || BraxObozWyscig.Trwa || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozBieznia.Trwa || BraxObozWahadlo.Trwa) teraz = false;
        if (teraz != aktywne) { aktywne = teraz; if (!teraz) Puszczone(); }
        // 2.12 noc (film IMG_3339): zanim Brax z Areny był gotowy, pokazywały się stare przyciski miasta (pięść, but, skok).
        // Obóz ma tylko własne przyciski walki — stare nigdy.
        BraxTouchControls.WlasneCiosy = true;
        BraxTouchControls.BezJoysticka = BraxObozBieznia.Trwa || BraxObozWyscig.OwalAktywny ||
            !BraxObozWyscig.Trwa && (ring || BraxMinigra.Dobiera || BraxMinigra.SeriaTrwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa);
        if (!aktywne) return;
        Uklad();
        // Collect every held modifier first. Touch ordering on Android must
        // not change forward + P1, grab + P2 or guard + combo.
        System.Array.Clear(pressed,0,Ile);
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began)
            {
                int b = Trafia(t.position);
                if (b < 0 || palec[b]>=0) continue;
                if(ring && Kierunek(b) && palecKierunku<0)palecKierunku=t.fingerId;
                palec[b] = t.fingerId; blysk[b] = Time.unscaledTime + .16f;
                pressed[b]=true;
                if(b==Garda){guardStart=t.position.y;low=false;}
            }
            else if(ring && t.phase==TouchPhase.Moved && palec[Garda]==t.fingerId)
            {
                low=guardStart-t.position.y>promien[Garda]*(low?.32f:.65f);
            }
            else if(t.phase == TouchPhase.Moved && ring && t.fingerId==palecKierunku)
            {
                int next=Trafia(t.position);
                for(int b=0;b<Ile;b++)if(Kierunek(b) && palec[b]==t.fingerId && b!=next)palec[b]=-1;
                if(Kierunek(next) && palec[next]<0)palec[next]=t.fingerId;
            }
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
            {
                if(t.fingerId==palecKierunku)palecKierunku=-1;
                if(t.fingerId==palec[Garda])low=false;
                for (int b = 0; b < Ile; b++) if (palec[b] == t.fingerId) { palec[b] = -1; }
            }
        }
        if (Input.touchCount == 0) Puszczone(false);
        if(ring)
        {
            if(pressed[Lewo])Nacisniety(Lewo);
            if(pressed[Prawo])Nacisniety(Prawo);
            if(pressed[Chwyt])Nacisniety(Chwyt);
        }
        for(int b=0;b<=Unik;b++)if(pressed[b])Nacisniety(b);
        if (!ring && zawodnik)
        {
            // W edytorze klawiatura dokłada swoje (BraxObozZawodnik.LateUpdate); na telefonie tylko dotyk.
            if (Application.isMobilePlatform) zawodnik.Garda = Trzymany(Garda);
        }
    }

    void Nacisniety(int b)
    {
        if(gracz && gracz.BlokadaObozu)return;
        if (ring) { walka.Nacisniety(b); return; }
        if (!zawodnik) return;
        switch (b)
        {
            case P1: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Punch); break;
            case P2: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Heavy); break;
            case K1: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Kick); break;
            case K2: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.HeavyKick); break;
            case Combo: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Combo); break;
            case Unik: zawodnik.Przycisk(BraxObozZawodnik.CampStrike.Evade); break;
        }
    }


    static bool Kierunek(int b) => b==Lewo || b==Prawo;

    void Puszczone(bool reset=true)
    {
        if(reset && walka)walka.ResetInput();
        low=false;
        palecKierunku=-1;
        for (int b = 0; b < Ile; b++) if (palec[b] >= 0) { palec[b] = -1; }
        if (zawodnik && Application.isMobilePlatform) zawodnik.Garda = false;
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

    BraxWorek worekZInstrukcja;
    Vector3 podejscieDoWorka;
    int dzienWorka,obozWorka;
    BraxWorek NajblizszyWorek()
    {
        if(!zawodnik || !gracz || !gracz.ready || ring)return null;
        BraxWorek wybrany=null;float odleglosc=2.5f*2.5f;
        foreach(var worek in worki)
        {
            if(!worek || !worek.isActiveAndEnabled)continue;
            var d=worek.transform.position-zawodnik.transform.position;
            if(d.y<worek.gora-2f || d.y>worek.dol+.5f)continue;
            float kwadrat=d.x*d.x+d.z*d.z;
            if(kwadrat<odleglosc){wybrany=worek;odleglosc=kwadrat;}
        }
        return wybrany;
    }
    void OdswiezPodejscieDoWorka()
    {
        if(!worekZInstrukcja)return;
        if(!worekZInstrukcja.isActiveAndEnabled || !gracz || BraxObozPlan.Dzien!=dzienWorka || BraxObozPlan.Oboz!=obozWorka ||
            (gracz.transform.position-podejscieDoWorka).sqrMagnitude>16f || !PrzyWorku())worekZInstrukcja=null;
    }
    public static bool PrzedWorkiem(System.Func<bool> rozpocznij)
    {
        if(!inst || !inst.isActiveAndEnabled || !inst.gracz || inst.ring || rozpocznij==null ||
            BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa || BraxObozBieznia.Trwa || BraxObozWyscig.Trwa)return false;
        inst.OdswiezPodejscieDoWorka();
        var worek=inst.NajblizszyWorek();
        if(!worek || worek==inst.worekZInstrukcja)return false;
        var controls=inst;
        return BraxObozInstrukcja.Przed(controls,controls.gracz,BraxObozInstrukcja.Typ.Worki,()=>
        {
            if(!controls || controls.NajblizszyWorek()!=worek)return false;
            controls.worekZInstrukcja=worek;controls.podejscieDoWorka=controls.gracz.transform.position;
            controls.dzienWorka=BraxObozPlan.Dzien;controls.obozWorka=BraxObozPlan.Oboz;
            return rozpocznij();
        },BraxObozPlan.MoznaZapisacProbe(BraxObozPlan.Liga.zawodnik,BraxLigaTabela.Proba.Worki));
    }

    void Uklad()
    {
        var saG = BraxGui.BezpiecznyProstokat();
        int w = Screen.width, h = Screen.height, ver = BraxUstawienia.Wersja;
        bool unik = !ring && zawodnik && BraxObozWahadlo.Blisko(zawodnik.transform.position);
        bool comboWorki = !ring && zawodnik && zawodnik.Gotowy && zawodnik.HasClip("COMBO") && PrzyWorku();
        if(w==ukW && h==ukH && ver==ukWersja && saG==ukSafe && ring==ukRing && unik==ukUnik && comboWorki==ukComboWorki)return;
        if(w!=ukW||h!=ukH||saG!=ukSafe)Puszczone();
        ukW=w; ukH=h; ukWersja=ver; ukSafe=saG; ukRing=ring; ukUnik=unik; ukComboWorki=comboWorki;
        var sa=new Rect(saG.x,h-saG.yMax,saG.width,saG.height);
        s=Mathf.Min(w,h);
        float k=BraxUstawienia.SkalaPrzyciskow,m=s*.045f,g=s*.018f*k,r=s*.062f*k;
        System.Array.Clear(widoczny,0,Ile);
        if(ring)
        {
            r=Mathf.Min(r,(sa.width-2*m)/14f,(sa.height*.48f-m)/6.5f);
            float step=r*2.22f;
            Vector2 left=new Vector2(sa.xMin+m+r,sa.yMin+m+r);
            Vector2 top=left+Vector2.up*step;
            Ustaw(Unik,top,r);
            Ustaw(Chwyt,top+Vector2.right*step,r);
            Ustaw(Garda,top+Vector2.right*step*2f,r);
            Ustaw(Lewo,left+Vector2.right*step*.34f,r);
            Ustaw(Prawo,left+Vector2.right*step*1.66f,r);
            Vector2 center=new Vector2(sa.xMax-m-r-step,left.y+step);
            Ustaw(P1,center+Vector2.left*step,r);
            Ustaw(P2,center+Vector2.up*step,r);
            Ustaw(K1,center+Vector2.down*step,r);
            Ustaw(K2,center+Vector2.right*step,r);
            Ustaw(Combo,center,r*1.04f);
            return;
        }
        // Free camp and the bag keep their former controls.
        var a=new Vector2(sa.xMax-m-r,sa.yMin+m+r);
        float rm=r*.78f;
        Ustaw(K2,a,r);
        Ustaw(K1,a+new Vector2(-(2f*r+g),0f),r);
        Ustaw(P1,a+new Vector2(0f,2f*r+g),r);
        Ustaw(Garda,srodek[K1]-new Vector2(r+g+rm,0f),rm);
        if(comboWorki)Ustaw(Combo,srodek[Garda]+new Vector2(0f,2f*rm+g),rm);
        if(unik)Ustaw(Unik,srodek[P1]+new Vector2(0f,r+g+rm),rm);
    }

    void Ustaw(int b, Vector2 c, float r) { srodek[b] = c; promien[b] = r; widoczny[b]=true; }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        // Rendering readiness is separate from Wczytuje: the director
        // must be able to run while the camera is still being prepared.
        if (Zaslona) { RysujZaslone(); return; }
        if(!BraxEkranStartowy.Czeka&&CzekaNaKadr){RysujZaslone();return;}
        if(gracz&&gracz.BlokadaObozu)return;
        if (!aktywne) return;
        GUI.depth = 1;
        for (int b = 0; b < Ile; b++)
        {
            if (!widoczny[b]) continue;
            bool wc = palec[b] >= 0 || Time.unscaledTime < blysk[b];
            bool cios = b <= Combo || b == Chwyt;
            var c = new Vector2(srodek[b].x, Screen.height - srodek[b].y);
            Color akcent = cios ? BraxGui.Trafienie : BraxGui.Akcent;
            bool reka = b == P1 || b == P2, noga = b == K1 || b == K2;
            float r = promien[b];
            if(ring)
            {
                bool ready=b==Combo && walka.EnergiaCombo>=(Trzymany(Garda)?50:100);
                var gold=new Color(.94f,.78f,.48f);
                BraxGui.Kolo(c,r,BraxIkony.Kolo,wc||ready?new Color(.04f,.46f,.18f,.94f):new Color(.018f,.074f,.053f,.92f));
                BraxGui.Kolo(c,r,BraxIkony.PierscienCienki,wc||ready?BraxGui.Akcent:gold);
                BraxGui.Kolo(c,r*.9f,BraxIkony.PierscienCienki,new Color(.38f,.9f,.46f,.42f));
                if(BraxObozPodpowiedzi.Widoczne)
                {
                    string label=b==Garda&&low?"NISKO":Napisy[b];
                    float size=label.Length>=5?.38f:label.Length==1?.88f:.70f;
                    BraxGui.Napis(new Rect(c.x-r,c.y-r,2f*r,2f*r),label,
                        BraxGui.Styl(Mathf.RoundToInt(r*size),true,TextAnchor.MiddleCenter),b==Combo&&!ready?BraxGui.Szary:BraxGui.Biel);
                }
                else if(b==Lewo||b==Prawo)
                {
                    var m=GUI.matrix;GUIUtility.RotateAroundPivot(b==Lewo?-90f:90f,c);
                    BraxGui.Kolo(c,.54f*r,BraxIkony.Skok,BraxGui.Biel);GUI.matrix=m;
                }
                else
                {
                    var icon=noga?BraxIkony.But:b==Garda?BraxIkony.Pierscien:b==Chwyt?BraxIkony.Dlon:
                        b==Unik?BraxIkony.Wroc:BraxIkony.Piesc;
                    BraxGui.Kolo(c+(b==Garda&&low?Vector2.up*.24f*r:Vector2.zero),r*.47f,icon,b==Combo&&!ready?BraxGui.Szary:BraxGui.Biel);
                    int count=b==Combo?3:b==P2||b==K2?2:reka||noga?1:0;
                    for(int j=0;j<count;j++)BraxGui.Kolo(c+new Vector2((j-(count-1)*.5f)*r*.26f,.59f*r),r*.084f,BraxIkony.Kolo,gold);
                }
                continue;
            }
            BraxGui.PrzyciskKolowy(c, r, null, wc, akcent, .95f);
            if (reka || noga)
            {
                BraxGui.Kolo(c + Vector2.up * (.24f*r), .46f*r, reka ? BraxIkony.Piesc : BraxIkony.But, wc ? akcent : BraxGui.Biel);
                int n=b==P1||b==K1?1:2;
                for(int j=0;j<n;j++)
                    BraxGui.Kolo(c+new Vector2((j-(n-1)*.5f)*.32f*r,.42f*r),.10f*r,BraxIkony.Kolo,BraxGui.Biel);
            }
            else
            {
                var znak=b==Chwyt?BraxIkony.Dlon:b==Garda?BraxIkony.Pierscien:
                    b==Unik?BraxIkony.Wroc:BraxIkony.Piesc;
                BraxGui.Kolo(c,.53f*r,znak,wc?akcent:BraxGui.Biel);
                if(b==Combo)BraxGui.Kolo(c,.74f*r,BraxIkony.PierscienCienki,BraxGui.Akcent);
            }
        }
    }
}

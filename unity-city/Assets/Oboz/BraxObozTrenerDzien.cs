using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using P=BraxLigaTabela.Proba;

// The director advances presentation only after the persistent, event-based
// plan allows it. Walking, eating and match results are owned by their adapters.
public sealed partial class BraxObozTrener
{
    enum Scena { Niegotowa, SenPoranny, Wstawanie, DoZbiorki, Odprawa, Swobodnie,
        DoBiegu, Bieg, DoStolu, PrzyStole, WstanieOdStolu, ZeStolowki, DoAreny,
        PokazWynikow, DoOgniska, Siadanie, Ognisko, WstanieOdOgniska, DoDomkow, Zasypianie,
        // Dzień 1: przyjazd autokaru (BraxObozPrzyjazd.cs), potem zwykła zbiórka.
        Przyjazd, Wysiadanie, Powitanie, DoDomkowZTorbami, WDomkuPoPrzyjezdzie }
    Scena scenaDnia;
    float czasSceny,ponowienieDnia,przypomnienieDnia;
    int aktywnyDzien=-1,aktywnyOboz=-1,seriaBiegu;
    bool arenaZebrana,ogniskoMowa;
    string bladDnia;
    BraxObozLiga LigaDnia=>walka.liga;
    BraxObozLozko[] lozkaDnia;
    BraxObozMiejsceOgniska[] ogniskoDnia;
    BraxObozMiejscePosilku[] stolDnia;
    BraxObozPosilek posilekDnia;
    BraxObozPlan.Posilek typPosilku;
    BraxObozWyscig torDnia;
    BraxObozMiejsceWalki arenaDnia;
    BraxObozPoraDnia poraDnia;
    BraxObozPuchar pucharDnia;
    BraxObozTablica tablicaDnia;
    bool pokazWerdyktow;
    float czasPlanszy,czasUjecia;
    int walkiPrzedWynikiem;
    float czasWynikuDnia;
    bool ostatniWynikDnia;
    int WalkiGracza=>BraxObozPlan.DzienTurniejowy?BraxObozPlan.Liga.rozegrane:BraxObozPlan.SparingiDzis;
    public bool OstatniWynikDnia=>ostatniWynikDnia&&walka&&walka.Aktywna&&walka.WynikNaEkranie;
    int bohaterUjecia=-2; // -2: grupa, -1: trener, 0–9: uczestnik
    Transform glowaTrenera,glowaReakcji;
    Quaternion przedReakcja;
    readonly BraxObozKadr kadrDnia=new BraxObozKadr();
    readonly Dictionary<BraxSeat,bool> rezerwacjeDnia=new Dictionary<BraxSeat,bool>();
    NavMeshPath sciezkaTrenera;
    Vector3[] zakretyTrenera=Array.Empty<Vector3>();
    Vector3 celTrenera;
    int zakretTrenera;
    float trasaTreneraPo,obchodPo,zaczepkaPo;
    int obchod;

    // The camera and audio are owned by this director only until assembly.
    const float SenDo=1.45f, KoniecPobudki=5.1f;
#if UNITY_EDITOR
    public bool PrzerwanyFilm=>wznowEtap||CzekaNaStart;
    public string UjecieFilmu
    {
        get
        {
            if(FilmPrzyjazdu)return "00_Przyjazd";
            if(FilmPoranka)return "01_Pobudka";
            if(FilmOdprawy)return "02_Odprawa";
            // Keep the recorder open from the walk to the lanes until the
            // director has checked every finish, including NPC-only heats.
            if(scenaDnia==Scena.DoBiegu||scenaDnia==Scena.Bieg)
                return "03_Start_"+(seriaBiegu+1);
            return FilmWieczoru?"04_Ognisko":null;
        }
    }
#endif
    public bool FilmOdprawy=>scenaDnia==Scena.Odprawa;
    public bool FilmDnia=>FilmPoranka||FilmOdprawy||FilmWieczoru||scenaDnia==Scena.DoBiegu||FilmPrzyjazdu;
    public bool FilmPoranka=>scenaDnia==Scena.SenPoranny || scenaDnia==Scena.Wstawanie || scenaDnia==Scena.DoZbiorki;
    public bool FilmWieczoru=>scenaDnia==Scena.DoOgniska||scenaDnia==Scena.Siadanie||
        scenaDnia==Scena.Ognisko||scenaDnia==Scena.WstanieOdOgniska||scenaDnia==Scena.DoDomkow||scenaDnia==Scena.Zasypianie;
    float zaciemnienie;
    bool switPoNocy,ujecieWnetrza;
    public bool PierwszyKadr=>scenaDnia!=Scena.Niegotowa||wznowEtap||switPoNocy;
    public bool CzekaNaStart=>czekaNaBieg&&scenaDnia==Scena.Swobodnie&&!BraxObozPlan.WszyscyPoBiegu;
    bool czekaNaBieg,wznowEtap,pozaDomkiem;
    float czasWejscia,czasBezKadru;
    AudioSource budzik;
    AudioClip sygnal;
    Light lampaDomku;
    BraxObozLocalLight oprawaDomku;
    LightRenderMode trybLampy;
    float zasiegLampy,mocLampy;
    bool wlaczonaLampa;
    void Budzik()
    {
        if(!budzik)
        {
            budzik=gameObject.AddComponent<AudioSource>();
            budzik.playOnAwake=false;budzik.spatialBlend=0f;budzik.loop=false;
            const int hz=24000;
            var pcm=new float[hz*3/2];
            for(int n=0;n<pcm.Length;n++)
            {
                float t=n/(float)hz;
                float lokalny=t% .75f;
                if(lokalny>=.54f)continue;
                float x=lokalny%.18f;
                if(x>=.135f)continue;
                float obwiednia=Mathf.Clamp01(x/.006f)*Mathf.Clamp01((.135f-x)/.03f);
                float kat=x*(2f*Mathf.PI*880f);
                pcm[n]=obwiednia*(.36f*Mathf.Sin(kat)+.10f*Mathf.Sin(2f*kat));
            }
            sygnal=AudioClip.Create("Obóz · pobudka",pcm.Length,1,hz,false);
            sygnal.SetData(pcm,0);budzik.clip=sygnal;
        }
        budzik.volume=Mathf.Clamp01(BraxUstawienia.Efekty);
        budzik.Play();
    }
    void OnDestroy()
    {
        if(sygnal)Destroy(sygnal);
        if(budzik)Destroy(budzik);
    }
    static float CzasPobudki(int i,float t)=>Mathf.Max(0f,t-.35f*(i%2)-.06f*(i/2));
    bool WstawanieGrupy(float t,float dt)
    {
        for(int i=0;i<lozkaDnia.Length;i++)
        {
            float u=CzasPobudki(i,t);
            // Head and shoulders lead, pause on the edge, then push up over planted feet.
            float poza=1f-.45f*Mathf.SmoothStep(0f,1f,u/2.1f)
                         -.55f*Mathf.SmoothStep(0f,1f,(u-2.76f)/1.68f);
            var ruch=LigaDnia.RuchSceny(i);
            if(ruch==null||!ruch.PozaOdpoczynku(lozkaDnia[i].miejsce,poza,dt))
                return BladDnia("Brak pozy pobudki · "+BraxLigaTabela.Imiona[i]);
        }
        return true;
    }
    void OswietlDomek()
    {
        var b=lozkaDnia[BraxObozPlan.Liga.zawodnik];
        var domek=b.przejscie.parent;
        // Ponowne wejście nie może zapisać wzmocnionej lampy jako ustawienia wyjściowego.
        PrzywrocLampe();
        if(!domek)return;
        foreach(var punkt in domek.GetComponentsInChildren<BraxObozLocalLight>(true))
        {
            if(!punkt.source||punkt.source.type!=LightType.Point)continue;
            oprawaDomku=punkt;punkt.sterowanieFilmu=true;
            lampaDomku=punkt.source;trybLampy=lampaDomku.renderMode;
            zasiegLampy=lampaDomku.range;mocLampy=lampaDomku.intensity;wlaczonaLampa=lampaDomku.enabled;
            lampaDomku.renderMode=LightRenderMode.ForcePixel;lampaDomku.enabled=true;
            lampaDomku.range=Mathf.Max(zasiegLampy,8.2f*K);
            lampaDomku.intensity=Mathf.Max(mocLampy,1.65f);
            return;
        }
        Debug.LogWarning("OBOZ_POBUDKA brak światła w domku "+(b.domek+1));
    }
    void PrzywrocLampe()
    {
        if(oprawaDomku)oprawaDomku.sterowanieFilmu=false;
        oprawaDomku=null;
        if(!lampaDomku)return;
        lampaDomku.renderMode=trybLampy;lampaDomku.range=zasiegLampy;
        lampaDomku.intensity=mocLampy;lampaDomku.enabled=wlaczonaLampa;lampaDomku=null;
    }
    int stronaWnetrza,stronaGanku;
    bool widokZGanku,widokZPrzejscia,kadrZastepczy,brakWidokuDomku;
    static bool KadrPobudki(Camera kamera,Vector3 oko,Vector3 cel,Vector3 prawo,ref int strona,bool wymagajOsi=true)
    {
        // Centralna oś przejścia, potem dwa miejsca z boku na tej samej wysokości.
        // Belki więźby są dekoracyjne. Nie da się ich wykryć samym rzutem fizycznym.
        const int maska=~(1<<8);
        float tanV=Mathf.Tan(kamera.fieldOfView*.5f*Mathf.Deg2Rad);
        float promien=BraxObozKadrGeometria.NearPlaneRadius(Mathf.Max(.30f,kamera.nearClipPlane),
            tanV,kamera.aspect,.18f*K);
        for(int proba=0;proba<3;proba++)
        {
            // Keep the last unobstructed lens slot. A door opening behind
            // the actor must not yank the camera back onto the centre line.
            int i=(strona+proba)%3;
            float bok=i==0 ? 0f : i==1 ? .54f : -.54f;
            var punkt=oko+prawo*(bok*K);
            if(Physics.CheckSphere(punkt,promien,maska,QueryTriggerInteraction.Ignore))continue;
            var kierunek=cel-punkt;
            float odcinek=kierunek.magnitude-.18f*K;
            if(odcinek<=0f)continue;
            // Krawędź posłania może przesłonić sam środek kadru, ale nie twarz.
            if(wymagajOsi&&Physics.Raycast(punkt,kierunek.normalized,odcinek,maska,QueryTriggerInteraction.Ignore)&&
                Physics.Linecast(punkt,cel+Vector3.up*.28f*K,maska,QueryTriggerInteraction.Ignore))continue;
            strona=i;
            kamera.transform.SetPositionAndRotation(punkt,Quaternion.LookRotation(kierunek,Vector3.up));
            return true;
        }
        return false;
    }
    bool KadrWnetrza(Camera kamera,Vector3 pozycja,Vector3 cel,Vector3 prawo,Vector3 przejscie)
    {
        // Dach i wiązary nie mają pełnych kolizji. Wewnątrz domku nie wolno
        // przechodzić do kamery obiegowej, która szuka wolnego miejsca ponad dachem.
        if(!kadrZastepczy&&KadrPobudki(kamera,pozycja,cel,prawo,ref stronaWnetrza))return true;
        kadrZastepczy=true;
        // Drugie ustawienie w tej samej osi. Przy cięciu w stronę drzwi
        // zostajemy za aktorem, a nie w drzwiach, do których idzie.
        var rezerwa=Vector3.Lerp(pozycja,przejscie,.38f);
        rezerwa.y=przejscie.y+1.64f*K;
        if(KadrPobudki(kamera,rezerwa,cel,prawo,ref stronaWnetrza))return true;
        // Nawet gdy wszystkie promienie trafiają w kolizję, zachowaj wolny
        // obiektyw w przejściu i zgłoś brak potwierdzonej widoczności.
        if(!brakWidokuDomku)
        {
            brakWidokuDomku=true;
            Debug.LogWarning("OBOZ_KADR_DOMKU zasłonięta oś ujęcia "+scenaDnia+" cel="+cel);
        }
        // W tej kolejności szukamy miejsca na całą bliską płaszczyznę.
        // Jeśli i przejście jest zajęte, pozostań przy ostatnim bezpiecznym ujęciu.
        var oko=przejscie+Vector3.up*(1.47f*K);
        if(!KadrPobudki(kamera,pozycja,cel,prawo,ref stronaWnetrza,false)&&
           !KadrPobudki(kamera,rezerwa,cel,prawo,ref stronaWnetrza,false))
            KadrPobudki(kamera,oko,cel,prawo,ref stronaWnetrza,false);
        return true;
    }
    bool UjecieDomku()
    {
        if(!FilmPoranka||pozaDomkiem||!gracz.view)return false;
        int indeks=BraxObozPlan.Liga.zawodnik;
        var b=lozkaDnia[indeks];
        var srodek=(b.miejsce.transform.position+lozkaDnia[indeks^1].miejsce.transform.position)*.5f;
        var os=Vector3.ProjectOnPlane(b.prog.position-srodek,Vector3.up).normalized;
        var podloga=b.przejscie.position;
        var prawo=Vector3.Cross(Vector3.up,os);
        var kamera=gracz.view;
        gracz.UstawWidocznoscGracza(false);
        // Fixed interior dolly below the chord (lower edge at 2.55 m). Match the walking
        // direction with a cut to the exterior on the player's threshold.
        float t=scenaDnia==Scena.SenPoranny?0f:scenaDnia==Scena.Wstawanie?CzasPobudki(indeks,czasSceny):KoniecPobudki;
        float siad=Mathf.SmoothStep(0f,1f,t/1.55f);
        float szeroko=Mathf.SmoothStep(0f,1f,(t-2.76f)/1.65f);
        var lit=b.miejsce.transform.position;
        var pozycja=srodek+os*Mathf.Lerp(2.35f,4.10f,szeroko)*K;
        pozycja.y=podloga.y+Mathf.Lerp(1.47f,1.28f,siad)*K;
        var cel=Vector3.Lerp(lit,srodek,Mathf.Lerp(.17f,1f,szeroko));
        cel.y=Mathf.Lerp(lit.y+(.17f+siad*.36f)*K,podloga.y+1f*K,szeroko);
        if(scenaDnia==Scena.DoZbiorki)
        {
            var aktor=LigaDnia.Aktor(indeks);
            float odProgu=Vector3.Dot(b.prog.position-aktor.position,os)/K;
            // The authored porch ends 2.17 m beyond the threshold. At that
            // waypoint the path may turn sideways instead of crossing 2.35 m.
            if(LigaDnia.OdcinekDnia(indeks)>=3||odProgu<=-2.35f)
            {pozaDomkiem=true;kadrDnia.Reset();return false;}
            if(odProgu<.24f||widokZGanku)
            {
                var front=b.prog.position+os*4.4f*K+prawo*.24f*K+Vector3.up*1.45f*K;
                var focus=aktor.position+Vector3.up*.97f*K;
                if(KadrPobudki(kamera,front,focus,prawo,ref stronaGanku))
                {widokZGanku=true;return true;}
                if(widokZGanku){pozaDomkiem=true;kadrDnia.Reset();return false;}
            }
            // Reverse shot from the clear aisle, below the light and trusses.
            if(!widokZPrzejscia&&odProgu<4.15f){widokZPrzejscia=true;stronaWnetrza=0;kadrZastepczy=false;}
            if(widokZPrzejscia)
            {
                pozycja=srodek-os*.85f*K+prawo*.24f*K;
                pozycja.y=podloga.y+1.52f*K;
                cel=Vector3.Lerp(aktor.position,b.prog.position,.32f)+Vector3.up*.94f*K;
            }
        }
        var przejscie=widokZPrzejscia?srodek-os*1.25f*K:podloga;
        przejscie.y=podloga.y;
        return KadrWnetrza(kamera,pozycja,cel,prawo,przejscie);
    }
    readonly BraxObozPostoj[] postojPoranny=new BraxObozPostoj[BraxLigaTabela.Limit];
    bool odzyskajSterowanie;
    bool BrakRuchuDoZbiorki()
    {
        odzyskajSterowanie=false;
        float dt=Time.timeScale>0f && Application.isFocused ? Time.unscaledDeltaTime : 0f;
        for(int i=0;i<BraxObozPlan.Liga.N;i++)
        {
            int etap=LigaDnia.OdcinekDnia(i);
            bool czeka=LigaDnia.CzekaWDomku(i);
            var aktor=LigaDnia.Aktor(i);
            if(!aktor){Debug.LogWarning("OBOZ_POSTOJ brak aktora "+i);return true;}
            var p=aktor.position;
            postojPoranny[i].Sprawdz(etap,p.x/K,p.z/K,dt,
                !czeka && czasSceny>=i*.28f && etap>=0 && etap<4);
            odzyskajSterowanie |= postojPoranny[i].MoznaPrzerwac;
            if(!postojPoranny[i].Stoi)continue;
            Debug.LogWarning($"OBOZ_POSTOJ brak ruchu zawodnik={BraxLigaTabela.Imiona[i]} odcinek={etap} miejsce={p:F3}");
            return true;
        }
        return false;
    }

    void Etap(Scena s)
    {
        scenaDnia=s;czasSceny=0f;kadrDnia.Reset();
        odzyskajSterowanie=false;
        if(s==Scena.DoZbiorki)Array.Clear(postojPoranny,0,postojPoranny.Length);
        if(s!=Scena.Niegotowa)czasWejscia=0f;
        zadaniePilnowane=-1;sprawdzZadaniePo=0f;ponaglenieZaPostoj=false;
        if(s!=Scena.Swobodnie){upominany=-1;ciosTreneraOd=-1f;}
    }
    // Front two tables, 4 + 6 diners. Seat partners directly opposite
    // each other, outer ends first. Keep the kitchen aisle free. Validate
    // actual markers, never assume enumeration order after a reimport.
    static readonly int[] MiejscaPrzyStolach={3,0,11,8,10,7,5,2,9,6};
    static bool RozsadzPary(List<BraxObozMiejscePosilku> miejsca,BraxObozMiejscePosilku[] wynik)
    {
        var wolne=new List<BraxObozMiejscePosilku>();
        foreach(var m in miejsca)
            if(m&&m.miejsce&&m.wyjscie&&m.podanie&&m.korytarz&&m.prog&&m.wewnatrz&&m.podejscie&&m.drzwi&&m.zastawa)
                wolne.Add(m);
        int zajete=0;
        // A complete facing pair outside the preferred row is preferable
        // to one guest seated alone if a marker is unavailable.
        bool DodajPare(BraxObozMiejscePosilku a,BraxObozMiejscePosilku b)
        {
            if(!a||!b||a==b||a.numer==b.numer)return false;
            var t=a.miejsce.transform;var u=b.miejsce.transform;
            if(Vector3.Dot(t.forward,u.forward)>-.99f||
                Vector3.Distance(t.position+t.forward*(1.86f*K),u.position)>.05f*K)return false;
            wynik[zajete++]=a;wynik[zajete++]=b;
            wolne.Remove(a);wolne.Remove(b);return true;
        }
        for(int i=0;i+1<MiejscaPrzyStolach.Length&&zajete+1<wynik.Length;i+=2)
        {
            var a=wolne.Find(m=>m.numer==MiejscaPrzyStolach[i]);
            var b=wolne.Find(m=>m.numer==MiejscaPrzyStolach[i+1]);
            DodajPare(a,b);
        }
        while(zajete+1<wynik.Length&&wolne.Count>=2)
        {
            var a=wolne[0];
            int j=1;
            while(j<wolne.Count&&!DodajPare(a,wolne[j]))j++;
            wolne.Remove(a);
        }
        return zajete==wynik.Length;
    }

    bool PrzygotujDzien()
    {
        if(lozkaDnia!=null)return true;
        int n=BraxObozPlan.Liga.N;
        var beds=new BraxObozLozko[n];var fire=new BraxObozMiejsceOgniska[n];
        foreach(var b in LigaDnia.GetComponentsInChildren<BraxObozLozko>(true))
        {
            int i=b.domek*2+b.numer;
            if(b.numer<0||b.numer>1||i<0||i>=n||beds[i]||!b.miejsce||!b.wyjscie||!b.przejscie||!b.prog||!b.drzwi||!b.drzwiSterownik)
                return BladDnia("Niepełne albo powtórzone przypisanie łóżka w domku "+(b.domek+1));
            beds[i]=b;
        }
        foreach(var f in LigaDnia.GetComponentsInChildren<BraxObozMiejsceOgniska>(true))
        {
            if(f.numer<0||f.numer>=n||fire[f.numer]||!f.miejsce||!f.wyjscie)return BladDnia("Niepełne miejsce przy ognisku");
            fire[f.numer]=f;
        }
        for(int i=0;i<n;i++)if(!beds[i]||!fire[i])return BladDnia("Brakuje łóżka lub miejsca ogniska dla "+BraxLigaTabela.Imiona[i]);
        var seats=new List<BraxObozMiejscePosilku>(LigaDnia.GetComponentsInChildren<BraxObozMiejscePosilku>(true));
        seats.Sort((a,b)=>a.numer.CompareTo(b.numer));
        if(seats.Count<n)return BladDnia("Stołówka wymaga dziesięciu miejsc posiłku");
        var mealSeats=new BraxObozMiejscePosilku[n];
        if(!RozsadzPary(seats,mealSeats))
            return BladDnia("Stołówka wymaga pięciu par miejsc naprzeciwko siebie");
        posilekDnia=LigaDnia.GetComponentInChildren<BraxObozPosilek>(true);
        tablicaDnia=LigaDnia.GetComponentInChildren<BraxObozTablica>(true);
        foreach(var kosc in klipy.GetComponentsInChildren<Transform>(true))
            if(kosc.name=="mixamorigHead"){glowaTrenera=kosc;break;}
        foreach(var t in LigaDnia.GetComponentsInChildren<BraxObozWyscig>(true))if(!t.sprint){torDnia=t;break;}
        foreach(var m in LigaDnia.GetComponentsInChildren<BraxObozMiejsceWalki>(true))if(m.turniejowa){arenaDnia=m;break;}
        if(!posilekDnia||!torDnia||!arenaDnia)return BladDnia("Brakuje stołówki, toru lub głównej areny");
        if(klipy["Walk"]==null)return BladDnia("Brakuje źródłowej animacji chodu trenera");
        lozkaDnia=beds;ogniskoDnia=fire;stolDnia=mealSeats;
        pucharDnia=LigaDnia.GetComponentInChildren<BraxObozPuchar>(true);
        poraDnia=GetComponent<BraxObozPoraDnia>();
        if(!poraDnia)poraDnia=gameObject.AddComponent<BraxObozPoraDnia>();
        poraDnia.Przygotuj(gracz);rozmowy.Przygotuj(transform,LigaDnia,gracz);
        OznaczPuchar();bladDnia=null;return true;
    }
    bool BladDnia(string tekst)
    {
        if(bladDnia!=tekst){bladDnia=tekst;Debug.LogError("OBÓZ · scenariusz dnia: "+tekst,this);BraxSport.Pokaz(tekst,6f);}
        return false;
    }
    void Rezerwuj(BraxSeat seat)
    {if(seat&&!rezerwacjeDnia.ContainsKey(seat)){rezerwacjeDnia.Add(seat,seat.enabled);seat.enabled=false;}}
    void OddajMiejscaDnia()
    {foreach(var p in rezerwacjeDnia)if(p.Key)p.Key.enabled=p.Value;rezerwacjeDnia.Clear();}
    void ZwolnijDzien()
    {
        CofnijReakcje();
        ZwolnijPrzyjazd();
        if(budzik)budzik.Stop();
        PrzywrocLampe();
        ostatniWynikDnia=false;czasWynikuDnia=0f;
        scenaDnia=Scena.Niegotowa;
        if(tablicaDnia&&tablicaDnia.PokazDnia)tablicaDnia.ZakonczPokazDnia();
        if(posilekDnia)posilekDnia.ZakonczPosilekDnia();
        if(walka&&walka.liga){LigaDnia.ZatrzymajWalkiDnia();LigaDnia.OddajSceneDnia();}
        OddajMiejscaDnia();
    }
    bool NowyDzien()
    {
        ZwolnijDzien();LigaDnia.ZatrzymajZajecia();
        rozmowy.Przerwij();PrzerwijStareGlosy();
        CofnijDoPrzyjazdu();
        aktywnyDzien=BraxObozPlan.Dzien;aktywnyOboz=BraxObozPlan.Oboz;
        dzienZbiorki=aktywnyDzien;obozZbiorki=aktywnyOboz;
        odprawaLigi=tarczeLigi=pochwaloneZadania=zamknietyDzien=false;
        arenaZebrana=ogniskoMowa=trenerPrzeszedlLuk=false;seriaBiegu=0;
        planLigi=BraxObozPlan.PoranekZakonczony;
        czasBezKadru=0f;pozaDomkiem=ujecieMarszu=widokZGanku=widokZPrzejscia=false;wznowEtap=false;
        stronaWnetrza=stronaGanku=0;kadrZastepczy=brakWidokuDomku=false;
        czekaNaBieg=planLigi&&!BraxObozPlan.WszyscyPoBiegu;
        sedzia=wrocDoDomu=false;trafienia=kopniecia=ciosy=dobreCiosy=0;
        ostatniRuch=ostatnieWolanie=Time.time;zakretyTrenera=Array.Empty<Vector3>();
        if(!BraxObozPlan.PoranekZakonczony)
        {
            // Dzień 1 obozu zaczyna przyjazd autokaru; dni 2–7 pobudka o 5:00 (właściciel 18.12).
            if(PrzyjazdPotrzebny&&RozpocznijPrzyjazd()){KameraDnia();return true;}
            // Po przyjeździe (także po wczytaniu albo cięciu filmu) dzień 1 idzie od zbiórki — bez budzika o 5:00.
            if(BraxObozPlan.Dzien==1&&Przyjechali&&WznowPoPrzyjezdzie()){KameraDnia();return true;}
            if(!LigaDnia.PrzejmijSceneDnia())return false;
            foreach(var b in lozkaDnia)Rezerwuj(b.miejsce);
            LigaDnia.Spij(lozkaDnia,1f,0f,true);poraDnia.Ustaw(5f,0f);Etap(Scena.SenPoranny);
            OswietlDomek();KameraDnia();Budzik();
            zaciemnienie=switPoNocy?1f:0f;switPoNocy=false;
        }
        else
        {
            LigaDnia.PrzygotujObsadePoWczytaniu(transform);
            poraDnia.Ustaw(BraxObozPlan.OgniskoZakonczone?22f:BraxObozPlan.OgniskoCzeka?21f:
                BraxObozPlan.TablicaPrzyjeta?19f:BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Obiad)?14f:
                BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Sniadanie)?8f:6f,0f);
            Etap(Scena.Swobodnie);
        }
        return true;
    }
    void ProwadzDzien(float dt)
    {
        if(wznowEtap)return;
        if(!PrzygotujDzien()){OdliczStart(dt);return;}
        if(aktywnyDzien!=BraxObozPlan.Dzien||aktywnyOboz!=BraxObozPlan.Oboz||scenaDnia==Scena.Niegotowa)
        {
            if(!NowyDzien()){Etap(Scena.Niegotowa);OdliczStart(dt);}
            else czasWejscia=0f;
            return;
        }
        OtwierajDrzwiDlaGrupy();czasSceny+=dt;if(!FilmPoranka&&!FilmPrzyjazdu)Kwestie();
        CofnijReakcje();
        if(grany!="Idle"&&grany!="Walk"&&Time.time>=klipDo)Graj("Idle",true);
        if(KrokPrzyjazdu(dt)){if(LigaDnia.ScenaDnia&&FilmPrzyjazdu)KameraDnia();return;}
        switch(scenaDnia)
        {
            case Scena.SenPoranny:
                zaciemnienie=Mathf.MoveTowards(zaciemnienie,0f,dt/.68f);
                LigaDnia.Spij(lozkaDnia,1f,dt);
                if(czasSceny>=SenDo)Etap(Scena.Wstawanie);
                break;
            case Scena.Wstawanie:
                if(!WstawanieGrupy(czasSceny,dt)){OddajPoBledzie();return;}
                if(czasSceny>=KoniecPobudki)
                {
                    if(DrogaZDomkow())Etap(Scena.DoZbiorki);
                    else if(czasSceny>KoniecPobudki+3f)OddajPoBledzie();
                }
                break;
            case Scena.DoZbiorki:
                if(LigaDnia.KrokDojscia(dt))
                {
                    OddajMiejscaDnia();Zbiorka();
                    if(!odprawaLigi){OddajPoBledzie();return;}
                    PrzywrocLampe();Etap(Scena.Odprawa);
                    Debug.Log("OBOZ_ZBIORKA dotarlo=10 odprawa");
                }
                else if(BrakRuchuDoZbiorki()){OddajPoBledzie();return;}
                break;
            case Scena.Odprawa:
                LigaDnia.SpoczynekGrupy(dt);
                if(rozmowy.Trwa)GestRozmowy(dt);
                else
                {
                    if(!rozmowy.OdprawaZakonczona){OddajPoBledzie();return;}
                    OdprawaLigi(dt);BraxObozPlan.ZakonczPoranek();
                    czekaNaBieg=false;
                    // No single frame of exploration, camera reset or HUD between shots.
                    if(!BraxObozPlan.WszyscyPoBiegu)
                    {
                        // Dzień 1 zaczyna się przyjazdem ok. 8:00 — bez cofania zegara na 5:30 (niebo nie ciemnieje po odprawie).
                        poraDnia.Ustaw(BraxObozPlan.Dzien==1&&Przyjechali?Mathf.Max(poraDnia.Godzina,9f):5.5f);
                        seriaBiegu=BraxObozPlan.PierwszaNiepelnaSeria();
                        if(ParkingBiegu()){Etap(Scena.DoBiegu);break;}
                        czekaNaBieg=true;
                    }
                    LigaDnia.OddajSceneDnia();Etap(Scena.Swobodnie);
                }
                break;
            case Scena.Swobodnie:
                SwobodnyDzien(dt);
                break;
            case Scena.DoBiegu:
                if(LigaDnia.KrokDojscia(dt))
                {
                    LigaDnia.OddajSceneDnia();
                    Etap(Scena.Bieg);
                    if(!torDnia.RozpocznijSerieDnia(seriaBiegu)||!BraxObozWyscig.Trwa)
                    {czekaNaBieg=true;Etap(Scena.Swobodnie);}
                }
                break;
            case Scena.Bieg:
                if(BraxObozWyscig.Trwa)break;
                // Cancelled or incomplete heats require an explicit retry.
                foreach(var b in BraxObozPlan.SeriaBiegu(seriaBiegu))
                    if(!BraxObozPlan.Liga.UkonczylProbe(b.uczestnik,P.Petla,BraxObozPlan.Dzien))czekaNaBieg=true;
                Etap(Scena.Swobodnie);
                break;
            case Scena.DoStolu:
                if(LigaDnia.KrokDojscia(dt)&&Time.time>=ponowienieDnia)
                {
                    ponowienieDnia=Time.time+3f;
                    if(posilekDnia.RozpocznijPosilekDnia(LigaDnia,typPosilku,stolDnia))Etap(Scena.PrzyStole);
                    else if(!string.IsNullOrEmpty(posilekDnia.BladPosilkuDnia))
                    {BladDnia(posilekDnia.BladPosilkuDnia);OddajPoBledzie();return;}
                }
                break;
            case Scena.PrzyStole:
                // The meal owns native pose, hands and camera, including clearing.
                if(!string.IsNullOrEmpty(posilekDnia.BladPosilkuDnia))
                {BladDnia(posilekDnia.BladPosilkuDnia);OddajPoBledzie();return;}
                if(posilekDnia.PosilekDniaSkonczony)
                {posilekDnia.ZakonczPosilekDnia();Etap(Scena.WstanieOdStolu);}
                break;
            case Scena.WstanieOdStolu:
                for(int i=0;i<stolDnia.Length;i++)LigaDnia.RuchSceny(i)?.PozaOdpoczynku(stolDnia[i].miejsce,1f-Mathf.SmoothStep(0f,1f,czasSceny/1.5f),dt);
                if(czasSceny>=1.5f&&WyjscieZeStolowki()){OddajMiejscaDnia();Etap(Scena.ZeStolowki);}
                break;
            case Scena.ZeStolowki:
                if(LigaDnia.KrokDojscia(dt,odKonca:true))
                {
                    // Retain scene and camera ownership from dinner to bed.
                    if(typPosilku==BraxObozPlan.Posilek.Kolacja&&BraxObozPlan.OgniskoCzeka)
                    {if(!PodejdzDoOgniska())OddajPoBledzie();break;}
                    LigaDnia.OddajSceneDnia();
                    // Lunch draws the entire tournament away from the arena.
                    if(typPosilku==BraxObozPlan.Posilek.Obiad)arenaZebrana=false;
                    Etap(Scena.Swobodnie);
                }
                break;
            case Scena.DoAreny:
                if(LigaDnia.KrokDojscia(dt)){LigaDnia.OddajSceneDnia();arenaZebrana=true;Etap(Scena.Swobodnie);}
                break;
            case Scena.PokazWynikow:
                PokazWynikow(dt);
                break;
            case Scena.DoOgniska:
                bool grupa=LigaDnia.KrokDojscia(dt);
                bool trener=IdzTreneraDoOgniska(dt);
                if(grupa&&trener){Graj("Idle",true);Etap(Scena.Siadanie);}
                break;
            case Scena.Siadanie:
                LigaDnia.SiedzPrzyOgnisku(ogniskoDnia,Mathf.SmoothStep(0f,1f,czasSceny/1.5f),dt);
                Obroc(ogniskoDnia[0].ogien,dt);
                if(czasSceny>=1.5f&&!rozmowy.Trwa&&WszyscySiedzaPrzyOgnisku())
                {
                    rozmowy.PrzyOgnisku();
                    if(!rozmowy.PodsumowanieDniaTrwa)break;
                    ogniskoMowa=true;bohaterUjecia=-1;czasUjecia=0f;Etap(Scena.Ognisko);
                }
                break;
            case Scena.Ognisko:
                LigaDnia.SiedzPrzyOgnisku(ogniskoDnia,1f,dt);GestRozmowy(dt);
                ReakcjePrzyOgnisku(dt);
                if(ogniskoMowa&&!rozmowy.Trwa&&!rozmowy.PodsumowanieDniaTrwa)
                {
                    // An interrupted queue is empty too. Wait for the actual
                    // end of this day's speech before unlocking the cabins.
                    if(rozmowy.PodsumowanyDzien!=aktywnyDzien||!WszyscySiedzaPrzyOgnisku())
                    {ogniskoMowa=false;OddajPoBledzie();return;}
                    if(!BraxObozPlan.ZakonczOgnisko()){OddajPoBledzie();return;}
                    Etap(Scena.WstanieOdOgniska);
                }
                break;
            case Scena.WstanieOdOgniska:
                for(int i=0;i<ogniskoDnia.Length;i++)
                {
                    float od=.10f*(i/2)+.18f*(i%2);
                    float siad=1f-Mathf.SmoothStep(0f,1f,(czasSceny-od)/1.5f);
                    if(LigaDnia.RuchSceny(i)?.PozaOdpoczynku(ogniskoDnia[i].miejsce,siad,dt)!=true)
                    {OddajPoBledzie();return;}
                }
                if(czasSceny>=2.12f&&DrogaDoDomkow()){OddajMiejscaDnia();foreach(var b in lozkaDnia)Rezerwuj(b.miejsce);Etap(Scena.DoDomkow);}
                break;
            case Scena.DoDomkow:
                bool wDomkach=LigaDnia.KrokDojscia(dt);IdzTrenerDo(domTrenera,dt);
                if(wDomkach){poraDnia.Ustaw(22f);Etap(Scena.Zasypianie);}
                break;
            case Scena.Zasypianie:
                // Do not let the light change, the alarm start or the journal
                // advance on the timer alone. Check all ten actual pelvis poses.
                bool wDomu=IdzTrenerDo(domTrenera,dt);
                // The morning row is relative to the coach's forward axis.
                // Restore the initial heading after approaching from the fire.
                if(wDomu)
                {
                    transform.rotation=Quaternion.RotateTowards(transform.rotation,domObrot,240f*dt);
                    wDomu=Quaternion.Angle(transform.rotation,domObrot)<.01f;
                }
                bool leza=UlozDoSnu(dt);
                if(!leza||!wDomu||czasSceny<3.25f){zaciemnienie=0f;break;}
                zaciemnienie=Mathf.MoveTowards(zaciemnienie,1f,dt/.86f);
                if(zaciemnienie<1f)break;
                int przed=BraxObozPlan.Dzien;int oboz=BraxObozPlan.Oboz;
                string wynik=BraxObozPlan.Sen();
                if(BraxObozPlan.Dzien==przed&&BraxObozPlan.Oboz==oboz)
                {BladDnia(wynik);OddajPoBledzie();return;}
                BraxStatystyki.Sen();
                Debug.Log("OBOZ_NOC łóżka=10 energia="+BraxStatystyki.Energia+" "+wynik);
                switPoNocy=true;Etap(Scena.Niegotowa);return;
        }
        if(LigaDnia.ScenaDnia)
        {
            float limit=scenaDnia==Scena.DoOgniska?Mathf.Max(LimitPrzejscia,limitDoOgniska):LimitPrzejscia;
            if(LigaDnia.ZastojDnia || (CzyPrzejscie()&&czasSceny>limit)
                || (scenaDnia==Scena.Zasypianie&&czasSceny>90f)
                || (scenaDnia==Scena.Odprawa&&czasSceny>90f)
                || (scenaDnia==Scena.Ognisko&&czasSceny>180f)
                || (scenaDnia==Scena.PrzyStole&&czasSceny>480f)
                || (scenaDnia==Scena.Siadanie&&czasSceny>40f&&!rozmowy.Trwa)
                || (scenaDnia==Scena.WstanieOdStolu&&czasSceny>10f)
                || (scenaDnia==Scena.WstanieOdOgniska&&czasSceny>10f))
            {OddajPoBledzie();return;}
            if(LigaDnia.DojscieZablokowane&&czasSceny>4f&&Time.time>przypomnienieDnia)
            {przypomnienieDnia=Time.time+12f;BraxSport.Pokaz("GRUPA SZUKA PRZEJŚCIA · "+LigaDnia.OsobNaMiejscu+"/10",2f);}
            if(FilmPoranka&&pozaDomkiem&&lampaDomku)
            {
                var prog=lozkaDnia[BraxObozPlan.Liga.zawodnik].prog;
                float daleko=Vector3.Distance(prog.position,gracz.transform.position)/K;
                lampaDomku.intensity=Mathf.Lerp(mocLampy,Mathf.Max(mocLampy,1.65f),1f-Mathf.InverseLerp(2f,6f,daleko));
                if(daleko>=6f)PrzywrocLampe();
            }
        }
        if(LigaDnia.ScenaDnia&&scenaDnia!=Scena.PrzyStole&&scenaDnia!=Scena.PokazWynikow)KameraDnia();
    }
    // The event is raised after the journal accepts or rejects the result.
    // A friendly rematch or a rejected score must never trigger an exit.
    void ZapamietajWynikDnia(BraxObozWalka.Rodzaj rodzaj)
    {
        int teraz=WalkiGracza;
        bool turniej=BraxObozPlan.DzienTurniejowy;
        int limit=turniej?BraxObozPlan.Liga.LimitDnia(BraxObozPlan.Dzien):BraxObozPlan.WymaganeSparingi;
        ostatniWynikDnia=teraz==walkiPrzedWynikiem+1&&teraz==limit&&
            rodzaj==(turniej?BraxObozWalka.Rodzaj.Turniej:BraxObozWalka.Rodzaj.Sparing);
        walkiPrzedWynikiem=teraz;czasWynikuDnia=0f;
    }
    int zadaniePilnowane=-1,obserwowany=-1;
    float obserwujDo,sprawdzZadaniePo;
    Vector3 pozycjaPodczasZadania;
    bool ponaglenieZaPostoj;
    void PrzerwijPostoj()
    {
        ostatniRuch=Time.time;pozycjaPodczasZadania=gracz.transform.position;
        if(ponaglenieZaPostoj&&upominany>=0)
        {
            upominany=-1;ciosTreneraOd=-1f;
            if(grany=="Walk"||grany=="PunchDemo")Graj("Idle",true);
        }
        ponaglenieZaPostoj=false;
    }
    void ObserwujCwiczacych(float dt)
    {
        if(Time.time<mowaDo)return;
        if(Time.time>=obserwujDo)
        {
            obserwujDo=Time.time+4.5f;
            for(int n=0;n<BraxObozPlan.Liga.N;n++)
            {
                obserwowany=(obserwowany+1)%BraxObozPlan.Liga.N;
                if(LigaDnia.CwiczyNaStanowisku(obserwowany))break;
            }
        }
        if(LigaDnia.CwiczyNaStanowisku(obserwowany))
        {
            var aktor=LigaDnia.Aktor(obserwowany);
            if(aktor)Obroc(aktor.position,dt);
        }
    }
    void SwobodnyDzien(float dt)
    {
        if(BraxObozWalka.Trwa)
        {
            if(OstatniWynikDnia)
            {
                czasWynikuDnia+=dt;
                if(czasWynikuDnia>=5f){ostatniWynikDnia=false;walka.Zakoncz();return;}
            }
            ObchodTrenera(dt);return;
        }
        bool wyniki=BraxObozPlan.TablicaCzeka||BraxObozPlan.WerdyktyCzekaja&&BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Sniadanie);
        if(wyniki&&BraxObozTablica.Otwarta&&tablicaDnia)tablicaDnia.Zamknij();
        if(BraxMinigra.Trwa||BraxObozCwiczenie.Trwa||BraxObozWahadlo.Trwa||BraxObozBieznia.Trwa||
            BraxObozWyscig.Trwa||BraxObozInstrukcja.Trwa||BraxObozTablica.Otwarta||BraxObozPuchar.Otwarty||gracz.seat)
        {PrzerwijPostoj();sprawdzZadaniePo=0f;return;}
        // The ordinary route timeout starts only after the whole group is
        // acquired. Bound failed acquisitions too, without retrying every frame.
        if(czasWejscia>0f&&Time.time<ponowienieDnia){OdliczStart(dt);return;}
        if(!BraxObozPlan.WszyscyPoBiegu)
        {
            if(czekaNaBieg)return;
            LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();poraDnia.Ustaw(5.5f);
            seriaBiegu=BraxObozPlan.PierwszaNiepelnaSeria();
            if(ParkingBiegu())Etap(Scena.DoBiegu);else czekaNaBieg=true;
            return;
        }
        if(LigaDnia.BiezaceWalki.Count>0&&BraxObozPlan.WszyscyPoPierwszychZadaniach&&
            (BraxObozPlan.DzienUkonczony||!BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Obiad))){ObchodTrenera(dt);return;}
        foreach(BraxObozPlan.Posilek typ in Enum.GetValues(typeof(BraxObozPlan.Posilek)))
            if(BraxObozPlan.MoznaJesc(typ)&&!BraxObozPlan.WszyscyPoPosilku(typ))
            {if(!RozpocznijPodejscieDoPosilku(typ))PonowPrzejscie(dt);return;}
        if(BraxObozPlan.OgniskoCzeka){if(!PodejdzDoOgniska())PonowPrzejscie(dt);return;}
        if(BraxObozPlan.OgniskoZakonczone)
        {
            if(DrogaDoDomkow()){foreach(var b in lozkaDnia)Rezerwuj(b.miejsce);Etap(Scena.DoDomkow);}
            else PonowPrzejscie(dt);
            return;
        }
        if(wyniki)
        {
            if(LigaDnia.BiezaceWalki.Count>0||rozmowy.Trwa)return;
            LigaDnia.ZatrzymajWalkiDnia();OznaczPuchar();
            if(!tablicaDnia||!tablicaDnia.isActiveAndEnabled){BladDnia("Brakuje czynnej tablicy wyników");PonowPrzejscie(dt);return;}
            if(!LigaDnia.PrzejmijSceneDnia()){PonowPrzejscie(dt);return;}
            pokazWerdyktow=BraxObozPlan.WerdyktyCzekaja;
            if(!tablicaDnia.RozpocznijPokazDnia())
            {LigaDnia.OddajSceneDnia();BladDnia("Nie można wyświetlić wyników dnia");PonowPrzejscie(dt);return;}
            if(!pokazWerdyktow)poraDnia.Ustaw(18f);
            czasPlanszy=0f;Etap(Scena.PokazWynikow);KameraTablicy();return;
        }
        if(BraxObozPlan.DzienTurniejowy)
        {
            if(!arenaZebrana){if(ZbierzArene())Etap(Scena.DoAreny);else PonowPrzejscie(dt);return;}
            poraDnia.Ustaw(BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Obiad)?14.5f:9f);
            LigaDnia.UstawTurniej();LigaDnia.UruchomWalkiDnia();ObchodTrenera(dt);return;
        }
        if(BraxObozPlan.MoznaSparowac)
        {poraDnia.Ustaw(16f);LigaDnia.UstawSparing();LigaDnia.UruchomWalkiDnia();ObchodTrenera(dt);return;}
        poraDnia.Ustaw(BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Obiad)?14f:8f);
        if(!LigaDnia.ZajeciaAktywne){LigaDnia.RozdzielGrupe();PrzerwijPostoj();}
        if(upominany<0)ponaglenieZaPostoj=false;
        if(Time.time>=sprawdzZadaniePo)
        {
            sprawdzZadaniePo=Time.time+.5f;
            int zadanie=BraxObozPlan.ZadanieDoPrzypomnienia(BraxObozPlan.Liga.zawodnik);
            if(zadanie!=zadaniePilnowane){PrzerwijPostoj();zadaniePilnowane=zadanie;}
        }
        if((gracz.transform.position-pozycjaPodczasZadania).sqrMagnitude>.3f*.3f*K*K)PrzerwijPostoj();
        if(!InterwencjaTrenera(dt))
        {
            if(rozmowy.Trwa){GestRozmowy(dt);return;}
            if(zadaniePilnowane>=0&&Time.time-ostatniRuch>50f&&Time.time-ostatnieWolanie>50f&&
                Time.time>=mowaDo&&!BraxObozGlosy.MowiKtos)
            {
                ostatnieWolanie=Time.time;
                Powiedz("TRENER: "+Los("NIE ŚPIMY! RUCHY!","CO TAK STOISZ? DO ROBOTY!"),3.2f,"Shout");
                ZaplanujUpomnienie(BraxObozPlan.Liga.zawodnik);ponaglenieZaPostoj=upominany>=0;
            }
            else {ObserwujCwiczacych(dt);RozmowaZawodnikow();}
        }
    }
    bool DrogaZDomkow()
    {
        if(!LigaDnia.MiejscaPrzedTrenerem(transform,out var p,out var q))return BladDnia("Brakuje wolnego szeregu przed trenerem");
        var paths=new Vector3[10][];
        for(int i=0;i<10;i++){var b=lozkaDnia[i];paths[i]=new[]{b.przejscie.position,b.prog.position,b.drzwi.position,p[i]};}
        return LigaDnia.RozpocznijDrogiDnia(paths,q,lozkaDnia);
    }
    bool DrogaDoDomkow()
    {
        LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();
        var paths=new Vector3[10][];var q=new Quaternion[10];
        for(int i=0;i<10;i++)
        {
            var b=lozkaDnia[i];
            if(!b||!b.miejsce||!b.drzwi||!b.prog||!b.przejscie||!b.wyjscie||!b.drzwiSterownik)
                return BladDnia("Brakuje punktów drogi do łóżka");
            paths[i]=new[]{b.drzwi.position,b.prog.position,b.przejscie.position,b.wyjscie.position};q[i]=b.wyjscie.rotation;
        }
        ujecieWnetrza=false;
        return LigaDnia.RozpocznijDrogiDnia(paths,q,lozkaDnia,powrot:true);
    }
    bool UlozDoSnu(float dt)
    {
        bool wszyscy=LigaDnia.GrupaNaMiejscu;
        for(int i=0;i<lozkaDnia.Length;i++)
        {
            var ruch=LigaDnia.RuchSceny(i);
            var seat=lozkaDnia[i].miejsce;
            float t=czasSceny-.32f*(i%2)-.07f*(i/2);
            float poza=.55f+.45f*Mathf.SmoothStep(0f,1f,t/1.72f);
            if(!seat||!seat.lie||ruch==null||!ruch.PozaOdpoczynku(seat,poza,dt))
            {wszyscy=false;continue;}
            var hip=ruch.Kosc("Hips");
            if(!hip||poza<.999f){wszyscy=false;continue;}
            var odstep=hip.position-seat.transform.position;
            float wysokosc=(hip.position.y-seat.surfaceY)/K;
            if(!(Vector3.ProjectOnPlane(odstep,Vector3.up).magnitude<=.22f*K&&
                wysokosc>=.025f&&wysokosc<=.24f))wszyscy=false;
        }
        return wszyscy;
    }
    // Player input and NPC heats finish in different Update orders. Give the
    // next group the camera before LateUpdate can render a free-roam frame.
    public void ZmienGrupeNaTorze(BraxObozWyscig tor,int numer)
    {
        if(scenaDnia!=Scena.Bieg||tor!=torDnia||numer!=seriaBiegu||BraxObozWyscig.Trwa)return;
        foreach(var b in BraxObozPlan.SeriaBiegu(numer))
            if(!BraxObozPlan.Liga.UkonczylProbe(b.uczestnik,P.Petla,BraxObozPlan.Dzien))return;
        int nastepna=BraxObozPlan.PierwszaNiepelnaSeria();
        if(nastepna<0)return;
        seriaBiegu=nastepna;
        if(ParkingBiegu()){Etap(Scena.DoBiegu);KameraDnia();}
        else {czekaNaBieg=true;Etap(Scena.Swobodnie);}
    }
    bool ParkingBiegu()
    {
        var p=new Vector3[10];var q=new Quaternion[10];
        var pasy=new int[10];
        foreach(var zawodnik in BraxObozPlan.SeriaBiegu(seriaBiegu))
            pasy[zawodnik.uczestnik]=zawodnik.pas+1;
        // The runners go straight to the staggered starts. Other athletes use
        // the grass inside the oval. Check each destination before taking control.
        for(int proba=0;proba<4;proba++)
        {
            int nogi=0,cien=0;bool ok=true;
            for(int i=0;i<10;i++)
            {
                if(pasy[i]>0)
                {
                    var start=torDnia.Tor.Pozycja(pasy[i]-1,0);
                    p[i]=new Vector3((float)start.X,torDnia.poziom,(float)start.Z)*K;
                    q[i]=Quaternion.Euler(0f,(float)start.Kat,0f);
                }
                else
                {
                    bool pracaNog=BraxObozHarmonogram.Rola(BraxObozPlan.Dzien,seriaBiegu,i)==BraxObozHarmonogram.RolaSerii.Nogi;
                    int pozycja=pracaNog?nogi++:cien++;
                    int grupa=(seriaBiegu+(pracaNog?1:2))%BraxObozHarmonogram.SerieBiegu;
                    float x=torDnia.a-(pracaNog?3.5f:6.8f)-proba*1.28f;
                    float z=torDnia.srodekZ+(pozycja-(grupa==2?.5f:1.5f))*2.6f;
                    float rx=x/torDnia.a,rz=(z-torDnia.srodekZ)/torDnia.b;
                    if(rx*rx+rz*rz>=1f){ok=false;break;}
                    p[i]=new Vector3(x,torDnia.poziom,z)*K;
                    q[i]=Quaternion.LookRotation(pracaNog?Vector3.right:Vector3.left);
                }
                if(!MiejsceNaGruncie(ref p[i])||Mathf.Abs(p[i].y/K-torDnia.poziom)>.16f)
                {ok=false;break;}
            }
            if(ok)return LigaDnia.RozpocznijDojscie(p,q);
        }
        return BladDnia("Brakuje wolnego miejsca oczekiwania obok toru");
    }
    bool ZbierzArene()
    {
        LigaDnia.ZatrzymajZajecia();
        var p=new Vector3[10];var q=new Quaternion[10];
        for(int proba=0;proba<3;proba++)
        {
            bool ok=true;
            for(int i=0;i<10;i++)
            {
                float bok=(i<5?-1f:1f)*(4.5f+(i%5)*1.1f);
                p[i]=arenaDnia.transform.position+arenaDnia.transform.right*bok*K+arenaDnia.transform.forward*(8.8f-proba*.7f)*K;
                if(!MiejsceNaGruncie(ref p[i])){ok=false;break;}
                q[i]=Quaternion.LookRotation(Vector3.ProjectOnPlane(arenaDnia.transform.position-p[i],Vector3.up));
            }
            if(ok)return LigaDnia.RozpocznijDojscie(p,q);
        }
        return BladDnia("Brakuje dziesięciu bezpiecznych miejsc przed główną areną");
    }
    bool RozpocznijPodejscieDoPosilku(BraxObozPlan.Posilek typ)
    {
        LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();
        if(!posilekDnia||!posilekDnia.isActiveAndEnabled)return BladDnia("Brak czynnej stołówki");
        var paths=new Vector3[10][];var q=new Quaternion[10];
        for(int i=0;i<10;i++)
        {
            var m=stolDnia[i];
            if(!m||!m.miejsce||!m.wyjscie||!m.podanie||!m.zastawa||!m.podejscie||!m.prog||!m.wewnatrz||!m.korytarz||!m.drzwi)
                return BladDnia("Stołówka · brak rzeczywistych punktów wejścia");
            q[i]=m.wyjscie.rotation;
            // Gather at the same ten measured places as after the meal.
            // Never send ten athletes to the single point in front of the door.
            var miejsce=PunktPoPosilku(m.podejscie,i);
            if(!MiejsceNaGruncie(ref miejsce))return BladDnia("Brakuje miejsca przed stołówką");
            SkretDoLawy(m,out var os,out var skret);
            paths[i]=new[]{miejsce,m.podejscie.position,m.prog.position,m.wewnatrz.position,os,skret,m.wyjscie.position};
        }
        if(!LigaDnia.RozpocznijDrogiDnia(paths,q,doStolu:true))return false;
        foreach(var m in stolDnia)Rezerwuj(m.miejsce);
        typPosilku=typ;poraDnia.Ustaw(typ==BraxObozPlan.Posilek.Sniadanie?7f:typ==BraxObozPlan.Posilek.Obiad?13f:19f);
        Etap(Scena.DoStolu);return true;
    }
    static void SkretDoLawy(BraxObozMiejscePosilku m,out Vector3 os,out Vector3 skret)
    {
        // The inward leaf reaches 0.88 m past the threshold. The front
        // bench starts at 1.56 m. Turn halfway through the clear strip so
        // a 0.29 m capsule can pass in either direction with 3.5 cm tolerance.
        var doSali=Vector3.ProjectOnPlane(m.wewnatrz.position-m.prog.position,Vector3.up).normalized;
        var doLawy=Vector3.ProjectOnPlane(m.wyjscie.position-m.korytarz.position,Vector3.up).normalized;
        os=m.korytarz.position;
        os+=doSali*Mathf.Max(0f,1.22f*K-Vector3.Dot(os-m.prog.position,doSali));
        skret=os+doLawy*(.90f*K);
    }
    public static Vector3 PunktPoPosilku(Transform podejscie,int i)=>
        podejscie.position+Vector3.right*((i-4.5f)*1.1f*K)+Vector3.back*2f*K;
    bool WyjscieZeStolowki()
    {
        var paths=new Vector3[10][];var q=new Quaternion[10];
        for(int i=0;i<10;i++)
        {
            var m=stolDnia[i];var koniec=PunktPoPosilku(m.podejscie,i);
            if(!MiejsceNaGruncie(ref koniec))return BladDnia("Brakuje wolnego wyjścia przed stołówką");
            SkretDoLawy(m,out var os,out var skret);
            paths[i]=new[]{skret,os,m.wewnatrz.position,m.prog.position,m.podejscie.position,koniec};q[i]=Quaternion.LookRotation(Vector3.forward);
        }
        return LigaDnia.RozpocznijDrogiDnia(paths,q,odStolu:true);
    }
    void OtwierajDrzwiDlaGrupy()
    {
        foreach(var m in stolDnia)
        {
            if(!m||!m.drzwi||!m.prog)continue;
            for(int i=0;i<10;i++)
            {
                var a=LigaDnia.Aktor(i);if(!a)continue;
                if(Vector3.ProjectOnPlane(a.position-m.prog.position,Vector3.up).sqrMagnitude<9f*K*K&&Mathf.Abs(a.position.y-m.prog.position.y)<2f*K)
                {m.drzwi.PodtrzymajOtwarcie(a.position);break;}
            }
            break; // all meals use the same physical entrance
        }
        // Hold actual door leaves open while an athlete uses the threshold.
        foreach(var b in lozkaDnia)
        {
            if(!b||!b.prog)continue;
            var door=b.drzwiSterownik;if(!door)continue;
            for(int i=0;i<10;i++)
            {
                var a=LigaDnia.Aktor(i);if(!a)continue;
                if(Vector3.ProjectOnPlane(a.position-b.prog.position,Vector3.up).sqrMagnitude<9f*K*K&&Mathf.Abs(a.position.y-b.prog.position.y)<2f*K)
                {door.PodtrzymajOtwarcie(a.position);break;}
            }
        }
    }
    const float MarszTrenera=1.05f,LimitPrzejscia=120f;
    float limitDoOgniska;
    bool trenerPrzeszedlLuk;
    bool PodejdzDoOgniska()
    {
        LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();
        var p=new Vector3[10];var q=new Quaternion[10];
        for(int i=0;i<10;i++)
        {
            var m=ogniskoDnia[i];
            if(!m||!m.miejsce||!m.wyjscie)return BladDnia("Brakuje miejsca przy ognisku");
            p[i]=m.wyjscie.position;q[i]=m.wyjscie.rotation;
        }
        if(!LigaDnia.RozpocznijDojscie(p,q))return false;
        foreach(var m in ogniskoDnia)Rezerwuj(m.miejsce);
        limitDoOgniska=0f;
        poraDnia.Ustaw(21f,3f);Etap(Scena.DoOgniska);return true;
    }
    bool IdzTreneraDoOgniska(float dt)
    {
        var zewnetrzny=ogniskoDnia[0].ogien+new Vector3(2.411f,0f,5.821f)*K;
        if(!MiejsceNaGruncie(ref zewnetrzny))return false;
        if(!trenerPrzeszedlLuk)
        {
            trenerPrzeszedlLuk=IdzTrenerDo(zewnetrzny,dt);
            if(limitDoOgniska<=0f)
            {
                // Even a straight walk from the Arena 2 referee's position
                // takes over 120 s. Sample the first route once. Replanning
                // must never restart the timeout for an obstructed coach.
                limitDoOgniska=LimitMarszu(transform.position,zakretyTrenera,zakretTrenera,
                    zewnetrzny,PunktTreneraPrzyOgnisku());
            }
            return false;
        }
        return IdzTrenerDo(PunktTreneraPrzyOgnisku(),dt);
    }
    static float LimitMarszu(Vector3 start,Vector3[] trasa,int od,Vector3 luk,Vector3 koniec)
    {
        float droga=Vector3.Distance(luk,koniec);
        for(int i=od;i<trasa.Length;i++)
        {
            droga+=Vector3.Distance(start,trasa[i]);
            start=trasa[i];
        }
        droga+=Vector3.Distance(start,luk);
        return Mathf.Max(LimitPrzejscia,droga/(MarszTrenera*K)+9f);
    }
    Vector3 PunktTreneraPrzyOgnisku()
    {
        var ogien=ogniskoDnia[0].ogien;
        var p=ogien+new Vector3(1.646f,0f,3.973f)*K;
        MiejsceNaGruncie(ref p);
        return p;
    }
    static bool MiejsceNaGruncie(ref Vector3 p)
    {
        if(!Physics.Raycast(p+Vector3.up*2f*K,Vector3.down,out var h,5f*K,~(1<<8),QueryTriggerInteraction.Ignore)||h.normal.y<.85f)return false;
        p.y=h.point.y+.012f*K;
        return !Physics.CheckCapsule(p+Vector3.up*.4f*K,p+Vector3.up*1.55f*K,.3f*K,~(1<<8),QueryTriggerInteraction.Ignore);
    }
    bool IdzTrenerDo(Vector3 cel,float dt)
    {
        var delta=Vector3.ProjectOnPlane(cel-transform.position,Vector3.up);
        if(delta.magnitude<.18f*K){if(grany=="Walk")Graj("Idle",true);return true;}
        if((cel-celTrenera).sqrMagnitude>.36f*K*K||Time.time>=trasaTreneraPo||zakretyTrenera.Length==0)
        {
            celTrenera=cel;trasaTreneraPo=Time.time+3f;zakretTrenera=0;
            if(sciezkaTrenera==null)sciezkaTrenera=new NavMeshPath();
            if(NavMesh.SamplePosition(transform.position,out var a,.7f*K,NavMesh.AllAreas)&&NavMesh.SamplePosition(cel,out var b,.7f*K,NavMesh.AllAreas)&&
                NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,sciezkaTrenera)&&sciezkaTrenera.status==NavMeshPathStatus.PathComplete)
            {zakretyTrenera=sciezkaTrenera.corners;zakretTrenera=zakretyTrenera.Length>1?1:0;}
            else zakretyTrenera=new[]{cel};
        }
        var target=zakretTrenera<zakretyTrenera.Length?zakretyTrenera[zakretTrenera]:cel;
        var d=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);
        if(d.magnitude<.14f*K){zakretTrenera++;return false;}
        var step=d.normalized*Mathf.Min(d.magnitude,MarszTrenera*K*dt);
        var next=transform.position+step;
        bool blocked=!PodlozeTrenera(ref next);
        var lead=next+d.normalized*.30f*K;
        if(!blocked&&PodlozeTrenera(ref lead)&&lead.y>next.y)next.y=lead.y;
        float rise=next.y-transform.position.y;
        if(Mathf.Abs(rise)>.25f*K)blocked=true;
        var low=transform.position+Vector3.up*.38f*K;
        var high=transform.position+Vector3.up*1.5f*K;
        float lift=Mathf.Max(0f,rise);
        if(!blocked&&lift>.001f*K)
            blocked=Physics.CapsuleCast(low,high,.28f*K,Vector3.up,lift,~(1<<8),QueryTriggerInteraction.Ignore);
        if(!blocked&&step.sqrMagnitude>1e-10f)
            blocked=Physics.CapsuleCast(low+Vector3.up*lift,high+Vector3.up*lift,.28f*K,step.normalized,step.magnitude,~(1<<8),QueryTriggerInteraction.Ignore);
        if(!blocked)
            blocked=Physics.CheckCapsule(next+Vector3.up*.38f*K,next+Vector3.up*1.5f*K,.275f*K,~(1<<8),QueryTriggerInteraction.Ignore);
        for(int i=0;i<10&&!blocked;i++)
        {var t=LigaDnia.Aktor(i);if(t&&Mathf.Abs(t.position.y-transform.position.y)<K&&Vector3.ProjectOnPlane(t.position-(transform.position+step),Vector3.up).sqrMagnitude<.62f*.62f*K*K)blocked=true;}
        if(!blocked)
        {
            transform.position=next;Obroc(target,dt);if(grany!="Walk")Graj("Walk",true);
        }
        else if(grany=="Walk")Graj("Idle",true);
        return false;
    }
    static bool PodlozeTrenera(ref Vector3 p)
    {
        if(!Physics.Raycast(p+Vector3.up*.7f*K,Vector3.down,out var h,1.1f*K,~(1<<8),QueryTriggerInteraction.Ignore)||h.normal.y<.85f)return false;
        p.y=h.point.y+.01f*K;return true;
    }
    void ObchodTrenera(float dt)
    {
        if(sedzia&&walka.Aktywna){PodejdzDoWalki(ringSedziego,dt);return;}
        if(Time.time>=obchodPo){obchodPo=Time.time+16f;obchod++;}
        var list=LigaDnia.BiezaceWalki;
        if(list.Count==0){IdzTrenerDo(domTrenera,dt);return;}
        var m=list[obchod%list.Count].Miejsce;
        if(m)PodejdzDoWalki(m,dt);
    }
    void PodejdzDoWalki(BraxObozMiejsceWalki miejsce,float dt)
    {
        if(!miejsce)return;
        // Observe from outside the ropes/cage, keeping the fighting plane free.
        var p=miejsce.transform.position-miejsce.transform.forward*(miejsce.obszar.y+1.4f*K);
        if(!MiejsceNaGruncie(ref p))return;
        if(!IdzTrenerDo(p,dt))return;
        Obroc(miejsce.transform.position,dt);
        if(Time.time>=sedziaNastepne&&Time.time>=mowaDo&&!rozmowy.Trwa)
        {Powiedz("TRENER: "+Los("PRACA NÓG!","BIJ SERIAMI!","ODDECH! RĘCE DO GÓRY!","NIE CHOWAJ SIĘ, PRACUJ!"),2.6f,"Point");sedziaNastepne=Time.time+9f;}
    }
    void RozmowaZawodnikow()
    {
        if(Time.time<zaczepkaPo||rozmowy.Trwa)return;zaczepkaPo=Time.time+20f;
        int a=los.Next(10);var t=LigaDnia.Aktor(a);if(!t||LigaDnia.ZawodyPrzejely(a))return;
        int b=-1;float best=3.5f*K;
        for(int i=0;i<10;i++){var other=LigaDnia.Aktor(i);if(i==a||!other||LigaDnia.ZawodyPrzejely(i))continue;float d=Vector3.Distance(t.position,other.position);if(d<best){best=d;b=i;}}
        if(b>=0)rozmowy.Rozmowa(a,b);
    }
    void OznaczPuchar()
    {
        var t=BraxObozPlan.Liga.TurniejZakonczony?BraxObozPlan.Liga:BraxObozPlan.Poprzednia;
        if(!pucharDnia||t==null||!t.TurniejZakonczony)return;
        for(int i=0;i<t.N;i++)if(t.Miejsce(i,P.Walki)==1)
        {
            if(pucharDnia.zwyciezcaId!=BraxLigaTabela.Id[i]||pucharDnia.zwyciezcaNazwa!=BraxLigaTabela.Imiona[i])
                pucharDnia.PokazZwyciezce(BraxLigaTabela.Id[i],BraxLigaTabela.Imiona[i]);
            break;
        }
    }
    void PokazWynikow(float dt)
    {
        LigaDnia.SpoczynekGrupy(dt);
        if(!tablicaDnia||!tablicaDnia.PokazDnia)
        {LigaDnia.OddajSceneDnia();Etap(Scena.Swobodnie);return;}
        if(!KameraTablicy())
        {
            czasBezKadru+=dt;
            if(czasBezKadru>=5f){BladDnia("Nie można pokazać całej tablicy wyników");OddajPoBledzie();}
            return;
        }
        czasBezKadru=0f;czasPlanszy+=dt;
        int teraz=tablicaDnia.PlanszaDnia;
        if(czasPlanszy<(teraz==0?8f:5f))return;
        if(teraz+1<tablicaDnia.LiczbaPlanszDnia)
        {
            if(tablicaDnia.PokazPlanszeDnia(teraz+1))czasPlanszy=0f;
            else {BladDnia("Nie można odczytać kolejnej planszy wyników");OddajPoBledzie();}
            return;
        }
        // A resumed pre-tournament verdict is separate from the evening
        // checkpoint. Both production actions recheck the live journal.
        bool zapis=pokazWerdyktow?BraxObozPlan.ZatwierdzWerdykty():BraxObozPlan.ZatwierdzDzien();
        tablicaDnia.ZakonczPokazDnia();
        if(zapis&&!pokazWerdyktow&&BraxObozPlan.MoznaJesc(BraxObozPlan.Posilek.Kolacja)&&
            !BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Kolacja))
        {
            if(!RozpocznijPodejscieDoPosilku(BraxObozPlan.Posilek.Kolacja))OddajPoBledzie();
            return;
        }
        LigaDnia.OddajSceneDnia();Etap(Scena.Swobodnie);
        if(!zapis)BladDnia("Plan dnia odmówił zapisu pokazu wyników");
    }
    bool KameraTablicy()
    {
        var kam=gracz.view;var ekran=tablicaDnia.ekran;
        if(!kam||!ekran||!ekran.enabled||!ekran.gameObject.activeInHierarchy||
            (kam.cullingMask&(1<<ekran.gameObject.layer))==0)return false;
        var safe=BraxGui.BezpiecznyProstokat();
        var okno=BraxObozKadr.ViewportForGui(safe,kam.pixelRect,Screen.height,.88f);
        if(okno.width<=0f||okno.height<=0f)return false;
        var os=tablicaDnia.transform;var cel=tablicaDnia.SrodekEkranu;
        var rozmiar=tablicaDnia.RozmiarEkranu;
        float tan=Mathf.Tan(kam.fieldOfView*Mathf.Deg2Rad*.5f);
        // Fit the actual screen in its local plane. An axis-aligned world
        // bounding box would shrink a rotated 16:9 board considerably.
        float d=Mathf.Max(rozmiar.x/(kam.aspect*okno.width),rozmiar.y/okno.height)/(2f*tan);
        var oko=cel-os.forward*d+os.right*((1f-2f*okno.center.x)*d*tan*kam.aspect)+os.up*((1f-2f*okno.center.y)*d*tan);
        float promien=BraxObozKadrGeometria.NearPlaneRadius(kam.nearClipPlane,tan,kam.aspect,.115f*K);
        const int maska=~(1<<8);
        if(!Physics.CheckSphere(oko,promien,maska,QueryTriggerInteraction.Ignore)&&
            !Physics.Linecast(oko,cel,maska,QueryTriggerInteraction.Ignore))
            kam.transform.SetPositionAndRotation(oko,os.rotation);
        else
        {
            var obrys=new Bounds(cel,Vector3.zero);
            for(int i=0;i<4;i++)obrys.Encapsulate(RogTablicy(i));
            kadrDnia.Show(gracz,obrys,-os.forward,os,.88f,usableGui:safe);
        }
        if(Vector3.Dot(kam.transform.forward,os.forward)<=0f)return false;
        for(int i=0;i<4;i++)
        {
            var p=kam.WorldToViewportPoint(RogTablicy(i));
            if(p.z<=kam.nearClipPlane||p.x<0f||p.x>1f||p.y<0f||p.y>1f)return false;
        }
        return true;
    }
    Vector3 RogTablicy(int i)
    {
        var t=tablicaDnia.transform;var s=tablicaDnia.RozmiarEkranu;
        return tablicaDnia.SrodekEkranu+t.right*((i&1)==0?-.5f:.5f)*s.x+t.up*((i&2)==0?-.5f:.5f)*s.y;
    }
    bool WszyscySiedzaPrzyOgnisku()
    {
        if(!LigaDnia.GrupaNaMiejscu||ogniskoDnia.Length!=10)return false;
        for(int i=0;i<ogniskoDnia.Length;i++)
        {
            var ruch=LigaDnia.RuchSceny(i);var biodra=ruch?.Kosc("Hips");
            var miejsce=ogniskoDnia[i].miejsce;
            if(!biodra||!ruch.MaNocleg||!miejsce)return false;
            var delta=biodra.position-miejsce.transform.position;
            if(Vector3.ProjectOnPlane(delta,Vector3.up).magnitude>.28f*K||
                Mathf.Abs(biodra.position.y-miejsce.surfaceY)>.32f*K)return false;
        }
        return true;
    }
    void CofnijReakcje()
    {
        if(glowaReakcji)glowaReakcji.localRotation=przedReakcja;
        glowaReakcji=null;
    }
    void ReakcjePrzyOgnisku(float dt)
    {
        czasUjecia+=dt;
        int cel=rozmowy.MowiZawodnik;
        if(cel<0&&rozmowy.MowiTrener&&rozmowy.Adresat>=0)
        {
            // Start on the coach, cut to the person being addressed, then
            // return to the coach for the next part of the speech.
            if(bohaterUjecia<0&&czasUjecia>=2f||bohaterUjecia>=0&&czasUjecia<2.1f)cel=rozmowy.Adresat;
        }
        if(cel>=ogniskoDnia.Length)cel=-1;
        if(cel!=bohaterUjecia&&czasUjecia>=1.35f)
        {bohaterUjecia=cel;czasUjecia=0f;kadrDnia.Reset();}
        if(bohaterUjecia<0||bohaterUjecia>=ogniskoDnia.Length)return;
        var glowa=LigaDnia.RuchSceny(bohaterUjecia)?.Kosc("Head");
        if(!glowa)return;
        var miejsce=ogniskoDnia[bohaterUjecia].transform;
        var kierunek=Vector3.ProjectOnPlane(transform.position-glowa.position,Vector3.up);
        float skret=Mathf.Clamp(Vector3.SignedAngle(miejsce.forward,kierunek,Vector3.up),-28f,28f);
        float ruch=Mathf.SmoothStep(0f,1f,czasUjecia/.38f);
        float skinienie=Mathf.Sin(Mathf.PI*Mathf.Clamp01((czasUjecia-.35f)/.78f));
        glowaReakcji=glowa;przedReakcja=glowa.localRotation;
        glowa.rotation=Quaternion.AngleAxis(skret*ruch,Vector3.up)*Quaternion.AngleAxis(7f*skinienie,miejsce.right)*glowa.rotation;
    }
    void KameraOgniska()
    {
        bool trener=bohaterUjecia<0;
        var postac=trener?transform:ogniskoDnia[bohaterUjecia].transform;
        var glowa=trener?glowaTrenera:LigaDnia.RuchSceny(bohaterUjecia)?.Kosc("Head");
        var cel=glowa?glowa.position:postac.position+Vector3.up*(trener?1.65f:.92f)*K;
        var obrys=new Bounds(cel-Vector3.up*.20f*K,new Vector3(.86f,1.08f,.64f)*K);
        var kierunek=postac.forward+postac.right*(trener?.24f:-.16f)+Vector3.up*.07f;
        kadrDnia.Show(gracz,obrys,kierunek,postac,.63f,1.35f*K,followHeading:true);
    }
    bool CzyPrzejscie()=>scenaDnia==Scena.DoZbiorki||scenaDnia==Scena.DoBiegu||
        scenaDnia==Scena.DoStolu||scenaDnia==Scena.ZeStolowki||scenaDnia==Scena.DoAreny||
        scenaDnia==Scena.DoOgniska||scenaDnia==Scena.DoDomkow;
    void PonowPrzejscie(float dt)
    {
        ponowienieDnia=Time.time+.5f;
        OdliczStart(dt);
    }
    void OdliczStart(float dt)
    {
        czasWejscia+=dt;
        if(czasWejscia>=5f)OddajPoBledzie();
    }
    public bool PrzerwijPrzejscie(BraxGymPlayer kto)
    {
        if(kto!=gracz||!TrybLigi||!LigaDnia.ScenaDnia||!(FilmPoranka||FilmWieczoru||CzyPrzejscie()))return false;
        OddajPoBledzie();return true;
    }
    void OddajPoBledzie()
    {
        Debug.LogWarning($"OBOZ_PRZERWANO etap={scenaDnia} czas={czasSceny:F1} dotarlo={LigaDnia.OsobNaMiejscu}");
        if(rozmowy)rozmowy.Przerwij();
        odzyskajSterowanie=false;switPoNocy=false;zaciemnienie=0f;
        ZwolnijDzien();
        // Re-read scene markers on retry in case a seat or doorway was lost.
        lozkaDnia=null;
        czekaNaBieg=false;wznowEtap=true;czasWejscia=0f;
        BraxSport.Pokaz("PRZERWANO ETAP · STEROWANIE PRZYWRÓCONE",3f);
    }
    bool MoznaPodjac()=>TrybLigi&&gracz&&gracz.ready&&!gracz.Paused&&!gracz.BlokadaObozu&&
        !BraxEkranStartowy.Czeka&&LigaDnia.Wolni&&!BraxObozTablica.Otwarta&&!BraxObozPuchar.Otwarty;
    public bool RozpocznijBiegDnia()
    {
        if(!CzekaNaStart||!MoznaPodjac())return false;
        czekaNaBieg=false;return true;
    }
    Rect PoleDnia()
    {
        var safe=BraxGui.BezpiecznyProstokat();
        float h=Mathf.Min(Screen.width,Screen.height);
        return new Rect(safe.xMin+.25f*h,safe.yMin+.03f*h,h*.085f,h*.085f);
    }
    bool MoznaPrzerwacPostoj()=>odzyskajSterowanie&&scenaDnia==Scena.DoZbiorki&&
        gracz&&gracz.ready&&!gracz.Paused&&!BraxEkranStartowy.Czeka&&TrybLigi&&LigaDnia.ScenaDnia;
    public bool ZajmujePoleDnia(Vector2 p)=>(MoznaPrzerwacPostoj()||((CzekaNaStart||wznowEtap)&&MoznaPodjac()))&&BraxDotyk.W(p,PoleDnia());
    void PolecenieDnia()
    {
        bool postoj=MoznaPrzerwacPostoj();
        if(!postoj&&(!(CzekaNaStart||wznowEtap)||!MoznaPodjac()))return;
        var r=PoleDnia();int poprzednia=GUI.depth;GUI.depth=1;
        if(Event.current.type==EventType.Repaint)
        {
            BraxGui.Pigulka(r,BraxGui.AkcentCiemny);
            BraxGui.Tekstura(r,postoj||wznowEtap?BraxIkony.Wroc:BraxIkony.But,BraxGui.Akcent);
        }
        if(BraxDotyk.Klik(r))
        {
            if(postoj)PrzerwijPrzejscie(gracz);
            else if(wznowEtap){wznowEtap=false;Etap(Scena.Niegotowa);}
            else RozpocznijBiegDnia();
        }
        GUI.depth=poprzednia;
    }
    bool KameraNocy()
    {
        int i=BraxObozPlan.Liga.zawodnik;
        var bohater=LigaDnia.Aktor(i);
        if(!bohater)return false;
        var b=lozkaDnia[i];
        var para=LigaDnia.Aktor(i^1);
        var srodek=(b.miejsce.transform.position+lozkaDnia[i^1].miejsce.transform.position)*.5f;
        var przod=Vector3.ProjectOnPlane(b.prog.position-srodek,Vector3.up).normalized;
        var bok=Vector3.Cross(Vector3.up,przod);
        float dystans=Vector3.ProjectOnPlane(bohater.position-b.prog.position,Vector3.up).magnitude/K;
        if(!ujecieWnetrza&&dystans>4.8f&&(scenaDnia==Scena.DoDomkow||scenaDnia==Scena.DoDomkowZTorbami))
        {
            // Follow the pair from the fire. Do not pull the camera across
            // the map if a roommate is delayed or following another path.
            var obrys=new Bounds(bohater.position+Vector3.up*.92f*K,new Vector3(.8f,1.96f,.8f)*K);
            if(para&&Vector3.Distance(bohater.position,para.position)<3.8f*K)
                obrys.Encapsulate(new Bounds(para.position+Vector3.up*.92f*K,new Vector3(.8f,1.96f,.8f)*K));
            var kierunek=Vector3.ProjectOnPlane(bohater.position-b.prog.position,Vector3.up).normalized;
            kadrDnia.Show(gracz,obrys,kierunek+bok*.52f+Vector3.up*.36f,null,.68f,3.4f*K,followHeading:true);
            return true;
        }
        int odcinek=LigaDnia.OdcinekDnia(i);
        if(!ujecieWnetrza&&(odcinek>=2||scenaDnia==Scena.Zasypianie))
        {ujecieWnetrza=true;stronaWnetrza=0;kadrZastepczy=brakWidokuDomku=false;OswietlDomek();kadrDnia.Reset();}
        Vector3 oko,cel;
        if(!ujecieWnetrza)
        {
            oko=b.prog.position+przod*3.3f*K+bok*2.65f*K+Vector3.up*1.54f*K;
            cel=Vector3.Lerp(bohater.position,b.prog.position,.33f)+Vector3.up*.95f*K;
        }
        else if(odcinek==2)
        {
            oko=srodek-przod*.85f*K+bok*.24f*K;
            oko.y=b.przejscie.position.y+1.42f*K;
            cel=bohater.position+Vector3.up*.93f*K;
        }
        else
        {
            float close=scenaDnia==Scena.Zasypianie?Mathf.SmoothStep(0f,1f,czasSceny/3.22f):0f;
            oko=srodek+przod*Mathf.Lerp(4.15f,2.35f,close)*K;
            oko.y=b.przejscie.position.y+Mathf.Lerp(1.42f,1.47f,close)*K;
            cel=Vector3.Lerp(srodek,b.miejsce.transform.position,.83f*close);
            cel.y=Mathf.Lerp(b.przejscie.position.y+.93f*K,b.miejsce.surfaceY+.17f*K,close);
            if(lampaDomku)lampaDomku.intensity=Mathf.Lerp(Mathf.Max(1.65f,mocLampy),.44f,close);
        }
        if(ujecieWnetrza)
        {
            gracz.UstawWidocznoscGracza(false);
            var przejscie=odcinek==2?srodek-przod*1.25f*K:b.przejscie.position;
            przejscie.y=b.przejscie.position.y;
            return KadrWnetrza(gracz.view,oko,cel,bok,przejscie);
        }
        if(Physics.CheckSphere(oko,.18f*K,~(1<<8),QueryTriggerInteraction.Ignore))return false;
        gracz.UstawWidocznoscGracza(false);
        gracz.view.transform.SetPositionAndRotation(oko,Quaternion.LookRotation(cel-oko,Vector3.up));
        return true;
    }
    void PrzejscieNocne()
    {
        if(zaciemnienie<=0f||!gracz||gracz.Paused||Event.current.type!=EventType.Repaint)return;
        var kolor=GUI.color;int glebia=GUI.depth;
        GUI.depth=-8;GUI.color=new Color(0f,0f,0f,Mathf.SmoothStep(0f,1f,zaciemnienie));
        GUI.DrawTexture(new Rect(0f,0f,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=kolor;GUI.depth=glebia;
    }
    // The camera axis comes from the line of athletes, not the coach's
    // animated head. Hold each shot through a whole exchange.
    bool ujecieMarszu;
    int kadrOdprawy=-1;
    void KameraOdprawy()
    {
        Vector3 srodek=Vector3.zero;
        for(int i=0;i<10;i++)srodek+=LigaDnia.Aktor(i).position*.1f;
        var os=Vector3.ProjectOnPlane(srodek-transform.position,Vector3.up).normalized;
        var bok=Vector3.Cross(Vector3.up,os);
        int rozmowca=rozmowy ? (rozmowy.MowiTrener ? rozmowy.Adresat : rozmowy.MowiZawodnik) : -1;
        var rola=BraxObozHarmonogram.Rola(BraxObozPlan.Dzien,0,rozmowca);
        int ujecie=(int)rola;
        if(kadrOdprawy!=ujecie){kadrOdprawy=ujecie;kadrDnia.Reset();}
        var b=new Bounds(transform.position+Vector3.up*1.10f*K,new Vector3(.82f,1.95f,.82f)*K);
        for(int i=0;i<10;i++)
        {
            if(rola!=BraxObozHarmonogram.RolaSerii.Brak && BraxObozHarmonogram.Rola(BraxObozPlan.Dzien,0,i)!=rola)continue;
            b.Encapsulate(new Bounds(LigaDnia.Aktor(i).position+Vector3.up*K,new Vector3(.84f,2f,.84f)*K));
        }
        var pref=ujecie==0?os+bok*.49f+Vector3.up*.44f:
            -os+bok*.80f+Vector3.up*.30f;
        kadrDnia.Show(gracz,b,pref,null,.78f,2.3f*K,usableGui:BraxGui.BezpiecznyProstokat());
    }
    void KameraDnia()
    {
        if(!gracz.view||UjecieDomku())return;
        if(KameraPrzyjazduAktywna){KameraPrzyjazdu();return;}
        if(FilmOdprawy){KameraOdprawy();return;}
        if((scenaDnia==Scena.DoDomkow||scenaDnia==Scena.DoDomkowZTorbami||scenaDnia==Scena.WDomkuPoPrzyjezdzie||
            scenaDnia==Scena.Zasypianie)&&KameraNocy())return;
        if(scenaDnia==Scena.Ognisko){KameraOgniska();return;}
        var t=LigaDnia.Aktor(BraxObozPlan.Liga.zawodnik);if(!t)return;
        var bounds=new Bounds(t.position+Vector3.up*.9f*K,new Vector3(.9f,2f,.9f)*K);
        bool wspolny=scenaDnia==Scena.Siadanie||scenaDnia==Scena.WstanieOdOgniska;
        if(wspolny)
        {
            for(int i=0;i<10;i++){var a=LigaDnia.Aktor(i);if(a)bounds.Encapsulate(new Bounds(a.position+Vector3.up*.9f*K,new Vector3(.9f,1.9f,.9f)*K));}
            bounds.Encapsulate(transform.position+Vector3.up*1.8f*K);
        }
        var pref=wspolny?-transform.forward+Vector3.up*.5f:-t.forward+Vector3.up*.4f;
        if(scenaDnia==Scena.DoZbiorki && pozaDomkiem)
        {
            var bed=lozkaDnia[BraxObozPlan.Liga.zawodnik];
            var outside=Vector3.ProjectOnPlane(bed.drzwi.position-bed.prog.position,Vector3.up).normalized;
            var travel=Vector3.ProjectOnPlane(t.position-bed.prog.position,Vector3.up).magnitude/K;
            // Hold the shot on a world axis. No orbit when the actor turns a corner.
            var droga=Vector3.ProjectOnPlane(transform.position-bed.prog.position,Vector3.up).normalized;
            if(!ujecieMarszu&&travel>=6f){ujecieMarszu=true;kadrDnia.Reset();}
            pref=ujecieMarszu?-droga+Vector3.Cross(Vector3.up,droga)*.62f+Vector3.up*.38f:outside+Vector3.up*.28f;
            var para=LigaDnia.Aktor(BraxObozPlan.Liga.zawodnik^1);
            if(para)
            {
                float udzial=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3.4f*K,2.6f*K,Vector3.Distance(para.position,t.position)));
                if(udzial>0f)bounds.Encapsulate(new Bounds(Vector3.Lerp(t.position,para.position,udzial)+Vector3.up*K,new Vector3(.9f,2f,.9f)*K));
            }
            kadrDnia.Show(gracz,bounds,pref,null,.70f,3.2f*K,usableGui:BraxGui.BezpiecznyProstokat());return;
        }
        if(scenaDnia==Scena.DoBiegu)
        {
            var grupa=new Bounds(t.position+Vector3.up*K,new Vector3(1f,2f,1f)*K);
            for(int i=0;i<10;i++)
            {
                var kto=LigaDnia.Aktor(i);
                grupa.Encapsulate(t.position+Vector3.up*K+Vector3.ClampMagnitude(kto.position-t.position,5.8f*K));
            }
            var linia=torDnia.Tor.Pozycja(0,0);
            var os=Vector3.ProjectOnPlane(new Vector3((float)linia.X,0f,(float)linia.Z)*K-transform.position,Vector3.up).normalized;
            kadrDnia.Show(gracz,grupa,Vector3.up*.52f+Vector3.Cross(Vector3.up,os)-os*.4f,null,.76f,4f*K,usableGui:BraxGui.BezpiecznyProstokat());return;
        }
        kadrDnia.Show(gracz,bounds,pref,null,.65f,2.4f*K,followHeading:!wspolny);
    }
}

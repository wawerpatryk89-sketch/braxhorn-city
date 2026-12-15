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
        PokazWynikow, DoOgniska, Siadanie, Ognisko, WstanieOdOgniska, DoDomkow, Zasypianie }
    Scena scenaDnia;
    float czasSceny,ponowienieDnia,przypomnienieDnia;
    int aktywnyDzien=-1,aktywnyOboz=-1,seriaBiegu;
    bool biegl,poranneWolanie,arenaZebrana,ogniskoMowa;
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

    void Etap(Scena s)
    {scenaDnia=s;czasSceny=0f;kadrDnia.Reset();if(s!=Scena.Swobodnie){upominany=-1;ciosTreneraOd=-1f;}}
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
            if(i<0||i>=n||beds[i]||!b.miejsce||!b.wyjscie||!b.przejscie||!b.prog||!b.drzwi||!b.drzwiSterownik)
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
        ostatniWynikDnia=false;czasWynikuDnia=0f;
        scenaDnia=Scena.Niegotowa;
        if(tablicaDnia&&tablicaDnia.PokazDnia)tablicaDnia.ZakonczPokazDnia();
        if(posilekDnia)posilekDnia.ZakonczPosilekDnia();
        if(TrybLigi){LigaDnia.ZatrzymajWalkiDnia();LigaDnia.OddajSceneDnia();}
        OddajMiejscaDnia();
    }
    bool NowyDzien()
    {
        ZwolnijDzien();LigaDnia.ZatrzymajZajecia();
        rozmowy.Przerwij();PrzerwijStareGlosy();
        aktywnyDzien=BraxObozPlan.Dzien;aktywnyOboz=BraxObozPlan.Oboz;
        dzienZbiorki=aktywnyDzien;obozZbiorki=aktywnyOboz;
        odprawaLigi=tarczeLigi=pochwaloneZadania=zamknietyDzien=false;
        poranneWolanie=arenaZebrana=ogniskoMowa=biegl=trenerPrzeszedlLuk=false;seriaBiegu=0;
        planLigi=BraxObozPlan.PoranekZakonczony;
        sedzia=wrocDoDomu=false;trafienia=kopniecia=ciosy=dobreCiosy=0;
        ostatniRuch=ostatnieWolanie=Time.time;zakretyTrenera=Array.Empty<Vector3>();
        if(!BraxObozPlan.PoranekZakonczony)
        {
            if(!LigaDnia.PrzejmijSceneDnia())return false;
            foreach(var b in lozkaDnia)Rezerwuj(b.miejsce);
            LigaDnia.Spij(lozkaDnia,1f,0f,true);poraDnia.Ustaw(5f,0f);Etap(Scena.SenPoranny);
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
        if(!PrzygotujDzien())return;
        if(aktywnyDzien!=BraxObozPlan.Dzien||aktywnyOboz!=BraxObozPlan.Oboz||scenaDnia==Scena.Niegotowa)
        {if(!NowyDzien())Etap(Scena.Niegotowa);return;}
        OtwierajDrzwiDlaGrupy();czasSceny+=dt;Kwestie();
        CofnijReakcje();
        if(grany!="Idle"&&grany!="Walk"&&Time.time>=klipDo)Graj("Idle",true);
        switch(scenaDnia)
        {
            case Scena.SenPoranny:
                LigaDnia.Spij(lozkaDnia,1f,dt);
                if(czasSceny>=1f&&!poranneWolanie){poranneWolanie=true;rozmowy.Pobudka(transform,LigaDnia,gracz);}
                if(czasSceny>=2.4f)Etap(Scena.Wstawanie);
                break;
            case Scena.Wstawanie:
                LigaDnia.Spij(lozkaDnia,1f-Mathf.SmoothStep(0f,1f,czasSceny/2.5f),dt);
                if(czasSceny>=2.5f&&DrogaZDomkow())Etap(Scena.DoZbiorki);
                break;
            case Scena.DoZbiorki:
                if(LigaDnia.KrokDojscia(dt))
                {OddajMiejscaDnia();Zbiorka();Etap(Scena.Odprawa);}
                break;
            case Scena.Odprawa:
                LigaDnia.SpoczynekGrupy(dt);
                if(rozmowy.Trwa)GestRozmowy(dt);
                else {OdprawaLigi(dt);BraxObozPlan.ZakonczPoranek();LigaDnia.OddajSceneDnia();Etap(Scena.Swobodnie);}
                break;
            case Scena.Swobodnie:
                SwobodnyDzien(dt);
                break;
            case Scena.DoBiegu:
                if(LigaDnia.KrokDojscia(dt)){LigaDnia.OddajSceneDnia();biegl=false;Etap(Scena.Bieg);}
                break;
            case Scena.Bieg:
                if(BraxObozWyscig.Trwa){biegl=true;break;}
                if(BraxObozInstrukcja.Trwa)break;
                if(biegl){Etap(Scena.Swobodnie);break;}
                if(Time.time>=ponowienieDnia){ponowienieDnia=Time.time+3f;torDnia.RozpocznijSerieDnia(seriaBiegu);}
                break;
            case Scena.DoStolu:
                if(LigaDnia.KrokDojscia(dt)&&Time.time>=ponowienieDnia)
                {
                    ponowienieDnia=Time.time+3f;
                    if(posilekDnia.RozpocznijPosilekDnia(LigaDnia,typPosilku,stolDnia))Etap(Scena.PrzyStole);
                    else if(!string.IsNullOrEmpty(posilekDnia.BladPosilkuDnia))BladDnia(posilekDnia.BladPosilkuDnia);
                }
                break;
            case Scena.PrzyStole:
                // The meal owns native pose, hands and camera, including clearing.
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
                    {PodejdzDoOgniska();break;}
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
                    {ogniskoMowa=false;Etap(Scena.Siadanie);czasSceny=1.5f;break;}
                    if(BraxObozPlan.ZakonczOgnisko())Etap(Scena.WstanieOdOgniska);
                }
                break;
            case Scena.WstanieOdOgniska:
                LigaDnia.SiedzPrzyOgnisku(ogniskoDnia,1f-Mathf.SmoothStep(0f,1f,czasSceny/1.5f),dt);
                if(czasSceny>=1.5f&&DrogaDoDomkow()){OddajMiejscaDnia();foreach(var b in lozkaDnia)Rezerwuj(b.miejsce);Etap(Scena.DoDomkow);}
                break;
            case Scena.DoDomkow:
                bool wDomkach=LigaDnia.KrokDojscia(dt);IdzTrenerDo(domTrenera,dt);
                if(wDomkach){poraDnia.Ustaw(22f);Etap(Scena.Zasypianie);}
                break;
            case Scena.Zasypianie:
                LigaDnia.Spij(lozkaDnia,Mathf.SmoothStep(0f,1f,czasSceny/2.5f),dt);
                bool wDomu=IdzTrenerDo(domTrenera,dt);
                if(czasSceny>=4f&&wDomu)
                {
                    int przed=BraxObozPlan.Dzien;int oboz=BraxObozPlan.Oboz;
                    string wynik=BraxObozPlan.Sen();
                    if(BraxObozPlan.Dzien==przed&&BraxObozPlan.Oboz==oboz)BladDnia(wynik);
                    else {BraxSport.Pokaz(wynik,4f);Etap(Scena.Niegotowa);}
                }
                break;
        }
        if(LigaDnia.DojscieZablokowane&&LigaDnia.ScenaDnia&&Time.time>przypomnienieDnia)
        {przypomnienieDnia=Time.time+12f;BraxSport.Pokaz("GRUPA CZEKA NA WOLNE PRZEJŚCIE · "+LigaDnia.OsobNaMiejscu+"/10 NA MIEJSCU",3f);}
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
            BraxObozWyscig.Trwa||BraxObozInstrukcja.Trwa||BraxObozTablica.Otwarta||BraxObozPuchar.Otwarty||gracz.seat)return;
        if(!BraxObozPlan.WszyscyPoBiegu)
        {
            LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();poraDnia.Ustaw(5.5f);
            for(int s=0;s<BraxObozHarmonogram.SerieBiegu;s++)
            {
                bool brak=false;foreach(var b in BraxObozPlan.SeriaBiegu(s))if(!BraxObozPlan.Liga.UkonczylProbe(b.uczestnik,P.Petla,BraxObozPlan.Dzien))brak=true;
                if(!brak)continue;seriaBiegu=s;if(ParkingBiegu())Etap(Scena.DoBiegu);return;
            }
        }
        if(LigaDnia.BiezaceWalki.Count>0&&BraxObozPlan.WszyscyPoPierwszychZadaniach&&
            (BraxObozPlan.DzienUkonczony||!BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Obiad))){ObchodTrenera(dt);return;}
        foreach(BraxObozPlan.Posilek typ in Enum.GetValues(typeof(BraxObozPlan.Posilek)))
            if(BraxObozPlan.MoznaJesc(typ)&&!BraxObozPlan.WszyscyPoPosilku(typ))
            {RozpocznijPodejscieDoPosilku(typ);return;}
        if(BraxObozPlan.OgniskoCzeka){PodejdzDoOgniska();return;}
        if(BraxObozPlan.OgniskoZakonczone)
        {
            if(DrogaDoDomkow()){foreach(var b in lozkaDnia)Rezerwuj(b.miejsce);Etap(Scena.DoDomkow);}return;
        }
        if(wyniki)
        {
            if(LigaDnia.BiezaceWalki.Count>0||rozmowy.Trwa)return;
            LigaDnia.ZatrzymajWalkiDnia();OznaczPuchar();
            if(!tablicaDnia||!tablicaDnia.isActiveAndEnabled){BladDnia("Brakuje czynnej tablicy wyników");return;}
            if(!LigaDnia.PrzejmijSceneDnia())return;
            pokazWerdyktow=BraxObozPlan.WerdyktyCzekaja;
            if(!tablicaDnia.RozpocznijPokazDnia())
            {LigaDnia.OddajSceneDnia();BladDnia("Nie można wyświetlić wyników dnia");return;}
            if(!pokazWerdyktow)poraDnia.Ustaw(18f);
            czasPlanszy=0f;Etap(Scena.PokazWynikow);KameraTablicy();return;
        }
        if(BraxObozPlan.DzienTurniejowy)
        {
            if(!arenaZebrana){if(ZbierzArene())Etap(Scena.DoAreny);return;}
            poraDnia.Ustaw(BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Obiad)?14.5f:9f);
            LigaDnia.UstawTurniej();LigaDnia.UruchomWalkiDnia();ObchodTrenera(dt);return;
        }
        if(BraxObozPlan.MoznaSparowac)
        {poraDnia.Ustaw(16f);LigaDnia.UstawSparing();LigaDnia.UruchomWalkiDnia();ObchodTrenera(dt);return;}
        poraDnia.Ustaw(BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Obiad)?14f:8f);
        if(!LigaDnia.ZajeciaAktywne)LigaDnia.RozdzielGrupe();
        if(!InterwencjaTrenera(dt))
        {
            if(rozmowy.Trwa)GestRozmowy(dt);else RozmowaZawodnikow();
            if(Time.time-ostatniRuch>50f&&Time.time-ostatnieWolanie>50f)
            {ostatnieWolanie=Time.time;Powiedz("TRENER: "+Los("NIE ŚPIMY! RUCHY!","CO TAK STOISZ? DO ROBOTY!"),3.2f,"Shout");ZaplanujUpomnienie(BraxObozPlan.Liga.zawodnik);}
        }
    }
    bool DrogaZDomkow()
    {
        if(!LigaDnia.MiejscaPrzedTrenerem(transform,out var p,out var q))return BladDnia("Brakuje wolnego szeregu przed trenerem");
        var paths=new Vector3[10][];
        for(int i=0;i<10;i++){var b=lozkaDnia[i];paths[i]=new[]{b.przejscie.position,b.prog.position,b.drzwi.position,p[i]};}
        return LigaDnia.RozpocznijDrogiDnia(paths,q);
    }
    bool DrogaDoDomkow()
    {
        LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();
        var paths=new Vector3[10][];var q=new Quaternion[10];
        for(int i=0;i<10;i++){var b=lozkaDnia[i];paths[i]=new[]{b.drzwi.position,b.prog.position,b.przejscie.position,b.wyjscie.position};q[i]=b.wyjscie.rotation;}
        return LigaDnia.RozpocznijDrogiDnia(paths,q);
    }
    bool ParkingBiegu()
    {
        var p=new Vector3[10];var q=new Quaternion[10];
        for(int proba=0;proba<3;proba++)
        {
            bool ok=true;
            for(int i=0;i<10;i++)
            {
                p[i]=new Vector3(torDnia.a-3f-proba*1.6f,torDnia.poziom,torDnia.srodekZ+(i-4.5f)*1.1f)*K;
                q[i]=Quaternion.LookRotation(Vector3.right);if(!MiejsceNaGruncie(ref p[i])){ok=false;break;}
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
    void RozpocznijPodejscieDoPosilku(BraxObozPlan.Posilek typ)
    {
        LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();
        typPosilku=typ;poraDnia.Ustaw(typ==BraxObozPlan.Posilek.Sniadanie?7f:typ==BraxObozPlan.Posilek.Obiad?13f:19f);
        var paths=new Vector3[10][];var q=new Quaternion[10];
        for(int i=0;i<10;i++)
        {
            var m=stolDnia[i];Rezerwuj(m.miejsce);q[i]=m.wyjscie.rotation;
            if(!m.podejscie||!m.prog||!m.wewnatrz||!m.korytarz||!m.drzwi){BladDnia("Stołówka · brak rzeczywistych punktów wejścia");return;}
            paths[i]=new[]{m.podejscie.position,m.prog.position,m.wewnatrz.position,m.korytarz.position,m.wyjscie.position};
        }
        if(LigaDnia.RozpocznijDrogiDnia(paths,q))Etap(Scena.DoStolu);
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
            paths[i]=new[]{m.korytarz.position,m.wewnatrz.position,m.prog.position,m.podejscie.position,koniec};q[i]=Quaternion.LookRotation(Vector3.forward);
        }
        return LigaDnia.RozpocznijDrogiDnia(paths,q);
    }
    void OtwierajDrzwiDlaGrupy()
    {
        foreach(var m in stolDnia)
        {
            if(!m.drzwi||!m.prog)continue;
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
            var door=b.drzwiSterownik;if(!door)continue;
            for(int i=0;i<10;i++)
            {
                var a=LigaDnia.Aktor(i);if(!a)continue;
                if(Vector3.ProjectOnPlane(a.position-b.prog.position,Vector3.up).sqrMagnitude<9f*K*K&&Mathf.Abs(a.position.y-b.prog.position.y)<2f*K)
                {door.PodtrzymajOtwarcie(a.position);break;}
            }
        }
    }
    bool trenerPrzeszedlLuk;
    void PodejdzDoOgniska()
    {
        LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();poraDnia.Ustaw(21f,3f);
        var p=new Vector3[10];var q=new Quaternion[10];
        for(int i=0;i<10;i++){Rezerwuj(ogniskoDnia[i].miejsce);p[i]=ogniskoDnia[i].wyjscie.position;q[i]=ogniskoDnia[i].wyjscie.rotation;}
        if(LigaDnia.RozpocznijDojscie(p,q))Etap(Scena.DoOgniska);
    }
    bool IdzTreneraDoOgniska(float dt)
    {
        var zewnetrzny=ogniskoDnia[0].ogien+new Vector3(2.411f,0f,5.821f)*K;
        if(!MiejsceNaGruncie(ref zewnetrzny))return false;
        if(!trenerPrzeszedlLuk){trenerPrzeszedlLuk=IdzTrenerDo(zewnetrzny,dt);return false;}
        return IdzTrenerDo(PunktTreneraPrzyOgnisku(),dt);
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
        var step=d.normalized*Mathf.Min(d.magnitude,1.05f*K*dt);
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
        {BladDnia("Nie można pokazać całej tablicy wyników");return;}
        czasPlanszy+=dt;
        int teraz=tablicaDnia.PlanszaDnia;
        if(czasPlanszy<(teraz==0?8f:5f))return;
        if(teraz+1<tablicaDnia.LiczbaPlanszDnia)
        {
            if(tablicaDnia.PokazPlanszeDnia(teraz+1))czasPlanszy=0f;
            else BladDnia("Nie można odczytać kolejnej planszy wyników");
            return;
        }
        // A resumed pre-tournament verdict is separate from the evening
        // checkpoint. Both production actions recheck the live journal.
        bool zapis=pokazWerdyktow?BraxObozPlan.ZatwierdzWerdykty():BraxObozPlan.ZatwierdzDzien();
        tablicaDnia.ZakonczPokazDnia();
        if(zapis&&!pokazWerdyktow&&BraxObozPlan.MoznaJesc(BraxObozPlan.Posilek.Kolacja)&&
            !BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Kolacja))
        {
            RozpocznijPodejscieDoPosilku(BraxObozPlan.Posilek.Kolacja);
            if(scenaDnia==Scena.DoStolu)return;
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
    void KameraDnia()
    {
        if(!gracz.view)return;
        if(scenaDnia==Scena.Ognisko){KameraOgniska();return;}
        var t=LigaDnia.Aktor(BraxObozPlan.Liga.zawodnik);if(!t)return;
        var bounds=new Bounds(t.position+Vector3.up*.9f*K,new Vector3(.9f,2f,.9f)*K);
        bool wspolny=scenaDnia==Scena.Odprawa||scenaDnia==Scena.Siadanie||scenaDnia==Scena.WstanieOdOgniska;
        if(wspolny)
        {
            for(int i=0;i<10;i++){var a=LigaDnia.Aktor(i);if(a)bounds.Encapsulate(new Bounds(a.position+Vector3.up*.9f*K,new Vector3(.9f,1.9f,.9f)*K));}
            bounds.Encapsulate(transform.position+Vector3.up*1.8f*K);
        }
        var pref=wspolny?-transform.forward+Vector3.up*.5f:-t.forward+Vector3.up*.4f;
        kadrDnia.Show(gracz,bounds,pref,null,.65f,2.4f*K,followHeading:!wspolny);
    }
}

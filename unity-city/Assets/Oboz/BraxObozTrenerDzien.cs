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
        DoOgniska, Siadanie, Ognisko, WstanieOdOgniska, DoDomkow, Zasypianie }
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
        // Spread the group over existing benches, preserving the original room.
        for(int i=0;i<n;i++)
        {
            int j=i*seats.Count/n;mealSeats[i]=seats[j];
            if(!mealSeats[i].miejsce||!mealSeats[i].wyjscie||!mealSeats[i].podanie)return BladDnia("Niepełne miejsce posiłku "+seats[j].numer);
        }
        posilekDnia=LigaDnia.GetComponentInChildren<BraxObozPosilek>(true);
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
                if(LigaDnia.KrokDojscia(dt)){LigaDnia.OddajSceneDnia();Etap(Scena.Swobodnie);}
                break;
            case Scena.DoAreny:
                if(LigaDnia.KrokDojscia(dt)){LigaDnia.OddajSceneDnia();arenaZebrana=true;Etap(Scena.Swobodnie);}
                break;
            case Scena.DoOgniska:
                bool grupa=LigaDnia.KrokDojscia(dt);
                bool trener=IdzTreneraDoOgniska(dt);
                if(grupa&&trener){Graj("Idle",true);Etap(Scena.Siadanie);}
                break;
            case Scena.Siadanie:
                LigaDnia.SiedzPrzyOgnisku(ogniskoDnia,Mathf.SmoothStep(0f,1f,czasSceny/1.5f),dt);
                if(czasSceny>=1.5f&&!rozmowy.Trwa){rozmowy.PrzyOgnisku();ogniskoMowa=true;Etap(Scena.Ognisko);}
                break;
            case Scena.Ognisko:
                LigaDnia.SiedzPrzyOgnisku(ogniskoDnia,1f,dt);GestRozmowy(dt);
                if(ogniskoMowa&&!rozmowy.Trwa){BraxObozPlan.ZakonczOgnisko();Etap(Scena.WstanieOdOgniska);}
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
        if(LigaDnia.ScenaDnia&&scenaDnia!=Scena.PrzyStole)KameraDnia();
    }
    void SwobodnyDzien(float dt)
    {
        if(BraxObozWalka.Trwa){ObchodTrenera(dt);return;}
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
        if(BraxObozPlan.OgniskoCzeka)
        {
            LigaDnia.ZatrzymajZajecia();LigaDnia.ZatrzymajWalkiDnia();poraDnia.Ustaw(21f,3f);
            var p=new Vector3[10];var q=new Quaternion[10];
            for(int i=0;i<10;i++){Rezerwuj(ogniskoDnia[i].miejsce);p[i]=ogniskoDnia[i].wyjscie.position;q[i]=ogniskoDnia[i].wyjscie.rotation;}
            if(LigaDnia.RozpocznijDojscie(p,q))Etap(Scena.DoOgniska);return;
        }
        if(BraxObozPlan.OgniskoZakonczone)
        {
            if(DrogaDoDomkow()){foreach(var b in lozkaDnia)Rezerwuj(b.miejsce);Etap(Scena.DoDomkow);}return;
        }
        if(BraxObozPlan.DzienUkonczony)
        {
            LigaDnia.ZatrzymajWalkiDnia();OznaczPuchar();poraDnia.Ustaw(18f);
            if(Time.time>przypomnienieDnia){przypomnienieDnia=Time.time+20f;BraxSport.Pokaz("KONIEC ZAJĘĆ · PODEJDŹ DO TABLICY I POTWIERDŹ WYNIKI DNIA",5f);}return;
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
    bool WyjscieZeStolowki()
    {
        var paths=new Vector3[10][];var q=new Quaternion[10];
        for(int i=0;i<10;i++)
        {
            var m=stolDnia[i];var koniec=m.podejscie.position+Vector3.right*((i-4.5f)*1.1f*K)+Vector3.back*2f*K;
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
    void KameraDnia()
    {
        if(!gracz.view)return;
        var t=LigaDnia.Aktor(BraxObozPlan.Liga.zawodnik);if(!t)return;
        var bounds=new Bounds(t.position+Vector3.up*.9f*K,new Vector3(.9f,2f,.9f)*K);
        bool wspolny=scenaDnia==Scena.Odprawa||scenaDnia==Scena.Siadanie||scenaDnia==Scena.Ognisko||scenaDnia==Scena.WstanieOdOgniska;
        if(wspolny)
        {
            for(int i=0;i<10;i++){var a=LigaDnia.Aktor(i);if(a)bounds.Encapsulate(new Bounds(a.position+Vector3.up*.9f*K,new Vector3(.9f,1.9f,.9f)*K));}
            bounds.Encapsulate(transform.position+Vector3.up*1.8f*K);
        }
        var pref=wspolny?-transform.forward+Vector3.up*.5f:-t.forward+Vector3.up*.4f;
        kadrDnia.Show(gracz,bounds,pref,null,.65f,2.4f*K,followHeading:!wspolny);
    }
}

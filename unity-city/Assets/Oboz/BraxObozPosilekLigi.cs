using System;
using System.Collections.Generic;
using UnityEngine;

// The day director brings the ten original actors to their measured places.
// This controller owns their seated pose, food interaction and real service
// until every used tray has returned to the kitchen.
public sealed partial class BraxObozPosilek
{
    Gosc[] goscieDnia;
    BraxObozMiejscePosilku[] miejscaDnia;
    BraxObozLiga ligaPosilku;
    BraxObozPlan.Posilek rodzajPosilku;
    bool[] zamowionoDnia,zapisanoDnia,sprzatnietoDnia;
    readonly Dictionary<Transform,bool> zastawaDnia=new Dictionary<Transform,bool>();
    int dostawaDnia=-1,sprzatanieDnia=-1,graczDnia,obozPosilku,dzienPosilku;
    float siadanieDnia,wspolnyStol;
    // Keep the completed counters until the next meal. The director can
    // release the seats between two samples of the Play Mode review.
    public int PodanoDnia { get; private set; }
    public int ZjedzonoDnia { get; private set; }
    public int SprzatnietoDnia { get; private set; }
    public bool PosilekAutomatyczny=>PosilekDniaTrwa;
    public bool PosilekDniaTrwa { get; private set; }
    public bool PosilekDniaSkonczony { get; private set; }
    public string BladPosilkuDnia { get; private set; }="";

    bool BladPosilku(string powod)
    {
        BladPosilkuDnia=powod;
        Debug.LogWarning("OBÓZ · posiłek wstrzymany: "+powod);
        BraxSport.Pokaz("POSIŁEK WSTRZYMANY · "+powod,5f);
        return false;
    }
    bool ZrodlaPosilku(out string blad)
    {
        blad="";
        if(!gracz||!gracz.ready||!obsluga||obsluga.stol!=this||!obsluga.Gotowa)
            blad="brak gotowego gracza lub obsługi stołówki";
        else if(!szablon||!pustyTalerz||!pustaSzklanka)
            blad="brak oryginalnej tacy, pustego talerza lub szklanki";
        else if(dania==null||dania.Length==0||napoje==null||napoje.Length==0)
            blad="brak źródłowych dań lub napojów";
        else
        {
            foreach(var p in dania)
                if(p==null||!p.model||!p.kes||p.wysokosc<=0f)
                {blad="brak modelu dania lub rzeczywistego kęsa";break;}
            if(blad.Length==0)foreach(var p in napoje)
                if(p==null||!p.model||p.wysokosc<=0f)
                {blad="brak źródłowego modelu napoju";break;}
        }
        // A missing thumbnail never substitutes or invalidates a real model.
        return blad.Length==0;
    }

    public bool RozpocznijPosilekDnia(BraxObozLiga liga,BraxObozPlan.Posilek typ,BraxObozMiejscePosilku[] przypisane)
    {
        if(PosilekDniaTrwa)return liga==ligaPosilku&&typ==rodzajPosilku&&BladPosilkuDnia.Length==0;
        BladPosilkuDnia="";PosilekDniaSkonczony=false;
        PodanoDnia=ZjedzonoDnia=SprzatnietoDnia=0;
        if(!BraxObozPlan.MoznaJesc(typ))return BladPosilku("plan dnia jeszcze nie dopuszcza tego posiłku");
        if(!liga||!liga.ScenaDnia||!liga.GrupaNaMiejscu)
            return BladPosilku("cała grupa musi najpierw dojść do stołówki");
        int n=BraxObozPlan.Liga.N;
        if(n!=BraxLigaTabela.Limit||BraxObozPlan.Liga.zawodnik<0||BraxObozPlan.Liga.zawodnik>=n||przypisane==null||przypisane.Length!=n||miejsca==null||sztucce==null)
            return BladPosilku("brak kompletu dziesięciu przypisanych miejsc");
        if(!ZrodlaPosilku(out var problem))return BladPosilku(problem);
        if(!obsluga.Wolna)return BladPosilku("obsługa musi zakończyć poprzedni powrót do kuchni");
        if(numer>=0)Wyczysc();
        var nowi=new Gosc[n];
        var numery=new HashSet<int>();
        for(int i=0;i<n;i++)
        {
            var m=przypisane[i];
            var motion=liga.RuchSceny(i);var visual=liga.ModelZawodnika(i);
            if(!m||!m.miejsce||m.miejsce.lie||!m.wyjscie||!m.podanie||!m.zastawa||
                m.numer<0||m.numer>=miejsca.Length||m.numer>=sztucce.Length||
                miejsca[m.numer]!=m.miejsce||!sztucce[m.numer]||!numery.Add(m.numer)||
                motion==null||!motion.Gotowy||!motion.MaNocleg||!visual)
                return BladPosilku("niekompletne miejsce lub szkielet: "+BraxLigaTabela.Imiona[i]);
            nowi[i]=new Gosc();
            if(!nowi[i].Usiadz(visual,m.miejsce.transform,sztucce[m.numer],BraxLigaTabela.Id[i],true))
                return BladPosilku("brak kości do jedzenia: "+BraxLigaTabela.Imiona[i]);
        }
        ligaPosilku=liga;rodzajPosilku=typ;miejscaDnia=(BraxObozMiejscePosilku[])przypisane.Clone();
        goscieDnia=nowi;zamowionoDnia=new bool[n];zapisanoDnia=new bool[n];sprzatnietoDnia=new bool[n];
        graczDnia=BraxObozPlan.Liga.zawodnik;obozPosilku=BraxObozPlan.Oboz;dzienPosilku=BraxObozPlan.Dzien;
        dostawaDnia=sprzatanieDnia=-1;siadanieDnia=wspolnyStol=0f;
        for(int i=0;i<n;i++)
        {
            // Rest is reset once on entry, never by the seated frame loop.
            liga.RuchSceny(i).PrzywrocSpoczynek();
            var z=miejscaDnia[i].zastawa;
            if(!zastawaDnia.ContainsKey(z)){zastawaDnia.Add(z,z.gameObject.activeSelf);z.gameObject.SetActive(false);}
            if(BraxObozPlan.PosilekZjedzony(i,typ))
            {
                // A saved real meal survives a reload. It is not credited
                // again, and the remaining athletes still receive theirs.
                zamowionoDnia[i]=zapisanoDnia[i]=sprzatnietoDnia[i]=true;
                nowi[i].podano=nowi[i].zjedzone=nowi[i].wypite=true;
                PodanoDnia++;ZjedzonoDnia++;SprzatnietoDnia++;
            }
        }
        brax=nowi[graczDnia];numer=miejscaDnia[graczDnia].numer;
        gracz.seat=miejscaDnia[graczDnia].miejsce;
        drugi=wDrodze=null;razem=menu=false;WyzerujKarte();WyzerujKadrPosilku();aktywny=this;
        PosilekDniaTrwa=true;return true;
    }

    void KrokPosilkuDnia()
    {
        if(!gracz||gracz.Paused||BladPosilkuDnia.Length>0)return;
        if(!ligaPosilku||!ligaPosilku.ScenaDnia||BraxObozPlan.Oboz!=obozPosilku||
            BraxObozPlan.Dzien!=dzienPosilku||BraxObozPlan.Liga.zawodnik!=graczDnia)
        {BladPosilku("zmieniono dzień, zawodnika lub kontrolę sceny");return;}
        if(!ZrodlaPosilku(out var problem)){BladPosilku(problem);return;}
        if(!BraxObozPlan.MoznaJesc(rodzajPosilku)||!miejscaDnia[graczDnia]||gracz.seat!=miejscaDnia[graczDnia].miejsce)
        {BladPosilku("utracono przydział posiłku lub miejsce gracza");return;}
        float dt=Time.deltaTime;
        siadanieDnia=Mathf.Min(1f,siadanieDnia+dt/.95f);
        for(int i=0;i<goscieDnia.Length;i++)
        {
            var motion=ligaPosilku.RuchSceny(i);
            if(!miejscaDnia[i]||!miejscaDnia[i].miejsce||motion==null||
                !motion.PozaOdpoczynku(miejscaDnia[i].miejsce,siadanieDnia,dt))
            {BladPosilku("utracono miejsce lub pozę: "+BraxLigaTabela.Imiona[i]);return;}
        }
        var rozmowy=ligaPosilku.Rozmowy;
        if(dostawaDnia>=0)
        {
            var g=goscieDnia[dostawaDnia];g.przejecie=obsluga.Przejecie;
            if(obsluga.Podano)
            {
                g.podano=true;g.przejecie=0f;PodanoDnia++;
                if(rozmowy)
                {
                    if(PodanoDnia==1)rozmowy.Personel("KUCHARKA",obsluga.transform,BraxObozCharaktery.Sytuacja.Podanie,dostawaDnia,(int)rodzajPosilku);
                    if(PodanoDnia==2||PodanoDnia==6)
                        rozmowy.PrzyStole(dzienPosilku,(int)rodzajPosilku,PodanoDnia==2?0:1);
                    if(PodanoDnia==goscieDnia.Length)rozmowy.ZakonczRozmowePrzyStole();
                }
                dostawaDnia=-1;
            }
        }
        if(sprzatanieDnia>=0&&obsluga.Odebrano&&obsluga.Wolna)
        {
            // The chef has already placed the real tray on the counter.
            // Release temporary copies there, not invisibly at the table.
            goscieDnia[sprzatanieDnia].Zwolnij();
            if(rozmowy&&SprzatnietoDnia==0)rozmowy.Personel("KUCHARKA",obsluga.transform,BraxObozCharaktery.Sytuacja.Sprzatanie,sprzatanieDnia,(int)rodzajPosilku);
            sprzatnietoDnia[sprzatanieDnia]=true;SprzatnietoDnia++;sprzatanieDnia=-1;
            if(rozmowy&&SprzatnietoDnia==4)rozmowy.PrzyStole(dzienPosilku,(int)rodzajPosilku,2);
        }
        // One shared start after the final physical hand-off. Offset the
        // first bite slightly so paired guests do not move in lockstep.
        bool wszyscyPrzyStole=PodanoDnia==goscieDnia.Length;
        if(wszyscyPrzyStole)wspolnyStol+=dt;
        for(int i=0;i<goscieDnia.Length;i++)
        {
            var g=goscieDnia[i];
            bool dialog=rozmowy&&rozmowy.PrzyStoleTrwa;
            g.Rozmowa(dialog&&rozmowy.MowiZawodnik==i,dialog&&rozmowy.Adresat==i);
            if(sprzatnietoDnia[i]){if(dialog)g.Pozuj();continue;}
            if(wszyscyPrzyStole&&g.podano&&!g.Zajety&&wspolnyStol>=.14f*((7*i)%goscieDnia.Length))
            {if(!g.zjedzone)g.Jedz();else if(!g.wypite)g.Pij();}
            g.Pozuj();
            if(!zapisanoDnia[i]&&g.podano&&g.zjedzone&&g.wypite)
            {
                if(!BraxObozPlan.ZjedzPosilek(i,rodzajPosilku)&&!BraxObozPlan.PosilekZjedzony(i,rodzajPosilku))
                {BladPosilku("plan nie przyjął zakończonego posiłku: "+BraxLigaTabela.Imiona[i]);return;}
                zapisanoDnia[i]=true;ZjedzonoDnia++;
            }
        }
        if(siadanieDnia>=1f&&obsluga.Wolna&&dostawaDnia<0&&sprzatanieDnia<0)
        {
            int doPodania=-1;
            for(int i=0;i<zamowionoDnia.Length;i++)
                if(!zamowionoDnia[i]){doPodania=i;break;}
            if(doPodania>=0)PodajPosilekDnia(doPodania);
            else if(ZjedzonoDnia==goscieDnia.Length)
            {
                for(int i=0;i<goscieDnia.Length;i++)
                {
                    if(!zapisanoDnia[i]||sprzatnietoDnia[i])continue;
                    var g=goscieDnia[i];var m=miejscaDnia[i];
                    if(!g.zestaw||!obsluga.Sprzatnij(g.lawka,g.zestaw,m.podanie))
                    {BladPosilku("nie można odebrać naczyń: "+BraxLigaTabela.Imiona[i]);return;}
                    g.PrzygotujSprzatanie();sprzatanieDnia=i;break;
                }
            }
        }
        PosilekDniaSkonczony=Array.TrueForAll(sprzatnietoDnia,x=>x)&&obsluga.Wolna&&
            BraxObozPlan.WszyscyPoPosilku(rodzajPosilku);
        KadrPosilkuDnia();
    }
    void PodajPosilekDnia(int i)
    {
        if(zamowionoDnia[i])return;
        var m=miejscaDnia[i];var g=goscieDnia[i];
        int przesuniecie=(dzienPosilku-1)*3+(int)rodzajPosilku;
        int jedzenie=(i+przesuniecie)%dania.Length;
        int picie=(i+przesuniecie)%napoje.Length;
        if(jedzenie<0||jedzenie>=dania.Length||picie<0||picie>=napoje.Length)
        {BladPosilku("wybrane danie lub napój nie są już dostępne");return;}
        var tray=Instantiate(szablon,transform,false);
        g.Przygotuj(tray,dania[jedzenie],napoje[picie],this);
        obsluga.Zamow(g.lawka,tray,m.podanie);
        if(obsluga.Wolna){g.Zwolnij();BladPosilku("obsługa nie przyjęła zamówienia");return;}
        zamowionoDnia[i]=true;dostawaDnia=i;
    }
    public void ZakonczPosilekDnia()
    {
        if(goscieDnia==null&&!PosilekDniaTrwa)return;
        if(ligaPosilku&&ligaPosilku.Rozmowy)ligaPosilku.Rozmowy.ZakonczRozmowePrzyStole();
        if(obsluga)obsluga.Anuluj();
        if(goscieDnia!=null)foreach(var g in goscieDnia)g?.Zwolnij();
        foreach(var para in zastawaDnia)if(para.Key)para.Key.gameObject.SetActive(para.Value);
        zastawaDnia.Clear();
        if(gracz&&miejscaDnia!=null&&graczDnia>=0&&graczDnia<miejscaDnia.Length&&
            miejscaDnia[graczDnia]&&gracz.seat==miejscaDnia[graczDnia].miejsce)gracz.seat=null;
        goscieDnia=null;miejscaDnia=null;ligaPosilku=null;
        zamowionoDnia=zapisanoDnia=sprzatnietoDnia=null;
        dostawaDnia=sprzatanieDnia=-1;brax=drugi=wDrodze=null;
        PosilekDniaTrwa=false;menu=razem=false;numer=-1;
        if(aktywny==this)aktywny=null;
        WyzerujKarte();WyzerujKadrPosilku();
    }
}

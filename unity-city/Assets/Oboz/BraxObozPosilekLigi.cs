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
    float siadanieDnia;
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
        if(!BraxObozPlan.MoznaJesc(typ))return BladPosilku("plan dnia jeszcze nie dopuszcza tego posiłku");
        if(!liga||!liga.ScenaDnia||!liga.GrupaNaMiejscu)
            return BladPosilku("cała grupa musi najpierw dojść do stołówki");
        int n=BraxObozPlan.Liga.N;
        if(n!=BraxLigaTabela.Limit||przypisane==null||przypisane.Length!=n||miejsca==null||sztucce==null)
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
        dostawaDnia=sprzatanieDnia=-1;siadanieDnia=0f;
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
            }
        }
        brax=nowi[graczDnia];numer=miejscaDnia[graczDnia].numer;
        gracz.seat=miejscaDnia[graczDnia].miejsce;
        drugi=wDrodze=null;menu=razem=false;WyzerujKarte();aktywny=this;
        PosilekDniaTrwa=true;return true;
    }

    void KrokPosilkuDnia()
    {
        if(!gracz||gracz.Paused||BladPosilkuDnia.Length>0)return;
        if(!ligaPosilku||!ligaPosilku.ScenaDnia||BraxObozPlan.Oboz!=obozPosilku||
            BraxObozPlan.Dzien!=dzienPosilku||BraxObozPlan.Liga.zawodnik!=graczDnia)
        {BladPosilku("zmieniono dzień, zawodnika lub kontrolę sceny");return;}
        if(!ZrodlaPosilku(out var problem)){BladPosilku(problem);return;}
        float dt=Time.deltaTime;
        siadanieDnia=Mathf.Min(1f,siadanieDnia+dt/.95f);
        for(int i=0;i<goscieDnia.Length;i++)
        {
            var motion=ligaPosilku.RuchSceny(i);
            if(!miejscaDnia[i]||!miejscaDnia[i].miejsce||motion==null||
                !motion.PozaOdpoczynku(miejscaDnia[i].miejsce,siadanieDnia,dt))
            {BladPosilku("utracono miejsce lub pozę: "+BraxLigaTabela.Imiona[i]);return;}
        }
        if(dostawaDnia>=0)
        {
            var g=goscieDnia[dostawaDnia];g.przejecie=obsluga.Przejecie;
            if(obsluga.Podano)
            {
                g.podano=true;g.przejecie=0f;
                if(ligaPosilku.Rozmowy)ligaPosilku.Rozmowy.Personel("KUCHARKA",obsluga.transform,BraxObozCharaktery.Sytuacja.Podanie,dostawaDnia);
                dostawaDnia=-1;
            }
        }
        if(sprzatanieDnia>=0&&obsluga.Odebrano&&obsluga.Wolna)
        {
            // The chef has already placed the real tray on the counter.
            // Release temporary copies there, not invisibly at the table.
            goscieDnia[sprzatanieDnia].Zwolnij();
            if(ligaPosilku.Rozmowy)ligaPosilku.Rozmowy.Personel("KUCHARKA",obsluga.transform,BraxObozCharaktery.Sytuacja.Sprzatanie,sprzatanieDnia);
            sprzatnietoDnia[sprzatanieDnia]=true;sprzatanieDnia=-1;
        }
        for(int i=0;i<goscieDnia.Length;i++)
        {
            var g=goscieDnia[i];
            if(sprzatnietoDnia[i])continue;
            if(i!=graczDnia&&g.podano&&!g.Zajety)
            {if(!g.zjedzone)g.Jedz();else if(!g.wypite)g.Pij();}
            g.Pozuj();
            if(!zapisanoDnia[i]&&g.podano&&g.zjedzone&&g.wypite)
            {
                if(!BraxObozPlan.ZjedzPosilek(i,rodzajPosilku)&&!BraxObozPlan.PosilekZjedzony(i,rodzajPosilku))
                {BladPosilku("plan nie przyjął zakończonego posiłku: "+BraxLigaTabela.Imiona[i]);return;}
                zapisanoDnia[i]=true;
            }
        }
        if(siadanieDnia>=1f&&obsluga.Wolna&&dostawaDnia<0&&sprzatanieDnia<0)
        {
            int doPodania=Array.FindIndex(zamowionoDnia,x=>!x);
            if(doPodania>=0)PodajPosilekDnia(doPodania);
            else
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
        var m=miejscaDnia[i];var g=goscieDnia[i];
        var tray=Instantiate(szablon,transform,false);
        int jedzenie=(i+(int)rodzajPosilku)%dania.Length;
        int picie=(i+(int)rodzajPosilku)%napoje.Length;
        g.Przygotuj(tray,dania[jedzenie],napoje[picie],this);
        obsluga.Zamow(g.lawka,tray,m.podanie);
        if(obsluga.Wolna){g.Zwolnij();BladPosilku("obsługa nie przyjęła zamówienia");return;}
        zamowionoDnia[i]=true;dostawaDnia=i;
    }
    void KadrPosilkuDnia()
    {
        if(!gracz.view||brax==null||!brax.lawka)return;
        var lawka=brax.lawka;float dt=Time.deltaTime;
        bool serwis=obsluga.Wydaje||obsluga.Sprzata;
        kadrPodania=Mathf.MoveTowards(kadrPodania,serwis?1f:0f,dt*1.9f);
        kadrKesa=Mathf.MoveTowards(kadrKesa,brax.Zajety&&!serwis?1f:0f,dt*1.16f);
        float blisko=Mathf.SmoothStep(0f,1f,kadrKesa),podaj=Mathf.SmoothStep(0f,1f,kadrPodania);
        var cel=lawka.position+K*(Vector3.up*(.45f+.16f*blisko)+lawka.forward*.38f);
        var obrys=new Bounds(cel,new Vector3(2f-.9f*blisko+.5f*podaj,1.8f-.7f*blisko,2.4f-1.3f*blisko)*K);
        kamera.Show(gracz,obrys,-lawka.right+lawka.forward*(.45f+.5f*blisko)+Vector3.up*.35f,lawka,.72f,(1.9f-.6f*blisko)*K);
    }
    public void ZakonczPosilekDnia()
    {
        if(goscieDnia==null&&!PosilekDniaTrwa)return;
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
        WyzerujKarte();kadrKesa=kadrPodania=0f;kamera.Reset();
    }
}

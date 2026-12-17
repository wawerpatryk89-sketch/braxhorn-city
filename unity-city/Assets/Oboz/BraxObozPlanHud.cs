using UnityEngine;

/// <summary>
/// OBÓZ — po dotknięciu ikony informacji lista zadań dnia z postępem,
/// forma na turniej, medale i punkty umiejętności. Zadania odhaczają się same (BraxObozPlan).
/// Liczy też trafienia w worek dla planu (BraxWorek.TrafionyPrzezGracza) — combo rozpoznaje po akcji Braxa z Areny.
/// </summary>
public sealed class BraxObozPlanHud : MonoBehaviour
{
    public BraxObozZawodnik zawodnik;
    public BraxObozWalka walka;
    bool otwarty,archiwum;
    int zakladka,kategoria=-1;
    readonly int[] kolejnosc=new int[BraxLigaTabela.Limit];
    readonly int[] rank=new int[BraxLigaTabela.Limit];
    readonly int[] suma=new int[BraxLigaTabela.Limit];
    Rect pigulka, panel;

    // BŁĄD do 1.12: komunikaty BraxSport.Pokaz (wynik minigry, „za mało energii”, „wyspany”, nowy cios) w obozie nie
    // miały kto rysować — panel powstawał dopiero po sparingu NPC. Teraz panel jest od startu sceny.
    void OnEnable() { BraxWorek.TrafionyPrzezGracza += Worek; BraxSport.UpewnijHud(); }
    void OnDisable() { BraxWorek.TrafionyPrzezGracza -= Worek; BraxObozPlan.ZapiszTeraz(); }
    void OnApplicationPause(bool pauza) { if (pauza) BraxObozPlan.ZapiszTeraz(); }
    void OnApplicationQuit() { BraxObozPlan.ZapiszTeraz(); }

    void Worek(BraxWorek w, bool kop)
    {
        // Ten sam kontakt płaci za trening i zasila licznik. Brak energii
        // lub trening próbny nie może przyznać postępu drugim odbiorcą.
        if (BraxMinigra.Trwa || !BraxStatystyki.Worek(kop)) return;
        BraxObozPlan.Worek(kop, zawodnik && zawodnik.Akcja == "COMBO");
    }

    /// <summary>Dotyk na pigułce / panelu planu (ekran, y w górę) — nie rusza joysticka ani kamery.</summary>
    public bool Zajmuje(Vector2 ekran) => isActiveAndEnabled && Widoczny && (BraxDotyk.W(ekran, pigulka) || otwarty && BraxDotyk.W(ekran, panel));

    bool Widoczny => !(BraxObozTrener.Rezyser&&BraxObozTrener.Rezyser.FilmDnia) && !BraxObozTablica.Otwarta && !BraxObozInstrukcja.Trwa &&
        !(zawodnik && zawodnik.gracz && (zawodnik.gracz.seat || zawodnik.gracz.ProwadzonyPrzezLige)) &&
        !(zawodnik && zawodnik.NaLinie) && !BraxObozWyscig.Trwa && !BraxObozBieznia.Trwa && !BraxMinigra.Trwa && !BraxObozCwiczenie.Trwa && !BraxObozWahadlo.Trwa && !(walka && walka.Aktywna) && !BraxEkranStartowy.Czeka;

    void OnGUI()
    {
        if (!Widoczny) { otwarty=false;return; }
        GUI.depth = 2;
        var sa = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.width, Screen.height);
        pigulka = new Rect(sa.x + s * .135f, sa.y + s * .03f, s * .085f, s * .085f);
        if (Event.current.type == EventType.Repaint)
        {
            BraxGui.Pigulka(pigulka, otwarty ? BraxGui.Panel : BraxGui.SzkloMocne);
            BraxGui.Kolo(pigulka.center,s*.034f,otwarty?BraxIkony.Wroc:BraxIkony.Info,BraxGui.Biel);
        }
        if (BraxDotyk.Klik(pigulka)) otwarty = !otwarty;
        if (!otwarty) { panel = new Rect(-1000, -1000, 0, 0); return; }

        float wPanelu=Mathf.Min(sa.width-.05f*s,1.12f*s);
        panel=new Rect(Mathf.Clamp(pigulka.x,sa.x+.01f*s,sa.xMax-wPanelu-.01f*s),pigulka.yMax+.014f*s,wPanelu,.846f*s);
        if(Event.current.type==EventType.Repaint)BraxGui.Zaokraglony(panel,.03f*s,BraxGui.Panel);
        for(int i=0;i<3;i++)
        {
            var tab=new Rect(panel.x+.022f*s+i*(panel.width-.04f*s)/3f,panel.y+.014f*s,(panel.width-.07f*s)/3f,.071f*s);
            if(Klawisz(tab,i==0?"PLAN":i==1?"WYNIKI":"SKŁAD",s,i==zakladka))zakladka=i;
        }
        if(zakladka==1){Wyniki(s);return;}
        if(zakladka==2){Sklad(s);return;}
        if (Event.current.type != EventType.Repaint) return;

        var st = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleLeft);
        var maly = BraxGui.Styl(Mathf.RoundToInt(s * .024f), false, TextAnchor.MiddleLeft);
        float x = panel.x + s * .03f, w = panel.width - s * .06f, y = panel.y + s * .104f;
        BraxGui.Napis(new Rect(x, y, w, s * .05f), "OBÓZ NR " + BraxObozPlan.Oboz + " · DZIEŃ " + BraxObozPlan.Dzien + " Z " + BraxObozPlan.DniObozu +
            (BraxObozPlan.DzienSparingu ? " · SPARINGI "+BraxObozPlan.SparingiDzis+"/"+BraxObozPlan.WymaganeSparingi : ""), st, BraxGui.Akcent);
        y += s * .065f;
        if (BraxObozPlan.DzienTurniejowy)
        {
            BraxGui.Napis(new Rect(x, y, w, s * .05f), BraxObozPlan.NastepnaWalka, st, BraxGui.Biel);
            y += s * .05f;
            BraxGui.Napis(new Rect(x, y, w, s * .045f), BraxObozPlan.TurniejRozegrany ? "Tablica → kolacja → nocne ognisko → sen. Wyniki zostaną w historii."
                : "do dwóch wygranych rund · zdrowie na start " + BraxObozPlan.ZdrowieNaTurniej.ToString("0") + " (forma " + Mathf.RoundToInt(BraxObozPlan.Forma * 100f) + "%)", maly, BraxGui.Szary);
            y += s * .065f;
        }
        else
        {
            var t = BraxObozPlan.Liga;
            bool znaleziono=false;
            for (int j = 0; j < BraxObozPlan.ZajeciaWymagane; j++)
            {
                var p = t.ZadanieDnia(t.zawodnik, BraxObozPlan.Dzien, j);
                bool ok = t.UkonczylProbe(t.zawodnik, p, BraxObozPlan.Dzien);
                bool teraz=!ok&&!znaleziono&&BraxObozPlan.MoznaZapisacProbe(t.zawodnik,p);
                if(teraz)znaleziono=true;
                float r = s * .016f;
                BraxGui.Kolo(new Vector2(x + r, y + s * .024f), r, BraxIkony.Kolo, ok ? BraxGui.Akcent : new Color(1f, 1f, 1f, .25f));
                BraxGui.Napis(new Rect(x + r * 3f, y, w * .51f, s * .048f), (j + 1) + ". " + BraxLigaTabela.Nazwy[(int)p].Split('·')[0].Trim(), st, ok ? BraxGui.Akcent : BraxGui.Biel);
                BraxGui.Napis(new Rect(x + w * .54f, y, w * .46f, s * .048f), (teraz?"TERAZ · ":"")+BraxObozPlan.PostepProby(t.zawodnik, p), maly, teraz?BraxGui.Akcent:BraxGui.Szary);
                y += s * .054f;
            }
            BraxGui.Napis(new Rect(x, y, w, s * .048f), "SPARINGI " + BraxObozPlan.SparingiDzis + "/2 · " +
                (BraxObozPlan.NastepnySparing >= 0 ? "NASTĘPNY: " + t.Imie(BraxObozPlan.NastepnySparing) : "UKOŃCZONE"), maly, BraxGui.Biel);
            y += s * .054f;
        }
        y += s * .01f;
        BraxGui.Napis(new Rect(x, y, w, s * .045f), "FORMA " + Mathf.RoundToInt(BraxObozPlan.Forma * 100f) + "% · " +
            (BraxObozPlan.Liga.KazdyZKazdym ? "KAŻDY Z KAŻDYM · D6 – 5 WALK · D7 – 4 WALKI" : "D6: 2 GRUPY PO 5 · D7: FINAŁY I MIEJSCA"), maly, BraxGui.Szary);
        y += s * .045f;
        BraxGui.Napis(new Rect(x, y, w, s * .045f), "MEDALE: ZŁOTO " + BraxObozPlan.Zlote + " · SREBRO " + BraxObozPlan.Srebrne + " · BRĄZ "+BraxObozPlan.Brazowe+" · UMIEJĘTNOŚCI " + BraxObozPlan.PunktyUmiejetnosci, maly, BraxGui.Szary);
        y += s * .045f;
        BraxGui.Napis(new Rect(x, y, w, s * .045f),BraxObozPlan.EtapDnia,maly,BraxGui.Akcent);
        if(!BraxObozPlan.DzienTurniejowy)
        {
            var opis=BraxGui.Styl(Mathf.RoundToInt(s*.024f),false,TextAnchor.UpperLeft,true);
            BraxGui.Napis(new Rect(x,panel.yMax-.118f*s,w,.106f*s),"POSIŁKI · " + Posilek(BraxObozPlan.Posilek.Sniadanie, "ŚNIADANIE") + " · " + Posilek(BraxObozPlan.Posilek.Obiad, "OBIAD") + " · " + Posilek(BraxObozPlan.Posilek.Kolacja, "KOLACJA"),opis,BraxGui.Akcent);
        }
        else
        {
            var t=BraxObozPlan.Liga;
            t.PrzygotujTurniej();
            int j = 0;
            foreach (var mecz in t.terminarzTurnieju)
            {
                if (t.KazdyZKazdym && mecz.dzien!=BraxObozPlan.Dzien) continue;
                if (mecz.zawodnikA != t.zawodnik && mecz.zawodnikB != t.zawodnik) continue;
                int n = mecz.zawodnikA == t.zawodnik ? mecz.zawodnikB : mecz.zawodnikA;
                int a = mecz.zawodnikA == t.zawodnik ? mecz.rundyA : mecz.rundyB;
                int b = mecz.zawodnikA == t.zawodnik ? mecz.rundyB : mecz.rundyA;
                string opis = !mecz.rozegrany ? "—" : a == b ? "REMIS" : a > b ? "WYGRANA" : "PORAŻKA";
                BraxGui.Napis(new Rect(x + (j % 2) * w * .5f, y + s * (.06f + .056f * (j / 2)), w * .49f, .052f * s),
                    "D" + mecz.dzien + "  " + t.Imie(n) + "   " + opis, maly, mecz.rozegrany && a > b ? BraxGui.Akcent : BraxGui.Biel);
                j++;
            }
            if (t.formatTurnieju == 1) BraxGui.Napis(new Rect(x, y + s * .06f, w, .1f * s), "WZNOWIONY TURNIEJ · POPRZEDNI TERMINARZ", maly, BraxGui.Szary);
        }
    }

    static string Posilek(BraxObozPlan.Posilek typ, string nazwa) =>
        (BraxObozPlan.PosilekZjedzony(BraxObozPlan.Liga.zawodnik, typ) ? "✓ " : "") + nazwa;

    static bool Klawisz(Rect r,string napis,float s,bool aktywny=false)
    {
        if(Event.current.type==EventType.Repaint)
        {
            BraxGui.Pigulka(r,aktywny?BraxGui.AkcentCiemny:BraxGui.SzkloMocne);
            BraxGui.Napis(r,napis,BraxGui.Styl(Mathf.RoundToInt(.026f*s),true,TextAnchor.MiddleCenter),aktywny?BraxGui.Akcent:BraxGui.Biel);
        }
        return BraxDotyk.Klik(r);
    }
    void Wiersz(float x,float y,float w,string tekst,float s,bool wyroznij=false)
    {
        if(Event.current.type!=EventType.Repaint)return;
        BraxGui.Napis(new Rect(panel.x+panel.width*x,panel.y+y*s,panel.width*w,.052f*s),tekst,
            BraxGui.Styl(Mathf.RoundToInt(.024f*s),wyroznij,TextAnchor.MiddleLeft),wyroznij?BraxGui.Akcent:BraxGui.Biel);
    }
    void Wyniki(float s)
    {
        var stara=BraxObozPlan.Poprzednia;
        if(stara==null)archiwum=false;
        var t=archiwum?stara:BraxObozPlan.Liga;
        int ilosc=BraxLigaTabela.Nazwy.Length;
        float y=panel.y+.1f*s;
        if(Klawisz(new Rect(panel.x+.02f*s,y,.10f*s,.07f*s),"‹",s))kategoria=kategoria<0?ilosc-1:kategoria-1;
        if(Klawisz(new Rect(panel.xMax-.12f*s,y,.10f*s,.07f*s),"›",s))kategoria=kategoria==ilosc-1?-1:kategoria+1;
        if(Klawisz(new Rect(panel.x+.13f*s,y,panel.width-.26f*s,.07f*s),kategoria<0?"KLASYFIKACJA OGÓLNA":BraxLigaTabela.Nazwy[kategoria],s,true))
            kategoria=kategoria<0?ilosc-1:-1;
        if(stara!=null&&Klawisz(new Rect(panel.xMax-.30f*s,panel.yMax-.082f*s,.28f*s,.066f*s),archiwum?"WRÓĆ":"POPRZEDNI",s))archiwum=!archiwum;
        if(Event.current.type!=EventType.Repaint)return;
        var p=(BraxLigaTabela.Proba)kategoria;
        bool ogolna=kategoria<0;
        Wiersz(.035f,.176f,.45f,"OBÓZ "+t.edycja+"    /    ZAWODNIK",s,true);
        Wiersz(.43f,.176f,.35f,ogolna?"TRENING + WALKI":p==BraxLigaTabela.Proba.Walki?"W – R – P":"WYNIK",s,true);
        Wiersz(.855f,.176f,.13f,"PKT",s,true);
        for(int i=0;i<t.N;i++)
        {
            kolejnosc[i]=i;suma[i]=ogolna?t.Suma(i):t.Punkty(i,p);
            rank[i]=ogolna?t.Generalna(i):t.Miejsce(i,p);
            int j=i;
            while(j>0 && rank[i]>0 && (rank[kolejnosc[j-1]]==0||rank[kolejnosc[j-1]]>rank[i]))
            {kolejnosc[j]=kolejnosc[j-1];j--;}
            kolejnosc[j]=i;
        }
        for(int j=0;j<t.N;j++)
        {
            int i=kolejnosc[j];float r=.223f+.047f*j;
            bool ty=i==t.zawodnik;
            Wiersz(.035f,r,.37f,(rank[i]==0?"—":rank[i]+".")+"    "+t.Imie(i)+(ty?"  · TY":""),s,ty);
            int walki=t.Punkty(i,BraxLigaTabela.Proba.Walki);
            Wiersz(.43f,r,.40f,ogolna?(suma[i]-walki)+" + "+walki:t.Opis(i,p),s,ty);
            Wiersz(.855f,r,.125f,suma[i].ToString(),s,ty||rank[i]==1);
        }
        Wiersz(.035f,.714f,.94f,p==BraxLigaTabela.Proba.Sparing?"Codziennie po zadaniach całej dziesiątki · 2 sparingi":
            p==BraxLigaTabela.Proba.Walki?"Punkty, bilans rund, wygrane, numer rozstawienia.":"Najlepsza próba · "+t.N+"–1 pkt za miejsce · turniej ×5",s);
        Wiersz(.035f,.764f,.67f,"Wynik dopiero po ukończonej próbie lub walce",s);
    }
    void Sklad(float s)
    {
        var t=BraxObozPlan.Liga;
        var liga=walka?walka.liga:null;
        bool mozna=liga && liga.Wolni&&!BraxObozPlan.DzienTurniejowy;
        Wiersz(.04f,.098f,.45f,"ZAWODNIK LIGI",s,true);
        Wiersz(.53f,.098f,.44f,"PARTNER ĆWICZEŃ",s,true);
        for(int i=0;i<t.N;i++)
        {
            float y=.155f+i*.054f;
            Wiersz(.04f,y,.40f,BraxLigaTabela.Imiona[i],s,i==t.zawodnik||i==t.partner);
            if(Klawisz(new Rect(panel.x+panel.width*.44f,panel.y+y*s,panel.width*.21f,.050f*s),i==t.zawodnik?"TY":BraxObozPlan.MoznaWybrac?"GRAJ":"—",s,i==t.zawodnik)
                &&mozna&&BraxObozPlan.MoznaWybrac)liga.Wybierz(i,true);
            if(Klawisz(new Rect(panel.x+panel.width*.67f,panel.y+y*s,panel.width*.30f,.050f*s),i==t.partner?"RYWAL":mozna&&i!=t.zawodnik?"WYBIERZ":"—",s,i==t.partner)&&mozna)liga.Wybierz(i,false);
        }
        Wiersz(.04f,.722f,.93f,BraxObozPlan.DzienTurniejowy?"Pary turniejowe ustala terminarz.":mozna?"Wybór gracza do pierwszego wyniku.":"Poczekaj na zakończenie aktywności.",s);
        Wiersz(.04f,.771f,.93f,"Pary sparingów i turnieju wynikają z terminarza.",s);
    }
}

// Each active exercise keeps its own touch zones. Instruction text is opt-in.
public static class BraxObozPodpowiedzi
{
    static MonoBehaviour zajecie;
    static int ostatnia;
    static bool otwarte;
    public static bool Widoczne=>BraxMinigra.Dobiera||(otwarte&&zajecie&&Time.frameCount-ostatnia<=1);
    static Rect Pole()
    {
        var r=BraxGui.BezpiecznyProstokat();
        float s=Mathf.Min(r.width,r.height);
        return new Rect(r.xMax-.105f*s,r.yMin+.36f*s,.084f*s,.084f*s);
    }
    public static bool Dotyk(Vector2 p)=>zajecie&&Time.frameCount-ostatnia<=1&&BraxDotyk.W(p,Pole());
    public static void Rysuj(MonoBehaviour kto)
    {
        if(zajecie!=kto||Time.frameCount-ostatnia>1)otwarte=false;
        zajecie=kto;ostatnia=Time.frameCount;
        var r=Pole();
        BraxGui.Pigulka(r,BraxGui.Panel);
        BraxGui.Kolo(r.center,r.height*.40f,otwarte?BraxIkony.Wroc:BraxIkony.Info,BraxGui.Biel);
        if(BraxDotyk.Klik(r))otwarte=!otwarte;
    }
    public static void Tekst(Rect r,string t,GUIStyle styl,Color kolor)
    {
        if(Widoczne)BraxGui.Napis(r,t,styl,kolor);
    }
    public static void Klawisz(Rect r,string t,GUIStyle styl,Color kolor)
    {
        if(Widoczne){BraxGui.Napis(r,t,styl,kolor);return;}
        float a=Mathf.Min(r.width,r.height)*.34f;
        if(t=="STOP")
        {
            BraxGui.Prostokat(new Rect(r.center.x-a*.6f,r.center.y-a*.6f,a*1.2f,a*1.2f),BraxGui.Trafienie);
            return;
        }
        bool wroc=t=="PRZERWIJ"||t=="WYJDŹ"||t=="ZAKOŃCZ"||t=="WRÓĆ";
        bool strzalka=t.Contains("SKOCZ")||t.Contains("PODCIĄG")||t.Contains("OPUŚĆ")||t=="DÓŁ"||
            t=="< LEWO"||t=="PRAWO >"||t.StartsWith("UNIK")||t=="START";
        bool piesc=t.Contains("PROSTY")||t=="UDERZ"||t=="CIOS";
        bool but=t.Contains("KICK")||t=="LEWY"||t=="PRAWY";
        var ikona=wroc?BraxIkony.Wroc:strzalka?BraxIkony.Skok:piesc?BraxIkony.Piesc:but?BraxIkony.But:
            t=="MONITOR"?BraxIkony.Slupki:t=="ZAWODNIK"?BraxIkony.Aparat:
            t.StartsWith("TRYB")?BraxIkony.Zebatka:t=="SPARING"?BraxIkony.Piesc:
            t=="TRENING"?BraxIkony.But:t=="JESZCZE RAZ"?BraxIkony.Pierscien:BraxIkony.Dlon;
        float kat=t=="< LEWO"||t=="UNIK L"?-90f:t=="PRAWO >"||t=="UNIK P"||t=="START"?90f:
            t=="DÓŁ"||t.Contains("OPUŚĆ")?180f:0f;
        var matrix=GUI.matrix;
        if(kat!=0f)GUIUtility.RotateAroundPivot(kat,r.center);
        BraxGui.Kolo(r.center,a,ikona,GUI.enabled?kolor:BraxGui.Szary);
        GUI.matrix=matrix;
        if(t.Contains("PROSTY")||t.Contains("KICK"))
            BraxGui.Kolo(r.center+new Vector2(a*1.25f,t.Contains("LOW")||t.Contains("PRAWY PROSTY")?a*.55f:-a*.55f),a*.22f,BraxIkony.Kolo,BraxGui.Akcent);
    }
}

using System;
using UnityEngine;

/// <summary>
/// BRAXHORN — minigry treningu w obozie (właściciel 30.11, 23:29: „zrób jakieś zadania, żeby tam było co robić”).
/// Trzy rodzaje, każdy 20–40 s, sterowanie dużymi przyciskami (palec na telefonie, mysz na komputerze):
///  • RYTM — wskaźnik chodzi po pasku, „TERAZ” w zielonym polu (worek, skakanka, liny, skoki, drabinka, drążki);
///  • SIŁA — jak najwięcej uderzeń w przycisk w 6 s (opony, sanie, bale, lina, przeciąganie);
///  • REFLEKS — trener pokazuje LEWO / PRAWO / DÓŁ / CIOS, trzeba trafić, zanim czas minie (gruszki, wahadło);
///  • TARCZE — jeden z czterech przycisków świeci przez pełne 3 sekundy. W tym czasie należy raz trafić
///    właściwym ciosem w tarczę. Pomyłkę można poprawić; następne polecenie zaczyna się po upływie okna.
/// Wynik 0–1 trafia do zwrotki, stanowisko zamienia go na statystyki (BraxStatystyki).
/// </summary>
public sealed class BraxMinigra : MonoBehaviour
{
    public enum Rodzaj { Rytm, Sila, Refleks, Tarcze, Seria, Trasa, Dobor }

    static BraxMinigra instancja;
    public static bool Trwa => instancja && instancja.aktywna;
    public static string Tytul => instancja ? instancja.tytul ?? "" : "";
    // 1.12 wieczór: sceny treningu (BraxObozTarcze — Nyxa trzyma łapy, BraxObozLina — wspinaczka) słuchają minigry
    // i pokazują ruch postaci; w trybie Kompakt panel jest u góry, przyciski na dole — środek ekranu widać.
    public static event Action<Rodzaj, string> Rozpoczeta;
    public static event Action<int> Wolanie;                 // REFLEKS: nowe polecenie trenera (0 LEWO, 1 PRAWO, 2 DÓŁ, 3 CIOS)
    public static event Action<int, int, bool> Odpowiedz;    // REFLEKS: polecenie, wybór gracza (−1 = za wolno), trafienie
    public static event Action<float> Postep;                // SIŁA / RYTM: postęp 0–1 po każdym naciśnięciu
    public static event Action<float> Zakonczona;            // wynik 0–1; −1 = przerwana
    public static event Action<int, int> Kombinacja;
    public static event Action<int, int, bool> Cios;         // TARCZE: krok (0/1), wybór gracza (typ, −1 = za wolno), zgodny z wołaniem
    public static bool Kompakt;

    Rodzaj rodzaj; string tytul; Action<float> koniec; bool aktywna;
    BraxGymPlayer gracz;
    int proby, trafione, cel; float poczatek, okno, faza, strefa = .22f, nastepny;
    int polecenie = -1; string komunikat = ""; float komunikatDo;
    static readonly string[] Polecenia = { "< LEWO", "PRAWO >", "DÓŁ", "CIOS" };
    static readonly System.Random los = new System.Random();
    // Four original strikes: two hands and two legs, three trials each.
    readonly int[] kolejnoscTarcz = new int[12];
    void LosujTarcze()
    {
        var available=new System.Collections.Generic.List<int>();
        for(int i=0;i<BraxObozTarcze.LiczbaCiosow;i++)if(tarcze&&tarcze.DostepnyCios(i))available.Add(i);
        if(available.Count==0)return;
        for(int i=0;i<kolejnoscTarcz.Length;i++)kolejnoscTarcz[i]=available[i%available.Count];
        for(int i=kolejnoscTarcz.Length-1;i>0;i--)
        {
            int j=los.Next(i+1);int a=kolejnoscTarcz[i];kolejnoscTarcz[i]=kolejnoscTarcz[j];kolejnoscTarcz[j]=a;
        }
    }
    static readonly string[] NazwyCiosow = {
        "LEWY PROSTY","PRAWY PROSTY","PRAWY HIGH KICK","PRAWY LOW KICK"
    };
    readonly int[] kombo = new int[2]; int krok = -1;
    BraxObozTarcze tarcze;
    bool czekaNaCios,trafienieOkna;
    public const float SekundyPoleceniaTarcz=3f;
    int wybranyCios = -1;
    public static bool TarczeTrwaja => Trwa && instancja.rodzaj == Rodzaj.Tarcze;
    public static int ProbaTarcz => TarczeTrwaja ? instancja.proby : -1;
#if UNITY_EDITOR
    public static bool CiosKontroli()
    {
        if(!TarczeTrwaja||instancja.krok<0||instancja.czekaNaCios||instancja.trafienieOkna)return false;
        instancja.WybierzCios(instancja.kombo[instancja.krok]);
        return instancja.czekaNaCios;
    }
#endif

    public static void PodepnijTarcze(BraxObozTarcze scena)
    {
        if (instancja && instancja.aktywna && instancja.rodzaj == Rodzaj.Tarcze)
            instancja.tarcze = scena;
    }

    public static void RozliczTarcze(BraxObozTarcze scena, bool trafienie, int proba)
    {
        if (!instancja || !instancja.aktywna || instancja.tarcze != scena || !instancja.czekaNaCios ||
            proba!=instancja.proby || Time.unscaledTime>=instancja.nastepny || instancja.trafienieOkna) return;
        instancja.OcenCios(trafienie && instancja.krok >= 0 && instancja.wybranyCios == instancja.kombo[instancja.krok]);
    }

    public static void Rozpocznij(Rodzaj rodzaj, string tytul, Action<float> koniec)
    {
        if (!instancja)
        {
            instancja = FindAnyObjectByType<BraxMinigra>();
            if (!instancja) instancja = new GameObject("BRAXHORN · minigra treningu").AddComponent<BraxMinigra>();
        }
        instancja.Start2(rodzaj, tytul, koniec);
    }

    public static bool TrasaTrwa => Trwa && instancja.rodzaj==Rodzaj.Trasa;
    Transform stacjaTrasy;
    Vector3[] trasa;
    float czasTrasy,limitTrasy;
    bool skokiNaSkrzynie, przeskoczonyPlotek, wybicie, lot;
    public static void StartSkoku()
    {
        if(TrasaTrwa && instancja.skokiNaSkrzynie){instancja.wybicie=true;instancja.lot=false;}
    }
    Vector3 poprzedniKrok;
    Vector3 PozycjaNaTorze => Quaternion.Inverse(stacjaTrasy.rotation) *
        (gracz.transform.position-stacjaTrasy.position)/BraxObozZawodnik.K;
    public static void RozpocznijTrase(Transform stacja,string nazwa,Vector3[] punkty,bool skrzynie,Action<float> zakoncz)
    {
        Rozpocznij(Rodzaj.Trasa,nazwa,zakoncz);
        instancja.stacjaTrasy=stacja;instancja.trasa=punkty;instancja.cel=punkty.Length*2;
        instancja.czasTrasy=0f;instancja.limitTrasy=skrzynie?60f:45f;instancja.skokiNaSkrzynie=skrzynie;
        instancja.wybicie=instancja.lot=instancja.przeskoczonyPlotek=false;
        if(instancja.gracz)instancja.poprzedniKrok=instancja.PozycjaNaTorze;
    }
    Vector3 CelTrasy => stacjaTrasy.position+stacjaTrasy.rotation*(trasa[proby%trasa.Length]*BraxObozZawodnik.K);
    void KrokTrasy()
    {
        if(!gracz || !stacjaTrasy){Przerwij();return;}
        czasTrasy+=Time.deltaTime;
        if(czasTrasy>=limitTrasy){Zakoncz();return;}
        if(Input.GetKeyDown(KeyCode.Space))gracz.SkoczNaTorze();
        Vector3 krok=PozycjaNaTorze;
        int punkt=proby%trasa.Length;
        if(!skokiNaSkrzynie && punkt>=5)
        {
            // Generator drabinka_i_plotki places five bars along X. Return along
            // this lane in descending X and test the capsule sole at the bar.
            int numer=trasa.Length-1-punkt;
            float x=-3.6f+1.8f*numer;
            if(poprzedniKrok.x>=x && krok.x<x)
            {
                float t=Mathf.InverseLerp(poprzedniKrok.x,krok.x,x);
                Vector3 przeciecie=Vector3.Lerp(poprzedniKrok,krok,t);
                float szczyt=.075f+.3f+.05f*(numer%3)+.02f;
                przeskoczonyPlotek=!gracz.body.isGrounded && przeciecie.y>=szczyt &&
                    Mathf.Abs(przeciecie.z-2.4f)<=.45f;
            }
        }
        poprzedniKrok=krok;
        if(!skokiNaSkrzynie && punkt>=5 && !przeskoczonyPlotek)return;
        Vector3 d=gracz.transform.position-CelTrasy;
        // Jump input can arrive before the controller has left the ground.
        // Consume the landing only after an airborne frame, even on a miss.
        if(wybicie && !gracz.body.isGrounded)lot=true;
        bool ladowanie=skokiNaSkrzynie && gracz.body.isGrounded && lot && wybicie;
        if(ladowanie)wybicie=lot=false;
        if(skokiNaSkrzynie && trasa[punkt].y>.20f && !ladowanie)return;
        float promien=skokiNaSkrzynie?.29f:.55f;
        if(d.x*d.x+d.z*d.z>Mathf.Pow(promien*BraxObozZawodnik.K,2f))return;
        if(skokiNaSkrzynie && (!gracz.body.isGrounded || Mathf.Abs(d.y)>.15f*BraxObozZawodnik.K))return;
        przeskoczonyPlotek=false;
        proby++;trafione++;
        if(proby==cel)Zakoncz();
    }
    static Rect PrzerwijTraseRect()
    {
        var safe=BraxGui.BezpiecznyProstokat();float s=Mathf.Min(Screen.width,Screen.height);
        return new Rect(safe.xMax-s*.44f,safe.yMin+s*.02f,s*.25f,s*.08f);
    }
    static Rect SkokTrasyRect()
    {
        var safe=BraxGui.BezpiecznyProstokat();float s=Mathf.Min(Screen.width,Screen.height);
        return new Rect(safe.xMax-s*.34f,safe.yMax-s*.19f,s*.31f,s*.15f);
    }
    public static bool DotykTrasy(Vector2 p)=>TrasaTrwa && (BraxDotyk.W(p,PrzerwijTraseRect()) || BraxDotyk.W(p,SkokTrasyRect()));
    void RysujTrase(float s)
    {
        if(!gracz || !gracz.view || !stacjaTrasy)return;
        var safe=BraxGui.BezpiecznyProstokat();
        var styl=BraxGui.Styl(Mathf.RoundToInt(s*.034f),true,TextAnchor.MiddleCenter);
        var naglowek=new Rect(Mathf.Min(safe.center.x-s*.5f,safe.xMax-s*1.46f),safe.yMin+s*.02f,s,s*.1f);
        if(BraxObozPodpowiedzi.Widoczne)BraxGui.Pigulka(naglowek,BraxGui.Panel);
        BraxObozPodpowiedzi.Tekst(naglowek,tytul+" · "+trafione+"/"+cel+" · "+Mathf.CeilToInt(limitTrasy-czasTrasy)+" s",styl,BraxGui.Biel);
        int krok=proby%trasa.Length;
        string celKroku=skokiNaSkrzynie ? (trasa[krok].y>.2f?"SKOCZ NA WSKAZANĄ SKRZYNIĘ":"WRÓĆ NA MATĘ") :
            krok<5?"PRZEBIEGNIJ PRZEZ KOLEJNE POLA":"PRZESKOCZ PŁOTEK I TRAF W POLE";
        var opis=new Rect(naglowek.x,naglowek.yMax,naglowek.width,s*.055f);
        if(BraxObozPodpowiedzi.Widoczne)BraxGui.Pigulka(opis,BraxGui.Ciemny);
        BraxObozPodpowiedzi.Tekst(opis,celKroku,BraxGui.Styl(Mathf.RoundToInt(s*.026f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        Vector3 ekran=gracz.view.WorldToScreenPoint(CelTrasy+Vector3.up*.12f);
        float x=ekran.z>0f?ekran.x:(ekran.x<Screen.width*.5f?safe.xMax:safe.xMin);
        x=Mathf.Clamp(x,safe.xMin+s*.1f,safe.xMax-s*.1f);
        float y=Mathf.Clamp(Screen.height-ekran.y,safe.yMin+s*.22f,safe.yMax-s*.22f);
        var znak=new Rect(x-s*.08f,y-s*.038f,s*.16f,s*.076f);
        BraxGui.Pigulka(znak,BraxGui.AkcentCiemny);
        BraxObozPodpowiedzi.Tekst(znak,(proby+1).ToString(),styl,Color.white);
        if(Przycisk(SkokTrasyRect(),"SKOCZ",BraxGui.Ciemny,s))gracz.SkoczNaTorze();
        if(Przycisk(PrzerwijTraseRect(),"PRZERWIJ",BraxGui.Ciemny,s,.028f))Przerwij();
    }
    BraxObozTrainingStation stanowiskoWyboru;
    int wybrany;
    string poprzedniaProba;
    public static bool Dobiera=>Trwa && instancja.rodzaj==Rodzaj.Dobor;
    public static void Dobierz(BraxObozTrainingStation st,string ruch,int bliski,string wynik=null)
    {
        if(Trwa||!st)return;
        Rozpocznij(Rodzaj.Dobor,ruch,null);
        var gra=instancja;
        gra.stanowiskoWyboru=st;
        gra.poprzedniaProba=wynik;
        if(wynik!=null || ruch=="HANTLE" || ruch=="KETTLEBELL")
            gra.wybrany=Mathf.Clamp(bliski,0,BraxObozObciazenie.Opcje(ruch)-1);
        else
        {
            gra.wybrany=0;
            for(int i=0;i<BraxObozObciazenie.Opcje(ruch);i++)
            {
                var op=st.Opcja(i);
                if(op.Wysilek<=.80f && BraxStatystyki.MaEnergie(op.Koszt))gra.wybrany=i;
            }
        }
    }
    void ZamknijWybor()
    {
        stanowiskoWyboru=null;
        aktywna=false;
        poprzedniaProba=null;
    }
    void RysujWybor()
    {
        var st=stanowiskoWyboru;
        if(!st||!st.isActiveAndEnabled){ZamknijWybor();return;}
        Rect safe=BraxGui.BezpiecznyProstokat();
        float s=Mathf.Min(safe.height,safe.width/1.18f);
        Rect R(float x,float y,float w,float h)=>new Rect(safe.center.x+s*(x-.55f),safe.center.y+s*(y-.4f),w*s,h*s);
        void Tekst(float y,float font,string text,Color color)
        {
            var styl=BraxGui.Styl(Mathf.RoundToInt(font*s),true,TextAnchor.MiddleCenter);
            BraxObozPodpowiedzi.Tekst(R(.025f,y,1.05f,font*1.55f),text,styl,color);
        }
        BraxGui.Prostokat(safe,BraxGui.Ciemny);
        BraxGui.Zaokraglony(R(0,0,1.1f,.80f),.045f*s,BraxGui.Panel);
        var opcja=st.Opcja(wybrany);
        int liczba=BraxObozObciazenie.Opcje(tytul);
        string t=opcja.NaSaniach?"PCHANIE SAŃ":opcja.Sztanga?"WYCISKANIE LEŻĄC":tytul;
        Tekst(.032f,.041f,t,BraxGui.Biel);
        Tekst(.115f,.027f,poprzedniaProba??opcja.Podpis,poprzedniaProba==null?BraxGui.Szary:BraxGui.Trafienie);
        Tekst(.168f,opcja.Ruch=="HANTLE"?.061f:.072f,opcja.Opis,BraxGui.Biel);
        float krok=1.02f/liczba;
        for(int i=0;i<liczba;i++)
        {
            var w=st.Opcja(i);
            bool ok=st.Dostepna(w);
            var r=R(.04f+i*krok,.305f,krok-.010f,.104f);
            if(Przycisk(r,ok?w.Wartosc.ToString():"–",wybrany==i?BraxGui.AkcentCiemny:BraxGui.Ciemny,s,.040f)&&ok)
                wybrany=i;
        }
        bool dostepna=st.Dostepna(opcja);
        bool punktowana=st.Punktowana;
        bool energia=!punktowana||BraxStatystyki.MaEnergie(opcja.Koszt);
        string podpowiedz=!dostepna?"Brak tego wariantu sprzętu":!energia?"Za mało energii. Odpocznij.":
            opcja.Rower?"Pedałuj na zmianę. Obserwuj pasek tempa.":
            opcja.Wysilek>1f?"Powyżej obecnej siły. Możesz spróbować.":
            opcja.Wysilek>.80f?"Na granicy siły. Liczy się każdy pełny ruch.":
            opcja.NaSaniach?"Dodatkowy ciężar. Rozpędź sanie i utrzymaj krok.":
            opcja.Sztanga?"Waga zawiera gryf 20 kg. Opuść i wyciśnij.":"Utrzymaj rytm przez całą serię.";
        Tekst(.446f,.029f,podpowiedz,!dostepna||!energia||(!opcja.Rower&&opcja.Wysilek>1f)?BraxGui.Trafienie:BraxGui.Akcent);
        var stat=opcja.Rower?BraxStatystyki.Stat.Kondycja:BraxStatystyki.Stat.Sila;
        Tekst(.525f,.025f,BraxStatystyki.Nazwy[(int)stat]+" "+(int)BraxStatystyki.Wartosc(stat)+
            "   ·   ENERGIA "+(int)BraxStatystyki.Energia+
            (punktowana?"   ·   KOSZT SERII "+(int)opcja.Koszt:"   ·   PRÓBA BEZ ZAPISU I KOSZTU"),BraxGui.Szary);
        if(Przycisk(R(.044f,.619f,.32f,.116f),"WRÓĆ",BraxGui.Ciemny,s,.033f)){ZamknijWybor();return;}
        bool start=dostepna&&energia;
        if(Przycisk(R(.386f,.619f,.666f,.116f),!start?"NIEDOSTĘPNE":opcja.Rower?"ZACZNIJ JAZDĘ":
            poprzedniaProba!=null?"SPRÓBUJ PONOWNIE":"ROZPOCZNIJ",start?BraxGui.AkcentCiemny:BraxGui.Ciemny,s,.034f)&&start)
        {
            ZamknijWybor();
            st.Potwierdz(wybrany);
        }
    }

    BraxObozTrainingStation.Seria seria;
    BraxObozObciazenie obciazenie;
    bool odmowa;
    float czasProby;
    public static bool NieudanaProba=>instancja!=null && instancja.odmowa;
    // Ruch sprzętu śledzi także nieczyste cykle. Wynik wymaga wszystkich faz.
    public static int UkonczoneCykle=>instancja.czysteCykle;
    bool OdlozGryf=>obciazenie.Sztanga && proby>=cel;
    public static float Odkladanie=>!SeriaTrwa?0f:NieudanaProba?
        Mathf.SmoothStep(0f,1f,(instancja.czasProby-1.37f)/.38f):
        instancja.OdlozGryf?Mathf.SmoothStep(0f,1f,1f-instancja.rozstrzygniecie/.65f):0f;
    // The released tyre rolls back if the push misses the balance point.
    // Real time (not taps) drives this recovery and the same pose as the tyre.
    bool cofanieOpony;
    public const float CzasObejsciaOpony=2.8f;
    float pozostaloObejscia;
    public static float ObejscieOpony=>SeriaTrwa && instancja.pozostaloObejscia>0f?
        1f-instancja.pozostaloObejscia/CzasObejsciaOpony:-1f;
    bool KoniecOpony=>seria.ruch=="OPONA" && proby>=cel;
    float ciezarCiala,zmeczenie,czasCofania;
    int czysteCykle,powrotyOpony;
    public static int PowrotyOpony=>SeriaTrwa?instancja.powrotyOpony:0;
    bool bezBledu;
    bool techniczne=>seria.ruch=="PORECZE" || seria.ruch=="BRZUSZKI" ||
        seria.ruch=="STOPIEN" || seria.ruch=="ROZGRZEWKA" || seria.ruch=="OPONA" || transport || fale;
    float czasFazy, czekanieNaRuch;
    bool fazaRuszyla, czystaFaza;
    public static bool SeriaTrwa => Trwa && instancja.rodzaj == Rodzaj.Seria;
    bool lina => seria.ruch=="PRZECIAGANIE";
    // +/- 10 clean half-strokes reaches a painted line (1.50 m).
    // An unanswered input concedes one stroke, without moving the clock on pause.
    const float KrokMetry=.15f;
    int przewaga;
    float rozstrzygniecie;
    bool KoniecLiny=>lina && (Mathf.Abs(przewaga)>=10 || proby>=cel);
    bool Zaliczy=>czystaFaza && (proby==0 || czekanieNaRuch<=LimitOdpowiedzi);
    public static float PostepLiny=>SeriaTrwa && instancja.lina?
        Mathf.SmoothStep(0f,1f,instancja.czasFazy/instancja.DlugoscFazy):0f;
    public static float KrokLiny=>SeriaTrwa && instancja.lina && instancja.fazaRuszyla?
        (instancja.Zaliczy?KrokMetry:-KrokMetry):0f;
    public static float PrzewagaLiny=>SeriaTrwa && instancja.lina?
        instancja.przewaga*KrokMetry+KrokLiny*PostepLiny:0f;
    bool sanie=>seria.ruch=="SANIE";
    bool KoniecSan=>sanie && proby>=cel;
    public static float MetrySan=>SeriaTrwa && instancja.sanie?
        16f*Mathf.Clamp01((PelneCykleSerii+FazaRuchuSerii)/instancja.seria.cykle):0f;
    bool transport => seria.ruch=="BALE";
    bool hantle => seria.ruch=="HANTLE";
    int liczbaFaz => transport ? 3 : hantle ? 4 : 2;
    int indeksFazy => proby%liczbaFaz;
    public static int PelneCykleSerii => SeriaTrwa ? instancja.proby/instancja.liczbaFaz : 0;
    public static float FazaRuchuSerii => !SeriaTrwa ? 0f :
        instancja.cofanieOpony?.5f*(1f-Mathf.Clamp01(instancja.czasCofania/.68f)*Mathf.Clamp01(instancja.czasCofania/.68f)):
        (instancja.indeksFazy+(instancja.odmowa?instancja.obciazenie.NieudanyRuch(instancja.czasProby):
            Mathf.Clamp01(instancja.czasFazy/instancja.DlugoscFazy)))/instancja.liczbaFaz;
    bool drugaFaza => (indeksFazy&1)==1;
    // One input can be buffered near the end of a movement. Earlier taps
    // cannot skip the lift or the controlled return of the equipment.
    bool bufor;
    bool pedaly=>seria.ruch=="ROWER";
    bool fale=>seria.ruch=="FALE";
    bool rytmiczne=>pedaly || fale || sanie;
    float DlugoscFazy
    {
        get
        {
            float trud=ciezarCiala*proby/cel+zmeczenie;
            if(transport && indeksFazy==1)return 1.75f*(1f+trud*.16f);
            float t=(indeksFazy==0 || hantle && indeksFazy==2) ? seria.praca : seria.powrot;
            t*=obciazenie.MnoznikCzasu(obciazenie.Sztanga?!drugaFaza:drugaFaza);
            if(obciazenie.Aktywne && !pedaly)
                t*=1f+.24f*Mathf.Clamp01(obciazenie.Wysilek)*proby/cel;
            if(seria.ruch=="PORECZE" && drugaFaza)t*=1f+.36f*trud;
            if(seria.ruch=="BRZUSZKI" && !drugaFaza)t*=1f+.25f*trud;
            if(seria.ruch=="OPONA" && !drugaFaza)t*=1f+.32f*trud;
            if(transport && indeksFazy==0)t*=1f+.23f*trud;
            if(seria.ruch=="STOPIEN")t*=1f-.15f*proby/cel;
            if(seria.ruch=="ROZGRZEWKA")t*=1f+.12f*proby/cel;
            if(pedaly)return t*(proby<8?1.25f:proby<18?.92f:proby<26?1.12f:.78f);
            if(sanie)return t*(proby<4?1.25f:proby>=16?.82f:1f);
            if(fale)return t*(proby<8?1.18f:proby<20?1f:.84f);
            return t;
        }
    }
    float LimitOdpowiedzi=>lina?DlugoscFazy+OknoSerii:obciazenie.Aktywne?obciazenie.Okno:rytmiczne?.23f:
        transport?.56f:seria.ruch=="OPONA" && drugaFaza?.28f:seria.ruch=="ROZGRZEWKA"?.6f:.36f;
    float OknoNastepnego=>rytmiczne?.105f:seria.ruch=="ROZGRZEWKA"?.08f:.155f;
    bool PrzedObejsciem=>seria.ruch=="OPONA" && drugaFaza;
    bool MoznaZlecic=>!lina && fazaRuszyla && proby+1<cel && !PrzedObejsciem && DlugoscFazy-czasFazy<=OknoNastepnego;
    string CelSerii
    {
        get
        {
            switch(seria.ruch)
            {
                case "OPONA":return cofanieOpony?"OPONA WRACA · SPRÓBUJ PONOWNIE":"PODWAŻ · PRZETOCZ, ZANIM OPONA WRÓCI";
                case "SANIE":return proby<4?"ROZPĘDŹ SANIE · KROKI NA ZMIANĘ":proby<16?"UTRZYMAJ KROK":"FINISZ · PRZYSPIESZ";
                case "BALE":return "PODNIEŚ · PRZENIEŚ · ODŁÓŻ";
                case "PORECZE":return "ZEJDŹ POWOLI I WYPCHNIJ SIĘ";
                case "FALE":return proby<8?"NA ZMIANĘ · LEWA I PRAWA FALA":proby<20?"TRZYMAJ RYTM FAL":"SZYBKIE FALE";
                case "STOPIEN":return proby<10?"WEJDŹ I WRÓĆ NA MATĘ":"PRZYSPIESZ · STOPA NA STOPNIU I NA MACIE";
                case "ROZGRZEWKA":return "ROZCIĄGNIJ I ROZLUŹNIJ MIĘŚNIE";
                case "ROWER":return proby<8?"ROZGRZEWKA · PEDAŁY NA ZMIANĘ":proby<18?"PRZYSPIESZ":proby<26?"ODPOCZNIJ · ZWOLNIJ":"SPRINT DO METY";
                case "WYCISKANIE":return "OPUŚĆ SZTANGĘ I WYCIŚNIJ";
                case "BRZUSZKI":return "UNIEŚ TUŁÓW · WRÓĆ POWOLI";
                case "HANTLE":return indeksFazy<2?"PRAWA RĘKA · PEŁNE POWTÓRZENIE":"LEWA RĘKA · PEŁNE POWTÓRZENIE";
                case "KETTLEBELL":return "WYMACH · KONTROLUJ POWRÓT";
                default:return "";
            }
        }
    }
    public void RuchSerii(bool druga)
    {
        if(!aktywna||rodzaj!=Rodzaj.Seria||(gracz&&gracz.Paused))return;
        if(cofanieOpony || pozostaloObejscia>0f || odmowa || KoniecLiny || proby>=cel)return;
        if(fazaRuszyla)
        {
            if(!MoznaZlecic || bufor)return;
            if(!transport && druga==drugaFaza){Pokaz("ZMIEŃ RUCH");return;}
            bufor=true;
            return;
        }
        if(druga!=drugaFaza){czystaFaza=false;Pokaz("ZMIEŃ RUCH");return;}
        fazaRuszyla=true;
    }
    string Reka => hantle ? (indeksFazy<2 ? " PRAWĄ" : " LEWĄ") : "";
    string NazwaFazy => hantle ? (drugaFaza ? seria.drugi : seria.pierwszy)+Reka : indeksFazy==0 ? seria.pierwszy : transport && indeksFazy==1 ? "PRZENIEŚ" : seria.drugi;
    const float OknoSerii=.22f;
    public static void RozpocznijSerie(BraxObozTrainingStation.Seria program,string nazwa,Action<float> zakoncz,
        BraxObozObciazenie wybrane=default,float rezerwa=1f)
    {
        Rozpocznij(Rodzaj.Seria,nazwa,zakoncz);
        instancja.ciezarCiala=1f-Mathf.Clamp01(rezerwa);
        instancja.cofanieOpony=false;instancja.czasCofania=instancja.zmeczenie=instancja.pozostaloObejscia=0f;
        instancja.czysteCykle=instancja.powrotyOpony=0;instancja.bezBledu=true;
        instancja.obciazenie=wybrane;instancja.odmowa=false;instancja.czasProby=0f;
        instancja.przewaga=0;instancja.rozstrzygniecie=0f;
        instancja.seria=program;instancja.cel=program.cykle*instancja.liczbaFaz;instancja.czasFazy=0f;
        instancja.bufor=false;instancja.czekanieNaRuch=0f;instancja.fazaRuszyla=false;instancja.czystaFaza=true;
    }
    void OcenFaze(bool trafienie,bool powrotOpony=false)
    {
        if(techniczne || obciazenie.Aktywne)
        {
            bezBledu &= trafienie;
            if(techniczne)zmeczenie=Mathf.Clamp01(zmeczenie+(trafienie?-.06f:.22f));
            if(indeksFazy+1==liczbaFaz)
            {
                if(bezBledu)czysteCykle++;
                bezBledu=true;
            }
        }
        if(trafienie)trafione++;
        if(lina)przewaga+=trafienie?1:-1;
        proby++;czasFazy=czekanieNaRuch=0f;fazaRuszyla=false;czystaFaza=true;
        Pokaz(trafienie?"DOBRZE!":"STRATA TEMPA");
        if(KoniecLiny || KoniecSan){rozstrzygniecie=1.25f;return;}
        if(OdlozGryf){rozstrzygniecie=.65f;return;}
        if(KoniecOpony && !powrotOpony){rozstrzygniecie=.45f;return;}
        if(seria.ruch=="OPONA" && !drugaFaza && !powrotOpony)
            pozostaloObejscia=CzasObejsciaOpony;
        if(proby>=cel)Zakoncz();
    }

    void RysujSerie(float s)
    {
        Rect safe=BraxGui.BezpiecznyProstokat();
        var top=new Rect(Mathf.Min(safe.center.x-s*.46f,safe.xMax-s*1.38f),safe.yMin+s*.02f,s*.92f,s*.2f);
        if(BraxObozPodpowiedzi.Widoczne)BraxGui.Pigulka(top,BraxGui.Panel);
        var styl=BraxGui.Styl(Mathf.RoundToInt(s*.034f),true,TextAnchor.MiddleCenter);
        string naglowek=lina?BraxObozPlan.Gracz+"     ·     "+Mathf.Abs(PrzewagaLiny).ToString("0.00")+" m     ·     "+BraxObozPlan.Rywal:
            sanie?"PCHANIE SAŃ   ·   "+MetrySan.ToString("0.0")+" / 16 m":
            tytul+" · "+(1+proby/liczbaFaz)+"/"+seria.cykle;
        if(obciazenie.Aktywne)
        {
            naglowek=(sanie?MetrySan.ToString("0.0")+" / 16 m":obciazenie.Rower?"ROWER":
                obciazenie.Sztanga?"SZTANGA":obciazenie.Ruch)+"   ·   "+obciazenie.Opis+
                "   ·   CZYSTE "+czysteCykle+"/"+seria.cykle;
            styl=BraxGui.Styl(Mathf.RoundToInt(s*.03f),true,TextAnchor.MiddleCenter);
        }
        if(techniczne)
        {
            naglowek=(transport?"TRANSPORT":seria.ruch=="OPONA"?"OPONA":fale?"FALE":
                seria.ruch=="STOPIEN"?"STOPNIE":seria.ruch=="PORECZE"?"PORĘCZE":seria.ruch)+
                "   ·   "+Mathf.Min(seria.cykle,1+proby/liczbaFaz)+"/"+seria.cykle+"   ·   CZYSTE "+czysteCykle;
            styl=BraxGui.Styl(Mathf.RoundToInt(s*.028f),true,TextAnchor.MiddleCenter);
        }
        BraxObozPodpowiedzi.Tekst(new Rect(top.x,top.y,top.width,s*.065f),naglowek,styl,BraxGui.Biel);
        if(cofanieOpony || pozostaloObejscia>0f || KoniecOpony)
        {
            string opis=KoniecOpony?"SERIA ZAKOŃCZONA":cofanieOpony?CelSerii:"ZMIANA STRONY · ZACZEKAJ";
            BraxObozPodpowiedzi.Tekst(new Rect(top.x,top.y+s*.08f,top.width,s*.09f),opis,styl,cofanieOpony?BraxGui.Trafienie:BraxGui.Akcent);
            if(!KoniecOpony && Przycisk(new Rect(safe.xMax-s*.44f,safe.yMin+s*.02f,s*.25f,s*.08f),"PRZERWIJ",BraxGui.Ciemny,s,.028f))Przerwij();
            return;
        }
        if(odmowa||OdlozGryf)
        {
            string msg=OdlozGryf?"SERIA ZAKOŃCZONA":czasProby<.9f?"BRAK SIŁY":sanie?"SANIE ZATRZYMANE":"ODKŁADANIE CIĘŻARU";
            BraxObozPodpowiedzi.Tekst(new Rect(top.x,top.y+s*.08f,top.width,s*.09f),msg,styl,OdlozGryf?BraxGui.Akcent:BraxGui.Trafienie);
            return;
        }
        var bar=new Rect(top.x+s*.06f,top.y+s*.085f,top.width-s*.12f,s*.038f);
        float postep=Mathf.Clamp01(czasFazy/DlugoscFazy);
        if(!lina && !KoniecSan)
        {
            var celRuchu=new Rect(top.x,top.yMax,top.width,s*.055f);
            if(BraxObozPodpowiedzi.Widoczne)BraxGui.Pigulka(celRuchu,BraxGui.Ciemny);
            BraxObozPodpowiedzi.Tekst(celRuchu,CelSerii,BraxGui.Styl(Mathf.RoundToInt(s*.026f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        }
        BraxGui.Prostokat(bar,BraxGui.Ciemny);
        string wskazowka = fazaRuszyla ? "W RUCHU" : NazwaFazy;
        if(lina)
        {
            float znacznik=bar.center.x-bar.width*PrzewagaLiny/3f;
            BraxGui.Prostokat(new Rect(Mathf.Min(bar.center.x,znacznik),bar.y,
                Mathf.Abs(bar.center.x-znacznik),bar.height),PrzewagaLiny>=0?BraxGui.Akcent:BraxGui.Trafienie);
            BraxGui.Prostokat(new Rect(znacznik-.006f*s,bar.y-.005f*s,.012f*s,bar.height+.01f*s),Color.white);
            if(KoniecLiny)wskazowka=przewaga>0?"WYGRYWA "+BraxObozPlan.Gracz:przewaga<0?"WYGRYWA "+BraxObozPlan.Rywal:"REMIS";
            else if(fazaRuszyla)wskazowka=Zaliczy?BraxObozPlan.Gracz+" CIĄGNIE":BraxObozPlan.Rywal+" CIĄGNIE";
            else if(proby==0)wskazowka="CIĄGNIJ  ·  CEL 1,50 m";
            else postep=Mathf.Clamp01(1f-czekanieNaRuch/(DlugoscFazy+OknoSerii));
        }
        else if(!fazaRuszyla && proby>0)
            postep=Mathf.Clamp01(1f-czekanieNaRuch/LimitOdpowiedzi);
        else if(fazaRuszyla)
        {
            if(!Zaliczy)wskazowka="STRATA TEMPA";
            else if(bufor)wskazowka="PRZYJĘTO RUCH";
            else if(MoznaZlecic)wskazowka="TERAZ!";
            else wskazowka=NazwaFazy;
        }
        if(KoniecSan)
        {
            wskazowka="META   ·   "+trafione+" / "+cel+" KROKÓW W TEMPIE";
            BraxGui.Prostokat(bar,BraxGui.Akcent);
        }
        if(!KoniecLiny && !KoniecSan)
        {
            Rect czas=lina?new Rect(bar.x,top.yMax-.019f*s,bar.width,.009f*s):bar;
            BraxGui.Prostokat(new Rect(czas.x,czas.y,czas.width*postep,czas.height),BraxGui.Akcent);
            if(!lina && fazaRuszyla && proby+1<cel && !PrzedObejsciem)
            {
                float w=bar.width*OknoNastepnego/DlugoscFazy;
                BraxGui.Prostokat(new Rect(bar.xMax-w,bar.y,w,bar.height),new Color(.12f,.77f,.39f,.82f));
                BraxGui.Prostokat(new Rect(bar.x+bar.width*postep-.003f*s,bar.y,.006f*s,bar.height),Color.white);
            }
            if(!fazaRuszyla && !czystaFaza)wskazowka="ZMIEŃ RUCH · "+NazwaFazy;
            else if(!fazaRuszyla && proby>0 && postep<=0f)wskazowka="ZA PÓŹNO · "+NazwaFazy;
        }
        BraxObozPodpowiedzi.Tekst(new Rect(top.x,top.y+s*.13f,top.width,s*.055f),wskazowka,styl,BraxGui.Biel);
        if(KoniecLiny||KoniecSan)return;
        if(transport)
        {
            var pole=new Rect(safe.xMax-s*.41f,safe.yMax-s*.18f,s*.38f,s*.14f);
            string nazwa=MoznaZlecic?(indeksFazy==0?"PRZENIEŚ":indeksFazy==1?seria.drugi:seria.pierwszy):NazwaFazy;
            if(Przycisk(pole,nazwa,fazaRuszyla && (!MoznaZlecic||bufor)?BraxGui.Ciemny:BraxGui.AkcentCiemny,s))
                RuchSerii(drugaFaza);
        }
        else for(int i=0;i<2;i++)
        {
            bool druga=i==1;
            var pole=new Rect(druga?safe.xMax-s*.39f:safe.xMin+s*.03f,safe.yMax-s*.18f,s*.36f,s*.14f);
            bool celRuchu=MoznaZlecic?!drugaFaza:drugaFaza;
            string reka=hantle && MoznaZlecic?((indeksFazy+1)%4<2?" PRAWĄ":" LEWĄ"):Reka;
            bool aktywny=druga==celRuchu && (lina || !fazaRuszyla || MoznaZlecic && !bufor);
            if(Przycisk(pole,(druga?seria.drugi:seria.pierwszy)+reka,aktywny?BraxGui.AkcentCiemny:BraxGui.Ciemny,s))
            {RuchSerii(druga);return;}
        }
        if(Przycisk(new Rect(safe.xMax-s*.44f,safe.yMin+s*.02f,s*.25f,s*.08f),"PRZERWIJ",BraxGui.Ciemny,s,.028f))Przerwij();
    }

    void OnDisable(){if(instancja==this)Przerwij();}

    public static void Przerwij()
    {
        if(Dobiera){instancja.ZamknijWybor();return;}
        if (instancja && instancja.aktywna) { instancja.aktywna = false; instancja.koniec = null; BraxSport.Pokaz("TRENING PRZERWANY", 2f); Zakonczona?.Invoke(-1f); }
    }

    void Start2(Rodzaj r, string t, Action<float> k)
    {
        gracz = FindAnyObjectByType<BraxGymPlayer>();
        rodzaj = r; tytul = t; koniec = k; aktywna = true;
        proby = trafione = 0; faza = 0; strefa = .22f; poczatek = Time.unscaledTime; polecenie = -1; komunikat = "";
        cel = r == Rodzaj.Rytm ? 10 : r == Rodzaj.Refleks || r == Rodzaj.Tarcze ? 12 : 40;     // Siła: 40 uderzeń w 6 s = wynik 1
        okno = 1.3f; nastepny = Time.unscaledTime + (r == Rodzaj.Tarcze ? 1.6f : .8f); krok = -1;
        tarcze = null; czekaNaCios = trafienieOkna = false; wybranyCios = -1;
        odmowa=false;
        if(r==Rodzaj.Dobor)return;
        Rozpoczeta?.Invoke(r, t);
        if (r == Rodzaj.Tarcze && tarcze) LosujTarcze();
        if (r == Rodzaj.Tarcze && !tarcze)
        {
            aktywna = false; koniec = null;
            Zakonczona?.Invoke(-1f);
            BraxSport.Pokaz("PARTNER NIEDOSTĘPNY · TARCZE", 2f);
        }
    }

    void Zakoncz()
    {
        aktywna = false;
        float wynik = rodzaj == Rodzaj.Sila ? Mathf.Clamp01(trafione / (float)cel) : Mathf.Clamp01(trafione / (float)Mathf.Max(1, cel));
        if(rodzaj==Rodzaj.Seria && (techniczne || obciazenie.Aktywne))wynik=czysteCykle/(float)seria.cykle;
        if(rodzaj==Rodzaj.Seria && lina)wynik=Mathf.Clamp01(.5f+.05f*przewaga);
        var k = koniec; koniec = null;
        k?.Invoke(wynik);
        Zakonczona?.Invoke(wynik);
    }

    void Update()
    {
        if (!aktywna) return;
        if (gracz && gracz.Paused)
        {
            float przerwa = Time.unscaledDeltaTime;
            poczatek += przerwa; nastepny += przerwa; komunikatDo += przerwa;
            return;
        }
        if(rodzaj==Rodzaj.Dobor)
        {
            if(!stanowiskoWyboru || !stanowiskoWyboru.isActiveAndEnabled || !gracz)ZamknijWybor();
            return;
        }
        float t = Time.unscaledTime;
        if(rodzaj==Rodzaj.Trasa){KrokTrasy();return;}
        if(rodzaj==Rodzaj.Seria)
        {
            if(KoniecLiny || KoniecSan || OdlozGryf || KoniecOpony)
            {
                rozstrzygniecie-=Time.deltaTime;
                if(rozstrzygniecie<=0f)Zakoncz();
                return;
            }
            if(pozostaloObejscia>0f)
            {
                pozostaloObejscia=Mathf.Max(0f,pozostaloObejscia-Time.deltaTime);
                return;
            }
            if(cofanieOpony)
            {
                czasCofania+=Time.deltaTime;
                if(czasCofania>=.68f)
                {
                    cofanieOpony=false;czasCofania=0f;powrotyOpony++;
                    OcenFaze(false,true);
                }
                return;
            }
            if(fazaRuszyla)
            {
                if(odmowa||!obciazenie.UdanaFaza(indeksFazy,proby/liczbaFaz,seria.cykle,Zaliczy))
                {
                    odmowa=true;bufor=false;czasProby+=Time.deltaTime;
                    if(czasProby>=BraxObozObciazenie.CzasProby)Zakoncz();
                    return;
                }
                float nowyCzas=czasFazy+Time.deltaTime;
                float koniecFazy=DlugoscFazy;
                czasFazy=Mathf.Min(koniecFazy,nowyCzas);
                if(czasFazy>=koniecFazy)
                {
                    bool dalej=bufor;
                    bufor=false;
                    OcenFaze(Zaliczy);
                    if(dalej){fazaRuszyla=true;czasFazy=nowyCzas-koniecFazy;}
                }
            }
            else czekanieNaRuch+=Time.deltaTime;
            if(!fazaRuszyla && seria.ruch=="OPONA" && drugaFaza && czekanieNaRuch>.62f)
            {
                cofanieOpony=true;bufor=false;
            }
            if(lina && !fazaRuszyla && proby>0 && czekanieNaRuch>DlugoscFazy+OknoSerii)
            {czystaFaza=false;fazaRuszyla=true;}
        }
        else if (rodzaj == Rodzaj.Rytm)
        {
            faza += Time.unscaledDeltaTime * (1.1f + trafione * .08f);              // coraz szybciej
            if (proby >= cel) Zakoncz();
        }
        else if (rodzaj == Rodzaj.Sila)
        {
            if (t - poczatek >= 6f) Zakoncz();
        }
        else if (rodzaj == Rodzaj.Tarcze)
        {
            if(t>=nastepny)
            {
                if(krok>=0)
                {
                    if(!trafienieOkna)
                    {
                        Pokaz("CZAS MINĄŁ");
                        Cios?.Invoke(krok,-1,false);
                    }
                    proby++;
                }
                if(proby>=cel){krok=-1;Zakoncz();return;}
                // Only the clock advances the prompt. A hit never shortens the
                // three-second highlight and a wrong attempt can be corrected.
                kombo[0]=kombo[1]=kolejnoscTarcz[proby];krok=0;
                czekaNaCios=trafienieOkna=false;wybranyCios=-1;
                nastepny=t+SekundyPoleceniaTarcz;
                Kombinacja?.Invoke(kombo[0],kombo[1]);
            }
        }
        else
        {
            if (polecenie < 0 && t >= nastepny) { polecenie = los.Next(4); nastepny = t + okno; Wolanie?.Invoke(polecenie); }
            else if (polecenie >= 0 && t >= nastepny) { Ocen(-1); }
            if (proby >= cel) Zakoncz();
        }
    }

    void Ocen(int wybor)
    {
        proby++;
        bool ok = wybor == polecenie;
        Odpowiedz?.Invoke(polecenie, wybor, ok);
        if (ok) { trafione++; okno = Mathf.Max(.6f, okno - .06f); }
        Pokaz(ok ? "DOBRZE!" : wybor < 0 ? "ZA WOLNO" : "ŹLE");
        polecenie = -1; nastepny = Time.unscaledTime + .45f;
    }

    void OcenCios(bool trafienie)
    {
        czekaNaCios = false;
        if (trafienie) {trafione++;trafienieOkna=true;}
        Pokaz(trafienie ? "DOBRZE!" : "POPRAW CIOS");
        Cios?.Invoke(krok, wybranyCios, trafienie);
        wybranyCios = -1;
    }

    static Rect PrzyciskCiosu(Rect safe,float s,int i)
    {
        float w=s*.39f, h=s*.105f, gap=s*.015f;
        return new Rect(safe.xMax-s*.04f-2*w-gap+(i%2)*(w+gap),
            safe.yMax-s*.04f-2*h-gap+(i/2)*(h+gap),w,h);
    }
    static Rect KoniecTarcz(Rect safe,float s) => new Rect(safe.xMax - s * .43f, safe.yMin + s * .03f, s * .25f, s * .08f);
    public static bool DotykTarcz(Vector2 p)
    {
        var safe=BraxGui.BezpiecznyProstokat();
        float s=Mathf.Min(Screen.width,Screen.height);
        if (BraxDotyk.W(p,KoniecTarcz(safe,s))) return true;
        for (int i=0;i<NazwyCiosow.Length;i++) if (instancja && instancja.tarcze && instancja.tarcze.DostepnyCios(i) && BraxDotyk.W(p,PrzyciskCiosu(safe,s,i))) return true;
        return false;
    }

    void RysujTarcze(float s)
    {
        var safe = BraxGui.BezpiecznyProstokat();
        var licznik = new Rect(safe.xMin + s * .03f, safe.yMin + s * .03f, s * .35f, s * .07f);
        BraxObozPodpowiedzi.Tekst(licznik, trafione + " / " + cel, BraxGui.Styl(Mathf.RoundToInt(s * .036f), true, TextAnchor.MiddleLeft), BraxGui.Biel);
        if (Przycisk(KoniecTarcz(safe,s),
                     "ZAKOŃCZ", BraxGui.Ciemny, s, .032f)) { Przerwij(); return; }
        if (Time.unscaledTime < komunikatDo)
            BraxObozPodpowiedzi.Tekst(new Rect(safe.xMin + s * .38f, safe.yMin + s * .03f, s * .44f, s * .07f),
                komunikat, BraxGui.Styl(Mathf.RoundToInt(s * .033f), true, TextAnchor.MiddleLeft),
                komunikat == "DOBRZE!" ? BraxGui.Akcent : BraxGui.Trafienie);
        if (!tarcze) return;
        if(krok>=0)
        {
            float zostalo=Mathf.Max(0f,nastepny-Time.unscaledTime);
            string polecenie = NazwyCiosow[kombo[krok]]+" · "+zostalo.ToString("0.0")+" s";
            BraxObozPodpowiedzi.Tekst(new Rect(safe.xMin+s*.20f,safe.yMin+s*.11f,s*.85f,s*.06f),
                polecenie,BraxGui.Styl(Mathf.RoundToInt(s*.029f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
            var czas=new Rect(safe.xMin+s*.20f,safe.yMin+s*.18f,s*.85f,s*.018f);
            BraxGui.Prostokat(czas,BraxGui.Ciemny);
            BraxGui.Prostokat(new Rect(czas.x,czas.y,czas.width*Mathf.Clamp01(zostalo/SekundyPoleceniaTarcz),czas.height),BraxGui.Akcent);
            BraxObozPodpowiedzi.Tekst(new Rect(czas.x,czas.yMax+s*.01f,czas.width,s*.045f),
                trafienieOkna?"TRAFIONE · CZEKAJ NA NASTĘPNY":"NACIŚNIJ PODŚWIETLONY PRZYCISK",
                BraxGui.Styl(Mathf.RoundToInt(s*.024f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        }
        bool dostepne = krok >= 0 && !trafienieOkna && Time.unscaledTime<nastepny && !czekaNaCios && tarcze.GotowaDoCiosu(krok);
        for (int i=0;i<NazwyCiosow.Length;i++)
        {
            if(!tarcze.DostepnyCios(i))continue;
            bool podswietlony=krok>=0&&i==kombo[krok];
            bool klik=Przycisk(PrzyciskCiosu(safe,s,i),NazwyCiosow[i],
                podswietlony ? BraxGui.AkcentCiemny : BraxGui.Ciemny,s,.027f);
            if (klik && dostepne) { WybierzCios(i); dostepne=false; }
        }
    }

    void WybierzCios(int wybor)
    {
        if (krok < 0 || trafienieOkna || Time.unscaledTime>=nastepny || czekaNaCios || !tarcze || !tarcze.DostepnyCios(wybor) || !tarcze.GotowaDoCiosu(krok)) return;
        wybranyCios = wybor;
        // All four controls execute the selected calibrated strike. Nyxa presents
        // the appropriate pad first; the requested trainer strike alone scores.
        czekaNaCios = tarcze.Uderz(krok, wybor);
        if (!czekaNaCios) wybranyCios = -1;
    }

    void Pokaz(string s) { komunikat = s; komunikatDo = Time.unscaledTime + .6f; }

    float Wskaznik => Mathf.PingPong(faza, 1f);

    // Przycisk w stylu HUD-u gry (BraxGui): pigułka + napis; mysz i dotyk przez BraxDotyk.Klik.
    static bool Przycisk(Rect r, string napis, Color kolor, float s, float rozmiar = .042f)
    {
        BraxGui.Pigulka(r, kolor);
        BraxObozPodpowiedzi.Klawisz(r, napis, BraxGui.Styl(Mathf.RoundToInt(s * rozmiar), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        return BraxDotyk.Klik(r);   // jedno stuknięcie = jedno naciśnięcie (IMGUI dostaje dotyk na Androidzie)
    }

    void OnGUI()
    {
        if (!aktywna || (gracz && gracz.Paused)) return;
        float s = Mathf.Min(Screen.width, Screen.height);
        if(rodzaj==Rodzaj.Dobor){RysujWybor();return;}
        BraxObozPodpowiedzi.Rysuj(this);
        if(rodzaj==Rodzaj.Trasa){RysujTrase(s);return;}
        if(rodzaj==Rodzaj.Seria){RysujSerie(s);return;}
        if (rodzaj == Rodzaj.Tarcze) { RysujTarcze(s); return; }
        var panel = Kompakt ? new Rect(Screen.width * .5f - s * .46f, s * .02f, s * .92f, s * .34f)
                            : new Rect(Screen.width * .5f - s * .46f, Screen.height * .5f - s * .34f, s * .92f, s * .6f);
        var duzy = BraxGui.Styl(Mathf.RoundToInt(s * .05f), true, TextAnchor.MiddleCenter);
        // tytuł zmniejsza się, aż zmieści się obok PRZERWIJ (długie nazwy stanowisk, np. „TARCZE I ŁAPY Z TRENEREM”)
        var tytulSt = duzy; float tytulW = panel.width - s * .52f;
        for (int r = Mathf.RoundToInt(s * .05f) - 2; r >= Mathf.RoundToInt(s * .028f) && BraxGui.Szerokosc(tytul, tytulSt) > tytulW; r -= 2)
            tytulSt = BraxGui.Styl(r, true, TextAnchor.MiddleCenter);
        var maly = BraxGui.Styl(Mathf.RoundToInt(s * .032f), false, TextAnchor.MiddleCenter);
        if(BraxObozPodpowiedzi.Widoczne)BraxGui.Zaokraglony(panel, s * .035f, BraxGui.Panel);
        BraxObozPodpowiedzi.Tekst(new Rect(panel.x + s * .26f, panel.y + s * .015f, tytulW, s * .07f), tytul, tytulSt, BraxGui.Biel);
        string stan = rodzaj == Rodzaj.Sila ? "UDERZENIA " + trafione + " · " + Mathf.Max(0f, 6f - (Time.unscaledTime - poczatek)).ToString("0.0") + " s"
                    : "TRAFIONE " + trafione + " / " + proby + " z " + cel;
        BraxObozPodpowiedzi.Tekst(new Rect(panel.x, panel.y + s * .085f, panel.width, s * .05f), stan, maly, BraxGui.Szary);
        if (Time.unscaledTime < komunikatDo)
            BraxObozPodpowiedzi.Tekst(new Rect(panel.x, panel.y + s * .14f, panel.width, s * .07f), komunikat, duzy,
                komunikat == "DOBRZE!" ? BraxGui.Akcent : BraxGui.Trafienie);

        float by = Kompakt ? Screen.height - s * .19f : panel.y + panel.height - s * .2f;
        if (rodzaj == Rodzaj.Rytm)
        {
            var pas = new Rect(panel.x + s * .06f, panel.y + s * .23f, panel.width - s * .12f, s * .07f);
            BraxGui.Prostokat(pas, BraxGui.Ciemny);
            float zs = .5f - strefa * .5f;
            BraxGui.Prostokat(new Rect(pas.x + pas.width * zs, pas.y, pas.width * strefa, pas.height), new Color(.2f, .75f, .3f, .95f));
            BraxGui.Prostokat(new Rect(pas.x + pas.width * Wskaznik - s * .008f, pas.y - s * .01f, s * .016f, pas.height + s * .02f), new Color(.95f, .85f, .3f, 1f));
            if (Przycisk(new Rect(panel.x + panel.width * .25f, by, panel.width * .5f, s * .15f), "TERAZ!", BraxGui.AkcentCiemny, s))
            {
                proby++;
                bool ok = Mathf.Abs(Wskaznik - .5f) <= strefa * .5f;
                if (ok) { trafione++; strefa = Mathf.Max(.1f, strefa - .012f); }
                Pokaz(ok ? "DOBRZE!" : "PUDŁO");
                if (ok) Postep?.Invoke(Mathf.Clamp01(trafione / (float)Mathf.Max(1, cel)));
            }
        }
        else if (rodzaj == Rodzaj.Sila)
        {
            var pas = new Rect(panel.x + s * .06f, panel.y + s * .23f, panel.width - s * .12f, s * .05f);
            BraxGui.Pigulka(pas, BraxGui.Ciemny);
            if (trafione > 0) BraxGui.Pigulka(new Rect(pas.x, pas.y, Mathf.Max(pas.height, pas.width * Mathf.Clamp01(trafione / (float)cel)), pas.height), new Color(.85f, .25f, .2f, .95f));
            if (Przycisk(new Rect(panel.x + panel.width * .2f, by, panel.width * .6f, s * .15f), "SZYBKO!", new Color(.55f, .14f, .1f, .92f), s))
            { trafione++; Postep?.Invoke(Mathf.Clamp01(trafione / (float)cel)); }
        }
        else
        {
            if (polecenie >= 0) BraxObozPodpowiedzi.Tekst(new Rect(panel.x, panel.y + s * .21f, panel.width, s * .08f), "TRENER: " + Polecenia[polecenie], duzy, BraxGui.Biel);
            float w = (panel.width - s * .1f) / 4f;
            for (int i = 0; i < 4; i++)
                if (Przycisk(new Rect(panel.x + s * .05f + i * w, by + s * .02f, w - s * .02f, s * .12f), Polecenia[i], i==polecenie?BraxGui.AkcentCiemny:BraxGui.SzkloMocne, s, .034f) && polecenie >= 0) Ocen(i);
        }
        if (Przycisk(new Rect(panel.x + panel.width - s * .25f, panel.y + s * .025f, s * .22f, s * .06f), "PRZERWIJ", BraxGui.Ciemny, s, .028f)) Przerwij();
    }
}

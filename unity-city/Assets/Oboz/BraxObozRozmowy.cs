using System;
using System.Collections.Generic;
using UnityEngine;

// Jedna kolejka rozmowy dla odprawy całej Ligi i krótkich rozmów w przerwach.
// Przy stole i ognisku każdy ma własny profil. Dotychczasowe odpowiedzi
// na przydziały treningowe pozostają w bankach BRAX/NYXA.
public sealed class BraxObozRozmowy : MonoBehaviour
{
    const float Odstep = .35f;
    const string Zbiorka = "HEJ, MISTRZOWIE! DO MNIE, ROBOTA CZEKA!";
    const string KoniecDnia = "ODPOCZYNEK TO TEŻ TRENING. DO DOMKU, SPAĆ";
    public static readonly string[] OgolnePolecenia = {
        "JEST ROBOTA DO ZROBIENIA. NIE ODPUSZCZAJ.", "CO TAK STOISZ? DO ROBOTY!",
        "NIE ŚPIMY! RUCHY!", "PRACA NÓG!", "ODDYCHAJ PRZY CIOSIE!",
        "MOCNIEJ, Z BIODRA!",
        "TARCZE! SŁUCHASZ I BIJESZ DOKŁADNIE TO, CO WOŁAM",
        "DO RINGU! SPARING, ALE Z GŁOWĄ — GARDA CAŁY CZAS" };
    public static readonly string[] OdpowiedziMezczyzn = {
        "JASNE, TRENERZE!", "ZROZUMIAŁEM!", "LECIMY!", "JUŻ SIĘ ROBI!", "TAK JEST!" };
    public static readonly string[] OdpowiedziKobiet = {
        "TAK JEST, TRENERZE!", "ROBI SIĘ!", "JUŻ BIEGNĘ!", "JASNE!", "JESTEM GOTOWA!" };

    // Fixed seat partners use adjacent Liga slots. The first actor may also
    // be the odd slot, so questions and answers can change sides.
    public static readonly (int kto,string poczatek,string odpowiedz)[] DialogiStolu = {
        // Dzień 1. Śniadanie, obiad i kolacja po trzy wymiany.
        (0,"Dobrze się spało?","Do piątej. Potem poznałam trenera."),
        (4,"Wiesz, co mnie obudziło?","Chyba cały obóz cię słyszał."),
        (6,"Jak wypadłem na zbiórce?","Pół kroku za resztą."),
        (8,"Kto ostatni na sali, sprząta!","Już raz dzisiaj biegłeś."),
        (2,"Zawsze tak mało mówisz?","Przy tobie nie muszę."),
        (1,"Chodź, pokażę ci ten skręt.","Dobra. Zawołam też resztę."),
        (5,"Jutro policzę ci powtórzenia.","Tylko nie na głos, błagam."),
        (6,"Mamy tu jakieś życie nocne?","Tak. Chrapiesz od dziewiątej."),
        (9,"Gdzie ci się tak spieszy?","Chcę zająć miejsce przy ognisku."),
        // Dzień 2. Śniadanie, obiad i kolacja po trzy wymiany.
        (3,"Rano też tyle gadasz?","Poczekaj, aż się rozkręcę."),
        (8,"Dzisiaj narzucam tempo.","Najpierw zawiąż buty."),
        (0,"Prowadzisz dziś rozgrzewkę?","Jasne. Będziesz żałował."),
        (4,"Liczysz jeszcze punkty?","Każdy liczy, z kim jeszcze walczy."),
        (2,"Podobno ciężko cię rozśmieszyć.","Prawie ci się udało."),
        (7,"Przestań zerkać na tablicę.","A jak awansuję i przegapię?"),
        (9,"Znowu stukasz nogą.","Nawet nie zauważyłem."),
        (1,"Słyszałeś, jak trener nas pochwalił?","Powiedział tylko, że może być."),
        (3,"Jutro siadamy tutaj?","O, czyli jednak mnie lubisz."),
        // Dzień 3. Śniadanie, obiad i kolacja po trzy wymiany.
        (6,"Śniło mi się, że zaspałem.","Obudziłeś mnie, żeby to sprawdzić."),
        (5,"Dzisiaj poprawię swój czas.","Ja poprawię sobie humor śniadaniem."),
        (8,"Po śniadaniu ścigamy się?","Do drzwi masz bliżej."),
        (0,"Co tak cicho przy tym stole?","Trener wreszcie usiadł."),
        (2,"Ty się kiedyś męczysz?","Właśnie teraz."),
        (9,"Zostaw trochę siły na później.","Mam jeszcze zapas. Spokojnie."),
        (4,"Zjadłbym dzisiaj za dwóch.","Wiem. Patrzysz na mój talerz."),
        (7,"Co tak ucichłeś?","Już wymyślam, jak to jutro opowiem."),
        (1,"Jutro bez wymówek, dobra?","Dobra. Ty budzisz nasz domek."),
        // Dzień 4. Śniadanie, obiad i kolacja po trzy wymiany.
        (8,"Dzisiaj wstałem przed gwizdkiem!","O trzy sekundy."),
        (1,"Jak tam nogi po wczoraj?","Do stołówki same mnie niosły."),
        (2,"Uśmiechnij się. Już połowa obozu.","To jeszcze drugie tyle."),
        (6,"Widziałeś mój finisz?","Słyszałem. Z daleka."),
        (5,"Za szybko zaczynam, co?","Trochę. Ledwo cię doganiam."),
        (9,"Oddychasz już normalnie?","Tak. Ale daj mi jeszcze minutę."),
        (0,"Zbieramy wszystkich przy ogniu?","Ja idę po resztę. Ty po drewno."),
        (3,"Co cię tak bawi?","Przypomniała mi się twoja mina rano."),
        (4,"Jak oceniasz kolację?","Dziesięć na dziesięć. Bez dogrywki."),
        // Dzień 5. Śniadanie, obiad i kolacja po trzy wymiany.
        (7,"Dzisiaj obudziłem się sam.","A widzisz? Już nie chrapię."),
        (8,"Nie patrz tak. Jestem spokojny.","To puść ten stół."),
        (5,"Mógłbyś dzisiaj trzymać mi tempo?","Mogę. Tylko uprzedź moje kolana."),
        (2,"Już myślisz o turnieju?","Od pierwszego dnia."),
        (0,"Pamiętasz nasz pierwszy trening?","Chcesz mi znowu przypomnieć zakwasy?"),
        (6,"Myślisz, że trener umie się śmiać?","Raz widziałem. Jak wyszedłeś."),
        (9,"Nie możesz spać przed turniejem?","Aż tak po mnie widać?"),
        (4,"Jutro trzymasz za mnie kciuki?","Jak skończę liczyć punkty, to oba."),
        (1,"Denerwujesz się przed jutrem?","Trochę. Chyba każdy z nas."),
        // Dzień 6. Śniadanie, obiad i kolacja po trzy wymiany.
        (0,"Dziś turniej. Jak się czujesz?","Lepiej, jak już przestaniesz pytać."),
        (2,"Powodzenia. Ale bez przesady.","Wzajemnie."),
        (8,"Dobra, teraz już mogę iść?","Teraz możesz."),
        (4,"Dziwne. Jakoś cicho dzisiaj.","Każdy liczy, z kim jeszcze walczy."),
        (6,"No, który profil mam lepszy?","Ten, za którym trzymasz gardę."),
        (3,"Idziesz zobaczyć resztę walk?","Jasne. Ktoś musi komentować."),
        (9,"Jutro ostatni dzień.","Dopiero się rozkręcam!"),
        (1,"Dasz radę jeszcze jeden dzień?","Z wami? Nawet cały tydzień."),
        (7,"Jak emocje po dzisiaj?","Powiem ci, jak mi przestaną drżeć ręce."),
        // Dzień 7. Śniadanie, obiad i kolacja po trzy wymiany.
        (5,"Ostatnia pobudka o piątej.","A jutro obudzę się sam. Z przyzwyczajenia."),
        (6,"Będzie mi brakowało tego stołu.","Mnie też. Tylko trochę ciszej."),
        (3,"Dziś wyjątkowo nic nie powiesz?","Nie chcę zapeszyć."),
        (8,"Coś mi się ściska w brzuchu.","Mnie też. To normalne."),
        (0,"Po wszystkim robimy wspólne zdjęcie?","Tak. Tylko tym razem stań z tyłu."),
        (4,"Liczysz jeszcze punkty?","Nie. Teraz chcę zobaczyć finał."),
        (2,"Założę się, że będziesz tęsknił.","Za ciszą. Już tęsknię."),
        (7,"No i co teraz powiesz?","Że drugi raz jadę z wami."),
        (1,"Pamiętasz, jak marudziłeś na pobudkę?","Jutro o piątej zadzwonię ci podziękować."),
    };
    public static readonly (string kucharka,string brax)[] ObslugaStolu = {
        ("Smacznego, kochani!","Dzięki, pachnie świetnie."),
        ("Uwaga, gorące!","Dzięki, będę uważał."),
        ("Proszę, ostatni posiłek na dziś.","Dziękujemy!"),
        ("Mogę już zabrać?","Tak, dziękuję."),
        ("Dobre było?","Bardzo. Dziękujemy."),
        ("Zabieram talerze.","Dziękujemy za kolację."),
    };
    public static string ProfilStolu(int i)=>"STOL_"+BraxLigaTabela.Id[i];
    public const string GlosKucharki="STOL_KUCHARKA";
    public bool PrzyStoleTrwa { get; private set; }
    bool serwisStolu;
    public bool PrzyStole(int dzien,int pora,int scena)
    {
        if(!liga||!gracz||!gracz.ready||gracz.Paused||odprawa||PrzyStoleTrwa||
            dzien<1||dzien>7||pora<0||pora>2||scena<0||scena>2||
            (!serwisStolu&&(Trwa||BraxObozGlosy.MowiKtos)))return false;
        var d=DialogiStolu[((dzien-1)*3+pora)*3+scena];
        int a=d.kto,b=a^1;
        var aa=liga.Aktor(a);var bb=liga.Aktor(b);
        if(!Slychac(aa)||!Slychac(bb)||(aa.position-bb.position).sqrMagnitude>36f)return false;
        rozmowcaA=a;rozmowcaB=b;PrzyStoleTrwa=true;
        Dodaj(a,b,ProfilStolu(a),d.poczatek,"");
        Dodaj(b,a,ProfilStolu(b),d.odpowiedz,"");
        return true;
    }
    public void ZakonczRozmowePrzyStole()
    {
        if(PrzyStoleTrwa||serwisStolu)Przerwij();
    }

    struct Kwestia
    {
        public int mowi, adresat;
        public string profil, tekst, przydzial, imie;
        public Transform aktor;
        public bool tekstowa;
    }
    const int LimitKolejki=64;
    readonly Queue<Kwestia> kolejka = new Queue<Kwestia>();
    readonly Dictionary<Transform, AudioSource> zrodla = new Dictionary<Transform, AudioSource>();
    readonly Dictionary<Transform, BraxObozTwarzRuch> twarze = new Dictionary<Transform, BraxObozTwarzRuch>();
    readonly HashSet<string> braki = new HashSet<string>();
    Transform trener;
    BraxObozLiga liga;
    BraxGymPlayer gracz;
    AudioSource grajace;
    float pozostalo, przerwa, nastepnaRozmowa;
    bool pauza, odprawa;
    int wariant;
    int rozmowcaA = -1, rozmowcaB = -1;

    public bool Trwa => kolejka.Count > 0 || pozostalo > 0f || przerwa > 0f || (grajace && grajace.isPlaying);
    public bool OdprawaTrwa => odprawa && Trwa;
    public bool OdprawaZakonczona {get;private set;}
    public bool MowiTrener { get; private set; }
    public int Adresat { get; private set; } = -1;
    public int MowiZawodnik { get; private set; } = -1;
    // Id zawodnika, którego nagranie właśnie gra (BraxObozRuchLigi: gest TALK). Puste, gdy nikt nie mówi z głosem.
    public static string MowiacyId { get; private set; }
    public string Napis { get; private set; } = "";
    public string PrzydzialTeraz { get; private set; } = "";
    // The director needs a gesture cue even when there is no subtitle.
    string gestOgniska = "";
    public string KwestiaGestu => PodsumowanieDniaTrwa ? gestOgniska : Napis;
    public bool NagraniaDostepne { get; private set; }
    public int BrakujaceNagrania => braki.Count;

    public void Przygotuj(Transform prowadzacy,BraxObozLiga uczestnicy,BraxGymPlayer player)
    {
        if(liga&&liga!=uczestnicy&&liga.Rozmowy==this)liga.Rozmowy=null;
        trener=prowadzacy;liga=uczestnicy;gracz=player;
        if(liga)liga.Rozmowy=this;
    }

    public void Pobudka(Transform prowadzacy,BraxObozLiga uczestnicy,BraxGymPlayer player)
    {
        Przerwij();Przygotuj(prowadzacy,uczestnicy,player);
        // The alarm belongs to the cabin. The coach speaks only at assembly.
    }

    public void OdprawBieg(int[][] grupy)
    {
        if(!odprawa||!liga)return;
        if(grupy==null||grupy.Length!=3){Przerwij();return;}
        var przypisani=new HashSet<int>();
        for(int g=0;g<grupy.Length;g++)
        {
            if(grupy[g]==null||grupy[g].Length!=(g==2?2:4)){Przerwij();return;}
            foreach(int i in grupy[g])
                if(i<0||i>=BraxObozPlan.Liga.N||!przypisani.Add(i)){Przerwij();return;}
        }
        // Names, instruction, then one response from the group. Keep the
        // address through the whole exchange, including the leader's reply.
        PolecenieGrupy(grupy[0],"Zacznijmy od biegu.",2);
        PolecenieGrupy(grupy[1],OgolnePolecenia[3],0);
        PolecenieGrupy(grupy[2],"BIJ SERIAMI!",1);
    }
    void PolecenieGrupy(int[] grupa,string polecenie,int odpowiedz)
    {
        foreach(int i in grupa)
        {
            if(BraxObozPlan.Liga.Imie(i)==BraxLigaTabela.Imiona[i])
                Dodaj(-1,i,GlosOgniska,Wyroznieni[i],"");
        }
        int lider=grupa[0];
        Dodaj(-1,lider,"TRENER",polecenie,"");
        string profil=ProfilGlosu(lider);
        Dodaj(lider,-1,profil,profil=="NYXA"?OdpowiedziKobiet[odpowiedz]:OdpowiedziMezczyzn[odpowiedz],"");
    }

    // The saved journal selects the speakers. No result card in the film.
    public const string GlosOgniska="OGNISKO_TRENER";
    public static readonly string[] MowaWieczorna={
        "Pierwszy dzień za nami. Teraz słuchajcie.",
        "Drugi dzień. Zobaczmy, komu dziś starczyło sił do końca.",
        "Trzeci dzień. Teraz liczy się regularność.",
        "Siadamy. Pora rozliczyć czwarty dzień.",
        "To był ostatni dzień treningów przed turniejem.",
        "Pierwsze walki turniejowe za nami. Słuchajcie uważnie.",
        "To nasze ostatnie ognisko. Spójrzmy na wyniki.",
        "Zacznijmy od biegu. Najlepszy czas okrążenia ma dziś",
        "Teraz sparingi. Najlepszy wynik dnia ma",
        "Przejdźmy do turnieju. Dzisiaj na prowadzeniu jest",
        "Na czele całej klasyfikacji jest",
        "Tu mamy remis. Gratulacje dla całej grupy na pierwszym miejscu.",
        "Macie dziś pochwalić się pracą, a nie szukać wymówek.",
        "Jutro turniej. Chcę was widzieć wypoczętych.",
        "Jutro decydujące walki. Trzymacie nerwy na wodzy.",
        "Dziękuję wam za ten tydzień. Możecie być z siebie dumni.",
        "Za dzisiejszy trening wyróżnienie dostaje",
        "Wyników jeszcze nie ma. Wracamy do tego po sprawdzeniu.",
        "Teraz krótko. Co zabieracie z tego dnia?",
        "Do domków. Gasimy światło i spać.",
    };
    public static readonly string[] Wyroznieni={
        "Brax.",
        "Nyxa.",
        "Vexa.",
        "Krov.",
        "Buldog.",
        "Nina.",
        "Danny.",
        "Bokser.",
        "Pitbull.",
        "Goryl.",
    };
    public static readonly string[] ReakcjeWieczorne={
        "Nikt nie odpuścił. To mi się podoba.",
        "Już wiem, nad czym muszę popracować.",
        "Lubię, jak ktoś dotrzymuje mi kroku.",
        "Dobra robota.",
        "Pierwszy raz tak się cieszę, że siedzę.",
        "Zapisuję swój czas. Mam punkt odniesienia.",
        "Przy tym ogniu nawet ja chwilę pomilczę.",
        "Najwięcej daje mi spokój pod presją.",
        "Muszę lepiej rozłożyć siły.",
        "Warto było.",
    };
    public bool PodsumowanieDniaTrwa { get; private set; }
    public int PodsumowanyDzien { get; private set; }
    int wieczor;

    void TrenerWieczorem(int zdanie,int adresat=-1)
    {
        Dodaj(-1,adresat,GlosOgniska,MowaWieczorna[zdanie],"");
    }
    void Wyroznij(int zdanie,int kto)
    {
        if(kto==-1)return;
        if(kto==-2){TrenerWieczorem(11);return;}
        // Never read a previous occupant's name or start a sentence that
        // cannot be finished. Custom nicknames have no recorded name.
        if(BraxObozPlan.Liga.Imie(kto)!=BraxLigaTabela.Imiona[kto] ||
           !BraxObozGlosy.MaNagranie(GlosOgniska,Wyroznieni[kto]) ||
           !BraxObozGlosy.MaNagranie(GlosOgniska,MowaWieczorna[zdanie]))
        {
            string pochwala=(kto&1)==0?"WZOROWO. TAK SIĘ TRENUJE.":"WIDZĘ POSTĘP. JESTEM ZADOWOLONY.";
            Dodaj(-1,kto,"TRENER",pochwala,"");
            return;
        }
        TrenerWieczorem(zdanie,kto);
        Dodaj(-1,kto,GlosOgniska,Wyroznieni[kto],"");
    }
    void WynikWieczoru(BraxLigaTabela.Proba proba,int zdanie)
    {
        Wyroznij(zdanie,BraxObozPlan.Liga.LiderJednoznaczny(proba,wieczor));
    }
    public void PrzyOgnisku()
    {
        if(!trener||!liga||Trwa)return;
        var tabela=BraxObozPlan.Liga;
        wieczor=BraxObozPlan.Dzien;
        if(wieczor<1||wieczor>7)return;
        PodsumowanieDniaTrwa=true;PodsumowanyDzien=0;
        Napis=PrzydzialTeraz=gestOgniska="";
        TrenerWieczorem(wieczor-1);
        WynikWieczoru(BraxLigaTabela.Proba.Petla,7);
        if(wieczor<6)
        {
            // Cycle the feature through completed exercises only. Sprint
            // through the last training station excludes bouts and Plan.
            int liczba=(int)BraxLigaTabela.Proba.Sparing;
            for(int j=0;j<liczba;j++)
            {
                int k=((wieczor-1)*5+j)%liczba;
                var proba=(BraxLigaTabela.Proba)k;
                if(proba==BraxLigaTabela.Proba.Petla||tabela.LiderJednoznaczny(proba,wieczor)==-1)continue;
                WynikWieczoru(proba,16);break;
            }
            WynikWieczoru(BraxLigaTabela.Proba.Sparing,8);
        }
        else WynikWieczoru(BraxLigaTabela.Proba.Walki,9);

        int lider=-1,punkty=0;
        for(int i=0;i<tabela.N;i++)
        {
            if(tabela.Generalna(i)!=1)continue;
            lider=lider==-1?i:-2;
            punkty=tabela.Suma(i);
        }
        if(punkty>0)Wyroznij(10,lider);
        if(kolejka.Count==1)TrenerWieczorem(17);
        TrenerWieczorem(18);
        // Introduce all ten on the first evening. Rotate subsequent short
        // replies instead of repeating the same ten speeches every night.
        int ilu=wieczor==1?tabela.N:2;
        for(int j=0;j<ilu;j++)
        {
            int i=(j+2*(wieczor-1))%tabela.N;
            Dodaj(i,-1,ProfilStolu(i),ReakcjeWieczorne[i],"");
        }
        if(wieczor==7)TrenerWieczorem(15);
        else if(wieczor>=5)TrenerWieczorem(wieczor==5?13:14);
        else if(wieczor%2==0)TrenerWieczorem(12);
        else Dodaj(-1,-1,"TRENER","JEST ROBOTA DO ZROBIENIA. NIE ODPUSZCZAJ.","");
        if(wieczor%2==0||wieczor==7)TrenerWieczorem(19);
        else Dodaj(-1,-1,"TRENER",KoniecDnia,"");
    }

    public void Charakter(int uczestnik,BraxObozCharaktery.Sytuacja sytuacja,int adresat=-1)
    {
        if(PodsumowanieDniaTrwa)return;
        if(!liga||uczestnik<0||uczestnik>=BraxObozPlan.Liga.N)return;
        if(sytuacja==BraxObozCharaktery.Sytuacja.Przydzial&&BraxObozPlan.Dzien>=6)
            sytuacja=BraxObozCharaktery.Sytuacja.PrzydzialTurnieju;
        Dodaj(uczestnik,adresat,"",BraxObozCharaktery.Tekst(uczestnik,sytuacja,adresat),"",true);
    }

    bool ParaZdarzenia(int a,int b)
    {
        if(PodsumowanieDniaTrwa)return false;
        if(!liga||!gracz||!gracz.ready||gracz.Paused||odprawa||a==b||a<0||b<0||a>=BraxObozPlan.Liga.N||b>=BraxObozPlan.Liga.N)return false;
        var aa=liga.Aktor(a);var bb=liga.Aktor(b);
        if(!aa||!bb||!aa.gameObject.activeInHierarchy||!bb.gameObject.activeInHierarchy||!(Slychac(aa)||Slychac(bb)))return false;
        // Only a nearby bout may interrupt ambient banter. Its own lines must
        // not inherit cancellation when that actual fight becomes active.
        if(rozmowcaA>=0)Przerwij();
        return kolejka.Count<=LimitKolejki-2;
    }
    public bool PrzedWalka(int a,int b)
    {
        if(!ParaZdarzenia(a,b))return false;
        Charakter(a,BraxObozCharaktery.Sytuacja.PrzedWalka,b);
        Charakter(b,BraxObozCharaktery.Sytuacja.PrzedWalka,a);return true;
    }
    public bool WynikWalki(int a,int b,int zwyciezca)
    {
        if(zwyciezca< -1||zwyciezca>1||!ParaZdarzenia(a,b))return false;
        var sa=zwyciezca<0?BraxObozCharaktery.Sytuacja.Remis:zwyciezca==0?BraxObozCharaktery.Sytuacja.Wygrana:BraxObozCharaktery.Sytuacja.Porazka;
        var sb=zwyciezca<0?BraxObozCharaktery.Sytuacja.Remis:zwyciezca==1?BraxObozCharaktery.Sytuacja.Wygrana:BraxObozCharaktery.Sytuacja.Porazka;
        Charakter(a,sa,b);Charakter(b,sb,a);return true;
    }
    public bool Personel(string id,Transform aktor,BraxObozCharaktery.Sytuacja sytuacja,int adresat=-1,int poraStolu=-1)
    {
        if(PodsumowanieDniaTrwa)return false;
        if(!liga||!gracz||!gracz.ready||gracz.Paused||!aktor||!aktor.gameObject.activeInHierarchy||
            !BraxObozCharaktery.CzyPersonel(id)||!(id=="TRENER"&&aktor==trener)&&!Slychac(aktor))return false;
        if(rozmowcaA>=0)Przerwij();
        if(id=="KUCHARKA"&&adresat==0&&poraStolu>=0&&poraStolu<3&&
            (sytuacja==BraxObozCharaktery.Sytuacja.Podanie||sytuacja==BraxObozCharaktery.Sytuacja.Sprzatanie))
        {
            if(Trwa)return false;
            serwisStolu=true;
            var d=ObslugaStolu[poraStolu+(sytuacja==BraxObozCharaktery.Sytuacja.Sprzatanie?3:0)];
            kolejka.Enqueue(new Kwestia{mowi=-2,adresat=0,profil=GlosKucharki,tekst=d.kucharka,
                przydzial="",aktor=aktor,imie=BraxObozCharaktery.Nazwa(id)});
            Dodaj(0,-1,ProfilStolu(0),d.brax,"");
            return true;
        }
        bool odpowiedz=adresat>=0&&adresat<BraxObozPlan.Liga.N&&
            (sytuacja==BraxObozCharaktery.Sytuacja.Powitanie||sytuacja==BraxObozCharaktery.Sytuacja.Podanie||sytuacja==BraxObozCharaktery.Sytuacja.Sprzatanie);
        if(kolejka.Count>LimitKolejki-(odpowiedz?2:1))return false;
        string doKogo=adresat>=0&&adresat<BraxLigaTabela.Imiona.Length?BraxLigaTabela.Imiona[adresat]:"";
        string tekst=BraxObozCharaktery.Dla(id).Powiedz(sytuacja,doKogo);
        if(string.IsNullOrEmpty(tekst))return false;
        kolejka.Enqueue(new Kwestia{mowi=id=="TRENER"?-1:-2,adresat=adresat,profil="",tekst=tekst,przydzial="",
            tekstowa=true,aktor=aktor,imie=BraxObozCharaktery.Nazwa(id)});
        if(odpowiedz)Charakter(adresat,sytuacja);
        return true;
    }

    public static string ProfilGlosu(int uczestnik)
    {
        if (uczestnik < 0 || uczestnik >= BraxLigaTabela.Id.Length) return "";
        string id = BraxLigaTabela.Id[uczestnik];
        return id == "NYXA" || id == "VEXA" || id == "NINA" || id == "LWICA" ? "NYXA" : "BRAX";
    }

    // Wywołać po fizycznym ustawieniu grupy. Przydzial można dodać dla każdej osoby
    // w tej samej klatce; odtwarzanie zacznie się dopiero w Update.
    public void RozpocznijZbiorke(Transform trener, BraxObozLiga liga, BraxGymPlayer gracz)
    {
        Przerwij();
        Przygotuj(trener,liga,gracz);
        if (!trener || !liga || !gracz) return;
        OdprawaZakonczona=false;odprawa = true; wariant = BraxObozPlan.Dzien - 1;
        SprawdzNagrania();
        Dodaj(-1, -1, "TRENER", Zbiorka, "");
    }

    public void Przydzial(int uczestnik, string opisZadania)
    {
        if (!trener || !liga || uczestnik < 0 || uczestnik >= BraxLigaTabela.Id.Length) return;
        string zadanie = opisZadania ?? "";
        string opis = BraxLigaTabela.Imiona[uczestnik] + " · " + zadanie;
        Dodaj(-1, uczestnik, "TRENER", Polecenie(zadanie, uczestnik + wariant), opis);
        string profil = ProfilGlosu(uczestnik);
        var odpowiedzi = profil == "NYXA" ? OdpowiedziKobiet : OdpowiedziMezczyzn;
        Dodaj(uczestnik, -1, profil, odpowiedzi[(uczestnik + wariant) % odpowiedzi.Length], opis);
        Charakter(uczestnik,BraxObozCharaktery.Sytuacja.Przydzial);
    }

    static string Polecenie(string opis, int wariant)
    {
        string s = opis.ToUpperInvariant();
        int kolejny=s.IndexOf("→",StringComparison.Ordinal);
        if(kolejny>=0)s=s.Substring(0,kolejny);
        if (s.Contains("SPARING")) return OgolnePolecenia[7];
        if (s.Contains("RING") || s.Contains("TECHNIKA")) return OgolnePolecenia[4];
        if (s.Contains("TARCZE")) return OgolnePolecenia[6];
        if (s.Contains("WORKI")) return OgolnePolecenia[5];
        if (s.Contains("BIEG") || s.Contains("SPRINT") || s.Contains("BIEŻNIA")) return OgolnePolecenia[3];
        return OgolnePolecenia[wariant % 3];
    }

    public void ZakonczenieDnia()
    {
        if (!trener || !liga || Trwa) return;
        Dodaj(-1, -1, "TRENER", KoniecDnia, "");
        int i = BraxObozPlan.Liga.zawodnik;
        Dodaj(i, -1, ProfilGlosu(i), ProfilGlosu(i) == "NYXA" ? "JASNE!" : "ZROZUMIAŁEM!", "");
    }

    // Liga wywołuje tylko dla wolnej, stojącej blisko siebie pary w przerwie.
    // Dodatkowy limit uniemożliwia zapętlenie rozmów po każdej klatce.
    public bool Rozmowa(int a, int b)
    {
        if (!liga || !gracz || gracz.Paused || Trwa || BraxObozGlosy.MowiKtos || nastepnaRozmowa > 0f ||
            a == b || a < 0 || b < 0 || a >= BraxLigaTabela.Id.Length || b >= BraxLigaTabela.Id.Length) return false;
        var aa = liga.Aktor(a); var bb = liga.Aktor(b);
        if (!Slychac(aa) || !Slychac(bb) || (aa.position - bb.position).sqrMagnitude > 36f) return false;
        rozmowcaA = a; rozmowcaB = b;
        Charakter(a,BraxObozCharaktery.Sytuacja.Zaczepka,b);
        Charakter(b,BraxObozCharaktery.Sytuacja.Odpowiedz,a);
        nastepnaRozmowa = BraxObozCharaktery.Dla(a).OdstepRozmowy;
        return true;
    }

    bool Slychac(Transform t) => t && t.gameObject.activeInHierarchy && gracz &&
        (t.position - gracz.transform.position).sqrMagnitude < 18f * 18f;

    void Dodaj(int mowi, int adresat, string profil, string tekst, string przydzial,bool tekstowa=false)
    {
        if (kolejka.Count >= LimitKolejki) return;
        kolejka.Enqueue(new Kwestia { mowi = mowi, adresat = adresat, profil = profil,
            tekst = tekst, przydzial = przydzial,tekstowa=tekstowa });
    }

    void SprawdzNagrania()
    {
        braki.Clear();
        Sprawdz("TRENER", Zbiorka); Sprawdz("TRENER", KoniecDnia);
        foreach (var tekst in OgolnePolecenia) Sprawdz("TRENER", tekst);
        foreach (var tekst in OdpowiedziMezczyzn) Sprawdz("BRAX", tekst);
        foreach (var tekst in OdpowiedziKobiet) Sprawdz("NYXA", tekst);
        Sprawdz("BRAX", "NASTĘPNA RUNDA?"); Sprawdz("NYXA", "TO WSZYSTKO, NA CO CIĘ STAĆ?");
        Sprawdz("BRAX", "TERAZ ZROBIĘ TO PORZĄDNIE."); Sprawdz("NYXA", "NIE CIESZ SIĘ ZA BARDZO.");
        NagraniaDostepne = braki.Count == 0;
    }

    void Sprawdz(string profil, string tekst)
    {
        if (BraxObozGlosy.MaNagranie(profil, tekst)) return;
        string klucz = profil + "|" + tekst;
        if (braki.Add(klucz)) Debug.LogWarning("OBÓZ · brak nagrania rozmowy: " + klucz, this);
        NagraniaDostepne = false;
    }

    void Update()
    {
        if (!gracz || !gracz.ready || BraxEkranStartowy.Czeka) return;
        if (pauza != gracz.Paused)
        {
            pauza = gracz.Paused;
            if (grajace) { if (pauza) grajace.Pause(); else grajace.UnPause(); }
        }
        if (pauza) return;
        float dt = Time.deltaTime;
        nastepnaRozmowa = Mathf.Max(0f, nastepnaRozmowa - dt);
        if (rozmowcaA >= 0)
        {
            var a = liga.Aktor(rozmowcaA); var b = liga.Aktor(rozmowcaB);
            if (!Slychac(a) || !Slychac(b) || (a.position - b.position).sqrMagnitude > 36f || BraxObozWalka.Trwa)
            { Przerwij(); return; }
        }
        if (pozostalo > 0f)
        {
            pozostalo = Mathf.Max(0f, pozostalo - dt);
            if (pozostalo > 0f || (grajace && grajace.isPlaying)) return;
            przerwa = PrzyStoleTrwa||serwisStolu ? .19f : PodsumowanieDniaTrwa ? .16f : Odstep;
        }
        if (grajace && grajace.isPlaying) return;
        przerwa = Mathf.Max(0f, przerwa - dt);
        if (przerwa > 0f) return;
        MowiacyId = null;
        if (kolejka.Count == 0)
        {
            if(PodsumowanieDniaTrwa){PodsumowanyDzien=wieczor;PodsumowanieDniaTrwa=false;}
            if(odprawa)OdprawaZakonczona=true;
            odprawa = false; Napis = PrzydzialTeraz = gestOgniska = "";
            rozmowcaA = rozmowcaB = -1; PrzyStoleTrwa=serwisStolu=false;
            MowiTrener = false; MowiZawodnik = Adresat = -1;
            return;
        }
        // Polecenie z dawnego trenera może jeszcze kończyć nagranie przed odprawą.
        if (BraxObozGlosy.MowiKtos) return;
        var k = kolejka.Dequeue();
        var aktor = k.aktor ? k.aktor : k.mowi == -1 ? trener : k.mowi>=0 ? liga.Aktor(k.mowi) : null;
        if (!aktor || !aktor.gameObject.activeInHierarchy) { Przerwij(); return; }
        AudioSource zrodlo=null;BraxObozTwarzRuch twarz=null;float dlugosc=0f;
        // New authored personalities are text. They do not create an audio
        // source, claim a recording or animate speech without actual audio.
        if(!k.tekstowa)
        {
            if (!zrodla.TryGetValue(aktor, out zrodlo) || !zrodlo)
                zrodla[aktor] = zrodlo = BraxObozGlosy.Zrodlo(aktor.gameObject, 45f * BraxObozZawodnik.K);
            if (!twarze.TryGetValue(aktor, out twarz) || !twarz)
                twarze[aktor] = twarz = aktor.GetComponentInChildren<BraxObozTwarzRuch>(true);
            dlugosc=BraxObozGlosy.Mow(k.profil,k.tekst,zrodlo);Sprawdz(k.profil,k.tekst);
        }
        if(!k.tekstowa && (odprawa||PodsumowanieDniaTrwa) && dlugosc<=0f)
        {
            // Missing mandatory speech cannot advance this checkpoint.
            Przerwij();return;
        }
        grajace = zrodlo;
        // Ambient dialogue can carry gesture timing even without audio.
        pozostalo = dlugosc > 0f ? dlugosc : Mathf.Clamp(k.tekst.Length * .055f, 1.4f, 4f);
        if (twarz) { twarz.glos = zrodlo; if (dlugosc > 0f) twarz.Mow(dlugosc); }
        if(PodsumowanieDniaTrwa)
        {
            gestOgniska=k.tekst;
            Napis=PrzydzialTeraz="";
        }
        else
        {
            Napis = (k.imie??(k.mowi == -1 ? "TRENER" : BraxLigaTabela.Imiona[k.mowi])) + ": " + k.tekst;
            PrzydzialTeraz = k.przydzial;
        }
        MowiTrener = k.mowi == -1; MowiZawodnik = k.mowi>=0?k.mowi:-1; Adresat = k.adresat;
        MowiacyId = dlugosc > 0f && k.mowi >= 0 && k.mowi < BraxLigaTabela.Id.Length ? BraxLigaTabela.Id[k.mowi] : null;
    }

    public void Przerwij()
    {
        OdprawaZakonczona=false;PodsumowanieDniaTrwa=false;
        kolejka.Clear();
        if (grajace) grajace.Stop();
        grajace = null; pozostalo = przerwa = 0f; odprawa = false; pauza = false;
        rozmowcaA = rozmowcaB = -1; PrzyStoleTrwa=serwisStolu=false;
        Napis = PrzydzialTeraz = gestOgniska = ""; MowiTrener = false; MowiZawodnik = Adresat = -1;
        MowiacyId = null;
    }
    void OnDisable() { Przerwij();if(liga&&liga.Rozmowy==this)liga.Rozmowy=null; }
}

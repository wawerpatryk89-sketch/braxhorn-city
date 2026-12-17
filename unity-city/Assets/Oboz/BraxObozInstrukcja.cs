using System;
using UnityEngine;

// A card owns only the pending start. No activity, timer, energy cost or result
// is started until its callback is accepted, with all controls released.
[DefaultExecutionOrder(-160)]
public sealed class BraxObozInstrukcja : MonoBehaviour
{
    public enum Typ
    {
        Bieznia, Sprint, Okrazenie, Tarcze, Lina, Drazek, Skakanka, Uniki, Gruszka,
        Opona, Sanie, Bale, LinaPara, Porecze, Fale, Skrzynie, Plotki, Stopien,
        Rozgrzewka, Rower, Wyciskanie, Brzuszki, Hantle, Kettlebell,
        Worki, Techniki, Sparing, Turniej
    }

    public sealed class Profil
    {
        public readonly Typ Rodzaj;
        public readonly string Tytul, Cel, Sterowanie, Zasady, Proba, Wynik;
        public Profil(Typ rodzaj,string tytul,string cel,string sterowanie,string zasady,string proba,string wynik)
        {Rodzaj=rodzaj;Tytul=tytul;Cel=cel;Sterowanie=sterowanie;Zasady=zasady;Proba=proba;Wynik=wynik;}
    }

    static string Miejsca=>" Miejsca 1–"+BraxObozPlan.Liga.N+" dają "+BraxObozPlan.Liga.N+"–1 pkt. Remis oznacza wspólne miejsce.";
    static string Liga=>" W dniach 1–5 liga zachowuje najlepszy wynik."+Miejsca;
    const string Procent="Wynik to procent pełnych cykli wykonanych bez błędu.";
    const string Fazowe="Naciskaj nazwany przycisk na ekranie, gdy kończy się poprzedni ruch. Joystick nie jest potrzebny.";
    const string Rytm="Zła kolejność lub spóźnienie obniża skuteczność. Poczekaj na właściwy ruch; samo szybkie klikanie nie zalicza faz.";

    // Deliberately separate profiles: every apparatus describes its own input,
    // stopping rule and real result. The spring bag does not promise a record.
    public static Profil Dla(Typ typ)
    {
        switch(typ)
        {
            case Typ.Bieznia:return new Profil(typ,"BIEŻNIA · TEMPO",
                "Biegnij w tempie taśmy i jak najdłużej utrzymuj zielony zakres.",
                "Naciśnij START, potem LEWY, aby uruchomić zegar. Naciskaj na zmianę LEWY / PRAWY. Na komputerze użyj A / D albo strzałek w lewo i w prawo.",
                "Taśma zmienia tempo co 16 s. Utrzymuj biały znacznik w zielonym polu. Przy krawędzi próba się kończy. Po pauzie zacznij od LEWY.",
                "Do zapisu potrzeba co najmniej 10 s od pierwszego kroku. Zadanie dnia wymaga łącznie 10 s w zielonym polu w jednej próbie. STOP kończy próbę.",
                "Liczy się czas w zielonym zakresie. Im dłużej utrzymasz tempo, tym lepiej. Liga przyjmuje wynik po wspólnym śniadaniu, do zatwierdzenia wyników dnia."+Liga);
            case Typ.Sprint:return new Profil(typ,"SPRINT · 100 M",
                "Pokonaj 100 m szybciej od rywala.",
                "Przed sygnałem puść joystick. Po START wychyl go w górę: wyżej = szybszy bieg. Na komputerze: W / strzałka w górę, z Shift pełne tempo.",
                "Czekaj na sygnał startu. Falstart opóźnia start o 0,65 s. Biegniesz własnym torem; nie musisz skręcać.",
                "Jedna próba na 100 m, limit 50 s. PRZERWIJ przed metą kończy Twój bieg bez wyniku. Po finiszu zaczekaj na rywala.",
                "Zapis: czas na mecie i rekord 100 m. Krótszy czas wygrywa."+Liga);
            case Typ.Okrazenie:return new Profil(typ,"OKRĄŻENIE · CZTERY TORY",
                "Ukończ całe okrążenie po swoim torze. W planie dnia startują kolejno grupy 4, 4 i 2 osób.",
                "Po 3–2–1 i sygnale START naciskaj na zmianę LEWY / PRAWY. Na komputerze: A / D albo strzałki lewo / prawo. Postać sama trzyma swój tor.",
                "Równe, naprzemienne dotknięcia zwiększają tempo. Przytrzymanie, powtarzanie jednej strony lub dwa przyciski naraz nie przyspieszają. Falstart daje 0,65 s kary.",
                "Jedno okrążenie 555,50 m, limit 210 s. Każdy uczestnik ma własny czas mety. Po finiszu zaczekaj na pozostałych.",
                "W dniach 1–7 liczy się najlepszy czas pełnego okrążenia. Krótszy czas daje lepsze miejsce. Przerwanie przed metą nie zalicza biegu."+Miejsca);
            case Typ.Tarcze:return new Profil(typ,"TARCZE · CZTERY CIOSY",
                "Wykonuj pokazywany cios i trafiaj w prawdziwą tarczę partnera.",
                "Wybierz podświetlony przycisk: LEWY PROSTY, PRAWY PROSTY, PRAWY HIGH KICK albo PRAWY LOW KICK. Joystick pozwala poprawić dystans do tarczy.",
                "Liczy się kontakt właściwej ręki lub nogi z tarczą. Zły cios albo pudło można poprawić w tym samym oknie. Jedno okno daje najwyżej jedno zaliczenie.",
                "12 poleceń, każde trwa pełne 3 s. Po trafieniu czekaj na następne polecenie. Wcześniejsze użycie ZAKOŃCZ przerywa próbę bez zapisu.",
                "Zapis: procent zaliczonych okien z 12. Więcej trafień daje lepszy wynik."+Liga);
            case Typ.Lina:return new Profil(typ,"LINA · TRZY WEJŚCIA",
                "Wejdź po linie trzy razy możliwie szybko.",
                "Naciskaj LEWA ↑ / PRAWA ↑ na zmianę, zaczynając od lewej. Każde naciśnięcie zleca rzeczywisty przechwyt ręki.",
                "Pomylenie ręki kończy bieżące wejście i wymaga jego powtórzenia. Zegar nadal biegnie. Podczas zjazdu poczekaj na ponowny chwyt.",
                "Zegar rusza przy pierwszym przechwycie. Mierzy też zjazdy i zatrzymuje się na dole po trzecim udanym wejściu.",
                "Liczy się łączny czas trzech wejść i zjazdów. Krótszy czas jest lepszy. PRZERWIJ kończy próbę bez zapisu."+Liga);
            case Typ.Drazek:return new Profil(typ,"DRĄŻEK · PEŁNE POWTÓRZENIA",
                "Wykonaj cel aktualnego poziomu: "+BraxStatystyki.CelDrazka+" pełnych podciągnięć.",
                "Najpierw PODSKOCZ, potem na zmianę PODCIĄGNIJ ↑ i OPUŚĆ ↓. Na komputerze: spacja, następnie strzałki góra / dół.",
                "Zmieniaj fazę dopiero po zakończeniu ruchu. Powtórzenie liczy się po podciągnięciu i pełnym opuszczeniu. Przycisk ZEJDŹ kończy próbę.",
                "Zegar mierzy czas serii. Po zejściu przed osiągnięciem celu zachowasz wynik częściowy, a zadanie pozostanie otwarte.",
                "Zapis: liczba pełnych powtórzeń i czas. Więcej powtórzeń wygrywa, przy remisie krótszy czas."+Liga);
            case Typ.Skakanka:return new Profil(typ,"SKAKANKA · SERIA BEZ BŁĘDU",
                "Zbuduj jak najdłuższą serię poprawnych skoków.",
                "Obserwuj obrót linki i naciskaj SKOCZ w odpowiedniej chwili. Na komputerze: spacja. Jeden przycisk uruchamia jeden skok.",
                "Linka musi przejść pod obiema stopami. Zaczepienie albo pominięcie skoku zeruje bieżącą serię. Udane skoki stopniowo zwiększają tempo.",
                "Bez limitu. Zadanie dnia wymaga serii 12 skoków bez błędu. ZAKOŃCZ zapisuje próbę po bezpiecznym lądowaniu.",
                "Zapis lokalny: suma skoków i najlepsza seria. Liga porównuje najlepszą serię bez błędu; więcej jest lepiej."+Liga);
            case Typ.Uniki:return new Profil(typ,"GRUSZKA · UNIKI",
                "Zalicz 12 prawidłowych uników przed wracającą gruszką.",
                "Najpierw UDERZ, aby rozbujać gruszkę ponad czerwoną linię. Kiedy gruszka wraca, naciśnij podświetloną strzałkę UNIK L / UNIK P.",
                "Liczą się ruch głowy, właściwa strona i wystarczające rozbujanie. Trafienie gruszką, zła strona albo zbyt słabe rozbujanie to błąd. W razie potrzeby uderz ponownie.",
                "Do 12 zaliczonych uników. ZAKOŃCZ wcześniej przerywa próbę.",
                "Zapis po ukończeniu: 100 × uniki / (uniki + błędy). Wyższa skuteczność daje lepsze miejsce."+Liga);
            case Typ.Gruszka:return new Profil(typ,"GRUSZKA SPRĘŻYNOWA · KONTAKT",
                "Trafiaj w poruszającą się gruszkę i wyczuj jej powrót.",
                "Wybierz LEWA lub PRAWA, gdy gruszka jest w zasięgu. Poczekaj na powrót pięści. Kreska oznacza brak ciosu w zasięgu tej ręki.",
                "Punkt na liczniku trafień wymaga rzeczywistego kontaktu pięści z gruszką. Uderzenie poza zasięgiem jest pudłem.",
                "Swobodne ćwiczenie bez limitu. ZAKOŃCZ pozwala odejść od stanowiska.",
                "Licznik pokazuje trafienia tej sesji. To ćwiczenie nie zapisuje rekordu ani osobnych punktów do klasyfikacji.");
            case Typ.Opona:return new Profil(typ,"OPONA · PRZETACZANIE",
                "Przetocz oponę w 6 pełnych cyklach.",Fazowe,
                "PODWAŻ, potem PRZETOCZ, zanim opona wróci. Po przewrocie zawodnik sam przejdzie na drugą stronę. Poczekaj, aż znów pojawi się PODWAŻ.",
                "6 cykli po dwa ruchy. Bez osobnego limitu całej serii.",Procent+Liga);
            case Typ.Sanie:return new Profil(typ,"SANIE · PCHANIE",
                "Przepchnij wybrane obciążenie w 12 pełnych cyklach kroków.",
                "Naciskaj LEWA NOGA / PRAWA NOGA na zmianę. Obciążenie wybierasz przed startem; joystick jest wyłączony na czas serii.",
                "Zacznij spokojnie, utrzymuj rytm, przyspiesz na finiszu. Za duży ciężar lub zmęczenie może zatrzymać próbę. Liczą się wyłącznie pełne cykle.",
                "12 cykli. Nieudana próba pozwala dobrać lżejszy ciężar i spróbować ponownie.",
                "Zapis: (wybrany ciężar + 20) × zaliczone cykle. Więcej jest lepiej; niepełna próba nie zalicza całego zadania."+Liga);
            case Typ.Bale:return new Profil(typ,"BALE · PRZENOSZENIE",
                "Podejdź do bala lub worka. Przenieś bliższy przedmiot 6 razy.",Fazowe,
                "Zachowaj kolejność PODNIEŚ → PRZENIEŚ → ODŁÓŻ. Zaczekaj na koniec każdej fazy; zły ruch lub spóźnienie psuje cały cykl.",
                "6 cykli po trzy fazy. Bez osobnego limitu całej serii.",
                "Zapis: procent czysto wykonanych pełnych cykli."+Liga);
            case Typ.LinaPara:return new Profil(typ,"PRZECIĄGANIE LINY · PARA",
                "Przeciągnij partnera na swoją stronę, budując przewagę.",
                "W odpowiednim rytmie wybieraj CIĄGNIJ / ZAPRZYJ SIĘ. Obserwuj przesunięcie liny i następny ruch.",
                "Poprawna faza zwiększa przewagę; pomyłka lub spóźnienie oddaje przewagę partnerowi. Samo przytrzymanie przycisku nie wystarczy.",
                "Próba kończy się przy przewadze 1,50 m którejkolwiek strony lub po 10 cyklach.",
                "Zapis: wynik przewagi 0–100%; ponad 50% to wygrana, 50% remis. Partner dostaje wynik dopełniający do 100%."+Liga);
            case Typ.Porecze:return new Profil(typ,"PORĘCZE · PODPORY",
                "Wykonaj 8 pełnych zejść i wypchnięć.",Fazowe,
                "OPUŚĆ, następnie WYPCHNIJ. Zmęczenie wydłuża fazę wypchnięcia. Zła kolejność albo spóźnienie obniża ocenę cyklu.",
                "8 cykli. Tempo dostosowuje się do ruchu postaci.",
                "Zapis: procent czystych pełnych cykli."+Liga);
            case Typ.Fale:return new Profil(typ,"LINY TRENINGOWE · FALE",
                "Wykonaj 14 cykli naprzemiennych fal.",
                "Naciskaj LEWA FALA / PRAWA FALA zgodnie z ruchem rąk. Joystick nie bierze udziału w ćwiczeniu.",
                "Utrzymuj naprzemienność. Końcówka serii jest szybsza; spóźnienie lub ponowienie tej samej strony zmniejsza skuteczność.",
                "14 cykli, czyli 28 faz falowania.",Procent+Liga);
            case Typ.Skrzynie:return new Profil(typ,"SKRZYNIE · SKOK I LĄDOWANIE",
                "Pokonaj wskazane skrzynie i wróć na matę w dwóch obiegach trasy.",
                "Joystikiem podejdź do zaznaczonego celu. Użyj przycisku SKOCZ, aby wskoczyć na skrzynię. Na komputerze użyj spacji.",
                "Zaliczenie wymaga skoku i rzeczywistego lądowania na wskazanej skrzyni. Samo podejście albo minięcie znacznika nie wystarczy.",
                "Dwa obiegi wskazanych punktów, limit 60 s.",
                "Zapis: procent zaliczonych punktów trasy. Więcej punktów daje lepszy wynik."+Liga);
            case Typ.Plotki:return new Profil(typ,"DRABINKA I PŁOTKI · TRASA",
                "Przejdź kolejne pola i przeskocz płotki, dwukrotnie pokonując trasę.",
                "Joystikiem prowadź postać do kolejnego znacznika. Przy płotku użyj przycisku SKOCZ lub spacji na komputerze.",
                "Pola zaliczaj w podanej kolejności. Płotek wymaga przejścia nad poprzeczką w powietrzu i dotarcia do pola za nim.",
                "20 punktów do zaliczenia, limit 45 s.",
                "Zapis: procent zaliczonych punktów. Przebiegnięcie obok płotka nie daje zaliczenia."+Liga);
            case Typ.Stopien:return new Profil(typ,"STOPNIE · WEJŚCIA",
                "Wykonaj 10 pełnych wejść na stopień i zejść na matę.",Fazowe,
                "WEJDŹ, potem ZEJDŹ. W drugiej części serii tempo rośnie. Zmieniaj fazy zgodnie z ruchem stopy.",
                "10 cykli po dwa ruchy.",Procent+Liga);
            case Typ.Rozgrzewka:return new Profil(typ,"ROZGRZEWKA · MOBILNOŚĆ",
                "Wykonaj 6 spokojnych cykli rozciągnięcia i rozluźnienia.",Fazowe,
                "ROZCIĄGNIJ, następnie ROZLUŹNIJ. Ruch ma zostać ukończony przed zmianą fazy. Szybkie powtarzanie jednego przycisku nie pomaga.",
                "6 cykli po dwie fazy.",Procent+Liga);
            case Typ.Rower:return new Profil(typ,"ROWER · OBROTY PEDAŁÓW",
                "Wykonaj 18 cykli pedałowania na wybranym oporze.",
                "Naciskaj LEWY PEDAŁ / PRAWY PEDAŁ na zmianę. Wybierz opór 1–5 przed startem; joystick nie służy do pedałowania.",
                "Dostosuj rytm do rozgrzewki, przyspieszenia, odpoczynku i finiszu. Większy opór zmienia tempo i zwęża czas na poprawną zmianę.",
                "Licznik roweru pokazuje wszystkie wykonane obroty. Do wyniku zalicza się tylko obroty z obiema fazami w rytmie.",
                "Wynik to wybrany opór × liczba zaliczonych obrotów."+Liga);
            case Typ.Wyciskanie:return new Profil(typ,"WYCISKANIE · SZTANGA",
                "Wykonaj 8 powtórzeń z wybranym ciężarem.",
                "Po wyborze ciężaru naciskaj OPUŚĆ SZTANGĘ / WYCIŚNIJ, kończąc każdy ruch przed następnym.",
                "Za duży ciężar lub narastające zmęczenie może zatrzymać wyciskanie. Niepełny ruch nie jest powtórzeniem; po nieudanej próbie możesz zmniejszyć ciężar.",
                "8 pełnych powtórzeń. Wybrany ciężar zawiera gryf.",
                "Zapis: kilogramy × zaliczone powtórzenia. Więcej jest lepiej; niepełna próba nie zalicza całego zadania."+Liga);
            case Typ.Brzuszki:return new Profil(typ,"BRZUSZKI · PEŁNY ZAKRES",
                "Wykonaj 10 kontrolowanych powtórzeń.",Fazowe,
                "UNIEŚ TUŁÓW, potem OPUŚĆ. Wraz ze zmęczeniem unoszenie trwa dłużej. Pomyłka lub spóźnienie pogarsza ocenę pełnego cyklu.",
                "10 cykli po dwa ruchy.",
                "Zapis: procent czystych pełnych powtórzeń."+Liga);
            case Typ.Hantle:return new Profil(typ,"HANTLE · OBIE RĘCE",
                "Wykonaj 10 cykli ćwiczenia prawą i lewą ręką.",
                "Wybierz ciężar na rękę. UGNIJ i WYPROSTUJ prawą, następnie UGNIJ i WYPROSTUJ lewą — zgodnie z podpisem przycisku.",
                "Pełny cykl wymaga obu rąk. Za duży ciężar, spóźnienie lub zmęczenie może zatrzymać próbę; licznik pomija niedokończony cykl.",
                "10 cykli po cztery fazy ruchu.",
                "Zapis: ciężar jednej hantli × zaliczone cykle. Więcej jest lepiej; niepełna próba nie zalicza całego zadania."+Liga);
            case Typ.Kettlebell:return new Profil(typ,"KETTLEBELL · WYMACHY",
                "Wykonaj 12 pełnych wymachów z wybranym odważnikiem.",
                "Po wyborze ciężaru naciskaj WYMACH / POWRÓT zgodnie z ruchem odważnika.",
                "Kontroluj powrót i poczekaj na kolejną fazę. Za duży ciężar lub zmęczenie może przerwać próbę; niedokończony wymach nie liczy się.",
                "12 cykli po dwie fazy.",
                "Zapis: kilogramy × zaliczone cykle. Więcej jest lepiej; po nieudanej próbie dobierz lżejszy odważnik."+Liga);
            case Typ.Worki:return new Profil(typ,"WOREK · TRAFIENIA I KOMBINACJE",
                "W dodatkowym treningu na worku zbieraj trafienia, w tym kopnięcia i trafienia w COMBO.",
                "P1 / P2 to ciosy ręką, K1 / K2 kopnięcia, COMBO to kombinacja. Joystikiem poprawiaj odległość i ustawienie do worka.",
                "Liczy się rzeczywisty kontakt z workiem. Cios w powietrze nie zalicza trafienia. Karta dotyczy tego podejścia; możesz odejść w każdej chwili.",
                "Bez limitu czasu. Przy otwarciu karty masz "+BraxObozPlan.Postep(BraxObozPlan.Zadanie.Worki)+".",
                "Po wspólnym śniadaniu do zatwierdzenia wyników dnia liczy się średnia procentowa realizacji trzech celów."+Liga);
            case Typ.Techniki:return new Profil(typ,"TRENING · TECHNIKI WALKI",
                "W dodatkowym treningu z partnerem ćwicz trafienia i bloki.",
                "P1 / P2: ręce. K1 / K2: nogi. GARDA: blok, U: unik, CHWYT: wejście w chwyt. Strzałki przesuwają w osi walki. Wybierz ćwiczenie w panelu treningu.",
                "Zdobywasz trafienie, gdy partner nie zablokuje ciosu. Do obrony liczy się skuteczny blok. Przycisk TRYB zmienia zachowanie partnera.",
                "Bez limitu czasu. WYJDŹ kończy ćwiczenie. Przy otwarciu karty masz "+BraxObozPlan.Postep(BraxObozPlan.Zadanie.Technika)+".",
                "Od wspólnego śniadania do zatwierdzenia wyników dnia liga liczy średni procent realizacji obu celów. Nie zapisuje zwycięstwa ani punktów za sparing."+Liga);
            case Typ.Sparing:return new Profil(typ,"SPARING · MECZ TRENINGOWY",
                "Po zadaniach dnia rozegraj wymagany sparing z przydzielonym partnerem.",
                "P1 / P2: ręce. K1 / K2: nogi. GARDA: blok, U: unik, CHWYT: chwyt, strzałki: dystans. COMBO wymaga energii widocznej na pasku.",
                "Rundę wygrywa większa ilość zdrowia na końcu lub KO. Wygrywa zawodnik z większą liczbą wygranych rund; równy wynik meczu oznacza remis.",
                "Maksymalnie 3 rundy po 90 s, do 2 wygranych rund. Odliczanie rusza dopiero po zamknięciu karty.",
                "Wymagane sparingi dnia: zwycięstwo 3 pkt, remis 1, przegrana 0. Kolejne rozegrania są towarzyskie i nie mnożą dziennego wyniku.");
            case Typ.Turniej:return new Profil(typ,"TURNIEJ · MECZ KLASYFIKACYJNY",
                BraxObozPlan.Liga.KazdyZKazdym?"Każdy z każdym bez rewanżów. Dzień 6 – trzy walki przed obiadem i dwie po. Dzień 7 – po dwie.":
                "W dniach 6–7 rozegraj zaplanowany mecz turnieju. Przed pierwszą walką sprawdź werdykty na tablicy.",
                "P1 / P2: ręce. K1 / K2: nogi. GARDA: blok, U: unik, CHWYT: chwyt, strzałki: dystans. COMBO korzysta z energii.",
                "Rundę rozstrzyga KO lub stan zdrowia po czasie. Wygrywasz po dwóch zwycięskich rundach lub prowadząc po trzeciej.",
                "Runda trwa do 90 s. "+(BraxObozPlan.Liga.formatTurnieju==2?
                    "W grupach możliwy jest remis. W dniu 7 przy remisie po trzech rundach grasz dogrywkę aż do rozstrzygnięcia.":
                    "Po trzech rundach równy wynik oznacza remis."),
                "Wygrana daje 3 pkt, remis 1, porażka 0. "+(BraxObozPlan.Liga.formatTurnieju==2?
                    "W grupie remisy rozstrzygają kolejno bilans rund, wygrane i numer zawodnika. O końcowych miejscach decydują walki dnia 7. ":
                    BraxObozPlan.Liga.KazdyZKazdym?"Przy remisie decydują bilans rund, wygrane i numer rozstawienia. ":
                    "Przy remisie decydują bilans rund i wygrane. ")+"Miejsca 1–"+BraxObozPlan.Liga.N+" w kategorii walk dają "+(5*BraxObozPlan.Liga.N)+"–5 pkt klasyfikacji.");
            default:throw new ArgumentOutOfRangeException(nameof(typ),typ,"Nieznana instrukcja obozu");
        }
    }

    public static Profil DlaStanowiska(BraxObozTrainingStation st,BraxObozObciazenie obciazenie)
    {
        var program=BraxObozTrainingStation.Program(st.label);
        Typ typ;
        switch(program.ruch)
        {
            case "OPONA":typ=Typ.Opona;break;
            case "SANIE":typ=Typ.Sanie;break;
            case "BALE":typ=Typ.Bale;break;
            case "PRZECIAGANIE":typ=Typ.LinaPara;break;
            case "PORECZE":typ=Typ.Porecze;break;
            case "FALE":typ=Typ.Fale;break;
            case "SKOK_TOR":typ=(st.label??"").StartsWith("DRABINKA",StringComparison.OrdinalIgnoreCase)?Typ.Plotki:Typ.Skrzynie;break;
            case "STOPIEN":typ=Typ.Stopien;break;
            case "ROZGRZEWKA":typ=Typ.Rozgrzewka;break;
            case "ROWER":typ=Typ.Rower;break;
            case "WYCISKANIE":typ=Typ.Wyciskanie;break;
            case "BRZUSZKI":typ=Typ.Brzuszki;break;
            case "HANTLE":typ=Typ.Hantle;break;
            case "KETTLEBELL":typ=Typ.Kettlebell;break;
            default:
                if(!st.tarcze)throw new InvalidOperationException("Stanowisko bez własnej instrukcji: "+st.label);
                typ=Typ.Tarcze;break;
        }
        var p=DlaProby(typ,st.Punktowana);
        if(!obciazenie.Aktywne)return p;
        return new Profil(p.Rodzaj,p.Tytul,p.Cel+" Wybrano: "+obciazenie.Opis+".",p.Sterowanie,p.Zasady,p.Proba,p.Wynik);
    }

    static Profil DlaProby(Typ typ,bool punktowana)
    {
        var p=Dla(typ);
        return punktowana?p:new Profil(p.Rodzaj,p.Tytul,p.Cel,p.Sterowanie,p.Zasady,p.Proba,
            "Trening próbny poza bieżącym etapem planu. Bez zapisu wyniku, zmiany statystyk i kosztu energii.");
    }

    static BraxObozInstrukcja inst;
    static MonoBehaviour zatwierdzoneZrodlo;
    static BraxGymPlayer zatwierdzonyGracz;
    MonoBehaviour zrodlo;
    BraxGymPlayer gracz;
    Func<bool> rozpocznij;
    Profil profil;
    int dzien,oboz,zawodnik,poKlatce;
    bool czekaNaPuszczenie,pokazKarte;
    Vector2 przewiniecie;
    GUIStyle naglowek,tekst,etykieta,przycisk,marka;
    int font=-1;
    public static bool Trwa=>inst && inst.profil!=null;
    public static bool Blokuje(BraxGymPlayer kto)=>Trwa && inst.gracz==kto;
    public static Profil Aktualna=>Trwa?inst.profil:null;

    public static bool Przed(MonoBehaviour wlasciciel,BraxGymPlayer player,Typ typ,Func<bool> start,bool punktowana=true)
        =>Przed(wlasciciel,player,DlaProby(typ,punktowana),start);

    // true = the request was consumed by the modal (or rejected while blocked).
    // false = this exact owner is executing its confirmed callback right now.
    public static bool Przed(MonoBehaviour wlasciciel,BraxGymPlayer player,Profil opis,Func<bool> start)
    {
        if(wlasciciel==zatwierdzoneZrodlo && player==zatwierdzonyGracz && zatwierdzoneZrodlo)return false;
        if(!wlasciciel || !wlasciciel.isActiveAndEnabled || !player || !player.ready || player.Paused || opis==null || start==null)return true;
        if(Trwa || player.BlokadaObozu)return true;
        if(!inst)inst=player.gameObject.AddComponent<BraxObozInstrukcja>();
        inst.enabled=true;inst.zrodlo=wlasciciel;inst.gracz=player;inst.profil=opis;inst.rozpocznij=start;
        inst.dzien=BraxObozPlan.Dzien;inst.oboz=BraxObozPlan.Oboz;inst.zawodnik=BraxObozPlan.Liga.zawodnik;
        inst.pokazKarte=false;inst.czekaNaPuszczenie=false;inst.przewiniecie=Vector2.zero;
        return true;
    }

    public static void Przerwij(BraxGymPlayer kto)
    {if(inst && (!kto || inst.gracz==kto))inst.Wroc();}
    public void Zaczynam(){if(profil==null || czekaNaPuszczenie)return;czekaNaPuszczenie=true;poKlatce=Time.frameCount+1;}
    public void PominInstrukcje()=>Zaczynam();
    public void Wroc(){profil=null;rozpocznij=null;zrodlo=null;gracz=null;czekaNaPuszczenie=false;}
    void OnDisable(){Wroc();if(inst==this)inst=null;}
    void OnDestroy(){if(inst==this)inst=null;}

    void Update()
    {
        if(profil==null)return;
        if(!gracz || !gracz.isActiveAndEnabled || !zrodlo || !zrodlo.isActiveAndEnabled ||
            dzien!=BraxObozPlan.Dzien || oboz!=BraxObozPlan.Oboz || zawodnik!=BraxObozPlan.Liga.zawodnik)
        {Wroc();return;}
        if(gracz.Paused || !czekaNaPuszczenie || Time.frameCount<=poKlatce || Input.touchCount>0 || Input.GetMouseButton(0) || Input.anyKey)return;
        var start=rozpocznij;var wlasciciel=zrodlo;var player=gracz;
        Wroc();
        zatwierdzoneZrodlo=wlasciciel;zatwierdzonyGracz=player;
        try{if(start!=null && !start())BraxSport.Pokaz("STANOWISKO JEST TERAZ NIEDOSTĘPNE",2f);}
        finally{zatwierdzoneZrodlo=null;zatwierdzonyGracz=null;}
    }

    static readonly Color Papier=new Color(.965f,.943f,.886f), Atrament=new Color(.14f,.13f,.11f), Zloto=new Color(.56f,.41f,.18f);
    static void Prostokat(Rect r,Color kolor)
    {var c=GUI.color;GUI.color=kolor;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=c;}
    static GUIStyle Styl(int size,bool bold,Color kolor,bool wrap=true)
    {
        var s=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,wordWrap=wrap,richText=false,padding=new RectOffset(0,0,0,0)};
        s.normal.textColor=kolor;return s;
    }
    void Style(int px)
    {
        if(font==px)return;font=px;
        tekst=Styl(px,false,Atrament);etykieta=Styl(Mathf.Max(11,px-2),true,Zloto);
        naglowek=Styl(Mathf.RoundToInt(px*1.58f),true,Atrament);
        marka=Styl(Mathf.Max(11,px-1),true,Zloto,false);
        przycisk=Styl(px,true,Atrament,false);przycisk.alignment=TextAnchor.MiddleCenter;
    }
    public static Rect Karta(Rect safe)
    {
        float margines=Mathf.Clamp(Mathf.Min(safe.width,safe.height)*.045f,10f,30f);
        float w=Mathf.Min(1040f,safe.width-2f*margines),h=Mathf.Min(1200f,safe.height-2f*margines);
        return new Rect(safe.center.x-w*.5f,safe.center.y-h*.5f,w,h);
    }
    bool Guzik(Rect r,string label,bool glowny)
    {
        Prostokat(r,glowny?Atrament:new Color(.88f,.84f,.74f));
        var kolor=przycisk.normal.textColor;przycisk.normal.textColor=glowny?Papier:Atrament;
        GUI.Label(r,label,przycisk);przycisk.normal.textColor=kolor;
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    float Sekcja(float x,float y,float width,string numer,string tytul,string opis)
    {
        GUI.Label(new Rect(x,y,width,font*1.4f),numer+"  "+tytul,etykieta);y+=font*1.65f;
        float h=tekst.CalcHeight(new GUIContent(opis),width);
        GUI.Label(new Rect(x,y,width,h),opis,tekst);return h+font*2.6f;
    }
    void OnGUI()
    {
        if(profil==null || !gracz || gracz.Paused)return;
        int oldDepth=GUI.depth;GUI.depth=-20;
        var safe=BraxGui.BezpiecznyProstokat();var r=Karta(safe);
        if(!pokazKarte)
        {
            float bok=Mathf.Clamp(Mathf.Min(r.width,r.height)*.15f,44f,80f);
            float krok=Mathf.Min(r.width*.32f,bok*1.55f);
            int decyzja=-1;
            for(int i=0;i<3;i++)
            {
                var pole=new Rect(r.center.x+(i-1)*krok-bok*.5f,r.yMax-bok,bok,bok);
                var kolor=GUI.color;
                GUI.color=i==2?Zloto:Atrament;
                GUI.DrawTexture(pole,BraxIkony.Kolo);
                GUI.color=Papier;
                float marg=bok*.17f;
                GUI.DrawTexture(new Rect(pole.x+marg,pole.y+marg,bok-2*marg,bok-2*marg),
                    i==0?BraxIkony.Wroc:i==1?BraxIkony.Info:BraxIkony.Skok);
                GUI.color=kolor;
                if(GUI.Button(pole,GUIContent.none,GUIStyle.none))decyzja=i;
            }
            GUI.depth=oldDepth;
            if(!czekaNaPuszczenie)
            {
                if(decyzja==0)Wroc();
                else if(decyzja==1)pokazKarte=true;
                else if(decyzja==2)Zaczynam();
            }
            return;
        }
        float pad=Mathf.Clamp(r.width*.035f,14f,32f);
        int px=Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(r.width*.038f,r.height*.046f)),13,34);Style(px);
        Prostokat(new Rect(0,0,Screen.width,Screen.height),new Color(.025f,.025f,.02f,.72f));
        Prostokat(new Rect(r.x+7,r.y+9,r.width,r.height),new Color(0,0,0,.22f));
        Prostokat(r,Papier);
        Prostokat(new Rect(r.x,r.y,5f,r.height),Zloto);
        var inner=new Rect(r.x+pad,r.y+pad,r.width-2*pad,r.height-2*pad);
        GUI.Label(new Rect(inner.x,inner.y,inner.width,font*1.45f),"BRAXHORN  /  OBÓZ",marka);
        float titleY=inner.y+font*1.8f;
        float titleH=naglowek.CalcHeight(new GUIContent(profil.Tytul),inner.width);
        GUI.Label(new Rect(inner.x,titleY,inner.width,titleH),profil.Tytul,naglowek);
        float top=titleY+titleH+font*.65f;
        Prostokat(new Rect(inner.x,top,inner.width,1f),new Color(.56f,.41f,.18f,.4f));top+=font*.7f;
        bool wasEnabled=GUI.enabled;
        float bh=Mathf.Clamp(r.height*.10f,40f,55f),gap=8f;
        bool stos=inner.width<540f;
        float footer=stos?bh*2+gap:bh;
        float footY=inner.yMax-footer;
        float scrollBottom=footY-font*1.7f;
        var scrollRect=new Rect(inner.x,top,inner.width,Mathf.Max(35f,scrollBottom-top));
        float sw=inner.width-20f;
        string[] titles={"CEL","STEROWANIE","ZASADY I BŁĘDY","PRÓBA I ZAPIS WYNIKU"};
        string[] sections={profil.Cel,profil.Sterowanie,profil.Zasady,profil.Proba+"\n\n"+profil.Wynik};
        float contentH=0f;
        for(int i=0;i<sections.Length;i++)contentH+=tekst.CalcHeight(new GUIContent(sections[i]),sw)+font*2.6f;
        przewiniecie=GUI.BeginScrollView(scrollRect,przewiniecie,new Rect(0,0,sw,contentH));
        float y=0f;for(int i=0;i<sections.Length;i++)y+=Sekcja(0,y,sw,(i+1).ToString("00"),titles[i],sections[i]);
        GUI.EndScrollView();
        GUI.Label(new Rect(inner.x,footY-font*1.6f,inner.width,font*1.45f),
            czekaNaPuszczenie?"ZWOLNIJ DOTYK I KLAWISZE":"PRÓBA JESZCZE NIE RUSZYŁA",etykieta);
        GUI.enabled=wasEnabled&&!czekaNaPuszczenie;
        if(stos)
        {
            if(Guzik(new Rect(inner.x,footY,inner.width,bh),"ZACZYNAM",true))Zaczynam();
            float back=Mathf.Min(95f,inner.width*.25f);
            if(Guzik(new Rect(inner.x,footY+bh+gap,inner.width-back-gap,bh),"POMIŃ INSTRUKCJĘ",false))PominInstrukcje();
            GUI.enabled=wasEnabled;
            if(Guzik(new Rect(inner.xMax-back,footY+bh+gap,back,bh),"WRÓĆ",false))Wroc();
        }
        else
        {
            float back=95f;float half=(inner.width-back-2*gap)*.5f;
            if(Guzik(new Rect(inner.x,footY,half,bh),"ZACZYNAM",true))Zaczynam();
            if(Guzik(new Rect(inner.x+half+gap,footY,half,bh),"POMIŃ INSTRUKCJĘ",false))PominInstrukcje();
            GUI.enabled=wasEnabled;
            if(Guzik(new Rect(inner.xMax-back,footY,back,bh),"WRÓĆ",false))Wroc();
        }
        GUI.enabled=wasEnabled;GUI.depth=oldDepth;
    }
}

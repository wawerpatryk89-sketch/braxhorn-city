using System;

// Stable identities, independent of the selected player and the daily pairing.
// The numbers affect AI decisions; dialogue is contextual and replies to a person.
public static class BraxObozCharaktery
{
    public enum Sytuacja { Pobudka, Przydzial, Zaczepka, Odpowiedz, PrzedWalka, Wygrana, Porazka, Ognisko, Upomnienie,
        Remis, Podanie, Sprzatanie, Powitanie, PrzydzialTurnieju }
    public sealed class Charakter
    {
        public readonly string Id, Opis;
        public readonly float Zaczepnosc, Dyscyplina, Ryzyko;
        readonly string[] kwestie;
        // The battle adapter consumes these same pure values. Selecting this
        // athlete as the player never applies AI decisions to manual controls.
        public float TempoPodejscia=>1.1f+.7f*Zaczepnosc;
        public float ProgUniku=>.08f+.18f*Dyscyplina;
        public float ProgGardy=>.22f+.48f*Dyscyplina-.14f*Ryzyko;
        public float CzasGardy=>.35f+.55f*Dyscyplina;
        public float SzansaRzutu=>.08f+.18f*Ryzyko;
        public float SzansaMocnegoCiosu=>.15f+.4f*Ryzyko;
        public bool PreferujeUnik=>Ryzyko>.65f;
        public bool LubiCombo=>Ryzyko>.4f;
        public float OpoznienieAtaku(bool turniej)=>(turniej?.22f:.34f)+.42f*(1f-Zaczepnosc)+.15f*(1f-Dyscyplina);
        // Zróżnicowana reakcja na polecenie poza startem na czas i walką.
        public float ReakcjaNaPolecenie=>.18f+.96f*(1f-Dyscyplina)+.35f*(1f-Zaczepnosc);
        public float OdstepRozmowy=>32f+40f*(1f-Zaczepnosc);
        public Charakter(string id,string opis,float zaczepnosc,float dyscyplina,float ryzyko,params string[] kwestie)
        {Id=id;Opis=opis;Zaczepnosc=zaczepnosc;Dyscyplina=dyscyplina;Ryzyko=ryzyko;this.kwestie=kwestie;}
        public string Powiedz(Sytuacja sytuacja,string adresat)
        {
            int i=(int)sytuacja;
            if(i<0||i>=kwestie.Length)return "";
            return kwestie[i].Replace("{rywal}",string.IsNullOrEmpty(adresat)?"kolego":adresat);
        }
    }
    static readonly Charakter[] osoby={
        new Charakter("BRAX","pewny siebie lider; mobilizuje grupę",.55f,.88f,.58f,
            "Dobra, ekipa. Wstajemy, robota czeka.","Biorę swój plan. Dopilnuję, żeby nikt nie został z tyłu.",
            "{rywal}, dzisiaj zobaczymy, kto naprawdę pracował.","Pogadamy po ostatniej rundzie.",
            "Bez wymówek. Zaczynamy.","Dobra walka. Jutro podnieś mi poprzeczkę.","Dzisiaj byłeś lepszy. Wiem, co poprawić.",
            "Każdy dołożył swoje. Jutro zaczynamy razem.","Przyjąłem. Poprawiam i wracam do roboty.",
            "Równo. Następnym razem obaj podnosimy poziom.","Dzięki. Najpierw porządnie jemy, potem dalej pracujemy.",
            "Dzięki za posiłek. Ekipa, zostawiamy po sobie porządek.","Cześć. Cała ekipa na miejscu?",
            "Przyjmuję terminarz. Każda walka liczy się dla całej grupy."),
        new Charakter("NYXA","zdyscyplinowana, bezpośrednia i cięta",.43f,.98f,.38f,
            "Już wstaję. Sprzęt mam przygotowany.","Pięć zadań, dwa sparingi. Bez opuszczania powtórzeń.",
            "{rywal}, mniej gadania. Pokaż pracę nóg.","Najpierw dotrzymaj mi tempa, potem komentuj.",
            "Sprawdzimy technikę, nie głośność.","Dokładność wygrała. Dzięki za rundy.","Ten błąd więcej nie przejdzie.",
            "Najtrudniejsza była końcówka. Dlatego właśnie trzeba ją robić porządnie.","Zrozumiałam. Jeszcze raz, dokładnie.",
            "Remis. Sprawdzę, gdzie uciekła przewaga.","Dziękuję. Zjem spokojnie, następny blok wymaga dokładności.",
            "Skończone. Naczynia są gotowe do zabrania.","Dzień dobry. Wszystko zgodnie z planem.",
            "Turniej. Żadnej straconej rundy przez brak koncentracji."),
        new Charakter("VEXA","prowokatorka; lubi rywalizację i riposty",.95f,.68f,.78f,
            "Już? Nawet słońce jeszcze się nie odważyło.","Dajcie mi kogoś, kto dzisiaj dotrzyma tempa.",
            "{rywal}, zachowaj trochę oddechu na wymówki po walce.","Tyle pewności siebie? Zobaczymy, na jak długo.",
            "Uważaj. Nie będę czekała, aż się rozkręcisz.","Mówiłam, żeby nie zasypiać.","Dobra. Ten rewanż już mam na liście.",
            "Kto jutro znowu zamierza opowiadać, że miał słabszy dzień?", "Dobra, trenerze. Następna seria będzie czysta.",
            "Remis? To jeszcze nie zamyka naszej sprawy, {rywal}.","Dzięki. Niech rywale też zjedzą, żeby nie mieli wymówek.",
            "Talerz pusty. Teraz czekam na następną rundę.","No cześć. Tutaj też trzeba wygrywać spojrzeniem?",
            "Wreszcie turniej. Chcę sprawdzić, kto dotrzyma mi tempa."),
        new Charakter("KROV","małomówny i surowy; naciska w walce",.70f,.89f,.72f,
            "Wstaję.","Przyjąłem. Zrobię cały plan.",
            "{rywal}, w ringu nie schowasz zmęczenia.","Sprawdź mnie.",
            "Zamknij dystans. Zaczynamy.","Koniec. Dobra robota.","Zapamiętam tę rundę.",
            "Dzisiaj było ciężko. Jutro ma być lepiej.","Przyjąłem.",
            "Remis. Jeszcze popracuję.","Dziękuję. Jem.","Skończyłem. Dziękuję.","Jestem na miejscu.",
            "Terminarz przyjęty. W ringu pokażę wykonanie."),
        new Charakter("BULDOG","spokojny siłacz; rozładowuje napięcie humorem",.22f,.80f,.35f,
            "Już, już. Tylko niech ktoś obudzi też moje nogi.","Zrobię. Śniadanie też jest w planie, prawda?",
            "{rywal}, założę się, że po biegu pierwszy pytasz o obiad.","Spokojnie. Zostawiłem ci trochę miejsca na podium.",
            "Uczciwie i porządnie. Po walce siadamy razem.","Dzięki. Teraz obaj możemy normalnie odetchnąć.","No dobra, tę rundę oddaję. Następnej pilnuję.",
            "Przy takim dniu nawet ten bal wydaje się wygodnym fotelem.","Już poprawiam. Żart nie zwalnia z roboty.",
            "Remis. Czyli obaj zasłużyliśmy na spokojny oddech.","Dziękuję! Na tę część planu moje nogi czekały najbardziej.",
            "Wszystko zjedzone. Taką serię mogę powtórzyć.","Dzień dobry. Obiecuję nie tarasować bramy barkami.",
            "Turniej przyjęty. Uczciwa walka, a po niej siadamy razem."),
        new Charakter("NINA","ambitna; lubi wyniki i dokładną technikę",.34f,.94f,.44f,
            "Jestem. Dzisiaj chcę poprawić czas.","Zapisuję cel. Każde zadanie kończę z wynikiem.",
            "{rywal}, masz już cel na dzisiaj czy dopiero go wymyślasz?", "Porównajmy wyniki, kiedy skończymy.",
            "Skupię się na dystansie. Gotowy?", "To był dobry sprawdzian. Widzę postęp.","Przeanalizuję każdą straconą rundę.",
            "Jutro chcę zrobić tę samą technikę pod większym zmęczeniem.","Wiem, gdzie uciekła technika. Poprawiam.",
            "Równo. Zapiszę, co dało punkty i czego zabrakło.","Dziękuję. Posiłek, woda i wracam do swoich celów.",
            "Zjedzone i wypite. Dziękuję za obsługę.","Cześć. Dzisiaj pracuję nad lepszym wynikiem.",
            "Mam terminarz. Będę pilnować wyniku każdej rundy."),
        new Charakter("DANNY","gadatliwy showman; lubi uwagę i dowcipy",.76f,.64f,.83f,
            "Piąta rano? No to zaczynamy przedstawienie.","Dobra, tylko patrzcie, bo drugi raz nie powtarzam... chyba że trener każe.",
            "{rywal}, uśmiechnij się. Za chwilę będziesz na tablicy wyników.","To była rozgrzewka do mojej odpowiedzi.",
            "Publiczność gotowa? No to lecimy.","Dziękuję, dziękuję. Za chwilę wracam do treningu.","No dobra. Występ do poprawki, trenerze.",
            "Jutro opowiem, jak prawie wygrałem. Dzisiaj jeszcze zbieram wersję wydarzeń.","Już bez gadania. Robię.",
            "Remis! Publiczność dostała powód, żeby obejrzeć rewanż.","Proszę państwa, oto najważniejszy występ przy tym stole! Dzięki.",
            "Koniec występu. Talerz występuje teraz w roli pustego.","Witam ochronę! Dzisiaj wchodzę bez czerwonego dywanu.",
            "Turniej? Wreszcie tablica będzie miała co pokazywać."),
        new Charakter("BOKSER","rzeczowy profesjonalista; ceni kontrolę",.16f,.99f,.27f,
            "Gotowy do zbiórki.","Najpierw jakość ruchu, potem tempo.",
            "{rywal}, ręce wracają do gardy. Zawsze.","Spokojnie. Wystarczy jedna dobra runda.",
            "Kontrola siły, czysta technika. Pracujemy.","Dziękuję. Dobra wymiana.","Zbyt późna reakcja. Poprawię ją.",
            "Dzisiaj każdy miał moment kryzysu. Ważne, jak wtedy pracowała technika.","Uwzględnię poprawkę od następnego powtórzenia.",
            "Remis przyjmuję. Poprawię kontrolę dystansu.","Dziękuję. Spokojny posiłek, pełna regeneracja.",
            "Naczynia gotowe. Dziękuję za przygotowanie posiłku.","Dzień dobry. Jestem gotowy do pracy.",
            "Turniej wymaga tej samej kontroli co trening. Trzymam swój plan."),
        new Charakter("PITBULL","porywczy i zaczepny; szybko podnosi tempo",.98f,.58f,.95f,
            "Dobra, jestem! Gdzie zaczynamy?", "Dajcie mi plan i rywala. Zrobię swoje.",
            "{rywal}, nie chowaj się za gadaniem. Chodź na rundę.","Jeszcze zobaczymy, kto pierwszy odpuści.",
            "Od początku mocno. Pilnuj gardy.","Jest! Teraz mogę odetchnąć.","Chcę rewanżu. Ale najpierw poprawię ten błąd.",
            "Dzisiaj mnie poniosło. Jutro więcej kontroli, tyle samo pracy.","Dobra! Trzymam tempo, pilnuję techniki.",
            "Równo? Dobra. Następną walkę skończę dokładniej.","Dzięki! Jem i zbieram siłę na następną serię.",
            "Zrobione! Talerz i szklanka puste.","Jestem! Gdzie teraz mam się stawić?",
            "Mam pary. Chcę wygrać, ale tym razem pilnuję każdej akcji."),
        new Charakter("GORYL","opanowany i onieśmielający; mówi krótko",.62f,.92f,.65f,
            "Słyszałem. Idę.","Wykonam.",
            "{rywal}, zachowaj siłę na ostatnią rundę.","Zobaczymy na macie.",
            "Jestem gotowy.","Dziękuję za walkę.","Jeszcze nie koniec pracy.",
            "Jutro mniej słów. Więcej wykonanej pracy.","Rozumiem.",
            "Równowaga. Do następnej walki.","Dziękuję. Chwila ciszy przy stole.","Gotowe. Można zabrać.","Witam. Przechodzę spokojnie.",
            "Znam pary. Resztę rozstrzygnie ring.")
    };

    // Only staff instantiated by the camp's current builders. These IDs do
    // not create league slots, models, audio banks or AI combatants.
    static readonly Charakter[] personel={
        new Charakter("TRENER","surowy i wymagający; chwali wykonanie, ucina wymówki",.86f,.99f,.42f,
            "Piąta. Wstawać. Na zbiórce chcę widzieć całą dziesiątkę.","Każdy zna swój przydział. Nie kończymy w połowie.",
            "Mniej opowieści, więcej wykonanej pracy.","Słucham. Mów konkretnie.","Czysta technika. Pilnujcie dystansu i gardy.",
            "Wynik jest. Teraz pamiętaj, co zadziałało.","Porażkę przeanalizujesz. Zadania wykonasz do końca.",
            "Przy ogniu podsumowujemy pracę. Jutro punktualnie o piątej.","Skupienie! Popraw to od następnej akcji.",
            "Remis. Znajdźcie różnicę w technice, nie w wymówkach.","Jecie spokojnie. Potem wracamy do przydziałów.",
            "Porządek po sobie też należy do planu.","Jesteś? Dobrze. Sprawdź swój przydział.","Turniej weryfikuje cały tydzień. Każda runda wymaga uwagi."),
        new Charakter("KUCHARKA","ciepła i stanowcza; pilnuje porządku oraz spokojnego posiłku",.24f,.94f,.18f,
            "Dzień dobry. Najpierw zbiórka, śniadanie będzie po biegu.","Każdy dostanie swoją porcję. Poczekajcie na podanie.",
            "Przy stole rywalizujemy tylko o dobry humor.","Słucham, ale tacę stawiam spokojnie.","Do ringu idźcie po posiłku, nie z widelcem w dłoni.",
            "Gratulacje. Przy naszym stole wszyscy dostają porządny posiłek.","Głowa do góry. Zjedz spokojnie i pomyśl o następnej próbie.",
            "Po takim dniu należy wam się chwila spokoju.","Powoli przy stole. Nie potrącaj tacy.",
            "Remis czy wygrana, każdy musi odzyskać siły.","Proszę, {rywal}. Danie i napój. Smacznego.",
            "Zabieram naczynia, {rywal}. Dziękuję za porządek.","Dzień dobry. Usiądź przy swoim miejscu, zaraz podam.",
            "W dniu turnieju też pilnujemy posiłków. Bez pośpiechu."),
        new Charakter("ochrona_56f0f236","spokojny formalista; mówi krótko i pilnuje porządku przy bramie",.12f,.98f,.10f,
            "Poranna zbiórka. Przejście przy bramie pozostaje wolne.","Przydziały podaje trener. Tutaj pilnujemy wejścia.",
            "Proszę zachować spokój przy bramie.","Przyjąłem. Proszę przechodzić pojedynczo.","Powodzenia. Zasady obowiązują również po walce.",
            "Gratuluję wyniku. Proszę zostawić wolne przejście.","Wynik nie zmienia zasad. Spokojnego powrotu.",
            "Spokojnej nocy. Wejście pozostaje pod nadzorem.","Proszę nie blokować przejścia.",
            "Wynik przyjęty. Proszę wracać zgodnie z planem.","Obsługa posiłku jest w stołówce.","Dziękuję za zachowanie porządku.",
            "Dzień dobry, {rywal}. Brama pod nadzorem. Proszę zostawić przejście wolne.","Terminarz turnieju jest na tablicy."),
        new Charakter("ochrona_1c96d333","czujny i rozmowny; łagodzi napięcie suchym humorem",.47f,.87f,.26f,
            "Już piąta. Trener was zauważy, zanim zdążycie ziewnąć.","Plan u trenera. U mnie dziś rekord spokojnych wejść.",
            "Zaczepki zostawcie na rozmowę. Brama nie jest ringiem.","Jasne. Tylko bez wyścigu przez bramę.","Powodzenia! Pilnuj głowy i wróć bez wymówek.",
            "Ładnie! Teraz przejdź spokojnie, mistrzu.","Jeszcze będą okazje. Głowę trzymaj do góry.",
            "Dobra, obóz odpoczywa. My pilnujemy, żeby noc została spokojna.","Hej, trochę miejsca dla reszty ekipy.",
            "Remis? Macie o czym rozmawiać przy ognisku.","Kucharka pilnuje porcji lepiej niż ja bramy.","Porządek się zgadza. Tak trzymać.",
            "Cześć, {rywal}. Jak forma? Bramę zostaw mnie, ty dopilnuj swojego planu.","Turniej tuż obok, a u nas nadal spokojne przejście.")
    };
    public static Charakter Dla(int uczestnik)
    {
        if(uczestnik<0||uczestnik>=BraxLigaTabela.Id.Length)throw new ArgumentOutOfRangeException(nameof(uczestnik));
        return Dla(BraxLigaTabela.Id[uczestnik]);
    }
    public static bool Sprobuj(string id,out Charakter charakter)
    {
        foreach(var c in osoby)if(string.Equals(c.Id,id,StringComparison.Ordinal)){charakter=c;return true;}
        foreach(var c in personel)if(string.Equals(c.Id,id,StringComparison.Ordinal)){charakter=c;return true;}
        charakter=null;return false;
    }
    public static Charakter Dla(string id)
    {if(Sprobuj(id,out var c))return c;throw new ArgumentException("Brak profilu istniejącej postaci: "+id,nameof(id));}
    public static bool CzyPersonel(string id)
    {foreach(var c in personel)if(string.Equals(c.Id,id,StringComparison.Ordinal))return true;return false;}
    public static string Nazwa(string id)
    {
        for(int i=0;i<BraxLigaTabela.Id.Length;i++)if(BraxLigaTabela.Id[i]==id)return BraxLigaTabela.Imiona[i];
        return id=="TRENER"?"TRENER":id=="KUCHARKA"?"KUCHARKA":id=="ochrona_56f0f236"?"OCHRONIARZ · SPOKOJNY":
            id=="ochrona_1c96d333"?"OCHRONIARZ · ROZMOWNY":"";
    }
    public static string Tekst(int uczestnik,Sytuacja sytuacja,int adresat=-1)
        =>Dla(uczestnik).Powiedz(sytuacja,adresat>=0&&adresat<BraxLigaTabela.Imiona.Length?BraxLigaTabela.Imiona[adresat]:"");
}

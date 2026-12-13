using System;

// Stable identities, independent of the selected player and the daily pairing.
// The numbers affect AI decisions; dialogue is contextual and replies to a person.
public static class BraxObozCharaktery
{
    public enum Sytuacja { Pobudka, Przydzial, Zaczepka, Odpowiedz, PrzedWalka, Wygrana, Porazka, Ognisko, Upomnienie }
    public sealed class Charakter
    {
        public readonly string Id, Opis;
        public readonly float Zaczepnosc, Dyscyplina, Ryzyko;
        readonly string[] kwestie;
        public Charakter(string id,string opis,float zaczepnosc,float dyscyplina,float ryzyko,params string[] kwestie)
        {Id=id;Opis=opis;Zaczepnosc=zaczepnosc;Dyscyplina=dyscyplina;Ryzyko=ryzyko;this.kwestie=kwestie;}
        public string Powiedz(Sytuacja sytuacja,string adresat)
        {
            int i=(int)sytuacja;
            if(i<0||i>=kwestie.Length)return "";
            return kwestie[i].Replace("{rywal}",adresat??"kolego");
        }
    }
    static readonly Charakter[] osoby={
        new Charakter("BRAX","pewny siebie lider; mobilizuje grupę",.55f,.88f,.58f,
            "Dobra, ekipa. Wstajemy, robota czeka.","Biorę swój plan. Dopilnuję, żeby nikt nie został z tyłu.",
            "{rywal}, dzisiaj zobaczymy, kto naprawdę pracował.","Pogadamy po ostatniej rundzie.",
            "Bez wymówek. Zaczynamy.","Dobra walka. Jutro podnieś mi poprzeczkę.","Dzisiaj byłeś lepszy. Wiem, co poprawić.",
            "Każdy dołożył swoje. Jutro zaczynamy razem.","Przyjąłem. Poprawiam i wracam do roboty."),
        new Charakter("NYXA","zdyscyplinowana, bezpośrednia i cięta",.43f,.98f,.38f,
            "Już wstaję. Sprzęt mam przygotowany.","Pięć zadań, dwa sparingi. Bez opuszczania powtórzeń.",
            "{rywal}, mniej gadania. Pokaż pracę nóg.","Najpierw dotrzymaj mi tempa, potem komentuj.",
            "Sprawdzimy technikę, nie głośność.","Dokładność wygrała. Dzięki za rundy.","Ten błąd więcej nie przejdzie.",
            "Najtrudniejsza była końcówka. Dlatego właśnie trzeba ją robić porządnie.","Zrozumiałam. Jeszcze raz, dokładnie."),
        new Charakter("VEXA","prowokatorka; lubi rywalizację i riposty",.95f,.68f,.78f,
            "Już? Nawet słońce jeszcze się nie odważyło.","Dajcie mi kogoś, kto dzisiaj dotrzyma tempa.",
            "{rywal}, zachowaj trochę oddechu na wymówki po walce.","Tyle pewności siebie? Zobaczymy, na jak długo.",
            "Uważaj. Nie będę czekała, aż się rozkręcisz.","Mówiłam, żeby nie zasypiać.","Dobra. Ten rewanż już mam na liście.",
            "Kto jutro znowu zamierza opowiadać, że miał słabszy dzień?", "Dobra, trenerze. Następna seria będzie czysta."),
        new Charakter("KROV","małomówny i surowy; naciska w walce",.70f,.89f,.72f,
            "Wstaję.","Przyjąłem. Zrobię cały plan.",
            "{rywal}, w ringu nie schowasz zmęczenia.","Sprawdź mnie.",
            "Zamknij dystans. Zaczynamy.","Koniec. Dobra robota.","Zapamiętam tę rundę.",
            "Dzisiaj było ciężko. Jutro ma być lepiej.","Przyjąłem."),
        new Charakter("BEAR","spokojny siłacz; rozładowuje napięcie humorem",.22f,.80f,.35f,
            "Już, już. Tylko niech ktoś obudzi też moje nogi.","Zrobię. Śniadanie też jest w planie, prawda?",
            "{rywal}, założę się, że po biegu pierwszy pytasz o obiad.","Spokojnie. Zostawiłem ci trochę miejsca na podium.",
            "Uczciwie i porządnie. Po walce siadamy razem.","Dzięki. Teraz obaj możemy normalnie odetchnąć.","No dobra, tę rundę oddaję. Następnej pilnuję.",
            "Przy takim dniu nawet ten bal wydaje się wygodnym fotelem.","Już poprawiam. Żart nie zwalnia z roboty."),
        new Charakter("NINA","ambitna; lubi wyniki i dokładną technikę",.34f,.94f,.44f,
            "Jestem. Dzisiaj chcę poprawić czas.","Zapisuję cel. Każde zadanie kończę z wynikiem.",
            "{rywal}, masz już cel na dzisiaj czy dopiero go wymyślasz?", "Porównajmy wyniki, kiedy skończymy.",
            "Skupię się na dystansie. Gotowy?", "To był dobry sprawdzian. Widzę postęp.","Przeanalizuję każdą straconą rundę.",
            "Jutro chcę zrobić tę samą technikę pod większym zmęczeniem.","Wiem, gdzie uciekła technika. Poprawiam."),
        new Charakter("DANNY","gadatliwy showman; lubi uwagę i dowcipy",.76f,.64f,.83f,
            "Piąta rano? No to zaczynamy przedstawienie.","Dobra, tylko patrzcie, bo drugi raz nie powtarzam... chyba że trener każe.",
            "{rywal}, uśmiechnij się. Za chwilę będziesz na tablicy wyników.","To była rozgrzewka do mojej odpowiedzi.",
            "Publiczność gotowa? No to lecimy.","Dziękuję, dziękuję. Za chwilę wracam do treningu.","No dobra. Występ do poprawki, trenerze.",
            "Jutro opowiem, jak prawie wygrałem. Dzisiaj jeszcze zbieram wersję wydarzeń.","Już bez gadania. Robię."),
        new Charakter("BOKSER","rzeczowy profesjonalista; ceni kontrolę",.16f,.99f,.27f,
            "Gotowy do zbiórki.","Najpierw jakość ruchu, potem tempo.",
            "{rywal}, ręce wracają do gardy. Zawsze.","Spokojnie. Wystarczy jedna dobra runda.",
            "Kontrola siły, czysta technika. Pracujemy.","Dziękuję. Dobra wymiana.","Zbyt późna reakcja. Poprawię ją.",
            "Dzisiaj każdy miał moment kryzysu. Ważne, jak wtedy pracowała technika.","Uwzględnię poprawkę od następnego powtórzenia."),
        new Charakter("PITBULL","porywczy i zaczepny; szybko podnosi tempo",.98f,.58f,.95f,
            "Dobra, jestem! Gdzie zaczynamy?", "Dajcie mi plan i rywala. Zrobię swoje.",
            "{rywal}, nie chowaj się za gadaniem. Chodź na rundę.","Jeszcze zobaczymy, kto pierwszy odpuści.",
            "Od początku mocno. Pilnuj gardy.","Jest! Teraz mogę odetchnąć.","Chcę rewanżu. Ale najpierw poprawię ten błąd.",
            "Dzisiaj mnie poniosło. Jutro więcej kontroli, tyle samo pracy.","Dobra! Trzymam tempo, pilnuję techniki."),
        new Charakter("DEMON","opanowany i onieśmielający; mówi krótko",.62f,.92f,.65f,
            "Słyszałem. Idę.","Wykonam.",
            "{rywal}, zachowaj siłę na ostatnią rundę.","Zobaczymy na macie.",
            "Jestem gotowy.","Dziękuję za walkę.","Jeszcze nie koniec pracy.",
            "Jutro mniej słów. Więcej wykonanej pracy.","Rozumiem.")
    };
    public static Charakter Dla(int uczestnik)
    {
        if(uczestnik<0||uczestnik>=BraxLigaTabela.Id.Length)throw new ArgumentOutOfRangeException(nameof(uczestnik));
        string id=BraxLigaTabela.Id[uczestnik];
        foreach(var c in osoby)if(c.Id==id)return c;
        throw new InvalidOperationException("Brak charakteru zawodnika: "+id);
    }
    public static string Tekst(int uczestnik,Sytuacja sytuacja,int adresat=-1)
        =>Dla(uczestnik).Powiedz(sytuacja,adresat>=0&&adresat<BraxLigaTabela.Imiona.Length?BraxLigaTabela.Imiona[adresat]:"");
}

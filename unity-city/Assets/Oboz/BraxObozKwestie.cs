/// <summary>
/// OBÓZ — KWESTIE trenera, Braxa i Nyxy (właściciel 2.12.2026, 04:56: „musisz im teksty zaprogramować, jakie mają mówić,
/// też nie za mało, żeby było ich parę”). Każda sytuacja ma kilka wariantów — postać losuje, żeby nie powtarzać się co chwilę.
/// Charakter trenera: twardy, ale sprawiedliwy; krótko chwali, wprost wytyka błędy, pilnuje dyscypliny i gardy.
/// Brax: pewny siebie, trochę zadziorny wobec Nyxy, wobec trenera posłuszny. Nyxa: szybka, kąśliwa, ambitna.
/// Głosy do tych kwestii (właściciel 04:56: „nie chcę byle jakich głosów”) — do wyboru z próbek; do tego czasu napisy + usta.
/// </summary>
public static class BraxObozKwestie
{
    // ---------------- TRENER ----------------
    // Przyjazd autokaru, dzień 1 (właściciel 18.12): trener wita przy autokarze i przydziela domki.
    // Domki idą parami jak łóżka (domek = indeks/2); kwestia z imionami gra tylko, gdy pasuje do składu.
    public static readonly string[] PrzyjazdPowitanie = {
        "WITAJCIE NA OBOZIE BRAXHORN!",
        "PRZEZ TYDZIEŃ JESTEŚCIE MOI. PIĘĆ DNI TRENINGU, DWA DNI TURNIEJU W HALI.",
        "POBUDKA CODZIENNIE O PIĄTEJ. KTO SIĘ SPÓŹNI, BIEGA PODWÓJNIE." };
    public static readonly string[] PrzyjazdDomki = {
        "DOMEK PIERWSZY: BRAX I NYXA.", "DOMEK DRUGI: VEXA I KROV.", "DOMEK TRZECI: BULDOG I NINA.",
        "DOMEK CZWARTY: DANNY I BOKSER.", "DOMEK PIĄTY: PITBULL I GORYL." };
    public static readonly string[] PrzyjazdRozejscie = {
        "TORBY DO DOMKÓW. ZA KWADRANS ZBIÓRKA!", "ROZPAKOWAĆ SIĘ. ZA KWADRANS WIDZĘ WAS NA ZBIÓRCE!",
        "RZECZY DO DOMKÓW I WRACACIE. ZA KWADRANS ZBIÓRKA!" };
    // Przyjazd 19.12: kierowca melduje „cała dziesiątka dowieziona”, trener mu dziękuje (nagranie głosem trenera V3).
    public static readonly string[] PrzyjazdKierowca = {
        "DZIĘKI, SZEFIE. ODPOCZNIJ SOBIE PRZY AUTOKARZE.", "DZIĘKUJĘ, SZEFIE. ODPOCZNIJ, ZASŁUŻYŁEŚ.",
        "DZIĘKI ZA KURS, SZEFIE. ODPOCZNIJ SOBIE." };
    public static readonly string[] Zbiorka = {
        "Zacznijmy od biegu.",
        "BRAX, NYXA — DO MNIE! JUŻ!", "ZBIÓRKA! BRAX, NYXA, BIEGIEM DO MNIE!", "BRAX! NYXA! DO MNIE, NIE MAM CAŁEGO DNIA!",
        "HEJ, MISTRZOWIE! DO MNIE, ROBOTA CZEKA!", "BRAX, NYXA — RUCHY! ZBIÓRKA PRZY MNIE!", "DOŚĆ ODPOCZYNKU. DO MNIE, OBOJE!" };
    public static readonly string[] Worki = {
        "WORKI! TEMPO, BRAX — 20 TRAFIEŃ, 4 KOPNIĘCIA, BEZ ODPOCZYWANIA", 
        "BRAX, NYXA — NA WORKI! 20 TRAFIEŃ, W TYM 4 KOPNIĘCIA", "NA WORKI! SERIE, NIE POJEDYNCZE CIOSY. 20 TRAFIEŃ, 4 KOPNIĘCIA",
        "WORKI! BIJESZ Z BIODRA, BRAX. 20 TRAFIEŃ, CZTERY Z NOGI" };
    public static readonly string[] Tarcze = {
        "TARCZE! KAŻDY CIOS NA ZAWOŁANIE. BEZ ZGADYWANIA", 
        "BRAX, NYXA — NA TARCZE! NYXA TRZYMA, BRAX BIJE TO, CO WOŁAM", "TARCZE! SŁUCHASZ I BIJESZ DOKŁADNIE TO, CO WOŁAM",
        "NA TARCZE! NYXA, TRZYMAJ TWARDO. BRAX — CZYSTO I SZYBKO" };
    public static readonly string[] Sparing = {
        "RING! LEKKI SPARING, ALE NIKT NIE ODPUSZCZA", 
        "BRAX, NYXA — DO RINGU! SPARING", "DO RINGU! SPARING, ALE Z GŁOWĄ — GARDA CAŁY CZAS", "SPARING! BRAX, NYXA — RĘKAWICE I DO RINGU" };
    public static readonly string[] DopingWorki = {
        "MOCNIEJ, Z BIODRA!", "NIE ZWALNIAJ, BRAX!", "TAK! RĘCE WRACAJĄ DO GARDY!", "ODDYCHAJ PRZY CIOSIE!", "SERIA! RAZ-DWA-HAK!",
        "NOGI PRACUJĄ, NIE STÓJ JAK SŁUP!", "DOBRZE, TERAZ KOPNIĘCIE!" };
    public static readonly string[] DopingTarczeDobrze = { "TAK! CZYSTO!", "TO JEST CIOS!", "DOBRZE, DALEJ!", "SZYBKO I CELNIE — O TO CHODZI!", "ŁADNIE. JESZCZE!" };
    public static readonly string[] DopingTarczeZle = { "SŁUCHAJ, CO WOŁAM!", "NIE TO! SKUP SIĘ!", "WOŁAM JEDNO, BIJESZ DRUGIE!", "GŁOWA, BRAX! NAJPIERW SŁUCHASZ!" };
    public static readonly string[] Ponaglenie = {
        "RUSZ SIĘ, BRAX!", "CO TAK STOISZ? DO ROBOTY!", "ZEGAR LECI, BRAX!", "NIE ŚPIMY! RUCHY!" };
    public static readonly string[] Pochwala = {
        "O TO CHODZIŁO. ZAPAMIĘTAJ TO UCZUCIE.",  "WZOROWO. TAK SIĘ TRENUJE.", "DOBRA ROBOTA. TAK TRZYMAJ.", "WIDZĘ POSTĘP. JESTEM ZADOWOLONY." };
    public static readonly string[] Srednio = {
        "JEST ROBOTA DO ZROBIENIA. NIE ODPUSZCZAJ.",  "MOŻE BYĆ. ALE STAĆ CIĘ NA WIĘCEJ.", "PRZECIĘTNIE. JUTRO OCZEKUJĘ WIĘCEJ.", "BYŁO OK. TYLKO OK." };
    public static readonly string[] Krytyka = {
        "TAK TO MOŻESZ ROBIĆ NA PODWÓRKU. JESZCZE RAZ.",  "ŹLE. JESZCZE RAZ TO SAMO.", "TO BYŁO SŁABE. POWTÓRKA.", "NIE. TAK NIE WYGRASZ. JESZCZE RAZ." };
    // sędzia
    public static readonly string[] SedziaStart = {
        "DOTKNIJCIE RĘKAWIC… BOKS!",  "RĘKAWICE DO GÓRY… BOKS!", "GOTOWI? BOKS!", "CZYSTA WALKA. BOKS!", "ŻADNYCH BRUDNYCH ZAGRAŃ. BOKS!" };
    public static readonly string[] SedziaKoniec = { "KONIEC! WYGRYWA BRAX!", "KONIEC! WYGRYWA NYXA!", "KONIEC! REMIS!" };
    public static readonly string[] SedziaWTrakcie = {
        "PRACA NÓG!", "GARDA WYŻEJ, BRAX!", "NYXA, NIE CZEKAJ!", "BIJ SERIAMI!", "CZYSTO, BEZ TRZYMANIA!", "ODDECH! RĘCE DO GÓRY!",
        "BRAX, SKRACAJ DYSTANS!", "NYXA, KONTRUJ!", "NIE CHOWAJ SIĘ, PRACUJ!", "STOP… BOKS!" };

    public static readonly string[] Turniej = {
        "DZIŚ TURNIEJ, BRAX. IDŹ NA ARENĘ — FINAŁ Z NYXĄ", "TO JEST TEN DZIEŃ. ARENA, FINAŁ Z NYXĄ. POKAŻ, CO WYTRENOWAŁEŚ",
        "FINAŁ, BRAX. ARENA CZEKA. GŁOWA ZIMNA, RĘCE WYSOKO" };
    public static readonly string[] BrakEnergii = {
        "NA DZIŚ DOŚĆ. BEZ ENERGII NIE MA SPARINGU — ŚPIJ W DOMKU", "LEDWO STOISZ. IDŹ SPAĆ, JUTRO DALEJ",
        "ODPOCZYNEK TO TEŻ TRENING. DO DOMKU, SPAĆ" };

    // ---------------- BRAX ----------------
    public static readonly string[] BraxTak = { "JASNE, TRENERZE!", "ZROZUMIAŁEM!", "LECIMY!", "JUŻ SIĘ ROBI!", "TAK JEST!", "DAWAJ, TRENERZE!" };
    public static readonly string[] BraxPoprawie = { "DOBRA, JESZCZE RAZ.", "POPRAWIĘ TO.", "TERAZ ZROBIĘ TO PORZĄDNIE." };
    public static readonly string[] BraxZadowolony = { "MÓWIŁEM, ŻE DAM RADĘ.", "TAK SIĘ TO ROBI.", "DZIĘKI, TRENERZE." };
    public static readonly string[] BraxZaczepka = {
        "NYXA, ROZGRZEJ SIĘ PORZĄDNIE.", "DZIŚ MOJA RUNDA, NYXA.",  "NYXA, DZIŚ CIĘ NIE OSZCZĘDZĘ.", "GOTOWA NA LEKCJĘ, NYXA?", "UWAŻAJ NA PRAWĄ, NYXA." };
    public static readonly string[] BraxWygral = {
        "MÓWIŁEM, ŻE TO MÓJ DZIEŃ.",  "NASTĘPNA RUNDA?", "DOBRA WALKA, NYXA.", "TRZEBA BYŁO PILNOWAĆ GARDY." };
    public static readonly string[] BraxPrzegral = {
        "DOBRA… BYŁAŚ SZYBSZA.",  "REWANŻ. JESZCZE DZIŚ.", "TYM RAZEM TWOJE.", "JESZCZE SIĘ POLICZYMY." };

    // ---------------- NYXA ----------------
    public static readonly string[] NyxaTak = { "TAK JEST, TRENERZE!", "ROBI SIĘ!", "JUŻ BIEGNĘ!", "JASNE!", "JESTEM GOTOWA!", "NARESZCIE COŚ CIEKAWEGO!" };
    public static readonly string[] NyxaBiegne = { "JUŻ IDĘ!", "BIEGNĘ, TRENERZE!", "SEKUNDA!" };
    public static readonly string[] NyxaZaczepka = { "GARDA, BRAX. GARDA.", "ZA WOLNO, BRAX!", "TO WSZYSTKO, NA CO CIĘ STAĆ?", "BIJ, A NIE GŁASKAJ!" };
    public static readonly string[] NyxaWygrala = {
        "ZA WOLNO, BRAX. ZA WOLNO.",  "I CO, BRAX?", "GARDA, BRAX. GARDA.", "MOŻE JUTRO, MISTRZU." };
    public static readonly string[] NyxaPrzegrala = {
        "NIE CIESZ SIĘ ZA BARDZO.",  "NASTĘPNYM RAZEM CIĘ MAM.", "DOBRA WALKA, BRAX.", "MIAŁEŚ SZCZĘŚCIE." };
    public static readonly string[] NyxaChwali = {
        "NO, WIDZĘ, ŻE TRENUJESZ.",  "DOBRA ROBOTA, BRAX.", "NIEŹLE, MISTRZU.", "NO PROSZĘ. CZYSTO." };
}

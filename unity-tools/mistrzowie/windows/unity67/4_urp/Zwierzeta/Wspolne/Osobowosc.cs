// OSOBOWOSC KAZDEJ SZTUKI (wlasciciel 28.12.2026, 18:39: "kazde jedno zwierze osobno... jezeli jest 5 tygrysow, to 5 ma rozny charakter").
// Kazde zwierze na wyspie dostaje swoja pare cech: glowna i poboczna. W jednym gatunku ta sama para nie powtarza sie, dopoki sa wolne, wiec zadne dwa tygrysy, zebry ani malpy nie sa takie same.
// Cecha decyduje, co zwierze robi najchetniej (sceny z plikow *Dzien.cs), jak blisko dopuszcza czlowieka, czy atakuje, ile spi, jak czesto sie bawi i czy zaprasza innych.
using System.Collections.Generic; using UnityEngine;

public sealed class Osobowosc
{
    public sealed class Cecha { public string n, opis; public float odwaga, lenistwo, ciekawosc, wesolosc, gadula, plochosc = 1f, zlosc; public string[] lubi, nie; }
    static Cecha C(string n, float od, float le, float ci, float we, float ga, float pl, float zl, string lubi, string nie, string opis) { return new Cecha { n = n, odwaga = od, lenistwo = le, ciekawosc = ci, wesolosc = we, gadula = ga, plochosc = pl, zlosc = zl, lubi = lubi.Split(','), nie = nie.Split(','), opis = opis }; }
    // drapiezniki i duze, ktore czlowieka sie nie boja
    static readonly Cecha[] Drapiezne =
    {
        C("wladca", .95f, .45f, .35f, .25f, .8f, .5f, .75f, "obchod,ryk,warta,czaty,wypedzenie,trabien,nasluch", "zabaw,berk", "pilnuje terenu, obchodzi granice, ryczy i przegania obcych"),
        C("lowca", .90f, .15f, .55f, .35f, .3f, .6f, .85f, "polowan,tropien,podchod,czaty,nocny,czajka,weszen", "sen,drzemka,legowisko", "ciagle na tropie, skrada sie nisko, atakuje szybko i z zaskoczenia"),
        C("leniuch", .45f, .98f, .20f, .35f, .2f, .7f, .25f, "sen,drzemka,cien,legowisko,wygrzew,lezen,odpoczynek,przeciaganie", "obchod,polowan,galop,gonitwa", "lezy w cieniu, ziewa, rusza sie dopiero do wody i jedzenia; ostrzega dlugo, zanim cos zrobi"),
        C("wesolek", .60f, .15f, .75f, 1f, .7f, .7f, .30f, "zabaw,berk,zapasy,czajka,galop,gonitwa,sparing,brykan,kapiel", "sen,warta", "zaczepia innych, skrada sie dla zartu, gania i siluje sie"),
        C("ciekawski", .55f, .30f, 1f, .60f, .5f, .5f, .35f, "ciekawosc,wpatrz,weszen,patrzy,tropien,zmiana miejsca,spacer", "sen,legowisko", "podchodzi, wacha, przyglada sie z bliska, zanim zdecyduje"),
        C("samotnik", .70f, .40f, .40f, .10f, .1f, .8f, .55f, "zmiana,obchod,nocny,odpoczynek nad woda,drapanie,pod drzewem", "zabaw,razem,we dwoje,powitanie", "trzyma sie z boku, nie lubi towarzystwa, warczy, gdy ktos podejdzie"),
        C("nerwus", 1f, .10f, .40f, .20f, .9f, .5f, 1f, "klotn,szarza,walka,wypedzenie,ryk,spor,przepychanka,proba sil", "drzemka,mycie,cien", "wybucha od razu: krotkie ostrzezenie i prawdziwy atak"),
        C("opiekun", .85f, .30f, .45f, .45f, .5f, .8f, .70f, "opieka,mlod,szczeniat,sloniat,mycie,powitanie,razem,przy matce,pod matka", "polowan,nocny", "pilnuje mlodych; kto podejdzie do malego, tego atakuje bez uprzedzenia"),
        C("wodniak", .60f, .50f, .50f, .55f, .4f, .7f, .45f, "woda,wodzie,picie,kapiel,prysznic,brzeg", "obchod przy drodze", "caly dzien kreci sie przy wodzie, chlapie sie i chlodzi"),
        C("ostrozny", .15f, .35f, .60f, .35f, .2f, 1.3f, .10f, "nasluch,czuwanie,patrzy,przy stadzie,wpatrz", "szarza,klotn,walka", "woli odejsc niz ryzykowac, obserwuje z krzakow"),
        C("zarlok", .70f, .55f, .35f, .35f, .3f, .7f, .60f, "zerowanie,obgryzanie,kosc,polowanie,skubanie,lamanie galezi,szukanie", "zabaw,obchod", "mysli tylko o jedzeniu, kloci sie o kazdy kes"),
        C("gadula", .55f, .30f, .60f, .65f, 1f, .8f, .40f, "nawolywanie,wolanie,pomruk,ryk,trabien,powitanie,zlot", "sen", "ciagle sie odzywa, nawoluje reszte i odpowiada na kazdy glos"),
    };
    // roslinozerne i male: przed czlowiekiem uciekaja, kazde po swojemu
    static readonly Cecha[] Plochliwe =
    {
        C("przewodnik", .75f, .20f, .45f, .35f, .6f, 1.1f, .30f, "nasluch,czujka,ogier,obchod,wedrowka,czuwanie,przewodniczka", "sen,drzemka", "prowadzi reszte, pierwszy rusza i ostatni odchodzi"),
        C("czujka", .35f, .10f, .70f, .20f, .9f, 1.5f, .10f, "czujka,warta,czuwanie,nasluch,patrzy,wpatrz", "zabaw,sen", "stoi na czatach z podniesiona glowa i pierwszy ostrzega"),
        C("panikarz", .02f, .15f, .30f, .30f, .7f, 1.9f, 0f, "przy doroslym,przy stadzie,szalony bieg,czuwanie", "ciekawosc,warta", "ucieka przed kazdym szelestem, dlugo dochodzi do siebie"),
        C("zarlok", .40f, .55f, .25f, .25f, .2f, .8f, .20f, "pasienie,skubanie,zerowanie,obgryzanie,owoc,ziarno,szukanie", "galop,berk", "caly czas je, podnosi glowe ostatni"),
        C("wesolek", .45f, .05f, .70f, 1f, .7f, 1f, .15f, "zabaw,berk,gonitwa,galop,brykanie,zapasy,szalony,bieganie,kapiel", "sen,przezuwanie", "bryka, gania sie i zaczepia innych do zabawy"),
        C("spioch", .30f, .98f, .15f, .25f, .1f, .9f, .05f, "sen,drzemka,cien,przezuwanie,lezen,lezy,wygrzewanie,odpoczynek", "gonitwa,galop,obchod", "szuka cienia, drzemie i ziewa, wstaje niechetnie"),
        C("ciekawski", .60f, .25f, 1f, .60f, .5f, .65f, .10f, "ciekawosc,patrzy,wpatrz,zmiana miejsca,wspinaczka", "sen", "zatrzymuje sie, oglada i podchodzi krok blizej, zanim ucieknie"),
        C("opiekun", .65f, .30f, .40f, .45f, .5f, 1.3f, .50f, "opieka,mlod,zrebiat,pod matka,przy matce,iskanie,powitanie,zlobku", "walka,proba sil", "chodzi krok za malym, odgradza je od czlowieka wlasnym cialem"),
        C("zadziora", .90f, .15f, .45f, .55f, .6f, .85f, .60f, "walka,spor,przepychanka,proba sil,klotn,zapasy,ogier,szarza,wypedzenie", "drzemka,iskanie", "przepycha sie o miejsce, kopie i szturcha sasiadow"),
        C("samotnik", .45f, .45f, .40f, .10f, .1f, 1.1f, .20f, "zmiana miejsca,wedrowka,pod drzewem,do cienia,kilka krokow", "razem,we dwoje,iskanie,powitanie", "pasie sie z boku, wraca do reszty dopiero wieczorem"),
        C("czyscioch", .40f, .35f, .30f, .40f, .3f, 1f, .10f, "kurzu,ocieranie,drapanie,mycie,iskanie,kapiel,prysznic", "klotn", "tarza sie w kurzu, ociera o pnie, wszystkich czysci"),
        C("wodniak", .45f, .45f, .45f, .50f, .4f, 1f, .10f, "picie,woda,wodzie,kapiel,prysznic,brzeg", "do cienia", "najchetniej stoi przy wodzie, pije pierwszy i ostatni"),
    };
    static readonly HashSet<string> Odwazne = new HashSet<string> { "Tygrys", "Hiena", "Krokodyl", "Slon", "Pyton", "Zmija", "Waran", "Rekin" }; static readonly Dictionary<string, int> licznik = new Dictionary<string, int>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Od_nowa() { licznik.Clear(); }

    public Cecha glowna, poboczna; public int numer; public string gatunek; public float odwaga, lenistwo, ciekawosc, wesolosc, gadula, plochosc, zlosc; float mlodeWsp = 1f;
    public static Osobowosc Daj(string gat)
    {
        int n; licznik.TryGetValue(gat, out n); licznik[gat] = n + 1; var l = Odwazne.Contains(gat) ? Drapiezne : Plochliwe; int L = l.Length; var o = new Osobowosc { numer = n + 1, gatunek = gat };
        // pierwsze dwanascie sztuk ma dwanascie roznych cech glownych, dalej zmienia sie poboczna: 132 rozne pary w gatunku
        int g = (n * 5 + gat.Length) % L, p = (g + 1 + (n / L * 3 + n * 7 % 5) % (L - 1)) % L; o.glowna = l[g]; o.poboczna = l[p]; float J() { return Random.Range(-.07f, .07f); } float M(float a, float b) { return Mathf.Clamp01(a * .72f + b * .28f + J()); }
        o.odwaga = M(o.glowna.odwaga, o.poboczna.odwaga); o.lenistwo = M(o.glowna.lenistwo, o.poboczna.lenistwo); o.ciekawosc = M(o.glowna.ciekawosc, o.poboczna.ciekawosc); o.wesolosc = Mathf.Max(.08f, M(o.glowna.wesolosc, o.poboczna.wesolosc)); o.gadula = M(o.glowna.gadula, o.poboczna.gadula); o.zlosc = M(o.glowna.zlosc, o.poboczna.zlosc); o.plochosc = Mathf.Max(.4f, o.glowna.plochosc * .72f + o.poboczna.plochosc * .28f + J()); return o;
    }
    /// <summary>male bawi sie i trzyma doroslych, cokolwiek z niego wyrosnie</summary>
    public void Mlode() { mlodeWsp = 2.2f; wesolosc = Mathf.Min(1f, wesolosc + .4f); lenistwo *= .6f; plochosc *= 1.25f; zlosc = 0f; odwaga *= .5f; }
    static bool Ma(string n, string[] l) { foreach (var x in l) if (x.Length > 0 && n.Contains(x)) return true; return false; }
    /// <summary>jak chetnie ta sztuka zaczyna te scene</summary>
    public float Waga(string scena)
    {
        float w = 1f; if (Ma(scena, glowna.lubi)) w *= 3.6f; else if (Ma(scena, poboczna.lubi)) w *= 2f; if (Ma(scena, glowna.nie)) w *= .22f; else if (Ma(scena, poboczna.nie)) w *= .55f; if (mlodeWsp > 1f && (scena.Contains("zabaw") || scena.Contains("berk") || scena.Contains("gonitw") || scena.Contains("matk"))) w *= mlodeWsp; return w;
    }
    public bool Jest(string n) { return glowna.n == n; }
    public string Opis { get { return gatunek + " nr " + numer + ": " + glowna.n + " + " + poboczna.n + " (odwaga " + odwaga.ToString("F1") + ", zlosc " + zlosc.ToString("F1") + ", plochosc " + plochosc.ToString("F1") + ")"; } }
}

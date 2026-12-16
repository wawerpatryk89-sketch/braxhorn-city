using UnityEngine;
using P = BraxLigaTabela.Proba;

// Stanowiska sa dostepne bez opuszczania obozu i bez zmiany kontrolera postaci.
// 1.12.2026 (właściciel 30.11, 23:18: „obóz nic nie daje”): trening to minigra (BraxMinigra), wynik daje statystyki
// (BraxStatystyki) i kosztuje energię; sen w domku ją odnawia. Rodzaj minigry i statystyka wynikają z nazwy stanowiska.
public sealed class BraxObozTrainingStation : MonoBehaviour, IBraxInterakcja
{
    public string label;
    public Vector2 footprint;
    public BraxGymPlayer player;
    public float sessionSeconds = 10f;
    public int completedSets;
    public bool placZadan;          // stanowisko z placu zadań 30.11 (BraxObozNowe), nie z pierwotnych dziewięciu
    public AnimationClip ruchStanowiska, ruchPartnerki;
    public BraxObozNyxa partnerka;
    public BraxObozRuchStanowiska wykonawca;
    public Vector3 punktSprzetu, kierunekSprzetu;
    public Transform[] ciezary,rozmiary;
    public Mesh[] wariantySan;
    public BraxObozObciazenie Wybor {get;private set;}
    public BraxObozObciazenie Opcja(int i)=>new BraxObozObciazenie(program.ruch,i,
        BraxStatystyki.Wartosc(BraxStatystyki.Stat.Sila),
        BraxStatystyki.Wartosc(BraxStatystyki.Stat.Kondycja),BraxStatystyki.Energia);
    public bool Dostepna(BraxObozObciazenie o)
    {
        if(!o.Aktywne || o.Ruch!=program.ruch)return false;
        if(o.Wolne)return rozmiary!=null && o.Indeks<rozmiary.Length && rozmiary[o.Indeks] &&
            stanowiska!=null && o.Indeks<stanowiska.Length && ciezary!=null && ciezary.Length==1;
        if(o.NaSaniach)return wariantySan!=null && o.Indeks<wariantySan.Length && wariantySan[o.Indeks];
        if(o.Sztanga)
        {
            if(ciezary==null || ciezary.Length!=11 || !ciezary[0])return false;
            for(int i=1;i<=10;i++)
                if(!ciezary[i] || ciezary[i].name!="weight_plate_"+i || !ciezary[i].GetComponent<Renderer>())return false;
        }
        return true;
    }
    public Material splotLiny,znakLiny;
    public Transform kolo,korba,pedalL,pedalP;
    public MeshRenderer licznikRoweru;
    public Shader ekranRoweru;
    Material odczyt;
    BraxObozMonitor licznik;
    void Start()
    {
        if(!Naped||!licznikRoweru||!ekranRoweru)return;
        licznik=new BraxObozMonitor();
        licznik.Numbers.name="Rower · obroty";
        licznik.Obroty(0,program.cykle);
        odczyt=new Material(ekranRoweru){mainTexture=licznik.Numbers};
        licznikRoweru.sharedMaterial=odczyt;
    }
    void OnDestroy()
    {
        if(odczyt)Destroy(odczyt);
        if(licznik!=null && licznik.Numbers)Destroy(licznik.Numbers);
    }
    public bool Naped=>kolo && korba && pedalL && pedalP && pedalL.parent==korba && pedalP.parent==korba;
    public void UstawKorbe(float faza,int obroty)
    {
        licznik?.Obroty(obroty,program.cykle);
        float kat=faza*360f;
        korba.localRotation=Quaternion.AngleAxis(kat,Vector3.right);
        pedalL.localRotation=pedalP.localRotation=Quaternion.AngleAxis(-kat,Vector3.right);
        kolo.localRotation=Quaternion.AngleAxis(kat*3f,Vector3.right);
    }
    public MeshFilter rower;
    public Mesh zrodloPedalow;
    public byte[] czesciPedalow;
    public Vector3 korbaRoweru,gornyPedal;
    public Transform opona, bal, worek, linaDoPrzeciagania;
    public Bounds obrysOpony;
    public Transform[] sanie,opony;
    public Bounds[] obrysyOpon;
    public Vector3[] stanowiska, trasaSkrzyn;
    public BraxObozLinyFalowe liny;
    public BraxObozTarcze tarcze;
    public int Najblizsze(Vector3 p)
    {
        int best=-1;float distance=float.PositiveInfinity;
        if(stanowiska!=null)for(int i=0;i<stanowiska.Length;i++)
        {
            Vector3 d=stanowiska[i]-p;d.y=0f;
            if(d.sqrMagnitude<distance){best=i;distance=d.sqrMagnitude;}
        }
        return best;
    }
    public bool maPunktSprzetu;
    bool exercising;
    int dzienProby, zawodnikProby;
    public bool Punktowana => BraxObozPlan.MoznaZapisacProbe(BraxObozPlan.Liga.zawodnik,Konkurencja());

    struct Plan { public BraxMinigra.Rodzaj rodzaj; public BraxStatystyki.Stat stat, drugi; public float punkty; }

    /// <summary>Nazwa stanowiska → minigra i statystyki (główna i dodatkowa, połowa punktów).</summary>
    static Plan Zaplanuj(string nazwa)
    {
        string n = (nazwa ?? "").ToUpperInvariant();
        var R = BraxMinigra.Rodzaj.Rytm; var S = BraxMinigra.Rodzaj.Sila; var F = BraxMinigra.Rodzaj.Refleks;
        var si = BraxStatystyki.Stat.Sila; var ko = BraxStatystyki.Stat.Kondycja; var te = BraxStatystyki.Stat.Technika; var od = BraxStatystyki.Stat.Odpornosc;
        // siłowe najpierw: „PRZECIĄGANIE LINY” to siła, nie liny do falowania
        if (n.Contains("OPON") || n.Contains("SAŃ") || n.Contains("SANIE") || n.Contains("WYCISKANIE") || n.Contains("HANTLE") || n.Contains("KETTLEBELL") || n.Contains("BRZUSZKI") || n.Contains("BALI") || n.Contains("PRZECIĄGANIE"))
            return new Plan { rodzaj = S, stat = si, drugi = od, punkty = 7 };
        // TARCZE (1.12 noc): dwa ciosy z wołania trenera w tarcze tajskie trzymane przez Nyxę (BraxObozTarcze)
        if (n.Contains("TARCZE") || n.Contains("ŁAPY")) return new Plan { rodzaj = BraxMinigra.Rodzaj.Tarcze, stat = te, drugi = ko, punkty = 7 };
        if (n.Contains("GRUSZK")) return new Plan { rodzaj = F, stat = te, drugi = ko, punkty = 6 };
        if (n.Contains("WAHADŁO") || n.Contains("UNIK")) return new Plan { rodzaj = F, stat = te, drugi = od, punkty = 6 };
        if (n.Contains("SKOK") || n.Contains("STOPNIE")) return new Plan { rodzaj = R, stat = ko, drugi = si, punkty = 6 };
        if (n.Contains("DRABINK") || n.Contains("PŁOTK")) return new Plan { rodzaj = R, stat = ko, drugi = te, punkty = 6 };
        if (n.Contains("SKAKANK")) return new Plan { rodzaj = R, stat = ko, drugi = te, punkty = 6 };
        if (n.Contains("LINY") || n.Contains("ROZGRZEWK")) return new Plan { rodzaj = R, stat = ko, drugi = si, punkty = 5 };
        if (n.Contains("DRĄŻK") || n.Contains("PORĘCZ")) return new Plan { rodzaj = R, stat = si, drugi = ko, punkty = 6 };
        if (n.Contains("WSPINACZK") || n.Contains("LINIE")) return new Plan { rodzaj = S, stat = si, drugi = ko, punkty = 7 };
        return new Plan { rodzaj = R, stat = ko, drugi = si, punkty = 5 };
    }

    /// <summary>Nazwa do przycisku: bez dopisków po „ — ” (np. „ORYGINALNY MODEL 3D”), wielkimi literami.</summary>
    static string Krotko(string nazwa)
    {
        string n = nazwa ?? ""; int i = n.IndexOf(" — ", System.StringComparison.Ordinal);
        return (i > 0 ? n.Substring(0, i) : n).ToUpperInvariant();
    }

    public struct Seria
    {
        public string pierwszy, drugi, ruch;
        public float praca, powrot;
        public int cykle;
        public Seria(string a,string b,float t,float u,int n,string nazwaRuchu)
        {pierwszy=a;drugi=b;praca=t;powrot=u;cykle=n;ruch=nazwaRuchu;}
    }

    public static Seria Program(string nazwa)
    {
        string n=(nazwa??"").ToUpperInvariant();
        if(n.Contains("OPON")) return new Seria("PODWAŻ","PRZETOCZ",1.0f,.52f,6,"OPONA");
        if(n.Contains("SAŃ")||n.Contains("SANIE")) return new Seria("LEWA NOGA","PRAWA NOGA",.42f,.42f,12,"SANIE");
        if(n.Contains("BALI")) return new Seria("PODNIEŚ","ODŁÓŻ",.8f,.9f,6,"BALE");
        if(n.Contains("PRZECIĄGANIE")) return new Seria("CIĄGNIJ","ZAPRZYJ SIĘ",.62f,.42f,10,"PRZECIAGANIE");
        if(n.Contains("PORĘCZ")) return new Seria("OPUŚĆ","WYPCHNIJ",.78f,.52f,8,"PORECZE");
        if(n.Contains("LINY TRENINGOWE")) return new Seria("LEWA FALA","PRAWA FALA",.32f,.32f,14,"FALE");
        if(n.Contains("SKOKI")) return new Seria("WYBICIE","LĄDOWANIE",.85f,.65f,8,"SKOK_TOR");
        if(n.Contains("DRABINKA")) return new Seria("LEWA STOPA","PRAWA STOPA",.52f,.52f,15,"SKOK_TOR");
        if(n.Contains("STOPNIE")) return new Seria("WEJDŹ","ZEJDŹ",.55f,.48f,10,"STOPIEN");
        if(n.Contains("ROZGRZEWKA")) return new Seria("ROZCIĄGNIJ","ROZLUŹNIJ",1.05f,.75f,6,"ROZGRZEWKA");
        if(n.Contains("ROWER")) return new Seria("LEWY PEDAŁ","PRAWY PEDAŁ",.36f,.36f,18,"ROWER");
        if(n.Contains("WYCISKANIE")) return new Seria("OPUŚĆ SZTANGĘ","WYCIŚNIJ",.75f,.50f,8,"WYCISKANIE");
        if(n.Contains("BRZUSZKI")) return new Seria("UNIEŚ TUŁÓW","OPUŚĆ",.57f,.72f,10,"BRZUSZKI");
        if(n.Contains("HANTLE")) return new Seria("UGNIJ","WYPROSTUJ",.50f,.68f,10,"HANTLE");
        if(n.Contains("KETTLEBELL")) return new Seria("WYMACH","POWRÓT",.46f,.53f,12,"KETTLEBELL");
        return default;
    }
    static readonly Vector3[] Skrzynie={new Vector3(1,.532f,-2.2f),new Vector3(1,.682f,0),new Vector3(1,.832f,2.2f),new Vector3(-.6f,.07f,0)};
    static readonly Vector3[] Plotki={new Vector3(-3.8f,.08f,0),new Vector3(-1.5f,.08f,0),new Vector3(1f,.08f,0),new Vector3(3.8f,.08f,0),new Vector3(4.15f,.08f,2.4f),new Vector3(2.7f,.08f,2.4f),new Vector3(.9f,.08f,2.4f),new Vector3(-.9f,.08f,2.4f),new Vector3(-2.7f,.08f,2.4f),new Vector3(-4.15f,.08f,2.4f)};
    Seria program;
    public int LiczbaCykli => program.cykle;
    void Awake(){program=Program(label);}

    void OnEnable()
    {
        BraxInterakcje.Dodaj(this);
        BraxMinigra.Zakonczona+=PoZakonczeniu;
    }
    void PoZakonczeniu(float wynik)
    {
        if(!exercising)return;
        if(wykonawca)wykonawca.Zakoncz(this);
        exercising=false;
    }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        if(exercising){BraxMinigra.Przerwij();PoZakonczeniu(-1f);}
        BraxMinigra.Zakonczona-=PoZakonczeniu;
    }
    bool Nearby(Vector3 p)
    {
        if(tarcze)return tarcze.NaMacie(p);
        int nearest=Najblizsze(p);
        Vector3 d=p-(nearest<0?transform.position:stanowiska[nearest]);
        if(nearest>=0)
        {
            if(Mathf.Abs(d.y)>1.35f*BraxObozZawodnik.K)return false;
            d.y=0;
            if(trasaSkrzyn!=null && trasaSkrzyn.Length>0)return d.magnitude<1.46f*BraxObozZawodnik.K;
            if(program.ruch=="STOPIEN")return d.magnitude<1.48f*BraxObozZawodnik.K;
            return d.magnitude<(program.ruch=="OPONA"?2.35f:1.95f)*BraxObozZawodnik.K;
        }
        d.y=0;
        float radius=Mathf.Clamp(Mathf.Min(footprint.x,footprint.y)*.38f,1.3f,3.2f);
        return d.sqrMagnitude<(radius*radius);
    }
    public string Kontekst(Vector3 p)
    {
        if (!player || !player.ready || player.Paused || !Nearby(p))return "";
        if (exercising || BraxMinigra.Trwa || BraxObozWahadlo.Trwa || BraxObozCwiczenie.Trwa || BraxObozWyscig.Trwa || BraxObozBieznia.Trwa || BraxObozWalka.Trwa) return "";
        // Stanowisko jest dostępne, gdy ćwiczenie odbywa się w świecie gry.
        if (program.cykle==0 && (!tarcze || Zaplanuj(label).rodzaj != BraxMinigra.Rodzaj.Tarcze)) return "";
        return "TRENUJ · "+Krotko(label);           // energia widoczna stale pod pigułką ZAWODNIK
    }
    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p)))return false;
        if(tarcze&&!tarcze.WybierzMate(p))return false;
        if(BraxObozObciazenie.Opcje(program.ruch)>0)
        {
            BraxMinigra.Dobierz(this,program.ruch,Najblizsze(p));
            return true;
        }
        return Zacznij(default);
    }
    public bool Potwierdz(int indeks)
    {
        if(!isActiveAndEnabled || !player || string.IsNullOrEmpty(Kontekst(player.transform.position)))return false;
        var opcja=Opcja(indeks);
        if(!Dostepna(opcja)){BraxSport.Pokaz("BRAK WYBRANEGO SPRZĘTU",2f);return false;}
        return Zacznij(opcja);
    }
    bool Zacznij(BraxObozObciazenie opcja)
    {
        if(!isActiveAndEnabled || !player || string.IsNullOrEmpty(Kontekst(player.transform.position)))return false;
        if(BraxObozInstrukcja.Przed(this,player,BraxObozInstrukcja.DlaStanowiska(this,opcja),()=>Zacznij(opcja)))return true;
        bool punktowana=Punktowana;
        if (punktowana && !BraxStatystyki.MaEnergie(opcja.Koszt))
        {
            BraxSport.Pokaz("ZA MAŁO ENERGII · ŚPIJ W DOMKU ALBO ODPOCZNIJ",3);
            return true;
        }
        var plan=Zaplanuj(label);
        if(program.ruch=="PRZECIAGANIE"&&partnerka&&partnerka.walka&&partnerka.walka.liga)partnerka.walka.liga.PrzygotujPartneraDoInterakcji();
        if(program.ruch=="PRZECIAGANIE" && (!partnerka || !partnerka.isActiveAndEnabled ||
            !partnerka.Gotowa || partnerka.Przejeta || partnerka.NaLapach || !ruchPartnerki))
        {
            BraxSport.Pokaz("PARTNER NIEDOSTĘPNY · LINA",2f);
            return true;
        }
        Wybor=opcja;
        if(opcja.Wolne)ciezary[0]=rozmiary[opcja.Indeks];
        if(program.cykle>0 && (!wykonawca || !ruchStanowiska || !wykonawca.Rozpocznij(this,program.ruch)))
        {
            BraxSport.Pokaz("BRAK RUCHU · "+Krotko(label),2f);
            return true;
        }
        // Próbny trening nie może otworzyć następnego bloku po zmianie etapu.
        dzienProby=punktowana?BraxObozPlan.Dzien:0;
        zawodnikProby=BraxObozPlan.Liga.zawodnik;
        if(!punktowana)BraxSport.Pokaz("TRENING PRÓBNY · BEZ ZAPISU I KOSZTU ENERGII",3f);
        exercising=true;
        if(trasaSkrzyn!=null && trasaSkrzyn.Length>0)
            BraxMinigra.RozpocznijTrase(transform,"SKOKI 30 / 45 / 60",trasaSkrzyn,true,wynik=>Wynik(plan,wynik));
        else if(label.StartsWith("SKOKI NA SKRZYNIE")) BraxMinigra.RozpocznijTrase(transform,Krotko(label),Skrzynie,true,wynik=>Wynik(plan,wynik));
        else if(label.StartsWith("DRABINKA I PŁOTKI")) BraxMinigra.RozpocznijTrase(transform,Krotko(label),Plotki,false,wynik=>Wynik(plan,wynik));
        else if(program.cykle>0)
        {
            float rezerwa=(BraxStatystyki.Wartosc(plan.stat)+BraxStatystyki.Energia)/200f;
            BraxMinigra.RozpocznijSerie(program,Krotko(label),wynik=>Wynik(plan,wynik),opcja,rezerwa);
        }
        else BraxMinigra.Rozpocznij(plan.rodzaj,Krotko(label),wynik=>Wynik(plan,wynik));
        return true;
    }
    P Konkurencja()
    {
        switch(program.ruch)
        {
            case "OPONA":return P.Opona;
            case "SANIE":return P.Sanie;
            case "BALE":return P.Bale;
            case "PRZECIAGANIE":return P.LinaPara;
            case "PORECZE":return P.Porecze;
            case "FALE":return P.Fale;
            case "SKOK_TOR":return label.StartsWith("DRABINKA")?P.Plotki:P.Skrzynie;
            case "STOPIEN":return P.Stopien;
            case "ROZGRZEWKA":return P.Rozgrzewka;
            case "ROWER":return P.Rower;
            case "WYCISKANIE":return P.Wyciskanie;
            case "BRZUSZKI":return P.Brzuszki;
            case "HANTLE":return P.Hantle;
            case "KETTLEBELL":return P.Kettle;
            default:return P.Tarcze;
        }
    }
    void Wynik(Plan plan,float wynik)
    {
        if(wykonawca) wykonawca.Zakoncz(this);
        exercising=false;
        if(dzienProby!=BraxObozPlan.Dzien || zawodnikProby!=BraxObozPlan.Liga.zawodnik || !Punktowana)
        {
            BraxSport.Pokaz("TRENING PRÓBNY · "+Mathf.RoundToInt(wynik*100)+"% · BEZ ZAPISU I KOSZTU ENERGII",3f);
            return;
        }
        if(BraxMinigra.NieudanaProba)
        {
            int pelne=BraxMinigra.UkonczoneCykle;
            // Only full cycles earn partial progress. No completed-set or
            // daily-plan credit after a failed lift.
            BraxStatystyki.ZuzyjEnergie(Mathf.Lerp(3f,Wybor.Koszt,wynik));
            if(pelne>0)
            {
                BraxObozPlan.ZapiszProbeCzesciowa(Konkurencja(),(Wybor.Wartosc+(Wybor.NaSaniach?20:0))*pelne);
                BraxStatystyki.Dodaj(plan.stat,plan.punkty*wynik);
                BraxStatystyki.Dodaj(plan.drugi,plan.punkty*.5f*wynik);
            }
            string wynikProby=Wybor.Opis+"   ·   "+(Wybor.NaSaniach?"PEŁNE CYKLE ":"POWTÓRZENIA ")+pelne+
                "/"+program.cykle+"   ·   BRAK SIŁY";
            BraxMinigra.Dobierz(this,program.ruch,Wybor.Indeks-1,wynikProby);
            return;
        }
        P dyscyplina=Konkurencja();
        int punkty=Wybor.Aktywne?(Wybor.Wartosc+(Wybor.NaSaniach?20:0))*BraxMinigra.UkonczoneCykle:Mathf.RoundToInt(wynik*100);
        if(punkty==0 && dyscyplina!=P.LinaPara)
        {
            BraxStatystyki.ZuzyjEnergie(Wybor.Koszt);
            BraxSport.Pokaz("BRAK ZALICZENIA · SPRÓBUJ PONOWNIE",3f);
            return;
        }
        completedSets++;
        if(dyscyplina==P.LinaPara)
        {
            var liga=BraxObozPlan.Liga;
            liga.Wynik(liga.partner,dyscyplina,100-punkty,BraxObozPlan.Dzien);
        }
        BraxObozPlan.Zmierz(dyscyplina,punkty);
        BraxStatystyki.ZuzyjEnergie(Wybor.Koszt);
        plan.punkty*=Wybor.Punkty;
        float a=BraxStatystyki.Dodaj(plan.stat,plan.punkty*wynik);
        float b=BraxStatystyki.Dodaj(plan.drugi,plan.punkty*.5f*wynik);
        if(plan.stat==BraxStatystyki.Stat.Sila)BraxObozPlan.Stanowisko(wynik,dyscyplina);   // plan dnia: SIŁA · 2 stanowiska
        string ocena=wynik>=.85f?"ŚWIETNIE":wynik>=.5f?"DOBRZE":"SŁABO";
        if(program.ruch=="PRZECIAGANIE")
            ocena=wynik>.5f?"WYGRYWA "+BraxObozPlan.Gracz:wynik<.5f?"WYGRYWA "+BraxObozPlan.Rywal:"REMIS";
        BraxSport.Pokaz(ocena+" · +"+a.ToString("0.0")+" "+BraxStatystyki.Nazwy[(int)plan.stat]+" · +"+b.ToString("0.0")+" "+BraxStatystyki.Nazwy[(int)plan.drugi],4);
    }
    void Update()
    {
        if (!exercising)return;
        if (!BraxMinigra.Trwa) { if(wykonawca) wykonawca.Zakoncz(this); exercising=false; return; }          // przerwana przyciskiem PRZERWIJ
        if (player && player.Paused) return;
        if (!player || (!BraxMinigra.TarczeTrwaja && !BraxMinigra.TrasaTrwa && !BraxMinigra.SeriaTrwa && !Nearby(player.transform.position)))
        {
            BraxMinigra.Przerwij();
        }
    }
}

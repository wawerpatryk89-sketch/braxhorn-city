using UnityEngine;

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
    bool exercising;

    struct Plan { public BraxMinigra.Rodzaj rodzaj; public BraxStatystyki.Stat stat, drugi; public float punkty; }

    /// <summary>Nazwa stanowiska → minigra i statystyki (główna i dodatkowa, połowa punktów).</summary>
    static Plan Zaplanuj(string nazwa)
    {
        string n = (nazwa ?? "").ToUpperInvariant();
        var R = BraxMinigra.Rodzaj.Rytm; var S = BraxMinigra.Rodzaj.Sila; var F = BraxMinigra.Rodzaj.Refleks;
        var si = BraxStatystyki.Stat.Sila; var ko = BraxStatystyki.Stat.Kondycja; var te = BraxStatystyki.Stat.Technika; var od = BraxStatystyki.Stat.Odpornosc;
        // siłowe najpierw: „PRZECIĄGANIE LINY” to siła, nie liny do falowania
        if (n.Contains("OPON") || n.Contains("SAŃ") || n.Contains("SANIE") || n.Contains("BALI") || n.Contains("PRZECIĄGANIE"))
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

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); if (exercising) BraxMinigra.Przerwij(); exercising = false; }
    bool Nearby(Vector3 p)
    {
        Vector3 d=p-transform.position;
        d.y=0;
        float radius=Mathf.Clamp(Mathf.Min(footprint.x,footprint.y)*.38f,1.3f,3.2f);
        return d.sqrMagnitude<(radius*radius);
    }
    public string Kontekst(Vector3 p)
    {
        if (!player || !player.ready || player.Paused || BraxObozArena.AnyActive || !Nearby(p))return "";
        if (exercising || BraxMinigra.Trwa || BraxObozWahadlo.Trwa || BraxObozCwiczenie.Trwa || BraxObozBieznia.Trwa || BraxObozWalka.Trwa) return "";
        // Stanowisko jest dostępne, gdy ćwiczenie odbywa się w świecie gry.
        if (Zaplanuj(label).rodzaj != BraxMinigra.Rodzaj.Tarcze) return "";
        return "TRENUJ · "+Krotko(label);           // energia widoczna stale pod pigułką ZAWODNIK
    }
    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p)))return false;
        if (!BraxStatystyki.MaEnergie())
        {
            BraxSport.Pokaz("ZA MAŁO ENERGII · ŚPIJ W DOMKU ALBO ODPOCZNIJ",3);
            return true;
        }
        var plan=Zaplanuj(label);
        exercising=true;
        // Animacja treningowa tylko, jeśli istnieje kompatybilny klip — brak klipu nie wykrzywia szkieletu.
        if (player.clips && player.clips["Training"]!=null)
            player.clips.CrossFade("Training",.18f,PlayMode.StopAll);
        BraxMinigra.Rozpocznij(plan.rodzaj,Krotko(label),wynik=>Wynik(plan,wynik));
        return true;
    }
    void Wynik(Plan plan,float wynik)
    {
        exercising=false;completedSets++;
        BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
        float a=BraxStatystyki.Dodaj(plan.stat,plan.punkty*wynik);
        float b=BraxStatystyki.Dodaj(plan.drugi,plan.punkty*.5f*wynik);
        if(plan.stat==BraxStatystyki.Stat.Sila)BraxObozPlan.Stanowisko(wynik);   // plan dnia: SIŁA · 2 stanowiska
        string ocena=wynik>=.85f?"ŚWIETNIE":wynik>=.5f?"DOBRZE":"SŁABO";
        BraxSport.Pokaz(ocena+" · +"+a.ToString("0.0")+" "+BraxStatystyki.Nazwy[(int)plan.stat]+" · +"+b.ToString("0.0")+" "+BraxStatystyki.Nazwy[(int)plan.drugi],4);
    }
    void Update()
    {
        if (!exercising)return;
        if (!BraxMinigra.Trwa) { exercising=false; return; }          // przerwana przyciskiem PRZERWIJ
        if (!player || player.Paused || (!BraxMinigra.TarczeTrwaja && !Nearby(player.transform.position)))
        {
            exercising=false;
            BraxMinigra.Przerwij();
        }
    }
}

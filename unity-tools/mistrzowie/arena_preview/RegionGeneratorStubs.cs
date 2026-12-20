// The arena preview compiles BraxChampionsBuildings.cs (the whole region's build order) but draws only the arena: the other
// region generators it calls are empty stand-ins here (each has its own preview project with the real code).
public static partial class BraxChampionsE1 { public static void Generate(string o) { } }
public static partial class BraxChampionsD2 { public static void Generate(string o) { } public static void GenerateG1(string o) { } }
public static class BraxChampionsPostacie { public static int Generate() => 0; }
public static class BraxChampionsPlakaty { public static int Generate() => 0; }
public static partial class BraxChampionsAquapark { public static int Generate() => 0; }
public static class BraxChampionsCasinoT11 { public static void Generate(string o) { } }
internal static class BraxMontazMM
{
    internal const string T11 = "T11 | KASYNO WAWER";
    internal static UnityEngine.GameObject Jeden(string id, System.Action wstaw) => null;
}
namespace Braxhorn.RS.Editor
{
    public static class RSNeighbourhood { public static void Build() { } }
}
public static class BraxChampionsPostep
{
    public static bool Wznowienie => false;
    public static int Wartosc(string id) => 0;
    public static void Licznik(string id, int n) { }
    public static void Krok(string id, System.Action build, bool required=false)
    {
        // The first regional step generates A1. No other building belongs to this mesh dump.
        if (id == "budynek A1") build();
    }
}
public static class BraxChampionsFlagi
{
    public const string ArenaAtlas="champion_arena_atlas";
    public static string Wlasna(string nazwa)
    {
        string path="Assets/Source/Mistrzowie/FlagiWlasciciel/flagi/"+nazwa+".png";
        return System.IO.File.Exists(path) ? path : null;
    }
}
public static class BraxChampionsWiezowce
{
    public static readonly string[] Ids=System.Array.Empty<string>();
    public static void Generate(string id, object materials, string output) { }
}
public static class BraxChampionsPuls { public static bool WSwiecie => false; public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsWilleX1130 { public static void Zjazdy() { } public static void Wstaw(int n) { } }
public static class BraxChampionsWilleDzialki { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsTorKladow { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsSalonAuto { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsParkCentralny { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsLasDworca { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsBank { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsPodMostem { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsWiaty { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsOsiedlePolnoc { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsDomWawerow { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxChampionsStacjaPaliw { public static void Zbuduj(UnityEngine.Transform t) { } }
public static class BraxSluzbyMM { public static void Montuj(bool szpital) { } }
public static class BraxParkingH4 { public static void Postaw() { } }
public static class BraxChampionsHale { public static void Zbuduj(UnityEngine.Transform t) { } }

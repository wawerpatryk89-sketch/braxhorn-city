using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// MIASTO MISTRZÓW - THE WORLD BUILT IN STEPS, SAVED AS IT GOES (owner 10.12.2026 06:29-06:34: "przed każdym padnięciem ma robić
// zapis miasta, żeby kontynuację robić, nie od nowa"; "Zapis po każdym kroku ... Po każdym skończonym kroku scena i pliki
// zapisują się na dysk razem z listą, co jest już gotowe"; "Strażnik pamięci. Jeśli pamięci zaczyna brakować, gra zapisuje się
// i sama kończy przebieg, zanim padnie"; "Następny przebieg otwiera zapisany świat i kontynuuje od pierwszego niezrobionego
// kroku. Nie generuje od zera"; "rośnie nam to będzie padać co chwilę ... to się powinno zapisywać w etapach").
//
// The city's part 1 (BraxChampionsBuild) is a list of steps: the foundation, the infrastructure, the arena A1, then every
// district of BraxChampionsBuildings one by one (the casino T11, E1, D2, G1, the aquapark, the villas, the quad track, ...,
// every apartment block, every tower), then the hotel T03. After a step:
//  - a CHECKPOINT when 10 minutes have passed since the last one (a scene this size takes a while to write; every step would
//    double the build): the open scene and every asset saved, then mistrzowie-postep.json - the commit, the steps done and
//    saved, the build's report so far, the static state later steps and part 2 need (the far land's press flags) and the
//    counters (which buildings came out);
//  - the MEMORY GUARD: the runner's free memory (MemAvailable) and its free swap read from /proc/meminfo; when either runs low,
//    a checkpoint and the Unity process ends cleanly (Przerwij) - its memory given back, the next process (the workflow's
//    part 2, or the next run) opens the saved world and goes on.
// A step in progress when Unity is killed is simply done again: the checkpoint's scene was written before it began. Only top
// steps count (a step's own inner pieces never: their district would be half in the saved scene).
public static class BraxChampionsPostep
{
    public const string Plik = "mistrzowie-postep.json";
    public const float MinutyMiedzyZapisami = 10f;
    // the guard: below these the process saves and ends (build 94 ran its peak at 2.2 GB free with 25 GB of swap left)
    public const long MinPamiecKb = 1400000, MinSwapKb = 7000000;

    [Serializable] public sealed class Stan
    {
        public string commit = "";
        public List<string> kroki = new List<string>();
        public string raport = "";
        public bool dociskWille, dociskTor, dociskOsiedlePolnoc, dociskOsiedleMorze, dociskDomWawerow;
        public List<string> klucze = new List<string>();
        public List<int> wartosci = new List<int>();
        public string przerwano = "";
        public int procesy;
        public bool czesc1Gotowa;
    }
    public sealed class Przerwij : Exception { public Przerwij(string m) : base(m) { } }

    static Stan stan;
    static readonly List<string> poZapisie = new List<string>();
    static readonly Dictionary<string, int> licznikiPoZapisie = new Dictionary<string, int>();
    static DateTime ostatniZapis = DateTime.UtcNow;
    static int glebokosc;

    /// <summary>This process continues a saved world: its done steps are skipped.</summary>
    public static bool Wznowienie { get; private set; }
    public static bool Aktywny => stan != null;
    public static string Raport => stan != null ? stan.raport : "";
    public static int Gotowych => stan != null ? stan.kroki.Count : 0;

    /// <summary>The start of the city's generation: the progress of this very commit, if a process before saved some.</summary>
    public static bool Wczytaj(string commit)
    {
        stan = null; Wznowienie = false; poZapisie.Clear(); licznikiPoZapisie.Clear(); glebokosc = 0;
        if (File.Exists(Plik))
        {
            try
            {
                var s = JsonUtility.FromJson<Stan>(File.ReadAllText(Plik));
                if (s != null && s.commit == commit && s.kroki.Count > 0 && !s.czesc1Gotowa) { stan = s; Wznowienie = true; }
                else Debug.Log("BRAX_POSTEP zapis z innego commitu albo pełny (" + (s != null ? s.commit : "?") + ") - nowy świat");
            }
            catch (Exception e) { Debug.LogWarning("BRAX_POSTEP nieczytelny " + Plik + ": " + e.Message + " - nowy świat"); }
        }
        if (stan == null) stan = new Stan { commit = commit };
        stan.procesy++; stan.przerwano = "";
        ostatniZapis = DateTime.UtcNow;
        Debug.Log("BRAX_POSTEP " + (Wznowienie ? "WZNOWIENIE: " + stan.kroki.Count + " kroków gotowych [" + string.Join(", ", stan.kroki) + "]" : "nowy świat") + " · proces Unity nr " + stan.procesy);
        return Wznowienie;
    }

    /// <summary>A resumed world: the static state its done steps left behind (the far land's press, BraxChampionsHorizon).</summary>
    public static void PrzywrocStan()
    {
        if (stan == null || !Wznowienie) return;
        BraxChampionsWilleDzialki.DociskUstawiony = stan.dociskWille;
        BraxChampionsTorKladow.DociskUstawiony = stan.dociskTor;
        BraxChampionsOsiedlePolnoc.DociskUstawiony = stan.dociskOsiedlePolnoc;
        BraxChampionsOsiedleMorze.DociskUstawiony = stan.dociskOsiedleMorze;
        BraxChampionsDomWawerow.DociskUstawiony = stan.dociskDomWawerow;
        Func<float, float, float> d = null;
        if (stan.dociskWille) d = BraxChampionsWilleDzialki.Docisk;
        if (stan.dociskTor) { var p = d; d = (x, z) => Mathf.Min(p != null ? p(x, z) : float.PositiveInfinity, BraxChampionsTorKladow.Docisk(x, z)); }
        if (stan.dociskOsiedlePolnoc) { var q = d; d = (x, z) => Mathf.Min(q != null ? q(x, z) : float.PositiveInfinity, BraxChampionsOsiedlePolnoc.Docisk(x, z)); }
        if (stan.dociskOsiedleMorze) { var q = d; d = (x, z) => Mathf.Min(q != null ? q(x, z) : float.PositiveInfinity, BraxChampionsOsiedleMorze.Docisk(x, z)); }
        if (stan.dociskDomWawerow) { var q = d; d = (x, z) => Mathf.Min(q != null ? q(x, z) : float.PositiveInfinity, BraxChampionsDomWawerow.Docisk(x, z)); }
        BraxChampionsHorizon.Docisk = d;
        Debug.Log("BRAX_POSTEP stan przywrócony: docisk wille=" + stan.dociskWille + " tor=" + stan.dociskTor + " północ=" + stan.dociskOsiedlePolnoc + " morze=" + stan.dociskOsiedleMorze + " Wawerowie=" + stan.dociskDomWawerow);
    }

    /// <summary>A big stage of BraxChampionsBuild done (the foundation, the infrastructure, the buildings, T03): its checkpoint is
    /// written by the caller (Zapisz) right after.</summary>
    public static void Oznacz(string krok) { if (stan != null && !Zrobiony(krok)) poZapisie.Add(krok); }

    public static bool Zrobiony(string krok) => stan != null && (stan.kroki.Contains(krok) || poZapisie.Contains(krok));

    /// <summary>A counter a step leaves (a building that came out): kept with the checkpoint, read back on resume.</summary>
    public static void Licznik(string k, int v) { if (stan != null) licznikiPoZapisie[k] = v; }
    public static int Wartosc(string k, int domyslnie = 0)
    {
        if (licznikiPoZapisie.TryGetValue(k, out int v)) return v;
        if (stan != null) { int i = stan.klucze.IndexOf(k); if (i >= 0 && i < stan.wartosci.Count) return stan.wartosci[i]; }
        return domyslnie;
    }

    /// <summary>One top step of the city: skipped when done and saved; done otherwise; then a checkpoint when it is time, and
    /// the memory guard. twardy: its failure fails the build (the foundation, the arena); else BraxChampionsFoundation.Optional's
    /// rule: a failure leaves no half object, a warning, the city goes on.</summary>
    public static void Krok(string krok, Action a, bool twardy = false, Func<string> raport = null)
    {
        if (Zrobiony(krok)) { Debug.Log("BRAX_POSTEP pominięty (gotowy w zapisie): " + krok); return; }
        if (stan == null || glebokosc > 0)
        {
            if (twardy) a(); else BraxChampionsFoundation.Optional(krok, a);
            return;
        }
        var t = System.Diagnostics.Stopwatch.StartNew();
        glebokosc++;
        try { if (twardy) a(); else BraxChampionsFoundation.Optional(krok, a); }
        finally { glebokosc--; }
        poZapisie.Add(krok);
        Debug.Log("BRAX_POSTEP krok gotowy: " + krok + " (" + t.Elapsed.TotalSeconds.ToString("F0") + " s)");
        PoKroku(krok, raport);
    }

    static void PoKroku(string krok, Func<string> raport)
    {
        bool malo = MaloPamieci(out string opis);
        if (malo || (DateTime.UtcNow - ostatniZapis).TotalMinutes >= MinutyMiedzyZapisami)
            Zapisz(raport != null ? raport() : null, malo ? "mało pamięci po kroku " + krok + " (" + opis + ")" : "");
        if (malo) throw new Przerwij("mało pamięci po kroku " + krok + " (" + opis + "): świat zapisany, dalej w następnym procesie Unity");
    }

    /// <summary>The checkpoint: every asset and the open scene written, then the list of the steps they hold.</summary>
    public static void Zapisz(string raport, string powod)
    {
        if (stan == null) return;
        var t = System.Diagnostics.Stopwatch.StartNew();
        AssetDatabase.SaveAssets();
        var sc = SceneManager.GetActiveScene();
        if (sc.IsValid() && !string.IsNullOrEmpty(sc.path) && !EditorSceneManager.SaveScene(sc)) throw new IOException("BRAX_POSTEP: zapis sceny " + sc.path + " nieudany");
        stan.kroki.AddRange(poZapisie); poZapisie.Clear();
        foreach (var kv in licznikiPoZapisie)
        {
            int i = stan.klucze.IndexOf(kv.Key);
            if (i >= 0) stan.wartosci[i] = kv.Value; else { stan.klucze.Add(kv.Key); stan.wartosci.Add(kv.Value); }
        }
        licznikiPoZapisie.Clear();
        if (!string.IsNullOrEmpty(raport)) stan.raport = raport;
        stan.dociskWille = BraxChampionsWilleDzialki.DociskUstawiony; stan.dociskTor = BraxChampionsTorKladow.DociskUstawiony;
        stan.dociskOsiedlePolnoc = BraxChampionsOsiedlePolnoc.DociskUstawiony; stan.dociskOsiedleMorze = BraxChampionsOsiedleMorze.DociskUstawiony;
        stan.dociskDomWawerow = BraxChampionsDomWawerow.DociskUstawiony;
        stan.przerwano = powod ?? "";
        File.WriteAllText(Plik + ".tmp", JsonUtility.ToJson(stan, true));
        File.Copy(Plik + ".tmp", Plik, true); File.Delete(Plik + ".tmp");
        ostatniZapis = DateTime.UtcNow;
        Debug.Log("BRAX_POSTEP ZAPIS: scena " + sc.path + " + zasoby, " + stan.kroki.Count + " kroków gotowych, w " + t.Elapsed.TotalSeconds.ToString("F0") + " s" + (string.IsNullOrEmpty(powod) ? "" : " · " + powod));
    }

    /// <summary>Part 1 complete (the city through T03 saved by BraxChampionsBuild): the list stays as the evidence.</summary>
    public static void Czesc1Gotowa(string raport)
    {
        if (stan == null) return;
        Zapisz(raport, "");
        stan.czesc1Gotowa = true;
        File.WriteAllText(Plik, JsonUtility.ToJson(stan, true));
    }

    /// <summary>The runner's memory (Linux): MemAvailable and SwapFree in kB; low when either is under its floor.</summary>
    public static bool MaloPamieci(out string opis)
    {
        opis = "";
        try
        {
            if (!File.Exists("/proc/meminfo")) return false;
            long dost = -1, swap = -1, swapAll = -1;
            foreach (var l in File.ReadAllLines("/proc/meminfo"))
            {
                if (l.StartsWith("MemAvailable:")) dost = Kb(l); else if (l.StartsWith("SwapFree:")) swap = Kb(l); else if (l.StartsWith("SwapTotal:")) swapAll = Kb(l);
            }
            opis = "mem_avail=" + dost + " kB swap_free=" + swap + " kB";
            bool malo = (dost >= 0 && dost < MinPamiecKb) || (swapAll > 0 && swap >= 0 && swap < MinSwapKb);
            return malo;
        }
        catch (Exception e) { opis = "n/a " + e.Message; return false; }
    }
    static long Kb(string l)
    {
        var c = l.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        return c.Length >= 2 && long.TryParse(c[1], out long v) ? v : -1;
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

// MIASTO R1 — ZAPIS POSTĘPU GENEROWANIA I KONTYNUACJA (właściciel 10.12.2026, 06:29–06:37: „za każdym razem ma robić zapis
// i kontynuujemy”, „przed każdym padnięciem ma robić zapis, żeby kontynuować”, „nawet jeżeli nie wygeneruje się cały świat, to
// ma się zapisać i od tego momentu kontynuować dalej”, „to musi tak być, bo to będzie co chwilę padać, bo to rośnie”).
//
// Przyczyna: generowanie miasta (ok. 3 h w jednym procesie Unity) rośnie w pamięci; bolidy 48411020264 i 48451123164 padły
// pod koniec (exit 137 / wyłączony runner) i całe generowanie przepadło. Teraz:
//  • po krokach rejonu (BraxRegion.Step) świat jest ZAPISYWANY: kopia sceny (Postep/z<N>/BraxhornCity_postep.unity — scena
//    w edytorze zostaje „bez nazwy”, jak dotąd), siatki z kodu jako pliki, stan statyczny generatora (BraxPostepStatyczne),
//    ustawienia projektu i lista gotowych kroków (postep.json — pisany na końcu, więc zawsze wskazuje kompletny zapis).
//    Zapis co ZapisCoMin minut, zawsze przed krokiem ciężkim (osiedle Bydgoszcz) i gdy pamięci zostaje mało;
//  • MIGAWKA dla CI: po każdym zapisie katalog build/postep/z<N> (twarde dowiązania — bez kopiowania gigabajtów) i znacznik
//    z<N>.gotowe; wysyłacz w tle (workflow) szyfruje go i wysyła do ukrytego wydania OD RAZU — zapis przetrwa nawet
//    wyłączenie maszyny CI (bolid 48451123164: „runner has received a shutdown signal” — nic z dysku nie zostało);
//  • STRAŻNIK: przed każdym krokiem sprawdza wolną pamięć (RAM + swap hosta i limit kontenera) i czas do terminu kroku CI;
//    gdy za mało — zapisuje i KOŃCZY przebieg czysto (build/Android/etap-postep.txt), zanim Unity padnie;
//  • następny przebieg (ten sam klucz kodu i źródeł — BraxRejonBuildu.Klucz) otwiera zapisaną scenę, przywraca stan
//    statyczny i ustawienia i robi tylko kroki niezrobione; dalej reszta buildu jak zwykle (obróbka, sceny, obszary, APK).
// Bez linii „termin”/„klucz” w rejon-ci.txt (lokalnie, inne workflowy) i poza rejonem miasto na Androida — wyłączone.
public static class BraxPostep
{
    public const string Katalog = "Assets/PlayableGenerated/Postep";
    public const string PlikStanu = Katalog + "/postep.json";
    public const float ZapisCoMin = 40f;            // zapis po kroku, gdy od ostatniego minęło tyle minut
    public const float StopPonizejGB = 9f;          // przed krokiem: mniej wolnej pamięci → zapis i koniec przebiegu
    public const float ZapisPonizejGB = 14f;        // przed krokiem: mniej → zapis (bez końca), nie częściej niż co 15 min
    public const float StopPrzedTerminemMin = 50f;  // przed krokiem: mniej minut do terminu kroku CI → zapis i koniec
    public const float CiezkiKrokGB = 16f;          // krok ciężki rusza tylko z takim zapasem pamięci (inaczej zapis i koniec)
    public const float CiezkiKrokMin = 110f;        // … i z takim zapasem czasu (osiedle Bydgoszcz: 1–1,5 h)
    public const float OgonMin = 80f;               // po krokach rejonu: obróbka miasta, zapis scen, obszary (~45–60 min)
    // kroki ciężkie (zapis przed nimi zawsze): duże wczytanie siatek i modeli właściciela
    static readonly string[] Ciezkie = { "Bydgoszcz: osiedle", "Bydgoszcz: Stary Rynek" };

    [Serializable]
    public sealed class Stan
    {
        public string klucz, rejon, utworzono, commit, katalog, scena, ostatniKrok, powod, ustawienia;
        public int zapis, przebieg;
        public List<string> kroki = new List<string>();
    }

    static Stan stan;                  // bieżący (zapisywany) stan
    static Stan wczytany;              // stan z poprzedniego przebiegu (kontynuacja)
    static bool aktywny;
    static DateTime ostatniZapis = DateTime.UtcNow;
    static int przebieg = 1;
    public static bool Wznowienie { get; private set; }
    public static bool Zatrzymano { get; private set; }
    public static string Powod { get; private set; } = "";
    public static bool Aktywny => aktywny;

    static string Commit => Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "lokalnie";
    static string Migawki => Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/postep"));

    // ------------------------------------------------------------------ start i kontynuacja

    static Stan CzytajStan()
    {
        try { return File.Exists(PlikStanu) ? JsonUtility.FromJson<Stan>(File.ReadAllText(PlikStanu)) : null; }
        catch (Exception e) { Debug.LogWarning("BRAXHORN_POSTEP stan nieczytelny: " + e.Message); return null; }
    }

    /// <summary>Czy na dysku jest kompletny zapis postępu dla bieżącego klucza (rejon miasto). Bez wczytywania sceny.</summary>
    public static bool JestPostep()
    {
        var s = CzytajStan();
        string k = BraxRejonBuildu.Klucz;
        bool ok = s != null && s.rejon == "miasto" && k.Length > 10 && s.klucz == k && s.kroki != null && s.kroki.Count > 0
                  && !string.IsNullOrEmpty(s.scena) && s.scena.StartsWith(Katalog + "/", StringComparison.Ordinal) && File.Exists(s.scena)
                  && File.Exists(s.katalog + "/statyczne.bin");
        if (s != null) Debug.Log("BRAXHORN_POSTEP na dysku: zapis " + s.zapis + " (klucz " + (s.klucz == k ? "zgodny" : "INNY: " + s.klucz) + ", kroków " + (s.kroki?.Count ?? 0)
                                 + ", scena " + (File.Exists(s.scena ?? "") ? "jest" : "BRAK") + ") — " + (ok ? "KONTYNUACJA" : "nie do kontynuacji, generowanie od początku"));
        return ok;
    }

    /// <summary>Włącza zapis postępu w tym przebiegu (tylko rejon miasto, Android, z kluczem i terminem z CI).</summary>
    public static void Start(bool wlacz)
    {
        aktywny = wlacz && BraxRejonBuildu.EtapamiR1;
        Zatrzymano = false; Powod = ""; Wznowienie = false; przebieg = 1;
        ostatniZapis = DateTime.UtcNow;
        stan = new Stan { klucz = BraxRejonBuildu.Klucz, rejon = "miasto", przebieg = 1 };
        Debug.Log("BRAXHORN_POSTEP " + (aktywny ? "włączony (zapis po krokach rejonu, strażnik pamięci i terminu, migawki do CI)" : "wyłączony (lokalnie / inny rejon / bez klucza i terminu)")
                  + ", " + Pamiec() + ", do terminu " + DoTerminu());
    }

    /// <summary>Kontynuacja: otwiera zapisaną scenę, przywraca stan statyczny generatora i ustawienia. Zwraca otwartą scenę.</summary>
    public static Scene Wczytaj()
    {
        wczytany = CzytajStan();
        if (wczytany == null || !JestPostep()) throw new InvalidOperationException("BRAXHORN_POSTEP brak kompletnego zapisu do kontynuacji");
        var t = DateTime.UtcNow;
        BraxRejonBuildu.UstawZJson(wczytany.ustawienia, "BRAXHORN_POSTEP");
        var scene = EditorSceneManager.OpenScene(wczytany.scena, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        var tS = DateTime.UtcNow;
        int pola = BraxPostepStatyczne.Przywroc(wczytany.katalog + "/statyczne.bin", scene);
        Wznowienie = true;
        przebieg = wczytany.przebieg + 1;
        stan = new Stan { klucz = wczytany.klucz, rejon = wczytany.rejon, przebieg = przebieg, zapis = wczytany.zapis, kroki = new List<string>(wczytany.kroki), ostatniKrok = wczytany.ostatniKrok, katalog = wczytany.katalog, scena = wczytany.scena };
        aktywny = BraxRejonBuildu.EtapamiR1;
        ostatniZapis = DateTime.UtcNow; Zatrzymano = false; Powod = "";
        Debug.Log("BRAXHORN_POSTEP KONTYNUACJA przebieg " + przebieg + ": scena " + wczytany.scena + " (zapis " + wczytany.zapis + " z " + wczytany.utworzono
                  + ", commit " + wczytany.commit + "), gotowych kroków " + wczytany.kroki.Count + ", ostatni „" + wczytany.ostatniKrok + "”, pola statyczne " + pola
                  + ", wczytanie sceny " + (tS - t).TotalSeconds.ToString("F0", CultureInfo.InvariantCulture) + " s, stanu " + (DateTime.UtcNow - tS).TotalSeconds.ToString("F0", CultureInfo.InvariantCulture)
                  + " s, " + Pamiec() + ", do terminu " + DoTerminu());
        return scene;
    }

    /// <summary>Krok zrobiony w poprzednim przebiegu (pomijany) albo przebieg zatrzymany (reszta kroków na następny przebieg).</summary>
    public static bool Pomin(string krok) => Zatrzymano || (Wznowienie && wczytany != null && wczytany.kroki.Contains(krok));

    static string DoTerminu() { double m = BraxRejonBuildu.MinutDoTerminu(); return m > 100000 ? "bez terminu" : m.ToString("F0", CultureInfo.InvariantCulture) + " min"; }

    // ------------------------------------------------------------------ strażnik i zapis

    /// <summary>Przed krokiem: strażnik pamięci i terminu. Może zapisać świat (stan po poprzednim kroku) i zatrzymać przebieg.
    /// zapasMin — ile minut do terminu musi zostać, żeby zacząć (domyślnie StopPrzedTerminemMin).</summary>
    public static void PrzedKrokiem(string krok, float zapasMin = StopPrzedTerminemMin)
    {
        if (!aktywny || Zatrzymano) return;
        double wolne = WolneGB(), doTerminu = BraxRejonBuildu.MinutDoTerminu();
        bool ciezki = Ciezkie.Any(c => krok.IndexOf(c, StringComparison.Ordinal) >= 0);
        if (ciezki) zapasMin = Math.Max(zapasMin, CiezkiKrokMin);
        string F(double x) => x.ToString("F1", CultureInfo.InvariantCulture);
        string powod = null;
        if (wolne < StopPonizejGB) powod = "mało pamięci przed „" + krok + "”: wolne " + F(wolne) + " GB (próg " + StopPonizejGB + " GB)";
        else if (doTerminu < zapasMin) powod = "do terminu kroku CI " + doTerminu.ToString("F0", CultureInfo.InvariantCulture) + " min, a „" + krok + "” potrzebuje zapasu " + zapasMin + " min";
        else if (ciezki && wolne < CiezkiKrokGB) powod = "krok ciężki „" + krok + "” bez zapasu pamięci: wolne " + F(wolne) + " GB (wymagane " + CiezkiKrokGB + " GB)";
        else if (ciezki && stan.kroki.Count > (Wznowienie ? wczytany.kroki.Count : 0))
            powod = "oddzielny przebieg przed: " + krok;
        if (powod != null)
        {
            // bez nowego kroku w tym przebiegu zatrzymanie nic by nie dało (następny przebieg stanąłby w tym samym miejscu) —
            // wtedy tylko przy krytycznie małej pamięci
            int nowe = stan.kroki.Count - (Wznowienie && wczytany != null ? wczytany.kroki.Count : 0);
            if (stan.kroki.Count == 0 || (nowe <= 0 && wolne >= 4)) { Debug.LogWarning("BRAXHORN_POSTEP " + powod + " — ale w tym przebiegu nie ma jeszcze nowego kroku (zatrzymanie nic nie da); generowanie dalej"); return; }
            if (Zapisz("przed „" + krok + "” — " + powod)) { Zatrzymano = true; Powod = powod; Debug.LogWarning("BRAXHORN_POSTEP STOP: " + powod + " — świat zapisany, kontynuacja w następnym przebiegu"); }
            return;
        }
        if (ciezki && stan.kroki.Count > 0 && (DateTime.UtcNow - ostatniZapis).TotalMinutes > 5) { Zapisz("przed krokiem ciężkim „" + krok + "”"); return; }
        if (wolne < ZapisPonizejGB && (DateTime.UtcNow - ostatniZapis).TotalMinutes > 15 && stan.kroki.Count > 0) Zapisz("mało pamięci (" + F(wolne) + " GB) przed „" + krok + "”");
    }

    // Zapisy po oprawach nie mogą drugi raz tworzyć miasta, wyposażenia ani świateł.
    public const string PoOprawach = "R1: po oprawach, przed siatkami";
    public const string PoWejsciuNova = "R1: gotowe wejście NOVA";
    public const string PoSiatkach = "R1: gotowe siatki przed zapisem obszarów";

    public static bool OddzielSiatki()
    {
        if (!aktywny || Pomin(PoOprawach)) return false;
        PoKroku(PoOprawach, true);
        return Zatrzymano;
    }

    /// <summary>Po kroku: krok na liście gotowych; zapis co ZapisCoMin minut.</summary>
    public static void PoKroku(string krok, bool koniecEtapu = false)
    {
        if (!aktywny || Zatrzymano) return;
        if (!stan.kroki.Contains(krok)) stan.kroki.Add(krok);
        stan.ostatniKrok = krok;
        // Granica tylko dla NOWEGO kroku. Po wznowieniu Pomin pomija i pracę, i zatrzymanie.
        // Nie kończymy przebiegu sukcesem, jeśli nie powstała migawka na potrzeby CI.
        if (koniecEtapu)
        {
            string powod = "koniec etapu po: " + krok;
            if (Zapisz(powod))
            {
                Powod = powod;
                Zatrzymano = true;
                Debug.Log("BRAXHORN_POSTEP ETAP " + przebieg + " zapisany: " + krok);
            }
            else throw new InvalidOperationException("BRAXHORN_POSTEP brak zapisu na granicy etapu: " + krok);
            return;
        }
        if ((DateTime.UtcNow - ostatniZapis).TotalMinutes >= ZapisCoMin) Zapisz("co " + ZapisCoMin + " min, po „" + krok + "”");
    }

    /// <summary>Zapis świata: stan statyczny (obiekty z pamięci jako pliki), siatki z kodu jako pliki, kopia sceny w nowym
    /// katalogu z&lt;N&gt;, opis obiektów stanu, na końcu postep.json (wskaźnik kompletnego zapisu) i migawka dla CI.
    /// Błąd = poprzedni zapis zostaje ważny.</summary>
    public static bool Zapisz(string dlaczego)
    {
        if (!aktywny) return false;
        var t = DateTime.UtcNow;
        try
        {
            var scene = SceneManager.GetActiveScene();
            int nr = stan.zapis + 1;
            string kat = Katalog + "/z" + nr.ToString("D3", CultureInfo.InvariantCulture);
            if (Directory.Exists(kat)) AssetDatabase.DeleteAsset(kat);   // pozostałość nieudanego zapisu o tym numerze
            Directory.CreateDirectory(kat);
            var migawka = BraxPostepStatyczne.Przygotuj();                 // przed zapisem sceny (obiekty z pamięci → pliki)
            int siatki = UtrwalSiatki(scene, "postep" + nr.ToString("D3", CultureInfo.InvariantCulture) + "_");
            int tekstury = UtrwalTeksturyMaterialow(scene, "postep" + nr.ToString("D3", CultureInfo.InvariantCulture) + "_");
            AssetDatabase.SaveAssets();
            string sciezka = kat + "/BraxhornCity_postep.unity";
            // kopia: scena w edytorze zostaje taka jak była (bez nazwy przy pierwszym przebiegu) — generator działa jak dotąd
            if (!EditorSceneManager.SaveScene(scene, sciezka, true)) throw new Exception("zapis kopii sceny " + sciezka + " nieudany");
            AssetDatabase.ImportAsset(sciezka, ImportAssetOptions.ForceSynchronousImport);
            int pola = BraxPostepStatyczne.Zapisz(migawka, kat + "/statyczne.bin", scene);
            stan.klucz = BraxRejonBuildu.Klucz; stan.rejon = "miasto"; stan.zapis = nr; stan.katalog = kat; stan.scena = sciezka;
            stan.utworzono = DateTime.UtcNow.ToString("u", CultureInfo.InvariantCulture); stan.commit = Commit; stan.przebieg = przebieg; stan.powod = dlaczego;
            stan.ustawienia = BraxRejonBuildu.UstawieniaJson();
            string tmp = PlikStanu + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(stan, true));
            if (File.Exists(PlikStanu)) File.Delete(PlikStanu);
            File.Move(tmp, PlikStanu);
            AssetDatabase.ImportAsset(PlikStanu, ImportAssetOptions.ForceSynchronousImport);
            ostatniZapis = DateTime.UtcNow;
            // starsze zapisy — po zapisaniu nowego wskaźnika; nie ruszamy katalogu otwartej sceny (kontynuacja: scena z poprzedniego zapisu)
            string otwarta = (scene.path ?? "").Replace('\\', '/');
            foreach (var d in Directory.GetDirectories(Katalog))
            {
                string dd = d.Replace('\\', '/');
                if (dd != kat && Path.GetFileName(dd).StartsWith("z", StringComparison.Ordinal) && !otwarta.StartsWith(dd + "/", StringComparison.Ordinal)) AssetDatabase.DeleteAsset(dd);
            }
            long mb = new FileInfo(sciezka).Length / 1048576;
            var tM = DateTime.UtcNow;
            bool mig = Migawka(nr);
            Debug.Log("BRAXHORN_POSTEP ZAPIS " + nr + " (" + dlaczego + "): kroków gotowych " + stan.kroki.Count + ", ostatni „" + stan.ostatniKrok + "”, scena " + mb
                      + " MB, siatki zapisane teraz " + siatki + ", tekstury z pamięci w materiałach-plikach " + tekstury + ", pola statyczne " + pola + ", migawka CI " + (mig ? "gotowa" : "NIE") + " (" + (DateTime.UtcNow - tM).TotalSeconds.ToString("F0", CultureInfo.InvariantCulture)
                      + " s), razem " + (DateTime.UtcNow - t).TotalSeconds.ToString("F0", CultureInfo.InvariantCulture) + " s, " + Pamiec() + ", do terminu " + DoTerminu());
            BraxRejonBuildu.Czas("postep_zapis", t, "zapis=" + nr);
            return mig;
        }
        catch (Exception e)
        {
            Debug.LogWarning("DO POPRAWKI: BRAXHORN_POSTEP zapis nieudany (" + dlaczego + "): " + e + " — poprzedni zapis zostaje ważny");
            return false;
        }
    }

    /// <summary>Siatki zrobione w kodzie (bez pliku) — jako pliki .asset (MeshFilter i MeshCollider). Krok rejonu „utrwalenie
    /// siatek” robi to samo na końcu; tu z własnym przedrostkiem (bez kolizji nazw), wszystko w jednym imporcie.</summary>
    static int UtrwalSiatki(Scene scene, string przedrostek)
    {
        const string kat = BraxRegion.Out + "/Meshes";
        Directory.CreateDirectory(kat);
        var siatki = new List<Mesh>(); var widziane = new HashSet<Mesh>();
        void Dodaj(Mesh m) { if (m && widziane.Add(m) && !EditorUtility.IsPersistent(m) && (m.hideFlags & HideFlags.DontSave) == 0) siatki.Add(m); }
        foreach (var g in scene.GetRootGameObjects())
        {
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) Dodaj(f ? f.sharedMesh : null);
            foreach (var c in g.GetComponentsInChildren<MeshCollider>(true)) Dodaj(c ? c.sharedMesh : null);
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Dodaj(r ? r.sharedMesh : null);
        }
        if (siatki.Count == 0) return 0;
        AssetDatabase.StartAssetEditing();
        try { for (int i = 0; i < siatki.Count; i++) BraxZapisAssetu.Utworz(siatki[i], kat + "/" + przedrostek + i.ToString("D5", CultureInfo.InvariantCulture) + ".asset"); }
        finally { AssetDatabase.StopAssetEditing(); }
        return siatki.Count;
    }

    /// <summary>Materiał zapisany jako plik, a jego tekstura tylko w pamięci: plik materiału nie ma tej tekstury (w tym samym
    /// procesie działa z pamięci, po wczytaniu zapisu — nie). Takie tekstury jako pliki, materiał oznaczony do zapisu.</summary>
    static int UtrwalTeksturyMaterialow(Scene scene, string przedrostek)
    {
        const string kat = "Assets/PlayableGenerated/ClaudeRegion/PostepObiekty";
        var materialy = new HashSet<Material>(); var tekstury = new List<Texture>(); var widziane = new HashSet<Texture>(); var doOznaczenia = new HashSet<Material>();
        foreach (var g in scene.GetRootGameObjects())
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m && materialy.Add(m) && EditorUtility.IsPersistent(m))
                        foreach (int id in m.GetTexturePropertyNameIDs())
                        {
                            var tx = m.GetTexture(id);
                            if (!tx || EditorUtility.IsPersistent(tx) || (tx.hideFlags & HideFlags.DontSave) != 0 || !(tx is Texture2D || tx is Cubemap)) continue;
                            doOznaczenia.Add(m);
                            if (widziane.Add(tx)) tekstury.Add(tx);
                        }
        if (tekstury.Count == 0) return 0;
        Directory.CreateDirectory(kat);
        AssetDatabase.StartAssetEditing();
        try { for (int i = 0; i < tekstury.Count; i++) BraxZapisAssetu.Utworz(tekstury[i], kat + "/" + przedrostek + "tex" + i.ToString("D5", CultureInfo.InvariantCulture) + ".asset"); }
        finally { AssetDatabase.StopAssetEditing(); }
        foreach (var m in doOznaczenia) EditorUtility.SetDirty(m);
        return tekstury.Count;
    }

    // Migawka dla CI: build/postep/z<N> z twardymi dowiązaniami (Assets/PlayableGenerated, .meta zasobów, pliki pisane przez
    // generator poza PlayableGenerated) i kopią ProjectSettings; na końcu znacznik z<N>.gotowe. Wysyłacz w tle (workflow)
    // pakuje i szyfruje ją do ukrytego wydania. Unity zapisuje pliki zasobów przez zamianę (nowy plik), więc dalsze kroki nie
    // zmieniają migawki. Starsze migawki (poza poprzednią, która może być w trakcie wysyłania) — usuwane.
    static bool Migawka(int nr)
    {
        try
        {
            Directory.CreateDirectory(Migawki);
            string projekt = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string skrypt = Path.Combine(Migawki, "migawka.sh");
            File.WriteAllText(skrypt, string.Join("\n", new[]
            {
                "set -eu",
                "P=\"$1\"; S=\"$2\"; N=\"$3\"; Z=\"$4\"",
                "T=\"$S/$N.tmp\"; D=\"$S/$N\"",
                "rm -rf \"$T\" \"$D\" \"$D.gotowe\"; mkdir -p \"$T/Assets\"",
                "cd \"$P\"",
                "L=-l; ln ProjectSettings/ProjectVersion.txt \"$T/.dowiazanie\" 2>/dev/null && rm -f \"$T/.dowiazanie\" || L=",   // inny system plików → zwykła kopia
                "cp -a $L Assets/PlayableGenerated \"$T/Assets/\"",
                "for d in \"$T\"/Assets/PlayableGenerated/Postep/z*; do b=$(basename \"$d\"); case \"$b\" in \"$Z\"|\"$Z.meta\") ;; *) rm -rf \"$d\";; esac; done",
                "cp -a ProjectSettings \"$T/\"",
                "find Assets -name '*.meta' -not -path 'Assets/PlayableGenerated/*' -exec cp $L --parents -t \"$T\" {} +",
                "for f in Assets/Source/Premium/unity-premium-report.json Assets/Source/Premium/source-refinements.json Assets/Source/Claude/Osiedle/sky/niebo_odbicia.jpg; do",
                "  [ -f \"$f\" ] && cp $L --parents -t \"$T\" \"$f\" || true",
                "done",
                "mv \"$T\" \"$D\"",
                "printf '%s\\n' \"$N\" > \"$D.gotowe\"",
                "for m in \"$S\"/z*.gotowe; do [ -e \"$m\" ] || continue; b=$(basename \"$m\" .gotowe); n=${b#z}; if [ $((10#$n)) -lt $((10#${N#z} - 1)) ]; then rm -rf \"$S/$b\" \"$m\"; fi; done",
                "du -sh \"$D\" 2>/dev/null | cut -f1",
            }) + "\n");
            string zn = "z" + nr.ToString("D3", CultureInfo.InvariantCulture);
            var psi = new ProcessStartInfo("/bin/bash", "\"" + skrypt + "\" \"" + projekt + "\" \"" + Migawki + "\" \"" + zn + "\" \"" + zn + "\"")
            { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            using (var p = Process.Start(psi))
            {
                // Opróżniaj oba potoki równolegle, inaczej pełny stderr blokuje nawet sprawdzenie limitu czasu.
                var wyjscie = p.StandardOutput.ReadToEndAsync();
                var bledy = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(20 * 60 * 1000)) { try { p.Kill(); } catch { } Debug.LogWarning("DO POPRAWKI: BRAXHORN_POSTEP migawka " + zn + " — przekroczony czas"); return false; }
                string wyj = wyjscie.GetAwaiter().GetResult(), bl = bledy.GetAwaiter().GetResult();
                if (p.ExitCode != 0) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_POSTEP migawka " + zn + " — kod " + p.ExitCode + ": " + bl.Trim()); return false; }
                Debug.Log("BRAXHORN_POSTEP_MIGAWKA " + zn + " gotowa w build/postep (" + wyj.Trim() + ")");
                return true;
            }
        }
        catch (Exception e) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_POSTEP migawka: " + e.Message); return false; }
    }

    /// <summary>Koniec przebiegu po zatrzymaniu: znacznik dla CI (etap z zapisem postępu, bez APK), normalne wyjście.</summary>
    public static void KoniecPrzebiegu(string rejon, DateTime t0)
    {
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/Android"));
        Directory.CreateDirectory(output);
        string opis = "ETAP z zapisem postępu: rejon " + rejon + ", przebieg " + przebieg + ", gotowych kroków " + (stan?.kroki.Count ?? 0)
                      + ", ostatni „" + (stan?.ostatniKrok ?? "") + "”, zapis " + (stan?.zapis ?? 0) + " — " + Powod + ". Następny przebieg kontynuuje od pierwszego niezrobionego kroku.";
        File.WriteAllText(Path.Combine(output, "etap-postep.txt"), opis + "\n");
        File.WriteAllText(Path.Combine(output, "numer-postepu.txt"), stan.zapis.ToString(CultureInfo.InvariantCulture));
        AssetDatabase.SaveAssets();
        BraxRejonBuildu.Czas("unity_razem", t0, "rejon=" + rejon + " z_pamięci=nie etap=postep");
        Debug.Log("BRAXHORN_ETAP_POSTEP " + opis);
    }

    /// <summary>Po zapisaniu znacznika gotowego świata (BraxRejonBuildu.ZapiszZnacznik): zapisy postępu niepotrzebne. Siatki
    /// i obiekty utrwalone w zapisach zostają (używa ich scena). Migawki CI zostają — wysyłacz sprząta sam.</summary>
    public static void Sprzatnij()
    {
        try
        {
            if (!Directory.Exists(Katalog)) return;
            AssetDatabase.DeleteAsset(Katalog);
            if (Directory.Exists(Katalog)) Directory.Delete(Katalog, true);
            if (File.Exists(Katalog + ".meta")) File.Delete(Katalog + ".meta");
            Debug.Log("BRAXHORN_POSTEP sprzątnięty po zapisie gotowego świata (generowanie w " + przebieg + " przebiegach)");
        }
        catch (Exception e) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_POSTEP sprzątanie: " + e.Message); }
    }

    // ------------------------------------------------------------------ pamięć

    static double Kb(string plik, string klucz)
    {
        try
        {
            foreach (var l in File.ReadLines(plik))
                if (l.StartsWith(klucz + ":", StringComparison.Ordinal))
                    return double.Parse(l.Substring(klucz.Length + 1).Trim().Split(' ')[0], CultureInfo.InvariantCulture);
        }
        catch { }
        return -1;
    }

    static double Bajty(string plik)
    {
        try
        {
            if (!File.Exists(plik)) return -1;
            string s = File.ReadAllText(plik).Trim();
            return s == "max" ? double.PositiveInfinity : double.Parse(s, CultureInfo.InvariantCulture);
        }
        catch { return -1; }
    }

    /// <summary>Wolna pamięć w GB: min(RAM dostępny + swap wolny hosta, zapas do limitu kontenera — cgroup v2 albo v1).</summary>
    public static double WolneGB()
    {
        const double G = 1024.0 * 1024 * 1024;
        double host = double.PositiveInfinity;
        double dost = Kb("/proc/meminfo", "MemAvailable"), swap = Kb("/proc/meminfo", "SwapFree");
        if (dost >= 0) host = (dost + Math.Max(0, swap)) * 1024 / G;
        double cg = double.PositiveInfinity;
        double max2 = Bajty("/sys/fs/cgroup/memory.max"), cur2 = Bajty("/sys/fs/cgroup/memory.current");
        if (max2 > 0 && cur2 >= 0 && !double.IsInfinity(max2))
        {
            double smax = Bajty("/sys/fs/cgroup/memory.swap.max"), scur = Bajty("/sys/fs/cgroup/memory.swap.current");
            double zapasSwap = smax < 0 ? 0 : double.IsInfinity(smax) ? Math.Max(0, swap) * 1024 : Math.Max(0, smax - Math.Max(0, scur));
            cg = (max2 - cur2 + zapasSwap) / G;
        }
        else
        {
            double lim = Bajty("/sys/fs/cgroup/memory/memory.memsw.limit_in_bytes"), uz = Bajty("/sys/fs/cgroup/memory/memory.memsw.usage_in_bytes");
            if (lim > 0 && uz >= 0 && lim < 1e17) cg = (lim - uz) / G;
            else
            {
                double l1 = Bajty("/sys/fs/cgroup/memory/memory.limit_in_bytes"), u1 = Bajty("/sys/fs/cgroup/memory/memory.usage_in_bytes");
                if (l1 > 0 && u1 >= 0 && l1 < 1e17) cg = (l1 - u1) / G + Math.Max(0, swap) * 1024 / G;
            }
        }
        double w = Math.Min(host, cg);
        return double.IsInfinity(w) ? 999 : w;
    }

    public static string Pamiec() => "pamięć wolna " + WolneGB().ToString("F1", CultureInfo.InvariantCulture) + " GB (RAM+swap hosta i limit kontenera), zarządzana "
                                     + (GC.GetTotalMemory(false) / 1048576) + " MB";
}

/// <summary>Odwołania potrzebne po kontynuacji (zapisywane razem ze stanem statycznym przez BraxPostepStatyczne).</summary>
public static class BraxPostepRefs
{
    public static GameObject Silownia, Kolizje;
    public static BraxGymPlayer Gracz;
    public static int GymMeshes, OriginalClips, Colliders, MatteSurfaces;
    public static string[] AnimationNames = new string[0];

    public static void Ustaw(GameObject silownia, GameObject kolizje, BraxGymPlayer gracz, int gymMeshes, int originalClips, int colliders, int matteSurfaces, string[] animationNames)
    {
        Silownia = silownia; Kolizje = kolizje; Gracz = gracz; GymMeshes = gymMeshes; OriginalClips = originalClips; Colliders = colliders; MatteSurfaces = matteSurfaces;
        AnimationNames = animationNames ?? new string[0];
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// OBÓZ — próba samego filmu przyjazdu (dzień 1) w Play Mode, bez APK i bez BuildPlayer (właściciel 19.12.2026:
// „autobus jedzie pusty … torby znikają … trzęsie się obraz”). Produkcyjna scena, produkcyjny reżyser i kamera;
// co OdstepKadru sekund symulacji jeden kadr JPG z kamery gracza w proporcjach telefonu (20:9), plus kadr przy
// każdej zmianie sceny. Bez nagrywania MP4 klatka po klatce, dlatego cały film mieści się w jednym przebiegu CI.
// Wynik: build/CampDayReview/arrival-review.json + kadry arrival-*.jpg. Status pass tylko wtedy, gdy film przeszedł
// od autokaru do toreb w domkach bez przerwania, gracz dostał sterowanie w domku (właściciel 19.12: „film się urywa
// i wtedy muszę sam już iść … na zbiórkę”), a po dojściu gracza do trenera zaczęła się odprawa. Próba sama
// „przenosi” gracza w pobliże trenera po 18 s czekania (w tym czasie musi zabrzmieć gwizdek trenera).
public static class BraxObozArrivalReview
{
    const string Session = "BraxObozArrivalReview";
    // 20 kroków na sekundę symulacji: run 50525238239 przy 30 kl./s potrzebował 139 min na 166 s filmu (limit 150 min).
    const float Krok = 1f / 20f, OdstepKadru = 1.5f, LimitSymulacji = 540f, Proporcje = 2340f / 1080f;
    const int Szerokosc = 1040, Wysokosc = 480;
    static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/CampDayReview"));
    static readonly string[] SceneFilmu = { "Przyjazd", "Wysiadanie", "Powitanie", "DoDomkowZTorbami", "WDomkuPoPrzyjezdzie", "DoZbiorki", "Odprawa" };

    [Serializable] public sealed class Kadr { public int nr; public float czas; public string scena, plik; public Vector3 kamera; public Vector3 cel; }
    [Serializable] public sealed class Zdarzenie { public float czas; public string scena; }
    [Serializable] public sealed class Raport
    {
        public int schema = 1;
        public string status = "incomplete", scope = "arrival", commit, unity, failure, startedUtc, stoppedUtc, ostatniaScena;
        public bool editorCompiled = true, playModeTested, filmStarted, filmFinished, interrupted, apkBuilt, phoneTested, appearanceApproved;
        public bool sterowanieGracza, gwizdek, kierowcaZameldowal, klakson, odprawaPoDojsciu;
        // Właściciel 20.12: „gdzie ten kierowca mruga, bo ja nie widzę”. Dowód z gry: liczba mrugnięć (waga kształtu
        // AK_09 > 50), największe otwarcie szczęki przy mowie i seria zbliżeń twarzy (twarz-*.jpg, każda klatka 6 s).
        public int kierowcaMrugniecia, twarzKadry, filmKlatki; public float kierowcaMaxSzczeka, kierowcaMaxMrug;
        // Film: ile klatek naprawdę wyrenderowano (reszta to kopia poprzedniej, gdy maszyna nie nadąża), największy
        // użyty skok i średni koszt jednej klatki w sekundach.
        public int filmRenderow, filmCoIle = 1; public float filmSekundNaKlatke; public bool filmWylaczony;
        public float simulationSeconds, wallSeconds;
        public int frames;
        public List<Zdarzenie> sceny = new List<Zdarzenie>();
        public List<Kadr> kadry = new List<Kadr>();
        public List<string> logi = new List<string>();
    }

    static Raport raport;
    static BraxObozSceneInfo scena;
    static BraxObozTrener trener;
    static FieldInfo poleSceny;
    static DateTime termin;
    static float start = -1f, nastepnyKadr, koniecPo = -1f, sterowanieOd = -1f;
    static bool graczPrzeniesiony, mrugTrwa;
    static BraxObozKierowca kierowca;
    static Camera twarzKamera;
    static float twarzDo = -1f;
    static int ostatniaKlatka = -1;
    static bool konczy;

    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Arrival review requires an isolated batch Editor");
        string sha = Environment.GetEnvironmentVariable("GITHUB_SHA");
        if (string.IsNullOrEmpty(sha)) sha = Argument("-campSourceSha", "");
        if (sha.Length != 40 || sha.Any(c => !Uri.IsHexDigit(c))) throw new InvalidOperationException("Arrival review requires the exact CI source SHA");
        Directory.CreateDirectory(Output);
        raport = new Raport { commit = sha, unity = Application.unityVersion, startedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) };
        // Świeży obóz: dzień 1 przed porankiem, bez zapisu przyjazdu z wcześniejszych prób.
        foreach (string key in new[] { BraxObozPlan.Klucz, BraxObozPlan.KopiaPlanu, BraxStatystyki.Klucz, BraxObozPlan.KopiaPrzedPrzyjazdem,
                                       BraxObozTrener.PrefiksPrzyjazdu + "1", BraxObozTrener.PrefiksCofniecia + "1" })
            PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        ResetCachedSave(typeof(BraxObozPlan)); ResetCachedSave(typeof(BraxStatystyki));
        SessionState.SetBool(Session, true);
        SessionState.SetString(Session + ".deadline", DateTime.UtcNow.AddMinutes(150).ToString("o"));
        Subscribe(); Save();
        try
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            var bootstrap = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(BraxObozCharacters.Generated);
            EditorSceneManager.SaveScene(bootstrap, BraxObozCharacters.Generated + "/ArrivalReviewBootstrap.unity");
            BraxObozEnvironment.Prepare(); BraxObozActors.Assemble();
            EditorSceneManager.OpenScene(BraxObozActors.ScenePath, OpenSceneMode.Single);
            if (!Object.FindFirstObjectByType<BraxObozSceneInfo>()) throw new InvalidOperationException("Production camp scene is missing");
            // Play Mode dostaje własny budżet od tej chwili, niezależnie od czasu importu postaci.
            SessionState.SetString(Session + ".deadline", DateTime.UtcNow.AddMinutes(265).ToString("o"));
            termin = DateTime.UtcNow.AddMinutes(265);
            // Run 50655080639: import trwał 76 min, a Play Mode miał 265 min od wejścia — GitHub ubił krok wcześniej
            // (limit kroku) i nie powstał raport. Workflow podaje bezwzględny termin liczony od startu kroku.
            if (DateTime.TryParse(Argument("-campDeadline", ""), CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var zKroku) && zKroku < termin)
                termin = zKroku;
            SessionState.SetString(Session + ".deadline", termin.ToString("o"));
            Save(); EditorApplication.EnterPlaymode();
        }
        catch (Exception ex) { Finish("failed", ex.ToString()); }
    }

    static void ResetCachedSave(Type type)
    {
        var cache = type.GetField("d", BindingFlags.NonPublic | BindingFlags.Static);
        if (cache != null) cache.SetValue(null, null);
    }
    static string Argument(string name, string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++) if (args[i] == name) return args[i + 1];
        return fallback;
    }
    [InitializeOnLoadMethod] static void Resume()
    {
        if (!SessionState.GetBool(Session, false)) return;
        string path = Path.Combine(Output, "arrival-review.json");
        if (File.Exists(path)) raport = JsonUtility.FromJson<Raport>(File.ReadAllText(path));
        Subscribe();
    }
    static void Subscribe()
    {
        termin = DateTime.Parse(SessionState.GetString(Session + ".deadline", DateTime.UtcNow.AddMinutes(150).ToString("o")),
            CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= Stan; EditorApplication.playModeStateChanged += Stan;
        Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    }
    static void Log(string message, string stack, LogType type)
    {
        if (raport == null) return;
        bool nasz = message.Contains("OBOZ_") || message.Contains("OBÓZ") || message.Contains("BRAXHORN_OBOZ");
        if (!nasz && type == LogType.Log) return;
        if (raport.logi.Count < 600)
            raport.logi.Add(string.Format(CultureInfo.InvariantCulture, "{0:F2} {1} {2}", start >= 0f ? Time.time - start : -1f, type,
                type == LogType.Exception ? message + "\n" + stack : message));
        if (message.Contains("OBOZ_PRZYJAZD przerwany")) { raport.interrupted = true; raport.failure = message; if (koniecPo < 0f) koniecPo = Time.time + 4f; }
        if (message.Contains("OBOZ_PRZYJAZD koniec filmu: sterowanie")) { raport.sterowanieGracza = true; sterowanieOd = Time.time; }
        if (message.Contains("OBOZ_PRZYJAZD kierowca zameldował")) raport.kierowcaZameldowal = true;
        if (message.Contains("OBOZ_PRZYJAZD klakson")) raport.klakson = true;
        if (message.Contains("OBOZ_PRZYJAZD gwizdek")) raport.gwizdek = true;
        if (message.Contains("OBOZ_PRZYJAZD gracz doszedł")) raport.odprawaPoDojsciu = true;
        if (type == LogType.Exception && string.IsNullOrEmpty(raport.failure)) raport.failure = message + "\n" + stack;
    }
    static void Stan(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Session, false))
        {
            if (!konczy && raport != null && raport.status == "incomplete" && string.IsNullOrEmpty(raport.failure))
                raport.failure = "Play Mode ended before the arrival film completed";
            Zakoncz();
        }
    }
    static string Etap()
    {
        if (!trener) return "";
        if (poleSceny == null) poleSceny = typeof(BraxObozTrener).GetField("scenaDnia", BindingFlags.NonPublic | BindingFlags.Instance);
        return poleSceny != null ? poleSceny.GetValue(trener)?.ToString() ?? "" : "";
    }

    static void Tick()
    {
        if (konczy || raport == null) return;
        try
        {
            if (DateTime.UtcNow > termin) { Finish("incomplete", "Wall-clock budget exceeded at " + raport.ostatniaScena); return; }
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling || ostatniaKlatka == Time.frameCount) return;
            ostatniaKlatka = Time.frameCount; raport.frames++;
            if (!scena)
            {
                scena = Object.FindFirstObjectByType<BraxObozSceneInfo>();
                if (!scena) { if (raport.frames > 600) Finish("failed", "Production camp scene is missing in Play Mode"); return; }
                trener = scena.GetComponentInChildren<BraxObozTrener>(true);
                if (!trener || !scena.player) { Finish("failed", "Trainer director or player missing"); return; }
                Time.captureDeltaTime = Krok; start = Time.time; nastepnyKadr = Time.time;
                raport.playModeTested = true; Save();
            }
            var cam = scena.player ? scena.player.view : null;
            if (cam && Mathf.Abs(cam.aspect - Proporcje) > .001f) cam.aspect = Proporcje;
            raport.simulationSeconds = Time.time - start;
            string etap = Etap();
            bool film = SceneFilmu.Contains(etap) || etap == "SenPoranny" || etap == "Wstawanie" || etap == "Swobodnie";
            if (etap != raport.ostatniaScena)
            {
                raport.sceny.Add(new Zdarzenie { czas = raport.simulationSeconds, scena = etap });
                raport.ostatniaScena = etap;
                if (etap == "Przyjazd") raport.filmStarted = true;
                if (film && cam) Utrwal(cam, etap);
                if (etap == "Odprawa" && raport.filmStarted && !raport.interrupted) { raport.filmFinished = true; if (koniecPo < 0f) koniecPo = Time.time + 8f; }
                // Bez filmu (pobudka) albo sterowanie bez końca filmu: dalsza próba nie ma czego pokazać.
                if (etap == "SenPoranny" && koniecPo < 0f) koniecPo = Time.time + 6f;
                if (etap == "Swobodnie" && !raport.sterowanieGracza && !raport.filmFinished && koniecPo < 0f) koniecPo = Time.time + 6f;
                Save();
            }
            if (cam && film && Time.time >= nastepnyKadr) { nastepnyKadr = Time.time + OdstepKadru; Utrwal(cam, etap); }
            if (cam && film) Klatka(cam);
            Twarz();
            // Gracz w domku: po 18 s (gwizdek co 14 s) próba przenosi go 5 m za plecy trenera — trener ma go „zobaczyć”
            // i zacząć odprawę (dojście ostatnich metrów, szereg, przemówienie).
            if (raport.sterowanieGracza && !graczPrzeniesiony && sterowanieOd >= 0f && Time.time >= sterowanieOd + 18f && trener && scena.player)
            {
                graczPrzeniesiony = true;
                var t = trener.transform; var p = t.position - t.forward * 5f * BraxObozSceneInfo.WorldScale;
                if (Physics.Raycast(p + Vector3.up * 3f * BraxObozSceneInfo.WorldScale, Vector3.down, out var h, 8f * BraxObozSceneInfo.WorldScale, ~(1 << 8), QueryTriggerInteraction.Ignore)) p.y = h.point.y;
                scena.player.TravelTo(p, t.eulerAngles.y);
                raport.logi.Add(string.Format(CultureInfo.InvariantCulture, "{0:F2} Log REVIEW gracz przeniesiony do trenera", Time.time - start));
            }
            if (raport.sterowanieGracza && graczPrzeniesiony && etap == "Swobodnie" && Time.time >= sterowanieOd + 48f && koniecPo < 0f)
            { raport.failure = "Gracz przy trenerze, a odprawa nie ruszyła"; koniecPo = Time.time + 1f; }
            if (koniecPo >= 0f && Time.time >= koniecPo)
            {
                bool ok = raport.filmStarted && raport.filmFinished && !raport.interrupted && raport.sterowanieGracza && raport.odprawaPoDojsciu;
                Finish(ok ? "pass" : "failed", ok ? null : raport.failure ?? ("Film nie doszedł do odprawy; ostatnia scena " + etap));
                return;
            }
            if (raport.simulationSeconds > LimitSymulacji) Finish("incomplete", "Arrival not finished after " + LimitSymulacji + " simulated seconds at " + etap);
        }
        catch (Exception ex) { Finish("failed", ex.ToString()); }
    }

    static void Twarz()
    {
        if (!kierowca) { kierowca = Object.FindFirstObjectByType<BraxObozKierowca>(); if (!kierowca) return; }
        var t = kierowca.twarz; if (!t || !t.sharedMesh) return;
        float mrug = kierowca.mrugL >= 0 ? t.GetBlendShapeWeight(kierowca.mrugL) : 0f;
        float szcz = kierowca.szczeka >= 0 ? t.GetBlendShapeWeight(kierowca.szczeka) : 0f;
        raport.kierowcaMaxMrug = Mathf.Max(raport.kierowcaMaxMrug, mrug);
        raport.kierowcaMaxSzczeka = Mathf.Max(raport.kierowcaMaxSzczeka, szcz);
        if (mrug > 50f && !mrugTrwa) { mrugTrwa = true; raport.kierowcaMrugniecia++; }
        else if (mrug < 20f) mrugTrwa = false;
        if (twarzDo < 0f && kierowca.Mowi) twarzDo = Time.time + 6f;
        if (twarzDo < 0f || Time.time > twarzDo || !kierowca.glowa) return;
        if (!twarzKamera)
        {
            var go = new GameObject("Kamera próby — twarz kierowcy") { hideFlags = HideFlags.HideAndDontSave };
            twarzKamera = go.AddComponent<Camera>(); twarzKamera.enabled = false; twarzKamera.fieldOfView = 28f;
            twarzKamera.nearClipPlane = .05f; twarzKamera.farClipPlane = 400f;
        }
        float K = BraxObozSceneInfo.WorldScale;
        var przod = Vector3.ProjectOnPlane(kierowca.transform.forward, Vector3.up).normalized;
        var twarzPkt = kierowca.glowa.position + Vector3.up * .09f * K + przod * .07f * K;
        var bok = Vector3.Cross(Vector3.up, przod);
        twarzKamera.transform.position = twarzPkt + przod * .85f * K + bok * .25f * K + Vector3.up * .03f * K;
        twarzKamera.transform.rotation = Quaternion.LookRotation(twarzPkt - twarzKamera.transform.position, Vector3.up);
        const int N = 360;
        var rt = new RenderTexture(N, N, 24, RenderTextureFormat.ARGB32); var aktywny = RenderTexture.active; Texture2D px = null;
        try
        {
            twarzKamera.targetTexture = rt; twarzKamera.Render(); RenderTexture.active = rt;
            px = new Texture2D(N, N, TextureFormat.RGB24, false); px.ReadPixels(new Rect(0, 0, N, N), 0, 0); px.Apply();
            raport.twarzKadry++;
            File.WriteAllBytes(Path.Combine(Output, string.Format(CultureInfo.InvariantCulture, "twarz-{0:D3}-{1:000.00}s-mrug{2:00}-szczeka{3:00}.jpg",
                raport.twarzKadry, raport.simulationSeconds, Mathf.Min(99f, mrug), Mathf.Min(99f, szcz))), px.EncodeToJPG(85));
        }
        finally
        {
            twarzKamera.targetTexture = null; RenderTexture.active = aktywny;
            if (px) Object.DestroyImmediate(px);
            rt.Release(); Object.DestroyImmediate(rt);
        }
    }

    // Właściciel 20.12 17:01: „z takimi przecinkami trudno cokolwiek stwierdzić … jakość tragiczna”. Cały film klatka
    // po klatce (20 kl./s czasu gry) do film/f-NNNNN.jpg; workflow skleja je w arrival-film.mp4 w tempie gry.
    // Dźwięku w CI nie ma (brak karty dźwiękowej).
    // Run 50655080639: przy 1560 × 720 z MSAA ×4 programowy renderer GitHuba (bez karty graficznej) liczył jedną klatkę
    // ok. 7 min — po 4 h było 1,6 s filmu. Teraz bez MSAA, 1300 × 600, a czas każdej klatki jest mierzony: gdy całość
    // nie zmieści się przed terminem, renderowana jest co n-ta klatka (pozostałe to kopia poprzedniej, więc film
    // zostaje w tempie gry), a gdy średnia z 40 kroków przekracza 30 s na klatkę — film się wyłącza, próba idzie dalej.
    const int FilmSzer = 1300, FilmWys = 600;
    const float OczekiwanyKoniec = 200f; // run de5f0df: odprawa po dojściu przy 189 s symulacji
    static RenderTexture filmRt; static Texture2D filmPx; static string filmOstatni;
    static int filmCo = 1, filmOknoTikow, filmOknoRenderow; static double filmOknoSekund; static DateTime filmOknoOd;
    static void Klatka(Camera cam)
    {
        if (raport.filmWylaczony) return;
        if (!filmRt)
        {
            filmRt = new RenderTexture(FilmSzer, FilmWys, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            filmPx = new Texture2D(FilmSzer, FilmWys, TextureFormat.RGB24, false);
            Directory.CreateDirectory(Path.Combine(Output, "film"));
            filmOknoOd = DateTime.UtcNow;
        }
        raport.filmKlatki++;
        string plik = Path.Combine(Output, "film", string.Format(CultureInfo.InvariantCulture, "f-{0:D5}.jpg", raport.filmKlatki));
        if (filmOstatni != null && (raport.filmKlatki - 1) % filmCo != 0) File.Copy(filmOstatni, plik, true);
        else
        {
            var zegar = System.Diagnostics.Stopwatch.StartNew();
            var poprzedni = cam.targetTexture; var aktywny = RenderTexture.active;
            try
            {
                cam.targetTexture = filmRt; cam.Render(); RenderTexture.active = filmRt;
                filmPx.ReadPixels(new Rect(0, 0, FilmSzer, FilmWys), 0, 0); filmPx.Apply(false);
                File.WriteAllBytes(plik, filmPx.EncodeToJPG(90));
            }
            finally { cam.targetTexture = poprzedni; RenderTexture.active = aktywny; }
            double s = zegar.Elapsed.TotalSeconds;
            filmOstatni = plik; raport.filmRenderow++; filmOknoRenderow++; filmOknoSekund += s;
            raport.filmSekundNaKlatke += ((float)s - raport.filmSekundNaKlatke) / raport.filmRenderow;
            if (s > 20.0)
                raport.logi.Add(string.Format(CultureInfo.InvariantCulture, "{0:F2} Log REVIEW film: pojedyncza klatka {1:F0} s", raport.simulationSeconds, s));
        }
        if (++filmOknoTikow >= 40) DostosujFilm();
    }

    static void DostosujFilm()
    {
        double sciana = (DateTime.UtcNow - filmOknoOd).TotalSeconds;
        double c = filmOknoSekund / Math.Max(1, filmOknoRenderow);                        // jedna wyrenderowana klatka
        double b = Math.Max(.05, (sciana - filmOknoSekund) / filmOknoTikow);              // reszta jednego kroku gry
        double tikow = Math.Max(15.0, OczekiwanyKoniec - raport.simulationSeconds) / Krok;
        double naFilm = (termin - DateTime.UtcNow).TotalSeconds - 600.0 - tikow * b;      // 10 min zapasu na zakończenie
        // Run 50689014733: klatki po ok. 2,3 s, jedna 62 s (pierwszy kadr nowego ujęcia kompiluje shadery) — pojedynczy
        // skok nie wyłącza filmu; wyłącza go dopiero średnia z okna powyżej 30 s.
        if (c > 30.0)
        {
            raport.filmWylaczony = true;
            raport.logi.Add(string.Format(CultureInfo.InvariantCulture, "{0:F2} Log REVIEW film wyłączony: średnio {1:F0} s na klatkę", raport.simulationSeconds, c));
            Save(); return;
        }
        int co = naFilm <= 0 ? 200 : (int)Math.Ceiling(tikow * c / naFilm);
        co = Mathf.Clamp(co, 1, 200);
        if (co != filmCo)
            raport.logi.Add(string.Format(CultureInfo.InvariantCulture, "{0:F2} Log REVIEW film co {1} klatkę (render {2:F2} s, krok {3:F2} s)",
                raport.simulationSeconds, co, c, b));
        filmCo = co; raport.filmCoIle = Math.Max(raport.filmCoIle, co);
        filmOknoTikow = 0; filmOknoRenderow = 0; filmOknoSekund = 0; filmOknoOd = DateTime.UtcNow;
        Save();
    }

    static void Utrwal(Camera cam, string etap)
    {
        int nr = raport.kadry.Count + 1;
        var kadr = new Kadr { nr = nr, czas = raport.simulationSeconds, scena = etap, kamera = cam.transform.position / BraxObozSceneInfo.WorldScale,
            cel = (cam.transform.position + cam.transform.forward * 10f) / BraxObozSceneInfo.WorldScale };
        kadr.plik = string.Format(CultureInfo.InvariantCulture, "arrival-{0:D3}-{1:000.0}s-{2}.jpg", nr, raport.simulationSeconds, etap);
        var rt = new RenderTexture(Szerokosc, Wysokosc, 24, RenderTextureFormat.ARGB32);
        var poprzedni = cam.targetTexture; var aktywny = RenderTexture.active; Texture2D px = null;
        try
        {
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            px = new Texture2D(Szerokosc, Wysokosc, TextureFormat.RGB24, false);
            px.ReadPixels(new Rect(0, 0, Szerokosc, Wysokosc), 0, 0); px.Apply();
            File.WriteAllBytes(Path.Combine(Output, kadr.plik), px.EncodeToJPG(82));
        }
        finally
        {
            cam.targetTexture = poprzedni; RenderTexture.active = aktywny;
            if (px) Object.DestroyImmediate(px);
            rt.Release(); Object.DestroyImmediate(rt);
        }
        raport.kadry.Add(kadr);
    }

    static void Save()
    {
        if (raport == null) return;
        Directory.CreateDirectory(Output);
        File.WriteAllText(Path.Combine(Output, "arrival-review.json"), JsonUtility.ToJson(raport, true));
    }
    static void Finish(string status, string detail)
    {
        if (konczy) return; konczy = true;
        if (raport != null)
        {
            raport.status = status;
            if (!string.IsNullOrEmpty(detail)) raport.failure = detail;
            raport.stoppedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            raport.wallSeconds = (float)(DateTime.UtcNow - DateTime.Parse(raport.startedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)).TotalSeconds;
            Save();
        }
        SessionState.SetString(Session + ".result", status);
        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode(); else Zakoncz();
    }
    static void Zakoncz()
    {
        if (!SessionState.GetBool(Session, false)) return;
        if (raport != null) Save();
        Time.captureDeltaTime = 0f;
        SessionState.SetBool(Session, false);
        EditorApplication.update -= Tick; EditorApplication.playModeStateChanged -= Stan; Application.logMessageReceived -= Log;
        // Zawsze 0: werdykt ocenia krok workflow z arrival-review.json, a artefakty i pamięć importu zapisują się normalnie.
        EditorApplication.Exit(0);
    }
}

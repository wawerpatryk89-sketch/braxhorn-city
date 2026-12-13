using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// BRAXHORN CITY — region R1 „na gotowo” (Claude, testowy build gałęzi claude/region-20261030).
// Wejście: BraxRegion.Apply(world, root) wywołane na końcu BraxCityRebuild.Apply.
// Zasady właściciela: tylko materiały i modele z Poly Haven (CC0) i z biblioteki w repo,
// żadnych kolorowych klocków, rośliny i drzewa bez odchudzania, nic nie świeci.
// Każdy krok jest osobno zabezpieczony: błąd jednego kroku nie przerywa buildu.
public static class BraxRegion
{
    public const string PH = "Assets/Source/Claude/PolyHaven/";
    public const string Lib = "Assets/Source/Claude/Library/";
    public const string Out = "Assets/PlayableGenerated/ClaudeRegion";

    [Serializable]
    public sealed class Report
    {
        public string status = "NOT_RUN";
        public List<string> steps = new List<string>();
        public List<string> notes = new List<string>();
        public List<string> missingAssets = new List<string>();
        public int offsetMaterials, offsetRenderers;
        public int shrubs, grassClumps, flowers, rocks, trees, streetProps, beachProps;
        public int terraceFlowers, terracePlants;
        public bool pavilion, pavilionDoor, nutrition, nova;
        public Vector3 pavilionAt;
    }

    public static Report Rep = new Report();
    public static bool Enabled => BraxClaudeTowerTerrace.Enabled;
    public static System.Random Rnd = new System.Random(20261030);

    public static void Apply(BraxCityWorld world, Transform root)
    {
        if (!Enabled) return;
        // 10.12 (BraxPostep): przy kontynuacji raport, losowanie i pamięć materiałów wracają z zapisu — bez zerowania
        if (!BraxPostep.Wznowienie)
        {
            Rep = new Report();
            Rnd = new System.Random(20261030);
            cityMaterials.Clear(); converted = 0; keptForeign = 0;
        }
        Directory.CreateDirectory(Out);
        Directory.CreateDirectory(Out + "/Materials");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Physics.SyncTransforms();

        // Najpierw morze: stara łąka i las znad wody (jachty „w trawie”), zanim zieleń szuka trawników.
        Step("morze bez łąki i lasu nad wodą", () => BraxRegionSea.Apply(root));
        // A 2.11: stara wyspa (stożek z łatami, BraxRegionIsland) wyłączona — wyspa od nowa wg Vacation Island (MIT) na siatce
        Step("A: WYSPA wypoczynkowa z ARENĄ BRAXHORN (siatka wg Vacation Island, przystań, plaża, bar)", () => BraxMiastoWyspa.Apply(root));
        // A 2.11: pawilon z ringiem („SZATNIA · SALA WALK”) usunięty z miasta (sala walk = ARENA BRAXHORN na wyspie) → sklep sportowy
        Step("A: BRAXHORN SPORT — sklep sportowy z szatnią graczy", () => BraxMiastoSport.Apply(root));
        // Tyły od nowa (B, 2.11): plac wieżowców, park, nabrzeże, wieżowce A/B z lobby, windą i piętrami użytkowymi (zastępuje BraxRegionBackyard; wiadukt usunięty).
        Step("tyły B: plac wieżowców, park, nabrzeże, wieżowce A i B (lobby, winda, piętra użytkowe)", () => BraxRegionTylyB.Apply(world, root));
        Step("taras wieżowca: kwiaty i rośliny", () => BraxRegionTerrace.Apply(root));
        // BRAXHORN TOWER przy ulicy (B, 2.11 16:00): stare lobby/winda/taras zdjęte, nowe lobby, winda BraxWinda, apartament, taras.
        Step("Tower przy ulicy (B): lobby, drzwi automatyczne, winda, apartament, taras na dachu", () => BraxRegionTylyB.TowerQuay(world, root));
        // Etap „assety” (2.11): statki ze Sketchfaba — drobnicowiec przy nabrzeżu B (poza dźwigiem i mariną), kontenerowiec na redzie.
        Step("assety: port — drobnicowiec przy nabrzeżu B, kontenerowiec na redzie", () => BraxMiastoAssety.Port(root));
        // C2: tor wodny mariny → wyspa (~1 km): boje, kontrola kolizji na trasie i wyjść łodzi, mapa miasta z WYSPĄ (po statkach)
        Step("C2: tor wodny do wyspy, wyjścia łodzi z mariny, mapa miasta", () => BraxMiastoWyspa.TorWodny(root));
        // A 2.11: stare wykończenie Nutrition/NOVA (BraxRegionInteriors) wyłączone — oba lokale od nowa (kroki A po mieszkaniu Braxa)
        Step("interior mapping: pokoje za oknami budynków nieużytkowych", () => BraxRegionInteriorMap.Apply(root));
        Step("elewacje ulicy: prawdziwe okna, gzymsy, obraz w lobby", () => BraxRegionFacades.Apply(root));
        Step("sonda: blok nad NOVA (dane do mieszkania Braxa)", () => BraxClaudeNovaProbe.Apply());
        Step("mieszkanie Braxa nad NOVA (brama i klatka od ulicy, mieszkanie urządzone: przedpokój, łazienka, salon z aneksem, sypialnia)", () => BraxRegionBraxFlat.Apply(world, root));
        Step("A: CLUB NOVA od nowa (fasada, wejście bez progu, sala premium, efekty)", () => BraxMiastoNova.Apply(root));
        Step("A: BRAXHORN NUTRITION od nowa (mural na ścianie, sklep premium)", () => BraxMiastoNutrition.Apply(root));
        Step("A: ulica główna — wyposażenie (drzewa w kratach, ławki, kosze, stojaki, słupki, tablice nazw) i ekrany LED", () => BraxMiastoUlica.Apply(root));
        Step("A: kontrola migotania pierzei i lokali (pary < 2 cm → stara powierzchnia wycięta)", () => BraxMiastoA.KontrolaUlicy(root));
        Step("stare drzewa-atrapy (kule na patykach) → prawdziwe drzewa", () => BraxRegionOldTrees.Apply(root));
        Step("zieleń naturalna i mała architektura", () => BraxRegionVegetation.Apply(root), true);
        // ROZBUDOWA MIASTA (B, 2.11): wiadukt usunięty → skrzyżowanie w poziomie ulic + rondo, aleje w prawo i w lewo, pierzeje.
        // Po zieleni (jej resztki na terenie rozbudowy są wycinane), przed siedziskami, horyzontem i trawnikiem miasta.
        // (Dzielnica zachodnia z WIP — ETAP 2, po dopasowaniu do ronda i alej; do tego czasu krok wyłączony.)
        Step("miasto B: rondo, aleje, ul. Wiaduktowa i Warsztatowa, pierzeje, warsztaty", () => BraxRegionMiastoB.Apply(world, root));
        Step("R1: odbiór latarni, starszych duplikatów i ławek źródłowych przy jezdni", () => BraxRegionMiastoB.OdbiorWyposazeniaUlic(root));
        // 9.11 (właściciel: slamsy na wzgórzu za miastem, duży teren, łagodne przejście, sklepy, sala rywala): po mieście B (drogi wchodzą z parkingu
        // warsztatów i z nowych dzielnic), przed łataniem dziur, ruchem (auta zaparkowane, koła, sprzedawcy) i horyzontem (teren za granicą)
        Step("fawela na wzgórzu za miastem (etap 1): teren, drogi, schody, domy, lokale, plac, sala rywala", () => BraxRegionFawela.Apply(root));
        // 11.11 (właściciel: „rozdziel te fawele od miasta dworcem, torami i lasem”): fawela odsunięta o 115 m; w pasie między nią
        // a miastem: las, dworzec autobusowo-kolejowy, tory pod pociąg MIASTA MISTRZÓW. Po faweli (jej plan i krawędź), przed
        // ruchem i ludźmi (obsada kas), przed horyzontem (teren za granicą przedłuża pas i fawelę).
        Step("dworzec R1: las, dworzec autobusowo-kolejowy, tory, przejazdy", () => BraxMiastoDworzec.Apply(root), true);
        // 23.11 (właściciel 14:46–15:38): osiedle bydgoskie od nowa (osiedle_bdg) — wyłączone do odsunięcia granicy północnej i wzgórz
        if (BraxBydgoszcz.Wlaczone)
        {
            Step("Bydgoszcz: osiedle, market i stadion", () => BraxBydgoszcz.Apply(root), true);
            Step("Bydgoszcz: Stary Rynek i tramwaj", () => BraxBydgoszcz.Rynek(root), true);
        }
        // 9.11 (właściciel: „te niebieskie… ma poznikać”, teren za siłownią → port → wulkanizacja): po WSZYSTKICH krokach, które
        // kładą nawierzchnie — zmierzone dziury w gruncie (pod nimi woda y −1.7) zamknięte płytą, trawniki z obrzeżem.
        // 9.11 (właściciel: „z siłowni w lewo, potem w lewo — za budynkiem woda… cały budynek prześwietl”): siłownia od zewnątrz
        // (elewacje, dach nad stropem) i podwórze za kamienicami — wnętrze sali bez zmian.
        Step("siłownia z zewnątrz: elewacje, dach, podwórze za kamienicami", () => BraxSilowniaZewnatrz.Apply(root));
        Step("grunt: dziury z wodą pod miastem (teren za siłownią, warsztaty, port) i obrzeża trawników", () => BraxRegionDziury.Apply(root));
        // Lampy wnętrz: CityStaticPBR liczy światła punktowe tylko ze slotów „vertex light” (ForceVertex).
        Step("siedziska: sofy, ławki, hokery, leżaki → BraxSeat", () => BraxRegionSeats.Apply(root));
        Step("horyzont: niebo bez lustra, teren za granicą, granica", () => BraxRegionHoryzont.Apply(world, root));
        // PANORAMA (pkt 7, 7b, 15d): pierścień horyzontu z brył 3D — archipelag, nasza wyspa, wzgórza i góry za miastem (po horyzoncie)
        Step("PANORAMA 3D: archipelag, nasza wyspa, wzgórza i góry za miastem", () => BraxPanorama.Apply(root));
        Step("lampy wnętrz w trybie ForceVertex", () => InteriorLights(root));
        // Trawnik miasta (tyły, 2.11): podmiana starej trawy w miejscu, maska ziemi pod drzewami, kępy 3D — po wszystkich trawnikach.
        Step("trawnik miasta (materiał, maska ziemi, kępy, bez trawy na ścianach)", () => BraxRegionTrawa.Zakoncz(root));
        // pkt 26 / 38 (przed ludźmi i autami — nikt nie siedzi na usuniętej ławce): zakaz klocków — audyt grup z gołych prymitywów, pojazdy z klocków usunięte (BRAXHORN_KLOCKI).
        Step("audyt klocków (pojazdy i maszyny z prymitywów — usunięte, reszta na liście)", () => BraxKontrolaKlockow.Wykonaj(root));
        // pkt 2 / 3 / 4 / 31b: napisy nachodzące, przeszkody przed drzwiami, meble w powietrzu, lady bez kolizji (naprawa + logi).
        Step("kontrole detali miasta (napisy, drzwi, meble, lady)", () => BraxKontrolaMiastaDetale.Wykonaj(root));
        // pkt 48 / 48b: stare reklamy usunięte, nośniki z grafikami właściciela (billboardy, citylighty, mural 19).
        Step("nośniki reklamowe (billboardy, citylighty, mural przy siłowni)", () => BraxMiastoBillboardy.Apply(root));
        // Na końcu (jak na budowie, 16:04): ruch aut i ludzie miasta B na gotowych nawierzchniach i wyposażeniu (B, ETAP 2).
        // 16.11 14:56 (właściciel: „Usuwasz wszystkie pojazdy (samochody) z gry i ludzi! Wszystkie te w powietrzu, na drzewach, w lesie
        // też!”): ruch aut i ludzie miasta B WYŁĄCZONE (BraxBezAutILudzi.Wlaczone), a scena zamieciona z każdego auta i człowieka.
        // 15:14: jedyny pojazd — nowy autobus BX 10006 na kursie Alei Centralnej (BraxClaudeOsiedle.TylkoAutobus)
        Step("ruch aut miasta (B): pętle przez rondo, aleje, Wiaduktową i Warsztatową", () =>
        {
            if (!BraxBezAutILudzi.Wlaczone) { BraxClaudeOsiedle.RuchMiastaB(root); return; }
            BraxClaudeOsiedle.TylkoAutobus = true;
            try { BraxClaudeOsiedle.RuchMiastaB(root); } finally { BraxClaudeOsiedle.TylkoAutobus = false; }
            Note("ruch aut miasta B: bez aut (właściciel 16.11 14:56) — tylko autobus BX 10006 na kursie Alei Centralnej");
        });
        Step("ludzie miasta (B): obsada, ławki, przechodnie po chodnikach i zebrach", () => { if (!BraxBezAutILudzi.Wlaczone) BraxClaudeOsiedle.LudzieMiastaB(root); else Note("ludzie miasta B: wyłączeni (właściciel 16.11 14:56 — bez ludzi)"); });
        Step("bez aut i ludzi: zamiatanie całej sceny (auta, sterowniki ruchu, ludzie — poza graczem i zawodnikami areny)", () => BraxBezAutILudzi.Usun(root.gameObject.scene, "krok rejonu"));
        // 16.11 (właściciel 13:32–13:37: „auta w powietrzu… las, slumsy… sklepy: z zewnątrz mur, w środku szkło albo pustka — prześwit…
        // każdy zakamarek, każdy detal”): pomiar CAŁEGO miasta automatem po ustawieniu wszystkiego — auta, rośliny i meble na ziemi,
        // prześwity ścian we wnętrzach z podszyciem od środka (BraxKontrolaZakamarkow, raport Logs/r1-zakamarki.json).
        Step("kontrola zakamarków: auta, rośliny i meble na nawierzchni, prześwity ścian we wnętrzach (podszycie tynkiem)", () => BraxKontrolaZakamarkow.Wykonaj(world, root));
        // 29.11: właściciel chce jeden pojazd do jazdy pod siłownią, bez przywracania ruchu aut ani NPC.
        Step("pojazd gracza pod siłownią (Portowa, poza wejściem)", () =>
        {
            // Południowy chodnik Portowej: z 20.45…23.755; wejście siłowni x 2.5…9.5 zostaje wolne.
            var miejsca = new List<Vector3>();
            foreach (float x in new[] { 11.8f, 0f, -5f, 16.5f, -9f })
                miejsca.Add(new Vector3(x, .15f, 22.9f));
            if (!BraxMiastoMotory.PodSilownia(root, miejsca, Vector3.right))
                Note("DO POPRAWKI: brak wolnego miejsca lub modelu motocykla gracza przy siłowni");
        });
        // 16.11 (zasada OBRAZ — minimum Osiedle): słońce, otoczenie, mgła, kamera, przejście koloru (BraxR1Obraz)
        Step("obraz R1 wg zasady globalnej (słońce 1.24, otoczenie, mgła, bliska płaszczyzna 0.25, kolor 1.15/1.06)", () => BraxR1Obraz.Zastosuj(root));
        // 8.12 (właściciel 21:01–21:03: mechanika rysowania jak Miasto Mistrzów): drobiazgi na warstwach 20/21 + sterownik lamp i luster
        Step("wydajność R1 jak Mistrzowie: drobiazgi na warstwach 20/21, lampy w zasięgu, jedno żywe lustro", () => BraxR1WarstwyDrobne.Zastosuj(root));
        // Na końcu: przesunięcie głębi dla wszystkiego, co dobudowane (anty-migotanie).
        Step("anty-migotanie (offset głębi, trilinear)", () => BraxRegionFlicker.Apply(root));

        // Siatki zrobione po BraxCityArchitecture.Finish nie mają plików: zapisujemy je, żeby build był deterministyczny.
        Step("utrwalenie siatek", () => PersistMeshes(root));
        // Budżet: nic wyłączonego nie jedzie do paczki (397 siatek aut, zastąpione elewacje, atrapy), kompresja siatek.
        Step("odchudzenie danych: wyłączone renderery i kompresja siatek", () => Slim(root), true);
        // 10.12 (BraxPostep): po krokach rejonu reszta buildu (morze, obróbka miasta, zapis scen, obszary) potrzebuje ~1 h —
        // gdy do terminu kroku CI zostaje mniej, zapis tutaj i koniec przebiegu (następny zaczyna od razu od obróbki)
        BraxPostep.PrzedKrokiem("(po krokach rejonu: morze, obróbka miasta, zapis scen i obszarów)", BraxPostep.OgonMin);
        if (BraxPostep.Zatrzymano) return;
        Note("materiały modeli → CityStaticPBR: " + converted + ", bez konwersji: " + keptForeign + "; liście matowe (bez odbicia nieba): " + liscieMatowe + ", korony lasu z odcieniem zieleni: " + koronyLasu);
        Rep.status = "BUILT";
        File.WriteAllText(Out + "/region.json", JsonUtility.ToJson(Rep, true));
        Debug.Log("BRAXHORN_CLAUDE_REGION " + JsonUtility.ToJson(Rep));
    }

    // Wszystkie światła punktowe/stożkowe pod korzeniem renowacji (hol wieżowca, metro, NOVA, pawilon, sklep)
    // na ForceVertex: wtedy trafiają do unity_4LightPos* i CityStaticPBR liczy je per piksel.
    static void InteriorLights(Transform root)
    {
        int n = 0;
        foreach (var l in root.GetComponentsInChildren<Light>(true))
        {
            if (l.type != LightType.Point && l.type != LightType.Spot) continue;
            l.renderMode = LightRenderMode.ForceVertex;
            l.shadows = LightShadows.None;
            // Tłumienie Unity (1/(1+25·d²/r²)) jest ostre: przy 3 m od lampy o zasięgu 8 m zostaje 22 %.
            // Wartości dobierane wcześniej „na oko” pod ForcePixel podbijamy, żeby wnętrza były jasne.
            l.intensity *= 1.7f;
            l.range = Mathf.Max(l.range, 8f);
            n++;
        }
        Note("lampy wnętrz (ForceVertex): " + n);
    }

    // Wyłączony renderer nadal pakuje siatkę i tekstury do buildu. Usuwamy komponent (i MeshFilter, jeśli nie ma
    // na obiekcie włączonej kolizji z tą siatką). Kompresja siatek (Low) zmniejsza plik, nie pamięć ani jakość.
    static void Slim(Transform root)
    {
        int removed = 0, compressed = 0; var seen = new HashSet<Mesh>();
        foreach (var scope in new[] { root, BraxClaudeGround.SourceCity })
        {
            if (!scope) continue;
            foreach (var r in scope.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.enabled) continue;
                // światła stop, migacze i dym aut (BraxAuto) są wyłączone do czasu jazdy — zostają (B, ruch aut miasta)
                bool auto = false; for (var t = r.transform; t && !auto; t = t.parent) auto = t.GetComponent<BraxAuto>();
                if (auto) continue;
                var mf = r.GetComponent<MeshFilter>();
                bool colliderUsesMesh = false;
                if (mf && mf.sharedMesh) foreach (var mc in r.GetComponents<MeshCollider>()) if (mc.enabled && mc.sharedMesh == mf.sharedMesh) colliderUsesMesh = true;
                UnityEngine.Object.DestroyImmediate(r);
                if (mf && !colliderUsesMesh) UnityEngine.Object.DestroyImmediate(mf);
                removed++;
            }
        }
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = mf.sharedMesh; if (!m || seen.Contains(m)) continue; seen.Add(m);
            string path = AssetDatabase.GetAssetPath(m);
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/PlayableGenerated/")) continue;
            if (MeshUtility.GetMeshCompression(m) != ModelImporterMeshCompression.Off) continue;
            MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Low); EditorUtility.SetDirty(m); compressed++;
        }
        Note("odchudzenie: usunięte wyłączone renderery " + removed + ", skompresowane siatki " + compressed);
    }

    static void PersistMeshes(Transform root)
    {
        Directory.CreateDirectory(Out + "/Meshes");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        int saved = 0, serial = 0;
        var seen = new HashSet<Mesh>();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter ? filter.sharedMesh : null;
                if (!mesh || seen.Contains(mesh) || AssetDatabase.Contains(mesh)) continue;
                seen.Add(mesh);
                BraxZapisAssetu.Utworz(mesh, Out + "/Meshes/region_" + (serial++).ToString("D5") + ".asset");
                saved++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        Note("utrwalone siatki: " + saved);
    }

    static void Step(string name, Action action, bool koniecEtapu = false)
    {
        // 10.12 (właściciel: „przed każdym padnięciem ma robić zapis… żeby kontynuować”): krok zrobiony w poprzednim przebiegu
        // pomijany; przed krokiem strażnik pamięci i terminu (może zapisać świat i zakończyć przebieg); po kroku zapis co 40 min
        if (BraxPostep.Pomin(name)) return;
        BraxPostep.PrzedKrokiem(name);
        if (BraxPostep.Zatrzymano) return;
        var t0 = DateTime.UtcNow;
        try { action(); Rep.steps.Add(name + ": OK"); }
        catch (Exception e)
        {
            Rep.steps.Add(name + ": BŁĄD " + e.Message);
            Debug.LogError("BRAXHORN_CLAUDE_REGION " + name + ": " + e);
        }
        Debug.Log("BRAXHORN_KROK s=" + Math.Round((DateTime.UtcNow - t0).TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture) + " „" + name + "” " + BraxPostep.Pamiec());
        BraxPostep.PoKroku(name, koniecEtapu);
    }

    public static void Note(string text) { Rep.notes.Add(text); Debug.Log("BRAXHORN_CLAUDE_REGION " + text); }

    // ---------------- tekstury Poly Haven ----------------

    static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    static Texture2D Tex(string path) => TeksturaRaz(path);

    // MIASTO R1 10.11 (build 42810573029 zabity po 4 h 50 min): ImportAsset przy KAŻDYM materiale importował ponownie tę samą,
    // niezmienioną teksturę — Poly Haven 1838 razy (84 min), np. teak_veneer 163 ×. Tekstura już zaimportowana (start edytora
    // albo pierwsze użycie) jest brana z bazy; ImportAsset tylko, gdy baza jej jeszcze nie zna (plik dopisany w trakcie).
    static readonly HashSet<string> sprawdzoneTekstury = new HashSet<string>();
    public static Texture2D TeksturaRaz(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t) return t;
        if (!sprawdzoneTekstury.Add(path)) return null;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Czy dany zestaw tekstur Poly Haven jest dostępny (pobrany w buildzie).</summary>
    public static bool HasTexture(string slug)
    {
        return File.Exists(PH + "textures/" + slug + "/diffuse.jpg") ||
               File.Exists("Assets/Source/CityRebuild/textures/" + slug + "/2k/" + slug + "_diff_2k.jpg");
    }

    internal static bool PelnyZestaw(string slug)
    {
        string ph = PH + "textures/" + slug + "/";
        if (File.Exists(ph + "diffuse.jpg") && File.Exists(ph + "normal.jpg") && File.Exists(ph + "arm.jpg")) return true;
        string cr = "Assets/Source/CityRebuild/textures/" + slug + "/2k/" + slug;
        return File.Exists(cr + "_diff_2k.jpg") && File.Exists(cr + "_nor_gl_2k.png") && File.Exists(cr + "_arm_2k.jpg");
    }

    // Szukaj pełnego zestawu także w drugim katalogu i w kolejnych skanach.
    // Kolor bez map zachowaj dopiero po sprawdzeniu wszystkich źródeł.
    public static Material Pbr(string name, float metres, Color? tint, params string[] slugs)
    {
        string wybrany = null;
        Texture2D d = null, n = null, a = null;
        int najlepszy = 0;
        void Kandydat(string id, string kolor, string normalna, string arm)
        {
            if (najlepszy == 3 || !File.Exists(kolor)) return;
            var diffuse = Tex(kolor);
            if (!diffuse) return;
            var normal = Tex(normalna);
            var maska = Tex(arm);
            int ile = 1 + (normal ? 1 : 0) + (maska ? 1 : 0);
            if (ile <= najlepszy) return;
            d = diffuse; n = normal; a = maska; wybrany = id; najlepszy = ile;
        }
        foreach (var slug in slugs)
        {
            string ph = PH + "textures/" + slug + "/";
            string cr = "Assets/Source/CityRebuild/textures/" + slug + "/2k/" + slug;
            Kandydat(slug, ph + "diffuse.jpg", ph + "normal.jpg", ph + "arm.jpg");
            Kandydat(slug, cr + "_diff_2k.jpg", cr + "_nor_gl_2k.png", cr + "_arm_2k.jpg");
            if (najlepszy == 3) break;
            if (!HasTexture(slug) && !Rep.missingAssets.Contains("tex:" + slug)) Rep.missingAssets.Add("tex:" + slug);
        }
        if (!d) throw new FileNotFoundException("Poly Haven: brak tekstur " + string.Join("/", slugs));
        string tintTag = tint.HasValue ? " " + (tint.Value.a < 1f ? ColorUtility.ToHtmlStringRGBA(tint.Value) : ColorUtility.ToHtmlStringRGB(tint.Value)) : "";
        string key = name + "|" + wybrany + "|" + metres.ToString("R") + "|" + tintTag + "|" +
            d.GetInstanceID() + "|" + (n ? n.GetInstanceID() : 0) + "|" + (a ? a.GetInstanceID() : 0);
        if (materials.TryGetValue(key, out var m) && m) return m;
        m = BraxCityMaterials.Textured(name + " [" + wybrany + tintTag + "]", d, n, a, 1f / Mathf.Max(.05f, metres));
        if (tint.HasValue) { m.SetColor("_Color", tint.Value); EditorUtility.SetDirty(m); }
        if (najlepszy < 3) Debug.LogWarning("BRAXHORN_R1_PBR " + name + " / " + wybrany + " mapy=" + najlepszy + "/3");
        materials[key] = m;
        return m;
    }

    /// <summary>Drobne okucia (stal, szkło): materiał bez tekstury, tylko dla małych elementów.</summary>
    public static Material Fitting(string name, Color color, float roughness, float metallic)
    {
        return BraxCityMaterials.Surface(name, color, roughness, metallic);
    }

    public static readonly Color Steel = new Color(.62f, .63f, .64f);
    public static readonly Color Champagne = new Color(.66f, .58f, .46f);
    public static readonly Color Glass = new Color(.70f, .80f, .82f, .24f);

    // ---------------- modele Poly Haven i biblioteki ----------------

    static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();

    /// <summary>Pierwszy istniejący model z listy id (Poly Haven .glb/.gltf lub biblioteka .glb). null = brak.</summary>
    // Drzewa Poly Haven to skany po 2–17 mln trójkątów (pine_tree_01 = 1,2 GB w paczce, raport 0a75e9f).
    // Na telefon: jedno drzewo do gry „drzewo_verdant” (pień + liście w 3 gęstościach, 49k/28k/13k, LOD) — wspólne z osiedlem Opusa.
    static readonly HashSet<string> HeavyTrees = new HashSet<string> { "pine_tree_01", "fir_tree_01", "island_tree_01", "island_tree_02", "island_tree_03", "jacaranda_tree", "tree_small_02" };   // tree_small_02: 118 MB w APK (raport d260250) — telefon zamykał grę na starcie
    public static GameObject Model(params string[] ids)
    {
        foreach (var rawId in ids)
        {
            string id = HeavyTrees.Contains(rawId) ? "drzewo_verdant" : rawId;
            GameObject cached;
            if (models.TryGetValue(id, out cached) && cached) return cached;
            foreach (var p in new[] { PH + "models/" + id + "/" + id + ".glb", PH + "models/" + id + "/" + id + ".gltf", Lib + id + ".glb" })
            {
                if (!File.Exists(p)) continue;
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p) ?? AssetDatabase.LoadAllAssetsAtPath(p).OfType<GameObject>().FirstOrDefault();
                if (go) { models[id] = go; return go; }
            }
            if (!Rep.missingAssets.Contains("model:" + id)) Rep.missingAssets.Add("model:" + id);
        }
        return null;
    }

    /// <summary>drzewo_verdant: węzły pien, liscie_0/1/2 → LODGroup 25 % / 10 % / 3 % (jak na osiedlu).</summary>
    public static void TreeLods(GameObject o)
    {
        Transform pien = null, l0 = null, l1 = null, l2 = null;
        foreach (var t in o.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "pien") pien = t; else if (t.name == "liscie_0") l0 = t; else if (t.name == "liscie_1") l1 = t; else if (t.name == "liscie_2") l2 = t;
        }
        if (!pien || !l0 || o.GetComponent<LODGroup>()) return;
        Renderer[] R(params Transform[] ts) => ts.Where(t => t).SelectMany(t => t.GetComponentsInChildren<Renderer>(true)).ToArray();
        var lod = o.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(.25f, R(pien, l0)), new LOD(.10f, R(pien, l1 ? l1 : l0)), new LOD(.03f, R(pien, l2 ? l2 : (l1 ? l1 : l0))) });
        lod.RecalculateBounds();
        foreach (var r in R(l0, l1, l2)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
    }

    // Materiały z importu glTFast (Poly Haven, biblioteka) → CityStaticPBR: to samo słońce, ambient i lampy,
    // maska alfa (liście, kwiaty) i dwustronność co reszta miasta. Build 62be06c: kwiaty i trawy z shaderem
    // glTFast były czarnymi plamami. Tekstury zostają te same (bez kopii i ponownej kompresji jak w
    // BraxCityMaterials.Imported — przy ~200 teksturach to godziny buildu). Nieznany materiał zostaje bez zmian.
    static readonly Dictionary<Material, Material> cityMaterials = new Dictionary<Material, Material>();
    static int converted, keptForeign;
    public static Material CityMaterial(Material m)
    {
        if (!m) return m;
        Material c;
        if (cityMaterials.TryGetValue(m, out c)) return c;
        try { c = ConvertGltf(m); converted++; }
        catch (Exception e)
        {
            c = m; keptForeign++;
            if (keptForeign <= 8) Note("materiał bez konwersji: " + m.name + " (" + (m.shader ? m.shader.name : "?") + "): " + e.Message);
        }
        cityMaterials[m] = c;
        return c;
    }

    public static int szybyPojazdow;   // ciemne szyby modeli zamienione na szkło z odbiciem (log w BRAXHORN_SZYBY / notatce)
    static Material ConvertGltf(Material src)
    {
        if (BraxCityMaterials.IsCityMaterial(src)) return src;
        if (!src.HasProperty("baseColorFactor") || !src.HasProperty("roughnessFactor") || !src.HasProperty("metallicFactor"))
        {
            // 31.10: drzewa za plażą były czarne — materiał nie był z glTFast (URP/Standard z paczki drzewo_verdant).
            // Konwersja z tego, co jest: kolor + mapa bazowa + normalna, reszta domyślna; liście jako cutout.
            string baseMap = src.HasProperty("_BaseMap") ? "_BaseMap" : src.HasProperty("_MainTex") ? "_MainTex" : null;
            bool r1 = BraxRejonBuildu.Rejon == "miasto";
            // Niektóre importery deklarują _BaseMap, ale obraz nadal wiążą
            // z _MainTex. Sama obecność właściwości nie potwierdza obrazu.
            if (r1 && baseMap == "_BaseMap" && !src.GetTexture("_BaseMap") &&
                src.HasProperty("_MainTex") && src.GetTexture("_MainTex")) baseMap = "_MainTex";
            string baseCol = src.HasProperty("_BaseColor") ? "_BaseColor" : src.HasProperty("_Color") ? "_Color" : null;
            if (baseMap == null && baseCol == null) throw new InvalidOperationException("nie jest materiałem glTFast ani Standard/URP");
            var sh2 = Shader.Find(BraxCityMaterials.ShaderName);
            if (!sh2) throw new InvalidOperationException("brak shadera " + BraxCityMaterials.ShaderName);
            var c2 = new Material(sh2) { name = src.name + " (miasto)" };
            c2.enableInstancing = true;   // audyt 31.10: te same krzaki/skały/drzewa w jednym wywołaniu rysowania
            c2.SetColor("_Color", baseCol != null ? src.GetColor(baseCol) : Color.white);
            c2.SetFloat("_Roughness", src.HasProperty("_Smoothness") ? 1f - src.GetFloat("_Smoothness") : src.HasProperty("_Glossiness") ? 1f - src.GetFloat("_Glossiness") : .85f);
            c2.SetFloat("_Metallic", src.HasProperty("_Metallic") ? src.GetFloat("_Metallic") : 0f);
            if (baseMap != null) CopyMap(src, c2, baseMap, "_MainTex");
            CopyMap(src, c2, "_BumpMap", "_BumpMap");
            c2.SetFloat("_NormalEncoding", 1); c2.SetFloat("_UseARMForAO", 0);
            if (r1 && c2.GetTexture("_BumpMap"))
            {
                var normalna = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(c2.GetTexture("_BumpMap"))) as TextureImporter;
                if (normalna) c2.SetFloat("_NormalEncoding", normalna.textureType == TextureImporterType.NormalMap ? 1f : 0f);
                c2.SetFloat("_BumpScale", BraxCityMaterials.Value(src, "_BumpScale", 1f));
                // Standard i URP Lit mają wspólne UV koloru i reliefu. CityStaticPBR
                // transformuje je osobno, więc skala z samej _BumpMap nie wystarcza.
                if (baseMap != null && src.shader && (src.shader.name == "Standard" ||
                    src.shader.name == "Standard (Specular setup)" || src.shader.name == "Universal Render Pipeline/Lit"))
                {
                    c2.SetTextureScale("_BumpMap", src.GetTextureScale(baseMap));
                    c2.SetTextureOffset("_BumpMap", src.GetTextureOffset(baseMap));
                }
            }
            bool cutout = src.IsKeywordEnabled("_ALPHATEST_ON") || src.renderQueue >= 2450 && src.renderQueue < 3000 || src.HasProperty("_Cutoff") && src.GetFloat("_Cutoff") > 0f && src.HasProperty("_AlphaClip") && src.GetFloat("_AlphaClip") > 0f;
            float cull2 = src.HasProperty("_Cull") ? src.GetFloat("_Cull") : 2f;
            c2.SetFloat("_Cull", cutout ? 0f : cull2); c2.doubleSidedGI = cutout;
            c2.SetFloat("_AlphaClip", cutout ? 1 : 0); c2.SetFloat("_Cutoff", cutout ? (src.HasProperty("_Cutoff") ? Mathf.Clamp01(src.GetFloat("_Cutoff")) : .5f) : 0);
            c2.SetFloat("_Transparent", 0); c2.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One); c2.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero); c2.SetFloat("_ZWrite", 1);
            c2.renderQueue = cutout ? 2450 : 2000; c2.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
            if (cutout) LiscieMatowe(src, c2);
            BraxZapisAssetu.Utworz(c2, NowaSciezkaMaterialu(src));
            return c2;
        }
        var sh = Shader.Find(BraxCityMaterials.ShaderName);
        if (!sh) throw new InvalidOperationException("brak shadera " + BraxCityMaterials.ShaderName);
        var c = new Material(sh) { name = src.name + " (miasto)" };
        c.enableInstancing = true;
        c.SetColor("_Color", src.GetColor("baseColorFactor"));
        c.SetFloat("_Roughness", src.GetFloat("roughnessFactor"));
        c.SetFloat("_Metallic", src.GetFloat("metallicFactor"));
        CopyMap(src, c, "baseColorTexture", "_MainTex");
        CopyMap(src, c, "normalTexture", "_BumpMap");
        CopyMap(src, c, "metallicRoughnessTexture", "_ARM");
        CopyMap(src, c, "occlusionTexture", "_OcclusionMap");
        CopyMap(src, c, "emissiveTexture", "_EmissionMap");
        c.SetFloat("_BumpScale", BraxCityMaterials.Value(src, "normalTexture_scale", 1));
        c.SetFloat("_OcclusionStrength", BraxCityMaterials.Value(src, "occlusionTexture_strength", 1));
        var bump = c.GetTexture("_BumpMap");
        var bumpImporter = bump ? AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(bump)) as TextureImporter : null;
        c.SetFloat("_NormalEncoding", bumpImporter && bumpImporter.textureType == TextureImporterType.NormalMap ? 1 : 0);
        c.SetFloat("_UseARMForAO", 0);
        if (src.HasProperty("emissiveFactor")) c.SetColor("_EmissionColor", src.GetColor("emissiveFactor"));
        float cull = src.HasProperty("_CullMode") ? src.GetFloat("_CullMode") : BraxCityMaterials.Value(src, "_Cull", 2);
        c.SetFloat("_Cull", cull);
        c.doubleSidedGI = cull == 0;
        int mode = BraxCityMaterials.AlphaMode(src);
        float cutoff = BraxCityMaterials.Value(src, "alphaCutoff", .5f);
        c.SetFloat("_AlphaClip", mode == 1 ? 1 : 0);
        c.SetFloat("_Cutoff", mode == 1 ? Mathf.Clamp01(cutoff) : 0);
        c.SetFloat("_Transparent", mode == 2 ? 1 : 0);
        c.SetFloat("_SrcBlend", (float)(mode == 2 ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.One));
        c.SetFloat("_DstBlend", (float)(mode == 2 ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.Zero));
        c.SetFloat("_ZWrite", mode == 2 ? 0 : 1);
        c.renderQueue = mode == 2 ? 3000 : mode == 1 ? 2450 : 2000;
        c.SetOverrideTag("RenderType", mode == 2 ? "Transparent" : mode == 1 ? "TransparentCutout" : "Opaque");
        // właściciel 3.11 (nagrania): autobus i pojazdy z czarnymi bokami — przyciemniane szyby modeli (czarny kolor, alfa .7–.8)
        // przed ciemnym wnętrzem = czarna plama. Ciemna półprzezroczysta bez tekstury = szyba: przyciemnienie + odbicie nieba
        // (jak BraxSzyby.Przezroczyste), przemnożona alfa.
        if (mode == 2 && !c.GetTexture("_MainTex"))
        {
            var bc = src.GetColor("baseColorFactor");
            if (bc.grayscale < .1f)
            {
                c.SetColor("_Color", new Color(.035f, .05f, .055f, Mathf.Clamp(bc.a, .3f, .55f)));
                c.SetFloat("_Roughness", .06f); c.SetFloat("_Metallic", 0f);
                if (c.HasProperty("_ReflectionStrength")) c.SetFloat("_ReflectionStrength", 1f);
                c.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                szybyPojazdow++;
            }
        }
        if (mode == 1) LiscieMatowe(src, c);
        BraxZapisAssetu.Utworz(c, NowaSciezkaMaterialu(src));
        return c;
    }

    // 18.11 14:56 (właściciel: „Ten twój las koło kolei… nie jest zielony, tylko matowy, jakiś szary”). Liście i igły (maska alfa)
    // dostawały w CityStaticPBR odbicie nieba 0.4 × Fresnel — karty koron widziane pod ostrym kątem (większość kart w koronie)
    // świeciły szaroniebieskim połyskiem nieba, który zalewał ciemną zieleń (podgląd z tym samym oświetleniem: las szary → zielony).
    // Liść rozprasza światło matowo: bez odbicia nieba, szorstkość 1. Korony lasu R1 (las_*_korona z drzewa_las.py — atlas skalowany
    // do średniej sRGB 60/82/42, z cieniowaniem już w obrazie, w grze wychodził za ciemny): odcień liniowo × (1.22, 1.34, 1.0)
    // — zieleń w słońcu, pnie i ściółka bez zmian. Liczniki w notatce BRAXHORN (liście matowe / korony lasu).
    static readonly System.Text.RegularExpressions.Regex Lisc = new System.Text.RegularExpressions.Regex(
        "korona|lisc|liść|liscie|liście|leaf|leaves|foliage|needle|twig|fern|paproc|shrub|bush|krzew|grass|trawa|ivy|palm|frond|igl",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public static int liscieMatowe, koronyLasu;
    public static readonly Vector3 OdcienKoronyLasu = new Vector3(1.22f, 1.34f, 1.0f);
    static void LiscieMatowe(Material src, Material c)
    {
        if (!Lisc.IsMatch(src.name)) return;
        if (c.HasProperty("_ReflectionStrength")) c.SetFloat("_ReflectionStrength", 0f);
        c.SetFloat("_Roughness", 1f);
        liscieMatowe++;
        if (src.name.StartsWith("las_") && src.name.Contains("_korona"))
        {
            var bc = c.GetColor("_Color").linear;
            c.SetColor("_Color", new Color(bc.r * OdcienKoronyLasu.x, bc.g * OdcienKoronyLasu.y, bc.b * OdcienKoronyLasu.z, bc.a).gamma);
            koronyLasu++;
        }
    }

    // RÓŻOWE JACHTY (właściciel 2.11, 22:20): plik materiału nazywany był model-<liczba w słowniku>. Apply czyści słownik
    // (cityMaterials.Clear) i liczy od 0 — materiały zrobione WCZEŚNIEJ (nabrzeże: jachty, motorówki, skutery; plaża portu)
    // były nadpisywane materiałami regionu z innymi teksturami (np. mapa ORM jako kolor = róż). Teraz: licznik globalny
    // (nigdy nie zerowany) + nazwa źródła + kontrola istnienia pliku — żaden zapis nie nadpisuje innego materiału.
    static int nPlikMat;
    static string NowaSciezkaMaterialu(Material src)
    {
        Directory.CreateDirectory(Out + "/Materials");
        var sb = new System.Text.StringBuilder();
        foreach (char ch in src ? src.name : "?") sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        string nazwa = sb.Length > 32 ? sb.ToString(0, 32) : sb.ToString(), path;
        do path = Out + "/Materials/model-" + (nPlikMat++) + "-" + nazwa + ".mat"; while (File.Exists(path));
        return path;
    }

    static void CopyMap(Material src, Material dst, string from, string to)
    {
        if (!src.HasProperty(from)) return;
        var t = src.GetTexture(from);
        if (!t) return;
        dst.SetTexture(to, t);
        dst.SetTextureScale(to, src.GetTextureScale(from));
        dst.SetTextureOffset(to, src.GetTextureOffset(from));
        if (src.HasProperty(from + "_Rotation") && dst.HasProperty(to + "_Rotation")) dst.SetVector(to + "_Rotation", src.GetVector(from + "_Rotation"));
        if (src.HasProperty(from + "_texCoord") && dst.HasProperty(to + "_texCoord")) dst.SetFloat(to + "_texCoord", Mathf.Clamp01(src.GetFloat(from + "_texCoord")));
    }

    public static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds);
        return b;
    }

    /// <summary>
    /// Stawia kopię modelu tak, że środek podstawy stoi w punkcie floor (y = poziom podłoża).
    /// scale: mnożnik; maxHeight > 0 ogranicza wysokość (skaluje w dół); solid: kolizja (box).
    /// </summary>
    // 3.11 (właściciel: „W skali świata ma być wszystko… nie tylko piłka”): modele w prawdziwych metrach stawiane × K (świat
    // pod Braxa 2.33 m) — także limit wysokości. Wyjątek: wołający, który już liczy w × K (skala = K albo skalaK: false).
    public static int PutSkalaK, PutBezK;
    public static GameObject Put(Transform parent, GameObject source, string label, Vector3 floor, float yaw,
                                 float scale = 1f, bool solid = true, float maxHeight = 0f, float sink = 0f, bool skalaK = true)
    {
        if (!source) return null;
        float kk = BraxClaudeOsiedle.K;
        if (skalaK && Mathf.Abs(scale - kk) > .002f) { scale *= kk; if (maxHeight > 0f) maxHeight *= kk; PutSkalaK++; } else PutBezK++;
        var o = (GameObject)UnityEngine.Object.Instantiate(source, parent, false);
        o.name = label;
        o.transform.position = Vector3.zero;
        o.transform.rotation = Quaternion.Euler(0, yaw, 0) * o.transform.rotation;   // obrót z importu zostaje (Sketchfab Z-up)
        if (Mathf.Abs(scale - 1f) > .0001f) o.transform.localScale *= scale;
        var b = Bounds(o);
        if (maxHeight > 0f && b.size.y > maxHeight) { o.transform.localScale *= maxHeight / b.size.y; b = Bounds(o); }
        o.transform.position = floor - new Vector3(b.center.x, b.min.y + sink, b.center.z);
        foreach (var r in o.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            r.sharedMaterials = r.sharedMaterials.Select(CityMaterial).ToArray();
        }
        TreeLods(o);
        if (solid)
        {
            b = Bounds(o);
            var c = new GameObject(label + " kolizja").AddComponent<BoxCollider>();
            c.transform.SetParent(parent, false);
            c.transform.position = b.center;
            c.size = b.size;
        }
        return o;
    }

    public static GameObject Box(string name, Transform parent, Vector3 at, Vector3 size, Material m, bool solid = false, float metres = 1f)
    {
        return BraxCityArchitecture.Box(name, parent, at, size, m, solid, metres);
    }

    public static Light Warm(Transform parent, string name, Vector3 at, float intensity, float range)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.position = at;
        l.type = LightType.Point;
        l.color = new Color(1f, .92f, .80f);
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.ForceVertex;   // CityStaticPBR: sloty vertex light liczone per piksel
        return l;
    }

    // ---------------- geometria i wolne miejsce ----------------

    public static bool Free(Vector3 center, Vector3 size)
    {
        return !Physics.CheckBox(center, size * .5f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Najwyższe podłoże pod punktem (x, z) w zakresie yMin..yMax, normalna w górę.</summary>
    public static bool Ground(float x, float z, float yMin, float yMax, out RaycastHit best)
    {
        best = default(RaycastHit);
        bool found = false;
        foreach (var h in Physics.RaycastAll(new Vector3(x, yMax + 30f, z), Vector3.down, yMax - yMin + 30f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.normal.y < .75f || h.point.y < yMin || h.point.y > yMax) continue;
            if (!found || h.point.y > best.point.y) { best = h; found = true; }
        }
        return found;
    }

    public static float Range(float a, float b) { return a + (float)Rnd.NextDouble() * (b - a); }
    public static T Pick<T>(IList<T> list) { return list[Rnd.Next(list.Count)]; }

    public static bool IsGrassRenderer(Renderer r)
    {
        if (!r || !r.enabled) return false;
        foreach (var m in r.sharedMaterials)
        {
            if (!m) continue;
            string mn = m.name.ToLowerInvariant();
            if (mn.Contains("boisko") || mn.Contains("sztuczn") || mn.Contains("turf") || mn.Contains("kort")) return false;   // murawa boiska to nie trawnik
            if (m.shader && m.shader.name == "Braxhorn/ClaudeWorldGround" && mn.Contains("tra")) return true;
            if (BraxClaudeGround.LooksLikeGrass(m)) return true;
        }
        return false;
    }

    public static bool Under(Transform t, string prefix)
    {
        for (var p = t; p; p = p.parent)
            if (p.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static Transform Root(Transform parent, string name)
    {
        var old = parent.Find(name);
        if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = Vector3.zero;
        return t;
    }
}

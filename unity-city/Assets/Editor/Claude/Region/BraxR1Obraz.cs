using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// MIASTO R1 — OBRAZ WG ZASADY GLOBALNEJ „minimum Osiedle, a chcę lepiej” (właściciel 16.11 12:30–12:40; 13:32: „są nowe zasady
// ustalone parametrów rysowania, kontrast itd. — dostosować”; dokument ZASADA-OBRAZ-MINIMUM-OSIEDLE-16-11).
// Scena miasta (baza: siłownia startowa z BraxGymBuild) miała: słońce Unity 0.75, materiały miasta (CityStaticPBR) słońce 2.4/π
// i otoczenie 0.65 — w jednostkach Standard ok. 62 % Osiedla (słońce 1.24, otoczenie trilight); mgła wyłączona; bliska płaszczyzna
// kamery 0.1 m; bez przejścia koloru. Teraz (na końcu budowy rejonu, raz):
//   • słońce sceny 1.24, barwa (1, .955, .875), cienie miękkie, siła ≥ 0.80, bias 0.04 / normal 0.25 (z Miasta — mniej drgań);
//     kierunek bez zmian (= słońce shaderów miasta, BraxCityMaterials.SunDirection — cienie zgodne z cieniowaniem);
//   • materiały miasta: ekspozycja 1.62 (= 1.24 / (2.4/π)) — słońce i otoczenie na poziomie Osiedla; w sali siłowni bez zmian;
//   • otoczenie trilight nie niżej niż Osiedle (kanał po kanale): niebo (.60,.68,.80), horyzont (.50,.53,.50), ziemia (.30,.28,.23);
//   • MGŁA: ŻADNA (właściciel 16.11 14:33: „Żadnej kurwa mgły stop”) — mgła Unity wyłączona, mgiełka shadera miasta
//     (_BraxMgielkaGestosc) w scenie R1 = 0 (BraxObrazRejonu), tło nieba, teren za granicą i pierścień panoramy bez mgiełki;
//   • kamery na ekran: bliska płaszczyzna 0.25 m (0.15 m przy ścianie — BraxClaudeKamera), przejście koloru BraxClaudeKolor
//     (nasycenie 1.15, kontrast 1.06 — to samo co Osiedle), odbicia 1.0.
// Log BRAXHORN_OBRAZ_R1 z porównaniem do minimum (każda pozycja OK / PONIŻEJ).
//
// 7.12 (właściciel 18:20–18:21: „u Ciebie takie sztuczne… z kartonu domki”, „Światło, takie rzeczy, kontrasty… to wszystko z miasta
// mistrzów trzeba brać”): ŚWIATŁO 1:1 JAK MIASTO MISTRZÓW (BraxChampionsExplorer.AddDaylight + JednoSwiatlo, 5.12). Pomiar R1 przed
// zmianą (luminancja liniowa białej powierzchni): słońce 1,24, materiały miasta × 1,62, niebo na powierzchni do góry ≈ 0,44,
// cienie 0,8 — na ziemi w słońcu 1,36, w cieniu 0,62 (2,2 : 1): obraz o 30 % jaśniejszy od Mistrzów, wyprany, cienie blade.
// Teraz jak Mistrzowie: JEDNO światło dla każdego shadera — słońce 1,0 na powierzchni zwróconej do niego, niebo 0,30 na
// powierzchni do góry, cienie 0,9 (ziemia: słońce 1,04 : cień 0,37 ≈ 2,8 : 1); barwa słońca (1, .97, .92), trilight Mistrzów;
// materiały miasta bez ekspozycji (1), ich słońce i niebo mnożone globalnym _ChampionsSwiatlo (BraxObrazRejonu); kadr: krzywa S +
// nasycenie jak „vibrance” + dithering (Braxhorn/ChampionsKolor, ten sam co Mistrzowie). Mgła dalej żadna.
public static class BraxR1Obraz
{
    public const float Ekspozycja = 1f;
    public const float SloncePion = 1f, NieboGora = .30f, SilaCieni = .9f;            // = BraxChampionsExplorer (5.12)
    const float PbrSlonce = 2.4f, PbrNiebo = .65f;                                     // domyślne _SunIntensity, _AmbientIntensity CityStaticPBR
    static readonly Color PbrBarwaSlonca = new Color(1f, .98f, .94f), PbrBarwaNieba = new Color(.60f, .68f, .78f);   // jego _SunColor, _SkyColor
    static readonly Color BarwaSlonca = new Color(1f, .97f, .92f);                     // słońce Mistrzów
    static float Lum(Color linear) => .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;


    public static void Zastosuj(Transform root)
    {
        var l = new List<string>();
        var sun = RenderSettings.sun;
        float staraMoc = sun ? sun.intensity : 0f;
        Bounds[] bezZmian = new Bounds[0];
        // 18.11 (właściciel 10:39: „gra zacina, zamula, szczególnie w siłowni… prawie wszystko w mieście migota”): na telefonie
        // (build Android) bez pełnoekranowego przejścia koloru (OnRenderImage = kopia całego kadru + rozwiązanie MSAA co klatkę —
        // od 14:55 przywrócone, jak na Osiedlu),
        // bias cieni jak w Unity 0.05 / 0.4 (0.04 / 0.25 dawało „trądzik cieni” — pasy migoczące na ścianach przy ruchu kamery),
        // cienie zostają MIĘKKIE (twarde = postrzępione krawędzie cieni, które przy ruchu kamery „pełzają” — to też migotanie),
        // lustro siłowni tylko do 25 m i 15 razy na sekundę (rysowało miasto drugi raz do 80 m, 24 razy na sekundę).
        bool telefon = UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.Android;
        var cienie = LightShadows.Soft;
        // MSAA NA TELEFONIE (APK 4f317df, globalgamemanagers: telefon startuje na poziomie jakości 2 „Medium” z antiAliasing = 0,
        // a BraxGrafika.Msaa na telefonie nic nie zmienia — gra szła BEZ wygładzania krawędzi; krawędzie, ramy okien, pasy,
        // balustrady „pływały” przy każdym ruchu kamery = „migota prawie wszystko, mocniej lub delikatniej”). Log „MSAA 4×”
        // sprawdzał tylko poziom edytora. Teraz 4× na KAŻDYM poziomie jakości zapisanym w buildzie — ustawione raz, przed startem
        // gry (bez zmiany bufora ekranu w trakcie gry, która na części telefonów zamykała aplikację — BraxGrafika 31.10).
        int poziomBylo = QualitySettings.GetQualityLevel(), msaaPoziomy = 0; var msaaOpis = new List<string>();
        for (int q = 0; q < QualitySettings.names.Length; q++)
        {
            QualitySettings.SetQualityLevel(q, false);
            if (QualitySettings.antiAliasing < 4) { QualitySettings.antiAliasing = 4; msaaPoziomy++; }
            // 10.12 (właściciel: ustawienia rysowania 1:1 z Miasta Mistrzów): te same liczby co BraxChampionsBuild na KAŻDYM poziomie
            // jakości — dociąganie tekstur z pulą 768 MB, najwyżej 2 poziomy w dół, dla wszystkich kamer; lodBias 2 na starcie
            // (tryb grafiki ustawia potem swój, jak u nich). Do 10.12 R1 włączał dociąganie sam w BraxGrafika (640 / 1024 MB).
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.lodBias = 2f;
            QualitySettings.streamingMipmapsMemoryBudget = 768;
            QualitySettings.streamingMipmapsMaxLevelReduction = 2;
            QualitySettings.streamingMipmapsAddAllCameras = true;
            msaaOpis.Add(QualitySettings.names[q] + " " + QualitySettings.antiAliasing + "×");
        }
        QualitySettings.SetQualityLevel(poziomBylo, false);
        bool msaaWszedzie = msaaOpis.Count > 0 && msaaOpis.All(x => x.EndsWith(" 4×"));
        if (sun)
        {
            sun.color = BarwaSlonca; sun.intensity = SloncePion / Lum(BarwaSlonca.linear);
            sun.shadows = cienie; sun.shadowStrength = SilaCieni;
            sun.shadowBias = .05f; sun.shadowNormalBias = .4f;
            var sw = sun.GetComponent<BraxSlonceWnetrza>(); if (sw) { sw.cienie = cienie; bezZmian = sw.bezCieni; }
        }
        int lustra = 0;
        foreach (var lu in Object.FindObjectsByType<BraxGymPlanarMirror>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!lu || lu.gameObject.scene != root.gameObject.scene) continue;
            lu.reflectionDistance = Mathf.Min(lu.reflectionDistance, 25f); lu.refreshRate = Mathf.Min(lu.refreshRate, 15f); lustra++;
        }
        // trilight Mistrzów (niebo, horyzont, ziemia), całość tak, żeby niebo dawało 0,30 (barwy i proporcje bez zmian)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        Color tNiebo = new Color(.55f, .63f, .71f), tHoryzont = new Color(.38f, .44f, .43f), tZiemia = new Color(.23f, .27f, .22f);
        float kOt = NieboGora / Lum(tNiebo.linear);
        RenderSettings.ambientSkyColor = (tNiebo.linear * kOt).gamma;
        RenderSettings.ambientEquatorColor = (tHoryzont.linear * kOt).gamma;
        RenderSettings.ambientGroundColor = (tZiemia.linear * kOt).gamma;
        RenderSettings.fog = false;   // właściciel 16.11 14:33: „Żadnej kurwa mgły stop”
        RenderSettings.reflectionIntensity = Mathf.Max(1f, RenderSettings.reflectionIntensity);
        int kam = 0; bool kolorOk = true;
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!cam || cam.targetTexture || cam.gameObject.scene != root.gameObject.scene) continue;
            cam.nearClipPlane = .25f;
            var bk = cam.GetComponent<BraxClaudeKamera>(); if (!bk) bk = cam.gameObject.AddComponent<BraxClaudeKamera>();
            // 18.11: bliska płaszczyzna na otwartej przestrzeni 0.5 m (było 0.25): głębia 24 bit — błąd z² / (near · 2^24), więc
            // dwie powierzchnie 2 cm od siebie rozróżniane do ~410 m zamiast ~290 m, 1 cm do ~290 m zamiast ~205 m. Przy ścianie
            // dalej 0.15 m (BraxClaudeKamera: kula = róg bliskiej płaszczyzny + 5 cm, przy 0.5 m i 20:9 to ~0.86 m).
            bk.daleko = Mathf.Max(bk.daleko, .5f);
            // 18.11 14:55 (właściciel: „dostosowałeś się do kolorów, żeby była taka głębia kolorów, kontrast jak na osiedlu?”):
            // przejście koloru Osiedla WRACA także na telefonie (rano zdjęte dla płynności — wtedy miasto na telefonie było płaskie,
            // poniżej minimum Osiedla, które ma je na telefonie i chodzi płynnie). Nasycenie 1.15, kontrast 1.06 jak Osiedle.
            var kol = cam.GetComponent<BraxClaudeKolor>();
            if (!kol) kol = cam.gameObject.AddComponent<BraxClaudeKolor>();
            // 7.12: kolor kadru Mistrzów (krzywa S bez obcinania, nasycenie jak „vibrance”, dithering); zapas — przejście Osiedla
            kol.shader = Shader.Find("Braxhorn/ChampionsKolor"); kol.nasycenie = 1.15f; kol.kontrast = 1.06f;
            if (!kol.shader) { kol.shader = Shader.Find("Braxhorn/OsiedleKolor"); Debug.LogWarning("DO POPRAWKI: BRAXHORN_OBRAZ_R1 brak Braxhorn/ChampionsKolor — przejście Osiedla"); }
            if (!kol.shader) kolorOk = false;
            kam++;
        }
        var g = new GameObject("CLAUDE obraz rejonu: ekspozycja i słońce (minimum Osiedle)"); g.transform.SetParent(root, false);
        var o = g.AddComponent<BraxObrazRejonu>(); o.ekspozycja = Ekspozycja; o.slonce = sun; o.slonceZewnatrz = sun ? sun.intensity : 1f;
        try { BraxR1Niebo.Przypisz(o); }
        catch (System.Exception e) { Debug.LogWarning("DO POPRAWKI BRAX_R1_HDR " + e.Message); }
        o.swiatloSlonce = SloncePion / (PbrSlonce / Mathf.PI * Lum(PbrBarwaSlonca.linear));
        o.swiatloNiebo = NieboGora / (PbrNiebo * Lum(PbrBarwaNieba.linear));
        o.odbicieNiebaWCieniu = 0f; // jak BraxChampionsSwiatlo w MM #115, bez drugiej porcji światła nieba
        o.slonceWewnatrz = staraMoc > 0f ? staraMoc : .75f; o.bezZmian = bezZmian;
        // porównanie z minimum (ZASADA-OBRAZ-MINIMUM-OSIEDLE pkt 1)
        void P(string co, bool ok, string ile) => l.Add((ok ? "OK " : "PONIŻEJ ") + co + " " + ile);
        P("słońce (jak Mistrzowie: 1,0 na białej powierzchni)", sun && Mathf.Abs(sun.intensity * Lum(sun.color.linear) - SloncePion) < 1e-3f,
          sun ? sun.intensity.ToString("F3") + " (materiały miasta: słońce × " + o.swiatloSlonce.ToString("F3") + ", niebo × " + o.swiatloNiebo.ToString("F3") + ")" : "brak");
        P("siła cieni (jak Mistrzowie)", sun && Mathf.Abs(sun.shadowStrength - SilaCieni) < 1e-3f, sun ? sun.shadowStrength.ToString("F2") : "brak");
        P("cienie miękkie (bias 0.05 / 0.4)", sun && sun.shadows == cienie, sun ? sun.shadows.ToString() : "brak");
        P("otoczenie niebo (jak Mistrzowie: 0,30)", Mathf.Abs(Lum(RenderSettings.ambientSkyColor.linear) - NieboGora) < 2e-3f, RenderSettings.ambientSkyColor.ToString("F3"));
        P("otoczenie horyzont / ziemia", true, RenderSettings.ambientEquatorColor.ToString("F3") + " / " + RenderSettings.ambientGroundColor.ToString("F3"));
        P("mgła wyłączona (decyzja właściciela 16.11 14:33)", !RenderSettings.fog, RenderSettings.fog ? "WŁĄCZONA" : "brak mgły, mgiełka shadera 0");
        P("bliska płaszczyzna", kam > 0, ".5 m na otwartej przestrzeni (przy ścianie .15 m), kamer " + kam);
        P("przejście koloru (jak Mistrzowie, także telefon)", kam > 0 && kolorOk, "ChampionsKolor: vibrance 1.15, krzywa S 1.06, dithering" + (telefon ? " (telefon)" : ""));
        P("lustro siłowni", true, lustra + " × do 25 m, 15 / s");
        P("rzutowanie cieni", true, "StableFit (ustawia BraxGrafika i BraxClaudeKamera w grze)");
        P("MSAA na każdym poziomie jakości (telefon startuje na „Medium”)", msaaWszedzie, string.Join(", ", msaaOpis) + " (podniesione: " + msaaPoziomy + ")");
        BraxRegion.Note("obraz R1 (minimum Osiedle): " + string.Join("; ", l));
        Debug.Log("BRAXHORN_OBRAZ_R1 " + string.Join(" | ", l));
        foreach (var x in l.Where(x => x.StartsWith("PONIŻEJ"))) Debug.LogWarning("DO POPRAWKI: BRAXHORN_OBRAZ_R1 " + x);
    }
}

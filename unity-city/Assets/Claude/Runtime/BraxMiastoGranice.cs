using UnityEngine;

// BRAXHORN CITY — PROSTOKĄT GRYWALNY MIASTA w JEDNYM miejscu (wykonawca „horyzont”, 2.11).
// Wszystko, co jest za granicą gry, liczy się OD TEGO prostokąta: teren dookoła (pola, wzgórza, dolina, las, droga),
// granica z kolizją (balustrada nad skarpą, ogrodzenie lasu, bariery drogowe), panorama 360° i niebo (środek walca
// panoramy = środek prostokąta), przedłużenie wiaduktu. Miasto się powiększy (galeria, dzielnica) — wtedy zmienia się
// TYLKO te cztery liczby (X0, X1, Z0, Z1) i ewentualnie linia brzegu; reszta przelicza się sama przy buildzie.
// Układ Unity miasta: x na wschód (morze od x ≈ 84), z na północ (plaża, las), y w górę; ulica główna z ≈ 24…33.
// Klasa statyczna (nie MonoBehaviour) — dostępna z kodu edytora i z gry.
public static class BraxMiastoGranice
{
    // ---- prostokąt grywalny (ląd + akwen zatoki) — ETAP 1 rozbudowy (B, 2.11: rondo (−126, 28.5), Aleja Północna i Południowa) ----
    // Rozbudowa w kolejnych etapach zmienia TYLKO te liczby i wycięcia (reszta horyzontu przelicza się sama).
    // 8.12 (MIASTO R1, właściciel: tor żużlowy przy Sportowej): zachód −1139,7 = pas stadionu osiedla (osiedle_bdg teren.STADION,
    // x −768 m × K + (−145,9)); miasto B i Stary Rynek dalej kończą się na MiastoBX0 (−872) — reszta pasu to wycięcia niżej
    public const float X0 = -1139.7f;
    public const float MiastoBX0 = -872f;   // zachód miasta B (nowe dzielnice ze Sketchfaba, 2.11): za placem ATLANTY na zamknięciu Alei Centralnej — wcześniej −264 (ETAP 2), −162; do 8.12 = X0
    public const float X1 = 170f;    // wschód: za cyplem plaży (do 150) i mariną (do 166); dalej otwarte morze (wyspa = obszar nabrzeża)
    public const float Z0 = -85.45f; // południe: tył muru portalu tunelu na końcu Alei Południowej (lico portalu z = −84)
    public const float Z1 = 1688.39f; // północ (24.11, MIASTO R1; 2.12 +97,05 j. — Rynek odsunięty od szpitala o 75 m): za Starym Rynkiem (okno Rynku do z 1591,3); wcześniej 900 — za osiedlem, 180 — za lasem za plażą
    public const float Z1Miasta = 180f;  // dawna północna krawędź miasta: od niej na północ osiedle (BraxBydgoszcz, x OsiedleX0…OsiedleX1)
    // 30.11 (właściciel, o153: obszar 1:1 do ul. Kurpińskiego): zachód okna osiedla −430 m → −145,9 − 430 × 1,294 = −702,3 (było −320 m, −560)
    public const float OsiedleX0 = -702.3f, OsiedleX1 = 150f;   // osiedle bydgoskie: zachód (okno −430 m) i brzeg morza (x 150)
    public const float Z1Osiedla = 897f; // szew osiedle / Stary Rynek: północna krawędź okna osiedla (508,8 + 300 m × K)
    // 8.12: pas stadionu żużlowego (Stadion Polonii, ul. Sportowa 2) — od Sportowej (x −768 m) do zachodniej krawędzi osiedla,
    // od Skłodowskiej (z −64 m) do szwu ze Starym Rynkiem; na zachód od okna Rynku (x < MiastoBX0) do z 318 m (łuk trybun)
    public const float StadionZ0 = 425.98f, StadionZ1 = 920.29f;
    // Stary Rynek, Mostowa, Focha, Brda (24.11, BraxBydgoszcz: rynek_bdg) — od szwu z osiedlem do Z1, od MiastoBX0 do RynekX1
    // (okno −420…160 m × K od punktu zerowego x −328,5); na wschód od niego, na północ od osiedla — teren za granicą.
    public const float RynekX1 = -121.5f;
    // 2.12 (MIASTO R1, właściciel 02:20: „aż do drugiego mostu… za mostem zakończ to ładnie, woda ma wpływać do morza”):
    // pas wzdłuż Brdy na wschód od okna Rynku — Stary Port 13–21, Bernardyńska 15, Most Bernardyński z przejściem pod mostem
    // (rynek_bdg/rynek.py: PAS_WSCH = x 160…310 m, z −300…−140 m oraz x 225…310 m, z −360…−300 m od kotwicy × K)
    public const float PasWschX1 = 72.64f, PasWschXSchodek = -37.35f, PasWschZ0 = 1015.51f, PasWschZSchodek = 1093.15f, PasWschZ1 = 1300.19f;
    public const float PasWschPdX1 = -17.94f;   // 7.12: wschodnia krawędź pasu na południe od Mostu Bernardyńskiego (x 240 m)
    // 8.12 02:12 (właściciel: „poprowadź jakoś… żeby z miasta połączyć ze Starym Rynkiem. Tramwaj”): prawdziwe Rondo Jagiellonów
    // i ul. Jagiellońska z torami (rynek.PAS_RONDO_JAG: x 160…377 m, z −140…−30 m) oraz wschodnia jezdnia Bernardyńskiej
    // między mostem a rondem (rynek.PAS_BERN_PN: x 310…352 m, z −250…−140 m) — GRYWALNE
    public const float PasRondoX1 = 159.34f, PasRondoZ1 = 1442.53f, PasBernX1 = 126.99f, PasBernZ0 = 1157.85f;
    // Brda za granicą: oś koryta od końca pasu do morza (rynek_bdg/teren_wys.py: BRDA_DO_MORZA × K), pół szerokości koryta
    public static readonly Vector2[] BrdaDoMorza =
    {
        new Vector2(59.7f, 1031.0f), new Vector2(105.0f, 1034.9f), new Vector2(156.8f, 1041.4f), new Vector2(215.0f, 1053.0f), new Vector2(286.1f, 1067.3f),
        new Vector2(380.7f, 1083.7f), new Vector2(439.6f, 1092.6f), new Vector2(495.6f, 1086.4f), new Vector2(535.4f, 1078.0f), new Vector2(577.3f, 1064.7f),
        new Vector2(654.9f, 1041.4f), new Vector2(758.5f, 1025.9f)
    };
    public const float BrdaPolSzer = 33.6f;

    /// <summary>Odległość (j. gry) od osi Brdy za granicą (BrdaDoMorza); duża, gdy daleko.</summary>
    public static float OdlegloscBrdy(float x, float z)
    {
        float best = 1e9f; var p = new Vector2(x, z);
        for (int i = 0; i + 1 < BrdaDoMorza.Length; i++)
        {
            Vector2 a = BrdaDoMorza[i], b = BrdaDoMorza[i + 1], ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
        }
        return best;
    }

    // ---- wycięcia: części prostokąta, które NIE są grywalne (teren i las wchodzą do środka, granica idzie dookoła) ----
    // Las na północny zachód (za pętlą Alei Północnej, z ≥ 126) i wzgórze za placem wieżowców (na płd. od z −68, na wschód od x −61.4).
    // Nowe dzielnice (x X0…−262) kończą się na północy na z 156 (ciąg pieszy za rzędem B) — dalej las.
    // 9.11 (właściciel: fawela na wzgórzu za miastem): wzgórze za placem wieżowców (x −61.4…70) jest teraz FAWELĄ (grywalne) —
    // wycięciem zostaje tylko pas przy morzu x 70…84 (skarpa nad wodą, poza fawelą).
    // 16.11 15:13 (właściciel: „wejście do supermarketu nie istnieje!!! Od paru buildów”): SUPERMARKET BRAXHORN 1 stoi na stałe na
    // północ od parkingu (hala x −144…−108, z 131.5…157.4) — czyli w wycięciu lasu z ≥ 126, POZA obszarem grywalnym. Granica miasta
    // (płot lasu z kolizją 3 m, BraxRegionHoryzont) szła wzdłuż z 126.3 — w poprzek dojścia, 5 m przed drzwiami. Działka sklepu
    // (z dojściem i placem dookoła hali) jest teraz GRYWALNA: wycięcie lasu ma w tym miejscu wnękę, granica obchodzi działkę.
    public static readonly Rect DzialkaSupermarketu = Rect.MinMaxRect(-152f, 126f, -100f, 162f);
    // 30.11 (właściciel 21:01–23:28: Pestalozziego i ulica do Wyszyńskiego 1:1 — „ostatnie 1:1”, zakończenie „z rękami i nogami”,
    // dwie przejezdne drogi R1 ↔ osiedle): osiedle (BraxBydgoszcz, osiedle_bdg teren.POLUDNIE) schodzi na południe od z 180 —
    // na zachód od x −262 do z 156 (północna krawędź nowych dzielnic, od x OsiedlePoludnieX0), dalej do z 126 (krawędź miasta).
    // Las miasta w tym pasie (dawne wycięcia x −262…−152 i −100…−40, z 126…180) zastąpiony osiedlem — granica gry tam znika,
    // miasto i osiedle stykają się nawierzchniami. Aleja Północna kończy się na AlejaPnKoniecZ (przy ul. Zamenhofa osiedla),
    // droga 2: ul. C0 nowych dzielnic (x −300) przedłużona na północ do z 156 (BraxRegionMiastoBDzielnice), dalej osiedle.
    public const float OsiedlePoludnieX0 = -411.2f;    // −205 m osiedla × K + (−145.9): zachodni koniec pasa południowego
    public const float AlejaPnKoniecZ = 151f;          // koniec jezdni Alei Północnej (wjazd 1 osiedla od tego z)
    public static readonly Rect[] Wyciecia =
    {
        // Te same granice co teren.SKROT i rynek.SKROT, w jednostkach Unity.
        // Siatka horyzontu, ogrodzenie i kolizja korzystają z jednej listy.
        Rect.MinMaxRect(OsiedleX0, Z1Miasta, -145.9f - 261f * 1.294f, 508.8f - 128f * 1.294f),
        Rect.MinMaxRect(-328.5f - 345f * 1.294f, 1481.35f + 107f * 1.294f, -328.5f - 44f * 1.294f, Z1),
        // 23.11 (osiedle bydgoskie na północ od miasta): las miasta tylko do dawnej krawędzi z 180; działka po starym sklepie
        // (x −152…−100) od z 162 to wjazd 1 na osiedle (siatka osiedla); na zachód od osiedla i na wschód od brzegu — teren za granicą
        // 30.11: pasy lasu x −262…−152 i −100…−40 (z 126…180) i część x OsiedlePoludnieX0…−262 (z 156…180) są osiedlem
        Rect.MinMaxRect(X0, 156f, OsiedlePoludnieX0, Z1Miasta), Rect.MinMaxRect(X0, Z1Miasta, OsiedleX0, StadionZ0),
        // 8.12: na zachód od miasta B (do MiastoBX0) i na zachód od Starego Rynku za łukiem stadionu — teren za granicą
        Rect.MinMaxRect(X0, Z0, MiastoBX0, 156f), Rect.MinMaxRect(X0, StadionZ1, MiastoBX0, Z1),
        // 8.12: pas x OsiedleX1…X1 z wnęką na Rondo Jagiellonów (do PasRondoX1)
        Rect.MinMaxRect(OsiedleX1, Z1Miasta, X1, PasWschZ1), Rect.MinMaxRect(PasRondoX1, PasWschZ1, X1, PasRondoZ1), Rect.MinMaxRect(OsiedleX1, PasRondoZ1, X1, Z1),
        // 2.12: na wschód od Rynku teren za granicą poza pasem wzdłuż Brdy (PasWsch…)
        // 7.12 21:43 (właściciel: „Bernardyński… jedna i druga droga… połączyć ładnie”): pas x RynekX1…PasWschPdX1 od szwu
        // z osiedlem do PasWschZ0 GRYWALNY — Bernardyńska z Mostu Bernardyńskiego dochodzi do osiedla (rynek.PAS_WSCH_PLD)
        Rect.MinMaxRect(PasWschPdX1, Z1Osiedla, OsiedleX1, PasWschZ0),
        // 7.12 (właściciel: „tu się droga źle kończy… zawinąć na Bernardyński most”): narożnik RynekX1…PasWschXSchodek,
        // PasWschZ0…PasWschZSchodek GRYWALNY — Grodzka dochodzi do Bernardyńskiej i Mostu Bernardyńskiego (rynek.PAS_WSCH)
        // 8.12: na wschód od pasu Brdy do PasBernZ0, wyżej dopiero od PasBernX1 (Bernardyńska do ronda); na północ od Ronda
        // Jagiellonów i Jagiellońskiej (PasRondoZ1) teren za granicą
        Rect.MinMaxRect(PasWschX1, PasWschZ0, OsiedleX1, PasBernZ0), Rect.MinMaxRect(PasBernX1, PasBernZ0, OsiedleX1, PasWschZ1),
        Rect.MinMaxRect(RynekX1, PasRondoZ1, OsiedleX1, Z1),
        Rect.MinMaxRect(FawelaX1, Z0, 84f, -68f)
    };

    // ---- FAWELA NA WZGÓRZU (9.11, właściciel: „slamsy… z delikatnym przejściem… nie ma być teren mały”) ----
    // Całe wzgórze na południe od miasta: od linii miasta (z −68 za parkiem wieżowców na wschód od x −61.4, z Z0 dalej na zachód)
    // do szczytu z ≈ −357; od x −470 (za nowymi dzielnicami) do x 70 (stok schodzi ku morzu). Grywalne — granicę gry robi
    // murek na jej obrzeżu (krok horyzontu), teren za nią (las, góry) przedłuża stok.
    // 11.11 (właściciel: „rozdziel wtedy te fawele od miasta dworcem, torami i lasem”): fawela odsunięta o FawelaOdsuniecie na
    // południe — między linią miasta a fawelą pas lasu, dworzec autobusowo-kolejowy i tory (grywalne, ta sama granica gry).
    // Obszar „fawela” w tej klasie = pas dworca + fawela (od linii miasta do szczytu); sama fawela zaczyna się KrawedzFaweliOdsunietej.
    public const float FawelaOdsuniecie = 115f;
    public const float FawelaX0 = -470f, FawelaX1 = 70f, FawelaZSzczyt = -357f - FawelaOdsuniecie;
    /// <summary>Linia miasta nad pasem dworca i fawelą (z, od której zaczyna się teren za miastem) dla danego x.</summary>
    public static float FawelaKrawedz(float x) => x > -61.4f ? -68f : Z0;
    /// <summary>Górna krawędź samej faweli (za lasem i torami) dla danego x.</summary>
    public static float KrawedzFaweliOdsunietej(float x) => FawelaKrawedz(x) - FawelaOdsuniecie;
    /// <summary>Czy punkt leży w pasie dworca, torów i lasu między miastem a fawelą.</summary>
    public static bool WPasieDworca(float x, float z) => x >= FawelaX0 && x <= FawelaX1 && z <= FawelaKrawedz(x) && z > KrawedzFaweliOdsunietej(x);
    /// <summary>Czy punkt leży w faweli albo w pasie dworca przed nią (grywalne — teren za miastem).</summary>
    public static bool WFaweli(float x, float z) => x >= FawelaX0 && x <= FawelaX1 && z >= FawelaZSzczyt && z <= FawelaKrawedz(x);
    /// <summary>Prostokąt obejmujący miasto RAZEM z fawelą (zasięg siatek granicy i terenu za granicą).</summary>
    public static Rect ProstokatCaly => Rect.MinMaxRect(X0, FawelaZSzczyt, X1, Z1);

    // ---- portal tunelu wyjazdu na osiedle (mur portalu w poprzek końca Alei Południowej): przerwa w ogrodzeniu granicy ----
    public static readonly Rect PortalTunelu = Rect.MinMaxRect(-148.5f, Z0 - 3f, -103.5f, Z0 + 3f);

    // ---- wzgórze z tunelem wykonawcy „tyły” (jego siatka i kolizja; mój teren pod nim leży niżej i nie wystaje) ----
    public static readonly Rect WzgorzeTylow = Rect.MinMaxRect(-206f, -157.5f, -60f, -85.45f);   // zbocze nad tunelem (BraxRegionMiastoB.Zbocze)

    // ---- linia brzegu (ląd na zachód od niej, morze na wschód) ----
    // Nabrzeże portu i promenada x = 84 (woda miasta od x = 84), cypel plaży i łąka do x = 150 od z ≈ 112.
    // Daleko na północy i południu brzeg odchodzi łukiem na wschód: miasto leży w zatoce, z gór na lądzie
    // schodzą do morza dwa cyple (widać je z tarasu Tower i z plaży), na wprost (wschód) otwarte morze.
    public const float BrzegPoludnie = 84f;      // x brzegu na południe od cypla
    public const float BrzegPolnoc = 150f;       // x brzegu na północ od cypla
    public const float BrzegCypelZ0 = 100f, BrzegCypelZ1 = 118f;   // przejście 84 → 150 (cypel plaży)
    public const float BrzegLukPolnocZ = 460f;   // od tego z na północ brzeg odchodzi na wschód (za końcem wody miasta)
    public const float BrzegLukPoludnieZ = -340f;// od tego z na południe brzeg odchodzi na wschód
    public const float BrzegLukNachylenie = .9f; // ile metrów na wschód na 1 m dalej na północ / południe

    public const float PoziomMorza = -1.7f;      // średni poziom wody miasta (BraxCityWaterBuild.WaterY)

    // ---- wiadukt (oś z oryginału; wykonawca „tyły” robi część grywalną, „horyzont” dalszy ciąg za granicą) ----
    // (scratchpad/plan/WIADUKT.md: oś x = −66.2, lica −70.95…−61.45, jezdnia y 8.16, filary co 12 m; część „tyłów” kończy
    //  się filarem z = 123 — dalej na północ przęsła za granicą stawia „horyzont” tym samym przekrojem)
    public const float WiaduktX = -66.2f;        // oś jezdni wiaduktu
    public const float WiaduktPomostY = 8.16f;   // wierzch jezdni pomostu
    public const float WiaduktSzerokosc = 9.5f;  // szerokość pomostu (lica)
    public const float WiaduktKoniecTylow = 123f;// ostatni filar części grywalnej (z)
    public const float WiaduktPrzeslo = 12f;     // rozstaw filarów

    public static float SrodekX => (X0 + X1) * .5f;
    public static float SrodekZ => (Z0 + Z1) * .5f;
    public static Rect Prostokat => Rect.MinMaxRect(X0, Z0, X1, Z1);

    /// <summary>x linii brzegu dla danego z (ląd dla x &lt; Brzeg(z)).</summary>
    public static float Brzeg(float z)
    {
        float t = Mathf.Clamp01((z - BrzegCypelZ0) / (BrzegCypelZ1 - BrzegCypelZ0));
        t = t * t * (3f - 2f * t);
        float x = Mathf.Lerp(BrzegPoludnie, BrzegPolnoc, t);
        x += (Mathf.Max(0f, z - BrzegLukPolnocZ) + Mathf.Max(0f, BrzegLukPoludnieZ - z)) * BrzegLukNachylenie;
        return x;
    }

    /// <summary>Czy punkt (x, z) leży na lądzie (na zachód od linii brzegu).</summary>
    public static bool Lad(float x, float z) => x < Brzeg(z);

    /// <summary>Czy punkt leży w prostokącie grywalnym.</summary>
    public static bool Wewnatrz(float x, float z, float zapas = 0f) => x >= X0 - zapas && x <= X1 + zapas && z >= Z0 - zapas && z <= Z1 + zapas;

    // Działki już pokryte terenem BYD2. Przesuwamy tylko ogrodzenie i kolizję.
    // Nie dublujemy gruntu ani roślinności za płotem. Współrzędne lokalne w metrach.
    static Rect TloOsiedla(float x0, float z0, float x1, float z1)
    {
        // Domknij różnicę zaokrągleń między granicami osiedla i oknem w terenie.
        return Rect.MinMaxRect(x0 <= -768f ? X0 : -145.9f + x0 * 1.294f,
            z0 <= -254f ? Z1Miasta : 508.8f + z0 * 1.294f,
            x1 >= 228f ? OsiedleX1 : -145.9f + x1 * 1.294f, z1 >= 300f ? Z1Osiedla : 508.8f + z1 * 1.294f);
    }

    static Rect TloRynku(float x0, float z0, float x1, float z1)
    {
        return Rect.MinMaxRect(x0 <= -420f ? MiastoBX0 : -328.5f + x0 * 1.294f,
            1481.35f + z0 * 1.294f, -328.5f + x1 * 1.294f, 1481.35f + z1 * 1.294f);
    }

    public static readonly Rect[] BydgoszczTlo =
    {
        // Przy Chopina obrysy w217960267 i w375120440 wystawały poza obszar gry.
        // Zachowaj ich pełne fasady po drugiej stronie płotu.
        TloOsiedla(-768f, 89f, -753f, 120f),
        // Zieleń za Wyszyńskiego, poza jezdnią, chodnikami i przystankami.
        TloOsiedla(214f, -254f, 228f, -137f),
        TloOsiedla(202f, -220f, 214f, -182f),
        // Za zabudową, w trawie na północ od osiedla. Pozostaje sześć przejazdów.
        TloOsiedla(115f, 265f, 147f, 300f),
        TloOsiedla(201f, 278f, 220f, 300f),
        // Dwie wnęki na zachodzie i domknięcie istniejącej północnej granicy Rynku.
        TloRynku(-420f, -250f, -400f, -120f),
        TloRynku(-420f, -410f, -385f, -380f),
        TloRynku(-337f, 89f, -310f, 107f),
    };

    public static bool WTleBydgoszczy(float x, float z)
    {
        var p = new Vector2(x, z);
        foreach (var w in BydgoszczTlo) if (w.Contains(p)) return true;
        return false;
    }

    public static bool Grywalny(float x, float z) => Zabudowa(x, z) && !WTleBydgoszczy(x, z);

    /// <summary>Gdzie istnieje teren miasta, także na zamkniętych działkach za ogrodzeniem.</summary>
    public static bool Zabudowa(float x, float z)
    {
        if (WFaweli(x, z)) return true;
        if (!Wewnatrz(x, z)) return false;
        foreach (var w in Wyciecia) if (w.Contains(new Vector2(x, z))) return false;
        return true;
    }

    /// <summary>Odległość od prostokąta grywalnego (0 wewnątrz i na krawędzi).</summary>
    public static float Odleglosc(float x, float z)
    {
        float dx = Mathf.Max(0f, Mathf.Max(X0 - x, x - X1)), dz = Mathf.Max(0f, Mathf.Max(Z0 - z, z - Z1));
        float fx = Mathf.Max(0f, Mathf.Max(FawelaX0 - x, x - FawelaX1)), fz = Mathf.Max(0f, Mathf.Max(FawelaZSzczyt - z, z - FawelaKrawedz(x)));
        return Mathf.Min(Mathf.Sqrt(dx * dx + dz * dz), Mathf.Sqrt(fx * fx + fz * fz));
    }

    /// <summary>Odległość od faweli (0 w środku i na krawędzi) i najbliższy punkt jej obrysu (przedłużanie stoku za granicą).</summary>
    public static float OdlegloscFaweli(float x, float z, out Vector2 najblizszy)
    {
        float cx = Mathf.Clamp(x, FawelaX0, FawelaX1);
        float cz = Mathf.Clamp(z, FawelaZSzczyt, FawelaKrawedz(cx));
        najblizszy = new Vector2(cx, cz);
        return Vector2.Distance(new Vector2(x, z), najblizszy);
    }
}

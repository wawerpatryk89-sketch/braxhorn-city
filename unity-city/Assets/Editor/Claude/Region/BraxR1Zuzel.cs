using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// MIASTO R1 — MOTORY ŻUŻLOWE WŁAŚCICIELA w parku maszyn stadionu przy Sportowej.
// 8.12.2026, 23:49 właściciel (4 motory i kaski z Meshy, bez kół): „Trzeba dorobić koła do nich, profesjonalne, z prawdziwych
// tekstur, z dużym bieżnikiem… każdy ma swój numerek… Z przodu robisz mu numerek”; 9.12, 00:03: „motory mają być… tyle, ile
// powinno być w żużlu, zapełnione w parku maszyn i numerację im porobić z przodu… Żeby się różniły numerami”.
//
// Skąd części:
//  - motor: model właściciela BEZ ZMIAN (30 tys. trójkątów), paczka szyfrowana braxhorn-sklep-bydgoszcz-zuzel-01
//    (cel bydgoszcz_zuzel, pliki motor_<kolor>.glb z teksturami 2K na telefon; oryginały 4K zostają w paczce);
//  - koła i tabliczka: Assets/Source/Claude/Zuzel/zuzel_kola_<kolor>.glb — przednie 23″ i tylne 19″ z klockowym
//    bieżnikiem, szprychy, zębatka, bez hamulców (unity-tools/claude/zuzel/kola.py, motory.py); są zapisane w układzie
//    danego motoru (osie zmierzone z jego siatki), więc oba pliki stają w tym samym miejscu i pasują do siebie;
//  - numer: Assets/Source/Claude/Zuzel/numery/nr_NN.png na tabliczce przedniej.
// Ustawienie liczone tu z samych kół (bez liczb z plików, niezależnie od układu osi importera): motor jest obracany tak,
// żeby oba koła stały na posadzce (koło przednie jest większe od tylnego), potem obracany przodem w zadanym kierunku.
// Punkty: osiedle_punkty.json „zuzel_motory” [x, z, kier_x, kier_z, y, kolor, numer] (osiedle_bdg/stadion.py).
// Bez paczki (brak klucza w CI): boks zostaje bez motoru — bez zamienników z kodu (zasada: aut i postaci Claude nie robi).
//
// JAZDA I BIEG (9.12, 00:03 właściciel: „w żużlu bez hamulca jeżdżą… Taśma musi być startowa dobrze. Prędkość odpowiednia…
// Wszystko jak w prawdziwym żużlu… Całą konfigurację gry, mechanizm”):
//  - każdy motor jest pojazdem gracza (BraxVessel, tryb zuzel): WSIĄDŹ w boksie, wyjazd na tor, bez hamulca, ślizg na łukach;
//    liczby jazdy niżej są w metrach i sekundach, sprawdzone symulacją unity-tools/claude/zuzel/jazda.py (te same wzory);
//  - Start(): przy linii startu staje BraxZuzelStart z wymiarami toru („zuzel_tor”), taśmami maszyny startowej (grupa siatek
//    stadion_tasma) i światłami (stadion_sygnaly); przebieg biegu prowadzi w grze BraxZuzelBieg.
public static class BraxR1Zuzel
{
    public const string Paczka = "bydgoszcz_zuzel";
    // 9.12, 04:19 właściciel: „Kurwa kierownica ma się kręcić”. Paczka braxhorn-sklep-bydgoszcz-zuzel-skret-01: te same modele
    // właściciela (2K), siatka bez zmian, rozdzielona na węzły „rama” i „przod” (kierownica, widelec, błotnik, tarcza),
    // przód wyprostowany (unity-tools/claude/zuzel/skret.py). Bez niej — dawne modele z przodem na stałe skręconym.
    public const string PaczkaSkret = "bydgoszcz_zuzel_skret";
    public const string Katalog = "Assets/Source/Claude/Zuzel/";
    public static int Postawione;
    const string Komentator = "Assets/Claude/Audio/Zuzel";
    static float K => BraxClaudeOsiedle.K;
    // jazda (metry, sekundy): do ok. 112 km/h na prostej (źródła: do 70 mil/h), 0–60 mil/h w ok. 3 s, 4 okrążenia toru 348 m
    // ok. 60–61 s przy dobrej jeździe (rekord toru w Bydgoszczy 59,64 s)
    public const float PredkoscMax = 31f, Przyspieszenie = 10.5f, Skret = 95f, Bok0 = 12f, Bok1 = 8f, Tarcie = .78f, SlizgMax = 40f, Przechyl = 48f;
    public const float RekordToru = 59.64f;
    // Pomiar z zuzel_ustawienie.json po wyprostowaniu przodu. Osie Unity: prawo, góra, przód.
    static void Pozycja(string kolor, out Vector3 siodlo, out Vector3 prawy, out Vector3 lewy)
    {
        switch (kolor)
        {
            case "zolty": siodlo = new Vector3(0.000f, 0.873f, -0.150f); prawy = new Vector3(0.541f, 1.072f, 0.408f); lewy = new Vector3(-0.510f, 1.131f, 0.395f); return;
            case "niebieski": siodlo = new Vector3(0.000f, 0.862f, -0.150f); prawy = new Vector3(0.525f, 1.063f, 0.451f); lewy = new Vector3(-0.480f, 1.107f, 0.445f); return;
            case "czerwony": siodlo = new Vector3(0.000f, 0.860f, -0.150f); prawy = new Vector3(0.542f, 1.082f, 0.422f); lewy = new Vector3(-0.466f, 1.119f, 0.423f); return;
            case "zielony": siodlo = new Vector3(0.000f, 0.864f, -0.150f); prawy = new Vector3(0.557f, 1.079f, 0.416f); lewy = new Vector3(-0.506f, 1.129f, 0.385f); return;
            default: throw new ArgumentException("Brak pomiaru motocykla " + kolor);
        }
    }

    static readonly string[] Kolory = { "czerwony", "niebieski", "zielony", "zolty" };
    /// <summary>Kask drużyny motoru (plik kask_&lt;kolor&gt; w paczce): żółtego nie ma — pomarańczowy.</summary>
    public static string KaskDruzyny(string kolorMotoru) => kolorMotoru == "zolty" ? "pomaranczowy" : kolorMotoru;

    public static int Postaw(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"zuzel_motory\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int e = json.IndexOf("]]", a, StringComparison.Ordinal);
        if (e < 0) return 0;
        if (!BraxMiastoAssety.Jest(Paczka))
        {
            BraxRegion.Note("Bydgoszcz: brak paczki " + Paczka + " (braxhorn-sklep-bydgoszcz-zuzel-01) — park maszyn bez motorów");
            return 0;
        }
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        int licz = 0;
        foreach (var wpis in json.Substring(a, e + 2 - a).Split(new[] { "[" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 7) continue;
            for (int k = 0; k < pola.Length; k++) pola[k] = pola[k].Trim().Trim('"', ' ', ']', '}', '\n', '\r');
            if (!float.TryParse(pola[0], fs, ci, out float x) || !float.TryParse(pola[1], fs, ci, out float z) ||
                !float.TryParse(pola[2], fs, ci, out float kx) || !float.TryParse(pola[3], fs, ci, out float kz) ||
                !float.TryParse(pola[4], fs, ci, out float y) || !int.TryParse(pola[6], out int numer)) continue;
            string kolor = pola[5];
            try
            {
                if (Zloz(root, kolor, numer, swiat(x, y, z), new Vector3(kx, 0f, kz))) licz++;
            }
            catch (Exception ex) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL motor " + kolor + " nr " + numer + ": " + ex.Message); }
        }
        Postawione += licz;
        Debug.Log("BRAXHORN_R1_ZUZEL park maszyn: motorów " + licz + " (model właściciela + koła 23″/19″ + tabliczka z numerem; każdy do jazdy, bez hamulca)");
        return licz;
    }

    static Transform Znajdz(Transform t, string nazwa)
    {
        foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == nazwa) return c;
        return null;
    }

    static bool Granice(Transform t, out Bounds b)
    {
        b = new Bounds(); bool jest = false;
        if (!t) return false;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
        {
            if (!jest) { b = r.bounds; jest = true; } else b.Encapsulate(r.bounds);
        }
        return jest;
    }

    /// <summary>Motor właściciela + koła + tabliczka: stoi na obu kołach w punkcie `grunt`, przodem w kierunku `przod`.
    /// Zwraca korzeń pojazdu (BraxVessel w trybie żużlowym).</summary>
    public static GameObject Zloz(Transform root, string kolor, int numer, Vector3 grunt, Vector3 przod)
    {
        bool skretna = BraxMiastoAssety.Jest(PaczkaSkret);
        var motor = skretna ? BraxMiastoAssety.Model(PaczkaSkret, "motor_" + kolor) : null;
        if (!motor) { skretna = false; motor = BraxMiastoAssety.Model(Paczka, "motor_" + kolor); }
        var kola = AssetDatabase.LoadAssetAtPath<GameObject>(Katalog + "zuzel_kola_" + kolor + ".glb");
        if (!motor || !kola)
        {
            BraxRegion.Note("Bydgoszcz: żużel — brak " + (!motor ? "motoru" : "kół") + " dla koloru " + kolor + " (nr " + numer + ")");
            return null;
        }
        var g = new GameObject("Bydgoszcz: motor żużlowy · " + kolor + " nr " + numer);
        g.transform.SetParent(root, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
        // oba pliki w tym samym miejscu, obrocie i skali (K) — koła są zapisane w układzie motoru
        var m = BraxMiastoAssety.Postaw(g.transform, motor, "motor (model właściciela)", Vector3.zero, 0f, 1f, false, true);
        var k = BraxMiastoAssety.Postaw(g.transform, kola, "koła i tabliczka", Vector3.zero, 0f, 1f, false, true);
        if (!m || !k) { Object.DestroyImmediate(g); return null; }
        Transform kp = Znajdz(k.transform, "kolo_przod"), kt = Znajdz(k.transform, "kolo_tyl");
        if (!Granice(kp, out var bp) || !Granice(kt, out var bt))
        {
            Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL " + kolor + ": w pliku kół brak węzłów kolo_przod / kolo_tyl"); Object.DestroyImmediate(g); return null;
        }
        // koła stoją pionowo: środek = środek granic, promień = połowa wysokości
        Vector3 cp = bp.center, ct = bt.center; float rp = bp.extents.y, rt = bt.extents.y;
        Vector3 d = cp - ct; Vector3 dPoziom = new Vector3(d.x, 0f, d.z);
        if (dPoziom.sqrMagnitude < 1e-6f || d.sqrMagnitude < 1e-6f) { Object.DestroyImmediate(g); return null; }
        // 1) pochylenie: po obrocie różnica wysokości środków kół = różnica promieni (oba koła dotykają posadzki)
        float sin = Mathf.Clamp((rp - rt) / d.magnitude, -.5f, .5f);
        Vector3 cel = dPoziom.normalized * Mathf.Sqrt(1f - sin * sin) + Vector3.up * sin;
        Quaternion q1 = Quaternion.FromToRotation(d.normalized, cel);
        // 2) kierunek: przód motoru (od tylnego koła do przedniego, w poziomie) w zadanym kierunku
        Vector3 pz = new Vector3(przod.x, 0f, przod.z); if (pz.sqrMagnitude < 1e-6f) pz = dPoziom;
        Quaternion q2 = Quaternion.FromToRotation(dPoziom.normalized, pz.normalized);
        Quaternion q = q2 * q1;
        g.transform.rotation = q;
        // 3) miejsce: punkt w połowie między kołami na posadzce = `grunt`
        Vector3 cp2 = q * cp, ct2 = q * ct;
        Vector3 srodek = (cp2 + ct2) * .5f; float dol = ct2.y - rt;
        g.transform.position = grunt - new Vector3(srodek.x, dol, srodek.z);
        // numer na tabliczce
        var tab = Znajdz(k.transform, "tablica_numer");
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Katalog + "numery/nr_" + numer.ToString("00") + ".png");
        if (tab && tex)
        {
            var mat = BraxCityMaterials.Textured("Żużel: numer " + numer.ToString("00"), tex, null, null, 1f);
            mat.SetFloat("_Roughness", .6f); mat.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(mat);
            foreach (var r in tab.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
        }
        else Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL nr " + numer + ": brak tabliczki albo obrazu numeru");
        // pojazd gracza: korzeń w punkcie styku (posadzka w połowie między kołami), przodem w kierunku jazdy; model z kołami jest
        // jego dzieckiem i zachowuje ustawienie na obu kołach
        Vector3 kierunek = pz.normalized;
        var vg = new GameObject("Motocykl żużlowy do jazdy · " + kolor + " nr " + numer);
        vg.transform.SetParent(root, true);
        vg.transform.SetPositionAndRotation(grunt, Quaternion.LookRotation(kierunek, Vector3.up));
        var v = vg.AddComponent<BraxVessel>();
        v.lad = true; v.zuzel = true; v.zuzelNumer = numer; v.zuzelKolor = kolor; v.label = "MOTOR ŻUŻLOWY " + numer;
        v.skalaZuzla = K;
        v.waterY = -1000f; v.draft = 0f; v.wejscie = Vector3.zero; v.sit = true; v.dzwiek = "MOTOR";
        v.silnikZuzel = vg.AddComponent<BraxSilnikZuzel>();   // 10.12: dźwięk silnika żużlowego z syntezy (zamiast pętli „MOTOR”)
        v.stopka = 0f;                       // motocykl żużlowy nie ma stopki bocznej — stoi prosto
        float rozstaw = new Vector3(cp2.x - ct2.x, 0f, cp2.z - ct2.z).magnitude;
        v.rozstaw = rozstaw; v.rKola = rt; v.length = rozstaw + rp + rt; v.width = .7f * K;
        v.maxSpeed = PredkoscMax * K; v.accel = Przyspieszenie * K; v.turnRate = Skret; v.maxPrzechyl = Przechyl;
        v.zuzelBok0 = Bok0 * K; v.zuzelBok1 = Bok1 * K; v.zuzelTarcie = Tarcie; v.zuzelSlizgMax = SlizgMax;
        Pozycja(kolor, out var siodlo, out var prawyChwyt, out var lewyChwyt);
        v.seat = siodlo * K;
        v.rightGrip = Znacznik(vg.transform, "uchwyt prawy", prawyChwyt * K);
        v.leftGrip = Znacznik(vg.transform, "uchwyt lewy", lewyChwyt * K);
        g.transform.SetParent(vg.transform, true);
        // koła kręcą się wokół swoich osi (BraxVessel obraca kolP / kolT wokół lokalnego X)
        Vector3 prawo = Vector3.Cross(Vector3.up, kierunek);
        v.kolP = Os(kp, g.transform, prawo, kierunek);
        v.kolT = Os(kt, g.transform, prawo, kierunek);
        // kierownica: zawias na osi skrętu (węzeł „os_skretu” pliku kół: początek w środku osi przedniego koła, oś Y = oś skrętu
        // przez środek kierownicy). Obraca się razem: przód modelu, przednie koło (z własną osią toczenia) i tabliczka z numerem.
        var osS = Znajdz(k.transform, "os_skretu"); var przodM = skretna ? Znajdz(m.transform, "przod") : null;
        if (osS && przodM)
        {
            var zawias = new GameObject("skręt (kierownica)").transform; zawias.SetParent(osS, false);
            zawias.localPosition = Vector3.zero; zawias.localRotation = Quaternion.identity; zawias.localScale = Vector3.one;
            przodM.SetParent(zawias, true);
            if (v.kolP) v.kolP.SetParent(zawias, true);
            if (tab) tab.SetParent(zawias, true);
            v.przod = zawias;
            v.leftGrip.SetParent(zawias, true);
            v.rightGrip.SetParent(zawias, true);
            try { Manetka(v, przodM, kolor); }
            catch (Exception ex) { Debug.LogWarning("BRAXHORN_R1_ZUZEL manetka " + kolor + ": " + ex); }
        }
        else Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL " + kolor + " nr " + numer + ": kierownica bez skrętu (" + (!osS ? "brak węzła os_skretu w pliku kół" : "brak paczki " + PaczkaSkret) + ")");
        v.spoczynkowaManetki = v.rightGrip.localRotation;
        // kolizja: prostopadłościan wzdłuż motoru (gracz nie przechodzi przez motor; własnej kolizji pojazd nie widzi)
        var kol = new GameObject("kolizja pojazdu").AddComponent<BoxCollider>(); kol.transform.SetParent(vg.transform, false);
        kol.center = new Vector3(0f, .58f * K, (rp - rt) * .5f); kol.size = new Vector3(.5f * K, .85f * K, rozstaw + rp + rt);
        // własny zasięg rysowania: motor ma ok. 43 tys. trójkątów (model 30 tys. + koła), a w parku maszyn stoi ich 20 — znika przy
        // 3 % wysokości ekranu (ok. 70 m na średniej jakości), nie z odległości budynków (krok Zasiegi pomija obiekty z LODGroup)
        Zasieg(vg, .03f);
        return vg;
    }

    // Skret.py zapisuje "przod" jako jedną siatkę. Używamy tylko jej indeksów:
    // współdzielony bufor GLB zawiera też nieużywane wierzchołki ramy. Dwie kości obracają
    // gumę na oryginalnym modelu bez szpar, dodatkowych nakładek i zmian materiałów.
    static void Manetka(BraxVessel v, Transform przod, string kolor)
    {
        var filtr = przod.GetComponentInChildren<MeshFilter>(true);
        if (!filtr || !filtr.sharedMesh) { Debug.LogWarning("BRAXHORN_R1_ZUZEL brak siatki przodu " + kolor); return; }
        var stary = filtr.GetComponent<MeshRenderer>();
        if (!stary) return;
        Mesh src = filtr.sharedMesh;
        var punkty = src.vertices;
        var doMotoru = v.transform.worldToLocalMatrix * filtr.transform.localToWorldMatrix;
        var uzyte = new HashSet<int>(src.triangles);
        foreach (int i in uzyte) punkty[i] = doMotoru.MultiplyPoint3x4(punkty[i]) / K;
        // Skoryguj odchylenie osi przedniej względem tylnej i przesunięcie środka kół.
        void Zmierz(Transform uchwyt, float strona)
        {
            Vector3 wzor = v.transform.InverseTransformPoint(uchwyt.position) / K;
            float koniec = 0f;
            foreach (int i in uzyte)
                if ((punkty[i] - wzor).sqrMagnitude < .18f * .18f)
                    koniec = Mathf.Max(koniec, strona * punkty[i].x);
            Vector3 suma = Vector3.zero; int ile = 0;
            foreach (int i in uzyte)
                if (punkty[i].x * strona >= koniec - .10f && (punkty[i] - wzor).sqrMagnitude < .18f * .18f)
                { suma += punkty[i]; ile++; }
            if (ile >= 4) uchwyt.position = v.transform.TransformPoint(K * (suma / ile));
        }
        Zmierz(v.rightGrip, 1f); Zmierz(v.leftGrip, -1f);
        Vector3 os = (v.rightGrip.position - v.leftGrip.position).normalized;
        var q = Quaternion.LookRotation(Vector3.Cross(os, v.transform.up), v.transform.up);
        v.rightGrip.rotation = q; v.leftGrip.rotation = q;
        string plik = BraxRegion.Out + "/Bydgoszcz/manetka_" + kolor + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(plik);
        if (!mesh)
        {
            var wagi = new BoneWeight[punkty.Length]; int ruchome = 0;
            Vector3 centrum = v.transform.InverseTransformPoint(v.rightGrip.position) / K;
            Vector3 kier = v.transform.InverseTransformDirection(os);
            for (int i = 0; i < punkty.Length; i++)
            {
                Vector3 d = punkty[i] - centrum;
                float x = Vector3.Dot(d, kier);
                float r = (d - x * kier).magnitude;
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.094f, -.055f, x))
                        * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.046f, .080f, r)));
                wagi[i] = new BoneWeight { boneIndex0 = w >= .5f ? 1 : 0, weight0 = Mathf.Max(w, 1f - w),
                    boneIndex1 = w >= .5f ? 0 : 1, weight1 = Mathf.Min(w, 1f - w) };
                if (w > .5f && uzyte.Contains(i)) ruchome++;
            }
            if (ruchome < 3) { Debug.LogWarning("BRAXHORN_R1_ZUZEL nie znaleziono końcówki " + kolor); return; }
            mesh = Object.Instantiate(src); mesh.name = "Manetka " + kolor;
            mesh.bindposes = new[] { Matrix4x4.identity, v.rightGrip.worldToLocalMatrix * filtr.transform.localToWorldMatrix };
            mesh.boneWeights = wagi;
            BraxZapisAssetu.Utworz(mesh, plik);
            Debug.Log("BRAXHORN_R1_ZUZEL manetka " + kolor + " wierzchołków " + ruchome);
        }
        var dziecko = new GameObject("Kierownica z obrotową manetką");
        dziecko.transform.SetParent(filtr.transform, false);
        dziecko.layer = filtr.gameObject.layer;
        var skora = dziecko.AddComponent<SkinnedMeshRenderer>();
        skora.sharedMesh = mesh; skora.sharedMaterials = stary.sharedMaterials;
        skora.rootBone = filtr.transform; skora.bones = new[] { filtr.transform, v.rightGrip };
        skora.quality = SkinQuality.Bone2; skora.localBounds = src.bounds;
        skora.shadowCastingMode = stary.shadowCastingMode; skora.receiveShadows = stary.receiveShadows;
        Object.DestroyImmediate(stary); Object.DestroyImmediate(filtr);
    }

    static void Zasieg(GameObject o, float prog)
    {
        var rs = o.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return;
        var lod = o.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(prog, rs) }); lod.fadeMode = LODFadeMode.None; lod.RecalculateBounds();
    }

    public const float KaskDlugosc = .36f;      // prawdziwa długość kasku z daszkiem (modele Meshy są znormalizowane do 1,9 m)

    /// <summary>Kaski właściciela na stołach w boksach: osiedle_punkty.json „zuzel_kaski” [x, z, kier_x, kier_z, y blatu, kolor].
    /// Model bez zmian, pomniejszony do prawdziwej wielkości, postawiony spodem na blacie, daszkiem w stronę placu.</summary>
    public static int Kaski(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p) || !BraxMiastoAssety.Jest(Paczka)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"zuzel_kaski\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int e = json.IndexOf("]]", a, StringComparison.Ordinal);
        if (e < 0) return 0;
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        int licz = 0;
        foreach (var wpis in json.Substring(a, e + 2 - a).Split(new[] { "[" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var pola = wpis.Split(',');
            if (pola.Length < 6) continue;
            for (int k = 0; k < pola.Length; k++) pola[k] = pola[k].Trim().Trim('"', ' ', ']', '}', '\n', '\r');
            if (!float.TryParse(pola[0], fs, ci, out float x) || !float.TryParse(pola[1], fs, ci, out float z) ||
                !float.TryParse(pola[2], fs, ci, out float kx) || !float.TryParse(pola[3], fs, ci, out float kz) ||
                !float.TryParse(pola[4], fs, ci, out float y)) continue;
            string kolor = pola[5];
            try
            {
                var model = BraxMiastoAssety.Model(Paczka, "kask_" + kolor);
                if (!model) { BraxRegion.Note("Bydgoszcz: żużel — brak kasku " + kolor); continue; }
                Vector3 blat = swiat(x, y, z), przod = new Vector3(kx, 0f, kz).normalized;
                var o = BraxMiastoAssety.Postaw(root, model, "Bydgoszcz: kask żużlowy · " + kolor, blat, Mathf.Atan2(przod.x, przod.z) * Mathf.Rad2Deg, 1f, true, true);
                if (!o) continue;
                if (!Granice(o.transform, out var b)) { Object.DestroyImmediate(o); continue; }
                float naj = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (naj < 1e-4f) { Object.DestroyImmediate(o); continue; }
                o.transform.localScale *= KaskDlugosc * K / naj;
                if (TylDoPrzodu(o, przod)) o.transform.Rotate(0f, 180f, 0f, Space.World);
                if (Granice(o.transform, out b)) o.transform.position += new Vector3(blat.x - b.center.x, blat.y - b.min.y, blat.z - b.center.z);
                Zasieg(o, .012f);          // kask 36 cm: widać go do ok. 40 m
                licz++;
            }
            catch (Exception ex) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL kask " + kolor + ": " + ex.Message); }
        }
        Debug.Log("BRAXHORN_R1_ZUZEL kaski na stołach w boksach: " + licz);
        return licz;
    }

    /// <summary>Czy kask stoi tyłem w kierunku `przod`: na wysokości oczu skorupa sięga daleko tylko z tyłu (z przodu jest
    /// otwór na gogle, daszek jest wyżej) — liczone z wierzchołków, niezależnie od tego, jak importer ustawił osie.</summary>
    static bool TylDoPrzodu(GameObject o, Vector3 przod)
    {
        if (!Granice(o.transform, out var b)) return false;
        float min = 0f, max = 0f; int n = 0;
        foreach (var mf in o.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue;
            Vector3[] vs;
            try { vs = mf.sharedMesh.vertices; } catch (Exception) { continue; }
            foreach (var lv in vs)
            {
                Vector3 w = mf.transform.TransformPoint(lv);
                if (Mathf.Abs(w.y - b.center.y) > b.size.y * .06f) continue;
                float f = Vector3.Dot(w - b.center, przod);
                if (f < min) min = f;
                if (f > max) max = f;
                n++;
            }
        }
        return n > 20 && max > -min * 1.25f;
    }

    static Transform Znacznik(Transform rodzic, string nazwa, Vector3 lokalnie)
    {
        var t = new GameObject(nazwa).transform; t.SetParent(rodzic, false); t.localPosition = lokalnie; return t;
    }

    /// <summary>Oś obrotu koła: pusty obiekt w środku koła z lokalnym X wzdłuż osi (w prawo); koło staje się jego dzieckiem.
    /// Oś = najcieńszy wymiar siatki koła (koło jest płaskim krążkiem); gdy się nie da jej ustalić — bez obrotu (null).</summary>
    static Transform Os(Transform kolo, Transform rodzic, Vector3 prawo, Vector3 przod)
    {
        if (!kolo || !Granice(kolo, out var b)) return null;
        MeshFilter naj = null;
        foreach (var mf in kolo.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh && (!naj || mf.sharedMesh.bounds.size.sqrMagnitude > naj.sharedMesh.bounds.size.sqrMagnitude)) naj = mf;
        if (!naj) return null;
        Vector3 e = naj.sharedMesh.bounds.size;
        Vector3 lok = e.x <= e.y && e.x <= e.z ? Vector3.right : e.y <= e.z ? Vector3.up : Vector3.forward;
        Vector3 os = naj.transform.TransformDirection(lok); os.y = 0f;
        if (os.sqrMagnitude < .25f) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL oś koła " + kolo.name + " nie jest pozioma — koło bez obrotu"); return null; }
        os.Normalize();
        if (Vector3.Dot(os, prawo) < 0f) os = -os;
        Vector3 z = Vector3.Cross(os, Vector3.up);
        if (z.sqrMagnitude < 1e-6f) z = przod;
        z.Normalize();
        var o = new GameObject("oś · " + kolo.name).transform;
        o.SetPositionAndRotation(b.center, Quaternion.LookRotation(z, Vector3.Cross(z, os)));
        o.SetParent(rodzic, true); kolo.SetParent(o, true);
        return o;
    }

    static Material MaterialGrupy(Transform root, string grupa, string material)
    {
        var g = root.Find(grupa);
        if (!g) return null;
        foreach (Transform c in g)
        {
            if (!c.name.EndsWith("[" + material + "]", StringComparison.Ordinal)) continue;
            var r = c.GetComponent<Renderer>();
            if (r && r.sharedMaterial) return r.sharedMaterial;
        }
        return null;
    }

    /// <summary>Start i światła toru: osiedle_punkty.json „zuzel_tor” [[cx, cz, ax, az, hs, ae, bw, szer. prostej, szer. łuku,
    /// y toru, v linii startu, podniesienie taśm]] (metry; osiedle_bdg/stadion.py). Taśmy = grupa siatek stadion_tasma (ruchoma,
    /// bez kolizji), światła = materiały grupy stadion_sygnaly. Zwraca 1, gdy start postawiony.</summary>
    public static int Start(Transform root, Func<float, float, float, Vector3> swiat, string p)
    {
        if (!File.Exists(p)) return 0;
        string json = File.ReadAllText(p);
        int a = json.IndexOf("\"zuzel_tor\"", StringComparison.Ordinal);
        if (a < 0) return 0;
        int b0 = json.IndexOf("[[", a, StringComparison.Ordinal), e = json.IndexOf("]]", a, StringComparison.Ordinal);
        if (b0 < 0 || e < b0) return 0;
        var pola = json.Substring(b0 + 2, e - b0 - 2).Split(',');
        if (pola.Length < 12) return 0;
        var ci = System.Globalization.CultureInfo.InvariantCulture; var fs = System.Globalization.NumberStyles.Float;
        var f = new float[12];
        for (int k = 0; k < 12; k++) if (!float.TryParse(pola[k].Trim(), fs, ci, out f[k])) return 0;
        var go = new GameObject("Bydgoszcz: żużel — start i światła");
        go.transform.SetParent(root, false);
        var s = go.AddComponent<BraxZuzelStart>();
        s.srodek = swiat(f[0], f[9], f[1]);
        s.osA = new Vector3(f[2], 0f, f[3]).normalized; s.osB = new Vector3(-f[3], 0f, f[2]).normalized;
        s.hs = f[4] * K; s.ae = f[5] * K; s.bw = f[6] * K; s.szProsta = f[7] * K; s.szLuk = f[8] * K; s.startV = f[10] * K;
        s.skala = K; s.podniesienie = f[11] * K; s.okrazen = 4; s.rekordToru = RekordToru;
        var tasma = root.Find("stadion_tasma");
        if (tasma)
        {
            foreach (var t in tasma.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                var c = t.GetComponent<Collider>();
                if (c) Object.DestroyImmediate(c);
            }
            tasma.SetParent(go.transform, true);
            s.tasma = tasma;
        }
        else Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL brak grupy stadion_tasma — start bez taśm");
        s.zielone = MaterialGrupy(root, "stadion_sygnaly", "st_swiatlo_zielone");
        s.czerwone = MaterialGrupy(root, "stadion_sygnaly", "st_swiatlo_czerwone");
        s.zolte = MaterialGrupy(root, "stadion_sygnaly", "st_swiatlo_zolte");
        s.kolory = (string[])Kolory.Clone();
        s.wykluczenia = new Material[Kolory.Length];
        for (int k = 0; k < Kolory.Length; k++) s.wykluczenia[k] = MaterialGrupy(root, "stadion_sygnaly", "st_wykl_" + Kolory[k]);
        // 10.12: spiker zawodów — kwestie z Assets/Claude/Audio/Zuzel (Piper, głos CC0; teksty unity-tools/claude/zuzel/komentator.txt)
        var klucze = new List<string>(); var klipy = new List<AudioClip>();
        foreach (var plik in Directory.Exists(Komentator) ? Directory.GetFiles(Komentator, "komentator_*.ogg") : new string[0])
        {
            string sciezka = plik.Replace('\\', '/');
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(sciezka);
            if (!c) continue;
            klucze.Add(Path.GetFileNameWithoutExtension(sciezka).Substring("komentator_".Length)); klipy.Add(c);
        }
        s.komentarz = klipy.ToArray(); s.komentarzKlucze = klucze.ToArray();
        // 10.12 (właściciel 07:54): kask zakłada się sam przy wsiadaniu — szablony kasków drużyn (BraxZuzelBieg.ZalozKask)
        var szablony = new List<GameObject>(); var szKolory = new List<string>();
        if (BraxZuzelBieg.KaskNaGlowie && BraxMiastoAssety.Jest(Paczka))   // kaski dla zawodników-ludzi (Brax bez kasku: BraxZuzelBieg.Czlowiek)
            foreach (var kolor in Kolory)
            {
                try
                {
                    // żółtego kasku nie ma — drużyna żółtego motoru jeździ w pomarańczowym (jak kaski w boksach, stadion.py KASK_DRUZYNY)
                    var model = BraxMiastoAssety.Model(Paczka, "kask_" + KaskDruzyny(kolor));
                    if (!model) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL brak kasku " + KaskDruzyny(kolor) + " dla motoru " + kolor); continue; }
                    var sz = new GameObject("szablon kasku zawodnika · " + kolor);
                    // pod środkiem toru (nieaktywny; przy podziale świata na kwadraty idzie razem ze stadionem, nie z punktu 0,0,0)
                    var miejsce = s.srodek + Vector3.down * (4f * K);
                    sz.transform.SetParent(go.transform, false); sz.transform.SetPositionAndRotation(miejsce, Quaternion.identity);
                    var o = BraxMiastoAssety.Postaw(sz.transform, model, "kask " + kolor, miejsce, 0f, 1f, false, true);
                    if (!o || !Granice(o.transform, out var bk)) { Object.DestroyImmediate(sz); continue; }
                    float naj = Mathf.Max(bk.size.x, Mathf.Max(bk.size.y, bk.size.z));
                    if (naj < 1e-4f) { Object.DestroyImmediate(sz); continue; }
                    o.transform.localScale *= KaskDlugosc * K / naj;
                    if (TylDoPrzodu(o, Vector3.forward)) o.transform.Rotate(0f, 180f, 0f, Space.World);
                    if (Granice(o.transform, out bk)) o.transform.position += miejsce - bk.center;   // środek obrysu w punkcie 0 szablonu
                    foreach (var t in sz.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    sz.SetActive(false);
                    szablony.Add(sz); szKolory.Add(kolor);
                }
                catch (Exception ex) { Debug.LogWarning("DO POPRAWKI: BRAXHORN_R1_ZUZEL szablon kasku " + kolor + ": " + ex.Message); }
            }
        s.kaski = szablony.ToArray(); s.kaskiKolory = szKolory.ToArray();
        Debug.Log("BRAXHORN_R1_ZUZEL start: tor " + f[4] + "/" + f[5] + "/" + f[6] + " m, kwestii spikera " + klipy.Count + ", kasków dla zawodnika " + szablony.Count + ", taśmy " + (tasma ? "są" : "BRAK") + ", światła zielone " + (s.zielone ? "są" : "BRAK") +
                  ", czerwone " + (s.czerwone ? "są" : "BRAK") + ", pomarańczowe " + (s.zolte ? "są" : "BRAK"));
        return 1;
    }
}

using UnityEngine;

// BIEŻNIA Z OBOZU w salach bokserskich Miasta Mistrzów (właściciel 7.12 22:13: "w obozie jest bieżnia i rowerek tam jeszcze
// wstaw. Tylko ... ta bieżnia ma funkcjonować, normalnie tablica się wyświetlać, wszystko").
// Model (oryginalny gym_environment.fbx właściciela, część "treadmill") i zatwierdzona grafika monitora są te same co w
// Obozie; taśma i monitor są dopasowane do zmierzonych płaszczyzn modelu (BraxChampionsSprzetObozu, jak w Obozie
// BraxObozBiezniaBudowa). Skrypt Obozu (BraxObozBieznia) steruje postacią Obozu, której w tym rejonie nie ma, więc tu:
//   - AKCJA przy bieżni ("TRENUJ · BIEŻNIA") stawia Braxa na taśmie twarzą do monitora;
//   - joystick do przodu = Brax idzie albo biegnie swoim zwykłym chodem i biegiem, a taśma niesie go do tyłu dokładnie tyle,
//     ile zrobił kroku - zostaje w miejscu, taśma (gumowa, z poprzecznymi paskami) przesuwa się z jego prędkością;
//   - monitor na żywo: prędkość km/h, czas, dystans km, kalorie i 13 pól tempa (jak w Obozie). Liczby to cyfry
//     siedmiosegmentowe z pól jak na prawdziwej konsoli bieżni (w tym rejonie nie ma napisów z czcionki ekranowej:
//     zakaz właściciela z 10.11), w miejscach liczników zatwierdzonej grafiki;
//   - "ZEJDŹ Z BIEŻNI" (AKCJA) albo zejście bokiem kończy trening; na ekranie podsumowanie.
// Bez gry w utrzymanie tempa z Obozu (zmienna prędkość taśmy, strefa na monitorze): taśma idzie tempem Braxa.
public sealed class BraxChampionsBieznia : MonoBehaviour, IBraxInterakcja
{
    public Vector3 beltCenter, beltForward, beltRight, screenCenter, screenRight, screenUp;      // w układzie urządzenia
    public float beltLength, beltWidth, screenWidth, screenHeight;                               // metry świata
    public Texture2D monitor;
    public Material wzorTekstury, wzorKoloru;                                                    // Unlit/Texture, Unlit/Color (z buildu)
    public const float K = 2.33f / 1.80f;
    public const float Zasieg = 1.6f, MaksPredkosc = 4.2f, Odcinek = .18f, KcalNaMetr = .065f, Rozped = 5f;
    public const int Pola = 13;
    static BraxChampionsBieznia aktywna;
    public static bool Trwa => aktywna;

    BraxGymPlayer gracz; float szukajPo;
    Material beltMat, screenMat; Texture2D rubber;
    sealed class Licznik { public Mesh mesh; public string tekst; public float h; }
    Licznik speedText, timeText, distanceText, calorieText;
    Material cyfryMat;
    readonly Material[] segmentMats = new Material[Pola];
    float beltSpeed, seconds, metres, kcal, phase;
    Vector3 ostatnia, wyjscie;

    Vector3 Center => transform.TransformPoint(beltCenter);
    Vector3 Forward => transform.TransformDirection(beltForward).normalized;
    Vector3 Right => transform.TransformDirection(beltRight).normalized;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); if (aktywna == this) Koniec(true); }
    void OnDestroy()
    {
        if (beltMat) Destroy(beltMat); if (screenMat) Destroy(screenMat); if (rubber) Destroy(rubber);
        foreach (var m in segmentMats) if (m) Destroy(m);
        if (cyfryMat) Destroy(cyfryMat);
        foreach (var l in new[] { speedText, timeText, distanceText, calorieText }) if (l != null && l.mesh) Destroy(l.mesh);
    }

    BraxGymPlayer Gracz()
    {
        if (!gracz && Time.unscaledTime >= szukajPo) { szukajPo = Time.unscaledTime + 1f; gracz = FindObjectOfType<BraxGymPlayer>(); }
        return gracz;
    }

    void Start()
    {
        if (!monitor || beltLength < .7f * K || beltWidth < .25f * K || screenWidth < .12f * K || screenHeight < .1f * K)
        { enabled = false; Debug.LogError("MISTRZOWIE_BIEZNIA brak zmierzonej taśmy, monitora albo grafiki"); return; }
        var tekstura = wzorTekstury ? wzorTekstury.shader : Shader.Find("Unlit/Texture");
        var kolor = wzorKoloru ? wzorKoloru.shader : Shader.Find("Unlit/Color");
        if (!tekstura || !kolor) { enabled = false; Debug.LogError("MISTRZOWIE_BIEZNIA brak shadera taśmy i monitora"); return; }
        rubber = new Texture2D(64, 128, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 64; x++)
            {
                float n = .075f + .025f * Mathf.PerlinNoise(x * .35f, y * .35f) + (y % 16 < 2 ? .035f : 0f);
                rubber.SetPixel(x, y, new Color(n, n, n));
            }
        rubber.Apply(true, false);
        beltMat = new Material(tekstura) { mainTexture = rubber };
        beltMat.mainTextureScale = new Vector2(3f, beltLength / (Odcinek * K));
        Quad("Ruchoma gumowa taśma", Center + Vector3.up * .003f * K, Right, Forward, beltWidth, beltLength, beltMat);
        screenMat = new Material(tekstura) { mainTexture = monitor };
        Vector3 sr = transform.TransformDirection(screenRight).normalized, su = transform.TransformDirection(screenUp).normalized;
        Vector3 sc = transform.TransformPoint(screenCenter), normal = -Vector3.Cross(sr, su).normalized;
        Quad("Zatwierdzona grafika monitora", sc + normal * .002f * K, sr, su, screenWidth, screenHeight, screenMat);
        // miejsca liczników na zatwierdzonej grafice - te same co w Obozie
        cyfryMat = new Material(kolor) { color = Color.white };
        speedText = Label(sc, sr, su, .70f, .47f, .17f);
        timeText = Label(sc, sr, su, .28f, .695f, .072f);
        distanceText = Label(sc, sr, su, .25f, .485f, .072f);
        calorieText = Label(sc, sr, su, .25f, .276f, .072f);
        Vector3 poczatek = sc + sr * (.485f - .5f) * screenWidth + su * (.235f - .5f) * screenHeight + normal * .004f * K;
        for (int i = 0; i < Pola; i++)
        {
            var mat = new Material(kolor) { color = new Color(.2f, .23f, .25f) };
            segmentMats[i] = mat;
            Quad("Wskaźnik tempa " + i, poczatek + sr * i * .0364f * screenWidth, sr, su, screenWidth * .029f, screenHeight * .029f, mat);
        }
        UpdateMonitor();
    }

    GameObject Quad(string nazwa, Vector3 c, Vector3 right, Vector3 up, float width, float height, Material mat)
    {
        var o = new GameObject(nazwa); o.transform.SetParent(transform, true); o.transform.position = c;
        o.transform.rotation = Quaternion.LookRotation(Vector3.Cross(right, up), up);
        var mesh = new Mesh { name = nazwa };
        mesh.vertices = new[] { new Vector3(-width / 2, -height / 2, 0), new Vector3(width / 2, -height / 2, 0), new Vector3(width / 2, height / 2, 0), new Vector3(-width / 2, height / 2, 0) };
        mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 }; mesh.RecalculateNormals();
        o.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        return o;
    }

    // licznik: siatka z pól cyfr siedmiosegmentowych w miejscu (x, y) grafiki monitora; wysokość cyfry = size x wysokość monitora
    Licznik Label(Vector3 c, Vector3 r, Vector3 u, float x, float y, float size)
    {
        var o = new GameObject("Żywy licznik (cyfry siedmiosegmentowe)"); o.transform.SetParent(transform, true);
        Vector3 n = -Vector3.Cross(r, u).normalized;
        o.transform.position = c + r * ((x - .5f) * screenWidth) + u * ((y - .5f) * screenHeight) + n * .005f * K;
        o.transform.rotation = Quaternion.LookRotation(Vector3.Cross(r, u), u);                    // jak grafika monitora
        var l = new Licznik { mesh = new Mesh { name = "cyfry licznika" }, h = size * screenHeight };
        l.mesh.MarkDynamic();
        o.AddComponent<MeshFilter>().sharedMesh = l.mesh;
        var mr = o.AddComponent<MeshRenderer>(); mr.sharedMaterial = cyfryMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
        return l;
    }

    // pola cyfry: a góra, b prawy górny, c prawy dolny, d dół, e lewy dolny, f lewy górny, g środek (bity 0..6)
    static readonly int[] Segmenty = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
    static readonly System.Collections.Generic.List<Vector3> pkt = new System.Collections.Generic.List<Vector3>();
    static readonly System.Collections.Generic.List<int> trj = new System.Collections.Generic.List<int>();
    static void Pole(float x0, float y0, float x1, float y1)
    {
        int k = pkt.Count;
        pkt.Add(new Vector3(x0, y0, 0)); pkt.Add(new Vector3(x1, y0, 0)); pkt.Add(new Vector3(x1, y1, 0)); pkt.Add(new Vector3(x0, y1, 0));
        trj.Add(k); trj.Add(k + 2); trj.Add(k + 1); trj.Add(k); trj.Add(k + 3); trj.Add(k + 2);
    }
    static void Ustaw(Licznik l, string tekst)
    {
        if (l == null || l.tekst == tekst) return;
        l.tekst = tekst; pkt.Clear(); trj.Clear();
        float h = l.h, w = h * .55f, t = h * .13f, odstep = w * .28f, waski = t * 1.6f;
        float szer = 0f; foreach (char z in tekst) szer += (z == '.' || z == ':' ? waski : w) + odstep;
        float x = -(szer - odstep) * .5f;
        foreach (char z in tekst)
        {
            if (z == '.') { Pole(x, -h * .5f, x + t, -h * .5f + t); x += waski + odstep; continue; }
            if (z == ':') { Pole(x, h * .16f, x + t, h * .16f + t); Pole(x, -h * .16f - t, x + t, -h * .16f); x += waski + odstep; continue; }
            int s = z >= '0' && z <= '9' ? Segmenty[z - '0'] : 0;
            float x1 = x + w, p = t * .6f, q = t * .3f;
            if ((s & 1) != 0) Pole(x + p, h * .5f - t, x1 - p, h * .5f);
            if ((s & 2) != 0) Pole(x1 - t, q, x1, h * .5f - q);
            if ((s & 4) != 0) Pole(x1 - t, -h * .5f + q, x1, -q);
            if ((s & 8) != 0) Pole(x + p, -h * .5f, x1 - p, -h * .5f + t);
            if ((s & 16) != 0) Pole(x, -h * .5f + q, x + t, -q);
            if ((s & 32) != 0) Pole(x, q, x + t, h * .5f - q);
            if ((s & 64) != 0) Pole(x + p, -t * .5f, x1 - p, t * .5f);
            x += w + odstep;
        }
        l.mesh.Clear(); l.mesh.SetVertices(pkt); l.mesh.SetTriangles(trj, 0); l.mesh.RecalculateBounds();
    }

    public string Kontekst(Vector3 p)
    {
        if (!enabled || !beltMat) return "";
        if (aktywna == this) return "ZEJDŹ Z BIEŻNI";
        if (aktywna) return "";
        var g = Gracz();
        if (!g || !g.ready || g.Wstrzymany || g.Martwy || g.seat || g.vessel || g.championsCar || g.Swimming) return "";
        Vector3 d = p - Center; if (Mathf.Abs(d.y) > 1.2f * K) return "";
        d.y = 0f;
        return d.magnitude < Zasieg * K ? "TRENUJ · BIEŻNIA" : "";
    }

    public bool Wykonaj(Vector3 p)
    {
        if (aktywna == this) { Koniec(false); return true; }
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        wyjscie = gracz.transform.position;
        gracz.TravelTo(Center + Vector3.up * .015f * K, Quaternion.LookRotation(-Forward).eulerAngles.y);
        beltSpeed = seconds = metres = kcal = phase = 0f; beltMat.mainTextureOffset = Vector2.zero;
        ostatnia = gracz.transform.position; aktywna = this;
        UpdateMonitor();
        BraxChampionsGry.Pokaz("BIEŻNIA · JOYSTICK DO PRZODU: CHÓD I BIEG", 3f);
        return true;
    }

    // po ruchu gracza w tej klatce: taśma niesie go do tyłu o krok, który zrobił do przodu
    void LateUpdate()
    {
        if (aktywna != this) return;
        if (!gracz || gracz.Martwy || gracz.seat || gracz.vessel || gracz.championsCar) { Koniec(true); return; }
        float dt = Time.deltaTime;
        if (dt <= 0f || gracz.Wstrzymany) { ostatnia = gracz.transform.position; return; }
        Vector3 p = gracz.transform.position, f = Forward, rel = p - Center;
        float bok = Vector3.Dot(rel, Right), wzdluz = Vector3.Dot(rel, f);
        if (Mathf.Abs(bok) > beltWidth * .5f + .12f * K || wzdluz < -beltLength * .5f - .1f * K || wzdluz > beltLength * .5f || Mathf.Abs(rel.y) > .6f * K)
        { Koniec(true); return; }                                                                // zszedł z taśmy
        float krok = Vector3.Dot(p - ostatnia, f);
        float biegacz = Mathf.Max(0f, krok) / dt / K;                                              // metry na sekundę (bez K)
        // lekko w dół: kontroler postaci zostaje "na ziemi" po tym przesunięciu
        if (krok > 1e-5f && gracz.body && gracz.body.enabled) gracz.body.Move(-f * krok + Vector3.down * .02f);
        ostatnia = gracz.transform.position;
        beltSpeed = Mathf.MoveTowards(beltSpeed, Mathf.Min(biegacz, MaksPredkosc * 1.2f), Rozped * dt);
        if (beltSpeed > .05f)
        {
            seconds += dt; metres += beltSpeed * dt; kcal = metres * KcalNaMetr;
            phase = Mathf.Repeat(phase + beltSpeed * dt / Odcinek, 1f);
            beltMat.mainTextureOffset = new Vector2(0f, phase);
        }
        UpdateMonitor();
    }

    void UpdateMonitor()
    {
        if (speedText == null) return;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        Ustaw(speedText, (beltSpeed * 3.6f).ToString("0.0", inv));
        Ustaw(timeText, ((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00"));
        Ustaw(distanceText, (metres / 1000f).ToString("0.00", inv));
        Ustaw(calorieText, Mathf.RoundToInt(kcal).ToString());
        int lit = Mathf.RoundToInt(Mathf.Clamp01(beltSpeed / MaksPredkosc) * Pola);
        for (int i = 0; i < Pola; i++)
            if (segmentMats[i]) segmentMats[i].color = i < lit ? new Color(.85f, .18f, .12f) : new Color(.19f, .22f, .24f);
    }

    void Koniec(bool samZszedl)
    {
        if (aktywna != this) return;
        aktywna = null; beltSpeed = 0f; UpdateMonitor();
        if (!samZszedl && gracz && !gracz.Martwy) gracz.TravelTo(wyjscie);
        if (seconds >= 5f)
            BraxChampionsGry.Pokaz("BIEŻNIA · " + (metres / 1000f).ToString("0.00") + " km · " + ((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00") + " · " + Mathf.RoundToInt(kcal) + " kcal", 4f);
    }
}

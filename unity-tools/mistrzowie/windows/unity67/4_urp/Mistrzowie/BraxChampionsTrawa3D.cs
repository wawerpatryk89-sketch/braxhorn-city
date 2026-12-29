using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Jedna populacja Grass Bermuda 01. Każdy korzeń w danym kawałku należy do jednej
// rozłącznej puli. Odległość zmienia pokrycie źdźbeł, nigdy ich wysokość ani położenie.
// Cały kawałek (także wszystkie wysokości stoku) jest gotowy przed wejściem w zasięg.
[DefaultExecutionOrder(10000)]
public class BraxChampionsTrawa3D : MonoBehaviour
{
    public BraxChampionsTrawa3DDane dane;
    public Mesh siatka;
    public Material material;
    public float krok = .285f, zasieg = 15f, skalaMin = .85f, skalaMax = 1.2f;
    public int naKlatke = 8;
    public float zasiegMin = 7.5f;
    public int ostatnioKep, ostatnioWywolan, latekWPamieci;
    public float biezacyZasieg;
    // Zgodność z zapisami i licznikami sprzed zmiany. Parametry dawnych kopii są nieaktywne.
    public int dalekiCo = 3, horyzontCo = 9;
    public float dalekiSkala = 1.3f, horyzontSkala = 1.7f;
    public float biezacyDaleki, biezacyHoryzont;
    public int ostatnioKepDalekich, ostatnioKepHoryzontu;

    const int Pul = 6;
    // Od najrzadszej do najgęstszej. Łącznie 32/32, bez ponownego rysowania korzeni.
    static readonly float[] Udzial = { 1f, .66f, .40f, .26f, .18f, .12f };
    class Fragment
    {
        public int klucz;
        public Vector3 srodek;
        public float gotowyOd;
        public Bounds obszar;
        public Matrix4x4[] kepy;
        public readonly int[] koniec = new int[Pul];
    }
    struct Brak : System.IComparable<Brak>
    {
        public int klucz;
        public float d2;
        public int CompareTo(Brak b)
        {
            int r = d2.CompareTo(b.d2);
            return r != 0 ? r : klucz.CompareTo(b.klucz);
        }
    }
    readonly List<Brak> braki = new List<Brak>(768);
    readonly List<Fragment> gotowe = new List<Fragment>(768);
    readonly Stack<Fragment> wolne = new Stack<Fragment>(768);
    readonly List<Matrix4x4> bufor = new List<Matrix4x4>(1024);
    readonly int[] indeks = new int[Pul], ile = new int[Pul];
    readonly float[] promien2 = new float[Pul], zasieg2 = new float[Pul];
    readonly Plane[] plaszczyzny = new Plane[6];
    readonly MaterialPropertyBlock[] mpb = new MaterialPropertyBlock[Pul];
    readonly float[][] pokrycie = new float[Pul][];
    readonly Matrix4x4[][] zbior = new Matrix4x4[Pul][];
    static readonly int IdZasieg = Shader.PropertyToID("_Zasieg"), IdBlisko = Shader.PropertyToID("_Blisko");
    static readonly int IdSrodek = Shader.PropertyToID("_GrassDistanceOrigin"), IdGotowosc = Shader.PropertyToID("_Gotowosc");
    int[] pierwsza;
    Fragment[] mapa;
    Transform gracz;
    float cel = -1f, wolno, rowno, dal;
    int wyw, kep;

    void Start()
    {
        var player = FindAnyObjectByType<BraxGymPlayer>();
        if (player) gracz = player.transform;
    }

    void Awake()
    {
        if (!dane || dane.nx <= 0 || dane.nz <= 0 || dane.kawalek <= 0f || krok <= 0f) return;
        pierwsza = new int[dane.nx * dane.nz];
        mapa = new Fragment[pierwsza.Length];
        for (int i = 0; i < pierwsza.Length; i++) pierwsza[i] = -1;
        for (int l = dane.Latek - 1; l >= 0; l--) pierwsza[dane.latkaKawalek[l]] = l;
        for (int i = 0; i < Pul; i++)
        {
            mpb[i] = new MaterialPropertyBlock();
            zbior[i] = new Matrix4x4[1023];
            pokrycie[i] = new float[zbior[i].Length];
        }
    }

    float Limit()
    {
        switch (BraxGrafika.Aktualny)
        {
            case BraxGrafika.Tryb.Niska: return Mathf.Min(zasieg, 9f);
            case BraxGrafika.Tryb.Srednia: return Mathf.Min(zasieg, 12f);
            default: return BraxObrazPC.TrawaGesta(zasieg);
        }
    }

    float Horyzont()
    {
        switch (BraxGrafika.Aktualny)
        {
            case BraxGrafika.Tryb.Niska: return 36f;
            case BraxGrafika.Tryb.Srednia: return 60f;
            default: return BraxObrazPC.TrawaKoniec;
        }
    }

    void Plynnosc()
    {
        float limit = Mathf.Max(zasiegMin, Limit());
        if (cel < 0f) { cel = biezacyZasieg = limit; dal = Horyzont(); }
        float dt = Time.unscaledDeltaTime, fps = Application.targetFrameRate > 0 ? Mathf.Min(Application.targetFrameRate, 60) : 60;
        if (dt > 0f && dt < .25f)
        {
            if (dt > 1f / (fps * .87f)) { wolno += dt; rowno = 0f; }
            else if (dt < 1f / (fps * .95f)) { rowno += dt; wolno = 0f; }
            else { wolno = 0f; rowno = 0f; }
        }
        if (wolno > 2f) { cel = Mathf.Max(zasiegMin, cel - 3f); wolno = 0f; }
        if (rowno > 6f) { cel = Mathf.Min(limit, cel + 3f); rowno = 0f; }
        cel = Mathf.Min(cel, limit);
        biezacyZasieg = Mathf.MoveTowards(biezacyZasieg, cel, 1.5f * Mathf.Min(dt, .1f));
        dal = Mathf.MoveTowards(dal, Horyzont(), 6f * Mathf.Min(dt, .1f));
        biezacyHoryzont = dal;
        biezacyDaleki = Mathf.Lerp(biezacyZasieg, dal, Udzial[2]);
    }

    static int Pula(int k, int i)
    {
        uint h = BraxChampionsTrawa3DDane.Hash(unchecked((uint)k * 2654435761u + (uint)i)) & 31u;
        return h < 1u ? 0 : h < 2u ? 1 : h < 4u ? 2 : h < 8u ? 3 : h < 16u ? 4 : 5;
    }

    void Przygotuj(int k, float kaw)
    {
        var f = wolne.Count > 0 ? wolne.Pop() : new Fragment();
        f.klucz = k;
        f.gotowyOd = Time.unscaledTime;
        bufor.Clear();
        float lo = dane.latkaY[pierwsza[k]], hi = lo;
        for (int l = pierwsza[k]; l < dane.Latek && dane.latkaKawalek[l] == k; l++)
        {
            lo = Mathf.Min(lo, dane.latkaY[l]); hi = Mathf.Max(hi, dane.latkaY[l]);
            dane.Kepy(l, BraxObrazPC.Pelny ? krok * BraxObrazPC.KrokTrawy : krok, skalaMin, skalaMax, bufor);
        }
        f.srodek = new Vector3(dane.x0 + (k % dane.nx + .5f) * kaw, (lo + hi) * .5f, dane.z0 + (k / dane.nx + .5f) * kaw);
        f.obszar = new Bounds(f.srodek, new Vector3(kaw + 1.2f, hi - lo + 1.4f, kaw + 1.2f));
        if (f.kepy == null || f.kepy.Length < bufor.Count) f.kepy = new Matrix4x4[Mathf.Max(800, bufor.Count)];
        System.Array.Clear(f.koniec, 0, Pul);
        for (int i = 0; i < bufor.Count; i++) f.koniec[Pula(k, i)]++;
        for (int j = 0; j < Pul; j++)
        {
            indeks[j] = j == 0 ? 0 : f.koniec[j - 1];
            f.koniec[j] += indeks[j];
        }
        for (int i = 0; i < bufor.Count; i++) f.kepy[indeks[Pula(k, i)]++] = bufor[i];
        mapa[k] = f; gotowe.Add(f);
    }

    void Wyslij(int j, Camera cam)
    {
        if (ile[j] == 0) return;
        mpb[j].SetFloatArray(IdGotowosc, pokrycie[j]);
        Graphics.DrawMeshInstanced(siatka, 0, material, zbior[j], ile[j], mpb[j], ShadowCastingMode.Off, true, gameObject.layer, cam, LightProbeUsage.Off);
        wyw++; kep += ile[j]; ile[j] = 0;
    }

    static bool odNowa; /// <summary>dzielnica weszła albo wyszła: trawa układa się od nowa</summary>
    public static void OdNowa() => odNowa = true;
    void LateUpdate()
    {
        if (odNowa && pierwsza != null) { odNowa = false; foreach (var f in gotowe) { mapa[f.klucz] = null; if (wolne.Count < 96) wolne.Push(f); } gotowe.Clear(); }
        if (pierwsza == null || !dane || !siatka || !material) return;
        var cam = Camera.main;
        if (!cam) return;
        Plynnosc();
        Vector3 p = cam.transform.position;
        if (gracz)
        {
            Vector3 delta = gracz.position - p;
            p += delta * Mathf.Clamp01((144f - delta.sqrMagnitude) / 80f);
        }
        float kaw = dane.kawalek, pol = kaw * .5f, margines = kaw * .71f;
        // Zapasy z każdej strony, już przed obrotem kamery. Zachowaj kolejny pas przy zawracaniu.
        float r = dal + margines + 2f * kaw, zw = r + kaw;
        for (int i = gotowe.Count - 1; i >= 0; i--)
        {
            var f = gotowe[i];
            float dx = f.srodek.x - p.x, dz = f.srodek.z - p.z;
            if (dx * dx + dz * dz <= zw * zw) continue;
            mapa[f.klucz] = null;
            gotowe[i] = gotowe[gotowe.Count - 1]; gotowe.RemoveAt(gotowe.Count - 1);
            if (wolne.Count < 96) wolne.Push(f);
        }
        int ix0 = Mathf.Max(0, Mathf.FloorToInt((p.x - r - dane.x0) / kaw)), ix1 = Mathf.Min(dane.nx - 1, Mathf.FloorToInt((p.x + r - dane.x0) / kaw));
        int iz0 = Mathf.Max(0, Mathf.FloorToInt((p.z - r - dane.z0) / kaw)), iz1 = Mathf.Min(dane.nz - 1, Mathf.FloorToInt((p.z + r - dane.z0) / kaw));
        braki.Clear();
        for (int iz = iz0; iz <= iz1; iz++)
            for (int ix = ix0; ix <= ix1; ix++)
            {
                int k = iz * dane.nx + ix;
                if (pierwsza[k] < 0 || mapa[k] != null) continue;
                float dx = dane.x0 + ix * kaw + pol - p.x, dz = dane.z0 + iz * kaw + pol - p.z;
                float d2 = dx * dx + dz * dz;
                if (d2 <= r * r) braki.Add(new Brak { klucz = k, d2 = d2 });
            }
        if (braki.Count > 1) braki.Sort();
        int nowe = Mathf.Min(braki.Count, Mathf.Max(1, naKlatke));
        for (int i = 0; i < nowe; i++) Przygotuj(braki[i].klucz, kaw);
        // Read the clock once. A camera cut must not blank already prepared tiles.
        float teraz = Time.unscaledTime;
        for (int j = 0; j < Pul; j++)
        {
            float koniec = Mathf.Lerp(biezacyZasieg, dal, Udzial[j]);
            float poczatek = biezacyZasieg + (koniec - biezacyZasieg) * (.38f - .07f * j);
            zasieg2[j] = koniec * koniec;
            promien2[j] = (koniec + margines) * (koniec + margines);
            mpb[j].SetVector(IdSrodek, new Vector4(p.x, p.y, p.z, 1f));
            mpb[j].SetFloat(IdZasieg, koniec); mpb[j].SetFloat(IdBlisko, poczatek);
        }
        GeometryUtility.CalculateFrustumPlanes(cam, plaszczyzny);
        kep = wyw = 0;
        foreach (var f in gotowe)
        {
            float dx = f.srodek.x - p.x, dz = f.srodek.z - p.z, d2 = dx * dx + dz * dz;
            if (d2 > promien2[0] || !GeometryUtility.TestPlanesAABB(plaszczyzny, f.obszar)) continue;
            // A late tile gets its own 0.5 s fade, including tiles recycled from the pool.
            float start = Mathf.Clamp01((teraz - f.gotowyOd) * 2f);
            float gotowosc = start * start * (3f - 2f * start);
            if (gotowosc <= 0f) continue;
            for (int j = 0; j < Pul && d2 <= promien2[j]; j++)
            {
                int a = j == 0 ? 0 : f.koniec[j - 1];
                // Nie przesyłaj na GPU źdźbeł o zerowym pokryciu na dalszym brzegu kafla.
                for (; a < f.koniec[j]; a++)
                {
                    float x = f.kepy[a].m03 - p.x, y = f.kepy[a].m13 - p.y, z = f.kepy[a].m23 - p.z;
                    if (x * x + y * y + z * z >= zasieg2[j]) continue;
                    pokrycie[j][ile[j]] = gotowosc;
                    zbior[j][ile[j]++] = f.kepy[a];
                    if (ile[j] == zbior[j].Length) Wyslij(j, cam);
                }
            }
        }
        for (int j = 0; j < Pul; j++) Wyslij(j, cam);
        ostatnioKep = kep; ostatnioKepDalekich = ostatnioKepHoryzontu = 0;
        ostatnioWywolan = wyw; latekWPamieci = gotowe.Count;
    }
}

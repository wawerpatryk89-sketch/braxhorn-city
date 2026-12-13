using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// R1. Każdy korzeń BTM1 należy do jednej z trzech grup. Z daleka zostaje
// co dziewiąty, bez drugiej kopii w tym samym miejscu i bez zmiany obrotu.
[DefaultExecutionOrder(10000)]
public class BraxClaudeTrawaMaskaRys : MonoBehaviour
{
    public BraxClaudeTrawaMaska maska;
    public Mesh siatka;
    public Material material;
    public float kawalek = 8f, zasieg = 15f, zwolnijPo = 16f;
    public int ostatnioKep, kawalkowWPamieci, ostatnioWywolan;
    public float biezacyZasieg, biezacyHoryzont;

    sealed class Grupa
    {
        public readonly Dictionary<long, Matrix4x4[]> pola = new Dictionary<long, Matrix4x4[]>();
        public readonly MaterialPropertyBlock parametry = new MaterialPropertyBlock();
    }
    Grupa[] grupy;
    readonly List<long> doUsuniecia = new List<long>();
    readonly Plane[] plaszczyzny = new Plane[6];
    readonly Matrix4x4[] zbior = new Matrix4x4[1023];
    readonly Matrix4x4[] robocze = new Matrix4x4[1024];
    Transform gracz;
    float cel, wolno, rowno;
    static readonly int Strefa = Shader.PropertyToID("_R1Strefa");
    static readonly int Srodek = Shader.PropertyToID("_R1Srodek");

    void Start()
    {
        grupy = new[] { new Grupa(), new Grupa(), new Grupa() };
        var player = FindAnyObjectByType<BraxGymPlayer>();
        if (player) gracz = player.transform;
    }

    static uint Los(uint x)
    {
        unchecked
        {
            x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu;
            return x ^ (x >> 16);
        }
    }

    Matrix4x4[] Policz(int cx, int cz, int grupa)
    {
        int n = Mathf.Clamp(Mathf.RoundToInt(kawalek * Mathf.Sqrt(maska.gestosc)), 1, 32);
        float krok = kawalek / n;
        uint seed = Los(unchecked((uint)cx * 73856093u ^ (uint)cz * 19349663u));
        int ile = 0;
        // Indeksy w grupach 6:2:1. Przesunięcie zmienne dla każdego pola.
        int start = (int)(seed % 9u);
        for (int k = grupa == 2 ? start : 0; k < n * n; k += grupa == 2 ? 9 : 1)
        {
            int reszta = (k + 9 - start) % 9;
            if (grupa == 0 && reszta % 3 == 0 || grupa == 1 && (reszta == 0 || reszta % 3 != 0)) continue;
            uint h = Los(unchecked(seed + (uint)k * 747796405u));
            float x = cx * kawalek + (k % n + ((h & 1023u) + .5f) / 1024f) * krok;
            float z = cz * kawalek + (k / n + (((h >> 10) & 1023u) + .5f) / 1024f) * krok;
            if (!maska.Trawa(x, z)) continue;
            uint h2 = Los(h ^ 0x9e3779b9u);
            float yaw = (h2 & 1023u) * (360f / 1024f);
            float skala = maska.wysokoscKepy * (.85f + ((h2 >> 10) & 1023u) * (.35f / 1023f));
            float tx = ((h >> 20) & 63u) * (10f / 63f) - 5f;
            float tz = ((h2 >> 25) & 63u) * (10f / 63f) - 5f;
            robocze[ile++] = Matrix4x4.TRS(new Vector3(x, maska.y - .01f, z),
                Quaternion.Euler(tx, yaw, tz), Vector3.one * skala);
        }
        if (ile == 0) return System.Array.Empty<Matrix4x4>();
        var wynik = new Matrix4x4[ile];
        System.Array.Copy(robocze, wynik, ile);
        return wynik;
    }

    void Plynnosc(float limit)
    {
        if (cel <= 0f) cel = biezacyZasieg = limit;
        float dt = Time.unscaledDeltaTime;
        float fps = Application.targetFrameRate > 0 ? Mathf.Min(Application.targetFrameRate, 60) : 60;
        if (dt > 0f && dt < .25f)
        {
            wolno = dt > 1f / (.87f * fps) ? wolno + dt : 0f;
            rowno = dt < 1f / (.95f * fps) ? rowno + dt : 0f;
            if (wolno > 2f) { cel = Mathf.Max(7.5f, cel - 3f); wolno = 0f; }
            if (rowno > 6f) { cel += 3f; rowno = 0f; }
        }
        cel = Mathf.Min(cel, limit);
        biezacyZasieg = Mathf.MoveTowards(biezacyZasieg, cel, 1.5f * Mathf.Min(dt, .1f));
    }

    void Rysuj(Camera cam, Grupa g, int ile)
    {
        if (ile == 0) return;
        Graphics.DrawMeshInstanced(siatka, 0, material, zbior, ile, g.parametry,
            ShadowCastingMode.Off, true, gameObject.layer, cam, LightProbeUsage.Off);
        ostatnioKep += ile;
        ostatnioWywolan++;
    }

    void Warstwa(Camera cam, Vector3 p, int grupa, float pelna, float koniec, int budzet)
    {
        var g = grupy[grupa];
        g.parametry.SetVector(Srodek, new Vector4(p.x, p.y, p.z, 1f));
        g.parametry.SetVector(Strefa, new Vector4(pelna, koniec, grupa, 1f));
        float r = koniec + kawalek * .71f;
        float dy = maska.y - .01f - p.y;
        float zw = r + zwolnijPo;
        doUsuniecia.Clear();
        foreach (var kv in g.pola)
        {
            float dx = ((int)(kv.Key >> 32) + .5f) * kawalek - p.x;
            float dz = (unchecked((int)kv.Key) + .5f) * kawalek - p.z;
            if (dx * dx + dz * dz + dy * dy > zw * zw) doUsuniecia.Add(kv.Key);
        }
        foreach (var k in doUsuniecia) g.pola.Remove(k);
        int cx0 = Mathf.FloorToInt(p.x / kawalek), cz0 = Mathf.FloorToInt(p.z / kawalek);
        int promien = Mathf.CeilToInt(koniec / kawalek), ile = 0;
        // Przy teleportacji najpierw okolica gracza. Przy obrocie kamery pola
        // za plecami są już obliczone, do GPU idzie tylko to, co widać.
        for (int j = 0; j <= promien; j++)
            for (int dz = -j; dz <= j; dz++)
                for (int dx = -j; dx <= j; dx += Mathf.Abs(dz) == j ? 1 : 2 * j)
                {
                    int cx = cx0 + dx, cz = cz0 + dz;
                    float x = (cx + .5f) * kawalek, z = (cz + .5f) * kawalek;
                    if ((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z) + dy * dy > r * r) continue;
                    if (x + kawalek * .5f < maska.poczatek.x || z + kawalek * .5f < maska.poczatek.y ||
                        x - kawalek * .5f > maska.poczatek.x + maska.szer * maska.krok ||
                        z - kawalek * .5f > maska.poczatek.y + maska.wys * maska.krok) continue;
                    long key = ((long)cx << 32) ^ (uint)cz;
                    if (!g.pola.TryGetValue(key, out var pole))
                    {
                        if (budzet <= 0) continue;
                        budzet--;
                        g.pola.Add(key, pole = Policz(cx, cz, grupa));
                    }
                    if (pole.Length == 0) continue;
                    var b = new Bounds(new Vector3(x, maska.y + .25f, z), new Vector3(kawalek + 1.6f, 1.3f, kawalek + 1.6f));
                    if (!GeometryUtility.TestPlanesAABB(plaszczyzny, b)) continue;
                    if (ile + pole.Length > zbior.Length) { Rysuj(cam, g, ile); ile = 0; }
                    System.Array.Copy(pole, 0, zbior, ile, pole.Length);
                    ile += pole.Length;
                }
        Rysuj(cam, g, ile);
        kawalkowWPamieci += g.pola.Count;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam || !maska || !siatka || !material || !SystemInfo.supportsInstancing || kawalek <= 0f) return;
        GeometryUtility.CalculateFrustumPlanes(cam, plaszczyzny);
        var p = cam.transform.position;
        if (gracz && (gracz.position - p).sqrMagnitude < 144f) p = gracz.position;
        bool niski = BraxGrafika.Aktualny == BraxGrafika.Tryb.Niska;
        bool sredni = BraxGrafika.Aktualny == BraxGrafika.Tryb.Srednia;
        float limit = Mathf.Min(zasieg, niski ? 9f : sredni ? 12f : 15f);
        Plynnosc(limit);
        float daleki = niski ? biezacyZasieg : limit * (sredni ? 2f : 2.4f);
        biezacyHoryzont = niski ? biezacyZasieg : limit * (sredni ? 5f : 6f);
        ostatnioKep = kawalkowWPamieci = ostatnioWywolan = 0;
        Warstwa(cam, p, 0, biezacyZasieg * .47f, biezacyZasieg, 8);
        Warstwa(cam, p, 1, daleki * .6f, daleki, 6);
        Warstwa(cam, p, 2, biezacyHoryzont * .6f, biezacyHoryzont, 12);
    }
}

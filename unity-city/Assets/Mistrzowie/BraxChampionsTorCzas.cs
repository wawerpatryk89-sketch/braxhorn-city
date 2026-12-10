using UnityEngine;

// THE QUAD TRACK'S LAP TIMER (owner 24.11.2026 11:45: "dobry zrobić tor ... górki, pagórki, wyskoki, coś fajnego"). The track's
// centre line (world, every 5 m, from the finish line on) is written by the builder (BraxChampionsTorKladow); the ridden quad's
// place on it is followed from where it was (never jumping to a section beside it), and a lap counts when the quad crosses the
// line having passed 90 % of the track in order - a short cut through the infield is no lap. The best lap stays on the phone
// (PlayerPrefs, a per-player convenience), every lap goes to the TOP 10 board's list (BraxChampionsWynikiKladow).
// 9.12 the way back (owner 11:28 "jak się wypadnie z toru, to potem chyba nie wiadomo, w którą stronę jechać"; 12:15 "rób dalej,
// rób jak najlepiej"): riding against the track's way on it for 1.2 s - PodPrad (the quad's HUD: "POD PRĄD! ZAWRÓĆ"); off the
// track for 2 s (up to a minute: then it was left on purpose - the paddock, the road), or against its way for 3 s - ProsiPowrotu (the HUD's "WRÓĆ NA TOR"): WrocNaTor puts the quad back on the
// centre line 5 m before where it was last on the track riding its way, facing the way, at rest (as the rivals come back).
// Where it was: followed along the line (a part of the loop the quad reached across the infield counts after 3 s of riding
// it the right way - the lap check's 90 % still sees the cut).
[DisallowMultipleComponent]
public sealed class BraxChampionsTorCzas : MonoBehaviour
{
    public Vector3[] punkty = new Vector3[0];    // the centre line, world, every ~5 m, index 0 on the finish line
    public float polSzerokosci = 5f;             // half the track's width + its shoulder, world
    public Vector3 PunktStartu => punkty.Length > 0 ? punkty[0] + Vector3.up * 1.5f : transform.position;

    public float Biezace => jedzie ? Time.time - startOkr : 0f;
    public float Najlepsze { get; private set; }
    public float Ostatnie { get; private set; }
    public string Komunikat { get; private set; } = "";
    public float KomunikatDo { get; private set; }

    const string Klucz = "BRAX_TOR_KLADOW_NAJLEPSZE";
    BraxChampionsKlad jedzie;
    int indeks = -1, zaliczone; float startOkr; bool liczy;
    public bool Jedzie => jedzie;                // (10.12 the commentator: someone rides the track)
    public bool PodPrad => jedzie && przeciw > 1.2f;
    public bool ProsiPowrotu => jedzie && ostatni >= 0 && ((poza > 2f && poza < 60f) || przeciw > 3f);   // (a minute off it: left on purpose)
    float przeciw, poza, zgodnie; int ostatni = -1; Vector3 bylo;
    bool[] odwiedzone = new bool[0];

    void Awake() { try { Najlepsze = PlayerPrefs.GetFloat(Klucz, 0f); } catch { Najlepsze = 0f; } }

    public void Zacznij(BraxChampionsKlad k)
    {
        jedzie = k; indeks = Najblizszy(k.transform.position, -1); liczy = false; zaliczone = 0;
        bylo = k.transform.position; ostatni = -1; przeciw = poza = zgodnie = 0f;
        if (odwiedzone.Length != punkty.Length) odwiedzone = new bool[punkty.Length];
        Pokaz("TOR BRAXHORN · PRZEJEDŹ METĘ, BY ZACZĄĆ", 3f);
    }
    public void Zakoncz(BraxChampionsKlad k) { if (jedzie == k) { jedzie = null; liczy = false; } }

    void Pokaz(string t, float s) { Komunikat = t; KomunikatDo = Time.time + s; }

    // the nearest centre-line point: anywhere (from -1), or along the track from the last one
    int Najblizszy(Vector3 p, int od)
    {
        int best = -1; float bd = float.MaxValue, n = punkty.Length;
        if (n == 0) return -1;
        if (od < 0)
        {
            for (int i = 0; i < n; i++) { float d = (punkty[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }
        for (int k = -6; k <= 12; k++)
        {
            int i = ((od + k) % (int)n + (int)n) % (int)n;
            float d = (punkty[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; }
        }
        return best;
    }

    void Update()
    {
        if (!jedzie || punkty.Length < 10) return;
        var p = jedzie.transform.position;
        int i = Najblizszy(p, indeks < 0 ? -1 : indeks);
        // off the track (cut across, or pushed off it): found again from anywhere
        if ((punkty[i] - p).sqrMagnitude > (polSzerokosci * 4f) * (polSzerokosci * 4f)) i = Najblizszy(p, -1);
        int n = punkty.Length;
        Kierunek(p, i, n);
        if (indeks >= 0 && i != indeks)
        {
            bool przezMete = indeks > n - 8 && i < 8;                                  // forward over the line
            if (przezMete)
            {
                if (liczy && zaliczone >= n * .9f)
                {
                    float t = Time.time - startOkr; Ostatnie = t;
                    bool rekord = Najlepsze <= 0f || t < Najlepsze;
                    if (rekord) { Najlepsze = t; try { PlayerPrefs.SetFloat(Klucz, t); PlayerPrefs.Save(); } catch { } }
                    int top = BraxChampionsWynikiKladow.Dodaj(BraxChampionsWynikiKladow.Rodzaj.Okrazenie, t, BraxChampionsWynikiKladow.Gracz, BraxChampionsWynikiKladow.Kolor(jedzie));   // the TOP 10 board
                    Pokaz((rekord ? "NOWY REKORD! " : "OKRĄŻENIE ") + Czas(t) + (top > 0 ? " · TOP 10: " + top + "." : ""), 4f);
                    Debug.Log("BRAX_TOR_KLADOW lap=" + t.ToString("F2") + " best=" + Najlepsze.ToString("F2"));
                }
                else if (!liczy) Pokaz("START! JEDŹ!", 2f);
                liczy = true; startOkr = Time.time; zaliczone = 0;
                for (int k = 0; k < odwiedzone.Length; k++) odwiedzone[k] = false;
            }
            if (liczy && !odwiedzone[i]) { odwiedzone[i] = true; zaliczone++; }
        }
        indeks = i;
    }

    /// <summary>On the track (within its half width and shoulder of the line) or off it; its way or against it.</summary>
    void Kierunek(Vector3 p, int i, int n)
    {
        float dt = Time.deltaTime; var ruch = p - bylo; bylo = p; ruch.y = 0f;
        if (OdLinii(p, i, n) > polSzerokosci) { poza += dt; przeciw = Mathf.Max(0f, przeciw - 2f * dt); return; }
        poza = 0f;
        var t = punkty[(i + 1) % n] - punkty[i]; t.y = 0f;
        float v = dt > 0f ? ruch.magnitude / dt : 0f;
        bool wstecz = v > 1.5f && Vector3.Dot(ruch.normalized, t.normalized) < -.5f;
        przeciw = wstecz ? przeciw + dt : Mathf.Max(0f, przeciw - 2f * dt);
        if (wstecz || v <= 1.5f) return;
        bool dalej = ostatni < 0 || (i - ostatni + n) % n <= 12;              // on along the loop (not a part reached across)
        zgodnie = dalej ? 0f : zgodnie + dt;
        if (dalej || zgodnie > 3f) { ostatni = i; zgodnie = 0f; }
    }
    /// <summary>How far p is off the line (its two pieces about point i, flat).</summary>
    float OdLinii(Vector3 p, int i, int n)
    {
        float Odc(Vector3 a, Vector3 b)
        {
            a.y = b.y = p.y = 0f; var ab = b - a; float l = ab.sqrMagnitude;
            float t = l > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l) : 0f;
            return (a + ab * t - p).magnitude;
        }
        return Mathf.Min(Odc(punkty[(i - 1 + n) % n], punkty[i]), Odc(punkty[i], punkty[(i + 1) % n]));
    }
    /// <summary>WRÓĆ NA TOR: back on the line 5 m before where it was last on the track riding its way, facing the way.</summary>
    public void WrocNaTor(BraxChampionsKlad k)
    {
        if (k != jedzie || ostatni < 0 || punkty.Length < 10) return;
        int n = punkty.Length, j = (ostatni - 1 + n) % n;
        var kier = punkty[(j + 1) % n] - punkty[j]; kier.y = 0f;
        k.Ustaw(punkty[j] + Vector3.up * 1.5f, Quaternion.LookRotation(kier.normalized, Vector3.up), Vector3.zero);
        indeks = j; bylo = punkty[j]; przeciw = poza = zgodnie = 0f;
        Pokaz("Z POWROTEM NA TORZE · JEDŹ ZA STRZAŁKAMI", 2.5f);
        Debug.Log("BRAX_TOR_KLADOW wroc_na_tor punkt=" + j);
    }

    public static string Czas(float t)
    {
        if (t <= 0f) return "0:00.0";
        int m = (int)(t / 60f); float s = t - m * 60f;
        return m + ":" + s.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);
    }
}

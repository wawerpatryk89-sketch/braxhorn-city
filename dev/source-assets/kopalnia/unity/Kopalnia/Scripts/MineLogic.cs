using System;

namespace Kopalnia
{
    public enum EtapKolejki { Zaladunek, DoWysypu, Wysyp, DoPrzodka }

    /// <summary>
    /// Kolejka: lokomotywa i trzy wózki na prostym torze między przodkiem a wysypem. Czysty C#, metry, sekundy, stopnie i tony.
    /// Y to położenie środka lokomotywy wzdłuż toru (rośnie w stronę przodka), wózki stoją za nią od strony przodka.
    /// </summary>
    public sealed class Kolejka
    {
        public const float DoPierwszego = 2.62f, Rozstaw = 2.14f, MaxPrzechyl = 88f;
        public float przodekY = 55.6f, wysypY = 21.8f, predkosc = 2.6f, przyspieszenie = .45f, tonNaWozek = 1.2f, czasZaladunku = 9f;
        public readonly float[] Ladunek, Przechyl; public float Y, V; public EtapKolejki Etap { get; private set; } public int Wozek { get; private set; }
        /// <summary>Ile ton na sekundę wypada teraz z wanny do zasypu.</summary>
        public float Wysypuje { get; private set; }
        /// <summary>Leci węgiel z leja do wózka.</summary>
        public bool Laduje { get; private set; }
        public bool Stoi { get { return Math.Abs(V) < .01f; } }
        public event Action<EtapKolejki, int> Zmiana;
        float czekaj; bool wraca;

        public Kolejka(int wozki) { Ladunek = new float[wozki]; Przechyl = new float[wozki]; Y = Cel(przodekY, 0); czekaj = 2f; }
        /// <summary>Gdzie ma stanąć lokomotywa, żeby wózek i był w punkcie y.</summary>
        public float Cel(float y, int i) { return y - DoPierwszego - i * Rozstaw; }
        public float WozekY(int i) { return Y + DoPierwszego + i * Rozstaw; }

        /// <param name="wolne">ile ton zmieści się jeszcze w zasypie</param>
        /// <param name="prad">bez prądu kolejka staje i nic się nie sypie</param>
        /// <param name="droga">false: ktoś stoi na torze</param>
        public void Krok(float dt, float wolne, bool prad, bool droga)
        {
            Wysypuje = 0f; Laduje = false; if (!prad) { V = Do(V, 0f, przyspieszenie * 3f * dt); Y += V * dt; return; }
            switch (Etap)
            {
                case EtapKolejki.Zaladunek:
                    if (!Jedz(Cel(przodekY, Wozek), dt, .7f, droga)) break; if ((czekaj -= dt) > 0f) break;
                    if (Ladunek[Wozek] < 1f) { Laduje = true; Ladunek[Wozek] = Math.Min(1f, Ladunek[Wozek] + dt / czasZaladunku); if (Ladunek[Wozek] >= 1f) czekaj = 1.4f; break; }
                    if (++Wozek < Ladunek.Length) { czekaj = 1.2f; Glos(); } else { Wozek = 0; Ustaw(EtapKolejki.DoWysypu, 2f); } break;
                case EtapKolejki.DoWysypu: if ((czekaj -= dt) <= 0f && Jedz(Cel(wysypY, 0), dt, predkosc, droga)) Ustaw(EtapKolejki.Wysyp, 1.2f); break;
                case EtapKolejki.Wysyp:
                    if (!Jedz(Cel(wysypY, Wozek), dt, .7f, droga)) break; if ((czekaj -= dt) > 0f) break;
                    if (!wraca)
                    {
                        float pelny = Ladunek[Wozek]; if (pelny > 0f && Przechyl[Wozek] < 1f && wolne < tonNaWozek * .9f) break;      // zasyp pełny: czekaj, aż przenośnik zrobi miejsce
                        Przechyl[Wozek] = Do(Przechyl[Wozek], MaxPrzechyl, 26f * dt);
                        if (Przechyl[Wozek] > 38f && pelny > 0f) { float d = Math.Min(pelny, dt / 2.4f * Math.Min(1f, (Przechyl[Wozek] - 38f) / 30f)); Ladunek[Wozek] -= d; if (Ladunek[Wozek] < .004f) Ladunek[Wozek] = 0f; Wysypuje = d * tonNaWozek / dt; }
                        if (Ladunek[Wozek] <= 0f && Przechyl[Wozek] >= MaxPrzechyl) { wraca = true; czekaj = .8f; }
                    }
                    else
                    {
                        Przechyl[Wozek] = Do(Przechyl[Wozek], 0f, 34f * dt); if (Przechyl[Wozek] > 0f) break; wraca = false; czekaj = .9f;
                        if (++Wozek < Ladunek.Length) Glos(); else { Wozek = 0; Ustaw(EtapKolejki.DoPrzodka, 1.5f); }
                    }
                    break;
                case EtapKolejki.DoPrzodka: if ((czekaj -= dt) <= 0f && Jedz(Cel(przodekY, 0), dt, predkosc, droga)) Ustaw(EtapKolejki.Zaladunek, 1.6f); break;
            }
        }

        void Ustaw(EtapKolejki e, float t) { Etap = e; czekaj = t; Glos(); }
        void Glos() { var z = Zmiana; if (z != null) z(Etap, Wozek); }

        /// <summary>Jazda z rozpędzaniem i hamowaniem dokładnie na punkt. True, gdy stoi na miejscu.</summary>
        bool Jedz(float cel, float dt, float vmax, bool droga)
        {
            float d = cel - Y; if (Math.Abs(d) < .004f && Math.Abs(V) < .08f) { Y = cel; V = 0f; return true; }
            float ham = przyspieszenie * .9f, want = droga ? Math.Sign(d) * Math.Min(vmax, (float)Math.Sqrt(2f * ham * Math.Abs(d)) + .015f) : 0f; V = Do(V, want, (droga ? przyspieszenie * (Math.Abs(want) < Math.Abs(V) ? 1.6f : 1f) : 2.2f) * dt);
            float step = V * dt; if (Math.Abs(step) > Math.Abs(d) && Math.Sign(step) == Math.Sign(d)) step = d; Y += step; return false;
        }

        internal static float Do(float a, float b, float d) { return Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d; }
    }

    /// <summary>
    /// Droga węgla: zasyp przy torze, przenośnik zgrzebłowy, taśma na powierzchnię, silos, ciężarówka. Bilans ton zawsze się zgadza.
    /// Taśma jest cały czas zasypana. Staje, gdy silos jest pełny albo zasyp pusty, więc węgiel nigdzie nie pojawia się z niczego.
    /// </summary>
    public sealed class TorWegla
    {
        public float zasypMax = 3.8f, silosMax = 90f, wydajnosc = .11f, predkoscTasmy = 1.6f, predkoscZgrzebla = .55f;
        public float Zasyp, Silos, Suma; public float Bieg { get; private set; }           // Bieg 0..1: rozpęd taśmy
        public float DrogaTasmy { get; private set; } public float DrogaZgrzebla { get; private set; }
        public bool Pracuje { get; private set; } bool pelny, pusty = true;
        public void Krok(float dt, float zWozka, bool prad)
        {
            Zasyp += zWozka * dt; Suma += zWozka * dt;
            if (Silos >= silosMax - .01f) pelny = true; else if (Silos < silosMax - 2f) pelny = false; if (Zasyp <= .02f) pusty = true; else if (Zasyp > .5f) pusty = false;      // bez ciągłego włączania i wyłączania
            Pracuje = prad && !pelny && !pusty; Bieg = Kolejka.Do(Bieg, Pracuje ? 1f : 0f, dt * (Pracuje ? .35f : .6f));
            float d = Math.Min(Math.Min(wydajnosc * Bieg * dt, Zasyp), silosMax - Silos); if (d > 0f) { Zasyp -= d; Silos += d; }
            DrogaTasmy = (DrogaTasmy + predkoscTasmy * Bieg * dt) % 3600f; DrogaZgrzebla = (DrogaZgrzebla + predkoscZgrzebla * Bieg * dt) % 3600f;
        }
        /// <summary>Zabiera z silosu najwyżej tyle ton. Zwraca, ile wyszło.</summary>
        public float Pobierz(float ton) { float d = Math.Max(0f, Math.Min(ton, Silos)); Silos -= d; return d; }
    }

    /// <summary>Wyciąg szybowy: rusza dopiero przy zamkniętych bramach, zwalnia przed poziomem, staje równo.</summary>
    public sealed class Wyciag
    {
        public float dol = -14.94f, gora = .06f, vmax = 3.4f, a = .8f; public float Y, V; public bool NaGorze { get; private set; } = true;
        /// <summary>0 zamknięta, 1 otwarta: [0] dół, [1] góra.</summary>
        public readonly float[] Brama = { 0f, 1f }; public bool Jedzie { get; private set; } float zwloka; bool start;
        public event Action Ruszyl, Stanal; public event Action<int, bool> BramaRusza;
        public Wyciag() { Y = gora; }
        public bool Gotowy { get { return !Jedzie && !start; } }
        public bool Jedz(bool doGory) { if (!Gotowy || doGory == NaGorze) return false; start = true; zwloka = 1.3f; var r = BramaRusza; if (r != null) r(NaGorze ? 1 : 0, false); return true; }
        public void Krok(float dt, bool prad, bool wolnaBrama)
        {
            if (start)
            {
                int i = NaGorze ? 1 : 0; if (wolnaBrama || Brama[i] < .25f) Brama[i] = Kolejka.Do(Brama[i], 0f, dt * .7f); else if (Brama[i] < 1f) Brama[i] = Kolejka.Do(Brama[i], 1f, dt * .7f);      // ktoś stoi w bramie
                if (Brama[i] <= 0f && prad && (zwloka -= dt) <= 0f) { start = false; Jedzie = true; NaGorze = !NaGorze; var r = Ruszyl; if (r != null) r(); }
                return;
            }
            if (Jedzie)
            {
                float cel = NaGorze ? gora : dol, d = cel - Y; if (Math.Abs(d) < .003f && Math.Abs(V) < .1f) { Y = cel; V = 0f; Jedzie = false; var s = Stanal; if (s != null) s(); var b = BramaRusza; if (b != null) b(NaGorze ? 1 : 0, true); return; }
                float want = prad ? Math.Sign(d) * Math.Min(vmax, (float)Math.Sqrt(2f * a * .85f * Math.Abs(d)) + .012f) : 0f; V = Kolejka.Do(V, want, a * (Math.Abs(want) < Math.Abs(V) ? 1.5f : 1f) * dt); float step = V * dt; if (Math.Abs(step) > Math.Abs(d) && Math.Sign(step) == Math.Sign(d)) step = d; Y += step; return;
            }
            int k = NaGorze ? 1 : 0; Brama[k] = Kolejka.Do(Brama[k], 1f, dt * .7f); Brama[1 - k] = Kolejka.Do(Brama[1 - k], 0f, dt * .7f);
        }
    }

    /// <summary>Spadające bryły. Sypią się z prostokąta u góry na poziom podłoża i znikają w usypie. Bez alokacji w trakcie gry.</summary>
    public sealed class SypkiStrumien
    {
        public struct Bryla { public float x, y, z, vx, vy, vz, size, rot, spin, ax, ay, az, rest; public bool live; }
        public readonly Bryla[] B; public int Live { get; private set; } uint rng; float carry; int next;
        public SypkiStrumien(int n, uint seed) { B = new Bryla[n]; rng = seed * 2654435761u | 1u; }
        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFFFF) / 16777216f; }
        /// <param name="sx">połowa szerokości strumienia w x</param>
        /// <param name="sz">połowa szerokości strumienia w z</param>
        /// <param name="vx">prędkość początkowa w bok</param>
        /// <param name="dno">o ile niżej (ujemne) leży węgiel</param>
        public void Krok(float dt, float ile, float sx, float sz, float vx, float vz, float dno, float max)
        {
            carry += ile * dt;
            while (carry >= 1f)
            {
                carry -= 1f; next = (next + 1) % B.Length; if (B[next].live) continue; float a = R() * 2f - 1f, b = R() * 2f - 1f, c = R() * 2f - 1f, l = (float)Math.Sqrt(a * a + b * b + c * c) + 1e-3f, q = R();
                B[next] = new Bryla { live = true, x = (R() * 2f - 1f) * sx, z = (R() * 2f - 1f) * sz, y = (R() - .5f) * .15f, vx = vx * (.6f + .8f * R()) + (R() - .5f) * .3f, vz = vz * (.6f + .8f * R()) + (R() - .5f) * .3f, vy = -.4f - R() * .6f, size = max * (.28f + .72f * q * q), rot = R() * 6.28f, spin = (R() - .5f) * 12f, ax = a / l, ay = b / l, az = c / l };
            }
            Live = 0;
            for (int i = 0; i < B.Length; i++)
            {
                if (!B[i].live) continue; Live++; Bryla p = B[i];
                if (p.rest > 0f) { p.rest -= dt; p.y -= dt * .25f; if (p.rest <= 0f) p.live = false; B[i] = p; continue; }
                p.vy -= 9.81f * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt; p.rot += p.spin * dt;
                if (p.y <= dno + p.size * .3f) { p.y = dno + p.size * .3f; if (p.vy < -2f && p.size > max * .5f) { p.vy *= -.16f; p.vx *= .4f; p.vz *= .4f; } else { p.rest = .25f + .35f * R(); p.vx = p.vy = p.vz = 0f; } }
                B[i] = p;
            }
        }
    }

    /// <summary>Łamana w trzech wymiarach (przenośnik zgrzebłowy): punkt i kierunek po drodze s.</summary>
    public sealed class Lamana
    {
        readonly float[] p; readonly float[] l; public float Dlugosc { get; private set; }
        public Lamana(params float[] xyz) { p = xyz; int n = xyz.Length / 3; l = new float[n]; for (int i = 1; i < n; i++) { float dx = p[3 * i] - p[3 * i - 3], dy = p[3 * i + 1] - p[3 * i - 2], dz = p[3 * i + 2] - p[3 * i - 1]; l[i] = l[i - 1] + (float)Math.Sqrt(dx * dx + dy * dy + dz * dz); } Dlugosc = l[n - 1]; }
        public void W(float s, out float x, out float y, out float z, out float dx, out float dy, out float dz)
        {
            int i = 1; while (i < l.Length - 1 && s > l[i]) i++; float t = (s - l[i - 1]) / (l[i] - l[i - 1]); dx = p[3 * i] - p[3 * i - 3]; dy = p[3 * i + 1] - p[3 * i - 2]; dz = p[3 * i + 2] - p[3 * i - 1];
            x = p[3 * i - 3] + dx * t; y = p[3 * i - 2] + dy * t; z = p[3 * i - 1] + dz * t; float k = l[i] - l[i - 1]; dx /= k; dy /= k; dz /= k;
        }
    }
}

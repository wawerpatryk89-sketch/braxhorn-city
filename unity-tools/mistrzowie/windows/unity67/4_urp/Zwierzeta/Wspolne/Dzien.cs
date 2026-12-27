// DZIEN Z ZYCIA (wlasciciel, 26.12.2026, 23:52: "kazde jedno zwierze ma swoj charakter, wie, co ma robic, i to nie krotki, tylko dlugi"; 23:53: "gdy drugi tygrys chce sie z nim bawic, to on sie z nim bawi... zeby nie bylo monotonii").
// Kazdy gatunek ma wlasny plik ze scenami (np. TygrysDzien.cs). Scena to kilka-kilkanascie krokow po kolei: dojsc, powachac, polozyc sie, zaprosic drugiego. O tym, ktora scena teraz, decyduje pora dnia, glod, pragnienie, sen,
// usposobienie tej jednej sztuki i to, co robila ostatnio. Kazda sztuka ma stale usposobienie: ta sama bedzie jutro tak samo odwazna albo leniwa.
using System; using System.Collections; using System.Collections.Generic; using UnityEngine; using Random = UnityEngine.Random;

public abstract class Dzien
{
    public struct Sc { public string n; public float waga, przerwa; public Func<IEnumerator> f; public Sc(string nazwa, float w, float p, Func<IEnumerator> co) { n = nazwa; waga = w; przerwa = p; f = co; } }
    protected readonly Zwierze z; protected readonly Charakter m; public readonly float odwazny, leniwy, ciekawski, wesoly, gadula; public string scena = "";
    readonly Stack<IEnumerator> stos = new Stack<IEnumerator>(); Func<bool> czeka; float odKroku, nast; readonly Dictionary<string, float> kiedy = new Dictionary<string, float>(); string ostatnia = "", przedostatnia = "";
    protected Dzien(Zwierze kto, Charakter mozg)
    {
        z = kto; m = mozg; int h = 17; var ro = kto.transform.parent; foreach (char c in kto.GetType().Name + (ro ? ro.name + ro.childCount : kto.transform.position.ToString())) h = h * 31 + c; /* przy narodzinach wszystkie sztuki nazywaja sie jeszcze tak samo: rozni je kolejnosc w stadzie */ var r = new System.Random(h); odwazny = (float)r.NextDouble(); leniwy = (float)r.NextDouble(); ciekawski = (float)r.NextDouble(); wesoly = .25f + .75f * (float)r.NextDouble(); gadula = (float)r.NextDouble();
    }
    protected abstract IEnumerable<Sc> Sceny(float h);
    /// <summary>gatunek zyje stadem: stado nadal wedruje i chodzi do wody, a sceny dzieja sie w przerwach</summary>
    public virtual bool WStadzie { get { return false; } }
    public string Opis { get { return (scena == "" ? "mysli" : scena) + " (odwaga " + odwazny.ToString("F1") + ", lenistwo " + leniwy.ToString("F1") + ", wesolosc " + wesoly.ToString("F1") + ")"; } }
    public void Przerwij() { if (stos.Count == 0 && gospodarz == null) return; stos.Clear(); czeka = null; scena = ""; if (z.postawa) z.postawa.Zeruj(); if (gosc != null) { var g = gosc; gosc = null; g.gospodarz = null; g.Przerwij(); } if (gospodarz != null) { var g = gospodarz; gospodarz = null; g.gosc = null; g.Przerwij(); } }
    public void Zacznij(string n, IEnumerator e) { Przerwij(); scena = n; kiedy[n] = Time.time; stos.Push(e); czeka = null; }
    public void Krok()
    {
        if (gospodarz != null) { if (gospodarz.gosc != this || !gospodarz.z || !gospodarz.z.isActiveAndEnabled) { gospodarz = null; Przerwij(); } return; }      // zaproszony: prowadzi ten, kto zaprosil
        if (stos.Count == 0) { if (Time.time < nast) return; Wybierz(); if (stos.Count == 0) { nast = Time.time + 1f; return; } }
        for (int i = 0; i < 6; i++)
        {
            if (czeka != null) { if (!czeka() && Time.time - odKroku < 200f) return; czeka = null; }
            var e = stos.Peek(); if (!e.MoveNext()) { if (stos.Count > 0 && stos.Peek() == e) stos.Pop(); if (stos.Count == 0) { przedostatnia = ostatnia; ostatnia = scena; scena = ""; if (z.postawa) z.postawa.Zeruj(); if (gosc != null) { var g = gosc; gosc = null; g.gospodarz = null; g.nast = Time.time + Random.Range(1f, 4f); g.scena = ""; if (g.z.postawa) g.z.postawa.Zeruj(); } nast = Time.time + Random.Range(.5f, 2.5f); return; } continue; }
            var w = e.Current as IEnumerator; if (w != null) { stos.Push(w); continue; } czeka = e.Current as Func<bool>; odKroku = Time.time;
        }
    }
    /// <summary>do sprawdzania: zaczyna scene o tej nazwie (spacje jako _)</summary>
    public bool Wymus(string nazwa) { nazwa = nazwa.Replace('_', ' '); foreach (var s in Sceny(Natura.Godzina)) if (s.n.StartsWith(nazwa)) { Zacznij(s.n, s.f()); return true; } return false; }
    void Wybierz()
    {
        float suma = 0f; var l = new List<Sc>(); foreach (var s in Sceny(Natura.Godzina)) { float w = s.waga, k; if (w <= 0f) continue; if (kiedy.TryGetValue(s.n, out k) && Time.time - k < s.przerwa) { if (Time.time - k < s.przerwa * .4f) continue; w *= .1f; } /* niedawna scena wraca rzadko, ale rzadkie sceny nie wygrywaja tylko dlatego, ze reszta odpoczywa */ if (s.n == ostatnia) w *= .15f; else if (s.n == przedostatnia) w *= .5f; var q = s; q.waga = w; l.Add(q); suma += w; }
        if (l.Count == 0) return; float x = Random.value * suma; foreach (var s in l) { x -= s.waga; if (x > 0f) continue; scena = s.n; kiedy[s.n] = Time.time; stos.Push(s.f()); czeka = null; return; } var o = l[l.Count - 1]; scena = o.n; kiedy[o.n] = Time.time; stos.Push(o.f());
    }

    // ---------------- drugi ze stada: zaproszenie, odpowiedz, wspolna scena ----------------
    protected Dzien gosc, gospodarz; public bool Zajety { get { return gosc != null || gospodarz != null; } }
    /// <summary>zaproszenie do wspolnej sceny; odmawia, kto spi, jest glodny, zajety albo nie ma humoru</summary>
    protected bool Zapros(Dzien d, float chec) { if (d == null || d == this || d.Zajety || !d.z || !d.z.isActiveAndEnabled || !d.m.Zyje || !d.m.Wolny || Random.value > chec * (.35f + d.wesoly) * (d.scena.StartsWith("sen") ? .25f : 1f)) return false; d.Przerwij(); gosc = d; d.gospodarz = this; d.scena = scena + " (zaproszony)"; return true; }
    protected Dzien Najblizszy(float r) { Dzien b = null; float bd = r * r; if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.mozg != null && o.mozg.dzien != null && o.isActiveAndEnabled) { float d = (o.transform.position - z.transform.position).sqrMagnitude; if (d < bd) { bd = d; b = o.mozg.dzien; } } return b; }

    public Zwierze Zw { get { return z; } } public Charakter Moz { get { return m; } } public void Patrz_(Vector3 p) { Patrz(p); } public void NiePatrz_() { NiePatrz(); } protected void Przejmij(Dzien d) { gosc = d; d.gospodarz = this; d.scena = scena + " (zaproszony)"; }

    // ---------------- kroki, z ktorych sklada sie scena ----------------
    protected float S { get { return z.stado ? z.stado.skala : z.Skala; } } protected Vector3 P { get { return z.transform.position; } } protected static float Pl(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); } protected static float L(float a, float b) { return Random.Range(a, b); }
    protected static bool Los(float szansa) { return Random.value < szansa; }
    protected Func<bool> Idz(Vector3 p, float tempo = 1f, bool bieg = false) { return Idz(z, p, tempo, bieg); }
    protected static Func<bool> Idz(Zwierze k, Vector3 p, float tempo = 1f, bool bieg = false) { k.RozkazIdz(p, bieg, tempo); float od = Time.time; return () => k.Stan != "Chodzi" && k.Stan != "Biegnie" || Time.time - od > 45f; }
    protected Func<bool> Rob(string s, float czas, float plynnie = .5f) { return Rob(z, s, czas, plynnie); }
    protected static Func<bool> Rob(Zwierze k, string s, float czas, float plynnie = .5f) { k.Rozkaz(s, czas, plynnie); float od = Time.time; return () => Time.time - od >= czas; }
    protected static Func<bool> Czekaj(float s) { float od = Time.time; return () => Time.time - od >= s; }
    protected static Func<bool> Az(Func<bool> co, float najdluzej) { float od = Time.time; return () => Time.time - od > najdluzej || co(); }
    protected void Glos(string n, float sila = 1f) { z.GlosZ(n, sila); }
    protected void Patrz(Vector3 p, float ile = 1f) { if (z.postawa) { z.postawa.PatrzNa = p; z.postawa.Patrz = ile; } } protected void NiePatrz() { if (z.postawa) z.postawa.Patrz = 0f; }
    protected static Vector3 Glowa(Zwierze o) { return o.transform.position + Vector3.up * o.B.srodek * 1.25f * o.Skala + o.transform.forward * o.Przod * .6f; }
    protected bool Miejsce(float od, float doIlu, out Vector3 w) { var c = z.stado ? z.stado.transform.position : P; for (int i = 0; i < 18; i++) { var k = Random.insideUnitCircle.normalized * L(od, doIlu) * S; if (z.Grunt(P + new Vector3(k.x, 0f, k.y), out w) && (!z.stado || Pl(w, c) < z.stado.teren)) return true; } w = P; return false; }
    protected Vector3 Przed(Zwierze k, Zwierze kogo, float odstep) { var d = k.transform.position - kogo.transform.position; d.y = 0f; d = d.sqrMagnitude < .01f ? Vector3.forward : d.normalized; Vector3 w; var p = kogo.transform.position + d * odstep; return k.Grunt(p, out w) ? w : p; }
}

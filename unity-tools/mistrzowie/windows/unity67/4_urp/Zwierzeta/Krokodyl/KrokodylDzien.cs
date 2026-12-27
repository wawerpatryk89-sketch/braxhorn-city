// CHARAKTER KROKODYLA (wlasciciel, 26.12.2026, 23:52: dlugi i osobny charakter kazdego zwierzecia). Z obserwacji prawdziwych: wiekszosc dnia lezy bez ruchu na brzegu i sie wygrzewa,
// co jakis czas przesuwa sie kilka krokow, podchodzi do samej wody i lezy pyskiem do niej; duzy przegania mniejszego z lepszego miejsca sykiem i klapnieciem szczek; pomrukuje nisko;
// noca chodzi wzdluz brzegu. Atak na to, co podejdzie za blisko, zostaje w Charakter.Czatuje.
using System.Collections; using System.Collections.Generic; using UnityEngine;

public sealed class KrokodylDzien : Dzien
{
    public KrokodylDzien(Zwierze k, Charakter c) : base(k, c) { }
    float T { get { return z.stado ? z.stado.teren : 20f * S; } } Vector3 C { get { return z.stado ? z.stado.transform.position : z.DomP; } }
    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool noc = h > 20f || h < 5.5f, cieplo = h > 9f && h < 17f;
        yield return new Sc("wygrzewanie", cieplo ? 5f : 2f, 20f, Wygrzewa);
        yield return new Sc("zmiana miejsca", noc ? 2f : 1f, 120f, Zmiana);
        yield return new Sc("przy samej wodzie", 1.6f, 150f, PrzyWodzie);
        yield return new Sc("pomruk", .5f + gadula, 130f, Pomruk);
        yield return new Sc("spor o miejsce", .6f + odwazny, 180f, Spor);
        yield return new Sc("nocny obchod brzegu", noc ? 2.4f : .2f, 160f, Obchod);
    }
    bool Brzegiem(float od, float doIlu, out Vector3 w) { for (int i = 0; i < 14; i++) { var k = Random.insideUnitCircle.normalized * L(od, doIlu) * S; if (z.Grunt(P + new Vector3(k.x, 0f, k.y), out w) && Pl(w, C) < T) return true; } w = P; return false; }
    IEnumerator Lez(float ile) { z.Rozkaz("Spi", ile + 5f, .9f); yield return Czekaj(ile); }
    IEnumerator Wygrzewa() { float kon = Time.time + L(50f, 130f); while (Time.time < kon) { yield return Lez(L(18f, 40f)); if (Los(.3f)) { yield return Rob("Rozglada_sie", 7f, .8f); } } }
    IEnumerator Zmiana() { Vector3 q; if (!Brzegiem(3f, 8f, out q)) { yield return Lez(10f); yield break; } z.Rozkaz("Stoi", 2f, .9f); yield return Czekaj(1.5f); yield return Idz(q, 1f); z.Dom(P); yield return Lez(L(15f, 30f)); }
    IEnumerator PrzyWodzie()
    {
        Vector3 b; if (!z.stado || !z.stado.DoWody(P, out b) || Pl(b, C) > T * 1.3f) { yield return Lez(15f); yield break; } var skad = P; z.Rozkaz("Stoi", 2f, .9f); yield return Czekaj(1.5f); yield return Idz(b, 1f); var k = b - skad; k.y = 0f; if (k.sqrMagnitude > .5f) { z.StanPrzodem(P + k.normalized * 10f); yield return Az(() => z.KatDo(P + k.normalized * 10f) < 20f, 5f); } z.Dom(P); yield return Lez(L(35f, 80f)); if (Los(.5f)) { yield return Idz(skad, 1f); z.Dom(P); }
    }
    IEnumerator Pomruk() { z.Rozkaz("Stoi", 2f, .9f); yield return Czekaj(1.2f); yield return Rob("Rozglada_sie", 7f, .6f); if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.mozg != null && o.mozg.dzien != null && !o.mozg.dzien.Zajety && Pl(o.transform.position, P) < 30f * S && Los(.4f)) o.GlosZ("Pomruk", .7f); yield return Lez(L(10f, 20f)); }
    IEnumerator Spor()
    {
        Zwierze o = null; if (z.stado) foreach (var k in z.stado.Sztuki) if (k && k != z && k.mozg != null && k.mozg.dzien != null && !k.mozg.dzien.Zajety && Pl(k.transform.position, P) < 22f * S) o = k; if (!o || o.mozg.dzien.odwazny > odwazny || !Zapros(o.mozg.dzien, 3f)) { yield return Lez(12f); yield break; }
        var miejsce = o.transform.position; z.Rozkaz("Stoi", 2f, .9f); yield return Czekaj(1.2f); yield return Idz(Przed(z, o, z.Przod + o.Przod + .5f * S), 1f); z.StanPrzodem(o.transform.position); yield return Az(() => z.KatDo(o.transform.position) < 20f, 5f); z.Rozkaz("Reaguje", 3.6f, .2f); yield return Czekaj(2f);
        o.Rozkaz("Stoi", 2f, .7f); var od = o.transform.position - P; od.y = 0f; Vector3 w; if (o.Grunt(o.transform.position + od.normalized * L(3.5f, 6f) * S, out w)) { o.RozkazIdz(w, false, 1.1f); yield return Czekaj(4f); o.Dom(o.transform.position); o.Rozkaz("Spi", 60f, .9f); } yield return Idz(miejsce, 1f); z.Dom(P); yield return Lez(L(20f, 40f));
    }
    IEnumerator Obchod() { int n = Random.Range(2, 4); z.Rozkaz("Stoi", 2f, .9f); yield return Czekaj(1.2f); for (int i = 0; i < n; i++) { Vector3 q; if (!Brzegiem(4f, 9f, out q)) break; yield return Idz(q, 1f); yield return Rob(Los(.5f) ? "Rozglada_sie" : "Stoi", L(4f, 7f), .6f); } z.Dom(P); yield return Lez(L(15f, 30f)); }
}

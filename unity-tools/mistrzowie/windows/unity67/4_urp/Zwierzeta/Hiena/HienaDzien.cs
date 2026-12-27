// CHARAKTER HIENY (wlasciciel, 26.12.2026, 23:52: "kazde jedno zwierze ma swoj charakter... i to nie krotki, tylko dlugi"). Z obserwacji prawdziwych hien cetkowanych: zyja klanem, w dzien leza w cieniu,
// o zmierzchu i w nocy obchodza teren i nawoluja sie przeciaglym "uuu-up", witaja sie stajac bok w bok, kloca o kosci i chichocza, gdy ustepuja silniejszemu; chodza za wielkim kotem i czekaja na resztki,
// podchodza stada, zeby sprawdzic, ktora sztuka jest slaba, a poluja gromada. Czlowieka obserwuja z daleka; do ataku na czlowieka sluzy osobny przelacznik (Charakter.AtakujLudzi).
using System.Collections; using System.Collections.Generic; using UnityEngine;

public sealed class HienaDzien : DzienStadny
{
    public HienaDzien(Zwierze k, Charakter c) : base(k, c) { }
    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool noc = h > 20f || h < 5f, zmierzch = h > 16.5f && h <= 20f, swit = h >= 5f && h < 8.5f, upal = h > 10.5f && h < 16f; float zywo = noc ? 1f : zmierzch || swit ? .9f : upal ? .3f : .6f, g = m.Glod;
        if (Mlode) { yield return new Sc("zabawa szczeniat", 3f, 40f, Zabawa); yield return new Sc("drzemka przy doroslym", upal ? 3f : 1f, 90f, PrzyDoroslym); yield return new Sc("weszenie", 1.5f, 50f, Weszy); yield return new Sc("obgryzanie", 1f, 60f, Kosc); yield break; }
        yield return new Sc("legowisko", (upal ? 4f : noc ? .3f : 1f) * (.6f + leniwy), 150f, Legowisko);
        yield return new Sc("obchod klanu", 1.8f * zywo, 110f, Obchod);
        yield return new Sc("nawolywanie", (noc || zmierzch ? 1.6f : .3f) * (.5f + gadula), 130f, () => Wolanie("Lup", Random.Range(2, 5), 2.7f));
        yield return new Sc("powitanie", 1.5f, 100f, Powitanie);
        yield return new Sc("zabawa", 1.6f * wesoly * zywo, 90f, Zabawa);
        yield return new Sc("klotnia o kosc", 1.3f, 120f, Klotnia);
        yield return new Sc("obgryzanie kosci", .9f + g, 100f, Kosc);
        yield return new Sc("weszenie", 1.2f * zywo, 70f, Weszy);
        yield return new Sc("warta", z.stado && z.stado.Czuwa(z) ? 3f : .6f, 80f, () => Warta(L(14f, 30f)));
        yield return new Sc("cien tygrysa", 1.6f * zywo * (.5f + odwazny), 150f, ZaTygrysem);
        yield return new Sc("podchody do stada", 1.3f * zywo * (.4f + ciekawski), 160f, Podchody);
        yield return new Sc("polowanie klanu", g > .35f ? (noc || zmierzch || swit ? 3.4f : .8f) * (.3f + g) : .15f, 140f, Polowanie);
        yield return new Sc("wypedzenie z legowiska", .7f * (.3f + odwazny), 140f, Wypedz);
        yield return new Sc("przeciaganie", .7f, 120f, Przeciaga);
    }
    IEnumerator Nos(float ile) { z.Rozkaz("Stoi", ile + 1f, .5f); if (Po) Po.SzyjaDol = L(.7f, 1f); yield return Czekaj(ile); if (Po) Po.SzyjaDol = 0f; yield return Czekaj(.4f); }
    IEnumerator Przeciaga() { z.Rozkaz("Stoi", 6f, .6f); if (Po) { Po.Uklon = 1f; Po.OgonGora = .6f; } yield return Czekaj(L(1.8f, 2.6f)); if (Po) { Po.Uklon = 0f; Po.OgonGora = 0f; } yield return Zerknij(L(1f, 2f)); }
    IEnumerator Legowisko() { yield return DoCienia(); yield return Nos(L(1f, 2f)); Vector3 q; if (Obok(1f, 2f, out q)) yield return Idz(q, .7f); yield return Drzemka(L(40f, 110f), true); if (Los(.5f)) yield return Przeciaga(); }
    IEnumerator Weszy() { int n = Random.Range(3, 6); for (int i = 0; i < n; i++) { Vector3 q; if (!Obok(3f, 8f, out q)) break; yield return Idz(q, L(.6f, .8f)); yield return Nos(L(1.5f, 3.5f)); if (Los(.3f)) yield return Zerknij(L(1f, 2.5f)); } }
    IEnumerator Obchod()
    {
        int n = Random.Range(3, 6); float kat = L(0f, 360f), zn = Los(.5f) ? 1f : -1f; for (int i = 0; i < n; i++)
        {
            Vector3 q = P; bool jest = false; for (int k = 0; k < 6 && !jest; k++) { kat += zn * L(40f, 75f); jest = z.Grunt(Dom + Quaternion.Euler(0f, kat, 0f) * Vector3.forward * R * L(1.4f, 2.4f), out q); } if (!jest) break; yield return Idz(q, L(.95f, 1.15f)); float x = Random.value;
            if (x < .45f) yield return Nos(L(1.5f, 3f)); else if (x < .75f) yield return Rob("Rozglada_sie", L(4f, 6.4f), .4f); else { Glos("Lup", .9f); yield return Zerknij(L(2f, 3.5f)); }
        }
    }
    IEnumerator Kosc() { Vector3 q; if (Obok(2f, 6f, out q)) yield return Idz(q, .9f); yield return Nos(L(.8f, 1.5f)); yield return Rob("Je", L(10f, 20f), .6f); m.Zjadl(.04f); if (Los(.4f)) yield return Zerknij(L(1f, 2f)); }
    IEnumerator Powitanie()
    {
        var d = D(Ktos(32f * S, 1)); if (!Zapros(d, 1.2f)) { yield return Zerknij(L(1.5f, 3f)); yield break; } Glos("Chichot", .5f); yield return WParze(d, L(6f, 12f), true, "Chichot"); if (Los(.45f)) yield return Gonitwa(d, Random.Range(1, 3), .75f, "Chichot");
    }
    IEnumerator Zabawa()
    {
        var d = D(Ktos(38f * S, Mlode ? 2 : 0)); if (d == null || !Zapros(d, 1.15f)) { for (int i = 0; i < Random.Range(2, 4); i++) { Vector3 q; if (!Obok(6f, 12f, out q)) break; yield return Idz(q, .8f, true); yield return Stoj(L(.4f, 1f)); } yield break; }
        // zacheta: przypada na przednie lapy i odskakuje
        yield return Idz(Przed(z, d.Zw, z.Przod + d.Zw.Przod + 1f * S), 1.1f); if (Po) Po.Uklon = .9f; Glos("Chichot", .6f); yield return Czekaj(.9f); if (Po) Po.Uklon = 0f; yield return Gonitwa(d, Random.Range(2, 5), .8f, "Chichot");
    }
    IEnumerator Klotnia()
    {
        var d = D(Ktos(30f * S, 1)); Vector3 q; if (!Obok(2f, 6f, out q)) yield break; if (!Zapros(d, 1.3f)) { yield return Kosc(); yield break; } var o = d.Zw; yield return Idz(q, 1f); z.Rozkaz("Je", 30f, .5f); o.RozkazIdz(q + (o.transform.position - q).normalized * (z.Przod + o.Przod) * .9f, false, 1.1f); yield return Czekaj(L(2.5f, 4f)); yield return Przodem(o, q); o.Rozkaz("Je", 12f, .5f); yield return Czekaj(L(3f, 6f));
        // silniejszy warczy, slabszy odskakuje z chichotem i krazy dookola
        bool ja = odwazny >= d.odwazny; var mocny = ja ? z : o; var slaby = ja ? o : z; mocny.Rozkaz("Reaguje", 3.4f, .15f); mocny.GlosZ("Warczenie", 1f); yield return Czekaj(.5f); slaby.GlosZ("Chichot", 1f); var od = slaby.transform.position - mocny.transform.position; od.y = 0f; Vector3 w; if (slaby.Grunt(slaby.transform.position + od.normalized * L(4f, 7f) * S, out w)) slaby.RozkazIdz(w, true, .8f); yield return Czekaj(L(1.6f, 2.4f)); mocny.Rozkaz("Je", 14f, .5f);
        for (int i = 0; i < Random.Range(1, 3); i++) { if (slaby.Grunt(mocny.transform.position + Quaternion.Euler(0f, L(60f, 140f) * (Los(.5f) ? 1f : -1f), 0f) * od.normalized * L(4f, 6f) * S, out w)) slaby.RozkazIdz(w, false, 1f); yield return Czekaj(L(3f, 5f)); if (Los(.5f)) slaby.GlosZ("Chichot", .7f); } m.Zjadl(.05f);
    }
    IEnumerator Wypedz()
    {
        Zwierze o = null; if (z.stado) foreach (var k in z.stado.Sztuki) if (k && k != z && k.Stan == "Spi" && k.mozg != null && k.mozg.Wolny && !k.mozg.mlode && Pl(k.transform.position, P) < 30f * S) o = k; var d = D(o); if (d == null || d.odwazny > odwazny || !Zapros(d, 2f)) { yield return Weszy(); yield break; }
        var miejsce = o.transform.position; yield return Idz(Przed(z, o, z.Przod + o.Przod + .4f * S), 1f); yield return Przodem(o.transform.position); z.Rozkaz("Reaguje", 3.4f, .2f); Glos("Warczenie", .9f); yield return Czekaj(.8f); o.Rozkaz("Stoi", 2f, .5f); o.GlosZ("Chichot", .8f); yield return Czekaj(1f);
        Vector3 w; var od = o.transform.position - P; od.y = 0f; if (o.Grunt(o.transform.position + od.normalized * L(5f, 9f) * S, out w)) o.RozkazIdz(w, false, 1.1f); yield return Czekaj(1.5f); yield return Idz(miejsce, .8f); yield return Drzemka(L(20f, 45f), true);
    }
    IEnumerator PrzyDoroslym() { var o = z.stado ? z.stado.Dorosly(P) : null; if (o) yield return Idz(Bok(o, Los(.5f) ? 1f : -1f, .3f * S), 1f); yield return Drzemka(L(30f, 70f), true); }
    // za tygrysem: kilkadziesiat krokow z tylu, zeby zdazyc do resztek; gdy kot sie odwraca, hiena odskakuje
    IEnumerator ZaTygrysem()
    {
        var t = Obcy("Tygrys", 130f * S); if (!t) { yield return Weszy(); yield break; } float kon = Time.time + L(22f, 40f); while (Time.time < kon && t && t.isActiveAndEnabled)
        {
            float d = Pl(P, t.transform.position); Patrz(Glowa(t), .8f); if (d < 15f * S) { NiePatrz(); Glos("Chichot", .9f); var od = P - t.transform.position; od.y = 0f; Vector3 w; if (z.Grunt(P + od.normalized * 14f * S, out w)) yield return Idz(w, 1f, true); break; }
            if (d > 32f * S) z.RozkazIdz(Przed(z, t, 26f * S), false, 1.15f); else if (z.Stan != "Stoi") z.Rozkaz("Stoi", 5f, .4f); yield return Czekaj(L(1.5f, 3f)); if (Los(.12f)) Glos("Chichot", .6f);
        }
        NiePatrz(); yield return Zerknij(L(1.5f, 3f));
    }
    // podchodzi stado zebr albo zyraf i patrzy, ktora sztuka zostaje z tylu
    IEnumerator Podchody()
    {
        var o = Obcy("Zebra", 110f * S); if (!o) o = Obcy("Zyrafa", 110f * S); if (!o) { yield return Obchod(); yield break; } float blisko = (odwazny > .6f ? 17f : 25f) * S; z.RozkazIdz(Przed(z, o, blisko), false, 1.05f); float kon = Time.time + 30f; while (Time.time < kon && z.Stan == "Chodzi" && o) { Patrz(Glowa(o), .7f); yield return Czekaj(1f); }
        if (!o) yield break; yield return Przodem(o.transform.position, 20f); Patrz(Glowa(o)); yield return Stoj(L(5f, 11f)); if (Los(.5f)) Glos("Chichot", .7f); NiePatrz(); if (Los(.4f)) yield return Rob("Rozglada_sie", 6.4f, .4f);
    }
    IEnumerator Polowanie()
    {
        var o = m.Zwierzyna(120f * S); if (!o) { yield return Podchody(); yield break; } yield return Przodem(o.transform.position, 25f); Patrz(Glowa(o)); Glos("Lup", 1f); yield return Stoj(L(2.5f, 4.5f)); NiePatrz(); if (o && o.mozg_Zyje && Pl(P, o.transform.position) < 130f * S) m.Zapoluj(o);
    }
}

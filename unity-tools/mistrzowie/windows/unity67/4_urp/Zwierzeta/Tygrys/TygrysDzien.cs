// CHARAKTER TYGRYSA (wlasciciel, 26.12.2026, 23:48-23:59). Z obserwacji prawdziwych: najwiecej dzieje sie o swicie i o zmierzchu, w upale lezy w cieniu albo przy wodzie, w nocy obchodzi swoj teren, ociera sie o pnie i znaczy je,
// glosno wola, a potem slucha; poluje z ukrycia i krotko goni, czesciej pudluje niz trafia; bawi sie jak kot: czai sie na drugiego, skacze, zapasy, zmiana rol; na powitanie ociera sie glowa i cicho prycha.
// Dwadziescia scen; kazda ma losowe odnogi, wiec dwa razy z rzedu nie wyglada tak samo.
using System.Collections; using System.Collections.Generic; using UnityEngine;

public sealed class TygrysDzien : Dzien
{
    public TygrysDzien(Zwierze k, Charakter c) : base(k, c) { }
    Postawa Po { get { return z.postawa; } }
    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool swit = h > 4.5f && h < 9f, upal = h > 11f && h < 16f, zmierzch = h > 16f && h < 20.5f, noc = h > 20.5f || h < 4.5f; float zywo = swit || zmierzch ? 1f : noc ? .8f : .45f; float g = m.Glod;
        // MLODE (charaktery zwierzat, tygrys p. 1-2): zaczajaja sie na ogon matki, reszta dnia to zabawa i sen przy niej
        if (m.mlode)
        {
            yield return new Sc("zabawa z ogonem matki", 4.5f, 40f, OgonMatki); yield return new Sc("zabawa w berka", 3f, 45f, Berek); yield return new Sc("czajka na drugiego", 3.2f, 50f, Czajka); yield return new Sc("zapasy", 2.6f, 55f, Zapasy);
            yield return new Sc("lezenie przy matce", upal ? 2.4f : 1.1f, 90f, PrzyMatce); yield return new Sc("szalony bieg", 1.2f * zywo, 90f, Szal); yield return new Sc("mycie", .6f, 120f, Mycie); yield break;
        }
        bool matka = Male() != null; if (matka) { yield return new Sc("opieka nad mlodym", 3.2f, 70f, Opieka); yield return new Sc("przeprowadzka z mlodymi", 1.6f * zywo, 220f, Przeprowadzka); }
        if (Time.time - m.najadlO < 90f) yield return new Sc("mycie po jedzeniu", 30f, 300f, Mycie);
        yield return new Sc("kapiel w upal", upal ? 3f : .5f, 240f, Kapiel);
        yield return new Sc("obchod terenu", (noc ? 2.6f : 1.5f) * zywo * (1.3f - leniwy * .6f), 150f, Obchod);
        yield return new Sc("obchod przy drodze", 1.7f * zywo, 120f, PrzyDrodze);
        yield return new Sc("czaty przy drodze", 1.2f + ciekawski, 160f, Czaty);
        yield return new Sc("sen w cieniu", (upal ? 3.2f : noc ? .5f : .9f) * (.6f + leniwy), 170f, Sen);
        yield return new Sc("odpoczynek nad woda", upal ? 1.8f : .7f, 200f, NadWoda);
        yield return new Sc("picie", m.Pragnienie > .35f ? 2.4f * m.Pragnienie : .15f, 110f, Picie);
        yield return new Sc("zabawa w berka", 2.2f * wesoly * (upal ? .5f : 1f), 80f, Berek);
        yield return new Sc("czajka na drugiego", 2.4f * wesoly * (upal ? .5f : 1f), 90f, Czajka);
        yield return new Sc("zapasy", 2.2f * wesoly * (upal ? .4f : 1f), 95f, Zapasy);
        yield return new Sc("boks na lapach", 2.4f * wesoly * (upal ? .5f : 1f), 85f, Boks);
        yield return new Sc("zasadzka na auto", Natura.GraczAuto && DrogiWyspy.Od(P) < 34f * S ? 5f * (.5f + odwazny) : 0f, 45f, Zasadzka);
        yield return new Sc("powitanie", 1.4f, 120f, Powitanie);
        yield return new Sc("lezenie razem", 1.1f * (.4f + leniwy), 200f, Razem);
        yield return new Sc("polowanie", g > .28f ? (swit || zmierzch || noc ? 4.2f : 1.7f) * (.4f + g) : .3f, 110f, Polowanie);
        yield return new Sc("ryk na cala wyspe", (noc || swit || zmierzch ? 1.8f : .5f) * (.5f + gadula), 140f, Ryk);
        yield return new Sc("ocieranie o pien", 1.2f, 130f, Pien);
        yield return new Sc("mycie", 1.1f, 140f, Mycie);
        yield return new Sc("przeciaganie", 1.0f, 100f, Przeciaga);
        yield return new Sc("nasluch", .8f + ciekawski, 90f, Nasluch);
        yield return new Sc("szalony bieg", .9f * wesoly * zywo, 140f, Szal);
        yield return new Sc("tropienie", .8f + .6f * g, 120f, Trop);
        yield return new Sc("zmiana legowiska", .6f, 180f, Legowisko);
    }
    // ---- male gesty, z ktorych skladaja sie wieksze sceny
    IEnumerator Wacha(float ile) { z.Rozkaz("Stoi", ile + 1f, .5f); if (Po) Po.SzyjaDol = L(.65f, .95f); yield return Czekaj(ile); if (Po) Po.SzyjaDol = 0f; yield return Czekaj(.6f); }
    IEnumerator Przeciaga() { z.Rozkaz("Stoi", 6f, .6f); yield return Czekaj(.5f); if (Po) { Po.Uklon = 1f; Po.OgonGora = .8f; Po.Patrz = 0f; } if (Los(.6f)) Glos("Pomruk", .5f); yield return Czekaj(L(1.8f, 2.6f)); if (Po) { Po.Uklon = 0f; Po.OgonGora = 0f; } yield return Czekaj(.9f); }
    IEnumerator Spojrz(Vector3 na, float ile) { Patrz(na); z.Rozkaz("Stoi", ile + 1f, .5f); yield return Czekaj(ile); NiePatrz(); }
    IEnumerator Znaczy() { z.Rozkaz("Stoi", 5f, .5f); if (Po) Po.OgonGora = 1f; yield return Czekaj(L(1.8f, 2.8f)); if (Po) Po.OgonGora = 0f; if (Los(.4f)) yield return Wacha(L(1.2f, 2f)); }
    IEnumerator Kladzie(float ile)
    {
        // jak kazdy kot: zanim sie polozy, obchodzi miejsce i wacha; w czasie snu podnosi glowe
        yield return Wacha(L(1f, 1.8f)); var c = P; float k = L(0f, 360f); int n = Random.Range(2, 4); for (int i = 0; i < n; i++) { Vector3 q; k += L(70f, 120f); if (z.Grunt(c + Quaternion.Euler(0f, k, 0f) * Vector3.forward * 1.5f * S, out q)) yield return Idz(q, .8f); }
        z.Rozkaz("Spi", ile + 8f, 1.4f); float doKiedy = Time.time + ile; while (Time.time < doKiedy) { yield return Czekaj(L(9f, 24f)); if (Time.time >= doKiedy) break; Zwierze o = m.CosBlisko(45f * S); if (o || Los(.7f)) { var kier = o ? Glowa(o) : P + Quaternion.Euler(0f, L(-70f, 70f), 0f) * z.transform.forward * 12f + Vector3.up * 1.6f; Patrz(kier, .9f); yield return Czekaj(L(2f, 4.5f)); NiePatrz(); } if (Los(.15f)) Glos("Pomruk", .35f); }
    }
    // odchylona gorna warga: po wachaniu sprawdza zapach (flehmen)
    IEnumerator Grymas() { z.Rozkaz("Stoi", 6f, .4f); Patrz(P + z.transform.forward * 10f + Vector3.up * 7f, .8f); if (Po) Po.Pysk01 = .34f; yield return Czekaj(L(1.8f, 3f)); if (Po) Po.Pysk01 = 0f; NiePatrz(); yield return Czekaj(.5f); }
    // jedno ucho pierwsze: skreca sie za dzwiekiem, dopiero potem glowa
    IEnumerator Ucho(Vector3 skad) { if (Po) Po.UchoK = Mathf.Clamp(Vector3.SignedAngle(z.transform.forward, skad - P, Vector3.up), -60f, 60f); yield return Czekaj(L(.5f, 1.1f)); Patrz(skad); yield return Czekaj(L(.8f, 1.6f)); if (Po) Po.UchoK = 0f; }
    // otrzasa lapy po wyjsciu z wody
    IEnumerator Otrzasa() { z.Rozkaz("Stoi", 6f, .3f); yield return Czekaj(.4f); int n = Random.Range(3, 6); for (int i = 0; i < n; i++) { if (Po) { Po.LapaNr = i % 2; Po.Lapa = 1f; } yield return Czekaj(L(.35f, .55f)); if (Po) Po.Lapa = 0f; yield return Czekaj(L(.25f, .4f)); } }
    static readonly string[] Lekko = { "Pomruk", "Warczenie" };

    // ---- teren
    IEnumerator Obchod()
    {
        int n = Random.Range(4, 8); float kat = L(0f, 360f), zn = Los(.5f) ? 1f : -1f; var c = z.stado ? z.stado.transform.position : P; float r = (z.stado ? z.stado.teren : 45f) * L(.35f, .75f);
        for (int i = 0; i < n; i++)
        {
            Vector3 q = P; for (int k = 0; k < 6; k++) { kat += zn * L(30f, 60f); if (z.Grunt(c + Quaternion.Euler(0f, kat, 0f) * Vector3.forward * r * L(.8f, 1.2f), out q)) break; } yield return Idz(q, L(.95f, 1.15f)); float x = Random.value;
            if (x < .30f) yield return Wacha(L(1.5f, 3.5f)); else if (x < .52f) yield return Pien(); else if (x < .68f) yield return Znaczy(); else if (x < .86f) yield return Rob("Rozglada_sie", L(3.5f, 6f), .5f); else yield return Nasluch();
        }
        if (Los(.35f + .4f * gadula)) yield return Ryk();
    }
    IEnumerator PrzyDrodze()
    {
        // przy drodze, w pasie kilku-kilkunastu metrow od niej, zeby mozna go bylo spotkac z jeepa; droge przechodzi, na srodku przystaje
        int n = Random.Range(3, 6); for (int i = 0; i < n; i++) { Vector3 q; if (!DrogiWyspy.Obok(P, L(4f, 13f) * S, 34f * S, z, out q)) yield break; yield return Idz(q, 1.05f); if (Los(.45f)) yield return Wacha(L(1.2f, 2.6f)); else if (Los(.5f)) yield return Spojrz(DrogiWyspy.Najblizszy(P) + Vector3.up, L(2f, 4f)); }
        if (Los(.6f)) { Vector3 a = DrogiWyspy.Najblizszy(P), q; yield return Idz(a, .9f); if (Los(.6f)) { z.Rozkaz("Rozglada_sie", 5f, .5f); yield return Czekaj(L(2.5f, 5f)); if (Los(.4f)) Glos("Warczenie", .6f); } var d = a - z.stado.transform.position; if (z.Grunt(a - d.normalized * L(9f, 16f) * S, out q)) yield return Idz(q, 1.1f); }
    }
    IEnumerator Czaty()
    {
        // lezy albo przyczajony stoi w krzakach i patrzy na droge; kto jedzie, tego wodzi wzrokiem
        Vector3 q; if (!DrogiWyspy.Obok(P, L(7f, 12f) * S, 40f * S, z, out q)) yield break; yield return Idz(q, .9f); var dr = DrogiWyspy.Najblizszy(P); z.StanPrzodem(dr); yield return Az(() => z.Stan == "Stoi" || z.KatDo(dr) < 12f, 5f); bool niska = Los(.55f); if (niska) { z.Rozkaz("Spi", 60f, 1.3f); } else { z.Rozkaz("Stoi", 60f, .5f); if (Po) Po.Przysiad = .75f; }
        float kon = Time.time + L(22f, 50f); while (Time.time < kon) { var o = m.CosBlisko(40f * S); Patrz(Natura.GraczAuto && Pl(Natura.Gracz, P) < 55f * S ? Natura.Gracz + Vector3.up : o ? Glowa(o) : DrogiWyspy.Najblizszy(P) + Quaternion.Euler(0f, L(0f, 360f), 0f) * Vector3.forward * 6f + Vector3.up, .95f); yield return Czekaj(L(1.2f, 3f)); } NiePatrz(); if (Po) Po.Przysiad = 0f; if (niska) yield return Przeciaga();
    }
    IEnumerator Legowisko() { Vector3 q; if (!Miejsce(12f, 26f, out q)) yield break; yield return Idz(q); yield return Kladzie(L(25f, 50f)); yield return Przeciaga(); }
    IEnumerator Trop()
    {
        // nos przy ziemi, zakosami po sladzie najblizszej zwierzyny
        var o = m.Zwierzyna(110f * S); var k = o ? (o.transform.position - P) : Quaternion.Euler(0f, L(0f, 360f), 0f) * Vector3.forward; k.y = 0f; k.Normalize(); int n = Random.Range(3, 6); for (int i = 0; i < n; i++) { Vector3 q; if (!z.Grunt(P + Quaternion.Euler(0f, L(-45f, 45f), 0f) * k * L(5f, 9f) * S, out q)) break; if (Po) Po.SzyjaDol = .55f; yield return Idz(q, .8f); yield return Wacha(L(.8f, 2f)); }
        if (Po) Po.SzyjaDol = 0f; yield return Spojrz(o ? Glowa(o) : P + k * 20f, 2.5f); if (o && Los(.5f)) yield return Polowanie();
    }

    // ---- glos
    IEnumerator Ryk()
    {
        yield return Spojrz(P + Quaternion.Euler(0f, L(-60f, 60f), 0f) * z.transform.forward * 30f + Vector3.up * 6f, 1.2f); int n = Random.Range(2, 4); for (int i = 0; i < n; i++) { z.Rozkaz("Stoi", 4f, .4f); if (Po) { Po.PatrzNa = P + z.transform.forward * 20f + Vector3.up * 9f; Po.Patrz = .9f; } Glos("Ryk", 1f); yield return Czekaj(L(2.6f, 3.8f)); }
        // a potem cisza i sluchanie; drugi moze odpowiedziec
        var d = Najblizszy(400f); if (d is TygrysDzien && Los(.55f)) ((TygrysDzien)d).Odpowie(P); yield return Rob("Rozglada_sie", L(4f, 6.4f), .6f); NiePatrz();
    }
    void Odpowie(Vector3 skad) { if (Zajety || !m.Wolny || scena.StartsWith("sen") && Los(.6f)) return; Zacznij("odpowiada na ryk", Odpowiedz_(skad)); }
    IEnumerator Odpowiedz_(Vector3 skad) { yield return Spojrz(skad + Vector3.up * 2f, L(1f, 2f)); z.StanPrzodem(skad); yield return Az(() => z.KatDo(skad) < 20f, 4f); z.Rozkaz("Stoi", 4f, .4f); Patrz(skad + Vector3.up * 8f, .8f); Glos("Ryk", .9f); yield return Czekaj(3f); NiePatrz(); if (Los(.5f)) { Vector3 q; if (z.Grunt(P + (skad - P).normalized * L(8f, 16f) * S, out q)) yield return Idz(q); } }
    IEnumerator Nasluch() { int n = Random.Range(2, 4); z.Rozkaz("Stoi", 20f, .5f); for (int i = 0; i < n; i++) { var o = m.CosBlisko(70f * S); Patrz(o && Los(.7f) ? Glowa(o) : P + Quaternion.Euler(0f, L(-75f, 75f), 0f) * z.transform.forward * 15f + Vector3.up * L(.5f, 2.5f)); yield return Czekaj(L(1.3f, 3f)); } NiePatrz(); }

    // ---- cialo
    IEnumerator Pien()
    {
        Vector3 pi; float r; if (!Natura.Drzewo(P, 16f * S, out pi, out r)) { yield return Wacha(2f); yield break; } var d = P - pi; d.y = 0f; d = d.sqrMagnitude < .1f ? Vector3.forward : d.normalized; Vector3 q; if (!z.Grunt(pi + d * (r + z.Przod + .25f * S), out q)) yield break; yield return Idz(q, .9f); z.StanPrzodem(pi); yield return Az(() => z.KatDo(pi) < 14f, 4f); yield return Wacha(L(.8f, 1.6f)); if (Los(.5f)) yield return Grymas();
        // policzkiem o kore, raz z jednej, raz z drugiej strony
        z.Rozkaz("Stoi", 14f, .4f); int n = Random.Range(2, 5); for (int i = 0; i < n; i++) { Patrz(pi + z.transform.right * (i % 2 == 0 ? 1f : -1f) * 1.3f * S + Vector3.up * L(.9f, 1.4f) * S, .8f); yield return Czekaj(L(.7f, 1.2f)); } NiePatrz(); if (Los(.6f)) Glos("Pomruk", .5f); if (Los(.6f)) yield return Znaczy();
    }
    IEnumerator Mycie()
    {
        z.Rozkaz("Spi", 90f, 1.3f); Patrz(P + z.transform.forward * 3f * S + Vector3.up * .5f * S, .6f); yield return Czekaj(2.4f); NiePatrz(); int ile = Random.Range(2, 5); int nr = Random.Range(0, 2);
        for (int i = 0; i < ile; i++) { if (Po) { Po.LapaNr = nr; Po.Myje = 1f; Po.Lapa = 1f; Po.Patrz = 0f; } yield return Czekaj(L(2.6f, 5f)); if (Po && Los(.75f)) { Po.Myje = 2f; yield return Czekaj(L(2.2f, 4f)); Po.Myje = 1f; if (Los(.4f)) yield return Czekaj(L(1f, 2f)); } if (Po) Po.Lapa = 0f; yield return Czekaj(L(.7f, 1.3f)); if (Los(.6f)) nr = 1 - nr; if (Los(.3f)) { Patrz(P + Quaternion.Euler(0f, L(-60f, 60f), 0f) * z.transform.forward * 12f + Vector3.up, .9f); yield return Czekaj(L(1f, 2.2f)); NiePatrz(); } }
        if (Po) Po.Myje = 0f; yield return MycieBoku();
    }
    IEnumerator MycieBoku() { z.Rozkaz("Spi", 40f, 1.3f); yield return Czekaj(.6f); int n = Random.Range(5, 11); float strona = Los(.5f) ? 1f : -1f; for (int i = 0; i < n; i++) { if (Los(.2f)) strona = -strona; Patrz(P + z.transform.right * strona * .9f * S - z.transform.forward * L(-.3f, .5f) * S + Vector3.up * L(.15f, .45f) * S, .9f); yield return Czekaj(L(.7f, 1.5f)); NiePatrz(); yield return Czekaj(L(.2f, .5f)); } if (Los(.5f)) yield return Przeciaga(); }
    IEnumerator Sen()
    {
        Vector3 q; if (Natura.Cien(z, out q) || Miejsce(4f, 12f, out q)) yield return Idz(q, .85f); if (Los(.5f)) yield return Przeciaga(); float ile = L(35f, 80f) * (.7f + .6f * leniwy); yield return Kladzie(ile); yield return Przeciaga(); if (Los(.5f)) yield return Nasluch();
    }
    IEnumerator Picie()
    {
        Vector3 b; if (!z.stado || !z.stado.DoWody(P, out b)) { m.Napil(); yield break; } yield return Idz(b, 1.05f); int n = Random.Range(2, 4); for (int i = 0; i < n; i++) { z.Rozkaz("Stoi", 20f, .5f); NiePatrz(); if (Po) { Po.Przysiad = 1f; Po.SzyjaDol = 1f; } yield return Czekaj(L(5f, 9f)); if (Po) { Po.SzyjaDol = 0f; Po.Przysiad = .3f; } yield return Rozejrzyj(); } if (Po) Po.Przysiad = 0f; m.Napil();
    }
    IEnumerator Rozejrzyj() { for (int i = 0; i < 2; i++) { Patrz(P + Quaternion.Euler(0f, L(-70f, 70f), 0f) * z.transform.forward * 12f + Vector3.up); yield return Czekaj(L(.9f, 1.8f)); } NiePatrz(); }
    IEnumerator NadWoda() { Vector3 b; if (!z.stado || !z.stado.DoWody(P, out b)) yield break; yield return Idz(b); if (Los(.7f)) yield return Picie(); Vector3 q; if (z.Grunt(P - z.transform.forward * L(2f, 4f) * S, out q)) yield return Idz(q, .8f); yield return Kladzie(L(30f, 60f)); yield return Przeciaga(); }
    IEnumerator Szal()
    {
        // nagly przyplyw energii: kilka zrywow, zwroty i skok na lisc
        if (Po) Po.Uklon = .9f; z.Rozkaz("Stoi", 2f, .3f); yield return Czekaj(L(.6f, 1.2f)); if (Po) Po.Uklon = 0f; int n = Random.Range(2, 5); for (int i = 0; i < n; i++) { Vector3 q; if (!Miejsce(9f, 17f, out q)) break; yield return Idz(q, L(.85f, 1.05f), true); if (Los(.5f)) yield return Skok(P + z.transform.forward * L(2.6f, 4f) * S); }
        yield return Wacha(L(1f, 2f)); if (Los(.5f)) yield return Kladzie(L(12f, 25f));
    }
    IEnumerator Skok(Vector3 dokad, float wys = .8f) { Vector3 q; if (!z.Grunt(dokad, out q)) yield break; if (Po) Po.Przysiad = 1f; z.Rozkaz("Stoi", 1f, .15f); yield return Czekaj(L(.3f, .7f)); if (Po) Po.Przysiad = 0f; z.Skocz(q, wys, 7.5f); yield return Az(() => !z.Skacze_, 2f); }

    // ---- z drugim tygrysem
    IEnumerator Powitanie()
    {
        var d = Najblizszy(60f * S); if (!Zapros(d, 1.3f)) yield break; var o = d.Zw; yield return Podejdz(o, 1f); Glos("Pomruk", .55f); yield return Czekaj(.5f); o.GlosZ("Pomruk", .5f);
        // glowa o glowe, potem bokiem wzdluz boku i ogon na grzbiecie
        for (int i = 0; i < Random.Range(2, 4); i++) { Patrz(Glowa(o) + o.transform.right * .3f * S, 1f); d.Patrz_(Glowa(z) - z.transform.right * .3f * S); yield return Czekaj(L(.8f, 1.4f)); NiePatrz(); d.NiePatrz_(); yield return Czekaj(L(.3f, .6f)); }
        Vector3 q; var bok = o.transform.position + o.transform.right * (o.Szer + z.Szer + .25f * S) - o.transform.forward * 1.2f * S; if (z.Grunt(bok, out q)) { if (Po) Po.OgonGora = .7f; yield return Idz(q, .85f); if (Po) Po.OgonGora = 0f; } float x = Random.value; if (x < .4f) yield return Pobawmy(d); else if (x < .7f) yield return Obok(d, L(15f, 30f));
    }
    IEnumerator Podejdz(Zwierze o, float tempo) { yield return Idz(Przed(z, o, z.Przod + o.Przod + .35f * S), tempo); o.StanPrzodem(P); z.StanPrzodem(o.transform.position); yield return Az(() => z.KatDo(o.transform.position) < 16f && o.KatDo(P) < 22f, 4f); z.Rozkaz("Stoi", 8f, .4f); o.Rozkaz("Stoi", 8f, .4f); }
    IEnumerator Zacheta(Dzien d) { yield return Podejdz(d.Zw, 1.1f); if (Po) { Po.Uklon = 1f; Po.OgonGora = 1f; } Patrz(Glowa(d.Zw)); Glos("Pomruk", .6f); yield return Czekaj(L(.9f, 1.6f)); if (d.Zw.postawa && Los(.6f)) d.Zw.postawa.Uklon = .9f; yield return Czekaj(L(.5f, 1f)); if (Po) { Po.Uklon = 0f; Po.OgonGora = 0f; } if (d.Zw.postawa) d.Zw.postawa.Uklon = 0f; NiePatrz(); }
    IEnumerator Pobawmy(Dzien d) { if (Los(.5f)) yield return Gonitwa(d); else yield return Walka(d); }
    IEnumerator Berek() { var d = Najblizszy(70f * S); if (!Zapros(d, 1.1f)) { yield return Odmowa(d); yield break; } yield return Zacheta(d); yield return Gonitwa(d); if (Los(.5f)) yield return Walka(d); yield return Koniec(d); }
    IEnumerator Odmowa(Dzien d) { if (d == null || !d.Zw || !d.Zw.isActiveAndEnabled) yield break; var o = d.Zw; if (Pl(o.transform.position, P) > 45f * S) yield break; yield return Idz(Przed(z, o, z.Przod + o.Przod + .8f * S)); if (Po) Po.Uklon = .9f; yield return Czekaj(1.3f); if (Po) Po.Uklon = 0f; if (!d.Zajety && d.Moz.Wolny) { o.GlosZ("Warczenie", .55f); d.Patrz_(Glowa(z)); yield return Czekaj(1.4f); d.NiePatrz_(); } if (Los(.6f)) yield return Szal(); else yield return Nasluch(); }
    // gonitwa: jeden ucieka zakosami, drugi za nim; dogoniony odwraca sie i role sie zmieniaja
    IEnumerator Gonitwa(Dzien d)
    {
        var a = z; var b = d.Zw; int rund = Random.Range(2, 5); for (int i = 0; i < rund; i++)
        {
            float kon = Time.time + L(4.5f, 8f); var goni = i % 2 == 0 ? a : b; var ucieka = i % 2 == 0 ? b : a; float zak = Los(.5f) ? 1f : -1f; float zm = 0f; Umyka(ucieka, goni, zak); yield return Czekaj(L(.35f, .8f)); goni.RozkazIdz(ucieka.transform.position, true, .98f);
            while (Time.time < kon) { yield return Czekaj(.28f); if (ucieka.Stan != "Biegnie" || (zm += .28f) > 1.7f) { zm = 0f; zak = -zak; Umyka(ucieka, goni, zak); } if (goni.Stan != "Biegnie") goni.RozkazIdz(ucieka.transform.position, true, .98f); goni.CelTeraz(ucieka.transform.position + ucieka.transform.forward * 1.2f * S); if (Pl(goni.transform.position, ucieka.transform.position) < 2.5f * S) break; }
            // dopada: skok obok, pacniecie i chwila naprzeciw siebie
            var t = ucieka.transform.position + ucieka.transform.forward * 1.5f * S; Vector3 q; if (goni.Grunt(t + ucieka.transform.right * zak * .9f * S, out q) && Pl(q, goni.transform.position) < 7f * S) { goni.Skocz(q, .7f, 8f); goni.GlosZ(Lekko[Random.Range(0, 2)], .6f); } yield return Czekaj(.7f); ucieka.Rozkaz("Stoi", 3f, .25f); if (ucieka.postawa) ucieka.postawa.Uklon = .8f; ucieka.StanPrzodem(goni.transform.position); yield return Czekaj(L(.7f, 1.3f)); if (ucieka.postawa) ucieka.postawa.Uklon = 0f;
        }
    }
    void Umyka(Zwierze k, Zwierze od, float zak) { var u = k.transform.position - od.transform.position; u.y = 0f; u = u.sqrMagnitude < .1f ? k.transform.forward : u.normalized; var dom = z.stado ? z.stado.transform.position : k.transform.position; for (int i = 0; i < 10; i++) { var v = Quaternion.Euler(0f, zak * L(15f, 55f) + (i > 3 ? L(-90f, 90f) : 0f), 0f) * u; Vector3 q; if (k.Grunt(k.transform.position + v * L(9f, 15f) * S, out q) && (!z.stado || Pl(q, dom) < z.stado.teren * 1.1f)) { k.RozkazIdz(q, true, L(.9f, 1f)); return; } } k.RozkazIdz(dom, true, .9f); }
    // na zadnich lapach, piers w piers (NaLapach.cs)
    IEnumerator Boks()
    {
        var d = Najblizszy(70f * S); if (!Zapros(d, 1.6f)) { yield return Odmowa(d); yield break; } yield return Zacheta(d);
#if BRAX_WINDOWS
        if (NaLapach.Zacznij(z, d.Zw)) { yield return Az(() => !NaLapach.Trwa(z), 40f); if (d.Zw && Los(.6f)) yield return Gonitwa(d); yield return Koniec(d); yield break; }
#endif
        yield return Walka(d); yield return Koniec(d);
    }
    // ---------------- REAKCJA NA AUTO (wlasciciel, 29.12.2026, 00:16-00:21: "jade samochodem, nawet z drogi nie zejda, nie uciekna"; "nawet reakcji nie maja na nic, na to, ze ktos podjechal samochodem")
    // Slyszy silnik z daleka: przerywa to, co robil, wstaje, leb w strone auta. Auto jedzie na niego: biegiem w bok z drogi i patrzy z krzakow. Auto mija: odwazny biegnie obok i ryczy za nim, ostrozny przypada do ziemi.
    // Auto staje blisko: odwazny podchodzi nisko, okraza je, staje przodem i ryczy (z tego bierze sie potem skok na maske); ostrozny cofa sie w krzaki i patrzy stamtad; sredni stoi, bije ogonem, robi krok blizej albo dalej.
    float autoPo, znamDo; Vector3 znamGdzie; Vector3 AutoP { get { return Natura.Gracz + Vector3.up * 1.1f * S; } }
    /// <summary>wolane z mozgu, gdy gracz siedzi w aucie: czy zaczac reakcje na auto</summary>
    public bool Auto()
    {
        if (scena == "auto" || Time.time < autoPo) return false; var g = Natura.Gracz; var v = Natura.GraczPredkosc; v.y = 0f; float sp = v.magnitude, d = Pl(g, P);
        if (d > (sp > 1.5f ? 55f : 30f) * S) return false; if (sp < 1.5f && Time.time < znamDo && Pl(g, znamGdzie) < 8f * S) return false;      // stojace auto, ktore juz obejrzal
        autoPo = Time.time + 8f; Zacznij("auto", NaAuto()); return true;
    }
    IEnumerator NaAuto()
    {
        Vector3 q; bool lezal = z.Stan == "Spi" || z.Stan == "Je";
        // 1. zauwaza: leb w strone silnika, wstaje, staje przodem
        Patrz(AutoP, 1f); if (lezal) { yield return Czekaj(L(.4f, .9f)); z.Rozkaz("Stoi", 9f, .9f); yield return Czekaj(1.1f); } else { z.Rozkaz("Stoi", 9f, .3f); yield return Czekaj(L(.3f, .6f)); }
        if (z.KatDo(Natura.Gracz) > 55f) { z.StanPrzodem(Natura.Gracz); yield return Az(() => z.KatDo(Natura.Gracz) < 22f, 2.2f); z.Rozkaz("Stoi", 9f, .3f); }
        if (Po) Po.OgonGora = .5f; Glos("Ryk", 1f);
        // 2. ocenia, dopoki auto jest blisko
        float kon = Time.time + L(30f, 46f), stoiOd = -1f, nastGlos = Time.time + L(2f, 5f); int kolo = 0; bool minelo = false;
        while (Time.time < kon && Natura.GraczAuto)
        {
            var g = Natura.Gracz; var v = Natura.GraczPredkosc; v.y = 0f; float sp = v.magnitude, d = Pl(g, P); if (d > 75f * S) break; Patrz(AutoP, 1f);
            if (sp > 2f)
            {
                stoiOd = -1f; var kier = v / sp; var doMnie = P - g; doMnie.y = 0f; float wzdluz = Vector3.Dot(doMnie, kier); var poprzek = Vector3.Cross(Vector3.up, kier); float bok = Vector3.Dot(doMnie, poprzek);
                // jedzie na niego: biegiem w bok, potem staje i patrzy za autem
                if (wzdluz > 0f && wzdluz / sp < 3.4f && Mathf.Abs(bok) < 4.6f * S)
                {
                    bool jest = false; q = P; for (int i = 0; i < 8 && !jest; i++) { float zn = (bok >= 0f ? 1f : -1f) * (i < 5 ? 1f : -1f); jest = z.Grunt(P + poprzek * zn * L(8f, 14f) * S + kier * L(0f, 5f) * S, out q); }
                    if (jest) { if (Po) { Po.Przysiad = 0f; Po.SzyjaDol = 0f; } Glos(Los(.5f) ? "Syk" : "Warczenie", 1f); yield return Idz(q, 1.3f, true); z.StanPrzodem(Natura.Gracz); yield return Az(() => z.KatDo(Natura.Gracz) < 25f, 1.6f); z.Rozkaz("Stoi", 9f, .3f); if (Los(.5f)) Glos("Ryk", 1f); yield return Czekaj(.4f); continue; }
                }
                // mija go bokiem
                if (d < 24f * S && !minelo)
                {
                    minelo = true;
                    if (odwazny > .5f && Los(.7f))
                    {
                        // biegnie obok miedzy drzewami, potem odpuszcza i ryczy za nim
                        Glos("Warczenie", .9f); float strona = bok < 0f ? -1f : 1f, doKiedy = Time.time + L(4.5f, 8f);
                        while (Time.time < doKiedy && Natura.GraczAuto) { var gv = Natura.GraczPredkosc; gv.y = 0f; if (gv.magnitude < 1.5f) break; var f = gv.normalized; var c = Natura.Gracz + Vector3.Cross(Vector3.up, f) * strona * L(6.5f, 8.5f) * S + f * 5f * S + gv * .5f; if (z.Grunt(c, out q)) z.RozkazIdz(q, true, 1.35f); Patrz(AutoP, .7f); yield return Czekaj(.3f); }
                        z.Rozkaz("Stoi", 6f, .35f); yield return Czekaj(.5f); Patrz(AutoP, 1f); if (Los(.7f)) Glos("Ryk", 1f); yield return Czekaj(L(1.5f, 2.6f)); continue;
                    }
                    if (Po) { Po.Przysiad = 1f; Po.SzyjaDol = .3f; } yield return Az(() => Pl(Natura.Gracz, P) > 26f * S || Natura.GraczPredkosc.sqrMagnitude < 2f, 6f); if (Po) { Po.Przysiad = 0f; Po.SzyjaDol = 0f; } continue;
                }
            }
            else
            {
                if (stoiOd < 0f) stoiOd = Time.time;
                // auto stanelo blisko
                if (d < 34f * S && Time.time - stoiOd > 1.2f)
                {
                    var odAuta = P - g; odAuta.y = 0f; odAuta = odAuta.sqrMagnitude < .01f ? Vector3.forward : odAuta.normalized;
                    if (odwazny > .5f)
                    {
                        // podchodzi nisko, okraza auto, staje przodem i ryczy
                        if (kolo >= 4) break; var c = g + Quaternion.Euler(0f, L(35f, 100f) * (Los(.5f) ? 1f : -1f), 0f) * odAuta * L(6.5f, 9.5f) * S;
                        if (z.Grunt(c, out q) && Pl(q, g) > 4.5f * S)
                        {
                            kolo++; if (Po) { Po.Przysiad = .75f; Po.SzyjaDol = .25f; Po.OgonGora = 0f; } z.RozkazIdz(q, false, d > 16f * S ? 1.25f : .85f); yield return Az(() => { Patrz(AutoP, 1f); return z.Stan != "Chodzi" || Natura.GraczPredkosc.sqrMagnitude > 6f; }, 14f); if (Natura.GraczPredkosc.sqrMagnitude > 6f) continue;
                            if (Po) { Po.Przysiad = .35f; Po.SzyjaDol = 0f; Po.OgonGora = .7f; } z.StanPrzodem(Natura.Gracz); yield return Az(() => z.KatDo(Natura.Gracz) < 18f, 2f); z.Rozkaz("Reaguje", 4f, .25f); Glos(Los(.6f) ? "Ryk" : "Warczenie", 1f); yield return Az(() => Natura.GraczPredkosc.sqrMagnitude > 6f, L(2.2f, 4f)); continue;
                        }
                    }
                    else if (odwazny < .32f && d < 20f * S)
                    {
                        // ostrozny: cofa sie w krzaki i patrzy stamtad przyczajony
                        bool jest = false; q = P; for (int i = 0; i < 8 && !jest; i++) jest = z.Grunt(P + Quaternion.Euler(0f, L(-40f, 40f), 0f) * odAuta * L(10f, 18f) * S, out q);
                        if (jest) { yield return Idz(q, 1.15f, d < 9f * S); z.StanPrzodem(Natura.Gracz); yield return Az(() => z.KatDo(Natura.Gracz) < 25f, 1.8f); z.Rozkaz("Stoi", 12f, .4f); if (Po) { Po.Przysiad = 1f; Po.SzyjaDol = .3f; } yield return Az(() => Natura.GraczPredkosc.sqrMagnitude > 6f || Pl(Natura.Gracz, P) < 7f * S, L(5f, 9f)); if (Po) { Po.Przysiad = 0f; Po.SzyjaDol = 0f; } continue; }
                    }
                    else if (Los(.3f)) { if (z.Grunt(P + (Los(.6f) ? -1f : 1f) * odAuta * L(2.5f, 5f) * S, out q) && Pl(q, g) > 6f * S) { yield return Idz(q, .9f); z.StanPrzodem(Natura.Gracz); yield return Az(() => z.KatDo(Natura.Gracz) < 20f, 1.8f); z.Rozkaz("Stoi", 9f, .3f); } }      // sredni: krok blizej albo dalej
                    else if (Los(.25f)) { z.Rozkaz("Rozglada_sie", 4f, .4f); yield return Czekaj(L(2f, 3.2f)); z.Rozkaz("Stoi", 9f, .4f); }
                }
                if (Time.time > nastGlos) { nastGlos = Time.time + L(3.5f, 8f); Glos(odwazny > .5f ? (Los(.4f) ? "Ryk" : "Warczenie") : "Pomruk", .85f); }
                if (z.Stan != "Stoi" && z.Stan != "Reaguje" && z.Stan != "Rozglada_sie" && z.Stan != "Chodzi" && z.Stan != "Biegnie") z.Rozkaz("Stoi", 9f, .4f);
                if (z.Stan == "Stoi" && z.KatDo(Natura.Gracz) > 60f) { z.StanPrzodem(Natura.Gracz); yield return Az(() => z.KatDo(Natura.Gracz) < 20f, 2f); z.Rozkaz("Stoi", 9f, .3f); }
            }
            yield return Czekaj(.25f);
        }
        // 3. auto odjechalo albo sie napatrzyl: patrzy jeszcze chwile i wraca do swojego
        if (Po) { Po.Przysiad = 0f; Po.SzyjaDol = 0f; Po.OgonGora = 0f; } znamDo = Time.time + 70f; znamGdzie = Natura.Gracz; autoPo = Time.time + L(10f, 18f);
        if (Natura.GraczAuto && Pl(Natura.Gracz, P) < 80f * S) { z.Rozkaz("Stoi", 5f, .4f); Patrz(AutoP, 1f); yield return Czekaj(L(1.4f, 2.6f)); } NiePatrz();
    }
    // czai sie w krzakach przy drodze przed jadacym autem; gdy auto minie, biegnie obok miedzy drzewami, a potem odpuszcza i ryczy za nim
    IEnumerator Zasadzka()
    {
        var v = Natura.GraczPredkosc; v.y = 0f; var na = Natura.Gracz + Vector3.ClampMagnitude(v * 4f, 46f * S); Vector3 q; if (!DrogiWyspy.Obok(Pl(na, P) < 60f * S ? na : P, L(6.5f, 10f) * S, 40f * S, z, out q)) yield break; if (Pl(q, P) < 45f * S) yield return Idz(q, 1.2f, Pl(q, P) > 14f * S); var dr = DrogiWyspy.Najblizszy(P); z.StanPrzodem(dr); yield return Az(() => z.KatDo(dr) < 16f, 3f); z.Rozkaz("Stoi", 40f, .4f); if (Po) { Po.Przysiad = 1f; Po.SzyjaDol = .35f; }
        float kon = Time.time + 24f, min = 1e9f; while (Time.time < kon && Natura.GraczAuto) { float g = Pl(Natura.Gracz, P); Patrz(Natura.Gracz + Vector3.up * 1.2f, 1f); if (z.KatDo(Natura.Gracz) > 70f) z.ObrocDo(Natura.Gracz, 60f); min = Mathf.Min(min, g); if (g < 15f * S || min < 32f * S && g > min + 5f * S) break; yield return Czekaj(.2f); }
        if (Po) Po.Zeruj(); if (!Natura.GraczAuto || Pl(Natura.Gracz, P) > 60f * S) { yield return Przeciaga(); yield break; } Glos("Warczenie", .9f); float strona = 0f; kon = Time.time + L(5.5f, 9.5f); while (Time.time < kon && Natura.GraczAuto) { var gv = Natura.GraczPredkosc; gv.y = 0f; if (gv.magnitude < 1.5f) break; var f = gv.normalized; var bok = Vector3.Cross(Vector3.up, f); if (strona == 0f) strona = Vector3.Dot(P - Natura.Gracz, bok) < 0f ? -1f : 1f; var c = Natura.Gracz + bok * strona * L(6.5f, 8.5f) * S + f * 5f * S + gv * .5f; if (z.Grunt(c, out q)) z.RozkazIdz(q, true, 1.35f); yield return Czekaj(.3f); }
        z.Rozkaz("Stoi", 5f, .35f); z.StanPrzodem(Natura.Gracz); yield return Czekaj(.8f); z.Rozkaz("Stoi", 5f, .35f); Patrz(Natura.Gracz + Vector3.up); if (Los(.65f)) Glos("Ryk", 1f); yield return Czekaj(L(2f, 3.5f)); NiePatrz(); if (Miejsce(8f, 18f, out q)) yield return Idz(q);
    }
    IEnumerator Zapasy() { var d = Najblizszy(70f * S); if (!Zapros(d, 1f)) { yield return Odmowa(d); yield break; } yield return Zacheta(d); yield return Walka(d); if (Los(.4f)) yield return Gonitwa(d); yield return Koniec(d); }
    // zapasy na niby: naprzeciw siebie, przypad, doskok, odskok; warczenie, ale zebow nie uzywa
    IEnumerator Walka(Dzien d)
    {
        var b = d.Zw; yield return Podejdz(b, 1.2f); int n = Random.Range(3, 7); for (int i = 0; i < n; i++)
        {
            var ja = Los(.5f) ? z : b; var on = ja == z ? b : z; z.StanPrzodem(b.transform.position); b.StanPrzodem(P); yield return Az(() => z.KatDo(b.transform.position) < 18f && b.KatDo(P) < 18f, 2.2f); if (ja.postawa) { ja.postawa.Przysiad = 1f; ja.postawa.PatrzNa = Glowa(on); ja.postawa.Patrz = 1f; ja.postawa.OgonGora = .5f; } ja.Rozkaz("Stoi", 2f, .2f); on.Rozkaz("Reaguje", 2.4f, .25f); yield return Czekaj(L(.5f, 1.2f)); if (ja.postawa) { ja.postawa.Przysiad = 0f; ja.postawa.OgonGora = 0f; }
            var k = on.transform.position - ja.transform.position; k.y = 0f; Vector3 q; if (ja.Grunt(on.transform.position - k.normalized * (ja.Przod * .9f + on.Przod * .55f), out q)) ja.Skocz(q, .55f, 6.5f); ja.GlosZ(Los(.5f) ? "Warczenie" : "Syk", .7f); yield return Czekaj(.45f);
            // drugi odskakuje albo oddaje
            if (Los(.65f)) { var bok = Vector3.Cross(Vector3.up, k.normalized) * (Los(.5f) ? 1f : -1f); if (on.Grunt(on.transform.position + k.normalized * L(1f, 1.8f) * S + bok * L(.6f, 1.6f) * S, out q)) on.Skocz(q, .5f, 6f); if (Los(.5f)) on.GlosZ("Warczenie", .6f); yield return Czekaj(.8f); }
            else { on.Rozkaz("Reaguje", 1.5f, .15f); yield return Czekaj(L(.7f, 1.2f)); if (ja.Grunt(ja.transform.position - k.normalized * L(1f, 2f) * S, out q)) ja.Skocz(q, .35f, 5f); yield return Czekaj(.6f); }
        }
        if (z.postawa) z.postawa.Zeruj(); if (b.postawa) b.postawa.Zeruj();
    }
    IEnumerator Czajka()
    {
        // skrada sie do drugiego od tylu, zastyga, gdy tamten sie obejrzy, i skacze z ukrycia
        var d = Najblizszy(70f * S); if (d == null || d.Zajety || !d.Zw || !d.Zw.isActiveAndEnabled || !d.Moz.Wolny) yield break; var o = d.Zw; Vector3 q; var zaNim = o.transform.position - o.transform.forward * L(9f, 13f) * S; if (Pl(P, o.transform.position) < 7f * S && z.Grunt(zaNim, out q)) yield return Idz(q, 1.1f);
        if (Po) { Po.Przysiad = 1f; } float kon = Time.time + 25f; while (Time.time < kon && Pl(P, o.transform.position) > 4.6f * S) { Patrz(Glowa(o)); bool widzi = Vector3.Angle(o.transform.forward, P - o.transform.position) < 50f; if (widzi && Los(.7f)) { z.Rozkaz("Stoi", 3f, .25f); if (Po && Los(.6f)) { Po.LapaNr = Random.Range(0, 2); Po.Lapa = 1f; } yield return Czekaj(L(1f, 2.4f)); if (Los(.15f)) break; } else { if (Po) Po.Lapa = 0f; z.RozkazIdz(Przed(z, o, 3.4f * S), false, .5f); yield return Czekaj(L(.8f, 1.6f)); } if (!d.Moz.Wolny) { if (Po) Po.Zeruj(); yield break; } }
        if (Po) Po.Lapa = 0f; z.Rozkaz("Stoi", 2f, .25f); yield return Czekaj(L(.6f, 1.3f)); if (Po) Po.Przysiad = 0f; NiePatrz(); bool chce = Zapros(d, 1.6f); var k = o.transform.position - P; k.y = 0f; if (z.Grunt(o.transform.position - k.normalized * (z.Przod + .5f * S), out q)) z.Skocz(q, .9f, 8f); yield return Czekaj(.55f); o.GlosZ(chce ? "Pomruk" : "Ryk", .8f); if (!chce) { o.Rozkaz("Reaguje", 3f, .15f); yield return Czekaj(1.6f); if (z.Grunt(P - k.normalized * 4f * S, out q)) yield return Idz(q, 1.1f); yield return Mycie(); yield break; } o.StanPrzodem(P); yield return Czekaj(.9f); yield return Pobawmy(d); yield return Koniec(d);
    }
    IEnumerator Koniec(Dzien d) { if (Los(.55f)) yield return Obok(d, L(14f, 35f)); else { d.Zw.Rozkaz("Rozglada_sie", 5f, .5f); yield return Przeciaga(); } }
    IEnumerator Razem() { var d = Najblizszy(60f * S); if (!Zapros(d, 1.2f)) yield break; yield return Obok(d, L(35f, 70f)); }
    // leza bok w bok, jeden myje drugiemu kark
    IEnumerator Obok(Dzien d, float ile)
    {
        var o = d.Zw; Vector3 q; var str = Vector3.Dot(P - o.transform.position, o.transform.right) < 0f ? -1f : 1f; if (z.Grunt(o.transform.position + o.transform.right * str * (o.Szer + z.Szer + .4f * S), out q)) yield return Idz(q, .8f); o.Rozkaz("Spi", ile + 6f, 1.3f); z.Rozkaz("Spi", ile + 6f, 1.4f); yield return Czekaj(2.5f); float kon = Time.time + ile; int myje = Random.Range(2, 6);
        while (Time.time < kon) { if (myje-- > 0) { Patrz(Glowa(o) + Vector3.up * L(-.1f, .15f), .9f); if (Los(.35f)) Glos("Pomruk", .3f); yield return Czekaj(L(1.2f, 2.4f)); NiePatrz(); yield return Czekaj(L(.3f, .8f)); } else { yield return Czekaj(L(4f, 9f)); if (Los(.5f)) { d.Patrz_(P + Quaternion.Euler(0f, L(-60f, 60f), 0f) * o.transform.forward * 12f + Vector3.up); yield return Czekaj(L(1.5f, 3f)); d.NiePatrz_(); } } }
    }

    // ---- polowanie: wypatruje, podchodzi z daleka; dalej prowadzi Charakter (skradanie, zryw, skok, zdobycz albo pudlo)
    IEnumerator Polowanie()
    {
        var o = m.Zwierzyna(170f * S); if (!o) { yield return Trop(); yield break; } z.Rozkaz("Stoi", 6f, .5f); yield return Ucho(Glowa(o)); yield return Spojrz(Glowa(o), L(1f, 2f)); float kon = Time.time + 70f; while (o && o.mozg_Zyje && Time.time < kon && Pl(P, o.transform.position) > 42f * S) { Patrz(Glowa(o), .8f); z.RozkazIdz(Przed(z, o, 34f * S), false, 1.25f); yield return Czekaj(L(2f, 3.5f)); if (Los(.25f)) { z.Rozkaz("Stoi", 3f, .4f); yield return Czekaj(L(1f, 2f)); } } NiePatrz(); if (o && o.mozg_Zyje && Pl(P, o.transform.position) < 60f * S) m.Zapoluj(o);
    }
    // ---- matka i mlode (charaktery zwierzat, tygrys p. 1-2)
    Zwierze Male() { Zwierze b = null; float bd = 40f * S; if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.isActiveAndEnabled && o.mozg != null && o.mozg.mlode && o.mozg_Zyje) { float d = Pl(o.transform.position, P); if (d < bd) { bd = d; b = o; } } return b; }
    Zwierze Matka() { var o = z.stado ? z.stado.Dorosly(P) : null; return o && o != z && o.isActiveAndEnabled && Pl(o.transform.position, P) < 40f * S ? o : null; }
    static Vector3 KoniecOgona(Zwierze o) { return o.transform.position - o.transform.forward * (o.Tyl + .25f * o.Skala); }
    IEnumerator OgonMatki()
    {
        // obchodzi ja od tylu, przypada, kreci zadem i skacze na ogon; matka macha ogonem, oglada sie, czasem fuknie
        var ma = Matka(); if (!ma) { yield return Berek(); yield break; } int n = Random.Range(2, 5); Vector3 q; for (int i = 0; i < n; i++)
        {
            var za = KoniecOgona(ma) - ma.transform.forward * L(3f, 5f) * S + ma.transform.right * L(-1.6f, 1.6f) * S; if (!z.Grunt(za, out q)) break; if (Pl(q, P) > 1.2f * S) yield return Idz(q, 1.15f); if (Po) { Po.Przysiad = 1f; Po.OgonGora = .35f; }
            float kon = Time.time + 9f; while (Time.time < kon && Pl(P, KoniecOgona(ma)) > 2.3f * S) { Patrz(KoniecOgona(ma) + Vector3.up * .15f * S); if (ma.Stan == "Biegnie") break; if (z.Grunt(KoniecOgona(ma), out q)) z.RozkazIdz(q, false, .6f); yield return Czekaj(L(.5f, .9f)); if (Los(.25f)) { z.Rozkaz("Stoi", 3f, .25f); if (Po) { Po.LapaNr = Random.Range(0, 2); Po.Lapa = 1f; } yield return Czekaj(L(.5f, 1.2f)); if (Po) Po.Lapa = 0f; } }
            z.Rozkaz("Stoi", 2f, .2f); yield return Czekaj(L(.6f, 1.2f)); if (Po) Po.Przysiad = 0f; NiePatrz(); if (Pl(P, KoniecOgona(ma)) < 5f * S && z.Grunt(KoniecOgona(ma) - ma.transform.forward * .35f * S, out q)) { z.Skocz(q, .55f, 5.5f); z.GlosZ("Pomruk", .5f); } yield return Czekaj(.5f);
            var pm = ma.postawa; if (pm) { pm.OgonGora = .9f; pm.PatrzNa = Glowa(z); pm.Patrz = .9f; } if (Los(.35f)) { if (pm) pm.Uszy = -.8f; ma.GlosZ("Warczenie", .35f); } yield return Czekaj(L(.8f, 1.5f)); if (pm) { pm.OgonGora = 0f; pm.Patrz = 0f; pm.Uszy = 0f; }
            if (z.Grunt(P + (P - ma.transform.position).normalized * L(2.5f, 4.5f) * S + z.transform.right * L(-2f, 2f) * S, out q)) yield return Idz(q, .7f, true);
        }
        if (Los(.5f)) yield return PrzyMatce();
    }
    IEnumerator PrzyMatce()
    {
        var ma = Matka(); if (!ma) yield break; Vector3 q; float str = Los(.5f) ? 1f : -1f; if (z.Grunt(ma.transform.position + ma.transform.right * str * (ma.Szer + z.Szer + .25f * S), out q)) yield return Idz(q, 1f); z.Rozkaz("Spi", 60f, 1.2f); yield return Czekaj(2f);
        // matka wylizuje mu uszy i pysk
        var pm = ma.postawa; int n = Random.Range(3, 7); if (pm && ma.Stan != "Chodzi" && ma.Stan != "Biegnie") for (int i = 0; i < n; i++) { pm.PatrzNa = Glowa(z) + Vector3.up * L(-.08f, .1f) * S; pm.Patrz = 1f; yield return Czekaj(L(.5f, .9f)); pm.PatrzNa += Vector3.up * .18f * S; yield return Czekaj(L(.3f, .5f)); } if (pm) pm.Patrz = 0f; yield return Czekaj(L(8f, 20f));
    }
    IEnumerator Opieka()
    {
        var o = Male(); if (!o) yield break; yield return Idz(Przed(z, o, z.Przod + o.Przod + .2f * S), 1f); z.StanPrzodem(o.transform.position); yield return Az(() => z.KatDo(o.transform.position) < 20f, 3f);
        // miekkie prychniecia na powitanie: pysk prawie zamkniety
        z.Rozkaz("Stoi", 8f, .4f); int n = Random.Range(2, 4); for (int i = 0; i < n; i++) { Patrz(Glowa(o), 1f); Glos("Pomruk", .4f); yield return Czekaj(L(.5f, .9f)); } if (o.postawa) { o.postawa.PatrzNa = Glowa(z); o.postawa.Patrz = 1f; } if (Po) Po.SzyjaDol = .45f; for (int i = 0; i < 4; i++) { Patrz(Glowa(o) + Vector3.up * (i % 2 == 0 ? .12f : -.04f) * S, 1f); yield return Czekaj(L(.4f, .7f)); } if (Po) Po.SzyjaDol = 0f; if (o.postawa) o.postawa.Patrz = 0f; NiePatrz();
        z.Rozkaz("Spi", 50f, 1.3f); float kon = Time.time + L(18f, 35f); while (Time.time < kon) { var x = Male(); if (x) Patrz(Glowa(x), .8f); yield return Czekaj(L(2f, 5f)); if (Los(.4f)) { NiePatrz(); yield return Czekaj(L(1.5f, 4f)); } } NiePatrz(); yield return Przeciaga();
    }
    IEnumerator Przeprowadzka()
    {
        // idzie, co jakis czas przystaje, nasluchuje i wraca po marudera
        int n = Random.Range(4, 7); for (int i = 0; i < n; i++)
        {
            Vector3 q; if (!Miejsce(9f, 16f, out q)) yield break; yield return Idz(q, .95f); z.Rozkaz("Stoi", 8f, .4f); yield return Ucho(P + Quaternion.Euler(0f, L(-70f, 70f), 0f) * z.transform.forward * 20f); NiePatrz();
            Zwierze mar = null; float bd = 7f * S; if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o.mozg != null && o.mozg.mlode && o.mozg_Zyje && o.isActiveAndEnabled) { float d = Pl(o.transform.position, P); if (d > bd && d < 60f * S) { bd = d; mar = o; } }
            if (!mar) { yield return Czekaj(L(.8f, 2f)); continue; } z.StanPrzodem(mar.transform.position); yield return Az(() => z.KatDo(mar.transform.position) < 20f, 3f); z.Rozkaz("Stoi", 6f, .3f); Patrz(Glowa(mar)); Glos("Pomruk", .7f); yield return Czekaj(L(1.2f, 2.2f)); if (Pl(mar.transform.position, P) > 8f * S) { yield return Idz(Przed(z, mar, z.Przod + mar.Przod + .2f * S), 1.1f); z.Rozkaz("Stoi", 4f, .3f); if (Po) Po.SzyjaDol = .5f; Patrz(Glowa(mar)); yield return Czekaj(1.4f); if (Po) Po.SzyjaDol = 0f; } NiePatrz();
        }
        yield return Kladzie(L(18f, 35f));
    }
    // ---- woda: w upal wchodzi do jeziora albo rzeki po szyje i lezy z przymknietymi oczami; potem otrzasa lapy i wylizuje boki
    IEnumerator Kapiel()
    {
        Vector3 b; if (!z.stado || !z.stado.DoWody(P, out b)) yield break; yield return Idz(b, 1f); yield return Wacha(1.2f); float w = z.stado.poziomWody, gl = 0f; Vector3 cel = b; bool jest = false;
        for (int a = 0; a < 24 && !jest; a++) { var k = Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward; for (float d = 1.5f; d < 9f; d += .5f) { var p = b + k * d * S; float y = z.GruntY(p); gl = (w - y) / z.Skala; if (gl > .55f) break; if (gl > .30f) { cel = p; jest = true; break; } } }
        if (!jest || Natura.Spokoj_(cel) && w < 0f) { yield return Picie(); yield break; } z.Brodz = .6f; yield return Idz(cel, .75f); if (Pl(P, cel) > 2.5f * S) { z.Brodz = 0f; yield break; }
        z.Rozkaz("Spi", 90f, 1.6f); float kon = Time.time + L(20f, 45f); while (Time.time < kon) { Patrz(P + Quaternion.Euler(0f, L(-50f, 50f), 0f) * z.transform.forward * 12f + Vector3.up * .9f * S, .7f); yield return Czekaj(L(3f, 8f)); }
        NiePatrz(); z.Rozkaz("Stoi", 3f, 1.3f); yield return Czekaj(1.4f); yield return Idz(b, .9f); z.Brodz = 0f; yield return Otrzasa(); yield return MycieBoku();
    }
    public IEnumerator Pokaz_Zabawa() { var d = Najblizszy(200f * S); if (d == null) yield break; d.Przerwij(); gosc = d; Przejmij(d); yield return Zacheta(d); yield return Gonitwa(d); yield return Boks(); }
    public IEnumerator Pokaz_Ryk() { yield return Ryk(); }
}

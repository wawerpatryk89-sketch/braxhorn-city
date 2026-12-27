// CHARAKTER SLONIA (wlasciciel, 26.12.2026, 23:52: dlugi i osobny charakter kazdego zwierzecia; 22:21: "slonie jak w prawdziwym zyciu"). Z obserwacji prawdziwych: rodzine prowadzi najstarsza samica,
// ktora czesto staje i nasluchuje, a reszta robi to, co ona; wiekszosc dnia jedza, lamia galezie i ocieraja sie o pnie; witaja sie niskim pomrukiem, stajac czolo w czolo; nad mlodym zawsze ktos stoi;
// w upale stoja w cieniu i polewaja sie woda; mlode byki przepychaja sie czolami; slonieta gonia sie i udaja szarze.
using System.Collections; using System.Collections.Generic; using UnityEngine;

public sealed class SlonDzien : DzienStadny
{
    public SlonDzien(Zwierze k, Charakter c) : base(k, c) { }
    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool noc = h > 20.5f || h < 5.5f, upal = h > 11f && h < 15.5f; bool woda = z.stado && z.stado.PrzyWodzie, maMlode = z.stado && z.stado.mlode > 0;
        if (Mlode) { yield return new Sc("zabawa sloniat", noc ? .3f : 2.5f, 50f, Zabawa); yield return new Sc("pod matka", 2.5f, 40f, PodMatka); yield return new Sc("udawana szarza", noc ? .1f : 1.3f, 70f, Udawana); yield return new Sc("drzemka", upal || noc ? 3f : .4f, 100f, () => Drzemka(L(40f, 90f), true)); yield return new Sc("zerowanie", 1.2f, 20f, () => Pas(L(10f, 22f), 2f)); yield break; }
        yield return new Sc("zerowanie", noc ? 1.5f : 4f, 8f, () => Pas(L(30f, 70f), 3f));
        yield return new Sc("lamanie galezi", 1.6f, 90f, Galezie);
        yield return new Sc("ocieranie o drzewo", 1f, 170f, () => OPien(L(6f, 12f), "Pomruk"));
        yield return new Sc("powitanie", 1.3f, 130f, Powitanie);
        yield return new Sc("opieka nad mlodym", maMlode ? 1.7f : 0f, 80f, Opieka);
        yield return new Sc("przewodniczka nasluchuje", Wodz ? 2.4f : 0f, 90f, Nasluch);
        yield return new Sc("prysznic", (upal ? 2f : .4f) * (woda ? 2.2f : .5f), 120f, Prysznic);
        yield return new Sc("odpoczynek w cieniu", (upal ? 3.4f : noc ? 3f : .4f) * (.6f + leniwy), 110f, Odpoczynek);
        yield return new Sc("przepychanka", (odwazny > .5f && !Wodz ? 1f : .15f) * (noc ? .3f : 1f), 190f, Przepychanka);
        yield return new Sc("trabienie", .2f + .5f * gadula, 200f, () => Wolanie("Trabienie", 1, 3.2f));
        yield return new Sc("warta", z.stado && z.stado.Czuwa(z) ? 1.8f : .3f, 80f, () => Warta(L(15f, 30f)));
    }
    IEnumerator Galezie()
    {
        Vector3 pi; float r; if (!Natura.Drzewo(P, 26f * S, out pi, out r) || Pl(pi, Dom) > R * 2.6f) { yield return Pas(L(15f, 30f), 3f); yield break; } var d = P - pi; d.y = 0f; d = d.sqrMagnitude < .1f ? Vector3.forward : d.normalized; Vector3 q; if (!z.Grunt(pi + d * (r + z.Przod + .5f * S), out q)) yield break; yield return Idz(q, .9f); yield return Przodem(pi);
        int n = Random.Range(1, 3); for (int i = 0; i < n; i++) { Patrz(pi + Vector3.up * 3.2f * S, .8f); yield return Stoj(L(1.5f, 3f)); NiePatrz(); yield return Rob("Je", L(9f, 18f), .7f); m.Zjadl(.08f); } if (Los(.4f)) yield return OPien(L(4f, 8f), "Pomruk");
    }
    IEnumerator Powitanie()
    {
        var d = D(Ktos(40f * S, 1)); if (!Zapros(d, 1.3f)) { Glos("Pomruk", .6f); yield return Zerknij(L(2f, 4f)); yield break; } var o = d.Zw; o.Rozkaz("Stoi", 30f, .5f); yield return Idz(Przed(z, o, z.Przod + o.Przod + .6f * S), 1f); yield return Przodem(o.transform.position); yield return Przodem(o, P);
        Glos("Pomruk", .9f); yield return Czekaj(1.2f); o.GlosZ("Pomruk", .8f); Patrz(Glowa(o)); d.Patrz_(Glowa(z)); yield return Stoj(L(5f, 9f)); NiePatrz(); d.NiePatrz_(); if (Los(.5f)) yield return WParze(d, L(8f, 16f), false, "Pomruk");
    }
    IEnumerator Opieka()
    {
        var ml = Ktos(45f * S, 2); if (!ml) { yield return Zerknij(L(2f, 4f)); yield break; } yield return Idz(Bok(ml, Los(.5f) ? 1f : -1f), 1f); var na = P - Srodek; na.y = 0f; if (na.sqrMagnitude > 1f) yield return Przodem(P + na.normalized * 20f, 30f); if (Los(.5f)) Glos("Pomruk", .6f);
        int n = Random.Range(2, 4); for (int i = 0; i < n; i++) { if (Los(.5f)) { Patrz(ml.transform.position + Vector3.up * ml.B.srodek * ml.Skala, .9f); yield return Stoj(L(3f, 6f)); NiePatrz(); } else yield return Zerknij(L(3f, 6f)); }
    }
    // najstarsza samica staje, slucha i patrzy w jedna strone, a cala rodzina przerywa jedzenie i patrzy tam, gdzie ona
    IEnumerator Nasluch()
    {
        var o = m.CosBlisko(120f * S); var tam = o ? o.transform.position : P + Quaternion.Euler(0f, L(0f, 360f), 0f) * Vector3.forward * 60f; yield return Przodem(tam, 20f); Patrz(tam + Vector3.up * 2f); Glos("Pomruk", .8f); z.Rozkaz("Stoi", 14f, .5f);
        if (z.stado) foreach (var k in z.stado.Sztuki) { var dd = D(k); if (k && k != z && dd != null && k.mozg.Wolny && !dd.Zajety && Los(.75f)) { dd.Przerwij(); k.Rozkaz("Stoi", L(5f, 9f), .6f); dd.Patrz_(tam + Vector3.up * 2f); } }
        yield return Czekaj(L(5f, 9f)); NiePatrz(); if (z.stado) foreach (var k in z.stado.Sztuki) { var dd = D(k); if (k && k != z && dd != null) dd.NiePatrz_(); } yield return Rob("Rozglada_sie", 8f, .5f);
    }
    IEnumerator Prysznic() { yield return Zerknij(L(1f, 2f)); z.Tryska(); yield return Czekaj(5.2f); if (Los(.35f)) { z.Tryska(); yield return Czekaj(5.2f); } if (Los(.3f)) Glos("Trabienie", .7f); yield return Stoj(L(2f, 5f)); }
    IEnumerator Odpoczynek() { float h = Natura.Godzina; bool noc = h > 20.5f || h < 5.5f; if (!noc) yield return DoCienia(); var d = D(Ktos(20f * S, 1)); if (d != null && Los(.4f) && Zapros(d, 1.1f)) yield return WParze(d, L(25f, 55f), false); else yield return Drzemka(L(40f, 100f), noc && Los(.25f) && !Wodz); }
    IEnumerator Przepychanka() { var d = D(Ktos(40f * S, 1)); if (d == null || d.Zw == (z.stado ? z.stado.Wodz : null) || !Zapros(d, 1.2f)) { yield return Zerknij(L(2f, 4f)); yield break; } yield return Sparing(d, Random.Range(2, 5), "Trabienie"); Glos("Pomruk", .7f); }
    IEnumerator Zabawa() { var d = D(Ktos(40f * S, 2)); if (!Zapros(d, 1.2f)) { yield return Udawana(); yield break; } yield return Gonitwa(d, Random.Range(2, 5), .9f, "Trabienie"); }
    IEnumerator PodMatka() { var ma = z.stado ? z.stado.Dorosly(P) : null; if (!ma) { yield return Zerknij(2f); yield break; } yield return Idz(Bok(ma, Los(.5f) ? 1f : -1f, -.3f * S), 1f); Patrz(ma.transform.position + Vector3.up * ma.B.srodek * .7f * ma.Skala, .9f); yield return Stoj(L(10f, 24f)); NiePatrz(); }
    // slonie rusza biegiem na doroslego albo w pusta strone, staje, trabi i wraca do matki
    IEnumerator Udawana()
    {
        var cel = Ktos(30f * S, 1); Vector3 q; var k = cel ? cel.transform.position - P : Quaternion.Euler(0f, L(0f, 360f), 0f) * Vector3.forward; k.y = 0f; if (!z.Grunt(P + k.normalized * Mathf.Min(k.magnitude - 3f * S, L(6f, 11f) * S), out q)) yield break; yield return Idz(q, .9f, true); z.Rozkaz("Reaguje", 4.6f, .2f); yield return Czekaj(L(2.5f, 4f));
        var ma = z.stado ? z.stado.Dorosly(P) : null; if (ma) yield return Idz(Bok(ma, Los(.5f) ? 1f : -1f), 1f, Los(.5f));
    }
}

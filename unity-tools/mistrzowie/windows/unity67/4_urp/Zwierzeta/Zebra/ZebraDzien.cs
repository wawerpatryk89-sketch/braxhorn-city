// CHARAKTER ZEBRY (wlasciciel, 26.12.2026, 23:52: dlugi i osobny charakter kazdego zwierzecia). Z obserwacji prawdziwych: wiekszosc dnia sie pasa, ale zawsze ktoras stoi z glowa w gorze;
// odpoczywaja parami, glowa przy zadzie drugiej, i skubia sobie grzbiety; ogier obchodzi stado i zagania te, ktore odeszly; mlode ogiery mierza sie, stajac deba i kasajac; zrebieta bryka wokol matek;
// tarzaja sie w kurzu; wolaja sie szczekliwym glosem, gdy ktoras zostanie z tylu.
using System.Collections; using System.Collections.Generic; using UnityEngine;

public sealed class ZebraDzien : DzienStadny
{
    public ZebraDzien(Zwierze k, Charakter c) : base(k, c) { }
    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool noc = h > 20.5f || h < 5.5f, upal = h > 11.5f && h < 15f, zywo = h > 5.5f && h < 10f || h > 16f && h < 20f; bool straz = z.stado && z.stado.Czuwa(z);
        if (Mlode) { yield return new Sc("brykanie", noc ? .3f : 3f, 35f, Brykanie); yield return new Sc("przy matce", 2f, 45f, PrzyMatce); yield return new Sc("pasienie", 1.5f, 20f, () => Pas(L(12f, 25f))); yield return new Sc("drzemka", upal || noc ? 2.8f : .4f, 90f, () => Drzemka(L(30f, 70f), true)); yield return new Sc("gonitwa zrebiat", noc ? .2f : 2f, 60f, Galop); yield break; }
        yield return new Sc("pasienie", noc ? 1f : 4f, 8f, () => Pas(L(25f, 60f)));
        yield return new Sc("pasienie obok drugiej", 1.5f, 60f, PasObok);
        yield return new Sc("iskanie", 1.6f * wesoly, 110f, Iskanie);
        yield return new Sc("warta", straz ? 4.5f : .5f, 60f, () => Warta(L(16f, 34f)));
        yield return new Sc("ogier obchodzi stado", odwazny > .55f ? 1.8f : 0f, 150f, Ogier);
        yield return new Sc("proba sil", (odwazny > .4f ? 1.1f : .2f) * (zywo ? 1.4f : .6f), 150f, ProbaSil);
        yield return new Sc("kapiel w kurzu", noc ? 0f : 1f, 200f, Kurz);
        yield return new Sc("drzemka", (upal ? 3f : noc ? 3.6f : .5f) * (.6f + leniwy), 100f, DrzemkaZ);
        yield return new Sc("drapanie o pien", .8f, 160f, () => OPien(L(5f, 10f), "Parskniecie"));
        yield return new Sc("wolanie", .4f + gadula * .8f, 140f, () => Wolanie("Szczek", Random.Range(2, 4), 2.2f));
        yield return new Sc("ciekawosc", .6f + ciekawski, 100f, Ciekawosc);
        yield return new Sc("galop dla zabawy", (zywo ? 1.1f : .2f) * wesoly, 170f, Galop);
    }
    IEnumerator PasObok() { var o = Ktos(22f * S, 1); if (o) { yield return Idz(Bok(o, Los(.5f) ? 1f : -1f, L(-.5f, .5f) * S), .9f); yield return Przodem(P + o.transform.forward * 10f, 25f); } yield return Pas(L(20f, 45f), 2.5f); }
    IEnumerator Iskanie() { var d = D(Ktos(24f * S, 1)); if (!Zapros(d, 1.2f)) { yield return Pas(L(10f, 20f)); yield break; } yield return WParze(d, L(10f, 22f), true, "Parskniecie"); }
    IEnumerator DrzemkaZ()
    {
        float h = Natura.Godzina; bool noc = h > 20.5f || h < 5.5f; if (!noc) yield return DoCienia(); var d = D(Ktos(18f * S, 1)); if (d != null && Los(.6f) && Zapros(d, 1.1f)) { yield return WParze(d, L(25f, 60f), true); yield break; } yield return Drzemka(L(30f, 80f), noc && Los(.35f) && !(z.stado && z.stado.Czuwa(z)));
    }
    IEnumerator Kurz() { Vector3 q; if (Obok(3f, 8f, out q)) yield return Idz(q, .9f); yield return Stoj(L(.8f, 1.6f)); int n = Random.Range(1, 3); for (int i = 0; i < n; i++) { z.Rozkaz("Spi", 9f, .9f); yield return Czekaj(L(4f, 7f)); z.Rozkaz("Stoi", 3f, .9f); yield return Czekaj(1.8f); } Glos("Parskniecie", .8f); yield return Zerknij(L(1f, 2f)); }
    IEnumerator Ciekawosc()
    {
        var o = m.CosBlisko(70f * S); if (!o) { yield return Zerknij(L(2f, 4f)); yield break; } yield return Przodem(o.transform.position, 20f); Patrz(Glowa(o)); yield return Stoj(L(3f, 6f)); Vector3 q; var k = o.transform.position - P; k.y = 0f; if (k.magnitude > 25f * S && z.Grunt(P + k.normalized * L(3f, 6f) * S, out q) && Pl(q, Dom) < R * 2f) { yield return Idz(q, .8f); yield return Stoj(L(3f, 7f)); } Glos("Parskniecie", .7f); NiePatrz();
    }
    IEnumerator Galop() { var d = D(Ktos(30f * S, Mlode ? 2 : 1)); if (!Zapros(d, 1.1f)) { for (int i = 0; i < Random.Range(2, 4); i++) { Vector3 q; if (!Obok(8f, 15f, out q)) break; yield return Idz(q, .85f, true); } yield break; } yield return Gonitwa(d, Random.Range(2, 4), .85f, "Parskniecie"); }
    IEnumerator ProbaSil() { var d = D(Ktos(30f * S, 1)); if (d == null || d.odwazny < .25f || !Zapros(d, 1.2f)) { yield return Zerknij(L(2f, 4f)); yield break; } yield return Sparing(d, Random.Range(3, 7), "Szczek"); if (Los(.4f)) yield return Gonitwa(d, 1, .9f); }
    // ogier: okraza stado, przystaje twarza na zewnatrz, a sztuke, ktora odeszla za daleko, zagania z powrotem
    IEnumerator Ogier()
    {
        int n = Random.Range(4, 7); float kat = L(0f, 360f), zn = Los(.5f) ? 1f : -1f; for (int i = 0; i < n; i++)
        {
            Zwierze daleko = null; if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.mozg != null && o.mozg.Wolny && Pl(o.transform.position, Srodek) > R * 1.9f) daleko = o;
            if (daleko) { var od = daleko.transform.position - Srodek; od.y = 0f; Vector3 w; if (z.Grunt(daleko.transform.position + od.normalized * (z.Przod + daleko.Tyl + 1.5f * S), out w)) { yield return Idz(w, 1f, true); Glos("Szczek", .9f); var dd = D(daleko); if (dd != null) dd.Przerwij(); daleko.RozkazIdz(daleko.DomP, true, .8f); yield return Stoj(L(1.5f, 3f)); } continue; }
            Vector3 q = P; bool jest = false; for (int k = 0; k < 6 && !jest; k++) { kat += zn * L(45f, 80f); jest = z.Grunt(Srodek + Quaternion.Euler(0f, kat, 0f) * Vector3.forward * R * L(1.3f, 1.7f), out q); } if (!jest) break; yield return Idz(q, 1.1f); var na = P - Srodek; na.y = 0f; yield return Przodem(P + na.normalized * 20f, 25f);
            if (Los(.5f)) yield return Rob("Rozglada_sie", L(4f, 6.4f), .4f); else { yield return Zerknij(L(2f, 4f)); if (Los(.4f)) Glos("Parskniecie", .7f); }
        }
    }
    IEnumerator Brykanie()
    {
        var ma = z.stado ? z.stado.Dorosly(P) : null; var c = ma ? ma.transform.position : P; int n = Random.Range(3, 6); float kat = L(0f, 360f), zn = Los(.5f) ? 1f : -1f; for (int i = 0; i < n; i++) { Vector3 q; kat += zn * L(70f, 130f); if (!z.Grunt(c + Quaternion.Euler(0f, kat, 0f) * Vector3.forward * L(4f, 7.5f) * S, out q)) continue; yield return Idz(q, .9f, true); if (Los(.4f)) { z.Rozkaz("Reaguje", 1.6f, .15f); yield return Czekaj(L(.9f, 1.5f)); } }
        if (ma) yield return Idz(Bok(ma, Los(.5f) ? 1f : -1f), 1f);
    }
    IEnumerator PrzyMatce() { var ma = z.stado ? z.stado.Dorosly(P) : null; if (!ma) { yield return Zerknij(2f); yield break; } yield return Idz(Bok(ma, Los(.5f) ? 1f : -1f, .2f * S), 1f); yield return Przodem(ma.transform.position, 30f); Patrz(ma.transform.position + Vector3.up * ma.B.srodek * .8f * ma.Skala, .9f); yield return Stoj(L(8f, 20f)); NiePatrz(); }
}

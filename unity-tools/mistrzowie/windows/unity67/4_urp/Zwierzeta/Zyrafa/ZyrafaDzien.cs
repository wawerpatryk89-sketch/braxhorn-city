// CHARAKTER ZYRAFY (wlasciciel, 26.12.2026, 23:52: dlugi i osobny charakter kazdego zwierzecia). Z obserwacji prawdziwych: prawie caly dzien skubia korony drzew i przechodza od drzewa do drzewa;
// dlugo stoja i przezuwaja; widza najdalej ze wszystkich, wiec wpatruja sie bez ruchu w to, co je zaniepokoi; samce mierza sie, stajac bok w bok i bijac szyjami; do picia rozstawiaja przednie nogi
// i przedtem dlugo sie rozgladaja; mlode trzymaja sie razem i biegaja; spia krotko, zwykle na stojaco.
using System.Collections; using System.Collections.Generic; using UnityEngine;

public sealed class ZyrafaDzien : DzienStadny
{
    public ZyrafaDzien(Zwierze k, Charakter c) : base(k, c) { }
    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool noc = h > 20.5f || h < 5.5f, upal = h > 11.5f && h < 15f; bool straz = z.stado && z.stado.Czuwa(z);
        if (Mlode) { yield return new Sc("bieganie w zlobku", noc ? .2f : 2.2f, 50f, Bieganie); yield return new Sc("przy matce", 2f, 45f, PrzyMatce); yield return new Sc("skubanie", 1.5f, 20f, () => Pas(L(12f, 24f), 2.5f)); yield return new Sc("drzemka", noc ? 2.6f : upal ? 1f : .2f, 100f, () => Drzemka(L(30f, 70f), true)); yield break; }
        yield return new Sc("skubanie koron", noc ? 1.2f : 4f, 8f, Korony);
        yield return new Sc("przezuwanie", upal ? 3f : 2f, 60f, Przezuwa);
        yield return new Sc("warta z wysoka", straz ? 4f : 1f, 60f, () => Warta(L(18f, 36f)));
        yield return new Sc("wpatrzona", .8f + ciekawski, 90f, Wpatrzona);
        yield return new Sc("walka szyjami", (odwazny > .5f ? 1.2f : .1f) * (noc ? .2f : 1f), 200f, Szyje);
        yield return new Sc("spacer we dwie", 1f, 150f, WeDwie);
        yield return new Sc("ocieranie szyi", .8f, 170f, () => OPien(L(6f, 12f)));
        yield return new Sc("drzemka", (noc ? 3f : upal ? 1.2f : .2f) * (.6f + leniwy), 120f, () => Drzemka(L(40f, 90f), Natura.Noc && Los(.2f) && !(z.stado && z.stado.Czuwa(z))));
        yield return new Sc("picie z rozkrokiem", m.Pragnienie > .5f ? 1.6f : 0f, 240f, Picie);
    }
    IEnumerator Korony()
    {
        int drzew = Random.Range(1, 4); for (int i = 0; i < drzew; i++)
        {
            Vector3 pi; float r; if (!Natura.Drzewo(P, 30f * S, out pi, out r) || Pl(pi, Dom) > R * 2.6f) { yield return Pas(L(15f, 30f), 3f); yield break; } var d = P - pi; d.y = 0f; d = d.sqrMagnitude < .1f ? Vector3.forward : d.normalized; Vector3 q; if (!z.Grunt(pi + Quaternion.Euler(0f, L(-50f, 50f), 0f) * d * (r + z.Przod + 1.2f * S), out q)) continue; yield return Idz(q, .9f); yield return Przodem(pi, 20f);
            int n = Random.Range(1, 3); for (int k = 0; k < n; k++) { yield return Rob("Je", L(12f, 24f), .8f); m.Zjadl(.08f); if (Los(.5f)) yield return Zerknij(L(2f, 4.5f)); }
        }
    }
    IEnumerator Przezuwa() { float kon = Time.time + L(25f, 60f); if (Natura.Upal) yield return DoCienia(); while (Time.time < kon) { yield return Stoj(L(6f, 14f)); if (Los(.6f)) yield return Zerknij(L(2.5f, 5f)); if (Los(.15f)) Glos("Parskniecie", .5f); } }
    // zyrafa widzi daleko: staje przodem do tego, co ja zaciekawilo, i dlugo patrzy bez ruchu; czasem podchodzi kilka krokow
    IEnumerator Wpatrzona()
    {
        var o = m.CosBlisko(110f * S); if (!o) { yield return Rob("Rozglada_sie", 8f, .4f); yield break; } yield return Przodem(o.transform.position, 18f); Patrz(Glowa(o)); yield return Stoj(L(8f, 18f)); Vector3 q; var k = o.transform.position - P; k.y = 0f;
        if (ciekawski > .5f && k.magnitude > 35f * S && z.Grunt(P + k.normalized * L(3f, 6f) * S, out q) && Pl(q, Dom) < R * 2f) { yield return Idz(q, .8f); yield return Stoj(L(6f, 12f)); } if (Los(.4f)) Glos("Parskniecie", .7f); NiePatrz();
    }
    // staja bok w bok, w te sama strone, i na zmiane bija szyjami; slabszy odchodzi
    IEnumerator Szyje()
    {
        var d = D(Ktos(40f * S, 1)); if (d == null || d.odwazny < .3f || !Zapros(d, 1.2f)) { yield return Zerknij(L(2f, 4f)); yield break; } var o = d.Zw; o.Rozkaz("Stoi", 40f, .5f); float strona = Vector3.Dot(P - o.transform.position, o.transform.right) < 0f ? -1f : 1f; yield return Idz(Bok(o, strona), .9f); yield return Przodem(P + o.transform.forward * 10f, 18f);
        int n = Random.Range(3, 7); for (int i = 0; i < n && o && o.isActiveAndEnabled; i++) { var kto = i % 2 == 0 ? z : o; var drugi = kto == z ? o : z; kto.Rozkaz("Reaguje", 4f, .25f); (kto == z ? this : d).Patrz_(Glowa(drugi)); yield return Czekaj(L(2.2f, 3.4f)); (kto == z ? this : d).NiePatrz_(); drugi.Rozkaz("Stoi", 4f, .3f); yield return Czekaj(L(.8f, 2f)); }
        bool wygral = odwazny >= d.odwazny; var prz = wygral ? o : z; Vector3 q; if (prz.Grunt(prz.transform.position + prz.transform.forward * L(8f, 14f) * S, out q)) { prz.RozkazIdz(q, false, 1.1f); (wygral ? z : o).Rozkaz("Stoi", 6f, .4f); yield return Czekaj(L(3f, 5f)); } Glos("Parskniecie", .6f);
    }
    IEnumerator WeDwie() { var d = D(Ktos(35f * S, 1)); if (!Zapros(d, 1.1f)) { yield return Korony(); yield break; } yield return Spacer(d, L(18f, 30f), .9f); yield return Zerknij(L(2f, 4f)); }
    IEnumerator Picie()
    {
        Vector3 b; if (!z.stado || !z.stado.DoWody(P, out b) || Pl(b, Dom) > R * 3f) { yield break; } yield return Idz(b, .9f); yield return Rob("Rozglada_sie", 8f, .4f); yield return Zerknij(L(3f, 6f));
        int n = Random.Range(2, 4); for (int i = 0; i < n; i++) { z.Rozkaz("Stoi", 14f, .5f); if (Po) { Po.Przysiad = .7f; Po.SzyjaDol = 1f; } yield return Czekaj(L(5f, 8f)); if (Po) { Po.Przysiad = 0f; Po.SzyjaDol = 0f; } yield return Zerknij(L(2.5f, 5f)); } m.Napil();
    }
    IEnumerator Bieganie() { var d = D(Ktos(35f * S, 2)); if (!Zapros(d, 1.2f)) { for (int i = 0; i < Random.Range(2, 4); i++) { Vector3 q; if (!Obok(7f, 13f, out q)) break; yield return Idz(q, .85f, true); yield return Stoj(L(.5f, 1.5f)); } yield break; } yield return Gonitwa(d, Random.Range(2, 4), .85f); }
    IEnumerator PrzyMatce() { var ma = z.stado ? z.stado.Dorosly(P) : null; if (!ma) { yield return Zerknij(2f); yield break; } yield return Idz(Bok(ma, Los(.5f) ? 1f : -1f, .2f * S), 1f); Patrz(ma.transform.position + Vector3.up * ma.B.srodek * .9f * ma.Skala, .9f); yield return Stoj(L(8f, 20f)); NiePatrz(); }
}

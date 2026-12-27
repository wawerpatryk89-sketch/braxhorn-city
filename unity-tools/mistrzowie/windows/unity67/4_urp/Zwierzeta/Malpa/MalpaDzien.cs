// CHARAKTER KAPUCYNKI (wlasciciel, 26.12.2026, 23:52: dlugi i osobny charakter kazdego zwierzecia). Z obserwacji prawdziwych: stado caly dzien szuka jedzenia i siada, zeby zjesc owoc;
// jedna zawsze stoi na dwoch nogach i pilnuje, a na widok drapieznika krzyczy; iskaja sie parami; mlode gonia sie bez przerwy; silniejsza zabiera owoc slabszej;
// sa ciekawskie: podchodza do czlowieka na kilka krokow, staja slupka i patrza, a gdy ruszy w ich strone, uciekaja; w upale drzemia przytulone.
using System.Collections; using System.Collections.Generic; using UnityEngine;

public sealed class MalpaDzien : DzienStadny
{
    public MalpaDzien(Zwierze k, Charakter c) : base(k, c) { }
    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool noc = h > 20f || h < 5.5f, upal = h > 11.5f && h < 15f; bool straz = z.stado && z.stado.Czuwa(z); var ma = z as Malpa; float gr = Natura.GraczPieszo ? Pl(P, Natura.Gracz) : 1e9f;
        if (noc) { yield return new Sc("sen", 5f, 10f, () => Przytul(L(60f, 140f))); yield return new Sc("warta", straz ? 2f : .2f, 60f, () => Warta(L(12f, 24f))); yield break; }
        yield return new Sc("wspinaczka na drzewo", ma != null && ma.MaDrzewa ? 3.4f * (.6f + wesoly) : 0f, 40f, NaDrzewo);
        yield return new Sc("szukanie owocow", 4f, 6f, Owoce);
        yield return new Sc("warta na dwoch nogach", straz ? 4f : .7f, 50f, () => Warta(L(12f, 26f)));
        yield return new Sc("iskanie", 1.8f * (.5f + wesoly), 90f, Iskanie);
        yield return new Sc("gonitwa", (Mlode ? 3.2f : 1.3f) * wesoly, 50f, Gon);
        yield return new Sc("zabranie owocu", (.4f + odwazny) * (Mlode ? .3f : 1f), 110f, Zabierz);
        yield return new Sc("ciekawosc do czlowieka", gr > 9f * S && gr < 34f * S ? 3f * (.4f + ciekawski) : 0f, 70f, DoCzlowieka);
        yield return new Sc("drzemka", (upal ? 3f : .5f) * (.5f + leniwy), 110f, () => Przytul(L(30f, 70f)));
        yield return new Sc("nawolywanie", .5f + gadula, 90f, () => Wolanie("Zew", Random.Range(1, 3), 2.4f));
        yield return new Sc("pod drzewem", 1f, 100f, PodDrzewem);
        yield return new Sc("klotnia", .5f + .6f * odwazny, 140f, Klotnia);
    }
    // wchodzi na pien, wisi i rozglada sie, przenosi sie wyzej albo nizej, schodzi. Reszte robi Malpa.cs; tu scena tylko czeka, az malpa wroci na ziemie.
    IEnumerator NaDrzewo() { var ma = z as Malpa; if (ma == null || !ma.NaDrzewo(null, 22f)) { yield return Owoce(); yield break; } yield return (System.Func<bool>)(() => ma.Drzewo_ == Malpa.Dr.Nie); }
    IEnumerator Owoce()
    {
        int n = Random.Range(2, 5); for (int i = 0; i < n; i++) { Vector3 q; if (!Obok(1.5f, 5f, out q)) break; yield return Idz(q, 1f, Los(.2f)); if (Los(.35f)) { yield return Rob("Rozglada_sie", L(3f, 5f), .25f); continue; } yield return Rob("Je", 7f * Random.Range(1, 3), .45f); m.Zjadl(.08f); if (Los(.3f)) Glos("Szczebiot", .5f); }
    }
    IEnumerator Iskanie() { var d = D(Ktos(14f * S)); if (!Zapros(d, 1.3f)) { yield return Owoce(); yield break; } yield return WParze(d, L(10f, 24f), true, "Szczebiot"); }
    IEnumerator Gon() { var d = D(Ktos(18f * S, Mlode ? 2 : 0)); if (!Zapros(d, 1.2f)) { for (int i = 0; i < Random.Range(2, 5); i++) { Vector3 q; if (!Obok(3f, 7f, out q)) break; yield return Idz(q, 1f, true); } yield break; } Glos("Szczebiot", .7f); yield return Gonitwa(d, Random.Range(3, 6), 1f, "Szczebiot"); }
    // silniejsza podchodzi do jedzacej, straszy ja i siada na jej miejscu
    IEnumerator Zabierz()
    {
        Zwierze o = null; if (z.stado) foreach (var k in z.stado.Sztuki) if (k && k != z && k.Stan == "Je" && k.mozg != null && k.mozg.Wolny && Pl(k.transform.position, P) < 16f * S) o = k; var d = D(o); if (d == null || d.odwazny > odwazny || !Zapros(d, 2f)) { yield return Owoce(); yield break; }
        var miejsce = o.transform.position; yield return Idz(Przed(z, o, z.Przod + o.Przod + .3f * S), 1f, true); z.Rozkaz("Reaguje", 3.2f, .1f); yield return Czekaj(.7f); var od = o.transform.position - P; od.y = 0f; Vector3 w; if (o.Grunt(o.transform.position + od.normalized * L(3f, 5f) * S, out w)) o.RozkazIdz(w, true, 1f); yield return Czekaj(1.6f); yield return Idz(miejsce, 1f); yield return Rob("Je", 7f, .45f); if (o) { o.Rozkaz("Rozglada_sie", 5f, .3f); }
    }
    // podchodzi do czlowieka na kilka krokow, staje slupka i patrzy; nie podchodzi blizej, niz pozwala strach
    IEnumerator DoCzlowieka()
    {
        var g = Natura.Gracz; var k = P - g; k.y = 0f; if (k.sqrMagnitude < 1f) yield break; Vector3 q; if (!z.Grunt(g + Quaternion.Euler(0f, L(-35f, 35f), 0f) * k.normalized * L(8.6f, 10.5f) * S, out q) || Pl(q, Dom) > R * 3f) { yield return Rob("Rozglada_sie", 5f, .25f); yield break; }
        yield return Idz(q, 1f, Los(.4f)); int n = Random.Range(2, 5); for (int i = 0; i < n && Natura.GraczPieszo; i++) { yield return Przodem(Natura.Gracz, 25f); yield return Rob("Rozglada_sie", L(3.5f, 6f), .25f); if (Los(.4f)) Glos("Cwierkanie", .7f); if (Los(.3f) && Obok(1f, 2.5f, out q)) yield return Idz(q, 1f); }
    }
    IEnumerator Przytul(float ile) { var o = Ktos(12f * S, Mlode ? 1 : 0); if (!Natura.Noc) yield return DoCienia(); if (o) yield return Idz(Bok(o, Los(.5f) ? 1f : -1f, 0f), 1f); yield return Drzemka(ile, true); }
    IEnumerator PodDrzewem()
    {
        Vector3 pi; float r; if (!Natura.Drzewo(P, 16f * S, out pi, out r) || Pl(pi, Dom) > R * 2.6f) { yield return Owoce(); yield break; } var d = P - pi; d.y = 0f; d = d.sqrMagnitude < .1f ? Vector3.forward : d.normalized; Vector3 q; if (!z.Grunt(pi + d * (r + z.Przod + .3f * S), out q)) yield break; yield return Idz(q, 1f, Los(.5f)); yield return Przodem(pi, 25f); yield return Rob("Rozglada_sie", L(4f, 6.5f), .25f); if (Los(.6f)) { yield return Rob("Je", 7f, .45f); m.Zjadl(.08f); }
    }
    IEnumerator Klotnia() { var d = D(Ktos(14f * S, 1)); if (d == null || !Zapros(d, 1.2f)) { yield return Rob("Rozglada_sie", 5f, .25f); yield break; } yield return Sparing(d, Random.Range(2, 4)); }
}

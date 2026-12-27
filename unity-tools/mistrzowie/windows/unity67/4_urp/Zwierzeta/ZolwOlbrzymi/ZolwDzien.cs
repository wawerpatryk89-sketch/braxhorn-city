// DZIEN ZOLWIA (wlasciciel, 27.12.2026, 00:49: "Zaprogramuj zwierzeta odpowiednio, zeby nie bylo monotonii"). Z obserwacji prawdziwych zolwi olbrzymich: rano wychodza na slonce i dlugo sie grzeja, potem skubia trawe,
// w upal ida do cienia i drzemia, wieczorem jeszcze jedza, na noc chowaja sie do skorupy. Sa ciekawskie wobec siebie: podchodza, staja pyskiem w pysk i wyciagaja szyje. Chowanie sie przed czlowiekiem zostaje w ZolwOlbrzymi.cs.
// Zolw morski na plazy glownie lezy i grzeje sie, co jakis czas przesuwa sie kawalek; w wodzie plywa swoim kodem.
using System.Collections; using System.Collections.Generic; using UnityEngine;

public sealed class ZolwDzien : Dzien
{
    readonly ZolwOlbrzymi zo; readonly bool morski;
    public ZolwDzien(Zwierze k, Charakter c) : base(k, c) { zo = k as ZolwOlbrzymi; morski = k is ZolwMorski; }

    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool noc = h > 19.6f || h < 6f, rano = h >= 6f && h < 9.5f, wieczor = h > 16.5f && h <= 19.6f, upal = Natura.Upal;
        if (morski)
        {
            yield return new Sc("lezy na piasku", noc ? 6f : 3f, 0f, NaPiasku);
            yield return new Sc("kilka krokow", noc ? .4f : 1f + ciekawski, 70f, KilkaKrokow);
            yield return new Sc("patrzy", .7f, 50f, Patrzy);
            yield break;
        }
        if (noc) { yield return new Sc("noc w skorupie", 10f, 0f, Noc); yield break; }
        yield return new Sc("skubanie trawy", upal ? 1.2f : rano ? 2f : wieczor ? 4f : 3f, 0f, Skubie);
        yield return new Sc("wygrzewanie", rano ? 4f : upal ? 0f : .5f, 90f, Wygrzewa);
        yield return new Sc("do cienia", upal ? 4f : .15f, 110f, DoCienia);
        yield return new Sc("drzemka", (.4f + leniwy * 1.5f) * (upal ? 1.7f : 1f), 130f, Drzemka);
        yield return new Sc("wedrowka", (.4f + ciekawski * 1.2f) * (upal ? .4f : 1f), 160f, Wedrowka);
        yield return new Sc("patrzy", .8f, 60f, Patrzy);
        yield return new Sc("do drugiego zolwia", .4f + wesoly * .9f, 220f, DoDrugiego);
    }

    float R { get { return Mathf.Max(4f, z.promien) * S; } }
    bool Kolo(float od, float doIlu, out Vector3 w) { for (int i = 0; i < 16; i++) { var k = Random.insideUnitCircle.normalized * L(od, doIlu) * S; if (z.Grunt(P + new Vector3(k.x, 0f, k.y), out w) && Pl(w, z.DomP) < R) return true; } w = P; return false; }
    static bool WSloncu(Vector3 p) { var s = RenderSettings.sun; return s && !Physics.Raycast(p + Vector3.up * .8f, -s.transform.forward, 30f, ~0, QueryTriggerInteraction.Ignore); }
    IEnumerator Twarza(Zwierze k, Vector3 p) { if (!k || k.KatDo(p) < 16f) yield break; k.StanPrzodem(p); yield return Az(() => !k || k.Stan != "Chodzi", 9f); }
    ZolwOlbrzymi Drugi(float r) { ZolwOlbrzymi b = null; float bd = r * r; foreach (var q in Zwierze.Wszystkie) { var o = q as ZolwOlbrzymi; if (!o || o == z || !o.isActiveAndEnabled || o.Schowany || o.mozg == null || o.mozg.dzien == null) continue; float d = (o.transform.position - P).sqrMagnitude; if (d < bd) { bd = d; b = o; } } return b; }

    // ---------------- zolw olbrzymi ----------------
    IEnumerator Skubie() { int ile = Random.Range(2, 5); for (int i = 0; i < ile; i++) { Vector3 q; if (Kolo(.8f, 2.4f, out q)) yield return Idz(q); yield return Rob("Je", 7.5f, .5f); m.Zjadl(.12f); if (Los(.35f)) yield return Rob("Rozglada_sie", 8f, .5f); else yield return Rob("Stoi", L(1.5f, 4f), .5f); } }
    // rano szuka plamy slonca, staje bokiem do niego i grzeje sie dlugo, czasem podnosi glowe
    IEnumerator Wygrzewa()
    {
        if (!WSloncu(P)) { for (int i = 0; i < 8; i++) { Vector3 q; if (Kolo(1.5f, 5f, out q) && WSloncu(q)) { yield return Idz(q); break; } } }
        var s = RenderSettings.sun; if (s) { var bok = Vector3.Cross(Vector3.up, s.transform.forward); if (bok.sqrMagnitude > .01f) yield return Twarza(z, P + bok.normalized * 10f * (Los(.5f) ? 1f : -1f)); }
        float kon = Time.time + L(45f, 100f) * (.7f + leniwy * .6f); while (Time.time < kon) { yield return Rob("Stoi", L(14f, 30f), .6f); if (Los(.45f)) yield return Rob("Rozglada_sie", 8f, .6f); }
    }
    // w upal idzie pod drzewo albo skale (jesli jest blisko) i tam drzemie
    IEnumerator DoCienia()
    {
        if (WSloncu(P)) for (int i = 0; i < 5; i++) { Vector3 q; if (Natura.Cien(z, out q) && Pl(q, P) < 6f * S && Pl(q, z.DomP) < R * 1.3f) { yield return Idz(q); break; } }
        yield return Rob("Stoi", L(3f, 7f), .6f); yield return Rob("Spi", L(40f, 90f), 1.2f); yield return Rob("Rozglada_sie", 8f, .8f);
    }
    IEnumerator Drzemka() { yield return Rob("Stoi", L(2f, 5f), .6f); yield return Rob("Spi", L(30f, 70f) * (.7f + leniwy * .6f), 1.2f); yield return Rob("Stoi", L(2f, 5f), .8f); }
    // dluzsza droga z przystankiem w polowie: staje, rozglada sie, idzie dalej, na koncu skubie
    IEnumerator Wedrowka()
    {
        Vector3 q; if (!Kolo(3.5f, 6f, out q)) { yield return Patrzy(); yield break; } var pol = Vector3.Lerp(P, q, L(.4f, .6f)); Vector3 w; if (z.Grunt(pol, out w)) { yield return Idz(w); yield return Rob("Rozglada_sie", 8f, .5f); }
        yield return Idz(q); yield return Rob("Stoi", L(2f, 5f), .5f); if (Los(.6f)) { yield return Rob("Je", 7.5f, .5f); m.Zjadl(.12f); }
    }
    IEnumerator Patrzy() { yield return Rob("Rozglada_sie", morski ? 7f : 8f, .5f); yield return Rob("Stoi", L(3f, 7f), .5f); if (!morski && Natura.GraczPieszo && Pl(P, Natura.Gracz) < 12f * S && Pl(P, Natura.Gracz) > 5f * S && ciekawski > .4f) { yield return Twarza(z, Natura.Gracz); yield return Rob("Stoi", L(5f, 9f), .5f); } }
    // podchodzi do drugiego zolwia, staja pyskiem w pysk, wyciagaja szyje i patrza na siebie; potem ten drugi skubie dalej
    IEnumerator DoDrugiego()
    {
        var o = Drugi(7f * S); if (!o) { yield return Skubie(); yield break; } if (!Zapros(o.mozg.dzien, 1.2f)) { yield return Patrzy(); yield break; }
        o.Rozkaz("Stoi", 60f, .6f); var ku = P - o.transform.position; ku.y = 0f; if (ku.sqrMagnitude < .01f) ku = -o.transform.forward; Vector3 q; if (!z.Grunt(o.transform.position + ku.normalized * (z.Przod + o.Przod + .25f * S), out q)) yield break;
        yield return Idz(q); if (!o) yield break; yield return Twarza(z, o.transform.position); if (!o) yield break; yield return Twarza(o, P);
        int ile = Random.Range(2, 4); for (int i = 0; i < ile && o && !o.Schowany; i++) { (i % 2 == 0 ? (Zwierze)z : o).Rozkaz("Rozglada_sie", 8f, .6f); (i % 2 == 0 ? (Zwierze)o : z).Rozkaz("Stoi", 9f, .6f); yield return Czekaj(L(7f, 9f)); }
        if (o && !o.Schowany) o.Rozkaz("Je", 7.5f, .6f); yield return Rob("Stoi", L(3f, 6f), .6f);
    }
    // noc: chowa sie do skorupy i wychodzi dopiero rano
    IEnumerator Noc() { if (!zo) { yield return Rob("Spi", L(60f, 120f), 1.2f); yield break; } yield return Rob("Stoi", L(2f, 6f), .6f); zo.SchowajNaNoc(); yield return Czekaj(3f); yield return Az(() => !zo || !zo.Schowany, 1e6f); yield return Rob("Stoi", L(4f, 8f), .6f); }

    // ---------------- zolw morski na plazy ----------------
    IEnumerator NaPiasku() { float kon = Time.time + L(60f, 150f) * (.7f + leniwy * .6f); while (Time.time < kon) { yield return Rob("Spi", L(25f, 55f), 1.2f); if (Los(.35f)) yield return Rob("Rozglada_sie", 7f, .8f); } }
    IEnumerator KilkaKrokow() { Vector3 q; yield return Rob("Stoi", L(2f, 4f), .8f); if (Kolo(.8f, 2.2f, out q)) yield return Idz(q); yield return Rob("Stoi", L(3f, 6f), .6f); if (Los(.4f)) yield return Rob("Rozglada_sie", 7f, .6f); yield return Rob("Spi", L(20f, 40f), 1.2f); }
}

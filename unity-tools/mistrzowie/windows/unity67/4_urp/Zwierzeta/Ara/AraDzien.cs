// DZIEN ARY (wlasciciel, 27.12.2026, 00:49: "Zaprogramuj zwierzeta odpowiednio, zeby nie bylo monotonii"). Ara nie ma Charakteru (nie poluje i nie walczy): jej dzien to stado, para, jedzenie, glos i lot.
// Kazda ara ma stale usposobienie: gadula wola czesciej, odwazna zabiera ziarno i podchodzi blizej czlowieka, leniwa drzemie w upal. Strach przed czlowiekiem i zrywanie sie calego stada zostaja w Ara.cs i przerywaja kazda scene.
using System; using System.Collections; using System.Collections.Generic; using UnityEngine; using Random = UnityEngine.Random;

public sealed class AraDzien : Dzien
{
    readonly Ara a;
    public AraDzien(Ara kto) : base(kto, null) { a = kto; }

    protected override IEnumerable<Sc> Sceny(float h)
    {
        bool noc = h > 19.8f || h < 5.6f, swit = h >= 5.6f && h < 7.6f, zmierzch = h > 18.2f && h <= 19.8f, upal = Natura.Upal; float gd = Pl(P, Natura.Gracz);
        if (noc) { yield return new Sc("sen przy stadzie", 9f, 0f, Sen); yield return new Sc("czuwanie", .35f, 90f, Czujka); yield break; }
        if (Daleko) { yield return new Sc("powrot do stada", 20f, 0f, Powrot); yield break; }
        // wiekszosc dnia w powietrzu: stado zrywa sie, robi rundy nad koronami albo plaza i siada na krotko (28.12.2026, 22:45)
        yield return new Sc("lot stada", 4.5f + wesoly * 2f, 24f, LotStada);
        yield return new Sc("lot po okolicy", 3f + ciekawski * 2f, 20f, LotSamej);
        yield return new Sc("zerowanie", 1.3f, 14f, Zerowanie);
        yield return new Sc("czujka", .5f + odwazny * .8f, 45f, Czujka);
        yield return new Sc("nawolywanie", (swit ? 3f : zmierzch ? 1.5f : .45f) + gadula * 1.5f, 40f, Nawolywanie);
        yield return new Sc("we dwoje", .6f + wesoly * .9f, 55f, WeDwoje);
        yield return new Sc("klotnia o ziarno", .2f + odwazny * .8f, 75f, Klotnia);
        yield return new Sc("lot we dwoje", (swit || zmierzch ? 1.5f : .45f) * (.5f + wesoly), 110f, LotWeDwoje);
        yield return new Sc("oblot", .3f + ciekawski * .7f, 95f, Oblot);
        yield return new Sc("drzemka", (upal ? 2f : .2f) * (.4f + leniwy), 85f, Drzemka);
        if (Natura.GraczPieszo && !Natura.GraczBiegnie && gd > 5.5f * S && gd < 17f * S) yield return new Sc("ciekawosc", .5f + ciekawski * 2f, 60f, Ciekawosc);
        if (zmierzch) yield return new Sc("zlot na nocleg", 2.2f, 150f, Zlot);
    }

    // ---------------- pomocnicze ----------------
    float Rozrzut { get { return z.stado ? z.stado.rozrzut : 6f; } }
    bool Daleko { get { return Pl(P, a.DomP) > Mathf.Max(7f, Rozrzut * 1.4f); } }
    float G(float x) { return a.glos * x; }
    /// najblizsza wolna ara ze stada (na ziemi, nie zajeta, nie przestraszona)
    Ara Inna(float r, bool jedzaca = false)
    {
        Ara b = null; float bd = r * r; if (!z.stado) return null;
        foreach (var q in z.stado.Sztuki) { var o = q as Ara; if (!o || o == a || !o.isActiveAndEnabled || o.WLocie || o.dzien == null || o.dzien.Zajety || o.Stan == "Reaguje" || jedzaca && o.Stan != "Je") continue; float d = (o.transform.position - P).sqrMagnitude; if (d < bd) { bd = d; b = o; } }
        return b;
    }
    void Zabierz(Ara o) { o.dzien.Przerwij(); Przejmij(o.dzien); }
    bool Kolo(float r, out Vector3 w) { for (int i = 0; i < 14; i++) { var k = Random.insideUnitCircle * r; if (z.Grunt(P + new Vector3(k.x, 0f, k.y), out w) && Pl(w, a.DomP) < Rozrzut * 1.3f) return true; } w = P; return false; }
    bool PrzyDomu(float r, out Vector3 w) { for (int i = 0; i < 14; i++) { var k = Random.insideUnitCircle * r; if (z.Grunt(a.DomP + new Vector3(k.x, 0f, k.y), out w)) return true; } w = a.DomP; return false; }
    bool Dalej(float od, float doIlu, out Vector3 w) { for (int i = 0; i < 16; i++) { var k = Random.insideUnitCircle.normalized * L(od, doIlu) * S; if (z.Grunt(a.DomP + new Vector3(k.x, 0f, k.y), out w)) return true; } w = P; return false; }
    IEnumerator Lot(Vector3 p) { a.Lec(p); yield return Az(() => !a.WLocie, 45f); }
    /// drobnymi krokami odwraca sie przodem do punktu
    static IEnumerator Twarza(Zwierze k, Vector3 p) { if (!k || k.KatDo(p) < 14f) yield break; k.StanPrzodem(p); yield return Az(() => !k || k.Stan != "Chodzi", 5f); }
    /// inne ary ze stada odpowiadaja na glos, kazda po swojej chwili
    IEnumerator Odpowiedzi(int najwyzej)
    {
        if (!z.stado) yield break; var l = new List<Zwierze>(z.stado.Sztuki); int odp = 0;
        foreach (var q in l) { var o = q as Ara; if (!o || o == a || !o.isActiveAndEnabled || odp >= najwyzej || Pl(o.transform.position, P) > 45f * S || Random.value > .4f + (o.dzien != null ? o.dzien.gadula * .55f : 0f)) continue; odp++; yield return Czekaj(L(.5f, 1.4f)); if (o) o.GlosZ(o.WLocie || Los(.6f) ? "Zew" : "Cichy_glos", o.glos * L(.7f, 1f)); }
        if (odp > 0) yield return Czekaj(L(.6f, 1.2f));
    }

    // ---------------- sceny ----------------
    List<Vector3> Runda(float r0, float r1, int n) { var l = new List<Vector3>(); var c = a.DomP; float k = L(0f, 360f), zn = Los(.5f) ? 1f : -1f, r = L(r0, r1) * S; for (int i = 0; i < n; i++) { k += zn * L(48f, 82f); l.Add(c + Quaternion.Euler(0f, k, 0f) * Vector3.forward * r * L(.75f, 1.25f)); } Vector3 w; PrzyDomu(Rozrzut * .8f, out w); l.Add(w); return l; }
    // cale stado zrywa sie jedna po drugiej i razem robi rundy
    IEnumerator LotStada()
    {
        if (!z.stado) { yield return LotSamej(); yield break; } Glos("Zew", G(1f)); yield return Rob("Stoi", L(.3f, .7f), .2f); var tr = Runda(26f, 62f, Random.Range(5, 9)); int n = 1; foreach (var q in new List<Zwierze>(z.stado.Sztuki)) { var o = q as Ara; if (!o || o == a || !o.isActiveAndEnabled || o.WLocie || o.MaTrase || Los(.12f)) continue; o.LecTrasa(tr, .25f * n + L(0f, .3f), new Vector3(L(-1f, 1f) * (1.4f + .4f * n), 0f, L(-1f, 1f) * (1.4f + .4f * n))); n++; } a.LecTrasa(tr, .01f, Vector3.zero); yield return Czekaj(1f);
    }
    IEnumerator LotSamej() { if (Los(.5f + gadula * .4f)) Glos("Zew", G(1f)); yield return Rob("Stoi", L(.3f, .8f), .2f); a.LecTrasa(Runda(18f, 48f, Random.Range(3, 7)), .01f, Vector3.zero); yield return Czekaj(1f); }
    // chodzi po ziemi i dziobie: kilka miejsc po kolei, miedzy nimi rozglada sie albo chwile stoi
    IEnumerator Zerowanie()
    {
        int ile = Random.Range(2, 5); for (int i = 0; i < ile; i++) { Vector3 q; if (Kolo(L(.8f, 2.4f) * S, out q)) yield return Idz(q); yield return Rob("Je", 6f, .2f); if (Los(.45f)) yield return Rob("Rozglada_sie", L(3f, 5.5f), .25f); else yield return Rob("Stoi", L(.8f, 2.2f), .25f); }
    }
    // pilnuje: rozglada sie dlugo, a gdy czlowiek jest niedaleko, odwraca sie do niego i patrzy
    IEnumerator Czujka()
    {
        yield return Rob("Rozglada_sie", L(5f, 8f), .25f);
        if (Natura.GraczPieszo && Pl(P, Natura.Gracz) < 14f * S) { yield return Twarza(z, Natura.Gracz); if (Los(.4f + gadula * .4f)) Glos("Cichy_glos", G(.8f)); yield return Rob("Stoi", L(3f, 6f), .25f); } else yield return Rob("Stoi", L(1.5f, 3.5f), .25f);
        yield return Rob("Rozglada_sie", L(4f, 6f), .25f);
    }
    // wola, a stado odpowiada; rano robi sie z tego chor
    IEnumerator Nawolywanie()
    {
        yield return Rob("Stoi", .6f, .2f); Glos("Zew", G(1f)); yield return Czekaj(L(.5f, 1f)); yield return Odpowiedzi(3); if (Los(.6f)) { Glos("Zew", G(.9f)); yield return Czekaj(L(.8f, 1.5f)); if (Los(.5f)) yield return Odpowiedzi(2); }
        yield return Rob("Rozglada_sie", L(3f, 5f), .25f);
    }
    // para: podchodzi do drugiej, staja bokiem przy sobie, na zmiane rozgladaja sie i cicho gadaja; w upal razem drzemia
    IEnumerator WeDwoje()
    {
        var o = Inna(7f * S); if (!o) { yield return Czujka(); yield break; } Zabierz(o); o.Rozkaz("Stoi", 40f, .25f);
        var bok = o.transform.right * (Los(.5f) ? 1f : -1f) * .42f * S; Vector3 q; if (!z.Grunt(o.transform.position + bok, out q)) q = o.transform.position + bok;
        yield return Idz(q, 1f, Pl(P, q) > 3.2f * S); if (!o) yield break; yield return Twarza(z, o.transform.position); if (!o) yield break; yield return Twarza(o, P);
        int ile = Random.Range(3, 6); for (int i = 0; i < ile && o && !o.WLocie; i++) { bool ja = i % 2 == 0; Zwierze kto = ja ? (Zwierze)a : o, drugi = ja ? (Zwierze)o : a; kto.Rozkaz("Rozglada_sie", 5f, .3f); drugi.Rozkaz("Stoi", 6f, .3f); yield return Czekaj(L(3.4f, 5f)); }
        if (o && !o.WLocie && Natura.Upal && Los(.3f + leniwy * .4f)) { o.Rozkaz("Spi", 18f, .5f); yield return Rob("Spi", L(12f, 18f), .5f); }
    }
    // odwazniejsza podbiega do tej, ktora je, skrzeczy i zabiera jej miejsce; tamta odskakuje albo odlatuje kawalek
    IEnumerator Klotnia()
    {
        var o = Inna(6f * S, true); if (!o) o = Inna(4f * S); if (!o) { yield return Zerowanie(); yield break; } Zabierz(o); var cel = o.transform.position; var ku = cel - P; ku.y = 0f; if (ku.sqrMagnitude < .01f) ku = z.transform.forward;
        yield return Idz(cel - ku.normalized * .3f * S, 1f, true); if (!o) yield break; a.naSwoich = true; z.Rozkaz("Reaguje", 2.2f, .12f);      // skrzek jest w samym ruchu
        yield return Czekaj(L(.45f, .8f)); if (!o) yield break;
        if (Los(.3f)) { Vector3 q; if (PrzyDomu(Rozrzut, out q)) o.Lec(q); }
        else { Vector3 q; var od = o.transform.position - P; od.y = 0f; if (od.sqrMagnitude < .01f) od = z.transform.forward; if (!z.Grunt(o.transform.position + od.normalized * L(1.2f, 2f) * S, out q)) q = o.transform.position + od.normalized * S; o.RozkazIdz(q, true, 1f); }
        yield return Czekaj(1.7f); yield return Idz(cel); yield return Rob("Je", 6f, .2f); if (o && !o.WLocie && Los(.5f)) o.Rozkaz("Rozglada_sie", 4f, .3f);
        yield return Rob("Rozglada_sie", L(2.5f, 4f), .25f);
    }
    // ary lataja parami: wola, startuje, druga chwile po niej i obok; siadaja dalej, rozgladaja sie, wracaja razem
    IEnumerator LotWeDwoje()
    {
        Vector3 q; if (!Dalej(12f, 28f, out q)) yield break; var o = Inna(9f * S); if (o) { Zabierz(o); o.Rozkaz("Stoi", 6f, .25f); }
        Glos("Zew", G(1f)); yield return Rob("Stoi", L(.5f, 1f), .2f); var bok = Vector3.Cross(Vector3.up, q - P).normalized * (Los(.5f) ? 1.3f : -1.3f) * S; a.Lec(q);
        if (o) { yield return Czekaj(L(.3f, .7f)); if (o && !o.WLocie) o.Lec(q + bok); }
        yield return Az(() => !a.WLocie && (!o || !o.WLocie), 45f);
        if (o) { yield return Twarza(z, o.transform.position); if (o) o.Rozkaz("Rozglada_sie", 6f, .3f); } yield return Rob("Rozglada_sie", L(4f, 6f), .25f); if (Los(.5f)) { if (o && !o.WLocie) o.Rozkaz("Je", 6f, .2f); yield return Rob("Je", 6f, .2f); }
        Vector3 w; PrzyDomu(Rozrzut * .6f, out w); Glos("Zew", G(.9f)); a.Lec(w); if (o && !o.WLocie) { yield return Czekaj(L(.3f, .6f)); if (o && !o.WLocie) o.Lec(w + new Vector3(L(-1.5f, 1.5f), 0f, L(-1.5f, 1.5f))); }
        yield return Az(() => !a.WLocie && (!o || !o.WLocie), 45f);
    }
    // sama leci dalej od stada, siada, rozglada sie, wola i wraca
    IEnumerator Oblot()
    {
        Vector3 q; if (!Dalej(14f, 32f, out q)) yield break; if (Los(.5f + gadula * .4f)) Glos("Zew", G(1f)); yield return Rob("Stoi", L(.4f, 1f), .2f); yield return Lot(q);
        yield return Rob("Rozglada_sie", L(5f, 8f), .25f); if (Los(.5f)) yield return Rob("Je", 6f, .2f); if (Los(.6f)) { Glos("Zew", G(1f)); yield return Czekaj(L(.6f, 1.2f)); yield return Odpowiedzi(1); }
        Vector3 w; PrzyDomu(Rozrzut * .7f, out w); yield return Lot(w);
    }
    IEnumerator Powrot() { Vector3 w; PrzyDomu(Rozrzut * .7f, out w); if (Los(.5f)) Glos("Zew", G(.9f)); yield return Lot(w); yield return Rob("Rozglada_sie", L(2.5f, 4f), .25f); }
    // drzemie blisko drugiej; leniwa dluzej
    IEnumerator Drzemka() { yield return DoDrugiej(); yield return Rob("Stoi", L(1.5f, 3f), .3f); yield return Rob("Spi", L(14f, 28f) * (.7f + leniwy * .6f), .6f); yield return Rob("Rozglada_sie", L(2.5f, 4f), .4f); }
    IEnumerator DoDrugiej() { var o = Inna(8f * S); if (!o || Pl(P, o.transform.position) < 1.2f * S) yield break; var od = P - o.transform.position; od.y = 0f; Vector3 q; if (z.Grunt(o.transform.position + od.normalized * .55f * S, out q)) yield return Idz(q, 1f, Pl(P, q) > 3f * S); }
    // noc: wraca do stada, siada przy drugiej i spi; czasem budzi sie na chwile
    IEnumerator Sen() { if (Daleko) yield return Powrot(); if (a.Stan != "Spi") yield return DoDrugiej(); yield return Rob("Spi", L(70f, 140f), .8f); }
    // czlowiek stoi niedaleko: odwraca sie, patrzy, podchodzi kawalek (odwazna podbiega), ale zostaje poza jego zasiegiem
    IEnumerator Ciekawosc()
    {
        yield return Twarza(z, Natura.Gracz); yield return Rob("Stoi", L(1.5f, 3f), .25f); if (Los(.4f + gadula * .4f)) Glos("Cichy_glos", G(.8f));
        int ile = Random.Range(1, 3); for (int i = 0; i < ile; i++) { var g = Natura.Gracz; float d = Pl(P, g); if (!Natura.GraczPieszo || Natura.GraczBiegnie || d < 5f * S || d > 20f * S) break; var ku = g - P; ku.y = 0f; Vector3 q; if (!z.Grunt(P + ku.normalized * Mathf.Min(L(1.2f, 2.2f) * S, d - 4.6f * S), out q)) break; yield return Idz(q, 1f, odwazny > .6f); yield return Twarza(z, Natura.Gracz); yield return Rob(Los(.5f) ? "Rozglada_sie" : "Stoi", L(3f, 5f), .25f); }
        yield return Rob("Stoi", L(2f, 4f), .25f);
    }
    // o zmierzchu stado zbiera sie w jednym miejscu
    IEnumerator Zlot() { Glos("Zew", G(1f)); yield return Rob("Stoi", L(.5f, 1.2f), .2f); if (Pl(P, a.DomP) > 2.5f * S) { Vector3 w; PrzyDomu(1.6f * S, out w); yield return Lot(w); } yield return Odpowiedzi(2); yield return Rob("Rozglada_sie", L(4f, 7f), .25f); }
}

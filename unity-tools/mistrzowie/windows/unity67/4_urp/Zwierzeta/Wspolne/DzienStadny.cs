// WSPOLNE GESTY ZWIERZAT STADNYCH (wlasciciel, 26.12.2026, 23:52-23:54; 27.12, 00:49: "zaprogramuj zwierzeta odpowiednio, zeby nie bylo monotonii").
// Stado nadal samo wedruje, chodzi do wody i ucieka (Stado.cs, Charakter.cs). Tu jest to, co kazda sztuka robi w przerwach: pasie sie, drzemie, czuwa, zaczepia druga.
// Kazdy gatunek ma wlasny plik ze scenami i wybiera z tych gestow to, co do niego pasuje.
using System.Collections; using System.Collections.Generic; using UnityEngine;

public abstract class DzienStadny : Dzien
{
    protected DzienStadny(Zwierze k, Charakter c) : base(k, c) { }
    public override bool WStadzie { get { return true; } }
    protected Postawa Po { get { return z.postawa; } } protected Vector3 Dom { get { return z.DomP; } } protected float R { get { return z.stado ? z.stado.rozrzut : 9f * S; } } protected bool Mlode { get { return m.mlode; } }
    protected Vector3 Srodek { get { return z.stado ? z.stado.Srodek : P; } } protected bool Wodz { get { return z.stado && z.stado.Wodz == z; } }
    /// <summary>wolne miejsce kilka krokow stad, nie dalej niz stado pozwala</summary>
    protected bool Obok(float od, float doIlu, out Vector3 w) { for (int i = 0; i < 14; i++) { var k = Random.insideUnitCircle.normalized * L(od, doIlu) * S; if (z.Grunt(P + new Vector3(k.x, 0f, k.y), out w) && Pl(w, Dom) < R * 2.8f) return true; } w = P; return false; }
    /// <summary>ktos ze stada: dorosly, mlody albo ktokolwiek</summary>
    protected Zwierze Ktos(float r, int kto = 0) { var l = new List<Zwierze>(); if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.isActiveAndEnabled && o.mozg != null && o.mozg.Zyje && Pl(o.transform.position, P) < r && (kto == 0 || kto == 1 && !o.mozg.mlode || kto == 2 && o.mozg.mlode)) l.Add(o); return l.Count > 0 ? l[Random.Range(0, l.Count)] : null; }
    protected static Dzien D(Zwierze o) { return o && o.mozg != null ? o.mozg.dzien : null; }
    protected Zwierze Obcy(string gatunek, float r) { Zwierze b = null; float bd = r * r; foreach (var o in Zwierze.Wszystkie) { if (!o || !o.isActiveAndEnabled || !o.mozg_Zyje || o.Gatunek_ != gatunek) continue; float d = (o.transform.position - P).sqrMagnitude; if (d < bd) { bd = d; b = o; } } return b; }
    protected Vector3 Bok(Zwierze o, float strona, float tyl = 0f) { var p = o.transform.position + o.transform.right * strona * (o.Szer + z.Szer + .35f * S) - o.transform.forward * tyl; Vector3 w; return z.Grunt(p, out w) ? w : p; }
    protected IEnumerator Przodem(Vector3 p, float kat = 16f) { z.StanPrzodem(p); yield return Az(() => z.KatDo(p) < kat, 4f); z.Rozkaz("Stoi", 3f, .4f); }
    protected static IEnumerator Przodem(Zwierze k, Vector3 p) { k.StanPrzodem(p); yield return Az(() => k.KatDo(p) < 16f, 4f); k.Rozkaz("Stoi", 3f, .4f); }

    // ---- pojedyncze gesty
    protected IEnumerator Stoj(float ile) { z.Rozkaz("Stoi", ile + 1f, .5f); yield return Czekaj(ile); }
    protected IEnumerator Zerknij(float ile) { var o = m.CosBlisko(60f * S); Patrz(o && Los(.6f) ? Glowa(o) : P + Quaternion.Euler(0f, L(-80f, 80f), 0f) * z.transform.forward * 14f + Vector3.up * L(.8f, 2.2f)); z.Rozkaz("Stoi", ile + 1f, .5f); yield return Czekaj(ile); NiePatrz(); }
    /// <summary>pasie sie: kilka kesow, krok dalej, od czasu do czasu glowa w gore</summary>
    protected IEnumerator Pas(float ile, float krok = 3.5f)
    {
        float kon = Time.time + ile; while (Time.time < kon) { z.Rozkaz("Je", 40f, .8f); yield return Czekaj(L(6f, 13f)); m.Zjadl(.05f); if (Los(.3f)) yield return Zerknij(L(1.2f, 2.8f)); Vector3 q; if (Time.time < kon && Los(.75f) && z.Grunt(P + z.transform.forward * L(1.2f, krok) * S + z.transform.right * L(-1.5f, 1.5f) * S, out q) && Pl(q, Dom) < R * 1.6f) yield return Idz(q, .8f); else if (Time.time < kon && Obok(1.5f, krok, out q)) yield return Idz(q, .8f); }
    }
    protected IEnumerator DoCienia() { Vector3 p; if (Natura.Cien(z, out p) && Pl(p, Dom) < R * 2.6f) yield return Idz(p, .9f); }
    /// <summary>drzemka: na stojaco albo lezac; co jakis czas podnosi glowe i sprawdza okolice</summary>
    protected IEnumerator Drzemka(float ile, bool lezac)
    {
        z.Rozkaz(lezac ? "Spi" : "Stoi", ile + 6f, 1.2f); float kon = Time.time + ile; while (Time.time < kon) { yield return Czekaj(L(10f, 26f)); if (Time.time >= kon) break; if (Los(.6f)) { var o = m.CosBlisko(50f * S); Patrz(o ? Glowa(o) : P + Quaternion.Euler(0f, L(-90f, 90f), 0f) * z.transform.forward * 12f + Vector3.up * 1.5f, .9f); yield return Czekaj(L(2f, 4f)); NiePatrz(); } z.Rozkaz(lezac ? "Spi" : "Stoi", kon - Time.time + 6f, 1.2f); }
        if (lezac) { z.Rozkaz("Stoi", 3f, 1.1f); yield return Czekaj(1.6f); }
    }
    /// <summary>warta: staje na skraju stada, twarza na zewnatrz, i patrzy po kolei w kilka stron</summary>
    protected IEnumerator Warta(float ile)
    {
        var od = P - Srodek; od.y = 0f; od = od.sqrMagnitude < 1f ? Quaternion.Euler(0f, L(0f, 360f), 0f) * Vector3.forward : od.normalized; Vector3 q; if (z.Grunt(Srodek + od * R * L(.9f, 1.3f), out q)) yield return Idz(q, 1f); yield return Przodem(P + od * 20f, 25f);
        float kon = Time.time + ile; while (Time.time < kon) { yield return Rob("Rozglada_sie", L(5f, 7.5f), .4f); if (Los(.5f)) { var o = m.CosBlisko(90f * S); if (o) { yield return Przodem(o.transform.position, 20f); Patrz(Glowa(o)); yield return Stoj(L(2.5f, 6f)); NiePatrz(); } else yield return Przodem(P + Quaternion.Euler(0f, L(-110f, 110f), 0f) * od * 20f, 25f); } }
    }
    /// <summary>ociera sie o pien najblizszego drzewa</summary>
    protected IEnumerator OPien(float ile, string glos = null)
    {
        Vector3 pi; float r; if (!Natura.Drzewo(P, 22f * S, out pi, out r) || Pl(pi, Dom) > R * 2.6f) { yield return Stoj(2f); yield break; } var d = P - pi; d.y = 0f; d = d.sqrMagnitude < .1f ? Vector3.forward : d.normalized; var bok = Vector3.Cross(Vector3.up, d); Vector3 q; if (!z.Grunt(pi + d * (r + z.Szer + .2f * S) + bok * z.Przod * .3f, out q)) yield break; yield return Idz(q, .9f); yield return Przodem(P + bok * 10f, 22f);
        z.Rozkaz("Stoi", ile + 2f, .4f); float kon = Time.time + ile; int i = 0; while (Time.time < kon) { Patrz(pi + Vector3.up * z.B.srodek * S * (i++ % 2 == 0 ? 1.5f : .8f), .7f); yield return Czekaj(L(.9f, 1.6f)); } NiePatrz(); if (glos != null && Los(.6f)) Glos(glos, .6f);
    }
    /// <summary>dwie sztuki obok siebie, glowa przy ogonie drugiej: tak odpoczywaja i iskaja sie konie, zebry i slonie</summary>
    protected IEnumerator WParze(Dzien d, float ile, bool naprzeciw, string glos = null)
    {
        var o = d.Zw; o.Rozkaz("Stoi", ile + 12f, .5f); float strona = Vector3.Dot(P - o.transform.position, o.transform.right) < 0f ? -1f : 1f; yield return Idz(Bok(o, strona), .9f); yield return Przodem(P + (naprzeciw ? -o.transform.forward : o.transform.forward) * 10f, 20f);
        z.Rozkaz("Stoi", ile + 2f, .5f); o.Rozkaz("Stoi", ile + 2f, .5f); float kon = Time.time + ile; while (Time.time < kon && o && o.isActiveAndEnabled) { Patrz(o.transform.position + Vector3.up * o.B.srodek * 1.3f * o.Skala + o.transform.forward * (naprzeciw ? -1f : 1f) * o.Przod * .3f, .8f); d.Patrz_(P + Vector3.up * z.B.srodek * 1.3f * S + z.transform.forward * (naprzeciw ? -1f : 1f) * z.Przod * .3f); yield return Czekaj(L(2f, 4.5f)); NiePatrz(); d.NiePatrz_(); if (glos != null && Los(.25f)) (Los(.5f) ? z : o).GlosZ(glos, .5f); yield return Czekaj(L(.6f, 2f)); }
    }
    /// <summary>gonitwa dla zabawy: jeden ucieka zakosami, drugi za nim, potem zmiana</summary>
    protected IEnumerator Gonitwa(Dzien d, int rund, float tempo, string glos = null)
    {
        var a = z; var b = d.Zw; for (int i = 0; i < rund && b && b.isActiveAndEnabled; i++)
        {
            Vector3 q = a.transform.position; bool jest = false; for (int k = 0; k < 10 && !jest; k++) { var u = Random.insideUnitCircle.normalized * L(7f, 14f) * S; jest = a.Grunt(a.transform.position + new Vector3(u.x, 0f, u.y), out q) && Pl(q, Srodek) < R * 3f; } if (!jest) break;
            a.RozkazIdz(q, true, tempo); float kon = Time.time + 9f; var uc = a; var go = b; yield return Czekaj(.35f); while (Time.time < kon && uc.Stan == "Biegnie") { go.RozkazIdz(uc.transform.position - uc.transform.forward * (uc.Tyl + go.Przod + .3f * S), true, tempo * 1.04f); yield return Czekaj(.3f); if (Pl(go.transform.position, uc.transform.position) < uc.Tyl + go.Przod + .7f * S) break; }
            if (glos != null && Los(.5f)) go.GlosZ(glos, .6f); a.Rozkaz("Stoi", 2f, .3f); b.Rozkaz("Stoi", 2f, .3f); yield return Czekaj(L(.5f, 1.3f)); var t = a; a = b; b = t;
        }
    }
    /// <summary>przepychanka dwoch doroslych: staja naprzeciw, na zmiane groza, slabszy ustepuje</summary>
    protected IEnumerator Sparing(Dzien d, int razy, string glos = null)
    {
        var o = d.Zw; o.Rozkaz("Stoi", 30f, .4f); yield return Idz(Przed(z, o, z.Przod + o.Przod + .5f * S), 1f); yield return Przodem(o.transform.position); yield return Przodem(o, P);
        for (int i = 0; i < razy && o && o.isActiveAndEnabled; i++) { var kto = i % 2 == 0 ? z : o; kto.Rozkaz("Reaguje", 3.2f, .2f); if (glos != null) kto.GlosZ(glos, .7f); yield return Czekaj(L(1.6f, 2.8f)); (kto == z ? o : z).Rozkaz("Stoi", 3f, .3f); yield return Czekaj(L(.4f, 1.1f)); }
        // przegrywa mniej odwazny: odchodzi kilka krokow, a zwyciezca patrzy za nim
        bool wygral = odwazny >= d.odwazny; var prz = wygral ? o : z; var wyg = wygral ? z : o; var kier = prz.transform.position - wyg.transform.position; kier.y = 0f; Vector3 q; if (prz.Grunt(prz.transform.position + kier.normalized * L(6f, 11f) * S, out q)) { prz.RozkazIdz(q, Los(.4f), 1.1f); wyg.Rozkaz("Stoi", 5f, .4f); (wygral ? this : d).Patrz_(Glowa(prz)); yield return Czekaj(L(2.5f, 4.5f)); (wygral ? this : d).NiePatrz_(); }
    }
    /// <summary>para idzie razem: jedno prowadzi, drugie kilka krokow za nim</summary>
    protected IEnumerator Spacer(Dzien d, float daleko, float tempo = .9f)
    {
        Vector3 q; if (!Obok(daleko * .6f, daleko, out q)) yield break; var o = d.Zw; z.RozkazIdz(q, false, tempo); float kon = Time.time + 50f; yield return Czekaj(.4f); while (Time.time < kon && z.Stan == "Chodzi" && o && o.isActiveAndEnabled) { o.RozkazIdz(P - z.transform.forward * (z.Tyl + o.Przod + 1.2f * S), false, tempo * 1.03f); yield return Czekaj(.8f); } if (o) o.Rozkaz("Stoi", 3f, .4f);
    }
    /// <summary>wola, a reszta stada podnosi glowy; czasem ktos odpowiada</summary>
    protected IEnumerator Wolanie(string glos, int razy, float przerwa)
    {
        z.Rozkaz("Stoi", razy * przerwa + 4f, .4f); Patrz(P + z.transform.forward * 30f + Vector3.up * 4f, .6f); for (int i = 0; i < razy; i++) { Glos(glos, 1f); yield return Czekaj(przerwa * L(.8f, 1.2f)); if (z.stado && Los(.5f)) { var o = Ktos(80f * S); var dd = D(o); if (o && dd != null && o.mozg.Wolny && !dd.Zajety) { dd.Patrz_(Glowa(z)); if (Los(.5f)) o.GlosZ(glos, .7f); } } } NiePatrz();
    }
}

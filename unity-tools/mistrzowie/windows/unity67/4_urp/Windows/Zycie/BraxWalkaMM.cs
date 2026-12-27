#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// WALKA MIASTA MISTRZÓW: własna mechanika, pełne 3D. Ta sama na sali, w klatce, na ulicy i na ustawce. Nic nie pochodzi z Areny ani z Obozu.
//   gracz: LEWY PRZYCISK / RT seria rękami (prosty, prosty, sierp, podbródkowy), PRAWY / B kopnięcia, Q lub CTRL / LT garda, SPACJA / A unik, WASD krok.
//   przeciwnik: siła, szybkość, obrona i wytrzymałość z charakteru; najwyżej dwóch bije naraz tego samego, reszta krąży.
public static class BraxCiosy
{
    public sealed class Cios
    {
        public string ruch; public float tempo, moment, sila, kondycja; public bool noga, dol; public string trafiony;
        public float Trafia => moment / tempo; public float Koniec => BraxRuchy.R(ruch) != null ? BraxRuchy.R(ruch).Czas / tempo : 1f; public float Nastepny => Trafia + .16f;
    }
    // Odległość, z której pięść albo stopa dotyka ciała, zmierzona na siatkach wszystkich zawodników (unity-tools/mistrzowie/windows/zycie/zasieg.py); udział wzrostu.
    static Dictionary<string, float[]> tab; static readonly float[] Sredni = { .09f, .10f, .68f, .61f, .57f, .52f, .97f, 1.02f, 1.02f, .41f }; static readonly string[] Kol = { "Jab", "Cross", "Sierp", "Podbrodkowy", "KopBok", "KopObrot", "Kop", "Kolano" };
    static float[] W(BraxCialo c) { if (tab == null) { tab = new Dictionary<string, float[]>(); var t = Resources.Load<TextAsset>("ZycieMM/zasieg"); if (t) foreach (var l in t.text.Split('\n')) { var f = l.Trim().Split('|'); if (f.Length < 11 || f[0].StartsWith("#")) continue; var w = new float[10]; for (int i = 0; i < 10; i++) w[i] = float.Parse(f[i + 1], System.Globalization.CultureInfo.InvariantCulture); tab[f[0]] = w; } } return c && tab.TryGetValue(c.model, out var r) ? r : Sredni; }
    /// <summary>odległość między osiami obu postaci, przy której cios naprawdę dochodzi (jednostki świata)</summary>
    public static float Dystans(BraxCialo a, BraxCialo b, Cios c) { int k = System.Array.IndexOf(Kol, c.ruch); return W(a)[2 + k] * a.wzrost * a.Skala + W(b)[c.dol ? 1 : 0] * b.wzrost * b.Skala; }
    // moment trafienia zmierzony na ruchach (sekundy przy tempie 1)
    public static readonly Cios Jab = new Cios { ruch = "Jab", tempo = 1.75f, moment = 11f / 30f, sila = 5f, kondycja = 5f, trafiony = "TrafGlowa2" }, Cross = new Cios { ruch = "Cross", tempo = 2.6f, moment = 34f / 30f, sila = 8f, kondycja = 8f, trafiony = "TrafGlowa" },
        Sierp = new Cios { ruch = "Sierp", tempo = 1.6f, moment = 13f / 30f, sila = 10f, kondycja = 10f, trafiony = "TrafGlowa" }, Podb = new Cios { ruch = "Podbrodkowy", tempo = 1.35f, moment = 12f / 30f, sila = 12f, kondycja = 12f, trafiony = "TrafPodbrodek" },
        Kolano = new Cios { ruch = "Kolano", tempo = 2f, moment = 29f / 30f, sila = 11f, kondycja = 12f, noga = true, dol = true, trafiony = "TrafCialo" }, Bok = new Cios { ruch = "KopBok", tempo = 1.6f, moment = 21f / 30f, sila = 11f, kondycja = 14f, noga = true, dol = true, trafiony = "TrafCialo" },
        Obrot = new Cios { ruch = "KopObrot", tempo = 1.9f, moment = 32f / 30f, sila = 15f, kondycja = 19f, noga = true, dol = true, trafiony = "TrafCialo" }, Kop = new Cios { ruch = "Kop", tempo = 1.25f, moment = 16f / 30f, sila = 9f, kondycja = 11f, noga = true, trafiony = "TrafCialo" };
    public static readonly Cios[] Lista = { Jab, Cross, Sierp, Bok, Podb, Kop, Obrot, Kolano };
    public static readonly Cios[] SeriaRak = { Jab, Cross, Sierp, Podb }, SeriaNog = { Kop, Bok, Obrot };
    public static Cios[][] Kombinacje(string styl) => styl == "nogi" ? new[] { new[] { Jab, Kop }, new[] { Bok }, new[] { Jab, Cross, Obrot }, new[] { Kop, Kop } } : styl == "sila" ? new[] { new[] { Sierp }, new[] { Podb }, new[] { Kolano }, new[] { Jab, Sierp } } : styl == "mma" ? new[] { new[] { Jab, Cross }, new[] { Bok, Cross }, new[] { Jab, Kolano }, new[] { Cross, Sierp, Obrot } } : new[] { new[] { Jab, Jab, Cross }, new[] { Jab, Cross, Sierp }, new[] { Sierp, Podb }, new[] { Jab } };
}

public sealed class BraxWalkaMM : MonoBehaviour
{
    public enum Faza { Garda, Cios, Blok, Unik, Trafiony, Lezy, Wstaje, Poza }
    public sealed class Z
    {
        public BraxOsoba o; public BraxGymPlayer g; public BraxCialo c; public int druzyna; public float hp = 100f, maks = 100f, sila = 1f, szyb = 1f, obrona = .3f, kond = 100f; public string styl = "boks"; public Faza f = Faza.Garda; public float t, stop; public BraxCiosy.Cios cios; public bool trafil; public Z cel; public Vector3 ruch, odrzut; public float mysli, okrazaj; public int seria, wSerii; public float seriaDo; public BraxCiosy.Cios[] komb; public bool chceBlok, uciekl; public float bije; public BraxCiosy.Cios nastepny;
        public Transform T => g ? g.transform : o.transform; public Vector3 P => T.position; public string Imie => g ? "Brax" : o.imie; public bool Stoi => f != Faza.Lezy && f != Faza.Poza && f != Faza.Wstaje && hp > 0f; public float Hy => c ? c.biodraY * c.Skala : 1.2f;
    }
    public sealed class Walka
    {
        public string tytul = ""; public readonly List<Z> z = new List<Z>(); public bool doKonca = true, sparing, trwa = true; public float czas, granica = 1e9f; public Vector3 srodek; public float promien; public int runda = 1, rund = 1; public float runTrwa; public Action<Walka, int> koniec; public bool zGraczem; public float przerwa; public int kd0, kd1; public int zwyciezca = -1; public bool klatka;
    }
    public static BraxWalkaMM Jest { get; private set; } public readonly List<Walka> walki = new List<Walka>(); public Walka Gracza { get; private set; } public Z ZGracz { get; private set; }
    public static bool Aktywna => Jest && Jest.Gracza != null; public BraxCialo cialoGracza; float hpGracza = 100f, wolno; /// <summary>zdrowie Braxa poza walką, wraca samo</summary>
    public float Zdrowie { get => Gracza != null ? 100f * ZGracz.hp / ZGracz.maks : hpGracza; set => hpGracza = Mathf.Clamp(value, 0f, 100f); } float hitstop;
    float K => BraxZycie.Jest ? BraxZycie.Jest.K : 1.2944444f;
    void Awake() { Jest = this; } void OnDestroy() { if (Jest == this) Jest = null; BraxGymPlayer.OnCios -= CiosGracza; }
    void OnEnable() { BraxGymPlayer.OnCios -= CiosGracza; BraxGymPlayer.OnCios += CiosGracza; }

    // ---------------- kto jak walczy ----------------
    public Z Nowy(BraxOsoba o, int druzyna)
    {
        var z = new Z { o = o, c = o.cialo, druzyna = druzyna }; float s = 1f, v = 1f, b = .28f, w = 100f; string st = "boks";
        switch (o.id) { case "krov": s = 1.2f; v = 1.05f; b = .42f; w = 125; st = "mma"; break; case "vexa": s = .95f; v = 1.25f; b = .4f; w = 100; st = "nogi"; break; case "nyxa": s = 1.1f; v = 1.15f; b = .42f; w = 112; st = "mma"; break; case "danny": s = 1.1f; v = 1.1f; b = .42f; w = 112; break; case "nina": s = .92f; v = 1.22f; b = .46f; w = 98; st = "nogi"; break; case "bokser": s = 1.02f; v = 1.14f; b = .34f; w = 104; break; case "pitbull": s = 1.12f; v = 1.12f; b = .22f; w = 112; st = "mma"; break; case "goryl": s = 1.45f; v = .84f; b = .3f; w = 142; st = "sila"; break; case "bulldog": s = 1.15f; v = .95f; b = .38f; w = 126; break;
            case "gruby": s = 1.2f; v = .78f; b = .15f; w = 115; st = "sila"; break; case "skala": s = 1.05f; v = 1f; b = .3f; w = 100; st = "mma"; break; case "kark": s = 1.12f; v = .92f; b = .2f; w = 98; st = "sila"; break; case "lolo": s = .85f; v = 1.08f; b = .22f; w = 78; break; case "dres": s = .92f; v = .98f; b = .16f; w = 80; st = "nogi"; break; case "kaptur": s = .95f; v = 1.12f; b = .32f; w = 84; st = "mma"; break; case "bywalec": s = .85f; v = .72f; b = .08f; w = 72; break; case "bosman": s = 1.1f; v = .86f; b = .26f; w = 98; break; default: s = .8f; v = .9f; b = .15f; w = 75; break; }
        z.sila = s; z.szyb = v; z.obrona = b; z.hp = z.maks = w; z.styl = st; z.okrazaj = o.Ziarno % 2 == 0 ? 1f : -1f; return z;
    }
    public Walka Zacznij(string tytul, IList<BraxOsoba> a, IList<BraxOsoba> b, bool zGraczem, Vector3 srodek, float promien, Action<Walka, int> koniec, bool sparing = false, bool klatka = false)
    {
        var w = new Walka { klatka = klatka, tytul = tytul, srodek = srodek, promien = promien, koniec = koniec, sparing = sparing, zGraczem = zGraczem };
        if (zGraczem) { var g = BraxChampionsGry.Gracz; ZGracz = new Z { g = g, c = cialoGracza, druzyna = 0, hp = Mathf.Max(sparing ? 100f : 45f, hpGracza), maks = 100f, sila = 1.12f, szyb = 1.1f }; if (klatka && BraxLigaMM.Jest) { float fo = BraxLigaMM.Jest.Forma; ZGracz.maks = 88f + 34f * fo; ZGracz.hp = ZGracz.maks * Mathf.Clamp(hpGracza / 100f, .75f, 1f); ZGracz.sila = .92f + .3f * fo; ZGracz.szyb = 1f + .14f * fo; } w.z.Add(ZGracz); Gracza = w; if (cialoGracza) { cialoGracza.enabled = true; cialoGracza.Graj("Garda", 0f, 1f, true); } g.MoveInput("0,0"); }
        foreach (var o in a) { o.Przejmij(this); w.z.Add(Nowy(o, 0)); } foreach (var o in b) { o.Przejmij(this); w.z.Add(Nowy(o, 1)); }
        foreach (var z in w.z) if (z.o && z.o.cialo) z.o.cialo.Graj("Garda", .3f); walki.Add(w); if (zGraczem) BraxPolicjaMM.Jest?.Bojka(w); return w;
    }
    public void Przerwij(Walka w, int zwyc) { if (!w.trwa) return; w.trwa = false; w.zwyciezca = zwyc; walki.Remove(w); foreach (var z in w.z) { bool lezy = z.f == Faza.Lezy || z.f == Faza.Wstaje; if (z.o) { if (lezy) dochodza.Add(z); else { z.o.UstawBryle(true); z.o.Oddaj(); } } } if (w == Gracza) { var g = ZGracz; hpGracza = Mathf.Clamp(100f * g.hp / g.maks, 20f, 100f); Gracza = null; ZGracz = null; if (g.f == Faza.Lezy || g.f == Faza.Wstaje) graczWstaje = g; else OddajGracza(); } w.koniec?.Invoke(w, zwyc); }
    void OddajGracza() { BraxLotMM.Skoncz(cialoGracza); if (cialoGracza) cialoGracza.enabled = false; }
    // znokautowani leżą jeszcze chwilę, wstają i dopiero wracają do swojego planu
    readonly List<Z> dochodza = new List<Z>(); Z graczWstaje; public static bool GraczLezy => Jest && Jest.graczWstaje != null;
    bool Dochodzi(Z z, float dt) { z.t += dt; if (z.f == Faza.Lezy) { if (z.t > 3.4f) Wstan(z); return false; } return z.c.Koniec || z.t > 3.4f; }
    void Dochodza(float dt) { for (int i = dochodza.Count - 1; i >= 0; i--) { var z = dochodza[i]; if (z.o && Dochodzi(z, dt)) { dochodza.RemoveAt(i); z.o.UstawBryle(true); z.o.Oddaj(); } } if (graczWstaje != null && Dochodzi(graczWstaje, dt)) { graczWstaje = null; OddajGracza(); } }

    // ---------------- wejście gracza (BraxSterowaniePC) ----------------
    Vector2 wejRuch; bool wejBlok; float bufor; BraxCiosy.Cios buforCios;
    public void Wejscie(Vector2 ruch, bool cios, bool kop, bool blok, bool unik)
    {
        wejRuch = ruch; wejBlok = blok; var z = ZGracz; if (z == null) return;
        if (unik && (z.f == Faza.Garda || z.f == Faza.Blok) && z.kond > 12f) { z.kond -= 12f; Fazuj(z, Faza.Unik); z.c.Graj("Unik", .06f, 2f, true); return; }
        if (cios || kop) { var l = cios ? BraxCiosy.SeriaRak : BraxCiosy.SeriaNog; if (Time.time > z.seriaDo || (z.wSerii >> 4) != (cios ? 1 : 2)) z.wSerii = (cios ? 1 : 2) << 4; int i = z.wSerii & 15; buforCios = l[i % l.Length]; bufor = Time.time + .35f; }
    }

    // ---------------- cios gracza poza walką: zadymiarz oddaje, zwykły człowiek ucieka ----------------
    void CiosGracza(Vector3 p, Vector3 f, bool noga)
    {
        if (Aktywna || GraczLezy || !BraxZycie.Jest) return; var o = BraxZycie.Jest.Najblizsza(p + f * .8f * K, 1.25f * K, q => !q.wAucie && (q.przejeta == null || q.przejeta is BraxEkipaMM)); if (!o || Vector3.Dot((o.transform.position - p).normalized, f) < .3f) return;
        BraxGlosy.Zagraj(noga ? BraxGlosy.Kop : BraxGlosy.Cios, o.Glowa, .9f); if (o.cialo) o.cialo.Wstrzasnij(f, .8f);
        if (o.przejeta is BraxEkipaMM) { o.Powiedz("strach"); return; }
        if (o.rola == "zadymiarz" || o.rola == "zawodnik") { o.Powiedz(o.rola == "zadymiarz" ? "grozba" : "sparing_tak"); BraxEkipaMM.Jest?.Bojka(o); return; }
        // zwykły mieszkaniec nie oddaje: krzyczy i odchodzi; policjant i ochroniarz upominają
        if (o.rola == "policja" || o.rola == "ochrona") { o.Powiedz(o.rola); o.PatrzW(p); return; } Ucieka(o, p);
    }
    public static void Ucieka(BraxOsoba o, Vector3 od) { o.Powiedz("strach"); o.Przejmij("strach"); if (o.Widoczna) o.cialo.Graj("TrafGlowa2", .08f, 1.2f, true); var d = (o.transform.position - od).normalized * 26f; var c = o.transform.position + new Vector3(d.x, 0f, d.z); if (!BraxZycie.NaSiatce(c, 14f, out var w)) w = o.transform.position; o.Idz(w, () => o.Oddaj(), 2.7f); }

    // ---------------- pętla ----------------
    void Fazuj(Z z, Faza f) { z.f = f; z.t = 0f; }
    void Update()
    { BraxLotMM.Zegar();
        float dt = Time.deltaTime; if (dt <= 0f) return; var gr = BraxChampionsGry.Gracz; if (gr && gr.Wstrzymany) return; if (Gracza == null) { hpGracza = Mathf.Min(100f, hpGracza + dt * 2.2f); } Dochodza(dt);
        for (int i = walki.Count - 1; i >= 0; i--) { if (i < walki.Count) Krok(walki[i], Mathf.Min(dt, .05f)); }
        if (Gracza != null) Kadr(dt);
    }
    void Krok(Walka w, float dt)
    {
        w.czas += dt; if (w.przerwa > 0f) { w.przerwa -= dt; foreach (var z in w.z) if (z.Stoi) Ruch(w, z, Vector3.zero, dt); return; }
        foreach (var z in w.z)
        {
            z.t += dt; z.kond = Mathf.Min(100f, z.kond + dt * (z.f == Faza.Garda ? 13f : 5f)); if (z.stop > 0f) { z.stop -= dt; if (z.c) z.c.Tempo = 0f; if (z.stop <= 0f && z.c) z.c.Tempo = z.f == Faza.Cios && z.cios != null ? z.cios.tempo * z.szyb : 1f; continue; }
            if (z.o && z.c != z.o.cialo && z.o.cialo) { z.c = z.o.cialo; } if (z.f == Faza.Poza) continue;
            z.cel = Cel(w, z); if (z.odrzut.sqrMagnitude > .0004f) { Przesun(w, z, z.odrzut * Mathf.Min(1f, dt * 9f)); z.odrzut *= Mathf.Exp(-dt * 9f); }
            switch (z.f)
            {
                case Faza.Lezy: if (z.t > (w.sparing ? 1.8f : 2.6f) && z.hp > 0f) Wstan(z); break;
                case Faza.Wstaje: if (z.c.Koniec || z.t > 3.2f) { Fazuj(z, Faza.Garda); z.c.Graj("Garda", .25f); } break;
                case Faza.Trafiony: if (z.t > .42f) { Fazuj(z, Faza.Garda); z.c.Graj("Garda", .18f); } break;
                case Faza.Unik: if (z.cel != null) Ruch(w, z, -Kier(z, z.cel) * 1.5f * K, dt, false); if (z.t > .55f) { Fazuj(z, Faza.Garda); z.c.Graj("Garda", .15f); } break;
                case Faza.Cios: Bije(w, z, dt); break;
                default: if (z.g) Gracz_(w, z, dt); else Mysli(w, z, dt); break;
            }
        }
        if (!w.trwa) return; bool a = false, b = false; foreach (var z in w.z) if (z.hp > 0f && !z.uciekl) { if (z.druzyna == 0) a = true; else b = true; }
        if (!a || !b) { w.runTrwa += dt; if (w.runTrwa > (w.sparing ? 1.6f : 3.4f)) Przerwij(w, a ? 0 : 1); return; }
        if (w.sparing) foreach (var z in w.z) if (z.hp < z.maks * .22f) { int zw = 1 - z.druzyna; Przerwij(w, zw); return; }
        if (w.czas > w.granica) { float ha = 0f, hb = 0f; foreach (var z in w.z) if (z.druzyna == 0) ha += z.hp / z.maks; else hb += z.hp / z.maks; Przerwij(w, ha >= hb ? 0 : 1); return; }
        // gracz odszedł daleko: bójka się rozchodzi
        if (w.zGraczem && !w.klatka) { float d = 1e9f; foreach (var z in w.z) if (z.druzyna == 1 && z.Stoi) d = Mathf.Min(d, Vector3.Distance(z.P, ZGracz.P)); if (d > 32f && d < 1e8f) { foreach (var z in w.z) if (z.o && z.druzyna == 1) { z.o.Powiedz("odpuszcza"); break; } Przerwij(w, 1); } }
    }
    static Vector3 Kier(Z a, Z b) { var d = b.P - a.P; d.y = 0f; return d.sqrMagnitude > 1e-4f ? d.normalized : a.T.forward; }
    static float Odl(Z a, Z b) { var d = b.P - a.P; d.y = 0f; return d.magnitude; }
    Z Cel(Walka w, Z z)
    {
        Z n = null; float bd = 1e9f; foreach (var q in w.z) if (q.druzyna != z.druzyna && q.hp > 0f && !q.uciekl) { float d = Odl(z, q) + (q.f == Faza.Lezy || q.f == Faza.Wstaje ? 6f : 0f) - (q == z.cel ? 1.2f : 0f); if (z.g) { var f = Kier(z, q); d -= Vector3.Dot(f, z.T.forward) * 1.2f; } if (d < bd) { bd = d; n = q; } }
        return n;
    }

    void Gracz_(Walka w, Z z, float dt)
    {
        if (buforCios != null && Time.time < bufor && z.kond > buforCios.kondycja * .7f) { var c = buforCios; buforCios = null; Uderz(z, c); z.wSerii = (z.wSerii & ~15) | (((z.wSerii & 15) + 1) & 15); z.seriaDo = Time.time + c.Koniec / z.szyb + .45f; return; }
        bool blok = wejBlok; if (blok != (z.f == Faza.Blok)) { Fazuj(z, blok ? Faza.Blok : Faza.Garda); z.c.Graj(blok ? "Blok" : "Garda", .1f, blok ? 0f : 1f, true, blok ? .42f : 0f); }
        var k = z.g.view.transform; var r = Vector3.ProjectOnPlane(k.right, Vector3.up).normalized; var f = Vector3.ProjectOnPlane(k.forward, Vector3.up).normalized; var d = r * wejRuch.x + f * wejRuch.y; float v = (blok ? 1.1f : 2.35f) * K; bool daleko = z.cel == null || Odl(z, z.cel) > 6f; if (daleko && wejRuch.magnitude > .8f) v = 4.6f * K;
        Ruch(w, z, d * v, dt, !blok);
    }

    // ---------------- przeciwnik ----------------
    void Mysli(Walka w, Z z, float dt)
    {
        var c = z.cel; if (c == null) { Ruch(w, z, Vector3.zero, dt); return; } float d = Odl(z, c); var f = Kier(z, c); z.mysli -= dt;
        // obrona: widzi, że leci cios
        if (c.f == Faza.Cios && c.cel == z && !c.trafil && c.t < c.cios.Trafia / c.szyb * .8f && c.bije != z.bije) { z.bije = c.bije; float los = UnityEngine.Random.value; if (los < z.obrona) { if (los < z.obrona * .35f && z.kond > 15f) { z.kond -= 10f; Fazuj(z, Faza.Unik); z.c.Graj("Unik", .06f, 2f, true); return; } Fazuj(z, Faza.Blok); z.c.Graj("Blok", .08f, 0f, true, .42f); } }
        if (z.f == Faza.Blok) { if (z.t > .7f) { Fazuj(z, Faza.Garda); z.c.Graj("Garda", .15f); } Ruch(w, z, Vector3.zero, dt, false); return; }
        int bijacych = 0; foreach (var q in w.z) if (q != z && q.druzyna == z.druzyna && q.cel == c && Odl(q, c) < 2.6f * K && q.Stoi) bijacych++; bool czeka = bijacych >= 2; bool lezy = c.f == Faza.Lezy || c.f == Faza.Wstaje;
        float chce = czeka || lezy ? 3.1f * K : z.kond < 25f ? 2.4f * K : 1.7f * K; Vector3 v = Vector3.zero;
        if (d > 5.5f * K) v = f * 4.4f * K * z.szyb; else if (d > chce + .25f * K) v = f * 1.9f * K * z.szyb; else if (d < chce - .45f * K) v = -f * 1.3f * K; else v = Vector3.Cross(Vector3.up, f) * z.okrazaj * .75f * K;
        if (z.mysli <= 0f)
        {
            z.mysli = UnityEngine.Random.Range(.22f, .62f) / z.szyb * (w.sparing ? 1.35f : 1f); if (UnityEngine.Random.value < .16f) z.okrazaj = -z.okrazaj;
            if (!czeka && !lezy && d < 2.45f * K && z.kond > 22f && UnityEngine.Random.value < (w.sparing ? .5f : .68f)) { var l = BraxCiosy.Kombinacje(z.styl); z.komb = l[UnityEngine.Random.Range(0, l.Length)]; z.seria = 0; Uderz(z, z.komb[0]); return; }
        }
        Ruch(w, z, v, dt);
    }

    // ---------------- cios ----------------
    void Uderz(Z z, BraxCiosy.Cios c) { z.cios = c; z.trafil = false; z.kond = Mathf.Max(0f, z.kond - c.kondycja); z.bije = Time.time + (z.o ? z.o.Ziarno * 1e-4f : 0f); Fazuj(z, Faza.Cios); z.c.Graj(c.ruch, .07f, c.tempo * z.szyb, true); }
    void Bije(Walka w, Z z, float dt)
    {
        var c = z.cios; float tr = c.Trafia / z.szyb, kon = c.Koniec / z.szyb; var q = z.cel;
        if (q != null)
        {
            if (!c.noga) { float ci = z.t < tr ? Mathf.SmoothStep(0f, 1f, (z.t - tr * .35f) / (tr * .5f)) : 1f - Mathf.SmoothStep(0f, 1f, (z.t - tr) / .22f); z.c.Celuj(q.c.GlowaPoz + Vector3.up * .05f * K, ci); }
            Zwrot(z, q, dt, 16f); float d = Odl(z, q), id = BraxCiosy.Dystans(z.c, q.c, c);
            if (z.t < tr && d < id + 1.2f * K) { float brak = d - id; if (Mathf.Abs(brak) > .02f) Przesun(w, z, Kier(z, q) * Mathf.Clamp(brak / Mathf.Max(.05f, tr - z.t), -2.2f * K, 3.8f * K) * dt); }
        }
        if (!z.trafil && z.t >= tr) { z.trafil = true; if (q != null) Trafienie(w, z, q, c); if (z.f != Faza.Cios) return; }
        // następny cios serii wchodzi w ruch poprzedniego
        if (z.trafil && z.t > tr + .14f / z.szyb) { if (z.g) { if (buforCios != null && Time.time < bufor) { Fazuj(z, Faza.Garda); Gracz_(w, z, 0f); return; } } else if (z.komb != null && z.seria + 1 < z.komb.Length && z.kond > 10f && q != null && q.Stoi) { z.seria++; Uderz(z, z.komb[z.seria]); return; } }
        if (z.t >= kon * .92f) { Fazuj(z, Faza.Garda); z.c.Graj("Garda", .2f); z.mysli = UnityEngine.Random.Range(.15f, .5f); }
    }
    void Trafienie(Walka w, Z z, Z q, BraxCiosy.Cios c)
    {
        var f = Kier(z, q); float d = Odl(z, q); if (d > BraxCiosy.Dystans(z.c, q.c, c) + .10f * K || Vector3.Dot(z.T.forward, f) < .55f || Mathf.Abs(q.P.y - z.P.y) > 1.2f * K || q.f == Faza.Lezy || q.f == Faza.Poza) return; if (q.f == Faza.Unik && q.t < .42f) return;
        var gdzie = (q.c.GlowaPoz * (c.dol ? .3f : .95f) + q.c.Biodra * (c.dol ? .7f : .05f)); float moc = c.sila * z.sila * Mathf.Lerp(.65f, 1f, z.kond / 60f) * UnityEngine.Random.Range(.85f, 1.15f) * (w.sparing ? .75f : 1f);
        if (q.f == Faza.Blok && Vector3.Dot(q.T.forward, -f) > .3f) { q.hp = Mathf.Max(1f, q.hp - moc * .12f); q.kond = Mathf.Max(0f, q.kond - moc * 1.4f); q.odrzut += f * .22f * K; q.c.Wstrzasnij(f, .35f); BraxGlosy.Zagraj(BraxGlosy.Blok, gdzie, .9f, UnityEngine.Random.Range(.9f, 1.1f)); z.stop = q.stop = .03f; return; }
        q.hp -= moc; q.c.Wstrzasnij(f, Mathf.Clamp01(moc / 14f)); q.odrzut += f * (.12f + moc * .022f) * K; BraxGlosy.Zagraj(c.noga ? BraxGlosy.Kop : BraxGlosy.Cios, gdzie, Mathf.Clamp(.6f + moc * .03f, .6f, 1f), UnityEngine.Random.Range(.9f, 1.12f)); z.stop = q.stop = moc > 11f ? .075f : .045f;
        if (z.g || q.g) wstrzas = Mathf.Min(1f, wstrzas + moc * .035f); if (z.g) ostatniTrafiony = Time.time;
        if (q.hp <= 0f) { q.hp = 0f; if (w.sparing) q.hp = 1f; Poloz(w, z, q, c, moc, f); return; }
        bool nokdaun = moc > 14f && UnityEngine.Random.value < .3f && q.hp < q.maks * .55f; if (nokdaun) { Poloz(w, z, q, c, moc, f); return; }
        if (q.f != Faza.Cios || moc > 7f) { Fazuj(q, Faza.Trafiony); q.c.Graj(c.trafiony, .06f, 1.35f, true); }
    }
    // ---------------- lot po mocnym ciosie: fizyka ciała, zwolnienie, wpadanie w następnych ----------------
    /// <summary>pęd i obrót z rodzaju ciosu: podbródkowy podrzuca, sierp i obrotówka zakręcają, kop wyrzuca najdalej</summary>
    public static Vector3 Ped(BraxCiosy.Cios c, Vector3 f, float moc, float K, out Vector3 obrot)
    {
        float s = Mathf.Clamp(moc / 15f, .7f, 1.5f); bool pod = c.ruch == "Podbrodkowy", kreci = c.ruch.StartsWith("Sierp") || c.ruch == "KopObrot"; var bok = Vector3.Cross(Vector3.up, f); obrot = bok * (pod ? 4.2f : c.dol ? -1.5f : 3f) * s + Vector3.up * (kreci ? UnityEngine.Random.value < .5f ? 5f : -5f : UnityEngine.Random.Range(-1.2f, 1.2f)); return (f * (pod ? 2.5f : c.noga ? 6.4f : 4.7f) * s + Vector3.up * (pod ? 4.3f : c.noga ? 3f : 2.5f) * Mathf.Sqrt(s)) * K;
    }
    bool Rzuc(Walka w, Z q, Vector3 v, Vector3 ob)
    {
        var l = BraxLotMM.Rzuc(q.c, q.T, v, ob, K, w != null ? w.srodek : Vector3.zero, w != null && w.promien > 0f ? w.promien - .12f * K : 0f, q.g ? q.g.body : null, !q.g); if (!l) return false; if (q.o) q.o.UstawBryle(false); var byli = new HashSet<BraxOsoba>(); if (q.o) byli.Add(q.o);
        l.naUderzenie = p => { BraxGlosy.Zagraj(BraxGlosy.Upadek, l.Klatka, Mathf.Clamp(.55f + p * .05f, .55f, 1f)); if (Gracza != null && ZGracz != null && (ZGracz.P - l.Klatka).sqrMagnitude < 64f * K * K) wstrzas = Mathf.Min(1f, wstrzas + p * .05f); };
        l.naLocie = x => Wpada(w, q, x, byli); return true;
    }
    void Wpada(Walka w, Z q, BraxLotMM l, HashSet<BraxOsoba> byli)
    {
        var v = l.Predkosc; if (v.magnitude < 2.3f * K) return; var kl = l.Klatka; bool Blisko(Vector3 p) { var d = p - kl; if (Mathf.Abs(d.y + 1f * K) > 1.25f * K) return false; d.y = 0f; return d.sqrMagnitude < .62f * .62f * K * K && Vector3.Dot(d, v) > 0f; }
        Vector3 Dalej(Vector3 p) { var d = p - kl; d.y = 0f; var h = v; h.y = 0f; return (d.normalized * .35f + h.normalized * .65f).normalized * h.magnitude * .72f + Vector3.up * 1.5f * K; } Vector3 Ob(Vector3 d) => Vector3.Cross(Vector3.up, d.normalized) * 2.6f + Vector3.up * UnityEngine.Random.Range(-2.5f, 2.5f);
        if (w != null) foreach (var n in w.z) if (n != q && n.Stoi && Blisko(n.P)) { if (n.o && !byli.Add(n.o)) continue; var d = Dalej(n.P); n.hp = Mathf.Max(1f, n.hp - 8f); if (n.g) { n.odrzut += d * .06f; Fazuj(n, Faza.Trafiony); n.c.Graj("TrafCialo", .08f, 1.2f, true); wstrzas = 1f; } else { Fazuj(n, Faza.Lezy); Rzuc(w, n, d, Ob(d)); } BraxGlosy.Zagraj(BraxGlosy.Upadek, n.P, .8f); l.Wytrac(.6f); return; }
        var zy = BraxZycie.Jest; if (!zy) return; foreach (var o in zy.osoby) if (o && o.przejeta == null && o.Widoczna && !o.wAucie && o.cialo && !byli.Contains(o) && Blisko(o.transform.position)) { byli.Add(o); var d = Dalej(o.transform.position); o.Przejmij(this); var n = new Z { o = o, c = o.cialo, f = Faza.Lezy }; if (Rzuc(null, n, d, Ob(d))) dochodza.Add(n); else o.Oddaj(); BraxGlosy.Zagraj(BraxGlosy.Upadek, o.transform.position, .8f); l.Wytrac(.6f); return; }
    }
    void Poloz(Walka w, Z z, Z q, BraxCiosy.Cios c, float moc, Vector3 f)
    {
        Fazuj(q, Faza.Lezy); var ped = Ped(c, f, moc, K, out var ob); if (!w.sparing && Rzuc(w, q, ped, ob)) { if (z.g || q.g) { BraxLotMM.Zwolnij(.17f, 1.25f); wstrzas = 1f; } } else { q.c.Graj(q.o && q.o.Ziarno % 2 == 0 ? "Pada" : "Nokaut", .1f, 1.5f, true); BraxGlosy.Zagraj(BraxGlosy.Upadek, q.P, .9f); } if (z.druzyna == 0) w.kd0++; else w.kd1++; if (q.o) q.o.UstawBryle(false);
        if (q.hp <= 0f && z.o && UnityEngine.Random.value < .5f) z.o.Powiedz("wygrany", false);
    }
    // wstawanie: korzeń przechodzi pod biodra i obraca się tak, żeby głowa została tam, gdzie leżała
    public static void Wstan(Z z)
    {
        BraxLotMM.Skoncz(z.c); var c = z.c; float k = c.KierunekLezenia(); var b = c.Biodra; var t = z.T; var r = BraxRuchy.R("WstajeZ"); float s = c.Skala; float y0 = t.eulerAngles.y; const float LezyWRuchu = 180f; float nowy = k + LezyWRuchu; Vector3 h0 = r.h[0] * c.biodraY; var q = Quaternion.Euler(0f, nowy, 0f); var p = b - q * new Vector3(h0.x, 0f, h0.z) * s; p.y = t.position.y;
        if (z.g) { z.g.body.enabled = false; t.SetPositionAndRotation(p, q); z.g.body.enabled = true; } else { z.o.Ustaw(p, nowy); z.o.UstawBryle(true); }
        c.PrzejmijKorzen(Mathf.DeltaAngle(y0, nowy), new Vector3(h0.x, 0f, h0.z) / c.biodraY); c.Graj("WstajeZ", .55f, 1.5f, true); z.f = Faza.Wstaje; z.t = 0f; z.kond = 45f;
    }

    // ---------------- ruch ----------------
    void Zwrot(Z z, Z q, float dt, float sz) { var f = Kier(z, q); z.T.rotation = Quaternion.Slerp(z.T.rotation, Quaternion.LookRotation(f), 1f - Mathf.Exp(-dt * sz)); }
    void Przesun(Walka w, Z z, Vector3 d)
    {
        d.y = 0f; if (w.promien > 0f) { var n = z.P + d - w.srodek; n.y = 0f; float m = w.promien - .45f * K; if (n.magnitude > m) { var c = w.srodek + n.normalized * m; c.y = z.P.y; d = c - z.P; d.y = 0f; } }
        if (z.g) { if (z.g.body.enabled) z.g.body.Move(d); } else z.o.Przesun(d);
    }
    void Ruch(Walka w, Z z, Vector3 v, float dt, bool animuj = true)
    {
        // nie wchodzą w siebie
        foreach (var q in w.z) if (q != z && q.Stoi) { var r = z.P - q.P; r.y = 0f; float m = r.magnitude, min = .78f * K; if (m < min && m > .01f) v += r / m * (min - m) * 7f; }
        if (z.cel != null) { if (v.magnitude > 3.4f * K && Vector3.Dot(v.normalized, z.T.forward) > .2f || z.g && z.cel != null && Odl(z, z.cel) > 7f && v.sqrMagnitude > .1f) z.T.rotation = Quaternion.Slerp(z.T.rotation, Quaternion.LookRotation(v.normalized), 1f - Mathf.Exp(-dt * 10f)); else Zwrot(z, z.cel, dt, 9f); }
        if (v.sqrMagnitude > .0009f) Przesun(w, z, v * dt); if (!animuj || !z.c) return; float s = v.magnitude, p = Vector3.Dot(v, z.T.forward);
        if (s < .25f) { if (z.c.Nazwa != "Garda" && z.c.Nazwa != "Garda2") z.c.Graj("Garda", .2f); z.c.Tempo = 1f; return; }
        if (s > 3.2f * K) { z.c.Graj("BiegT", .18f, s / Mathf.Max(.1f, z.c.PredkoscRuchu("BiegT"))); return; } string n = Mathf.Abs(p) > s * .55f ? (p > 0f ? "GardaPrzod" : "GardaTyl") : "GardaBok"; float w0 = z.c.PredkoscRuchu(n); z.c.Graj(n, .16f, w0 > .05f ? Mathf.Clamp(s / w0, .5f, 2.2f) : 1.2f);
    }

    // ---------------- kamera: obaj w kadrze ----------------
    float wstrzas, ostatniTrafiony;
    void Kadr(float dt)
    {
        var z = ZGracz; if (z == null || !z.g || z.cel == null) return; var k = z.g.view.transform; var f = Vector3.ProjectOnPlane(k.forward, Vector3.up); var d = z.cel.P - z.P; d.y = 0f; if (d.magnitude > 9f * K || f.sqrMagnitude < .01f) return;
        // kamera staje lekko z boku za plecami, więc widać i Braxa, i przeciwnika; ręczny obrót ma pierwszeństwo
        if (Time.unscaledTime - BraxPC.OstatniObrot < 1.1f) return; float kat = Vector3.SignedAngle(f, Quaternion.Euler(0f, 24f, 0f) * d, Vector3.up); if (Mathf.Abs(kat) > 9f) z.g.LookDelta(Mathf.Clamp(kat * 2.1f, -95f, 95f) * dt, 0f);
    }

    // ---------------- paski ----------------
    GUIStyle st, stM; int rozm;
    void OnGUI()
    {
        if (Gracza == null || ZGracz == null || Event.current.type != EventType.Repaint) return; float H = Screen.height, W = Screen.width, w = H * .42f, h = H * .021f, y = H * .045f; if (rozm != (int)H) { rozm = (int)H; st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(H * .026f), fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerLeft }; st.normal.textColor = Color.white; stM = new GUIStyle(st) { fontSize = Mathf.RoundToInt(H * .019f), alignment = TextAnchor.UpperCenter }; }
        float x = W * .5f - w - H * .055f; Pasek(x, y, w, h, ZGracz, false); st.alignment = TextAnchor.LowerLeft; GUI.Label(new Rect(x, y - H * .037f, w, H * .036f), "BRAX", st);
        var c = ZGracz.cel; if (c == null) foreach (var q in Gracza.z) if (q.druzyna == 1) { c = q; break; } if (c != null) { float x2 = W * .5f + H * .055f; Pasek(x2, y, w, h, c, true); st.alignment = TextAnchor.LowerRight; GUI.Label(new Rect(x2, y - H * .037f, w, H * .036f), c.Imie.ToUpperInvariant(), st); }
        GUI.Label(new Rect(0f, y + h + H * .016f, W, H * .03f), Gracza.tytul, stM);
        int a = 0, b = 0; foreach (var q in Gracza.z) if (q.hp > 0f) { if (q.druzyna == 0) a++; else b++; } if (Gracza.z.Count > 2) GUI.Label(new Rect(W * .5f - H * .05f, y - H * .008f, H * .1f, H * .03f), a + " : " + b, stM);
    }
    static void Pasek(float x, float y, float w, float h, Z z, bool odPrawej)
    {
        var c0 = GUI.color; GUI.color = new Color(0f, 0f, 0f, .62f); GUI.DrawTexture(new Rect(x - 2f, y - 2f, w + 4f, h + h * .45f + 5f), Texture2D.whiteTexture); float p = Mathf.Clamp01(z.hp / z.maks), k = Mathf.Clamp01(z.kond / 100f); GUI.color = p > .5f ? new Color(.36f, .86f, .32f) : p > .25f ? new Color(.95f, .74f, .2f) : new Color(.92f, .24f, .2f); GUI.DrawTexture(new Rect(odPrawej ? x + w * (1f - p) : x, y, w * p, h), Texture2D.whiteTexture);
        GUI.color = new Color(.88f, .9f, .9f, .85f); GUI.DrawTexture(new Rect(odPrawej ? x + w * (1f - k) : x, y + h + 2f, w * k, h * .4f), Texture2D.whiteTexture); GUI.color = c0;
    }
}
#endif

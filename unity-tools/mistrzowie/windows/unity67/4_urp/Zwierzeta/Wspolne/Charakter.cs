// CHARAKTER ZWIERZAT (wlasciciel, 26.12.2026, 16:05: "od razu wszystkim na tej wyspie charakter konkretny, maja chodzic, przemieszczac sie w stadzie, tygrys moze atakowac, gonic").
// Kazde zwierze ma glod, pragnienie, zmeczenie i odwage. Drapiezniki poluja (skradanie, sprint, skok, zer, sen), stada czuwaja i uciekaja razem, slonie bronia mlodych i chodza do wody,
// krokodyl czatuje przy brzegu, malpy ostrzegaja. Ruch robia animacje z GLB i Czworonog.cs / Malpa.cs, tu jest tylko decyzja: co teraz i dokad.
using System.Collections.Generic;
using UnityEngine;

public sealed class Gatunek
{
    public string nazwa; public float masa, wzrok = 30f, sprint = 8f, ugryzienie, zasiegUgryzienia = 1.4f, plochliwosc = 7f, odwaga = 1f, trawienie = 420f; public bool drapieznik, nocny, stadny, trawozerca, padlinozerca, czatownik; public string[] poluje = new string[0], boiSie = new string[0];
    static readonly Dictionary<string, Gatunek> W = new Dictionary<string, Gatunek>
    {
        { "Tygrys", new Gatunek { masa = 200, wzrok = 48f, sprint = 7f, ugryzienie = 34f, zasiegUgryzienia = 1.7f, drapieznik = true, nocny = true, poluje = new[] { "Hiena", "Zebra", "Malpa", "Flaming", "Iguana" }, boiSie = new[] { "Slon" }, odwaga = 1.6f, trawienie = 520f } },
        { "Hiena", new Gatunek { masa = 60, wzrok = 42f, sprint = 12f, ugryzienie = 12f, zasiegUgryzienia = 1.3f, drapieznik = true, nocny = true, stadny = true, padlinozerca = true, poluje = new[] { "Zebra", "Malpa", "Zyrafa" }, boiSie = new[] { "Slon", "Tygrys" }, odwaga = .8f, trawienie = 460f } },
        { "Krokodyl", new Gatunek { masa = 400, wzrok = 16f, sprint = 3.2f, ugryzienie = 48f, zasiegUgryzienia = 1.9f, drapieznik = true, czatownik = true, poluje = new[] { "Zebra", "Hiena", "Malpa", "Flaming", "Pelikan" }, boiSie = new[] { "Slon" }, odwaga = 2.5f, trawienie = 900f } },
        { "Slon", new Gatunek { masa = 5000, wzrok = 30f, sprint = 9f, ugryzienie = 55f, zasiegUgryzienia = 2.9f, stadny = true, trawozerca = true, odwaga = 9f } },
        { "Zebra", new Gatunek { masa = 300, wzrok = 38f, sprint = 14f, ugryzienie = 20f, stadny = true, trawozerca = true, plochliwosc = 9f, boiSie = new[] { "Tygrys", "Hiena", "Krokodyl" }, odwaga = .5f } },
        { "Zyrafa", new Gatunek { masa = 1100, wzrok = 60f, sprint = 14f, ugryzienie = 30f, stadny = true, trawozerca = true, plochliwosc = 7f, boiSie = new[] { "Tygrys", "Hiena" }, odwaga = .8f } },
        { "Malpa", new Gatunek { masa = 4, wzrok = 32f, sprint = 6f, stadny = true, trawozerca = true, plochliwosc = 3.2f, boiSie = new[] { "Tygrys", "Hiena", "Krokodyl", "Pyton" }, odwaga = .3f } },
        { "ZolwOlbrzymi", new Gatunek { masa = 180, wzrok = 12f, trawozerca = true, plochliwosc = 0f, odwaga = 5f } }, { "ZolwMorski", new Gatunek { masa = 130, wzrok = 12f, trawozerca = true, plochliwosc = 0f, odwaga = 5f } },
        { "Iguana", new Gatunek { masa = 5, wzrok = 14f, trawozerca = true, plochliwosc = 3f, boiSie = new[] { "Tygrys", "Hiena", "Pyton" }, odwaga = .3f } }, { "Waran", new Gatunek { masa = 60, wzrok = 20f, sprint = 5f, ugryzienie = 18f, drapieznik = true, padlinozerca = true, poluje = new[] { "Malpa", "Iguana" }, boiSie = new[] { "Slon", "Tygrys" }, odwaga = 1f } },
        { "Flaming", new Gatunek { masa = 3, wzrok = 25f, stadny = true, trawozerca = true, plochliwosc = 6f, boiSie = new[] { "Tygrys", "Hiena", "Krokodyl" }, odwaga = .2f } }, { "Pelikan", new Gatunek { masa = 8, wzrok = 25f, stadny = true, trawozerca = true, plochliwosc = 4f, boiSie = new[] { "Krokodyl" }, odwaga = .3f } },
        { "Pyton", new Gatunek { masa = 70, wzrok = 9f, sprint = 2f, ugryzienie = 22f, zasiegUgryzienia = 1.6f, drapieznik = true, czatownik = true, nocny = true, poluje = new[] { "Malpa", "Iguana" }, boiSie = new[] { "Slon" }, odwaga = 1f, trawienie = 1200f } }, { "Zmija", new Gatunek { masa = 1, wzrok = 5f, sprint = 1.5f, ugryzienie = 40f, zasiegUgryzienia = 1f, drapieznik = true, czatownik = true, boiSie = new[] { "Slon", "Zebra", "Zyrafa" }, odwaga = 1f, trawienie = 1500f } },
    };
    public static Gatunek Dla(string n) { Gatunek g; if (!W.TryGetValue(n, out g)) return null; g.nazwa = n; return g; }
    public bool Boi(string n) { foreach (var b in boiSie) if (b == n) return true; return false; } public bool Zje(string n) { foreach (var b in poluje) if (b == n) return true; return false; }
}

public sealed class Charakter
{
    public enum Zamiar { Spokoj, Czuwa, Idzie, Pije, Cien, Spi, Skrada, Goni, Skok, Zer, Odpoczywa, Ucieka, Ostrzega, Szarza, Okraza, Czatuje, Wraca, Zabawa, Czlowiek, Nie_zyje }
    readonly Zwierze z; public readonly Gatunek g; public Zamiar co = Zamiar.Spokoj; float glod, pragnienie, sily = 1f, odwaga, nast, odCo, ochota, doNastepnego, spojrzenOd = -99f; Zwierze ofiara, padlina; bool naGracza, trafil; Vector3 punkt, skokOd, skokDo; float kat, wolnyDo; bool mlode_; public bool mlode { get { return mlode_; } set { if (value && !mlode_ && osoba != null) { osoba.Mlode(); if (dzien != null) dzien.Nadaj(osoba); } mlode_ = value; } }
    /// <summary>jedyny w swoim rodzaju charakter tej sztuki</summary>
    public readonly Osobowosc osoba;
    public Charakter(Zwierze kto, Gatunek gat) { z = kto; g = gat; osoba = Osobowosc.Daj(gat.nazwa); odwaga = g.odwaga * Mathf.Lerp(.6f, 1.4f, osoba.odwaga); glod = Random.Range(.1f, .75f); pragnienie = Random.Range(0f, .7f); kat = Random.Range(0f, 360f); nast = Random.Range(0f, .6f); switch (g.nazwa) { case "Tygrys": dzien = new TygrysDzien(kto, this); glod = Random.Range(.15f, .5f); break; case "Hiena": dzien = new HienaDzien(kto, this); glod = Random.Range(.2f, .6f); break; case "Zebra": dzien = new ZebraDzien(kto, this); break; case "Slon": dzien = new SlonDzien(kto, this); break; case "Zyrafa": dzien = new ZyrafaDzien(kto, this); break; case "Malpa": dzien = new MalpaDzien(kto, this); break; case "Krokodyl": dzien = new KrokodylDzien(kto, this); break; case "ZolwOlbrzymi": case "ZolwMorski": dzien = new ZolwDzien(kto, this); break; } }
    /// <summary>stado wydaje polecenia (zbicie sie, odejscie), wlasne pomysly czekaja</summary>
    public bool Komenda; public void Luz() { if (!Komenda) return; Komenda = false; if (Zyje && co != Zamiar.Szarza) { Ustaw(Zamiar.Spokoj); ofiara = null; naGracza = false; } }
    public void Naprawde() { Komenda = false; if (!Zyje) return; naGracza = true; ofiara = null; wolnyDo = 0f; Szarza(); }
    public bool Zyje { get { return co != Zamiar.Nie_zyje; } } public bool Poluje { get { return co == Zamiar.Goni || co == Zamiar.Skok || co == Zamiar.Okraza && naGracza || co == Zamiar.Szarza; } } public bool Skrada { get { return co == Zamiar.Skrada || co == Zamiar.Czatuje; } } public Zwierze Ofiara { get { return ofiara; } }
    // ---- dzien z zycia (Dzien.cs, TygrysDzien.cs): dlugi charakter; Charakter zajmuje sie tylko tym, co nagle: strach, polowanie, czlowiek
    public Dzien dzien; public float Glod { get { return glod; } } public float Pragnienie { get { return pragnienie; } } public void Napil() { pragnienie = 0f; } public void Zjadl(float ile) { glod = Mathf.Max(0f, glod - ile); }
    /// <summary>ma teraz wolne: moze sie bawic, spac i chodzic wedlug dnia</summary>
    /// <summary>zabawa, powitanie, zapasy: dwa ciala blisko siebie</summary>
    public bool Bawi { get { return co == Zamiar.Zabawa || dzien != null && dzien.Zajety; } }
    public bool Wolny { get { return Zyje && !Komenda && (co == Zamiar.Spokoj || co == Zamiar.Idzie || co == Zamiar.Cien || co == Zamiar.Spi); } }
    public Zwierze CosBlisko(float r) { Zwierze b = null; float bd = r * r; foreach (var o in Zwierze.Wszystkie) { if (o == z || o.stado == z.stado || !o.mozg_Zyje) continue; float d = (o.transform.position - z.transform.position).sqrMagnitude; if (d < bd) { bd = d; b = o; } } return b; }
    /// <summary>zwierzyna, na ktora poluje: najchetniej mloda, na uboczu i slabsza</summary>
    public Zwierze Zwierzyna(float r) { Zwierze naj = null; float oc = 1e9f; foreach (var o in Zwierze.Wszystkie) { if (!o.mozg_Zyje || o.mozg == null || o.Niedostepne || !g.Zje(o.Gatunek_)) continue; float d = Plasko(o.transform.position, z.transform.position); if (d > r) continue; float w = d * (o.mozg.mlode ? .6f : 1f) * (o.stado && o.stado.Ilu(9f * S, o.transform.position) < 3 ? .75f : 1f) * Random.Range(.8f, 1.2f); if (w < oc) { oc = w; naj = o; } } return naj; }
    /// <summary>do sprawdzania: czym skonczylo sie ostatnie polowanie</summary>
    public string koniecLowow = "";
    public void Zapoluj(Zwierze o) { if (!Zyje || !o || !o.mozg_Zyje) return; koniecLowow = ""; dzien?.Przerwij(); ofiara = o; naGracza = false; wolnyDo = 0f; sily = 1f; Ustaw(Zamiar.Skrada); }
    int ugryzien; float wysokoOd; void Ustaw(Zamiar n) { if (co == n) return; if (co == Zamiar.Skok) z.KoniecLotu(); co = n; odCo = Time.time; if (dzien != null && n != Zamiar.Spokoj && n != Zamiar.Idzie && n != Zamiar.Cien && n != Zamiar.Spi) dzien.Przerwij(); } float Trwa { get { return Time.time - odCo; } }
    static float Plasko(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    float S { get { return z.stado ? z.stado.skala : z.Skala; } }

    // TYGRYSY RYCZA NA WIDOK CZLOWIEKA (wlasciciel, 29.12.2026, 01:00: "na widok kogokolwiek powinny ryczec"): kazdy, ktory widzi czlowieka albo auto, podnosi leb i ryczy pelnym gardlem, potem co kilka sekund, jeden po drugim.
    // Cicho siedzi tylko ten, ktory sie skrada, goni albo juz trzyma zdobycz.
    float rykNa = -1f; bool widzi;
    void RykNaWidok()
    {
        if (g.nazwa != "Tygrys" || mlode || Time.time < rykNa) return; bool jest = Natura.GraczPieszo && !Natura.GraczWWodzie || Natura.GraczAuto; float d = jest ? Vector3.Distance(z.transform.position, Natura.Gracz) : 1e9f; if (d > 30f * S || Natura.Spokoj_(Natura.Gracz)) { widzi = false; rykNa = Time.time + .5f; return; }
        if (co == Zamiar.Goni || co == Zamiar.Skok || co == Zamiar.Skrada || co == Zamiar.Okraza && !naGracza || z.NaAucie) { rykNa = Time.time + 1f; return; }
        if (d > 16f * S && Physics.Linecast(z.transform.position + Vector3.up * .9f * S, Natura.Gracz + Vector3.up * 1.4f, ~(1 << 2 | 1 << 8), QueryTriggerInteraction.Ignore)) { rykNa = Time.time + .6f; return; }
        if (!widzi) { widzi = true; rykNa = Time.time + Random.Range(.05f, 1.1f); return; }      // kazdy odzywa sie w swojej chwili, nie chorem
        rykNa = Time.time + Random.Range(9f, 17f); if (z.postawa) { z.postawa.PatrzNa = Natura.Gracz + Vector3.up * 1.3f * S; z.postawa.Patrz = 1f; } z.GlosZ("Ryk", 1f);
    }

    // ---------------- co klatke ----------------
    public void Mysl(float dt)
    {
        if (co == Zamiar.Nie_zyje) return; if (Komenda && co != Zamiar.Szarza) co = Zamiar.Spokoj; float doba = dt * (Natura.Noc == g.nocny ? 1f : .35f); glod = Mathf.Min(1f, glod + (g.drapieznik ? doba / g.trawienie : dt / 260f)); pragnienie = Mathf.Min(1f, pragnienie + dt / (Natura.Upal ? 170f : 320f)); if (co != Zamiar.Goni && co != Zamiar.Ucieka) sily = Mathf.Min(1f, sily + dt / 26f); odwaga = Mathf.Min(g.odwaga, odwaga + dt / 40f);
        switch (co) { case Zamiar.Goni: Goni(dt); return; case Zamiar.Skok: Skacze(dt); return; case Zamiar.Szarza: Szarzuje(dt); return; case Zamiar.Czlowiek: SpotkanieKlatka(dt); break; case Zamiar.Czuwa: if (g.drapieznik && naGracza) z.ObrocDo(Natura.Gracz, 60f); break; case Zamiar.Ostrzega: z.ObrocDo(naGracza || !ofiara ? Natura.Gracz : ofiara.transform.position, 55f); break; case Zamiar.Skrada: if (z.Stan != "Chodzi") z.ObrocDo(CelPoz(), 40f); break; case Zamiar.Okraza: if (z.Stan == "Stoi" || z.Stan == "Rozglada_sie" || z.Stan == "Reaguje") z.ObrocDo(CelPoz(), 90f); break; case Zamiar.Zer: if (padlina) z.ObrocDo(padlina.transform.position, 60f); break; }
        if (co == Zamiar.Zabawa && ofiara) { var pa = ofiara.transform.position; if (berek) z.CelTeraz(pa); if (berek && Time.time - berekOd > 1.1f && Plasko(z.transform.position, pa) < 1.35f * S || Trwa > zabawaDo || !ofiara.mozg_Zyje) { if (Trwa > zabawaDo || !ofiara.mozg_Zyje) Koniec_zabawy(); else { berek = false; Umknij(ofiara); if (ofiara.mozg != null) ofiara.mozg.Berek(); } } }
        if (Komenda) return; RykNaWidok(); nast -= dt; if (nast > 0f) return; nast = Natura.Blisko(z.transform.position, 130f) ? Random.Range(.22f, .38f) : 1.1f; if (Zagrozenie()) return; if (co == Zamiar.Czlowiek) { if (!Spotkanie(OdGracza)) Ustaw(Zamiar.Spokoj); return; } if (co == Zamiar.Zabawa && g.drapieznik && OdGracza < 14f * S) { Koniec_zabawy(); Obudzony(OdGracza); return; } if (co == Zamiar.Zabawa) { if (!berek && z.Skonczone) Umknij(ofiara); return; } if (g.drapieznik && Drapieznik()) return; if (z.stado && (dzien == null || dzien.WStadzie) && Stadne()) return; Zwykle();
    }
    Vector3 CelPoz() { return naGracza || !ofiara ? Natura.Gracz : ofiara.transform.position; }

    // ---------------- strach i obrona ----------------
    // sluch nie spi (wlasciciel, 26.12.2026, 23:46: „tygrys niby spi, a nawet nie reaguje, ze tu jestem”): drapiezniki slysza kroki z kilkunastu metrow, podnosza glowe, warcza, a potem atakuja albo odchodza
    float OdGracza { get { return Natura.GraczPieszo ? Vector3.Distance(z.transform.position, Natura.Gracz) : 1e9f; } } float bliskoPo;
    float Slyszy { get { return (g.nazwa == "Tygrys" ? 16f : 13f) * S * (Natura.GraczBiegnie ? 1.8f : 1f); } }
    void Obudzony(float d)
    {
        naGracza = true; ofiara = null; wolnyDo = 0f; bliskoPo = Time.time + 6f; if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.mozg != null) o.mozg.Obudz();
        if (d < 8f * S) { Ustaw(Zamiar.Ostrzega); z.GlosZ(g.nazwa == "Hiena" ? "Warczenie" : "Ryk", .8f); z.Rozkaz("Reaguje", 3.4f, .5f); } else { Ustaw(Zamiar.Czuwa); z.GlosZ("Pomruk", .8f); z.Rozkaz("Rozglada_sie", 5f, .8f); }
    }
    public void Obudz() { if (!Zyje || co != Zamiar.Spi || !g.drapieznik || g.czatownik) return; naGracza = true; ofiara = null; Ustaw(Zamiar.Czuwa); z.Rozkaz("Rozglada_sie", 5f, .9f); }
    // ---------------- tygrys i czlowiek (wlasciciel, 26.12.2026, 23:48: "powinien sie do mnie skradac, powinien ryczec, dac mi czas na ucieczke") ----------------
    // zauwaza i zastyga -> podchodzi nisko, zatrzymuje sie, gdy na niego patrzysz -> warczy -> ryczy i pokazuje zeby -> szarza, ktora staje kilka krokow przed czlowiekiem -> odchodzi, ogladajac sie.
    // Kto sie cofa przodem do niego, tego puszcza. Prawdziwy atak wlaczy sie dopiero, gdy wlasciciel przyjmie reszte ("a na koncu, jak to dopniemy, chce widziec, jak atakuja czlowieka").
    public static bool AtakujLudzi = true; enum Et { Nic, Zastygl, Podchodzi, Warczy, Ryczy, Szarza, Staje, Odchodzi } Et et; float etOd, spokojDo, glosPo, bylGd, szarzaIle;
    float EtTrwa { get { return Time.time - etOd; } } void Etap(Et n) { et = n; etOd = Time.time; }
    void Uwaga(float przysiad) { if (!z.postawa) return; z.postawa.PatrzNa = Natura.Gracz + Vector3.up * 1.7f; z.postawa.Patrz = 1f; z.postawa.Przysiad = przysiad; }
    bool Spotkanie(float gd)
    {
        bool trwa = co == Zamiar.Czlowiek; if (mlode || !trwa && gd > 4f * S && (Time.time < Natura.SpokojDo || Natura.Spokoj_(Natura.Gracz)) || Natura.GraczWWodzie && gd > 5f * S || gd > 1e8f) { if (trwa) { if (z.postawa) z.postawa.Zeruj(); et = Et.Nic; } return false; }
        if (!trwa)
        {
            if (co == Zamiar.Goni || co == Zamiar.Skok || co == Zamiar.Ucieka) return false; bool pusto = Physics.Linecast(z.transform.position + Vector3.up * .9f * S, Natura.Gracz + Vector3.up * 1.4f, ~(1 << 2 | 1 << 8), QueryTriggerInteraction.Ignore); float zasieg = (co == Zamiar.Spi || z.Stan == "Spi" ? 15f : co == Zamiar.Zer ? 14f : co == Zamiar.Skrada ? 9f : pusto ? 17f : 32f) * S * (Natura.GraczBiegnie ? 1.35f : 1f) * (osoba.Jest("leniuch") ? .55f : osoba.Jest("lowca") ? 1.3f : osoba.Jest("ostrozny") ? 1.25f : 1f);
            if (gd > zasieg || Time.time < spokojDo && gd > 8f * S) return false; Ustaw(Zamiar.Czlowiek); naGracza = true; ofiara = null; bylGd = gd; szarzaIle = osoba.zlosc > .72f || osoba.Jest("opiekun") && MlodeObok() ? 1f : 0f;      /* zly charakter nie robi szarzy na niby */ Etap(gd < 9f * S ? Et.Warczy : Et.Zastygl); z.Rozkaz("Stoi", 30f, z.Stan == "Spi" ? .9f : .35f); Uwaga(gd < 9f * S ? .3f : .6f); z.GlosZ("Ryk", 1f); rykNa = Time.time + 2.5f; widzi = true; if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.mozg != null && o.mozg.dzien != null && o.mozg.Wolny && Plasko(o.transform.position, z.transform.position) < 30f * S && Random.value < .7f) o.mozg.Wesprzyj(); return true;
        }
        var ja = z.transform.position; var gr = Natura.Gracz; bool patrzy = Natura.GraczPatrzy(ja), biegnie = Natura.GraczBiegnie, cofa = gd > bylGd + .35f; bylGd = Mathf.Lerp(bylGd, gd, .5f); float odw = osoba.odwaga;
        switch (et)
        {
            case Et.Zastygl: Uwaga(.6f); if (gd < 11f * S) { Etap(Et.Warczy); z.GlosZ("Warczenie", 1f); return true; } if (gd > 40f * S) { Odejdz(); et = Et.Nic; return false; } if (EtTrwa > 1.6f + 2.2f * (1f - odw)) Etap(odw < .30f && gd > 12f * S || osoba.Jest("leniuch") && gd > 14f * S ? Et.Odchodzi : Et.Podchodzi); return true;
            case Et.Podchodzi:
                Uwaga(1f); if (gd < 12.5f * S || EtTrwa > 30f) { z.Rozkaz("Stoi", 9f, .3f); Etap(Et.Warczy); z.GlosZ("Warczenie", 1f); return true; } if (gd > 46f * S) { Etap(Et.Odchodzi); return true; } if (Time.time > glosPo) { glosPo = Time.time + Random.Range(4.5f, 8f); z.GlosZ(Random.value < .5f ? "Pomruk" : "Warczenie", .55f); }
                // patrzysz na niego: zastyga albo idzie bokiem; odwrociles sie: podchodzi szybciej
                if (patrzy && !biegnie) { if (z.Stan == "Chodzi" && !z.Skonczone && Random.value < .35f) z.Rozkaz("Stoi", 4f, .35f); else if (z.Stan != "Chodzi" && Random.value < .22f) { kat = -kat; var bo = Quaternion.Euler(0f, kat > 0f ? 62f : -62f, 0f) * (gr - ja).normalized; Vector3 q; if (z.Grunt(ja + bo * 5f * S, out q)) z.RozkazIdz(q, false, .6f); } }
                else z.RozkazIdz(gr, false, biegnie ? 1.35f : .85f); return true;
            case Et.Warczy: Uwaga(.45f); if (z.Stan != "Reaguje") z.Rozkaz("Reaguje", 3.4f, .35f); if (cofa && gd > 15f * S) { Etap(Et.Odchodzi); return true; } if (EtTrwa > 2.4f || gd < 7f * S) { Etap(Et.Ryczy); z.Rozkaz("Stoi", 6f, .3f); z.GlosZ("Ryk", 1f); } return true;
            case Et.Ryczy:
                if (z.postawa) { Uwaga(0f); z.postawa.OgonGora = .5f; } if (EtTrwa > 2.3f && Time.time > glosPo) { glosPo = Time.time + 2.6f; z.GlosZ(Random.value < .6f ? "Ryk" : "Syk", 1f); } if (EtTrwa < 2.6f) return true;
                if (cofa && gd > 13f * S && osoba.zlosc < .72f || gd > (osoba.zlosc < .72f ? 24f : 38f) * S) { Etap(Et.Odchodzi); return true; } if (EtTrwa > Mathf.Lerp(4.4f, 2.7f, osoba.zlosc) || gd < 6f * S || biegnie) { Etap(Et.Szarza); if (z.postawa) z.postawa.Zeruj(); z.RozkazIdz(gr, true, 1f); z.GlosZ("Ryk", 1f); } return true;
            case Et.Szarza: if (z.Stan != "Biegnie" && EtTrwa > .5f || gd < (AtakujLudzi && szarzaIle >= 1f ? 0f : 4.6f * S) || EtTrwa > 6f) { szarzaIle++; Etap(Et.Staje); z.Rozkaz("Reaguje", 3.4f, .14f); z.GlosZ("Ryk", 1f); } else if (AtakujLudzi && szarzaIle >= 1f && gd < 9f * S) { et = Et.Nic; Rzuc(); } return true;
            case Et.Staje: Uwaga(.35f); if (EtTrwa < 2.4f) return true; if (AtakujLudzi && szarzaIle >= 1f && (gd < 7f * S || biegnie)) { et = Et.Nic; Rzuc(); return true; } if (gd < 6f * S && szarzaIle < 3f) { Vector3 q; if (z.Grunt(ja - (gr - ja).normalized * 4f * S, out q) && Random.value < .5f) { z.Skocz(q, .4f, 6f); } Etap(Et.Warczy); z.GlosZ("Warczenie", 1f); return true; } Etap(Et.Odchodzi); return true;
            case Et.Odchodzi:
                if (EtTrwa < .6f) { if (z.postawa) z.postawa.Zeruj(); Odejdz(); co = Zamiar.Czlowiek; etOd = Time.time - .7f; return true; } if (gd < 7f * S && EtTrwa > 2f) { Etap(Et.Warczy); z.GlosZ("Warczenie", 1f); z.Rozkaz("Stoi", 6f, .3f); return true; } if (z.postawa) { bool oglada = Mathf.Repeat(EtTrwa, 5f) > 3.2f; z.postawa.PatrzNa = gr + Vector3.up * 1.6f; z.postawa.Patrz = oglada ? .9f : 0f; } if (z.Stan == "Chodzi" && EtTrwa < 22f) return true; spokojDo = Time.time + Random.Range(16f, 34f); if (z.postawa) z.postawa.Zeruj(); et = Et.Nic; naGracza = false; Ustaw(Zamiar.Spokoj); return false;
        }
        return false;
    }
    bool MlodeObok() { if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o.mozg != null && o.mozg.mlode && o.mozg_Zyje && Plasko(o.transform.position, z.transform.position) < 22f * S) return true; return false; }
    /// <summary>drugi tygrys: obchodzi czlowieka z boku, w krzakach</summary>
    public void Wesprzyj() { if (!Wolny) return; Ustaw(Zamiar.Czlowiek); naGracza = true; ofiara = null; bylGd = OdGracza; Etap(Et.Zastygl); etOd = Time.time + Random.Range(.5f, 1.5f); kat = Random.value < .5f ? 60f : -60f; z.Rozkaz("Stoi", 9f, .6f); }
    void SpotkanieKlatka(float dt) { if (et == Et.Szarza) { z.CelTeraz(Natura.Gracz); return; } if (et == Et.Zastygl || et == Et.Warczy || et == Et.Ryczy || et == Et.Staje) { if (z.Stan != "Chodzi") { float k = z.KatDo(Natura.Gracz); if (k > 75f && z.Stan == "Stoi") z.StanPrzodem(Natura.Gracz); else z.ObrocDo(Natura.Gracz, 55f); } } }
    // odchodzi w krzaki: nie kazde spotkanie konczy sie atakiem
    void Odejdz() { naGracza = false; ofiara = null; wolnyDo = Time.time + 14f; Ustaw(Zamiar.Wraca); var d = z.transform.position - Natura.Gracz; d.y = 0f; d = d.sqrMagnitude < .1f ? -z.transform.forward : d.normalized; for (int i = 0; i < 10; i++) { Vector3 q; if (z.Grunt(z.transform.position + Quaternion.Euler(0f, Random.Range(-50f, 50f) * (1f + i * .15f), 0f) * d * Random.Range(14f, 24f) * S, out q)) { z.RozkazIdz(q, false, 1.2f); return; } } }
    bool Zagrozenie()
    {
        if (co == Zamiar.Ucieka) { if ((z.Stan == "Biegnie" || z.Stan == "Chodzi" && Trwa < 1.5f) && Trwa < 22f) { sily -= .012f; return true; } if (naGraczaUciekl && OdGracza < 30f * S && Trwa < 40f && !g.drapieznik) { odCo = Time.time; z.Uciekaj(Natura.Gracz); return true; } naGraczaUciekl = false; Ustaw(Zamiar.Czuwa); z.Rozkaz("Rozglada_sie", 6f); ochota = Time.time + 6f; return true; }
        if (Time.time < wolnyDo) return false; float gd = Natura.GraczPieszo ? Vector3.Distance(z.transform.position, Natura.Gracz) : 1e9f; Zwierze zly = null; float bd = 1e9f;
        foreach (var o in Zwierze.Wszystkie) { if (o == z || !o.mozg_Zyje || !g.Boi(o.Gatunek_)) continue; float d = Vector3.Distance(o.transform.position, z.transform.position); var m = o.mozg; float widzi = g.wzrok * (m == null ? .5f : m.Skrada ? co == Zamiar.Czuwa ? .5f : .22f : m.Poluje ? 1f : .45f) * (Natura.Noc && !g.nocny ? .7f : 1f); if (o.Gatunek_ == "Slon") widzi = 9f * S; if (d < widzi && d < bd) { bd = d; zly = o; } }
        // slonie: ostrzegaja, a gdy to nie pomaga, szarzuja; przepedzaja tez drapiezniki spod mlodych
        if (g.nazwa == "Slon")
        {
            if (mlode) return false; if (z.stado) gd = 1e9f; /* czlowiekiem zajmuje sie cale stado: Stado.Obrona */ Zwierze dr = null; bd = 15f * S; foreach (var o in Zwierze.Wszystkie) if (o.mozg_Zyje && o.mozg != null && o.mozg.g.drapieznik) { float d = Vector3.Distance(o.transform.position, z.transform.position); if (d < bd) { bd = d; dr = o; } }
            if (dr) { ofiara = dr; naGracza = false; if (co != Zamiar.Ostrzega) { Ustaw(Zamiar.Ostrzega); z.Rozkaz("Reaguje", 4.6f, .2f); } else if (Trwa > 3.5f) Szarza(); return true; }
            if (co == Zamiar.Ostrzega) { if (gd > 15f * S && Trwa > 4f || z.stado) { wolnyDo = Time.time + 6f; Ustaw(Zamiar.Spokoj); return false; } if (Trwa > 4.2f && gd < 9.5f * S || gd < 4.2f * S) Szarza(); else if (z.Skonczone) z.Rozkaz("Reaguje", 4.6f, .4f); return true; }
            if (gd < (z.stado && z.stado.mlode > 0 ? 12f : 8f) * S) { naGracza = true; ofiara = null; Ustaw(Zamiar.Ostrzega); z.Rozkaz("Reaguje", 4.6f, .2f); return true; } return false;
        }
        if (zly && !(g.drapieznik && zly.Gatunek_ == "Tygrys" && z.stado && z.stado.Ilu(18f, z.transform.position) >= 4)) { Plosz(zly.transform.position, bd); return true; }
        if (!g.drapieznik && g.plochliwosc > 0f && gd < Mathf.Max(g.plochliwosc * 1.35f, g.nazwa == "Malpa" ? 5f : 9f) * osoba.plochosc * S * (Natura.GraczBiegnie ? 1.7f : 1f)) { if ((g.nazwa == "Zebra" || g.nazwa == "Zyrafa") && gd < 1.6f * S && Vector3.Dot(z.transform.forward, (Natura.Gracz - z.transform.position).normalized) < -.35f) { Natura.Zran(g.ugryzienie, z.transform.position, z.Gatunek_); z.Rozkaz("Reaguje", 1f, .08f); } Plosz(Natura.Gracz, gd); return true; }
        if (!g.drapieznik && g.plochliwosc > 0f && Natura.GraczAuto) { float ga = Vector3.Distance(z.transform.position, Natura.Gracz), sz = Natura.GraczPredkosc.magnitude; if (sz > 1.5f && ga < (4f + Mathf.Min(sz, 16f) * .7f) * S) { Plosz(Natura.Gracz, ga); return true; } }
        // z daleka tylko patrza: glowy w gore, stado powoli odchodzi
        if (!g.drapieznik && g.plochliwosc > 0f && gd < g.plochliwosc * 3f * osoba.plochosc * S && co != Zamiar.Czuwa && Time.time - spojrzenOd > 22f) { spojrzenOd = Time.time; Ustaw(Zamiar.Czuwa); z.Rozkaz(g.nazwa == "Malpa" ? "Reaguje" : "Rozglada_sie", 4f, .3f); return true; }
        if (co == Zamiar.Czuwa) { if (g.drapieznik && naGracza && gd < 7f * S) { Ustaw(Zamiar.Ostrzega); z.GlosZ(g.nazwa == "Hiena" ? "Warczenie" : "Ryk", .9f); z.Rozkaz("Reaguje", 3.4f, .25f); return true; } if (Trwa < 4f) return true; Ustaw(Zamiar.Spokoj); } return false;
    }
    bool naGraczaUciekl;
    void Plosz(Vector3 od, float d) { naGraczaUciekl = (od - Natura.Gracz).sqrMagnitude < 1f; bool nowe = co != Zamiar.Ucieka; Ustaw(Zamiar.Ucieka); if (!nowe) return; if (g.nazwa == "Malpa" && d > 12f) z.GlosZ("Ostrzezenie", .8f); z.Uciekaj(od); z.stado?.Alarm(z, od, false, null); }
    /// <summary>wolane przez stado, gdy ktos inny sie sploszyl albo atakuje</summary>
    public void Alarm(Vector3 od) { if (!Zyje || co == Zamiar.Ucieka || g.nazwa == "Slon") return; Ustaw(Zamiar.Ucieka); z.Uciekaj(od); }
    void Szarza() { if (mlode) return; Ustaw(Zamiar.Szarza); trafil = false; z.GlosZ("Trabienie", 1f); z.RozkazIdz(CelPoz(), true, 1.35f); }
    void Szarzuje(float dt)
    {
        var c = CelPoz(); float d = Plasko(z.transform.position, c); z.CelTeraz(c); if (!trafil && d < g.zasiegUgryzienia * S) { trafil = true; if (naGracza) Natura.Zran(g.ugryzienie, z.transform.position, z.Gatunek_); else if (ofiara && ofiara.mozg != null) ofiara.mozg.Oberwal(3f, z.transform.position); }
        if (!naGracza && ofiara && ofiara.mozg != null && d < 11f * S) ofiara.mozg.Oberwal(dt * 1.5f, z.transform.position); if (trafil || Trwa > 5.5f || naGracza && !Natura.GraczPieszo || d > 34f * S) { wolnyDo = Time.time + (trafil ? 9f : 5f); Ustaw(Zamiar.Spokoj); z.Rozkaz("Rozglada_sie", 6f, .5f); }
    }
    /// <summary>dostal cios od gracza albo od slonia</summary>
    public void Oberwal(float sila, Vector3 od)
    {
        if (!Zyje) return; if (g.nazwa == "Slon") { naGracza = true; ofiara = null; wolnyDo = 0f; Szarza(); return; } odwaga -= sila; if (g.drapieznik && odwaga > 0f) { if (co != Zamiar.Skok) { z.Rozkaz("Reaguje", 1.2f, .08f); naGracza = true; ofiara = null; Ustaw(Zamiar.Okraza); doNastepnego = Time.time + 1.5f; } return; }
        naGracza = false; ofiara = null; wolnyDo = Time.time + 25f; glod = Mathf.Min(glod, .3f); Ustaw(Zamiar.Ucieka); z.Uciekaj(od); z.stado?.Alarm(z, od, false, null);
    }

    // ---------------- polowanie ----------------
    bool Drapieznik()
    {
        float gd = Natura.GraczPieszo ? Vector3.Distance(z.transform.position, Natura.Gracz) : 1e9f; if (g.czatownik) return Czatuje(gd);
        if (dzien != null && g.nazwa == "Tygrys" && Spotkanie(gd)) return true;
#if BRAX_WINDOWS
        if (dzien != null && g.nazwa == "Tygrys" && Wolny && Natura.GraczAuto && !mlode && Time.time > Natura.SpokojDo && !Natura.Spokoj_(Natura.Gracz) && SkokNaMaske.Sprobuj(z)) return true;
#endif
        // tygrys ma na auto cala scene (TygrysDzien.NaAuto): zauwaza, schodzi z drogi biegiem, biegnie obok albo podchodzi i okraza
        if (Natura.GraczAuto && !mlode && !z.NaAucie && Wolny && dzien is TygrysDzien tdA) tdA.Auto();
        // auto jedzie prosto na zwierze: wstaje i schodzi z drogi na bok (27.12: tygrysy klada sie na drodze)
        if (dzien != null && dzien.scena != "auto" && Natura.GraczAuto && Time.time > zDrogiPo && co != Zamiar.Goni && co != Zamiar.Skok && co != Zamiar.Skrada && co != Zamiar.Okraza && !z.NaAucie)
        {
            var ja = z.transform.position; var gp = Natura.Gracz; var v = Natura.GraczPredkosc; v.y = 0f; float ga = Plasko(ja, gp); if (ga < 22f * S && v.sqrMagnitude > 2.5f) { var kier = v.normalized; var doMnie = ja - gp; doMnie.y = 0f; float wzdluz = Vector3.Dot(doMnie, kier); var poprzek = Vector3.Cross(Vector3.up, kier); float bok = Vector3.Dot(doMnie, poprzek);
                if (wzdluz > 0f && Mathf.Abs(bok) < 3.2f * S) { zDrogiPo = Time.time + 7f; dzien.Przerwij(); Vector3 q; for (int i = 0; i < 2; i++) { float zn = (bok >= 0f ? 1f : -1f) * (i == 0 ? 1f : -1f); if (z.Grunt(ja + poprzek * zn * Random.Range(6f, 9f) * S + kier * 2f * S, out q)) { Ustaw(Zamiar.Wraca); z.RozkazIdz(q, ga < 11f * S, 1.2f); if (Random.value < .6f) z.GlosZ(g.nazwa == "Hiena" ? "Chichot" : "Warczenie", .7f); return true; } } } }
        }
        if (co == Zamiar.Spi) { if (gd < Slyszy && !Natura.GraczWWodzie) { Obudzony(gd); return true; } if (Natura.GraczAuto && Vector3.Distance(z.transform.position, Natura.Gracz) < 14f * S && Natura.GraczPredkosc.sqrMagnitude > 1f) { naGracza = true; ofiara = null; Ustaw(Zamiar.Czuwa); z.Rozkaz("Rozglada_sie", 5f, .8f); return true; } return false; }
        // klan hien czlowieka sie nie boi: otacza go i gryzie na zmiane (wlasciciel 28.12.2026, 18:39: "te, ktore sie nie boja, atakuja, to atakuja")
        if (AtakujLudzi && g.nazwa == "Hiena" && !mlode && Time.time > Natura.SpokojDo && !Natura.Spokoj_(Natura.Gracz) && !Natura.GraczWWodzie && Time.time > wolnyDo && z.stado && (co == Zamiar.Spokoj || co == Zamiar.Idzie || co == Zamiar.Cien || co == Zamiar.Czuwa) && gd < Mathf.Lerp(8f, 21f, osoba.zlosc) * S && z.stado.Ilu(22f * S, z.transform.position) >= 3) { dzien?.Przerwij(); naGracza = true; ofiara = null; Ustaw(Zamiar.Okraza); doNastepnego = Time.time + Random.Range(1.5f, 3.5f); z.GlosZ("Chichot", 1f); z.stado.Alarm(z, Vector3.zero, true, this); return true; }
        // hieny najedzone albo w pojedynke nie rzucaja sie na czlowieka: patrza, a gdy podchodzi, uciekaja
        if (g.nazwa == "Hiena" && gd < 15f * S && (co == Zamiar.Spokoj || co == Zamiar.Idzie || co == Zamiar.Cien || co == Zamiar.Zer) && (glod <= .5f || !z.stado || z.stado.Ilu(20f, z.transform.position) < 3)) { if (gd < 6.5f * S * (Natura.GraczBiegnie ? 1.6f : 1f)) { Plosz(Natura.Gracz, gd); return true; } if (Time.time - spojrzenOd > 14f) { spojrzenOd = Time.time; naGracza = true; Ustaw(Zamiar.Czuwa); z.Rozkaz("Rozglada_sie", 4.5f, .35f); return true; } }
        // nikt nie moze stac przy tygrysie, a on patrzy w bok: takze zaraz po poprzednim spotkaniu
        if (dzien == null && g.nazwa != "Hiena" && gd < 6.5f * S && !Natura.GraczWWodzie && Time.time > bliskoPo && (co == Zamiar.Spokoj || co == Zamiar.Idzie || co == Zamiar.Cien || co == Zamiar.Wraca)) { Obudzony(gd); return true; }
        if (co == Zamiar.Zer) { if (!padlina || padlina.mozg == null || padlina.mozg.Zyje) { Ustaw(Zamiar.Spokoj); return false; } if (dzien == null && gd < 5f * S && g.nazwa == "Tygrys") { naGracza = true; ofiara = null; Ustaw(Zamiar.Ostrzega); z.Rozkaz("Reaguje", 3.4f, .15f); return true; } if (g.nazwa == "Tygrys" && (Wlecze() || Odgania())) return true; if (Plasko(z.transform.position, padlina.transform.position) > 1.9f * S) { if (z.Stan != "Chodzi") z.RozkazIdz(padlina.transform.position + Quaternion.Euler(0f, kat, 0f) * Vector3.forward * 1.3f * S, false); return true; } if (z.Stan != "Je") z.Rozkaz("Je", 60f, .5f); glod -= .3f / 28f; if (glod <= .02f) { najadlO = Time.time; Ustaw(Zamiar.Odpoczywa); z.Rozkaz("Spi", Random.Range(50f, 110f), 1.2f); } return true; }
        if (co == Zamiar.Odpoczywa) { if (dzien == null && gd < 7f * S) { naGracza = true; ofiara = null; Ustaw(Zamiar.Ostrzega); z.Rozkaz("Reaguje", 3.4f, .2f); return true; } if (Trwa < 12f || !z.Skonczone) return true; Ustaw(Zamiar.Spokoj); return false; }
        if (co == Zamiar.Ostrzega) { if (gd < 4.5f * S || Trwa > 2.8f && gd < 9f * S && !Natura.GraczPatrzy(z.transform.position)) { Rzuc(); return true; } if (Trwa > 3.4f) { if (gd > 11f * S) { if (glod < .45f && Random.value < .6f) { Odejdz(); return true; } Ustaw(Zamiar.Spokoj); return false; } if (Trwa > 9f) { Rzuc(); return true; } if (z.Skonczone) z.Rozkaz("Reaguje", 3.4f, .3f); } return true; }
        // padlina: hieny zabieraja, gdy tygrysa nie ma albo gdy jest ich duzo
        if (g.padlinozerca && glod > .3f && (co == Zamiar.Spokoj || co == Zamiar.Idzie)) foreach (var o in Zwierze.Wszystkie) if (o.mozg != null && !o.mozg.Zyje && o.Gatunek_ != g.nazwa /* swoich nie zjada */ && Vector3.Distance(o.transform.position, z.transform.position) < 60f * S) { bool pilnuje = false; foreach (var q in Zwierze.Wszystkie) if (q.Gatunek_ == "Tygrys" && q.mozg != null && q.mozg.padlina == o) pilnuje = true; if (pilnuje && !(z.stado && z.stado.Sztuki.Count >= 4 && Random.value < .02f)) continue; padlina = o; Ustaw(Zamiar.Zer); return true; }
        if (co == Zamiar.Okraza) return Okraza(gd);
        if (co == Zamiar.Skrada)
        {
            float d = naGracza ? gd : ofiara && ofiara.mozg_Zyje && !ofiara.Niedostepne ? Vector3.Distance(z.transform.position, ofiara.transform.position) : 1e9f; if (d > g.wzrok * 1.5f * S || Trwa > 70f) { koniecLowow = "skradanie: " + (Trwa > 70f ? "za dlugo" : ofiara && ofiara.Niedostepne ? "ofiara weszla na drzewo" : "za daleko, " + d.ToString("F0") + " j."); ofiara = null; naGracza = false; Ustaw(Zamiar.Spokoj); wolnyDo = Time.time + 12f; return false; }
            bool widzi = naGracza ? Natura.GraczPatrzy(z.transform.position) : ofiara.mozg != null && ofiara.mozg.co == Zamiar.Ucieka; float skok = (naGracza ? 13f : 15f) * S;
            if (z.postawa && !naGracza) { z.postawa.Przysiad = d < 34f * S ? 1f : .45f; z.postawa.PatrzNa = ofiara.transform.position + Vector3.up * .9f * S; z.postawa.Patrz = 1f; if (d > skok && Vector3.Angle(ofiara.transform.forward, z.transform.position - ofiara.transform.position) < 42f && (ofiara.Stan == "Rozglada_sie" || ofiara.Stan == "Stoi") && Time.time > zastyglPo) { z.Rozkaz("Stoi", 3f, .3f); /* nieruchomieje z lapa nad ziemia */ if (Random.value < .7f) { z.postawa.LapaNr = Random.Range(0, 2); z.postawa.Lapa = 1f; } zastyglPo = Time.time + Random.Range(1.4f, 3.2f) + 2.5f; nast = Random.Range(1.2f, 2.8f); return true; } }
            // na patrzacego czlowieka tygrys nie rusza: przypada do ziemi, idzie bokiem i czeka, az sie odwroci
            if (naGracza && widzi && d > 6f * S && d < 26f * S) { if (Trwa > 45f) { naGracza = false; Ustaw(Zamiar.Spokoj); wolnyDo = Time.time + 30f; return false; } if (z.Stan != "Chodzi" || z.Skonczone) { var bo = Vector3.Cross(Vector3.up, (Natura.Gracz - z.transform.position).normalized) * (kat > 180f ? 1f : -1f); Vector3 q; if (z.Grunt(z.transform.position + bo * 5f * S, out q)) z.RozkazIdz(q, false, .6f); else kat = 360f - kat; } return true; }
            if (d < skok || widzi && !naGracza && d < skok * 1.8f || naGracza && Natura.GraczBiegnie && d < skok * 1.7f) { if (g.stadny) { Ustaw(Zamiar.Okraza); z.stado?.Alarm(z, Vector3.zero, true, this); } else Rzuc(); return true; } if (z.postawa) z.postawa.Lapa = 0f; z.RozkazIdz(CelPoz(), false, d < skok * 1.6f ? .55f : .9f); return true;
        }
        if (co != Zamiar.Spokoj && co != Zamiar.Idzie && co != Zamiar.Czuwa && co != Zamiar.Cien || Time.time < wolnyDo) return false;
        // szuka: gracz na jego terenie albo najblizsza ofiara, najchetniej mloda i na uboczu
        if (dzien != null) return false;      // na kogo i kiedy poluje, decyduje dzien
        float gracz = g.nazwa == "Hiena" ? glod > .5f && z.stado && z.stado.Ilu(20f, z.transform.position) >= 3 ? g.wzrok * .7f : 0f : glod > .35f ? g.wzrok * .8f : 15f; if (gd < gracz * S && !Natura.GraczWWodzie) { naGracza = true; ofiara = null; Ustaw(Zamiar.Skrada); z.GlosZ("Pomruk", .7f); return true; }
        if (glod < .5f) return false; Zwierze naj = null; float oc = 1e9f; foreach (var o in Zwierze.Wszystkie) { if (!o.mozg_Zyje || o.mozg == null || o.Niedostepne || !g.Zje(o.Gatunek_)) continue; float d = Vector3.Distance(o.transform.position, z.transform.position); if (d > g.wzrok * S) continue; float w = d * (o.mozg.mlode ? .55f : 1f); if (w < oc) { oc = w; naj = o; } } if (!naj) return false; ofiara = naj; naGracza = false; Ustaw(Zamiar.Skrada); return true;
    }
    /// <summary>stado prowadzi jedno, reszta dolacza do tego samego celu</summary>
    public void Dolacz(Charakter wodz) { if (!Zyje || !g.drapieznik || co == Zamiar.Zer || co == Zamiar.Ucieka) return; naGracza = wodz.naGracza; ofiara = wodz.ofiara; Ustaw(Zamiar.Okraza); doNastepnego = Time.time + Random.Range(1.2f, 4f); }
    bool Okraza(float gd)
    {
        float d = naGracza ? gd : ofiara && ofiara.mozg_Zyje ? Vector3.Distance(z.transform.position, ofiara.transform.position) : 1e9f; if (!naGracza && ofiara && ofiara.mozg != null && !ofiara.mozg.Zyje) { padlina = ofiara; ofiara = null; Ustaw(Zamiar.Zer); return true; }
        if (d > 40f * S || naGracza && (!Natura.GraczPieszo || Natura.GraczWWodzie) || Trwa > 60f) { naGracza = false; ofiara = null; wolnyDo = Time.time + 20f; Ustaw(Zamiar.Spokoj); return false; }
        if (Time.time > doNastepnego && d < 11f * S) { doNastepnego = Time.time + Random.Range(3.5f, 7f); Rzuc(); return true; } if (naGracza && g.nazwa == "Tygrys" && d > 9f * S && Time.time > doNastepnego) { Rzuc(); return true; }
        kat += (kat > 180f ? 1f : -1f) * 14f; var c = CelPoz(); var od = z.transform.position - c; od.y = 0f; var na = c + Quaternion.Euler(0f, (kat > 180f ? 32f : -32f), 0f) * (od.sqrMagnitude > .1f ? od.normalized : Vector3.forward) * 6.5f * S; Vector3 q; if (z.Grunt(na, out q)) z.RozkazIdz(q, d > 13f * S || Plasko(q, z.transform.position) > 5f * S, 1f); if (Random.value < .05f) z.GlosZ("Chichot", .8f); return true;
    }
    float zDrogiPo; /// <summary>kiedy skonczyl jesc: potem myje lapy i pysk</summary>
    public float najadlO = -999f;
    // zdobycz w cien: raz po upolowaniu, gdy cien jest blisko i zdobycz da sie uciagnac
    Zwierze wleczona; bool Wlecze()
    {
        if (Wleczenie.Trwa(z)) return true; if (wleczona == padlina || mlode) return false; if (Plasko(z.transform.position, padlina.transform.position) > 2.2f * S) return false; wleczona = padlina; if (padlina.mozg.g.masa > 420f || Time.time - padlina.mozg.odCo > 40f) return false;
        Vector3 c; if (!Natura.Cien(z, out c)) return false; float d = Plasko(c, z.transform.position); return d > 4f * S && d < 26f * S && Wleczenie.Zacznij(z, padlina, c);
    }
    // hiena krazy przy miesie: kladzie uszy, warczy i robi kilka szybkich krokow ku niej; gdy jest ich wiele, a on najedzony, odchodzi
    float hienaPo; bool Odgania()
    {
        if (Time.time < hienaPo) { if (z.Stan == "Biegnie") return true; return false; } Zwierze h = null; float bd = 13f * S; int ile = 0; foreach (var o in Zwierze.Wszystkie) if (o.Gatunek_ == "Hiena" && o.mozg_Zyje && o.isActiveAndEnabled) { float d = Plasko(o.transform.position, padlina.transform.position); if (d < 16f * S) ile++; if (d < bd) { bd = d; h = o; } } if (!h) { hienaPo = Time.time + 1.5f; if (z.postawa) z.postawa.Uszy = 0f; return false; }
        if (ile >= 3 && glod < .35f) { hienaPo = Time.time + 30f; z.GlosZ("Warczenie", .9f); if (z.postawa) z.postawa.Zeruj(); padlina = null; Ustaw(Zamiar.Wraca); wolnyDo = Time.time + 30f; var od = z.transform.position - h.transform.position; od.y = 0f; Vector3 q; if (z.Grunt(z.transform.position + od.normalized * 16f * S, out q)) z.RozkazIdz(q, false, 1.1f); return true; }
        hienaPo = Time.time + Random.Range(8f, 15f); if (z.postawa) { z.postawa.Uszy = -1f; z.postawa.PatrzNa = h.transform.position + Vector3.up * .6f * S; z.postawa.Patrz = 1f; } z.GlosZ(Random.value < .4f ? "Ryk" : "Warczenie", 1f); var k = h.transform.position - z.transform.position; k.y = 0f; Vector3 w; if (z.Grunt(z.transform.position + Vector3.ClampMagnitude(k * .7f, 5.5f * S), out w)) z.RozkazIdz(w, true, .8f); if (h.mozg != null) h.mozg.Plosz(z.transform.position, k.magnitude); return true;
    }
    float zastyglPo; void Rzuc() { trafil = false; if (z.postawa) { z.postawa.Zeruj(); } Ustaw(Zamiar.Goni); z.GlosZ(g.nazwa == "Hiena" ? "Warczenie" : "Ryk", .9f); z.RozkazIdz(CelPoz(), true, 1f); if (!naGracza && ofiara && ofiara.mozg != null) { ofiara.mozg.Ustaw(Zamiar.Ucieka); ofiara.Uciekaj(z.transform.position); ofiara.stado?.Alarm(ofiara, z.transform.position, false, null); } }
    void Goni(float dt)
    {
        var c = CelPoz(); var p = z.transform.position; float d = Plasko(p, c); sily -= dt / g.sprint; bool koniec = naGracza ? !Natura.GraczPieszo || Natura.GraczWWodzie : !ofiara || !ofiara.mozg_Zyje || ofiara.Niedostepne; if (koniec || sily <= 0f || d > g.wzrok * 1.6f * S) { koniecLowow = "poscig: " + (koniec ? (ofiara && ofiara.Niedostepne ? "ofiara uciekla na drzewo" : "ofiara znikla") : sily <= 0f ? "bez sil, zostalo " + d.ToString("F0") + " j." : "za daleko"); bool byl = naGracza; naGracza = false; ofiara = null; wolnyDo = Time.time + (byl ? 25f : 15f); Ustaw(Zamiar.Odpoczywa); z.Rozkaz("Rozglada_sie", 10f, .6f); return; }
        if (z.Stan != "Biegnie") z.RozkazIdz(c, true, 1f); z.CelTeraz(c + (naGracza ? Natura.GraczPredkosc : ofiara.transform.forward * 4f) * Mathf.Clamp(d / (9f * S), 0f, .5f)); float zas = g.zasiegUgryzienia * S; if (d > zas * 2.6f || Vector3.Angle(z.transform.forward, c - p) > 40f && d > zas) return; if (Mathf.Abs(c.y - p.y) > 2.2f * S) { wysokoOd += dt; if (wysokoOd > 2.5f) { wysokoOd = 0f; koniecLowow = "zdobycz za wysoko na skale"; naGracza = false; ofiara = null; wolnyDo = Time.time + 20f; Ustaw(Zamiar.Odpoczywa); z.Rozkaz("Rozglada_sie", 8f, .5f); } return; }
        Ustaw(Zamiar.Skok); skokOd = p; var k = c - p; k.y = 0f; skokDo = c - k.normalized * Dosieg; trafil = false;
    }
    // skok na ofiare: lot po luku w tempie biegu, zeby zebami i lapami trafic w cialo, a nie w powietrze
    // odleglosc, przy ktorej pysk dotyka ciala (wlasciciel 28.12.2026, 23:55: "one go gryza, a go nie dotykaja"): srodek zwierzecia staje o dlugosc glowy i szyi przed czlowiekiem, a nie w nim
    float Dosieg { get { return z.Przod * .90f + .24f * S; } }
    void Skacze(float dt)
    {
        float czas = Mathf.Clamp(Plasko(skokOd, skokDo) / (9.5f * S), .22f, .5f), u = Mathf.Clamp01(Trwa / czas); var c = CelPoz(); if (u < .6f) { var k = c - skokOd; k.y = 0f; skokDo = Vector3.Lerp(skokDo, c - k.normalized * Dosieg, dt * 8f); } var q = Vector3.Lerp(skokOd, skokDo, u); Vector3 zi; float y = z.Grunt(q, out zi) ? zi.y : Mathf.Lerp(skokOd.y, skokDo.y, u); q.y = y + Mathf.Sin(u * Mathf.PI) * (g.masa > 150f ? .95f : .45f) * S; z.transform.position = q; z.ObrocDo(c, 360f); z.KlatkaLotu(u, Mathf.Cos(u * Mathf.PI) * Mathf.PI * (g.masa > 150f ? .95f : .45f) * S / czas, Plasko(skokOd, skokDo) / czas); if (u < 1f) return; z.KoniecLotu();
        if (!trafil)
        {
            trafil = true; float d = Plasko(z.transform.position, c); koniecLowow = "skok: pudlo, " + d.ToString("F1") + " j."; if (naGracza) { if (d < Mathf.Max(g.zasiegUgryzienia * 1.25f * S, Dosieg + .45f * S) && Natura.GraczPieszo) { if (z.postawa) { z.postawa.PatrzNa = Natura.Gracz + Vector3.up * (g.masa > 150f ? 1.2f : .75f) * S; z.postawa.Patrz = 1f; }
#if BRAX_WINDOWS
                if (g.nazwa == "Tygrys" && !mlode && Powalenie.Zacznij(z)) { ugryzien = 0; naGracza = false; glod = .2f; wolnyDo = Time.time + 60f; return; } ugryzien++;
#endif
                bool lezy = Natura.Zran(g.ugryzienie * Random.Range(.8f, 1.15f), z.transform.position, z.Gatunek_); if (lezy) { naGracza = false; glod = .2f; wolnyDo = Time.time + 60f; Ustaw(Zamiar.Wraca); z.Rozkaz("Rozglada_sie", 5f, .3f); return; } } }
            else if (ofiara && ofiara.mozg != null && d < g.zasiegUgryzienia * 1.5f * S) { float szansa = ofiara.mozg.mlode ? .9f : g.masa / Mathf.Max(1f, ofiara.mozg.g.masa) > .5f ? .45f : .16f; if (Random.value < szansa) { koniecLowow = "zdobycz: " + ofiara.Gatunek_; ofiara.mozg.Padnij(); padlina = ofiara; ofiara = null; Ustaw(Zamiar.Zer); z.Rozkaz("Je", 60f, .25f); z.stado?.Zdobycz(padlina); return; } if (ofiara.mozg.g.ugryzienie > 0f && Random.value < .3f) Oberwal(.5f, ofiara.transform.position); }
        }
        if (g.stadny) { Ustaw(Zamiar.Okraza); doNastepnego = Time.time + Random.Range(3f, 6f); } else if (naGracza) { Ustaw(Zamiar.Okraza); doNastepnego = Time.time + Random.Range(1.4f, 2.6f); z.Rozkaz("Reaguje", 1.3f, .12f); } else { Ustaw(Zamiar.Goni); z.RozkazIdz(c, true, 1f); }
    }
    public void Uczta(Zwierze co_) { if (Zyje && g.drapieznik && glod > .15f) { padlina = co_; ofiara = null; naGracza = false; Ustaw(Zamiar.Zer); } }

    // krokodyl i waz: lezy bez ruchu, az cos podejdzie; dalej niz kilka metrow nie goni
    bool Czatuje(float gd)
    {
        if (co == Zamiar.Zer) { if (z.Stan != "Je") z.Rozkaz("Je", 45f, .4f); if (Trwa > 45f) { glod = 0f; Ustaw(Zamiar.Odpoczywa); z.Rozkaz("Spi", dzien != null ? Mathf.Lerp(90f, 16f, dzien.Zywo) : 90f, 1.2f); } return true; } if (co == Zamiar.Odpoczywa) { if (gd < 3f * S) { Reakcja(); return true; } if (!z.Skonczone) return true; Ustaw(Zamiar.Wraca); }
        if (co == Zamiar.Wraca || co == Zamiar.Okraza) { if (co == Zamiar.Okraza && gd < 5f * S && Time.time > doNastepnego) { doNastepnego = Time.time + 2.2f; Rzuc(); return true; } if (Plasko(z.transform.position, z.DomP) > 2.2f * S) { if (z.Stan != "Chodzi") z.RozkazIdz(z.DomP, false); return true; } Ustaw(Zamiar.Czatuje); z.Rozkaz(Lezy, 1e6f, .9f); return true; }
        if (co != Zamiar.Czatuje && co != Zamiar.Ostrzega) { Ustaw(Zamiar.Czatuje); z.Rozkaz(Lezy, 1e6f, .9f); } if (Time.time < wolnyDo) return true; float zas = (g.nazwa == "Krokodyl" ? 5.2f : 1.7f) * S; if (gd < zas) { naGracza = true; ofiara = null; sily = 1f; if (g.nazwa != "Krokodyl" && co != Zamiar.Ostrzega && gd > 1.1f * S) { Reakcja(); return true; } if (co == Zamiar.Ostrzega && Trwa < 1.6f && gd > 1f * S) return true; Rzuc(); return true; }
        if (co == Zamiar.Ostrzega && Trwa > 3f) { Ustaw(Zamiar.Czatuje); z.Rozkaz(Lezy, 1e6f, .7f); } if (glod > .3f) foreach (var o in Zwierze.Wszystkie) if (o.mozg_Zyje && o.mozg != null && !o.Niedostepne && g.Zje(o.Gatunek_) && Vector3.Distance(o.transform.position, z.transform.position) < zas) { naGracza = false; ofiara = o; sily = 1f; Rzuc(); return true; } if (dzien != null && co == Zamiar.Czatuje) dzien.Krok(); return true;
    }
    string Lezy { get { return g.nazwa == "Krokodyl" ? "Spi" : "Stoi"; } }      // krokodyl lezy na brzuchu jak kloda
    void Reakcja() { naGracza = true; Ustaw(Zamiar.Ostrzega); z.Rozkaz("Reaguje", 3.4f, .12f); }

    // ---------------- stado: wedrowka, czuwanie, sen ----------------
    bool Stadne()
    {
        var s = z.stado; float dd = Plasko(z.transform.position, z.DomP); bool sc = dzien != null && dzien.scena != ""; if (co == Zamiar.Pije) { if (Trwa > 26f) { pragnienie = 0f; if (g.nazwa == "Slon" && !mlode && Random.value < .75f) z.Tryska(); Ustaw(Zamiar.Spokoj); return true; } if (z.Stan != "Je" && z.Stan != "Chodzi") z.Rozkaz("Je", 60f, .7f); return true; }
        if (s.Wedruje) { if (dd > 1.6f * S) { dzien?.Przerwij(); bool bg = s.Biegiem && (dd > 3f * S || z.Stan == "Biegnie"); if ((z.Stan != "Chodzi" && z.Stan != "Biegnie") || z.Skonczone || Plasko(z.CelP, z.DomP) > 2f * S || bg != (z.Stan == "Biegnie")) z.RozkazIdz(z.DomP, bg, bg ? .85f : dd > 14f * S ? 1.25f : 1f); Ustaw(Zamiar.Idzie); return true; } if (co == Zamiar.Idzie) { Ustaw(Zamiar.Spokoj); z.Rozkaz("Stoi", Random.Range(1f, 4f), .4f); return true; } }
        if (s.Wedruje && dzien != null && !sc) return true;      // w marszu nie zaczyna nowych scen
        if (s.PrzyWodzie && pragnienie > .25f && !s.Wedruje) { Ustaw(Zamiar.Pije); punkt = s.Brzeg(z.transform.position); z.RozkazIdz(punkt, false); return true; }
        if (dd > s.rozrzut * (sc ? 3.4f : 1.25f)) { dzien?.Przerwij(); if (z.Stan != "Chodzi" && z.Stan != "Biegnie") z.RozkazIdz(z.DomP, dd > s.rozrzut * 4f, 1f); Ustaw(Zamiar.Idzie); return true; }
        // mlode trzyma sie matki
        if (mlode) { var m = s.Dorosly(z.transform.position); if (m && Plasko(m.transform.position, z.transform.position) > (sc ? 11f : 3.4f) * S) { dzien?.Przerwij(); if (z.Stan != "Chodzi" || Plasko(z.CelP, m.transform.position) > 3f * S) z.RozkazIdz(m.transform.position - m.transform.forward * .6f * S + m.transform.right * (Vector3.Dot(z.transform.position - m.transform.position, m.transform.right) < 0f ? -1f : 1f) * (m.Szer + z.Szer + .45f * S), false, 1.2f); return true; } }
        return false;
    }

    // ---------------- zabawa: berek i zapasy, tak jak bawia sie mlode koty, hieny i malpy ----------------
    bool berek; float zabawaDo, zabawaNast, berekOd; bool Lubi { get { return mlode || g.nazwa == "Tygrys" || g.nazwa == "Lew" || g.nazwa == "Hiena" || g.nazwa == "Malpa"; } }
    bool Zaczep() { if (!Lubi || !z.stado || Time.time < zabawaNast || glod > .7f || Random.value > (mlode ? .35f : .12f)) return false; foreach (var o in z.stado.Sztuki) if (o && o != z && o.mozg != null && o.mozg.Lubi && (o.mozg.co == Zamiar.Spokoj || o.mozg.co == Zamiar.Cien) && Plasko(o.transform.position, z.transform.position) < 12f * S) { float ile = Random.Range(9f, 20f); ofiara = o; zabawaDo = ile; Ustaw(Zamiar.Zabawa); o.mozg.ofiara = z; o.mozg.zabawaDo = ile; o.mozg.Ustaw(Zamiar.Zabawa); o.mozg.berek = false; o.mozg.Umknij(z); Berek(); return true; } return false; }
    void Berek() { berek = true; berekOd = Time.time; z.RozkazIdz(ofiara.transform.position, true, .75f); if (Random.value < .5f) z.GlosZ(g.nazwa == "Malpa" ? "Szczebiot" : g.nazwa == "Hiena" ? "Chichot" : "Pomruk", .5f); }
    void Umknij(Zwierze od) { if (!od) { Koniec_zabawy(); return; } var d = z.transform.position - od.transform.position; d.y = 0f; d = d.sqrMagnitude < .01f ? z.transform.forward : d.normalized; for (int i = 0; i < 6; i++) { Vector3 q; if (z.Grunt(z.transform.position + Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * d * Random.Range(4f, 9f) * S, out q) && Plasko(q, z.DomP) < z.stado.rozrzut * 1.6f) { z.RozkazIdz(q, true, .7f); return; } } z.Rozkaz("Reaguje", 1.6f, .15f); }
    void Koniec_zabawy() { zabawaNast = Time.time + Random.Range(60f, 160f); ofiara = null; Ustaw(Zamiar.Spokoj); z.Rozkaz(Random.value < .5f ? "Stoi" : "Rozglada_sie", 4f, .5f); }

    // ---------------- zwykly dzien ----------------
    void Zwykle()
    {
        if (dzien != null) { if (co == Zamiar.Wraca && Trwa < 6f || co == Zamiar.Spokoj && Trwa < .4f) return; if (dzien.WStadzie && co == Zamiar.Idzie && dzien.scena == "" && (z.Stan == "Chodzi" || z.Stan == "Biegnie") && !z.Skonczone && Trwa < 40f) return; if (co != Zamiar.Spokoj && co != Zamiar.Cien && co != Zamiar.Idzie && co != Zamiar.Spi) Ustaw(Zamiar.Spokoj); dzien.Krok(); return; }
        bool spi = Natura.Noc != g.nocny && (Natura.Noc || Natura.Poludnie); if (co == Zamiar.Spi) { if (spi && !(z.Skonczone && Random.value < .3f)) return; Ustaw(Zamiar.Spokoj); z.Rozkaz("Stoi", 3f, 1f); return; } if (co == Zamiar.Wraca && Trwa < 5f) return;
        if (!z.Skonczone && z.Stan != "Stoi" || z.Stan == "Stoi" && !z.Skonczone || Time.time < ochota) return; if (co != Zamiar.Spokoj && co != Zamiar.Cien) Ustaw(Zamiar.Spokoj);
        if (spi && Random.value < .55f && !(z.stado && z.stado.Czuwa(z))) { Ustaw(Zamiar.Spi); z.Rozkaz("Spi", Random.Range(60f, 160f), 1.2f); return; } if (z.stado && z.stado.Czuwa(z)) { z.Rozkaz("Rozglada_sie", 7f, .4f); return; }
        if (Natura.Upal && co != Zamiar.Cien && Random.value < .4f && Natura.Cien(z, out punkt)) { Ustaw(Zamiar.Cien); z.RozkazIdz(punkt, false); return; }
        if (Zaczep()) return; float x = Random.value; if (g.trawozerca) { if (glod > .15f && x < .52f) { glod -= .12f; z.Rozkaz("Je", Random.Range(8f, 24f), .8f); } else if (x < .78f) { Vector3 q; if (z.Grunt(z.transform.position + z.transform.forward * Random.Range(2f, 6f) * S + z.transform.right * Random.Range(-3f, 3f) * S, out q) && Plasko(q, z.DomP) < (z.stado ? z.stado.rozrzut : 12f)) z.RozkazIdz(q, false); else z.RozkazIdz(z.LosoweP(8f), false); } else if (x < .9f) z.Rozkaz("Rozglada_sie", 6f, .4f); else z.Rozkaz("Stoi", Random.Range(3f, 9f), .5f); if (g.nazwa == "Slon" && Natura.Upal && Random.value < .06f) z.Tryska(); }
        // drapieznik obchodzi swoj teren
        else if (x < .55f) z.RozkazIdz(z.LosoweP(z.stado ? z.stado.rozrzut : 40f), false); else if (x < .75f) z.Rozkaz("Rozglada_sie", 6.4f, .4f); else z.Rozkaz("Stoi", Random.Range(4f, 12f), .5f);
    }

    // ---------------- koniec i powrot ----------------
    /// <summary>upolowane: lezy, a gdy nikt nie patrzy, na jego miejsce przychodzi nowa sztuka z glebi wyspy</summary>
    public void Padnij() { Ustaw(Zamiar.Nie_zyje); z.Rozkaz("Spi", 1e9f, .35f); z.Zamroz(1.2f); Natura.Pochowaj(z, Time.time + 150f); Krew.Rozlej(z.transform.position + z.transform.forward * z.Przod * .45f, Mathf.Lerp(.8f, 2.6f, Mathf.InverseLerp(4f, 400f, g.masa)) * S, 150f); }
    public void Wroc(Vector3 p) { z.transform.position = p; z.Odmroz(); glod = .3f; pragnienie = .3f; sily = 1f; odwaga = g.odwaga; co = Zamiar.Spokoj; odCo = Time.time; ofiara = padlina = null; naGracza = false; z.Rozkaz("Stoi", 3f, 0f); }
}

/// <summary>Swiat zwierzat: gracz, pora dnia, cien, trafienia. Gdzie indziej zwierzeta nic nie wiedza o reszcie gry.</summary>
public static class Natura
{
    /// <summary>po ataku drapieznika na czlowieka co najmniej 3 minuty spokoju (wlasciciel 29.12.2026, 01:41: „gdzie bym nie byl, to one sa i atakuja”)</summary>
    public static float SpokojDo;
    /// <summary>miejsca dla ludzi: plaza, przystan, bary i brzeg morza; tu nic nie poluje na czlowieka i nic nie ryczy z krzakow</summary>
    public static bool Spokoj_(Vector3 p) { var m = (p - new Vector3(700f, -2.59f, -6500f)) / 1.2944444f; return m.y < 2.6f || m.z < -195f && m.x > -470f && m.x < 210f; }
    /// <summary>kamera safari: zwierzeta zyja tak, jakby czlowieka nie bylo</summary>
    public static bool Ukryty;
    // pnie drzew z terenu, w kratkach 16 j.: do ocierania sie, drapania i omijania
    static Dictionary<Vector2Int, List<Vector4>> pnie; static Terrain pnieT; static Dictionary<Vector2Int, List<float>> pnieH;
    /// pien, na ktory da sie wejsc (wlasciciel, 27.12.2026, 05:46 i 05:54: malpy po drzewach): os przy ziemi, promien i wysokosc pnia. "nieKu": nie wybiera drzewa w strone zagrozenia
    public static bool Pien(Vector3 p, float r, float minGruby, float minWysoki, out Vector3 gdzie, out float gruby, out float wysoki, Vector3? nieKu = null, System.Func<Vector3, float, bool> wolny = null)
    {
        gdzie = p; gruby = .3f; wysoki = 0f; Vector3 g0; float r0; Drzewo(p, 1f, out g0, out r0); if (pnie == null) return false;      // Drzewo() buduje spis pni przy pierwszym pytaniu
        int cx = Mathf.FloorToInt(p.x / 16f), cz = Mathf.FloorToInt(p.z / 16f), n = Mathf.CeilToInt(r / 16f); float naj = r * r; bool jest = false; Vector3 zle = default; if (nieKu.HasValue) { zle = nieKu.Value - p; zle.y = 0f; zle = zle.sqrMagnitude > .01f ? zle.normalized : default; }
        for (int x = -n; x <= n; x++) for (int y = -n; y <= n; y++)
            {
                var k = new Vector2Int(cx + x, cz + y); List<Vector4> l; if (!pnie.TryGetValue(k, out l)) continue; var lh = pnieH[k];
                for (int i = 0; i < l.Count; i++) { var q = l[i]; if (q.w < minGruby || lh[i] < minWysoki) continue; float dx = q.x - p.x, dz = q.z - p.z, d = dx * dx + dz * dz; if (d > naj) continue; if (nieKu.HasValue && d > 1f && (dx * zle.x + dz * zle.z) / Mathf.Sqrt(d) > .3f) continue; if (wolny != null && !wolny(new Vector3(q.x, q.y, q.z), q.w)) continue; naj = d; gdzie = new Vector3(q.x, q.y, q.z); gruby = q.w; wysoki = lh[i]; jest = true; }
            }
        return jest;
    }
    public static bool Drzewo(Vector3 p, float r, out Vector3 gdzie, out float gruby)
    {
        gdzie = p; gruby = .3f; var t = Terrain.activeTerrain; if (!t) return false; if (pnie == null || pnieT != t)
        {
            pnie = new Dictionary<Vector2Int, List<Vector4>>(); pnieH = new Dictionary<Vector2Int, List<float>>(); pnieT = t; var d = t.terrainData; var pr = d.treePrototypes; var cc = new CapsuleCollider[pr.Length]; for (int i = 0; i < pr.Length; i++) cc[i] = pr[i].prefab ? pr[i].prefab.GetComponentInChildren<CapsuleCollider>(true) : null;
            foreach (var q in d.treeInstances) { var c = cc[q.prototypeIndex]; if (!c || c.height * q.heightScale < 2.2f) continue; var w = Vector3.Scale(q.position, d.size) + t.transform.position; var k = new Vector2Int(Mathf.FloorToInt(w.x / 16f), Mathf.FloorToInt(w.z / 16f)); List<Vector4> l; if (!pnie.TryGetValue(k, out l)) { pnie[k] = l = new List<Vector4>(); pnieH[k] = new List<float>(); } l.Add(new Vector4(w.x, w.y, w.z, c.radius * q.widthScale)); pnieH[k].Add((c.center.y + c.height * .5f) * q.heightScale); }
        }
        int cx = Mathf.FloorToInt(p.x / 16f), cz = Mathf.FloorToInt(p.z / 16f), n = Mathf.CeilToInt(r / 16f); float naj = r * r; bool jest = false; for (int x = -n; x <= n; x++) for (int y = -n; y <= n; y++) { List<Vector4> l; if (!pnie.TryGetValue(new Vector2Int(cx + x, cz + y), out l)) continue; foreach (var q in l) { float d = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z); if (d > naj || d < 2.2f) continue; if (jest && Random.value < .35f) continue; naj = d; gdzie = new Vector3(q.x, q.y, q.z); gruby = q.w; jest = true; } } return jest;
    }
    static int klatka = -1; static Vector3 gracz, poprz, predkosc; static bool pieszo, woda, auto_; static float godzina = 12f; static Camera kam; static readonly List<(Zwierze z, float kiedy)> padle = new List<(Zwierze, float)>();
    static void Odswiez()
    {
        if (klatka == Time.frameCount) return; klatka = Time.frameCount; if (!kam) kam = Camera.main; poprz = gracz;
#if BRAX_WINDOWS
        var g = BraxChampionsGry.Gracz; if (g) { gracz = g.transform.position; woda = g.Swimming; pieszo = !g.championsCar && !g.vessel && !g.rivaRide && !g.Martwy && !g.Wstrzymany && !BraxWejscieMM.Trwa && !BraxZdrowieMM.Lezy && !Ukryty; auto_ = g.championsCar && !g.Wstrzymany && !Ukryty; } else { pieszo = auto_ = false; if (kam) gracz = kam.transform.position; } { float zt = BraxChampionsNiebo.Zegar; godzina = BraxZycie.Jest ? BraxZycie.Godzina % 24f : (zt < 3600f ? 6f + zt / 240f : 21f + (zt - 3600f) / 1200f * 9f) % 24f; }      // na wyspie nie ma BraxZycie (ludzie miasta): godzina prosto z zegara nieba, inaczej zwierzeta mialyby wieczne poludnie
#else
        if (kam) gracz = kam.transform.position; pieszo = kam;
#endif
        float dt = Time.deltaTime; if (dt > 0f) { var v = (gracz - poprz) / dt; if (v.sqrMagnitude < 400f) predkosc = Vector3.Lerp(predkosc, v, 1f - Mathf.Exp(-dt * 8f)); }
        for (int i = padle.Count - 1; i >= 0; i--) { var (z, kiedy) = padle[i]; if (!z) { padle.RemoveAt(i); continue; } if (Time.time < kiedy || Widac(z.transform.position)) continue; for (int k = 0; k < 12; k++) { var q = z.stado ? z.stado.transform.position : z.DomP; var u = Random.insideUnitCircle * 30f; Vector3 p; if (!z.Grunt(q + new Vector3(u.x, 0f, u.y), out p) || Widac(p)) continue; z.mozg.Wroc(p); padle.RemoveAt(i); break; } }
    }
    /// <summary>delikatnie wypycha czlowieka z ciala zwierzecia, zeby nie utknal w srodku</summary>
    public static void Odepchnij(Vector3 v)
    {
#if BRAX_WINDOWS
        var g = BraxChampionsGry.Gracz; var c = g ? g.GetComponent<CharacterController>() : null; if (c && c.enabled) c.Move(v);
#endif
    }
    public static Vector3 Gracz { get { Odswiez(); return gracz; } } public static Vector3 GraczPredkosc { get { Odswiez(); return predkosc; } } public static bool GraczPieszo { get { Odswiez(); return pieszo; } } public static bool GraczAuto { get { Odswiez(); return auto_; } } public static bool GraczWWodzie { get { Odswiez(); return woda; } } public static bool GraczBiegnie { get { Odswiez(); return new Vector2(predkosc.x, predkosc.z).magnitude > 4.2f; } }
    public static float Godzina { get { Odswiez(); return godzina; } } public static bool Noc { get { float h = Godzina; return h > 20.5f || h < 5.5f; } } public static bool Poludnie { get { float h = Godzina; return h > 11.5f && h < 15f; } }
    public static bool Upal { get { return Poludnie; } }
    public static bool GraczPatrzy(Vector3 p) { Odswiez(); return kam && Vector3.Angle(kam.transform.forward, p + Vector3.up - kam.transform.position) < 38f; }
    public static bool Blisko(Vector3 p, float r) { Odswiez(); return kam && (kam.transform.position - p).sqrMagnitude < r * r; }
    public static bool Widac(Vector3 p) { Odswiez(); if (!kam) return false; var v = kam.WorldToViewportPoint(p + Vector3.up); float d = Vector3.Distance(p, kam.transform.position); return d < 25f || d < 190f && v.z > 0f && v.x > -.1f && v.x < 1.1f && v.y > -.1f && v.y < 1.1f; }
    public static void Pochowaj(Zwierze z, float kiedy) { padle.Add((z, kiedy)); }
    /// <summary>miejsce w cieniu drzewa albo skaly niedaleko</summary>
    public static bool Cien(Zwierze z, out Vector3 w) { w = default; var s = RenderSettings.sun; if (!s) return false; for (int i = 0; i < 7; i++) { var u = Random.insideUnitCircle * 22f; Vector3 p; if (z.Grunt(z.transform.position + new Vector3(u.x, 0f, u.y), out p) && Physics.Raycast(p + Vector3.up * .8f, -s.transform.forward, 30f, ~0, QueryTriggerInteraction.Ignore)) { w = p; return true; } } return false; }
    /// <summary>zwierze trafilo gracza; true, gdy gracz padl</summary>
    public static bool Zran(float ile, Vector3 skad, string kto)
    {
#if BRAX_WINDOWS
        return BraxZdrowieMM.Zran(ile, skad, kto);
#else
        return false;
#endif
    }
    /// <summary>cios gracza: najblizsze zwierze przed nim</summary>
    public static bool Cios(Vector3 p, Vector3 f, bool noga) { Zwierze b = null; float bd = 2.6f; foreach (var o in Zwierze.Wszystkie) { if (o.mozg == null || !o.mozg.Zyje) continue; var d = o.transform.position - p; d.y = 0f; float m = d.magnitude - (o.mozg.g.masa > 1000f ? 1.4f : o.mozg.g.masa > 150f ? .7f : .2f); if (m < bd && Vector3.Dot(d.normalized, f) > .35f) { bd = m; b = o; } } if (!b) return false;
#if BRAX_WINDOWS
        b.mozg.Oberwal((noga ? .55f : .4f) * BraxAurelia.SilaCiosu, p); return true;
#else
        b.mozg.Oberwal(noga ? .55f : .4f, p); return true;
#endif
    }
}

// Zachowanie kapucynki: chodzi, biega, rozglada sie na dwoch nogach, siada i je owoc, spi, straszy gracza i ucieka.
// Animacje sa "w miejscu", ten skrypt przesuwa zwierze z predkoscia zgodna z krokiem.
using UnityEngine;

public class Malpa : Zwierze
{
    [Header("Predkosci zgodne z animacjami, m/s - przy tych wartosciach stopy sie nie slizgaja")]
    public float predkoscChodu = 0.50f;
    public float predkoscBiegu = 2.0f;
    [Header("Glosnosci")]
    [Range(0f, 1f)] public float glos = .45f;
    [Range(0f, 1f)] public float kroki = .16f, jedzenie = .35f;

    // chwile, w ktorych dlon albo stopa dotyka ziemi, w czesciach cyklu
    static readonly float[] FazyChodu = { 0f, .12f, .50f, .62f }, FazyBiegu = { 0f, .11f, .47f, .58f };
    static readonly float[] Jedzenie = { .62f, 1.12f, 1.55f, 2.15f, 2.78f, 3.92f, 4.42f, 4.95f, 5.55f, 6.15f };
    const float CyklChodu = .60f, CyklBiegu = .40f, CzasJedzenia = 7f; int nr; float poprz;

    protected override void Awake() { base.Awake(); if (enabled) Graj("Stoi", Random.Range(1f, 5f), 0f); }
    protected override void Graj(string s, float czas, float plynnie = .22f)
    {
        // rozkaz z zewnatrz, gdy jest na pniu: najpierw schodzi, potem go wykona; w drodze do pnia: drzewo odwolane
        // stado ucieka albo patrzy na czlowieka, a ta siedzi na pniu: zostaje na gorze, bo tam jest bezpieczna
        if (!swoj && NaDrzewie && (proba || Time.time - grozbaOd < 6f || Grozba(30f) < 1e8f)) { grozbaOd = Time.time; return; }
        if (!swoj && NaDrzewie) { if (!maPo || poS != s) Zapisz("rozkaz " + s + " na pniu: schodzi"); maPo = true; poS = s; poCzas = czas; poPlynnie = plynnie; if (dr != Dr.Schodzi || celWys > 0f) Na(0f, 1.5f); return; }
        if (!swoj && dr == Dr.Dobiega) { Zapisz("rozkaz " + s + " w drodze: drzewo odwolane"); dr = Dr.Nie; naPniach.Remove(this); if (mozg != null) mozg.Luz(); }
        else if (!swoj && dr == Dr.Odchodzi) { dr = Dr.Nie; naPniach.Remove(this); if (mozg != null) mozg.Luz(); }
        nr = 0; poprz = -1e-4f; base.Graj(s, czas, plynnie);
    }
    void Swoj(string s, float czas, float plynnie) { swoj = true; try { Graj(s, czas, plynnie); } finally { swoj = false; } }

    // ================= DRZEWA =================
    // (wlasciciel, 27.12.2026, 05:46: "Po drzewach w ogole skacze ta malpa?"; 05:54: "robcie te ruchy odpowiednio po drzewu")
    // Klipy Wspina, Schodzi i Na_pniu (plik Malpa_Drzewo.glb) sa zrobione na jej wlasnym szkielecie i sa "w miejscu": pien stoi przed malpa, a jego kora przechodzi przez punkt zero.
    // Skrypt przesuwa malpe po pniu dokladnie o tyle, ile wynosi krok w klipie (22 cm na cykl przy skali 1), wiec dlonie i stopy nie slizgaja sie po korze.
    // Na pniu jest poza zasiegiem drapieznika. Sploszona ucieka na najblizsze drzewo, wchodzi wysoko i krzyczy, dopoki zagrozenie nie odejdzie.
    public enum Dr { Nie, Dobiega, Wchodzi, Wisi, Schodzi, Odchodzi }
    const float KrokWspin = .22f, CyklWspin = 14f / 24f, DlonBok = .136f, DlonGleb = .075f;
    static readonly System.Collections.Generic.List<Malpa> naPniach = new System.Collections.Generic.List<Malpa>();
    Dr dr; Vector3 pienOs, kuPniowi, przyPniu; float pienR, pienH, wys, celWys, tempoDrz = 1f, wisiDo, dobiegaDo, grozbaOd = -99f, czujNast, krzykNast, odsun, ziemiaY; int przenosiny; bool swoj, maPo, zeStrachu, proba; string poS; float poCzas, poPlynnie;
    // slad ostatnich zdarzen na drzewie: do sprawdzania z pilota (zwyspa malpy), bo w gestwinie malpy czesto nie widac
    readonly System.Collections.Generic.List<string> slad = new System.Collections.Generic.List<string>(); void Zapisz(string co) { slad.Add(Time.time.ToString("F0") + " " + co); if (slad.Count > 9) slad.RemoveAt(0); }
    public static string Raport()
    {
        var sb = new System.Text.StringBuilder(); int n = 0, na = 0;
        foreach (var o in Wszystkie) { var m = o as Malpa; if (!m) continue; n++; if (m.NaDrzewie) na++; if (m.slad.Count == 0 && m.dr == Dr.Nie) continue; sb.Append(" | ").Append(m.name).Append(' ').Append(m.stan).Append(' ').Append(m.dr).Append(' ').Append(m.wys.ToString("F1")).Append(" m, pien r ").Append(m.pienR.ToString("F2")).Append(" h ").Append(m.pienH.ToString("F1")).Append(": ").Append(string.Join("; ", m.slad)); }
        return "malp " + n + ", na pniach " + na + ", klipy " + (n > 0 ? "" : "?") + sb;
    }
    public Dr Drzewo_ { get { return dr; } } public float Wysoko { get { return wys; } } public bool MaDrzewa { get { return MaKlip("Wspina") && MaKlip("Schodzi") && MaKlip("Na_pniu"); } }
    public bool NaDrzewie { get { return dr == Dr.Wchodzi || dr == Dr.Wisi || dr == Dr.Schodzi; } }
    public override bool Niedostepne { get { return NaDrzewie && wys > 1.1f * skala; } }
    public override bool SamoSteruje { get { return dr != Dr.Nie; } }
    protected override void OnDisable() { base.OnDisable(); naPniach.Remove(this); }
    static float Pl(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    /// odleglosc punktu zero malpy od osi pnia, przy ktorej jej dlonie leza na korze (klip zrobiono dla pnia o promieniu 16 cm; na grubszym kora jest bardziej plaska)
    float Chwyt(float r) { float b = DlonBok * skala; return DlonGleb * skala + Mathf.Sqrt(Mathf.Max(0f, r * r - b * b)); }
    float Gora { get { return Mathf.Min(pienH - .75f * skala, 9f); } }
    int IleNa(Vector3 os) { int n = 0; foreach (var m in naPniach) if (m && m != this && m.dr != Dr.Nie && Pl(m.pienOs, os) < .25f) n++; return n; }
    static int Miejsc(float r) { return r < .32f ? 1 : r < .65f ? 2 : 3; }

    /// szuka pnia w poblizu i wchodzi na niego; "odCzego": ucieka, wiec nie biegnie w tamta strone. False, gdy nie ma gdzie.
    public bool NaDrzewo(Vector3? odCzego = null, float zasieg = 20f, bool biegiem = false)
    {
        if (dr != Dr.Nie || !MaDrzewa || !mozg_Zyje) return false; Vector3 os; float r, h;
        if (!Natura.Pien(transform.position, zasieg * skala, DlonBok * skala * 1.1f, 3.2f, out os, out r, out h, odCzego, (q, rr) => IleNa(q) < Miejsc(rr))) return false;
        return NaPien(os, r, h, odCzego.HasValue, biegiem);
    }
    /// odleglosc do najblizszego pnia, na ktory da sie wejsc (do wyboru malpy przy sprawdzaniu)
    public float DoPnia(float zasieg) { Vector3 os; float r, h; return MaDrzewa && Natura.Pien(transform.position, zasieg * skala, DlonBok * skala * 1.1f, 3.2f, out os, out r, out h) ? Pl(os, transform.position) : 1e9f; }
    public bool NaPien(Vector3 os, float r, float h, bool strach, bool biegiem = false, float naWys = -1f)
    {
        if (dr != Dr.Nie || !MaDrzewa || !mozg_Zyje || r < DlonBok * skala * 1.1f) return false; pienOs = os; pienR = r; pienH = h; if (Gora < 1.9f || IleNa(os) >= Miejsc(r)) return false;
        var d = os - transform.position; d.y = 0f; kuPniowi = d.sqrMagnitude < .0004f ? transform.forward : d.normalized;
        // druga i trzecia malpa na tym samym pniu wchodzi z innej strony
        for (int i = 0; i < 6; i++) { bool wolno = true; foreach (var m in naPniach) if (m && m != this && m.dr != Dr.Nie && Pl(m.pienOs, os) < .25f && Vector3.Angle(m.kuPniowi, kuPniowi) < 100f) wolno = false; if (wolno) break; kuPniowi = Quaternion.Euler(0f, 60f, 0f) * kuPniowi; }
        zeStrachu = strach; celWys = strach ? Mathf.Min(Gora, Random.Range(3.6f, 6f)) : Random.Range(Mathf.Min(Gora, 2.2f), Gora); przenosiny = strach ? 0 : Random.Range(1, 4); tempoDrz = strach ? 1.7f : Random.Range(.95f, 1.25f); maPo = false; proba = naWys > 0f; if (proba) { celWys = Mathf.Min(Gora, naWys); przenosiny = 0; tempoDrz = 1f; }
        przyPniu = Ziemia(os - kuPniowi * (Chwyt(r) + Przod + .22f * skala)); if (mozg != null) mozg.Komenda = true; if (!naPniach.Contains(this)) naPniach.Add(this);
        dr = Dr.Dobiega; cel = przyPniu; float droga = Pl(transform.position, przyPniu); Zapisz((strach ? "ucieka na pien " : "idzie na pien ") + droga.ToString("F1") + " m, cel " + celWys.ToString("F1") + " m"); if (droga < .3f * skala) { Zacznij(); return true; }
        bool bieg = strach || biegiem || droga > 5f * skala && Random.value < .7f; dobiegaDo = Time.time + 6f + droga / ((bieg ? predkoscBiegu : predkoscChodu) * skala) * 1.6f; Swoj(bieg ? "Biegnie" : "Chodzi", 30f, bieg ? .15f : .25f); if (strach) mnoznik = 1.2f; return true;
    }
    /// na inna wysokosc tego samego pnia; zero = na ziemie
    void Na(float w, float tempo) { celWys = Mathf.Clamp(w, 0f, Mathf.Max(0f, Gora)); tempoDrz = tempo; bool wGore = celWys >= wys; dr = wGore ? Dr.Wchodzi : Dr.Schodzi; if (stan != (wGore ? "Wspina" : "Schodzi")) Swoj(wGore ? "Wspina" : "Schodzi", 999f, .3f); Tempo(tempoDrz); }
    public void Zejdz(float tempo = 1.2f) { if (NaDrzewie) Na(0f, tempo); else if (dr == Dr.Dobiega) Wolna(); }
    void Zacznij()
    {
        var d = pienOs - transform.position; d.y = 0f; float o = d.magnitude; if (o > .02f) kuPniowi = d / o; odsun = Mathf.Max(0f, o - Chwyt(pienR)); ziemiaY = transform.position.y; wys = 0f;
        Zapisz("wskakuje na pien z " + odsun.ToString("F2") + " m"); dr = Dr.Wchodzi; Swoj("Wspina", 999f, .28f); Tempo(tempoDrz); if (zeStrachu) { Glos("Ostrzezenie", glos); krzykNast = Time.time + Random.Range(2.5f, 5f); }
    }
    void Wolna() { dr = Dr.Nie; naPniach.Remove(this); if (mozg != null) mozg.Luz(); if (maPo) { maPo = false; Rozkaz(poS, poCzas, poPlynnie); } else Graj("Stoi", Random.Range(1f, 3f), .25f); }
    void Przytrzymaj(float dt) { var p = pienOs - kuPniowi * (Chwyt(pienR) + odsun); p.y = ziemiaY + wys; transform.position = p; transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(kuPniowi), 540f * dt); }
    /// odleglosc do najblizszego zagrozenia: drapieznika, ktorego sie boi, albo pieszego czlowieka blizej niz "czlowiek" (w jej wlasnych metrach); 1e9, gdy spokoj
    float Grozba(float czlowiek)
    {
        float naj = 1e9f; var ja = transform.position; if (mozg != null) foreach (var o in Wszystkie) { if (!o || o == this || !o.mozg_Zyje || !mozg.g.Boi(o.Gatunek_)) continue; float d = Pl(o.transform.position, ja); if (d < naj) naj = d; }
        if (naj > 30f * skala) naj = 1e9f; if (Natura.GraczPieszo) { float d = Pl(Natura.Gracz, ja); if (d < czlowiek * skala) naj = Mathf.Min(naj, d); } return naj;
    }
    /// co na dole: drapieznik albo czlowiek tuz pod drzewem. Wtedy wchodzi wyzej, krzyczy i nie schodzi.
    void Czuj()
    {
        if (Time.time < czujNast || proba) return; czujNast = Time.time + .4f; float naj = Grozba(3.4f);
        if (naj > 15f * skala) return; grozbaOd = Time.time; float bezp = Mathf.Min(Gora, 3.8f);
        if (Time.time >= krzykNast) { krzykNast = Time.time + Random.Range(3.5f, 7f); Glos("Ostrzezenie", glos); }
        if (celWys < bezp && dr != Dr.Odchodzi) { Zapisz("zagrozenie " + naj.ToString("F0") + " m: wyzej"); } if (celWys < bezp && dr != Dr.Odchodzi) Na(Mathf.Min(Gora, Random.Range(bezp, bezp + 1.6f)), 1.7f);
    }
    void NaDrzewieKlatka(float dt)
    {
        if (mozg != null && !mozg.Komenda) mozg.Komenda = true;      // stado potrafi zwolnic swoje sztuki z rozkazu (Pusc): na pniu mozg dalej czeka
        switch (dr)
        {
            case Dr.Dobiega:
                bool bieg = stan == "Biegnie"; KrokiCyklu(bieg ? FazyBiegu : FazyChodu, bieg ? CyklBiegu : CyklChodu, bieg ? 1f : .8f);
                // przy samym pniu wskakuje na niego z ostatniego kroku (omijanie przeszkod nie dopuszcza blizej)
                if (IdzDoCelu(bieg ? predkoscBiegu : predkoscChodu, bieg ? 200f : 100f, dt) || Pl(transform.position, pienOs) < Chwyt(pienR) + Przod + .5f * skala) Zacznij(); else if (Time.time > dobiegaDo) { Zapisz("nie doszla do pnia, zostalo " + Pl(transform.position, przyPniu).ToString("F1") + " m"); Wolna(); }
                break;
            case Dr.Wchodzi: case Dr.Schodzi:
                wys = Mathf.MoveTowards(wys, celWys, KrokWspin * skala / CyklWspin * tempoDrz * dt); odsun = Mathf.MoveTowards(odsun, 0f, 1.6f * skala * dt); Przytrzymaj(dt); Czuj();
                if (Mathf.Abs(wys - celWys) < .001f)
                {
                    if (celWys <= 0f) { Zapisz("zeszla"); dr = Dr.Odchodzi; Swoj("Stoi", 3f, .3f); }
                    else { Zapisz("wisi " + wys.ToString("F1") + " m"); dr = Dr.Wisi; Swoj("Na_pniu", 999f, .35f); wisiDo = Time.time + (proba ? 4f : Random.Range(5f, 12f)); if (Random.value < .4f) Glos(Random.value < .5f ? "Szczebiot" : "Cwierkanie", glos * .6f); }
                }
                break;
            case Dr.Wisi:
                Przytrzymaj(dt); Czuj(); if (dr != Dr.Wisi || Time.time < wisiDo) break;
                if (Time.time - grozbaOd < 9f) { wisiDo = Time.time + 3f; break; }      // pod drzewem cos groznego: zostaje na gorze
                if (przenosiny-- > 0) { float g = Gora, nowa = Random.Range(Mathf.Min(g, 1.6f), g); if (Mathf.Abs(nowa - wys) < .8f) nowa = wys > g * .5f ? Mathf.Max(1.4f, wys - Random.Range(1f, 2.4f)) : Mathf.Min(g, wys + Random.Range(1f, 2.4f)); Na(nowa, Random.Range(.9f, 1.3f)); if (Random.value < .3f) Glos("Zew", glos * .7f); }
                else Na(0f, Random.Range(1f, 1.35f));
                break;
            case Dr.Odchodzi:      // zeskakuje z pnia na cztery lapy i odsuwa sie od niego
                odsun = Mathf.MoveTowards(odsun, Przod + .2f * skala, (Przod + .2f * skala) / .32f * dt); Przytrzymaj(dt); if (t > .34f) Wolna();
                break;
        }
    }

    // Do wywolania z innych skryptow
    public void Stoj() { Graj("Stoi", 5f, .30f); }
    public void RozgladajSie() { Graj("Rozglada_sie", 6.6f, .25f); }
    public void Jedz(int ileRazy = 1) { Graj("Je", CzasJedzenia * ileRazy, .45f); }
    public void Spij(float sekundy) { Graj("Spi", sekundy, .70f); }
    public void Reaguj() { Graj("Reaguje", 3.2f, .10f); }
    public void Idz(Vector3 dokad) { cel = Ziemia(dokad); Graj("Chodzi", 40f, .25f); }
    public void Biegnij(Vector3 dokad) { cel = Ziemia(dokad); Graj("Biegnie", 20f, .15f); }

    public override void Uciekaj(Vector3 od)
    {
        if (dr != Dr.Nie) { grozbaOd = Time.time; czujNast = 0f; return; }       // na pniu jest bezpieczna: wejdzie wyzej i bedzie krzyczec (Czuj)
        if (mozg != null && Random.value < .75f && NaDrzewo(od, 11f)) return;       // najczesciej ucieka na najblizsze drzewo
        if (stan == "Biegnie" && mozg == null) return; spokoj = 3f; Biegnij(Dokad(od, 9f * skala));
    }

    void KrokiCyklu(float[] fazy, float cykl, float sila)
    {
        float a = Mathf.Repeat(t, cykl) / cykl; if (a < poprz) poprz -= 1f;
        foreach (var f in fazy) if ((f > poprz && f <= a) || (f - 1f > poprz && f - 1f <= a)) Krok(kroki * sila);
        poprz = a;
    }

    protected override void Zachowanie(float dt)
    {
        if (dr != Dr.Nie) { if (!mozg_Zyje) { dr = Dr.Nie; naPniach.Remove(this); } else { NaDrzewieKlatka(dt); if (mozg != null) mozg.Mysl(dt); return; } }
        switch (stan)
        {
            case "Chodzi": KrokiCyklu(FazyChodu, CyklChodu, .8f); if (IdzDoCelu(predkoscChodu, 100f, dt)) Graj("Stoi", Random.Range(2f, 6f), .25f); break;
            case "Biegnie": KrokiCyklu(FazyBiegu, CyklBiegu, 1f); if (IdzDoCelu(predkoscBiegu, 200f, dt)) Graj("Stoi", Random.Range(2f, 5f), .20f); break;
            case "Je":
                float c = Mathf.Repeat(t, CzasJedzenia); if (c < .1f && nr >= Jedzenie.Length) nr = 0;
                if (nr < Jedzenie.Length && c > Jedzenie[nr]) { bool kes = nr < 2 || nr == 5 || nr == 6; Glos(kes ? "Kes" : "Zucie", jedzenie * (kes ? .8f : 1f)); nr++; }
                break;
            case "Reaguje":
                if (nr == 0 && t > .30f) { Glos("Ostrzezenie", glos); nr = 1; } else if (nr == 1 && t > .80f) { Glos("Ostrzezenie", glos * .8f); nr = 2; } else if (nr == 2 && t > 1.7f) { Glos("Szczebiot", glos * .6f); nr = 3; }
                break;
            case "Rozglada_sie":
                if (nr == 0 && t > 1.3f) { Glos("Cwierkanie", glos * .7f); nr = 1; } else if (nr == 1 && t > 3.4f) { if (Random.value < .5f) Glos("Zew", glos * .8f); nr = 2; }
                break;
        }
        if (mozg != null && samodzielne) { mozg.Mysl(dt); return; }
        if (!samodzielne) { if (t >= koniec && stan != "Stoi") Graj("Stoi", 1e9f); return; }
        var g = Gracz();
        if (g && spokoj <= 0f)
        {
            var k = g.position - transform.position; k.y = 0; float o = k.magnitude;
            if (o < ucieka && stan != "Biegnie") { var p = Losowe(promien); for (int i = 0; i < 10 && ((p - g.position).magnitude < 5f || Vector3.Dot(p - transform.position, k) > 0f); i++) p = Losowe(promien); spokoj = 3f; if (stado) { Uciekaj(g.position); stado.Sploszone(this, g.position); } else Biegnij(p); return; }
            if (o < zauwaza && stan != "Reaguje" && stan != "Biegnie") { spokoj = 7f; Reaguj(); return; }
        }
        if (g && stan == "Reaguje") Skret(g.position, 50f);
        if (t < koniec || stan == "Chodzi" || stan == "Biegnie") return;
        float x = Random.value;
        if (x < .34f) Idz(Losowe(Mathf.Min(promien, 5f))); else if (x < .44f) Biegnij(Losowe(promien)); else if (x < .62f) Jedz(Random.Range(1, 4)); else if (x < .82f) RozgladajSie(); else if (x < .88f) Spij(Random.Range(15f, 40f)); else Stoj();
    }
}

// POSTAWA (wlasciciel, 26.12.2026, 23:48: "tygrysy zle sie ruszaja"). Animacje z GLB sa zrobione na plaskiej ziemi i prosto przed siebie. Tu cialo dopasowuje sie do miejsca:
// lapy stoja na prawdziwym gruncie, tulow pochyla sie razem ze zboczem, kregoslup i ogon wyginaja sie w skrecie, glowa patrzy tam, gdzie zwierze ma uwage, przy skradaniu cialo schodzi nisko, a pysk otwiera sie przy glosie.
// Sama animacja zostaje, jaka byla. Dziala tylko na zwierzetach, ktore maja kosci o tych nazwach (tygrys; pozostale po kolei).
using UnityEngine;

[DefaultExecutionOrder(120)]
public sealed class Postawa : MonoBehaviour
{
    // czego chce zachowanie (0..1), wartosci dochodza plynnie
    [System.NonSerialized] public float Przysiad, SzyjaDol, Uklon, OgonGora, Deba; [System.NonSerialized] public Vector3 PatrzNa; [System.NonSerialized] public float Patrz;
    // NA MASCE (wlasciciel, 29.12.2026, 00:18: "na nogach tych przednich lekko w dol, groznie, ryczec, morde otworzyc"): Czai = przod nisko na ugietych przednich lapach, zad zostaje; Pysk01 = pysk uchylony takze miedzy rykami;
    // Plaszczyzna = lapy stoja na tej plaszczyznie (maska auta), a nie na ziemi pod autem
    [System.NonSerialized] public float Czai, Pysk01, TylDoPrzodu; [System.NonSerialized] public bool Plaszczyzna; [System.NonSerialized] public Vector3 PlP, PlN = Vector3.up; float czai;
    // DROBNE RUCHY (29.12.2026, charaktery zwierzat: "Najpierw porusza sie jedno ucho", "nieruchomieje z lapa nad ziemia", "czysci przednie lapy i przeciera nimi pysk", "dlugo oddycha"):
    // Lapa = przednia lapa w gorze (LapaNr 0 lewa, 1 prawa), Myje = ta lapa przy pysku (1 lize, 2 przeciera pysk), Uszy = -1 polozone, 1 do przodu, UchoK = jedno ucho szuka dzwieku (stopnie). Zmeczenie po biegu liczy sie samo.
    [System.NonSerialized] public float Lapa, Myje, Uszy, UchoK; [System.NonSerialized] public int LapaNr; Transform uL, uP; float lapa, myje, uszy, uchoK, wysilek, oddech, uchoPo, uchoDr, uchoDrC; int uchoKto;
    /// <summary>jak bardzo zdyszany po biegu, 0..1</summary>
    public float Zmeczenie { get { return wysilek; } }
    float PlY(Vector3 p) { return Mathf.Abs(PlN.y) < .2f ? PlP.y : PlP.y - (PlN.x * (p.x - PlP.x) + PlN.z * (p.z - PlP.z)) / PlN.y; }
    float przys, dol, ukl, ogg, patrz, katY, katX, pochyl, skret, poprzYaw, paszcza, paszczaDo, paszczaIle, stoiNa, faza, lot, lotK, lotU, lad, deba; bool gotowe, byl;
    Transform sz, ledz, klat, sz1, sz2, gl, zuch; readonly Transform[] og = new Transform[8]; Zwierze z;
    struct Noga { public Transform a, b, c, d, pa, pb, pc; public float off; public Quaternion ra, rb, rc, qa, qb, qc; public Vector3 lapa, zam, krokOd, poprz, vl; public bool trzyma, byl; public float krok, minH, mies; }
    // LAPY TRZYMAJA ZIEMIE (wlasciciel, 29.12.2026, 00:40: "nie chodza naturalnie, oni sie slizgaja"). Lapa, ktora stoi, zostaje w tym samym miejscu na ziemi, chocby cialo sie obracalo, przesuwalo albo ktos je odepchnal;
    // gdy cialo odejdzie od niej za daleko, lapa robi krok (unosi sie i staje na nowym miejscu), najwyzej dwie naraz i nigdy obie przednie albo obie tylne razem. W chodzie trzyma te lapy, ktore w animacji sa na ziemi.
    /// <summary>strojenie na zywo (pilot: zwyspa lapy nr wartosc): 0 stojac, 1 w chodzie, 2 prog kroku stojac, 3 prog kroku w chodzie, 4 czas kroku stojac, 5 czas kroku w chodzie, 6 wysokosc kroku, 7 jak nisko lapa w animacji = stoi, 8 wyprzedzenie kroku</summary>
    /// <summary>na dwoch lapach, strojenie na zywo (pilot: zwyspa deba nr wartosc): 0 kat tulowia, 1 wysokosc bioder (1 = jak przy staniu), 2 biodra przed stopami, 3 odstep miedzy dwoma tygrysami, 4 przednie lapy do przodu, 5 lokiec, 6 kark, 7 stopa na ziemi</summary>
    public static readonly float[] D = { 62f, .97f, -.02f, 1.0f, -42f, -18f, 20f, 1f };
    public static readonly float[] L = { 1f, 1f, .13f, .30f, .21f, .12f, .075f, .045f, .6f };
    Noga[] nogi;

    // POZA PRZED POPRAWKAMI: zwierze poza ekranem nie ma liczonej animacji, a poprawki dokladaly sie wtedy co klatke jedna na druga. Cialo skrecalo sie w precel, bryla widocznosci odjezdzala razem z nim,
    // wiec zwierze znikalo, wracalo i lezalo powyginane (wlasciciel, 28.12.2026, 19:52 i 19:55: zyrafy przy baobabie, szare zwierze na drodze). Kosc, ktorej animacja nie ruszyla od ostatniej klatki, najpierw wraca do pozy sprzed poprawek.
    Transform[] ko; Quaternion[] przedR, poR; Vector3[] przedP, poP; bool jestPo;
    void Kosci()
    {
        var l = new System.Collections.Generic.List<Transform> { sz, ledz, klat, sz1, sz2, gl, zuch, uL, uP }; l.AddRange(og); foreach (var n in nogi) l.AddRange(new[] { n.a, n.b, n.c, n.d, n.pa, n.pb, n.pc }); l.RemoveAll(q => !q); ko = l.ToArray(); przedR = new Quaternion[ko.Length]; poR = new Quaternion[ko.Length]; przedP = new Vector3[ko.Length]; poP = new Vector3[ko.Length];
    }
    static bool Ta(Quaternion a, Quaternion b) { return a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w; } static bool Ta(Vector3 a, Vector3 b) { return a.x == b.x && a.y == b.y && a.z == b.z; }
    void Cofnij() { if (jestPo) for (int i = 0; i < ko.Length; i++) { if (Ta(ko[i].localRotation, poR[i])) ko[i].localRotation = przedR[i]; if (Ta(ko[i].localPosition, poP[i])) ko[i].localPosition = przedP[i]; } jestPo = false; }
    void Zapamietaj() { for (int i = 0; i < ko.Length; i++) { przedR[i] = ko[i].localRotation; przedP[i] = ko[i].localPosition; } }
    void Zostaw() { for (int i = 0; i < ko.Length; i++) { poR[i] = ko[i].localRotation; poP[i] = ko[i].localPosition; } jestPo = true; }

    static Transform Zn(Transform t, string n) { if (t.name == n) return t; foreach (Transform c in t) { var w = Zn(c, n); if (w) return w; } return null; }
    // inne gatunki maja ten sam uklad kosci co tygrys; wlaczane po kolei, gdy sprawdzone w grze (pilot: zwyspa postawa:Hiena,Zebra)
    static string lista; public static bool Wlaczona(string gatunek) { if (lista == null) lista = "," + PlayerPrefs.GetString("BraxPostawa", "Hiena,Zebra,Slon,Zyrafa") + ","; return lista.Contains("," + gatunek + ","); } public static void Ustaw(string gatunki) { PlayerPrefs.SetString("BraxPostawa", gatunki); PlayerPrefs.Save(); lista = null; }
    public static Postawa Dla(Zwierze z)
    {
        var r = z.transform; if (!Zn(r, "Szkielet") || !Zn(r, "Klatka") || !Zn(r, "Srodrecze_L") || !Zn(r, "Srodstopie_L")) return null; var p = z.gameObject.AddComponent<Postawa>(); p.z = z; p.sz = Zn(r, "Szkielet"); p.ledz = Zn(r, "Ledzwie"); p.klat = Zn(r, "Klatka"); p.sz1 = Zn(r, "Szyja1"); p.sz2 = Zn(r, "Szyja2"); p.gl = Zn(r, "Glowa"); p.zuch = Zn(r, "Zuchwa"); p.uL = Zn(r, "Ucho_L"); p.uP = Zn(r, "Ucho_P"); for (int i = 0; i < 8; i++) p.og[i] = Zn(r, "Ogon0" + (i + 1));
        p.nogi = new Noga[4]; for (int i = 0; i < 4; i++) { string s = i % 2 == 0 ? "_L" : "_P"; string[] k = i < 2 ? new[] { "Ramie", "Przedramie", "Srodrecze", "Palce_P" } : new[] { "Udo", "Podudzie", "Srodstopie", "Palce_T" }; p.nogi[i] = new Noga { a = Zn(r, k[0] + s), b = Zn(r, k[1] + s), c = Zn(r, k[2] + s), d = Zn(r, k[3] + s), pa = Zn(r, k[0] + "_pom" + s), pb = Zn(r, k[1] + "_pom" + s), pc = Zn(r, k[2] + "_pom" + s) }; if (!p.nogi[i].a || !p.nogi[i].b || !p.nogi[i].c || !p.nogi[i].d) { Destroy(p); return null; } }
        p.gotowe = p.ledz && p.klat && p.sz1 && p.sz2 && p.gl; p.poprzYaw = r.eulerAngles.y; p.faza = Random.value * 10f; if (p.gotowe) p.Kosci(); return p.gotowe ? p : null;
    }
    /// <summary>pysk otwarty przez czas nagrania: ryk szeroko, warczenie lekko</summary>
    public void Glos(string n, float dlugo) { float ile = n == "Ryk" ? 1f : n == "Syk" ? .55f : n == "Warczenie" ? .38f : n == "Kes" ? .5f : n == "Zucie" ? .22f : 0f; if (ile <= 0f) return; paszczaIle = ile; paszczaDo = Time.time + Mathf.Min(dlugo * .8f, 2.2f); }
    public void Zeruj() { Przysiad = SzyjaDol = Uklon = OgonGora = Patrz = Czai = Pysk01 = TylDoPrzodu = Lapa = Myje = Uszy = UchoK = 0f; Plaszczyzna = false; }
    static float Do(float a, float b, float ile, float dt) { return Mathf.Lerp(a, b, 1f - Mathf.Exp(-dt * ile)); }
    /// <summary>czubek pyska: tam, gdzie sa zeby</summary>
    public Vector3 Pysk { get { return zuch ? zuch.position + transform.forward * (.14f * (z ? z.Skala : 1f)) : gl ? gl.position + transform.forward * (.2f * (z ? z.Skala : 1f)) : transform.position + transform.forward + Vector3.up; } }
    static void Obroc(Transform t, Quaternion q) { if (t) t.rotation = q * t.rotation; }

    void LateUpdate()
    {
        if (!gotowe || !z || !z.mozg_Zyje) return; Cofnij(); float dt = Mathf.Min(Time.deltaTime, .1f); if (dt <= 0f || !Natura.Blisko(transform.position, 85f)) { poprzYaw = transform.eulerAngles.y; return; }
        Zapamietaj(); float s = transform.lossyScale.y, yaw = transform.eulerAngles.y, wy = Mathf.DeltaAngle(poprzYaw, yaw) / dt; poprzYaw = yaw; string st = z.Stan; bool lezy = st == "Spi" || st == "Je", bieg = st == "Biegnie"; skret = Do(skret, Mathf.Clamp(wy / (bieg ? 90f : 55f), -1f, 1f), bieg ? 7f : 4f, dt);
        przys = Do(przys, lezy ? 0f : z.Skacze_ && !z.WPowietrzu ? 1f : Przysiad, z.Skacze_ ? 11f : 3.2f, dt); dol = Do(dol, lezy ? 0f : SzyjaDol, 3f, dt); ukl = Do(ukl, lezy ? 0f : Uklon, 3.4f, dt); ogg = Do(ogg, OgonGora, 2.6f, dt); paszcza = Do(paszcza, Time.time < paszczaDo ? Mathf.Max(Pysk01, paszczaIle) * (.86f + .14f * Mathf.Sin(Time.time * 21f)) : Pysk01 * (.9f + .1f * Mathf.Sin(Time.time * 7f + faza)), Time.time < paszczaDo ? 14f : 7f, dt); czai = Do(czai, lezy ? 0f : Czai, 5.5f, dt); stoiNa = Mathf.MoveTowards(stoiNa, lezy || z.WPowietrzu && !Plaszczyzna ? 0f : 1f, dt * (z.WPowietrzu ? 16f : lad > .05f ? 9f : 3f));
        lapa = Do(lapa, st == "Stoi" || lezy ? Lapa : 0f, 6f, dt); myje = Mathf.MoveTowards(myje, Myje, dt * 3f); uchoK = Do(uchoK, UchoK, 9f, dt);
        // zadyszka: po dlugim biegu boki chodza szybko i pysk jest uchylony, przechodzi po kilkunastu sekundach
        wysilek = Mathf.Clamp01(wysilek + (bieg ? dt * .16f : -dt * .055f)); oddech += dt * Mathf.Lerp(.45f, 2.3f, wysilek); if (oddech > 1f) oddech -= 1f; float zad = bieg ? 0f : Mathf.SmoothStep(0f, 1f, wysilek * 1.6f); if (zad > .05f && Time.time > paszczaDo) paszcza = Mathf.Max(paszcza, zad * (.30f + .07f * Mathf.Sin(oddech * Mathf.PI * 2f)));
        // skok: wybicie z zadu, wyciagniety lot, przednie lapy pierwsze do ziemi i ugiecie po ladowaniu
        bool leci = z.LotU >= 0f && z.WPowietrzu; if (byl && !leci) lad = 1f; byl = leci; if (leci) lotU = z.LotU; lot = Mathf.MoveTowards(lot, leci ? 1f : 0f, dt * (leci ? 13f : 6.5f)); lotK = Do(lotK, leci ? z.LotKat : 0f, 15f, dt); lad = Mathf.MoveTowards(lad, 0f, dt * 2.9f); float ugiecie = lad * lad * (3f - 2f * lad) * (1f - lot);
        var p0 = transform.position; var f = transform.forward; var pr = transform.right; var up = Vector3.up; for (int i = 0; i < 4; i++) { var n = nogi[i]; n.lapa = n.d.position; n.ra = n.a.rotation; n.rb = n.b.rotation; n.rc = n.c.rotation; if (n.pa) n.qa = n.pa.rotation; if (n.pb) n.qb = n.pb.rotation; if (n.pc) n.qc = n.pc.rotation; nogi[i] = n; }
        // tulow ze zboczem: nachylenie miedzy gruntem pod piersia i pod zadem
        float dp = z.Przod * .55f, dt_ = z.Tyl * .6f, gp = z.GruntY(p0 + f * dp), gt = z.GruntY(p0 - f * dt_), nach = z.WPowietrzu ? 0f : Mathf.Clamp(Mathf.Atan2(gt - gp, dp + dt_) * Mathf.Rad2Deg, -28f, 28f); pochyl = Do(pochyl, nach, 6f, dt);
        var q = Quaternion.AngleAxis(pochyl + ukl * 13f, pr) * Quaternion.AngleAxis(-skret * (bieg ? 9f : 2.5f), f); sz.position = p0 + q * (sz.position - p0) - up * ((przys * (.24f - .13f * z.WagaKlipu("Skrada")) + ukl * .10f + ugiecie * .17f) * s); sz.rotation = q * sz.rotation;
        if (Mathf.Abs(lotK) > .1f || ugiecie > .01f) { var ql = Quaternion.AngleAxis(lotK + ugiecie * 7f, pr); var os = p0 + up * (.62f * s) + f * (lotK < 0f ? -.35f : .30f) * s; sz.position = os + ql * (sz.position - os); sz.rotation = ql * sz.rotation; }
        // przod nisko: tulow obraca sie wokol zadu, barki schodza miedzy lopatki, przednie lapy uginaja sie w lokciach (lapy trzyma w miejscu krok nizej), kark trzyma glowe prosto na cel
        if (czai > .01f) { var osc = p0 - f * (z.Tyl * .55f) + up * (.34f * s); var qc = Quaternion.AngleAxis(17f * czai, pr); sz.position = osc + qc * (sz.position - osc) ; sz.rotation = qc * sz.rotation; Obroc(sz1, Quaternion.AngleAxis(-8f * czai, pr)); Obroc(sz2, Quaternion.AngleAxis(-7f * czai, pr)); Obroc(gl, Quaternion.AngleAxis(-4f * czai, pr)); }
        if (lot > .01f)
        {
            float wyb = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.05f, .45f, lotU)), zes = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, .95f, lotU)), prz = Mathf.Lerp(-20f, -30f, zes) + wyb * 26f, tyl = Mathf.Lerp(20f, -34f, zes) + wyb * 12f;
            for (int i = 0; i < 4; i++) { var n = nogi[i]; bool przednia = i < 2; float roz = i % 2 == 0 ? 4f : -4f; Obroc(n.a, Quaternion.AngleAxis(((przednia ? prz : tyl) + roz) * lot, pr)); Obroc(n.b, Quaternion.AngleAxis((przednia ? wyb * 20f - zes * 8f : -zes * 10f + wyb * 6f) * lot, pr)); Obroc(n.c, Quaternion.AngleAxis((przednia ? wyb * 24f : wyb * 16f) * lot, pr)); if (stoiNa <= .01f) { Pom(n.pa, n.a, n.ra, n.qa); Pom(n.pb, n.b, n.rb, n.qb); Pom(n.pc, n.c, n.rc, n.qc); } }
            Obroc(ledz, Quaternion.AngleAxis((zes * 13f - wyb * 7f) * lot, pr)); for (int i = 0; i < 4; i++) if (og[i]) Obroc(og[i], Quaternion.AngleAxis((wyb * 7f - zes * 9f) * lot, pr));
            // glowa patrzy tam, gdzie wyladuje
            Obroc(sz1, Quaternion.AngleAxis(-lotK * .35f, pr)); Obroc(gl, Quaternion.AngleAxis(-lotK * .40f, pr));
        }
        // staje na dwoch lapach: tulow obraca sie wokol zadnich stop, przednie lapy siegaja do przodu, glowa patrzy na ofiare
        deba = Mathf.MoveTowards(deba, Deba, dt * 4.5f); if (deba > .01f)
        {
            // BIODRA ZOSTAJA NA WYSOKOSCI NOG I STAJA NAD TYLNYMI STOPAMI, a tulow podnosi sie wokol nich (wlasciciel, 29.12.2026, 00:56, film: siedzialy na zadzie, tylne lapy sterczaly w powietrzu)
            float db = deba * deba * (3f - 2f * deba); var os = (nogi[2].a.position + nogi[3].a.position) * .5f; var stopy = (nogi[2].lapa + nogi[3].lapa) * .5f; var qd = Quaternion.AngleAxis(-D[0] * db, pr); var celB = stopy + f * (D[2] * s); celB.y = p0.y + (os.y - p0.y) * D[1];
            sz.position = os + qd * (sz.position - os) + (celB - os) * db; sz.rotation = qd * sz.rotation; Obroc(ledz, Quaternion.AngleAxis(7f * db, pr)); Obroc(klat, Quaternion.AngleAxis(9f * db, pr)); Obroc(sz1, Quaternion.AngleAxis(D[6] * db, pr)); Obroc(sz2, Quaternion.AngleAxis(D[6] * .8f * db, pr));
            for (int i = 0; i < 2; i++) { var n = nogi[i]; float mach = Mathf.Sin(Time.time * 9f + i * 2.4f) * 7f; Obroc(n.a, Quaternion.AngleAxis((D[4] + mach) * db, pr)); Obroc(n.b, Quaternion.AngleAxis(D[5] * db, pr)); Obroc(n.c, Quaternion.AngleAxis(26f * db, pr)); Pom(n.pa, n.a, n.ra, n.qa); Pom(n.pb, n.b, n.rb, n.qb); Pom(n.pc, n.c, n.rc, n.qc); }
            for (int i = 0; i < 5; i++) if (og[i]) Obroc(og[i], Quaternion.AngleAxis(10f * db, pr));      // ogon nie chowa sie miedzy lapy, tylko idzie do tylu dla rownowagi
        }
        // wygiecie w skrecie: przod idzie w strone skretu, ogon zostaje z tylu
        float w = skret * (lezy ? 0f : 1f); Obroc(ledz, Quaternion.AngleAxis(w * 6f, up)); Obroc(klat, Quaternion.AngleAxis(w * 7f, up)); Obroc(sz1, Quaternion.AngleAxis(w * 6f, up)); Obroc(sz2, Quaternion.AngleAxis(w * 5f, up));
        float drg = przys > .3f || czai > .3f ? Mathf.Sin(Time.time * 5.2f + faza) * Mathf.Max(przys, czai) : 0f; for (int i = 0; i < 8; i++) if (og[i]) Obroc(og[i], Quaternion.AngleAxis(-w * 5f + (i > 4 ? drg * 9f : drg * 1.5f), up) * Quaternion.AngleAxis(ogg * (i < 3 ? 17f : i > 5 ? -9f : 4f), pr));
        if (zad > .02f) { float od = Mathf.Sin(oddech * Mathf.PI * 2f) * zad; sz.position += up * (.006f * od * s); Obroc(klat, Quaternion.AngleAxis(-1.5f * od, pr)); Obroc(sz1, Quaternion.AngleAxis(zad * 7f + 1.2f * od, pr)); }
        // lapy zostaja tam, gdzie postawila je animacja, tylko na wysokosci prawdziwego gruntu
        bool chod = st == "Chodzi" && !z.StoiKlip, zamki = !lezy && !bieg && !z.WPowietrzu && !z.NaAucie && !Plaszczyzna && !z.Skacze_ && lot < .01f && L[chod ? 1 : 0] > .5f; int kroczy = 0; for (int i = 0; i < 4; i++) if (nogi[i].trzyma && nogi[i].krok < 1f) kroczy++;
        if (stoiNa > .01f) for (int i = deba > .05f ? 2 : 0; i < 4; i++)
        {
            var n = nogi[i]; float hL = n.lapa.y - p0.y; if (!n.byl) { n.byl = true; n.minH = hL; n.poprz = n.lapa; } n.minH = Mathf.Min(n.minH + dt * .01f * s, hL); var vl = (n.lapa - n.poprz) / dt; vl.y = 0f; n.poprz = n.lapa; n.vl = Vector3.Lerp(n.vl, Vector3.ClampMagnitude(vl, 4f * s), 1f - Mathf.Exp(-dt * 10f));
            bool naZiemi = zamki && (!chod || hL - n.minH < L[7] * s); if (naZiemi && !n.trzyma) { n.trzyma = true; n.zam = n.lapa; n.krok = 1f; } else if (!naZiemi) n.trzyma = false; n.mies = Mathf.MoveTowards(n.mies, n.trzyma ? 1f : 0f, dt * (n.trzyma ? 14f : 8f)); float unies = 0f;
            if (n.trzyma)
            {
                var odl = n.lapa - n.zam; odl.y = 0f; float o = odl.magnitude, prog = L[chod ? 3 : 2] * s, czasK = L[chod ? 5 : 4];
                if (o > 3f * prog + .25f * s) { n.zam = n.lapa; n.krok = 1f; }      // wrocil spoza ekranu albo przeskoczyl: bez kroku przez pol polany
                else if (n.krok >= 1f && o > prog) { bool para = nogi[i ^ 1].trzyma && nogi[i ^ 1].krok < 1f; if (!para && kroczy < 2 || o > prog * 2.1f) { n.krok = 0f; n.krokOd = n.zam; kroczy++; } }
                if (n.krok < 1f) { n.krok = Mathf.Min(1f, n.krok + dt / czasK); float u = n.krok * n.krok * (3f - 2f * n.krok); var celK = n.lapa + Vector3.ClampMagnitude(n.vl * czasK * L[8], prog * .9f); n.zam = Vector3.Lerp(n.krokOd, celK, u); unies = Mathf.Sin(n.krok * Mathf.PI) * L[6] * s; }
            }
            if (Plaszczyzna && i > 1) n.lapa += f * (TylDoPrzodu * czai * s);
            var stopa = n.mies > .001f ? Vector3.Lerp(n.lapa, new Vector3(n.zam.x, n.lapa.y, n.zam.z), n.mies) : n.lapa;
            float g = Mathf.Clamp((Plaszczyzna ? PlY(stopa) : z.GruntY(stopa)) - p0.y, -.34f * s, .34f * s); n.off = Do(n.off, g, 16f, dt); var cel = stopa + up * (n.off + unies); if (lapa > .01f && i == LapaNr && !lezy) { cel += (up * .17f + f * .05f) * (s * lapa); n.c.rotation = Quaternion.AngleAxis(48f * lapa, pr) * n.c.rotation; } if (Plaszczyzna) n.c.rotation = Quaternion.Slerp(n.c.rotation, n.rc, czai); if (deba > .01f && i > 1) n.c.rotation = Quaternion.Slerp(n.c.rotation, n.rc, Mathf.Clamp01(deba * 1.4f) * D[7]); var c = Vector3.Lerp(n.c.position, n.c.position + (cel - n.d.position), stoiNa); Zegnij(n.a, n.b, n.c, c);
            Pom(n.pa, n.a, n.ra, n.qa); Pom(n.pb, n.b, n.rb, n.qb); Pom(n.pc, n.c, n.rc, n.qc); nogi[i] = n;
        }
        // glowa: najpierw w dol (wachanie, picie), potem uwaga; zawsze w granicach karku
        if (dol > .01f) { Obroc(sz1, Quaternion.AngleAxis(dol * 38f, pr)); Obroc(sz2, Quaternion.AngleAxis(dol * 26f, pr)); Obroc(gl, Quaternion.AngleAxis(dol * (6f + 5f * Mathf.Sin(Time.time * 3.1f + faza)), pr)); }
        float chceY = 0f, chceX = 0f; if (Patrz > .01f) { var k = PatrzNa - gl.position; var l = Quaternion.Inverse(Quaternion.LookRotation(f)) * k; chceY = Mathf.Clamp(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, -78f, 78f); chceX = Mathf.Clamp(-Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg, -42f, 34f); if (l.z < 0f && Mathf.Abs(l.x) < .4f * s) chceY = katY; }
        patrz = Do(patrz, Patrz, 3.5f, dt); katY = Mathf.MoveTowards(Do(katY, chceY, 5f, dt), chceY, dt * 6f); katX = Do(katX, chceX, 5f, dt); if (patrz > .01f) { float a = katY * patrz, b = katX * patrz; Obroc(sz1, Quaternion.AngleAxis(a * .27f, up) * Quaternion.AngleAxis(b * .25f, pr)); Obroc(sz2, Quaternion.AngleAxis(a * .33f, up) * Quaternion.AngleAxis(b * .30f, pr)); Obroc(gl, Quaternion.AngleAxis(a * .40f, up) * Quaternion.AngleAxis(b * .45f, pr)); }
        if (paszcza > .005f) { Obroc(gl, Quaternion.AngleAxis(-paszcza * 9f, gl.right * Mathf.Sign(Vector3.Dot(gl.right, pr)))); if (zuch) { var os = gl.right * Mathf.Sign(Vector3.Dot(gl.right, pr)); Obroc(zuch, Quaternion.AngleAxis(paszcza * (27f + 8f * czai), os)); } }
        if (!Plaszczyzna && !z.WPowietrzu && !z.NaAucie && deba < .05f) OgonNadZiemia(s, up); Uszka(dt, pr, f, up); if (lapa * myje > .01f && lezy) Mycie_(pr, f, up, s);
        Zostaw();
    }
    // ogon nie wchodzi w ziemie (29.12.2026, 15:53, obejrzane w grze: przy skradaniu cialo schodzi nisko i koniec ogona ginal w piasku): kosc, ktorej koniec wypada pod gruntem, podnosi sie tyle, ile trzeba
    void OgonNadZiemia(float s, Vector3 up)
    {
        if (!og[7] || !og[2]) return; float g0 = z.GruntY(og[2].position), g1 = z.GruntY(og[7].position);
        for (int i = 2; i < 8; i++)
        {
            var a = og[i].position; var k = i < 7 ? og[i + 1].position - a : (a - og[i - 1].position) * 1.05f; float dl = k.magnitude; if (dl < 1e-4f) continue; float gr = Mathf.Lerp(g0, g1, (i - 2) / 5f) + Mathf.Lerp(.05f, .03f, (i - 2) / 5f) * s; if (a.y + k.y >= gr) continue;
            var pl = new Vector3(k.x, 0f, k.z); if (pl.sqrMagnitude < 1e-6f) pl = -transform.forward * .01f; pl.Normalize(); float dy = Mathf.Clamp(gr - a.y, -dl * .96f, dl * .96f); var nowy = pl * Mathf.Sqrt(Mathf.Max(0f, dl * dl - dy * dy)) + up * dy; Obroc(og[i], Quaternion.FromToRotation(k, nowy));
        }
    }
    // uszy: przy warczeniu i ryku klada sie do tylu, przy skradaniu stoja do przodu, a w spokoju co jakis czas jedno samo sie obraca za dzwiekiem
    void Uszka(float dt, Vector3 pr, Vector3 f, Vector3 up)
    {
        if (!uL || !uP) return; float chce = Uszy; if (Time.time < paszczaDo && paszczaIle > .3f) chce = -1f; else if (chce == 0f && przys > .5f) chce = .7f; else if (chce == 0f && czai > .3f) chce = -.8f; uszy = Do(uszy, chce, 9f, dt);
        if (Time.time > uchoPo) { if (uchoDrC != 0f) { uchoDrC = 0f; uchoPo = Time.time + Random.Range(1.5f, 7f); } else { uchoKto = Random.Range(0, 2); uchoDrC = Random.Range(18f, 42f); uchoPo = Time.time + Random.Range(.25f, 1.1f); } } uchoDr = Do(uchoDr, uszy < -.3f ? 0f : uchoDrC, 14f, dt);
        var gora = gl.up; for (int i = 0; i < 2; i++) { var u = i == 0 ? uL : uP; float zn = i == 0 ? -1f : 1f, a = (uchoKto == i ? uchoDr : 0f) + (i == 1 ? uchoK : 0f); Obroc(u, Quaternion.AngleAxis(uszy < 0f ? uszy * 46f : uszy * 9f, pr) * Quaternion.AngleAxis(uszy < 0f ? zn * uszy * 24f : 0f, f) * Quaternion.AngleAxis(zn * a, up)); }
    }
    // lezy i myje sie: lapa idzie do pyska, jezyk przejezdza od nadgarstka do palcow; potem mokra lapa przeciera policzek od ucha do nosa
    void Mycie_(Vector3 pr, Vector3 f, Vector3 up, float s)
    {
        float w = lapa * Mathf.Clamp01(myje), prz = Mathf.Clamp01(myje - 1f), r = Mathf.Repeat(Time.time * (prz > .5f ? 1.15f : 1.7f) + faza, 1f), fala = .5f - .5f * Mathf.Cos(r * Mathf.PI * 2f), zn = LapaNr == 0 ? -1f : 1f; var n = nogi[LapaNr]; Quaternion a0 = n.a.rotation, b0 = n.b.rotation, c0 = n.c.rotation, qa = n.pa ? n.pa.rotation : a0, qb = n.pb ? n.pb.rotation : b0, qc = n.pc ? n.pc.rotation : c0;
        Obroc(sz2, Quaternion.AngleAxis(w * Mathf.Lerp(16f, 20f, prz), pr) * Quaternion.AngleAxis(zn * 8f * w, up)); Obroc(gl, Quaternion.AngleAxis(w * Mathf.Lerp(14f + 13f * fala, 10f - 6f * fala, prz), pr) * Quaternion.AngleAxis(zn * w * Mathf.Lerp(6f, 16f - 10f * fala, prz), f));
        var pysk = Pysk; var lize = pysk + (f * (.035f - .07f * fala) - up * (.150f - .012f * fala)) * s; var trze = Vector3.Lerp(gl.position + (pr * (zn * .16f) + up * .06f + f * .12f) * s, pysk + (pr * (zn * .085f) + f * .03f) * s, fala); var cel = Vector3.Lerp(lize, trze, prz);
        /* nadgarstek zwisa do przodu, a przy przecieraniu lapa kladzie sie wewnetrzna strona na policzku (sprawdzone poza gra na szkielecie, bez rozciagania skory) */ n.c.rotation = Quaternion.AngleAxis(Mathf.Lerp(24f, 48f, prz) * w, pr) * Quaternion.AngleAxis(-zn * Mathf.Lerp(8f, 46f, prz) * w, f) * n.c.rotation; var c = Vector3.Lerp(n.c.position, n.c.position + (cel - n.d.position), w); Zegnij(n.a, n.b, n.c, c); Pom(n.pa, n.a, a0, qa); Pom(n.pb, n.b, b0, qb); Pom(n.pc, n.c, c0, qc); if (zuch && prz < .5f) Obroc(zuch, Quaternion.AngleAxis(w * 9f * (1f - fala), pr));
    }
    // kosc pomocnicza w stawie idzie w polowie drogi miedzy rodzicem a koscia, tak jak w animacjach z GLB
    static void Pom(Transform p, Transform k, Quaternion k0, Quaternion p0) { if (!p) return; p.position = k.position; p.rotation = Quaternion.Slerp(p.rotation, k.rotation * Quaternion.Inverse(k0) * p0, .5f); }
    // dwie kosci tak, zeby trzecia stanela w celu; kolano zgina sie w te sama strone co w animacji
    static void Zegnij(Transform a, Transform b, Transform c, Vector3 cel)
    {
        Vector3 A = a.position, B = b.position, C = c.position, k = cel - A; float l1 = (B - A).magnitude, l2 = (C - B).magnitude, L = Mathf.Clamp(k.magnitude, Mathf.Abs(l1 - l2) * 1.03f + 1e-4f, (l1 + l2) * .997f); if (k.sqrMagnitude < 1e-8f || (cel - C).sqrMagnitude < 1e-8f) return; k.Normalize();
        var n = Quaternion.FromToRotation(C - A, k) * (B - A - Vector3.Project(B - A, C - A)); n -= Vector3.Project(n, k); if (n.sqrMagnitude < 1e-9f) return; n.Normalize(); float x = (l1 * l1 + L * L - l2 * l2) / (2f * L), y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); var B2 = A + k * x + n * y; var rc = c.rotation;
        a.rotation = Quaternion.FromToRotation(B - A, B2 - A) * a.rotation; b.rotation = Quaternion.FromToRotation(c.position - b.position, A + k * L - b.position) * b.rotation; c.rotation = rc;
    }
}

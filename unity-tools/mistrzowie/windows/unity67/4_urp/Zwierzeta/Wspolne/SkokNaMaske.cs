// TYGRYS NA MASCE (wlasciciel, 26.12.2026, 23:59: "skacze ci na maske tygrys, ryczy ci do okna i ucieka"; 27.12, 00:00: "na maske albo na dach, podbiegaja tygrysy, ty jedziesz dalej").
// Gdy jeep STOI (wlasciciel, 28.12.2026, 23:48: "tygrys czai sie przy drodze, jak sie zatrzymam, to wskakuje na maske i ryczy"): najpierw podkrada sie nisko przy ziemi przez krzaki, zastyga, a potem jednym skokiem jest na masce.
// Wypada z krzakow przy drodze, dobiega, skacze na maske jadacego jeepa, stoi przyczajony przodem do szyby i ryczy, potem zeskakuje bokiem i znika w lesie. Drugi biegnie obok auta. Zdarza sie rzadko.
using UnityEngine;

public sealed class SkokNaMaske : MonoBehaviour
{
#if BRAX_WINDOWS
    static float ostatni = -200f; public static float Przerwa = 270f; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zeruj() { ostatni = -200f; stoiOd = 0f; postoj = -200f; }
    static float stoiOd, postoj = -200f; bool naPostoju; Vector3 czatownia; /// <summary>jeep stoi juz chwile z kierowca w srodku</summary>
    public static bool Stoi { get { var c = Auto(); if (!c || Mathf.Abs(c.SpeedKph) > 4f || c.Spada) { stoiOd = Time.time; return false; } return Time.time - stoiOd > 2.5f; } } public static bool Pora => Stoi && Time.time - postoj > 80f;
    // NA MASCE (wlasciciel, 29.12.2026, 00:16-00:18: "co ja rusze i co sie z nim dzieje"; "na nogach tych przednich lekko w dol, groznie, ryczec, morde otworzyc"). Przod nisko na ugietych lapach, leb w szybe, pysk otwarty, ryk z wypadem.
    // Auto rusza: bezwladnosc przyciska go do szyby, pazury jada po blasze, traci chwyt i zsuwa sie bokiem; ostre hamowanie zrzuca go przez przod maski; w zakrecie leci na zewnatrz. Przy powolnej jezdzie trzyma sie i ryczy.
    /// <summary>strojenie na zywo (pilot: zwyspa maska:p nr wartosc): 0 miejsce wzdluz auta, 1 wysokosc maski, 2 ile przodu w dol, 3 pysk miedzy rykami, 4 klip (1 Reaguje, 0 Stoi), 5 km/h do utraty chwytu, 6 przyspieszenie do utraty chwytu, 7 ogon, 8 spadek maski w stopniach, 9 poprawka wysokosci lap, 10 tylne lapy do przodu. Zmierzone na modelu jeepa: maska 1.35 do 1.25 m, szyba od 0.60 do 0.32 m; pysk staje 5 cm przed szyba, wszystkie lapy stoja na blasze</summary>
    public static readonly float[] P = { 1.56f, 1.335f, 1f, .72f, 1f, 20f, 7f, .7f, 3.5f, -.025f, .26f }; public static float Trzymaj; float vfP, accS, yawP, yawS, chwyt = 1f, slX, slZ, wypad; bool spada; Vector3 ucieczka; float przechyl;
    enum E { Biegnie, Leci, Siedzi, Zeskok, Ucieka, Czai } E e; Zwierze z, drugi; BraxChampionsCar a; float od, ile, wys, kolys, nastR; Vector3 start; bool dach; float strona; CapsuleCollider kap; Vector3 pp, v; float K;
    static BraxChampionsCar Auto() { var g = BraxChampionsGry.Gracz; var c = g ? g.championsCar : null; return c && !c.Transitioning && c.name.Contains("SAFARI") ? c : null; }
    /// <summary>czy teraz jest dobra chwila: jeep jedzie blisko, tygrys ma wolne i stoi przy drodze</summary>
    public static bool Sprobuj(Zwierze z, bool zawsze = false)
    {
        var c = Auto(); if (!c || Zajete()) return false; float s = z.Skala; var d = c.transform.position - z.transform.position; d.y = 0f; if (!zawsze && Pora && d.magnitude < 95f * s) { postoj = Time.time; return Podchody(z, c); } if (!zawsze) { if (Time.time - ostatni < Przerwa || d.magnitude > 30f * s || c.SpeedKph < 7f || c.SpeedKph > 55f || Vector3.Dot(c.transform.forward, -d) < 1.5f * s || DrogiWyspy.Od(z.transform.position) > 24f * s) return false; if (Random.value > .6f) { ostatni = Time.time - Przerwa + 25f; return false; } }
        ostatni = Time.time; var k = z.gameObject.AddComponent<SkokNaMaske>(); k.z = z; k.a = c; k.K = c.worldScale; k.dach = !zawsze && Random.value < .25f; k.dobieg = zawsze ? 6.5f + d.magnitude / (6f * s) : 6.5f; k.e = E.Biegnie; k.od = Time.time; k.strona = Vector3.Dot(z.transform.position - c.transform.position, c.transform.right) < 0f ? -1f : 1f; k.pp = c.transform.position; z.mozg.dzien?.Przerwij(); z.mozg.Komenda = true; z.GlosZ("Warczenie", 1f); z.RozkazIdz(k.Cel(.8f), true, 1.45f);
        if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.mozg != null && o.mozg.Wolny && o.isActiveAndEnabled) { k.drugi = o; o.mozg.dzien?.Przerwij(); o.mozg.Komenda = true; break; } return true;
    }
    /// <summary>jeden tygrys na jedno auto: dwa skoczyly naraz w to samo miejsce (29.12.2026, 00:58)</summary>
    public static bool Trwa_ => Zajete();
    static bool Zajete() { foreach (var o in Zwierze.Wszystkie) { var k = o is Tygrys ? o.GetComponent<SkokNaMaske>() : null; if (k && k.e != E.Ucieka) return true; } return false; }
    static bool Podchody(Zwierze z, BraxChampionsCar c)
    {
        float s = z.Skala; var od = z.transform.position - c.transform.position; od.y = 0f; float st = Vector3.Dot(od, c.transform.right) < 0f ? -1f : 1f; Vector3 q = z.transform.position; bool jest = false; for (int i = 0; i < 12 && !jest; i++) jest = z.Grunt(c.transform.position + (c.transform.forward * Random.Range(4f, 9f) + c.transform.right * st * Random.Range(9f, 13f)) * c.worldScale, out q); if (!jest) return false;
        var k = z.gameObject.AddComponent<SkokNaMaske>(); k.z = z; k.a = c; k.K = c.worldScale; k.naPostoju = true; k.e = E.Czai; k.od = Time.time; k.strona = st; k.pp = c.transform.position; k.czatownia = q; z.mozg.dzien?.Przerwij(); z.mozg.Komenda = true; z.RozkazIdz(q, od.magnitude > 45f * s, od.magnitude > 45f * s ? 1.1f : .8f); return true;
    }
    Vector3 Lok { get { return dach ? new Vector3(0f, 2.40f, -.55f) * K : new Vector3(0f, P[1], P[0] + 1.06f * (z.Skala / Mathf.Max(.1f, K) - 1f)) * K; } } Vector3 Cel(float za) { return a.transform.TransformPoint(Lok) + v * za; }
    void Nowy(E n) { e = n; od = Time.time; }
    public string Opis { get { return e + " " + (Time.time - od).ToString("F1") + " s, chwyt " + chwyt.ToString("F2") + ", przysp " + accS.ToString("F1") + ", zsuw " + slX.ToString("F2") + "/" + slZ.ToString("F2") + (a ? ", auto " + a.SpeedKph.ToString("F0") + " km/h" : ""); } }
    void Update()
    {
        if (!z || !z.mozg_Zyje) { Destroy(this); return; } float dt = Time.deltaTime; if (dt <= 0f) return; if (!a || !Auto()) { if (e == E.Siedzi || e == E.Leci) Zeskocz(); else if (e == E.Biegnie) Koniec(); if (!a) return; }
        v = Vector3.Lerp(v, (a.transform.position - pp) / dt, 1f - Mathf.Exp(-dt * 6f)); pp = a.transform.position; float T = Time.time - od, s = z.Skala;
        if (drugi && drugi.isActiveAndEnabled && e != E.Ucieka) { var b = a.transform.position - a.transform.right * strona * 4.6f * K + a.transform.forward * 5f * K + v * .5f; bool stoiA = v.sqrMagnitude < 2f * K * K; if (stoiA) { var od2 = drugi.transform.position - a.transform.position; od2.y = 0f; b = a.transform.position + (od2.sqrMagnitude > .1f ? od2.normalized : -a.transform.right * strona) * 6.5f * K; }
            // auto stoi: drugi podbiega na kilka metrow, staje przodem do auta i ryczy, zamiast krecic sie w kolko w miejscu (29.12.2026, 01:12)
            if (Time.time > nastR) { nastR = Time.time + .3f; var do2 = b - drugi.transform.position; do2.y = 0f; if (stoiA && do2.magnitude < 2.2f * s) { if (drugi.KatDo(a.transform.position) > 24f) drugi.StanPrzodem(a.transform.position); else if (drugi.Stan != "Reaguje") drugi.Rozkaz("Reaguje", 3.4f, .3f); if (drugi.postawa) { drugi.postawa.PatrzNa = a.transform.position + Vector3.up * 1.3f * K; drugi.postawa.Patrz = 1f; } } else { drugi.RozkazIdz(b, true, 1.4f); drugi.CelTeraz(b); } if (Random.value < .11f) drugi.GlosZ("Ryk", 1f); } }
        if (e == E.Czai)
        {
            // skrada sie nisko, zastyga w krzakach i patrzy na kierowce; ruszy, gdy jeep dalej stoi albo wlasnie probuje odjechac
            float dc = Vector3.Distance(z.transform.position, czatownia), da = Vector3.Distance(z.transform.position, a.transform.position); if (z.postawa) { z.postawa.Przysiad = da < 40f * s ? 1f : .4f; z.postawa.PatrzNa = a.transform.position + Vector3.up * 1.2f * K; z.postawa.Patrz = 1f; } if (da > 120f * s || T > 34f) { Koniec(); return; }
            if (dc < 2.6f * s || z.Skonczone && T > 2f) { if (doSkoku < 0f) { doSkoku = Time.time + Random.Range(1.2f, 2.8f); z.Rozkaz("Stoi", 6f, .3f); } } else if (z.Stan == "Biegnie" && da < 40f * s) z.RozkazIdz(czatownia, false, .8f);
            if (doSkoku > 0f && Time.time > doSkoku || da < 22f * s && a.SpeedKph > 6f) { if (z.postawa) z.postawa.Przysiad = 0f; ostatni = Time.time; dobieg = 6.5f + da / (9f * s); Nowy(E.Biegnie); z.RozkazIdz(Cel(.2f), true, 1.45f); } return;
        }
        if (e == E.Biegnie)
        {
            var c = Cel(Mathf.Clamp(Vector3.Distance(z.transform.position, Cel(0f)) / (13f * s), .1f, 1.2f)); if (z.Stan != "Biegnie") z.RozkazIdz(c, true, 1.45f); z.CelTeraz(c); var d = a.transform.InverseTransformPoint(z.transform.position); d.y = 0f; float odl = Vector3.Distance(new Vector3(z.transform.position.x, 0f, z.transform.position.z), new Vector3(Cel(0f).x, 0f, Cel(0f).z)); if (odl < 5.6f * s && d.z > -1.2f * K) { Skacz(); return; } if (T > dobieg) Koniec();
        }
        else if (e == E.Ucieka && T > 7f) Koniec();
    }
    void Skacz() { Nowy(E.Leci); start = z.transform.position; ile = Mathf.Clamp(Vector3.Distance(start, Cel(.4f)) / (10f * z.Skala), .38f, .62f); wys = 1.1f * K; kap = z.GetComponent<CapsuleCollider>(); if (kap) kap.enabled = false; z.NaAucie = true; z.WPowietrzu = true; z.GlosZ("Ryk", 1f); z.Rozkaz("Biegnie", 3f, .1f); }
    void LateUpdate()
    {
        if (!a || !z) return; float dt = Time.deltaTime, T = Time.time - od; var siad = a.transform.TransformPoint(Lok); var obr = a.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
        if (e == E.Leci)
        {
            float u = Mathf.Clamp01(T / ile); var p = Vector3.Lerp(start, siad, Mathf.SmoothStep(0f, 1f, u)); p.y = Mathf.Lerp(start.y, siad.y, u) + 4f * u * (1f - u) * wys; var kier = siad - start; kier.y = 0f; z.transform.SetPositionAndRotation(p, Quaternion.Slerp(kier.sqrMagnitude > .1f ? Quaternion.LookRotation(kier) : obr, obr, Mathf.InverseLerp(.35f, 1f, u))); z.KlatkaLotu(Mathf.Min(u, .9f), (4f * wys * (1f - 2f * u) + siad.y - start.y) / ile, kier.magnitude / ile); if (u >= 1f) { z.KoniecLotu(); z.WPowietrzu = true; Nowy(E.Siedzi); ile = naPostoju ? Random.Range(6.5f, 9f) : Random.Range(3.6f, 5.2f); nastR = 0f; if (naPostoju) { a.Wstrzasnij(start, .55f); BraxKamAtak.Wstrzas(.5f); } kolys = 1f; chwyt = 1f; slX = slZ = accS = yawS = 0f; vfP = Vector3.Dot(v, a.transform.forward) / K; yawP = a.transform.eulerAngles.y; z.Rozkaz(P[4] > .5f ? "Reaguje" : "Stoi", 9f, .12f); z.GlosZ("Lup", 1f); BraxGlosy.Zagraj(BraxGlosy.Kop, siad, 1f); ryk = Time.time + .25f; }
        }
        else if (e == E.Siedzi)
        {
            // auto pod nim: predkosc i przyspieszenie wzdluz osi (metry modelu), zakret. Tygrys stoi tylem do kierunku jazdy
            float vf = Vector3.Dot(v, a.transform.forward) / K, kph = Mathf.Abs(vf) * 3.6f; accS = Mathf.Lerp(accS, Mathf.Clamp((vf - vfP) / dt, -30f, 30f), 1f - Mathf.Exp(-dt * 7f)); vfP = vf; float yw = a.transform.eulerAngles.y; yawS = Mathf.Lerp(yawS, Mathf.Clamp(Mathf.DeltaAngle(yawP, yw) / dt, -200f, 200f), 1f - Mathf.Exp(-dt * 6f)); yawP = yw; float bokA = vf * yawS * Mathf.Deg2Rad;
            // pazury trzymaja przy ruszaniu i powolnej jezdzie; puszczaja od predkosci, szarpniec i zakretow
            float strata = Mathf.Max(0f, kph - 8f) / P[5] + Mathf.Max(0f, Mathf.Abs(accS) - 2f) / P[6] + Mathf.Abs(bokA) / 5f; chwyt = Mathf.Clamp01(chwyt + dt * (strata > .04f ? -strata : .35f));
            // bezwladnosc: ruszanie przyciska go do szyby, hamowanie ciagnie ku przodowi maski, zakret na zewnatrz; bez chwytu zjezdza w bok
            float celZ = Mathf.Clamp(-accS * .035f, -.03f, .6f) + (1f - chwyt) * .22f, celX = Mathf.Clamp(-bokA * .06f, -.5f, .5f) + (1f - chwyt) * (1f - chwyt) * .5f * strona; slZ = Mathf.Lerp(slZ, celZ, 1f - Mathf.Exp(-dt * 5f)); slX = Mathf.Lerp(slX, celX, 1f - Mathf.Exp(-dt * 4f)); wypad = Mathf.MoveTowards(wypad, 0f, dt * 2.2f);
            kolys = Mathf.MoveTowards(kolys, 0f, dt * 1.6f); float drz = (1f - chwyt) * Mathf.Sin(Time.time * 31f) * .012f; var lok = Lok + new Vector3(slX + Mathf.Sin(Time.time * 2.3f) * .02f + drz, -Mathf.Abs(Mathf.Sin(kolys * 9f)) * .07f * kolys, slZ - wypad * .02f) * K;
            z.transform.SetPositionAndRotation(a.transform.TransformPoint(lok), obr * Quaternion.Euler(kolys * 6f * Mathf.Sin(kolys * 11f) + Mathf.Clamp(accS * .6f, -7f, 7f), slX * 26f, Mathf.Sin(Time.time * 2.3f) * 1.4f + Mathf.Clamp(bokA * 1.2f, -9f, 9f)));
            if (z.postawa) { var po = z.postawa; po.Plaszczyzna = true; po.TylDoPrzodu = P[10]; po.PlP = siad + a.transform.up * (dach ? 0f : P[9] * K); po.PlN = dach ? a.transform.up : a.transform.rotation * Quaternion.Euler(P[8], 0f, 0f) * Vector3.up; po.Czai = dach ? .5f : P[2] * Mathf.Lerp(.7f, 1f, chwyt) + wypad * .15f; po.Pysk01 = P[3]; po.Przysiad = (1f - chwyt) * .6f; po.PatrzNa = a.driverSeat ? a.driverSeat.position + Vector3.up * .75f * K : siad - a.transform.forward * 2f; po.Patrz = 1f; po.OgonGora = P[7]; }
            string kl = P[4] > .5f ? "Reaguje" : "Stoi"; if (z.Stan != kl || z.Skonczone) z.Rozkaz(kl, 6f, .2f); if (Time.time > ryk) { ryk = Time.time + Random.Range(1.7f, 2.5f); bool r = Random.value < .78f; z.GlosZ(r ? "Ryk" : "Syk", 1f); if (r) wypad = 1f; }
            if (accS < -P[6] * 1.25f && kph > 9f || slZ > .52f) { Spadnij(0f); return; } if (chwyt <= 0f || Mathf.Abs(bokA) > 6.5f) { Spadnij(Mathf.Abs(bokA) > 1.5f ? -Mathf.Sign(bokA) : strona); return; }
            if (T > ile && Time.time > Trzymaj && chwyt > .6f) Zeskocz();
        }
        else if (e == E.Zeskok)
        {
            float u = Mathf.Clamp01(T / ile); var p = Vector3.Lerp(start, ziem, u); float luk = (spada ? .22f : .7f) * K; p.y = Mathf.Lerp(start.y, ziem.y, u) + 4f * u * (1f - u) * luk; var kier = ziem - start; kier.y = 0f; if (kier.sqrMagnitude < .01f) kier = z.transform.forward; var prosto = Quaternion.Slerp(Quaternion.Euler(0f, z.transform.eulerAngles.y, 0f), Quaternion.LookRotation(kier), dt * (spada ? 6f : 9f)); z.transform.SetPositionAndRotation(p, prosto * Quaternion.Euler(0f, 0f, spada ? Mathf.Sin(u * Mathf.PI) * przechyl : 0f)); z.KlatkaLotu(u, (4f * (1f - 2f * u) * luk + ziem.y - start.y) / ile, kier.magnitude / ile); if (u < 1f) return; z.KoniecLotu(); z.NaAucie = false; z.WPowietrzu = false; if (kap) kap.enabled = true; if (z.postawa) z.postawa.Zeruj(); Nowy(E.Ucieka); if (spada) { z.transform.rotation = Quaternion.Euler(0f, z.transform.eulerAngles.y, 0f); if (ucieczka.sqrMagnitude > .01f) kier = ucieczka; for (int i = 0; i < 5; i++) { var u2 = Random.insideUnitCircle; BraxKurzMM.Kurz(ziem + new Vector3(u2.x, .1f, u2.y) * .5f * K, new Vector3(u2.x * 1.6f, .5f, u2.y * 1.6f) + v * .25f, Random.Range(.8f, 1.4f), .2f, 1.1f, .2f, 0); } BraxGlosy.Zagraj(BraxGlosy.Kop, ziem, .8f); } Vector3 q; var las = z.transform.position + (kier.normalized + Vector3.up * 0f) * 34f * z.Skala; for (int i = 0; i < 10; i++) { if (z.Grunt(z.transform.position + Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * kier.normalized * Random.Range(24f, 40f) * z.Skala, out q)) { las = q; break; } } z.RozkazIdz(las, true, 1.1f); if (drugi && drugi.isActiveAndEnabled) { if (drugi.Grunt(drugi.transform.position - kier.normalized * 26f * z.Skala, out q)) drugi.RozkazIdz(q, true, 1f); }
        }
    }
    float ryk, doSkoku = -1f, dobieg = 6.5f; Vector3 ziem;
    void Zeskocz() { if (e == E.Zeskok || e == E.Ucieka) return; spada = false; if (z.postawa) { z.postawa.Plaszczyzna = false; z.postawa.Czai = 0f; z.postawa.Pysk01 = 0f; z.postawa.Przysiad = 0f; } Nowy(E.Zeskok); start = z.transform.position; ile = .5f; z.WPowietrzu = true; var b = a ? a.transform.right * strona : z.transform.right; var c = start + b * 4.4f * K + v * .5f; Vector3 q; ziem = z.Grunt(c, out q) ? q : new Vector3(c.x, z.GruntY(c), c.z); z.Rozkaz("Biegnie", 3f, .1f); }
    /// <summary>zrzucony przez jazde: bok = -1/1 zsuwa sie na te strone auta, 0 = leci przez przod maski. Niesie go predkosc auta, w locie skreca cialo jak kot i laduje na lapach</summary>
    void Spadnij(float bok)
    {
        if (e == E.Zeskok || e == E.Ucieka) return; Nowy(E.Zeskok); spada = true; start = z.transform.position; z.WPowietrzu = true; if (z.postawa) { var po = z.postawa; po.Plaszczyzna = false; po.Czai = 0f; po.Przysiad = 0f; po.Pysk01 = .35f; }
        var f = a.transform.forward; var pr = a.transform.right; float st = bok == 0f ? strona : bok; var kier = bok == 0f ? f : pr * bok + f * .15f; ile = bok == 0f ? .44f : .56f; przechyl = (bok == 0f ? 20f : 38f) * -st; var c = start + kier * (bok == 0f ? 2.5f : 3.1f) * K + v * ile * .8f; Vector3 q; ziem = z.Grunt(c, out q) ? q : new Vector3(c.x, z.GruntY(c), c.z);
        ucieczka = pr * st + f * (bok == 0f ? .25f : -.2f); z.GlosZ("Syk", 1f); z.Rozkaz("Biegnie", 3f, .1f);
    }
    void Koniec() { z.KoniecLotu(); z.NaAucie = false; z.WPowietrzu = false; if (kap) kap.enabled = true; if (z.postawa) z.postawa.Zeruj(); z.mozg.Luz(); if (drugi && drugi.mozg != null) drugi.mozg.Luz(); Destroy(this); }
    void OnDisable() { if (z) { z.KoniecLotu(); z.NaAucie = false; z.WPowietrzu = false; if (kap) kap.enabled = true; if (z.mozg != null) z.mozg.Luz(); } if (drugi && drugi.mozg != null) drugi.mozg.Luz(); Destroy(this); }
#endif
}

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
    enum E { Biegnie, Leci, Siedzi, Zeskok, Ucieka, Czai } E e; Zwierze z, drugi; BraxChampionsCar a; float od, ile, wys, kolys, nastR; Vector3 start; bool dach; float strona; CapsuleCollider kap; Vector3 pp, v; float K;
    static BraxChampionsCar Auto() { var g = BraxChampionsGry.Gracz; var c = g ? g.championsCar : null; return c && !c.Transitioning && c.name.Contains("SAFARI") ? c : null; }
    /// <summary>czy teraz jest dobra chwila: jeep jedzie blisko, tygrys ma wolne i stoi przy drodze</summary>
    public static bool Sprobuj(Zwierze z, bool zawsze = false)
    {
        var c = Auto(); if (!c) return false; float s = z.Skala; var d = c.transform.position - z.transform.position; d.y = 0f; if (!zawsze && Pora && d.magnitude < 95f * s) { postoj = Time.time; return Podchody(z, c); } if (!zawsze) { if (Time.time - ostatni < Przerwa || d.magnitude > 30f * s || c.SpeedKph < 7f || c.SpeedKph > 55f || Vector3.Dot(c.transform.forward, -d) < 1.5f * s || DrogiWyspy.Od(z.transform.position) > 24f * s) return false; if (Random.value > .6f) { ostatni = Time.time - Przerwa + 25f; return false; } }
        ostatni = Time.time; var k = z.gameObject.AddComponent<SkokNaMaske>(); k.z = z; k.a = c; k.K = c.worldScale; k.dach = Random.value < .25f; k.e = E.Biegnie; k.od = Time.time; k.strona = Vector3.Dot(z.transform.position - c.transform.position, c.transform.right) < 0f ? -1f : 1f; k.pp = c.transform.position; z.mozg.dzien?.Przerwij(); z.mozg.Komenda = true; z.GlosZ("Warczenie", 1f); z.RozkazIdz(k.Cel(.8f), true, 1.45f);
        if (z.stado) foreach (var o in z.stado.Sztuki) if (o && o != z && o.mozg != null && o.mozg.Wolny && o.isActiveAndEnabled) { k.drugi = o; o.mozg.dzien?.Przerwij(); o.mozg.Komenda = true; break; } return true;
    }
    static bool Podchody(Zwierze z, BraxChampionsCar c)
    {
        float s = z.Skala; var od = z.transform.position - c.transform.position; od.y = 0f; float st = Vector3.Dot(od, c.transform.right) < 0f ? -1f : 1f; Vector3 q = z.transform.position; bool jest = false; for (int i = 0; i < 12 && !jest; i++) jest = z.Grunt(c.transform.position + (c.transform.forward * Random.Range(4f, 9f) + c.transform.right * st * Random.Range(9f, 13f)) * c.worldScale, out q); if (!jest) return false;
        var k = z.gameObject.AddComponent<SkokNaMaske>(); k.z = z; k.a = c; k.K = c.worldScale; k.naPostoju = true; k.e = E.Czai; k.od = Time.time; k.strona = st; k.pp = c.transform.position; k.czatownia = q; z.mozg.dzien?.Przerwij(); z.mozg.Komenda = true; z.RozkazIdz(q, od.magnitude > 45f * s, od.magnitude > 45f * s ? 1.1f : .8f); return true;
    }
    Vector3 Lok { get { return dach ? new Vector3(0f, 2.40f, -.55f) * K : new Vector3(0f, 1.335f, 1.46f) * K; } } Vector3 Cel(float za) { return a.transform.TransformPoint(Lok) + v * za; }
    void Nowy(E n) { e = n; od = Time.time; }
    void Update()
    {
        if (!z || !z.mozg_Zyje) { Destroy(this); return; } float dt = Time.deltaTime; if (dt <= 0f) return; if (!a || !Auto()) { if (e == E.Siedzi || e == E.Leci) Zeskocz(); else if (e == E.Biegnie) Koniec(); if (!a) return; }
        v = Vector3.Lerp(v, (a.transform.position - pp) / dt, 1f - Mathf.Exp(-dt * 6f)); pp = a.transform.position; float T = Time.time - od, s = z.Skala;
        if (drugi && drugi.isActiveAndEnabled && e != E.Ucieka) { var b = a.transform.position - a.transform.right * strona * 4.6f * K + a.transform.forward * 5f * K + v * .5f; if (Time.time > nastR) { nastR = Time.time + .3f; drugi.RozkazIdz(b, true, 1.4f); if (Random.value < .12f) drugi.GlosZ("Ryk", 1f); } drugi.CelTeraz(b); }
        if (e == E.Czai)
        {
            // skrada sie nisko, zastyga w krzakach i patrzy na kierowce; ruszy, gdy jeep dalej stoi albo wlasnie probuje odjechac
            float dc = Vector3.Distance(z.transform.position, czatownia), da = Vector3.Distance(z.transform.position, a.transform.position); if (z.postawa) { z.postawa.Przysiad = da < 40f * s ? 1f : .4f; z.postawa.PatrzNa = a.transform.position + Vector3.up * 1.2f * K; z.postawa.Patrz = 1f; } if (da > 120f * s || T > 34f) { Koniec(); return; }
            if (dc < 2.6f * s || z.Skonczone && T > 2f) { if (doSkoku < 0f) { doSkoku = Time.time + Random.Range(1.2f, 2.8f); z.Rozkaz("Stoi", 6f, .3f); } } else if (z.Stan == "Biegnie" && da < 40f * s) z.RozkazIdz(czatownia, false, .8f);
            if (doSkoku > 0f && Time.time > doSkoku || da < 22f * s && a.SpeedKph > 6f) { if (z.postawa) z.postawa.Przysiad = 0f; ostatni = Time.time; Nowy(E.Biegnie); z.RozkazIdz(Cel(.2f), true, 1.45f); } return;
        }
        if (e == E.Biegnie)
        {
            var c = Cel(Mathf.Clamp(Vector3.Distance(z.transform.position, Cel(0f)) / (13f * s), .1f, 1.2f)); if (z.Stan != "Biegnie") z.RozkazIdz(c, true, 1.45f); z.CelTeraz(c); var d = a.transform.InverseTransformPoint(z.transform.position); d.y = 0f; float odl = Vector3.Distance(new Vector3(z.transform.position.x, 0f, z.transform.position.z), new Vector3(Cel(0f).x, 0f, Cel(0f).z)); if (odl < 5.6f * s && d.z > -1.2f * K) { Skacz(); return; } if (T > 6.5f) Koniec();
        }
        else if (e == E.Ucieka && T > 7f) Koniec();
    }
    void Skacz() { Nowy(E.Leci); start = z.transform.position; ile = Mathf.Clamp(Vector3.Distance(start, Cel(.4f)) / (10f * z.Skala), .38f, .62f); wys = 1.1f * K; kap = z.GetComponent<CapsuleCollider>(); if (kap) kap.enabled = false; z.NaAucie = true; z.WPowietrzu = true; z.GlosZ("Ryk", 1f); z.Rozkaz("Biegnie", 3f, .1f); }
    void LateUpdate()
    {
        if (!a || !z) return; float dt = Time.deltaTime, T = Time.time - od; var siad = a.transform.TransformPoint(Lok); var obr = a.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
        if (e == E.Leci)
        {
            float u = Mathf.Clamp01(T / ile); var p = Vector3.Lerp(start, siad, Mathf.SmoothStep(0f, 1f, u)); p.y = Mathf.Lerp(start.y, siad.y, u) + 4f * u * (1f - u) * wys; var kier = siad - start; kier.y = 0f; z.transform.SetPositionAndRotation(p, Quaternion.Slerp(kier.sqrMagnitude > .1f ? Quaternion.LookRotation(kier) : obr, obr, Mathf.InverseLerp(.35f, 1f, u))); z.KlatkaLotu(Mathf.Min(u, .9f), (4f * wys * (1f - 2f * u) + siad.y - start.y) / ile, kier.magnitude / ile); if (u >= 1f) { z.KoniecLotu(); z.WPowietrzu = true; Nowy(E.Siedzi); ile = naPostoju ? Random.Range(6.5f, 9f) : Random.Range(3.6f, 5.2f); nastR = 0f; if (naPostoju) { a.Wstrzasnij(start, .55f); BraxKamAtak.Wstrzas(.5f); } kolys = 1f; z.Rozkaz("Reaguje", 9f, .12f); z.GlosZ("Lup", 1f); BraxGlosy.Zagraj(BraxGlosy.Kop, siad, 1f); ryk = Time.time + .25f; }
        }
        else if (e == E.Siedzi)
        {
            // lapy na masce; przy hamowaniu i dziurach kolysze sie razem z autem
            kolys = Mathf.MoveTowards(kolys, 0f, dt * 1.6f); var bok = new Vector3(Mathf.Sin(Time.time * 2.3f) * .03f, -Mathf.Abs(Mathf.Sin(kolys * 9f)) * .07f * kolys, 0f) * K; z.transform.SetPositionAndRotation(a.transform.TransformPoint(Lok + bok), obr * Quaternion.Euler(kolys * 6f * Mathf.Sin(kolys * 11f), 0f, Mathf.Sin(Time.time * 2.3f) * 1.6f));
            if (z.postawa) { z.postawa.PatrzNa = a.driverSeat ? a.driverSeat.position + Vector3.up * .75f * K : siad - a.transform.forward * 2f; z.postawa.Patrz = 1f; z.postawa.OgonGora = .6f; } if (z.Stan != "Reaguje" || z.Skonczone) z.Rozkaz("Reaguje", 6f, .2f); if (Time.time > ryk) { ryk = Time.time + Random.Range(1.3f, 1.9f); z.GlosZ(Random.value < .8f ? "Ryk" : "Syk", 1f); } if (T > ile) Zeskocz();
        }
        else if (e == E.Zeskok)
        {
            float u = Mathf.Clamp01(T / ile); var p = Vector3.Lerp(start, ziem, u); p.y = Mathf.Lerp(start.y, ziem.y, u) + 4f * u * (1f - u) * .7f * K; var kier = ziem - start; kier.y = 0f; z.transform.SetPositionAndRotation(p, Quaternion.Slerp(z.transform.rotation, Quaternion.LookRotation(kier), dt * 9f)); z.KlatkaLotu(u, (4f * (1f - 2f * u) * .7f * K + ziem.y - start.y) / ile, kier.magnitude / ile); if (u < 1f) return; z.KoniecLotu(); z.NaAucie = false; z.WPowietrzu = false; if (kap) kap.enabled = true; if (z.postawa) z.postawa.Zeruj(); Nowy(E.Ucieka); Vector3 q; var las = z.transform.position + (kier.normalized + Vector3.up * 0f) * 34f * z.Skala; for (int i = 0; i < 10; i++) { if (z.Grunt(z.transform.position + Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f) * kier.normalized * Random.Range(24f, 40f) * z.Skala, out q)) { las = q; break; } } z.RozkazIdz(las, true, 1.1f); if (drugi && drugi.isActiveAndEnabled) { if (drugi.Grunt(drugi.transform.position - kier.normalized * 26f * z.Skala, out q)) drugi.RozkazIdz(q, true, 1f); }
        }
    }
    float ryk, doSkoku = -1f; Vector3 ziem;
    void Zeskocz() { if (e == E.Zeskok || e == E.Ucieka) return; Nowy(E.Zeskok); start = z.transform.position; ile = .5f; z.WPowietrzu = true; var b = a ? a.transform.right * strona : z.transform.right; var c = start + b * 4.4f * K + v * .5f; Vector3 q; ziem = z.Grunt(c, out q) ? q : new Vector3(c.x, z.GruntY(c), c.z); z.Rozkaz("Biegnie", 3f, .1f); }
    void Koniec() { z.KoniecLotu(); z.NaAucie = false; z.WPowietrzu = false; if (kap) kap.enabled = true; if (z.postawa) z.postawa.Zeruj(); z.mozg.Luz(); if (drugi && drugi.mozg != null) drugi.mozg.Luz(); Destroy(this); }
    void OnDisable() { if (z) { z.KoniecLotu(); z.NaAucie = false; z.WPowietrzu = false; if (kap) kap.enabled = true; if (z.mozg != null) z.mozg.Luz(); } if (drugi && drugi.mozg != null) drugi.mozg.Luz(); Destroy(this); }
#endif
}

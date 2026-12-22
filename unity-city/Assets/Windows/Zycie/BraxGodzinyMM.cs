#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// Godziny otwarcia lokali. Po zamknięciu wejście się nie otwiera i mówi, od której jest czynne. Kto został w środku, wychodzi normalnie.
// Te same godziny ma plan mieszkańców (plan_dnia.py, CZYNNE). Szpital, komisariat, hotel, dworzec, stacja i areny są otwarte zawsze.
[DefaultExecutionOrder(-60)]
public sealed class BraxGodzinyMM : MonoBehaviour
{
    sealed class Lokal { public string m, n; public float od, doo; public bool byl; public int drzwi; }
    static readonly Lokal[] Lokale = {
        new Lokal { m = "SALON", n = "SALON BRAXHORN AUTO", od = 9f, doo = 20f }, new Lokal { m = "BIURO", n = "BIURO NIERUCHOMOŚCI", od = 9f, doo = 18f }, new Lokal { m = "BIURO_T12", n = "BIURO NIERUCHOMOŚCI T12", od = 8.5f, doo = 13f },
        new Lokal { m = "BANK", n = "BANK", od = 8f, doo = 18f }, new Lokal { m = "GALERIA", n = "GALERIA GŁÓWNA", od = 9f, doo = 21f }, new Lokal { m = "MARINA", n = "RESTAURACJA MARINA", od = 10f, doo = 22f },
        new Lokal { m = "SILOWNIA", n = "CENTRUM FITNESS", od = 6f, doo = 23f }, new Lokal { m = "AKADEMIA", n = "AKADEMIA MMA", od = 8f, doo = 21f }, new Lokal { m = "BOKS", n = "SALA BOKSERSKA", od = 7f, doo = 21f },
        new Lokal { m = "KASYNO", n = "KASYNO", od = 11f, doo = 26f }, new Lokal { m = "PULS_BAR", n = "PULS", od = 21.5f, doo = 29f } };
    public static BraxGodzinyMM Jest { get; private set; }
    static readonly Dictionary<Component, int> doDrzwi = new Dictionary<Component, int>(); static int wSrodku = -1; static float info; static bool npcOtwiera;
    Func<BraxCityDoor, bool> dawnyZamek, nasz; Action<BraxCityDoor> dawneInfo, naszeInfo; float nast, spis = 20f; bool pierwszy = true;

    static bool Czynny(Lokal l) { float h = BraxZycie.Godzina; if (h < 6f) h += 24f; return h >= l.od && h < l.doo; }
    static string G(float h) { h %= 24f; return (int)h + ":" + ((int)((h % 1f) * 60f + .5f)).ToString("00"); }
    static Lokal L(string m) { foreach (var l in Lokale) if (l.m == m || m == "PULS" && l.m == "PULS_BAR") return l; return null; }
    public static bool Otwarty(string m) { var l = L(m); return l == null || Czynny(l); }
    public static string Opis(string m) { var l = L(m); return l == null ? "" : Czynny(l) ? "Czynne do " + G(l.doo) + "." : "Zamknięte. Czynne " + G(l.od) + "–" + G(l.doo) + "."; }

    void Awake() { Jest = this; doDrzwi.Clear(); wSrodku = -1; nasz = d => dawnyZamek != null && dawnyZamek(d) || Zamek(d); naszeInfo = d => { if (dawnyZamek != null && dawnyZamek(d)) dawneInfo?.Invoke(d); }; }
    void OnDestroy() { if (BraxCityDoor.Zamek == nasz) { BraxCityDoor.Zamek = dawnyZamek; BraxCityDoor.ZamknieteInfo = dawneInfo; } if (Jest == this) Jest = null; }

    // odległość od obrysu lokalu: ujemna = w środku
    static float Obrys(BraxZycie.Miejsce m, Vector3 p) => Mathf.Max(Mathf.Abs(p.x - m.srodek.x) - m.polX, Mathf.Abs(p.z - m.srodek.z) - m.polZ);
    static int Ktory(Component c)
    {
        if (doDrzwi.TryGetValue(c, out int nr)) return nr; nr = -1; var z = BraxZycie.Jest; float K = z.K, naj = 4.5f * K; var p = c.transform.position;
        for (int i = 0; i < Lokale.Length; i++) { var m = z.M(Lokale[i].m); if (m == null || Mathf.Abs(p.y - m.srodek.y) > 4.5f * K) continue; float d = Mathf.Abs(Obrys(m, p)); if (d < naj) { naj = d; nr = i; } }      // tylko wejścia przy obrysie, drzwi w środku zostają wolne
        doDrzwi[c] = nr; if (nr >= 0) Lokale[nr].drzwi++; return nr;
    }
    /// <summary>czy to wejście ma się teraz nie otworzyć przed graczem</summary>
    public static bool Zamek(Component c)
    {
        var z = BraxZycie.Jest; var g = BraxChampionsGry.Gracz; if (!Jest || !z || !g || npcOtwiera) return false; int nr = Ktory(c); if (nr < 0 || nr == wSrodku || Czynny(Lokale[nr])) return false;
        var v = g.transform.position - c.transform.position; if (Time.time > info && Mathf.Abs(v.y) < 2.5f * z.K && v.x * v.x + v.z * v.z < 9f * z.K * z.K) { info = Time.time + 6f; var l = Lokale[nr]; BraxChampionsGry.Pokaz(l.n + ". Zamknięte, czynne " + G(l.od) + "–" + G(l.doo), 3f); }
        return true;
    }
    public static bool Zamkniety(string m, Vector3 gracz) { var l = L(m); return Jest && l != null && !Czynny(l) && !(wSrodku >= 0 && Lokale[wSrodku] == l); }
    public static void Powiedz(string m) { var l = L(m); if (l == null || Time.time < info) return; info = Time.time + 6f; BraxChampionsGry.Pokaz(l.n + ". Zamknięte, czynne " + G(l.od) + "–" + G(l.doo), 3f); }
    /// <summary>czy do drzwi podchodzi mieszkaniec</summary>
    public static bool Ktos(Vector3 p, float r)
    {
        var z = BraxZycie.Jest; var g = BraxChampionsGry.Gracz; if (!Jest || !z || !g || (g.transform.position - p).sqrMagnitude > 45f * 45f * z.K * z.K) return false;
        foreach (var o in z.osoby) if (o && o.Idzie && o.Widoczna) { var v = o.transform.position - p; if (Mathf.Abs(v.y) < 2.2f && v.x * v.x + v.z * v.z < r * r) return true; } return false;
    }

    void Update()
    {
        if (Time.time < nast) return; nast = Time.time + .15f; var z = BraxZycie.Jest; var g = BraxChampionsGry.Gracz; if (!z || !g || z.miejsca.Length == 0) return; float K = z.K; var p = g.transform.position;
        if (BraxCityDoor.Zamek != nasz) { dawnyZamek = BraxCityDoor.Zamek; dawneInfo = BraxCityDoor.ZamknieteInfo; BraxCityDoor.Zamek = nasz; BraxCityDoor.ZamknieteInfo = naszeInfo; }
        // gracz jest w środku, gdy wejdzie głębiej niż próg; przestaje być, gdy wyjdzie za ścianę
        if (wSrodku >= 0) { var m = z.M(Lokale[wSrodku].m); if (m == null || Obrys(m, p) > 1.5f * K) wSrodku = -1; }
        if (wSrodku < 0) for (int i = 0; i < Lokale.Length; i++) { var m = z.M(Lokale[i].m); if (m != null && Mathf.Abs(p.y - m.srodek.y) < 4.5f * K && Obrys(m, p) < (pierwszy ? -.4f : -2.2f) * K) { wSrodku = i; break; } } pierwszy = false;
        for (int i = 0; i < Lokale.Length; i++) { var l = Lokale[i]; bool c = Czynny(l); if (l.byl && !c && i == wSrodku) BraxChampionsGry.Pokaz(l.n + ". Zamykamy, zapraszamy od " + G(l.od), 5f); l.byl = c; }
        // zwykłe drzwi otwierają się też przed mieszkańcami
        foreach (var d in BraxCityDoor.All) if (d && !d.IsOpen && (d.transform.position - p).sqrMagnitude < 40f * 40f * K * K) foreach (var o in z.osoby) if (o && o.Idzie && o.Widoczna) { var v = o.transform.position - d.transform.position; if (Mathf.Abs(v.y) < 2f && v.x * v.x + v.z * v.z < 2.2f) { npcOtwiera = true; d.Toggle(o.transform.position); npcOtwiera = false; break; } }
        if (spis > 0f && (spis -= .15f) <= 0f) { foreach (var d in BraxCityDoor.All) if (d) Ktory(d); foreach (var d in FindObjectsByType<BraxDrzwiAutomatyczne>(FindObjectsSortMode.None)) Ktory(d); foreach (var d in FindObjectsByType<BraxDrzwiPrzesuwne>(FindObjectsSortMode.None)) Ktory(d); string s = ""; foreach (var l in Lokale) s += " " + l.m + "=" + l.drzwi; Debug.Log("BRAX_GODZINY wejścia do lokali:" + s); }
    }
}
#endif

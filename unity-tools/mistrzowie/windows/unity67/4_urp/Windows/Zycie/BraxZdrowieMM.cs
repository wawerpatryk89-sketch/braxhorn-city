#if BRAX_WINDOWS
using UnityEngine;

// RANY OD ZWIERZĄT: tygrys, hieny, krokodyl, słoń, wąż. Zdrowie to to samo, co po bójce (samo wraca). Trafiony Brax zatacza się swoim nagranym ruchem, ekran na chwilę czerwienieje, a przy zerze pada
// i budzi się w szpitalu kilka godzin później. Ciosy i kopnięcia gracza trafiają też zwierzęta.
public sealed class BraxZdrowieMM : MonoBehaviour
{
    public static BraxZdrowieMM Jest { get; private set; } public static bool Lezy => Jest && Jest.padl > 0f;
    float blysk, trafiony, padl, czern, ostatni = -99f; Vector3 skad; string kto = ""; bool obudz;
    void Awake() { Jest = this; } void OnDestroy() { if (Jest == this) Jest = null; } void OnEnable() { BraxGymPlayer.OnCios += Cios; } void OnDisable() { BraxGymPlayer.OnCios -= Cios; }
    void Cios(Vector3 p, Vector3 f, bool noga) { if (!BraxWalkaMM.Aktywna) if (Natura.Cios(p, f, noga)) BraxGlosy.Zagraj(noga ? BraxGlosy.Kop : BraxGlosy.Cios, p + f + Vector3.up, .8f); }

    /// <summary>zwierzę trafiło gracza; true, gdy Brax padł</summary>
    public static bool Zran(float ile, Vector3 skad, string kto)
    {
        var j = Jest; var w = BraxWalkaMM.Jest; var g = BraxChampionsGry.Gracz; if (!j || !w || !g || j.padl > 0f || g.Martwy || g.championsCar || g.vessel || BraxWalkaMM.Aktywna || BraxWejscieMM.Trwa || Time.time - j.ostatni < .5f) return false;
        j.ostatni = Time.time; j.skad = skad; j.kto = kto; w.Zdrowie -= ile; j.blysk = 1f; BraxGlosy.Zagraj(BraxGlosy.Cios, g.transform.position + Vector3.up * 1.2f, 1f); var d = g.transform.position - skad; d.y = 0f; d.Normalize(); if (g.body.enabled) g.body.Move(d * Mathf.Clamp(ile * .012f, .1f, .7f) * BraxZycie.Jest.K);
        var c = w.cialoGracza; if (c) { c.enabled = true; bool koniec = w.Zdrowie <= 0f; c.Graj(koniec ? "Pada" : ile > 30f ? "TrafCialo" : "TrafGlowa2", .07f, koniec ? 1.4f : 1.3f, true); c.Wstrzasnij(d, .9f); j.trafiony = koniec ? 0f : .62f; if (koniec) { j.padl = .001f; g.MoveInput("0,0"); return true; } } return false;
    }
    void Update()
    {
        float dt = Time.deltaTime; blysk = Mathf.MoveTowards(blysk, 0f, dt * 1.1f); var w = BraxWalkaMM.Jest; var g = BraxChampionsGry.Gracz; if (!w || !g) return; if (trafiony > 0f && padl <= 0f) { trafiony -= dt; if (trafiony <= 0f && w.cialoGracza && !BraxWalkaMM.Aktywna && !BraxWejscieMM.Trwa) w.cialoGracza.enabled = false; }
        if (padl <= 0f) { czern = Mathf.MoveTowards(czern, 0f, dt * .7f); return; } padl += dt; g.MoveInput("0,0"); czern = Mathf.Clamp01((padl - 2.6f) / 1.1f); if (padl < 4.6f || obudz) return; obudz = true;
        // szpital: kilka godzin później, zdrowy, z rachunkiem
        var m = BraxZycie.Jest.M("SZPITAL"); var p = m != null ? m.wejscie : g.transform.position; if (w.cialoGracza) w.cialoGracza.enabled = false; float h = BraxZycie.Godzina + 4f; bool jutro = h >= 30f; BraxZycie.Jest.Przeskocz(jutro ? h - 24f : h, jutro); g.TravelTo(p + Vector3.up * .1f); w.Zdrowie = 100f; padl = 0f; obudz = false; czern = 1f; blysk = 0f; BraxChampionsGry.Pokaz("Obudziłeś się w szpitalu. " + Kto() + " cię pokiereszował" + (kto == "Hiena" || kto == "Zebra" || kto == "Zyrafa" || kto == "Zmija" ? "a" : "") + ".", 6f);
    }
    string Kto() { switch (kto) { case "Tygrys": return "Tygrys"; case "Hiena": return "Hiena"; case "Krokodyl": return "Krokodyl"; case "Slon": return "Słoń"; case "Zebra": return "Zebra"; case "Zyrafa": return "Żyrafa"; case "Pyton": return "Pyton"; case "Zmija": return "Żmija"; case "Waran": return "Waran"; case "Rekin": return "Rekin"; case "Waz": return "Wąż"; default: return "Dziki zwierz"; } }

    static Texture2D ramka; static Texture2D Ramka() { if (ramka) return ramka; const int n = 96; ramka = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var p = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float a = Mathf.Abs(x / (n - 1f) * 2f - 1f), b = Mathf.Abs(y / (n - 1f) * 2f - 1f), r = Mathf.Clamp01((Mathf.Sqrt(a * a * a + b * b * b) - .62f) / .75f); p[y * n + x] = new Color32(255, 255, 255, (byte)(r * r * 255f)); } ramka.SetPixels32(p); ramka.Apply(false, true); return ramka; }
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || BraxWejscieMM.Trwa) return; var w = BraxWalkaMM.Jest; float zdr = w ? w.Zdrowie : 100f, slab = BraxWalkaMM.Aktywna ? 0f : Mathf.Clamp01((45f - zdr) / 45f) * (.45f + .15f * Mathf.Sin(Time.time * 4.6f)), a = Mathf.Max(blysk * .85f, slab); var r = new Rect(0f, 0f, Screen.width, Screen.height); var c = GUI.color;
        if (a > .01f) { GUI.color = new Color(.55f, .02f, .01f, a); GUI.DrawTexture(r, Ramka()); } if (Time.time - ostatni < 12f && zdr < 99f && padl <= 0f && !BraxWalkaMM.Aktywna) { float H = Screen.height, s = H * .22f, x = (Screen.width - s) * .5f, y = H * .93f; GUI.color = new Color(0f, 0f, 0f, .55f); GUI.DrawTexture(new Rect(x - 2f, y - 2f, s + 4f, H * .009f + 4f), Texture2D.whiteTexture); GUI.color = zdr > 50f ? new Color(.85f, .9f, .88f) : new Color(.92f, .24f, .2f); GUI.DrawTexture(new Rect(x, y, s * zdr / 100f, H * .009f), Texture2D.whiteTexture); }
        if (czern > 0f) { GUI.color = new Color(0f, 0f, 0f, czern); GUI.DrawTexture(r, Texture2D.whiteTexture); } GUI.color = c;
    }
}
#endif

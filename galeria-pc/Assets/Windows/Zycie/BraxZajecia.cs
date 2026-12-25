#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// CO KTO ROBI NA MIEJSCU. Każde zajęcie z planu dnia ma swoje ruchy, rekwizyt, tempo zmian i kwestie. Kolejność ruchów wynika z osoby, więc dwie osoby obok
// siebie nigdy nie robią tego samego w tym samym momencie.
public static class BraxZajecia
{
    sealed class Z { public string[] ruchy; public float od = 5f, @do = 9f; public string rekwizyt, kwestie; public float coIle; public int skok; public float tempo = 1f; public bool siedzi; }
    static readonly Dictionary<string, Z> T = new Dictionary<string, Z>
    {
        ["kawa"] = new Z { ruchy = new[] { "SiedziPije", "Siedzi", "SiedziMowi" }, od = 7, @do = 12, rekwizyt = "kubek", siedzi = true }, ["je"] = new Z { ruchy = new[] { "Siedzi", "SiedziPije", "SiedziMowi" }, od = 8, @do = 14, rekwizyt = "kubek", siedzi = true },
        ["piwo"] = new Z { ruchy = new[] { "Pije", "StoiLuz", "Mowi2" }, od = 6, @do = 10, rekwizyt = "kufel", siedzi = true }, ["siedzi"] = new Z { ruchy = new[] { "Siedzi", "SiedziMowi" }, od = 9, @do = 15, siedzi = true },
        ["automaty"] = new Z { ruchy = new[] { "Laptop", "Siedzi", "SiedziKibic" }, od = 8, @do = 16, siedzi = true }, ["stol"] = new Z { ruchy = new[] { "Siedzi", "SiedziMowi", "SiedziKibic" }, od = 7, @do = 13, siedzi = true },
        ["zakupy"] = new Z { ruchy = new[] { "Oglada", "Stoi2", "Pokazuje", "Stoi1" }, od = 6, @do = 11, skok = 1 }, ["oglada"] = new Z { ruchy = new[] { "Oglada", "Stoi1", "Pokazuje", "Stoi3" }, od = 9, @do = 15, skok = 2 }, ["zalatwia"] = new Z { ruchy = new[] { "Mowi1", "Stoi2", "Stoi5" }, od = 7, @do = 12, skok = 5 },
        ["spacer"] = new Z { ruchy = new[] { "Stoi1", "Stoi3" }, od = 2, @do = 6, skok = 1 }, ["biega"] = new Z { ruchy = new[] { "Rozgrzewka" }, od = 1, @do = 3, skok = 2, tempo = 2.3f }, ["patrol"] = new Z { ruchy = new[] { "Pilnuje", "Krotkofalowka", "Stoi4" }, od = 6, @do = 12, skok = 3, kwestie = "policja", coIle = 45 },
        ["trening"] = new Z { ruchy = new[] { "Rozgrzewka", "Biceps", "Przysiad", "Barki", "Pajacyki", "Kettle", "Burpee", "Napina" }, od = 14, @do = 24, skok = 3 }, ["worek"] = new Z { ruchy = new[] { "Boks", "Gruszka", "Seria", "Kombo", "Garda", "Rozgrzewka" }, od = 5, @do = 11 },
        ["trener"] = new Z { ruchy = new[] { "Pokazuje", "Stoi2", "Klaszcze", "Mowi2", "Stoi4" }, od = 5, @do = 9, skok = 2, kwestie = "trener", coIle = 13 }, ["telefon"] = new Z { ruchy = new[] { "Dzwoni", "Telefon" }, od = 12, @do = 20, rekwizyt = "telefon", kwestie = "telefon", coIle = 9 },
        ["stoi"] = new Z { ruchy = new[] { "StoiLuz", "Stoi1", "Stoi2" }, od = 8, @do = 14 }, ["tanczy"] = new Z { ruchy = new[] { "Tanczy1", "TanczyHip", "TanczyAlt", "Tanczy2", "TanczyHouse", "TanczyLuz", "TanczySwing", "TanczyAlt2", "TanczySalsa" }, od = 14, @do = 26, kwestie = "dj", coIle = 40 }, ["pijany"] = new Z { ruchy = new[] { "PijanyStoi" }, od = 5, @do = 9, skok = 1, kwestie = "pijany", coIle = 14, tempo = .7f },
        ["zaczepia"] = new Z { ruchy = new[] { "StoiTwardo", "StoiTwardo2", "MowiTwardo", "StoiLuz" }, od = 7, @do = 13, skok = 2 }, ["ratownik"] = new Z { ruchy = new[] { "Stoi4", "Pilnuje", "Stoi1" }, od = 9, @do = 16, skok = 1 }, ["kurier"] = new Z { ruchy = new[] { "NiesieKarton", "Mowi1", "Polki" }, od = 4, @do = 8, skok = 3, tempo = 1.25f, rekwizyt = "karton" },
        ["praca_lada"] = new Z { ruchy = new[] { "Tlumaczy", "Stoi1", "Wita", "Laptop" }, od = 7, @do = 13, kwestie = "obsluga", coIle = 26 }, ["praca_biuro"] = new Z { ruchy = new[] { "Laptop", "BiurkoTelefon", "SiedziMowi" }, od = 12, @do = 22, siedzi = true }, ["praca_lekarz"] = new Z { ruchy = new[] { "Bada", "Puls", "Mowi5", "Niesie" }, od = 9, @do = 15, skok = 2, kwestie = "lekarz", coIle = 24 },
        ["praca_ochrona"] = new Z { ruchy = new[] { "Pilnuje", "Stoi4", "Krotkofalowka", "Wpuszcza" }, od = 8, @do = 14, kwestie = "ochrona", coIle = 28 }, ["praca_kelner"] = new Z { ruchy = new[] { "Wita", "MowiGosc", "Niesie", "Nalewa" }, od = 5, @do = 9, skok = 2, kwestie = "kelner", coIle = 20 }, ["praca_bar"] = new Z { ruchy = new[] { "Nalewa", "MowiGosc", "Stoi2" }, od = 6, @do = 11, kwestie = "bar", coIle = 22 },
        ["praca_karty"] = new Z { ruchy = new[] { "Karty", "Tlumaczy", "Stoi1" }, od = 8, @do = 13 }, ["praca_sprzedaz"] = new Z { ruchy = new[] { "Doradza", "WitaSklep", "Stoi2", "Pokazuje" }, od = 6, @do = 11, skok = 1, kwestie = "obsluga", coIle = 24 }, ["praca_kasa"] = new Z { ruchy = new[] { "Kasa", "WitaKlienta", "Stoi1" }, od = 8, @do = 13, kwestie = "obsluga", coIle = 25 },
        ["opala"] = new Z { ruchy = new[] { "LezyPlecy" }, od = 30, @do = 55 }, ["leniuchuje"] = new Z { ruchy = new[] { "Spi" }, od = 50, @do = 90 }, ["dom"] = new Z { ruchy = new[] { "Stoi1" } }, ["gosc"] = new Z { ruchy = new[] { "Stoi1", "Telefon" }, od = 8, @do = 14 },
        ["kibic"] = new Z { ruchy = new[] { "SiedziKibic", "Siedzi", "SiedziMowi" }, od = 4, @do = 9, siedzi = true, kwestie = "kibic", coIle = 11 }, ["rozgrzewka"] = new Z { ruchy = new[] { "Rozgrzewka", "Boks", "Garda", "Seria" }, od = 4, @do = 7 }, ["kolejka"] = new Z { ruchy = new[] { "Stoi1", "StoiLuz", "Mowi1", "Telefon" }, od = 6, @do = 12 },
    };
    public static bool Siedzi(string co) => T.TryGetValue(co, out var z) && z.siedzi;
    static bool Kobieta(BraxOsoba o) => o.glos == "k1";
    /// <summary>spoczynkowa postawa tej osoby</summary>
    public static string Postawa(BraxOsoba o) => o.rola == "zadymiarz" ? (o.Ziarno % 2 == 0 ? "StoiTwardo" : "StoiTwardo2") : o.co == "praca_ochrona" || o.rola == "policja" ? "Stoi4" : o.co == "pijany" ? "PijanyStoi" : Kobieta(o) ? new[] { "StoiK1", "StoiK2", "StoiK3" }[o.Ziarno % 3] : new[] { "Stoi1", "Stoi2", "Stoi3", "StoiLuz", "Stoi5" }[o.Ziarno % 5];
    static string Dla(BraxOsoba o, string r)
    {
        if (Kobieta(o)) { if (r == "Stoi1" || r == "Stoi2" || r == "Stoi3" || r == "StoiLuz") return Postawa(o); if (r == "Mowi1" || r == "Mowi2") return o.Ziarno % 2 == 0 ? "MowiK1" : "MowiK2"; if (r == "LezyPlecy") return new[] { "LezyPlecyK", "LezyBrzuchK", "LezyBokK", "SiedziPlaza" }[(o.Ziarno + o.Krok) % 4]; if (r == "SiatkaGora" || r == "SiatkaDol") return r; }
        else if (r == "LezyPlecy") return new[] { "LezyPlecy", "LezyBrzuch", "LezyBok" }[(o.Ziarno + o.Krok) % 3];
        return r;
    }
    /// <summary>wysokość bioder nad stopami w pozie siedzącej albo leżącej, w jednostkach świata (siedzisko − to = ziemia pod postacią)</summary>
    public static float BiodraNadStopami(BraxOsoba o, bool lezy)
    {
        var c = o.cialo; if (!c) return .5f; var r = BraxRuchy.R(c.model, lezy ? "Lezak" : "Siedzi"); float h = r != null ? r.h[0].y : -.45f; return (c.biodra0.y + h * c.biodraY) * c.Skala - (lezy ? .10f : .075f) * o.wzrost * o.K;
    }

    public static void Zacznij(BraxOsoba o)
    {
        if (o.co == "siatka") { o.stan = BraxOsoba.Stan.Zajeta; return; }
        o.Zmiana = 0f; if (T.TryGetValue(o.co, out var z) && z.rekwizyt != null) BraxRekwizyty.Daj(o, z.rekwizyt, z.siedzi && !o.Siedzaca && z.rekwizyt == "kubek");
        if (o.co == "opala" || o.co == "leniuchuje") if (!o.Siedzaca) BraxRekwizyty.Recznik(o);
        Dalej(o);
    }
    public static void Czekaj(BraxOsoba o) { if (o.Widoczna && !o.Idzie) o.cialo.Graj(Postawa(o), .3f); }

    static void Dalej(BraxOsoba o)
    {
        if (!o.cialo) return; if (o.Siedzaca && o.miejsce.siedzenia.Length > 0 && (o.co == "opala" || o.co == "leniuchuje")) { o.cialo.Graj(Kobieta(o) ? "LezakK" : "Lezak", .5f); o.Zmiana = 60f; return; }
        if (o.para) { if (o.co == "sparing") Sparing(o); else Rozmowa(o); return; }
        if (!T.TryGetValue(o.co, out var z)) { o.cialo.Graj(Postawa(o), .3f); o.Zmiana = 10f; return; }
        if (o.rola == "pracownik" && (o.co == "praca_kasa" || o.co == "praca_sprzedaz")) { string rp = BraxPracaMM.Ruch(o); o.cialo.Graj(rp, .45f, 1f, false, 0f); o.Zmiana = BraxPracaMM.Czas(o, rp); o.Krok++; return; }
        // brak wolnego krzesła: stoi z kubkiem zamiast siedzieć w powietrzu
        string r = Dla(o, z.ruchy[(o.Ziarno + o.Krok) % z.ruchy.Length]); if (z.siedzi && !o.Siedzaca && r.StartsWith("Siedzi")) r = o.Krok % 2 == 0 && z.rekwizyt != null ? "Pije" : Postawa(o); if (z.siedzi && o.Siedzaca && !r.StartsWith("Siedzi")) r = r == "Pije" ? "SiedziPije" : r == "Laptop" || r == "BiurkoTelefon" ? "Siedzi" : "SiedziMowi";
        if (o.co == "tanczy" && Kobieta(o) && r == "TanczyHouse") r = "Tanczy1"; if (o.co == "je" && r == "Siedzi") r = Kobieta(o) ? "SiedziJeK" : "SiedziJe"; if (BraxRuchy.R(r) == null) r = o.co == "tanczy" ? "Tanczy1" : "Siedzi";
        o.cialo.Graj(r, .4f, 1f, false, o.Ziarno % 13 / 13f); o.Zmiana = z.od + (z.@do - z.od) * ((o.Ziarno * 7 + o.Krok * 5) % 11) / 11f; o.Krok++;
    }

    public static void Tick(BraxOsoba o, float dt)
    {
        if (o.co == "siatka") return;                                                  // prowadzi BraxPlazaMM
        if (o.co == "plywa") return;
        if (o.para && !o.para.Idzie) { o.Zmiana -= dt; if (o.Zmiana <= 0f) { if (o.co == "sparing") Sparing(o); else Rozmowa(o); } return; }
        o.Zmiana -= dt; if (!T.TryGetValue(o.co, out var z)) return;
        if (z.kwestie != null && o.Widoczna) { o.kwestiaZa -= dt; if (o.kwestiaZa <= 0f) { o.kwestiaZa = z.coIle * (.7f + (o.Ziarno + o.Krok) % 7 * .1f); if (o.z.OdlKamery(o.transform.position) < 20f && !o.Mowi) o.Powiedz(o.miejsce != null && o.miejsce.nazwa == "SALON" ? "salon" : o.rola == "pracownik" && BraxGlosy.Ma("p_" + o.warunek) ? "p_" + o.warunek : z.kwestie); } }
        if (o.Zmiana > 0f) return;
        // zmiana punktu: spacer i bieg idą dalej od razu, zakupy i patrol po obejrzeniu
        if (z.skok > 0 && !o.Siedzaca && o.miejsce != null && o.miejsce.punkty.Length > 1 && (o.Krok % 3 == 2 || o.co == "spacer" || o.co == "biega")) { o.NastepnyPunkt(z.skok * (o.Ziarno % 2 == 0 ? 1 : -1), z.tempo); return; }
        Dalej(o);
    }

    // rozmowa: na zmianę mówi i słucha, patrząc rozmówcy w oczy
    static void Rozmowa(BraxOsoba o)
    {
        var p = o.para; o.PatrzW(p.transform.position); o.cialo.patrz = p.Glowa; o.cialo.maPatrzec = true; bool prowadzi = string.CompareOrdinal(o.id, p.id) < 0; if (!prowadzi) { if (!o.Mowi && o.Zmiana <= 0f) { o.cialo.Graj(Postawa(o), .35f); o.Zmiana = .5f; } return; }
        var r = BraxGlosy.Rozmowa(o.Ziarno + BraxZycie.Dzien * 5 + (int)(BraxZycie.Godzina * 2f)); if (r == null) return; int i = o.Krok % (r.Count + 3); if (i >= r.Count) { o.cialo.Graj(Postawa(o), .4f); p.cialo.Graj(Postawa(p), .4f); o.Zmiana = 6f; o.Krok++; return; }
        var kto = i % 2 == 0 ? o : p; var drugi = i % 2 == 0 ? p : o; if (kto.Widoczna) kto.cialo.Graj(Dla(kto, kto.rola == "zadymiarz" ? "MowiTwardo" : i % 4 < 2 ? "Mowi1" : "Mowi2"), .3f, 1f, false, i * .17f % 1f); if (drugi.Widoczna) drugi.cialo.Graj(Postawa(drugi), .35f);
        float t = kto.Mow(r[i]); o.Zmiana = t + .45f; p.Zmiana = t + .5f; o.Krok++;
    }
    // trening w parach, bez nokautów: jeden bije, drugi blokuje albo schodzi
    static void Sparing(BraxOsoba o)
    {
        var p = o.para; o.PatrzW(p.transform.position); p.PatrzW(o.transform.position); if (string.CompareOrdinal(o.id, p.id) > 0) { o.Zmiana = .4f; return; } int k = o.Krok++; bool ja = k % 2 == 0; var a = ja ? o : p; var b = ja ? p : o; if (!a.Widoczna || !b.Widoczna) { o.Zmiana = 1f; return; }
        if (k % 5 == 4) { a.cialo.Graj("Garda", .25f); b.cialo.Graj("Garda2", .25f); o.Zmiana = 1.6f + k % 3 * .5f; return; }
        var c = BraxCiosy.Lista[(o.Ziarno + k * 3) % 5]; a.cialo.Graj(c.ruch, .1f, c.tempo * .85f, true); b.cialo.Graj(k % 3 == 0 ? "Unik" : k % 3 == 1 ? "Blok" : "Blok2", .12f, 1.3f, true); BraxGlosy.Zagraj(BraxGlosy.Blok, (a.Glowa + b.Glowa) * .5f, .5f, .9f + k % 4 * .07f, 18f); o.Zmiana = c.Koniec / .85f + .25f;
    }
}

/// <summary>Proste rekwizyty w dłoni i ręcznik na piasku. Kształty z kodu, jedna siatka i materiał na rodzaj.</summary>
public static class BraxRekwizyty
{
    static readonly Dictionary<BraxOsoba, GameObject> maja = new Dictionary<BraxOsoba, GameObject>(); static readonly Dictionary<BraxOsoba, GameObject> reczniki = new Dictionary<BraxOsoba, GameObject>(); static readonly Dictionary<string, Material> mat = new Dictionary<string, Material>();
    public static Material wzor;                           // z montażu (BraxPojazdyMM.wzor): Shader.Find nie widzi nieużywanych shaderów
    static Material M(string n, Color c, float gl)
    {
        if (mat.TryGetValue(n, out var m) && m) return m; m = new Material(wzor) { name = "Życie | " + n, color = c }; if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gl); m.mainTexture = null; mat[n] = m; return m;
    }
    static GameObject Bryla(PrimitiveType t, Transform r, Vector3 p, Vector3 s, Material m) { var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(r, false); g.transform.localPosition = p; g.transform.localScale = s; g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
    public static void Daj(BraxOsoba o, string co, bool stoi)
    {
        if (!wzor || maja.ContainsKey(o)) return; var g = new GameObject("rekwizyt " + co); g.transform.SetParent(o.transform, false); var t = g.transform; float k = o.K;
        if (co == "kubek") { Bryla(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(.075f, .055f, .075f) * k, M("kubek", new Color(.92f, .9f, .86f), .3f)); Bryla(PrimitiveType.Cylinder, t, Vector3.up * .057f * k, new Vector3(.079f, .006f, .079f) * k, M("wieczko", new Color(.12f, .1f, .09f), .4f)); }
        else if (co == "kufel") { Bryla(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(.08f, .07f, .08f) * k, M("piwo", new Color(.86f, .55f, .1f), .7f)); Bryla(PrimitiveType.Cylinder, t, Vector3.up * .078f * k, new Vector3(.082f, .012f, .082f) * k, M("piana", new Color(.96f, .94f, .88f), .1f)); }
        else if (co == "telefon") Bryla(PrimitiveType.Cube, t, Vector3.zero, new Vector3(.074f, .15f, .009f) * k, M("telefon", new Color(.03f, .03f, .035f), .8f));
        else if (co == "karton") Bryla(PrimitiveType.Cube, t, Vector3.zero, new Vector3(.38f, .28f, .3f) * k, M("karton", new Color(.62f, .46f, .3f), .05f));
        var w = g.AddComponent<BraxWDloni>(); w.osoba = o; w.oburacz = co == "karton"; w.telefon = co == "telefon"; maja[o] = g;
    }
    public static void Recznik(BraxOsoba o)
    {
        if (!wzor || reczniki.ContainsKey(o)) return; Color[] b = { new Color(.85f, .2f, .22f), new Color(.12f, .4f, .75f), new Color(.95f, .75f, .15f), new Color(.1f, .6f, .5f), new Color(.93f, .93f, .9f), new Color(.9f, .45f, .6f) }; int i = o.Ziarno % b.Length;
        var g = new GameObject("ręcznik"); float k = o.K; g.transform.SetPositionAndRotation(o.transform.position + Vector3.up * .012f * k - o.transform.forward * .1f * k, o.transform.rotation); Bryla(PrimitiveType.Cube, g.transform, Vector3.zero, new Vector3(.86f, .018f, 1.95f) * k, M("ręcznik " + i, b[i], 0f));
        for (int q = -1; q <= 1; q += 2) Bryla(PrimitiveType.Cube, g.transform, new Vector3(0f, .002f, q * .72f) * k, new Vector3(.862f, .018f, .16f) * k, M("pas " + i, Color.Lerp(b[i], Color.white, .65f), 0f)); g.transform.SetParent(o.z.transform, true); reczniki[o] = g;
    }
    public static void Zdejmij(BraxOsoba o) { if (maja.TryGetValue(o, out var g)) { if (g) Object.Destroy(g); maja.Remove(o); } if (reczniki.TryGetValue(o, out g)) { if (g) Object.Destroy(g); reczniki.Remove(o); } }
}

[DefaultExecutionOrder(5310)]
public sealed class BraxWDloni : MonoBehaviour
{
    public BraxOsoba osoba; public bool oburacz, telefon; Renderer[] r;
    void Start() { r = GetComponentsInChildren<Renderer>(); }
    void LateUpdate()
    {
        bool v = osoba && osoba.Widoczna && osoba.cialo; if (r != null) foreach (var q in r) if (q.enabled != v) q.enabled = v; if (!v) return;
        var p = osoba.cialo.Dlon(true); var l = osoba.cialo.Dlon(false); if (!p || !l) return; float k = osoba.K; var f = osoba.transform.forward;
        if (oburacz) { transform.SetPositionAndRotation((p.position + l.position) * .5f + f * .14f * k, osoba.transform.rotation); return; }
        var dl = (p.position - p.parent.position).normalized; var poz = p.position + dl * .085f * k; if (telefon) { var g = osoba.cialo.GlowaPoz; transform.SetPositionAndRotation(poz, Quaternion.LookRotation((g - poz).normalized, Vector3.up)); } else transform.SetPositionAndRotation(poz + f * .03f * k, Quaternion.identity);
    }
}
#endif

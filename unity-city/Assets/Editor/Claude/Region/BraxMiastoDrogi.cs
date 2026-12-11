// MIASTO R1 — porządek dróg na całej scenie miasta (7.12.2026, uwagi właściciela z gry, APK a4ba703):
//   „Drogi jezdne do samochodów zrób najlepiej z asfaltu. Wszystkie.” · „Asfalt ma być czarny, prawdziwy asfalt.”
//   „miasto R1, jak się łączy z osiedlem, to ma być cały czas ciąg tego samego asfaltu, a nie jakieś inne”
//   „Pasy wszystkie na drogach kolizję… posprawdzaj wszędzie, czy nie ma blokad na drogach”
// Jeden przebieg po gotowej scenie (przed kontrolami i podziałem na kwadraty):
//   1) każdy materiał jezdni (nazwa z „asfalt” / „asphalt” / „jezdni”), poza wyjątkami (linie wypalone w teksturze, czerwony asfalt
//      rowerowy, chodniki, boiska, fawela) → JEDEN wspólny materiał „R1: asfalt jezdni” — skan Poly Haven clean_asphalt, 2,1 j. na
//      powtórzenie (UV jezdni w metrach), barwa skanu bez rozjaśniania (ciemnografitowy asfalt), matowy;
//   2) cienkie obiekty farby drogowej (pasy, zebry, linie, strzałki; wysokość < 4,5 cm) bez kolizji — jezdnia pod spodem ma własną;
//   3) raport: ile podmienionych, jakie materiały zostały (do kontroli w logu), ile kolizji farby zdjętych, lista nazw.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BraxMiastoDrogi
{
    static readonly string[] Jezdnia = { "asfalt", "asphalt", "jezdni" };
    static readonly string[] BezZmian = { "lini", "czerwon", "rower", "chodnik", "boisk", "kort", "bieżn", "biezn", "fawela", "brudny", "spękany",
                                          "kostka_jezdnia", "farba", "paint", "ziemi", "tunel", "guma", "rubber", "sala", "mata", "podłog", "podlog" };
    static readonly string[] Farba = { "farba", "paint", "pasy", "pas ", "zebr", "lini", "oznakow", "strzał", "strzal", "przejści", "przejsci" };

    static readonly string[] Nawierzchnia = { "ulica", "droga", "chodnik", "teren", "plac", "parking", "trawnik", "kostka", "bruk", "płyt", "plyt", "most" };

    static Material wspolny;
    // 7.12 17:23 i 23:44 (właściciel: „asfalt… czarny… normalnie wszędzie”): średnia skanu × barwa = 0,27 sRGB (ciemnografitowy);
    // skan clean_asphalt ma sam ok. 0,27, więc barwa ≈ 1 — ten sam asfalt co ulica główna Miasta B, gwarantowanie czarny
    public const float PrzyciemnijDo = .27f;

    internal static Material Wspolny()
    {
        if (wspolny) return wspolny;
        // 7.12 23:31 (właściciel: „asfaltu wszędzie… taki jak w mieście R1 na początku”): ten sam asfalt co ulica główna Miasta B
        // (BraxRegionMiastoB.Materialy: clean_asphalt, kafel 2,1, barwa skanu bez przyciemniania) — wszędzie jednakowy
        try { wspolny = BraxCityArchitecture.SurfaceTexture("R1: asfalt jezdni (jak ulica główna Miasta B)", "clean_asphalt", "clean_asphalt_diff_2k.jpg", 2.1f); }
        catch (Exception) { wspolny = null; }
        if (!wspolny && BraxRegion.HasTexture("clean_asphalt"))
        {
            try { wspolny = BraxRegion.Pbr("R1: asfalt jezdni", 2.1f, null, "clean_asphalt"); }
            catch (Exception ex) { BraxRegion.Note("R1: brak pełnego skanu asfaltu — " + ex.Message); }
        }
        if (!wspolny)
        {
            BraxRegion.Note("R1: niedostępny clean_asphalt — wspólny zapasowy asphalt_04 w całej sieci");
            try { wspolny = BraxRegionMeble.Tex("R1: asfalt jezdni (jak ulica główna Miasta B)", 3.0f, new Color(.55f, .55f, .55f), .92f, "asphalt_04"); }
            catch (Exception) { wspolny = null; }
        }
        if (wspolny && wspolny.HasProperty("_Roughness")) wspolny.SetFloat("_Roughness", Mathf.Max(.8f, wspolny.GetFloat("_Roughness")));
        // „asfalt ma być czarny”: barwa materiału tak, żeby średnia skanu × barwa = 0,27 sRGB (ok. 69/255, ciemnografitowy asfalt
        // na zdjęciach), niezależnie od jasności pliku (na zrzutach z gry jezdnie wychodziły jasnoszare, „lawendowe”)
        if (wspolny && PrzyciemnijDo > 0f)
        {
            float sr = SredniaSrgb(wspolny.mainTexture), k = sr > .02f ? Mathf.Clamp(PrzyciemnijDo / sr, .25f, 1.5f) : 1f;
            var c = new Color(k, k, k * 1.01f, 1f);
            if (wspolny.HasProperty("_Color")) wspolny.SetColor("_Color", c);
            if (wspolny.HasProperty("_BaseColor")) wspolny.SetColor("_BaseColor", c);
            Debug.Log("BRAXHORN_DROGI_R1 asfalt: średnia skanu sRGB " + sr.ToString("F3") + " → barwa " + k.ToString("F3"));
            EditorUtility.SetDirty(wspolny);
        }
        if (wspolny && (!wspolny.GetTexture("_BumpMap") || !wspolny.GetTexture("_ARM")))
            BraxRegion.Note("R1: sprawdź asfalt w scenie — brak normalnej lub mapy szorstkości");
        return wspolny;
    }

    static float SredniaSrgb(Texture t)
    {
        try
        {
            string sc = t ? AssetDatabase.GetAssetPath(t) : null;
            if (string.IsNullOrEmpty(sc) || !System.IO.File.Exists(sc)) return 0f;
            var tx = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tx.LoadImage(System.IO.File.ReadAllBytes(sc))) { UnityEngine.Object.DestroyImmediate(tx); return 0f; }
            var px = tx.GetPixels32(); double suma = 0; int n = 0;
            for (int i = 0; i < px.Length; i += 97) { suma += (.2126 * px[i].r + .7152 * px[i].g + .0722 * px[i].b) / 255.0; n++; }
            UnityEngine.Object.DestroyImmediate(tx);
            return n > 0 ? (float)(suma / n) : 0f;
        }
        catch (Exception) { return 0f; }
    }

    static bool Zawiera(string s, string[] slowa) { foreach (var w in slowa) if (s.Contains(w)) return true; return false; }

    public static void Zastosuj(Scene scene)
    {
        var mat = Wspolny();
        int podmienione = 0, rendererow = 0, kolizjeFarby = 0;
        var zostaly = new Dictionary<string, int>(); var nazwyFarby = new Dictionary<string, int>();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var ms = r.sharedMaterials; bool zm = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    var m = ms[i]; if (!m || m == mat) continue;
                    string n = m.name.ToLowerInvariant();
                    if (!Zawiera(n, Jezdnia)) continue;
                    if (Zawiera(n, BezZmian) || !mat) { zostaly[m.name] = (zostaly.TryGetValue(m.name, out var k) ? k : 0) + 1; continue; }
                    ms[i] = mat; zm = true; podmienione++;
                }
                if (zm) { r.sharedMaterials = ms; rendererow++; }
            }
            foreach (var c in root.GetComponentsInChildren<Collider>(true))
            {
                if (!c || c.isTrigger) continue;
                var b = c.bounds; if (b.size.y >= .045f || b.size.x < .05f && b.size.z < .05f) continue;
                string n = c.gameObject.name.ToLowerInvariant();
                var r = c.GetComponent<Renderer>();
                if (r && r.sharedMaterial) n += " " + r.sharedMaterial.name.ToLowerInvariant();
                // nawierzchnia (płaska siatka jezdni, chodnika, terenu — także „asfalt z liniami w teksturze”) zostaje z kolizją
                if (!Zawiera(n, Farba) || Zawiera(n, Jezdnia) || Zawiera(n, Nawierzchnia)) continue;
                nazwyFarby[c.gameObject.name] = (nazwyFarby.TryGetValue(c.gameObject.name, out var k) ? k : 0) + 1;
                UnityEngine.Object.DestroyImmediate(c); kolizjeFarby++;
            }
        }
        Debug.Log("BRAXHORN_DROGI_R1 asfalt wspólny=" + (mat ? mat.name : "BRAK (DO POPRAWKI)") + " podmienionych slotów " + podmienione + " w " + rendererow +
                  " rendererach; kolizje farby zdjęte " + kolizjeFarby + " (" + string.Join(", ", nazwyFarby.OrderByDescending(p => p.Value).Take(15).Select(p => p.Key + " ×" + p.Value)) + ")");
        Debug.Log("BRAXHORN_DROGI_R1 materiały „asfalt/jezdnia” bez zmiany (wyjątki — do kontroli): " +
                  string.Join(", ", zostaly.OrderByDescending(p => p.Value).Take(25).Select(p => p.Key + " ×" + p.Value)));
    }
}

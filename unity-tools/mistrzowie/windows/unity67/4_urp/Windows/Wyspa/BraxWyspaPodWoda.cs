// WIDOK POD WODĄ NA WYSPIE (właściciel 27.12.2026, 00:22: „to jest pod wodą, nie? Strasznie”; 05:20: „tu nie ma wody w ogóle”).
// Kamera pod lustrem morza albo jeziora wyspy: mgła sceny staje się wodą (jej kolor, gęsta, dno i pale znikają w niej z odległością, 20–30 m widoczności),
// tło kamery ma kolor wody zamiast nieba, na ekranie leży lekka zasłona jak w basenach miasta. Głębiej i nocą woda ciemnieje. Po wynurzeniu wszystko wraca.
// Ten sam sposób co w mieście (BraxChampionsPodWoda), tylko bez stref: na wyspie lustro podaje BraxWyspaGra.Woda.
using UnityEngine;

[DefaultExecutionOrder(9000)]      // po niebie, które co klatkę ustawia kolor i gęstość mgły
public sealed class BraxWyspaPodWoda : MonoBehaviour
{
    public static bool Pod { get; private set; }
    static readonly int IdPod = Shader.PropertyToID("_BraxKamPodWoda"); static readonly Color Woda = new Color(.05f, .30f, .36f);
    bool byl, fogByl; FogMode fogTryb; CameraClearFlags clear; Color tlo; Camera kam; GameObject zaslona; Material ekran;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Zacznij() { var g = new GameObject("Wyspa | widok pod wodą"); DontDestroyOnLoad(g); g.AddComponent<BraxWyspaPodWoda>(); }

    void LateUpdate()
    {
        var k = Camera.main; bool pod = false; float gl = 0f;
        if (k && BraxWyspaGra.NaWyspie)
        {
            var p = k.transform.position; float tafla;
            // gracz stoi na brzegu i patrzy w górę: kamera za jego plecami nie wpada pod wodę (28.12.2026, przy obu wodospadach)
            var gr = BraxChampionsGry.Gracz; if (gr && !BraxStatekMost.WKadlubie(p) && BraxWyspaGra.Woda(p, out float ta0) && p.y < ta0 + .22f && p.y > ta0 - 6f) { var gp = gr.transform.position; bool nad = !BraxWyspaGra.Woda(gp, out float tg) || gp.y + 1.35f > tg; if (nad) { p.y = ta0 + .22f; k.transform.position = p; } }
            if (!BraxStatekMost.WKadlubie(p) && BraxWyspaGra.Woda(p, out tafla) && p.y < tafla - .06f) { var t = Terrain.activeTerrain; if (!t || t.SampleHeight(p) + t.transform.position.y < tafla) { pod = true; gl = tafla - p.y; } }
        }
        if (pod != byl || (pod && k != kam)) Przelacz(pod, k);
        Pod = pod; Shader.SetGlobalFloat(IdPod, pod ? 1f : 0f); if (!pod) return;
        float h = Natura.Godzina, dzien = h > 7f && h < 18.5f ? 1f : h > 5.5f && h < 20.2f ? .5f : .16f; var c = Woda * (dzien * Mathf.Lerp(1f, .55f, Mathf.Clamp01(gl / 12f))); c.a = 1f;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = c; RenderSettings.fogDensity = Mathf.Lerp(.035f, .06f, Mathf.Clamp01(gl / 8f)); if (kam) kam.backgroundColor = c;
    }

    void Przelacz(bool w, Camera k)
    {
        if (byl) { RenderSettings.fog = fogByl; RenderSettings.fogMode = fogTryb; if (kam) { kam.clearFlags = clear; kam.backgroundColor = tlo; } if (zaslona) zaslona.SetActive(false); kam = null; }
        byl = w; if (!w) return;
        fogByl = RenderSettings.fog; fogTryb = RenderSettings.fogMode; kam = k; if (k) { clear = k.clearFlags; tlo = k.backgroundColor; k.clearFlags = CameraClearFlags.SolidColor; }
        if (!ekran) { var sh = Shader.Find("Braxhorn/ChampionsPodWodaEkran"); if (sh) { ekran = new Material(sh) { name = "pod wodą (wyspa)" }; foreach (var n in new[] { "_Top", "_Bottom" }) if (ekran.HasProperty(n)) { var c = ekran.GetColor(n); c.a *= .5f; ekran.SetColor(n, c); } } }
        if (ekran && k) { if (!zaslona || zaslona.transform.parent != k.transform) Zaslona(k); zaslona.SetActive(true); }
    }

    // prostokąt rysowany przez swój shader prosto na ekranie, niezależnie od kąta widzenia kamery
    void Zaslona(Camera k)
    {
        if (zaslona) Destroy(zaslona); zaslona = new GameObject("pod wodą: zasłona ekranu"); zaslona.transform.SetParent(k.transform, false);
        var m = new Mesh { name = "pod wodą" }; m.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(1, -1, 0) }; m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
        zaslona.AddComponent<MeshFilter>().sharedMesh = m; var r = zaslona.AddComponent<MeshRenderer>(); r.sharedMaterial = ekran; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
    }

    void OnDisable() { if (byl) Przelacz(false, null); Pod = false; }
}

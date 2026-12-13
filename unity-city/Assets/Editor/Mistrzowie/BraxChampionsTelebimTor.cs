using UnityEditor;
using UnityEngine;
using T = BraxChampionsTorKladow;
using KL = BraxChampionsKlubKladow;
using W = BraxWnetrzaKit;

/// <summary>THE QUAD TRACK'S LIVE SCREENS AND ITS TV CAMERAS (owner 9.12.2026 13:24-13:26: the old pixel race board gone - "Kamery
/// ustawimy na torze i będzie można oglądać przejazd tam ... Widzowie będą mogli patrzeć ... na bieżąco trasę", "Tak samo start
/// będzie pokazywać ta tablica", "Dobry pomysł"; "mamy ten taras u góry, tam też ... coś dać, żeby można było oglądać ... żeby nie
/// było za ciężko na telefon, ale zrób jak najlepiej"). The race board's 10 x 5 m screen in the infield becomes the big screen
/// (its frame and legs as they were), a 2 x 1 m outdoor screen hangs under the VIP terrace's pergola facing its lounges; both
/// show one live picture (BraxChampionsTelebim). Seven broadcast cameras on galvanised poles beside the track - before the start
/// gate looking at it, by the big tables, inside the field's two hairpins, in the woods by the mud pit and the rollers and by
/// the woods' hairpin - each a graphite body with its lens, hood, viewfinder and red tally lamp on a pan-and-tilt head that
/// turns after the rider (its own mesh, not static); the Camera on the head, never on (rendered by hand).</summary>
public static class BraxChampionsTelebimTor
{
    static float K => BraxClaudeOsiedle.K;
    public const float Slup = 4f, Ramka = 7f;
    /// <summary>The cameras: the pole's foot (x, z), the point its rest view looks at (x, z, metres over the ground there).</summary>
    public static readonly (string nazwa, float x, float z, float cx, float cz, float ch)[] Kamery =
    {
        ("start", -92f, 902.5f, -71f, 915f, 1.2f),                       // before the gate, the infield side: the riders coming at it
        ("duży stół", -108f, 716.5f, -110f, 700f, 2.5f),                // the big table-top on the field's first band
        ("nawrót na polu, wschód", -74f, 721f, -46f, 721f, 1f),         // inside the field's east hairpin
        ("nawrót na polu, zachód", -236f, 763f, -258f, 763f, 1f),      // inside the field's west hairpin
        ("las: błoto i fale", -381f, 723.5f, -390f, 714f, 1f),         // the woods' foot: the mud pit, the rollers out of the woods
        ("las: nawrót", -468f, 880f, -486f, 880f, 1f),                 // inside the woods' hairpin on the hill
        ("ostatni duży stół", -160f, 879f, -154f, 868f, 2.5f),        // the last big table before the finish
    };
    public static int Kamer;

    public static BraxChampionsTelebim Zbuduj(Transform g, BraxChampionsMeshBatch b, BraxChampionsWyscig w, Renderer telebim)
    {
        var t = new GameObject("TOR DO KŁADÓW | telebim na żywo (kamery toru)").AddComponent<BraxChampionsTelebim>();
        t.transform.SetParent(g, false);
        var kamery = new Camera[Kamery.Length]; Kamer = 0;
        for (int i = 0; i < Kamery.Length; i++)
        {
            var k = Kamery[i];
            float y = T.Grunt(k.x, k.z), yg = y + Slup;
            // the pole: a galvanised tube on its base plate (static, with the track's details)
            b.Box(T.czern, new Vector3(k.x, y + .015f, k.z), new Vector3(.4f, .03f, .4f));
            b.Cylinder(T.stal, new Vector3(k.x, y, k.z), .05f, Slup - .1f, 10);
            W.Kolizja(new Vector3(k.x, y + Slup * .5f, k.z) * K, new Vector3(.12f, Slup, .12f) * K, Quaternion.identity);
            // the head: its own mesh about the pan-and-tilt (turned by the screen's director)
            var glowa = new GameObject("TOR DO KŁADÓW | kamera TV: " + k.nazwa).transform; glowa.SetParent(g, false);
            glowa.localPosition = new Vector3(k.x, yg, k.z) * K;
            var cel = new Vector3(k.cx, T.Grunt(k.cx, k.cz) + k.ch, k.cz);
            glowa.localRotation = Quaternion.LookRotation((cel - new Vector3(k.x, yg, k.z)).normalized, Vector3.up);
            var bb = new BraxChampionsMeshBatch();
            bb.Box(T.czern, new Vector3(0f, -.09f, -.02f), new Vector3(.14f, .14f, .14f));                // the pan-and-tilt
            bb.RoundedBox(T.czern, new Vector3(0f, .06f, .02f), new Vector3(.24f, .22f, .46f), .035f, 4);  // the body
            bb.Cylinder(T.czern, new Vector3(0f, .06f, .25f), .07f, .22f, 20, Quaternion.FromToRotation(Vector3.up, Vector3.forward), true, true);   // the lens
            bb.Cylinder(T.stal, new Vector3(0f, .06f, .33f), .074f, .025f, 20, Quaternion.FromToRotation(Vector3.up, Vector3.forward), false, false);  // its focus ring
            bb.Box(T.czern, new Vector3(0f, .06f, .5f), new Vector3(.2f, .16f, .06f));                     // its hood
            bb.RoundedBox(T.czern, new Vector3(-.08f, .22f, -.1f), new Vector3(.1f, .1f, .16f), .02f, 3);  // the viewfinder
            bb.Cylinder(T.czern, new Vector3(0f, .17f, -.05f), .012f, .06f, 8);                            // the handle's posts
            bb.Cylinder(T.czern, new Vector3(0f, .23f, .12f), .012f, .2f, 8, Quaternion.FromToRotation(Vector3.up, Vector3.back), true, true);   // the carry handle
            bb.Box(T.czerwien, new Vector3(.08f, .19f, .14f), new Vector3(.04f, .03f, .04f));             // the tally lamp
            bb.Build(glowa, "kamera TV: " + k.nazwa + " | siatka", T.Folder, true, K);
            foreach (var tr in glowa.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(tr.gameObject, (StaticEditorFlags)0);
            T.Trojkaty += bb.Triangles;
            var cam = glowa.gameObject.AddComponent<Camera>();
            cam.enabled = false; cam.fieldOfView = 38f; cam.nearClipPlane = .65f * K; cam.farClipPlane = 450f * K;   // past its own lens
            cam.allowHDR = false; cam.allowMSAA = false; cam.depth = -10f;
            kamery[i] = cam; Kamer++;
        }
        var poklad = new GameObject("TOR DO KŁADÓW | kamera pokładowa").AddComponent<Camera>();
        poklad.transform.SetParent(t.transform, false);
        poklad.enabled = false; poklad.fieldOfView = 60f;
        poklad.nearClipPlane = .06f * K; poklad.farClipPlane = 350f * K;
        poklad.allowHDR = false; poklad.allowMSAA = false; poklad.depth = -10f;
        t.pokladowa = poklad;
        t.kamery = kamery; t.wyscig = w; t.ramka = Ramka * K;
        var taras = EkranTarasu(g);
        t.ekrany = new[] { telebim, taras };
        t.zasiegi = new[] { 320f * K, 40f * K };
        if (!telebim || !taras || kamery.Length != 7 || System.Array.Exists(kamery, cam => !cam))
            throw new System.InvalidOperationException("TOR_TELEBIM: wymagane są dwa ekrany i siedem kamer");
        Debug.Log("MISTRZOWIE_TOR_TELEBIM kamer=" + Kamer + " ekrany=" + (telebim ? 1 : 0) + "+" + (taras ? 1 : 0));
        return t;
    }

    /// <summary>Both screens sample the same live feed without adding scene lighting to the picture.</summary>
    static Material ekranMat;
    public static Material MaterialEkranu()
    {
        if (ekranMat) return ekranMat;
        ekranMat = BraxChampionsHarbour.Surface("tor_kladow_telebim", Color.white, .3f, 0f);
#if UNITY_EDITOR
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Mistrzowie/BraxChampionsTelebim.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader))
            throw new System.InvalidOperationException("TOR_TELEBIM: brak poprawnego shadera obrazu z kamer");
        ekranMat.shader = shader;
        ekranMat.enableInstancing = false;
        EditorUtility.SetDirty(ekranMat);
#endif
        return ekranMat;
    }

    /// <summary>The VIP terrace's screen: 2 x 1 m, under the pergola's south beam (BraxChampionsKlubKladow.Taras: the pergola
    /// from 11 m north of the hall's south wall, its roof 2.9 m over the deck), its face north to the lounges, its foot 1.75 m
    /// over the deck (the track seen under it), hung on two steel rods.</summary>
    static Renderer EkranTarasu(Transform g)
    {
        float yd = T.PaddockY + KL.TH, xm = (KL.BX0 + KL.BX1) * .5f, z = KL.HZ0 + 11f, yb = yd + 1.75f, yt = yb + 1f, x0 = xm - 1f, x1 = xm + 1f;
        var b = new BraxChampionsMeshBatch();
        b.BoxMinMax(T.czern, x0 - .03f, x1 + .03f, yb - .03f, yt + .03f, z - .04f, z + .02f);          // the screen's black body
        foreach (float sx in new[] { x0 + .3f, x1 - .3f }) b.Cylinder(T.stal, new Vector3(sx, yt + .03f, z - .01f), .012f, yd + 2.86f - yt - .03f, 6);
        b.Build(g, "TOR DO KŁADÓW | taras VIP: ekran (obudowa)", T.Folder, true, K);
        var ekran = MaterialEkranu();
        var be = new BraxChampionsMeshBatch(); float zs = z + .025f;
        // seen from the north (looking south) its left is east: u 0 at x1
        be.QuadUV(ekran, new Vector3(x1, yb, zs), new Vector3(x1, yt, zs), new Vector3(x0, yt, zs), new Vector3(x0, yb, zs), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
        var te = be.Build(g, "TOR DO KŁADÓW | taras VIP: ekran na żywo", T.Folder, false, K);
        var r = te.GetComponentsInChildren<MeshRenderer>(true);
        return r.Length > 0 ? r[0] : null;
    }
}

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// MIASTO MISTRZÓW - PULS: THE CLUB'S LIGHT SHOW, THE SAME AS MIASTO R1's (owner 1.12.2026 16:57: "światełka, kula, lasery
/// na dyskotece mają być takie same jak miasto R1. Tak samo mają mrugać. Tam jest zajebiście zrobione.").
/// It is R1's club NOVA (Assets/Editor/Claude/Region/BraxMiastoNova.cs, its "efekty") rebuilt here part for part and driven
/// by the very same runtime component, BraxNovaEfekty (Assets/Claude/Runtime) with its BraxStrob - so it turns, sweeps,
/// changes colour and blinks by the same code, at the same 124 beats a minute, only while the player is near:
///   - the mirror ball: the game's model (Assets/Source/Claude/Nova/disco_ball.glb, CC BY WwWuengy) on a pivot the
///     component turns; 56 sparks on its face (shader Braxhorn/NovaIskry); 260 spots thrown on the hall's walls, floor
///     and ceiling that travel with the ball (Braxhorn/NovaKropki); a white pin-spot beam on it;
///   - four lasers: the game's fixture (laser_light.glb, CC BY JanoschR) and a fan of seven beams each
///     (Braxhorn/WnetrzaPromien) that the component sweeps and nods;
///   - six moving heads: a yoke and a head, each with its beam, drawing figures of eight;
///   - the hall's coloured lamps, whose colour the component changes on the beat.
/// Sizes follow this hall (36 x 25.5 m of floor, a truss ring 16.5 m at +12.8 m), the counts and the look are R1's.
/// Kept out of the preview project (it has a stub): nothing here is drawn by the preview.
/// </summary>
public static class BraxChampionsPulsEfekty
{
    const string Dir = "Assets/PlayableGenerated/Mistrzowie/PulsEfekty";
    const string Nova = "Assets/Source/Claude/Nova/";
    public static int Laserow, Glowic, Swiatel, Iskier, Plamek;
    public static bool Kula;

    static T Zapisz<T>(T nowy, string plik) where T : UnityEngine.Object
    {
        if (!AssetDatabase.IsValidFolder(Dir)) { System.IO.Directory.CreateDirectory(Dir); AssetDatabase.ImportAsset(Dir); }
        string path = Dir + "/" + plik;
        var stary = AssetDatabase.LoadAssetAtPath<T>(path);
        if (stary) { EditorUtility.CopySerialized(nowy, stary); UnityEngine.Object.DestroyImmediate(nowy); EditorUtility.SetDirty(stary); return stary; }
        AssetDatabase.CreateAsset(nowy, path); return nowy;
    }

    static Material Mat(string shader, string nazwa, Action<Material> ustaw)
    {
        var sh = Shader.Find(shader);
        if (!sh) { BraxBuildQuality.Warn("DO POPRAWKI PULS_EFEKTY_SHADER: " + shader); return null; }
        var m = new Material(sh) { name = "PULS efekty: " + nazwa };
        ustaw?.Invoke(m);
        return Zapisz(m, nazwa + ".mat");
    }

    static GameObject Obiekt(Transform rodzic, string nazwa, Mesh mesh, Material m)
    {
        var o = new GameObject(nazwa); o.transform.SetParent(rodzic, false);
        o.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        return o;
    }

    sealed class Siatka
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int i = 0; i < 4; i++) n.Add(normal);
            uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k); t.Add(k + 2); t.Add(k + 3);
        }
        public void Box(Vector3 c, Vector3 s)
        {
            Vector3 h = s * .5f;
            var osie = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (int a = 0; a < 3; a++)
                foreach (float znak in new[] { -1f, 1f })
                {
                    Vector3 nn = osie[a] * znak, u = osie[(a + 1) % 3], w = osie[(a + 2) % 3];
                    Vector3 o = c + Vector3.Scale(nn, h), du = Vector3.Scale(u, h), dw = Vector3.Scale(w, h);
                    if (znak > 0f) Quad(o - du - dw, o + du - dw, o + du + dw, o - du + dw, nn, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    else Quad(o - du - dw, o - du + dw, o + du + dw, o + du - dw, nn, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
        }
        public Mesh Zbuduj(string nazwa)
        {
            var m = new Mesh { name = nazwa };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>A fan of beams (each two crossed strips, uv.y along it) from p towards dir, `rozp` degrees wide - R1's
    /// Promienie. Returns the parent the component turns.</summary>
    static Transform Promienie(Transform rodzic, string nazwa, Vector3 p, Vector3 dir, float rozp, int ile, float dl, float w0, float w1, Material m, string plik)
    {
        var g = new GameObject(nazwa).transform; g.SetParent(rodzic, false); g.position = p;
        g.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > .95f ? Vector3.forward : Vector3.up);
        var s = new Siatka();
        for (int i = 0; i < ile; i++)
        {
            float a = ile == 1 ? 0f : Mathf.Lerp(-rozp * .5f, rozp * .5f, i / (float)(ile - 1));
            var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            foreach (var bok in new[] { Vector3.Cross(Vector3.up, d).normalized, Vector3.up })
                s.Quad(-bok * w0, bok * w0, d * dl + bok * w1, d * dl - bok * w1, Vector3.Cross(bok, d), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
        }
        if (m) Obiekt(g, nazwa + " (siatka)", Zapisz(s.Zbuduj("PULS " + nazwa), plik + ".asset"), m);
        return g;
    }

    static GameObject Model(Transform rodzic, string plik, string nazwa, Vector3 srodek, float szer)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Nova + plik);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI PULS_EFEKTY_MODEL: " + plik); return null; }
        var o = (GameObject)UnityEngine.Object.Instantiate(src, rodzic, true); o.name = nazwa;
        o.transform.position = Vector3.zero; o.transform.rotation = src.transform.localRotation; o.transform.localScale = src.transform.localScale;
        var b0 = BraxMiastoAssety.Granice(o); float w = Mathf.Max(b0.size.x, b0.size.z);
        if (w > 1e-4f) o.transform.localScale *= szer / w;
        var b1 = BraxMiastoAssety.Granice(o); o.transform.position += srodek - b1.center;
        foreach (var r in o.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        BraxMiastoAssety.Przygotuj(o, false, false);
        return o;
    }

    /// <summary>(owner 2.12 00:28 "tam taka podłoga jest świecąca, mruga ... kwadraciki ... zmieniają kolory, też mogłaby być
    /// tutaj") R1's LED DANCE FLOOR, the same as NOVA's (BraxMiastoNova: shader Braxhorn/NovaParkiet, _Moc 1.25): square tiles
    /// with dark joints, each lit its own colour by a programme that changes every 8 beats (a diagonal wave, random tiles
    /// flashing, rings from the middle) - driven by the globals that BraxNovaEfekty sets (_NovaBeat, _NovaAktywny), so it
    /// runs on the same beat as the lasers and the ball and goes dark when the player is away. srodek: the rings' middle
    /// (world); plytka: a tile's side in world units.</summary>
    public static Material ParkietLed(Vector3 srodek, float plytka)
    {
        ParkietLedow++;
        // (2.12 03:22, the owner's 00:50 "kręgi od środka chyba lepsze") PULS's own copy of the shader with the rings only
        // (Braxhorn/PulsParkiet, Assets/Mistrzowie); R1's NovaParkiet keeps its three programmes untouched
        return Mat("Braxhorn/PulsParkiet", "parkiet_led", m => { m.SetFloat("_Plytka", plytka); m.SetVector("_Srodek", new Vector4(srodek.x, srodek.z, 0f, 0f)); m.SetFloat("_Pion", 0f); m.SetFloat("_Moc", 1.25f);
                                                              m.SetColor("_Baza", new Color(.025f, .012f, .035f)); });   // (zero grey: R1's dark glass .03/.03/.04 read grey, here violet-black)
    }
    public static int ParkietLedow;

    /// <summary>All in WORLD units (the generator's nominal metres x K). kula: the ball's centre; srednica: its diameter;
    /// sala: the hall (the spots stop on its walls); lasery / glowice: the fixtures' places on the truss; cel: the middle of
    /// the dance floor; czarny: the fixtures' black material (the region's); swiatla: the hall's coloured lamps.</summary>
    public static void Zbuduj(Transform root, Vector3 kula, float srednica, Bounds sala, Vector3[] lasery, Vector3[] glowice, Vector3 cel, Material czarny, Light[] swiatla, float K)
    {
        Laserow = Glowic = Swiatel = Iskier = Plamek = 0; Kula = false;
        var efekty = new GameObject("PULS | efekty świetlne (jak NOVA w R1: BraxNovaEfekty)").transform; efekty.SetParent(root, false);
        // ---- the mirror ball
        var piv = new GameObject("Kula lustrzana (obrót)").transform; piv.SetParent(efekty, false); piv.position = kula;
        Kula = Model(piv, "disco_ball.glb", "Kula lustrzana (disco_ball - CC BY WwWuengy)", kula, srednica);
        var rng = new System.Random(77);
        var isk = new Siatka(); var uv1 = new List<Vector2>();
        for (int i = 0; i < 56; i++)
        {
            float yv = 1f - 2f * (i + .5f) / 56f, rr = Mathf.Sqrt(1f - yv * yv), th = i * 2.39996f;
            var p = new Vector3(Mathf.Cos(th) * rr, yv, Mathf.Sin(th) * rr) * (srednica * .5f + .01f * K);
            isk.Quad(p, p, p, p, Vector3.up, new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f));
            float a = (float)rng.NextDouble(), b = (float)rng.NextDouble(); for (int q = 0; q < 4; q++) uv1.Add(new Vector2(a, b));
            Iskier++;
        }
        var iskM = isk.Zbuduj("PULS iskry kuli"); iskM.SetUVs(1, uv1); iskM.bounds = new Bounds(Vector3.zero, Vector3.one * srednica * 3f);
        var iskMat = Mat("Braxhorn/NovaIskry", "iskry_kuli", m => { m.SetFloat("_Rozmiar", .28f * srednica / (.65f * K)); m.SetFloat("_Moc", 2.6f); });
        if (iskMat) Obiekt(piv, "Kula: iskry (błyski)", Zapisz(iskM, "iskry_kuli.asset"), iskMat);
        var kr = new Siatka(); var uvK = new List<Vector2>();
        for (int i = 0; i < 260; i++)
        {
            float yv = Mathf.Lerp(.55f, -.95f, (i + .5f) / 260f), rr = Mathf.Sqrt(1f - yv * yv), th = i * 2.39996f;
            var dir = new Vector3(Mathf.Cos(th) * rr, yv, Mathf.Sin(th) * rr);
            kr.Quad(kula, kula, kula, kula, dir, new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f));
            float a = (float)rng.NextDouble(), b = (float)rng.NextDouble(); for (int q = 0; q < 4; q++) uvK.Add(new Vector2(a, b));
            Plamek++;
        }
        var krM = kr.Zbuduj("PULS plamki kuli"); krM.SetUVs(1, uvK); krM.bounds = sala;
        var krMat = Mat("Braxhorn/NovaKropki", "plamki_kuli", m =>
        {
            m.SetVector("_Srodek", kula); m.SetVector("_SalaMin", new Vector4(sala.min.x, sala.min.y, sala.min.z, 0f)); m.SetVector("_SalaMax", new Vector4(sala.max.x, sala.max.y, sala.max.z, 0f));
            m.SetFloat("_Rozmiar", .02f); m.SetFloat("_Moc", 1.5f);
        });
        if (krMat) Obiekt(efekty, "Kula: plamki na ścianach (NovaKropki)", Zapisz(krM, "plamki_kuli.asset"), krMat);
        // ---- the pin-spot on the ball
        var promBialy = Mat("Braxhorn/WnetrzaPromien", "snop_bialy", m => { m.SetColor("_Tint", new Color(.9f, .9f, 1f)); m.SetFloat("_Moc", .35f); });
        if (lasery.Length > 0)
        {
            var pin = Vector3.Lerp(lasery[0], lasery[lasery.Length > 1 ? 1 : 0], .5f);
            Promienie(efekty, "Pin-spot na kulę", pin, (kula - pin).normalized, 0f, 1, (kula - pin).magnitude, .03f * K, .12f * K, promBialy, "pin_spot");
        }
        // ---- the lasers: R1's four colours, a fan of seven beams each
        var barwy = new[] { new Color(.15f, 1f, .25f), new Color(1f, .1f, .25f), new Color(.25f, .4f, 1f), new Color(1f, .15f, .9f) };
        var lista = new List<Transform>();
        for (int i = 0; i < lasery.Length; i++)
        {
            var p = lasery[i]; var kier = cel - p; kier.y = 0f; if (kier.sqrMagnitude < 1e-6f) kier = Vector3.forward;
            var pv = new GameObject("Laser " + (i + 1) + " (obrotnica)").transform; pv.SetParent(efekty, false); pv.position = p;
            pv.rotation = Quaternion.LookRotation(kier.normalized, Vector3.up) * Quaternion.Euler(18f, 0f, 0f);
            var opr = Model(pv, "laser_light.glb", "Oprawa lasera (laser_light - CC BY JanoschR)", p - Vector3.up * .15f * K, .3f * K);
            if (opr) opr.transform.rotation = pv.rotation * opr.transform.rotation;
            var col = barwy[i % barwy.Length];
            var mat = Mat("Braxhorn/WnetrzaPromien", "laser_" + i, m => { m.SetColor("_Tint", col); m.SetFloat("_Moc", 1.8f); });
            lista.Add(Promienie(pv, "Wachlarz promieni lasera " + (i + 1), p, pv.forward, 46f, 7, 26f * K, .012f * K, .05f * K, mat, "laser_wachlarz_" + i));
            Laserow++;
        }
        // ---- the moving heads: a yoke, a head, its beam down
        var snop = Mat("Braxhorn/WnetrzaPromien", "snop_glowicy", m => { m.SetColor("_Tint", new Color(.75f, .55f, 1f)); m.SetFloat("_Moc", .28f); });
        var korpus = new Siatka(); korpus.Box(new Vector3(0f, 0f, .05f) * K, new Vector3(.3f, .3f, .1f) * K); korpus.Box(new Vector3(0f, 0f, .28f) * K, new Vector3(.24f, .24f, .34f) * K);
        var korpusM = Zapisz(korpus.Zbuduj("PULS głowica ruchoma"), "glowica_korpus.asset");
        var glowy = new List<Transform>();
        for (int i = 0; i < glowice.Length; i++)
        {
            var p = glowice[i];
            var g = new GameObject("Głowica ruchoma " + (i + 1)).transform; g.SetParent(efekty, false); g.position = p;
            g.rotation = Quaternion.LookRotation(Vector3.down, p.z < kula.z ? Vector3.forward : Vector3.back);
            if (czarny) Obiekt(g, "Głowica (korpus)", korpusM, czarny);
            Promienie(g, "Snop głowicy", p + g.forward * .45f * K, g.forward, 0f, 1, Mathf.Max(1f, p.y - sala.min.y - .3f * K), .08f * K, 1.1f * K, snop, "glowica_snop_" + i);
            glowy.Add(g); Glowic++;
        }
        // ---- R1's own component drives it all
        var ef = efekty.gameObject.AddComponent<BraxNovaEfekty>();
        ef.kula = piv; ef.lasery = lista.ToArray(); ef.glowice = glowy.ToArray(); ef.swiatla = swiatla ?? new Light[0];
        ef.zasieg = Mathf.Max(sala.size.x, sala.size.z) * .5f + 30f * K;
        Swiatel = ef.swiatla.Length;
        Debug.Log("MISTRZOWIE_PULS_EFEKTY (jak NOVA w R1) kula=" + (Kula ? "disco_ball.glb" : "BRAK") + " iskier=" + Iskier + " plamek=" + Plamek + " lasery=" + Laserow +
                  " x7 promieni glowice=" + Glowic + " swiatla=" + Swiatel + " komponent=BraxNovaEfekty bpm=" + ef.bpm + " zasieg=" + ef.zasieg.ToString("F0"));
    }
}

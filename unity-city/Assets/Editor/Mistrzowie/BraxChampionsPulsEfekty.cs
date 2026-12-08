using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// MIASTO MISTRZÓW - PULS: THE CLUB'S LIGHT SHOW, THE SAME AS MIASTO R1's (owner 1.12.2026 16:57: "światełka, kula, lasery
/// na dyskotece mają być takie same jak miasto R1. Tak samo mają mrugać. Tam jest zajebiście zrobione."; 2.12 04:04 "W miasto
/// R1 na Starym Rynku na balkonie jest set. Puść go w tej dyskotece obecnie. I pamiętaj o oświetleniu, lasery i ta kula.
/// Dokładnie to samo 1:1 z miasta R1 z dyskoteki").
/// It is R1's club NOVA in its NEWEST form (branch claude/miasto-opus-20261031, BraxMiastoNova.Efekty of 10-11.11) rebuilt
/// here part for part and driven by R1's runtime code copied whole as BraxChampionsPulsSwiatla (Assets/Mistrzowie; R1's
/// files stay R1's), with its BraxStrob - so it turns, sweeps, changes colour and blinks by the same code:
///   - the mirror ball MADE FROM CODE as R1's (KulaZLusterek: 18 bands x 36 flat mirror facets with dark joints, their
///     tints from a 16 x 1 palette that is also the EMISSION map, so the ball shines and its turning shows - 12 turns a
///     minute); 56 sparks on its face (shader Braxhorn/NovaIskry); 260 spots thrown on the hall's walls, floor and ceiling
///     that travel with the ball (Braxhorn/NovaKropki); a white pin-spot beam on it;
///   - four lasers: the game's fixture (laser_light.glb, CC BY JanoschR) and a fan of seven THIN beams each
///     (Braxhorn/WnetrzaPromien) - dark but for short flashes, swept and nodded;
///   - six moving heads: a yoke and a head, each with its beam, drawing figures of eight;
///   - the BLINKERS: PAR LED cans round the truss ring (a black can in its yoke, a dark lens and before it the lit one that
///     the component switches: a colour chase, flashes on the beat, alternating) and two white STROBES over the DJ;
///   - the hall's coloured lamps, whose colour the component changes on the beat;
///   - the BEAT from the music: the set from R1's Stary Rynek balcony (the owner's encrypted pack
///     braxhorn-sklep-bydgoszcz-balkon-dj-01, staged by install_sklep_modele to Assets/Source/Prywatne/Miasto/
///     bydgoszcz_balkon_dj: a 71-minute mix, streamed, Vorbis 0.3 as R1's, and its beat map of the kick drums) - the
///     lights hit with the music; without the pack the hall's old loop and R1's fixed tempo.
/// Sizes follow this hall (36 x 25.5 m of floor, a truss ring 16.5 m at +12.8 m), the counts and the look are R1's.
/// Compiled into the preview (unity-tools/mistrzowie/puls_preview): the ball, the cans and the fixtures are drawn there;
/// what runs on Unity shaders (the beams, the sparks, the spots) and what moves or plays is not.
/// </summary>
public static class BraxChampionsPulsEfekty
{
    const string Dir = "Assets/PlayableGenerated/Mistrzowie/PulsEfekty";
    const string Nova = "Assets/Source/Claude/Nova/";
    public static int Laserow, Glowic, Swiatel, Iskier, Plamek, Lusterek, Migaczy, Strobow, UderzenSetu;
    public static bool Kula, ZSetu;
    /// <summary>The set from R1's Stary Rynek balcony (the owner's pack, see the class); its beat map; its median tempo
    /// (R1's BraxBydgoszcz.SetBalkonuBpm).</summary>
    public const string SetDj = "Assets/Source/Prywatne/Miasto/bydgoszcz_balkon_dj/chometowo_club_mix_2003_cd1.ogg";
    public const string SetDjMapa = "Assets/Source/Prywatne/Miasto/bydgoszcz_balkon_dj/uderzenia.json";
    public const float SetDjBpm = 139.7f;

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
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            int k = v.Count; v.Add(a); v.Add(b); v.Add(c);
            for (int i = 0; i < 3; i++) { n.Add(normal); uv.Add(Vector2.zero); }
            t.Add(k); t.Add(k + 1); t.Add(k + 2);
        }
        /// <summary>A cylinder from a to b (radius r, n sides, facing out), its two ends closed - R1's Rura.</summary>
        public void Walec(Vector3 a, Vector3 b, float r, int ile)
        {
            var os = (b - a).normalized; var u = Vector3.Cross(os, Mathf.Abs(os.y) > .9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(os, u);
            for (int i = 0; i < ile; i++)
            {
                float a0 = i * 2f * Mathf.PI / ile, a1 = (i + 1) * 2f * Mathf.PI / ile;
                Vector3 d0 = u * Mathf.Cos(a0) + w * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + w * Mathf.Sin(a1);
                Quad(a + d0 * r, a + d1 * r, b + d1 * r, b + d0 * r, (d0 + d1).normalized, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                Tri(b, b + d0 * r, b + d1 * r, os); Tri(a, a + d1 * r, a + d0 * r, -os);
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

    /// <summary>The set from R1's Stary Rynek balcony (owner 2.12 04:04), as R1's BraxBydgoszcz.Muzyka imports it: streamed
    /// from the file (a phone keeps no 71 minutes in RAM), Vorbis quality 0.3 (about 60 MB in the APK), loaded in the
    /// background; mapa: its kick drums' times (s) from uderzenia.json. Null without the owner's pack (no KLUCZ).</summary>
    public static AudioClip SetZBalkonu(out float[] mapa)
    {
        mapa = null; ZSetu = false; UderzenSetu = 0;
        if (!System.IO.File.Exists(SetDj)) return null;
        AssetDatabase.ImportAsset(SetDj, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(SetDj) is AudioImporter imp)
        {
            var st = imp.defaultSampleSettings;
            if (st.loadType != AudioClipLoadType.Streaming || st.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(st.quality - .3f) > .01f || !imp.loadInBackground)
            {
                st.loadType = AudioClipLoadType.Streaming; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = .3f;
                imp.defaultSampleSettings = st; imp.loadInBackground = true; imp.SaveAndReimport();
            }
        }
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SetDj);
        if (!clip) { BraxBuildQuality.Warn("DO POPRAWKI PULS_SET: " + SetDj + " się nie wczytał"); return null; }
        mapa = MapaUderzen(SetDjMapa); ZSetu = true; UderzenSetu = mapa != null ? mapa.Length : 0;
        return clip;
    }

    // ---------------------------------------------------------------- HIS MUSIC, IN TURN
    /// <summary>8.12 (owner 21:12: "Tu masz muzykę, którą musimy dać do pulsa. Wszystko ma być zapętlone, ale żeby nie leciała
    /// tylko jedna muzyka zawsze ... za każdym razem jak się wejdzie, to leci inna"; "Jak powiedzmy wejście i wyjście, przełącza
    /// muzykę. Ale jest wszystko razem zapętlone"): his tracks (the encrypted pack braxhorn-mistrzowie-puls-muzyka-20261208,
    /// staged by install_owner_media.py), each with its kick drums' map (unity-tools/mistrzowie/puls/mapa_uderzen.py).</summary>
    public const string MuzykaDir = "Assets/Source/Prywatne/Miasto/puls_muzyka/";
    public const string MuzykaLista = MuzykaDir + "lista.json";
    public static int UtworowWlasciciela;
    [Serializable] class UtworListy { public string plik, mapa, tytul; public float bpm, sekundy; }
    [Serializable] class Lista { public UtworListy[] utwory; }
    public struct Utwor { public AudioClip klip; public string tytul; public float bpm; public float[] mapa; }

    /// <summary>A long track as the balcony's set: streamed from the file (a phone keeps no hour in RAM), Vorbis 0.3, loaded
    /// in the background.</summary>
    static AudioClip Strumien(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(path) is AudioImporter imp)
        {
            var st = imp.defaultSampleSettings;
            if (st.loadType != AudioClipLoadType.Streaming || st.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(st.quality - .3f) > .01f || !imp.loadInBackground)
            {
                st.loadType = AudioClipLoadType.Streaming; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = .3f;
                imp.defaultSampleSettings = st; imp.loadInBackground = true; imp.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    /// <summary>The hall's playlist: FIRST the set from R1's balcony (owner 21:33 "set ma być pierwszy, tak jak był" - the music
    /// the hall had, the one a game starts with), then his tracks in the list's order; empty = neither pack (the caller plays
    /// the old loop).</summary>
    public static List<Utwor> Playlista()
    {
        var wynik = new List<Utwor>(); UtworowWlasciciela = 0;
        var set = SetZBalkonu(out var mapa);
        if (set) wynik.Add(new Utwor { klip = set, tytul = "DJ Kris & Pablo de Silva - Chomętowo Club Mix 2003 (CD1, set z balkonu Starego Rynku)", bpm = SetDjBpm, mapa = mapa });
        if (System.IO.File.Exists(MuzykaLista))
        {
            Lista l = null;
            try { l = JsonUtility.FromJson<Lista>(System.IO.File.ReadAllText(MuzykaLista)); }
            catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI PULS_MUZYKA_LISTA: " + ex.Message); }
            if (l != null && l.utwory != null)
                foreach (var u in l.utwory)
                {
                    if (u == null || string.IsNullOrEmpty(u.plik)) continue;
                    var klip = System.IO.File.Exists(MuzykaDir + u.plik) ? Strumien(MuzykaDir + u.plik) : null;
                    if (!klip) { BraxBuildQuality.Warn("DO POPRAWKI PULS_MUZYKA: " + MuzykaDir + u.plik + " się nie wczytał"); continue; }
                    wynik.Add(new Utwor { klip = klip, tytul = u.tytul, bpm = u.bpm > 0f ? u.bpm : SetDjBpm, mapa = MapaUderzen(MuzykaDir + u.mapa) });
                    UtworowWlasciciela++;
                }
        }
        else BraxBuildQuality.Warn("DO POPRAWKI PULS_MUZYKA: brak muzyki właściciela (" + MuzykaLista + ", paczka braxhorn-mistrzowie-puls-muzyka-20261208)");
        Debug.Log("MISTRZOWIE_PULS_PLAYLISTA utwory=" + wynik.Count + " wlasciciela=" + UtworowWlasciciela + " set_z_balkonu=" + (set ? 1 : 0) + " [" + string.Join("; ", wynik.ConvertAll(u => u.tytul + " (" + (u.klip ? u.klip.length.ToString("F0") : "?") + " s, " + u.bpm.ToString("F1") + " BPM, uderzeń " + (u.mapa != null ? u.mapa.Length : 0) + ")")) + "]");
        return wynik;
    }

    /// <summary>The kick drums' times from {"bpm":..., "uderzenia":[t0, t1, ...]} (s from the set's start) or null - R1's
    /// BraxBydgoszcz.MapaUderzen.</summary>
    public static float[] MapaUderzen(string p)
    {
        if (!System.IO.File.Exists(p)) return null;
        string j = System.IO.File.ReadAllText(p); int a = j.IndexOf("\"uderzenia\"", StringComparison.Ordinal);
        if (a < 0) return null;
        int o = j.IndexOf('[', a); if (o < 0) return null;
        int z = j.IndexOf(']', o + 1); if (z < 0) return null;
        var ci = System.Globalization.CultureInfo.InvariantCulture; var l = new List<float>();
        foreach (var s in j.Substring(o + 1, z - o - 1).Split(','))
            if (float.TryParse(s.Trim(), System.Globalization.NumberStyles.Float, ci, out float t)) l.Add(t);
        return l.Count > 1 ? l.ToArray() : null;
    }

    /// <summary>R1's mirror ball made from code (BraxMiastoNova.KulaZLusterek, 10.11: the owner's 09:26 "kula ma świecić,
    /// kurwa, się kręcić" - the model's material went matt and grey-blue in the APK, a smooth ball's turning cannot be
    /// seen): 18 bands x up to 36 facets, each a flat mirror with its own normal, 5 % of its edge a gap over the dark core;
    /// each facet's tint from a 16 x 1 palette (silver, white, pink, blue, a few dark) that is also the EMISSION map - the
    /// ball shines and its turning shows by the facets. r: its radius (world); under piv, which the component turns.</summary>
    static void KulaZLusterek(Transform piv, float r, float K)
    {
        System.IO.Directory.CreateDirectory(Dir); if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.ImportAsset(Dir);
        string png = Dir + "/puls_kula_paleta.png";
        Color[] pal =
        {
            new Color(.97f, .97f, 1f), new Color(.88f, .90f, .95f), new Color(.78f, .80f, .86f), new Color(.66f, .68f, .75f),
            new Color(1f, .86f, .96f), new Color(.84f, .92f, 1f), new Color(.95f, .95f, .9f), new Color(.55f, .57f, .64f),
            new Color(.92f, .93f, .98f), new Color(.40f, .42f, .48f), new Color(.99f, .99f, .99f), new Color(.72f, .75f, .82f),
            new Color(.90f, .80f, 1f), new Color(.30f, .31f, .36f), new Color(.85f, .87f, .92f), new Color(.98f, .92f, .86f),
        };
        if (!System.IO.File.Exists(png))
        {
            var tx = new Texture2D(16, 1, TextureFormat.RGBA32, false); tx.SetPixels(pal); tx.Apply();
            System.IO.File.WriteAllBytes(png, tx.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tx);
            AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceSynchronousImport);
        }
        if (AssetImporter.GetAtPath(png) is TextureImporter ti && (ti.mipmapEnabled || ti.filterMode != FilterMode.Point || ti.textureCompression != TextureImporterCompression.Uncompressed))
        {
            ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point; ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; ti.SaveAndReimport();
        }
        var paleta = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
        var lustra = BraxChampionsHarbour.Surface("puls_kula_lusterka", Color.white, .08f, .7f, paleta ? new Color(1.05f, 1.05f, 1.1f) : new Color(.7f, .7f, .75f));
        if (paleta) { lustra.SetTexture("_MainTex", paleta); lustra.SetTexture("_EmissionMap", paleta); EditorUtility.SetDirty(lustra); }
        var fuga = BraxChampionsHarbour.Surface("puls_kula_fuga", new Color(.05f, .05f, .06f), .6f, .3f);
        var chrom = BraxChampionsHarbour.Surface("puls_kula_chrom", new Color(.85f, .86f, .88f), .12f, 1f);
        var rng = new System.Random(4242);
        var s = new Siatka(); var core = new Siatka();
        const int pasy = 18, fasety = 36;
        Vector3 P(float th, float ph, float rr) => new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph)) * rr;
        for (int j = 0; j < pasy; j++)
        {
            float t0 = Mathf.PI * j / pasy, t1 = Mathf.PI * (j + 1) / pasy;
            int nf = Mathf.Max(6, Mathf.RoundToInt(fasety * Mathf.Sin((t0 + t1) * .5f)));   // fewer near the poles, the mirrors square
            for (int i = 0; i < nf; i++)
            {
                float p0 = 2f * Mathf.PI * i / nf, p1 = 2f * Mathf.PI * (i + 1) / nf;
                var nn = P((t0 + t1) * .5f, (p0 + p1) * .5f, 1f);
                core.Quad(P(t0, p0, r * .985f), P(t0, p1, r * .985f), P(t1, p1, r * .985f), P(t1, p0, r * .985f), nn, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                float ta = Mathf.Lerp(t0, t1, .05f), tb = Mathf.Lerp(t0, t1, .95f), pa = Mathf.Lerp(p0, p1, .05f), pb = Mathf.Lerp(p0, p1, .95f);
                var uvF = new Vector2((rng.Next(16) + .5f) / 16f, .5f);
                s.Quad(P(ta, pa, r), P(ta, pb, r), P(tb, pb, r), P(tb, pa, r), nn, uvF, uvF, uvF, uvF);
                Lusterek++;
            }
        }
        Obiekt(piv, "Kula lustrzana - lusterka (świecą)", Zapisz(s.Zbuduj("PULS kula lusterka"), "kula_lusterka.asset"), lustra);
        Obiekt(piv, "Kula lustrzana - fuga", Zapisz(core.Zbuduj("PULS kula fuga"), "kula_fuga.asset"), fuga);
        // its mount: a collar and a short rod over the ball, R1's sized to this ball (R1's is 0.65 m across; the rod up to
        // the roof: the generator's)
        float f = r / (.325f * K);
        var ch = new Siatka(); ch.Walec(Vector3.up * (r - .01f * K * f), Vector3.up * (r + .05f * K * f), .05f * K * f, 14); ch.Walec(Vector3.up * (r + .05f * K * f), Vector3.up * (r + .25f * K * f), .015f * K * f, 8);
        Obiekt(piv, "Kula lustrzana - uchwyt", Zapisz(ch.Zbuduj("PULS kula uchwyt"), "kula_uchwyt.asset"), chrom);
    }

    /// <summary>(owner 2.12 00:28 "tam taka podłoga jest świecąca, mruga ... kwadraciki ... zmieniają kolory, też mogłaby być
    /// tutaj") R1's LED DANCE FLOOR, the same as NOVA's (BraxMiastoNova: shader Braxhorn/NovaParkiet, _Moc 1.25): square tiles
    /// with dark joints, each lit its own colour by a programme that changes every 8 beats (a diagonal wave, random tiles
    /// flashing, rings from the middle) - driven by the globals that the show's component sets (_NovaBeat, _NovaAktywny:
    /// BraxChampionsPulsSwiatla, R1's BraxNovaEfekty), so it runs on the music's beat with the lasers and the ball and goes
    /// dark when the player is away. srodek: the rings' middle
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
    /// sala: the hall (the spots stop on its walls, the show runs while the player is near its middle); lasery / glowice /
    /// pary: the fixtures' places on the truss ring; stroby: the two strobes' places over the DJ; cel: the middle of the
    /// dance floor; czarny: the fixtures' black material (the region's); swiatla: the hall's coloured lamps; muzyka: the
    /// object playing the hall's music (BraxClaudeMuzyka), mapa: its beat map (null: the fixed tempo).</summary>
    public static void Zbuduj(Transform root, Vector3 kula, float srednica, Bounds sala, Vector3[] lasery, Vector3[] glowice, Vector3[] pary, Vector3[] stroby,
                              Vector3 cel, Material czarny, Light[] swiatla, GameObject muzyka, float[] mapa, float K)
    {
        Laserow = Glowic = Swiatel = Iskier = Plamek = Lusterek = Migaczy = Strobow = 0; Kula = false;
        var efekty = new GameObject("PULS | efekty świetlne (jak NOVA w R1)").transform; efekty.SetParent(root, false);
        // ---- the mirror ball: R1's, made from code (KulaZLusterek), on a pivot the component turns
        var piv = new GameObject("Kula lustrzana (obrót)").transform; piv.SetParent(efekty, false); piv.position = kula;
        KulaZLusterek(piv, srednica * .5f, K); Kula = Lusterek > 0;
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
        // ---- the lasers: R1's four colours, a fan of seven beams each - R1's newest (10.11, the owner's 10:45 "lasery - nie
        // że świeci ... tylko ewentualnie może mrugać"): thin beams at power 1.3, in the game only short flashes, swept
        // (+-38 degrees) and nodded (+-16) by the component. (owner 2.12 04:22 "Lasery krążą po całym parkiecie ... tak jak
        // jest miasto R1") R1's truss hangs 4 m over its floor, tilted 18 degrees its fans land on the far side of its dance
        // floor; this ring hangs 12.3 m up, where 18 degrees would pass over every head - so each fan is tilted to land where
        // R1's land, 6 m beyond the dance floor's middle (about 40 degrees), and is as long as the way to the floor plus a
        // fifth (R1's 12 m beam with its 0.028 m end, the spread kept)
        var barwy = new[] { new Color(.15f, 1f, .25f), new Color(1f, .1f, .25f), new Color(.25f, .4f, 1f), new Color(1f, .15f, .9f) };
        var lista = new List<Transform>();
        for (int i = 0; i < lasery.Length; i++)
        {
            var p = lasery[i]; var kier = cel - p; kier.y = 0f; if (kier.sqrMagnitude < 1e-6f) kier = Vector3.forward;
            float wys = p.y - sala.min.y, daleko = kier.magnitude + 6f * K, pochyl = Mathf.Atan2(wys, daleko) * Mathf.Rad2Deg;
            float dlLasera = Mathf.Sqrt(wys * wys + daleko * daleko) * 1.2f / K;
            var pv = new GameObject("Laser " + (i + 1) + " (obrotnica)").transform; pv.SetParent(efekty, false); pv.position = p;
            pv.rotation = Quaternion.LookRotation(kier.normalized, Vector3.up) * Quaternion.Euler(pochyl, 0f, 0f);
            var opr = Model(pv, "laser_light.glb", "Oprawa lasera (laser_light - CC BY JanoschR)", p - Vector3.up * .15f * K, .3f * K);
            if (opr) opr.transform.rotation = pv.rotation * opr.transform.rotation;
            var col = barwy[i % barwy.Length];
            var mat = Mat("Braxhorn/WnetrzaPromien", "laser_" + i, m => { m.SetColor("_Tint", col); m.SetFloat("_Moc", 1.3f); });
            lista.Add(Promienie(pv, "Wachlarz promieni lasera " + (i + 1), p, pv.forward, 46f, 7, dlLasera * K, .006f * K, .028f * dlLasera / 12f * K, mat, "laser_wachlarz_" + i));
            Laserow++;
        }
        // ---- the moving heads: a yoke, a head, its beam down
        var snop = Mat("Braxhorn/WnetrzaPromien", "snop_glowicy", m => { m.SetColor("_Tint", new Color(.75f, .55f, 1f)); m.SetFloat("_Moc", .28f); });
        var korpus = new Siatka(); korpus.Box(new Vector3(0f, 0f, .05f) * K, new Vector3(.3f, .3f, .1f) * K); korpus.Box(new Vector3(0f, 0f, .28f) * K, new Vector3(.24f, .24f, .34f) * K);
        korpus.Walec(new Vector3(0f, -.13f, .45f) * K, new Vector3(0f, -.11f, .45f) * K, .1f * K, 14);   // (R1) the lens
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
        // ---- THE BLINKERS (R1 10.11, the owner's 10:45 "światełka mrugające mają być jeszcze na dyskotece, oprócz kuli"): PAR
        // LED cans on the truss - a black can in its yoke, a dark lens and before it the lit one the component switches in
        // time (a colour chase, flashes on the beat, alternating) - and two white strobes over the DJ (three flashes on the
        // bar's last beat). R1's can (0.2 m lens, 0.22 m deep) at this hall's 1.5 x.
        var ciemna = BraxChampionsHarbour.Surface("puls_soczewka_zgaszona", new Color(.05f, .045f, .06f), .15f, .2f);
        var barwyPar = new[] { new Color(1f, .1f, .7f), new Color(.2f, .4f, 1f), new Color(.15f, 1f, .5f), new Color(1f, .55f, .1f), new Color(.65f, .2f, 1f), new Color(.1f, .95f, 1f) };
        var migacze = new List<Transform>();
        var siatki = new Dictionary<float, Mesh[]>();
        Mesh[] Puszka(float r)
        {
            if (siatki.TryGetValue(r, out var gotowe)) return gotowe;
            var c = new Siatka(); c.Walec(new Vector3(0f, 0f, -.12f) * K, new Vector3(0f, 0f, .1f) * K, (r + .03f) * K, 16);
            c.Box(new Vector3(-r - .05f, .09f, 0f) * K, new Vector3(.02f, .22f, .06f) * K); c.Box(new Vector3(r + .05f, .09f, 0f) * K, new Vector3(.02f, .22f, .06f) * K);
            c.Box(new Vector3(0f, .2f, 0f) * K, new Vector3(2f * r + .12f, .02f, .06f) * K);                 // the yoke's bridge to the clamp
            var o = new Siatka(); o.Walec(new Vector3(0f, 0f, .1f) * K, new Vector3(0f, 0f, .104f) * K, r * K, 16);
            var w = new Siatka(); w.Walec(new Vector3(0f, 0f, .106f) * K, new Vector3(0f, 0f, .11f) * K, (r - .005f) * K, 16);
            string id = Mathf.RoundToInt(r * 1000f).ToString();
            return siatki[r] = new[] { Zapisz(c.Zbuduj("PULS migacz puszka " + id), "migacz_puszka_" + id + ".asset"), Zapisz(o.Zbuduj("PULS migacz soczewka " + id), "migacz_soczewka_" + id + ".asset"),
                                        Zapisz(w.Zbuduj("PULS migacz soczewka świecąca " + id), "migacz_swieci_" + id + ".asset") };
        }
        void Migacz(Vector3 p, Vector3 doCelu, Color c, string rodzaj, float r)
        {
            var g = new GameObject("Migacz " + (migacze.Count + 1) + " (" + rodzaj + ")").transform; g.SetParent(efekty, false); g.position = p;
            g.rotation = Quaternion.LookRotation((doCelu - p).normalized, Vector3.up); g.localScale = Vector3.one * 1.5f;
            var m = Puszka(r);
            if (czarny) Obiekt(g, "Migacz: puszka", m[0], czarny);
            Obiekt(g, "Migacz: soczewka zgaszona", m[1], ciemna);
            Obiekt(g, "Migacz: soczewka świecąca", m[2], BraxChampionsHarbour.Surface("puls_migacz_" + ColorUtility.ToHtmlStringRGB(c), c, .3f, 0f, c * 3.2f));
            migacze.Add(g); Migaczy++;
        }
        for (int i = 0; i < pary.Length; i++)
        {
            var p = pary[i]; var podloga = new Vector3(Mathf.Lerp(p.x, cel.x, .45f), sala.min.y, Mathf.Lerp(p.z, cel.z, .45f));
            Migacz(p, podloga, barwyPar[i % barwyPar.Length], "PAR LED", .1f);
        }
        foreach (var p in stroby)
        {
            Migacz(p, new Vector3(Mathf.Lerp(p.x, cel.x, .5f), sala.min.y + 1.2f * K, Mathf.Lerp(p.z, cel.z, .5f)), Color.white, "stroboskop", .13f); Strobow++;
        }
        // ---- R1's runtime (its newest BraxNovaEfekty, as BraxChampionsPulsSwiatla) drives it all; the player's distance from
        // the HALL'S MIDDLE (R1 11.11: from the root, which stands at the world's origin here too, the show never started)
        var ef = efekty.gameObject.AddComponent<BraxChampionsPulsSwiatla>();
        ef.kula = piv; ef.obrotyNaMinute = 12f;
        ef.lasery = lista.ToArray(); ef.glowice = glowy.ToArray(); ef.migacze = migacze.ToArray(); ef.swiatla = swiatla ?? new Light[0];
        ef.srodekSali = sala.center; ef.maSrodekSali = true; ef.zasieg = Mathf.Max(sala.size.x, sala.size.z) * .5f + 12f * K;
        ef.muzyka = muzyka; ef.mapa = mapa; ef.bpmMapy = SetDjBpm;
        Swiatel = ef.swiatla.Length;
        Debug.Log("MISTRZOWIE_PULS_EFEKTY (jak NOVA w R1) kula=z lusterek " + Lusterek + " lusterek, 12 obr/min iskier=" + Iskier + " plamek=" + Plamek + " lasery=" + Laserow +
                  " x7 cienkich promieni (krótkie błyski) glowice=" + Glowic + " migacze=" + Migaczy + " (PAR LED " + (Migaczy - Strobow) + " + stroboskopy " + Strobow + ") swiatla=" + Swiatel +
                  " komponent=BraxChampionsPulsSwiatla srodekSali=" + ef.srodekSali + " zasieg=" + ef.zasieg.ToString("F0") +
                  " rytm=" + (mapa != null ? "z muzyki (mapa uderzeń " + mapa.Length + ")" : "stały " + ef.bpm + " bpm") + " muzyka=" + (muzyka ? muzyka.name : "BRAK"));
    }
}

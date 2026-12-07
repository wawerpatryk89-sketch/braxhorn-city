using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// MIASTO MISTRZÓW 5.12 — the reef under the city's sea (owner: "w morzu rafy koralowe itd, jak zanurkuję ... ryby powinny
// pływać też", "tak, daj rafę koralową z licencją", "mam ryby i rafę, dostarczę [przez] GPT, niektórym rybom trzeba dodać
// ruch, płaszczkę też mam bez ruchu"). From the owner's licensed models in Assets/Source/Mistrzowie/Rafa, listed in rafa.json
// (each: plik, rodzaj = koral | gabka | roslina | kamien | ryba | plaszczka, its real size wysokosc_m (what stands on the bed)
// or dlugosc_m (what swims), przod = the axis its head points to (+z, -z, +x, -x), tytul, autor, licencja, url, waga = how
// often it stands in a patch). No file or no list: a warning, the sea as it was.
//  - the patches: off the city beach, every ~80 units along its waterline, where the bed is 4.5-12 m under the sea (the
//    shore field, BraxChampionsMorzeBrzeg), at most 8; in each, up to 16 colonies on the bed in a 10 m disc (rays down onto the sea
//    bed's own collider, BraxChampionsDnoMorza), each a real size x K (+-25 %), turned at random, its foot 3 cm in the sand;
//    the region's PBR materials, no shadows, no colliders (a diver swims through the corals' leaves);
//  - the fish and the ray: each model baked once into one mesh in its real size x K, head +z, centred, a material per its
//    material on Braxhorn/ChampionsRyba (its own colour map and colour; the body's wave from the shader); schools by size;
//  - BraxChampionsRafa draws the nearest colonies and schools only while the camera is under the sea;
//  - (6.12, owner: "A rafa ma być na dnie i ryby pływać wszędzie gdzie gruntu nie ma") each standing model also once as an
//    off template (its real size x K, the foot's middle at its origin): BraxChampionsRafa stands its copies on the bed and
//    lets schools travel between cells in open water even far from the original beach patches.
public static class BraxChampionsRafaBuild
{
    public const string Folder = "Assets/Source/Mistrzowie/Rafa", Manifest = Folder + "/rafa.json";
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static float K => BraxClaudeOsiedle.K;
    public const int MaxPlam = 8, NaPlame = 16;
    public const float PlamaR = 10f, GlebMin = 4.5f, GlebMax = 12f, Odstep = 80f;
    public static int Plamy, Koralowce, Gatunki;

    [Serializable] public sealed class Model { public string plik, rodzaj, przod = "+z", tytul, autor, licencja, url, klip; public float wysokosc_m, dlugosc_m, waga = 1f, styk; public float[] gora, barwa_skanu; public string[] barwy; }
    [Serializable] public sealed class Lista { public Model[] modele; }

    static bool Plywa(Model m) => m.rodzaj == "ryba" || m.rodzaj == "plaszczka";
    /// <summary>CC0, public domain, CC BY, CC BY-SA ("CC Attribution" on Sketchfab); never NC (non-commercial) nor ND (the
    /// game scales the model). The same rule as unity-tools/mistrzowie/rafa_sprawdz.py.</summary>
    public static bool Licencja(string lic)
    {
        string s = (lic ?? "").Trim().ToUpperInvariant().Replace('_', ' ').Replace('-', ' ');
        if (s.Length == 0) return false;
        var slowa = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); string razem = s.Replace(" ", "");
        if (slowa.Contains("NC") || slowa.Contains("ND") || razem.Contains("NONCOMMERCIAL") || razem.Contains("NODERIV")) return false;
        return s.StartsWith("CC0") || s.Contains("PUBLIC DOMAIN") || s == "PD" || s.StartsWith("CC BY") || s.StartsWith("CC ATTRIBUTION");
    }
    // the ray hit the sea bed's own mesh (BraxChampionsDnoMorza: Pod under the field's bed), not a quay, a hull or the harbour
    static bool NaDnie(float y, float dnoPola) => Mathf.Abs(y - (dnoPola - BraxChampionsDnoMorza.Pod)) < .6f * K;

    public static void Miasto(Transform parent, BraxChampionsMorzeBrzeg pole, float sea)
    {
        Plamy = Koralowce = Gatunki = Barwne = 0; zywe.Clear();
        if (!File.Exists(Manifest)) { BraxBuildQuality.Warn("DO POPRAWKI RAFA brak " + Manifest + " (modele rafy i ryb właściciela) - morze bez rafy"); return; }
        Lista lista;
        try { lista = JsonUtility.FromJson<Lista>(File.ReadAllText(Manifest)); }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + Manifest + ": " + e.Message); return; }
        if (lista == null || lista.modele == null || lista.modele.Length == 0) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + Manifest + ": pusta lista"); return; }
        if (pole == null) BraxBuildQuality.Warn("DO POPRAWKI RAFA brak pola brzegu miasta - bez plam przy plaży (rafa i ryby wszędzie pod wodą zostają)");
        // the models (the owner's GLBs, imported by glTFast) and their licences in the log
        var modele = new List<(Model m, GameObject g)>();
        foreach (var m in lista.modele)
        {
            if (m == null || string.IsNullOrEmpty(m.plik)) continue;
            string path = Folder + "/" + m.plik;
            if (!File.Exists(path)) { BraxBuildQuality.Warn("DO POPRAWKI RAFA brak pliku " + path); continue; }
            if (!Licencja(m.licencja))
            { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": licencja '" + m.licencja + "' - pominięty (tylko CC0 / CC BY / CC BY-SA)"); continue; }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var g = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!g) g = AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>().FirstOrDefault();
            if (!g) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + path + " się nie zaimportował"); continue; }
            float rozmiar = Plywa(m) ? m.dlugosc_m : m.wysokosc_m;
            if (rozmiar <= 0f) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": brak rozmiaru (wysokosc_m / dlugosc_m)"); continue; }
            modele.Add((m, g));
            Debug.Log("MISTRZOWIE_RAFA_MODEL " + m.plik + " | " + m.rodzaj + " " + rozmiar + " m | " + m.tytul + " | " + m.autor + " | " + m.licencja + " | " + m.url);
        }
        var stoi = modele.Where(x => !Plywa(x.m)).ToList(); var plywa = modele.Where(x => Plywa(x.m)).ToList();
        // the patches: off the waterline, out along the field's slope, where the bed is deep enough
        var plamy = new List<Vector3>();
        Physics.SyncTransforms();
        if (pole != null)
        foreach (var w in pole.Brzeg(Odstep))
        {
            if (plamy.Count >= MaxPlam) break;
            pole.Probka(w.x + 2f, w.z, out float dx1, out _); pole.Probka(w.x - 2f, w.z, out float dx0, out _);
            pole.Probka(w.x, w.z + 2f, out float dz1, out _); pole.Probka(w.x, w.z - 2f, out float dz0, out _);
            var kier = new Vector2(dx1 - dx0, dz1 - dz0); if (kier.sqrMagnitude < 1e-6f) continue; kier.Normalize();
            for (float s = 10f; s <= 220f; s += 2f)
            {
                float x = w.x + kier.x * s, z = w.z + kier.y * s;
                pole.Probka(x, z, out _, out float dno);
                float gl = (sea - dno) / K;
                if (gl < GlebMin) continue;
                if (gl > GlebMax) break;
                var c = new Vector3(x, dno - BraxChampionsDnoMorza.Pod, z);
                if (Physics.Raycast(new Vector3(x, sea, z), Vector3.down, out var hit, 60f * K, ~0, QueryTriggerInteraction.Ignore) && NaDnie(hit.point.y, dno)) c.y = hit.point.y;
                else { Debug.Log("MISTRZOWIE_RAFA_POMINIETE " + x.ToString("F0") + "," + z.ToString("F0") + ": pod wodą nie dno, tylko " + (hit.collider ? hit.collider.name : "nic")); break; }
                if (plamy.All(q => (new Vector2(q.x - x, q.z - z)).magnitude >= Odstep * .9f)) plamy.Add(c);
                break;
            }
        }
        if (plamy.Count == 0) BraxBuildQuality.Warn("DO POPRAWKI RAFA nie znaleziono miejsca 4.5-12 m pod wodą przy plaży - bez plam (rafa i ryby wszędzie pod wodą zostają)");
        var root = new GameObject("MORZE | rafa koralowa i ryby (modele właściciela z licencją)").transform; root.SetParent(parent, false);
        var koralowce = new List<Renderer>();
        var grupyKoralowcow = new List<GameObject>();
        var wzory = new List<GameObject>(); var podstawy = new List<BraxChampionsRafa.Podstawa>();
        var wagi = new List<float>(); var wysokosci = new List<float>();
        foreach (var (m, g) in stoi)
        {
            var w = Wzor(root, m, g, out var podstawa);
            if (!w) continue;
            // owner 7.12: "rafę kolorową" - the pale scans in the colours of their living colonies, one template a colour
            var odmiany = Zywe(root, m, w);
            foreach (var o in odmiany)
            { wzory.Add(o); podstawy.Add(podstawa); wagi.Add(Mathf.Max(.01f, m.waga) / odmiany.Count); wysokosci.Add(m.wysokosc_m * K); }
        }
        var ograniczenia = new List<float>();
        var wagiWzorow = wagi.ToArray();
        var los = new System.Random(77);
        float R() => (float)los.NextDouble();
        for (int i = 0; i < plamy.Count && wzory.Count > 0; i++)
        {
            var pr = new GameObject("rafa " + (i + 1)).transform; pr.SetParent(root, false);
            int ostatni = -1, przedostatni = -1;
            for (int k = 0, proby = 0; k < NaPlame && proby < NaPlame * 8; proby++)
            {
                float a = R() * Mathf.PI * 2f, rr = Mathf.Sqrt(R()) * PlamaR * K;
                var p = plamy[i] + new Vector3(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr);
                int w = BraxChampionsRafa.WybierzWzor(R(), wagiWzorow, ostatni, przedostatni);
                float sk = Mathf.Lerp(.74f, 1.24f, R()), yaw = R() * 360f;
                float promien = podstawy[w].Obrys(sk);
                bool zajete = false;
                for (int n = 0; n < grupyKoralowcow.Count; n++)
                    if (BraxChampionsRafa.Kolizja(p, promien, grupyKoralowcow[n].transform.position, ograniczenia[n], .28f * K))
                    { zajete = true; break; }
                if (zajete || !BraxChampionsRafa.Przyczep(p.x, p.z, yaw, sk, podstawy[w], sea, GlebMin * K, out var miejsce, out var obrot)) continue;
                pole.Probka(p.x, p.z, out _, out float dnoTu);
                if (!NaDnie(miejsce.y, dnoTu) || (sea - miejsce.y) / K > GlebMax) continue;
                var o = UnityEngine.Object.Instantiate(wzory[w], pr, false);
                o.name = "Kolonia | " + wzory[w].name;
                o.transform.SetPositionAndRotation(miejsce, obrot); o.transform.localScale = Vector3.one * sk;
                o.SetActive(true); koralowce.AddRange(o.GetComponentsInChildren<Renderer>(true));
                grupyKoralowcow.Add(o); ograniczenia.Add(promien); k++; Koralowce++;
                przedostatni = ostatni; ostatni = w;
            }
            Plamy++;
        }
        // the fish and the ray: one mesh each, its real size, head +z
        var gatunki = new List<BraxChampionsRafa.Gatunek>();
        foreach (var (m, g) in plywa)
        {
            try
            {
                var gt = string.IsNullOrEmpty(m.klip) ? Gatunek(m, g) : OryginalnyRuch(m, g, root);
                if (gt != null) { gatunki.Add(gt); Gatunki++; }
            }
            catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": " + e.Message); }
        }
        var rafa = root.gameObject.AddComponent<BraxChampionsRafa>();
        rafa.plamy = plamy.ToArray(); rafa.powierzchnia = sea; rafa.koralowce = koralowce.ToArray(); rafa.gatunki = gatunki.ToArray();
        rafa.grupyKoralowcow = grupyKoralowcow.ToArray(); rafa.promienieStale = ograniczenia.ToArray();
        rafa.podstawy = podstawy.ToArray();
        rafa.wzory = wzory.ToArray(); rafa.wagi = wagi.ToArray(); rafa.wysokosci = wysokosci.ToArray(); rafa.komorka = 15.5f * K; rafa.glebokoscMin = 1.6f * K;
        Debug.Log("MISTRZOWIE_RAFA patches=" + Plamy + " pieces=" + Koralowce + " species=" + Gatunki + " models=" + modele.Count + " everywhereTemplates=" + wzory.Count + " livingColours=" + Barwne +
                  " (owner 5.12: a licensed reef, fish swimming; 6.12: on the bed and the fish everywhere under the sea)");
    }

    // Preserve the complete source hierarchy, including glTFast's coordinate conversion.
    // The outer pivot is the measured attachment plane, not the centre of its render AABB.
    static GameObject Wzor(Transform root, Model m, GameObject prefab, out BraxChampionsRafa.Podstawa profil)
    {
        profil = null;
        // Older catalogues use glTF's +Y convention and a shallow root cut.
        var pion = m.gora != null && m.gora.Length == 3 ?
            new Vector3(-m.gora[0], m.gora[1], m.gora[2]) : Vector3.up;
        if (pion.sqrMagnitude < .1f) pion = Vector3.up;
        float styk = m.styk > 0f && m.styk <= .45f ? m.styk : .02f;
        var w = new GameObject(Path.GetFileNameWithoutExtension(m.plik));
        var rama = new GameObject("Geometria źródłowa").transform; rama.SetParent(w.transform, false);
        rama.localRotation = Quaternion.FromToRotation(pion.normalized, Vector3.up);
        var o = UnityEngine.Object.Instantiate(prefab, rama, false);
        BraxMiastoAssety.Przygotuj(o, false, false);
        foreach (var c in o.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var r in o.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }

        var v = new List<Vector3>(); var tri = new List<int>();
        foreach (var mf in o.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue;
            var doWzoru = w.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            int offset = v.Count;
            foreach (var p in mf.sharedMesh.vertices) v.Add(doWzoru.MultiplyPoint3x4(p));
            foreach (int idx in mf.sharedMesh.triangles) tri.Add(offset + idx);
        }
        var b = v.Count > 0 ? new Bounds(v[0], Vector3.zero) : new Bounds();
        foreach (var p in v) b.Encapsulate(p);
        if (b.size.y < 1e-5f) { UnityEngine.Object.DestroyImmediate(w); return null; }
        float y = Mathf.Lerp(b.min.y, b.max.y, styk);
        var przekroj = new List<Vector3>();
        for (int t = 0; t + 2 < tri.Count; t += 3)
            for (int e = 0; e < 3; e++)
            {
                var a = v[tri[t + e]]; var c = v[tri[t + (e + 1) % 3]];
                if ((a.y < y) == (c.y < y)) continue;
                przekroj.Add(Vector3.Lerp(a, c, (y - a.y) / (c.y - a.y)));
            }
        if (przekroj.Count == 0)
        { UnityEngine.Object.DestroyImmediate(w); BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": brak przekroju przy podstawie"); return null; }
        var granice = new Bounds(przekroj[0], Vector3.zero);
        foreach (var p in przekroj) granice.Encapsulate(p);
        var srodek = granice.center; srodek.y = y;
        float skala = m.wysokosc_m * K / b.size.y;
        var kotwy = new Vector3[4];
        var osie = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        for (int i = 0; i < kotwy.Length; i++)
        {
            var najlepiej = przekroj[0]; float max = Vector3.Dot(najlepiej, osie[i]);
            foreach (var p in przekroj)
            {
                float d = Vector3.Dot(p, osie[i]);
                if (d > max) { max = d; najlepiej = p; }
            }
            kotwy[i] = (najlepiej - srodek) * skala;
        }
        float r2 = 0f;
        foreach (var p in v) { var q = p - srodek; r2 = Mathf.Max(r2, q.x*q.x + q.z*q.z); }
        var korona = new List<Vector3>();
        // Extreme rendered vertices above the root in four directions, retaining
        // their true heights. Ignore the portion of the rock which belongs in the sand.
        foreach (var os in osie)
        {
            float max = float.NegativeInfinity; Vector3 kraniec = default;
            foreach (var p in v)
            {
                if (p.y < y + .18f * (b.max.y - y)) continue;
                float d = Vector3.Dot(p - srodek, os);
                if (d > max) { max = d; kraniec = (p - srodek) * skala; }
            }
            if (!korona.Contains(kraniec)) korona.Add(kraniec);
        }
        profil = new BraxChampionsRafa.Podstawa { promien = Mathf.Sqrt(r2) * skala, nadDnem = (b.max.y - y)*skala,
            skalaMiasta = K, punkty = kotwy, korona = korona.ToArray() };
        rama.localPosition = -srodek * skala; rama.localScale = Vector3.one * skala;
        w.transform.SetParent(root, false); w.SetActive(false);
        return w;
    }

    // Owner 7.12: "rafę kolorową". Most of the owner's licensed corals are museum scans of bleached skeletons (beige, brown);
    // the living colony's colour (rafa.json: barwy) is laid over the scan's own colour map by the material's colour factor,
    // measured against the scan's mean colour (barwa_skanu) - the mesh, the map and its detail stay. One template a colour,
    // the species' weight shared between them. A model without "barwy" stays exactly as it was.
    public const int MaxBarw = 3;
    public const float BarwaMin = .2f, BarwaMax = 10f;
    public static int Barwne;
    static readonly Dictionary<string, Material> zywe = new Dictionary<string, Material>();
    public static Color Mnoznik(Color skan, Color zywa)
    {
        float M(float s, float z) => Mathf.Clamp(Mathf.GammaToLinearSpace(z) / Mathf.Max(.004f, Mathf.GammaToLinearSpace(s)), BarwaMin, BarwaMax);
        return new Color(M(skan.r, zywa.r), M(skan.g, zywa.g), M(skan.b, zywa.b), 1f);
    }
    static List<GameObject> Zywe(Transform root, Model m, GameObject w)
    {
        var lista = new List<GameObject> { w };
        if (m.barwy == null || m.barwy.Length == 0) return lista;
        if (m.barwa_skanu == null || m.barwa_skanu.Length != 3)
        { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": barwy bez barwa_skanu [r,g,b] - zostaje w kolorze skanu"); return lista; }
        var skan = new Color(m.barwa_skanu[0], m.barwa_skanu[1], m.barwa_skanu[2]);
        var barwy = new List<Color>();
        foreach (var b in m.barwy)
        {
            if (barwy.Count >= MaxBarw) break;
            if (ColorUtility.TryParseHtmlString(b, out var c)) barwy.Add(c);
            else BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": barwa '" + b + "' nie jest kolorem #RRGGBB - pominięta");
        }
        if (barwy.Count == 0) return lista;
        lista.Clear();
        for (int i = 0; i < barwy.Count; i++)
        {
            // the copies first (still in the scan's materials), the template itself last
            var o = i < barwy.Count - 1 ? UnityEngine.Object.Instantiate(w, root, false) : w;
            o.name = Path.GetFileNameWithoutExtension(m.plik) + " | barwa " + (i + 1);
            o.SetActive(false);
            var mn = Mnoznik(skan, barwy[i]);
            foreach (var r in o.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(x => Zywy(x, mn, m.plik, i)).ToArray();
            lista.Add(o); Barwne++;
        }
        return lista;
    }
    static Material Zywy(Material src, Color mnoznik, string plik, int nr)
    {
        if (!src || !src.HasProperty("_Color")) return src;
        string klucz = src.GetInstanceID() + "|" + plik + "|" + nr;
        if (zywe.TryGetValue(klucz, out var gotowy) && gotowy) return gotowy;
        var stary = src.GetColor("_Color");
        float N(float s, float k) => Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(s) * k);
        var mat = new Material(src) { name = src.name + " | żywa " + (nr + 1) };
        mat.SetColor("_Color", new Color(N(stary.r, mnoznik.r), N(stary.g, mnoznik.g), N(stary.b, mnoznik.b), stary.a));
        Directory.CreateDirectory(Out + "/Materials/Rafa");
        BraxZapisAssetu.Utworz(mat, Out + "/Materials/Rafa/" + Path.GetFileNameWithoutExtension(plik) + "_zywa_" + (nr + 1) + "_" + zywe.Count + ".mat");
        zywe[klucz] = mat;
        return mat;
    }

    [Serializable] sealed class StrefaKontroli
    {
        public string dno;
        public int sprawdzoneKomorki, kolonie;
        public Vector3 pierwszeMiejsce;
    }
    [Serializable] sealed class Sprawdzenie
    {
        public string[] modele;
        public BraxChampionsRafa.Podstawa[] profile;
        public List<StrefaKontroli> strefy = new List<StrefaKontroli>();
    }

    // Called on the complete scene, after the villa and offshore colliders exist.
    // Probe actual mesh vertices or offshore rectangles, avoiding assumptions about
    // where each version of the coast meets the water.
    public static void SprawdzDno(BraxChampionsRafa rafa)
    {
        if (!rafa) return;
        Physics.SyncTransforms();
        var wynik = new Sprawdzenie { modele = rafa.wzory.Select(g => g.name).ToArray(), profile = rafa.podstawy };
        var kolizje = rafa.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Collider>(true))
            .Where(c => c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger && BraxChampionsRafa.JestDnem(c.name)).ToArray();
        foreach (string nazwa in new[] { BraxChampionsRafa.DnoMiasta, "WILLA 2 | grunt: piasek | kolizja",
                                        "WILLA 3 | grunt: piasek | kolizja", BraxChampionsRafa.DnoDalekie })
        {
            var strefa = new StrefaKontroli { dno = nazwa }; wynik.strefy.Add(strefa);
            var sektory = new HashSet<Vector2Int>();
            void Zbadaj(Vector3 punkt, Collider podloze)
            {
                if (sektory.Count >= 8) return;
                if (!Physics.Raycast(new Vector3(punkt.x, rafa.powierzchnia + 18f, punkt.z), Vector3.down, out var hit,
                    100f, ~(1 << 8), QueryTriggerInteraction.Ignore) || hit.collider != podloze ||
                    rafa.powierzchnia - hit.point.y < rafa.glebokoscMin || hit.normal.y < .91f) return;
                var id = new Vector2Int(Mathf.FloorToInt(punkt.x / rafa.komorka), Mathf.FloorToInt(punkt.z / rafa.komorka));
                if (!sektory.Add(id)) return;
                int n = rafa.ZmierzStanowiska(id, nazwa, out var pierwsza);
                if (n > 0 && strefa.kolonie == 0) strefa.pierwszeMiejsce = pierwsza;
                strefa.kolonie += n;
            }
            foreach (var kol in kolizje.Where(c => c.name == nazwa))
            {
                if (sektory.Count >= 8) break;
                if (kol is MeshCollider mc && mc.sharedMesh)
                {
                    var v = mc.sharedMesh.vertices;
                    for (int i = 0; i < v.Length && sektory.Count < 8; i += Mathf.Max(1, v.Length / 256))
                        Zbadaj(mc.transform.TransformPoint(v[i]), mc);
                }
                else if (kol is BoxCollider)
                {
                    var b = kol.bounds;
                    for (int ix = 1; ix <= 3; ix++) for (int iz = 1; iz <= 3; iz++)
                        Zbadaj(new Vector3(Mathf.Lerp(b.min.x, b.max.x, ix*.25f), b.max.y,
                                          Mathf.Lerp(b.min.z, b.max.z, iz*.25f)), kol);
                }
            }
            strefa.sprawdzoneKomorki = sektory.Count;
            if (strefa.kolonie == 0) BraxBuildQuality.Warn("RAFA_DNO brak potwierdzonej kolonii: " + nazwa);
        }
        string dir = Path.GetFullPath("../mistrzowie-evidence"); Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "reef-attachment.json"), JsonUtility.ToJson(wynik, true));
    }

    static readonly Dictionary<string, Quaternion> Przody = new Dictionary<string, Quaternion>
    {
        { "+z", Quaternion.identity }, { "-z", Quaternion.Euler(0, 180f, 0) }, { "+x", Quaternion.Euler(0, -90f, 0) }, { "-x", Quaternion.Euler(0, 90f, 0) },
    };

    static BraxChampionsRafa.Gatunek OryginalnyRuch(Model m, GameObject prefab, Transform root)
    {
        string path = Folder + "/" + m.plik;
        var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__") && c.length > 0f).ToArray();
        var original = clips.FirstOrDefault(c => c.name == m.klip) ?? (clips.Length == 1 ? clips[0] : null);
        if (!original) throw new InvalidOperationException("Brak animacji w " + path + ": " + m.klip);
        var pivot = new GameObject(m.tytul);
        try
        {
            pivot.transform.SetParent(root, false);
            // Clip curves may write the model root. Keep game scale and orientation on a parent
            // that the original clip never touches. Measure the actual skinned vertices across its loop.
            var miara = new GameObject("rozmiar animowanego modelu").transform; miara.SetParent(pivot.transform, false);
            miara.localRotation = Przody[m.przod];
            var model = UnityEngine.Object.Instantiate(prefab, miara, false);
            var animator = model.GetComponentInChildren<Animator>(true);
            var animation = model.GetComponentInChildren<Animation>(true);
            var animationRoot = animator ? animator.gameObject : model;
            var bounds = ObrysAnimacji(model, pivot.transform, animationRoot, original);
            float dlugosc = Mathf.Max(bounds.size.x, bounds.size.z);
            if (dlugosc < 1e-5f) throw new InvalidOperationException("Brak długości modelu " + path);
            float skala = m.dlugosc_m * K / dlugosc;
            miara.localScale = Vector3.one * skala;
            miara.localPosition = -bounds.center * skala;
            if (animator) UnityEngine.Object.DestroyImmediate(animator);
            if (!animation) animation = animationRoot.AddComponent<Animation>();
            var clip = UnityEngine.Object.Instantiate(original);
            clip.name = "ReefSwim"; clip.legacy = true; clip.wrapMode = WrapMode.Loop;
            string folder = Out + "/Meshes/Rafa";
            BraxChampionsMeshBatch.Folder(folder);
            string saved = folder + "/" + Path.GetFileNameWithoutExtension(m.plik) + "_swim.anim";
            saved = BraxZapisAssetu.Utworz(clip, saved);
            animation.AddClip(AssetDatabase.LoadAssetAtPath<AnimationClip>(saved), "ReefSwim");
            animation.clip = animation.GetClip("ReefSwim"); animation.playAutomatically = true;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            { renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false; }
            pivot.SetActive(false);
            Debug.Log("MISTRZOWIE_RAFA_GATUNEK " + m.plik + " animated=true span=" + (dlugosc * skala / K).ToString("F2") + "m clip=" + original.name);
            return new BraxChampionsRafa.Gatunek { nazwa = m.tytul, animowany = pivot, predkosc = .55f * K, promienCiala = bounds.extents.magnitude * skala * 1.10f };
        }
        catch { UnityEngine.Object.DestroyImmediate(pivot); throw; }
    }

    public static Bounds ObrysAnimacji(GameObject model, Transform pivot, GameObject animationRoot, AnimationClip clip)
    {
        var statyczne = model.GetComponentsInChildren<MeshFilter>(true);
        var skora = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var tmp = new Mesh(); var punkty = new List<Vector3>();
        Bounds b = default; bool jest = false;
        void Dodaj(Mesh mesh, Transform skad)
        {
            if (!mesh) return;
            mesh.GetVertices(punkty);
            var macierz = pivot.worldToLocalMatrix * skad.localToWorldMatrix;
            foreach (var v in punkty)
            {
                var punkt = macierz.MultiplyPoint3x4(v);
                if (jest) b.Encapsulate(punkt); else { b = new Bounds(punkt, Vector3.zero); jest = true; }
            }
        }
        try
        {
            for (int i = 0; i < 24; i++)
            {
                clip.SampleAnimation(animationRoot, clip.length * i / 24f);
                foreach (var f in statyczne) Dodaj(f.sharedMesh, f.transform);
                foreach (var r in skora) { if (!r.sharedMesh) continue; r.BakeMesh(tmp, false); Dodaj(tmp, r.transform); }
            }
            clip.SampleAnimation(animationRoot, 0f);
            return b;
        }
        finally { UnityEngine.Object.DestroyImmediate(tmp); }
    }

    static Texture Kolor(Material m, out Color c)
    {
        c = Color.white;
        foreach (var n in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (m.HasProperty(n)) { c = m.GetColor(n); break; }
        foreach (var n in new[] { "baseColorTexture", "_BaseMap", "_MainTex" }) if (m.HasProperty(n) && m.GetTexture(n)) return m.GetTexture(n);
        return null;
    }

    static BraxChampionsRafa.Gatunek Gatunek(Model m, GameObject prefab)
    {
        var o = (GameObject)UnityEngine.Object.Instantiate(prefab);
        try
        {
            // every mesh of the model (a skinned one in its pose) in the model's root frame, by material
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new Dictionary<Material, List<int>>();
            void Dodaj(Mesh siatka, Matrix4x4 mx, Material[] jego)
            {
                int b0 = v.Count; var vv = siatka.vertices; var uu = siatka.uv;
                for (int vi = 0; vi < vv.Length; vi++) { v.Add(mx.MultiplyPoint3x4(vv[vi])); uv.Add(vi < uu.Length ? uu[vi] : Vector2.zero); }
                for (int sm = 0; sm < siatka.subMeshCount; sm++)
                {
                    var mt = jego.Length > 0 ? jego[Mathf.Min(sm, jego.Length - 1)] : null; if (!mt) continue;
                    if (!tri.TryGetValue(mt, out var lista)) { lista = new List<int>(); tri[mt] = lista; }
                    foreach (int ti in siatka.GetTriangles(sm)) lista.Add(b0 + ti);
                }
            }
            var w2l = o.transform.worldToLocalMatrix;
            foreach (var mf in o.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh) { var r = mf.GetComponent<MeshRenderer>(); Dodaj(mf.sharedMesh, w2l * mf.transform.localToWorldMatrix, r ? r.sharedMaterials : new Material[0]); }
            foreach (var sk in o.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (sk.sharedMesh) { var baked = new Mesh(); sk.BakeMesh(baked, true); Dodaj(baked, w2l * Matrix4x4.TRS(sk.transform.position, sk.transform.rotation, Vector3.one), sk.sharedMaterials); }
            if (v.Count == 0 || tri.Count == 0) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": brak siatki"); return null; }
            // head +z, centred, its real length x K
            var obrot = Przody.TryGetValue(m.przod ?? "+z", out var q) ? q : Quaternion.identity;
            for (int i = 0; i < v.Count; i++) v[i] = obrot * v[i];
            var b = new Bounds(v[0], Vector3.zero); foreach (var p in v) b.Encapsulate(p);
            if (b.size.z <= 1e-5f) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": płaski wzdłuż przodu"); return null; }
            float sk2 = m.dlugosc_m * K / b.size.z;
            for (int i = 0; i < v.Count; i++) v[i] = (v[i] - b.center) * sk2;
            var mesh2 = new Mesh { name = "rafa " + Path.GetFileNameWithoutExtension(m.plik), indexFormat = v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh2.SetVertices(v); mesh2.SetUVs(0, uv); mesh2.subMeshCount = tri.Count;
            var zrodla = tri.Keys.ToList();
            for (int s = 0; s < zrodla.Count; s++) mesh2.SetTriangles(tri[zrodla[s]], s);
            mesh2.RecalculateNormals(); mesh2.RecalculateBounds();
            var bb = mesh2.bounds;
            float wychylenie = m.rodzaj == "plaszczka" ? bb.extents.x * .22f : 0f;
            bb.Expand(bb.size * .30f + Vector3.up * (wychylenie * 2f)); mesh2.bounds = bb;                 // the wave bends it
            BraxChampionsMeshBatch.Folder(Out + "/Meshes/Rafa"); BraxChampionsMeshBatch.Folder(Out + "/Materials/Rafa");
            string nazwa = Path.GetFileNameWithoutExtension(m.plik);
            string mp = Out + "/Meshes/Rafa/" + nazwa + ".asset"; AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mesh2, mp);
            // its materials on the fish shader: its own colour map and colour; the wave by its kind and size
            var shader = Shader.Find("Braxhorn/ChampionsRyba");
            if (!shader) throw new InvalidOperationException("Braxhorn/ChampionsRyba shader missing");
            bool ray = m.rodzaj == "plaszczka"; float len = m.dlugosc_m * K, pol = b.size.x * sk2 * .5f;
            var mats = new Material[zrodla.Count];
            for (int s = 0; s < zrodla.Count; s++)
            {
                var src = zrodla[s]; var mat = new Material(shader) { name = "rafa " + nazwa + " " + s, enableInstancing = true };
                var tex = Kolor(src, out var col); if (tex) mat.SetTexture("_MainTex", tex); mat.SetColor("_Color", col);
                int tryb = BraxCityMaterials.AlphaMode(src);
                mat.SetFloat("_Cutoff", tryb == 0 ? 0f : Mathf.Clamp(BraxCityMaterials.Value(src, "alphaCutoff", .5f), .05f, .95f));
                mat.SetFloat("_Tryb", ray ? 1f : 0f); mat.SetFloat("_Dl", len); mat.SetFloat("_Szer", Mathf.Max(.01f, pol));
                mat.SetFloat("_Amp", ray ? .22f : m.dlugosc_m < .35f ? .10f : m.dlugosc_m < 1f ? .08f : .06f);
                mat.SetFloat("_Czest", ray ? 2.2f : m.dlugosc_m < .35f ? 10f : m.dlugosc_m < 1f ? 6f : 3.5f);
                mat.SetFloat("_Fale", ray ? .6f : .9f);
                string matp = Out + "/Materials/Rafa/" + nazwa + "_" + s + ".mat"; AssetDatabase.DeleteAsset(matp); AssetDatabase.CreateAsset(mat, matp);
                mats[s] = mat;
            }
            var g = new BraxChampionsRafa.Gatunek { nazwa = nazwa, siatka = mesh2, materialy = mats, plaszczka = ray };
            var polObrysu = mesh2.bounds.extents;
            g.promienCiala = Mathf.Sqrt(polObrysu.x * polObrysu.x + polObrysu.z * polObrysu.z);
            g.polWysokosci = polObrysu.y;
            if (ray) { g.ileWLawicy = 1; g.promienLawicy = 0f; g.predkosc = 1.10f * K; }
            else if (m.dlugosc_m < .35f) { g.ileWLawicy = 9; g.promienLawicy = 1.1f * K; g.predkosc = .7f * K; }
            else { g.ileWLawicy = 5; g.promienLawicy = 1.3f * K; g.predkosc = .6f * K; }
            Debug.Log("MISTRZOWIE_RAFA_GATUNEK " + nazwa + " " + m.rodzaj + " " + m.dlugosc_m + " m vertices=" + v.Count + " materials=" + mats.Length + " school=" + g.ileWLawicy);
            return g;
        }
        finally { UnityEngine.Object.DestroyImmediate(o); }
    }
}

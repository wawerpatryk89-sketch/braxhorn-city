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
//    shore field, BraxChampionsMorzeBrzeg), at most 8; in each, 34 pieces on the bed in a 10 m disc (rays down onto the sea
//    bed's own collider, BraxChampionsDnoMorza), each a real size x K (+-25 %), turned at random, its foot 3 cm in the sand;
//    the region's PBR materials, no shadows, no colliders (a diver swims through the corals' leaves);
//  - the fish and the ray: each model baked once into one mesh in its real size x K, head +z, centred, a material per its
//    material on Braxhorn/ChampionsRyba (its own colour map and colour; the body's wave from the shader); schools by size;
//  - BraxChampionsRafa draws all of it only under the sea, near the patches.
public static class BraxChampionsRafaBuild
{
    public const string Folder = "Assets/Source/Mistrzowie/Rafa", Manifest = Folder + "/rafa.json";
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static float K => BraxClaudeOsiedle.K;
    public const int MaxPlam = 8, NaPlame = 34;
    public const float PlamaR = 10f, GlebMin = 4.5f, GlebMax = 12f, Odstep = 80f;
    public static int Plamy, Koralowce, Gatunki;

    [Serializable] public sealed class Model { public string plik, rodzaj, przod = "+z", tytul, autor, licencja, url, klip; public float wysokosc_m, dlugosc_m, waga = 1f; }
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
        Plamy = Koralowce = Gatunki = 0;
        if (!File.Exists(Manifest)) { BraxBuildQuality.Warn("DO POPRAWKI RAFA brak " + Manifest + " (modele rafy i ryb właściciela) - morze bez rafy"); return; }
        Lista lista;
        try { lista = JsonUtility.FromJson<Lista>(File.ReadAllText(Manifest)); }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + Manifest + ": " + e.Message); return; }
        if (lista == null || lista.modele == null || lista.modele.Length == 0) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + Manifest + ": pusta lista"); return; }
        if (pole == null) { BraxBuildQuality.Warn("DO POPRAWKI RAFA brak pola brzegu miasta"); return; }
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
        if (plamy.Count == 0) { BraxBuildQuality.Warn("DO POPRAWKI RAFA nie znaleziono miejsca 4.5-12 m pod wodą przy plaży"); return; }
        var root = new GameObject("MORZE | rafa koralowa i ryby (modele właściciela z licencją)").transform; root.SetParent(parent, false);
        var koralowce = new List<Renderer>();
        var los = new System.Random(77);
        float R() => (float)los.NextDouble();
        float sumaWag = stoi.Sum(x => Mathf.Max(.01f, x.m.waga));
        for (int i = 0; i < plamy.Count && stoi.Count > 0; i++)
        {
            var pr = new GameObject("rafa " + (i + 1)).transform; pr.SetParent(root, false);
            var zajete = new List<Vector2>();
            for (int k = 0, proby = 0; k < NaPlame && proby < NaPlame * 8; proby++)
            {
                float a = R() * 6.2832f, rr = Mathf.Sqrt(R()) * PlamaR * K;
                var p = new Vector2(plamy[i].x + Mathf.Cos(a) * rr, plamy[i].z + Mathf.Sin(a) * rr);
                if (zajete.Any(q => (q - p).magnitude < .8f * K)) continue;
                if (!Physics.Raycast(new Vector3(p.x, sea, p.y), Vector3.down, out var hit, 60f * K, ~0, QueryTriggerInteraction.Ignore)) continue;
                pole.Probka(p.x, p.y, out _, out float dnoTu);
                if (!NaDnie(hit.point.y, dnoTu)) continue;                                    // a quay, a hull, the dredged harbour: not the reef's bed
                float glebokoscTu = (sea - hit.point.y) / K;
                if (glebokoscTu < GlebMin || glebokoscTu > GlebMax) continue;
                // a model by its weight
                float los2 = R() * sumaWag; var wyb = stoi[0];
                foreach (var x in stoi) { los2 -= Mathf.Max(.01f, x.m.waga); if (los2 <= 0f) { wyb = x; break; } }
                var o = (GameObject)UnityEngine.Object.Instantiate(wyb.g); o.name = wyb.m.rodzaj + " | " + Path.GetFileNameWithoutExtension(wyb.m.plik);
                o.transform.SetParent(pr, true);
                BraxMiastoAssety.Przygotuj(o, false, false);
                foreach (var c in o.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
                var b = BraxRegion.Bounds(o);
                if (b.size.y <= 1e-4f) { UnityEngine.Object.DestroyImmediate(o); continue; }
                float sk = wyb.m.wysokosc_m * K / b.size.y * Mathf.Lerp(.75f, 1.25f, R());
                o.transform.localScale *= sk;
                o.transform.rotation = Quaternion.Euler((R() - .5f) * 12f, R() * 360f, (R() - .5f) * 12f);
                b = BraxRegion.Bounds(o);
                o.transform.position += new Vector3(p.x - b.center.x, hit.point.y - .03f * K - b.min.y, p.y - b.center.z);
                if (BraxRegion.Bounds(o).max.y > sea - .5f * K) { UnityEngine.Object.DestroyImmediate(o); continue; }   // never out of the water
                foreach (var r in o.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; koralowce.Add(r); }
                zajete.Add(p); k++; Koralowce++;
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
        rafa.plamy = plamy.ToArray(); rafa.powierzchnia = sea; rafa.koralowce = koralowce.ToArray(); rafa.gatunki = gatunki.ToArray(); rafa.zasieg = 150f * K;
        Debug.Log("MISTRZOWIE_RAFA patches=" + Plamy + " pieces=" + Koralowce + " species=" + Gatunki + " models=" + modele.Count + " (owner 5.12: a licensed reef, fish swimming)");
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
            var model = UnityEngine.Object.Instantiate(prefab, pivot.transform, false);
            model.transform.localRotation = Przody[m.przod] * model.transform.localRotation;
            var bounds = BraxRegion.Bounds(model);
            if (bounds.size.z < 1e-5f) throw new InvalidOperationException("Brak długości modelu " + path);
            model.transform.localScale *= m.dlugosc_m * K / bounds.size.z;
            model.transform.position += pivot.transform.position - BraxRegion.Bounds(model).center;
            var animator = model.GetComponentInChildren<Animator>(true);
            var animation = model.GetComponentInChildren<Animation>(true);
            var animationRoot = animator ? animator.gameObject : model;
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
            return new BraxChampionsRafa.Gatunek { nazwa = m.tytul, animowany = pivot, predkosc = .55f * K };
        }
        catch { UnityEngine.Object.DestroyImmediate(pivot); throw; }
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
            var bb = mesh2.bounds; bb.Expand(mesh2.bounds.size * .3f); mesh2.bounds = bb;                 // the wave bends it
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
            if (ray) { g.ileWLawicy = 1; g.promienLawicy = 0f; g.predkosc = .45f * K; g.orbitaMin = 12f * K; g.orbitaMax = 18f * K; g.wysMin = .5f * K; g.wysMax = .8f * K; g.lawicNaPlame = .4f; }
            else if (m.dlugosc_m < .35f) { g.ileWLawicy = 16; g.promienLawicy = 1.6f * K; g.predkosc = .7f * K; g.orbitaMin = 4f * K; g.orbitaMax = 8f * K; g.wysMin = .8f * K; g.wysMax = 2.5f * K; g.lawicNaPlame = .8f; }
            else if (m.dlugosc_m < 1f) { g.ileWLawicy = 5; g.promienLawicy = 2.5f * K; g.predkosc = .6f * K; g.orbitaMin = 7f * K; g.orbitaMax = 12f * K; g.wysMin = 1.2f * K; g.wysMax = 3.5f * K; g.lawicNaPlame = .6f; }
            else { g.ileWLawicy = 2; g.promienLawicy = 4f * K; g.predkosc = .5f * K; g.orbitaMin = 10f * K; g.orbitaMax = 16f * K; g.wysMin = 1.5f * K; g.wysMax = 4f * K; g.lawicNaPlame = .35f; }
            Debug.Log("MISTRZOWIE_RAFA_GATUNEK " + nazwa + " " + m.rodzaj + " " + m.dlugosc_m + " m vertices=" + v.Count + " materials=" + mats.Length + " school=" + g.ileWLawicy);
            return g;
        }
        finally { UnityEngine.Object.DestroyImmediate(o); }
    }
}

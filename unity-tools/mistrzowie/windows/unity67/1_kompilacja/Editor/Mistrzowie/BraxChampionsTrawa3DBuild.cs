using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Owner 23.11 17:59-18:38 ("tak samo trawa ... zmienić globalnie", "żeby ta trawa nie była płaska", "długa, nie jest krótka",
// "to jest dobra trawa"): every lawn of the region grows real 3D grass, the long Bermuda lawn the owner chose (the low
// picture of 18:37). Run once on the finished exploration scene, before it is saved and split into the areas:
//   - the card: Poly Haven Grass Bermuda 01 plants (trawa_bermuda.py, imported by BraxChampionsTrawaKartaImport);
//   - the clump: three cards crossed every 60 degrees, 48 x 24 cm (real size x K), normals up (lit as the lawn);
//   - the material: the card brought to the lawn's own green (the colour the owner accepted, BraxChampionsGrass.LawnLinear,
//     with the shader's root shade measured in), the lawn's own patches and mowing stripes;
//   - where: BraxChampionsTrawa3DMaska over every lawn surface of the scene (the lawn shader, or the same grass photo),
//     less everything that stands on it, the soil under the trees and a 25 cm margin at the edges;
//   - the old near-camera blades (BraxClaudeTrawa: around the plant beds and on the aquapark's lawns) are replaced.
public static class BraxChampionsTrawa3DBuild
{
    const string Source = "Assets/Source/Mistrzowie/", Output = "Assets/PlayableGenerated/Mistrzowie/";
    // nominal metres (the world is x K): the clump's card, the spacing of the clumps
    public const float KartaSzer = .48f, KartaWys = .24f, Krok = .22f;
    // game units: full density near the camera, the farthest clump, the band in which one shrinks into the ground
    public const float Zasieg = 15f, Blisko = 7f, Pas = 3f;
    public const float Kawalek = 8f, Przeszkody = .8f, ZiemiaOd = .3f;
    static float K => BraxClaudeOsiedle.K;

    sealed class Karta { public float[] linear, linear_nasada; public float nasada = .55f, nasada_pas = 1.6f; public int plants; }

    static IEnumerable<T> All<T>(Scene scene) where T : Component
    {
        foreach (var r in scene.GetRootGameObjects()) foreach (var c in r.GetComponentsInChildren<T>(true)) yield return c;
    }

    public static bool Paused { get; private set; }
    const string FolderCI = "mistrzowie-grass-progress";

    // Equality of asset references without decompressing every ASTC map on the headless Editor.
    static bool SamePhoto(Material mat, Texture photo)
    {
        if (!photo || !mat.HasProperty("_MainTex")) return false;
        if (!mat.isVariant)
        {
            using var so = new SerializedObject(mat);
            var slots = so.FindProperty("m_SavedProperties.m_TexEnvs");
            if (slots != null && slots.isArray)
            for (int i = 0; i < slots.arraySize; i++)
            {
                var entry = slots.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("first")?.stringValue != "_MainTex") continue;
                var field = entry.FindPropertyRelative("second.m_Texture");
                if (field != null && field.propertyType == SerializedPropertyType.ObjectReference)
                    return field.objectReferenceEntityIdValue == photo.GetEntityId();
            }
        }
        return mat.GetTexture("_MainTex") == photo;
    }

    // The fixed 2A scene, ordered renderer list and shader slots are the identity of this scan.
    // No Unity instance IDs cross process boundaries.
    sealed class Scan
    {
        public bool enabled = Application.isBatchMode && Environment.GetCommandLineArgs().Contains("-braxGrassBatches");
        public readonly Dictionary<int, List<int>> lawns = new Dictionary<int, List<int>>();
        public int step, cursor, serial, unreadable, obstacles;
        public BraxChampionsTrawa3DMaska mask;
        string key;
        int total;

        public Scan(int count)
        {
            if (!enabled) return;
            total = count;
            key = File.ReadAllText("mistrzowie-grass-key.txt").Trim();
            Directory.CreateDirectory(FolderCI);
            string latest = Directory.GetFiles(FolderCI, "?????????.bin").OrderBy(x => x, StringComparer.Ordinal).LastOrDefault();
            if (latest == null) return;
            using var r = new BinaryReader(new System.IO.Compression.GZipStream(File.OpenRead(latest), System.IO.Compression.CompressionMode.Decompress));
            if (r.ReadString() != "MMG1" || r.ReadString() != key || r.ReadInt32() != total)
                throw new InvalidDataException("BRAX_GRASS incompatible scene");
            serial = r.ReadInt32(); step = r.ReadInt32(); cursor = r.ReadInt32();
            unreadable = r.ReadInt32(); obstacles = r.ReadInt32();
            int size = r.ReadInt32();
            if (serial.ToString("D9") != Path.GetFileNameWithoutExtension(latest) || step < 0 || step > 3 ||
                size < 0 || size > total || cursor < 0 || cursor > (step == 1 ? size : total))
                throw new InvalidDataException("BRAX_GRASS invalid cursor");
            for (int i = 0; i < size; i++)
            {
                int index = r.ReadInt32(), slots = r.ReadInt32();
                if (index < 0 || index >= total || slots < 1 || slots > 65536) throw new InvalidDataException("BRAX_GRASS invalid renderer");
                var list = new List<int>();
                for (int j = 0; j < slots; j++) list.Add(r.ReadInt32());
                lawns.Add(index, list);
            }
            if (step != 0)
            {
                mask = new BraxChampionsTrawa3DMaska(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), Kawalek, Przeszkody);
                mask.ReadProgress(r);
            }
            if (r.ReadString() != "END" || r.BaseStream.ReadByte() != -1) throw new InvalidDataException("BRAX_GRASS truncated");
            Debug.Log($"BRAX_GRASS_RESUME serial={serial} step={step} cursor={cursor}");
        }

        public Bounds bounds;
        public void Save(int phase, int next, bool pause)
        {
            if (!enabled) return;
            string name = Path.Combine(FolderCI, (++serial).ToString("D9") + ".bin");
            using (var w = new BinaryWriter(new System.IO.Compression.GZipStream(File.Create(name + ".tmp"), System.IO.Compression.CompressionLevel.Fastest)))
            {
                w.Write("MMG1"); w.Write(key); w.Write(total); w.Write(serial); w.Write(phase); w.Write(next);
                w.Write(unreadable); w.Write(obstacles); w.Write(lawns.Count);
                foreach (var pair in lawns.OrderBy(x => x.Key))
                {
                    w.Write(pair.Key); w.Write(pair.Value.Count);
                    foreach (int slot in pair.Value) w.Write(slot);
                }
                if (phase != 0)
                {
                    w.Write(bounds.min.x); w.Write(bounds.min.z); w.Write(bounds.max.x); w.Write(bounds.max.z);
                    mask.WriteProgress(w);
                }
                w.Write("END");
            }
            File.Move(name + ".tmp", name);
            foreach (var f in Directory.GetFiles(FolderCI, "?????????.bin").OrderByDescending(x => x, StringComparer.Ordinal).Skip(3))
                File.Delete(f);
            Debug.Log($"BRAX_GRASS_SAVE serial={serial} step={phase} cursor={next} pause={pause}");
            Paused = pause;
        }
    }

    // a lawn: the lawn shader (not its blade mode), or any material painted with the same grass photo
    static bool Trawnik(Material m, Texture zdjecie)
    {
        // Test the surface before a shared diffuse photo. The estate hill has its own shader
        // and a Standard fallback when its local Grass004 maps are unavailable.
        if (m && WykluczonaNawierzchnia.IsMatch(m.name)) return false;
        if (m && ((m.shader && m.shader.name == "Braxhorn/OsiedleTrawa") || m.name == "Osiedle: trawnik std")) return true;
        if (!m) return false;
        if (m.shader && m.shader.name == "Braxhorn/ChampionsGrass") return !m.HasProperty("_Blade") || m.GetFloat("_Blade") < .5f;
        if (SamePhoto(m, zdjecie)) return true;
        string n = m.name;
        return n.EndsWith("willa_trawnik", StringComparison.Ordinal) || n.EndsWith("prom_planter_lawn", StringComparison.Ordinal) ||
               n.EndsWith("tower_lawn", StringComparison.Ordinal);
    }

    static readonly System.Text.RegularExpressions.Regex WykluczonaNawierzchnia =
        new System.Text.RegularExpressions.Regex(
            @"(?:^|[^\p{L}])(?:boisk|muraw|sport|kort|tenis|tennis|turf|pitch|court|asfalt|asphalt|jezdni|chodnik|podjazd|krawęż|krawez|ścież|sciez|paving|paver|kerb|parking)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // One shared material per lawn slot in the finished city. Leave the source assets and
    // non-lawn submeshes alone. In a resumed scan lawnR is restored from the checkpoint.
    static int WspolnePodloze(List<MeshRenderer> trawniki, Material grass, Texture zdjecie)
    {
        int slots = 0;
        foreach (var r in trawniki)
        {
            var mats = r.sharedMaterials; bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == grass || !Trawnik(mats[i], zdjecie)) continue;
                mats[i] = grass; changed = true; slots++;
            }
            if (changed) { r.sharedMaterials = mats; EditorUtility.SetDirty(r); }
        }
        return slots;
    }

    // A playable field can be level with its lawn and have no baked floor mesh.
    // BraxSportBoisko keeps world-space axes and half-extents, including rotated courts.
    static int WykluczBoiska(Scene scene, BraxChampionsTrawa3DMaska maska)
    {
        int count = 0;
        foreach (var b in All<BraxSportBoisko>(scene))
        {
            if (!b.isActiveAndEnabled || b.pol.x <= 0f || b.pol.y <= 0f) continue;
            var os = new Vector3(b.osX.x, 0f, b.osX.z).normalized;
            if (os.sqrMagnitude < .5f) os = Vector3.right;
            var x = os * (b.pol.x + (b.gra == BraxSportBoisko.Gra.Nozna ? b.bramkaGl : 0f));
            var z = new Vector3(-os.z, 0f, os.x) * b.pol.y;
            var c = b.srodek + Vector3.up * .05f;
            maska.Przeszkoda(c - x - z, c + x - z, c + x + z);
            maska.Przeszkoda(c - x - z, c + x + z, c - x + z);
            count++;
        }
        return count;
    }

    public static void Generate(Scene scene, Transform parent)
    {
        var grass = AssetDatabase.LoadAssetAtPath<Material>(Output + "Materials/grass.mat");
        string kartaPng = BraxChampionsTrawaKartaImport.Sciezka, kartaJson = Source + "trawa-karta.json";
        if (!grass || !File.Exists(kartaPng) || !File.Exists(kartaJson))
        {
            BraxBuildQuality.Warn("A1_TRAWA_3D_MISSING grass.mat=" + (bool)grass + " card=" + File.Exists(kartaPng) + " - the lawns keep the flat photo only");
            return;
        }
        var info = JsonUtility.FromJson<Karta>(File.ReadAllText(kartaJson));
        var zdjecie = grass.GetTexture("_MainTex");

        // 1. every lawn surface (upward triangles of lawn materials) and its extent
        var renderers = All<MeshRenderer>(scene).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly).ToList();
        Paused = false;
        var scan = new Scan(renderers.Count);
        var lawnMats = new SortedDictionary<string, int>();
        if (scan.step == 0)
        {
            var cache = new Dictionary<Material, bool>(); var materials = new List<Material>();
            for (int ri = scan.cursor; ri < renderers.Count; ri++)
            {
                renderers[ri].GetSharedMaterials(materials);
                for (int slot = 0; slot < materials.Count; slot++)
                {
                    var material = materials[slot];
                    if (!material) continue;
                    if (!cache.TryGetValue(material, out bool lawn)) cache.Add(material, lawn = Trawnik(material, zdjecie));
                    if (!lawn) continue;
                    if (!scan.lawns.TryGetValue(ri, out var list)) scan.lawns.Add(ri, list = new List<int>());
                    list.Add(slot);
                    lawnMats[material.name] = lawnMats.TryGetValue(material.name, out int c) ? c + 1 : 1;
                }
                if (scan.enabled && ((ri + 1) & 4095) == 0)
                {
                    bool pressure = BraxChampionsPostep.MaloPamieci(out _, true);
                    if (pressure || ((ri + 1) & 65535) == 0) scan.Save(0, ri + 1, pressure);
                    if (pressure) return;
                }
            }
        }
        var lawnR = scan.lawns.Keys.OrderBy(i => i).Select(i => renderers[i]).ToList();
        if (lawnR.Count == 0)
        {
            if (scan.enabled) throw new InvalidDataException("BRAX_GRASS missing lawn");
            BraxBuildQuality.Warn("A1_TRAWA_3D_NO_LAWN no lawn surface in the scene"); return;
        }
        var bounds = lawnR[0].bounds;
        for (int i = 1; i < lawnR.Count; i++) bounds.Encapsulate(lawnR[i].bounds);
        scan.bounds = bounds;
        var maska = scan.mask ?? (scan.mask = new BraxChampionsTrawa3DMaska(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z, Kawalek, Przeszkody));
        if (scan.step == 0)
        {
            Debug.Log("BRAX_GRASS_MATERIALS " + string.Join(", ", lawnMats.Keys));
            scan.Save(1, 0, true);
            if (Paused) return;
            scan.step = 1; scan.cursor = 0;
        }
        // Stream a single mesh at a time. Reuse the backing storage, including for repeated
        // lawns and obstacles, with the same triangle order, submesh base vertex and fallback.
        var v = new List<Vector3>();
        var t = new List<List<int>>();
        int submeshes = 0, scanned = 0;
        Mesh last = null;
        bool ReadMesh(Mesh mesh)
        {
            scanned++;
            if (mesh == last) return true;
            last = null;
            try
            {
                mesh.GetVertices(v);
                submeshes = mesh.subMeshCount;
                while (t.Count < submeshes) t.Add(new List<int>());
                for (int i = 0; i < submeshes; i++)
                {
                    var topology = mesh.GetTopology(i);
                    if (topology == MeshTopology.Triangles || topology == MeshTopology.Quads) mesh.GetTriangles(t[i], i);
                    else t[i].Clear(); // Reused list: lines and points have no surface, never keep the previous mesh's triangles.
                }
                last = mesh;
                return true;
            }
            catch (Exception) { scan.unreadable++; return false; }
        }
        int batchStart = scan.cursor, polled = -1;
        bool Batch(int step, int current)
        {
            if (!scan.enabled || current <= batchStart) return false;
            bool poll = (scanned != polled && (scanned & 31) == 0) || ((current - batchStart) & 2047) == 0;
            polled = scanned;
            bool pressure = poll && BraxChampionsPostep.MaloPamieci(out _, true);
            if (!pressure && scanned < 512 && current - batchStart < 32768) return false;
            last = null; v = new List<Vector3>(); t = new List<List<int>>();
            scanned = 0; batchStart = current;
            scan.Save(step, current, pressure);
            GC.Collect(0);
            return pressure;
        }
        if (scan.step == 1)
        {
            for (int ri = scan.cursor; ri < lawnR.Count; ri++)
            {
                if (Batch(1, ri)) return;
                var r = lawnR[ri];
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                if (!ReadMesh(mf.sharedMesh)) continue;
                var mats = r.sharedMaterials; var m = r.localToWorldMatrix;
                for (int s = 0; s < submeshes && s < mats.Length; s++)
                {
                    if (!Trawnik(mats[s], zdjecie)) continue;
                    bool zMaska = mats[s].HasProperty("_SoilMix") && mats[s].GetFloat("_SoilMix") > 0f && mats[s].GetTexture("_Mask");
                    var tri = t[s];
                    for (int i = 0; i + 2 < tri.Count; i += 3)
                    {
                        Vector3 a = m.MultiplyPoint3x4(v[tri[i]]), b = m.MultiplyPoint3x4(v[tri[i + 1]]), c = m.MultiplyPoint3x4(v[tri[i + 2]]);
                        var n = Vector3.Cross(b - a, c - a); float len = n.magnitude;
                        if (len < 1e-8f || Mathf.Abs(n.y) / len < .95f) continue;          // the lawn's top only
                        maska.Trawnik(a, b, c, zMaska);
                    }
                }
            }
            if (scan.enabled && maska.komorekTrawnika == 0) throw new InvalidDataException("BRAX_GRASS empty mask");
            scan.Save(2, 0, true);
            if (Paused) return;
            scan.step = 2; scan.cursor = 0;
        }
        // 2. everything else standing on a lawn (renderers reaching from the lawn up to Przeszkody over it)
        var old = new HashSet<GameObject>(All<BraxClaudeTrawa>(scene).Select(c => c.gameObject));
        var players = All<BraxGymPlayer>(scene).Select(c => c.transform).ToList();      // the player walks through the grass
        if (scan.step == 2)
        {
            batchStart = scan.cursor;
            int end = scan.enabled ? Math.Min(renderers.Count, scan.cursor + (renderers.Count + 3) / 4) : renderers.Count;
            for (int ri = scan.cursor; ri < end; ri++)
            {
                if (Batch(2, ri)) return;
                var r = renderers[ri];
                var b = r.bounds;
                if (b.max.y <= maska.minY + .005f || b.min.y >= maska.maxY + Przeszkody) continue;
                if (b.max.x < bounds.min.x || b.min.x > bounds.max.x || b.max.z < bounds.min.z || b.min.z > bounds.max.z) continue;
                if (!maska.NearLawn(b.min.x, b.min.z, b.max.x, b.max.z)) continue;
                if (old.Contains(r.gameObject) || players.Any(p => r.transform.IsChildOf(p))) continue;
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                scan.lawns.TryGetValue(ri, out var lawnSlots); var m = r.localToWorldMatrix;
                if (!ReadMesh(mf.sharedMesh))
                {
                    // unreadable model: its box, if it stands on the lawn at all
                    var c = b.center; var e = b.extents;
                    Vector3 p0 = new Vector3(c.x - e.x, b.min.y, c.z - e.z), p1 = new Vector3(c.x + e.x, b.min.y, c.z - e.z),
                            p2 = new Vector3(c.x + e.x, b.max.y, c.z + e.z), p3 = new Vector3(c.x - e.x, b.max.y, c.z + e.z);
                    maska.Przeszkoda(p0, p1, p2); maska.Przeszkoda(p0, p2, p3); scan.obstacles++;
                    continue;
                }
                bool counted = false;
                for (int s = 0; s < submeshes; s++)
                {
                    if (lawnSlots != null && lawnSlots.Contains(s)) continue;           // a lawn is no obstacle to itself
                    var tri = t[s];
                    for (int i = 0; i + 2 < tri.Count; i += 3)
                    {
                        Vector3 a = m.MultiplyPoint3x4(v[tri[i]]), bb = m.MultiplyPoint3x4(v[tri[i + 1]]), c = m.MultiplyPoint3x4(v[tri[i + 2]]);
                        maska.Przeszkoda(a, bb, c);
                    }
                    counted = true;
                }
                if (counted) scan.obstacles++;
            }
            scan.Save(end == renderers.Count ? 3 : 2, end, true);
            if (Paused) return;
        }
        v = null; t = null; last = null;
        BraxChampionsZasoby.Guard2("trawa po przeszkodach");
        // 3. the soil under the trees: the lawn shader's own mask, read the way the shader samples it
        var maskTex = grass.GetTexture("_Mask") as Texture2D; Texture2D gleba = null;
        int boiska = WykluczBoiska(scene, maska);
        if (maskTex)
        {
            string path = AssetDatabase.GetAssetPath(maskTex);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                gleba = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp };
                if (!gleba.LoadImage(File.ReadAllBytes(path))) gleba = null;
            }
        }
        if (gleba)
        {
            var rect = grass.GetVector("_MaskRect");
            maska.Gleba((x, z) =>
            {
                float u = (x - rect.x) * rect.z, vMaski = (z - rect.y) * rect.w;
                return u >= 0f && u <= 1f && vMaski >= 0f && vMaski <= 1f &&
                       gleba.GetPixelBilinear(u, vMaski).r > ZiemiaOd;
            });
        }
        else BraxBuildQuality.Warn("A1_TRAWA_3D_SOIL_MASK unreadable - grass may grow on the soil rings under the trees");
        maska.Zakoncz();
        if (scan.enabled && maska.komorekTrawy == 0) throw new InvalidDataException("BRAX_GRASS no cells after filtering");

        // 4. the data, the clump, the material
        Directory.CreateDirectory(Output + "Meshes"); Directory.CreateDirectory(Output + "Materials");
        if (maska.komorekTrawy == 0)
        {
            if (gleba) UnityEngine.Object.DestroyImmediate(gleba);
            BraxBuildQuality.Warn("A1_TRAWA_3D_EMPTY no lawn cell left, previous detail retained");
            return;
        }
        var dane = ScriptableObject.CreateInstance<BraxChampionsTrawa3DDane>();
        int latki = maska.Zapisz(dane, out int pelne, out int czesciowe);
        string danePath = Output + "trawa3d_dane.asset"; AssetDatabase.DeleteAsset(danePath); AssetDatabase.CreateAsset(dane, danePath);
        var mesh = Kepa(KartaSzer * K, KartaWys * K);
        string meshPath = Output + "Meshes/trawa3d_kepa.asset"; AssetDatabase.DeleteAsset(meshPath); AssetDatabase.CreateAsset(mesh, meshPath);
        var mat = Material(grass, info);
        string matPath = Output + "Materials/trawa3d_karta.mat"; AssetDatabase.DeleteAsset(matPath); AssetDatabase.CreateAsset(mat, matPath);

        // 5. the old blades go, the new grass comes
        int podloza = WspolnePodloze(lawnR, grass, zdjecie);
        Debug.Log("A1_TRAWA_MIASTO sharedGroundSlots=" + podloza + " sportsExcluded=" + boiska);
        int oldTufts = 0, oldObjects = 0;
        foreach (var c in All<BraxClaudeTrawa>(scene).ToList())
        {
            oldTufts += c.dane && c.dane.kepy != null ? c.dane.kepy.Length : 0; oldObjects++;
            var g = c.gameObject; UnityEngine.Object.DestroyImmediate(c);
            if (g.transform.childCount == 0 && g.GetComponents<Component>().Length == 1) UnityEngine.Object.DestroyImmediate(g);
        }
        // Powtórna generacja w tej samej scenie nie ma zostawić drugiego rysownika.
        const string nazwaTrawy = "Miasto Mistrzow | trawa 3D (Poly Haven Grass Bermuda 01)";
        var poprzednie = All<BraxChampionsTrawa3D>(scene).Where(t => t.gameObject.name == nazwaTrawy).ToList();
        var draw = poprzednie.FirstOrDefault();
        if (!draw)
        {
            var o = new GameObject(nazwaTrawy);
            if (parent) o.transform.SetParent(parent, false);
            draw = o.AddComponent<BraxChampionsTrawa3D>();
        }
        for (int i = 1; i < poprzednie.Count; i++) UnityEngine.Object.DestroyImmediate(poprzednie[i]);
        draw.dane = dane; draw.siatka = mesh; draw.material = mat;
        draw.krok = Krok * K; draw.zasieg = Zasieg; draw.skalaMin = .85f; draw.skalaMax = 1.2f; draw.naKlatke = 8;
        EditorUtility.SetDirty(draw);

        long cells = maska.komorekTrawy; float area = cells * maska.komorka * maska.komorka;
        Debug.Log("A1_TRAWA_3D lawnMaterials=[" + string.Join(", ", lawnMats.Select(p => p.Key + " x" + p.Value)) + "] lawnRenderers=" + lawnR.Count +
                  " lawnTriangles=" + maska.trojkatyTrawnika + " lawnCells=" + maska.komorekTrawnika + " blocked=" + maska.komorekZablokowanych +
                  " soil=" + maska.komorekGleby + " edge=" + maska.komorekKrawedzi + " grassCells=" + cells + " grassArea=" + Mathf.RoundToInt(area) +
                  " units2 obstacleRenderers=" + scan.obstacles + " obstacleTriangles=" + maska.trojkatyPrzeszkod + " unreadable=" + scan.unreadable +
                  " patches=" + latki + " full=" + pelne + " partial=" + czesciowe + " bytes=" + dane.bity.Length +
                  " card=" + info.plants + " plants replacedOldBlades=" + oldObjects + " (" + oldTufts + " tufts)");
        if (cells == 0) BraxBuildQuality.Warn("A1_TRAWA_3D_EMPTY no lawn cell left for the grass");
        if (gleba) UnityEngine.Object.DestroyImmediate(gleba);
    }

    // three cards crossed every 60 degrees, roots 3 cm under the ground (a leaning clump never floats), normals up
    static Mesh Kepa(float w, float h)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float pod = .03f * K;
        for (int q = 0; q < 3; q++)
        {
            float a = q * Mathf.PI / 3f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (w * .5f);
            int b = v.Count;
            v.Add(-d + Vector3.down * pod); v.Add(d + Vector3.down * pod); v.Add(d + Vector3.up * h); v.Add(-d + Vector3.up * h);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }
        var mesh = new Mesh { name = "Mistrzowie trawa 3D kepa" };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
        mesh.RecalculateBounds();
        var bb = mesh.bounds; bb.Expand(new Vector3(.1f, .1f, .1f) * K); mesh.bounds = bb;
        return mesh;
    }

    static Material Material(Material grass, Karta info)
    {
        var shader = Shader.Find("Braxhorn/ChampionsTrawaKarta");
        if (!shader) throw new InvalidOperationException("Champions 3D grass shader missing");
        var karta = AssetDatabase.LoadAssetAtPath<Texture2D>(BraxChampionsTrawaKartaImport.Sciezka);
        var m = new Material(shader) { name = "Mistrzowie trawa 3D", enableInstancing = true, renderQueue = (int)RenderQueue.AlphaTest };
        m.SetTexture("_MainTex", karta);
        // the card's mean (with the root shade) brought per channel to the lawn's green
        var cel = BraxChampionsGrass.LawnLinear();
        var k = info.linear_nasada != null && info.linear_nasada.Length == 3 ? info.linear_nasada : info.linear;
        m.color = new Color(Mathf.Min(4f, cel.x / Mathf.Max(k[0], .001f)), Mathf.Min(4f, cel.y / Mathf.Max(k[1], .001f)), Mathf.Min(4f, cel.z / Mathf.Max(k[2], .001f))).gamma;
        m.SetFloat("_Cutoff", .5f);
        m.SetFloat("_Zasieg", Zasieg); m.SetFloat("_Blisko", Blisko); m.SetFloat("_Pas", Pas);
        m.SetFloat("_Nasada", info.nasada); m.SetFloat("_NasadaPas", info.nasada_pas);
        m.SetFloat("_Wiatr", .02f * K); m.SetFloat("_Gloss", .12f);
        // the lawn's own patches, dry spots and mowing stripes (the same photo and values as the flat lawn)
        m.SetTexture("_LawnTex", grass.GetTexture("_MainTex"));
        foreach (var p in new[] { "_MacroTile", "_MacroMix", "_MacroMean", "_DryMix", "_DryMean", "_DryThr", "_DryGain", "_Stripe", "_StripeMix" })
            if (grass.HasProperty(p)) m.SetFloat(p, grass.GetFloat(p));
        if (grass.HasProperty("_Dry")) m.SetVector("_Dry", grass.GetVector("_Dry"));
        return m;
    }
}

// the card: sRGB with its alpha, mipmaps that keep the plants' coverage (no thinning or shimmering far away), clamped,
// 2048 px; ASTC 6x6 on the phone like the region's other maps
public sealed class BraxChampionsTrawaKartaImport : AssetPostprocessor
{
    public const string Sciezka = "Assets/Source/Mistrzowie/Textures/grass_bermuda_01_karta.png";
    public override uint GetVersion() => 1;
    void OnPreprocessTexture()
    {
        if (assetPath != Sciezka) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default; t.textureShape = TextureImporterShape.Texture2D;
        t.sRGBTexture = true; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = true;
        t.mipmapEnabled = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .5f;
        t.npotScale = TextureImporterNPOTScale.None; t.isReadable = false; t.streamingMipmaps = false;
        t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4;
        t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ;
        var a = t.GetPlatformTextureSettings("Android");
        a.name = "Android"; a.overridden = true; a.maxTextureSize = 2048; a.format = TextureImporterFormat.ASTC_6x6; a.compressionQuality = 100;
        t.SetPlatformTextureSettings(a);
    }
}

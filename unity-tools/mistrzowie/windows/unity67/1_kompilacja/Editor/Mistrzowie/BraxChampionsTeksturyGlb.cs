using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;

// TEKSTURY Z PLIKÓW GLB SKOMPRESOWANE NA TELEFON (właściciel 13.11.2026 09:54: „dlaczego to tak dużo waży … to jest
// niemożliwe przez dwa filmy”). APK 43 (2,56 GB) rozebrany na części: filmy 333 MB, a ~2 GB tekstur (liczone po
// rozpakowaniu) to obrazy zaszyte w plikach .glb, które glTFast 6.20 importuje BEZ kompresji (RGBA32/ARGB32/RGB24;
// glTFast nie ma takiego ustawienia). Łodzie HarborBeach 824 MB, Prywatne/Miasto 724 MB, kasyno T11, metro, VIP:
// jedna tekstura 2048² = 22 MB zamiast ~2 MB w ASTC — w paczce i w pamięci telefonu przy każdym wczytanym kawałku.
// Ostatni krok przed podziałem sceny na obszary (BraxChampionsBuild):
//   - dla każdej nieskompresowanej tekstury z .glb używanej przez renderer sceny jej ORYGINALNY obraz (PNG/JPEG z bloku
//     BIN pliku .glb, bajt w bajt) trafia do Assets/PlayableGenerated/Mistrzowie/TeksturyGlb jako zwykły plik obrazu,
//     importowany z kompresją ASTC 6x6 (mipmapy, bez kopii do odczytu, rozdzielczość bez zmian, najwyżej 4096);
//   - materiał z taką teksturą dostaje kopię (PlayableGenerated/Mistrzowie/MaterialyGlb) z podpiętymi skompresowanymi
//     obrazami; renderer sceny wskazuje na kopię. Pliki .glb, ich meta i pliki innych rejonów — nietknięte.
//   - GUID pliku obrazu jest stały (z nazwy), więc zapisana pamięć importu (Library) nie kompresuje go drugi raz.
// Obraz, którego nie da się jednoznacznie znaleźć w pliku (dwa obrazy o tej samej nazwie, obraz zewnętrzny, WebP/KTX),
// zostaje oryginalny — nigdy pusta tekstura. Błąd całego kroku = scena bez zmian (nie jest zapisywana), build idzie dalej.
public static class BraxChampionsTeksturyGlb
{
    public const string Folder = "Assets/PlayableGenerated/Mistrzowie/TeksturyGlb";
    const string MatFolder = "Assets/PlayableGenerated/Mistrzowie/MaterialyGlb";

    [Serializable] sealed class GImage { public string name; public string mimeType; public string uri; public int bufferView; }
    [Serializable] sealed class GView { public int buffer; public int byteOffset; public int byteLength; }
    [Serializable] sealed class GRoot { public GImage[] images; public GView[] bufferViews; }

    sealed class Obraz { public int index; public long offset; public int length; public string ext; }
    // 24.11 (#54 killed for memory in this step): a file is no longer held whole - only its JSON is read, each image is
    // copied straight from the file (the boats' .glb alone is 824 MB, and every file used to stay in memory to the end)
    sealed class Plik { public string path; public Dictionary<string, Obraz> poNazwie; }

    static bool Nieskompresowana(TextureFormat f) =>
        f == TextureFormat.RGBA32 || f == TextureFormat.ARGB32 || f == TextureFormat.RGB24 || f == TextureFormat.BGRA32;

    static bool Glb(string path) => path.EndsWith(".glb", StringComparison.OrdinalIgnoreCase);

    // the images of one .glb by the name glTFast gives the texture (GltfImport.GetTextureName: image name or "image_<i>");
    // a name used twice maps to null (ambiguous -> the texture stays as it is)
    static byte[] Bajty(FileStream f, long offset, int n)
    {
        var b = new byte[n]; f.Seek(offset, SeekOrigin.Begin);
        int got = 0; while (got < n) { int r = f.Read(b, got, n - got); if (r <= 0) return null; got += r; }
        return b;
    }

    static Plik Czytaj(string path)
    {
        using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        long size = f.Length;
        var h = size >= 20 ? Bajty(f, 0, 20) : null;
        if (h == null || BitConverter.ToUInt32(h, 0) != 0x46546C67u) return null;                  // "glTF"
        int jsonLen = BitConverter.ToInt32(h, 12);
        if (BitConverter.ToUInt32(h, 16) != 0x4E4F534Au || jsonLen <= 0 || 20L + jsonLen > size) return null;   // "JSON"
        var js = Bajty(f, 20, jsonLen); if (js == null) return null;
        long p = 20L + jsonLen, bin = -1, binLen = 0;
        var bh = p + 8 <= size ? Bajty(f, p, 8) : null;
        if (bh != null && BitConverter.ToUInt32(bh, 4) == 0x004E4942u) { binLen = BitConverter.ToUInt32(bh, 0); bin = p + 8; }  // "BIN\0"
        var root = JsonUtility.FromJson<GRoot>(Encoding.UTF8.GetString(js));
        var plik = new Plik { path = path, poNazwie = new Dictionary<string, Obraz>() };
        if (root?.images == null) return plik;
        for (int i = 0; i < root.images.Length; i++)
        {
            var img = root.images[i];
            string nazwa = string.IsNullOrEmpty(img.name) ? "image_" + i : img.name;
            Obraz o = null;
            if (string.IsNullOrEmpty(img.uri) && bin >= 0 && root.bufferViews != null && img.bufferView >= 0 && img.bufferView < root.bufferViews.Length)
            {
                var v = root.bufferViews[img.bufferView];
                long start = bin + v.byteOffset;
                if (v.buffer == 0 && v.byteLength > 8 && v.byteOffset >= 0 && (long)v.byteOffset + v.byteLength <= binLen && start + v.byteLength <= size)
                {
                    // the bytes must really be the image the JSON says: PNG or JPEG signature
                    var b = Bajty(f, start, 4);
                    bool png = b != null && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47;
                    bool jpg = b != null && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
                    if (png || jpg) o = new Obraz { index = i, offset = start, length = v.byteLength, ext = png ? "png" : "jpg" };
                }
            }
            if (plik.poNazwie.ContainsKey(nazwa)) plik.poNazwie[nazwa] = null; else plik.poNazwie[nazwa] = o;
        }
        return plik;
    }

    public const long MinPamiecMB = 6144;
    // MemAvailable + SwapFree (/proc/meminfo, Linux CI), -1 where it cannot be read (the step then runs)
    static long WolnaPamiecMB()
    {
        try
        {
            if (!File.Exists("/proc/meminfo")) return -1;
            long kb = 0; int n = 0;
            foreach (var l in File.ReadAllLines("/proc/meminfo"))
                if (l.StartsWith("MemAvailable:") || l.StartsWith("SwapFree:"))
                {
                    var num = new string(l.Where(char.IsDigit).ToArray());
                    if (long.TryParse(num, out long v)) { kb += v; n++; }
                }
            return n == 2 ? kb / 1024 : -1;
        }
        catch (Exception) { return -1; }
    }

    static string StalyGuid(string klucz)
    {
        using (var md5 = MD5.Create())
            return string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes("brax-champions-glb-texture/" + klucz)).Select(x => x.ToString("x2")));
    }

    // Resolve disk paths without forcing Unity to decompress unrelated 2K textures.
    // Unknown paths and material variants retain the original per-slot inspection.
    static bool MayContainGlb(Material m)
    {
        if (m.isVariant) return true;
        using var serialized = new SerializedObject(m);
        var slots = serialized.FindProperty("m_SavedProperties.m_TexEnvs");
        if (slots == null || !slots.isArray) return true;
        for (int i = 0; i < slots.arraySize; i++)
        {
            var field = slots.GetArrayElementAtIndex(i).FindPropertyRelative("second.m_Texture");
            if (field == null || field.propertyType != SerializedPropertyType.ObjectReference) return true;
            EntityId id = field.objectReferenceEntityIdValue;
            if (id == EntityId.None) continue;
            string path = AssetDatabase.GetAssetPath(id);
            if (string.IsNullOrEmpty(path) || Glb(path)) return true;
        }
        return false;
    }

    /// <summary>Swaps the uncompressed .glb textures of the scene's renderers for compressed copies and saves the scene.
    /// Returns the number of textures swapped.</summary>
    public static int Zastosuj(Scene scene)
    {
        var t0 = DateTime.UtcNow;
        var renderers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).ToArray();

        // 1. every uncompressed .glb texture used by a material of the scene
        var inspected = new HashSet<Material>();
        var candidates = new HashSet<Material>();
        var pliki = new Dictionary<string, Plik>();
        var plan = new Dictionary<Texture2D, string>();                     // texture -> image file to write
        int pominiete = 0; long przed = 0;
        foreach (var r in renderers)
        foreach (var m in r.sharedMaterials)
        {
            if (!m || !inspected.Add(m) || !MayContainGlb(m)) continue;
            candidates.Add(m);
            foreach (int id in m.GetTexturePropertyNameIDs())
            {
                var tex = m.GetTexture(id) as Texture2D;
                if (!tex || plan.ContainsKey(tex) || !Nieskompresowana(tex.format)) continue;
                string path = AssetDatabase.GetAssetPath(tex);
                if (string.IsNullOrEmpty(path) || !Glb(path)) continue;
                if (!pliki.TryGetValue(path, out var plik)) { try { plik = Czytaj(path); } catch (Exception) { plik = null; } pliki[path] = plik; }
                if (plik == null || !plik.poNazwie.TryGetValue(tex.name, out var o) || o == null) { pominiete++; plan[tex] = null; continue; }
                bool liniowa = !GraphicsFormatUtility.IsSRGBFormat(tex.graphicsFormat);
                string zawijanie = tex.wrapModeU == TextureWrapMode.Clamp ? "__clamp" : tex.wrapModeU == TextureWrapMode.Mirror ? "__mirror" : "";
                string plikObrazu = Folder + "/" + AssetDatabase.AssetPathToGUID(path) + "/" + o.index + (liniowa ? "__lin" : "") + zawijanie + "." + o.ext;
                plan[tex] = plikObrazu;
                przed += Mathf.RoundToInt(tex.width * tex.height * (tex.format == TextureFormat.RGB24 ? 3 : 4) * (tex.mipmapCount > 1 ? 1.333f : 1f));
                if (!File.Exists(plikObrazu))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(plikObrazu));
                    byte[] obraz;
                    using (var src = new FileStream(plik.path, FileMode.Open, FileAccess.Read, FileShare.Read)) obraz = Bajty(src, o.offset, o.length);
                    if (obraz == null) { pominiete++; plan[tex] = null; continue; }
                    File.WriteAllBytes(plikObrazu, obraz);
                    File.WriteAllText(plikObrazu + ".meta", "fileFormatVersion: 2\nguid: " + StalyGuid(plikObrazu.Substring(Folder.Length + 1)) + "\n");
                }
            }
        }
        pliki.Clear();
        int doZamiany = plan.Values.Count(v => v != null);
        if (doZamiany == 0)
        {
            Debug.Log("BRAX_GLB_TEXTURES none to compress (skipped " + pominiete + ")");
            return 0;
        }

        // 2. the images are imported compressed (BraxChampionsTeksturyGlbImport) - unless the machine is short of memory:
        // #54 was killed (exit 137) right here with 2.2 GB of RAM and 1 GB of swap left; without the swap the scene stays
        // as it was (as in #52, where none of the 250 images loaded) and the build goes on
        long wolne = WolnaPamiecMB();
        if (wolne >= 0 && wolne < MinPamiecMB)
        {
            BraxBuildQuality.Warn("DO POPRAWKI BRAX_GLB_TEXTURES skipped: " + wolne + " MB of memory + swap free < " + MinPamiecMB + " MB (" + doZamiany + " images left uncompressed)");
            return 0;
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 3. a copy of every material that uses one of them, each copy's slots waiting for their image (not loaded yet)
        var kopie = new Dictionary<Material, Material>();
        var sloty = new Dictionary<string, List<(Material kopia, int id)>>();       // image file -> the copies' slots
        foreach (var r in renderers)
        foreach (var m in r.sharedMaterials)
        {
            if (!m || !candidates.Contains(m) || kopie.ContainsKey(m)) continue;
            Material c = null;
            foreach (int id in m.GetTexturePropertyNameIDs())
            {
                if (!(m.GetTexture(id) is Texture2D t) || !plan.TryGetValue(t, out var plikObrazu) || plikObrazu == null) continue;
                if (c == null) c = new Material(m) { name = m.name };
                if (!sloty.TryGetValue(plikObrazu, out var l)) sloty[plikObrazu] = l = new List<(Material, int)>();
                l.Add((c, id));
            }
            kopie[m] = c;
        }

        // 4. the images one at a time: loaded, put into their slots, let go again. #55 (24.11) was killed (exit 137) when
        // they were loaded all at once and kept: every ASTC image is decompressed for the editor's software GPU (a 4096 one
        // ~85 MB), ~250 of them on top of the 12 GB the built scene already holds. Short of memory midway: the rest stay
        // original (as in #52), the build goes on.
        var zamienione = new HashSet<Material>(); int nowych = 0; long po = 0;
        foreach (var kv in sloty)
        {
            long w = WolnaPamiecMB();
            if (w >= 0 && w < MinPamiecMB)
            {
                BraxBuildQuality.Warn("DO POPRAWKI BRAX_GLB_TEXTURES stopped: " + w + " MB of memory + swap free < " + MinPamiecMB + " MB (" + (sloty.Count - nowych) + " images left uncompressed)");
                break;
            }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(kv.Key);
            if (!t) { pominiete++; Debug.LogWarning("BRAX_GLB_TEXTURES not imported: " + kv.Key); continue; }
            foreach (var (c, id) in kv.Value) { c.SetTexture(id, t); zamienione.Add(c); }
            po += (long)(Mathf.CeilToInt(t.width / 6f) * Mathf.CeilToInt(t.height / 6f) * 16 * (t.mipmapCount > 1 ? 1.333f : 1f));
            nowych++;
            Resources.UnloadAsset(t);                     // the materials keep the reference (the asset reloads when it is used)
        }

        // 5. the copies that got at least one compressed image are saved; the scene's renderers point at them
        BraxChampionsMeshBatch.Folder(MatFolder);
        var zapisane = new Dictionary<Material, Material>();
        foreach (var kv in kopie)
        {
            if (kv.Value == null || !zamienione.Contains(kv.Value)) continue;
            var m = kv.Key;
            string nazwa = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string g, out long lid) ? g + "_" + lid.ToString("x") : Guid.NewGuid().ToString("N");
            BraxZapisAssetu.Utworz(kv.Value, MatFolder + "/" + nazwa + ".mat");
            zapisane[m] = kv.Value;
        }
        int rendererow = 0;
        foreach (var r in renderers)
        {
            var mats = r.sharedMaterials; bool zmiana = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] && zapisane.TryGetValue(mats[i], out var c)) { mats[i] = c; zmiana = true; }
            if (!zmiana) continue;
            r.sharedMaterials = mats;
            if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            EditorUtility.SetDirty(r);
            rendererow++;
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("scene not saved after the texture swap");
        // the .glb's uncompressed originals are no longer used by the scene: out of memory before the player is built
        plan.Clear(); kopie.Clear(); sloty.Clear();
        EditorUtility.UnloadUnusedAssetsImmediate();
        GC.Collect();

        Debug.Log("BRAX_GLB_TEXTURES compressed=" + nowych + " skipped=" + pominiete + " materials=" + zapisane.Count +
                  " renderers=" + rendererow + " before~" + (przed >> 20) + " MB after~" + (po >> 20) + " MB t=" +
                  (DateTime.UtcNow - t0).TotalSeconds.ToString("F0") + " s");
        return nowych;
    }
}

// the import settings of the extracted images: ASTC 6x6 on Android, mipmaps, no CPU copy, the original resolution
// ("__lin" = data image read linear by glTFast: normals, metallic-roughness, occlusion; "__clamp"/"__mirror" = wrap)
public sealed class BraxChampionsTeksturyGlbImport : AssetPostprocessor
{
    public override int GetPostprocessOrder() { return 200; }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BraxChampionsTeksturyGlb.Folder + "/")) return;
        var t = (TextureImporter)assetImporter;
        string n = Path.GetFileNameWithoutExtension(assetPath);
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !n.Contains("__lin");
        t.mipmapEnabled = true; t.isReadable = false; t.anisoLevel = 4;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
        t.wrapMode = n.Contains("__clamp") ? TextureWrapMode.Clamp : n.Contains("__mirror") ? TextureWrapMode.Mirror : TextureWrapMode.Repeat;
        t.maxTextureSize = 4096; t.textureCompression = TextureImporterCompression.Compressed;
        var ps = t.GetPlatformTextureSettings("Android");
        ps.name = "Android"; ps.overridden = true; ps.maxTextureSize = 4096;
        ps.format = TextureImporterFormat.ASTC_6x6; ps.textureCompression = TextureImporterCompression.Compressed;
        ps.compressionQuality = 50;                                                    // normal (R1 3.11: 100 = minutes per image)
        t.SetPlatformTextureSettings(ps);
    }
}

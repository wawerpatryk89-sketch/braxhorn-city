using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Tekstury wyjęte z modeli .glb przez unity-tools/claude/odchudzanie_modeli.py (folder _tekstury_glb obok modelu).
// glTFast w edytorze bierze ten asset zamiast tworzyć nieskompresowaną kopię RGBA32 — tu ustawiamy kompresję platformy
// (ETC2 na Androidzie, DXT w przeglądarce), limit 1K na telefonie i w przeglądarce (9.11: powrót z 2K — waga APK), mipmapy + streaming, brak kopii do odczytu.
// „__lin” w nazwie = obraz danych (normalne, chropowatość/metal, okluzja) → bez sRGB, tak jak oczekuje glTFast.
// Normalne zostają typu Default (glTFast i CityStaticPBR czytają XYZ, nie DXT5nm).
public sealed class BraxClaudeGlbTekstury : AssetPostprocessor
{
    [System.Serializable] sealed class Model { public string model; public int obrazy; }
    [System.Serializable] sealed class Raport { public Model[] glb; }

    // Bezpiecznik kolejności importu: gdyby model .glb zaimportował się przed swoimi teksturami (glTFast nie znalazłby
    // assetu i materiały zostałyby bez map). W R1 wystarczy brak jednej wymaganej mapy do ponowienia importu.
    public static void Sprawdz()
    {
        const string path = "Assets/PlayableGenerated/odchudzanie.json";
        if (!File.Exists(path)) { Debug.Log("BRAXHORN_GLB_TEKSTURY: brak raportu odchudzania (krok CI pominięty)"); return; }
        var rep = JsonUtility.FromJson<Raport>(File.ReadAllText(path));
        int ok = 0, again = 0, still = 0;
        foreach (var m in rep.glb ?? new Model[0])
        {
            string glb = "Assets/" + m.model;
            if (m.obrazy <= 0 || !File.Exists(glb)) continue;
            if (Textured(glb, true)) { ok++; continue; }
            AssetDatabase.ImportAsset(glb, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            if (Textured(glb)) again++;
            else { still++; Debug.LogWarning("DO POPRAWKI: " + glb + " brakujące tekstury po ponownym imporcie"); }
        }
        Debug.Log("BRAXHORN_GLB_TEKSTURY: modele z teksturami " + ok + ", zaimportowane ponownie " + again + ", nadal bez tekstur " + still);
    }

    // Tylko nagłówek JSON, bez ładowania geometrii i obrazów z części BIN.
    [System.Serializable] sealed class Obraz { public string uri; }
    [System.Serializable] sealed class Tekstura { public int source = -1; }
    [System.Serializable] sealed class Mapa { public int index = -1; }
    [System.Serializable] sealed class Pbr { public Mapa baseColorTexture, metallicRoughnessTexture; }
    [System.Serializable] sealed class Powierzchnia
    {
        public Pbr pbrMetallicRoughness;
        public Mapa normalTexture, occlusionTexture;
    }
    [System.Serializable] sealed class Naglowek
    {
        public Obraz[] images;
        public Tekstura[] textures;
        public Powierzchnia[] materials;
    }

    static Naglowek Opis(string glb)
    {
        using (var r = new BinaryReader(File.OpenRead(glb)))
        {
            if (r.BaseStream.Length < 20 || r.ReadUInt32() != 0x46546c67 || r.ReadUInt32() != 2) return null;
            uint calosc = r.ReadUInt32(), ile = r.ReadUInt32();
            if (r.ReadUInt32() != 0x4e4f534a || ile > 8 * 1024 * 1024 || 20L + ile > calosc || calosc > r.BaseStream.Length) return null;
            return JsonUtility.FromJson<Naglowek>(System.Text.Encoding.UTF8.GetString(r.ReadBytes((int)ile)).TrimEnd('\0'));
        }
    }

    // Jedna tekstura dowolnego materiału nie dowodzi, że kolor, normalna i chropowatość
    // mają właściwe pliki. Nie wymagamy map, których autor modelu nie zadeklarował.
    internal static bool Textured(string glb, bool przedPonowieniem = false)
    {
        var materialy = AssetDatabase.LoadAllAssetsAtPath(glb).OfType<Material>().ToArray();
        bool jakakolwiek = materialy.Any(m => m.GetTexturePropertyNames().Any(n => m.GetTexture(n)));
        if (BraxRejonBuildu.Rejon != "miasto" ||
            !glb.StartsWith("Assets/Source/Prywatne/Miasto/", System.StringComparison.Ordinal)) return jakakolwiek;
        try
        {
            var opis = Opis(glb);
            if (opis?.materials == null || opis.textures == null || opis.images == null) return jakakolwiek;
            string katalog = Path.GetDirectoryName(glb).Replace('\\', '/');
            var braki = new HashSet<string>(System.StringComparer.Ordinal);
            void SprawdzSlot(Mapa mapa, string slot)
            {
                if (mapa == null || mapa.index < 0 || mapa.index >= opis.textures.Length) return;
                int nr = opis.textures[mapa.index].source;
                if (nr < 0 || nr >= opis.images.Length) return;
                string uri = opis.images[nr].uri;
                if (string.IsNullOrEmpty(uri) || uri.StartsWith("data:")) return;
                string plik = System.Uri.UnescapeDataString(uri).Replace('\\', '/');
                if (plik.StartsWith("./")) plik = plik.Substring(2);
                if ((!plik.StartsWith("_tekstury/") && !plik.StartsWith("_tekstury_glb/")) || plik.Contains("../")) return;
                string cel = katalog + "/" + plik;
                if (materialy.Any(m => m.HasProperty(slot) && m.GetTexture(slot) &&
                    AssetDatabase.GetAssetPath(m.GetTexture(slot)) == cel)) return;
                if (braki.Add(slot + " " + plik) && przedPonowieniem && File.Exists(cel) &&
                    !AssetDatabase.LoadAssetAtPath<Texture2D>(cel))
                    AssetDatabase.ImportAsset(cel, ImportAssetOptions.ForceSynchronousImport);
            }
            foreach (var mat in opis.materials)
            {
                SprawdzSlot(mat.pbrMetallicRoughness?.baseColorTexture, "baseColorTexture");
                SprawdzSlot(mat.pbrMetallicRoughness?.metallicRoughnessTexture, "metallicRoughnessTexture");
                SprawdzSlot(mat.normalTexture, "normalTexture");
                SprawdzSlot(mat.occlusionTexture, "occlusionTexture");
            }
            if (braki.Count == 0) return jakakolwiek;
            if (!przedPonowieniem)
                Debug.LogWarning("BRAX_R1_GLB_MAPY " + glb + " braki=" + braki.Count + " " + string.Join(" | ", braki.Take(6)));
            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("BRAX_R1_GLB_MAPY " + glb + " błąd odczytu " + e.Message);
            return jakakolwiek;
        }
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/_tekstury_glb/")) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !System.IO.Path.GetFileNameWithoutExtension(assetPath).EndsWith("__lin");
        t.mipmapEnabled = true; t.streamingMipmaps = true;
        t.isReadable = false; t.anisoLevel = 4;
        // Dane liniowe i kolor oglądane pod kątem mają tę samą filtrację co skany.
        if (assetPath.StartsWith("Assets/Source/Prywatne/Miasto/"))
        {
            t.textureShape = TextureImporterShape.Texture2D;
            t.anisoLevel = 8; t.filterMode = FilterMode.Trilinear;
        }
        t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
        t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.Compressed;
        foreach (var platform in new[] { "Android", "WebGL" })
        {
            var ps = t.GetPlatformTextureSettings(platform);
            ps.name = platform; ps.overridden = true; ps.maxTextureSize = 1024;
            // 10.12: drobna elektronika właściciela w sklepie RTV·GSM (26 modeli × do 13 obrazów) — 512 na telefonie
            if (assetPath.Contains("/bydgoszcz_elektronika/")) ps.maxTextureSize = 512;
            ps.format = TextureImporterFormat.Automatic; ps.textureCompression = TextureImporterCompression.Compressed;
            ps.compressionQuality = 50;
            if (platform == "Android" && BraxMiastoAssetyTekstury.BliskieR1(assetPath))
                BraxMiastoAssetyTekstury.ProfilAndroid(ps);
            else if (platform == "Android" && BraxRejonBuildu.Rejon == "miasto" &&
                     assetPath.StartsWith("Assets/Source/Prywatne/Miasto/bydgoszcz_elektronika/") && t.sRGBTexture)
            {
                // Napisy na urządzeniach zachowują do 1K, pomocnicze mapy danych pozostają przy 512.
                ps.maxTextureSize = 1024;
                ps.format = TextureImporterFormat.ASTC_6x6;
                ps.compressionQuality = 100;
            }
            t.SetPlatformTextureSettings(ps);
        }
    }
}

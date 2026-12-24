#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// OBRAZY W FORMACIE TELEFONU. Przebiegi 14 i 15: „ETC1 compressed textures are not supported when publishing to Standalone”, 27 obrazów z aut kolekcji, i Unity
// przerywa zapis pliku danych. Obrazy KTX2 w .glb wtyczka zamienia przy imporcie na ETC, bo taki format zna maszyna budująca. ktx_na_png.mjs wyjmuje te same
// obrazy do PNG, a tu materiały dostają je w BC7 (format kart PC, dokładniejszy niż ETC). Model, siatki, kolory i ustawienia materiałów zostają bez zmian.
public static class BraxWindowsFormaty
{
    public const string Kat = "Assets/Windows/ObrazyAut", Spis = "TeksturyKtx/spis.json";
    [Serializable] class Obraz { public int nr; public string nazwa, plik; public int w, h; public bool alfa, liniowy; }
    [Serializable] class Model { public string glb, folder; public Obraz[] obrazy; }
    [Serializable] class Dane { public Model[] modele; }
    static Dictionary<string, Model> modele; static readonly HashSet<string> brak = new HashSet<string>(); static int podmian;

    /// <summary>format, którego karta graficzna komputera nie zna</summary>
    public static bool Telefonu(Texture t) => t is Texture2D a ? Telefonu(a.format.ToString()) : t is Cubemap c ? Telefonu(c.format.ToString()) : t is Texture2DArray r && Telefonu(r.format.ToString());
    static bool Telefonu(string f) => f.StartsWith("ETC") || f.StartsWith("EAC") || f.StartsWith("ASTC") || f.StartsWith("PVRTC");

    /// <summary>raz, przed podziałem danych: wszystkie materiały zapisane w projekcie</summary>
    public static void Materialy()
    {
        if (!File.Exists(Spis)) throw new FileNotFoundException("Brak " + Spis + " (ktx_na_png.mjs)");
        modele = JsonUtility.FromJson<Dane>(File.ReadAllText(Spis)).modele.ToDictionary(m => m.glb); int mat = 0, przed = podmian;
        foreach (var p in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(p => p.EndsWith(".mat")).ToArray())
        {
            if (!AssetDatabase.GetDependencies(p, false).Any(modele.ContainsKey)) continue; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m && Popraw(m)) { EditorUtility.SetDirty(m); mat++; }
        }
        AssetDatabase.SaveAssets(); Debug.Log("BRAX_FORMAT modeli z obrazami KTX " + modele.Count + ", poprawione materiały " + mat + ", obrazy " + (podmian - przed)); if (brak.Count > 0) throw new InvalidDataException("Brak obrazów PC: " + string.Join(", ", brak.Take(20)));
    }

    /// <summary>materiały, które siedzą w samej scenie albo w pliku modelu; w pamięci, plik sceny się nie zmienia</summary>
    public static int Scena(GameObject[] korzenie, bool tworz)
    {
        if (modele == null) return 0; int n = 0; foreach (var k in korzenie) foreach (var r in k.GetComponentsInChildren<Renderer>(true))
        {
            var l = r.sharedMaterials; bool zmiana = false; for (int i = 0; i < l.Length; i++)
            {
                if (!l[i]) continue; string p = AssetDatabase.GetAssetPath(l[i]); if (string.IsNullOrEmpty(p)) { if (Popraw(l[i])) n++; continue; }
                if (!modele.ContainsKey(p) || !Obrazy(l[i]).Any(x => Telefonu(x))) continue; var nowy = Kopia(l[i], p, tworz); if (nowy) { l[i] = nowy; zmiana = true; n++; }
            }
            if (zmiana) r.sharedMaterials = l;
        }
        return n;
    }

    static Material Kopia(Material m, string glb, bool tworz)
    {
        if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string g, out long id)) return null; string p = Kat + "/Materialy/" + modele[glb].folder + "_" + id + ".mat"; var jest = AssetDatabase.LoadAssetAtPath<Material>(p); if (jest || !tworz) return jest;
        var nowy = new Material(m) { name = m.name }; Popraw(nowy); Directory.CreateDirectory(Kat + "/Materialy"); AssetDatabase.CreateAsset(nowy, p); return nowy;
    }

    static IEnumerable<Texture> Obrazy(Material m) { var l = new SerializedObject(m).FindProperty("m_SavedProperties.m_TexEnvs"); for (int i = 0; l != null && i < l.arraySize; i++) if (l.GetArrayElementAtIndex(i).FindPropertyRelative("second.m_Texture").objectReferenceValue is Texture t && t) yield return t; }

    // wszystkie zapisane pola materiału, także te, których obecne cieniowanie nie pokazuje; przesunięcie i skala obrazu zostają
    static bool Popraw(Material m)
    {
        var so = new SerializedObject(m); var l = so.FindProperty("m_SavedProperties.m_TexEnvs"); bool z = false; for (int i = 0; l != null && i < l.arraySize; i++)
        {
            var pole = l.GetArrayElementAtIndex(i).FindPropertyRelative("second.m_Texture"); if (!(pole.objectReferenceValue is Texture t) || !t || !Telefonu(t)) continue; var n = Nowy(t); if (!n) continue; pole.objectReferenceValue = n; z = true; podmian++;
        }
        if (z) so.ApplyModifiedPropertiesWithoutUndo(); return z;
    }

    static Texture2D Nowy(Texture t)
    {
        string glb = AssetDatabase.GetAssetPath(t); if (!modele.TryGetValue(glb, out var m)) return null;
        // glTFast: nazwa obrazu albo „image_<numer>”; przy drugim ustawieniu próbkowania dopisuje „_sampler<numer>”
        string nazwa = Regex.Replace(t.name, "_sampler\\d+$", ""); var o = m.obrazy.FirstOrDefault(x => x.nazwa == nazwa); if (o == null) { brak.Add(glb + " / " + t.name); return null; }
        string p = Kat + "/" + m.folder + "/" + o.plik; var nowy = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (!nowy)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(p)); File.Copy(Path.Combine("TeksturyKtx", m.folder, o.plik), p, true); AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport); nowy = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        if (!nowy || nowy.width != t.width || nowy.height != t.height || Telefonu(nowy)) { brak.Add(glb + " / " + t.name + (nowy ? " " + nowy.width + "x" + nowy.height + " " + nowy.format + ", powinno " + t.width + "x" + t.height : " nie wczytany")); return null; }
        return nowy;
    }
}

public sealed class BraxWindowsFormatyImport : AssetPostprocessor
{
    public override int GetPostprocessOrder() => 2000;
    public override uint GetVersion() => 1;
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BraxWindowsFormaty.Kat + "/") || !(assetImporter is TextureImporter t)) return;
        t.textureType = TextureImporterType.Default; t.textureShape = TextureImporterShape.Texture2D; t.sRGBTexture = !assetPath.Contains("__lin"); t.mipmapEnabled = true; t.streamingMipmaps = true; t.isReadable = false; t.anisoLevel = 8;
        t.npotScale = TextureImporterNPOTScale.None; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.maxTextureSize = 4096; t.textureCompression = TextureImporterCompression.CompressedHQ;
        var p = t.GetPlatformTextureSettings("Standalone"); p.name = "Standalone"; p.overridden = true; p.maxTextureSize = 4096; p.format = TextureImporterFormat.BC7; p.compressionQuality = (int)TextureCompressionQuality.Normal; t.SetPlatformTextureSettings(p);
    }
}

/// <summary>przy pakowaniu każdej sceny: to samo, co przy podziale danych (tylko kopia sceny w grze)</summary>
public sealed class BraxWindowsFormatySceny : IProcessSceneWithReport
{
    public int callbackOrder => -100;
    public void OnProcessScene(Scene scene, BuildReport report) { if (report == null) return; int n = BraxWindowsFormaty.Scena(scene.GetRootGameObjects(), false); if (n > 0) Debug.Log("BRAX_FORMAT " + scene.name + ": materiałów w scenie " + n); }
}
#endif

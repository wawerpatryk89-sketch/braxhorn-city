#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// PODZIAŁ DANYCH GRY. Obrazy i modele miasta mają razem ponad 20 GB, a jeden plik danych Unity mieści 4 GB. (Przebieg 14 padł na obrazach aut w formacie telefonu:
// BraxWindowsFormaty; ten podział jest zabezpieczeniem przed następną granicą, nie poprawką tamtego błędu.)
// Dokumentacja Unity 6 (Content output of a build): plik sharedassetsN dostaje to, czego scena N używa jako pierwsza na liście. Przed miastem stają więc sceny-magazyny,
// każda z porcją dużo poniżej granicy. Na telefonie to samo robią paczki Addressables. Jakość się nie zmienia, nic nie jest zapisane dwa razy.
public static class BraxWindowsPodzial
{
    public const long Porcja = 1500L << 20, Granica = 4L << 30;
    const string Kat = "Assets/PlayableGenerated/Mistrzowie/MagazynyPC";
    struct Rzecz { public string sciezka, klucz; public long bajty; }

    /// <summary>sceny-magazyny dla podanych scen; w liście scen muszą stać przed nimi</summary>
    public static string[] Magazyny(IEnumerable<string> sceny)
    {
        if (AssetDatabase.IsValidFolder(Kat)) AssetDatabase.DeleteAsset(Kat); Directory.CreateDirectory(Kat); AssetDatabase.Refresh();
        var znane = new HashSet<string>(); var zle = new SortedDictionary<string, string>(); var rzeczy = new List<Rzecz>(); foreach (var p in sceny)
        {
            var s = EditorSceneManager.OpenScene(p, OpenSceneMode.Single); var korzenie = s.GetRootGameObjects(); int form = BraxWindowsFormaty.Scena(korzenie, true); if (form > 0) Debug.Log("BRAX_FORMAT " + s.name + ": materiałów w scenie " + form); var laczone = TylkoLaczone(korzenie); long razem = 0; int n = 0, siatek = 0;
            foreach (var o in EditorUtility.CollectDependencies(korzenie.Cast<Object>().ToArray()))
            {
                if (!o || o is RenderTexture || !(o is Texture || o is Mesh || o is AudioClip) || (o.hideFlags & HideFlags.DontSaveInBuild) != 0) continue;
                if (o is Texture z && BraxWindowsFormaty.Telefonu(z)) zle[AssetDatabase.GetAssetPath(z) + " / " + z.name] = (z is Texture2D zt ? zt.format.ToString() : z.GetType().Name) + " w " + s.name;
                // siatka, którą Unity i tak łączy z sąsiednimi (static batching), wchodzi do gry tylko jako połączona
                if (o is Mesh m && laczone.Contains(m)) continue;
                string plik = AssetDatabase.GetAssetPath(o); if (!plik.StartsWith("Assets/") && !plik.StartsWith("Packages/") || plik.EndsWith(".unity") || plik.EndsWith(".ttf") || plik.EndsWith(".otf") || plik.Contains("/Resources/") || plik.Contains("/Editor/")) continue;
                string k = Klucz(o); if (k == null || !znane.Add(k)) continue; long b = Bajty(o, plik); rzeczy.Add(new Rzecz { sciezka = plik, klucz = k, bajty = b }); razem += b; n++; if (o is Mesh) siatek++;
            }
            Debug.Log("BRAX_PODZIAL " + s.name + ": nowych danych " + n + " (siatek " + siatek + "), MB " + (razem >> 20) + ", siatek tylko łączonych " + laczone.Count);
        }
        // wszystkie usterki naraz i od razu, zanim ruszy godzina pakowania
        foreach (var z in zle) Debug.LogWarning("BRAX_FORMAT telefonu został: " + z.Key + " " + z.Value); Debug.Log("BRAX_FORMAT obrazów w formacie telefonu zostało " + zle.Count);
        var etc1 = zle.Where(z => z.Value.StartsWith("ETC_RGB4")).ToArray();      // tylko ten Unity odrzuca na komputerze; resztę rozpakowuje przy wczytaniu
        if (etc1.Length > 0) throw new InvalidDataException("Obrazy ETC1, Unity przerwie na nich zapis gry (" + etc1.Length + "): " + string.Join(" | ", etc1.Take(30).Select(z => z.Key + " w " + z.Value)));
        var wynik = new List<string>(); var porcja = new List<Rzecz>(); long suma = 0; int brak = 0; foreach (var r in rzeczy)
        {
            if (porcja.Count > 0 && suma + r.bajty > Porcja) { wynik.Add(Zapisz(wynik.Count, porcja, suma, ref brak)); porcja.Clear(); suma = 0; } porcja.Add(r); suma += r.bajty;
        }
        if (porcja.Count > 0) wynik.Add(Zapisz(wynik.Count, porcja, suma, ref brak)); Debug.Log("BRAX_PODZIAL magazynów " + wynik.Count + ", rzeczy " + rzeczy.Count + ", MB " + (rzeczy.Sum(r => r.bajty) >> 20) + ", nie znaleziono " + brak);
        if (brak > rzeczy.Count / 50) throw new InvalidDataException("Podział danych: nie znaleziono " + brak + " z " + rzeczy.Count); return wynik.ToArray();
    }

    /// <summary>po budowie: żaden plik danych nie może przekroczyć granicy, bo gra pokazałaby zepsute obrazy</summary>
    public static void Sprawdz(string dane)
    {
        var f = new DirectoryInfo(dane).GetFiles("*", SearchOption.AllDirectories).OrderByDescending(x => x.Length).ToArray();
        Debug.Log("BRAX_PODZIAL plików gry " + f.Length + ", MB " + (f.Sum(x => x.Length) >> 20) + ", największe: " + string.Join(", ", f.Take(14).Select(x => x.Name + " " + (x.Length >> 20))));
        var zle = f.Where(x => x.Length >= Granica && x.Name.Contains("assets")).Select(x => x.Name).ToArray(); if (zle.Length > 0) throw new InvalidDataException("Pliki danych ponad 4 GB: " + string.Join(", ", zle));
    }

    static string Zapisz(int nr, List<Rzecz> porcja, long suma, ref int brak)
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var l = new List<Object>(); foreach (var g in porcja.GroupBy(r => r.sciezka))
        {
            var szukane = new HashSet<string>(g.Select(r => r.klucz)); foreach (var o in AssetDatabase.LoadAllAssetsAtPath(g.Key)) if (o && (o is Texture || o is Mesh || o is AudioClip) && szukane.Remove(Klucz(o) ?? "")) l.Add(o);
            if (szukane.Count > 0) { brak += szukane.Count; Debug.LogWarning("BRAX_PODZIAL nie znaleziono " + szukane.Count + " w " + g.Key); }
        }
        var m = new GameObject("Magazyn danych " + nr); m.SetActive(false); m.AddComponent<BraxZasoby>().zasoby = l.ToArray(); string p = Kat + "/Magazyn_" + nr.ToString("00") + ".unity"; if (!EditorSceneManager.SaveScene(s, p)) throw new IOException("Nie zapisano " + p);
        Debug.Log("BRAX_PODZIAL " + p + ": rzeczy " + l.Count + ", MB " + (suma >> 20)); l.Clear(); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); GC.Collect(); EditorUtility.UnloadUnusedAssetsImmediate(); return p;
    }

    static string Klucz(Object o) => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string g, out long id) ? g + ":" + id : null;

    static HashSet<Mesh> TylkoLaczone(GameObject[] korzenie)
    {
        var l = new HashSet<Mesh>(); var inne = new HashSet<Mesh>(); foreach (var k in korzenie)
        {
            foreach (var f in k.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) ((GameObjectUtility.GetStaticEditorFlags(f.gameObject) & StaticEditorFlags.BatchingStatic) != 0 ? l : inne).Add(f.sharedMesh);
            foreach (var c in k.GetComponentsInChildren<MeshCollider>(true)) if (c.sharedMesh) inne.Add(c.sharedMesh);
        }
        l.ExceptWith(inne); return l;
    }

    // z zapasem w górę: chodzi tylko o to, żeby porcja na pewno była mniejsza od granicy
    static long Bajty(Object o, string plik)
    {
        if (o is Mesh m) { long w = 0; for (int i = 0; i < m.vertexBufferCount; i++) w += (long)m.vertexCount * m.GetVertexBufferStride(i); long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i); return (w + t * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32 ? 4 : 2)) * 2 + 4096; }
        if (o is AudioClip) { var f = new FileInfo(plik); return (f.Exists ? f.Length : 1 << 20) + 4096; }
        long px = 1; int bit = 32; if (o is Texture2D a) { px = (long)a.width * a.height; bit = Bity(a.format); } else if (o is Cubemap c) { px = 6L * c.width * c.width; bit = Bity(c.format); } else if (o is Texture2DArray r) { px = (long)r.width * r.height * r.depth; bit = Bity(r.format); } else if (o is Texture3D v) { px = (long)v.width * v.height * v.depth; bit = Bity(v.format); } else if (o is Texture x) px = (long)x.width * x.height;
        return px * bit / 8 * (((Texture)o).mipmapCount > 1 ? 4 : 3) / 3 + 4096;
    }
    static int Bity(TextureFormat f)
    {
        switch (f)
        {
            case TextureFormat.DXT1: case TextureFormat.DXT1Crunched: case TextureFormat.BC4: return 4;
            case TextureFormat.DXT5: case TextureFormat.DXT5Crunched: case TextureFormat.BC5: case TextureFormat.BC6H: case TextureFormat.BC7: case TextureFormat.Alpha8: case TextureFormat.R8: return 8;
            case TextureFormat.R16: case TextureFormat.RHalf: case TextureFormat.RGB565: case TextureFormat.RGBA4444: case TextureFormat.ARGB4444: case TextureFormat.RG16: return 16;
            case TextureFormat.RGBAHalf: case TextureFormat.RGFloat: return 64; case TextureFormat.RGBAFloat: return 128; default: return 32;
        }
    }
}
#endif

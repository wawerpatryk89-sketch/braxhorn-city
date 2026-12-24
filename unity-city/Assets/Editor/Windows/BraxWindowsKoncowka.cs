#if BRAX_WINDOWS
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// PRÓBA KOŃCÓWKI (właściciel 24.12.2026: „dlaczego nie sprawdzić całej końcówki od razu”). Mała gra z prawdziwych aut kolekcji, składana TĄ SAMĄ metodą co miasto:
// zamiana obrazów, podział danych, pakowanie Unity, kontrola plików. Trwa kilkanaście minut i idzie obok pełnej budowy, więc usterki końca widać na początku.
public static class BraxWindowsKoncowka
{
    const string Auta = "Assets/Source/Mistrzowie/Vehicles";

    /// <summary>z kartą graficzną, jak przy budowaniu miasta: wtyczka wybiera wtedy ten sam format co tam</summary>
    public static void Przygotuj()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear; Directory.CreateDirectory(BraxChampionsPodzial.Folder); AssetDatabase.Refresh(); var auta = Directory.GetFiles(Auta, "*.glb").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToArray(); if (auta.Length < 4) throw new InvalidDataException("Próba: aut " + auta.Length);
        Debug.Log("BRAX_KONCOWKA przed: " + Formaty(auta)); foreach (var p in auta) foreach (var t in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Texture2D>().Take(2)) Debug.Log("BRAX_KONCOWKA obraz " + p + " / " + t.name + " " + t.format + " " + t.width);
        Plansza(auta, BraxChampionsExplorer.ScenePath, true);                                       // materiały zapisane w projekcie, jak w mieście
        Plansza(auta, BraxChampionsPodzial.Folder + "/Mistrzowie_ProbaKoncowki.unity", false);      // materiały wprost z pliku modelu
        Debug.Log("BRAX_KONCOWKA_PRZYGOTOWANE");
    }

    /// <summary>bez karty, jak przy pakowaniu miasta</summary>
    public static void Uruchom()
    {
        File.WriteAllText("mistrzowie.source-commit", "proba-koncowki\n"); File.WriteAllText(BraxWindowsBuild.Gotowe, "proba-koncowki\n");
        Debug.Log("BRAX_KONCOWKA przy pakowaniu: " + Formaty(Directory.GetFiles(Auta, "*.glb").Select(p => p.Replace('\\', '/')).ToArray())); BraxWindowsObrazy.BezPaczek = true; BraxWindowsBuild.Buduj();
        var po = AssetDatabase.FindAssets("t:Texture2D", new[] { BraxWindowsFormaty.Kat }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Texture2D>).Where(t => t).ToArray();
        Debug.Log("BRAX_KONCOWKA obrazów PC " + po.Length + ": " + string.Join(", ", po.GroupBy(t => t.format + (t.isDataSRGB ? " kolor" : " dane")).Select(g => g.Key + " " + g.Count()))); if (po.Length < 40) throw new InvalidDataException("Próba: podmienionych obrazów " + po.Length); Debug.Log("BRAX_KONCOWKA_GOTOWE");
    }

    static string Formaty(string[] auta) => string.Join(", ", auta.SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p)).OfType<Texture2D>().GroupBy(t => t.format).Select(g => g.Key + " " + g.Count()));

    static void Plansza(string[] auta, string plik, bool miasto)
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); int i = 0; foreach (var p in auta)
        {
            var z = AssetDatabase.LoadAssetAtPath<GameObject>(p) ?? AssetDatabase.LoadAllAssetsAtPath(p).OfType<GameObject>().FirstOrDefault(); if (!z) throw new InvalidDataException("Próba: nie wczytano " + p);
            var k = Object.Instantiate(z); k.name = Path.GetFileNameWithoutExtension(p); k.transform.position = new Vector3(i++ * 8f, 0f, 0f); if (miasto) BraxChampionsCarBuilder.ApplyCarPbr(k);
        }
        AssetDatabase.SaveAssets(); if (!EditorSceneManager.SaveScene(s, plik)) throw new IOException("Próba: nie zapisano " + plik);
    }
}
#endif

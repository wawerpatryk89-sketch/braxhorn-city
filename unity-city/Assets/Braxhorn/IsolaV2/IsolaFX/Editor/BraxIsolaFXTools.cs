using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace BRAXHORN.Isola.EditorTools
{
    public static class BraxIsolaFXTools
    {
        // A deliberate menu action, restricted to IsolaFire.png. No postprocessor.
        public static void ImportAtlas(BraxIsolaFX fx)
        {
            if (!fx.fireAtlas) throw new InvalidOperationException("Dodaj IsolaFire.png lub przypisz atlas w Inspektorze.");
            string path=AssetDatabase.GetAssetPath(fx.fireAtlas);
            if (!path.StartsWith("Assets/",StringComparison.Ordinal) ||
                !path.EndsWith("/IsolaFire.png",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Instalator ustawia import tylko dla IsolaFire.png wewnątrz Assets.");
            var ti=AssetImporter.GetAtPath(path) as TextureImporter;
            if (!ti) throw new InvalidOperationException("Nie odnaleziono importera tekstury atlasu.");
            ti.GetSourceTextureWidthAndHeight(out int width,out int height);
            if (width!=3072 || height!=512) throw new InvalidOperationException("Obraz źródłowy musi mieć 3072 × 512 px.");
            ti.textureType=TextureImporterType.Default;
            ti.npotScale=TextureImporterNPOTScale.None;
            ti.maxTextureSize=4096;
            ti.mipmapEnabled=false;
            ti.wrapMode=TextureWrapMode.Clamp;
            ti.filterMode=FilterMode.Bilinear;
            ti.sRGBTexture=true;
            ti.textureCompression=TextureImporterCompression.CompressedHQ;
            var mobile=ti.GetPlatformTextureSettings("Android");
            mobile.overridden=true;
            mobile.maxTextureSize=4096;
            mobile.format=TextureImporterFormat.ASTC_4x4;
            ti.SetPlatformTextureSettings(mobile);
            ti.SaveAndReimport();
            fx.fireAtlas=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        [MenuItem("BRAXHORN/Isola d'Oro/Podłącz kominek i fontannę")]
        static void Install()
        {
            var root=Selection.activeGameObject;
            if (!root || !root.scene.IsValid() || EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.IsPersistent(root))
                throw new InvalidOperationException("Zaznacz instancję jednej willi w scenie przed uruchomieniem Play Mode.");
            var fx=root.GetComponent<BraxIsolaFX>();
            if (!fx) fx=Undo.AddComponent<BraxIsolaFX>(root);
            Undo.RecordObject(fx,"Isola • Animacja");
            fx.FindAssets();
            if (!fx.atmosphere || ShaderUtil.ShaderHasError(fx.atmosphere))
                throw new InvalidOperationException("Sprawdź kompilację shadera IsolaAtmosfera w projekcie Built-in.");
            ImportAtlas(fx);
            if (!fx.fireAtlas || fx.fireAtlas.width!=3072 || fx.fireAtlas.height!=512 || fx.fireAtlas.mipmapCount!=1)
                throw new InvalidOperationException("Aktywna platforma nadpisuje ustawienia atlasu. Sprawdź limit tekstur.");
            string issue=fx.CheckInstallation();
            if (issue!=null) throw new InvalidOperationException(issue);
            if (PrefabUtility.IsPartOfPrefabInstance(fx)) PrefabUtility.RecordPrefabInstancePropertyModifications(fx);
            EditorUtility.SetDirty(fx);
            EditorSceneManager.MarkSceneDirty(root.scene);
            if (!fx.fireplaceLoop || !fx.fountainLoop)
                Debug.LogWarning("ISOLA FX • Brak przypisanej pętli ognia lub fontanny. Efekt bez pliku audio będzie cichy.",fx);
            Debug.Log("ISOLA FX • 5 efektów i lustro wody odnalezione. Zapisz scenę i sprawdź działanie w Play Mode.",fx);
        }

        [MenuItem("BRAXHORN/Isola d'Oro/Sprawdź efekty w Play Mode")]
        static void Test()
        {
            var root=Selection.activeGameObject;
            var fx=root?root.GetComponent<BraxIsolaFX>():null;
            if (!EditorApplication.isPlaying || !fx || !fx.isActiveAndEnabled || fx.BoundMaterials<6)
                throw new InvalidOperationException("W Play Mode zaznacz willę z uruchomionym modułem FX.");
            var present=new bool[6];
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || m.shader!=fx.atmosphere) continue;
                    int channel=Mathf.RoundToInt(m.GetFloat("_Kind"));
                    if (channel<0 || channel>=6) throw new InvalidOperationException("Nieprawidłowy kanał efektu.");
                    if (channel==0 && m.GetTexture("_FireAtlas")!=fx.fireAtlas)
                        throw new InvalidOperationException("Nieprawidłowy atlas ognia.");
                    present[channel]=true;
                }
            if (Array.IndexOf(present,false)>=0 || ShaderUtil.ShaderHasError(fx.atmosphere))
                throw new InvalidOperationException("Brakuje efektu lub kompilacja shadera zgłasza błąd.");
            foreach (var clip in new[]{fx.fireplaceLoop,fx.fountainLoop})
            {
                if (!clip) continue;
                bool ok=false;
                foreach (var a in root.GetComponentsInChildren<AudioSource>())
                    if (a.clip==clip && a.loop && a.spatialBlend>.99f) ok=true;
                if (!ok) throw new InvalidOperationException("Brak przestrzennej pętli "+clip.name);
            }
            Debug.Log("ISOLA FX • Kontrola przypisań zakończona. Sprawdź wzrokowo ruch, położenie i przełączniki.",fx);
        }
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Braxhorn.Moto4K.EditorTools
{
    public static class Garage4K
    {
        static readonly string[] Bikes={"VAREL R4","KORVEN C19","ARVEX T3","VELTOR V2","RAXEN N9","C18","X1000R"};

        // Called only by an explicit menu action. All seven factories create new asset folders.
        [MenuItem("BRAXHORN/Moto 4K/Utwórz i sprawdź 7 prefabów")]
        static void Generate() => CreateSet();

        internal static Dictionary<string,GameObject> CreateSet()
        {
            var results=new Dictionary<string,GameObject>();
            string[] ids={"VarelR4","KorvenC19","ArvexT3","VeltorV2","RaxenN9","C18","X1000R"};
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Wyłącz Play Mode.");
            if(!GraphicsSettings.currentRenderPipeline || !Shader.Find("Universal Render Pipeline/Lit"))
                throw new InvalidOperationException("Użyj osobnego projektu Unity 6 URP.");
            foreach(string name in Bikes)
            {
                string menu=name=="C18"||name=="X1000R"
                    ? "Tools/Braxhorn/"+name+" - Create URP Prefab"
                    : "BRAXHORN/"+name+"/1  Utwórz prefab i scenę testową";
                Selection.activeObject=null;
                if(!EditorApplication.ExecuteMenuItem(menu))
                    throw new InvalidOperationException("Brak generatora "+name);
                var obj=Selection.activeObject as GameObject;
                if(!obj || !PrefabUtility.IsPartOfPrefabAsset(obj))
                    throw new InvalidOperationException("Sprawdź konsolę generatora "+name);
                results.Add(ids[Array.IndexOf(Bikes,name)],obj);
                var sounds=obj.GetComponentsInChildren<AudioSource>(true);
                var pipes=obj.GetComponentsInChildren<ParticleSystem>(true);
                var tags=obj.GetComponentsInChildren<MeshRenderer>(true)
                    .SelectMany(m=>m.sharedMaterials).Where(m=>m&&m.HasProperty("_BaseMap"))
                    .Select(m=>m.GetTexture("_BaseMap")).Where(t=>t&&t.name.EndsWith("_AS",StringComparison.Ordinal)).Distinct().ToArray();
                int required=name=="ARVEX T3"?3:(name=="VAREL R4"||name=="X1000R"?1:2);
                if(sounds.Length<5 || pipes.Length!=required || tags.Length<3 ||
                    tags.Any(t=>!AssetDatabase.GetAssetPath(t).StartsWith(Finish4K.Base,StringComparison.Ordinal)))
                    throw new InvalidOperationException("Kontrola audio, materiałów lub wydechów "+name);
                Debug.Log(name+" • źródła audio "+sounds.Length+" • wydechy "+pipes.Length+" • rodzaje materiałów 4K "+tags.Length);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("BRAXHORN • sprawdzono siedem prefabów. Wykonaj jeszcze próbę w Play Mode.");
            return results;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

public static class BraxWawerSzybyBuild
{
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Materials";
    const string Plik = "Assets/Mistrzowie/BraxWawerSzyby.shader";

    public static void Ustaw(Transform dzialka, Transform dom)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Plik);
        if (!shader || shader.name != "Braxhorn/WawerSzyby" || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Wawer — sprawdź import " + Plik);
        BraxChampionsMeshBatch.Folder(Folder);
        var mieszkalne = new List<MeshRenderer>();
        var gospodarcze = new List<MeshRenderer>();
        foreach (var r in dzialka.GetComponentsInChildren<MeshRenderer>(true))
        {
            var m = r.sharedMaterial;
            if (!m || r.sharedMaterials.Length != 1) continue;
            if (r.transform.IsChildOf(dom))
            {
                // Osobne materiały dla poręczy, kabiny i ruchomych drzwi balkonowych pozostają bez zmian.
                if (m.name.Contains("szkło balustrad") && r.transform.parent &&
                    r.transform.parent.name == "Dom rodziny Wawerów") mieszkalne.Add(r);
            }
            // W stałej grupie obory jedynym przezroczystym materiałem są okna.
            // Każda tafla poidła ma odrębną grupę i własny shader.
            else if (r.transform.parent && r.transform.parent.name == "Dom Wawerów / rodeo / obora" &&
                     (m.name.Contains("wawer_obora_szyba") || m.renderQueue == (int)RenderQueue.Transparent))
                gospodarcze.Add(r);
        }
        void UstawGrupe(List<MeshRenderer> lista, string id, Color kolor, float opoznienie)
        {
            if (lista.Count == 0) { Debug.LogWarning("WAWER_SZYBY brak grupy " + id); return; }
            Bounds b = lista[0].bounds;
            foreach (var r in lista) b.Encapsulate(r.bounds);
            string path = Folder + "/" + id + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool nowy = !mat;
            if (nowy) mat = new Material(shader);
            else if (mat.shader != shader) mat.shader = shader;
            mat.name = id;
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_Color", kolor);
            mat.SetVector("_Srodek", new Vector4(b.center.x, b.center.y, b.center.z, 0f));
            mat.SetFloat("_Gotowa", 0f);
            if (nowy) AssetDatabase.CreateAsset(mat, path); else EditorUtility.SetDirty(mat);
            foreach (var r in lista)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
            }
            var punkt = new GameObject(id + " | odbicie otoczenia");
            punkt.transform.SetParent(dzialka, false);
            punkt.transform.position = b.center;
            var kontrola = punkt.AddComponent<BraxWawerSzyby>();
            kontrola.szyby = lista.ToArray();
            kontrola.odciecie = Mathf.Max(b.extents.x, b.extents.z) + 1.6f;
            kontrola.opoznienie = opoznienie;
            Debug.Log("WAWER_SZYBY " + id + " renderery=" + lista.Count);
        }
        UstawGrupe(mieszkalne, "wawer_dom_okna", new Color(.62f, .74f, .78f, .28f), 1f);
        UstawGrupe(gospodarcze, "wawer_obora_okna", new Color(.60f, .78f, .82f, .19f), 3f);
    }
}

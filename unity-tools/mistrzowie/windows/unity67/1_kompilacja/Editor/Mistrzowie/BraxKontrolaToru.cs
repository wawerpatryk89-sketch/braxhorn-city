using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BraxKontrolaToru
{
    public static void Sprawdz(Scene scena)
    {
        var tor = scena.GetRootGameObjects().Single(o => o.name.StartsWith("MIASTO MISTRZÓW | TOR DO KŁADÓW", StringComparison.Ordinal));
        var materialy = new HashSet<Material>();
        var shadery = new HashSet<Shader>();
        var siatki = new HashSet<Mesh>();
        var quady = tor.GetComponentsInChildren<BraxChampionsKlad>(true);
        if (quady.Length != BraxChampionsKlady.Flota.Length + 4 || quady.Count(q => q.tylkoRywal) != 4)
            throw new InvalidOperationException("TOR: niepełna flota " + quady.Length);
        foreach (var q in quady)
        {
            var grupy = q.GetComponentsInChildren<LODGroup>(true);
            if (grupy.Length != 6 || q.kola == null || q.kola.Length != 4 || q.kola.Any(k => !k) || !q.kierownica)
                throw new InvalidOperationException("TOR: brak części " + q.name);
            foreach (var g in grupy)
            {
                var poziomy = g.GetLODs();
                if (poziomy.Length != 3) throw new InvalidOperationException("TOR: brak LOD " + g.name);
                foreach (var l in poziomy)
                {
                    if (l.renderers.Length != 1 || !l.renderers[0]) throw new InvalidOperationException("TOR: brak renderera " + g.name);
                    var m = l.renderers[0].sharedMaterial;
                    if (!m || !m.shader || (m.shader.name != BraxCityMaterials.ShaderName && m.shader.name != BraxChampionsExplorer.ShadowShader))
                        throw new InvalidOperationException("TOR: materiał quada " + q.name + " / " + g.name);
                    foreach (var id in new[] { "_MainTex", "_BumpMap", "_ARM" })
                        if (!m.HasProperty(id) || !m.GetTexture(id) || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m.GetTexture(id))))
                            throw new InvalidOperationException("TOR: brak mapy " + id + " w " + q.name + " / " + g.name);
                }
            }
        }
        var renderery = tor.GetComponentsInChildren<Renderer>(true);
        foreach (string nazwa in new[] { "nawierzchnia (koleiny)", "pobocza", "błoto (mokre, koleiny)" })
        {
            var pas = renderery.Single(r => r.name == "TOR DO KŁADÓW | " + nazwa + " | kolizja");
            var mat = pas.sharedMaterial;
            if (!mat || !mat.mainTexture || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat.mainTexture)))
                throw new InvalidOperationException("TOR: brak tekstury " + nazwa);
        }
        foreach (var r in renderery)
        {
            var ms = r.sharedMaterials;
            if (r is MeshRenderer)
            {
                var filtr = r.GetComponent<MeshFilter>();
                var mesh = filtr ? filtr.sharedMesh : null;
                if (!mesh || mesh.vertexCount == 0 || ms.Length < mesh.subMeshCount ||
                    (siatki.Add(mesh) && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mesh))))
                    throw new InvalidOperationException("TOR: niekompletna siatka " + r.name);
            }
            if (ms.Length == 0) throw new InvalidOperationException("TOR: puste materiały " + r.name);
            foreach (var m in ms)
            {
                if (!m || !m.shader || m.shader.name == "Hidden/InternalErrorShader")
                    throw new InvalidOperationException("TOR: utracony materiał " + r.name);
                if (!materialy.Add(m)) continue;
                if (shadery.Add(m.shader) && ShaderUtil.ShaderHasError(m.shader))
                    throw new InvalidOperationException("TOR: błąd shadera " + m.shader.name + " / " + r.name);
                using var dane = new SerializedObject(m);
                var pary = dane.FindProperty("m_SavedProperties.m_TexEnvs");
                if (pary == null) continue;
                for (int i = 0; i < pary.arraySize; i++)
                {
                    var wpis = pary.GetArrayElementAtIndex(i);
                    var tex = wpis.FindPropertyRelative("second.m_Texture");
                    if (tex != null && !tex.objectReferenceValue && tex.objectReferenceEntityIdValue != EntityId.None)
                        throw new InvalidOperationException("TOR: utracona tekstura " + m.name);
                }
            }
        }
        Debug.Log($"MISTRZOWIE_TOR_OK {scena.name} quady={quady.Length} siatki={siatki.Count} materiały={materialy.Count} shadery={shadery.Count}");
    }
}

using System;
using UnityEditor;
using UnityEngine;

// Jedna współdzielona tafla dla trzech poideł. Siatki mają UV 0..1 w osiach +X i +Z.
// Obora steruje wysokością i widocznością tafli niezależnie dla każdego boksu.
public static class BraxWawerWodaBuild
{
    const string ShaderPath = "Assets/Mistrzowie/BraxWawerWoda.shader";
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Materials";
    const string Id = "wawer_obora_woda";
    const string Path = Folder + "/" + Id + ".mat";

    public static Material Mat()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
        if (!shader || shader.name != "Braxhorn/WawerWoda" || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Poidła Wawer — sprawdź import shadera " + ShaderPath);
        BraxChampionsMeshBatch.Folder(Folder);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Path);
        bool nowy = !mat;
        if (nowy) mat = new Material(shader);
        else if (mat.shader != shader) mat.shader = shader;
        mat.name = Id;
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetFloat("_FullDepth", .5315f - .321f);
        mat.SetVector("_Size", new Vector4(.801f, .531f, 0f, 0f));
        mat.SetColor("_Scatter", new Color(.23f, .51f, .55f, 1f));
        mat.SetFloat("_Density", .92f);
        mat.SetFloat("_Slope", .034f);
        mat.SetFloat("_Rings", .046f);
        mat.SetFloat("_ReflectionMip", 1.25f);
        if (nowy) AssetDatabase.CreateAsset(mat, Path);
        else EditorUtility.SetDirty(mat);
        return mat;
    }
}

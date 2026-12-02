using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// OBÓZ — MIMIKA NA GEOMETRII Braxa i Nyxy (właściciel 2.12.2026, 04:01–04:25: mimika twarzy i rozmowa jak u trenera od
// GPT — kształty siatki, nie malowane fazy). Dane: unity-tools/oboz/twarz/twarz_<ID>.json z eksport.py (model Areny v271).
//   JawOpen — żuchwa na zawiasie; siatka Areny ma osobne wierzchołki dla każdego trójkąta, więc pysk rozcina się wzdłuż
//             linii warg bez zmiany topologii; Blink — powieki.
//   Dodatki (osobna podsiatka): wnętrze pyska, zęby górne i dolne, powieki — kolory z małego atlasu, materiał obozu
//             ze standardem gry ZASADY 6.1 (połysk 0, metal 0); wagi skóry z najbliższego wierzchołka twarzy.
// Siatka Areny w Unity = źródło w tej samej kolejności wierzchołków z odwróconym z (ObozArenaImport) — dane już w tym
// układzie. Brak danych albo inna siatka (próbki pozycji) = postać bez mimiki i ostrzeżenie, build idzie dalej.
public static class BraxObozMimika
{
    const string Wynik = "Assets/PlayableGenerated/Oboz/Twarz/";

    [Serializable]
    sealed class Dane
    {
        public int schema;
        public string kto, zrodlo;
        public int wierzcholki;
        public int[] probki_i;
        public float[] probki_v;
        public int[] jaw_i;
        public float[] jaw_d;
        public float[] dod_v, dod_n, dod_uv, dod_jaw, dod_blink;
        public int[] dod_kosc, dod_tri;
        public int[] atlas;
        public float otwarcie_mm;
    }

    static string Plik(string id)
    {
        foreach (var p in new[] { "../unity-tools/oboz/twarz/twarz_" + id + ".json", "unity-tools/oboz/twarz/twarz_" + id + ".json" })
            if (File.Exists(p)) return p;
        return null;
    }

    public static bool Zaloz(GameObject postac, string id, string nazwa)
    {
        try { return ZalozBezpiecznie(postac, id, nazwa); }
        catch (Exception e)
        {
            BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — błąd, postać bez mimiki: " + e);
            return false;
        }
    }

    static bool ZalozBezpiecznie(GameObject postac, string id, string nazwa)
    {
        var plik = Plik(id);
        if (plik == null) { BraxBuildQuality.Warn("OBOZ_MIMIKA_BRAK " + nazwa + " — brak unity-tools/oboz/twarz/twarz_" + id + ".json"); return false; }
        var d = JsonUtility.FromJson<Dane>(File.ReadAllText(plik));
        if (d == null || d.schema != 1 || d.kto != id) { BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — zły plik " + plik); return false; }
        var smr = postac.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.sharedMesh && r.sharedMesh.vertexCount == d.wierzcholki);
        if (!smr) { BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — brak siatki o " + d.wierzcholki + " wierzchołkach (inny model niż v271)"); return false; }
        var zrodlo = smr.sharedMesh;
        var V = new List<Vector3>(); zrodlo.GetVertices(V);
        for (int k = 0; k < d.probki_i.Length; k++)
        {
            var o = new Vector3(d.probki_v[k * 3], d.probki_v[k * 3 + 1], d.probki_v[k * 3 + 2]);
            if ((V[d.probki_i[k]] - o).sqrMagnitude > 1e-8f)
            { BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — siatka różni się od danych twarzy (wierzchołek " + d.probki_i[k] + ")"); return false; }
        }
        int n = V.Count, m = d.dod_kosc.Length;
        if (d.dod_v.Length != m * 3 || d.dod_n.Length != m * 3 || d.dod_uv.Length != m * 2 || d.dod_jaw.Length != m * 3 || d.dod_blink.Length != m * 3 ||
            d.jaw_d.Length != d.jaw_i.Length * 3 || d.dod_tri.Length % 3 != 0 || d.atlas.Length % 3 != 0)
        { BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — niespójne długości tablic w " + plik); return false; }

        var N = new List<Vector3>(); zrodlo.GetNormals(N);
        var UV = new List<Vector2>(); zrodlo.GetUVs(0, UV);
        var TG = new List<Vector4>(); zrodlo.GetTangents(TG);
        for (int i = 0; i < m; i++)
        {
            V.Add(new Vector3(d.dod_v[i * 3], d.dod_v[i * 3 + 1], d.dod_v[i * 3 + 2]));
            if (N.Count > 0) N.Add(new Vector3(d.dod_n[i * 3], d.dod_n[i * 3 + 1], d.dod_n[i * 3 + 2]));
            if (UV.Count > 0) UV.Add(new Vector2(d.dod_uv[i * 2], d.dod_uv[i * 2 + 1]));
            if (TG.Count > 0) TG.Add(new Vector4(1f, 0f, 0f, 1f));
        }
        // wagi kości: kopia z wierzchołka twarzy wskazanego przez dane
        var ileNa = zrodlo.GetBonesPerVertex();
        var wagi = zrodlo.GetAllBoneWeights();
        var start = new int[n];
        for (int i = 1; i < n; i++) start[i] = start[i - 1] + ileNa[i - 1];
        var noweIle = new byte[n + m];
        var noweWagi = new List<BoneWeight1>(wagi.Length + m * 4);
        for (int i = 0; i < n; i++) noweIle[i] = ileNa[i];
        for (int i = 0; i < wagi.Length; i++) noweWagi.Add(wagi[i]);
        for (int i = 0; i < m; i++)
        {
            int k = d.dod_kosc[i];
            noweIle[n + i] = ileNa[k];
            for (int j = 0; j < ileNa[k]; j++) noweWagi.Add(wagi[start[k] + j]);
        }

        var siatka = new Mesh { name = zrodlo.name + " — mimika na geometrii", indexFormat = IndexFormat.UInt32 };
        siatka.SetVertices(V);
        if (N.Count > 0) siatka.SetNormals(N);
        if (UV.Count > 0) siatka.SetUVs(0, UV);
        if (TG.Count > 0) siatka.SetTangents(TG);
        int pod = zrodlo.subMeshCount;
        siatka.subMeshCount = pod + 1;
        for (int s = 0; s < pod; s++) siatka.SetIndices(zrodlo.GetIndices(s), MeshTopology.Triangles, s, false);
        var tri = new int[d.dod_tri.Length];
        for (int i = 0; i < tri.Length; i++) tri[i] = n + d.dod_tri[i];
        siatka.SetIndices(tri, MeshTopology.Triangles, pod, false);
        using (var c = new NativeArray<byte>(noweIle, Allocator.Temp))
        using (var w = new NativeArray<BoneWeight1>(noweWagi.ToArray(), Allocator.Temp))
            siatka.SetBoneWeights(c, w);
        siatka.bindposes = zrodlo.bindposes;
        for (int s = 0; s < zrodlo.blendShapeCount; s++)
        {
            var nazwaK = zrodlo.GetBlendShapeName(s);
            for (int f = 0; f < zrodlo.GetBlendShapeFrameCount(s); f++)
            {
                var dv = new Vector3[n]; var dn = new Vector3[n]; var dt = new Vector3[n];
                zrodlo.GetBlendShapeFrameVertices(s, f, dv, dn, dt);
                Array.Resize(ref dv, n + m); Array.Resize(ref dn, n + m); Array.Resize(ref dt, n + m);
                siatka.AddBlendShapeFrame(nazwaK, zrodlo.GetBlendShapeFrameWeight(s, f), dv, dn, dt);
            }
        }
        var szczeka = new Vector3[n + m]; var powieki = new Vector3[n + m];
        for (int k = 0; k < d.jaw_i.Length; k++) szczeka[d.jaw_i[k]] = new Vector3(d.jaw_d[k * 3], d.jaw_d[k * 3 + 1], d.jaw_d[k * 3 + 2]);
        for (int i = 0; i < m; i++)
        {
            szczeka[n + i] = new Vector3(d.dod_jaw[i * 3], d.dod_jaw[i * 3 + 1], d.dod_jaw[i * 3 + 2]);
            powieki[n + i] = new Vector3(d.dod_blink[i * 3], d.dod_blink[i * 3 + 1], d.dod_blink[i * 3 + 2]);
        }
        siatka.AddBlendShapeFrame("JawOpen", 100f, szczeka, null, null);
        siatka.AddBlendShapeFrame("Blink", 100f, powieki, null, null);
        siatka.RecalculateBounds();

        // atlas kolorów dodatków (sRGB), materiał obozu ze standardem gry
        int kol = d.atlas.Length / 3;
        var atlas = new Texture2D(kol, 1, TextureFormat.RGBA32, false, false) { name = nazwa + " — mimika, kolory", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[kol];
        for (int i = 0; i < kol; i++) px[i] = new Color32((byte)d.atlas[i * 3], (byte)d.atlas[i * 3 + 1], (byte)d.atlas[i * 3 + 2], 255);
        atlas.SetPixels32(px); atlas.Apply(false, false);
        var shader = Shader.Find("Braxhorn/Oboz Postac Areny");
        if (!shader) { BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — brak shadera „Braxhorn/Oboz Postac Areny”"); return false; }
        var mat = new Material(shader) { name = nazwa + " — mimika: pysk, zęby, powieki (standard gry)" };
        mat.SetTexture("_MainTex", atlas);
        mat.SetFloat("_Gladkosc", 0f); mat.SetFloat("_MetalMnoznik", 0f); mat.SetFloat("_SilaNormalnych", 0f);

        Directory.CreateDirectory(Wynik);
        string baza = Wynik + id.ToLowerInvariant();
        foreach (var (obj, sciezka) in new (Object, string)[] { (siatka, baza + "_mimika.asset"), (atlas, baza + "_mimika_kolory.asset"), (mat, baza + "_mimika.mat") })
        {
            if (AssetDatabase.LoadMainAssetAtPath(sciezka)) AssetDatabase.DeleteAsset(sciezka);
            AssetDatabase.CreateAsset(obj, sciezka);
        }
        smr.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(baza + "_mimika.asset");
        var mats = smr.sharedMaterials.ToList();
        while (mats.Count < pod) mats.Add(mats.Count > 0 ? mats[mats.Count - 1] : null);
        mats = mats.Take(pod).ToList();
        mats.Add(AssetDatabase.LoadAssetAtPath<Material>(baza + "_mimika.mat"));
        smr.sharedMaterials = mats.ToArray();

        var ruch = smr.gameObject.GetComponent<BraxObozTwarzRuch>();
        if (!ruch) ruch = smr.gameObject.AddComponent<BraxObozTwarzRuch>();
        ruch.skora = smr; ruch.kto = id;
        ruch.usta = smr.sharedMesh.GetBlendShapeIndex("JawOpen");
        ruch.mruganie = smr.sharedMesh.GetBlendShapeIndex("Blink");
        Debug.Log("BRAX_POSTAC obóz: " + nazwa + " — mimika na geometrii: skóra " + d.jaw_i.Length + " wierzch., dodatki " + m +
                  " wierzch. / " + tri.Length / 3 + " trójkątów, kolorów " + kol + ", pełne otwarcie " + d.otwarcie_mm + " mm, JawOpen=" + ruch.usta + " Blink=" + ruch.mruganie);
        return ruch.usta >= 0 && ruch.mruganie >= 0;
    }
}

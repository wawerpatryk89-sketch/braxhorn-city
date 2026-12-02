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
//   Schemat 2 (2.12, po uwagach właściciela): trójkąty skóry przecinające linię warg zastąpione podzielonymi DOKŁADNIE na
//             tej linii (równa krawędź warg) + pas grubości warg — w podsiatce skóry, z teksturą postaci.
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
        // schemat 2 (mimika v2): trójkąty skóry przecinające linię warg zastąpione podzielonymi na tej linii + grubość warg
        public int[] skora_usun = new int[0], skora_kosc = new int[0], skora_tri = new int[0];
        public float[] skora_v = new float[0], skora_n = new float[0], skora_uv = new float[0], skora_jaw = new float[0], skora_blink = new float[0];
    }

    static int[] zrodloIndeksy(Mesh m, int pod) => m.GetIndices(pod);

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
        if (d != null)
        {   // schemat 1 nie ma pól skora_* — puste tablice zamiast null
            d.skora_usun ??= new int[0]; d.skora_kosc ??= new int[0]; d.skora_tri ??= new int[0];
            d.skora_v ??= new float[0]; d.skora_n ??= new float[0]; d.skora_uv ??= new float[0]; d.skora_jaw ??= new float[0]; d.skora_blink ??= new float[0];
        }
        if (d == null || (d.schema != 1 && d.schema != 2) || d.kto != id) { BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — zły plik " + plik); return false; }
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
        int n = V.Count, m = d.dod_kosc.Length, ms = d.skora_kosc.Length;
        if (d.dod_v.Length != m * 3 || d.dod_n.Length != m * 3 || d.dod_uv.Length != m * 2 || d.dod_jaw.Length != m * 3 || d.dod_blink.Length != m * 3 ||
            d.jaw_d.Length != d.jaw_i.Length * 3 || d.dod_tri.Length % 3 != 0 || d.atlas.Length % 3 != 0 ||
            d.skora_v.Length != ms * 3 || d.skora_n.Length != ms * 3 || d.skora_uv.Length != ms * 2 || d.skora_jaw.Length != ms * 3 ||
            d.skora_blink.Length != ms * 3 || d.skora_tri.Length % 3 != 0 || d.skora_kosc.Any(k => k < 0 || k >= n) ||
            d.skora_tri.Any(i => i < 0 || i >= ms) || d.skora_usun.Any(t => t < 0 || t * 3 + 2 >= n))
        { BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — niespójne długości tablic w " + plik); return false; }

        var N = new List<Vector3>(); zrodlo.GetNormals(N);
        var UV = new List<Vector2>(); zrodlo.GetUVs(0, UV);
        var TG = new List<Vector4>(); zrodlo.GetTangents(TG);
        for (int i = 0; i < ms; i++)                       // nowa skóra (UV tekstury postaci)
        {
            V.Add(new Vector3(d.skora_v[i * 3], d.skora_v[i * 3 + 1], d.skora_v[i * 3 + 2]));
            if (N.Count > 0) N.Add(new Vector3(d.skora_n[i * 3], d.skora_n[i * 3 + 1], d.skora_n[i * 3 + 2]));
            if (UV.Count > 0) UV.Add(new Vector2(d.skora_uv[i * 2], d.skora_uv[i * 2 + 1]));
            if (TG.Count > 0) TG.Add(new Vector4(1f, 0f, 0f, 1f));
        }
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
        var noweIle = new byte[n + ms + m];
        var noweWagi = new List<BoneWeight1>(wagi.Length + (ms + m) * 4);
        for (int i = 0; i < n; i++) noweIle[i] = ileNa[i];
        for (int i = 0; i < wagi.Length; i++) noweWagi.Add(wagi[i]);
        for (int i = 0; i < ms + m; i++)
        {
            int k = i < ms ? d.skora_kosc[i] : d.dod_kosc[i - ms];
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
        // siatka Areny bez indeksów: trójkąt t = wierzchołki 3t..3t+2 — usunięte trójkąty wypadają, nowa skóra trafia
        // do podsiatki, w której były (materiał skóry)
        var usun = new HashSet<int>(d.skora_usun);
        int podSkory = 0, usunieto = 0;
        for (int s = 0; s < pod; s++)
        {
            var ind = zrodlo.GetIndices(s);
            var zost = new List<int>(ind.Length + d.skora_tri.Length);
            for (int i = 0; i + 2 < ind.Length; i += 3)
            {
                int t = ind[i] / 3;
                if (usun.Count > 0 && usun.Contains(t) && ind[i + 1] / 3 == t && ind[i + 2] / 3 == t) { podSkory = s; usunieto++; continue; }
                zost.Add(ind[i]); zost.Add(ind[i + 1]); zost.Add(ind[i + 2]);
            }
            siatka.SetIndices(zost.ToArray(), MeshTopology.Triangles, s, false);
        }
        if (usunieto != usun.Count)
        { BraxBuildQuality.Warn("OBOZ_MIMIKA " + nazwa + " — usunięto " + usunieto + " z " + usun.Count + " trójkątów warg (inna siatka?)"); return false; }
        if (ms > 0)
        {
            var sk = new List<int>(zrodloIndeksy(siatka, podSkory));
            for (int i = 0; i < d.skora_tri.Length; i++) sk.Add(n + d.skora_tri[i]);
            siatka.SetIndices(sk.ToArray(), MeshTopology.Triangles, podSkory, false);
        }
        var tri = new int[d.dod_tri.Length];
        for (int i = 0; i < tri.Length; i++) tri[i] = n + ms + d.dod_tri[i];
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
                Array.Resize(ref dv, n + ms + m); Array.Resize(ref dn, n + ms + m); Array.Resize(ref dt, n + ms + m);
                siatka.AddBlendShapeFrame(nazwaK, zrodlo.GetBlendShapeFrameWeight(s, f), dv, dn, dt);
            }
        }
        var szczeka = new Vector3[n + ms + m]; var powieki = new Vector3[n + ms + m];
        for (int k = 0; k < d.jaw_i.Length; k++) szczeka[d.jaw_i[k]] = new Vector3(d.jaw_d[k * 3], d.jaw_d[k * 3 + 1], d.jaw_d[k * 3 + 2]);
        for (int i = 0; i < ms; i++)
        {
            szczeka[n + i] = new Vector3(d.skora_jaw[i * 3], d.skora_jaw[i * 3 + 1], d.skora_jaw[i * 3 + 2]);
            powieki[n + i] = new Vector3(d.skora_blink[i * 3], d.skora_blink[i * 3 + 1], d.skora_blink[i * 3 + 2]);
        }
        for (int i = 0; i < m; i++)
        {
            szczeka[n + ms + i] = new Vector3(d.dod_jaw[i * 3], d.dod_jaw[i * 3 + 1], d.dod_jaw[i * 3 + 2]);
            powieki[n + ms + i] = new Vector3(d.dod_blink[i * 3], d.dod_blink[i * 3 + 1], d.dod_blink[i * 3 + 2]);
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
        ruch.silaMowy = .6f;            // przy mówieniu do 60 % pełnego otwarcia — tak jak na filmie zaakceptowanym 2.12 (Brax v2)
        ruch.usta = smr.sharedMesh.GetBlendShapeIndex("JawOpen");
        ruch.mruganie = smr.sharedMesh.GetBlendShapeIndex("Blink");
        Debug.Log("BRAX_POSTAC obóz: " + nazwa + " — mimika na geometrii (schemat " + d.schema + "): skóra " + d.jaw_i.Length + " wierzch., linia warg " + usunieto + "→" + d.skora_tri.Length / 3 + " trójk., dodatki " + m +
                  " wierzch. / " + tri.Length / 3 + " trójkątów, kolorów " + kol + ", pełne otwarcie " + d.otwarcie_mm + " mm, JawOpen=" + ruch.usta + " Blink=" + ruch.mruganie);
        return ruch.usta >= 0 && ruch.mruganie >= 0;
    }
}

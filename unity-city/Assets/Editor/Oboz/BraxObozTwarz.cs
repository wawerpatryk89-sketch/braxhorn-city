using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// OBÓZ — MIMIKA TWARZY Braxa i Nyxy (właściciel 2.12.2026, 03:17: „ma zrobić mimikę twarzy całej trójce … i uzębieniem”).
// Dane liczy w buildzie unity-tools/oboz/twarz/zrob_twarze.sh wspólnym potokiem twarzy z main (osiedle_twarz.py):
//   Assets/Source/Prywatne/Oboz/Twarz/<id>/mimika_color.png — atlas 8 faz powiek i ust (z zębami i wnętrzem ust),
//   Assets/Source/Prywatne/Oboz/Twarz/<id>/twarz.bin       — na wierzchołek: UV2 do atlasu, BraxJaw, BraxRound.
// Tu: kopia siatki postaci z UV2 i dwoma kształtami (żuchwa, zaokrąglenie warg), materiał wspólnego shadera obsady
// „Braxhorn/Obsada Osiedla” (z main, bez zmian) ze standardem gry ZASADY 6.1 (połysk 0, metal 0, faktura ×1,3) i wspólny
// skrypt BraxMimikaOsiedla (mruganie, usta z głosu). Brak danych = postać bez mimiki, ostrzeżenie, nigdy zatrzymany build.
public static class BraxObozTwarz
{
    const string Zrodlo = "Assets/Source/Prywatne/Oboz/Twarz/";
    const string Wynik = "Assets/PlayableGenerated/Oboz/Twarz/";

    public static bool Zaloz(GameObject postac, string id, string nazwa)
    {
        string kat = Zrodlo + id.ToLowerInvariant() + "/", bin = kat + "twarz.bin", atlasSciezka = kat + "mimika_color.png";
        if (!File.Exists(bin) || !File.Exists(atlasSciezka))
        {
            BraxBuildQuality.Warn("OBOZ_TWARZ_BRAK " + nazwa + " — brak danych mimiki w " + kat + "; postać bez mimiki");
            return false;
        }
        var smr = postac.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
        if (!smr) { BraxBuildQuality.Warn("OBOZ_TWARZ " + nazwa + " — brak skórowanej siatki"); return false; }
        var raw = File.ReadAllBytes(bin);
        if (raw.Length < 8 || raw[0] != 'B' || raw[1] != 'X' || raw[2] != 'T' || raw[3] != '1')
        { BraxBuildQuality.Warn("OBOZ_TWARZ " + nazwa + " — zły nagłówek twarz.bin"); return false; }
        int n = BitConverter.ToInt32(raw, 4);
        var zrodlo = smr.sharedMesh;
        if (n != zrodlo.vertexCount || raw.Length != 8 + n * 32)
        {
            BraxBuildQuality.Warn("OBOZ_TWARZ " + nazwa + " — twarz.bin ma " + n + " wierzchołków, siatka " + zrodlo.vertexCount + "; postać bez mimiki");
            return false;
        }
        // Siatka Areny w Unity = siatka źródłowa w tej samej kolejności wierzchołków, z odwróconą osią z
        // (ObozArenaImport: new Vector3(x, y, -z)), więc przesunięcia kształtów też mają odwrócone z.
        var uv2 = new Vector2[n]; var szczeka = new Vector3[n]; var wargi = new Vector3[n];
        for (int i = 0, o = 8; i < n; i++, o += 32)
        {
            uv2[i] = new Vector2(BitConverter.ToSingle(raw, o), BitConverter.ToSingle(raw, o + 4));
            szczeka[i] = new Vector3(BitConverter.ToSingle(raw, o + 8), BitConverter.ToSingle(raw, o + 12), -BitConverter.ToSingle(raw, o + 16));
            wargi[i] = new Vector3(BitConverter.ToSingle(raw, o + 20), BitConverter.ToSingle(raw, o + 24), -BitConverter.ToSingle(raw, o + 28));
        }
        Directory.CreateDirectory(Wynik);
        var siatka = Object.Instantiate(zrodlo); siatka.name = zrodlo.name + " — mimika";
        siatka.SetUVs(1, uv2);
        if (siatka.GetBlendShapeIndex("BraxJaw") < 0) siatka.AddBlendShapeFrame("BraxJaw", 100f, szczeka, null, null);
        if (siatka.GetBlendShapeIndex("BraxRound") < 0) siatka.AddBlendShapeFrame("BraxRound", 100f, wargi, null, null);
        string siatkaSciezka = Wynik + id.ToLowerInvariant() + "_mimika.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(siatkaSciezka)) AssetDatabase.DeleteAsset(siatkaSciezka);
        AssetDatabase.CreateAsset(siatka, siatkaSciezka);
        AssetDatabase.ImportAsset(atlasSciezka, ImportAssetOptions.ForceSynchronousImport);
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasSciezka);
        var shader = Shader.Find("Braxhorn/Obsada Osiedla");
        if (!atlas || !shader) { BraxBuildQuality.Warn("OBOZ_TWARZ " + nazwa + " — brak atlasu albo shadera obsady"); return false; }
        var stary = smr.sharedMaterial;
        var mat = new Material(shader) { name = nazwa + " — mimika, standard gry (bez połysku)" };
        if (stary)
        {
            mat.SetTexture("_MainTex", stary.mainTexture);
            if (stary.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", stary.GetTexture("_BumpMap"));
            if (stary.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetalSmooth", stary.GetTexture("_MetallicGlossMap"));
        }
        mat.SetTexture("_FaceTex", atlas);
        // ZASADY 6.1 — standard gry dla każdej postaci („6 bez odblasku”): połysk 0, metal 0, faktura ×1,3
        mat.SetFloat("_Gladkosc", 0f); mat.SetFloat("_MetalMnoznik", 0f); mat.SetFloat("_SilaNormalnych", 1.3f);
        string matSciezka = Wynik + id.ToLowerInvariant() + "_mimika.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(matSciezka)) AssetDatabase.DeleteAsset(matSciezka);
        AssetDatabase.CreateAsset(mat, matSciezka);
        smr.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(siatkaSciezka);
        smr.sharedMaterials = Enumerable.Repeat(AssetDatabase.LoadAssetAtPath<Material>(matSciezka), Mathf.Max(1, smr.sharedMesh.subMeshCount)).ToArray();
        // bez „??”: w edytorze GetComponent zwraca obiekt-atrapę zamiast null i „??” by go przepuścił
        var mimika = smr.gameObject.GetComponent<BraxMimikaOsiedla>();
        if (!mimika) mimika = smr.gameObject.AddComponent<BraxMimikaOsiedla>();
        mimika.twarz = smr;
        mimika.szczeka = smr.sharedMesh.GetBlendShapeIndex("BraxJaw");
        mimika.wargi = smr.sharedMesh.GetBlendShapeIndex("BraxRound");
        int widoczne = uv2.Count(u => u.x >= 0f);
        Debug.Log("BRAX_POSTAC obóz: " + nazwa + " — mimika założona: wierzchołków " + n + ", na twarzy " + widoczne +
                  ", kształty BraxJaw=" + mimika.szczeka + " BraxRound=" + mimika.wargi + ", materiałów BEZ standardu: 0");
        return mimika.szczeka >= 0 && mimika.wargi >= 0;
    }
}

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// R1: same beach texture generation and above-water shader as Champions 8c1353b5.
// Keep R1 terrain, its foliage/rock layers, the Brda material and the underwater pass.
public static class BraxR1MorzeMistrzow
{
    public const string Source = "Assets/Source/Claude/PolyHaven/mistrzowie_plaza/";
    const string Out = "Assets/PlayableGenerated/ClaudeRegion/Nabrzeze/";
    const float Dlugosc = 20f, Okres = 7f, Wbieganie = .27f, ZasiegWbiegania = 22f;
    static readonly Vector3 Suchy = new Vector3(216, 205, 186), Mokry = new Vector3(180, 168, 149);
    static readonly Vector3 MeanPiasek = new Vector3(.36795f, .23936f, .22694f), MeanMokry = new Vector3(.1526f, .1192f, .0749f);
    [Serializable] sealed class Srednia { public float[] linear; }
    static Vector4 Tint(Vector3 srgb, Vector3 mean) => new Vector4(
        Mathf.GammaToLinearSpace(srgb.x / 255f) / mean.x, Mathf.GammaToLinearSpace(srgb.y / 255f) / mean.y, Mathf.GammaToLinearSpace(srgb.z / 255f) / mean.z, 1f);
    static Vector3 SredniaPiasku()
    {
        var path = Source + "plaza-piasek.json";
        if (File.Exists(path))
        {
            var s = JsonUtility.FromJson<Srednia>(File.ReadAllText(path));
            if (s != null && s.linear != null && s.linear.Length == 3) return new Vector3(s.linear[0], s.linear[1], s.linear[2]);
        }
        return MeanPiasek;
    }
    static Texture2D Tex(string name)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Source + name);
        if (!t) throw new InvalidOperationException("R1_MISTRZOWIE_PLAZA: brak tekstury " + Source + name);
        return t;
    }
    public static void UstawPiasek(Material mat, float sea)
    {
        mat.SetTexture("_Piasek", Tex("plaza_piasek_diff_4k.jpg"));
        mat.SetTexture("_PiasekN", Tex("plaza_piasek_nor_4k.jpg"));
        mat.SetTexture("_Mokry", Tex("damp_beach_sand_diff_4k.jpg"));
        mat.SetTexture("_MokryBump", Tex("damp_beach_sand_nor_gl_4k.exr"));
        mat.SetTexture("_Szum", Tex("morze_szum.png"));
        mat.SetVector("_SuchyTint", Tint(Suchy, SredniaPiasku()));
        mat.SetVector("_MokryTint", Tint(Mokry, MeanMokry));
        mat.SetVector("_Kafle", new Vector4(15f * BraxNabrzeze.K, 11f * BraxNabrzeze.K, 0f, 2f * BraxNabrzeze.K));
        mat.SetFloat("_Poziom", sea);
        mat.SetVector("_Mokro", new Vector4(Wbieganie + .02f, Wbieganie + .20f, 0, 0));
    }

    public static void ZastosujMorze(Transform root)
    {
        var ocean = root.Find("Braxhorn harbour water");
        if (!ocean) throw new InvalidOperationException("R1_MISTRZOWIE_MORZE: brak morza portu");
        var old = AssetDatabase.LoadAssetAtPath<Material>("Assets/PlayableGenerated/CityRebuildWater/HarbourWater.mat");
        var shader = Shader.Find("Braxhorn/R1ChampionsMorze");
        if (!old || !shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("R1_MISTRZOWIE_MORZE: brak materialu lub blad shadera");
        float sea = BraxCityWaterBuild.WaterY;
        var pole = new BraxChampionsMorzeBrzeg(60f, -452f, 1468f, 572f, 1024, 512, sea);
        int n = 0;
        foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.name != "Plaża: teren piasku" && f.name != "Wyspa: teren") continue;
            var mesh = f.sharedMesh;
            if (!mesh) continue;
            var v = mesh.vertices;
            var t = mesh.GetTriangles(0);
            for (int i = 0; i + 2 < t.Length; i += 3)
                pole.Piasek(f.transform.TransformPoint(v[t[i]]), f.transform.TransformPoint(v[t[i+1]]), f.transform.TransformPoint(v[t[i+2]]));
            n++;
        }
        if (n == 0 || pole.Odcinki == 0) throw new InvalidOperationException("R1_MISTRZOWIE_MORZE: brak siatki brzegu");
        pole.Licz();
        var tex = new Texture2D(pole.w, pole.h, TextureFormat.RGHalf, false, true)
        { name = "R1 morze: pole brzegu Mistrzow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new ushort[pole.w * pole.h * 2];
        for (int i = 0; i < pole.d.Length; i++)
        {
            px[i*2] = Mathf.FloatToHalf(Mathf.Clamp(pole.d[i], -2000f, 20000f));
            px[i*2+1] = Mathf.FloatToHalf(Mathf.Clamp(pole.dno[i], sea - 20f, sea + 50f));
        }
        tex.SetPixelData(px, 0); tex.Apply(false, false);
        Directory.CreateDirectory(Out);
        BraxZapisAssetu.Utworz(tex, Out + "morze_mistrzow_brzeg.asset");
        var mat = new Material(shader) { name = "R1 morze Mistrzow" };
        // Preserve the existing R1 underside (the above-water pass uses the Champions parameters).
        foreach (string slot in new[] { "_NieboTex", "_FaleNormal", "_Kaustyki", "_DnoTex", "_DnoAlbedo" })
            mat.SetTexture(slot, old.GetTexture(slot));
        foreach (string slot in new[] { "_DeepColor", "_DnoKolor", "_SlonceKolor", "_Otoczenie", "_DalekoKolor" })
            mat.SetColor(slot, old.GetColor(slot));
        foreach (string slot in new[] { "_SunDirection", "_NearRectangle", "_DnoProstokat" })
            mat.SetVector(slot, old.GetVector(slot));
        foreach (string slot in new[] { "_ReflectionStrength", "_ReflectionMip", "_RippleStrength", "_SwellStrength", "_NieboEkspozycja", "_NieboJest", "_NieboObrot", "_FaleSkala", "_KaustykiSkala", "_DnoMax", "_DnoSkala", "_DalekoOd", "_DalekoDo" })
            mat.SetFloat(slot, old.GetFloat(slot));
        mat.SetVector("_R1PodWodaPochlanianie", old.GetVector("_Pochlanianie"));
        mat.SetColor("_R1PodSkyHorizon", old.GetColor("_SkyHorizon")); mat.SetColor("_R1PodSkyZenith", old.GetColor("_SkyZenith"));
        mat.SetTexture("_Brzeg", tex);
        mat.SetVector("_BrzegRect", new Vector4(pole.x0, pole.z0, 1f / (pole.x1 - pole.x0), 1f / (pole.z1 - pole.z0)));
        mat.SetFloat("_Poziom", sea);
        mat.SetTexture("_Szum", Tex("morze_szum.png"));
        mat.SetTexture("_Dno", Tex("damp_beach_sand_diff_4k.jpg"));
        mat.SetVector("_DnoTint", Tint(Mokry, MeanMokry));
        mat.SetFloat("_DnoKafel", 2f * BraxNabrzeze.K);
        mat.SetVector("_Fala", new Vector4(Dlugosc, Okres, Wbieganie, ZasiegWbiegania));
        mat.SetFloat("_WzdluzZ", 1f); // R1 mainland coast runs along Z; island coast runs in all directions.
        BraxZapisAssetu.Utworz(mat, Out + "morze_mistrzow.mat");
        foreach (var renderer in ocean.GetComponentsInChildren<MeshRenderer>(true)) renderer.sharedMaterial = mat;
        // Fine surface around the island: original open sea uses 100 m squares, too coarse for a 20 m wave.
        // Aligned to the existing 100 m lattice; the runtime mesh omits precisely this rectangle.
        var island = Rect.MinMaxRect(984f, -240f, 1484f, 260f);
        mat.SetVector("_R1FineIslandRect", new Vector4(island.xMin, island.yMin, island.xMax, island.yMax));
        var existing = root.GetComponentsInChildren<BraxMorzeZaKamera>(true);
        if (existing.Length > 0)
        {
            WodaWyspy(ocean, island, sea, mat);
            foreach (var mz in existing) { mz.woda = mat; mz.bezWodyWyspy = island; EditorUtility.SetDirty(mz); }
        }
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        Debug.Log("BRAX_R1_MISTRZOWIE_MORZE: terrainMeshes=" + n + " shoreSegments=" + pole.Odcinki + " wave=20/7/0.27/22");
    }

    static void WodaWyspy(Transform parent, Rect rect, float y, Material mat)
    {
        const int n = 250;
        var v = new Vector3[(n + 1) * (n + 1)];
        var t = new int[n * n * 6]; int j = 0;
        for (int x = 0; x <= n; x++)
            for (int z = 0; z <= n; z++)
            {
                int i = x * (n + 1) + z;
                v[i] = new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, (float)x/n), y, Mathf.Lerp(rect.yMin, rect.yMax, (float)z/n));
                if (x == n || z == n) continue;
                int b = i + n + 1;
                t[j++] = i; t[j++] = i + 1; t[j++] = b + 1;
                t[j++] = i; t[j++] = b + 1; t[j++] = b;
            }
        var mesh = new Mesh { name = "R1 morze wyspy - siatka przyboju 2m", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = v; mesh.triangles = t;
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var bounds = mesh.bounds; bounds.Expand(new Vector3(0, 2, 0)); mesh.bounds = bounds;
        BraxZapisAssetu.Utworz(mesh, Out + "morze_mistrzow_wyspa.asset");
        var go = new GameObject("R1 morze wyspy - przyboj");
        go.transform.SetParent(parent, false); go.transform.position = Vector3.zero;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
    }
}

public sealed class BraxR1MorzeMistrzowImport : AssetPostprocessor
{
    public override uint GetVersion() => 1;
    public override int GetPostprocessOrder() => 1000;
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BraxR1MorzeMistrzow.Source, StringComparison.Ordinal)) return;
        string n = Path.GetFileName(assetPath);
        bool szum = n == "morze_szum.png";
        bool color = n == "plaza_piasek_diff_4k.jpg" || n == "damp_beach_sand_diff_4k.jpg";
        bool normal = n == "plaza_piasek_nor_4k.jpg" || n == "damp_beach_sand_nor_gl_4k.exr";
        if (!szum && !color && !normal) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Default; t.textureShape = TextureImporterShape.Texture2D;
        t.sRGBTexture = color; t.alphaSource = TextureImporterAlphaSource.None;
        t.mipmapEnabled = true; t.isReadable = false; t.streamingMipmaps = !szum;
        t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = szum ? 2 : 8;
        t.maxTextureSize = szum ? 512 : 2048;
        t.textureCompression = szum ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        var a = t.GetPlatformTextureSettings("Android");
        a.name = "Android"; a.overridden = true; a.maxTextureSize = t.maxTextureSize;
        a.format = szum ? TextureImporterFormat.RGB24 : TextureImporterFormat.ASTC_6x6; a.compressionQuality = 100;
        t.SetPlatformTextureSettings(a);
    }
}

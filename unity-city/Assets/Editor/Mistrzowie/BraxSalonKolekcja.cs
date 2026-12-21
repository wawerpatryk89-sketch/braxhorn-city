using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using Braxhorn.Paliwa;

// The owner's Unity6 mesh streams are already in metres, y up and +z forward.
// Share the display meshes and materials with the configurator and purchased cars.
public static class BraxSalonKolekcja
{
    [Serializable] class Mapa { public string key, file; public bool linear; }
    [Serializable] class Indeks { public Mapa[] maps; }
    static readonly Dictionary<string, GameObject> wzory = new Dictionary<string, GameObject>();
    static string Baza => BraxMiastoAssety.Baza + BraxChampionsSalonAuto.PaczkaAut5 + "/";
    public static void Wyczysc() => wzory.Clear();
    static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    public const string Wlewy = "Assets/Braxhorn/WlewyV3/";

    static void Wlew(GameObject auto, Vector3 os)
    {
        var wezly = auto.GetComponentsInChildren<Transform>(true);
        var klapka = wezly.Single(t => t.name == "BX_FuelFlap");
        var gniazdo = wezly.Single(t => t.name == "BX_FuelSocket");
        var pistolet = wezly.Single(t => t.name == "BX_NozzleSeat");
        if (Mathf.Abs(os.sqrMagnitude - 1f) > .002f ||
            !klapka.GetComponentInChildren<Renderer>(true) || !gniazdo.GetComponentInChildren<Renderer>(true))
            throw new InvalidDataException("Wlew V3 " + auto.name);
        foreach (var t in klapka.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        var w = auto.AddComponent<BraxWlewV3>();
        w.klapka = klapka; w.gniazdo = gniazdo; w.pistolet = pistolet;
        w.zamknieta = klapka.localRotation; w.os = os.normalized;
    }

    public static void WlewGLB(GameObject auto)
    {
        foreach (var a in auto.GetComponentsInChildren<Animation>(true)) a.enabled = false;
        foreach (var a in auto.GetComponentsInChildren<Animator>(true)) a.enabled = false;
        Wlew(auto, Vector3.up);
    }

    static Material WczytajMaterial(BinaryReader r, Dictionary<string, Texture2D> tekstury)
    {
        string k = r.ReadString(), t = r.ReadString();
        Color c = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);
        c.a = r.ReadSingle();
        float metal = r.ReadSingle(), gloss = r.ReadSingle(), coat = r.ReadSingle(), glow = r.ReadSingle(), scale = r.ReadSingle();
        Texture2D Tex(string typ) => tekstury.TryGetValue(t + "_" + typ, out var mapa) ? mapa : null;
        var mat = new Material(Shader.Find(BraxCityMaterials.ShaderName)) { name = k, enableInstancing = true };
        var kolor = Tex("Color"); var mask = Tex("Mask"); var normal = Tex("Normal");
        if (!string.IsNullOrEmpty(t) && !kolor && !mask && !normal) throw new InvalidDataException("Brak tekstur " + t);
        if (kolor) mat.SetTexture("_MainTex", kolor);
        if (mask) mat.SetTexture("_ARM", mask);
        if (normal) mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_NormalEncoding", 0); mat.SetFloat("_BumpScale", normal ? scale : 0);
        mat.SetFloat("_Metallic", mask ? 1f : metal);
        mat.SetFloat("_Roughness", mask ? 1f : 1f - gloss);
        mat.SetFloat("_ReflectionStrength", .4f + .25f * coat);
        mat.SetColor("_Color", c); mat.SetFloat("_Cull", 0); mat.SetFloat("_VertexTint", 0);
        mat.SetVector("_SunDirection", BraxCityMaterials.SunDirection);
        if (glow > 0)
        {
            mat.SetTexture("_EmissionMap", Tex("Glow") ?? kolor);
            mat.SetColor("_EmissionColor", Color.white * glow);
        }
        if (c.a < 1f)
        {
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0); mat.SetFloat("_Transparent", 1);
        }
        return mat;
    }

    static Renderer Siatka(BinaryReader r, int level, GameObject root, Dictionary<string, Material> materials, string folder,
        BinaryReader port = null, int expected = 0)
    {
        string id = r.ReadString(); var pivot = V(r);
        string part = id.Split(new[] { "__" }, StringSplitOptions.None)[0];
        var parent = root.transform.Find(part);
        if (!parent)
        {
            parent = new GameObject(part).transform;
            parent.SetParent(root.transform, false); parent.localPosition = pivot;
        }
        var go = new GameObject(id + "_LOD" + level); go.transform.SetParent(parent, false);
        int count = r.ReadInt32();
        var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>();
        var ms = new Material[count]; var sub = new int[count][];
        for (int i = 0; i < count; i++)
        {
            string key = r.ReadString();
            ms[i] = materials[key];
            int nv = r.ReadInt32(), ni = r.ReadInt32(), start = verts.Count;
            var data = r;
            // W LOD0 zastępujemy poszycie elementem z otworem. Pokrywa korzysta z tego samego lakieru.
            if (port != null && level == 0 && id == "Shell" && key == "Paint")
            {
                int bytes = checked(nv * 32 + ni * 4);
                if (nv != expected || port.ReadString() != key || r.ReadBytes(bytes).Length != bytes)
                    throw new InvalidDataException("Niezgodne poszycie " + root.name);
                data = port;
                nv = data.ReadInt32(); ni = data.ReadInt32();
            }
            for (int j = 0; j < nv; j++)
            {
                verts.Add(V(data)); normals.Add(V(data)); uv.Add(new Vector2(data.ReadSingle(), data.ReadSingle()));
            }
            sub[i] = new int[ni];
            for (int j = 0; j < ni; j++) sub[i][j] = start + data.ReadInt32();
        }
        var mesh = new Mesh { name = go.name, indexFormat = verts.Count >= 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.subMeshCount = count;
        for (int j = 0; j < count; j++) mesh.SetTriangles(sub[j], j, false);
        mesh.RecalculateBounds(); mesh.RecalculateTangents();
        BraxZapisAssetu.Utworz(mesh, folder + "/" + mesh.name + ".asset");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = ms;
        if (id.Contains("__")) mr.shadowCastingMode = ShadowCastingMode.Off;
        return mr;
    }

    public static GameObject Wczytaj(string id, string folder, Transform rama, bool konfigurator)
    {
        if (konfigurator)
        {
            if (!wzory.TryGetValue(id, out var wzor) || !wzor) throw new InvalidDataException("Brak egzemplarza " + id);
            return UnityEngine.Object.Instantiate(wzor, rama, false);
        }
        var mapy = new Dictionary<string, Texture2D>();
        foreach (var m in JsonUtility.FromJson<Indeks>(File.ReadAllText(Baza + id + ".json")).maps)
        {
            var path = Baza + "_tekstury/" + m.file;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!tex || !imp || imp.sRGBTexture == m.linear || !imp.mipmapEnabled)
                throw new InvalidDataException("SALON: import " + path);
            mapy.Add(m.key, tex);
        }
        folder += "/" + id;
        Directory.CreateDirectory(folder);
        var auto = new GameObject(id); auto.transform.SetParent(rama, false);
        using var stream = File.OpenRead(Baza + id + ".bytes");
        using var r = new BinaryReader(new GZipStream(stream, CompressionMode.Decompress));
        if (r.ReadUInt32() != 0x42584754) throw new InvalidDataException(id);
        var materiały = new Dictionary<string, Material>();
        int ile = r.ReadInt32();
        for (int i = 0; i < ile; i++)
        {
            var mat = WczytajMaterial(r, mapy);
            BraxZapisAssetu.Utworz(mat, folder + "/" + mat.name + ".mat");
            materiały.Add(mat.name, mat);
        }
        using var port = new BinaryReader(new GZipStream(File.OpenRead(Wlewy + id + ".bytes"), CompressionMode.Decompress));
        if (port.ReadUInt32() != 0x33465842) throw new InvalidDataException("Wlew " + id);
        int expected = port.ReadInt32();
        var os = V(port);
        var znacznik = new GameObject("BX_FuelPort").transform;
        znacznik.SetParent(auto.transform, false); znacznik.localPosition = V(port);
        var cel = new GameObject("BX_NozzleSeat").transform;
        cel.SetParent(znacznik, false); cel.localPosition = V(port) - znacznik.localPosition;
        cel.localRotation = Quaternion.LookRotation(V(port), V(port));
        int finish = port.ReadInt32();
        for (int i = 0; i < finish; i++)
        {
            var mat = WczytajMaterial(port, mapy);
            BraxZapisAssetu.Utworz(mat, folder + "/" + mat.name + ".mat");
            materiały.Add(mat.name, mat);
        }
        var lods = new LOD[3]; float[] progi = { .57f, .22f, .012f };
        for (int j = 0; j < lods.Length; j++)
        {
            var rr = new Renderer[r.ReadInt32()];
            for (int i = 0; i < rr.Length; i++) rr[i] = Siatka(r, j, auto, materiały, folder, port, expected);
            if (j == 0)
            {
                int original = rr.Length;
                Array.Resize(ref rr, original + 2);
                rr[original] = Siatka(port, 0, auto, materiały, folder);
                rr[original + 1] = Siatka(port, 0, auto, materiały, folder);
                if (port.BaseStream.ReadByte() != -1) throw new InvalidDataException("Nadmiar danych " + id);
                Wlew(auto, os);
            }
            lods[j] = new LOD(progi[j], rr);
        }
        var lod = auto.AddComponent<LODGroup>(); lod.SetLODs(lods); lod.RecalculateBounds();
        wzory.Add(id, auto);
        return auto;
    }

    public static void Podlacz(Transform root, GameObject copy, string id)
    {
        var drzwi = root.GetComponent<BraxChampionsDrzwiSalonu>();
        if (!drzwi || drzwi.skrzydla.Length != 2) throw new InvalidDataException("Drzwi " + id);
        if (!copy.transform.Find("Engine")) return;
        bool tyl = id == "v77_bx10023";
        drzwi.tylnySilnik = tyl;
        drzwi.silnik = copy.transform.Find("Engine");
        using var r = new BinaryReader(File.OpenRead(Baza + id + "Motion.bytes"));
        if (r.ReadInt32() != 0x37375642) throw new InvalidDataException("Ruch " + id);
        var kanaly = new List<BraxChampionsDrzwiSalonu.Kanal>();
        int n = r.ReadInt32();
        for (int i = 0; i < n; i++)
        {
            string nazwa = r.ReadString();
            var cel = copy.transform.Find(nazwa);
            int dim = r.ReadInt32(), liczba = r.ReadInt32();
            if (!cel || (dim != 3 && dim != 4) || liczba < 2) throw new InvalidDataException(nazwa);
            var dane = new Vector4[liczba];
            int szczyt = 0; float max = 0;
            for (int k = 0; k < liczba; k++)
            {
                r.ReadSingle();
                var v = V(r); dane[k] = new Vector4(v.x, v.y, v.z, dim == 4 ? r.ReadSingle() : 0);
                float roznica = (dane[k] - dane[0]).sqrMagnitude;
                if (roznica > max) { szczyt = k; max = roznica; }
            }
            int od = 0;
            while (od + 1 < szczyt && (dane[od + 1] - dane[0]).sqrMagnitude < 1e-10f) od++;
            var kanal = new BraxChampionsDrzwiSalonu.Kanal {
                cel = cel, pozycja = dim == 3, pokrywa = nazwa == "Hood" || nazwa == "EngineCover",
                drzwi = nazwa.StartsWith("Door_"), klatki = dane.Skip(od).Take(szczyt - od + 1).ToArray()
            };
            if (kanal.pokrywa) drzwi.pokrywa = cel;
            kanaly.Add(kanal);
        }
        drzwi.kanaly = kanaly.ToArray();
        if (!drzwi.pokrywa) throw new InvalidDataException("Brak pokrywy " + id);
    }

    public static void Sprawdz(Scene scena)
    {
        var sprzedaz = scena.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<BraxChampionsSalonSprzedaz>(true)).Single();
        var lista = BraxChampionsSalonAuto.Auta;
        if (!sprzedaz.konfigurator || sprzedaz.pliki.Length != lista.Length ||
            sprzedaz.konfigurator.modele.Length != lista.Length || sprzedaz.odbior.Distinct().Count() != lista.Length)
            throw new InvalidOperationException("Salon: niepełny katalog lub odbiór");
        foreach (var a in lista)
        {
            int i = Array.IndexOf(sprzedaz.pliki, a.plik);
            if (i < 0 || !sprzedaz.auta[i] || !sprzedaz.odbior[i] || sprzedaz.ceny[i] <= 0)
                throw new InvalidOperationException("Salon: brak auta lub odbioru " + a.plik);
            var m = sprzedaz.konfigurator.modele.Single(x => x.plik == a.plik);
            if (!m.korzen) throw new InvalidOperationException("Salon: brak modelu " + a.plik);
            if (a.paczka == BraxChampionsSalonAuto.PaczkaAut5 || BraxChampionsSalonAuto.WlewPrestige(a))
            {
                foreach (var model in new[] { sprzedaz.auta[i], m.korzen.transform })
                {
                    var w = model.GetComponentsInChildren<BraxWlewV3>(true).Single();
                    if (!w.klapka || !w.gniazdo || !w.pistolet ||
                        (model == m.korzen.transform && !m.nadwozie.Any(r => r && r.transform.IsChildOf(w.klapka))))
                        throw new InvalidOperationException("Salon: wlew lub lakier klapki " + a.plik);
                }
            }
            if (a.paczka != BraxChampionsSalonAuto.PaczkaAut5) continue;
            foreach (var korzen in new[] { sprzedaz.auta[i], m.korzen.transform })
            {
                var drzwi = korzen.GetComponent<BraxChampionsDrzwiSalonu>();
                var lod = korzen.GetComponentsInChildren<LODGroup>(true).Single(g => g.transform.name == a.plik + " | GLB");
                if (lod.lodCount != 3 || lod.GetLODs().Any(l => l.renderers.Length == 0 || l.renderers.Any(x => !x)) ||
                    !drzwi || !drzwi.ZawiasKierowcy || m.nadwozie.Length == 0 ||
                    ((a.plik == "k88_bx10024" || a.plik == "v77_bx10023") && (!drzwi.pokrywa || !drzwi.silnik)))
                    throw new InvalidOperationException("Salon: niepełny model " + a.plik);
            }
        }
        Debug.Log("MISTRZOWIE_SALON_OK auta=" + lista.Length);
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Właściciel 21.12.2026, 22:08: „najpierw przenieś cały obóz do blendera, zobacz jakie mamy tam możliwości i trzeba
// zrobić go premium z wyglądu”. Zapisuje gotową scenę obozu (siatki, rozmieszczenie, materiały, tekstury, napisy,
// światła) do build/ObozBlender, skąd unity-tools/oboz/blender/import_obozu.py składa plik .blend w Blenderze 5.1.
// Tylko odczyt sceny: niczego nie zmienia, nie uruchamia Play Mode i nie buduje APK. Repo jest publiczne, więc
// workflow szyfruje wynik (unity-tools/oboz/blender/pakuj.py) przed wysłaniem artefaktu.
public static class BraxObozEksportBlender
{
    [Serializable] sealed class Obiekt
    {
        public int id, siatka = -1, lod = -1, lodGrupa = -1, wierzcholki, trojkaty;
        public string sciezka, rodzaj; public int[] materialy; public float[] m, srodek, rozmiar;
        public bool widoczny, kolizja, cien, gpu;
    }
    [Serializable] sealed class Podsiatka { public int start, ile; public string topologia; }
    [Serializable] sealed class Siatka
    {
        public int id, wierzcholki, indeksy; public string nazwa, plik; public long offset;
        public bool normalne, uv, kolory; public List<Podsiatka> podsiatki = new List<Podsiatka>();
    }
    [Serializable] sealed class Liczba { public string n; public float v; }
    [Serializable] sealed class Barwa { public string n; public float[] v; }
    [Serializable] sealed class Mapa { public string n; public int tekstura = -1; public float[] st; }
    [Serializable] sealed class Mat
    {
        public int id, kolejka; public string nazwa, shader, plik; public string[] slowa;
        public List<Liczba> liczby = new List<Liczba>(); public List<Barwa> barwy = new List<Barwa>(); public List<Mapa> mapy = new List<Mapa>();
    }
    [Serializable] sealed class Tekstura
    {
        public int id, szer, wys, mipy; public string nazwa, plik, format, rodzaj, wynik, blad; public bool srgb, streaming, odczyt; public long bajty;
    }
    [Serializable] sealed class Napis { public string sciezka, tekst, kotwica; public float znak; public int font; public float[] barwa, m, srodek, rozmiar; public bool widoczny; }
    [Serializable] sealed class Swiatlo { public string sciezka, typ; public float[] barwa, m; public float moc, zasieg, kat; public bool wlaczone; }
    [Serializable] sealed class Zdjecie { public string plik, obiekt; public float[] kamera, cel; }
    [Serializable] sealed class Scena
    {
        public string status = "incomplete", blad, commit, unity; public float k, ambient, mgla; public float[] mglaBarwa;
        public List<Obiekt> obiekty = new List<Obiekt>(); public List<Siatka> siatki = new List<Siatka>();
        public List<Mat> materialy = new List<Mat>(); public List<Tekstura> tekstury = new List<Tekstura>();
        public List<Napis> napisy = new List<Napis>(); public List<Swiatlo> swiatla = new List<Swiatlo>();
        public List<Zdjecie> zdjecia = new List<Zdjecie>(); public List<string> ostrzezenia = new List<string>(); public int niebo = -1;
    }

    internal static string Wyjscie => Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/ObozBlender"));
    static Scena s; static FileStream bin; static DateTime termin;
    static readonly Dictionary<Mesh, int> siatki = new Dictionary<Mesh, int>();
    static readonly Dictionary<Material, int> materialy = new Dictionary<Material, int>();
    static readonly Dictionary<Texture, int> tekstury = new Dictionary<Texture, int>();

    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Eksport do Blendera wymaga osobnego edytora w trybie wsadowym");
        Directory.CreateDirectory(Path.Combine(Wyjscie, "tekstury")); Directory.CreateDirectory(Path.Combine(Wyjscie, "zdjecia"));
        s = new Scena { commit = Argument("-campSourceSha", ""), unity = Application.unityVersion, k = BraxObozSceneInfo.WorldScale };
        termin = DateTime.UtcNow.AddMinutes(200);
        if (DateTime.TryParse(Argument("-campDeadline", ""), CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t)) termin = t;
        int kod = 1;
        try
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            var bootstrap = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(BraxObozCharacters.Generated);
            EditorSceneManager.SaveScene(bootstrap, BraxObozCharacters.Generated + "/BlenderExportBootstrap.unity");
            BraxObozEnvironment.Prepare(); BraxObozActors.Assemble();
            EditorSceneManager.OpenScene(BraxObozActors.ScenePath, OpenSceneMode.Single);
            if (!Object.FindFirstObjectByType<BraxObozSceneInfo>()) throw new InvalidOperationException("Brak produkcyjnej sceny obozu");
            var nowy = Object.FindFirstObjectByType<BraxObozWidokPremium>();
            if (Argument("-campReviewScope", "") == "wyglad")
            {
                // Same zdjęcia gotowej sceny z nowym wyglądem: spacer z wysokości oczu w dzień i wieczorem. Bez eksportu siatek i bez APK.
                if (nowy) nowy.Pokaz(true); else Uwaga("brak BraxObozWidokPremium w scenie");
                Spacer();
            }
            else
            {
                using (bin = new FileStream(Path.Combine(Wyjscie, "siatki.bin"), FileMode.Create, FileAccess.Write)) Zapisz();
                s.status = "scena"; Json();
                Zdjecia();
            }
            s.status = "pass"; kod = 0;
        }
        catch (Exception ex) { s.blad = ex.ToString(); Debug.LogError("OBOZ_BLENDER " + ex); }
        Json();
        Debug.Log("OBOZ_BLENDER status=" + s.status + " obiekty=" + s.obiekty.Count + " siatki=" + s.siatki.Count + " materialy=" + s.materialy.Count +
            " tekstury=" + s.tekstury.Count + " napisy=" + s.napisy.Count + " swiatla=" + s.swiatla.Count + " zdjecia=" + s.zdjecia.Count + " ostrzezenia=" + s.ostrzezenia.Count);
        EditorApplication.Exit(kod);
    }

    internal static void Json() => File.WriteAllText(Path.Combine(Wyjscie, "scena.json"), JsonUtility.ToJson(s));

    // Nagranie ruchu dnia (BraxObozNagranie): te same bloki siatek, materiałów i tekstur, tylko dla postaci i poruszanych rzeczy.
    internal static void OtworzNagranie()
    {
        Directory.CreateDirectory(Path.Combine(Wyjscie, "tekstury")); siatki.Clear(); materialy.Clear(); tekstury.Clear();
        s = new Scena { commit = Argument("-campSourceSha", ""), unity = Application.unityVersion, k = BraxObozSceneInfo.WorldScale };
        bin = new FileStream(Path.Combine(Wyjscie, "siatki.bin"), FileMode.Create, FileAccess.Write);
    }
    internal static int SiatkaNagrania(Mesh mesh) => Geometria(mesh, false);
    internal static int MaterialNagrania(Material m) => Material(m);
    internal static void ZamknijNagranie(bool sa) { bin.Dispose(); s.status = sa ? "pass" : "incomplete"; Json(); }
    static string Argument(string name, string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++) if (args[i] == name) return args[i + 1];
        return fallback;
    }
    static void Uwaga(string co) { if (s.ostrzezenia.Count < 500) s.ostrzezenia.Add(co); }
    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] V(Color c) => new[] { c.r, c.g, c.b, c.a };
    static float[] V(Matrix4x4 m) { var w = new float[16]; for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) w[r * 4 + c] = m[r, c]; return w; }
    static string Sciezka(Transform t) { string p = t.name; for (t = t.parent; t; t = t.parent) p = t.name + "/" + p; return p; }

    static void Zapisz()
    {
        s.ambient = RenderSettings.ambientIntensity; s.mgla = RenderSettings.fog ? RenderSettings.fogDensity : 0f; s.mglaBarwa = V(RenderSettings.fogColor);
        if (RenderSettings.skybox) s.niebo = Material(RenderSettings.skybox);
        var lody = new Dictionary<Renderer, (int grupa, int lod)>();
        int nr = 0;
        foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            var l = g.GetLODs();
            for (int i = 0; i < l.Length; i++) foreach (var r in l[i].renderers) if (r && !lody.ContainsKey(r)) lody[r] = (nr, i);
            nr++;
        }
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
        {
            try { Renderuj(r, lody); }
            catch (Exception ex) { Uwaga("obiekt " + Sciezka(r.transform) + ": " + ex.Message); }
        }
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            s.swiatla.Add(new Swiatlo { sciezka = Sciezka(l.transform), typ = l.type.ToString(), barwa = V(l.color * (l.useColorTemperature ? Mathf.CorrelatedColorTemperatureToRGB(l.colorTemperature) : Color.white)),
                m = V(l.transform.localToWorldMatrix), moc = l.intensity, zasieg = l.range, kat = l.spotAngle, wlaczone = l.enabled && l.gameObject.activeInHierarchy });
    }

    static void Renderuj(Renderer r, Dictionary<Renderer, (int grupa, int lod)> lody)
    {
        bool widoczny = r.enabled && r.gameObject.activeInHierarchy; var b = r.bounds;
        var text = r.GetComponent<TextMesh>();
        if (text)
        {
            s.napisy.Add(new Napis { sciezka = Sciezka(r.transform), tekst = text.text, kotwica = text.anchor.ToString(), znak = text.characterSize, font = text.fontSize,
                barwa = V(text.color), m = V(r.transform.localToWorldMatrix), srodek = V(b.center), rozmiar = V(b.size), widoczny = widoczny });
            return;
        }
        var o = new Obiekt { id = s.obiekty.Count, sciezka = Sciezka(r.transform), rodzaj = r.GetType().Name, widoczny = widoczny, srodek = V(b.center), rozmiar = V(b.size),
            cien = r.shadowCastingMode != ShadowCastingMode.Off, kolizja = r.GetComponentInParent<Collider>(), m = V(r.transform.localToWorldMatrix) };
        if (lody.TryGetValue(r, out var lod)) { o.lodGrupa = lod.grupa; o.lod = lod.lod; }
        o.materialy = r.sharedMaterials.Select(Material).ToArray();
        o.gpu = r.sharedMaterials.Any(m => m && m.enableInstancing);
        Mesh mesh = null; bool wypieczona = false;
        if (r is SkinnedMeshRenderer skin && skin.sharedMesh)
        {
            // Upieczona poza zawiera już skalę obiektu, więc macierz jest bez skali (por. czapka kierowcy, 20.12).
            mesh = new Mesh { indexFormat = IndexFormat.UInt32, name = skin.sharedMesh.name }; skin.BakeMesh(mesh); wypieczona = true;
            o.m = V(Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one));
        }
        else if (r is MeshRenderer) { var f = r.GetComponent<MeshFilter>(); mesh = f ? f.sharedMesh : null; }
        if (mesh)
        {
            o.wierzcholki = mesh.vertexCount;
            for (int i = 0; i < mesh.subMeshCount; i++) o.trojkaty += (int)(mesh.GetIndexCount(i) / 3);
            // Dalsze poziomy LOD zostają tylko w spisie (liczba trójkątów); do Blendera idzie to, co widać z bliska.
            if (o.lod <= 0) o.siatka = Geometria(mesh, wypieczona);
        }
        if (wypieczona) Object.DestroyImmediate(mesh);
        s.obiekty.Add(o);
    }

    static void Pisz<T>(NativeArray<T> dane) where T : struct
    {
        var bajty = dane.Reinterpret<byte>(Unity.Collections.LowLevel.Unsafe.UnsafeUtility.SizeOf<T>()).ToArray();
        bin.Write(bajty, 0, bajty.Length);
    }
    // Układ bloku: pozycje float3, normalne float3 (gdy są), uv float2 (gdy są), kolory rgba8 (gdy są), indeksy int32.
    static int Geometria(Mesh mesh, bool wypieczona)
    {
        if (!wypieczona && siatki.TryGetValue(mesh, out int znana)) return znana;
        int n = mesh.vertexCount; if (n == 0) return -1;
        var w = new Siatka { id = s.siatki.Count, wierzcholki = n, nazwa = mesh.name, plik = wypieczona ? "" : AssetDatabase.GetAssetPath(mesh), offset = bin.Position };
        using (var tab = MeshUtility.AcquireReadOnlyMeshData(mesh))
        {
            var d = tab[0];
            using (var p = new NativeArray<Vector3>(n, Allocator.TempJob)) { d.GetVertices(p); Pisz(p); }
            w.normalne = d.HasVertexAttribute(VertexAttribute.Normal);
            if (w.normalne) using (var p = new NativeArray<Vector3>(n, Allocator.TempJob)) { d.GetNormals(p); Pisz(p); }
            w.uv = d.HasVertexAttribute(VertexAttribute.TexCoord0);
            if (w.uv) using (var p = new NativeArray<Vector2>(n, Allocator.TempJob)) { d.GetUVs(0, p); Pisz(p); }
            w.kolory = d.HasVertexAttribute(VertexAttribute.Color);
            if (w.kolory) using (var p = new NativeArray<Color32>(n, Allocator.TempJob)) { d.GetColors(p); Pisz(p); }
            for (int i = 0; i < d.subMeshCount; i++)
            {
                var sub = d.GetSubMesh(i);
                w.podsiatki.Add(new Podsiatka { start = w.indeksy, ile = sub.indexCount, topologia = sub.topology.ToString() });
                if (sub.indexCount == 0) continue;
                using (var p = new NativeArray<int>(sub.indexCount, Allocator.TempJob)) { d.GetIndices(p, i, true); Pisz(p); }
                w.indeksy += sub.indexCount;
            }
        }
        s.siatki.Add(w); if (!wypieczona) siatki[mesh] = w.id;
        return w.id;
    }

    static int Material(Material m)
    {
        if (!m) return -1;
        if (materialy.TryGetValue(m, out int znany)) return znany;
        var w = new Mat { id = s.materialy.Count, nazwa = m.name, shader = m.shader ? m.shader.name : "", plik = AssetDatabase.GetAssetPath(m), kolejka = m.renderQueue, slowa = m.shaderKeywords };
        s.materialy.Add(w); materialy[m] = w.id;
        if (!m.shader) return w.id;
        for (int i = 0; i < m.shader.GetPropertyCount(); i++)
        {
            string n = m.shader.GetPropertyName(i);
            switch (m.shader.GetPropertyType(i))
            {
                case ShaderPropertyType.Color: w.barwy.Add(new Barwa { n = n, v = V(m.GetColor(n)) }); break;
                case ShaderPropertyType.Vector: var v = m.GetVector(n); w.barwy.Add(new Barwa { n = n, v = new[] { v.x, v.y, v.z, v.w } }); break;
                case ShaderPropertyType.Float: case ShaderPropertyType.Range: w.liczby.Add(new Liczba { n = n, v = m.GetFloat(n) }); break;
                case ShaderPropertyType.Texture:
                    var tex = m.GetTexture(n); if (!tex) break;
                    var sc = m.GetTextureScale(n); var of = m.GetTextureOffset(n);
                    w.mapy.Add(new Mapa { n = n, tekstura = Tex(tex), st = new[] { sc.x, sc.y, of.x, of.y } }); break;
            }
        }
        return w.id;
    }

    static int Tex(Texture tex)
    {
        if (tekstury.TryGetValue(tex, out int znana)) return znana;
        string plik = AssetDatabase.GetAssetPath(tex);
        var w = new Tekstura { id = s.tekstury.Count, nazwa = tex.name, plik = plik, szer = tex.width, wys = tex.height, mipy = tex.mipmapCount, rodzaj = tex.GetType().Name,
            format = tex.graphicsFormat.ToString(), srgb = GraphicsFormatUtility.IsSRGBFormat(tex.graphicsFormat), odczyt = tex.isReadable, bajty = Profiler.GetRuntimeMemorySizeLong(tex) };
        s.tekstury.Add(w); tekstury[tex] = w.id;
        try
        {
            if (tex is Texture2D t2) { w.streaming = t2.streamingMipmaps; w.wynik = Obraz(t2, w, plik); }
        }
        catch (Exception ex) { w.blad = ex.Message; }
        return w.id;
    }

    static string Obraz(Texture2D tex, Tekstura w, string plik)
    {
        string baza = "tekstury/t" + w.id.ToString("D4"), roz = Path.GetExtension(plik).ToLowerInvariant();
        if ((roz == ".hdr" || roz == ".exr") && plik.Contains("/Panoramy/")) { File.Copy(plik, Path.Combine(Wyjscie, baza + roz), true); return baza + roz; }
        // 1K wystarcza do oglądania z bliska w Blenderze; murale, tablice i koszula kierowcy 2K, żeby napisy były czytelne.
        int limit = Application.isPlaying || plik.Contains("/Murale/") || plik.Contains("/Male_Adult_14/") || plik.Contains("Tablica") ? 2048 : 1024;
        float q = Mathf.Min(1f, limit / (float)Mathf.Max(tex.width, tex.height));
        int sz = Mathf.Max(1, Mathf.RoundToInt(tex.width * q)), wy = Mathf.Max(1, Mathf.RoundToInt(tex.height * q));
        var rt = RenderTexture.GetTemporary(sz, wy, 0, RenderTextureFormat.ARGB32, w.srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
        var px = new Texture2D(sz, wy, TextureFormat.RGBA32, false, !w.srgb); var aktywny = RenderTexture.active;
        try
        {
            Graphics.Blit(tex, rt); RenderTexture.active = rt;
            px.ReadPixels(new Rect(0, 0, sz, wy), 0, 0); px.Apply(false);
            bool alfa = false; var dane = px.GetPixels32();
            for (int i = 0; i < dane.Length; i += 7) if (dane[i].a < 250) { alfa = true; break; }
            File.WriteAllBytes(Path.Combine(Wyjscie, baza + (alfa ? ".png" : ".jpg")), alfa ? px.EncodeToPNG() : px.EncodeToJPG(92));
            return baza + (alfa ? ".png" : ".jpg");
        }
        finally { RenderTexture.active = aktywny; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(px); }
    }

    // Wzorzec: jak ta sama część obozu wygląda w silniku gry (światło, mgła, shadery telefonu). Blender ma własne
    // światło, więc bez tych kadrów nie wiadomo, co jest winą modelu, a co tylko innego podglądu.
    static readonly (string n, Vector3 z, Vector3 cel, float kat)[] Kamery =
    {
        ("s_bieznia",new Vector3(-31.0f,1.7f,28.2f),new Vector3(-32.5f,1.05f,30.75f),50f),
        ("s_rower",new Vector3(-31.5f,1.75f,35.9f),new Vector3(-32.5f,1.0f,37.7f),46f),
        ("s_ekran",new Vector3(-32.1f,1.78f,30.1f),new Vector3(-32.5f,1.6f,31.36f),46f),
        ("s_brama",new Vector3(-2.6f,1.8f,-140f),new Vector3(1.4f,2.6f,-112f),62f),
        ("s_przybramie",new Vector3(8.6f,1.75f,-122.6f),new Vector3(27f,0.5f,-114.5f),62f),
        ("s_przystanek",new Vector3(23.7f,1.8f,-84.2f),new Vector3(28.8f,1.1f,-93.5f),62f),
        ("s_plac",new Vector3(-12.6f,1.8f,-74.6f),new Vector3(1.5f,0.8f,-86f),66f),
        ("s_kadra",new Vector3(-17f,1.75f,-90.3f),new Vector3(-33f,1.6f,-98.8f),64f),
        ("s_stolowka",new Vector3(-32.0f,1.8f,-82.3f),new Vector3(-41.5f,1.6f,-75.4f),66f),
        ("s_laznia",new Vector3(-57.6f,1.8f,-40.4f),new Vector3(-67f,1.7f,-50f),64f),
        ("s_zbiornik",new Vector3(-77.6f,1.8f,-43.4f),new Vector3(-72.4f,2.6f,-55f),62f),
        ("s_domki",new Vector3(-49.6f,1.8f,-9.0f),new Vector3(-52.4f,1.4f,-30f),64f),
        ("s_arena",new Vector3(-52.2f,1.8f,-17.6f),new Vector3(-55.6f,1.7f,-2f),62f),
        ("s_ognisko",new Vector3(-59.4f,1.85f,-14.2f),new Vector3(-67.6f,0.8f,-6.4f),62f),
        ("s_ring",new Vector3(-29.6f,1.8f,6.2f),new Vector3(-22.4f,1.3f,15.6f),62f),
        ("s_pawilon",new Vector3(3.6f,1.8f,36.4f),new Vector3(-6.5f,2.5f,48f),68f),
        ("s_silownia",new Vector3(-29.6f,1.8f,18.6f),new Vector3(-42f,2.3f,31f),66f),
        ("s_oktagon",new Vector3(8.8f,1.8f,-20.4f),new Vector3(0f,1.7f,-5f),62f),
        ("s_tablica",new Vector3(4.9f,1.8f,-12.6f),new Vector3(11.9f,2.15f,-18.6f),56f),
        ("s_hala",new Vector3(43.4f,1.8f,-43.8f),new Vector3(44.1f,3.2f,-62f),68f),
        ("s_start",new Vector3(61.0f,2.1f,-80.4f),new Vector3(63.8f,0.4f,-52f),60f),
        ("s_meta",new Vector3(66.2f,2.5f,37.4f),new Vector3(62.2f,0.6f,12f),60f),
        ("s_petla",new Vector3(80.0f,1.9f,-34.5f),new Vector3(84.2f,0.9f,-14f),60f),
        ("s_magazyn",new Vector3(-20.6f,1.8f,-77.4f),new Vector3(-25.6f,1.7f,-69.6f),64f),
        ("s_wiata",new Vector3(-34.5f,1.8f,-33.2f),new Vector3(-22f,1.4f,-41f),62f),
        ("w_domek",new Vector3(-45.2f,1.7f,-17.9f),new Vector3(-38.8f,1.0f,-17.9f),76f),
        ("w_stolowka",new Vector3(-34.6f,1.85f,-66.6f),new Vector3(-45.5f,1.0f,-72f),74f),
        ("w_hala",new Vector3(44f,1.75f,-58.6f),new Vector3(44f,1.7f,-74f),66f),
        ("w_sauna",new Vector3(-49.4f,1.75f,-85.6f),new Vector3(-43.6f,1.0f,-86.6f),76f),
        ("w_laznia",new Vector3(-66f,1.65f,-46.4f),new Vector3(-66f,1.2f,-53f),72f),
        ("w_magazyn",new Vector3(-22.2f,1.75f,-64.9f),new Vector3(-27.6f,1.0f,-68.8f),76f),
        ("w_medyczny",new Vector3(-26.4f,1.75f,-87.3f),new Vector3(-24.4f,1.0f,-82.0f),76f),
        ("w_kadra",new Vector3(-27.9f,1.8f,-100.9f),new Vector3(-33.0f,.9f,-103.6f),74f),
        ("d_dojazd",new Vector3(6.5f,2.0f,-196f),new Vector3(0f,1.5f,-150f),60f),
        ("d_plac_przyjazd",new Vector3(22f,1.8f,-79f),new Vector3(10f,1.2f,-96f),62f)
    };
    static void Spacer()
    {
        var go = new GameObject("Kamera wyglądu") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>();
        var rt = new RenderTexture(1280, 640, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 }; var px = new Texture2D(1280, 640, TextureFormat.RGB24, false);
        var slonce = RenderSettings.sun; float jas = slonce ? slonce.intensity : 0f, amb = RenderSettings.ambientIntensity, odb = RenderSettings.reflectionIntensity; var mgla = RenderSettings.fogColor; var niebo = RenderSettings.skybox;
        int zm = Shader.PropertyToID("_ObozZmierzch"), wn = Shader.PropertyToID("_ObozWnetrza"); int nr = 0; var od = DateTime.UtcNow;
        // Zdjęcia robi edytor bez uruchomionej gry: ludzie stoją wtedy w pozie z modelu, więc na czas zdjęć są schowani. Lampy świecą
        // tak jak w grze (BraxObozLocalLight): te w zasięgu kamery, na dworze od zmierzchu.
        var ludzie = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(x => x.enabled).ToArray(); foreach (var x in ludzie) x.enabled = false;
        var lampy = Object.FindObjectsByType<BraxObozLocalLight>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(x => x.source).ToArray(); var blok = new MaterialPropertyBlock();
        var widok = Object.FindFirstObjectByType<BraxObozWidokPremium>(); if (widok) widok.Swiatla();
        void Lampy(Vector3 p, bool wieczor)
        {
            foreach (var l in lampy)
            {
                float moc = wieczor ? 1f : 0f, d = Vector3.Distance(p, l.transform.position); bool blisko = moc > 0f && d < l.range; l.source.enabled = blisko;
                if (blisko && l.mocNominalna > 0f) l.source.intensity = l.mocNominalna * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(l.range, l.range - 5f * s.k, d));
                if (l.klosz) { l.klosz.GetPropertyBlock(blok, 2); blok.SetColor("_EmissionColor", new Color(1f, .78f, .51f) * (1.45f * moc)); l.klosz.SetPropertyBlock(blok, 2); }
            }
        }
        try
        {
            cam.nearClipPlane = .1f; cam.farClipPlane = 1600f; cam.clearFlags = CameraClearFlags.Skybox; cam.enabled = false; cam.targetTexture = rt; QualitySettings.shadowDistance = 45f; QualitySettings.shadows = ShadowQuality.All;
            // Bez MSAA: programowy renderer liczył z nim las do 14 minut na zdjęcie (bez niego 68 zdjęć w 3,6 min). Lampy osobno na końcu: najpierw dzień i wieczór
            // z samym światłem wypalonym, a na końcu wybrane kadry z zapalonymi lampami jak w grze.
            string[] zLampami = { "s_domki", "s_oktagon", "s_plac", "s_stolowka", "s_ring", "s_hala", "s_ognisko", "s_brama" };
            foreach (int przebieg in new[] { 0, 1, 2 })
            {
                bool wieczor = przebieg > 0, zapal = przebieg == 2;
                Shader.SetGlobalFloat(zm, wieczor ? 1f : 0f); Shader.SetGlobalFloat(wn, 1f);
                if (!wieczor && niebo && niebo.HasProperty("_Miekko")) { var n = new Material(niebo); n.SetFloat("_Miekko", 1f); RenderSettings.skybox = n; }
                if (przebieg == 1)
                {
                    if (slonce) slonce.intensity = jas * .035f; RenderSettings.ambientIntensity = amb * .36f; RenderSettings.reflectionIntensity = odb * .32f; RenderSettings.fogColor = new Color(.025f, .035f, .07f);
                    if (niebo) { var n = new Material(niebo); if (n.HasProperty("_Exposure")) n.SetFloat("_Exposure", n.GetFloat("_Exposure") * .035f); if (n.HasProperty("_Miekko")) n.SetFloat("_Miekko", 1f); RenderSettings.skybox = n; }
                    // Jak w grze: sonda nieba zostaje z dnia, a przygasa sama siła światła otoczenia.
                }
                foreach (var k in zapal ? Kamery.Where(x => zLampami.Contains(x.n)).OrderBy(x => Array.IndexOf(zLampami, x.n)).ToArray() : Kamery)
                {
                    if (DateTime.UtcNow > termin.AddMinutes(-20) || (DateTime.UtcNow - od).TotalMinutes > 45) return; var start = DateTime.UtcNow;
                    cam.fieldOfView = k.kat * .72f; cam.transform.position = k.z * s.k; cam.transform.rotation = Quaternion.LookRotation(k.cel - k.z);
                    if (zapal) Lampy(cam.transform.position, true); cam.Render(); var a = RenderTexture.active; RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1280, 640), 0, 0); px.Apply(false); RenderTexture.active = a;
                    string plik = "zdjecia/" + (zapal ? "lampy_" : wieczor ? "noc_" : "dzien_") + k.n + ".jpg"; File.WriteAllBytes(Path.Combine(Wyjscie, plik), px.EncodeToJPG(90)); nr++;
                    Debug.Log("OBOZ_BLENDER " + plik + " " + (DateTime.UtcNow - start).TotalSeconds.ToString("F1", CultureInfo.InvariantCulture) + " s");
                    s.zdjecia.Add(new Zdjecie { plik = plik, obiekt = k.n, kamera = V(k.z * s.k), cel = V(k.cel * s.k) });
                }
            }
        }
        finally
        {
            Debug.Log("OBOZ_BLENDER spacer=" + nr + " czas=" + (DateTime.UtcNow - od).TotalMinutes.ToString("F1", CultureInfo.InvariantCulture) + " min");
            if (slonce) slonce.intensity = jas; RenderSettings.ambientIntensity = amb; RenderSettings.reflectionIntensity = odb; RenderSettings.fogColor = mgla; RenderSettings.skybox = niebo;
            foreach (var x in ludzie) if (x) x.enabled = true; foreach (var l in lampy) if (l) l.source.enabled = false;
            cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(px);
        }
    }
    static void Zdjecia()
    {
        var info = Object.FindFirstObjectByType<BraxObozSceneInfo>(); var root = info ? info.gameObject : null; if (!root) { Uwaga("zdjęcia: brak korzenia obozu"); return; }
        var go = new GameObject("Kamera eksportu") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>();
        var rt = new RenderTexture(1300, 600, 24, RenderTextureFormat.ARGB32); var px = new Texture2D(1300, 600, TextureFormat.RGB24, false);
        try
        {
            cam.fieldOfView = 50f; cam.nearClipPlane = .1f; cam.farClipPlane = 1600f; cam.clearFlags = CameraClearFlags.Skybox; cam.enabled = false; cam.targetTexture = rt;
            float k = s.k; int nr = 0; var od = DateTime.UtcNow;
            void Kadr(string nazwa, Vector3 z, Vector3 cel)
            {
                if (DateTime.UtcNow > termin.AddMinutes(-25) || (DateTime.UtcNow - od).TotalMinutes > 40) return;
                cam.transform.position = z; cam.transform.rotation = Quaternion.LookRotation(cel - z);
                cam.Render(); var a = RenderTexture.active; RenderTexture.active = rt; px.ReadPixels(new Rect(0, 0, 1300, 600), 0, 0); px.Apply(false); RenderTexture.active = a;
                string plik = "zdjecia/z" + (++nr).ToString("D3") + ".jpg"; File.WriteAllBytes(Path.Combine(Wyjscie, plik), px.EncodeToJPG(88));
                s.zdjecia.Add(new Zdjecie { plik = plik, obiekt = nazwa, kamera = V(z), cel = V(cel) });
            }
            foreach (var w in new[] { (new Vector3(95, 75, -135), "całość od południowego wschodu"), (new Vector3(-95, 75, 95), "całość od północnego zachodu"), (new Vector3(0, 28, -175), "brama z góry") })
                Kadr(w.Item2, w.Item1 * k, new Vector3(0, 0, -25) * k);
            foreach (Transform t in root.transform)
            {
                var rs = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float d = Mathf.Max(b.size.x, b.size.z) / k; if (d < 4f || d > 75f) continue;
                float odl = Mathf.Max(7f, d * 1.05f) * k; var cel = new Vector3(b.center.x, Mathf.Min(b.center.y, 2.2f * k), b.center.z);
                // Od strony środka obozu, z wysokości oczu gracza i trochę z góry.
                var kier = Vector3.ProjectOnPlane(new Vector3(0, 0, -20f * k) - cel, Vector3.up); if (kier.magnitude < 3f * k) kier = Vector3.back; kier.Normalize();
                Kadr(t.name, cel + kier * odl + Vector3.up * Mathf.Clamp(d * .22f, 1f, 9f) * k, cel);
            }
            Debug.Log("OBOZ_BLENDER zdjęcia=" + nr + " czas=" + (DateTime.UtcNow - od).TotalMinutes.ToString("F1", CultureInfo.InvariantCulture) + " min");
        }
        finally { cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(px); }
    }
}

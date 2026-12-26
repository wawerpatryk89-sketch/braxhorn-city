#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// NOWE POSTACIE OD KOLEGÓW (26.12.2026, punkty 180–181): model bez animacji dostaje ruchy właściciela (BraxCialo, biblioteka ZycieMM) i wchodzi do miasta w miejsce dotychczasowej osoby.
// Pilot: „postac patryk”, „postac michal”, „pozy patryk” (arkusz póz do pliku pilot\pozy_<kto>.png, żeby zobaczyć, czy nic nie jest powykręcane).
public static class BraxNowaPostac
{
    const float K = 1.2944444f;
    sealed class Opis { public string id, imie, kat, fbx; public float wzrost; public string[][] stroje; public string wzor, opis, chod, glos, rola, dom; public string[] dni; }
    static readonly Opis[] Lista =
    {
        new Opis { id = "patryk", imie = "Patryk", kat = "Assets/Source/PostacieNowe/Patryk/", fbx = "Patryk.fbx", wzrost = 1.80f, stroje = new[] { new string[0] }, opis = "Główny menedżer salonu Braxhorn Auto Premium. Mieszka z Moniką." },
        // praca Michała nieustalona (właściciel ma powiedzieć), na razie zwykły dzień w mieście
        new Opis { id = "michal", imie = "Michał", kat = "Assets/Postacie/Michal/", fbx = "Michal.fbx", wzrost = 1.82f, wzor = "kamil", chod = "Chod1", glos = "m1", rola = "", dom = "P2", opis = "Znajomy ekipy.",
            stroje = new[] { new[] { "Michal_Koszulka", "Michal_Spodenki", "Michal_Cialo_Sport", "Michal_Buty_Sport" }, new[] { "Michal_Ubranie", "Michal_Dzinsy", "Michal_Cialo", "Michal_Buty" } },
            dni = new[] { "6 P2 dom;9 KAWIARNIA kawa;10.5 SILOWNIA trening;13 BURGER je;14.5 PROMENADA_S spacer;17 RYNEK rozmawia;19 P2 dom;21 PULS_BAR piwo;24 P2 spi", "6 P2 dom;9.5 PARK spacer;11 SILOWNIA trening;13.5 KEBAB je;15 PORT stoi;17 BAR piwo;19.5 P2 dom;24 P2 spi", "6 P2 dom;10 SILOWNIA trening;12.5 PIZZA je;14 PROMENADA_W spacer;16 GALERIA zakupy;19 P2 dom;21 KASYNO automaty;24 P2 spi" } },
    };
    static Opis O(string id) => Lista.FirstOrDefault(o => o.id == id) ?? throw new ArgumentException("nie znam postaci " + id);

    // ---------------- mapy i materiały ----------------
    static string Plik(string kat, params string[] n) { foreach (var x in n) if (File.Exists(kat + "Tekstury/" + x)) return kat + "Tekstury/" + x; return null; }
    static Texture2D Wczytaj(string p, bool liniowa) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, liniowa); if (!t.LoadImage(File.ReadAllBytes(p))) throw new InvalidDataException("obraz " + p); return t; }
    static byte Probka(Color32[] p, int w, int h, int x, int y, int W, int H, int k) { var c = p[Mathf.Min(h - 1, y * h / H) * w + Mathf.Min(w - 1, x * w / W)]; return k == 0 ? c.r : k == 1 ? c.g : c.b; }
    // maska URP: R metal, G cień (AO), A gładkość = 1 − szorstkość
    static string Maska(string kat, string m, string szorst, string metal, string ao, string orm)
    {
        string cel = kat + "Maski/" + m + "_maska.png"; if (File.Exists(cel)) return cel; var g = Wczytaj(orm ?? szorst, true); int W = g.width, H = g.height; var pg = g.GetPixels32(); Texture2D tm = orm == null && metal != null ? Wczytaj(metal, true) : null, ta = orm == null && ao != null ? Wczytaj(ao, true) : null; var pm = tm ? tm.GetPixels32() : null; var pa = ta ? ta.GetPixels32() : null; var o = new Color32[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int i = y * W + x; o[i] = orm != null ? new Color32(pg[i].b, pg[i].r, 0, (byte)(255 - pg[i].g)) : new Color32(pm == null ? (byte)0 : Probka(pm, tm.width, tm.height, x, y, W, H, 0), pa == null ? (byte)255 : Probka(pa, ta.width, ta.height, x, y, W, H, 0), 0, (byte)(255 - pg[i].r)); }
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false, true); t.SetPixels32(o); Directory.CreateDirectory(kat + "Maski"); File.WriteAllBytes(cel, t.EncodeToPNG()); foreach (var q in new[] { g, tm, ta, t }) if (q) Object.DestroyImmediate(q); return cel;
    }
    static string ZAlfa(string kat, string m, string kolor, string alfa)
    {
        string cel = kat + "Maski/" + m + "_kolor.png"; if (File.Exists(cel)) return cel; var a = Wczytaj(kolor, false); var b = Wczytaj(alfa, true); var pa = a.GetPixels32(); var pb = b.GetPixels32(); for (int y = 0; y < a.height; y++) for (int x = 0; x < a.width; x++) pa[y * a.width + x].a = Probka(pb, b.width, b.height, x, y, a.width, a.height, 0);
        a.SetPixels32(pa); Directory.CreateDirectory(kat + "Maski"); File.WriteAllBytes(cel, a.EncodeToPNG()); Object.DestroyImmediate(a); Object.DestroyImmediate(b); return cel;
    }
    static Texture2D Tekstura(string p, char rodzaj)      // k kolor, n relief, m maska, w włosy
    {
        if (p == null) return null; var t = AssetImporter.GetAtPath(p) as TextureImporter; if (!t) { AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport); t = (TextureImporter)AssetImporter.GetAtPath(p); }
        var fo = rodzaj == 'n' ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7; var u = t.GetPlatformTextureSettings("Standalone"); if (!u.overridden || u.format != fo || t.sRGBTexture != (rodzaj == 'k' || rodzaj == 'w'))
        {
            t.textureType = rodzaj == 'n' ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = rodzaj == 'k' || rodzaj == 'w'; t.mipmapEnabled = true; t.streamingMipmaps = true; t.anisoLevel = 6; t.maxTextureSize = 4096; t.wrapMode = TextureWrapMode.Repeat; t.alphaSource = rodzaj == 'm' || rodzaj == 'w' ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; t.alphaIsTransparency = rodzaj == 'w'; t.mipMapsPreserveCoverage = rodzaj == 'w'; t.alphaTestReferenceValue = .35f;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 4096, format = fo, compressionQuality = 50 }); t.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    static Material Mat(Opis o, Material wz)
    {
        string n = wz.name, zr = n == "Michal_Oczy" ? "Michal_Glowa" : n, kat = o.kat, plik = kat + "Materialy/" + n + ".mat"; if (!AssetDatabase.IsValidFolder(kat + "Materialy")) AssetDatabase.CreateFolder(kat.TrimEnd('/'), "Materialy"); var m = AssetDatabase.LoadAssetAtPath<Material>(plik); bool nowy = !m; if (nowy) m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n };
        string kol = Plik(kat, zr + "_BaseColor.png", zr + "_c.png"), nor = Plik(kat, zr + "_Normal.png", zr + "_n.png"), orm = Plik(kat, zr + "_orm.png"), sz = Plik(kat, zr + "_Roughness.png"), alfa = Plik(kat, zr + "_Alpha.png"); bool wlosy = n.Contains("Wlosy"), oko = n == "Oko" || n == "Michal_Oczy", skora = n.StartsWith("Skora") || n == "Rece" || n == "Michal_Glowa" || n == "Michal_Cialo", szklo = n == "Rogowka";
        if (wlosy && alfa != null) kol = ZAlfa(kat, zr, kol, alfa); string mas = orm != null || sz != null ? Maska(kat, zr, sz, Plik(kat, zr + "_Metallic.png"), Plik(kat, zr + "_AO.png"), orm) : null;
        void Klucz(string k, bool w) { if (w) m.EnableKeyword(k); else m.DisableKeyword(k); }
        var tk = Tekstura(kol, wlosy ? 'w' : 'k'); m.SetTexture("_BaseMap", tk); m.SetTexture("_MainTex", tk); m.SetColor("_BaseColor", tk ? Color.white : szklo ? new Color(1f, 1f, 1f, .03f) : wz.HasProperty("_BaseColor") ? wz.GetColor("_BaseColor") : wz.color);
        var tn = Tekstura(nor, 'n'); m.SetTexture("_BumpMap", tn); m.SetFloat("_BumpScale", 1f); Klucz("_NORMALMAP", tn); var tm = Tekstura(mas, 'm'); m.SetTexture("_MetallicGlossMap", tm); Klucz("_METALLICSPECGLOSSMAP", tm); m.SetTexture("_OcclusionMap", tm); m.SetFloat("_OcclusionStrength", .85f); Klucz("_OCCLUSIONMAP", tm); m.SetFloat("_Metallic", 0f);
        // skóra i ubrania matowo (właściciel: „żadnych białych odblasków”), mokry połysk tylko w oku
        m.SetFloat("_Smoothness", szklo ? .96f : oko ? .9f : skora ? .5f : wlosy ? .45f : tm ? .6f : .2f); m.SetFloat("_WorkflowMode", 1f); if (szklo) { m.SetFloat("_EnvironmentReflections", 0f); Klucz("_ENVIRONMENTREFLECTIONS_OFF", true); /* odbicie nieba w rogówce bieliło źrenicę; zostaje sam błysk światła */ }
        if (wlosy) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", .35f); m.SetFloat("_Cull", 0f); Klucz("_ALPHATEST_ON", true); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; m.doubleSidedGI = true; }
        if (szklo) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f); m.SetFloat("_BlendModePreserveSpecular", 1f); Klucz("_SURFACE_TYPE_TRANSPARENT", true); Klucz("_ALPHAPREMULTIPLY_ON", true); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false); }
        if (nowy) AssetDatabase.CreateAsset(m, plik); else EditorUtility.SetDirty(m); return m;
    }

    // Oczy Patryka mają w pliku ściany i normalne skierowane do środka gałki (sprawdzone 26.12.2026), więc Unity ich nie rysuje. Robię poprawioną kopię siatki, plik kolegi zostaje bez zmian.
    static Mesh Oczy(Opis o, SkinnedMeshRenderer s)
    {
        var m = s.sharedMesh; string plik = o.kat + "Siatki/" + m.name + ".asset"; var jest = AssetDatabase.LoadAssetAtPath<Mesh>(plik); if (jest) return jest; using var zr = MeshUtility.AcquireReadOnlyMeshData(m); var d = zr[0]; int n = d.vertexCount; using var v = new Unity.Collections.NativeArray<Vector3>(n, Unity.Collections.Allocator.TempJob); d.GetVertices(v); var ix = new List<int[]>(); for (int k = 0; k < d.subMeshCount; k++) { using var a = new Unity.Collections.NativeArray<int>(d.GetSubMesh(k).indexCount, Unity.Collections.Allocator.TempJob); d.GetIndices(a, k, true); ix.Add(a.ToArray()); }
        float sx = m.bounds.center.x; var s1 = new Bounds(); var s2 = new Bounds(); bool j1 = false, j2 = false; foreach (var p in v) if (p.x < sx) { if (!j1) { s1 = new Bounds(p, Vector3.zero); j1 = true; } else s1.Encapsulate(p); } else { if (!j2) { s2 = new Bounds(p, Vector3.zero); j2 = true; } else s2.Encapsulate(p); }
        int wew = 0, raz = 0; foreach (var t in ix) for (int i = 0; i + 2 < t.Length; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], sr = (a + b + c) / 3f; raz++; if (Vector3.Dot(sr - (sr.x < sx ? s1.center : s2.center), Vector3.Cross(b - a, c - a)) < 0f) wew++; } if (wew * 2 < raz) return m;
        var at = m.GetVertexAttributes(); var cel = Mesh.AllocateWritableMeshData(1); var q = cel[0]; q.SetVertexBufferParams(n, at); for (int k = 0; k < d.vertexBufferCount; k++) q.GetVertexData<byte>(k).CopyFrom(d.GetVertexData<byte>(k));
        foreach (var x in at) if (x.attribute == VertexAttribute.Normal || x.attribute == VertexAttribute.Tangent) { if (x.format != VertexAttributeFormat.Float32) throw new InvalidDataException("normalne w formacie " + x.format); var by = q.GetVertexData<byte>(x.stream); int st = m.GetVertexBufferStride(x.stream), od = m.GetVertexAttributeOffset(x.attribute); for (int i = 0; i < n; i++) if (x.attribute == VertexAttribute.Normal) by.ReinterpretStore(i * st + od, -by.ReinterpretLoad<Vector3>(i * st + od)); else { var t = by.ReinterpretLoad<Vector4>(i * st + od); t.w = -t.w; by.ReinterpretStore(i * st + od, t); } }
        q.SetIndexBufferParams(ix.Sum(t => t.Length), IndexFormat.UInt32); var bi = q.GetIndexData<uint>(); int c0 = 0; q.subMeshCount = ix.Count; for (int k = 0; k < ix.Count; k++) { int od = c0; for (int i = 0; i + 2 < ix[k].Length; i += 3) { bi[c0++] = (uint)ix[k][i]; bi[c0++] = (uint)ix[k][i + 2]; bi[c0++] = (uint)ix[k][i + 1]; } q.SetSubMesh(k, new SubMeshDescriptor(od, c0 - od) { firstVertex = 0, vertexCount = n }, MeshUpdateFlags.DontValidateIndices); }
        var w = new Mesh { name = m.name }; Mesh.ApplyAndDisposeWritableMeshData(cel, w); w.bindposes = m.bindposes; w.RecalculateBounds(); if (!AssetDatabase.IsValidFolder(o.kat + "Siatki")) AssetDatabase.CreateFolder(o.kat.TrimEnd('/'), "Siatki"); AssetDatabase.CreateAsset(w, plik); return w;
    }

    // ---------------- ciało ----------------
    static GameObject Model(Opis o)
    {
        string p = o.kat + o.fbx; var i = AssetImporter.GetAtPath(p) as ModelImporter; if (!i) throw new FileNotFoundException("nie ma " + p);
        if (i.animationType != ModelImporterAnimationType.Generic || i.importAnimation || i.avatarSetup != ModelImporterAvatarSetup.NoAvatar || i.importTangents != ModelImporterTangents.CalculateMikk) { i.importAnimation = false; i.animationType = ModelImporterAnimationType.Generic; i.avatarSetup = ModelImporterAvatarSetup.NoAvatar; i.optimizeGameObjects = false; i.importBlendShapes = true; i.importBlendShapeNormals = ModelImporterNormals.None; i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; i.materialLocation = ModelImporterMaterialLocation.InPrefab; i.isReadable = false; i.importCameras = i.importLights = i.importVisibility = false; i.meshCompression = ModelImporterMeshCompression.Off; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.skinWeights = ModelImporterSkinWeights.Standard; i.addCollider = false; i.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<GameObject>(p);
    }
    internal static (Bounds b, float dol) Zmierz(SkinnedMeshRenderer[] smr) { Bounds b = default; bool jest = false; foreach (var s in smr) { var bk = new Mesh(); s.BakeMesh(bk, true); var m = s.transform.localToWorldMatrix; foreach (var v in bk.vertices) { var w = m.MultiplyPoint3x4(v); if (!jest) { b = new Bounds(w, Vector3.zero); jest = true; } else b.Encapsulate(w); } Object.DestroyImmediate(bk); } if (!jest || b.size.y < 1e-4f) throw new InvalidDataException("pusta siatka"); return (b, b.min.y); }
    static BraxCialo Cialo(Opis o, Transform rodzic, string[] bez, int nr)
    {
        var obr = new GameObject(o.id + (nr == 0 ? "" : "_stroj" + nr)).transform; obr.SetParent(rodzic, false); obr.gameObject.layer = rodzic.gameObject.layer; var g = Object.Instantiate(Model(o), obr, false); g.name = "model"; foreach (var a in g.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a); foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (bez.Contains(s.name)) Object.DestroyImmediate(s.gameObject);
        BraxWindowsZycie.PozaSkinowania(g); var zn = BraxWindowsZycie.Znajdz(g, false); var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>(true); if (smr.Length == 0) throw new InvalidDataException("bez siatki");
        var L = zn("LeftUpLeg"); var P = zn("RightUpLeg"); if (!L || !P) throw new InvalidDataException("bez nóg"); var praw = Vector3.ProjectOnPlane(P.position - L.position, Vector3.up).normalized; g.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(praw, obr.right, Vector3.up), Vector3.up) * g.transform.rotation;
        g.transform.localScale *= o.wzrost * K / Zmierz(smr).b.size.y; var hp = zn("Hips").position; g.transform.position += new Vector3(rodzic.position.x - hp.x, 0f, rodzic.position.z - hp.z); g.transform.position += Vector3.up * (rodzic.position.y - Zmierz(smr).dol);
        var c = obr.gameObject.AddComponent<BraxCialo>(); c.model = o.id; c.wzrost = o.wzrost * K; string blad = c.Ustaw(zn, 0f); if (blad != null) throw new InvalidDataException(o.id + ": " + blad);
        var mapa = new Dictionary<string, Material>(); foreach (var s in smr)
        {
            if (s.name.StartsWith("Oczy") || s.name.StartsWith("Rogowki") || s.name.EndsWith("_Oczy")) s.sharedMesh = Oczy(o, s);
            var ma = s.sharedMaterials; for (int i = 0; i < ma.Length; i++) { if (!ma[i]) throw new InvalidDataException(s.name + " bez materiału"); if (!mapa.TryGetValue(ma[i].name, out var mm)) mapa[ma[i].name] = mm = Mat(o, ma[i]); ma[i] = mm; } s.sharedMaterials = ma;
            bool szklo = ma.Any(x => x.name == "Rogowka"); s.shadowCastingMode = szklo ? ShadowCastingMode.Off : ShadowCastingMode.On; s.receiveShadows = true; s.updateWhenOffscreen = false; s.quality = SkinQuality.Bone4; s.skinnedMotionVectors = true; var lb = s.localBounds; lb.Expand(lb.size.magnitude * .55f); s.localBounds = lb; s.gameObject.layer = obr.gameObject.layer;
        }
        var wy = obr.gameObject.AddComponent<BraxObrazWyjatek>(); wy.powod = "nowa postać z własnymi mapami skóry i ubrań, wygląd zaakceptowany przez właściciela 26.12.2026";
        // poziomy szczegółów z nazw _LOD0, _LOD1, _LOD2; bez nazw: jeden poziom
        var poz = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() }; foreach (var s in smr) { int i = s.name.IndexOf("_LOD"); poz[i < 0 ? 0 : Mathf.Clamp(s.name[i + 4] - '0', 0, 2)].Add(s); } foreach (var x in g.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(x); /* Unity sam zakłada LODGroup, gdy siatki mają w nazwie _LOD0 */ var lg = g.AddComponent<LODGroup>(); lg.SetLODs(poz[1].Count > 0 ? new[] { new LOD(.32f, poz[0].ToArray()), new LOD(.10f, poz[1].ToArray()), new LOD(.006f, poz[2].ToArray()) } : new[] { new LOD(.006f, poz[0].ToArray()) }); lg.RecalculateBounds();
        var gl = smr.FirstOrDefault(s => (s.name == "Glowa_LOD0" || s.name == "Michal_Glowa") && s.sharedMesh.GetBlendShapeIndex("jawOpen") >= 0); if (gl)
        {
            var mi = gl.gameObject.AddComponent<BraxMimikaOsiedla>(); mi.twarz = gl; mi.szczeka = gl.sharedMesh.GetBlendShapeIndex("jawOpen"); mi.wargi = gl.sharedMesh.GetBlendShapeIndex("mouthFunnel"); if (mi.wargi < 0) mi.wargi = mi.szczeka; mi.widoczneOczy = false; var tw = obr.gameObject.AddComponent<BraxTwarzMM>(); tw.mowa = mi; tw.glowa = zn("Head"); tw.okoL = zn("LeftEye"); tw.okoP = zn("RightEye"); var ig = Quaternion.Inverse(tw.glowa.rotation); if (tw.okoL) tw.bazaL = ig * tw.okoL.rotation; if (tw.okoP) tw.bazaP = ig * tw.okoP.rotation; tw.gora = ig * Vector3.up; tw.prawa = ig * obr.right;
        }
        return c;
    }

    // ---------------- do miasta ----------------
    public static string Wstaw(string kto)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var o = O(kto); var sc = BraxWyspy.Otworz(); var z = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BraxZycie>(true)).FirstOrDefault(); if (!z) return "nie ma mieszkańców w scenie"; string kopia = BraxWyspy.Kopia(sc);
        var os = z.osoby.FirstOrDefault(x => x && x.id == o.id); bool nowa = !os; if (nowa) { var wz = z.osoby.First(x => x && x.id == o.wzor); var g = Object.Instantiate(wz.gameObject, wz.transform.parent); g.name = "Mieszkaniec | " + o.imie; os = g.GetComponent<BraxOsoba>(); os.id = o.id; os.autoModel = ""; os.portret = null; os.warunek = ""; os.dom = o.dom; os.rola = o.rola; os.chod = o.chod; os.glos = o.glos; os.dni = o.dni; }
        os.imie = o.imie; os.opis = o.opis; os.wzrost = o.wzrost; foreach (var s in os.ciala) if (s) Object.DestroyImmediate(s.gameObject); var ci = new List<BraxCialo>(); for (int i = 0; i < o.stroje.Length; i++) ci.Add(Cialo(o, os.transform, o.stroje[i], i)); foreach (var c in ci) c.gameObject.SetActive(false);
        os.ciala = ci.ToArray(); os.stMiasto = 0; if (ci.Count > 1) os.stTrening = 1; else if (nowa) os.stTrening = -1; if (nowa || os.stTrening >= ci.Count) os.stTrening = ci.Count > 1 ? 1 : -1; if (nowa || os.stPlaza >= ci.Count) os.stPlaza = -1; var a = os.GetComponent<NavMeshAgent>(); if (a) a.height = o.wzrost * K; var k = os.GetComponent<CapsuleCollider>(); if (k) { k.height = o.wzrost * K; k.center = Vector3.up * o.wzrost * K * .5f; }
        if (nowa) z.osoby = z.osoby.Append(os).ToArray(); EditorUtility.SetDirty(os); EditorUtility.SetDirty(z); EditorSceneManager.MarkSceneDirty(sc); AssetDatabase.SaveAssets(); if (!EditorSceneManager.SaveScene(sc)) return "scena się nie zapisała"; return o.imie + (nowa ? " (nowa osoba)" : " (zamiana)") + ": strojów " + ci.Count + ", części " + ci.Sum(c => c.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length) + ", osób razem " + z.osoby.Length + ", kopia sceny " + Path.GetFileName(kopia);
    }

    // ---------------- pracownik stacji: ruchy właściciela na czas czekania ----------------
    public static string Pracownik()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; string p = AssetDatabase.FindAssets("Mistrzowie_Stacja_Paliw t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(q => Path.GetFileNameWithoutExtension(q) == "Mistrzowie_Stacja_Paliw"); var sc = EditorSceneManager.OpenScene(p, OpenSceneMode.Single); var st = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Braxhorn.Paliwa.BraxhornStation>(true)).FirstOrDefault(); if (!st || !st.pompa || !st.obsluga) return "nie ma pracownika"; BraxWyspy.Kopia(sc);
        foreach (var x in st.pompa.GetComponentsInChildren<BraxPracownikMM>(true)) Object.DestroyImmediate(x.gameObject); var zn = BraxWindowsZycie.Znajdz(st.pompa, false); Transform B(string n) => zn(n) ?? throw new InvalidDataException("bez kości " + n);
        (Vector3 b, float dol, Quaternion r) Poloz() { var pr = Vector3.ProjectOnPlane(B("RightUpLeg").position - B("LeftUpLeg").position, Vector3.up).normalized; float y = Mathf.Min(B("LeftToeBase").position.y, B("RightToeBase").position.y); return (B("Hips").position, y, Quaternion.LookRotation(Vector3.Cross(pr, Vector3.up), Vector3.up)); }
        var smr = st.pompa.GetComponentsInChildren<SkinnedMeshRenderer>(true); st.obsluga.SampleAnimation(st.pompa, 0f); var teraz = Poloz(); float ziemia = Zmierz(smr).dol; var lp = st.pompa.GetComponentsInChildren<Transform>(true).ToDictionary(x => x, x => x.localPosition); BraxWindowsZycie.PozaSkinowania(st.pompa); foreach (var x in lp) x.Key.localPosition = x.Value; /* w GLB siatka ma inną skalę niż szkielet: z pozy T biorę same obroty, długości kości zostają */ var t = Poloz(); var bz = Zmierz(smr);
        var g = new GameObject("Pracownik | ruchy na czekanie"); g.transform.SetParent(st.pompa.transform, false); g.layer = st.pompa.layer; var ls = st.pompa.transform.lossyScale; g.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z); g.transform.SetPositionAndRotation(new Vector3(t.b.x, bz.dol, t.b.z), t.r); var c = g.AddComponent<BraxCialo>(); c.model = "kurier_c893938f"; c.wzrost = bz.b.size.y; string blad = c.Ustaw(zn, 0f); if (blad != null) { Object.DestroyImmediate(g); return blad; }
        // ciało zostaje tam, gdzie stoi w klipie: przenoszę tylko układ, w którym liczą się ruchy
        g.transform.SetPositionAndRotation(new Vector3(teraz.b.x, ziemia, teraz.b.z), teraz.r); c.posrednie[0] = Quaternion.Inverse(g.transform.rotation) * c.kosc[0].parent.rotation; st.obsluga.SampleAnimation(st.pompa, 0f); var m = g.AddComponent<BraxPracownikMM>(); m.stacja = st; m.cialo = c;
        EditorSceneManager.MarkSceneDirty(sc); return EditorSceneManager.SaveScene(sc) ? "pracownik ma ruchy, wzrost " + bz.b.size.y.ToString("F2") + ", stoi w " + g.transform.position.ToString("F1") : "scena się nie zapisała";
    }

    // ---------------- kontrola póz ----------------
    public static string Pozy(string kto)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var o = O(kto); var ps = EditorSceneManager.NewPreviewScene(); var dz = new List<string>(); try
        {
            var kor = new GameObject("kontrola"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kor, ps); var c = Cialo(o, kor.transform, o.stroje[0], 0); foreach (var l in c.GetComponentsInChildren<LODGroup>()) l.ForceLOD(0); foreach (var q in c.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { q.forceMatrixRecalculationPerRender = true; q.updateWhenOffscreen = true; } File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, "ruchy_nazwy.txt"), string.Join("\n", BraxRuchy.Nazwy.OrderBy(x => x)));
            void Lampa(Vector3 e, float i, Color k) { var g = new GameObject("światło"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, ps); var s = g.AddComponent<Light>(); s.type = LightType.Directional; s.intensity = i; s.color = k; s.shadows = LightShadows.Soft; g.transform.rotation = Quaternion.Euler(e); } Lampa(new Vector3(42f, 205f, 0f), 1.5f, new Color(1f, .96f, .9f)); Lampa(new Vector3(20f, 40f, 0f), .6f, new Color(.8f, .88f, 1f)); Lampa(new Vector3(10f, 160f, 0f), .35f, Color.white);
            var kg = new GameObject("kamera"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kg, ps); var ka = kg.AddComponent<Camera>(); ka.scene = ps; ka.clearFlags = CameraClearFlags.SolidColor; ka.backgroundColor = new Color(.42f, .45f, .5f); ka.nearClipPlane = .05f; ka.farClipPlane = 60f; ka.fieldOfView = 26f; ka.enabled = false; const int W = 480, H = 640; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; ka.targetTexture = rt;
            string[] ruchy = { "T", "StoiLuz", "Chod1", "BiegT", "Garda", "Cross", "Sierp", "KopBok", "WitaKlienta", "Mowi1", "Telefon", "Pije", "Siedzi", "Przysiad", "Tanczy1", "Prowadzi", "LezyPlecy", "Plywa" }; var kad = new List<Texture2D>(); void Zdj(Vector3 cel, float odl, float kat) { kg.transform.position = cel + Quaternion.Euler(4f, kat, 0f) * Vector3.back * odl; kg.transform.LookAt(cel); ka.Render(); var pr = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = pr; kad.Add(t); }
            float w = o.wzrost * K; foreach (var r in ruchy)
            {
                if (r != "T") { if (BraxRuchy.R(o.id, r) == null) { dz.Add("brak " + r); continue; } c.Graj(r, 0f, 1f, true); c.Krok(.001f); float d = Mathf.Max(.2f, c.Dlugosc); c.Krok(d * .37f); for (int i = 0; i < 12; i++) c.Krok(1f / 60f); }
                var sr = r == "T" ? Vector3.up * w * .5f : new Vector3(c.Biodra.x, Mathf.Max(w * .28f, c.Biodra.y - w * .04f), c.Biodra.z); Zdj(sr, w * 2.55f, 180f); Zdj(sr, w * 2.55f, 118f); dz.Add((r != "T" && BraxRuchy.Wlasny(o.id, r) ? "własny " : "") + r);
                // twarde sprawdzenie: długości kości nie mogą się zmienić, kolana i łokcie nie mogą zgiąć się w złą stronę
            }
            c.Graj("StoiLuz", 0f, 1f, true); c.Krok(.4f); var gl = c.GlowaPoz + Vector3.up * .06f; Zdj(gl, .95f, 180f); ka.fieldOfView = 9f; Zdj(gl + Vector3.up * .045f, .95f, 180f); Zdj(gl + Vector3.up * .045f, .95f, 140f); ka.fieldOfView = 26f; Zdj(gl, .95f, 130f); Zdj(gl, .95f, 90f); Zdj(gl, .95f, 0f);
            int kol = 8, wi = (kad.Count + kol - 1) / kol; var ar = new Texture2D(W * kol, H * wi, TextureFormat.RGB24, false); for (int i = 0; i < kad.Count; i++) ar.SetPixels32(i % kol * W, (wi - 1 - i / kol) * H, W, H, kad[i].GetPixels32()); ar.Apply(); File.WriteAllBytes(Path.Combine(BraxWindowsPraca.Katalog, "pozy_" + kto + ".jpg"), ar.EncodeToJPG(88)); foreach (var t in kad) Object.DestroyImmediate(t); Object.DestroyImmediate(ar); ka.targetTexture = null; Object.DestroyImmediate(rt);
        }
        finally { EditorSceneManager.ClosePreviewScene(ps); }
        AssetDatabase.SaveAssets(); return string.Join(", ", dz);
    }
}
#endif

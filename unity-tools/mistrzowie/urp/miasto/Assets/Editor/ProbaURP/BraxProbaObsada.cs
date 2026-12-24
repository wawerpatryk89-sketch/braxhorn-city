// PRÓBA URP: kopia składania pracowników galerii z wersji Windows (kilka osób), obrazy w ASTC.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// PRACOWNICY GALERII Z BLENDERA: plik .brl (kości, siatki w trzech poziomach, mimika) + .json (materiały) -> postać z BraxCialo i BraxTwarz.
// Osie w pliku są już Unity (przód +Z, metry), kości w spoczynku bez obrotu. Model „g_adam@praca” = pracownik adam w stroju do pracy.
public static class BraxProbaObsada
{
    public const string Zrodlo = "Assets/Proba/ObsadaZrodlo/", Kat = "Assets/Proba/Zlozone/ObsadaG";
    static float K => BraxClaudeOsiedle.K;
    [Serializable] sealed class Mat { public string nazwa, typ, tex, norm, polysk; public float[] barwa; public float rough, spec, splot, metal; }
    [Serializable] sealed class Opis { public string id; public float wzrost, Roka; public float[] oko; public string[] stroje; public Mat[] materialy; }
    sealed class Siatka { public string nazwa, zasob = ""; public int lod, stroj; public Mesh mesh; public string[] mat; public Bounds b; }
    sealed class Dane { public string[] kosc; public int[] rodzic; public Vector3[] poz; public Matrix4x4[] bp; public List<Siatka> siatki = new List<Siatka>(); public Opis opis; public Dictionary<string, Material> mat = new Dictionary<string, Material>(); }
    static readonly Dictionary<string, Dane> gotowe = new Dictionary<string, Dane>(); static readonly Dictionary<string, Material> wspolne = new Dictionary<string, Material>();
    public static bool Jest => File.Exists(Zrodlo + "obsada.json"); public static void Wyczysc() { gotowe.Clear(); wspolne.Clear(); }

    public static void Importy()
    {
        int n = 0; AssetDatabase.StartAssetEditing(); try
        {
            foreach (var f in Directory.GetFiles(Zrodlo + "tex"))
            {
                string p = f.Replace('\\', '/'); if (!(AssetImporter.GetAtPath(p) is TextureImporter t)) continue; string g = Path.GetFileNameWithoutExtension(p); bool nor = g.EndsWith("_norm") || g.EndsWith("_normal"), pol = g.EndsWith("_polysk"), wlos = g.StartsWith("atlas"), nak = p.EndsWith(".png") && !wlos;
                t.textureShape = TextureImporterShape.Texture2D; t.textureType = nor ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = !nor && !pol; t.isReadable = false; t.mipmapEnabled = true; t.streamingMipmaps = !wlos; t.anisoLevel = wlos ? 8 : 4; t.filterMode = FilterMode.Trilinear; t.wrapMode = g.StartsWith("ub_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.None;
                t.alphaIsTransparency = wlos || nak; t.mipMapsPreserveCoverage = wlos; t.alphaTestReferenceValue = .36f; t.maxTextureSize = 2048;
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = nor || wlos ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6, compressionQuality = 50 }); EditorUtility.SetDirty(t); AssetDatabase.WriteImportSettingsIfDirty(p); n++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); Debug.Log("BRAX_OBSADA tekstury ustawione: " + n);
    }
    static Texture2D Tex(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Zrodlo + "tex/" + n); return t ? t : throw new FileNotFoundException("Obsada: brak tekstury " + n); }
    static Shader Sh(string n) { var s = Shader.Find("Braxhorn/ObsadaG/" + n); return s && !ShaderUtil.ShaderHasError(s) ? s : throw new InvalidOperationException("Obsada: cieniowanie " + n); }

    static Material Material_(string id, Mat o)
    {
        string kl = o.typ + "|" + o.tex + "|" + o.norm + "|" + string.Join(",", o.barwa.Select(x => x.ToString("F3"))) + "|" + o.rough.ToString("F2") + "|" + o.spec.ToString("F2") + "|" + o.metal.ToString("F2"); if (wspolne.TryGetValue(kl, out var m) && m) return m;
        var bar = new Color(Mathf.Clamp(o.barwa[0], 0f, 2f), Mathf.Clamp(o.barwa[1], 0f, 2f), Mathf.Clamp(o.barwa[2], 0f, 2f)).gamma; bar.a = 1f;      // w pliku barwy liniowe, właściwość koloru jest w gammie
        if (o.typ == "wlosy") { m = new Material(Sh("Wlosy")); m.SetTexture("_MainTex", Tex(o.tex)); m.SetColor("_Color", bar); }
        else if (o.typ == "rogowka") m = new Material(Sh("Rogowka"));
        else
        {
            m = new Material(Sh("Cialo")); m.SetColor("_Color", bar); m.SetFloat("_Szorst", o.rough); m.SetFloat("_Metal", o.metal); m.SetFloat("_Odbicie", Mathf.Clamp01(o.spec)); m.SetFloat("_Skora", o.typ == "glowa" || o.typ == "skora" ? 1f : o.typ == "zeby" ? .5f : 0f); m.SetFloat("_Meszek", o.typ == "tkanina" && o.splot > 0f ? .5f : 0f); if (o.typ == "rzesy") m.SetFloat("_Cull", (float)CullMode.Off);
            if (o.tex != "") m.SetTexture("_MainTex", Tex(o.tex)); if (o.norm != "") { m.SetTexture("_BumpMap", Tex(o.norm)); m.SetFloat("_Wypukle", o.typ == "glowa" ? 1.2f : 1f); }
            if (o.typ == "glowa") { m.SetTexture("_PolyskTex", Tex(o.polysk)); m.SetFloat("_MaPolysk", 1f); var s = new Vector2(1f / .38f, 1f / .71f); var p = new Vector2(-.62f / .38f, -.13f / .71f); m.SetTextureScale("_MainTex", s); m.SetTextureOffset("_MainTex", p); }
            if (o.typ == "oko" && o.tex.StartsWith("bialko")) { m.SetFloat("_CienOd", .57f); m.SetFloat("_CienDo", .74f); } if (o.typ == "oko" && o.tex.StartsWith("teczowka")) { m.SetFloat("_CienOd", .62f); m.SetFloat("_CienDo", 1.05f); }
            if (o.typ == "naklejka") { m.SetFloat("_Cutoff", .35f); m.renderQueue = (int)RenderQueue.AlphaTest; }
            if (o.typ == "tkanina") m.SetFloat("_Cull", (float)CullMode.Off);
        }
        m.name = "Obsada_" + wspolne.Count.ToString("000") + "_" + o.typ; m.enableInstancing = false; string f = Kat + "/" + m.name + ".mat"; AssetDatabase.DeleteAsset(f); AssetDatabase.CreateAsset(m, f); wspolne[kl] = m; return m;
    }

    static Dane Wczytaj(string id)
    {
        if (gotowe.TryGetValue(id, out var d)) return d; d = new Dane(); var b = File.ReadAllBytes(Zrodlo + id + ".brl"); d.opis = JsonUtility.FromJson<Opis>(File.ReadAllText(Zrodlo + id + ".json")); int p = 4; if (Encoding.ASCII.GetString(b, 0, 4) != "BRL2") throw new InvalidDataException("zły plik " + id);
        int I() { int v = BitConverter.ToInt32(b, p); p += 4; return v; } float F() { float v = BitConverter.ToSingle(b, p); p += 4; return v; } string S() { int k = BitConverter.ToUInt16(b, p); var s = Encoding.UTF8.GetString(b, p + 2, k); p += 2 + k; return s; } Vector3 V() => new Vector3(F(), F(), F());
        Vector3 K3(float sk) { var v = new Vector3(BitConverter.ToInt16(b, p) * sk, BitConverter.ToInt16(b, p + 2) * sk, BitConverter.ToInt16(b, p + 4) * sk); p += 6; return v; } Vector3 N3(float sk) { var v = new Vector3((sbyte)b[p] * sk, (sbyte)b[p + 1] * sk, (sbyte)b[p + 2] * sk); p += 3; return v; }
        int nk = I(); d.kosc = new string[nk]; d.rodzic = new int[nk]; d.poz = new Vector3[nk]; for (int i = 0; i < nk; i++) { d.kosc[i] = S(); d.rodzic[i] = I(); d.poz[i] = V(); }
        d.bp = d.poz.Select(q => Matrix4x4.Translate(-q)).ToArray(); Directory.CreateDirectory(Kat + "/Resources/ObsadaG0"); int ns = I();
        for (int s = 0; s < ns; s++)
        {
            string nazwa = S().Replace('.', '_'); int lod = b[p++], nv = I(); Vector3 sr = V(), r = V(); var v = new Vector3[nv]; for (int i = 0; i < nv; i++) v[i] = sr + Vector3.Scale(K3(1f / 32767f), r); var n = new Vector3[nv]; for (int i = 0; i < nv; i++) n[i] = N3(1f / 127f).normalized;
            var ul = new Vector2(F(), F()); var ur = new Vector2(F(), F()); var uv = new Vector2[nv]; for (int i = 0; i < nv; i++) { uv[i] = ul + new Vector2(BitConverter.ToUInt16(b, p) / 65535f * ur.x, BitConverter.ToUInt16(b, p + 2) / 65535f * ur.y); p += 4; }
            int stala = BitConverter.ToInt16(b, p); p += 2; var w = new BoneWeight[nv]; if (stala >= 0) for (int i = 0; i < nv; i++) w[i] = new BoneWeight { boneIndex0 = stala, weight0 = 1f };
            else { int pi = p, pw = p + nv * 4; p += nv * 8; for (int i = 0; i < nv; i++) { int a = pi + i * 4, c = pw + i * 4; w[i] = new BoneWeight { boneIndex0 = b[a], boneIndex1 = b[a + 1], boneIndex2 = b[a + 2], boneIndex3 = b[a + 3], weight0 = b[c] / 255f, weight1 = b[c + 1] / 255f, weight2 = b[c + 2] / 255f, weight3 = b[c + 3] / 255f }; } }
            bool duze = nv >= 65536; int[] Ind(int c) { var t = new int[c]; for (int i = 0; i < c; i++) { t[i] = duze ? BitConverter.ToInt32(b, p) : BitConverter.ToUInt16(b, p); p += duze ? 4 : 2; } return t; }
            var sub = new List<(string m, int bit, int[] t)>(); for (int k = I(); k > 0; k--) { string m = S(); int bit = b[p++]; sub.Add((m, bit, Ind(I()))); }
            var prz = new List<(int bit, int[] i, Vector3[] v)>(); for (int k = I(); k > 0; k--) { int bit = b[p++], c = I(); float sk = F(); var ix = Ind(c); var x = new Vector3[c]; for (int i = 0; i < c; i++) x[i] = K3(sk); prz.Add((bit, ix, x)); }
            var bs = new List<(string n, int[] i, Vector3[] v, Vector3[] m)>(); for (int k = I(); k > 0; k--) { string nm = S(); int c = I(); float sk = F(); var ix = Ind(c); var x = new Vector3[c]; for (int i = 0; i < c; i++) x[i] = K3(sk); var y = new Vector3[c]; for (int i = 0; i < c; i++) y[i] = N3(1f / 63f); bs.Add((nm, ix, x, y)); }
            // ta sama siatka dla obu strojów, gdy nic ich nie różni; inaczej osobna na strój, tylko z tym, co widać
            foreach (int stroj in prz.Count == 0 && sub.All(q => q.bit == 3) ? new[] { 3 } : new[] { 1, 2 })
            {
                var cz = sub.Where(q => (q.bit & stroj) != 0).GroupBy(q => q.m).Select(g => (m: g.Key, t: g.SelectMany(q => q.t).ToArray())).ToArray(); if (cz.Length == 0) continue; var nowy = new int[nv]; for (int i = 0; i < nv; i++) nowy[i] = -1; var st = new List<int>(nv); foreach (var q in cz) for (int i = 0; i < q.t.Length; i++) { int x = q.t[i]; if (nowy[x] < 0) { nowy[x] = st.Count; st.Add(x); } q.t[i] = nowy[x]; }
                var v2 = st.Select(i => v[i]).ToArray(); foreach (var q in prz) if ((q.bit & stroj) != 0) for (int i = 0; i < q.i.Length; i++) if (nowy[q.i[i]] >= 0) v2[nowy[q.i[i]]] += q.v[i];
                var o = new Siatka { nazwa = nazwa + (stroj == 3 || sub.All(q => q.bit == stroj) ? "" : "_s" + stroj), lod = lod, stroj = stroj, mat = cz.Select(q => q.m).ToArray() }; var m = new Mesh { name = id + "_" + o.nazwa, indexFormat = st.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.vertices = v2; m.normals = st.Select(i => n[i]).ToArray(); m.uv = st.Select(i => uv[i]).ToArray(); m.boneWeights = st.Select(i => w[i]).ToArray(); m.bindposes = d.bp; m.subMeshCount = cz.Length; for (int k = 0; k < cz.Length; k++) m.SetTriangles(cz[k].t, k, false); m.RecalculateBounds(); m.RecalculateTangents(); o.b = m.bounds;
                var dv = new Vector3[st.Count]; var dn = new Vector3[st.Count]; foreach (var q in bs) { Array.Clear(dv, 0, dv.Length); Array.Clear(dn, 0, dn.Length); int ile = 0; for (int i = 0; i < q.i.Length; i++) { int x = nowy[q.i[i]]; if (x < 0) continue; dv[x] = q.v[i]; dn[x] = q.m[i]; ile++; } if (ile > 0) m.AddBlendShapeFrame(q.n, 100f, dv, dn, null); }
                bool blisko = lod == 1; string f = Kat + (blisko ? "/Resources/ObsadaG0/" : "/") + m.name + ".asset"; AssetDatabase.DeleteAsset(f); AssetDatabase.CreateAsset(m, f); var so = new SerializedObject(m); var czy = so.FindProperty("m_IsReadable"); if (czy != null) { czy.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                o.mesh = m; if (blisko) o.zasob = "ObsadaG0/" + m.name; d.siatki.Add(o);
            }
        }
        if (p != b.Length) throw new InvalidDataException("plik " + id + " przeczytany do " + p + " z " + b.Length); foreach (var o in d.opis.materialy) d.mat[o.nazwa] = Material_(id, o); gotowe[id] = d; return d;
    }

    /// <summary>postać w jednym stroju; wzrost w metrach gry (już z K)</summary>
    public static BraxCialo Cialo(Transform rodzic, string model, float wzrost)
    {
        var f = model.Substring(2).Split('@'); string id = f[0], stroj = f.Length > 1 ? f[1] : "praca"; var d = Wczytaj(id); int bit = 1 << Math.Max(0, Array.IndexOf(d.opis.stroje, stroj)); if (!d.opis.stroje.Contains(stroj)) throw new InvalidDataException(id + ": nie ma stroju " + stroj);
        var obr = new GameObject(model).transform; obr.SetParent(rodzic, false); var mod = new GameObject("model").transform; mod.SetParent(obr, false); float sk = wzrost / d.opis.wzrost; mod.localScale = Vector3.one * sk; int nk = d.kosc.Length; var k = new Transform[nk];
        for (int i = 0; i < nk; i++) { k[i] = new GameObject(d.kosc[i]).transform; k[i].SetParent(d.rodzic[i] < 0 ? mod : k[d.rodzic[i]], false); k[i].localPosition = d.rodzic[i] < 0 ? d.poz[i] : d.poz[i] - d.poz[d.rodzic[i]]; }
        Transform Zn(string n) { int i = Array.IndexOf(d.kosc, n); return i < 0 ? null : k[i]; }
        var c = obr.gameObject.AddComponent<BraxCialo>(); c.model = model; c.wzrost = wzrost; string blad = c.Ustaw(Zn, 0f); if (blad != null) throw new InvalidDataException(id + ": " + blad);
        var tw = obr.gameObject.AddComponent<BraxTwarz>(); tw.id = model; tw.skala = K; tw.glowa = Zn("Head"); tw.okoL = Zn("OkoL"); tw.okoP = Zn("OkoP"); var ls = new List<SkinnedMeshRenderer>(); var lp = new List<int>(); var lz = new List<string>(); int hip = Array.IndexOf(d.kosc, "Hips");
        foreach (var o in d.siatki)
        {
            if ((o.stroj & bit) == 0) continue; var g = new GameObject(o.nazwa); g.transform.SetParent(mod, false); var s = g.AddComponent<SkinnedMeshRenderer>(); s.bones = k; s.rootBone = k[hip]; s.sharedMaterials = o.mat.Select(q => d.mat[q]).ToArray(); s.sharedMesh = o.zasob == "" ? o.mesh : null; var b = o.b; b.center -= d.poz[hip]; b.Expand(.9f); s.localBounds = b;
            bool cien = o.lod != 1 || o.nazwa.StartsWith("Skora") || o.nazwa.StartsWith("Wlosy") || o.nazwa.Contains("suit") || o.nazwa.Contains("dress"); s.shadowCastingMode = cien && !o.nazwa.StartsWith("Oko") ? ShadowCastingMode.On : ShadowCastingMode.Off; s.receiveShadows = true; s.updateWhenOffscreen = false; s.quality = SkinQuality.Bone4; s.skinnedMotionVectors = false; s.lightProbeUsage = LightProbeUsage.BlendProbes; s.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; s.enabled = (o.lod & 2) != 0;
            ls.Add(s); lp.Add(o.lod); lz.Add(o.zasob);
        }
        tw.siatki = ls.ToArray(); tw.poziomy = lp.ToArray(); tw.zasoby = lz.ToArray(); return c;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Osiedle.Edytor
{
    /// <summary>Menu „Osiedle”: tworzy materiały, prefaby z działającymi elementami i gotową scenę.</summary>
    public static class OsiedleBudowniczy
    {
        enum Potok { Wbudowany, URP, HDRP }
        static string baza;
        static readonly Dictionary<string, Material> mat = new Dictionary<string, Material>();
        static readonly HashSet<Material> lampowe = new HashSet<Material>();
        static Vector3 ex, ey, ez; static float znak; // przekształcenie osi Blender -> Unity odczytane ze znaczników w modelu
        static Material matCzastki, matLustro; static Material[] matTv; static Material matTvOff;

        static string S(string p) { return baza + "/" + p; }
        static Vector3 V(float[] v) { return ex * v[0] + ey * v[1] + ez * v[2]; }

        [MenuItem("Osiedle/Zbuduj wszystko (materiały, prefaby, scena)", priority = 0)]
        public static void Wszystko()
        {
            try
            {
                if (!Znajdz()) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                foreach (var f in new[] { "Materialy", "Prefaby", "Sceny" }) if (!AssetDatabase.IsValidFolder(S(f))) AssetDatabase.CreateFolder(baza, f);
                Importy(); Materialy();
                var modele = new[] { "Dom_1", "Dom_2", "Dom_3", "Dom_4", "Budynek_wspolny", "Ogrod_1", "Ogrod_2", "Ogrod_3", "Ogrod_4", "Otoczenie", "Budynek_sasiedni" };
                var pref = new Dictionary<string, GameObject>(); var poz = new Dictionary<string, Vector3>();
                for (int i = 0; i < modele.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Osiedle", "Prefab " + modele[i], 0.3f + 0.5f * i / modele.Length);
                    var d = JsonUtility.FromJson<DaneModel>(File.ReadAllText(S("Dane/" + modele[i] + ".json")));
                    pref[modele[i]] = Model(d); poz[modele[i]] = V(d.poz);
                }
                EditorUtility.DisplayProgressBar("Osiedle", "Scena", 0.85f);
                Scena(pref, poz);
                AssetDatabase.SaveAssets();
                Debug.Log("Osiedle gotowe. Otwarta scena: " + S("Sceny/Osiedle.unity") + ". Wciśnij Play. WASD – ruch, E – użyj, N – noc/dzień, F – latarka.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Osiedle/Tylko materiały", priority = 20)]
        public static void TylkoMaterialy() { if (Znajdz()) { if (!AssetDatabase.IsValidFolder(S("Materialy"))) AssetDatabase.CreateFolder(baza, "Materialy"); Materialy(); AssetDatabase.SaveAssets(); } }

        /// <summary>Przy pierwszym imporcie skrypty kompilują się po modelach, więc ustawienia importu trzeba nałożyć teraz.</summary>
        static void Importy()
        {
            var p = AssetDatabase.FindAssets("", new[] { S("Modele"), S("Tekstury") }).Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(x => { var a = AssetImporter.GetAtPath(x); return a != null && (a is ModelImporter || a is TextureImporter) && a.userData != OsiedleImport.Znacznik; }).ToArray();
            for (int i = 0; i < p.Length; i++) { EditorUtility.DisplayProgressBar("Osiedle", "Ustawienia importu " + i + "/" + p.Length, (float)i / p.Length); AssetDatabase.ImportAsset(p[i], ImportAssetOptions.ForceUpdate); }
        }

        /// <summary>Pilnuje skali 1 jednostka = 1 metr.</summary>
        static GameObject Zrodlo(string model)
        {
            string p = S("Modele/" + model + ".fbx"); var z = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (z == null) throw new FileNotFoundException("Brak modelu " + model);
            Transform o = Szukaj(z, "ORIENT_O"), x = Szukaj(z, "ORIENT_X"); if (o == null || x == null) return z;
            float d = (x.position - o.position).magnitude; var mi = AssetImporter.GetAtPath(p) as ModelImporter;
            if (mi != null && d > 1e-6f && Mathf.Abs(d - 1f) > 0.01f) { mi.globalScale /= d; mi.SaveAndReimport(); z = AssetDatabase.LoadAssetAtPath<GameObject>(p); }
            return z;
        }

        static bool Znajdz()
        {
            foreach (var g in AssetDatabase.FindAssets("OsiedleBudowniczy t:MonoScript"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); int i = p.LastIndexOf("/Editor/", StringComparison.Ordinal);
                if (i > 0) { baza = p.Substring(0, i); return true; }
            }
            Debug.LogError("Osiedle: nie znaleziono folderu paczki."); return false;
        }

        // ------------------------------------------------------------------ materiały
        static Potok Jaki()
        {
            var rp = GraphicsSettings.currentRenderPipeline; if (rp == null) return Potok.Wbudowany;
            string t = rp.GetType().Name; return t.Contains("HD") ? Potok.HDRP : Potok.URP;
        }

        static Texture2D Tex(string n) { return string.IsNullOrEmpty(n) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(S("Tekstury/" + n)); }

        static Material Zapisz(string nazwa, Shader sh)
        {
            string p = S("Materialy/" + nazwa + ".mat"); var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else if (m.shader != sh) m.shader = sh;
            return m;
        }

        static void Slowo(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }

        static void Materialy()
        {
            mat.Clear(); lampowe.Clear(); var potok = Jaki();
            Shader sh = Shader.Find(potok == Potok.URP ? "Universal Render Pipeline/Lit" : potok == Potok.HDRP ? "HDRP/Lit" : "Standard");
            Shader un = Shader.Find(potok == Potok.URP ? "Universal Render Pipeline/Unlit" : potok == Potok.HDRP ? "HDRP/Unlit" : "Unlit/Texture");
            Shader cz = potok == Potok.URP ? Shader.Find("Universal Render Pipeline/Particles/Unlit") : potok == Potok.HDRP ? un : Shader.Find("Particles/Standard Unlit");
            var lista = JsonUtility.FromJson<DaneMaterialy>(File.ReadAllText(S("Dane/Materialy.json"))).materialy;
            for (int i = 0; i < lista.Length; i++)
            {
                var d = lista[i]; if (i % 12 == 0) EditorUtility.DisplayProgressBar("Osiedle", "Materiały " + i + "/" + lista.Length, 0.3f * i / lista.Length);
                var m = Zapisz(d.n, sh); mat["U_" + d.n] = m; if (d.lamp != 0) lampowe.Add(m);
                Ustaw(m, d, potok); EditorUtility.SetDirty(m);
            }
            matLustro = Zapisz("_Lustro", un); matLustro.color = Color.white;
            matCzastki = Zapisz("_Czastki", cz != null ? cz : un); Przezroczysty(matCzastki, potok, true); matCzastki.SetTexture(potok == Potok.Wbudowany ? "_MainTex" : potok == Potok.URP ? "_BaseMap" : "_UnlitColorMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            matTvOff = mat.ContainsKey("U_Ekran_TV") ? mat["U_Ekran_TV"] : null; matTv = new[] { "TV_gory.jpg", "TV_abstrakcja.jpg", "TV_luki.jpg" }.Select(t =>
            {
                var m = Zapisz("_" + Path.GetFileNameWithoutExtension(t), un); var tx = Tex(t);
                m.SetTexture(potok == Potok.Wbudowany ? "_MainTex" : potok == Potok.URP ? "_BaseMap" : "_UnlitColorMap", tx); EditorUtility.SetDirty(m); return m;
            }).ToArray();
        }

        static void Ustaw(Material m, DaneMaterial d, Potok p)
        {
            Texture2D a = Tex(d.a), n = Tex(d.nm), k = Tex(d.m); var kol = new Color(d.kol[0], d.kol[1], d.kol[2], d.kol[3]); var em = new Color(d.em[0], d.em[1], d.em[2], 1f);
            bool swieci = d.em[0] + d.em[1] + d.em[2] > 0.001f || d.n == "Pole_grzejne"; float b = d.bump > 0f ? d.bump : 1f;
            m.enableInstancing = true; m.doubleSidedGI = d.dwu != 0;
            if (p == Potok.HDRP)
            {
                m.SetTexture("_BaseColorMap", a); m.SetColor("_BaseColor", kol); m.SetTexture("_NormalMap", n); m.SetFloat("_NormalScale", b); m.SetTexture("_MaskMap", k); m.SetFloat("_Smoothness", d.gl); m.SetFloat("_SmoothnessRemapMax", d.gl); m.SetFloat("_Metallic", d.met);
                m.SetColor("_EmissiveColor", em * 300f); m.SetFloat("_DoubleSidedEnable", d.dwu); m.SetFloat("_SurfaceType", d.tryb == 1 ? 1f : 0f); m.SetFloat("_AlphaCutoffEnable", d.tryb == 2 ? 1f : 0f); m.SetFloat("_AlphaCutoff", 0.45f);
                var t = Type.GetType("UnityEngine.Rendering.HighDefinition.HDMaterial, Unity.RenderPipelines.HighDefinition.Runtime"); var f = t != null ? t.GetMethod("ValidateMaterial") : null; if (f != null) f.Invoke(null, new object[] { m });
                return;
            }
            bool urp = p == Potok.URP;
            m.SetTexture(urp ? "_BaseMap" : "_MainTex", a); m.SetColor(urp ? "_BaseColor" : "_Color", kol); m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", b); m.SetTexture("_MetallicGlossMap", k);
            m.SetFloat("_Metallic", d.met); m.SetFloat(urp ? "_Smoothness" : "_Glossiness", d.gl); if (!urp) m.SetFloat("_GlossMapScale", d.gl);
            m.SetColor("_EmissionColor", swieci ? em : Color.black); if (d.emtex != 0) m.SetTexture("_EmissionMap", a);
            Slowo(m, "_NORMALMAP", n != null); Slowo(m, urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP", k != null); Slowo(m, "_EMISSION", swieci);
            m.globalIlluminationFlags = swieci ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (urp) m.SetFloat("_Cull", d.dwu != 0 ? 0f : 2f);
            Slowo(m, "_ALPHATEST_ON", d.tryb == 2);
            if (d.tryb == 1) Przezroczysty(m, p, false);
            else
            {
                m.SetFloat("_Cutoff", 0.45f); m.SetFloat("_ZWrite", 1f); m.SetFloat("_SrcBlend", 1f); m.SetFloat("_DstBlend", 0f);
                if (urp) { m.SetFloat("_Surface", 0f); m.SetFloat("_AlphaClip", d.tryb == 2 ? 1f : 0f); } else m.SetFloat("_Mode", d.tryb == 2 ? 1f : 0f);
                m.SetOverrideTag("RenderType", d.tryb == 2 ? "TransparentCutout" : "Opaque"); m.renderQueue = d.tryb == 2 ? (int)RenderQueue.AlphaTest : -1;
            }
        }

        static void Przezroczysty(Material m, Potok p, bool czastki)
        {
            if (p == Potok.HDRP) { m.SetFloat("_SurfaceType", 1f); m.renderQueue = (int)RenderQueue.Transparent; return; }
            // szkło: premultiplied, żeby odbicia zostały mocne mimo małej przezroczystości
            m.SetOverrideTag("RenderType", "Transparent"); m.SetFloat("_SrcBlend", czastki ? (float)BlendMode.SrcAlpha : (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f); m.renderQueue = (int)RenderQueue.Transparent;
            if (p == Potok.URP) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", czastki ? 0f : 1f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); if (!czastki) m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.SetShaderPassEnabled("ShadowCaster", false); }
            else { m.SetFloat("_Mode", czastki ? 2f : 3f); m.EnableKeyword(czastki ? "_ALPHABLEND_ON" : "_ALPHAPREMULTIPLY_ON"); }
        }

        // ------------------------------------------------------------------ modele
        static void Osie(GameObject go)
        {
            Transform o = Szukaj(go, "ORIENT_O"), x = Szukaj(go, "ORIENT_X"), y = Szukaj(go, "ORIENT_Y"), z = Szukaj(go, "ORIENT_Z");
            if (o == null || x == null || y == null || z == null) { ex = new Vector3(-1, 0, 0); ey = new Vector3(0, 0, -1); ez = new Vector3(0, 1, 0); }
            else
            {
                ex = x.position - o.position; ey = y.position - o.position; ez = z.position - o.position;
                if (Mathf.Abs(ex.magnitude - 1f) > 0.01f) Debug.LogWarning("Osiedle: skala modelu " + go.name + " wynosi " + ex.magnitude + " zamiast 1. Ustaw Scale Factor = 1 w imporcie.");
            }
            znak = Mathf.Sign(Vector3.Dot(Vector3.Cross(ex, ey), ez));
        }

        static Transform Szukaj(GameObject go, string n) { return go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n); }
        static Vector3 OsObrotu(float[] a) { return (V(a) * znak).normalized; } // oś obrotu jest pseudowektorem

        static void Podmien(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) { Material q; if (m[i] != null && mat.TryGetValue(m[i].name.Replace(" (Instance)", ""), out q)) m[i] = q; }
                r.sharedMaterials = m;
            }
        }

        static GameObject Model(DaneModel d)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Zrodlo(d.model)); go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; Osie(go); Podmien(go);
            var w = new Dictionary<string, Transform>(); foreach (var t in go.GetComponentsInChildren<Transform>(true)) w[t.name] = t;
            var osw = go.AddComponent<Oswietlenie>(); osw.materialySwiecace = lampowe.ToArray(); var drobne = new List<Renderer>(); var panele = new List<KeyValuePair<DaneWezel, Transform>>(); var krany = new List<KeyValuePair<DaneWezel, Transform>>(); var woda = new Dictionary<string, List<GameObject>>(); Bounds obszar = new Bounds(); bool pierwszy = true; Transform korzen = go.transform;
            foreach (var e in d.wezly)
            {
                Transform t; if (!w.TryGetValue(e.n, out t)) { Debug.LogWarning("Osiedle: brak węzła " + e.n + " w " + d.model); continue; }
                var g = t.gameObject; var r = g.GetComponent<Renderer>();
                if (r != null && e.ukryj == 0) { if (pierwszy) { obszar = r.bounds; pierwszy = false; } else if (r.bounds.size.magnitude < 60f) obszar.Encapsulate(r.bounds); if (r.bounds.size.magnitude < 0.75f) drobne.Add(r); }
                if (!string.IsNullOrEmpty(e.grupa) && r != null && r.sharedMaterials.Any(m => lampowe.Contains(m))) osw.oprawy.Add(new Oswietlenie.Swiecace { r = r, grupa = e.grupa });
                Kolizja(g, e, r);
                bool rusza = Zachowanie(g, t, e, korzen, osw, panele, krany, woda);
                if (!rusza && string.IsNullOrEmpty(e.r)) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
            foreach (var k in krany)
            {
                var c = k.Value.gameObject.AddComponent<Kran>(); List<GameObject> l; c.uklad = korzen; c.os = OsObrotu(k.Key.os); c.kat = k.Key.kat; c.nazwa = k.Key.nazwa; if (woda.TryGetValue(k.Key.grupa, out l)) { c.woda = l.ToArray(); c.prysznic = l[0].GetComponent<Czasteczki>() != null; }
            }
            if (panele.Count > 0)
            {
                panele.Sort((a, b) => a.Key.idx.CompareTo(b.Key.idx)); var b0 = go.AddComponent<Brama>(); b0.uklad = korzen; b0.panele = panele.Select(x => x.Value).ToArray(); b0.wGore = ez.normalized; b0.wGlab = ey.normalized; b0.wysokoscPanelu = panele[0].Key.wys; b0.wysokoscToru = panele[0].Key.gora;
                foreach (var x in panele) x.Value.gameObject.AddComponent<PanelBramy>().brama = b0;
            }
            if (d.swiatla != null && d.swiatla.Length > 0)
            {
                var rodz = new GameObject("Swiatla").transform; rodz.SetParent(korzen, false);
                foreach (var s in d.swiatla)
                {
                    var l = new GameObject(s.n).AddComponent<Light>(); l.transform.SetParent(rodz, false); l.transform.position = V(s.p); l.color = new Color(s.kol[0], s.kol[1], s.kol[2]);
                    l.type = s.typ == 1 ? LightType.Spot : LightType.Point; if (s.typ == 1) { l.spotAngle = s.kat; l.transform.rotation = Quaternion.LookRotation(V(s.d)); }
                    l.intensity = s.typ == 1 ? 6f : Mathf.Clamp(0.35f + s.moc * 0.055f, 0.4f, 2.4f); l.range = s.typ == 1 ? 14f : Mathf.Clamp(2.2f + s.moc * 0.16f, 2.5f, 7.5f); if (Jaki() == Potok.HDRP) l.intensity *= 350f;
                    bool cien = s.moc >= 12f; l.shadows = cien ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.75f; l.renderMode = LightRenderMode.Auto;
                    osw.lampy.Add(new Oswietlenie.Swiatlo { lampa = l, grupa = s.grupa, start = s.start != 0 });
                }
            }
            osw.obszar = obszar; osw.drobiazgi = drobne.ToArray();
            foreach (var n in new[] { "ORIENT_O", "ORIENT_X", "ORIENT_Y", "ORIENT_Z" }) { var t = Szukaj(go, n); if (t != null) t.gameObject.SetActive(false); }
            string p = S("Prefaby/" + d.model + ".prefab"); var pref = PrefabUtility.SaveAsPrefabAsset(go, p); UnityEngine.Object.DestroyImmediate(go); return pref;
        }

        static void Kolizja(GameObject g, DaneWezel e, Renderer r)
        {
            var mf = g.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return;
            if (e.k == "m") { var c = g.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; }
            else if (e.k == "b") { var c = g.AddComponent<BoxCollider>(); c.center = mf.sharedMesh.bounds.center; c.size = Vector3.Max(mf.sharedMesh.bounds.size, Vector3.one * 0.012f); }
            else if (e.k == "s") { var c = g.AddComponent<SphereCollider>(); c.center = mf.sharedMesh.bounds.center; c.radius = mf.sharedMesh.bounds.extents.x; }
            else if (e.k == "w")
            {
                if (mf.sharedMesh.vertexCount < 30) { var c = g.AddComponent<BoxCollider>(); c.center = mf.sharedMesh.bounds.center; c.size = mf.sharedMesh.bounds.size; }
                else { var c = g.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; c.convex = true; }
            }
            if (e.ukryj != 0) { if (r != null) r.enabled = false; if (e.n.StartsWith("KOL_dom")) g.layer = 2; }
        }

        static bool Zachowanie(GameObject g, Transform t, DaneWezel e, Transform korzen, Oswietlenie osw, List<KeyValuePair<DaneWezel, Transform>> panele, List<KeyValuePair<DaneWezel, Transform>> krany, Dictionary<string, List<GameObject>> woda)
        {
            switch (e.typ)
            {
                case "zawias":
                case "przesuw":
                    {
                        var c = g.AddComponent<Ruchomy>(); bool z = e.typ == "zawias"; c.rodzaj = z ? Ruchomy.Rodzaj.Zawias : Ruchomy.Rodzaj.Przesuw; c.uklad = korzen; c.os = z ? OsObrotu(e.os) : V(e.os).normalized; c.zakres = z ? e.kat : e.dyst * (e.skala > 0f ? e.skala : 1f);
                        c.czas = e.czas > 0f ? e.czas : 0.6f; c.nazwa = e.nazwa; c.zespol = e.zespol; c.grupaSwiatla = e.swiatlo; c.startOtwarte = e.start != 0; Kinematyczny(g); return true;
                    }
                case "brama": panele.Add(new KeyValuePair<DaneWezel, Transform>(e, t)); Kinematyczny(g); return true;
                case "sterownik": { var c = g.AddComponent<Sterownik>(); c.uklad = korzen; c.zespol = e.zespol; c.nazwa = e.nazwa; return false; }
                case "wlacznik": case "lampa": { var c = g.AddComponent<Wlacznik>(); c.oswietlenie = osw; c.grupa = e.grupa; c.nazwa = e.nazwa; Powieksz(g, 0.03f); return false; }
                case "kran": krany.Add(new KeyValuePair<DaneWezel, Transform>(e, t)); Powieksz(g, 0.07f); return true;
                case "woda": Dodaj(woda, e.grupa, g); return true;
                case "prysznic": { var c = g.AddComponent<Czasteczki>(); c.efekt = Czasteczki.Efekt.Prysznic; c.material = matCzastki; Dodaj(woda, e.grupa, g); return true; }
                case "tv": { var c = g.AddComponent<Ekran>(); c.ekran = g.GetComponent<Renderer>(); c.wylaczony = matTvOff; c.kanaly = matTv; c.nazwa = e.nazwa; return true; }
                case "monitor": { var c = g.AddComponent<Ekran>(); c.ekran = g.GetComponent<Renderer>(); c.wylaczony = matTvOff; c.kanaly = new[] { c.ekran.sharedMaterial }; c.kanal = 0; c.nazwa = e.nazwa; return true; }
                case "pole": { var c = g.AddComponent<PoleGrzejne>(); c.pole = g.GetComponent<Renderer>(); c.nazwa = e.nazwa; return true; }
                case "splukiwanie": { var c = g.AddComponent<Splukiwanie>(); c.uklad = korzen; c.os = V(e.os).normalized; c.skok = e.dyst; return true; }
                case "siad": case "lez": { var c = g.AddComponent<Siadanie>(); c.uklad = korzen; c.przod = V(e.przod).normalized; c.punkt = V(e.pkt); c.wysokosc = e.h; c.szerokosc = e.szer; c.lezenie = e.typ == "lez"; c.nazwa = e.nazwa; return false; }
                case "rekwizyt": { var b = g.AddComponent<Rigidbody>(); b.mass = Mathf.Max(0.05f, e.masa); b.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; g.AddComponent<Rekwizyt>(); return true; }
                case "hustawka": { var c = g.AddComponent<Hustawka>(); c.uklad = korzen; c.os = V(e.os).normalized; c.dlugosc = e.h; return true; }
                case "parasol": g.AddComponent<Parasol>(); return true;
                case "jacuzzi":
                    {
                        var c = g.AddComponent<Jacuzzi>(); var r = g.GetComponent<Renderer>(); var f = new GameObject("Babelki"); f.transform.SetParent(t, false); f.transform.position = r.bounds.center; var q = f.AddComponent<Czasteczki>(); q.efekt = Czasteczki.Efekt.Babelki; q.material = matCzastki; q.rozmiar = new Vector2(r.bounds.size.x * 0.85f, r.bounds.size.z * 0.85f); c.babelki = q;
                        var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.center = g.GetComponent<MeshFilter>().sharedMesh.bounds.center; b.size = Vector3.Max(g.GetComponent<MeshFilter>().sharedMesh.bounds.size, Vector3.one * 0.03f);
                        var l = new GameObject("Swiatlo w wodzie").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = r.bounds.center + Vector3.down * 0.15f; l.type = LightType.Point; l.color = new Color(0.35f, 0.8f, 1f); l.range = 2.2f; l.intensity = 2f; c.swiatlo = l; return true;
                    }
                case "ognisko":
                    {
                        var c = g.AddComponent<Ognisko>(); var r = g.GetComponent<Renderer>(); var f = new GameObject("Ogien"); f.transform.SetParent(t, false); f.transform.position = r.bounds.center; var q = f.AddComponent<Czasteczki>(); q.efekt = Czasteczki.Efekt.Ogien; q.material = matCzastki; q.rozmiar = new Vector2(0.45f, 0.45f); c.ogien = q;
                        var l = new GameObject("Blask").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.position = r.bounds.center + Vector3.up * 0.6f; l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 7f; l.intensity = 2.6f; c.swiatlo = l; return true;
                    }
                case "rower":
                    {
                        var c = g.AddComponent<Rower>(); c.uklad = korzen; c.przod = V(e.przod).normalized; c.skala = e.skala > 0f ? e.skala : 1f; c.promien = 0.34f * c.skala; Transform[] dz = t.GetComponentsInChildren<Transform>(true);
                        c.kierownica = dz.First(x => x.name.StartsWith("Rower_kierownica")); c.korba = dz.First(x => x.name.StartsWith("Rower_korba")); c.koloPrzod = dz.First(x => x.name.StartsWith("Rower_kolo_przednie")); c.koloTyl = dz.First(x => x.name.StartsWith("Rower_kolo_tylne"));
                        var mc = g.GetComponent<MeshCollider>(); if (mc != null) UnityEngine.Object.DestroyImmediate(mc); var b = g.AddComponent<BoxCollider>(); b.center = g.GetComponent<MeshFilter>().sharedMesh.bounds.center; b.size = g.GetComponent<MeshFilter>().sharedMesh.bounds.size; return true;
                    }
                case "rower_skret": { var r = t.GetComponentInParent<Rower>(); if (r != null) r.osSkretu = OsObrotu(e.os); return true; }
                case "rower_korba": { var r = t.GetComponentInParent<Rower>(); if (r != null) r.osKorby = OsObrotu(e.os); return true; }
                case "rower_kolo": return true;
                case "lustro":
                    {
                        var h = new GameObject("Lustro – odbicie"); Vector3 n = V(e.przod).normalized; h.transform.SetParent(t.parent == korzen ? korzen : t.parent, false); h.transform.position = t.position + n * 0.002f; h.transform.rotation = Quaternion.LookRotation(n, Vector3.up); Vector3 ls = h.transform.lossyScale; h.transform.localScale = Vector3.Scale(h.transform.localScale, new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z));
                        h.AddComponent<MeshFilter>().sharedMesh = Tafla(e.w, e.h, e.okr != 0); var r = h.AddComponent<MeshRenderer>(); r.sharedMaterial = matLustro; r.shadowCastingMode = ShadowCastingMode.Off; var c = h.AddComponent<Lustro>(); c.wymiary = new Vector2(e.w, e.h); c.tafla = r; return true;
                    }
            }
            return false;
        }

        static void Dodaj(Dictionary<string, List<GameObject>> d, string k, GameObject g) { List<GameObject> l; if (!d.TryGetValue(k, out l)) d[k] = l = new List<GameObject>(); l.Add(g); }
        static void Kinematyczny(GameObject g) { var b = g.AddComponent<Rigidbody>(); b.isKinematic = true; b.useGravity = false; }
        static void Powieksz(GameObject g, float o) { var b = g.GetComponent<BoxCollider>(); if (b == null) return; Vector3 s = g.transform.lossyScale; b.size += new Vector3(o / Mathf.Abs(s.x), o / Mathf.Abs(s.y), o / Mathf.Abs(s.z)); }

        static Mesh Tafla(float w, float h, bool okr)
        {
            string p = S("Prefaby/Tafla_" + Mathf.RoundToInt(w * 1000) + "x" + Mathf.RoundToInt(h * 1000) + (okr ? "_o" : "") + ".asset"); var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (m != null) return m;
            m = new Mesh(); var v = new List<Vector3>(); var t = new List<int>();
            if (okr) { v.Add(Vector3.zero); for (int i = 0; i < 48; i++) { float a = i * Mathf.PI * 2f / 48f; v.Add(new Vector3(Mathf.Cos(a) * w * 0.5f, Mathf.Sin(a) * h * 0.5f, 0f)); t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % 48 }); } }
            else { v.AddRange(new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(-w / 2, h / 2, 0) }); t.AddRange(new[] { 0, 1, 2, 0, 2, 3 }); }
            m.SetVertices(v); m.SetUVs(0, v.Select(q => new Vector2(q.x / w + 0.5f, q.y / h + 0.5f)).ToList()); m.SetTriangles(t, 0); m.SetNormals(v.Select(q => Vector3.forward).ToList()); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, p); return m;
        }

        // ------------------------------------------------------------------ scena
        static void Scena(Dictionary<string, GameObject> pref, Dictionary<string, Vector3> poz)
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var uk = JsonUtility.FromJson<DaneUklad>(File.ReadAllText(S("Dane/Uklad.json")));
            foreach (var n in pref.Keys) { if (n == "Budynek_sasiedni") continue; var g = (GameObject)PrefabUtility.InstantiatePrefab(pref[n]); g.transform.position = poz[n]; }
            var sas = new GameObject("Sasiednie budynki").transform;
            foreach (var s in uk.sasiedzi) { var g = (GameObject)PrefabUtility.InstantiatePrefab(pref["Budynek_sasiedni"]); g.transform.SetParent(sas); g.transform.position = V(s.p); g.transform.rotation = Quaternion.AngleAxis(s.z * Mathf.Rad2Deg, ez * znak); }
            Rosliny(uk);
            // słońce i niebo
            var sl = new GameObject("Slonce").AddComponent<Light>(); sl.type = LightType.Directional; sl.shadows = LightShadows.Soft; sl.intensity = 1.3f; var cd = sl.gameObject.AddComponent<CyklDnia>(); cd.slonce = sl;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.55f, 0.28f), 0f), new GradientColorKey(new Color(1f, 0.87f, 0.70f), 0.35f), new GradientColorKey(new Color(1f, 0.96f, 0.90f), 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }); cd.kolorSlonca = gr;
            sl.transform.rotation = Quaternion.Euler(48f, 82f, 0f); var nb = Shader.Find("Skybox/Procedural"); if (nb != null) { var m = Zapisz("_Niebo", nb); m.SetFloat("_SunSize", 0.035f); m.SetFloat("_AtmosphereThickness", 0.85f); m.SetColor("_GroundColor", new Color(0.36f, 0.38f, 0.33f)); m.SetFloat("_Exposure", 1.25f); RenderSettings.skybox = m; }
            RenderSettings.sun = sl; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 70f; RenderSettings.fogEndDistance = 260f; RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
            // sondy odbić w domach
            for (int i = 0; i < 4; i++) foreach (float z in new[] { 1.4f, 4.35f }) { var s = new GameObject("Sonda " + (i + 1)).AddComponent<ReflectionProbe>(); s.transform.position = V(new[] { i * 6.5f + 3.25f, 7.2f, z }); s.size = Abs(V(new[] { 6.4f, 8.6f, 2.8f })); s.boxProjection = true; s.mode = ReflectionProbeMode.Realtime; s.refreshMode = ReflectionProbeRefreshMode.OnAwake; s.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce; s.resolution = 128; }
            // gracz na podjeździe domu 2
            var gg = new GameObject("Gracz"); gg.transform.position = V(new[] { 11.2f, -7.5f, 0.1f }); gg.transform.rotation = Quaternion.LookRotation(V(new[] { -0.1f, 1f, 0f })); var kk = gg.AddComponent<CharacterController>(); kk.height = 1.8f; kk.radius = 0.28f; kk.center = Vector3.up * 0.9f; kk.stepOffset = 0.3f; kk.slopeLimit = 50f; kk.skinWidth = 0.03f;
            var kam = new GameObject("Kamera").AddComponent<Camera>(); kam.tag = "MainCamera"; kam.gameObject.AddComponent<AudioListener>(); kam.transform.SetParent(gg.transform, false); kam.transform.localPosition = Vector3.up * 1.67f; kam.nearClipPlane = 0.05f; kam.farClipPlane = 400f; kam.fieldOfView = 68f; kam.allowHDR = true;
            var la = new GameObject("Latarka").AddComponent<Light>(); la.transform.SetParent(kam.transform, false); la.transform.localPosition = new Vector3(0.2f, -0.15f, 0.1f); la.type = LightType.Spot; la.spotAngle = 52f; la.range = 18f; la.intensity = 3f; la.enabled = false; var gp = gg.AddComponent<Gracz>(); gp.kamera = kam; gp.latarka = la;
            EditorSceneManager.SaveScene(sc, S("Sceny/Osiedle.unity"));
        }

        static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        static void Rosliny(DaneUklad uk)
        {
            var zr = Zrodlo("Rosliny"); var bib = (GameObject)PrefabUtility.InstantiatePrefab(zr); Osie(bib); Podmien(bib); var w = new Dictionary<string, Transform>(); foreach (var t in bib.GetComponentsInChildren<Transform>(true)) w[t.name] = t;
            var pr = new Dictionary<string, GameObject>(); var kepki = new List<Mesh>(); Quaternion ok = Quaternion.identity; Vector3 sk = Vector3.one; Material mt = null;
            foreach (var r in uk.rosliny)
            {
                Transform a; if (!w.TryGetValue(r.k + "__L0", out a)) continue;
                if (r.k.StartsWith("traw") && !r.k.StartsWith("trawaoz")) { kepki.Add(a.GetComponent<MeshFilter>().sharedMesh); ok = a.rotation; sk = a.lossyScale; mt = a.GetComponent<Renderer>().sharedMaterial; continue; }
                var g = new GameObject(r.k); var l0 = UnityEngine.Object.Instantiate(a.gameObject, g.transform); l0.name = "LOD0"; l0.transform.position = Vector3.zero; l0.transform.rotation = a.rotation; l0.transform.localScale = a.lossyScale; var lg = g.AddComponent<LODGroup>(); Transform b;
                if (r.lod1 != 0 && w.TryGetValue(r.k + "__L1", out b)) { var l1 = UnityEngine.Object.Instantiate(b.gameObject, g.transform); l1.name = "LOD1"; l1.transform.position = Vector3.zero; l1.transform.rotation = b.rotation; l1.transform.localScale = b.lossyScale; lg.SetLODs(new[] { new LOD(r.h > 3f ? 0.28f : 0.16f, l0.GetComponents<Renderer>()), new LOD(0.008f, l1.GetComponents<Renderer>()) }); }
                else lg.SetLODs(new[] { new LOD(0.02f, l0.GetComponents<Renderer>()) });
                lg.RecalculateBounds();
                if (r.kol == "pien") { var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.03f + r.h * 0.016f; c.height = r.h * 0.6f; c.center = Vector3.up * r.h * 0.3f; }
                else if (r.kol == "pudlo") { var c = g.AddComponent<BoxCollider>(); c.size = Abs(V(new[] { 1f, 0.5f, r.h })); c.center = Vector3.up * r.h * 0.5f; }
                pr[r.k] = PrefabUtility.SaveAsPrefabAsset(g, S("Prefaby/Roslina_" + r.k + ".prefab")); UnityEngine.Object.DestroyImmediate(g);
            }
            var rodz = new GameObject("Zielen").transform;
            foreach (var s in uk.sztuki)
            {
                GameObject p; if (!pr.TryGetValue(s.k, out p)) continue; var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.transform.SetParent(rodz); g.transform.position = V(s.p); g.transform.rotation = Quaternion.AngleAxis(s.z * Mathf.Rad2Deg, ez * znak);
                Vector3 x = Abs(ex), y = Abs(ey), z = Abs(ez); g.transform.localScale = x * s.s[0] + y * s.s[1] + z * s.s[2];
            }
            var tg = new GameObject("Trawa").AddComponent<Trawa>(); tg.kepki = kepki.ToArray(); tg.material = mt; tg.obrotSiatki = ok; tg.skalaSiatki = sk;
            foreach (var f in uk.trawa)
            {
                for (int i = 0; i + 3 < f.r.Length; i += 4) tg.pola.Add(Pole(f.r, i, f.z, f.g * 0.55f));
                if (f.h != null) for (int i = 0; i + 3 < f.h.Length; i += 4) tg.dziury.Add(Pole(f.h, i, f.z, 0f));
            }
            UnityEngine.Object.DestroyImmediate(bib);
        }

        static Trawa.Pole Pole(float[] r, int i, float z, float g) { return new Trawa.Pole { a = V(new[] { r[i], r[i + 1], z }), b = V(new[] { r[i + 2], r[i + 1], z }), c = V(new[] { r[i + 2], r[i + 3], z }), d = V(new[] { r[i], r[i + 3], z }), gestosc = g }; }
    }
}

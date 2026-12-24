using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// PRÓBA URP, KROK 1 (właściciel 24.12.2026: „całą galerię puścić na URP, na Android", „mojego Braxa", „parę postaci"). W odtworzonym projekcie miasta
// składa samą Galerię Główną V2 jej własnym generatorem, dokłada Braxa ze sterowaniem z gry i kilku pracowników, a potem zapisuje wszystko jako
// jedną scenę (siatki, obrazy i materiały jako zwykłe pliki). Skrypty gry (drzwi, schody ruchome, kino, sterowanie, menu) zostają te same. Miasta nie zapisuje i nie zmienia.
public static partial class BraxChampionsD2
{
    public static List<string> ProbaPunkty()
    {
        var w = new List<string>(); string F(float v) => v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        foreach (var u in g1Units) w.Add("S|" + u.name + "|" + u.trade + "|" + u.level + "|" + F(u.x0) + "|" + F(u.x1) + "|" + F(u.z0) + "|" + F(u.z1));
        return w;
    }
}

public static class BraxProbaGaleria
{
    const string Kat = "Assets/Proba/Zlozone", Scena = Kat + "/Galeria.unity", Spis = "proba-pliki.txt";
    static float K => BraxClaudeOsiedle.K;
    static readonly Dictionary<Material, Material> materialy = new Dictionary<Material, Material>();
    static readonly Dictionary<string, Texture2D> obrazy = new Dictionary<string, Texture2D>();
    static readonly Dictionary<Mesh, Mesh> siatki = new Dictionary<Mesh, Mesh>();
    static readonly SortedDictionary<string, int> nieznane = new SortedDictionary<string, int>();
    static readonly System.Diagnostics.Stopwatch zegar = System.Diagnostics.Stopwatch.StartNew();
    static int upieczone, skopiowaneSiatki; static Shader glowny;
    static void Log(string s) => Debug.Log("BRAX_PROBA " + s + " t=" + zegar.Elapsed.TotalSeconds.ToString("F0") + " s");

    public static void Zloz()
    {
        try { Praca(); Log("GOTOWE"); }
        catch (Exception e) { Debug.LogException(e); Log("PRZERWANE " + e.GetType().Name + ": " + e.Message); EditorApplication.Exit(1); throw; }
    }

    static void Praca()
    {
        AssetDatabase.DeleteAsset(Kat); Directory.CreateDirectory(Kat + "/Materialy"); Directory.CreateDirectory(Kat + "/Obrazy"); Directory.CreateDirectory(Kat + "/Siatki"); Directory.CreateDirectory(Kat + "/Resources"); Directory.CreateDirectory(Kat + "/ObsadaG/Resources/ObsadaG0"); AssetDatabase.Refresh();
        glowny = Shader.Find("Braxhorn/ChampionsPBR"); if (!glowny) throw new FileNotFoundException("brak shadera Braxhorn/ChampionsPBR");
        var scena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BraxChampionsD2.GenerateG1("Assets/PlayableGenerated/Mistrzowie");
        Log("galeria postawiona, sklepy " + BraxChampionsD2.G1Shops + ", mebli V2 " + BraxChampionsD2.V2Mebli + ", elektroniki " + BraxChampionsD2.V2ElekSztuk);
        if (BraxChampionsD2.G1Shops < 30) throw new InvalidDataException("za mało sklepów: " + BraxChampionsD2.G1Shops);

        // galeria zostaje w swoim miejscu miasta: skrypty pamiętają pozycje świata (siedzenia, kino, salon mebli)
        var galeria = new GameObject("Galeria").transform;
        foreach (var g in scena.GetRootGameObjects()) if (g.transform != galeria) g.transform.SetParent(galeria, true);
        Wzory(galeria);
        foreach (var t in galeria.GetComponentsInChildren<Transform>(true).ToArray())
            if (t && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) PrefabUtility.UnpackPrefabInstance(t.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Podloze(galeria);
        int przed = galeria.GetComponentsInChildren<Renderer>(true).Length;
        var punkty = BraxChampionsD2.ProbaPunkty(); string F(float v) => v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        // lustra rysowane drugą kamerą nie działają w URP; w próbie odbija sonda
        foreach (var l in galeria.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c is BraxGymPlanarMirror || c is BraxLustro).ToArray()) Object.DestroyImmediate(l);
        // wysokość siedzisk po przeskalowaniu budynku, tak samo jak w grze (BraxChampionsExplorer.SeatsOnTheirSurfaces)
        foreach (var q in galeria.GetComponentsInChildren<BraxSeat>(true)) if (q.name.StartsWith("Siedzisko: ", StringComparison.Ordinal)) q.surfaceY = q.transform.position.y;
        Ludzie(galeria, punkty);
        Gracz(punkty);
        Przepnij(scena); Pola(scena);
        punkty.Add("K|" + F(K)); punkty.Add("C|" + F(BraxChampionsD2.G1CentreX) + "|" + F(BraxChampionsD2.G1CentreZ));
        File.WriteAllLines(Kat + "/Resources/proba-punkty.txt", punkty, new UTF8Encoding(false)); AssetDatabase.ImportAsset(Kat + "/Resources/proba-punkty.txt");
        Niebo();
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scena, Scena)) throw new IOException("scena niezapisana");
        int po = galeria.GetComponentsInChildren<Renderer>(true).Length;
        if (po != przed) throw new InvalidDataException("zniknęły obiekty: przed " + przed + ", po " + po);
        Lista();
        long tr = 0, wi = 0; foreach (var f in galeria.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) { wi += f.sharedMesh.vertexCount; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) tr += f.sharedMesh.GetIndexCount(i) / 3; }
        Log("obiekty " + po + ", trójkąty " + tr + ", wierzchołki " + wi + ", materiały " + materialy.Count + ", obrazy przepisane " + upieczone + ", siatki z modeli " + skopiowaneSiatki);
        foreach (var n in zostaje) Log("obraz zostaje w modelu: " + n.Key + " x" + n.Value);
        foreach (var n in nieznane) Log("materiał uproszczony: " + n.Key + " x" + n.Value);
    }

    // pod placem: jedna płyta bruku, żeby Brax nie spadł za krawędzią działki ani w otwór wejścia do metra (miasta wokół tu nie ma)
    static void Podloze(Transform galeria)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Podłoże próby"; g.transform.SetParent(galeria, true); g.transform.position = W(0f, 0f, 0f) + Vector3.down * 1.06f; g.transform.localScale = new Vector3(420f * K, 2f, 420f * K);
        var m = new Material(glowny) { name = "podloze_proby" }; m.SetColor("_Color", new Color(.34f, .35f, .35f)); m.SetFloat("_Roughness", .93f); m.SetFloat("_Metallic", 0f); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---- kilku pracowników na swoich miejscach pracy (znaczniki BraxMiejscePracy z generatora galerii)
    static readonly (string sklep, string id, string ruch)[] Kto = {
        ("MODA NOVA", "oliwia", "Poleca"), ("SOBCZAK MEBLE", "adam", "Pokazuje"), ("TECHNO SPOT", "bartek", "Poleca"), ("JUBILER SREBRO", "piotr", "Dokumenty"),
        ("PERFUMERIA AURA", "klaudia", "Poleca"), ("OBUWIE KROK", "marta", "Doradza"), ("BRAXHORN MARKET", "teresa", "Doradza"), ("BRAXHORN ELECTRONICS", "sebastian", "Doradza"),
        ("URBAN STYLE", "dawid", "Doradza"), ("KSIĘGARNIA SŁOWO", "irena", "Doradza") };
    static void Ludzie(Transform g, List<string> punkty)
    {
        if (!BraxProbaObsada.Jest) throw new FileNotFoundException("brak paczki z obsadą galerii");
        BraxProbaObsada.Importy(); int n = 0; var miejsca = g.GetComponentsInChildren<BraxMiejscePracy>(true); var grupa = new GameObject("Ludzie").transform;
        foreach (var (sklep, id, ruch) in Kto)
        {
            if (!File.Exists(BraxProbaObsada.Zrodlo + id + ".brl")) { Log("nie ma modelu " + id); continue; }
            var m = miejsca.Where(x => x.sklep == sklep).OrderBy(x => x.rodzaj == "sala" ? 0 : 1).FirstOrDefault();
            if (!m) { Log("nie ma miejsca pracy w " + sklep + " (są: " + string.Join(", ", miejsca.Select(x => x.sklep).Distinct().Take(60)) + ")"); continue; }
            try
            {
                var c = BraxProbaObsada.Cialo(grupa, "g_" + id + "@praca", Wzrost(id) * K); c.transform.SetPositionAndRotation(m.transform.position, m.transform.rotation);
                foreach (var r in c.GetComponentsInChildren<Renderer>(true)) foreach (var x in r.sharedMaterials) Matowy(x);
                punkty.Add("L|" + id + "|" + ruch); n++;
            }
            catch (Exception e) { Debug.LogException(e); Log("pracownik " + id + " pominięty: " + e.Message); }
        }
        Log("pracownicy " + n + " z " + Kto.Length); if (n < 3) throw new InvalidDataException("za mało pracowników: " + n);
    }
    static float Wzrost(string id) => id == "oliwia" || id == "klaudia" ? 1.72f : id == "marta" ? 1.69f : id == "teresa" ? 1.66f : id == "irena" ? 1.65f : id == "piotr" ? 1.79f : 1.82f;
    // zasada właściciela: postacie bez metalu i bez odblasku (oczy zostają żywe)
    static void Matowy(Material m)
    {
        if (!m || !m.HasProperty("_Metal")) return; m.SetFloat("_Metal", 0f); if (!m.name.EndsWith("_oko")) m.SetFloat("_Odbicie", Mathf.Min(.2f, m.GetFloat("_Odbicie"))); EditorUtility.SetDirty(m);
    }

    // ---- Brax, kamera i sterowanie: te same składniki i liczby co w grze (BraxChampionsExplorer); dotyk i menu dokłada BraxTouchControls
    static Vector3 W(float x, float y, float z) => new Vector3(BraxChampionsD2.G1CentreX + x, y, BraxChampionsD2.G1CentreZ + z) * K;
    static void Gracz(List<string> punkty)
    {
        var rig = new GameObject("Miasto Mistrzow | Brax exploration rig"); var player = new GameObject("BraxhornPlayer"); player.transform.SetParent(rig.transform, false); player.layer = 8;
        var body = player.AddComponent<CharacterController>(); body.height = 2.25f; body.radius = .35f; body.center = new Vector3(0, 1.125f, 0); body.stepOffset = .36f; body.slopeLimit = 48; body.skinWidth = .035f;
        var hero = BraxChampionsBrax.Create(player.transform, body); var ruchy = hero.GetComponentInChildren<Animation>(true); if (!ruchy) throw new InvalidDataException("Brax bez animacji");
        foreach (var sk in hero.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sk.shadowCastingMode = ShadowCastingMode.On;
        var kam = new GameObject("Brax exploration camera") { tag = "MainCamera" }.AddComponent<Camera>(); kam.transform.SetParent(rig.transform, false); kam.fieldOfView = 55; kam.nearClipPlane = .15f; kam.farClipPlane = 1200f; kam.allowHDR = true; kam.allowMSAA = true; kam.clearFlags = CameraClearFlags.Skybox; kam.gameObject.AddComponent<AudioListener>();
        kam.gameObject.AddComponent<BraxClaudeKamera>().daleko = .25f;
        var g = player.AddComponent<BraxGymPlayer>(); g.waterMotion = player.AddComponent<BraxChampionsWater>(); g.visual = hero.transform; g.clips = ruchy; g.body = body; g.view = kam; g.bags = Array.Empty<Transform>(); g.buildId = "galeria-urp"; g.walkOnly = false; g.playFullActionClips = true; g.hideWhenCameraClose = false; g.initialCameraYaw = 180f;
        var swiat = new GameObject("Miasto Mistrzow exploration").AddComponent<BraxCityWorld>(); swiat.transform.SetParent(rig.transform, false); swiat.area = "mistrzowie"; swiat.player = g; g.cityWorld = swiat;
        Physics.SyncTransforms(); var start = Ziemia(W(0f, 3f, 66f)); body.enabled = false; player.transform.position = start + Vector3.up * .04f; body.enabled = true; player.transform.rotation = Quaternion.identity; g.worldSpawn = player.transform.position;
        kam.transform.position = player.transform.position + Vector3.up * 1.65f + Quaternion.Euler(19f, 0f, 0f) * Vector3.back * BraxKameraStandard.Pieszo; kam.transform.LookAt(player.transform.position + Vector3.up * 1.65f);
        // MENU -> TEST -> TELEPORT: miejsca w galerii
        const float p0 = 2.2f, p1 = 8.2f; var l = new List<BraxCityPoint>(); void P(string id, string nazwa, float x, float y, float z) => l.Add(new BraxCityPoint { id = id, label = nazwa, position = Ziemia(W(x, y, z)) + Vector3.up * .04f });
        P("g_plac", "PLAC PRZED GALERIĄ", 0, 3f, 72); P("g_wejscie", "WEJŚCIE", 0, p0, 48); P("g_atrium", "ATRIUM", 0, p0, 24); P("g_atrium1", "ATRIUM PIĘTRO", -10.4f, p1, 20); P("g_kino", "KINO", -60, p0, 38); P("g_food", "RESTAURACJE", 0, p0, -30); P("g_pasaz", "PASAŻ WSCHÓD", 18, p0, 34); P("g_pasaz1", "PASAŻ PIĘTRO", 18, p1, -19);
        foreach (string n in new[] { "SOBCZAK MEBLE", "BRAXHORN ELECTRONICS", "MODA NOVA", "TECHNO SPOT", "JUBILER SREBRO", "PERFUMERIA AURA", "KSIĘGARNIA SŁOWO" }) { var f = punkty.Select(q => q.Split('|')).FirstOrDefault(q => q[0] == "S" && q[1] == n); if (f == null) continue; float V(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture); P("g_" + l.Count, n, (V(4) + V(5)) * .5f, f[3] == "0" ? p0 : p1, (V(6) + V(7)) * .5f); }
        swiat.points = l.ToArray(); if (start.y < 0f || start.y > 1.5f * K) throw new InvalidDataException("Brax nie stoi przed wejściem: y=" + start.y); Log("Brax ze sterowaniem z gry, miejsc teleportu " + l.Count);
    }
    static Vector3 Ziemia(Vector3 p) => Physics.Raycast(p, Vector3.down, out var h, 12f * K, ~(1 << 8), QueryTriggerInteraction.Ignore) ? h.point : p;

    // meble i sprzęty, które skrypt wstawia dopiero w grze (inny rozmiar sofy w salonie): z pliku modelu do schowanego obiektu w scenie
    static void Wzory(Transform galeria)
    {
        var schowek = new GameObject("Wzory do wstawiania").transform; schowek.SetParent(galeria, false); schowek.gameObject.SetActive(false); var gotowe = new Dictionary<GameObject, GameObject>();
        foreach (var c in galeria.GetComponentsInChildren<MonoBehaviour>(true).ToArray())
        {
            if (!c) continue; using (var so = new SerializedObject(c))
            {
                var it = so.GetIterator(); bool wejdz = true, zmiana = false; while (it.Next(wejdz))
                {
                    wejdz = it.propertyType != SerializedPropertyType.String; if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script" || !(it.objectReferenceValue is GameObject g) || !EditorUtility.IsPersistent(g)) continue;
                    if (!gotowe.TryGetValue(g, out var n)) { n = (GameObject)PrefabUtility.InstantiatePrefab(g, schowek); if (!n) n = Object.Instantiate(g, schowek); n.name = g.name; gotowe[g] = n; }
                    it.objectReferenceValue = n; zmiana = true;
                }
                if (zmiana) so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        Log("wzory schowane w scenie " + gotowe.Count);
    }

    // materiały i siatki zapisane w skryptach (ekrany, poręcze, meble do kupienia) też mają wskazywać na nowe pliki
    static void Pola(Scene s)
    {
        int n = 0; foreach (var c in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)))
        {
            if (!c || c is BraxCialo || c is BraxTwarz) continue; using (var so = new SerializedObject(c))
            {
                var it = so.GetIterator(); bool wejdz = true, zmiana = false; while (it.Next(wejdz))
                {
                    wejdz = it.propertyType != SerializedPropertyType.String; if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script") continue; var v = it.objectReferenceValue; if (!v) continue;
                    if (v is Material m) { if (!materialy.ContainsValue(m)) { it.objectReferenceValue = Mat(m); zmiana = true; } }
                    else if (v is Mesh q) { var w = Siatka(q); if (w != q) { it.objectReferenceValue = w; zmiana = true; } }
                    else if (v is Texture x) { var w = Obraz(x, "kolor"); if (w && w != x) { it.objectReferenceValue = w; zmiana = true; } }
                }
                if (zmiana) { so.ApplyModifiedPropertiesWithoutUndo(); n++; }
            }
        }
        Log("skrypty z nowymi odwołaniami " + n);
    }
    static readonly string[] ModelePlikow = { ".glb", ".gltf", ".fbx", ".prefab" };

    // ---- materiały i siatki bez plików modeli
    static void Przepnij(Scene s)
    {
        int nr = 0;
        foreach (var r in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).ToArray())
        {
            if (r.GetComponentInParent<BraxTwarz>()) continue;
            var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = Mat(m[i]); r.sharedMaterials = m;
            if (r is SkinnedMeshRenderer sk) sk.sharedMesh = Siatka(sk.sharedMesh); else { var f = r.GetComponent<MeshFilter>(); if (f) f.sharedMesh = Siatka(f.sharedMesh); }
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, (StaticEditorFlags)0);          // bez łączenia siatek: rysuje układ graficzny (GPU Resident Drawer)
            if (++nr % 4000 == 0) { AssetDatabase.SaveAssets(); Log("przepięte " + nr); }
        }
        foreach (var c in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshCollider>(true))) c.sharedMesh = Siatka(c.sharedMesh);
        foreach (var a in s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Animation>(true)))
            foreach (var st in a.Cast<AnimationState>().ToArray())
            {
                if (AssetDatabase.GetAssetPath(st.clip).EndsWith(".anim", StringComparison.Ordinal)) continue; string nazwa = st.name; var k = Object.Instantiate(st.clip); k.name = nazwa; k.legacy = true; k.wrapMode = st.wrapMode;
                AssetDatabase.CreateAsset(k, AssetDatabase.GenerateUniqueAssetPath(Kat + "/Siatki/ruch_" + Czysta(nazwa) + ".anim")); bool glowny_ = a.clip == st.clip; a.RemoveClip(nazwa); a.AddClip(k, nazwa); if (glowny_) a.clip = k;
            }
    }

    static Mesh pojemnik; static int wPojemniku;
    static Mesh Siatka(Mesh m)
    {
        if (!m) return m; string p = AssetDatabase.GetAssetPath(m);
        if (p.EndsWith(".asset", StringComparison.Ordinal) || p.StartsWith("Library/", StringComparison.Ordinal) || p.StartsWith("Resources/", StringComparison.Ordinal)) return m;
        if (siatki.TryGetValue(m, out var n)) return n;
        n = Object.Instantiate(m); n.name = m.name; n.hideFlags = HideFlags.None; skopiowaneSiatki++;
        if (!pojemnik || wPojemniku >= 200) { pojemnik = n; wPojemniku = 0; AssetDatabase.CreateAsset(n, Kat + "/Siatki/modele_" + (skopiowaneSiatki / 200).ToString("000") + ".asset"); } else AssetDatabase.AddObjectToAsset(n, pojemnik);
        wPojemniku++; siatki[m] = n; return n;
    }

    static Material Mat(Material m)
    {
        if (!m) return m; if (materialy.TryGetValue(m, out var n)) return n;
        string sh = m.shader ? m.shader.name : "";
        if (sh == "Braxhorn/SufitLED") { n = new Material(m); foreach (var t in new[] { "_Niebo", "_Gwiazdy", "_Maski", "_Ryby" }) if (m.HasProperty(t)) n.SetTexture(t, Obraz(m.GetTexture(t), "kolor")); }
        else
        {
            var z = m;
            if (sh != BraxCityMaterials.ShaderName && sh != glowny.name && m.HasProperty("baseColorFactor") && m.HasProperty("roughnessFactor")) try { z = BraxCityMaterials.Imported(m); } catch (Exception e) { Log("glTF " + m.name + ": " + e.Message); z = m; }
            string zs = z.shader ? z.shader.name : "";
            if (zs == BraxCityMaterials.ShaderName || zs == glowny.name) { n = new Material(z) { shader = glowny }; n.SetFloat("_SkyGlass", z.IsKeywordEnabled("_SKY_GLASS") ? 1f : 0f); }
            else { n = Prosty(z); nieznane[zs] = nieznane.TryGetValue(zs, out int ile) ? ile + 1 : 1; }
            n.renderQueue = z.renderQueue;
            n.SetTexture("_MainTex", Obraz(n.GetTexture("_MainTex"), "kolor")); n.SetTexture("_EmissionMap", Obraz(n.GetTexture("_EmissionMap"), "kolor"));
            n.SetTexture("_BumpMap", Obraz(n.GetTexture("_BumpMap"), "normalna")); n.SetTexture("_ARM", Obraz(n.GetTexture("_ARM"), "liniowy")); n.SetTexture("_OcclusionMap", Obraz(n.GetTexture("_OcclusionMap"), "liniowy")); n.SetTexture("_SkyPanorama", null);
        }
        n.name = Czysta(m.name); n.enableInstancing = true; n.shaderKeywords = new string[0];
        AssetDatabase.CreateAsset(n, AssetDatabase.GenerateUniqueAssetPath(Kat + "/Materialy/" + n.name + ".mat")); materialy[m] = n; return n;
    }
    static string Czysta(string s) { var b = new StringBuilder(); foreach (char c in s) b.Append(c < 128 && (char.IsLetterOrDigit(c) || c == '_' || c == '-') ? c : '_'); return b.Length > 60 ? b.ToString(0, 60) : b.Length == 0 ? "material" : b.ToString(); }

    // Standard, liście, lustra, Brax i reszta: kolor, obraz, wypukłość, wycięcie
    static Material Prosty(Material m)
    {
        var n = new Material(glowny); Texture T(params string[] p) { foreach (var q in p) if (m.HasProperty(q)) { var t = m.GetTexture(q); if (t) return t; } return null; } float V(string p, float d) => m.HasProperty(p) ? m.GetFloat(p) : d;
        n.SetTexture("_MainTex", T("_MainTex", "_BaseMap", "_Albedo", "baseColorTexture")); if (m.HasProperty("_Color")) n.SetColor("_Color", m.GetColor("_Color")); else if (m.HasProperty("_BaseColor")) n.SetColor("_Color", m.GetColor("_BaseColor"));
        if (m.HasProperty("_MainTex")) { n.SetTextureScale("_MainTex", m.GetTextureScale("_MainTex")); n.SetTextureOffset("_MainTex", m.GetTextureOffset("_MainTex")); foreach (var q in new[] { "_BumpMap", "_ARM" }) { n.SetTextureScale(q, m.GetTextureScale("_MainTex")); n.SetTextureOffset(q, m.GetTextureOffset("_MainTex")); } }
        var nor = T("_BumpMap", "_NormalMap"); if (nor) { n.SetTexture("_BumpMap", nor); n.SetFloat("_NormalEncoding", AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(nor)) is TextureImporter i && i.textureType == TextureImporterType.NormalMap ? 1f : 0f); n.SetFloat("_BumpScale", V("_BumpScale", 1f)); }
        string s = m.shader ? m.shader.name : ""; bool brax = s == "Braxhorn/HeroPremium";
        // Brax tak, jak go właściciel zaakceptował (BraxPostacGlobalna): matowy, bez metalu, wypukłość 1,3
        if (brax) { n.SetTexture("_OcclusionMap", T("_Orm")); n.SetFloat("_UseARMForAO", 0f); n.SetFloat("_OcclusionStrength", .8f); n.SetFloat("_Roughness", 1f); n.SetFloat("_Metallic", 0f); n.SetFloat("_BumpScale", 1.3f); }
        else if (s.IndexOf("Mirror", StringComparison.OrdinalIgnoreCase) >= 0) { n.SetColor("_Color", new Color(.86f, .88f, .90f)); n.SetTexture("_MainTex", null); n.SetFloat("_Roughness", .06f); n.SetFloat("_Metallic", 1f); }
        else { n.SetFloat("_Roughness", Mathf.Clamp01(m.HasProperty("_Roughness") ? m.GetFloat("_Roughness") : 1f - V("_Glossiness", V("_Smoothness", .2f)))); n.SetFloat("_Metallic", V("_Metallic", 0f)); if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor")) { n.SetColor("_EmissionColor", m.GetColor("_EmissionColor")); n.SetTexture("_EmissionMap", T("_EmissionMap")); } }
        n.SetFloat("_VertexTint", 0f);
        bool wycina = m.renderQueue >= 2450 && m.renderQueue < 3000 || m.IsKeywordEnabled("_ALPHATEST_ON") || s.IndexOf("Leaves", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("Flora", StringComparison.OrdinalIgnoreCase) >= 0;
        if (wycina) { n.SetFloat("_AlphaClip", 1f); n.SetFloat("_Cutoff", Mathf.Clamp(V("_Cutoff", .4f), .05f, .9f)); n.SetFloat("_Cull", 0f); }
        else if (m.renderQueue >= 3000) { n.SetFloat("_Transparent", 1f); n.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); n.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); n.SetFloat("_ZWrite", 0f); }
        return n;
    }

    // obraz z pliku zostaje plikiem; obraz zaszyty w modelu .glb wychodzi z niego bajt w bajt (tak samo robi BraxChampionsTeksturyGlb w grze).
    // Unity na GitHubie działa bez karty graficznej, więc nic tu nie jest przerysowywane.
    static readonly string[] Pliki = { ".png", ".jpg", ".jpeg", ".tga", ".tif", ".tiff", ".exr", ".hdr", ".psd", ".bmp", ".asset" };
    static readonly SortedDictionary<string, int> zostaje = new SortedDictionary<string, int>();
    static Texture Obraz(Texture t, string rola)
    {
        if (!t) return null; string p = AssetDatabase.GetAssetPath(t);
        if (p.StartsWith("Library/", StringComparison.Ordinal) || p.StartsWith("Resources/", StringComparison.Ordinal) || t is RenderTexture) return null;        // białe domyślne i ekrany rysowane w grze
        if (Pliki.Contains(Path.GetExtension(p).ToLowerInvariant())) return t;
        string klucz = (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(t, out string g, out long id) ? g + ":" + id : "i" + t.GetInstanceID()) + rola; if (obrazy.TryGetValue(klucz, out var jest)) return jest;
        byte[] b = null; string roz = "png"; if (p.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)) b = ZModelu(p, t.name, out roz); else if (p.Length == 0 && t is Texture2D t2 && t2.isReadable) b = t2.EncodeToPNG();
        if (b == null)
        {
            if (p.Length == 0) throw new InvalidDataException("obraz bez pliku: " + t.name);
            zostaje[p] = zostaje.TryGetValue(p, out int ile) ? ile + 1 : 1; return t;                 // nic nie znika: obraz zostaje w swoim modelu, a model jedzie do małego projektu
        }
        string plik = Kat + "/Obrazy/" + Czysta(t.name) + "_" + Hash128.Compute(klucz).ToString().Substring(0, 10) + "." + roz; File.WriteAllBytes(plik, b); AssetDatabase.ImportAsset(plik, ImportAssetOptions.ForceSynchronousImport);
        if (!(AssetImporter.GetAtPath(plik) is TextureImporter i)) throw new IOException("obraz niezapisany: " + plik);
        i.sRGBTexture = rola == "kolor"; i.mipmapEnabled = true; i.isReadable = false; i.anisoLevel = Mathf.Max(4, t.anisoLevel); i.wrapModeU = t.wrapModeU; i.wrapModeV = t.wrapModeV; i.maxTextureSize = 2048;
        i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = rola == "normalna" ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6, compressionQuality = 50 }); i.SaveAndReimport();
        var n = AssetDatabase.LoadAssetAtPath<Texture2D>(plik); if (!n) throw new IOException("obraz niezapisany: " + plik); upieczone++; obrazy[klucz] = n; return n;
    }

    [Serializable] sealed class GObraz { public string name; public string uri; public int bufferView; }
    [Serializable] sealed class GKawalek { public int buffer; public int byteOffset; public int byteLength; }
    [Serializable] sealed class GPlik { public GObraz[] images; public GKawalek[] bufferViews; }
    static readonly Dictionary<string, Dictionary<string, (long od, int ile, string roz)>> modele = new Dictionary<string, Dictionary<string, (long, int, string)>>();
    static byte[] Czytaj(FileStream f, long od, int ile) { var b = new byte[ile]; f.Seek(od, SeekOrigin.Begin); int n = 0; while (n < ile) { int k = f.Read(b, n, ile - n); if (k <= 0) throw new EndOfStreamException(f.Name); n += k; } return b; }
    static byte[] ZModelu(string p, string nazwa, out string roz)
    {
        roz = "png"; using var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (!modele.TryGetValue(p, out var spis))
        {
            modele[p] = spis = new Dictionary<string, (long, int, string)>(); if (f.Length < 28) return null; var h = Czytaj(f, 0, 20); int dl = BitConverter.ToInt32(h, 12); if (BitConverter.ToUInt32(h, 0) != 0x46546C67u || BitConverter.ToUInt32(h, 16) != 0x4E4F534Au || dl <= 0 || 28L + dl > f.Length) return null;
            var r = JsonUtility.FromJson<GPlik>(Encoding.UTF8.GetString(Czytaj(f, 20, dl))); if (BitConverter.ToUInt32(Czytaj(f, 20L + dl, 8), 4) != 0x004E4942u || r?.images == null || r.bufferViews == null) return null; long bin = 28L + dl;
            for (int i = 0; i < r.images.Length; i++)
            {
                var o = r.images[i]; string n = string.IsNullOrEmpty(o.name) ? "image_" + i : o.name; if (spis.ContainsKey(n)) { spis[n] = (0, 0, ""); continue; }          // dwa obrazy o tej samej nazwie: nie zgaduję
                spis[n] = (0, 0, ""); if (!string.IsNullOrEmpty(o.uri) || o.bufferView < 0 || o.bufferView >= r.bufferViews.Length) continue; var v = r.bufferViews[o.bufferView]; if (v.buffer != 0 || v.byteLength < 9 || v.byteOffset < 0 || bin + v.byteOffset + v.byteLength > f.Length) continue;
                var c = Czytaj(f, bin + v.byteOffset, 4); bool png = c[0] == 0x89 && c[1] == 0x50 && c[2] == 0x4E && c[3] == 0x47, jpg = c[0] == 0xFF && c[1] == 0xD8 && c[2] == 0xFF; if (png || jpg) spis[n] = (bin + v.byteOffset, v.byteLength, png ? "png" : "jpg");
            }
        }
        if (!spis.TryGetValue(nazwa, out var w) || w.ile == 0) return null; roz = w.roz; return Czytaj(f, w.od, w.ile);
    }

    static void Niebo()
    {
        string p = BraxChampionsSky.Source; var t = AssetDatabase.LoadAssetAtPath<Texture>(p); if (!t) { Log("brak panoramy nieba " + p); return; }
        var m = new Material(Shader.Find("Skybox/Panoramic")) { name = "Niebo" }; m.SetTexture("_MainTex", t); AssetDatabase.CreateAsset(m, Kat + "/Materialy/Niebo.mat"); RenderSettings.skybox = m;
    }

    // ---- co ma pojechać do małego projektu
    static void Lista()
    {
        var pliki = new SortedSet<string>(AssetDatabase.GetDependencies(Scena, true).Where(p => p.StartsWith("Assets/", StringComparison.Ordinal)), StringComparer.Ordinal);
        foreach (var f in Directory.GetFiles(Kat, "*", SearchOption.AllDirectories)) if (!f.EndsWith(".meta", StringComparison.Ordinal)) pliki.Add(f.Replace('\\', '/'));
        foreach (var f in Directory.GetFiles(Kat, "*.mat", SearchOption.AllDirectories)) foreach (var q in AssetDatabase.GetDependencies(f.Replace('\\', '/'), true)) if (q.StartsWith("Assets/", StringComparison.Ordinal)) pliki.Add(q);
        foreach (var f in Directory.GetFiles("Assets/Proba/ObsadaZrodlo", "ruchy2.bytes", SearchOption.AllDirectories)) pliki.Add(f.Replace('\\', '/'));
        var obce = pliki.Where(p => ModelePlikow.Contains(Path.GetExtension(p).ToLowerInvariant())).ToArray();
        if (obce.Length > 0) Log("pliki modeli, które jadą razem ze sceną " + obce.Length + ": " + string.Join(", ", obce.Take(40)));
        File.WriteAllLines(Spis, pliki); long b = pliki.Where(File.Exists).Sum(p => new FileInfo(p).Length); Log("plików do małego projektu " + pliki.Count + ", " + (b >> 20) + " MB");
    }
}

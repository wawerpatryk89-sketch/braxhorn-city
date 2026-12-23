using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// OBÓZ — nowy wygląd zrobiony i obejrzany w Blenderze (właściciel, 21–22.12.2026) przeniesiony do gry.
// Paczki Assets/Oboz/Premium/<miejsce>.bytes robi unity-tools/oboz/blender/gra/eksport.py: gotowe siatki z wypalonym
// cieniem otoczenia i światłem lamp. Stare bryły tylko przestają być rysowane — ich kolizje, kotwice, miejsca siedzenia,
// drzwi i cała rozgrywka zostają bez zmian. Części ruchome (drzwi, skrzydło bramy) jadą za starym obiektem.
public static class BraxObozPremium
{
    const string Folder = "Assets/Oboz/Premium/", Obrazy = "Assets/Source/Prywatne/Oboz/OwnerAssets/Premium/", Wynik = BraxObozCharacters.Generated + "/Premium/";
    public const string Korzen = "OBÓZ PREMIUM · wygląd z Blendera";
    [Serializable] sealed class Naglowek { public string miejsce; public float K; public int krok; public Czesc[] czesci; public Stare[] ukryj; public Stare[] napisy; public string[] ruchome; public Kopia[] kopie; public Pudlo[] kolizje; }
    [Serializable] sealed class Czesc { public string rodzina; public int klasa, ruch; public float[] srodek; public int nv, ni; public bool i32; public int od; }
    [Serializable] sealed class Stare { public string p; public float[] s, r; }
    [Serializable] sealed class Ruch { public string p; public float[] s, d; }
    [Serializable] sealed class Kopia { public int nr; public float[] srodek, cel; public float yaw; }
    [Serializable] sealed class Pudlo { public string nazwa; public float[] s, r; public float yaw; }
    sealed class Cel { public Renderer r; public Vector3 s; public bool uzyty; }

    static readonly Dictionary<string, Material> materialy = new Dictionary<string, Material>();
    static Material tartan;
    static float M(float[] a, int i) => a != null && a.Length > i ? a[i] : 0f;
    static Vector3 W(float[] a) => new Vector3(M(a, 0), M(a, 1), M(a, 2));
    static string Sciezka(Transform t) { string p = t.name; for (t = t.parent; t; t = t.parent) p = t.name + "/" + p; return p; }

    public static void Zastosuj(Transform root)
    {
        var stary = root.Find(Korzen); if (stary) Object.DestroyImmediate(stary.gameObject);
        var paczki = Directory.Exists(Folder) ? Directory.GetFiles(Folder, "*.bytes").OrderBy(x => x, StringComparer.Ordinal).ToArray() : new string[0];
        if (paczki.Length == 0) { Debug.LogWarning("OBOZ_PREMIUM brak paczek wyglądu"); return; }
        Directory.CreateDirectory(Wynik); materialy.Clear(); var doUkryciaStare = new List<Renderer>();
        // Napisy dawnej tablicy 100 m (61, −70): sama tablica stoi w nowym miejscu ze swoimi literami.
        foreach (var t in root.GetComponentsInChildren<TextMesh>(true)) if (t.name == "Napis · BIEŻNIA" || t.name == "Napis · 100 M") doUkryciaStare.Add(t.GetComponent<Renderer>());
        var baza = new GameObject(Korzen).transform; baza.SetParent(root, false); baza.position = Vector3.zero; baza.rotation = Quaternion.identity;
        var s0 = root.lossyScale; baza.localScale = new Vector3(1f / s0.x, 1f / s0.y, 1f / s0.z);
        var spis = Spis(root, baza);
        var teksty = root.GetComponentsInChildren<TextMesh>(true).Where(t => t).ToArray();
        tartan = root.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Tartan — 100 m", StringComparison.Ordinal)).Select(r => r.sharedMaterial).FirstOrDefault();
        var doUkrycia = new List<Renderer>(doUkryciaStare);
        int trojkaty = 0, renderery = 0, ukryte = 0, brak = 0, napisy = 0; var raport = new StringBuilder();
        foreach (var plik in paczki)
        {
            var h = Odczytaj(plik, out var d, out int b0);
            var grupa = new GameObject(h.miejsce).transform; grupa.SetParent(baza, false);
            // Najpierw dopasowanie starych obiektów (położenia sprzed przesunięć).
            var chowane = new List<Renderer>(); var nietrafione = new List<Stare>(); int zgubione = 0;
            foreach (var st in h.ukryj ?? new Stare[0])
            {
                var r = Znajdz(spis, st.p, W(st.s), .75f); if (r) chowane.Add(r); else nietrafione.Add(st);
            }
            // Rzecz przestawiona w kodzie od czasu eksportu (prosta 100 m, tablica): ta sama ścieżka i ta sama liczba sztuk — to te same bryły.
            foreach (var g in nietrafione.GroupBy(x => x.p))
            {
                var wolne = spis.TryGetValue(g.Key, out var l) ? l.Where(x => !x.uzyty && x.r).ToArray() : new Cel[0];
                if (wolne.Length == g.Count()) { foreach (var w in wolne) { w.uzyty = true; chowane.Add(w.r); } raport.Append("\n  po ścieżce: ").Append(h.miejsce).Append(" · ").Append(g.Key); continue; }
                zgubione += g.Count(); raport.Append("\n  brak: ").Append(h.miejsce).Append(" · ").Append(g.Key).Append(" ×").Append(g.Count()).Append(" wolnych=").Append(wolne.Length);
            }
            foreach (var kop in h.kopie ?? new Kopia[0])
                foreach (var st in h.ukryj ?? new Stare[0])
                {
                    if (!st.p.Contains("/Domek 3/")) continue;
                    var cel = Quaternion.Euler(0, kop.yaw, 0) * (W(st.s) - W(kop.srodek)) + W(kop.cel);
                    var r = Znajdz(spis, st.p.Replace("Domek 3", "Domek " + kop.nr), cel, 1.1f); if (r) chowane.Add(r); else zgubione++;
                }
            var ruchome = h.ruchome ?? new string[0]; var podpiete = new List<string>();
            var gotowe = new List<(Czesc c, GameObject go)>(); Mesh kontener = null;
            string asset = Wynik + h.miejsce + ".asset"; if (File.Exists(asset)) AssetDatabase.DeleteAsset(asset);
            for (int i = 0; i < h.czesci.Length; i++)
            {
                var c = h.czesci[i]; var mat = Material(c.rodzina); if (!mat) continue;
                var mesh = Siatka(d, b0, h.krok, c, h.miejsce + " · " + c.rodzina + " " + i);
                if (!kontener) { AssetDatabase.CreateAsset(mesh, asset); kontener = mesh; } else AssetDatabase.AddObjectToAsset(mesh, kontener);
                var go = Obiekt(grupa, mesh, mat, c, W(c.srodek)); trojkaty += c.ni / 3; renderery++; gotowe.Add((c, go));
                if (c.ruch >= 0 && c.ruch < ruchome.Length)
                {
                    var os = Ruchoma(spis, ruchome[c.ruch], W(c.srodek)); podpiete.Add(os ? os.name : "BRAK " + ruchome[c.ruch]);
                    if (os) go.transform.SetParent(os, true);
                }
            }
            foreach (var kop in h.kopie ?? new Kopia[0])
            {
                var dom = new GameObject("Domek " + kop.nr).transform; dom.SetParent(grupa, false); var q = Quaternion.Euler(0, kop.yaw, 0);
                foreach (var (c, go) in gotowe)
                {
                    var k = Object.Instantiate(go, dom); k.name = go.name; k.transform.localScale = Vector3.one; k.transform.SetPositionAndRotation(q * (W(c.srodek) - W(kop.srodek)) + W(kop.cel), q);
                    if (c.ruch >= 0 && c.ruch < ruchome.Length) { var os = Ruchoma(spis, ruchome[c.ruch].Replace("Domek 3", "Domek " + kop.nr), k.transform.position); if (os) k.transform.SetParent(os, true); }
                    trojkaty += c.ni / 3; renderery++;
                }
            }
            foreach (var r in chowane) { doUkrycia.Add(r); ukryte++; }
            foreach (var nap in h.napisy ?? new Stare[0])
            {
                var t = teksty.Where(x => x && Poczatek(x.text) == nap.p).OrderBy(x => (x.transform.position - W(nap.s)).sqrMagnitude).FirstOrDefault();
                // Napis przestawiony w kodzie od czasu eksportu (start 100 m): jedyny taki tekst w obozie to ten sam napis.
                if (t && ((t.transform.position - W(nap.s)).magnitude < .6f || teksty.Count(x => x && Poczatek(x.text) == nap.p) == 1)) { doUkrycia.Add(t.GetComponent<Renderer>()); napisy++; }
                else raport.Append("\n  napis bez pary: ").Append(h.miejsce).Append(" · ").Append(nap.p);
            }
            brak += zgubione; raport.Append("\n  ").Append(h.miejsce).Append(" części=").Append(h.czesci.Length).Append(" ukryte=").Append(chowane.Count).Append(" brak=").Append(zgubione).Append(" ruchome=").Append(string.Join(",", podpiete.Distinct()));
        }
        var widok = baza.gameObject.AddComponent<BraxObozWidokPremium>(); widok.zastapione = doUkrycia.Distinct().ToArray();
        widok.mapaSwiatla = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "mapa_gruntu.png"); widok.mapaZakres = new Vector4(-82f, -160f, 164f, 245f);
        Bejce(root, new HashSet<Renderer>(widok.zastapione), raport);
        // Zastąpione bryły nigdy nie są rysowane, więc nie ciągną do APK i pamięci telefonu swoich tekstur (meble IKEA, szafki 4K, witryna…).
        var pusty = Material("metal"); foreach (var r in doUkrycia.Distinct()) if (r is MeshRenderer && !r.GetComponent<TextMesh>()) r.sharedMaterials = Enumerable.Repeat(pusty, r.sharedMaterials.Length).ToArray();
        // Po policzeniu przejść nowe przeszkody schodzą na warstwę postaci: zatrzymują gracza, a promienie kamery i ćwiczeń działają jak dotąd.
        var pudla = root.Find(Przeszkody_); int kolizje = 0; if (pudla) foreach (Transform t in pudla) { t.gameObject.layer = 8; kolizje++; }
        Debug.Log("OBOZ_PREMIUM kolizje=" + kolizje + " miejsca=" + paczki.Length + " siatki=" + renderery + " trojkaty=" + trojkaty + " ukryte_stare=" + ukryte + " bez_odpowiednika=" + brak + " napisy=" + napisy + " materialy=" + materialy.Count + raport);
    }

    static string Poczatek(string s) { s = (s ?? "").Replace("\n", " "); return s.Length > 24 ? s.Substring(0, 24) : s; }
    const string Przeszkody_ = "OBÓZ PREMIUM · nowe przeszkody";
    // Przed siatką przejść: beczki, sągi drewna, głazy, misy ogniowe i ściany domu kadry — zawodnicy obchodzą je, zamiast przez nie przechodzić.
    public static void Przeszkody(Transform root)
    {
        var stary = root.Find(Przeszkody_); if (stary) Object.DestroyImmediate(stary.gameObject);
        if (!Directory.Exists(Folder)) return;
        var t = new GameObject(Przeszkody_).transform; t.SetParent(root, false); t.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var s = root.lossyScale; t.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z); int n = 0;
        foreach (var plik in Directory.GetFiles(Folder, "*.bytes").OrderBy(x => x, StringComparer.Ordinal))
            foreach (var k in Odczytaj(plik, out _, out _).kolizje ?? new Pudlo[0])
            {
                var g = new GameObject("Kolizja · " + k.nazwa); g.transform.SetParent(t, false); g.transform.SetPositionAndRotation(W(k.s), Quaternion.Euler(0, k.yaw, 0)); g.AddComponent<BoxCollider>().size = W(k.r); n++;
            }
        Physics.SyncTransforms(); Debug.Log("OBOZ_PREMIUM_PRZESZKODY=" + n);
    }
    static Naglowek Odczytaj(string plik, out byte[] d, out int b0)
    {
        using (var fs = File.OpenRead(plik)) using (var gz = new GZipStream(fs, CompressionMode.Decompress)) using (var ms = new MemoryStream()) { gz.CopyTo(ms); d = ms.ToArray(); }
        if (Encoding.ASCII.GetString(d, 0, 4) != "BXP1") throw new InvalidDataException("Paczka wyglądu " + plik);
        int hl = BitConverter.ToInt32(d, 4); b0 = 8 + hl; return JsonUtility.FromJson<Naglowek>(Encoding.UTF8.GetString(d, 8, hl));
    }
    static Renderer Znajdz(Dictionary<string, List<Cel>> spis, string p, Vector3 s, float promien)
    {
        if (!spis.TryGetValue(p, out var l)) return null;
        var c = l.Where(x => !x.uzyty && x.r).OrderBy(x => (x.s - s).sqrMagnitude).FirstOrDefault();
        if (c == null || (c.s - s).magnitude > promien) return null;
        c.uzyty = true; return c.r;
    }
    // Część ruchoma: przodek najbliższej starej bryły, którego nazwa pasuje do wzorca (np. DoorPivot, Skrzydło bramy).
    static Transform Ruchoma(Dictionary<string, List<Cel>> spis, string wzorzec, Vector3 miejsce)
    {
        var segment = wzorzec.Split('/').Last();
        foreach (var r in spis.Where(x => x.Key.Contains(wzorzec)).SelectMany(x => x.Value).Where(x => x.r).OrderBy(x => (x.s - miejsce).sqrMagnitude).Select(x => x.r))
        {
            Transform w = null; for (var t = r.transform; t; t = t.parent) if (t.name.StartsWith(segment, StringComparison.Ordinal)) w = t;
            if (w) return w;
        }
        return null;
    }
    [Serializable] sealed class Przesuw { public Ruch[] przesun; public Ruch puchar, podpis; }
    // Przed siatką przejść: latarnie, drzewa, puchar i zastawa stają tam, gdzie po przeglądzie w Blenderze (razem ze światłem i kolizją).
    public static void Przesuniecia(Transform root)
    {
        string p = Folder + "przesuniecia.json"; if (!File.Exists(p)) return;
        var spis = Spis(root, null); var raport = new StringBuilder(); var dane = JsonUtility.FromJson<Przesuw>(File.ReadAllText(p)); Przesun(spis, dane.przesun, raport);
        // Puchar: ten sam model właściciela, większy (1,45×) i na wyższym postumencie — środek i spód z Blendera.
        var puchar = dane.puchar != null && dane.puchar.s != null ? root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith(dane.puchar.p, StringComparison.Ordinal)) : null;
        if (puchar)
        {
            var rr = puchar.GetComponentsInChildren<Renderer>(true); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds);
            puchar.localScale *= W(dane.puchar.d).y / Mathf.Max(.01f, b.size.y); b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds);
            var s = W(dane.puchar.s); puchar.position += new Vector3(s.x - b.center.x, s.y - b.min.y, s.z - b.center.z); raport.Append(" puchar=").Append(b.size.ToString("F2"));
        }
        // Podpis zwycięzcy zmienia się w grze, więc zostaje tekstem — tylko na nowej tabliczce postumentu.
        var podpis = dane.podpis != null ? root.GetComponentsInChildren<TextMesh>(true).FirstOrDefault(t => t.name == dane.podpis.p) : null; if (podpis) podpis.transform.position += W(dane.podpis.d);
        Debug.Log("OBOZ_PREMIUM_POLOZENIA" + raport);
    }
    // Części domków, które zostają, i słupy lamp dostają bejcę z zaakceptowanego wyglądu (domek_zewnatrz.py): miodowe bale, ciemna
    // konstrukcja, antracytowa blacha, zielone drzwi. Tekstury zostają te same — zmienia się tylko odcień kopii materiału.
    static void Bejce(Transform root, HashSet<Renderer> schowane, StringBuilder raport)
    {
        var kopie = new Dictionary<string, Material>(StringComparer.Ordinal); int n = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (schowane.Contains(r) || r.GetComponent<TextMesh>()) continue;
            string p = Sciezka(r.transform); int d = p.IndexOf("/Domek ", StringComparison.Ordinal); bool slup = r.name == "Podparty słup z drewna", plot = p.Contains("/Ogrodzenie całego obozu/") && r.name.EndsWith("Obóz / wood", StringComparison.Ordinal) || p.EndsWith("/Skrzydło furtki/Furtka", StringComparison.Ordinal);
            if (!slup && !plot && (d < 0 || p.Contains("mural") || p.Contains("Kolekcja") || p.Contains("ręcznik") || p.Contains(Korzen))) continue;
            Color b; string id;
            if (slup || r.name.Contains("bark_brown")) { b = new Color(.62f, .42f, .27f); id = "miod"; }
            else if (plot) { b = new Color(.82f, .56f, .37f); id = "plot"; }
            else if (r.name == "Skrzydło drewniane") { b = new Color(.13f, .24f, .15f); id = "drzwi"; }
            else if (p.Contains("Futryna") && r.name.EndsWith("wood", StringComparison.Ordinal)) { b = new Color(.20f, .17f, .15f); id = "futryna"; }
            else if (r.name.EndsWith("Obóz / wood", StringComparison.Ordinal)) { b = new Color(.33f, .27f, .23f); id = "ciemna"; }
            else if (r.name.EndsWith("Obóz / metal", StringComparison.Ordinal)) { b = new Color(.20f, .23f, .22f); id = "antracyt"; }
            else if (r.name.EndsWith("· floor", StringComparison.Ordinal) || r.name == "Stopień wejścia") { b = new Color(.42f, .32f, .24f); id = "ganek"; }
            else continue;
            var m = r.sharedMaterials;
            for (int i = 0; i < m.Length; i++)
            {
                if (!m[i]) continue; string klucz = id + "-" + m[i].name.Replace('/', '_').Replace(' ', '_');
                if (!kopie.TryGetValue(klucz, out var k))
                {
                    k = new Material(m[i]) { name = m[i].name + " · " + id };
                    if (k.HasProperty("_Bejca")) k.SetColor("_Bejca", b.gamma);
                    else if (k.HasProperty("_Color")) { var c = k.GetColor("_Color").linear; k.SetColor("_Color", new Color(c.r * b.r, c.g * b.g, c.b * b.b, c.a).gamma); }
                    string plik = Wynik + "bejca-" + kopie.Count.ToString("D2") + ".mat"; AssetDatabase.DeleteAsset(plik); AssetDatabase.CreateAsset(k, plik); kopie[klucz] = k;
                }
                m[i] = k;
            }
            r.sharedMaterials = m; n++;
        }
        raport.Append("\n  bejce: bryły=").Append(n).Append(" materiały=").Append(string.Join(", ", kopie.Keys));
    }
    static Dictionary<string, List<Cel>> Spis(Transform root, Transform bez)
    {
        var spis = new Dictionary<string, List<Cel>>(StringComparer.Ordinal);
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (bez && r.transform.IsChildOf(bez)) continue;
            string p = Sciezka(r.transform); if (!spis.TryGetValue(p, out var l)) spis[p] = l = new List<Cel>();
            l.Add(new Cel { r = r, s = r.bounds.center });
        }
        return spis;
    }
    static readonly string[] Calosci = { "Drewniany słup światła dojścia", "fir_tree_01", "ORYGINAŁ BRAXHORN CAMP Trophy", "BRAXHORN TRAINING CAMP", "Właściciel / oryginalny" };
    static void Przesun(Dictionary<string, List<Cel>> spis, Ruch[] lista, StringBuilder raport)
    {
        var zrobione = new HashSet<Transform>(); int n = 0, brak = 0;
        foreach (var r in lista ?? new Ruch[0])
        {
            if (!spis.TryGetValue(r.p, out var l)) { brak++; continue; }
            var c = l.Where(x => x.r).OrderBy(x => (x.s - W(r.s)).sqrMagnitude).First(); if ((c.s - W(r.s)).magnitude > .75f) { brak++; continue; }
            var t = c.r.transform; for (var q = t; q; q = q.parent) if (Calosci.Any(z => q.name.StartsWith(z, StringComparison.Ordinal))) t = q;
            if (!zrobione.Add(t)) continue;
            t.position += W(r.d); n++;
        }
        if (n + brak > 0) raport.Append("\n  przesunięte=").Append(n).Append(" bez_odpowiednika=").Append(brak);
    }
    static Mesh Siatka(byte[] d, int b0, int krok, Czesc c, string nazwa)
    {
        var m = new Mesh { name = nazwa };
        m.SetVertexBufferParams(c.nv, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4));
        if (m.GetVertexBufferStride(0) != krok) throw new InvalidDataException("Krok wierzchołka " + krok);
        int a = b0 + c.od, vb = c.nv * krok, ib = c.ni * (c.i32 ? 4 : 2);
        m.SetVertexBufferData(d, a, 0, vb); m.SetIndexBufferParams(c.ni, c.i32 ? IndexFormat.UInt32 : IndexFormat.UInt16); m.SetIndexBufferData(d, a + vb, 0, ib);
        m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, c.ni)); m.RecalculateBounds(); m.UploadMeshData(false); return m;
    }
    static GameObject Obiekt(Transform rodzic, Mesh mesh, Material mat, Czesc c, Vector3 s)
    {
        var go = new GameObject(mesh.name); go.transform.SetParent(rodzic, false); go.transform.position = s;
        go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        bool ogien = c.rodzina == "ogien"; r.shadowCastingMode = ogien || c.klasa == 0 || c.klasa == 3 ? ShadowCastingMode.Off : ShadowCastingMode.On; r.receiveShadows = !ogien;
        r.lightProbeUsage = LightProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        // Drobiazgi znikają z daleka: małe po 34 m, średnie po 85 m, środki budynków po 62 m (jednostki świata, pole widzenia 60°).
        float zasieg = c.klasa == 0 ? 34f : c.klasa == 1 ? 85f : c.klasa == 3 ? 62f : 0f;
        if (zasieg > 0f)
        {
            var g = go.AddComponent<LODGroup>(); float bok = Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.y, mesh.bounds.size.z); zasieg += bok * .5f;
            g.SetLODs(new[] { new LOD(Mathf.Clamp(bok / (2f * zasieg * .57735f), .004f, .95f), new Renderer[] { r }) }); g.RecalculateBounds();
        }
        return go;
    }
    static Material Material(string rodzina)
    {
        if (materialy.TryGetValue(rodzina, out var m)) return m;
        if (rodzina == "zwir") return materialy[rodzina] = null; // podbudowę buduje kod gry
        if (rodzina == "tartan") return materialy[rodzina] = tartan; // dołożone końce prostej 100 m: ten sam materiał właściciela co bieżnia
        bool obraz = rodzina.StartsWith("grafika:", StringComparison.Ordinal), ogien = rodzina == "ogien";
        var sh = Shader.Find(ogien ? "Braxhorn/ObozOgien" : "Braxhorn/ObozPremium"); if (!sh) throw new InvalidOperationException("Brak shadera wyglądu obozu");
        string nazwa = obraz ? "obraz-" + Path.GetFileNameWithoutExtension(rodzina.Substring(8)) : rodzina;
        m = new Material(sh) { name = "Premium · " + nazwa };
        if (!ogien)
        {
            bool linia = rodzina == "linia"; if (linia) m.SetFloat("_Odsuniecie", -1f); // farba na bieżni: ta sama powierzchnia co metal, bliżej w głębi — bez migotania z daleka
            string kafel = linia ? "metal" : rodzina, k = obraz ? Obrazy + rodzina.Substring(8) : Folder + "kafle/" + kafel + "_k.jpg", n = Folder + "kafle/" + kafel + "_n.jpg";
            if (obraz && !File.Exists(k)) { BraxBuildQuality.Warn("OBOZ_PREMIUM brak obrazu " + Path.GetFileName(k) + " — zostaje gładki kolor"); m.SetFloat("_Obraz", 0); }
            else { m.SetTexture("_MainTex", Tekstura(k, false, obraz)); m.SetFloat("_Obraz", obraz ? 1 : 0); }
            if (File.Exists(n)) { m.SetTexture("_BumpMap", Tekstura(n, true, false)); m.SetFloat("_Faktura", 1f); }
        }
        string p = Wynik + "mat-" + nazwa + ".mat"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return materialy[rodzina] = m;
    }
    static Texture2D Tekstura(string p, bool normalna, bool obraz)
    {
        if (!(AssetImporter.GetAtPath(p) is TextureImporter i)) throw new FileNotFoundException("Wygląd obozu: " + p);
        i.textureType = normalna ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = !normalna; i.mipmapEnabled = true; i.streamingMipmaps = false; i.isReadable = false;
        i.alphaSource = TextureImporterAlphaSource.None; i.npotScale = TextureImporterNPOTScale.ToNearest; i.anisoLevel = 4; i.wrapMode = TextureWrapMode.Repeat; i.filterMode = FilterMode.Trilinear; i.maxTextureSize = 2048; i.textureCompression = TextureImporterCompression.Compressed;
        i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = obraz || normalna ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6, compressionQuality = 50 });
        i.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
}

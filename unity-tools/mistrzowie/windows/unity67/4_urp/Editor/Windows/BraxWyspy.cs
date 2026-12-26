// WYSPY DALEJ W MORZE (właściciel 25.12, 22:20 i 26.12, 05:01–05:04; punkty 70, 92 i 165): „na pieszo mogę dojść na tę wyspę”, „te wyspy trzeba dać daleko”.
// Przesuwa obie wyspy z całą zawartością, zapisane przy nich punkty w skryptach, wycięcie w dalekim morzu, dno i strefy pływania. Działa w scenie w Unity, nie w grze.
// Cel jest podany wprost, więc drugie uruchomienie niczego nie zmieni. Przed zapisem kopia sceny idzie do BRAXHORN\Kopie.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BraxWyspy
{
    const string M = "MIASTO MISTRZÓW/", Scena = "Mistrzowie_Explore"; static float K => BraxClaudeOsiedle.K;
    // środki wysp na planie (metry)
    static readonly Vector2 Isola = new Vector2(150f, -950f), Willa = new Vector2(1000f, -1400f);
    static readonly StringBuilder dz = new StringBuilder(); static void Pisz(string s) => dz.AppendLine(s);

    [MenuItem(M + "10. Wyspy dalej w morze", false, 10)] static void Menu() => Debug.Log(Przenies(true));
    public static string Sciezka(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

    public static Scene Otworz()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).name == Scena) return SceneManager.GetSceneAt(i);
        var p = AssetDatabase.FindAssets(Scena + " t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(q => Path.GetFileNameWithoutExtension(q) == Scena); return EditorSceneManager.OpenScene(p, OpenSceneMode.Single);
    }
    public static string Kopia(Scene s)
    {
        var kat = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Kopie")); Directory.CreateDirectory(kat); var c = Path.Combine(kat, s.name + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity"); File.Copy(Path.GetFullPath(s.path), c); return c;
    }
    static Bounds Obrys(Transform t) { var b = new Bounds(); bool j = false; foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!j) { b = r.bounds; j = true; } else b.Encapsulate(r.bounds); } return b; }
    static bool W(Rect r, float x, float z) => x > r.xMin && x < r.xMax && z > r.yMin && z < r.yMax;
    static List<Transform> Wszystkie(Scene s) => s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();

    public static string Przenies(bool zapisz)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop";
        dz.Clear(); var s = Otworz(); var wsz = Wszystkie(s);
        var isola = wsz.FirstOrDefault(t => t.name.StartsWith("ISOLA D")); var willa = wsz.FirstOrDefault(t => t.name.StartsWith("WILLA 2 | działka")); if (!isola || !willa) return "nie widzę wysp";
        var woda = willa.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.StartsWith("WILLA 2 | morze wokół")); if (!woda) return "nie widzę wody wokół willi";
        var bi = Obrys(isola); var bw = woda.bounds; var di = new Vector3(Isola.x * K - isola.position.x, 0f, Isola.y * K - isola.position.z); var dw = new Vector3(Willa.x * K - bw.center.x, 0f, Willa.y * K - bw.center.z);
        var ri = Rect.MinMaxRect(bi.min.x - 12f, bi.min.z - 12f, bi.max.x + 12f, bi.max.z + 12f); var rw = Rect.MinMaxRect(bw.min.x, bw.min.z, bw.max.x, bw.max.z);
        Pisz("Isola " + isola.position.ToString("F0") + " obrys " + ri + " przesunięcie " + di.ToString("F0")); Pisz("Willa 2 " + bw.center.ToString("F0") + " obrys " + rw + " przesunięcie " + dw.ToString("F0")); if (di.magnitude < 3f && dw.magnitude < 3f) return "wyspy już są na miejscu";
        string kopia = zapisz ? Kopia(s) : "próba, bez zapisu";

        // rzeczy leżące przy wyspach poza ich grupami: idą razem z nimi, chyba że to coś wielkiego (morze, miasto)
        var luz = new List<(Transform t, Vector3 d)>(); void Luzne(Rect r, Transform wyspa, Vector3 d)
        {
            foreach (var t in wsz) { if (t == wyspa || t.IsChildOf(wyspa) || wyspa.IsChildOf(t) || !W(r, t.position.x, t.position.z) || t.name.StartsWith("morze | woda") || t.name.StartsWith("lustro morza") || Sciezka(t).Contains("rafa koralowa") || t.GetComponentInParent<BraxSwimmingZone>(true)) continue; var ko = t.GetComponent<Collider>(); if (ko && (ko.bounds.size.x > 200f || ko.bounds.size.z > 200f)) continue; if (luz.Any(q => t.IsChildOf(q.t))) continue; if (t.GetComponents<Component>().Length < 2 && t.childCount == 0) { luz.Add((t, d)); continue; } var o = Obrys(t); if (o.size.x > 200f || o.size.z > 200f || (o.size.sqrMagnitude > 0f && !W(r, o.center.x, o.center.z))) { Pisz("  ZOSTAJE (za duże) " + Sciezka(t) + " " + o.size.ToString("F0")); continue; } if (t.GetComponent<BraxVessel>() || t.GetComponentInParent<BraxVessel>()) { Pisz("  ZOSTAJE (łódź) " + Sciezka(t)); continue; } luz.Add((t, d)); }
        }
        if (di.magnitude > 3f) Luzne(ri, isola, di); if (dw.magnitude > 3f) Luzne(rw, willa, dw); foreach (var q in luz) Pisz("  razem z wyspą: " + Sciezka(q.t) + " " + q.t.position.ToString("F0"));

        // punkty zapisane w skryptach całej sceny
        int punkty = 0; foreach (var g in s.GetRootGameObjects()) foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (!c) continue; var so = new SerializedObject(c); var p = so.GetIterator(); bool zm = false; bool wej = true;
            while (p.Next(wej))
            {
                wej = p.propertyType == SerializedPropertyType.Generic || p.propertyType == SerializedPropertyType.ManagedReference; if (p.isArray && p.propertyType != SerializedPropertyType.String && p.arraySize > 20000) { wej = false; continue; }
                if (p.propertyType == SerializedPropertyType.Vector3) { var v = p.vector3Value; if (di.magnitude > 3f && W(ri, v.x, v.z)) v += di; else if (dw.magnitude > 3f && W(rw, v.x, v.z)) v += dw; else continue; Pisz("  punkt " + c.GetType().Name + "." + p.propertyPath + " na " + c.name + " " + p.vector3Value.ToString("F0") + " → " + v.ToString("F0")); p.vector3Value = v; zm = true; punkty++; }
                else if (p.propertyType == SerializedPropertyType.Bounds) { var v = p.boundsValue; if (di.magnitude > 3f && W(ri, v.center.x, v.center.z)) v.center += di; else if (dw.magnitude > 3f && W(rw, v.center.x, v.center.z)) v.center += dw; else continue; Pisz("  obrys " + c.GetType().Name + "." + p.propertyPath + " na " + c.name); p.boundsValue = v; zm = true; punkty++; }
                else if (p.propertyType == SerializedPropertyType.Vector2) { var v = p.vector2Value; if ((di.magnitude > 3f && (W(ri, v.x, v.y) || W(ri, v.x * K, v.y * K))) || (dw.magnitude > 3f && (W(rw, v.x, v.y) || W(rw, v.x * K, v.y * K)))) Pisz("  DO SPRAWDZENIA para liczb " + c.GetType().Name + "." + p.propertyPath + " na " + c.name + " " + v); }
            }
            if (zm) so.ApplyModifiedPropertiesWithoutUndo();
        }

        // materiał wody willi czyta linię brzegu ze świata
        if (dw.magnitude > 3f) foreach (var m in willa.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m && m.HasProperty("_BrzegRect")).Distinct()) { var v = m.GetVector("_BrzegRect"); if (W(new Rect(rw.xMin - 40f, rw.yMin - 40f, rw.width + 80f, rw.height + 80f), v.x + 1f, v.y + 1f)) { v.x += dw.x; v.y += dw.z; m.SetVector("_BrzegRect", v); EditorUtility.SetDirty(m); Pisz("  brzeg w materiale " + m.name); } else Pisz("  DO SPRAWDZENIA brzeg w materiale " + m.name + " " + v); }
        isola.position += di; willa.position += dw; foreach (var q in luz) q.t.position += q.d;

        if (dw.magnitude > 3f) Morze(wsz, rw, Rect.MinMaxRect(rw.xMin + dw.x, rw.yMin + dw.z, rw.xMax + dw.x, rw.yMax + dw.z));
        EditorSceneManager.MarkSceneDirty(s); bool ok = true; if (zapisz) { AssetDatabase.SaveAssets(); ok = EditorSceneManager.SaveScene(s); }
        string w = "wyspy przesunięte, punktów " + punkty + ", rzeczy obok " + luz.Count + ", zapis " + (zapisz ? ok.ToString() : "nie") + ", kopia " + kopia; Pisz(w); File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, "wyspy.txt"), dz.ToString()); return w;
    }

    // zapisuje otwartą scenę razem z kopią zapasową poprzedniej wersji
    public static string Zapisz()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var s = Otworz(); string k = Kopia(s); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(s); return "scena zapisana " + EditorSceneManager.SaveScene(s) + ", poprzednia: " + k;
    }
    // przesuwa jedną rzecz o podany wektor; nazwa jako fragment ścieżki, musi pasować dokładnie jedna
    public static string Przesun(string czego, Vector3 o, float zMax = float.MaxValue) { var w = Wszystkie(Otworz()).Where(t => Sciezka(t).EndsWith(czego) && t.position.z < zMax).ToList(); if (w.Count != 1) return "pasuje " + w.Count; w[0].position += o; EditorSceneManager.MarkSceneDirty(w[0].gameObject.scene); return w[0].name + " → " + w[0].position.ToString("F1"); }

    // dalekie morze: zatyka stare wycięcie po wyspie i robi nowe
    static List<Rect> Bez(Rect a, Rect h) { var w = new List<Rect>(); if (!a.Overlaps(h)) { w.Add(a); return w; } float x0 = Mathf.Max(a.xMin, h.xMin), x1 = Mathf.Min(a.xMax, h.xMax), z0 = Mathf.Max(a.yMin, h.yMin), z1 = Mathf.Min(a.yMax, h.yMax); void D(float p, float q, float r, float t) { if (r - p > .01f && t - q > .01f) w.Add(Rect.MinMaxRect(p, q, r, t)); } D(a.xMin, a.yMin, x0, a.yMax); D(x1, a.yMin, a.xMax, a.yMax); D(x0, a.yMin, x1, z0); D(x0, z1, x1, a.yMax); return w; }
    static Mesh Plyty(Mesh stara, Rect lata, Rect dziura, string plik)
    {
        var v = stara.vertices; var t = stara.triangles; var pr = new List<Rect>(); float y = v[0].y; for (int i = 0; i + 5 < t.Length; i += 6) { float a = float.MaxValue, b = float.MinValue, c = float.MaxValue, d = float.MinValue; for (int q = 0; q < 6; q++) { var p = v[t[i + q]]; a = Mathf.Min(a, p.x); b = Mathf.Max(b, p.x); c = Mathf.Min(c, p.z); d = Mathf.Max(d, p.z); } pr.Add(Rect.MinMaxRect(a, c, b, d)); }
        pr.Add(lata); var nowe = pr.SelectMany(r => Bez(r, dziura)).ToList(); var nv = new List<Vector3>(); var nt = new List<int>(); foreach (var r in nowe) { int s = nv.Count; nv.Add(new Vector3(r.xMin, y, r.yMin)); nv.Add(new Vector3(r.xMin, y, r.yMax)); nv.Add(new Vector3(r.xMax, y, r.yMax)); nv.Add(new Vector3(r.xMax, y, r.yMin)); nt.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 }); }
        var m = new Mesh { name = stara.name }; m.SetVertices(nv); m.SetTriangles(nt, 0); m.RecalculateNormals(); m.RecalculateBounds(); var o = m.bounds; o.Expand(new Vector3(0f, 1f, 0f)); m.bounds = o; Directory.CreateDirectory("Assets/Windows/Morze/Dane"); string p2 = "Assets/Windows/Morze/Dane/" + plik + ".asset"; AssetDatabase.DeleteAsset(p2); AssetDatabase.CreateAsset(m, p2); Pisz("  morze " + plik + ": płyt " + pr.Count + " → " + nowe.Count); return m;
    }
    static void Morze(List<Transform> wsz, Rect stary, Rect nowy)
    {
        var tafla = wsz.FirstOrDefault(t => t.name == "far sea to the horizon"); if (tafla) { var f = tafla.GetComponent<MeshFilter>(); f.sharedMesh = Plyty(f.sharedMesh, stary, nowy, "dalekie_morze"); } else Pisz("  BRAK dalekiego morza");
        var g = wsz.FirstOrDefault(t => t.name.StartsWith("dalekie morze: dno")); if (!g) { Pisz("  BRAK dna dalekiego morza"); return; }
        var dno = g.Find("dno dalekiego morza"); if (dno) { var f = dno.GetComponent<MeshFilter>(); f.sharedMesh = Plyty(f.sharedMesh, stary, nowy, "dalekie_dno"); }
        // dno do stania i strefy pływania
        var pd = g.GetComponents<BoxCollider>(); if (pd.Length > 0) { float y = pd[0].center.y, gr = pd[0].size.y; void Dodaj(Rect r) { var b = g.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(r.center.x, y, r.center.y); b.size = new Vector3(r.width, gr, r.height); } Dodaj(stary); foreach (var b in pd) { var r = Rect.MinMaxRect(b.center.x - b.size.x * .5f, b.center.z - b.size.z * .5f, b.center.x + b.size.x * .5f, b.center.z + b.size.z * .5f); if (!r.Overlaps(nowy)) continue; foreach (var q in Bez(r, nowy)) Dodaj(q); UnityEngine.Object.DestroyImmediate(b); } }
        var st = g.GetComponentsInChildren<BraxSwimmingZone>(true); Transform wzor = st.Length > 0 ? st[0].transform : null; if (!wzor) { Pisz("  BRAK stref pływania"); return; } var wb = wzor.GetComponent<BoxCollider>(); float zy = wzor.position.y, zh = wb.size.y; int nr = 0;
        void Strefa(Rect r) { var o = UnityEngine.Object.Instantiate(wzor.gameObject, wzor.parent); o.name = "morze | woda przy wyspach " + (++nr); o.transform.position = new Vector3(r.center.x, zy, r.center.y); o.GetComponent<BoxCollider>().size = new Vector3(r.width, zh, r.height); o.GetComponent<BoxCollider>().center = Vector3.zero; }
        var kasuj = new List<GameObject>(); foreach (var z in st) { var b = z.GetComponent<BoxCollider>(); var c = z.transform.position + b.center; var r = Rect.MinMaxRect(c.x - b.size.x * .5f, c.z - b.size.z * .5f, c.x + b.size.x * .5f, c.z + b.size.z * .5f); if (!r.Overlaps(nowy)) continue; foreach (var q in Bez(r, nowy)) Strefa(q); kasuj.Add(z.gameObject); } Strefa(stary); foreach (var k in kasuj) UnityEngine.Object.DestroyImmediate(k); Pisz("  strefy pływania: nowych " + nr + ", usuniętych " + kasuj.Count);
    }
}

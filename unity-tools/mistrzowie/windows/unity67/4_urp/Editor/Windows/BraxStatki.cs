using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// STATKI WYKONAWCY PRZY WYSPIE (właściciel, 27.12.2026, 22:07: „wstaw mi te statki, chcę je zobaczyć w grze”). Pilot: statki pobierz|kopiuj|uloz|graj|gdzie
// SERAFINA (Assets/Statek, 150 m) staje przy pomoście zamiast starej AURELII, P&M DIVINA (Assets/Divina, 230 m) na kotwicy obok. Osobna scena, dokładana do wyspy.
public static class BraxStatki
{
    const string R = "Assets/WyspaZwierzat/", X = R + "Wyspa_Gra.unity", S = R + "Wyspa_Zwierzat.unity", SC = R + "Statki.unity"; const float K = 1.2944444f;
    static string Paczki => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "paczki")); static Vector3 W(float x, float y, float z) => BraxWyspaZw.Poz + new Vector3(x, y, z) * K;
    static string Folder(string p) => p == "divina" ? "Divina" : "Statek";

    public static string Krok(string co, string kto)
    {
        switch (co)
        {
            // stara wersja paczki idzie na bok (nic nie ginie), żeby pilot mógł pobrać nową
            case "odloz": { string z = Path.Combine(Paczki, kto); if (!Directory.Exists(z)) return "nie ma " + z; string d = z + "_stara_" + DateTime.Now.ToString("MMdd_HHmm"); Directory.Move(z, d); return "odłożona do " + d; }
            case "kopiuj": return Kopiuj(kto);
            case "uloz": return Uloz();
            case "graj": { if (!File.Exists(SC)) return "najpierw statki uloz"; var s = EditorSceneManager.OpenScene(X, OpenSceneMode.Single); EditorSceneManager.OpenScene(S, OpenSceneMode.Additive); EditorSceneManager.OpenScene(SC, OpenSceneMode.Additive); SceneManager.SetActiveScene(s); EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true; return "włączam wyspę ze statkami"; }
            case "gdzie": { var g = Application.isPlaying ? BraxChampionsGry.Gracz : null; if (!g) return "najpierw graj"; var t = Object.FindObjectsByType<BraxTrapStatku>(FindObjectsSortMode.None).FirstOrDefault(q => q.name.StartsWith("Statki | ") && q.name.Contains(kto)); if (!t) return "nie ma " + kto; g.TravelTo(t.transform.position + Vector3.up * .1f, t.celKierunek); return "gracz przy " + t.name; }
            default: return "Statek " + Directory.Exists("Assets/Statek") + ", Divina " + Directory.Exists("Assets/Divina") + ", scena " + File.Exists(SC) + ", paczki: " + string.Join(", ", Directory.GetDirectories(Paczki).Select(Path.GetFileName));
        }
    }

    static string Kopiuj(string kto)
    {
        string f = Folder(kto), z = Path.Combine(Paczki, kto, f), d = Path.Combine(Application.dataPath, f); if (!Directory.Exists(z)) return "nie ma " + z; int n = 0; long b = 0; var t0 = DateTime.Now;
        foreach (var p in Directory.GetFiles(z, "*", SearchOption.AllDirectories)) { string w = p.Substring(z.Length + 1), c = Path.Combine(d, w); string np = Path.GetFileName(p); if (np.StartsWith(".") || w.StartsWith("Editor") && np.StartsWith("Tekstury")) continue; // ich skrypt ustawiający tekstury kazałby Unity przerobić od nowa wszystkie tekstury miasta; ustawienia dostaje każdy obraz z osobna
            if (w.StartsWith("Tekstury") && !File.Exists(c + ".meta")) { Directory.CreateDirectory(Path.GetDirectoryName(c)); File.WriteAllText(c + ".meta", BraxMiastoR1.Meta("Statki/" + f + "/" + np, np.Contains("_normalna") ? 2 : np.Contains("_ao_chrop_metal") ? 4 : 1, np.Contains("_alfa"))); } var i = new FileInfo(p); if (File.Exists(c) && new FileInfo(c).Length == i.Length) continue; Directory.CreateDirectory(Path.GetDirectoryName(c)); File.Copy(p, c, true); n++; b += i.Length; }
        // miasto zajmuje całą pamięć: na czas wczytywania otwarta pusta scena
        bool brudna = false; for (int i = 0; i < SceneManager.sceneCount; i++) brudna |= SceneManager.GetSceneAt(i).isDirty; if (!brudna && !Application.isPlaying) { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorUtility.UnloadUnusedAssetsImmediate(); }
        var t1 = DateTime.Now; BraxMiastoR1.Wczytaj(); EditorUtility.UnloadUnusedAssetsImmediate();
        return "skopiowane " + n + " plików, " + (b >> 20) + " MB, " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s, wczytanie " + (DateTime.Now - t1).TotalSeconds.ToString("0") + " s";
    }

    static string Uloz()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "scena " + SceneManager.GetSceneAt(i).name + " ma niezapisane zmiany"; var op = new StringBuilder(); var t0 = DateTime.Now;
        // stara AURELIA przy pomoście schodzi z widoku; zostaje w scenie wyłączona
        var w = EditorSceneManager.OpenScene(S, OpenSceneMode.Single); foreach (var x in w.GetRootGameObjects().Where(q => q.name == "Wyspa | prom")) if (x.activeSelf) { x.SetActive(false); EditorSceneManager.MarkSceneDirty(w); op.Append("AURELIA wyłączona; "); } EditorSceneManager.SaveScene(w);
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Transform Zloz(string menu, string korzen, Vector3 poz) { if (!EditorApplication.ExecuteMenuItem(menu)) { op.Append("nie ma menu ").Append(menu).Append("; "); return null; } var g = s.GetRootGameObjects().FirstOrDefault(q => q.name == korzen); if (!g) { op.Append("nie powstał ").Append(korzen).Append("; "); return null; } g.transform.position = poz; g.transform.localScale = Vector3.one * K; Windy(g.transform); op.Append(korzen).Append(": pokoi ").Append(g.GetComponentsInChildren<LODGroup>(true).Length).Append(", świateł ").Append(g.GetComponentsInChildren<Light>(true).Length).Append("; "); return g.transform; }
        // dziób w plikach patrzy w -X (importer glTF odbija oś), początek to środek rufy
        var a = Zloz("Miasto Mistrzow/Uloz statek", "Statek", W(-20f + 75f, 0f, -480.6f - 10.5f - 1.4f)); var d = Zloz("Miasto Mistrzow/Uloz P&M Divina", "PM_Divina", W(130f + 230f, 0f, -575f)); if (!a && !d) return op.ToString();
        foreach (var t in s.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<Transform>(true)).ToList()) { if (!t) continue; if (t.root == d && t.name.StartsWith("trap_")) t.gameObject.SetActive(false); var l = t.GetComponent<Light>(); if (l) { l.range *= K; l.shadows = LightShadows.None; } }
        Physics.SyncTransforms(); if (a) op.Append(Most(a, "P&M SERAFINA")); if (d) op.Append(Most(d, "P&M DIVINA")); var pom = W(-20f, 3.48f, -472.4f); pom.y += .1f;
        void Wejscie(string nazwa, Transform st, Vector3 lok, Vector3 zPomostu, string et)
        {
            if (!st) return; if (!Podloga(st, lok, out var c)) { op.Append(nazwa).Append(": nie znalazłem wolnej podłogi; "); return; }
            BraxTrapStatku Pkt(string n, Vector3 p, Vector3 cel, float kier, string e) { var g = new GameObject(n); SceneManager.MoveGameObjectToScene(g, s); g.transform.position = p; var t = g.AddComponent<BraxTrapStatku>(); t.etykieta = e; t.cel = cel; t.celKierunek = kier; t.promien = 2.6f; t.wysokosc = 3f; return t; }
            Pkt("Statki | wejście " + nazwa, zPomostu, c + Vector3.up * .1f, 180f, et); Pkt("Statki | zejście " + nazwa, c, zPomostu + new Vector3(0f, .1f, 1.4f), 0f, "ZEJDŹ NA POMOST"); op.Append(nazwa).Append(" wejście ").Append(zPomostu.ToString("F1")).Append(" -> ").Append(c.ToString("F1")).Append("; ");
        }
        Wejscie("serafina", a, new Vector3(-75f, 2.95f, 0f), pom, "WEJDŹ NA P&M SERAFINA"); Wejscie("divina", d, new Vector3(-115f, 9.8f, 0f), pom + new Vector3(-7f, 0f, 0f), "ŁODZIĄ NA P&M DIVINA");
        EditorSceneManager.SaveScene(s, SC); return op + "zapisane w " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s";
    }
    // przystanki wind są zapisane w układzie świata, dla statku w zerze i skali 1
    static void Windy(Transform st) { foreach (var m in st.GetComponentsInChildren<MonoBehaviour>(true).Where(q => q && (q.GetType().Name == "StatekWinda" || q.GetType().Name == "DivinaWinda"))) { var o = new SerializedObject(m); var l = o.FindProperty("przystanki"); for (int i = 0; i < l.arraySize; i++) { var y = l.GetArrayElementAtIndex(i).FindPropertyRelative("y"); y.floatValue = st.position.y + y.floatValue * K; } o.ApplyModifiedPropertiesWithoutUndo(); } }
    static Vector3 Srodek(Transform t) { var b = new Bounds(t.position, Vector3.zero); bool j = false; foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!j) { b = r.bounds; j = true; } else b.Encapsulate(r.bounds); } return b.center; }
    static GameObject Poklad(Transform st, Transform t) { while (t && t.parent != st) t = t.parent; return t ? t.gameObject : null; }
    static string Most(Transform st, string nazwa)
    {
        var m = st.gameObject.AddComponent<BraxStatekMost>(); m.nazwa = nazwa; var dr = new List<Transform>(); foreach (var q in st.GetComponentsInChildren<MonoBehaviour>(true)) if (q && (q.GetType().Name == "StatekRzecz" || q.GetType().Name == "DivinaRzecz"))
        {
            if (q.name.StartsWith("drzwi_windy_")) continue; var o = new SerializedObject(q); if (o.FindProperty("co").stringValue != "drzwi" || o.FindProperty("zamkniete").boolValue || o.FindProperty("otwarte").boolValue) continue; o.FindProperty("samoZamknij").floatValue = 0f; o.ApplyModifiedPropertiesWithoutUndo(); dr.Add(q.transform);
        }
        m.drzwi = dr.ToArray(); m.drzwiPoz = dr.Select(q => { var v = Srodek(q); return st.InverseTransformPoint(v); }).ToArray(); for (int i = 0; i < dr.Count; i++) { var h = m.drzwiPoz[i]; h.y -= 1f; m.drzwiPoz[i] = h; }
        m.swiatla = st.GetComponentsInChildren<Light>(true); m.swiatlaPoz = m.swiatla.Select(l => st.InverseTransformPoint(l.transform.position)).ToArray(); foreach (var l in m.swiatla) l.enabled = false;
        float dlug = nazwa.EndsWith("DIVINA") ? 230f : 150f; m.srodek = new Vector3(-dlug * .5f, 15f, 0f); m.polowa = new Vector3(dlug * .5f, 20f, 16f); int post = 0, brak = 0;
        foreach (var w in st.GetComponentsInChildren<MonoBehaviour>(true).Where(q => q && (q.GetType().Name == "StatekWinda" || q.GetType().Name == "DivinaWinda")))
        {
            var o = new SerializedObject(w); var kab = o.FindProperty("kabina").objectReferenceValue as Transform; if (!kab) continue; var sk = Srodek(kab); var l = o.FindProperty("przystanki"); var nw = new BraxStatekMost.Winda();
            for (int i = 0; i < l.arraySize; i++)
            {
                var e = l.GetArrayElementAtIndex(i); var dz = e.FindPropertyRelative("drzwi"); if (dz.arraySize == 0) continue; var sd = Vector3.zero; int n = 0; Transform t0 = null; for (int k = 0; k < dz.arraySize; k++) { var cd = dz.GetArrayElementAtIndex(k).objectReferenceValue as Component; if (!cd) continue; sd += Srodek(cd.transform); t0 = cd.transform; n++; } if (n == 0) continue; sd /= n;
                var na = sd - sk; na.y = 0f; na = na.sqrMagnitude < .01f ? Vector3.forward : na.normalized; var lok = st.InverseTransformPoint(sd + na * 1.1f * K); lok.y = st.InverseTransformPoint(t0.position).y; if (!Podloga(st, lok, out var p, 3f, new Vector3(sk.x, 0f, sk.z))) { brak++; continue; }
                nw.postoje.Add(new BraxStatekMost.Postoj { miejsce = st.InverseTransformPoint(p), kierunek = Quaternion.LookRotation(na).eulerAngles.y - st.eulerAngles.y, poklad = e.FindPropertyRelative("poklad").intValue, co = Poklad(st, t0) }); post++;
            }
            if (nw.postoje.Count > 1) m.windy.Add(nw);
        }
        EditorUtility.SetDirty(m); return "drzwi " + dr.Count + ", lamp " + m.swiatla.Length + ", wind " + m.windy.Count + " (przystanków " + post + ", bez miejsca " + brak + "); ";
    }
    static bool Podloga(Transform st, Vector3 lok, out Vector3 p, float dalej = 16f, Vector3? bez = null)
    {
        for (float r = 0f; r < dalej; r += dalej < 5f ? .4f : 1f) for (int k = 0; k < (r == 0f ? 1 : 12); k++)
        {
            float u = k * Mathf.PI / 6f; var o = st.TransformPoint(lok + new Vector3(Mathf.Cos(u) * r, 0f, Mathf.Sin(u) * r)); if (!Physics.Raycast(o + Vector3.up * 1.5f * K, Vector3.down, out var h, 2.1f * K, ~0, QueryTriggerInteraction.Ignore) || h.normal.y < .92f || !h.collider.transform.IsChildOf(st) || Mathf.Abs(h.point.y - o.y) > .35f * K) continue;
            if (Physics.CheckCapsule(h.point + Vector3.up * .55f * K, h.point + Vector3.up * 1.6f * K, .45f * K, ~0, QueryTriggerInteraction.Ignore)) continue; if (bez.HasValue) { var z = h.point - bez.Value; z.y = 0f; if (z.magnitude < 1.35f * K) continue; } p = h.point; return true;
        }
        p = default; return false;
    }
}

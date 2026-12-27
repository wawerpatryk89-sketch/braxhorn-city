using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// STATKI WYKONAWCY PRZY WYSPIE (właściciel, 27.12.2026, 22:07: „wstaw mi te statki, chcę je zobaczyć w grze”). Pilot: statki pobierz|kopiuj|uloz|graj|gdzie
// SERAFINA (Assets/Statek, 150 m) staje przy pomoście zamiast starej AURELII, P&M DIVINA (Assets/Divina, 230 m) na kotwicy obok. Osobna scena, dokładana do wyspy.
public static class BraxStatki
{
    const string R = "Assets/WyspaZwierzat/", X = R + "Wyspa_Gra.unity", S = R + "Wyspa_Zwierzat.unity", SC = R + "Statki.unity"; const float K = 1.2944444f;
    static string Paczki => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "paczki")); static Vector3 W(float x, float y, float z) => BraxWyspaZw.Poz + new Vector3(x, y, z) * K;
    // połowa szerokości kadłuba na linii wody co 1/64 długości, policzona z plików wykonawcy (SERAFINA podniesiona o 0,53 m do poziomu pomostu)
    static readonly float[] LiniaS = { 7.58f, 9.07f, 9.47f, 9.56f, 9.57f, 9.58f, 9.63f, 9.69f, 9.78f, 9.88f, 9.99f, 10.1f, 10.21f, 10.31f, 10.39f, 10.46f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.49f, 10.48f, 10.38f, 10.21f, 9.97f, 9.68f, 9.32f, 8.91f, 8.45f, 7.94f, 7.37f, 6.75f, 6.09f, 5.37f, 4.61f, 3.79f, 2.93f, 2.02f, 1.06f, 0.03f }, LiniaD = { 0f, 7.75f, 11.22f, 12.39f, 12.7f, 12.73f, 12.78f, 12.96f, 13.23f, 13.58f, 13.97f, 14.39f, 14.81f, 15.21f, 15.55f, 15.81f, 15.97f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 16f, 15.95f, 15.81f, 15.6f, 15.34f, 15.03f, 14.67f, 14.27f, 13.81f, 13.32f, 12.78f, 12.2f, 11.58f, 10.92f, 10.23f, 9.5f, 8.73f, 7.92f, 7.08f, 6.21f, 5.31f, 4.38f, 3.41f, 2.42f, 1.4f, 0.37f, 0f, 0f, 0f, 0f, 0f };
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
            case "wejscie": { var g = Application.isPlaying ? BraxChampionsGry.Gracz : null; if (!g) return "najpierw graj"; var t = GameObject.Find("Trap na SERAFINĘ"); if (!t) return "nie ma trapu"; g.TravelTo(t.transform.position + new Vector3(0f, .15f, 9f), 0f); return "gracz na pomoście " + g.transform.position.ToString("F1"); }
            case "pokoj": { var g = Application.isPlaying ? BraxChampionsGry.Gracz : null; if (!g) return "najpierw graj"; var t = Resources.FindObjectsOfTypeAll<LODGroup>().Where(q => q.gameObject.scene.IsValid() && q.name.StartsWith(kto)).FirstOrDefault(); if (!t) return "nie ma pokoju " + kto; for (var q = t.transform; q; q = q.parent) q.gameObject.SetActive(true); Physics.SyncTransforms(); var b = t.GetLODs()[0].renderers[0].bounds; foreach (var r in t.GetLODs()[0].renderers) if (r) b.Encapsulate(r.bounds); var st = t.transform.root; if (!Podloga(st, st.InverseTransformPoint(new Vector3(b.center.x, b.min.y + .1f, b.center.z)), out var p, 12f)) return "brak wolnej podłogi w " + t.name + " " + b; g.TravelTo(p + Vector3.up * .08f, 0f); return t.name + " " + p.ToString("F1"); }
            case "pokoje": return string.Join(" ", Resources.FindObjectsOfTypeAll<LODGroup>().Where(q => q.gameObject.scene.IsValid() && (q.transform.root.name == "Statek" || q.transform.root.name == "PM_Divina")).GroupBy(q => q.transform.root.name[0] + "/" + q.transform.parent.name + "/" + System.Text.RegularExpressions.Regex.Replace(q.name, "__.*$", "")).Select(q => q.Key));
            case "winda": { var g = Application.isPlaying ? BraxChampionsGry.Gracz : null; if (!g) return "najpierw graj"; var c = kto.Split(':'); var m = Object.FindObjectsByType<BraxStatekMost>(FindObjectsSortMode.None).FirstOrDefault(q => q.nazwa.EndsWith(c[0] == "divina" ? "DIVINA" : "SERAFINA")); if (!m) return "nie ma statku"; var w = m.windy[c.Length > 1 ? int.Parse(c[1]) : 0]; var o = w.postoje[c.Length > 2 ? int.Parse(c[2]) : 0]; m.Trzymaj(o.co); g.TravelTo(m.transform.TransformPoint(o.miejsce) + Vector3.up * .08f, o.kierunek + m.transform.eulerAngles.y); return "przy windzie, pokład " + o.poklad + ", przystanków " + w.postoje.Count; }
            case "uzyj": { var g = Application.isPlaying ? BraxChampionsGry.Gracz : null; if (!g) return "najpierw graj"; var p0 = g.transform.position; string k = BraxInterakcje.Kontekst(p0); bool ok = BraxInterakcje.Wykonaj(p0); return "[" + k + "] " + ok + " " + p0.ToString("F1") + " -> " + g.transform.position.ToString("F1"); }
            case "obchod": { if (!Application.isPlaying) return "najpierw graj"; if (kto == "stan") return BraxStatekObchod.Stan; var o = new GameObject("obchód").AddComponent<BraxStatekObchod>(); var c = kto.Split(':'); o.statek = c[0] == "divina" ? "PM_Divina" : "Statek"; o.tylko = c.Length > 1 ? c[1] : ""; o.katalog = Path.Combine(Paczki, "..", "pilot"); return "idę po statku " + o.statek; }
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
        // pomost: na jakiej jest wysokości i gdzie się kończy od strony morza
        Physics.SyncTransforms(); float xt = W(-20f, 0f, 0f).x, pomY = W(0f, 3.48f, 0f).y, kraw = W(0f, 0f, -480.6f).z; { var z0 = W(-20f, 3.48f, -474f); if (Physics.Raycast(z0 + Vector3.up * 1.5f, Vector3.down, out var h0, 4f, ~0, QueryTriggerInteraction.Ignore)) { pomY = h0.point.y; kraw = z0.z; /* płyty pomostu mają między sobą szpary, więc brzeg jest dopiero tam, gdzie nie ma nic przez półtora metra */ for (float z = z0.z; z > z0.z - 24f && z > kraw - 1.5f; z -= .04f) { bool jest = false; for (int i = -1; i <= 1; i++) if (Physics.Raycast(new Vector3(xt + i, pomY + 1.2f, z), Vector3.down, out var h, 1.6f, ~0, QueryTriggerInteraction.Ignore)) jest = true; if (jest) kraw = z; } } op.Append("pomost na ").Append(pomY.ToString("F2")).Append(", brzeg ").Append(kraw.ToString("F2")).Append("; "); }
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Transform Zloz(string menu, string korzen, Vector3 poz) { if (!EditorApplication.ExecuteMenuItem(menu)) { op.Append("nie ma menu ").Append(menu).Append("; "); return null; } var g = s.GetRootGameObjects().FirstOrDefault(q => q.name == korzen); if (!g) { op.Append("nie powstał ").Append(korzen).Append("; "); return null; } g.transform.position = poz; g.transform.localScale = Vector3.one * K; Windy(g.transform); op.Append(korzen).Append(": pokoi ").Append(g.GetComponentsInChildren<LODGroup>(true).Length).Append(", świateł ").Append(g.GetComponentsInChildren<Light>(true).Length).Append("; "); return g.transform; }
        // dziób w plikach patrzy w -X (importer glTF odbija oś), początek to środek rufy
        // podłoga wejścia SERAFINY (2,95 m) na równo z pomostem, drzwi burtowe (72,2 m od rufy) na osi pomostu, między burtą a pomostem 1,2 m
        const float Przerwa = 1.2f; var a = Zloz("Miasto Mistrzow/Uloz statek", "Statek", new Vector3(xt + 72.2f * K, pomY + .02f - 2.95f * K, kraw - (Przerwa + 10.5f) * K)); var d = Zloz("Miasto Mistrzow/Uloz P&M Divina", "PM_Divina", W(130f + 230f, 0f, -575f)); if (!a && !d) return op.ToString();
        foreach (var t in s.GetRootGameObjects().SelectMany(q => q.GetComponentsInChildren<Transform>(true)).ToList()) { if (!t) continue; if (t.name.StartsWith("trap_") || t.name.StartsWith("szklo_trap_")) { t.gameObject.SetActive(false); continue; } if (t.root == a && t.name.StartsWith("drzwi_burtowe_L")) t.localRotation = Quaternion.identity; var l = t.GetComponent<Light>(); if (l) { l.range *= K; l.shadows = LightShadows.None; } }
        if (a) op.Append(Trap(a, s, xt, pomY, kraw)); if (a) Zapora(a, "zapora | drzwi burtowe od morza", new Vector3(-72.2f, 4.2f, -10.45f), new Vector3(2.7f, 2.6f, .2f)); if (d) foreach (float q in new[] { -15.7f, 15.7f }) Zapora(d, "zapora | wejście burtowe", new Vector3(-98.15f, 4.4f, q), new Vector3(2f, 2.8f, .2f));
        Physics.SyncTransforms(); if (a) op.Append("SERAFINA: ").Append(Badaj(a)); if (d) op.Append("DIVINA: ").Append(Badaj(d));
        Physics.SyncTransforms(); if (a) op.Append(Most(a, "P&M SERAFINA")); if (d) op.Append(Most(d, "P&M DIVINA")); var pom = W(-20f, 3.48f, -472.4f); pom.y += .1f;
        void Wejscie(string nazwa, Transform st, Vector3 lok, Vector3 zPomostu, string et)
        {
            if (!st) return; if (!Podloga(st, lok, out var c)) { op.Append(nazwa).Append(": nie znalazłem wolnej podłogi; "); return; }
            BraxTrapStatku Pkt(string n, Vector3 p, Vector3 cel, float kier, string e) { var g = new GameObject(n); SceneManager.MoveGameObjectToScene(g, s); g.transform.position = p; var t = g.AddComponent<BraxTrapStatku>(); t.etykieta = e; t.cel = cel; t.celKierunek = kier; t.promien = 2.6f; t.wysokosc = 3f; return t; }
            Pkt("Statki | wejście " + nazwa, zPomostu, c + Vector3.up * .1f, 180f, et); Pkt("Statki | zejście " + nazwa, c, zPomostu + new Vector3(0f, .1f, 1.4f), 0f, "ZEJDŹ NA POMOST"); op.Append(nazwa).Append(" wejście ").Append(zPomostu.ToString("F1")).Append(" -> ").Append(c.ToString("F1")).Append("; ");
        }
        Wejscie("divina", d, new Vector3(-115f, 9.8f, 0f), pom + new Vector3(-7f, 0f, 0f), "ŁODZIĄ NA P&M DIVINA");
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
        float dlug = nazwa.EndsWith("DIVINA") ? 230f : 150f; m.dlugosc = dlug; m.liniaWody = nazwa.EndsWith("DIVINA") ? LiniaD : LiniaS; var zew = st.Find("Zewnatrz_statku"); m.naZewnatrz = m.swiatla.Select(l => zew && l.transform.IsChildOf(zew)).ToArray();
        var sr = new List<Vector3>(); var wy = new List<Vector3>(); foreach (var g in st.GetComponentsInChildren<LODGroup>(true)) { if (zew && g.transform.IsChildOf(zew)) continue; var rs = g.GetLODs()[0].renderers.Where(r => r).ToList(); if (rs.Count == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); sr.Add(st.InverseTransformPoint(b.center)); wy.Add(b.size / K); } m.sale = sr.ToArray(); m.saleWym = wy.ToArray(); m.srodek = new Vector3(-dlug * .5f, 15f, 0f); m.polowa = new Vector3(dlug * .5f, 20f, 16f); int post = 0, brak = 0;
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
        foreach (var f in st.GetComponentsInChildren<MeshFilter>(true)) { if (!f.name.StartsWith("woda") || f.name.Contains("LOD") || f.GetComponentsInParent<Transform>(true).Any(q => q.name.Contains("_LOD"))) continue; var r = f.GetComponent<Renderer>(); if (!r) continue; var b = r.bounds; if (b.size.x * b.size.z < 5f * K * K || b.size.y > 1.2f * K) continue; var sl = st.InverseTransformPoint(new Vector3(b.center.x, b.max.y, b.center.z)); foreach (float dy in new[] { 1f, .6f, .3f, .1f, 0f }) if (Podloga(st, sl + Vector3.up * dy, out var wp, 16f)) { m.baseny.Add(new BraxStatekMost.Basen { srodek = sl, wymiar = b.size / K, wyjscie = st.InverseTransformPoint(wp) }); break; } }
        string la = Lampy(st, m, zew);
        EditorUtility.SetDirty(m); return la + "basenów " + m.baseny.Count + ", drzwi " + dr.Count + ", lamp " + m.swiatla.Length + ", wind " + m.windy.Count + " (przystanków " + post + ", bez miejsca " + brak + "); ";
    }
    static void Zapora(Transform st, string n, Vector3 lok, Vector3 wym) { var g = new GameObject(n); g.transform.SetParent(st, false); g.transform.localPosition = lok; g.AddComponent<BoxCollider>().size = wym; }
    // skrzynka z teksturą liczoną w metrach
    static Mesh Skrzynka(Vector3 w, string n)
    {
        string p = R + "Statki_trap/" + n + ".asset"; Directory.CreateDirectory(R + "Statki_trap"); var v = new List<Vector3>(); var no = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); foreach (var q in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
        {
            var a = Mathf.Abs(q.y) > .5f ? Vector3.right : Vector3.Cross(Vector3.up, q); var b = Vector3.Cross(q, a); int i = v.Count; foreach (var (x, y) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) }) { var pt = Vector3.Scale(q + a * x + b * y, w * .5f); v.Add(pt); no.Add(q); uv.Add(new Vector2(Vector3.Dot(pt, a), Vector3.Dot(pt, b)) / K); } bool od = Vector3.Dot(Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]), q) < 0f; tr.AddRange(od ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        var m = new Mesh { name = n, vertices = v.ToArray(), normals = no.ToArray(), uv = uv.ToArray(), triangles = tr.ToArray() }; m.RecalculateTangents(); m.RecalculateBounds(); AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m;
    }
    // równy trap z pomostu do drzwi burtowych: deski, stalowe belki i poręcze po obu stronach (właściciel, 27.12, 22:37: „trzeba drabinkę dobrze zrobić”). Materiały z trapu wykonawcy.
    static string Trap(Transform st, Scene s, float x, float y, float kraw)
    {
        var wz = st.GetComponentsInChildren<Transform>(true).FirstOrDefault(q => q.name == "trap_L" && q.GetComponent<MeshRenderer>() || q.name.StartsWith("trap_L") && q.GetComponent<MeshRenderer>()); var mt = wz ? wz.GetComponent<MeshRenderer>().sharedMaterials : new Material[0]; Material Ma(string n) => mt.FirstOrDefault(q => q && q.name.Contains(n)) ?? mt.FirstOrDefault(q => q); var tek = Ma("teak"); var stal = Ma("stal"); var zlo = Ma("szampan");
        var ko = new GameObject("Trap na SERAFINĘ").transform; SceneManager.MoveGameObjectToScene(ko.gameObject, s); float z0 = kraw + 1.5f * K, z1 = st.position.z + 10.15f * K, dl = z0 - z1, sz = 1.86f * K, gr = .06f * K; ko.position = new Vector3(x, y, (z0 + z1) * .5f); int nr = 0;
        GameObject Cz(string n, Vector3 poz, Vector3 wym, Material m, bool kol, float kat = 0f) { var g = new GameObject(n); g.transform.SetParent(ko, false); g.transform.localPosition = poz; g.transform.localRotation = Quaternion.Euler(kat, 0f, 0f); g.AddComponent<MeshFilter>().sharedMesh = Skrzynka(wym, "czesc_" + nr++); g.AddComponent<MeshRenderer>().sharedMaterial = m; if (kol) g.AddComponent<BoxCollider>().size = wym; return g; }
        Cz("deski", new Vector3(0f, gr * .5f, 0f), new Vector3(sz, gr, dl), tek, true); foreach (float q in new[] { -1f, 1f }) Cz("belka", new Vector3(q * (sz * .5f + .03f * K), .02f * K, 0f), new Vector3(.06f * K, .14f * K, dl), stal, false);
        // łagodny najazd z obu końców, żeby nie było progu
        float na = .55f * K, ka = Mathf.Atan2(gr, na) * Mathf.Rad2Deg; Cz("najazd z pomostu", new Vector3(0f, gr * .5f - .008f * K, dl * .5f + na * .5f - .01f), new Vector3(sz, .02f * K, na / Mathf.Cos(ka * Mathf.Deg2Rad)), stal, true, ka); Cz("próg w drzwiach", new Vector3(0f, gr * .5f - .008f * K, -dl * .5f - na * .5f + .01f), new Vector3(sz, .02f * K, na / Mathf.Cos(ka * Mathf.Deg2Rad)), stal, true, -ka);
        // poręcze tylko od pomostu do burty, w drzwiach ich nie ma
        float zb = st.position.z + 10.62f * K - ko.position.z, zp = dl * .5f - .08f * K, dp = zp - zb; int sl = Mathf.Max(3, Mathf.RoundToInt(dp / (.85f * K)) + 1); foreach (float q in new[] { -1f, 1f }) { float xs = q * (sz * .5f + .03f * K); for (int i = 0; i < sl; i++) Cz("słupek", new Vector3(xs, .55f * K, zb + dp * i / (sl - 1)), new Vector3(.045f * K, 1.02f * K, .045f * K), stal, false); foreach (var (h, g) in new[] { (1.07f, .055f), (.72f, .028f), (.38f, .028f) }) Cz("poręcz", new Vector3(xs, h * K, (zb + zp) * .5f), new Vector3(g * K, g * K, dp + .05f * K), h > 1f ? zlo : stal, false); var o = new GameObject("poręcz: kolizja"); o.transform.SetParent(ko, false); o.transform.localPosition = new Vector3(xs, .6f * K, (zb + zp) * .5f); o.AddComponent<BoxCollider>().size = new Vector3(.08f * K, 1.2f * K, dp); }
        return "trap długości " + (dl / K).ToString("F1") + " m, statek podniesiony o " + ((st.position.y - BraxWyspaZw.Poz.y) / K).ToString("F2") + " m; ";
    }
    // BADANIE KOLIZJI (właściciel, 22:38: „kolizji nie ma”): w każdej sali promienie w ośmiu kierunkach i w dół; gdzie widać ścianę, mebel albo podłogę, a kolizji nie ma, dostaje ją sam model
    static readonly string[] Miekkie = { "swiatlo", "lisc", "roslin", "kwiat", "zaslon", "firan", "napis", "szyld", "nakladka", "slady", "dym", "para_", "woda", "kabel", "blask", "poswiata" };
    static string Badaj(Transform st)
    {
        const int Wid = 31; int mW = 1 << Wid, mK = ~(1 << Wid | 1 << 2); int sal = 0, pr = 0, dziur = 0, dod = 0, bez = 0; var naz = new Dictionary<string, int>(); var t0 = DateTime.Now; var kier = Enumerable.Range(0, 8).Select(i => Quaternion.Euler(0f, i * 45f + 11f, 0f) * Vector3.forward).ToArray();
        foreach (var g in st.GetComponentsInChildren<LODGroup>(true))
        {
            var fs = g.GetLODs()[0].renderers.Where(r => r && r.gameObject.activeInHierarchy).Select(r => r.GetComponent<MeshFilter>()).Where(f => f && f.sharedMesh && f.sharedMesh.vertexCount > 2 && !Miekkie.Any(q => f.name.ToLowerInvariant().Contains(q))).ToList(); if (fs.Count == 0) continue; sal++; if (g.GetComponentsInChildren<Collider>(true).Length == 0) bez++;
            var tym = new Dictionary<Collider, MeshFilter>(); var war = new Dictionary<GameObject, int>(); foreach (var f in fs) { if (f.GetComponent<Collider>()) continue; var s = f.sharedMesh.bounds.size; if (Mathf.Max(s.x, s.y, s.z) < .4f) continue; bool trojkaty = false; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) trojkaty |= f.sharedMesh.GetTopology(i) == MeshTopology.Triangles; if (!trojkaty) continue; war[f.gameObject] = f.gameObject.layer; f.gameObject.layer = Wid; var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; tym[c] = f; }
            Physics.SyncTransforms(); var b = new Bounds(); bool j = false; foreach (var f in fs) { var r = f.GetComponent<Renderer>().bounds; if (!j) { b = r; j = true; } else b.Encapsulate(r); } var zle = new Dictionary<Collider, int>(); float kr = Mathf.Max(1.1f * K, Mathf.Sqrt(b.size.x * b.size.z / 260f)); Physics.queriesHitBackfaces = true;
            void Zle(RaycastHit h) { dziur++; zle[h.collider] = (zle.TryGetValue(h.collider, out int q) ? q : 0) + 1; }
            for (float x = b.min.x + .3f; x < b.max.x; x += kr) for (float z = b.min.z + .3f; z < b.max.z; z += kr) for (float y = b.min.y + 1.6f * K; y < b.max.y + 1.5f * K; y += 3.4f * K)
            {
                var o = new Vector3(x, y, z); bool wi = Physics.Raycast(o, Vector3.down, out var hw, 3.3f * K, mW, QueryTriggerInteraction.Ignore), ko = Physics.Raycast(o, Vector3.down, out var hk, 3.3f * K, mK, QueryTriggerInteraction.Ignore); if (!wi && !ko) continue; pr++;
                if (wi && hw.normal.y > .7f && (!ko || hk.point.y < hw.point.y - .35f * K)) Zle(hw); float py = Mathf.Max(wi ? hw.point.y : -1e9f, ko ? hk.point.y : -1e9f); if (Physics.CheckSphere(new Vector3(x, py + 1f * K, z), .25f, mK, QueryTriggerInteraction.Ignore)) continue;
                foreach (float w in new[] { .5f, 1.15f }) { var p = new Vector3(x, py + w * K, z); foreach (var k in kier) if (Physics.Raycast(p, k, out var a, kr * 1.5f, mW, QueryTriggerInteraction.Ignore) && a.distance > .1f && !Physics.Raycast(p, k, a.distance + .3f * K, mK, QueryTriggerInteraction.Ignore)) Zle(a); }
            }
            Physics.queriesHitBackfaces = false; foreach (var t in tym) { var go = t.Value.gameObject; go.layer = war[go]; if (zle.TryGetValue(t.Key, out int n) && n > 1) { dod++; string q = System.Text.RegularExpressions.Regex.Replace(go.name, "[_0-9]+$", ""); naz[q] = (naz.TryGetValue(q, out int e) ? e : 0) + 1; } else Object.DestroyImmediate(t.Key); }
        }
        // windy: drzwi na każdym pokładzie i kabiny są twarde zawsze (właściciel, 22:50: „brak kolizji na ścianach, w windach”)
        int win = 0; foreach (var f in st.GetComponentsInChildren<MeshFilter>(true)) { if (!f.sharedMesh || f.GetComponent<Collider>()) continue; bool w = false; for (var q = f.transform; q && q != st; q = q.parent) { if (q.name.Contains("_LOD")) { w = false; break; } w |= q.name.StartsWith("drzwi_windy") || q.name.StartsWith("kabina_windy"); } var s = f.sharedMesh.bounds.size; if (!w || Mathf.Max(s.x, s.y, s.z) < .5f) continue; f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; win++; }
        File.WriteAllLines(Path.Combine(Paczki, "..", "pilot", "statki_kolizje_" + st.name + ".txt"), naz.OrderByDescending(q => q.Value).Select(q => q.Value + " " + q.Key)); return "części wind z kolizją " + win + ", sal " + sal + " (bez żadnej kolizji " + bez + "), punktów " + pr + ", dziur w kolizjach " + dziur + ", dołożone " + dod + " [" + string.Join(", ", naz.OrderByDescending(q => q.Value).Take(8).Select(q => q.Key + " " + q.Value)) + "], " + (DateTime.Now - t0).TotalSeconds.ToString("0") + " s; ";
    }
    // ŚWIATŁO SAL (właściciel, 22:38–22:50: „z kolorami jest problem duży”): każda sala dostaje swoją grupę, a jej lampy razem tyle mocy, żeby biała ściana była biała, a nie przepalona
    static string Lampy(Transform st, BraxStatekMost m, Transform zew)
    {
        BraxURP.Grupy(); var sal = st.GetComponentsInChildren<LODGroup>(true).Where(g => !(zew && g.transform.IsChildOf(zew)) && g.GetLODs()[0].renderers.Any(r => r)).ToList(); var ob = sal.Select((g, i) => new Bounds(st.TransformPoint(m.sale[i]), (m.saleWym[i] + Vector3.one * 1.2f) * K)).ToList(); var ko = new int[sal.Count]; int zajete = 0; uint wsz = 0; for (int c = 0; c < 14; c++) wsz |= 1u << (10 + c);
        for (int i = 0; i < sal.Count; i++) { var za = new HashSet<int>(); for (int j = 0; j < i; j++) if (ob[i].Intersects(ob[j])) za.Add(ko[j]); int c = 0; while (c < 14 && za.Contains(c)) c++; if (c == 14) { c = i % 14; zajete++; } ko[i] = c; }
        foreach (var r in st.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = 1u | (r.GetComponentsInParent<LODGroup>(true).Length == 0 ? wsz : 0u); var nr = new Dictionary<Light, int>(); float smin = 1e9f, smax = 0f, srednia = 0f; int nl = 0;
        for (int i = 0; i < sal.Count; i++)
        {
            uint bit = 1u << (10 + ko[i]); foreach (var r in sal[i].GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = 1u | bit; var ls = sal[i].GetComponentsInChildren<Light>(true); if (ls.Length == 0) continue; var b = new Bounds(st.TransformPoint(m.sale[i]), m.saleWym[i] * K); double e = 0; int np = 0;
            for (int x = 0; x < 9; x++) for (int z = 0; z < 9; z++) { var p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, (x + .5f) / 9f), Mathf.Min(b.min.y + 1f * K, b.center.y), Mathf.Lerp(b.min.z, b.max.z, (z + .5f) / 9f)); float s = 0f; foreach (var l in ls) { var v = p - l.transform.position; float d2 = Mathf.Max(v.sqrMagnitude, .04f), q = d2 / (l.range * l.range); if (q >= 1f) continue; float a = (1f - q * q); a = a * a / d2; if (l.type == LightType.Spot) { float co = Vector3.Dot(v.normalized, l.transform.forward), cz = Mathf.Cos(l.spotAngle * .5f * Mathf.Deg2Rad), cw = Mathf.Cos(l.innerSpotAngle * .5f * Mathf.Deg2Rad); float w = Mathf.Clamp01((co - cz) / Mathf.Max(.001f, cw - cz)); a *= w * w; } s += l.intensity * a * l.color.linear.grayscale; } e += s; np++; }
            float sr = (float)(e / np); string n = sal[i].name.ToLowerInvariant(); float cel = n.Contains("klub_nocny") || n.Contains("eklipsa") || n.Contains("teatr") || n.Contains("planetarium") ? .3f : n.Contains("bar") || n.Contains("kasyno") || n.Contains("winiarnia") || n.Contains("biliard") || n.Contains("bilard") ? .5f : n.Contains("kajuta") || n.Contains("apartament") || n.Contains("loft") || n.Contains("salon") ? .6f : .72f; float sk = sr > .0001f ? Mathf.Clamp(cel * (cel > .35f ? .5f : .85f) / sr, .02f, 4f) : 1f; smin = Mathf.Min(smin, sk); smax = Mathf.Max(smax, sk); srednia += sr;
            foreach (var l in ls) { nr[l] = i; l.intensity = Mathf.Min(l.intensity * sk, 5f); if (l.type == LightType.Spot) l.innerSpotAngle = l.spotAngle * .55f; Color.RGBToHSV(l.color, out float h, out float sa, out float va); if (cel > .35f) l.color = Color.HSVToRGB(h, sa * (h > .45f && h < .85f ? .24f : sa < .5f ? .6f : .8f), 1f); /* chłodne lampy udające dzień z okna barwiły białe ściany na fioletowo; w klubach kolor zostaje */ l.GetUniversalAdditionalLightData().renderingLayers = bit | BraxStatekMost.GrupaGracza; nl++; }
        }
        m.swiatloSala = m.swiatla.Select(l => nr.TryGetValue(l, out int i) ? i : -1).ToArray(); return "grup światła " + (ko.Length > 0 ? ko.Max() + 1 : 0) + " (na siłę " + zajete + "), jasność sal przed " + (srednia / Mathf.Max(1, sal.Count)).ToString("F2") + ", mnożniki " + smin.ToString("F2") + "–" + smax.ToString("F2") + ", lamp " + nl + "; ";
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

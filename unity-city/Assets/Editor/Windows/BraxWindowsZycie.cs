#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// MONTAŻ ŻYCIA MIASTA (tylko Windows). Czyta plan mieszkańców, przechodzi po kolei przez wszystkie sceny miasta i zbiera z nich to, co naprawdę stoi: podłogi i ściany
// (siatka chodzenia), krzesła i leżaki, klatki obu aren, trybuny byków, limuzynę. Potem stawia ludzi, ich auta, taksówki, autobus i radiowóz w głównej scenie.
// Braki, bez których życie działa (np. jeden model auta), są w dzienniku jako DO POPRAWKI; brak ludzi albo siatki zatrzymuje montaż.
public static class BraxWindowsZycie
{
    public const string Nazwa = "MIASTO MISTRZÓW | ŻYCIE MIASTA"; const string Modele = "Assets/Windows/Modele/Zycie/Postacie/", Auta = "Assets/Windows/Modele/Zycie/Auta/", Kat = "Assets/PlayableGenerated/Mistrzowie/Zycie"; static float K => BraxClaudeOsiedle.K;
    static readonly List<NavMeshBuildSource> zrodla = new List<NavMeshBuildSource>(); static readonly List<Siedz> siedziska = new List<Siedz>(); static readonly Dictionary<string, (Vector3 p, float r)> klatki = new Dictionary<string, (Vector3, float)>(); static readonly Dictionary<string, Bounds> obiekty = new Dictionary<string, Bounds>(); static readonly List<Bounds> cele = new List<Bounds>(); static Vector3? pokaz; static GameObject limuzyna; static readonly List<string> uwagi = new List<string>();
    struct Siedz { public Vector3 p; public float kat, y; public bool lezy; }
    static void Uwaga(string s) { uwagi.Add(s); Debug.LogWarning("BRAX_ZYCIE DO POPRAWKI " + s); }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    public static void Wstaw(Scene main)
    {
        if (main.GetRootGameObjects().Any(g => g.name == Nazwa)) throw new InvalidOperationException("Życie miasta już wstawione"); zrodla.Clear(); siedziska.Clear(); klatki.Clear(); obiekty.Clear(); cele.Clear(); uwagi.Clear(); pokaz = null; limuzyna = null; Directory.CreateDirectory(Kat); AssetDatabase.Refresh();
        Importy(); praca.Clear(); galeria = null; BraxWindowsObsada.Wyczysc(); if (BraxWindowsObsada.Jest) BraxWindowsObsada.Importy(); var plan = File.ReadAllLines("Assets/Windows/Zycie/Resources/ZycieMM/plan.txt"); var nazwyObiektow = plan.Where(l => l.StartsWith("M|")).Select(l => l.Split('|')).Where(f => !(f[3].Length > 0 && (char.IsDigit(f[3][0]) || f[3][0] == '-'))).Select(f => string.Join("|", f.Skip(3).Take(f.Length - 5)).Trim()).Distinct().ToArray();
        // sceny po kolei: otwarta tylko jedna dzielnica naraz, żeby starczyło pamięci
        Zbierz(main, nazwyObiektow); foreach (var p in BraxChampionsPodzial.Sceny()) { if (!File.Exists(p)) continue; var s = EditorSceneManager.OpenScene(p, OpenSceneMode.Additive); try { SceneManager.SetActiveScene(main); Zbierz(s, nazwyObiektow, main); } finally { EditorSceneManager.CloseScene(s, true); } }
        Debug.Log("BRAX_ZYCIE zebrane: kolizji " + zrodla.Count + ", siedzisk " + siedziska.Count + ", klatek " + klatki.Count + ", obiektów " + obiekty.Count + "/" + nazwyObiektow.Length);
        var root = new GameObject(Nazwa); SceneManager.MoveGameObjectToScene(root, main); root.SetActive(false); var z = root.AddComponent<BraxZycie>(); z.K = K; z.poziomMorza = -2f * K; Cela(root.transform);
        z.nav = Siatka(); var inst = NavMesh.AddNavMeshData(z.nav);
        try { z.miejsca = Miejsca(plan, root.transform).Concat(Prace(plan)).ToArray(); Sala(root.transform); z.osoby = Osoby(plan, root.transform, z); Pojazdy(root, z); Reszta(root, z); }
        finally { inst.Remove(); }
        foreach (var t in new[] { typeof(BraxEkipaMM), typeof(BraxLigaMM), typeof(BraxPolicjaMM), typeof(BraxProgramMM), typeof(BraxMorzeMM), typeof(BraxEtatyMM), typeof(BraxBrudMM), typeof(BraxGodzinyMM), typeof(BraxObslugaMM), typeof(BraxZycieHud), typeof(BraxMapaMM) }) root.AddComponent(t);
        root.SetActive(true); Directory.CreateDirectory("../mistrzowie-evidence"); File.WriteAllLines("../mistrzowie-evidence/zycie.txt", new[] { "osób " + z.osoby.Length + ", miejsc " + z.miejsca.Length }.Concat(z.miejsca.Select(m => m.nazwa + " punktów " + m.punkty.Length + " siedzisk " + m.siedzenia.Length)).Concat(uwagi.Select(u => "DO POPRAWKI " + u)));
        Debug.Log("BRAX_ZYCIE wstawione: osób " + z.osoby.Length + ", miejsc " + z.miejsca.Length + ", uwag " + uwagi.Count);
    }

    // ---------------- zbieranie ze scen ----------------
    static bool Drzwi(Collider c)
    {
        for (var t = c.transform; t; t = t.parent) { string n = t.name.ToLowerInvariant(); if (n.Contains("drzwi") || n.StartsWith("door") || n.Contains("_door") || n.Contains(" door") || n.Contains("skrzydło") || n.Contains("skrzydlo") || n.StartsWith("brama ") || n.Contains("szlaban") || n.StartsWith("ramię •")) return true; foreach (var m in t.GetComponents<MonoBehaviour>()) if (m) { string k = m.GetType().Name; if (k.Contains("Drzwi") || k.Contains("Door") || k.Contains("Winda")) return t == c.transform || k.Contains("Sluzb") || !k.Contains("Budynek") && t.GetComponentsInChildren<Collider>(true).Length < 8; } if (t.parent && t.parent.childCount > 60) break; }
        return false;
    }
    static void Zbierz(Scene s, string[] nazwy, Scene? main = null)
    {
        Physics.SyncTransforms(); foreach (var g in s.GetRootGameObjects())
        {
            foreach (var c in g.GetComponentsInChildren<Collider>(false))
            {
                if (!c.enabled || c.isTrigger || c is CharacterController || c is WheelCollider || c is TerrainCollider || c.bounds.max.y < -3.2f * K || c.bounds.min.y > 70f * K) continue; if (c.GetComponentInParent<BraxPatrolMiasta>() || c.GetComponentInParent<BraxGymPlayer>() || c.GetComponentInParent<BraxRejsStatku>() || c.GetComponentInParent<BraxVessel>()) continue;
                bool ruchome = c.GetComponentInParent<Rigidbody>() || c.GetComponentInParent<BraxChampionsCar>(); if (!ruchome && Drzwi(c)) continue; var src = new NavMeshBuildSource { area = ruchome ? 1 : 0, transform = c.transform.localToWorldMatrix };
                if (c is MeshCollider m) { if (!m.sharedMesh || m.sharedMesh.vertexCount < 3) continue; src.shape = NavMeshBuildSourceShape.Mesh; src.sourceObject = m.sharedMesh; }
                else if (c is BoxCollider b) { src.shape = NavMeshBuildSourceShape.Box; src.size = b.size; src.transform *= Matrix4x4.Translate(b.center); }
                else if (c is SphereCollider q) { src.shape = NavMeshBuildSourceShape.Sphere; src.size = Vector3.one * q.radius * 2f; src.transform *= Matrix4x4.Translate(q.center); }
                else if (c is CapsuleCollider k) { src.shape = NavMeshBuildSourceShape.Capsule; src.size = new Vector3(k.radius * 2f, k.height, k.radius * 2f); src.transform *= Matrix4x4.Translate(k.center) * Matrix4x4.Rotate(k.direction == 0 ? Quaternion.Euler(0, 0, 90) : k.direction == 2 ? Quaternion.Euler(90, 0, 0) : Quaternion.identity); }
                else continue; zrodla.Add(src);
            }
            foreach (var q in g.GetComponentsInChildren<BraxSeat>(true)) { if (q.GetComponentInParent<BraxChampionsCar>() || q.GetComponentInParent<BraxVessel>() || q.GetComponentInParent<BraxRejsStatku>()) continue; siedziska.Add(new Siedz { p = q.transform.position, kat = q.transform.eulerAngles.y, y = q.surfaceY != 0f ? q.surfaceY : q.transform.position.y, lezy = q.lie }); }
            foreach (var a in g.GetComponentsInChildren<BraxArena2Miejsca>(true)) if (a.miejsca != null) foreach (var f in a.miejsca) { var p = a.transform.TransformPoint(f.stopa + Vector3.up * (f.VIP ? .505f : .477f)); siedziska.Add(new Siedz { p = p, kat = (a.transform.rotation * Quaternion.Euler(0, f.kat, 0)).eulerAngles.y, y = p.y }); }
            foreach (var q in g.GetComponentsInChildren<BraxMiejscePracy>(true)) { praca.Add((q.sklep, q.rodzaj, q.transform.position, q.transform.eulerAngles.y)); if (!galeria.HasValue && q.transform.parent) { var b = new Bounds(q.transform.position, Vector3.zero); foreach (var r in q.transform.parent.GetComponentsInChildren<Renderer>(true)) if (r.bounds.size.magnitude < 400f * K) b.Encapsulate(r.bounds); galeria = b; } }
            foreach (var q in g.GetComponentsInChildren<BraxSedziaGali>(true)) klatki["KLATKA" + q.arena] = (q.transform.position, q.promien * Mathf.Abs(q.transform.lossyScale.x)); foreach (var q in g.GetComponentsInChildren<BraxChampionsPokazWawer>(true)) pokaz = q.transform.position;
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                foreach (var n in nazwy) if (!obiekty.ContainsKey(n) && t.name.StartsWith(n, StringComparison.Ordinal)) { var r = t.GetComponentsInChildren<Renderer>(true); if (r.Length == 0) continue; var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); obiekty[n] = b; }
                if (g.name == BraxSluzbyMM.Policja) { string n = t.name.ToLowerInvariant(); if ((n.Contains("cela") || n.Contains("areszt") || n.Contains("więzi") || n.Contains("wiezi") || n.Contains("zatrzyman")) && t.TryGetComponent<Renderer>(out var r)) cele.Add(r.bounds); }
            }
            if (!limuzyna && main.HasValue) foreach (var p in g.GetComponentsInChildren<BraxPrestigePokaz>(true)) if (p.imperial && p.model) { try { limuzyna = Limuzyna(p, main.Value); } catch (Exception e) { Uwaga("limuzyna: " + e.Message); } }
        }
    }

    // ---------------- siatka chodzenia ----------------
    static NavMeshData Siatka()
    {
        // jezdnia jest dozwolona, ale droga: ludzie idą chodnikami i przechodzą na skrzyżowaniach
        void Droga(float x0, float z0, float x1, float z1) => zrodla.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, area = 3, size = new Vector3((x1 - x0) * K, 3f * K, (z1 - z0) * K), transform = Matrix4x4.Translate(new Vector3((x0 + x1) * .5f * K, .4f * K, (z0 + z1) * .5f * K)) });
        const float p = 9.6f, s = 19f; var X = BraxUlice.X; var Z = BraxUlice.Z; for (int j = 0; j < Z.Length; j++) for (int i = 0; i < X.Length; i++) { Droga(X[i] - p, Z[j] - p, X[i] + p, Z[j] + p); if (i + 1 < X.Length) Droga(X[i] + s, Z[j] - p, X[i + 1] - s, Z[j] + p); if (j + 1 < Z.Length) Droga(X[i] - p, Z[j] + s, X[i] + p, Z[j + 1] - s); }
        var u = NavMesh.GetSettingsByIndex(0); u.agentRadius = .27f * K; u.agentHeight = 1.7f * K; u.agentClimb = .36f * K; u.agentSlope = 40f; u.minRegionArea = 2.5f; u.overrideVoxelSize = true; u.voxelSize = .115f; u.overrideTileSize = true; u.tileSize = 256; u.maxJobWorkers = 0;
        var g = new Bounds(); g.SetMinMax(new Vector3(-205f, -2.9f, -262f) * K, new Vector3(1245f, 46f, 1185f) * K); var zegar = System.Diagnostics.Stopwatch.StartNew(); var d = NavMeshBuilder.BuildNavMeshData(u, zrodla, g, Vector3.zero, Quaternion.identity); if (!d) throw new InvalidOperationException("Siatka chodzenia nie powstała"); d.name = "Siatka chodzenia"; string f = Kat + "/SiatkaChodzenia.asset"; AssetDatabase.DeleteAsset(f); AssetDatabase.CreateAsset(d, f); zrodla.Clear(); Debug.Log("BRAX_ZYCIE siatka chodzenia: " + zegar.Elapsed.TotalSeconds.ToString("F0") + " s, plik " + (new FileInfo(f).Length >> 20) + " MB"); return d;
    }
    static readonly NavMeshPath sciezka = new NavMeshPath();
    static bool Na(Vector3 p, float r, out Vector3 w) { if (NavMesh.SamplePosition(p, out var h, r, NavMesh.AllAreas)) { w = h.position; return true; } w = p; return false; }
    static bool Dojdzie(Vector3 a, Vector3 b, out float dl) { dl = 0f; if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, sciezka) || sciezka.status != NavMeshPathStatus.PathComplete) return false; var c = sciezka.corners; for (int i = 1; i < c.Length; i++) dl += Vector3.Distance(c[i - 1], c[i]); return true; }

    // ---------------- miejsca ----------------
    static BraxZycie.Miejsce[] Miejsca(string[] plan, Transform root)
    {
        var w = new List<BraxZycie.Miejsce>(); Vector3 miasto = new Vector3(560f, .2f, -136f) * K; if (!Na(miasto, 12f, out miasto)) throw new InvalidOperationException("Na promenadzie nie ma siatki chodzenia");
        foreach (var l in plan.Where(l => l.StartsWith("M|")))
        {
            var f = l.Split('|'); string n = f[1], rodz = f[2], opis = f[f.Length - 1], par = string.Join("|", f.Skip(3).Take(f.Length - 5)).Trim(); var m = new BraxZycie.Miejsce { nazwa = n, rodzaj = rodz, lekko = f[f.Length - 2] == "1", opis = opis }; w.Add(m); if (rodz == "auto" || rodz == "morze") continue; Rect r;
            if (rodz == "byki") { if (!pokaz.HasValue) { Uwaga("nie ma trybun byków"); r = Prost(248f, 1078f, 14f, 10f); } else { var c = pokaz.Value / K; r = Rect.MinMaxRect(c.x - 14f, c.z - 23.5f, c.x + 14f, c.z - 3.5f); m.rodzaj = "ulica"; } }
            else if (par.Length > 0 && (char.IsDigit(par[0]) || par[0] == '-')) { var q = par.Split(' ').Select(F).ToArray(); r = Rect.MinMaxRect(q[0], q[1], q[2], q[3]); }
            else if (obiekty.TryGetValue(par, out var b)) r = Rect.MinMaxRect(b.min.x / K, b.min.z / K, b.max.x / K, b.max.z / K); else { Uwaga("nie znaleziono " + par); r = Prost(980f, 1050f, 10f, 10f); }
            if (rodz == "dach") { Dach(m); continue; } if (rodz == "woda") { Morze(m, r); continue; } float y0 = !(par.Length > 0 && (char.IsDigit(par[0]) || par[0] == '-')) && obiekty.TryGetValue(par, out var bo) ? bo.min.y / K + .2f : .2f; float y = .16f * K; m.srodek = new Vector3(r.center.x * K, y, r.center.y * K); m.polX = r.width * .5f * K; m.polZ = r.height * .5f * K; m.promien = Mathf.Max(m.polX, m.polZ);
            bool srod = rodz == "wnetrze"; var pkt = new List<Vector3>(); float krok = Mathf.Clamp(Mathf.Sqrt(r.width * r.height / 46f), 1.5f, 9f); float odsun = srod ? Mathf.Min(1.4f, r.width * .1f) : 0f; int nr = 0;
            for (float z = r.yMin + odsun + krok * .5f; z < r.yMax - odsun; z += krok) for (float x = r.xMin + odsun + krok * .5f + (nr++ % 2) * krok * .3f; x < r.xMax - odsun; x += krok) foreach (float wy in rodz == "ulica" || rodz == "byki" ? new[] { .2f, 1.6f, 3.4f, -1f } : rodz == "piasek" ? new[] { -.6f, .4f, -1.6f } : new[] { .25f, .9f }) if (Na(new Vector3(x, wy, z) * K, .8f * K, out var h) && Mathf.Abs(h.x - x * K) < .75f * K && Mathf.Abs(h.z - z * K) < .75f * K) { pkt.Add(h); break; }
            // zostaje największa grupa punktów połączonych ze sobą, a na dworze tylko te, do których da się dojść z promenady
            if (rodz != "dom") { var gr = Grupa(pkt, srod ? (Vector3?)null : miasto); if (gr.Count >= 3) pkt = gr; else if (!srod) Uwaga(n + ": punkty bez połączenia z miastem"); }
            m.wejscie = Wejscie(r, pkt, miasto, rodz == "byki" ? "ulica" : rodz, y0); if (rodz != "ulica" && rodz != "piasek" || rodz == "byki") m.srodek.y = m.wejscie.y; m.punkty = rodz == "dom" ? new Vector3[0] : pkt.OrderBy(p => Mathf.Repeat(p.x * 12.9898f + p.z * 78.233f, 1f)).Take(60).ToArray(); if (rodz != "dom" && m.punkty.Length == 0) { Uwaga(n + ": brak punktów"); m.punkty = new[] { m.wejscie }; }
            if (rodz != "dom") m.siedzenia = Siedzenia(r, rodz, n, klatki.TryGetValue(n == "ARENA1" ? "KLATKA1" : n == "ARENA2" ? "KLATKA2" : "", out var kl) ? kl.p : (Vector3?)null);
        }
        BraxZycie.Miejsce M(string n) => w.First(q => q.nazwa == n);
        foreach (var kv in klatki) w.Add(new BraxZycie.Miejsce { nazwa = kv.Key, rodzaj = "wnetrze", lekko = true, opis = "klatka", srodek = kv.Value.p, wejscie = kv.Value.p, promien = Mathf.Max(2.6f * K, kv.Value.r - .45f * K) }); foreach (var a in new[] { "1", "2" }) if (!klatki.ContainsKey("KLATKA" + a)) Uwaga("nie ma klatki w arenie " + a);
        foreach (var (kol, od) in new[] { ("KOLEJKA1", "ARENA1"), ("KOLEJKA2", "ARENA2"), ("KOLEJKA_PULS", "PULS") }) Kolejka(w, kol, M(od));
        foreach (var n in new[] { "ARENA1", "ARENA2" }) if (klatki.TryGetValue(n == "ARENA1" ? "KLATKA1" : "KLATKA2", out var k)) M(n).wejscie = k.p;      // kibice patrzą na klatkę, punkty stania liczone już wcześniej
        if (pokaz.HasValue) M("BYKI").wejscie = pokaz.Value; w.Add(new BraxZycie.Miejsce { nazwa = "DJ_PULS", rodzaj = "wnetrze", srodek = new Vector3(720f, 1.38f, 144.6f) * K, wejscie = new Vector3(720f, 1.38f, 144.6f) * K });
        var ce = new BraxZycie.Miejsce { nazwa = "CELE", rodzaj = "wnetrze", opis = "areszt" }; var cp = root.Find("Areszt"); ce.punkty = Enumerable.Range(0, cp.childCount).Select(i => cp.GetChild(i)).Where(t => t.name.StartsWith("miejsce")).Select(t => t.position).ToArray(); foreach (var b in cele) if (Na(new Vector3(b.center.x, b.min.y + .1f, b.center.z), 1.2f * K, out var h)) { ce.punkty = new[] { h }.Concat(ce.punkty).ToArray(); break; } ce.srodek = ce.wejscie = ce.punkty[0]; w.Add(ce);
        foreach (var m in w) if (!string.IsNullOrEmpty(m.rodzaj) && m.rodzaj != "auto" && m.rodzaj != "morze" && m.promien < .1f) m.promien = 3f * K; return w.ToArray();
    }
    // ---------------- lady i sale sklepów galerii: znaczniki BraxMiejscePracy z generatora -> miejsca „praca”, kasa pierwsza ----------------
    static readonly List<(string sklep, string rodzaj, Vector3 p, float kat)> praca = new List<(string, string, Vector3, float)>(); static Bounds? galeria;
    static List<BraxZycie.Miejsce> Prace(string[] plan)
    {
        var w = new List<BraxZycie.Miejsce>(); foreach (var l in plan.Where(l => l.StartsWith("P|")))
        {
            var f = l.Split('|'); string n = f[1], sklep = f[2], rodz = f.Length > 3 ? f[3] : ""; var pk = new List<Vector3>(); var ka = new List<float>(); foreach (var q in praca.Where(q => q.sklep == sklep && (rodz == "" || rodz.Split(',').Contains(q.rodzaj))).OrderBy(q => q.rodzaj == "kasa" ? 0 : q.rodzaj == "sala" ? 1 : 2)) if (Na(q.p + Vector3.up * .1f * K, 1.7f * K, out var h) && Mathf.Abs(h.y - q.p.y) < 1.2f * K) { pk.Add(h); ka.Add(q.kat); }
            if (pk.Count == 0) { Uwaga("sklep bez miejsca pracy: " + sklep); continue; } var m = new BraxZycie.Miejsce { nazwa = n, rodzaj = "praca", opis = f[f.Length - 1], punkty = pk.ToArray(), katy = ka.ToArray(), srodek = pk[0], wejscie = pk[0], promien = 7f * K, polX = 6f * K, polZ = 6f * K }; w.Add(m);
        }
        Debug.Log("BRAX_OBSADA miejsca pracy: znaczników " + praca.Count + ", sklepów " + w.Count); return w;
    }
    static void Sala(Transform root) { if (!galeria.HasValue) return; var s = new GameObject("Galeria | światło dla ludzi").AddComponent<BraxSala>(); s.transform.SetParent(root, false); var b = galeria.Value; b.Expand(new Vector3(-3f, 0f, -3f) * K); s.obszar = b; }
    static Rect Prost(float x, float z, float a, float b) => Rect.MinMaxRect(x - a, z - b, x + a, z + b);
    static List<Vector3> Grupa(List<Vector3> p, Vector3? zMiasta) { if (zMiasta.HasValue) return p.Where(q => Dojdzie(zMiasta.Value, q, out _)).ToList(); var naj = new List<Vector3>(); var reszta = new List<Vector3>(p); for (int i = 0; i < 6 && reszta.Count > naj.Count; i++) { var a = reszta[0]; var g = reszta.Where(q => Dojdzie(a, q, out _)).ToList(); if (g.Count == 0) g.Add(a); if (g.Count > naj.Count) naj = g; reszta = reszta.Except(g).ToList(); if (reszta.Count == 0) break; } return naj; }
    static Vector3 Wejscie(Rect r, List<Vector3> pkt, Vector3 miasto, string rodz, float y0 = .2f)
    {
        if (rodz == "ulica" || rodz == "piasek") return pkt.Count > 0 ? pkt.OrderBy(p => (p - new Vector3(r.center.x * K, p.y, r.center.y * K)).sqrMagnitude).First() : new Vector3(r.center.x * K, .16f * K, r.center.y * K);
        // budynek: punkt na zewnątrz, z którego najkrócej do środka; dom: najbliżej ulicy
        Vector3 naj = Vector3.zero; float nd = 1e9f; var wew = pkt.Count > 0 ? pkt.OrderBy(p => (p - new Vector3(r.center.x * K, p.y, r.center.y * K)).sqrMagnitude).First() : Vector3.zero; bool dom = rodz == "dom"; foreach (float o in new[] { 2.5f, 5f, 9f }) { float ob = 2f * (r.width + r.height + 4f * o); for (float s = 0f; s < ob; s += 4f) { float a = r.width + 2f * o, b = r.height + 2f * o, x = r.xMin - o, z = r.yMin - o; if (s < a) x += s; else if (s < a + b) { x += a; z += s - a; } else if (s < 2f * a + b) { x += a - (s - a - b); z += b; } else z += b - (s - 2f * a - b); Vector3 h = default; bool ma = false; foreach (float y in new[] { y0, y0 + 1.5f, y0 + 3.2f }) if (Na(new Vector3(x, y, z) * K, 1f * K, out h) && h.y < (y0 + 4f) * K && Dojdzie(miasto, h, out _)) { ma = true; break; } else if (y0 < .3f) break; if (!ma) continue; float d; if (dom || pkt.Count == 0) d = Ulica(x, z); else if (!Dojdzie(h, wew, out d)) d = 4000f + (h - wew).magnitude; if (d < nd) { nd = d; naj = h; } } if (nd < 1e8f && (dom || nd < 4000f)) break; }
        if (nd > 1e8f) { Uwaga("wejście: nic wokół " + r); return new Vector3(r.center.x * K, .16f * K, (r.yMin - 4f) * K); } return naj;
    }
    static float Ulica(float x, float z) => Mathf.Min(BraxUlice.X.Min(q => Mathf.Abs(q - x)), BraxUlice.Z.Min(q => Mathf.Abs(q - z)));
    static BraxZycie.Siedz[] Siedzenia(Rect r, string rodz, string n, Vector3? klatka)
    {
        var o = Rect.MinMaxRect(r.xMin - 1f, r.yMin - 1f, r.xMax + 1f, r.yMax + 1f); if (rodz == "ulica" && n != "BYKI") o = Rect.MinMaxRect(r.xMin - 3f, r.yMin - 7f, r.xMax + 3f, r.yMax + 7f); var l = siedziska.Where(q => o.Contains(new Vector2(q.p.x, q.p.z) / K) && q.p.y > -3f * K && q.p.y < 14f * K && (n == "BYKI" || klatka.HasValue || q.p.y < 3.6f * K)); if (klatka.HasValue) l = l.Where(q => Vector3.Distance(q.p, klatka.Value) > 4f * K).OrderBy(q => (q.p - klatka.Value).sqrMagnitude); else l = l.OrderBy(q => Mathf.Repeat(q.p.x * 7.13f + q.p.z * 3.77f, 1f)); var w = new List<BraxZycie.Siedz>();
        foreach (var q in l) { if (w.Count >= 40) break; var prz = Quaternion.Euler(0f, q.kat, 0f) * Vector3.forward; if (!Na(new Vector3(q.p.x, q.y - .4f * K, q.p.z) + prz * .55f * K, 1.6f * K, out var d)) { if (!klatka.HasValue && n != "BYKI") continue; d = new Vector3(q.p.x, q.y - .46f * K, q.p.z) + prz * .5f * K; } w.Add(new BraxZycie.Siedz { p = q.p, kat = q.kat, y = q.y, lezy = q.lezy, dojscie = d }); } return w.ToArray();
    }
    static void Kolejka(List<BraxZycie.Miejsce> w, string n, BraxZycie.Miejsce od)
    {
        var e = od.wejscie; var na = e - od.srodek; na.y = 0f; na = Mathf.Abs(na.x) / Mathf.Max(1f, od.polX) > Mathf.Abs(na.z) / Mathf.Max(1f, od.polZ) ? new Vector3(Mathf.Sign(na.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(na.z)); List<Vector3> naj = new List<Vector3>(); foreach (var kat in new[] { 0f, 90f, -90f, 45f, -45f }) { var k = Quaternion.Euler(0, kat, 0) * na; var l = new List<Vector3>(); for (int i = 0; i < 14; i++) { if (!Na(e + k * (1.6f + i * 1.0f) * K, .5f * K, out var h) || Mathf.Abs(h.y - e.y) > 1f * K) break; l.Add(h); } if (l.Count > naj.Count) naj = l; if (naj.Count >= 12) break; } if (naj.Count < 4) Uwaga(n + ": mało miejsca na kolejkę (" + naj.Count + ")"); if (naj.Count == 0) naj.Add(e);
        w.Add(new BraxZycie.Miejsce { nazwa = n, rodzaj = "ulica", opis = "kolejka do: " + od.opis, srodek = e, wejscie = e, punkty = naj.ToArray(), promien = 8f * K }); var bok = Vector3.Cross(Vector3.up, naj.Count > 1 ? (naj[1] - naj[0]).normalized : na); var br = new List<Vector3>(); foreach (float s in new[] { 1.1f, -1.1f }) if (Na(e + bok * s * K, .7f * K, out var h)) br.Add(h); if (br.Count == 0) br.Add(e); w.Add(new BraxZycie.Miejsce { nazwa = n + "_BRAMA", rodzaj = "ulica", opis = "wejście: " + od.opis, srodek = e, wejscie = naj[Mathf.Min(1, naj.Count - 1)], punkty = br.ToArray(), promien = 3f * K });
    }
    static void Morze(BraxZycie.Miejsce m, Rect r)
    {
        var brzeg = new List<Vector3>(); var woda = new List<BraxZycie.Siedz>(); for (float x = r.xMin; x <= r.xMax; x += 11f) { for (float z = r.yMin; z < r.yMin + 45f; z += 1.5f) if (Na(new Vector3(x, -1.4f, z) * K, 1.3f * K, out var h) && Mathf.Abs(h.x / K - x) < 1.2f) { brzeg.Add(h); woda.Add(new BraxZycie.Siedz { p = new Vector3(x * K, -2f * K, h.z - (15f + x % 7f) * K) }); break; } } if (brzeg.Count < 2) { Uwaga("morze: brak zejścia do wody"); brzeg.Add(new Vector3(540f, -1f, -222f) * K); woda.Add(new BraxZycie.Siedz { p = new Vector3(540f, -2f, -240f) * K }); } m.punkty = brzeg.ToArray(); m.siedzenia = woda.ToArray(); m.srodek = new Vector3(r.center.x, -2f, r.center.y) * K; m.wejscie = brzeg[0]; m.promien = 50f * K;
    }
    // dach na ustawkę: największy płaski fragment siatki chodzenia 5–22 m nad ziemią, bez połączenia z ulicą; pod budynkiem miejsce wejścia
    static void Dach(BraxZycie.Miejsce m)
    {
        float naj = 0f; foreach (var r in new[] { new Rect(845, 780, 80, 70), new Rect(870, 130, 140, 90), new Rect(205, 120, 60, 30), new Rect(1008, 690, 44, 40), new Rect(300, 462, 72, 50), new Rect(476, -44, 108, 86) }) for (float x = r.xMin + 8f; x < r.xMax - 8f; x += 6f) for (float z = r.yMin + 8f; z < r.yMax - 8f; z += 6f) for (float y = 6f; y < 23f; y += 3f)
        {
            if (!Na(new Vector3(x, y, z) * K, 1.4f * K, out var h) || h.y < 4.5f * K) continue; float pr = 11f * K; for (int a = 0; a < 12; a++) { var k = Quaternion.Euler(0, a * 30f, 0) * Vector3.forward; if (NavMesh.Raycast(h, h + k * 11f * K, out var g, NavMesh.AllAreas)) pr = Mathf.Min(pr, g.distance); } if (pr <= naj || Physics.Raycast(h + Vector3.up * .5f, Vector3.up, 12f * K)) continue; naj = pr; m.srodek = h; m.promien = pr; m.wejscie = Wejscie(r, new List<Vector3>(), new Vector3(560f, .2f, -136f) * K, "dom");
        }
        if (naj < 4.5f * K) { Uwaga("dach: brak płaskiego dachu na ustawkę"); m.punkty = new Vector3[0]; return; } var l = new List<Vector3> { m.srodek + Vector3.forward * naj * .7f }; for (int i = 0; i < 9; i++) { var p = m.srodek + Quaternion.Euler(0, i * 40f, 0) * Vector3.forward * naj * (i % 2 == 0 ? .35f : .6f); if (Na(p, .8f * K, out var h)) l.Add(h); } if (Na(l[0], 1f * K, out var q0)) l[0] = q0; m.punkty = l.ToArray(); Debug.Log("BRAX_ZYCIE dach: " + (m.srodek / K).ToString("F0") + ", promień " + (naj / K).ToString("F1") + " m");
    }

    // ---------------- areszt pod komisariatem: trzy cele z kratą, ławką i lampą ----------------
    static void Cela(Transform root)
    {
        var g = new GameObject("Areszt").transform; g.SetParent(root, false); var baza = new Vector3(330f, -9f, 426f) * K; g.position = baza; Material Mat(string n, Color c, float gl, float me = 0f) { var m = new Material(Shader.Find("Standard")) { name = n, color = c }; m.SetFloat("_Glossiness", gl); m.SetFloat("_Metallic", me); AssetDatabase.DeleteAsset(Kat + "/" + n + ".mat"); AssetDatabase.CreateAsset(m, Kat + "/" + n + ".mat"); return m; }
        var beton = Mat("Areszt_beton", new Color(.55f, .56f, .55f), .12f); var pod = Mat("Areszt_podloga", new Color(.30f, .31f, .32f), .28f); var stal = Mat("Areszt_stal", new Color(.23f, .25f, .27f), .55f, .8f); var drewno = Mat("Areszt_lawka", new Color(.36f, .25f, .16f), .25f);
        void B(string n, Vector3 p, Vector3 s, Material m, bool kol = true) { var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = n; o.transform.SetParent(g, false); o.transform.localPosition = p * K; o.transform.localScale = s * K; o.GetComponent<Renderer>().sharedMaterial = m; if (!kol) Object.DestroyImmediate(o.GetComponent<Collider>()); }
        B("podłoga", new Vector3(0, -.1f, 0), new Vector3(12.4f, .2f, 7.4f), pod); B("sufit", new Vector3(0, 3.1f, 0), new Vector3(12.4f, .2f, 7.4f), beton); B("ściana tył", new Vector3(0, 1.5f, 3.6f), new Vector3(12.4f, 3f, .2f), beton); B("ściana przód", new Vector3(0, 1.5f, -3.6f), new Vector3(12.4f, 3f, .2f), beton); B("ściana L", new Vector3(-6.1f, 1.5f, 0), new Vector3(.2f, 3f, 7.4f), beton); B("ściana P", new Vector3(6.1f, 1.5f, 0), new Vector3(.2f, 3f, 7.4f), beton);
        for (int i = 0; i < 2; i++) B("ścianka", new Vector3(-2f + i * 4f, 1.5f, 1.8f), new Vector3(.18f, 3f, 3.5f), beton); for (int i = 0; i < 61; i++) B("krata", new Vector3(-6f + i * .2f, 1.5f, 0f), new Vector3(.028f, 3f, .028f), stal, false); foreach (float y in new[] { .08f, 1.05f, 2.1f, 2.92f }) B("poprzeczka", new Vector3(0, y, 0), new Vector3(12f, .06f, .045f), stal, false); var kr = new GameObject("krata kolizja").AddComponent<BoxCollider>(); kr.transform.SetParent(g, false); kr.size = new Vector3(12f, 3f, .14f) * K; kr.center = new Vector3(0, 1.5f, 0) * K;
        for (int i = 0; i < 3; i++) { float x = -4f + i * 4f; B("ławka", new Vector3(x, .45f, 3.15f), new Vector3(2.6f, .09f, .62f), drewno); B("noga", new Vector3(x - 1.1f, .2f, 3.15f), new Vector3(.09f, .42f, .5f), stal); B("noga", new Vector3(x + 1.1f, .2f, 3.15f), new Vector3(.09f, .42f, .5f), stal); var m = new GameObject("miejsce " + i).transform; m.SetParent(g, false); m.localPosition = new Vector3(x, 0f, 1.6f) * K; var l = new GameObject("lampa").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.localPosition = new Vector3(x, 2.75f, 1.1f) * K; l.type = LightType.Point; l.range = 7f * K; l.intensity = 1.05f; l.color = new Color(1f, .96f, .88f); B("oprawa", new Vector3(x, 2.95f, 1.1f), new Vector3(1.1f, .07f, .2f), Swiecacy(), false); }
    }
    static Material swiecacy; static Material Swiecacy() { if (swiecacy) return swiecacy; swiecacy = new Material(Shader.Find("Standard")) { name = "Areszt_lampa", color = Color.white }; swiecacy.EnableKeyword("_EMISSION"); swiecacy.SetColor("_EmissionColor", new Color(1.6f, 1.5f, 1.35f)); AssetDatabase.DeleteAsset(Kat + "/Areszt_lampa.mat"); AssetDatabase.CreateAsset(swiecacy, Kat + "/Areszt_lampa.mat"); return swiecacy; }

    // ---------------- pliki ----------------
    static void Importy()
    {
        AssetDatabase.StartAssetEditing(); int n = 0; try
        {
            foreach (var f in Directory.GetFiles(Modele).Concat(Directory.GetFiles("Assets/Windows/Modele/Zycie/Resources", "*.jpg", SearchOption.AllDirectories)).Append("Assets/Windows/Mapa/Resources/MapaMM/Mapa.jpg"))
            {
                string p = f.Replace('\\', '/'); var i = AssetImporter.GetAtPath(p); if (i is ModelImporter m) { m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importBlendShapes = true; m.importBlendShapeNormals = ModelImporterNormals.None; m.materialImportMode = ModelImporterMaterialImportMode.None; m.isReadable = false; m.importCameras = m.importLights = m.importVisibility = false; m.meshCompression = ModelImporterMeshCompression.Off; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.skinWeights = ModelImporterSkinWeights.Standard; m.addCollider = false; EditorUtility.SetDirty(m); AssetDatabase.WriteImportSettingsIfDirty(p); n++; continue; }
                if (!(i is TextureImporter t)) continue; bool gui = p.Contains("/Resources/"), nor = p.EndsWith("_n.jpg"), mim = p.EndsWith("_m.png"); t.textureType = nor ? TextureImporterType.NormalMap : gui ? TextureImporterType.Default : TextureImporterType.Default; t.sRGBTexture = !nor; t.isReadable = false; t.mipmapEnabled = !gui || p.EndsWith("Mapa.jpg"); t.streamingMipmaps = !gui; t.anisoLevel = 4; t.npotScale = TextureImporterNPOTScale.None; t.alphaIsTransparency = p.EndsWith("_wlosy.png"); t.wrapMode = gui ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                t.maxTextureSize = 4096; t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 4096, format = gui && !p.EndsWith("Mapa.jpg") ? TextureImporterFormat.RGB24 : nor ? TextureImporterFormat.BC5 : mim ? TextureImporterFormat.DXT5 : TextureImporterFormat.BC7, compressionQuality = 0 }); EditorUtility.SetDirty(t); AssetDatabase.WriteImportSettingsIfDirty(p); n++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); Debug.Log("BRAX_ZYCIE pliki ustawione: " + n); if (n < 300) throw new FileNotFoundException("Paczka mieszkańców niepełna: plików " + n);
    }
    static Texture2D Tex(string f) => AssetDatabase.LoadAssetAtPath<Texture2D>(Modele + f); static readonly Dictionary<string, Material> materialy = new Dictionary<string, Material>();
    static Material Mat(string klucz, string kolor, string normal, string mimika, bool wlosy)
    {
        if (materialy.TryGetValue(klucz, out var m) && m) return m; var c = Tex(kolor); if (!c) throw new FileNotFoundException("tekstura " + kolor); if (!wlosy) { var sh = Shader.Find("Braxhorn/Obsada Osiedla"); if (!sh) throw new InvalidOperationException("brak shadera obsady"); m = new Material(sh); m.SetFloat("_Gladkosc", 0f); m.SetFloat("_MetalMnoznik", 0f); if (mimika != null) m.SetTexture("_FaceTex", Tex(mimika)); m.SetTexture("_BumpMap", Tex(normal)); }
        else { m = new Material(Shader.Find("Standard")); m.SetFloat("_Mode", 1f); m.SetOverrideTag("RenderType", "TransparentCutout"); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", .42f); m.renderQueue = (int)RenderQueue.AlphaTest; m.SetFloat("_Glossiness", 0f); m.SetFloat("_Metallic", 0f); }
        m.mainTexture = c; m.name = klucz; m.enableInstancing = false; string f = Kat + "/" + klucz.Replace('@', '_') + ".mat"; AssetDatabase.DeleteAsset(f); AssetDatabase.CreateAsset(m, f); materialy[klucz] = m; return m;
    }

    // ---------------- postać na scenie ----------------
    static readonly Dictionary<string, string> Biped = Kosci(); static Dictionary<string, string> Kosci()
    {
        var d = new Dictionary<string, string> { ["Hips"] = "Bip01 Pelvis", ["Spine"] = "Bip01 Spine", ["Spine1"] = "Bip01 Spine1", ["Spine2"] = "Bip01 Spine2", ["Neck"] = "Bip01 Neck", ["Head"] = "Bip01 Head" }; foreach (var (s, x) in new[] { ("Left", "L"), ("Right", "R") }) { foreach (var (a, b) in new[] { ("Shoulder", "Clavicle"), ("Arm", "UpperArm"), ("ForeArm", "Forearm"), ("Hand", "Hand"), ("UpLeg", "Thigh"), ("Leg", "Calf"), ("Foot", "Foot"), ("ToeBase", "Toe0") }) d[s + a] = "Bip01 " + x + " " + b; int i = 0; foreach (var f in new[] { "Thumb", "Index", "Middle", "Ring", "Pinky" }) { for (int k = 1; k <= 3; k++) d[s + "Hand" + f + k] = "Bip01 " + x + " Finger" + i + (k == 1 ? "" : (k - 1).ToString()); i++; } } return d;
    }
    /// <summary>kości w pozie, w której model był skinowany: jedyna pewna poza spoczynkowa</summary>
    static void PozaSkinowania(GameObject g)
    {
        var d = new Dictionary<Transform, Matrix4x4>(); foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (!s.sharedMesh) continue; var bp = s.sharedMesh.bindposes; var b = s.bones; var mw = s.transform.localToWorldMatrix; for (int i = 0; i < b.Length && i < bp.Length; i++) if (b[i] && !d.ContainsKey(b[i])) d[b[i]] = mw * bp[i].inverse; } int Gleb(Transform t) { int n = 0; while (t) { n++; t = t.parent; } return n; }
        foreach (var kv in d.OrderBy(q => Gleb(q.Key))) { var m = kv.Value; Vector3 f = m.GetColumn(2), u = m.GetColumn(1); if (f.sqrMagnitude < 1e-12f || u.sqrMagnitude < 1e-12f) continue; kv.Key.SetPositionAndRotation(m.GetColumn(3), Quaternion.LookRotation(f.normalized, u.normalized)); }
    }
    static Func<string, Transform> Znajdz(GameObject g, bool ms) { var d = new Dictionary<string, Transform>(); foreach (var t in g.GetComponentsInChildren<Transform>(true)) { string n = t.name; int i = n.LastIndexOf(':'); if (i >= 0) n = n.Substring(i + 1); if (!d.ContainsKey(n)) d[n] = t; } return k => d.TryGetValue(ms ? (Biped.TryGetValue(k, out var b) ? b : k) : k, out var t) ? t : null; }
    [Serializable] sealed class Dane { public float h = 0f; }
    static BraxCialo Cialo(Transform rodzic, string model, float wzrost)
    {
        if (model.StartsWith("g_")) return BraxWindowsObsada.Cialo(rodzic, model, wzrost * K); string id = model.Split('@')[0]; bool ms = id.StartsWith("ms_"); var wz = AssetDatabase.LoadAssetAtPath<GameObject>(Modele + id + ".fbx"); if (!wz) throw new FileNotFoundException("model " + id); var obr = new GameObject(model).transform; obr.SetParent(rodzic, false); var g = Object.Instantiate(wz, obr, false); g.name = "model"; foreach (var a in g.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a); foreach (var a in g.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a); PozaSkinowania(g); var zn = Znajdz(g, ms); string n = model.Replace("@", "_odm_");
        var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>(true); if (smr.Length == 0) throw new InvalidDataException("bez siatki " + id);
        // przód modelu ku +Z: lewe biodro ma być po lewej (−X)
        var L = zn("LeftUpLeg"); var P = zn("RightUpLeg"); if (!L || !P) throw new InvalidDataException("bez nóg " + id); var praw = Vector3.ProjectOnPlane(P.position - L.position, Vector3.up).normalized; float kat = Vector3.SignedAngle(praw, obr.right, Vector3.up); g.transform.rotation = Quaternion.AngleAxis(kat, Vector3.up) * g.transform.rotation;
        // stopy na ziemi, wzrost z planu: mierzone na siatce, nie na kościach
        Bounds b = default; bool jest = false; foreach (var s in smr) { var bk = new Mesh(); s.BakeMesh(bk, true); var m = s.transform.localToWorldMatrix; foreach (var v in bk.vertices) { var w = m.MultiplyPoint3x4(v); if (!jest) { b = new Bounds(w, Vector3.zero); jest = true; } else b.Encapsulate(w); } Object.DestroyImmediate(bk); }
        if (!jest || b.size.y < 1e-4f) throw new InvalidDataException("pusta siatka " + id); float sk = wzrost * K / b.size.y; g.transform.localScale *= sk; var hp = zn("Hips").position; g.transform.position += new Vector3(rodzic.position.x - hp.x, 0f, rodzic.position.z - hp.z); float dol = float.MaxValue; foreach (var s in smr) { var bk = new Mesh(); s.BakeMesh(bk, true); var m = s.transform.localToWorldMatrix; foreach (var v in bk.vertices) dol = Mathf.Min(dol, m.MultiplyPoint3x4(v).y); Object.DestroyImmediate(bk); } g.transform.position += Vector3.up * (rodzic.position.y - dol);
        var c = obr.gameObject.AddComponent<BraxCialo>(); c.model = id; c.wzrost = wzrost * K; string blad = c.Ustaw(zn, 0f); if (blad != null) throw new InvalidDataException(id + ": " + blad);
        foreach (var s in smr)
        {
            var ma = s.sharedMaterials; if (ms) { for (int i = 0; i < ma.Length; i++) { string mn = (i < NazwyMat(id).Length ? NazwyMat(id)[i] : "body"); ma[i] = mn == "opacity" ? Mat(id + "_wlosy", id + "_wlosy.png", null, null, true) : Mat(n + "_" + mn, n + "_" + mn + "_k.jpg", id + "_" + mn + "_n.jpg", null, false); } } else { var mm = Mat(n, n + "_k.jpg", id + "_n.jpg", File.Exists(Modele + id + "_m.png") ? id + "_m.png" : null, false); for (int i = 0; i < ma.Length; i++) ma[i] = mm; } s.sharedMaterials = ma;
            s.shadowCastingMode = ShadowCastingMode.On; s.receiveShadows = true; s.updateWhenOffscreen = false; s.quality = SkinQuality.Bone4; s.skinnedMotionVectors = false; var lb = s.localBounds; lb.Expand(lb.size.magnitude * .55f); s.localBounds = lb; int sz = s.sharedMesh.GetBlendShapeIndex("BraxJaw"), wa = s.sharedMesh.GetBlendShapeIndex("BraxRound"); if (sz >= 0 && wa >= 0) { var mi = s.gameObject.AddComponent<BraxMimikaOsiedla>(); mi.twarz = s; mi.szczeka = sz; mi.wargi = wa; }
        }
        return c;
    }
    static readonly Dictionary<string, string[]> matMs = new Dictionary<string, string[]>(); static string[] NazwyMat(string id) { if (matMs.TryGetValue(id, out var m)) return m; string j = File.ReadAllText(Modele + id + ".json"); int i = j.IndexOf("\"mats\""); m = i < 0 ? new[] { "body", "head", "opacity" } : j.Substring(j.IndexOf('[', i) + 1, j.IndexOf(']', i) - j.IndexOf('[', i) - 1).Split(',').Select(q => q.Trim(' ', '"')).ToArray(); return matMs[id] = m; }

    static BraxOsoba[] Osoby(string[] plan, Transform root, BraxZycie z)
    {
        var ludzie = new GameObject("Mieszkańcy").transform; ludzie.SetParent(root, false); var w = new List<BraxOsoba>(); BraxOsoba o = null; int dz = 0; bool Kon() { if (o && dz != 3) throw new InvalidDataException("plan " + o.id + ": dni " + dz); return true; } var miejsca = z.miejsca.ToDictionary(m => m.nazwa);
        foreach (var l in plan)
        {
            if (l.StartsWith("O|"))
            {
                Kon(); var f = l.Split('|'); var g = new GameObject("Mieszkaniec | " + f[2]); g.transform.SetParent(ludzie, false); if (miejsca.TryGetValue(f[11], out var d)) g.transform.position = d.wejscie; o = g.AddComponent<BraxOsoba>(); dz = 0; o.id = f[1]; o.imie = f[2]; o.wzrost = F(f[6]); o.glos = f[7]; o.ton = F(f[8]); o.charakter = f[9]; o.rola = f[10]; o.dom = f[11]; o.autoModel = f[12]; o.chod = f[13]; o.opis = f[14]; o.warunek = f.Length > 15 ? f[15].Trim() : ""; var ci = new List<BraxCialo>(); var gotowe = new Dictionary<string, int>(); int[] st = { -1, -1, -1 };
                for (int i = 0; i < 3; i++) { string m = f[3 + i]; if (m == "") continue; if (!gotowe.TryGetValue(m, out int nr)) { try { ci.Add(Cialo(g.transform, m, o.wzrost)); nr = ci.Count - 1; gotowe[m] = nr; } catch (Exception e) { Uwaga(o.imie + ", strój " + m + ": " + e.Message); continue; } } st[i] = nr; } if (ci.Count == 0) { Object.DestroyImmediate(g); Uwaga(f[2] + ": bez żadnego modelu"); o = null; continue; } if (f[3].StartsWith("g_") && f[3].EndsWith("@miasto")) try { ci.Add(Cialo(g.transform, f[3].Replace("@miasto", "@praca"), o.wzrost)); o.stPraca = ci.Count - 1; } catch (Exception e) { Uwaga(o.imie + ", strój do pracy: " + e.Message); }
                o.ciala = ci.ToArray(); o.stMiasto = st[0]; o.stTrening = st[1]; o.stPlaza = st[2]; foreach (var c in ci) c.gameObject.SetActive(false);
                var a = g.AddComponent<NavMeshAgent>(); a.enabled = false; a.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID; a.radius = .27f * K; a.height = o.wzrost * K; a.speed = 1.4f * K; a.acceleration = 7f; a.angularSpeed = 0f; a.updateRotation = false; a.stoppingDistance = .05f; a.autoBraking = true; a.autoRepath = true; a.obstacleAvoidanceType = ObstacleAvoidanceType.GoodQualityObstacleAvoidance; a.avoidancePriority = 30 + w.Count % 60; a.autoTraverseOffMeshLink = true; a.baseOffset = 0f; var k = g.AddComponent<CapsuleCollider>(); k.radius = .25f * K; k.height = o.wzrost * K; k.center = Vector3.up * o.wzrost * K * .5f; k.enabled = false; w.Add(o);
            }
            else if (l.StartsWith("D|") && o) { if (dz >= 3) throw new InvalidDataException("plan " + o.id); o.dni[dz++] = l.Substring(2).Trim(); }
        }
        Kon(); if (w.Count < 100) throw new InvalidDataException("Mieszkańców tylko " + w.Count); return w.ToArray();
    }

    // ---------------- auta ----------------
    static readonly string[] Paczki = { "pojazdy_salon_01", "pojazdy_salon_02", "pojazdy_salon_03", "pojazdy_salon_04", "pojazdy_salon_05", "pojazdy_miasta_01" };
    static BraxPojazdyMM.Woz Nadwozie(Transform rodzic, GameObject wz, GameObject wzLod, string nazwa, float obrot, string[] kola, bool pbr)
    {
        var root = new GameObject("Auto | " + nazwa).transform; root.SetParent(rodzic, false); root.position = new Vector3(0, 0, 0); GameObject Kopia(GameObject q, string n) { var c = Object.Instantiate(q, root, false); c.name = n; c.transform.localPosition = Vector3.zero; c.transform.localRotation = Quaternion.Euler(0, obrot, 0); c.transform.localScale = q.transform.localScale * K; if (pbr) BraxChampionsCarBuilder.ApplyCarPbr(c); foreach (var x in c.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(x); foreach (var x in c.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(x); foreach (var r in c.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; } return c; }
        var a = Kopia(wz, "nadwozie"); Bounds b = Granice(a); if (!(b.size.z > b.size.x && b.size.z > 3f * K)) throw new InvalidDataException("nie leży wzdłuż: " + b.size); var prz = new Vector3(b.center.x, b.min.y, b.center.z); a.transform.localPosition -= prz; b.center -= prz; var w = new BraxPojazdyMM.Woz { t = root, nazwa = nazwa, dl = b.size.z / K, szer = b.size.x / K, znak = Mathf.Abs(obrot) > 90f ? -1f : 1f }; var wez = a.GetComponentsInChildren<Transform>(true); w.kola = kola.Select(n => wez.FirstOrDefault(t => t.name == n)).ToArray(); if (w.kola.Any(t => !t)) throw new InvalidDataException("brak kół"); w.promien = Mathf.Clamp((w.kola[0].position.y - root.position.y) / K, .25f, .6f); w.kola = w.kola.OrderByDescending(q => Mathf.Round(root.InverseTransformPoint(q.position).z / K * 2f)).ThenBy(q => root.InverseTransformPoint(q.position).x).ToArray(); float przodZ = root.InverseTransformPoint(w.kola[0].position).z; w.kierownica = wez.FirstOrDefault(t => t.name == "BX_Kierownica");
        if (wzLod) { var l = Kopia(wzLod, "nadwozie daleko"); l.transform.localPosition -= prz; var lg = root.gameObject.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.10f, a.GetComponentsInChildren<Renderer>(true)), new LOD(.004f, l.GetComponentsInChildren<Renderer>(true)) }); lg.RecalculateBounds(); }
        var bx = root.gameObject.AddComponent<BoxCollider>(); bx.center = b.center + Vector3.up * .1f * K; bx.size = b.size - Vector3.up * .2f * K; var rb = root.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; if (w.kierownica) { var k = root.InverseTransformPoint(w.kierownica.position); w.fotel = new Vector3(k.x, k.y - .50f * K, k.z - .50f * K); } else w.fotel = new Vector3(-b.size.x * .2f, .5f * K, przodZ - 1.3f * K); w.miejsca = new[] { new Vector3(-w.fotel.x, w.fotel.y, w.fotel.z), new Vector3(-w.fotel.x, w.fotel.y + .03f * K, w.fotel.z - .92f * K) }; return w;
    }
    static Bounds Granice(GameObject g) { Bounds b = default; bool j = false; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (!j) { b = r.bounds; j = true; } else b.Encapsulate(r.bounds); } return b; }
    static GameObject Limuzyna(BraxPrestigePokaz p, Scene main)
    {
        var o = Object.Instantiate(p.model.gameObject); o.name = "limuzyna wzór"; SceneManager.MoveGameObjectToScene(o, main); o.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); o.transform.localScale = Vector3.one * (p.model.lossyScale.x / K); foreach (var m in o.GetComponentsInChildren<MonoBehaviour>(true)) if (m) Object.DestroyImmediate(m); foreach (var m in o.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(m); foreach (var m in o.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(m);
        string Sc(Transform t) { var l = new List<string>(); while (t && t != p.model) { l.Insert(0, t.GetSiblingIndex().ToString()); t = t.parent; } return string.Join("/", l); } Transform Idz(string s) { var t = o.transform; foreach (var i in s.Split('/')) if (i != "") t = t.GetChild(int.Parse(i)); return t; } int nr = 0; if (p.piasty != null) foreach (var q in p.piasty) { if (q && q.IsChildOf(p.model)) Idz(Sc(q)).name = "KOLO_" + nr; nr++; } nr = 0; if (p.miejsca != null) foreach (var q in p.miejsca) { if (!q) continue; var s = new GameObject("MIEJSCE_" + nr++).transform; s.SetParent(o.transform, false); s.localPosition = p.model.InverseTransformPoint(q.position); } return o;
    }
    static void Pojazdy(GameObject root, BraxZycie z)
    {
        var pj = root.AddComponent<BraxPojazdyMM>(); var t = new GameObject("Pojazdy").transform; t.SetParent(root.transform, false); var w = new List<BraxPojazdyMM.Woz>(); string[] kola = { "Wheel FL", "Wheel FR", "Wheel RL", "Wheel RR" }; GameObject Model(string n) { foreach (var p in Paczki) if (BraxMiastoAssety.Jest(p)) { try { var m = BraxMiastoAssety.Model(p, n); if (m) return m; } catch (Exception) { } } return null; }
        void Dodaj(string model, string wl, int rodz, string nazwa) { try { var m = Model(model); if (!m) { Uwaga("auto " + model + ": nie ma w paczkach"); return; } GameObject l = null; try { l = Model(model + "_lod1"); } catch (Exception) { } var v = Nadwozie(t, m, l, nazwa, 0f, kola, true); v.wlasciciel = wl; v.rodzaj = rodz; w.Add(v); if (rodz == 3) { var g = Granice(v.t.gameObject); foreach (var (c, x) in new[] { (new Color(1f, .05f, .05f), -.45f), (new Color(.05f, .2f, 1f), .45f) }) { var li = new GameObject("kogut").AddComponent<Light>(); li.transform.SetParent(v.t, false); li.transform.localPosition = new Vector3(x * K, g.size.y + .25f * K, 0f); li.type = LightType.Point; li.range = 16f * K; li.intensity = 3.2f; li.color = c; li.gameObject.SetActive(false); v.kogut = v.kogut.Append(li.gameObject).ToArray(); } } } catch (Exception e) { Uwaga("auto " + model + ": " + e.Message); } }
        foreach (var o in z.osoby) if (!string.IsNullOrEmpty(o.autoModel) && o.rola != "taxi") Dodaj(o.autoModel, o.id, 0, o.imie); Dodaj("taxi_bx10005", "taxi1", 1, "taxi 1"); Dodaj("taxi_bx10005", "taxi2", 1, "taxi 2"); Dodaj("policja_bx10001", "", 3, "radiowóz interwencyjny");
        try { var g = AssetDatabase.LoadAssetAtPath<GameObject>(Auta + "autobus.glb"); if (!g) throw new FileNotFoundException("autobus.glb"); var b = Nadwozie(t, g, null, "autobus 12", 180f, kola, false); b.rodzaj = 2; b.wlasciciel = "autobus"; var wz = b.t.GetComponentsInChildren<Transform>(true); Vector3 Lok(Transform q) => b.t.InverseTransformPoint(Granice(q.gameObject).center); var fk = wz.First(q => q.name.StartsWith("Driver seat")); b.fotel = Lok(fk) + new Vector3(0f, -.12f, .08f) * K; b.miejsca = wz.Where(q => q.name.StartsWith("Seat ")).OrderBy(q => q.name).Select(q => Lok(q) + new Vector3(0f, -.14f, .08f) * K).ToArray(); var dr = new List<Transform>(); var dk = new List<Vector3>(); foreach (var (n, s) in new[] { ("Door Front A", 1f), ("Door Front B", -1f), ("Door Centre A", 1f), ("Door Centre B", -1f) }) { var q = wz.FirstOrDefault(x => x.name == n); if (!q) continue; dr.Add(q); float bok = Mathf.Sign(q.localPosition.x); dk.Add(new Vector3(bok * .075f, 0f, s * .64f)); } b.drzwi = dr.ToArray(); b.drzwiRuch = dk.ToArray(); w.Add(b); Pasazerowie(pj, b); } catch (Exception e) { Uwaga("autobus: " + e.Message); }
        if (limuzyna) try { float tyl = 0f; int nm = 0; foreach (Transform q in limuzyna.transform) if (q.name.StartsWith("MIEJSCE_")) { tyl += q.localPosition.z; nm++; } var gl = Granice(limuzyna); float sr = limuzyna.transform.InverseTransformPoint(gl.center).z; var v = Nadwozie(t, limuzyna, null, "limuzyna", nm > 0 && tyl / nm > sr ? 180f : 0f, Enumerable.Range(0, 4).Select(i => "KOLO_" + i).ToArray(), false); v.rodzaj = 1; v.wlasciciel = "szofer"; v.cena = 300; v.limuzyna = true; var ms = v.t.GetComponentsInChildren<Transform>(true).Where(q => q.name.StartsWith("MIEJSCE_")).OrderBy(q => q.localPosition.z).Select(q => v.t.InverseTransformPoint(q.position)).ToArray(); if (ms.Length > 0) v.miejsca = new[] { ms[0], ms[Mathf.Min(1, ms.Length - 1)] }; w.Add(v); } catch (Exception e) { Uwaga("limuzyna: " + e.Message); } if (limuzyna) Object.DestroyImmediate(limuzyna);
        pj.wozy = w.ToArray(); pj.drogaY = 0f; var po = File.ReadAllLines("Assets/Windows/Zycie/Resources/ZycieMM/ulice.txt"); pj.postoje = po.Where(l => l.StartsWith("P ")).Select(l => l.Split(' ')).Select(f => new Vector4(F(f[1]), F(f[2]), F(f[3]), F(f[4]))).ToArray(); pj.stopy = po.Where(l => l.StartsWith("S ")).Select(l => l.Split(' ')).Select(f => new Vector3(F(f[1]), F(f[2]), F(f[3]))).ToArray(); pj.petla = po.First(l => l.StartsWith("B ")).Split(' ').Skip(1).Select(int.Parse).ToArray();
        // miejsca, na których coś już stoi, wypadają
        Physics.SyncTransforms(); var wolne = pj.postoje.Where(v => { var p = Miejsce(v, out var q); return !Physics.CheckBox(p + Vector3.up * 1.1f * K, new Vector3(1f, .75f, 2.5f) * K, q, ~0, QueryTriggerInteraction.Ignore); }).ToArray(); Debug.Log("BRAX_ZYCIE auta " + w.Count + ", wolnych miejsc przy krawężniku " + wolne.Length + " z " + pj.postoje.Length); if (wolne.Length > 60) pj.postoje = wolne; else Uwaga("miejsca przy krawężniku: wolnych tylko " + wolne.Length);
        var wzr = new Material(Shader.Find("Standard")) { name = "Rekwizyt_wzor" }; AssetDatabase.DeleteAsset(Kat + "/Rekwizyt_wzor.mat"); AssetDatabase.CreateAsset(wzr, Kat + "/Rekwizyt_wzor.mat"); pj.wzor = wzr; if (w.Count < 5) throw new InvalidDataException("Aut tylko " + w.Count);
    }
    static Vector3 Miejsce(Vector4 v, out Quaternion q) { var m = new BraxUlice.Miejsce { os = (int)v.x, c = v.y, a = v.z, strona = (int)v.w }; var p = new BraxUlice().PozMiejsca(m, out var k); q = Quaternion.LookRotation(new Vector3(k.x, 0, k.y)); return new Vector3(p.x * K, 0f, p.y * K); }
    static void Pasazerowie(BraxPojazdyMM pj, BraxPojazdyMM.Woz b)
    {
        var l = new List<BraxCialo>(); var poz = new List<string>(); int[] m = { 5, 12, 21 }; string[] id = { "postac_ad7aaa66", "imprezowiczka_4bcf39de", "ms_medical_female_01" }, r = { "Siedzi", "SiedziMowi", "Siedzi" }; for (int i = 0; i < 3; i++) { if (m[i] >= b.miejsca.Length) continue; try { var g = new GameObject("Pasażer " + (i + 1)).transform; g.SetParent(b.t, false); var c = Cialo(g, id[i], i == 0 ? 1.8f : 1.7f); var ru = BraxRuchy.R("Siedzi"); g.localPosition = b.miejsca[m[i]] - Vector3.up * ((c.biodra0.y + ru.h[0].y * c.biodraY) * c.Skala); g.localRotation = Quaternion.identity; c.dokladnosc = 1; l.Add(c); poz.Add(r[i]); } catch (Exception e) { Uwaga("pasażer: " + e.Message); } } pj.pasazerowie = l.ToArray(); pj.pozyPasazerow = poz.ToArray();
    }

    // ---------------- walka, plaża, Brax ----------------
    static void Reszta(GameObject root, BraxZycie z)
    {
        var wa = root.AddComponent<BraxWalkaMM>(); var g = Object.FindObjectsByType<BraxGymPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(); if (!g || !g.visual) throw new InvalidOperationException("Nie ma Braxa w mieście"); var wiz = g.visual.gameObject; var poz = wiz.GetComponentsInChildren<Transform>(true).Select(t => (t, t.localPosition, t.localRotation)).ToArray(); PozaSkinowania(wiz); var zn = Znajdz(wiz, false); float dol = zn("LeftToeBase") && zn("RightToeBase") ? Mathf.Min(zn("LeftToeBase").position.y, zn("RightToeBase").position.y) - g.transform.position.y - .045f * K : 0f; var c = g.gameObject.GetComponent<BraxCialo>(); if (!c) c = g.gameObject.AddComponent<BraxCialo>(); c.model = "brax"; c.wzrost = 1.8f * K; string bl = c.Ustaw(zn, dol); foreach (var (t, p, r) in poz) { t.localPosition = p; t.localRotation = r; } if (bl != null) throw new InvalidDataException("Brax: " + bl); c.enabled = false; wa.cialoGracza = c;
        var pl = root.AddComponent<BraxPlazaMM>(); var ma = z.miejsca.First(m => m.nazwa == "SIATKA"); pl.srodekBoiska = ma.srodek; if (Na(ma.srodek, 3f * K, out var h)) pl.srodekBoiska = h; pl.osBoiska = Vector3.right; pl.polDlugosci = 9f * K; pl.polSzer = 4.2f * K; var k = GameObject.CreatePrimitive(PrimitiveType.Sphere); k.name = "Piłka siatkowa"; Object.DestroyImmediate(k.GetComponent<Collider>()); k.transform.SetParent(root.transform, false); k.transform.localScale = Vector3.one * .215f * K; var mp = new Material(Shader.Find("Standard")) { name = "Pilka_siatkowa" }; mp.mainTexture = Pilka(); mp.SetFloat("_Glossiness", .25f); AssetDatabase.DeleteAsset(Kat + "/Pilka_siatkowa.mat"); AssetDatabase.CreateAsset(mp, Kat + "/Pilka_siatkowa.mat"); k.GetComponent<Renderer>().sharedMaterial = mp; pl.pilka = k.transform; k.transform.position = pl.srodekBoiska + Vector3.up * .11f * K; Siatkowka(root.transform, pl.srodekBoiska);
    }
    static Texture2D Pilka() { var t = new Texture2D(256, 128, TextureFormat.RGB24, true); var c = new Color[256 * 128]; for (int y = 0; y < 128; y++) for (int x = 0; x < 256; x++) { float u = x / 256f * 6f, v = y / 128f * 3f; bool a = ((int)u + (int)v) % 2 == 0; float s = a ? Mathf.Repeat(v * 3f, 1f) : Mathf.Repeat(u * 3f, 1f); c[y * 256 + x] = s < .06f ? new Color(.35f, .35f, .35f) : ((int)(a ? v * 3f : u * 3f)) % 3 == 1 ? new Color(.12f, .3f, .62f) : ((int)u) % 3 == 0 ? new Color(.95f, .78f, .15f) : new Color(.94f, .93f, .9f); } t.SetPixels(c); t.Apply(); string f = Kat + "/Pilka.asset"; AssetDatabase.DeleteAsset(f); AssetDatabase.CreateAsset(t, f); return t; }
    static void Siatkowka(Transform root, Vector3 s)
    {
        // jeśli na boisku nie stoi jeszcze siatka, stawiamy słupki, siatkę i linie
        if (Physics.OverlapBox(s + Vector3.up * 1.6f * K, new Vector3(.8f, .9f, 5f) * K).Any(c => c.bounds.size.y > 1.2f * K)) return; var g = new GameObject("Siatka do siatkówki plażowej").transform; g.SetParent(root, false); g.position = s; Material M(string n, Color c) { var m = new Material(Shader.Find("Standard")) { name = n, color = c }; m.SetFloat("_Glossiness", .1f); AssetDatabase.DeleteAsset(Kat + "/" + n + ".mat"); AssetDatabase.CreateAsset(m, Kat + "/" + n + ".mat"); return m; } var sl = M("Siatka_slupek", new Color(.93f, .75f, .16f)); var li = M("Siatka_linka", new Color(.12f, .12f, .13f)); var ta = M("Siatka_tasma", new Color(.95f, .95f, .92f)); var ni = M("Siatka_linie", new Color(.13f, .33f, .7f));
        void B(Vector3 p, Vector3 w, Material m, bool kol = false) { var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.transform.SetParent(g, false); o.transform.localPosition = p * K; o.transform.localScale = w * K; o.GetComponent<Renderer>().sharedMaterial = m; if (!kol) Object.DestroyImmediate(o.GetComponent<Collider>()); } foreach (float z in new[] { -4.9f, 4.9f }) B(new Vector3(0, 1.25f, z), new Vector3(.1f, 2.7f, .1f), sl, true); B(new Vector3(0, 2.4f, 0), new Vector3(.02f, .07f, 9.7f), ta); B(new Vector3(0, 1.45f, 0), new Vector3(.02f, .06f, 9.7f), ta); for (int i = 1; i < 9; i++) B(new Vector3(0, 1.45f + i * .105f, 0), new Vector3(.006f, .006f, 9.6f), li); for (int i = -45; i <= 45; i++) B(new Vector3(0, 1.92f, i * .105f), new Vector3(.006f, .93f, .006f), li); foreach (float x in new[] { -8f, 8f }) B(new Vector3(x, .012f, 0), new Vector3(.06f, .02f, 8f), ni); foreach (float z in new[] { -4f, 4f }) B(new Vector3(0, .012f, z), new Vector3(16f, .02f, .06f), ni); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = r.bounds.size.y > .5f * K ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }
}
#endif

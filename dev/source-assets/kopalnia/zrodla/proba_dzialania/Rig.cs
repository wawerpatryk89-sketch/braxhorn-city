using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using UnityEngine; using Elektrocieplownia; using Random = System.Random; using Object = UnityEngine.Object;
static partial class P
{
    static int bad; static void Ok(string n, bool b, string d = "") { Console.WriteLine((b ? "OK   " : "BLAD ") + n + (d == "" ? "" : "  [" + d + "]")); if (!b) bad++; }
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); static Material M(string n) { if (!mats.TryGetValue(n, out var m)) mats[n] = m = new Material(n); return m; }
    static readonly Dictionary<string, string[]> Use = new Dictionary<string, string[]> { ["Ciagnik"] = new[] { "TruckHead", "LampLens", "LampHigh", "LampFog", "LampWork", "TruckBlinkL", "TruckBlinkR", "TruckBeacon", "TruckAmber", "MirrorL", "MirrorR", "ScreenDash", "ScreenMid" }, ["Naczepa"] = new[] { "TruckTail", "TruckStop", "TruckBlinkL", "TruckBlinkR", "TruckReverse", "TruckAmber" } };
    class Rig { public GameObject go; public CoalTruck c; public TruckDriver d; public TruckCab cab; public Dictionary<string, Transform> n = new Dictionary<string, Transform>(), a = new Dictionary<string, Transform>(); }
    static AudioSource Snd(Transform p, string clip) { var s = new GameObject("snd " + clip); s.transform.SetParent(p, false); var x = s.AddComponent<AudioSource>(); x.volume = clip == null ? 1 : 0; if (clip != null) x.clip = new AudioClip { name = clip }; return x; }
    static Light Lit(Transform p) { var g = new GameObject("Light"); g.transform.SetParent(p, false); return g.AddComponent<Light>(); }

    static Rig Build(Vector3 pos, float yaw)
    {
        var r = new Rig { go = new GameObject("Ciezarowka") }; var root = r.go.transform; root.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); var ci = CultureInfo.InvariantCulture;
        foreach (var l in File.ReadAllLines("nodes.txt")) { var w = l.Split(' '); var v = new Vector3(float.Parse(w[2], ci), float.Parse(w[3], ci), float.Parse(w[4], ci)); if (w[0] == "N") for (int i = 0; i < 2; i++) { var g = new GameObject("TIR_" + w[1] + "_LOD" + i); g.transform.SetParent(root, false); g.transform.localPosition = v; var mr = g.AddComponent<MeshRenderer>(); mr.m = (Use.TryGetValue(w[1], out var u) ? u : new[] { "TruckPaint" }).Select(M).ToArray(); if (i == 0) r.n[w[1]] = g.transform; } else { var g = new GameObject(w[1]); g.transform.SetParent(root, false); g.transform.localPosition = v; r.a[w[1]] = g.transform; } }
        // the same wiring as PowerPlantBuilder.BuildTruck
        var rb = r.go.AddComponent<Rigidbody>(); rb.isKinematic = true; var box = r.go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.95f, 2.05f); box.size = new Vector3(2.5f, 3.2f, 6.2f); var c = r.c = r.go.AddComponent<CoalTruck>(); c.autoRun = false;
        c.headMaterial = M("TruckHead"); c.tailMaterial = M("TruckTail"); c.amberMaterial = M("TruckAmber"); c.reverseMaterial = M("TruckReverse"); c.lensMaterial = M("LampLens"); c.highMaterial = M("LampHigh"); c.fogMaterial = M("LampFog"); c.workMaterial = M("LampWork"); c.stopMaterial = M("TruckStop"); c.blinkLMaterial = M("TruckBlinkL"); c.blinkRMaterial = M("TruckBlinkR"); c.beaconMaterial = M("TruckBeacon"); c.coalMaterial = M("Coal"); c.headlightIntensity = 90f;
        var cab = r.cab = r.go.AddComponent<TruckCab>(); cab.truck = c; cab.mirrorMaterials = new[] { M("MirrorL"), M("MirrorR") }; cab.dashMaterial = M("ScreenDash"); cab.midMaterial = M("ScreenMid"); cab.mirrorPoints = new[] { r.a["ANCHOR_Lusterko_L"], r.a["ANCHOR_Lusterko_P"] };
        var d = r.d = r.go.AddComponent<TruckDriver>(); d.truck = c; d.cab = cab; d.seat = r.a["ANCHOR_Kierowca"]; d.eye = r.a["ANCHOR_Oko"]; d.stepLeft = r.a["ANCHOR_Podejscie_L"]; d.stepRight = r.a["ANCHOR_Podejscie_P"];
        Transform Grip(string n, string part, Quaternion q) { var g = new GameObject(n).transform; g.SetParent(root, false); g.localPosition = r.n[part].localPosition; g.localRotation = q; return g; }
        c.zawiasL = Grip("BX_DoorPivot_FL", "Drzwi_L", Quaternion.identity); c.zawiasP = Grip("BX_DoorPivot_FR", "Drzwi_P", Quaternion.identity); c.uchwytKierownicy = Grip("BX_Kierownica", "Kierownica", Quaternion.LookRotation(new Vector3(0, -.866f, .5f), new Vector3(0, .5f, .866f)));
        c.headlights = new[] { Lit(r.a["ANCHOR_Reflektor_0"]), Lit(r.a["ANCHOR_Reflektor_1"]) }; c.workLights = new[] { Lit(r.a["ANCHOR_Robocze"]) }; c.beaconLights = new[] { Lit(r.a["ANCHOR_Kogut"]), Lit(r.a["ANCHOR_Kogut"]) }; c.exhaust = r.a["ANCHOR_Wydech"].gameObject.AddComponent<SteamPlume>(); c.dust = new GameObject("dust").AddComponent<SteamPlume>();
        c.idle = Snd(root, "jalowy"); c.drive = Snd(root, "jazda"); c.roll = Snd(root, "toczenie"); c.beeper = Snd(root, "cofanie"); c.hydraulics = Snd(root, "hydraulika"); c.pour = Snd(root, "wysyp"); c.oneShot = Snd(root, null); c.relay = Snd(root, "relay"); c.wiperSound = Snd(root, "wycieraczki"); c.hornLoop = Snd(root, "klakson");
        AudioClip K(string n) => new AudioClip { name = n }; c.airBrake = K("hamulec"); c.horn = K("klakson"); c.gateClang = K("klapa"); c.doorOpen = K("drzwi_otworz"); c.doorClose = K("drzwi_zamknij"); c.starter = K("rozruch"); var heap = new GameObject("Usyp_wegla prefab"); heap.activeSelf = false; c.pilePrefab = heap; r.go.AddComponent<Dummy>(); c.reflections = new GameObject("probe").AddComponent<ReflectionProbe>(); return r;
    }
    class Dummy : MonoBehaviour { }
    static readonly int E = Shader.PropertyToID("_EmissionColor");
    static float Em(Rig r, string node, string mat) { foreach (var m in r.n[node].GetComponent<MeshRenderer>().m) if (m.name == mat) return m.GetColor(E).r; return -1; }

    static StreamWriter film; static Rig star; static float clock, nextShot;
    static void Shoot()
    {
        if (film == null || Time.time < nextShot) return; nextShot = Time.time + 1f / 30f - .001f; var ci = CultureInfo.InvariantCulture; string V(Vector3 v) => string.Join(" ", new[] { v.x, v.y, v.z }.Select(q => q.ToString("F5", ci))); string Q(Quaternion v) => string.Join(" ", new[] { v.x, v.y, v.z, v.w }.Select(q => q.ToString("F6", ci)));
        film.WriteLine("F " + Time.time.ToString("F3", ci)); foreach (var k in star.n) film.WriteLine("N " + k.Key + " " + V(k.Value.position) + " " + Q(k.Value.rotation) + " " + (k.Value.gameObject.activeSelf ? 1 : 0)); foreach (var t in new[] { "Ciagnik", "Naczepa" }) foreach (var m in star.n[t].GetComponent<MeshRenderer>().m) film.WriteLine("M " + m.name + " " + m.GetColor(E).r.ToString("F3", ci)); film.WriteLine("S " + star.c.Speed.ToString("F2", ci) + " " + star.c.Lift.ToString("F1", ci) + " " + star.c.Load.ToString("F2", ci)); var sp = World.all.FirstOrDefault(g => g.name == "Spadający węgiel"); if (sp && sp.activeSelf) { var vs = sp.GetComponent<MeshFilter>().sharedMesh.vertices; var sb = new System.Text.StringBuilder("L"); for (int i = 0; i < vs.Length; i += 24) { var c = new Vector3(); for (int j = 0; j < 24; j++) c += vs[i + j] / 24f; float s = (vs[i] - c).magnitude; if (s < .005f) continue; var w = sp.transform.TransformPoint(c); sb.Append(" " + V(w) + " " + s.ToString("F3", ci)); } film.WriteLine(sb.ToString()); } var heap = World.all.FirstOrDefault(g => g.name == "Usyp węgla"); if (heap) film.WriteLine("H " + V(heap.transform.position) + " " + Q(heap.transform.rotation) + " " + heap.transform.localScale.x.ToString("F3", ci));
    }
    const float DT = 1f / 60f; static void Run(float sec, Action each = null) { for (float t = 0; t < sec; t += DT) { World.Frame(DT); each?.Invoke(); Shoot(); } }
    static void Key(KeyCode k) { Input.down.Add(k); World.Frame(DT); Shoot(); } static void Hold(float s, Action each, params KeyCode[] k) { foreach (var x in k) Input.held.Add(x); Run(s, each); foreach (var x in k) Input.held.Remove(x); }

    static void Mark(string s) { film?.WriteLine("K " + s); }
}

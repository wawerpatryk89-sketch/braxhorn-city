#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// RUCHY WŁAŚCICIELA (24.12.2026: „wziął same postacie bez animacji, to był błąd”). Oryginalny FBX każdej postaci z wydania „Postacie” jest odtwarzany klatka po klatce
// na jego własnym szkielecie i zapisywany dla gry (Resources/ZycieMM/Wlasne/<model>). Nic nie jest dorabiane ani przenoszone między postaciami.
// Ruch, którego w pliku postaci nie ma, zostaje ze wspólnej biblioteki. Walka na razie bez zmian: jej trafienia są policzone na wspólnych ciosach.
// Źródła pobiera postacie_wlasciciela.py do Zrodla, obok Assets. Przebieg 13: 79 plików z pełnymi krzywymi wczytanych naraz przy otwartym mieście zabiło Unity (exit 137).
// Dlatego do projektu wchodzi jedna postać, jest odczytywana, schodzi z projektu i z pamięci, i dopiero wtedy następna; całość zanim otworzy się miasto.
public static class BraxWindowsRuchy
{
    public const string Zrodla = "PostacieWlasciciela", Folder = "Assets/PlayableGenerated/Mistrzowie", Robocze = Folder + "/Wlasciciel", Wynik = "Assets/PlayableGenerated/Mistrzowie/Zycie/Resources/ZycieMM/Wlasne";
    const float Fps = 30f, FpsDlugie = 15f, Dlugi = 30f;
    // nazwa w grze | P = pętla, R = raz | S = stopy na ziemi, L = leży lub płynie | klipy właściciela od najlepszego
    static readonly string[] Mapa =
    {
        "Stoi1|P|S|Idle", "Stoi2|P|S|Idle", "Stoi3|P|S|Idle", "Stoi4|P|S|GuardStance,HoldGround,Idle", "Stoi5|P|S|Idle", "StoiLuz|P|S|Idle", "StoiK1|P|S|Idle", "StoiK2|P|S|Idle", "StoiK3|P|S|Idle",
        "StoiTwardo|P|S|Idle", "StoiTwardo2|P|S|Idle", "Pilnuje|P|S|HoldGround,GuardStance,Idle", "PijanyStoi|P|S|DrunkIdle", "Oglada|P|S|Inspect,Idle",
        "Chod1|P|S|Walk", "Chod2|P|S|Walk", "ChodCiezki|P|S|Walk", "ChodK1|P|S|Walk", "ChodK2|P|S|Walk", "ChodK3|P|S|Walk", "ChodK4|P|S|Walk", "ChodK5|P|S|Walk", "ChodLuz|P|S|CityStroll,Walk", "ChodMlody|P|S|Walk", "ChodPan|P|S|Walk",
        "ChodPlaza|P|S|BeachWalk,BeachStroll,Walk", "ChodPoklad|P|S|DeckWalk,Walk", "ChodSklep|P|S|AisleWalk,ShopWalk,Walk", "ChodStarszy|P|S|Walk", "ChodStraz|P|S|Patrol,Walk", "ChodTwardy|P|S|Walk", "ChodVip|P|S|VipStroll,Walk",
        "Prowadzi|P|S|LobbyWalk,Walk", "SpacerK|P|S|Walk", "SpacerPlaza|P|S|BeachStroll,BeachWalk,Walk", "SpacerPlazaK|P|S|BeachStroll,BeachWalk,Walk", "Trucht|P|S|TrainingJog,Run", "BiegT|P|S|Run",
        "Mowi1|P|S|Talk", "Mowi2|P|S|Talk", "Mowi5|P|S|ExplainCare,Talk", "MowiK1|P|S|Talk", "MowiK2|P|S|Talk", "MowiTwardo|P|S|Talk", "MowiGosc|P|S|TalkToGuest,Talk", "Tlumaczy|P|S|Explain,ExplainTable,ExplainStay,Talk", "Doradza|P|S|ExplainProduct,ExplainItem,PresentDocuments,Talk",
        "Pokazuje|R|S|Point", "Wita|R|S|GreetGuest,GreetVisitor,GreetClient,GreetFriends,Wave", "WitaSklep|R|S|GreetShopper,GreetCustomer,Wave", "WitaKlienta|R|S|GreetCustomer,GreetShopper,GreetClient,Wave", "Wpuszcza|R|S|DirectVisitor,AssistVisitor",
        "Klaszcze|P|S|Clap,Applaud,Applause", "Wiwat|P|S|Cheer,Celebrate,Applaud", "Pije|P|S|Drink,BreakDrink", "Telefon|P|S|Phone,TalkOnPhone", "Dzwoni|P|S|TalkOnPhone,Phone,Call",
        "Siedzi|P|S|SeatedIdle", "SiedziMowi|P|S|SeatedTalk,SeatedIdle", "SiedziPije|P|S|SeatedDrink,DeskDrink,SeatedIdle", "SiedziKibic|P|S|SeatedCheer,CheerSeated,SeatedIdle", "Siada|R|S|SitDown", "SiedziPlaza|P|L|SeatedBeach",
        "LezyPlecy|P|L|BeachRestBack,RestBack", "LezyPlecyK|P|L|BeachRestBack,RestBack", "LezyBrzuch|P|L|BeachRestProne,RestProne", "LezyBrzuchK|P|L|BeachRestProne,RestProne", "LezyBok|P|L|BeachRestSide,RestSide", "LezyBokK|P|L|BeachRestSide,RestSide",
        "Lezak|P|L|LoungerRest", "LezakK|P|L|LoungerRest", "Spi|P|L|BeachSleep,Sleep", "Plywa|P|L|Swim",
        "Tanczy1|P|S|DanceMain,DanceHipHop,DanceHouse,Dance", "Tanczy2|P|S|DanceAlt,DanceFreestyle,DanceHouse,DanceHipHop", "TanczyHip|P|S|DanceHipHop,DanceMain", "TanczyHouse|P|S|DanceHouse,DanceAlt",
        "Niesie|P|S|CarrySupplies,Carry", "NiesieKarton|P|S|CarryBox,CarryCargo,Carry", "Nalewa|P|S|ServeBar,ServeBarAlt", "Karty|P|S|DealCards,HandleCards", "Laptop|P|S|UseComputer", "Kasa|P|S|UseRegister", "Polki|P|S|ShelfStock", "Bada|P|S|PatientExam", "Puls|P|S|PulseCheck",
        "Rozgrzewka|P|S|WarmUp", "Biceps|P|S|GymBicepCurl", "Barki|P|S|GymFrontRaises", "Pajacyki|P|S|GymJumpingJacks", "Kettle|P|S|GymKettlebellSwing", "Burpee|P|S|GymBurpee", "Przysiad|P|S|GymBackSquat,GymPistolSquat", "Napina|P|S|FrontDoubleBiceps", "Gruszka|P|S|Speedbag",
        "SiatkaGora|R|S|VolleySet", "SiatkaGoraK|R|S|VolleySet", "SiatkaDol|R|S|VolleyBump", "SiatkaDolK|R|S|VolleyBump",
    };

    public static void Przygotuj()
    {
        if (!Directory.Exists(Zrodla)) throw new DirectoryNotFoundException("nie pobrano postaci właściciela: " + Zrodla);
        var pliki = Directory.GetFiles(Zrodla, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToArray(); if (pliki.Length == 0) throw new FileNotFoundException("brak plików postaci właściciela");
        AssetDatabase.DeleteAsset(Robocze); if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(Folder, "Wlasciciel"))) throw new IOException("nie ma folderu " + Robocze); if (Directory.Exists(Wynik)) AssetDatabase.DeleteAsset(Wynik); Directory.CreateDirectory(Wynik);
        BraxRuchy.Laduj(); var zle = new List<string>(); var opis = new List<string>(); long bajty = 0; string wzor = null; foreach (var z in pliki)
        {
            string id = Path.GetFileNameWithoutExtension(z), p = Robocze + "/" + id + ".fbx"; try { Wczytaj(z, p, ref wzor); var b = Odczytaj(p, id, out var o); File.WriteAllBytes(Wynik + "/" + id + ".bytes", b); bajty += b.Length; opis.Add(o); } catch (Exception e) { zle.Add(id + ": " + e.Message); Debug.LogError("BRAX_RUCHY " + id + ": " + e); }
            AssetDatabase.DeleteAsset(p); GC.Collect(); EditorUtility.UnloadUnusedAssetsImmediate(); int nr = opis.Count + zle.Count; if (nr % 10 == 0) Debug.Log("BRAX_RUCHY odczytane " + nr + " z " + pliki.Length + ", pamięć Unity MB " + (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20));
        }
        AssetDatabase.DeleteAsset(Robocze); if (zle.Count == 0) Directory.Delete(Zrodla, true); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); BraxRuchy.ZapomnijWlasne(); Directory.CreateDirectory("../mistrzowie-evidence"); File.WriteAllLines("../mistrzowie-evidence/ruchy_wlasciciela.txt", opis.Concat(zle.Select(z => "BŁĄD " + z)));
        Debug.Log("BRAX_RUCHY postaci z własnymi ruchami " + opis.Count + " z " + pliki.Length + ", MB " + (bajty >> 20)); if (zle.Count > 0) throw new InvalidDataException("ruchy właściciela: " + string.Join(" | ", zle));
    }

    /// <summary>jeden plik do projektu, od razu z właściwymi ustawieniami: .meta pierwszej postaci zapisuje samo Unity, następne dostają jego kopię z własnym GUID</summary>
    static void Wczytaj(string zrodlo, string p, ref string wzor)
    {
        File.Copy(zrodlo, p, true); if (wzor != null) File.WriteAllText(p + ".meta", new System.Text.RegularExpressions.Regex("(?m)^guid: [0-9a-f]{32}").Replace(wzor, "guid: " + Guid.NewGuid().ToString("N"), 1));
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport); var m = AssetImporter.GetAtPath(p) as ModelImporter; if (!m) throw new InvalidDataException("nie jest modelem: " + p);
        if (m.importAnimation && m.animationType == ModelImporterAnimationType.Generic && m.animationCompression == ModelImporterAnimationCompression.Off && m.materialImportMode == ModelImporterMaterialImportMode.None && m.preserveHierarchy && !m.optimizeGameObjects && !m.importBlendShapes && m.isReadable) return;
        m.importAnimation = true; m.animationType = ModelImporterAnimationType.Generic; m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.preserveHierarchy = true; m.optimizeGameObjects = false; m.resampleCurves = true;
        m.animationCompression = ModelImporterAnimationCompression.Off; m.importBlendShapes = false; m.materialImportMode = ModelImporterMaterialImportMode.None; m.importCameras = m.importLights = m.importVisibility = false; m.isReadable = true; EditorUtility.SetDirty(m); m.SaveAndReimport(); wzor = File.ReadAllText(p + ".meta");
    }

    struct Krzywe { public Transform t; public AnimationCurve[] r, p; }
    sealed class Klip { public string nazwa; public bool petla; public float v, fps; public Vector3[] h; public float[] st; public short[] q; public float skok, od, doo; }

    static byte[] Odczytaj(string plik, string id, out string opis)
    {
        var wz = AssetDatabase.LoadAssetAtPath<GameObject>(plik); if (!wz) throw new FileNotFoundException("model nie wczytany"); var klipy = new Dictionary<string, AnimationClip>();
        foreach (var k in AssetDatabase.LoadAllAssetsAtPath(plik).OfType<AnimationClip>()) if (!k.name.StartsWith("__")) klipy[k.name.Substring(k.name.LastIndexOf('|') + 1)] = k;
        foreach (var n in new[] { "Idle", "Walk", "Talk", "SeatedIdle" }) if (!klipy.ContainsKey(n)) throw new InvalidDataException("brak klipu " + n + ", są: " + string.Join(", ", klipy.Keys));
        var obr = new GameObject("ruchy " + id).transform; try
        {
            var g = Object.Instantiate(wz, obr, false); g.name = "model"; foreach (var a in g.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a); foreach (var a in g.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(a);
            BraxWindowsZycie.PozaSkinowania(g); var zn = BraxWindowsZycie.Znajdz(g, false); var L = zn("LeftUpLeg"); var P = zn("RightUpLeg"); if (!L || !P) throw new InvalidDataException("bez nóg");
            // to samo ustawienie co w grze (BraxWindowsZycie.Cialo): przód ku +Z, stopy na ziemi, biodra nad środkiem
            var praw = Vector3.ProjectOnPlane(P.position - L.position, Vector3.up).normalized; g.transform.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(praw, obr.right, Vector3.up), Vector3.up) * g.transform.rotation;
            float dol = float.MaxValue; foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var m = new Mesh(); s.BakeMesh(m, true); var w = s.transform.localToWorldMatrix; foreach (var v in m.vertices) dol = Mathf.Min(dol, w.MultiplyPoint3x4(v).y); Object.DestroyImmediate(m); } if (dol == float.MaxValue) throw new InvalidDataException("bez siatki");
            var hp = zn("Hips").position; g.transform.position -= new Vector3(hp.x, dol, hp.z); var c = obr.gameObject.AddComponent<BraxCialo>(); string blad = c.Ustaw(zn, 0f); if (blad != null) throw new InvalidDataException(blad);

            var lista = new List<Klip>(); var nr = new Dictionary<string, int>(); var alias = new List<(string gra, int klip)>(); var stoi = new HashSet<string>(); foreach (var l in Mapa)
            {
                var f = l.Split('|'); var n = f[3].Split(',').FirstOrDefault(klipy.ContainsKey); if (n == null) continue; string klucz = n + f[1] + f[2];
                if (!nr.TryGetValue(klucz, out int i)) { i = lista.Count; lista.Add(Pobierz(klipy[n], n, f[1] == "P", f[2] == "S", g.transform, c)); nr[klucz] = i; }
                // klip nazwany chodem albo biegiem, w którym nikt nie idzie: dla tej jednej nazwy zostaje wspólny ruch
                bool idzie = f[0].StartsWith("Chod") || f[0].StartsWith("Spacer") || f[0] == "Prowadzi" || f[0] == "Trucht" || f[0] == "BiegT"; if (idzie && lista[i].v < .5f) { stoi.Add(lista[i].nazwa); continue; } alias.Add((f[0], i));
            }
            float chod = alias.Where(a => a.gra == "Chod1").Select(a => lista[a.klip].v).DefaultIfEmpty(0f).First(); if (chod > 4f) throw new InvalidDataException("prędkość chodu " + chod.ToString("F2") + " wysokości bioder na sekundę");
            var ms = new MemoryStream(); using (var b = new BinaryWriter(ms, Encoding.UTF8, true))
            {
                void S(string s) { var x = Encoding.UTF8.GetBytes(s); b.Write((byte)x.Length); b.Write(x); } b.Write(new[] { (byte)'B', (byte)'R', (byte)'W', (byte)'1' }); b.Write(BraxRuchy.Kosci.Length); foreach (var k in BraxRuchy.Kosci) S(k); b.Write(lista.Count);
                foreach (var k in lista) { S(k.nazwa); b.Write((byte)(k.petla ? 1 : 0)); b.Write(k.v); b.Write(k.fps); b.Write(k.h.Length); foreach (var h in k.h) { b.Write(h.x); b.Write(h.y); b.Write(h.z); } foreach (var s in k.st) b.Write(s); foreach (var q in k.q) b.Write(q); }
                b.Write(alias.Count); foreach (var a in alias) { S(a.gra); b.Write(a.klip); }
            }
            var dane = ms.ToArray(); var spr = BraxRuchy.CzytajWlasne(dane, BraxRuchy.Kosci); if (spr.Count != alias.Count) throw new InvalidDataException("zapis nie zgadza się z odczytem");
            opis = id + ": klipów właściciela " + lista.Count + " (" + string.Join(", ", lista.Select(k => k.nazwa + (k.od > 0f || k.skok > 6f ? "[" + k.od.ToString("F2") + "-" + k.doo.ToString("F2") + " s, skok " + k.skok.ToString("F0") + "]" : ""))) + "), nazw w grze " + alias.Count + ", chód " + chod.ToString("F2") + (stoi.Count > 0 ? ", STOI W MIEJSCU zamiast iść: " + string.Join(", ", stoi) : "") + ", KB " + (dane.Length >> 10); return dane;
        }
        finally { Object.DestroyImmediate(obr.gameObject); }
    }

    static Klip Pobierz(AnimationClip klip, string nazwa, bool petla, bool stopy, Transform g, BraxCialo c)
    {
        // krzywe wprost z klipu: bez Animatora i bez przeliczania na inny szkielet
        var kr = new Dictionary<string, Krzywe>(); foreach (var w in AnimationUtility.GetCurveBindings(klip))
        {
            if (w.type != typeof(Transform)) continue; bool r = w.propertyName.StartsWith("m_LocalRotation."), p = w.propertyName.StartsWith("m_LocalPosition."); if (!r && !p) { if (w.propertyName.StartsWith("localEuler")) throw new InvalidDataException(nazwa + ": krzywe Eulera zamiast obrotów"); continue; }
            if (!kr.TryGetValue(w.path, out var k)) { var t = w.path == "" ? null : g.Find(w.path); if (!t) continue; k = new Krzywe { t = t, r = new AnimationCurve[4], p = new AnimationCurve[3] }; kr[w.path] = k; }
            int i = "xyzw".IndexOf(w.propertyName[w.propertyName.Length - 1]); (r ? k.r : k.p)[i] = AnimationUtility.GetEditorCurve(klip, w);
        }
        if (kr.Values.Count(k => k.r.All(q => q != null)) < 20) throw new InvalidDataException(nazwa + ": za mało ruchomych kości");
        float dl = klip.length, fps = dl > Dlugi ? FpsDlugie : Fps; int n = Mathf.Max(2, petla ? Mathf.RoundToInt(dl * fps) : Mathf.FloorToInt(dl * fps) + 1), nk = c.kosc.Length; var o = new Klip { nazwa = nazwa, petla = petla, fps = petla ? n / Mathf.Max(.05f, dl) : fps, h = new Vector3[n], st = new float[n], q = new short[n * nk * 4] };
        var poza = new Quaternion[n][]; var nogaL = new Vector3[n]; var nogaP = new Vector3[n]; var ostatnia = new Quaternion[nk]; o.doo = dl; var baza = c.transform; var iq = Quaternion.Inverse(baza.rotation); Vector3 kon = Vector3.zero;
        for (int i = 0; i <= n; i++)
        {
            float t = i == n ? dl : Mathf.Min(dl, i / o.fps); foreach (var k in kr.Values)
            {
                if (k.p.All(q => q != null)) k.t.localPosition = new Vector3(k.p[0].Evaluate(t), k.p[1].Evaluate(t), k.p[2].Evaluate(t));
                if (k.r.All(q => q != null)) { var q = new Quaternion(k.r[0].Evaluate(t), k.r[1].Evaluate(t), k.r[2].Evaluate(t), k.r[3].Evaluate(t)); k.t.localRotation = q.normalized; }
            }
            // obrót każdej kości względem jej pozy T: dokładnie to, co BraxCialo.Krok mnoży z powrotem
            var x = new Quaternion[nk]; for (int j = 0; j < nk; j++) x[j] = c.kosc[j] ? iq * c.kosc[j].rotation * Quaternion.Inverse(c.spocz[j]) : c.rodzic[j] >= 0 ? x[c.rodzic[j]] : Quaternion.identity;
            var bio = baza.InverseTransformPoint(c.kosc[0].position); if (i == n) { ostatnia = x; kon = bio; break; }
            poza[i] = x; o.h[i] = (bio - c.biodra0) / c.biodraY; float Dol(int st, int pal) { float a = baza.InverseTransformPoint(c.kosc[st].position).y - c.stopaY; if (c.kosc[pal]) a = Mathf.Min(a, baza.InverseTransformPoint(c.kosc[pal].position).y - c.palceY); return a; }
            float dL = Dol(12, 13), dP = Dol(20, 21); o.st[i] = Mathf.Min(dL, dP); nogaL[i] = baza.InverseTransformPoint(c.kosc[12].position); nogaP[i] = baza.InverseTransformPoint(c.kosc[20].position); nogaL[i].y = dL; nogaP[i].y = dP;
        }
        // klip nagrany z wejściem i wyjściem: pętla od i do klatek, które są do siebie najbardziej podobne
        float Skok(Quaternion[] a, Quaternion[] b) { float m = 0f; for (int j = 0; j < 22 && j < nk; j++) m = Mathf.Max(m, Quaternion.Angle(a[j], b[j])); return m; }
        if (petla && n > 45 && Skok(ostatnia, poza[0]) > 20f)
        {
            int k = Mathf.Max(1, n / 160), na = 0, nb = n; float naj = Skok(ostatnia, poza[0]); for (int a = 0; a < n / 3; a += k) for (int b = Mathf.Max(a + n / 2, a + 30); b < n; b += k) { float d = Skok(poza[a], poza[b]) + 12f * (1f - (b - a) / (float)n); if (d < naj) { naj = d; na = a; nb = b; } }
            if (nb < n) { ostatnia = poza[nb]; kon = o.h[nb] * c.biodraY + c.biodra0; o.od = na / o.fps; o.doo = nb / o.fps; int m = nb - na; T[] Wytnij<T>(T[] t) { var w = new T[m]; Array.Copy(t, na, w, 0, m); return w; } poza = Wytnij(poza); nogaL = Wytnij(nogaL); nogaP = Wytnij(nogaP); o.h = Wytnij(o.h); o.st = Wytnij(o.st); n = m; dl = m / o.fps; o.q = new short[n * nk * 4]; }
        }
        // przesunięcie całej postaci w klipie zamienia się na prędkość: w gospodarce ruchu to gra przesuwa człowieka
        var dr = kon - (o.h[0] * c.biodraY + c.biodra0); dr.y = 0f; bool jedzie = petla && stopy && dr.magnitude > .35f * c.biodraY; if (jedzie) { o.v = dr.magnitude / dl / c.biodraY; for (int i = 0; i < n; i++) { var d = dr * (i / (float)n); o.h[i] -= d / c.biodraY; nogaL[i] -= d; nogaP[i] -= d; } }
        else if (petla && stopy) o.v = ZeStop(nogaL, nogaP, o.fps, c.biodraY);
        if (stopy) { float m = o.st.Min(); for (int i = 0; i < n; i++) { o.st[i] = (o.st[i] - m) / c.biodraY; o.h[i].y -= m / c.biodraY; } } else for (int i = 0; i < n; i++) o.st[i] = float.NaN;
        // pętla bez skoku: gdy koniec klipu nie spotyka się z początkiem, ostatnie klatki łagodnie do niego wracają
        if (petla) { o.skok = Skok(ostatnia, poza[0]); if (o.skok > 6f) { int m = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(.35f, 1.5f, o.skok / 70f) * o.fps), 2, Mathf.Max(2, n / 4)); for (int i = n - m; i < n; i++) { float w = Mathf.SmoothStep(0f, 1f, (i - (n - m) + 1f) / (m + 1f)); for (int j = 0; j < nk; j++) poza[i][j] = Quaternion.Slerp(poza[i][j], poza[0][j], w); o.h[i] = Vector3.Lerp(o.h[i], o.h[0], w); if (stopy) o.st[i] = Mathf.Lerp(o.st[i], o.st[0], w); } } }
        for (int i = 0; i < n; i++) for (int j = 0; j < nk; j++) { var q = poza[i][j].normalized; int a = (i * nk + j) * 4; o.q[a] = K(q.x); o.q[a + 1] = K(q.y); o.q[a + 2] = K(q.z); o.q[a + 3] = K(q.w); }
        for (int i = 0; i < n; i++) if (float.IsNaN(o.h[i].x + o.h[i].y + o.h[i].z)) throw new InvalidDataException(nazwa + ": zepsuta klatka " + i); return o;
    }
    static short K(float x) => (short)Mathf.RoundToInt(Mathf.Clamp(x, -1f, 1f) * 32767f);

    // chód w miejscu: prędkość to cofanie się stopy, która akurat stoi na ziemi
    static float ZeStop(Vector3[] l, Vector3[] p, float fps, float biodra)
    {
        int n = l.Length; float ziemia = Mathf.Min(l.Min(q => q.y), p.Min(q => q.y)); var v = new List<float>(); for (int i = 0; i < n; i++) { int k = (i + 1) % n; var s = l[i].y < p[i].y ? l : p; if (s[i].y - ziemia > .05f * biodra || s[k].y - ziemia > .05f * biodra) continue; v.Add((s[i].z - s[k].z) * fps / biodra); }
        if (v.Count == 0) return 0f; v.Sort(); float m = v[v.Count / 2]; return m < .15f ? 0f : m;
    }
}
#endif

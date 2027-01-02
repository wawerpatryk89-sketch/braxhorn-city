using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Poprawki aut z przeglądu 2.01.2027 (właściciel: „czy gdzieś są koła kwadratowe, czy wszędzie się drzwi otwierają”).
/// Każdy plik Dane/[auto].bytes zawiera gotowe siatki dla węzłów jednego GLB: okrągłe koła, drzwi wycięte po linii szwu,
/// odwrócone ściany. Oryginalne GLB zostają nietknięte. Wszystkie węzły są sprawdzane przed pierwszą zmianą: gdy model
/// w projekcie jest inny niż mierzony, auto zostaje bez zmian i w konsoli jest ostrzeżenie.
/// Format i sposób liczenia: unity-tools/mistrzowie/auta_poprawki/README.md
/// </summary>
public static class BraxAutaPoprawki
{
    public const string Folder = "Assets/Braxhorn/AutaPoprawki/";
    const string Dane = Folder + "Dane/", Siatki = Folder + "Siatki/", Znak = "BXP_";
    static readonly string[] Auta = { "E7", "GT4", "S9", "grancoupe_bx10019", "hypergt_bx10018", "graphite_bx10014", "metalik_bx10010", "vanta_bx10020", "r9_bx10021",
        "policja_bx10001", "policja_bx10002", "spkp_bx10003",
        "klasyk_star_zielony", "klasyk_star_pomaranczowy", "klasyk_syrena_niebieska", "klasyk_zuk_bus" };

    sealed class Operacja
    {
        public char typ;
        public string nazwa, zawias;
        public Vector3 pozycja, skala, min, max;
        public Quaternion obrot;
        public (string nazwa, int ktory)[] sciezka;
        public int[] sloty; public int[][] trojkaty;
        public Vector3[] v, n; public Vector2[] uv;
        public Transform cel;
    }

    /// <summary>glb: korzeń wczytanego modelu (np. „E7 | GLB”). dopisek: "" albo "_lod1".</summary>
    public static bool Zastosuj(Transform glb, string plik, string dopisek = "")
    {
        string sciezkaDanych = Dane + plik.ToLowerInvariant() + dopisek + ".bytes";
        if (!glb || !File.Exists(sciezkaDanych)) return false;
        if (glb.GetComponentsInChildren<MeshFilter>(true).Any(f => f.sharedMesh && f.sharedMesh.name.StartsWith(Znak, StringComparison.Ordinal))) return true;
        var operacje = Wczytaj(sciezkaDanych);

        // najpierw sprawdzenie wszystkiego, potem zmiany
        foreach (var o in operacje)
        {
            if (o.sciezka == null) continue;
            o.cel = Znajdz(glb, o.sciezka);
            if (!o.cel) return Odrzuc(plik, dopisek, "brak węzła " + string.Join("/", o.sciezka.Select(s => s.nazwa)));
            if (o.typ != 'M') continue;
            var f = o.cel.GetComponent<MeshFilter>();
            if (!f || !f.sharedMesh) return Odrzuc(plik, dopisek, "brak siatki " + o.cel.name);
            var b = f.sharedMesh.bounds; float luz = .004f + .02f * (o.max - o.min).magnitude;
            if ((b.min - o.min).magnitude > luz || (b.max - o.max).magnitude > luz) return Odrzuc(plik, dopisek, "inny kształt " + o.cel.name);
            if (f.sharedMesh.subMeshCount != o.sloty.Length) return Odrzuc(plik, dopisek, "inna liczba materiałów " + o.cel.name);
        }

        var zawiasy = new Dictionary<string, Transform>();
        foreach (var t in glb.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("BX_DoorPivot_", StringComparison.Ordinal)) zawiasy[t.name] = t;
        foreach (var o in operacje.Where(o => o.typ == 'P'))
        {
            var t = new GameObject(o.nazwa).transform;
            t.SetParent(glb, false); t.localPosition = o.pozycja; t.localRotation = o.obrot; t.localScale = o.skala;
            zawiasy[o.nazwa] = t;
        }
        int nr = 0;
        foreach (var o in operacje)
        {
            nr++;
            if (o.typ == 'C')
            {
                var wzor = o.cel.GetComponent<MeshRenderer>();
                var go = new GameObject(o.nazwa); go.layer = o.cel.gameObject.layer;
                go.transform.SetParent(zawiasy[o.zawias], false);
                go.AddComponent<MeshFilter>().sharedMesh = Siatka(plik + dopisek + "_" + nr, o);
                var r = go.AddComponent<MeshRenderer>(); var ms = wzor.sharedMaterials;
                r.sharedMaterials = o.sloty.Select(s => ms[s]).ToArray();
                r.shadowCastingMode = wzor.shadowCastingMode; r.receiveShadows = wzor.receiveShadows;
                r.lightProbeUsage = wzor.lightProbeUsage; r.reflectionProbeUsage = wzor.reflectionProbeUsage;
                DopiszObok(glb, wzor, r);
            }
            else if (o.typ == 'T') o.cel.localPosition = o.pozycja;
            else if (o.typ == 'R')
            {
                o.cel.SetParent(zawiasy[o.zawias], true);
                foreach (var t in o.cel.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            }
            else if (o.typ == 'M') o.cel.GetComponent<MeshFilter>().sharedMesh = Siatka(plik + dopisek + "_" + nr, o);
        }
        foreach (var o in operacje.Where(o => o.typ == 'D'))
            if (o.cel) UnityEngine.Object.DestroyImmediate(o.cel.gameObject);
        Debug.Log("AUTA_POPRAWKI " + plik + dopisek + ": " + string.Join(", ", operacje.GroupBy(o => o.typ).Select(g => g.Key + "=" + g.Count())));
        return true;
    }

    // część wycięta z nadwozia pokazuje się na tych samych poziomach LOD co jej źródło: blacha drzwi tylko z bliska (dalsze
    // nadwozia są całe), szyba drzwi tam, gdzie reszta szyb
    static void DopiszObok(Transform glb, Renderer wzor, Renderer nowy)
    {
        foreach (var grupa in glb.GetComponentsInChildren<LODGroup>(true))
        {
            var lody = grupa.GetLODs(); bool zmiana = false;
            for (int i = 0; i < lody.Length; i++)
            {
                if (!lody[i].renderers.Contains(wzor)) continue;
                lody[i].renderers = lody[i].renderers.Append(nowy).ToArray(); zmiana = true;
            }
            if (zmiana) grupa.SetLODs(lody);
        }
    }

    // Klasyki z jednobryłowym nadwoziem: drzwi wycięte 2.01. Fotel i miejsce przy drzwiach są zmierzone w modelu (metry auta):
    // wzór z długości pojazdu sadzał kierowcę Stara na skrzyni, a Żuka i Syreny za nisko. Zawiasy wszystkich są z przodu
    // (Syrena 105 też: tylko 100-104 otwierały się „pod prąd”). BX_Kierownica to nowa kierownica, kręci się przy skręcie.
    static readonly Dictionary<string, (Vector3 biodra, float podejscieZ)> DrzwiKlasykow = new Dictionary<string, (Vector3, float)>
    {
        ["star_zielony"] = (new Vector3(-.57f, 1.55f, 2.07f), 1.92f),
        ["star_pomaranczowy"] = (new Vector3(-.57f, 1.52f, 2.15f), 2.00f),
        ["syrena_niebieska"] = (new Vector3(-.33f, .58f, .05f), -.10f),
        ["zuk_bus"] = (new Vector3(-.40f, 1.10f, .78f), .63f),
    };

    /// <summary>Drzwi kierowcy klasyka pod animację wsiadania. Bez wyciętych drzwi auto zostaje takie, jakie było.</summary>
    public static bool DrzwiKlasyka(Transform root, string model, BraxChampionsCar car, float skala)
    {
        if (!car || !DrzwiKlasykow.TryGetValue(model, out var d)) return false;
        var zawias = root.Find("BX_DoorPivot_FL"); if (!zawias) return false;
        foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("BX_DoorPivot_", StringComparison.Ordinal) || t.name == "BX_Kierownica"))
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
        car.doorHinge = zawias; car.doorAxis = Vector3.down;   // MoveDoor kręci o -65 stopni
        var kierownica = root.Find("BX_Kierownica"); if (kierownica) car.kierownicaModelu = kierownica;
        car.driverSeat.localPosition = d.biodra * skala;
        var p = car.doorApproach.localPosition; car.doorApproach.localPosition = new Vector3(p.x, p.y, d.podejscieZ * skala);
        return true;
    }

    static bool Odrzuc(string plik, string dopisek, string powod)
    {
        Debug.LogWarning("DO POPRAWKI AUTA_POPRAWKI " + plik + dopisek + ": " + powod + " - auto zostaje bez zmian");
        return false;
    }

    static Transform Znajdz(Transform t, (string nazwa, int ktory)[] sciezka)
    {
        foreach (var (nazwa, ktory) in sciezka)
        {
            Transform znaleziony = null; int k = 0;
            for (int i = 0; i < t.childCount; i++)
            {
                var d = t.GetChild(i);
                if (d.name != nazwa || k++ != ktory) continue;
                znaleziony = d; break;
            }
            if (!znaleziony) return null;
            t = znaleziony;
        }
        return t;
    }

    static List<Operacja> Wczytaj(string plik)
    {
        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(plik)), Encoding.UTF8);
        if (new string(r.ReadChars(4)) != "BXA1") throw new InvalidDataException(plik);
        Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        void Uklad(Operacja o) { o.pozycja = V(); o.obrot = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); o.skala = V(); }
        (string, int)[] Sciezka() { var s = new (string, int)[r.ReadInt32()]; for (int i = 0; i < s.Length; i++) s[i] = (r.ReadString(), r.ReadInt32()); return s; }
        void Geometria(Operacja o)
        {
            o.sloty = new int[r.ReadInt32()]; for (int i = 0; i < o.sloty.Length; i++) o.sloty[i] = r.ReadInt32();
            int n = r.ReadInt32(); o.v = new Vector3[n]; o.n = new Vector3[n]; o.uv = new Vector2[n];
            for (int i = 0; i < n; i++) { o.v[i] = V(); o.n[i] = V(); o.uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
            o.trojkaty = new int[o.sloty.Length][];
            for (int s = 0; s < o.sloty.Length; s++) { var t = o.trojkaty[s] = new int[r.ReadInt32()]; for (int i = 0; i < t.Length; i++) t[i] = r.ReadInt32(); }
        }
        var wynik = new List<Operacja>(); int ile = r.ReadInt32();
        for (int k = 0; k < ile; k++)
        {
            var o = new Operacja { typ = (char)r.ReadByte() };
            switch (o.typ)
            {
                case 'P': o.nazwa = r.ReadString(); Uklad(o); break;
                case 'C': o.zawias = r.ReadString(); o.nazwa = r.ReadString(); o.sciezka = Sciezka(); Geometria(o); break;
                case 'R': o.sciezka = Sciezka(); o.zawias = r.ReadString(); Uklad(o); break;
                case 'T': o.sciezka = Sciezka(); Uklad(o); break;
                case 'D': o.sciezka = Sciezka(); break;
                case 'M': o.sciezka = Sciezka(); o.min = V(); o.max = V(); Geometria(o); break;
                default: throw new InvalidDataException(plik + " operacja " + (int)o.typ);
            }
            wynik.Add(o);
        }
        if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException(plik + ": dane po końcu");
        return wynik;
    }

    static Mesh Siatka(string nazwa, Operacja o)
    {
        string sciezka = Siatki + Znak + nazwa + ".asset";
        var gotowa = AssetDatabase.LoadAssetAtPath<Mesh>(sciezka);
        if (gotowa && gotowa.vertexCount == o.v.Length) return gotowa;
        var m = new Mesh { name = Znak + nazwa, indexFormat = o.v.Length >= 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(o.v); m.SetNormals(o.n); m.SetUVs(0, o.uv); m.subMeshCount = o.trojkaty.Length;
        for (int s = 0; s < o.trojkaty.Length; s++) m.SetTriangles(o.trojkaty[s], s, false);
        m.RecalculateBounds(); m.RecalculateTangents();
        Directory.CreateDirectory(Siatki);
        if (gotowa) AssetDatabase.DeleteAsset(sciezka);
        AssetDatabase.CreateAsset(m, sciezka);
        return m;
    }

    /// <summary>S9: drzwi podnoszone do góry (65°) z lekkim odchyleniem na zewnątrz. Zawias pionowy trafiałby w błotnik.</summary>
    public static void DrzwiUnoszone(Transform root)
    {
        var rig = root.GetComponent<BraxChampionsDrzwiSalonu>(); if (!rig) return;
        var kanaly = new List<BraxChampionsDrzwiSalonu.Kanal>();
        foreach (var s in rig.skrzydla)
        {
            var k = new Vector4[21];
            for (int i = 0; i < k.Length; i++)
            {
                float t = i / 20f; var q = s.zamkniete * Quaternion.AngleAxis((s.lewe ? 9f : -9f) * Mathf.Min(1f, t / .35f), Vector3.up) * Quaternion.AngleAxis(65f * t, Vector3.right);
                k[i] = new Vector4(q.x, q.y, q.z, q.w);
            }
            kanaly.Add(new BraxChampionsDrzwiSalonu.Kanal { cel = s.zawias, drzwi = true, klatki = k });
        }
        rig.kanaly = kanaly.ToArray();
    }

    // ---------------------------------------------------------------- otwarta scena (bez ponownego generowania salonu)
    [MenuItem("BRAXHORN/Auta/Popraw koła i drzwi w otwartej scenie")]
    public static void OtwartaScena()
    {
        int zrobione = 0, drzwi = 0;
        var wszystkie = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToArray();
        foreach (var glb in wszystkie)
        {
            if (!glb) continue;
            foreach (var plik in Auta)
            {
                bool blisko = glb.name == plik + " | GLB" || glb.name == plik + "(Clone)" || glb.name.StartsWith("ORIGINAL " + plik + " ", StringComparison.Ordinal)
                    || (glb.name.StartsWith("KLASYK | ", StringComparison.Ordinal) && glb.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith(plik + "_kolo", StringComparison.Ordinal))), daleko = glb.name == "LOD1 " + plik || glb.name == plik + "_LOD1(Clone)";
                if (!blisko && !daleko) continue;
                var przed = glb.GetComponentsInChildren<Renderer>(true);
                if (!Zastosuj(glb, plik, daleko ? "_lod1" : "")) continue;
                zrobione++; if (daleko) continue;
                if (plik.StartsWith("klasyk_", StringComparison.Ordinal) && DrzwiKlasyka(glb, plik.Substring(7), glb.GetComponent<BraxChampionsCar>(), BraxClaudeOsiedle.K)) { drzwi++; continue; }
                var nowe = glb.GetComponentsInChildren<Renderer>(true).Except(przed).ToArray();
                DopiszDoLod(glb, nowe); DopiszDoKonfiguratora(glb, nowe);
            }
        }
        // zawiasy od nowa: także auta bez zmian w siatkach (podwójny zawias R9 i VANTA X)
        foreach (var glb in Resources.FindObjectsOfTypeAll<Transform>().Where(t => t && t.gameObject.scene.IsValid() && (t.name.EndsWith(" | GLB", StringComparison.Ordinal) || t.name == "S9(Clone)")).ToArray())
        {
            bool s9 = glb.name == "S9(Clone)"; string plik = s9 ? "S9" : glb.name.Substring(0, glb.name.Length - 6);
            var root = s9 ? glb.parent : glb.parent ? glb.parent.parent : null; if (!root) continue;
            var stary = root.GetComponent<BraxChampionsDrzwiSalonu>();
            if (stary && stary.kanaly.Length > 0) continue;                                  // V77, K88: własne klatki z modelu
            if (!glb.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("BX_DoorPivot_", StringComparison.Ordinal))) continue;
            bool interakcja = s9 || root.name.EndsWith("ekspozycja", StringComparison.Ordinal) || (stary && stary.interakcjaNaEkspozycji);
            float skala = stary ? stary.skala : glb.lossyScale.y;
            if (stary) UnityEngine.Object.DestroyImmediate(stary);
            BraxChampionsDrzwiSalonuBuild.Przygotuj(root, plik, interakcja, skala);
            if (s9) DrzwiUnoszone(root);
            drzwi++;
        }
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("AUTA_POPRAWKI scena: modele " + zrobione + ", zawiasy " + drzwi + ". Zapisz scenę (Ctrl+S).");
    }

    static void DopiszDoLod(Transform glb, Renderer[] nowe)
    {
        var grupa = glb.GetComponentInParent<LODGroup>(true); if (!grupa) return;
        var lody = grupa.GetLODs(); if (lody.Length == 0) return;
        for (int i = 0; i < lody.Length; i++) lody[i].renderers = lody[i].renderers.Where(r => r).ToArray();
        lody[0].renderers = lody[0].renderers.Concat(nowe).Distinct().ToArray();
        grupa.SetLODs(lody);
    }

    // blacha nowych drzwi ma zmieniać kolor razem z autem: te same materiały, które konfigurator już maluje
    static void DopiszDoKonfiguratora(Transform glb, Renderer[] nowe)
    {
        foreach (var k in Resources.FindObjectsOfTypeAll<BraxChampionsKonfigurator>())
        {
            if (!k.gameObject.scene.IsValid()) continue;
            var so = new SerializedObject(k); var it = so.GetIterator(); bool zmiana = false;
            var pary = new List<(string r, string g)>();
            while (it.Next(true)) if (it.isArray && it.name == "nadwozie") pary.Add((it.propertyPath, it.propertyPath.Substring(0, it.propertyPath.Length - "nadwozie".Length) + "gniazda"));
            foreach (var (pr, pg) in pary)
            {
                var ar = so.FindProperty(pr); var ag = so.FindProperty(pg); if (ar == null || ag == null) continue;
                var farby = new HashSet<Material>(); int n = Mathf.Min(ar.arraySize, ag.arraySize);
                for (int i = 0; i < n; i++)
                {
                    var r = ar.GetArrayElementAtIndex(i).objectReferenceValue as Renderer; int g = ag.GetArrayElementAtIndex(i).intValue;
                    if (r && r.transform.IsChildOf(glb) && g >= 0 && g < r.sharedMaterials.Length) farby.Add(r.sharedMaterials[g]);
                }
                if (farby.Count == 0) continue;
                foreach (var r in nowe)
                    for (int g = 0; g < r.sharedMaterials.Length; g++)
                    {
                        if (!farby.Contains(r.sharedMaterials[g])) continue;
                        ar.arraySize = ag.arraySize = n + 1;
                        ar.GetArrayElementAtIndex(n).objectReferenceValue = r; ag.GetArrayElementAtIndex(n).intValue = g; n++; zmiana = true;
                    }
            }
            if (zmiana) so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

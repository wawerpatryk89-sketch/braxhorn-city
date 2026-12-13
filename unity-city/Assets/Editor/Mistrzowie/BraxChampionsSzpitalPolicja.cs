using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Osiedle A w skali oryginału. Dwa budynki obejmują całą parę, łącznie z kolizjami i drzwiami.
// Jeśli eksport R2 jest niedostępny lub nie uda się go wczytać, zostają dotychczasowe budynki R1.
// Wariant rezerwowy z miasta R1 (owner 7.12.2026 18:25-18:26: "Szpital skopiował z
// miasta R1. Tam jest fajny szpital", "tak samo komisariat tam jest ... też możesz go wziąć, skopiować", "Dobra, ustalone.
// Bierz komisariat i szpital z miasta R1. Znaczy ... skopiuj, bo tam zostaw ... Tylko coś tam trochę zmieni, żeby troszeczkę
// inaczej to było ... że nie był taki sam"; 18:56 "Zrób to, co masz. Stację, szpital, policję").
//
// R1's own generator builds them here (BraxRegionTylyB.BudynkiZachodu, Assets/Editor/Claude/Region - not changed; R1 keeps
// its two): the glass curtain wall with fins, automatic doors, the hall with its desk (REJESTRACJA / DYŻURNY), the lift
// with every floor on its panel, the furnished floors (wards with beds, rehabilitation; the criminal department, the
// briefing room), WCs and the escape stair; the hospital's red cross on its crown. Its fronts face +z: both stand on the
// SOUTH side of road Z935 (north of the two hotels' plots), their fronts on the sidewalk's inner edge.
// Not the same as in R1 (what its public door lets a caller choose, and what can be changed after it has built):
//   - their sizes: R1's are both 28 x 17.5 m; here the hospital is 40 x 22 m, the police station 34 x 20 m;
//   - the colour of the facade's fins: R1's hospital light grey, its police navy; here the hospital's fins are white with a
//     green cast, the police station's graphite.
// The number of floors (hospital 4, police 3) and the floors' use are R1's - they are set inside its generator.
// R1's ground is 0.15 high, the city's sidewalk 0.16 x K = 0.207: one steps 5.7 cm down through the doors (a granite
// threshold closes the edge). Their footprints are cut out of the foundation (layout.SLUZBY_SITES).
// Not run in Unity when it was written.
public static class BraxChampionsSzpitalPolicja
{
    static float K => BraxClaudeOsiedle.K;
    // plan units: the fronts on the south sidewalk's inner edge of Z935; each building's west side
    public const float FrontZ = 918f, SzpitalX0 = 850f, PolicjaX0 = 1010f;
    public const float PlacSzer = 44f, PlacGleb = 36f;
    static Rect Plac(float x) => new Rect(x * K, FrontZ * K - PlacGleb, PlacSzer, PlacGleb);
    public static Rect PlacSzpital => Plac(SzpitalX0);
    public static Rect PlacPolicja => Plac(PolicjaX0);
    // metres of the world (R1's generator works in them)
    public const float SzpitalSzer = 40f, SzpitalGleb = 22f, PolicjaSzer = 34f, PolicjaGleb = 20f;
    public const float PoziomR1 = .15f, ChodnikMiasta = .16f;                             // BraxRegionTylyB.YC; layout.PAVING_Y
    public static readonly Color LizenySzpitala = new Color(.84f, .92f, .88f), LizenyPolicji = new Color(.13f, .15f, .19f);
    public const string Nazwa = "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT";
    public static int Zbudowane;

    public static Rect Szpital => Rect.MinMaxRect(SzpitalX0 * K, FrontZ * K - SzpitalGleb, SzpitalX0 * K + SzpitalSzer, FrontZ * K);
    public static Rect Policja => Rect.MinMaxRect(PolicjaX0 * K, FrontZ * K - PolicjaGleb, PolicjaX0 * K + PolicjaSzer, FrontZ * K);
    static Vector4 Plan(Rect r) => new Vector4(r.xMin / K, r.yMin / K, r.width / K, r.height / K);

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane = 0;
        var para = new GameObject(Nazwa + " | Osiedle A, Z935").transform;
        para.SetParent(parent, false);
        try
        {
            void Ustaw(string id, Rect plac, float z)
            {
                // Osie budynków w Osiedlu są na x=-86, drzwi 15 m przed środkiem.
                var ruch = new Vector3(plac.center.x + 86f, ChodnikMiasta * K, plac.yMax - 19f - z);
                var t = BraxClaudeOsiedle.UslugaMistrzow(id, z, ruch, para);
                Physics.SyncTransforms();
                var problem = SprawdzUsluge(t, plac, id);
                if (problem != null) throw new InvalidDataException(problem);
            }
            Ustaw("szpital", PlacSzpital, 14f);
            Ustaw("komisariat", PlacPolicja, -42f);
            Zbudowane = 2;
            Debug.Log("MISTRZOWIE_USLUGI_OSIEDLE 2/2, 40 x 30 m, wejścia od Z935");
            return para;
        }
        catch (Exception e)
        {
            UnityEngine.Object.DestroyImmediate(para.gameObject);
            BraxBuildQuality.Warn("MISTRZOWIE_USLUGI_R1 — nie udało się przenieść pary z Osiedla. Używam R1. " + e.Message);
        }
        return ZbudujR1(parent);
    }

    // Sprawdzamy to samo przy wyborze wersji i przy ponownym otwarciu sceny.
    public static string SprawdzUsluge(Transform t, Rect plac, string id)
    {
        if (!t || !t.gameObject.activeInHierarchy) return id + " — brak budynku";
        var drzwi = t.GetComponentsInChildren<BraxCityDoor>();
        int ile = id == "szpital" ? 6 : 2; // wejście i wyjście oraz cztery gabinety szpitala
        if (drzwi.Length != ile || drzwi.Any(d => !d.enabled || d.leaves == null || d.leaves.Length == 0 ||
            d.sides == null || d.sides.Length != d.leaves.Length || d.leaves.Any(l => !l || !l.IsChildOf(d.transform)
                || !l.GetComponents<BoxCollider>().Any(b => b.enabled && !b.isTrigger && b.size.y > 2f)
                || !l.GetComponentsInChildren<MeshRenderer>().Any(m => m.enabled && m.sharedMaterial))))
            return id + " — drzwi, skrzydła lub kolizje";
        foreach (float z in new[] { plac.yMax - 4f, plac.yMin + 2f })
            if (!drzwi.Any(d => Mathf.Abs(d.transform.position.x - plac.center.x) < .05f &&
                Mathf.Abs(d.transform.position.z - z) < .05f && Mathf.Abs(d.transform.position.y - (ChodnikMiasta*K + .06f)) < .05f))
                return id + " — położenie wejść";
        var pudla = t.GetComponentsInChildren<BoxCollider>().Where(b => b.enabled && !b.isTrigger).ToArray();
        if (!pudla.Any(b => Mathf.Abs(b.size.x - PlacSzer) < .01f && Mathf.Abs(b.size.z - PlacGleb) < .01f
            && Vector2.Distance(plac.center, new Vector2(b.bounds.center.x, b.bounds.center.z)) < .05f))
            return id + " — brak podłoża";
        // Osobno oba boki oraz lewe i prawe skrzydło z przodu i z tyłu.
        // Powtórzona kolizja w jednym miejscu nie zastąpi brakującej w drugim.
        float osZ = plac.yMax - 19f;
        bool Sciana(float x, float z, float w, float d) => pudla.Any(b =>
            Mathf.Abs(b.bounds.center.x - (plac.center.x + x)) <= .2f && Mathf.Abs(b.bounds.center.z - (osZ + z)) <= .2f &&
            b.bounds.min.y <= ChodnikMiasta*K + .05f && b.bounds.max.y >= ChodnikMiasta*K + 4.45f &&
            Mathf.Abs(b.bounds.size.x - w) <= .25f && Mathf.Abs(b.bounds.size.z - d) <= .25f);
        foreach (float strona in new[] { -1f, 1f })
            if (!Sciana(20f * strona, 0f, .35f, 30f) || !Sciana(11f * strona, 15f, 18f, .35f)
                || !Sciana(11f * strona, -15f, 18f, .35f))
                return id + " — brak ścian z kolizjami";
        var bryla = t.Find("bryła " + id);
        if (!bryla || !bryla.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled && r.sharedMaterial &&
            r.bounds.size.y >= 4.45f && Mathf.Max(r.bounds.size.x, r.bounds.size.z) >= 29f))
            return id + " — brak geometrii ścian";
        return null;
    }

    static Transform ZbudujR1(Transform parent)
    {
        var g = new GameObject(Nazwa + " | R1, Z935").transform; g.SetParent(parent, false);
        string brak = null;
        try { BraxRegionTylyB.BudynkiZachodu(null, g, Policja, Szpital); }
        catch (Exception ex) { brak = ex.GetType().Name + ": " + ex.Message; }

        // The reserved R2 plot extends behind and to the right of the old building.
        void UzupelnijPlac(Rect dom, Rect plac, string id)
        {
            var tyl = Plan(Rect.MinMaxRect(plac.xMin, plac.yMin, plac.xMax, dom.yMin));
            var bok = Plan(Rect.MinMaxRect(dom.xMax, dom.yMin, plac.xMax, plac.yMax));
            BraxChampionsParkCentralny.TrawnikMiasta(g, id + " / tył", id + "_tyl", tyl.x, tyl.y, tyl.z, tyl.w);
            BraxChampionsParkCentralny.TrawnikMiasta(g, id + " / bok", id + "_bok", bok.x, bok.y, bok.z, bok.w);
        }
        UzupelnijPlac(Szpital, PlacSzpital, "szpital");
        UzupelnijPlac(Policja, PlacPolicja, "komisariat");
        // R1's generator catches its own steps' errors: what stands is counted here
        var budynki = g.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Wieżowiec ") && t.GetComponentsInChildren<MeshRenderer>(true).Length > 0).ToList();
        if (brak == null && budynki.Count != 2) brak = "generator R1 postawił " + budynki.Count + " z 2 budynków (błąd w logu: BRAXHORN_MIASTO_B)";
        if (brak != null)
        {
            // the footprints are cut out of the foundation: nobody may fall through them
            BraxBuildQuality.Warn("DO POPRAWKI SZPITAL_POLICJA " + brak + " - na brakujących działkach sam trawnik miasta");
            if (!budynki.Any(t => t.name.Contains("SZPITAL"))) { var p = Plan(Szpital); BraxChampionsParkCentralny.TrawnikMiasta(g, "szpital: sam trawnik", "szpital_trawnik_zastepczy", p.x, p.y, p.z, p.w); }
            if (!budynki.Any(t => t.name.Contains("KOMISARIAT"))) { var p = Plan(Policja); BraxChampionsParkCentralny.TrawnikMiasta(g, "komisariat: sam trawnik", "komisariat_trawnik_zastepczy", p.x, p.y, p.z, p.w); }
        }
        Zbudowane = budynki.Count;
        // not the same as in R1: the fins' colour (their material is this building's own, named after it)
        int przemalowane = 0;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
            foreach (var m in r.sharedMaterials)
            {
                if (!m || !m.name.Contains("lizeny")) continue;
                var kolor = m.name.Contains("SZPITAL") ? LizenySzpitala : m.name.Contains("KOMISARIAT") ? LizenyPolicji : m.color;
                if (m.color != kolor) { m.color = kolor; EditorUtility.SetDirty(m); przemalowane++; }
            }
        // the granite threshold along each front: the city's sidewalk ends on stone over R1's lower floor
        var granit = BraxChampionsPromenadeFurniture.Kerb;
        if (!granit) granit = BraxChampionsFoundation.SourceMaterial("sluzby_prog_granit", "granite_tile_03", 1.6f, new Color(.80f, .82f, .86f));
        foreach (var t in budynki)
        {
            var r = t.name.Contains("SZPITAL") ? Szpital : Policja;
            var prog = GameObject.CreatePrimitive(PrimitiveType.Cube); prog.name = "próg przy chodniku miasta (granit)"; prog.transform.SetParent(t, false);
            float y0 = PoziomR1 - .10f, y1 = ChodnikMiasta * K;
            prog.transform.position = new Vector3(r.center.x, (y0 + y1) * .5f, r.yMax - .03f);
            prog.transform.localScale = new Vector3(r.width, y1 - y0, .06f);
            prog.GetComponent<MeshRenderer>().sharedMaterial = granit;
        }
        Debug.Log("MISTRZOWIE_SZPITAL_POLICJA buildings=" + budynki.Count + "/2 hospital " + SzpitalSzer + "x" + SzpitalGleb + " m at plan x " + SzpitalX0 + " police " + PolicjaSzer + "x" + PolicjaGleb
                  + " m at plan x " + PolicjaX0 + " fronts on z " + FrontZ + " (Z935 south sidewalk) finsRepainted=" + przemalowane + " floor y " + PoziomR1 + " sidewalk y " + (ChodnikMiasta * K).ToString("F3"));
        return g;
    }
}

public static partial class BraxClaudeOsiedle
{
    [Serializable] sealed class DaneUslugMM
    {
        public BrylaMM[] boxes;
        public WejscieMM[] doors;
        public string[] collisionMeshes;
    }
    [Serializable] sealed class BrylaMM { public float minX,maxX,minZ,maxZ,bottom,top; }
    [Serializable] sealed class SkrzydloMM { public string name; public float side,center,height,width; }
    [Serializable] sealed class WejscieMM { public string id,label; public float x,y,z,yaw; public SkrzydloMM[] leaves; }

    // Import only the selected original meshes, before applying Osiedle's own facade, signage
    // and office passes. glTFast already mirrors X on geometry, the JSON still needs the mirror.
    public static Transform UslugaMistrzow(string id, float cz, Vector3 move, Transform para)
    {
        string path = "Assets/Source/Claude/Osiedle/Uslugi/" + id;
        if (!File.Exists(path + ".gltf")) throw new FileNotFoundException("Brak eksportu Osiedla " + id);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".gltf") ??
            AssetDatabase.LoadAllAssetsAtPath(path + ".gltf").OfType<GameObject>().FirstOrDefault();
        if (!model) throw new FileNotFoundException("Brak bryły Osiedla " + path);
        var dane = JsonUtility.FromJson<DaneUslugMM>(File.ReadAllText(path + ".json"));
        if (dane == null || dane.boxes == null || dane.boxes.Length == 0 || dane.doors == null || dane.doors.Length == 0)
            throw new InvalidDataException("Brak kolizji lub drzwi Osiedla " + id);
        return CzescDlaMiasta("Osiedle A | " + id, move, () =>
        {
            root.SetParent(para, true);
            var estate = UnityEngine.Object.Instantiate(model, root, false).transform;
            estate.name = "bryła " + id;
            foreach (var mr in estate.GetComponentsInChildren<MeshRenderer>(true))
                mr.sharedMaterials = mr.sharedMaterials.Select(m => m ? BraxRegion.CityMaterial(m) : m).ToArray();
            var nodes = estate.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(x=>x.Key,x=>x.First());
            var physics = new GameObject("kolizje oryginału").transform;
            physics.SetParent(colliders,false);
            foreach (var key in dane.collisionMeshes ?? Array.Empty<string>())
            {
                if (!nodes.TryGetValue(key,out var obj)) throw new InvalidDataException("Brak siatki "+key);
                foreach (var f in obj.GetComponentsInChildren<MeshFilter>(true))
                    if (f.sharedMesh && !f.GetComponent<Collider>()) f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            }
            foreach (var b in dane.boxes)
            {
                if (b.maxX<=b.minX || b.maxZ<=b.minZ || b.top<=b.bottom) continue;
                var o = new GameObject("kolizja "+id);
                o.transform.SetParent(physics,false);
                o.transform.localPosition = new Vector3(-b.minX-b.maxX,b.top+b.bottom,b.minZ+b.maxZ)*.5f;
                o.AddComponent<BoxCollider>().size = new Vector3(b.maxX-b.minX,b.top-b.bottom,b.maxZ-b.minZ);
            }
            foreach (var d in dane.doors)
            {
                var door = new GameObject("Osiedle "+id+" | "+d.id).AddComponent<BraxCityDoor>();
                door.transform.SetParent(root,false);
                door.transform.SetPositionAndRotation(new Vector3(-d.x,d.y,d.z), Quaternion.Euler(0,-d.yaw*Mathf.Rad2Deg,0));
                door.id="MM_"+id+"_"+d.id; door.label=d.label;
                door.leaves=new Transform[d.leaves.Length]; door.sides=new float[d.leaves.Length];
                for (int i=0;i<d.leaves.Length;i++)
                {
                    var leaf=d.leaves[i];
                    if (!nodes.TryGetValue(leaf.name,out var pivot)) throw new InvalidDataException("Brak drzwi "+leaf.name);
                    pivot.SetParent(door.transform,true);
                    door.leaves[i]=pivot; door.sides[i]=leaf.side;
                    var box=pivot.gameObject.AddComponent<BoxCollider>();
                    box.center=new Vector3(-leaf.center,leaf.height*.5f,0);
                    box.size=new Vector3(leaf.width,leaf.height,.14f);
                }
            }
            Physics.SyncTransforms();
            CivicFacades(id);
            SzyldyBudynkowA(estate, physics, id);
            FlushElewacje();
            if (id=="komisariat")
            {
                offDesk=Model("metal_office_desk"); offChair=Model("dining_chair_02"); offArm=Model("modern_arm_chair_01");
                offSofa=Model("sofa_02"); offLamp=Model("modern_ceiling_lamp_01"); offShelf=Model("drawer_cabinet");
                offPads=Model("office_notepads"); offBoard=Model("standing_chalkboard_01");
                PoliceInterior(estate,physics);
            }
            // Original interior floors are above zero. Keep the underfloor solid at both exits.
            group = id+" / dojście od Z935";
            var stone=Pbr("wejście usługi Osiedle", "concrete_pavement_02",2.4f,new Color(.78f,.78f,.77f));
            BoxMinMax(stone,-108f,-64f,-.30f,-.008f,cz-17f,cz+19f);
        });
    }
}

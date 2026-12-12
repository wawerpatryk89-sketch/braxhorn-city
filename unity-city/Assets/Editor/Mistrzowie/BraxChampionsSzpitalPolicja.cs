using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Both sites are in plan units. The imported Estate is already in player metres.
// Leave 2 m down each side, 2 m behind and a 4 m entrance apron touching Z935.
public static class BraxChampionsSzpitalPolicja
{
    static float K => BraxClaudeOsiedle.K;
    public const string Nazwa = "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT";
    public const float FrontZ = 918f, SzpitalX0 = 850f, PolicjaX0 = 1010f;
    public const float SzpitalSzer = 44f, SzpitalGleb = 36f, PolicjaSzer = 44f, PolicjaGleb = 36f;
    public const float ChodnikMiasta = .16f;
    public static int Zbudowane;
    public static Rect Szpital => Rect.MinMaxRect(SzpitalX0 * K, FrontZ * K - SzpitalGleb, SzpitalX0 * K + SzpitalSzer, FrontZ * K);
    public static Rect Policja => Rect.MinMaxRect(PolicjaX0 * K, FrontZ * K - PolicjaGleb, PolicjaX0 * K + PolicjaSzer, FrontZ * K);

    public static Transform Zbuduj(Transform parent)
    {
        Zbudowane = 0;
        var g = new GameObject(Nazwa + " | Osiedle A, Z935").transform;
        g.SetParent(parent, false);
        try
        {
            void Ustaw(string id, Rect site, float cz)
            {
                var move = new Vector3(site.center.x + 86f, ChodnikMiasta*K, site.yMax - 19f - cz);
                var obiekt = BraxClaudeOsiedle.UslugaMistrzow(id, cz, move);
                obiekt.SetParent(g, true);
                Zbudowane++;
            }
            Ustaw("szpital", Szpital, 14f);
            Ustaw("komisariat", Policja, -42f);
            Debug.Log("MISTRZOWIE_USLUGI_OSIEDLE 2/2 oryginalna skala, wejścia od Z935");
            return g;
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(g.gameObject);
            throw;
        }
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
    public static Transform UslugaMistrzow(string id, float cz, Vector3 move)
    {
        string path = "Assets/Source/Claude/Osiedle/Uslugi/" + id;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path+".gltf");
        if (!model) throw new FileNotFoundException("Brak bryły Osiedla " + path);
        var dane = JsonUtility.FromJson<DaneUslugMM>(File.ReadAllText(path + ".json"));
        if (dane == null || dane.boxes == null || dane.boxes.Length == 0 || dane.doors == null || dane.doors.Length == 0)
            throw new InvalidDataException("Brak kolizji lub drzwi Osiedla " + id);
        return CzescDlaMiasta("Osiedle A | "+id, move, () =>
        {
            var estate = UnityEngine.Object.Instantiate(model, root, false).transform;
            var nodes = estate.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(x=>x.Key,x=>x.First());
            var physics = new GameObject("kolizje oryginału").transform;
            physics.SetParent(colliders,false);
            foreach (var key in dane.collisionMeshes)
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
            SzyldyBudynkowA(estate,physics,id);
            if (id=="komisariat")
            {
                offDesk=Model("metal_office_desk"); offChair=Model("dining_chair_02"); offArm=Model("modern_arm_chair_01");
                offSofa=Model("sofa_02"); offLamp=Model("modern_ceiling_lamp_01"); offShelf=Model("drawer_cabinet");
                offPads=Model("office_notepads"); offBoard=Model("standing_chalkboard_01");
                PoliceInterior(estate,physics);
            }
            if (!estate.GetComponentsInChildren<MeshRenderer>(true).Any(m=>m.bounds.size.y>2f))
                throw new InvalidDataException("Brak ścian z Osiedla "+id);
            foreach (var mr in estate.GetComponentsInChildren<MeshRenderer>(true))
                mr.sharedMaterials=mr.sharedMaterials.Select(m=>m ? BraxRegion.CityMaterial(m) : m).ToArray();
            // Original interior floors are above zero. Keep the underfloor solid at both exits.
            group = id+" / dojście od Z935";
            var stone=Pbr("wejście usługi Osiedle", "concrete_pavement_02",2.4f,new Color(.78f,.78f,.77f));
            BoxMinMax(stone,-108f,-64f,-.30f,-.008f,cz-17f,cz+19f);
        });
    }
}

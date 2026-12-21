// Editor-only bridge for the T11 foundation. Models are authored in nominal metres.
// Place the Editor, GLB and Montaz directories together in Assets/Mistrzowie/Promenada12.
using System;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class BraxPromenada12Montaz
{
    const string BasePath = "Assets/Mistrzowie/Promenada12/";
    const string Title = "MIASTO MISTRZÓW | PROMENADA 12 SHOPS K1..K12 | MM127";
#pragma warning disable 0649
    [Serializable] sealed class Box { public string name; public float[] center, size; public float yaw; }
    [Serializable] sealed class Rotor { public string node, axis; public float degrees; }
    [Serializable] sealed class Slots { public float[] KASA, DOSTAWA, PRACOWNIK, ODBIOR, KLIENT; }
    [Serializable] sealed class Data
    {
        public string id, sign;
        public float[] originPlan;
        public float K, w, d;
        public Slots slots;
        public Box[] boxes;
        public Rotor[] rotors;
    }
#pragma warning restore 0649
    static Vector3 XZY(float[] v) { return new Vector3(v[0],v[2],v[1]); }
    static Transform Child(string name, Transform parent)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }
    static Transform Required(Transform root, string name)
    {
        var all = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();
        if (all.Length != 1) throw new InvalidOperationException("Sprawdź nazwę węzła " + name);
        return all[0];
    }

    [MenuItem("BRAXHORN/Mistrzowie/Promenada 12 w zaznaczonej podstawie")]
    static void Add()
    {
        Transform foundation = Selection.activeTransform;
        if (!foundation || EditorUtility.IsPersistent(foundation) || !foundation.gameObject.scene.IsValid())
            throw new InvalidOperationException("Zaznacz podstawę mapy w otwartej scenie testowej.");
        var block = Build(foundation);
        Undo.RegisterCreatedObjectUndo(block.gameObject, "Promenada 12");
        Selection.activeTransform = block;
    }

    public static Transform Build(Transform foundation)
    {
        if (!foundation) throw new ArgumentNullException(nameof(foundation));
        for (int i=0; i<foundation.childCount; i++)
        {
            string n=foundation.GetChild(i).name;
            if(n==Title || n.Contains("PROMENADA 12 SHOPS"))
                throw new InvalidOperationException("Ta podstawa ma już zestaw kiosków. Przerwano przed wstawieniem.");
        }
        var parent=Child(Title,foundation);
        try
        {
            for(int index=1;index<=12;index++)
            {
                string k = "K" + index.ToString("00");
                var config=AssetDatabase.LoadAssetAtPath<TextAsset>(BasePath+"Montaz/"+k+".json");
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(BasePath+"GLB/BRAXHORN_"+k+".glb");
                if(!config || !asset) throw new InvalidOperationException("Sprawdź glTFast, GLB i JSON dla "+k);
                var d=JsonUtility.FromJson<Data>(config.text);
                if(d==null || d.id!="K"+index || d.K<=0f) throw new InvalidOperationException(k);
                var site=Child(d.id+" | "+d.sign,parent);
                site.localPosition=XZY(d.originPlan)*d.K;
                site.localScale=Vector3.one*d.K;
                var holder=Child("Model",site);
                var model=(GameObject)PrefabUtility.InstantiatePrefab(asset,holder);
                // Detect the axis conversion made by the active glTF importer.
                Transform till=Required(model.transform,k+"_SLOT_KASA");
                if(Vector3.Distance(site.InverseTransformPoint(till.position),XZY(d.slots.KASA))>.01f)
                    holder.localRotation=Quaternion.Euler(0,180,0);
                Check(site, model.transform, k+"_SLOT_KASA", d.slots.KASA);
                Check(site, model.transform, k+"_SLOT_DOSTAWA", d.slots.DOSTAWA);
                Check(site, model.transform, k+"_SLOT_PRACOWNIK", d.slots.PRACOWNIK);
                Check(site, model.transform, k+"_SLOT_ODBIOR", d.slots.ODBIOR);
                Check(site, model.transform, k+"_SLOT_KLIENT", d.slots.KLIENT);
                var boxes=Child("kolizje",site);
                foreach(Box b in d.boxes)
                {
                    Transform t=Child(b.name,boxes);
                    t.localPosition=XZY(b.center);
                    t.localRotation=Quaternion.Euler(0,-Mathf.Rad2Deg*b.yaw,0);
                    Vector3 size=XZY(b.size);
                    if(b.name=="podloga")
                    {
                        float top=t.localPosition.y+size.y*.5f;
                        if(Mathf.Abs(top-.16f)>.001f) throw new InvalidOperationException("Poziom podłogi "+k);
                        // K02/K06/K09/K12 mają węższy korpus. Domknij cały otwór w gruncie.
                        size.x=Mathf.Max(size.x,d.w);
                        size.z=Mathf.Max(size.z,d.d);
                        size.y=top+.25f;
                        var pos=t.localPosition;
                        pos.y=top-size.y*.5f;
                        t.localPosition=pos;
                    }
                    t.gameObject.AddComponent<BoxCollider>().size=size;
                }
                BraxPawilonyObsluga.Podlacz(site,k);
                if (index!=10) continue;
                if(d.rotors==null||d.rotors.Length!=3) throw new InvalidOperationException("Brakuje osi rożna.");
                foreach(var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
                foreach(var animation in model.GetComponentsInChildren<Animation>(true))
                { animation.playAutomatically=false; animation.enabled=false; }
                foreach(Rotor r in d.rotors)
                {
                    var t=Required(model.transform,r.node);
                    foreach(Transform child in t.GetComponentsInChildren<Transform>(true)) child.gameObject.isStatic=false;
                    var spin=t.GetComponent<BraxChampionsObrot>();
                    if (!spin) spin=t.gameObject.AddComponent<BraxChampionsObrot>();
                    var worldAxis = site.TransformDirection(r.axis=="Z" ? Vector3.up : Vector3.right);
                    spin.os=t.InverseTransformDirection(worldAxis).normalized;
                    spin.stopniNaSekunde=r.degrees;
                }
            }
            return parent;
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate(parent.gameObject);
            throw;
        }
    }

    public static void Sprawdz(UnityEngine.SceneManagement.Scene scene)
    {
        var groups=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true))
            .Where(t=>t.name.Contains("PROMENADA 12 SHOPS")).ToArray();
        if(groups.Length!=1 || groups[0].name!=Title || groups[0].childCount!=12)
            throw new InvalidOperationException("MM127: brak pełnego zestawu K01–K12 albo duplikat.");
        BraxPawilonyObsluga.Sprawdz(groups[0]);
        for(int n=1;n<=12;n++)
        {
            string k="K"+n.ToString("00");
            var site=groups[0].GetChild(n-1);
            var model=site.Find("Model");
            var floor=site.Find("kolizje/podloga");
            var box=floor ? floor.GetComponent<BoxCollider>() : null;
            if(!site.name.StartsWith("K"+n+" | ",StringComparison.Ordinal) || !model ||
               !model.GetComponentsInChildren<Renderer>().Any(r=>r.enabled) ||
               !box || !box.enabled || box.isTrigger || !box.gameObject.activeInHierarchy ||
               Mathf.Abs(floor.localPosition.y+box.size.y*.5f-.16f)>.001f ||
               floor.localPosition.y-box.size.y*.5f>-.2f ||
               model.GetComponentsInChildren<BraxChampionsObrot>().Length!=(n==10 ? 3 : 0))
                throw new InvalidOperationException("MM127: niepełny pawilon "+k);
            var d=JsonUtility.FromJson<Data>(AssetDatabase.LoadAssetAtPath<TextAsset>(BasePath+"Montaz/"+k+".json").text);
            Check(site,model,k+"_SLOT_KASA",d.slots.KASA);
            Check(site,model,k+"_SLOT_DOSTAWA",d.slots.DOSTAWA);
            Check(site,model,k+"_SLOT_PRACOWNIK",d.slots.PRACOWNIK);
            Check(site,model,k+"_SLOT_ODBIOR",d.slots.ODBIOR);
            Check(site,model,k+"_SLOT_KLIENT",d.slots.KLIENT);
        }
    }

    static void Check(Transform site, Transform model, string name, float[] location)
    {
        Vector3 p=site.InverseTransformPoint(Required(model,name).position);
        if(Vector3.Distance(p,XZY(location))>.01f) throw new InvalidOperationException("Skala lub osie GLB dla "+name);
    }
}

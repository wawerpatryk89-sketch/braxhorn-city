using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using W = BraxWnetrzaKit;
using Obj = UnityEngine.Object;

public static partial class BraxChampionsKasynoSprzet
{
    // glTFast may reflect X or Z. Recover the authored hinge from the handle marker.
    public static Transform SalonPart(string file, string node, Transform parent, bool movable)
    {
        string path = SalonSource + file + ".glb";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>().FirstOrDefault();
        if (!asset) throw new FileNotFoundException(path);
        var source = PrivateShowNamed(asset.transform, node);
        if (!source) throw new InvalidDataException(path + " | " + node);
        Transform part = Obj.Instantiate(source, parent, false); part.name = node;
        foreach (var t in part.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, movable ? (StaticEditorFlags)0 : StaticEditorFlags.OccludeeStatic);
        foreach (var col in part.GetComponentsInChildren<Collider>(true)) Obj.DestroyImmediate(col);
        var rs = part.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0 || rs.Any(r => r.sharedMaterials.Any(m => !m)))
            throw new InvalidDataException("T11 | niekompletny model " + node);
        return part;
    }

    public static void SkrzydloWawer(Transform hinge, float side, float scale)
    {
        var part = SalonPart("Wawer_Wejscie", "Wawer_ArtDeco_Leaf", hinge, true);
        var handle = PrivateShowNamed(part,"Wawer_Latch");
        if (!handle) throw new InvalidDataException("T11 | brak osi klamki");
        float sign = Mathf.Sign(hinge.InverseTransformPoint(handle.position).x);
        if (side * sign > 0) part.localRotation = Quaternion.Euler(0,180,0) * part.localRotation;
        part.localScale *= scale;
        var col = hinge.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(-side * 1.3985f,1.795f,0) * scale;
        col.size = new Vector3(2.797f,3.59f,.135f) * scale;
    }

    static void WawerGate(Kasyno k, Vector3 c, Quaternion q)
    {
        foreach (float x in new[] {-1.1f,1.1f})
        {
            Vector3 at = c + q * new Vector3(x,0f,0f);
            var gate = SalonPart("Wawer_Wejscie","Wawer_Twin_Gate",k.root,false);
            gate.localPosition = at; gate.localRotation = q;
            foreach (float s in new[] {-1f,1f})
                W.Kolizja(at + q * new Vector3(.70f*s,1.16f,0),new Vector3(.208f,2.32f,.614f),q);
            W.Kolizja(at + Vector3.up * 2.365f,new Vector3(1.605f,.229f,.638f),q);
        }
    }
    static void KasaDrzwi(Kasyno k, Vector3 c, Quaternion rot)
    {
        var pivot = new GameObject("T11 | zaplecze kasy").transform;
        pivot.SetParent(k.root,false); pivot.localPosition=c; pivot.localRotation=rot;
        SalonPart("Wawer_Zaplecze","StaffFrame",pivot,false);
        var h = new GameObject("T11 | zawias zaplecza").transform;
        h.SetParent(pivot,false); h.localPosition=Vector3.left*.514f;
        var leaf = SalonPart("Wawer_Zaplecze","StaffDoor",h,true);
        leaf.localPosition = Vector3.right*.514f;
        var col=h.gameObject.AddComponent<BoxCollider>(); col.center=new Vector3(.514f,1.215f,0);
        col.size=new Vector3(1.018f,2.43f,.083f);
        foreach (float s in new[] {-1f,1f})
            W.Kolizja(c+rot*new Vector3(s*.576f,1.29f,0f),new Vector3(.119f,2.58f,.176f),rot);
        var door = pivot.gameObject.AddComponent<BraxCityDoor>();
        door.leaves=new[]{h}; door.sides=new[]{1f}; door.id="T11_KASA_PERSONEL";door.label="Zaplecze kasy";
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// BRAXHORN | Arena 2. Jedna lokalna lista współrzędnych dla widowni i rezerwacji.
// Sześć krzeseł przy stołach obsługi stanowi część mebli, nie biletów.
public sealed class BraxArena2Miejsca : MonoBehaviour
{
    [Serializable] public struct Fotel
    {
        public int sektor, rzad, numer, typ;
        public Vector3 stopa;
        public float kat;
        public bool VIP => typ == 2;
        public int Id => sektor * 10000 + rzad * 100 + numer;
    }
    [Serializable] public struct Wzor
    {
        public Mesh siatka;
        public Material[] materialy;
    }
    public Fotel[] miejsca;
    public Wzor[] wzory;
    readonly Dictionary<int,int> rezerwacje = new Dictionary<int,int>();
    readonly Dictionary<int,int> osoby = new Dictionary<int,int>();
    readonly Dictionary<int,int> indeksy = new Dictionary<int,int>();
    readonly Dictionary<int,Matrix4x4[]> grupy = new Dictionary<int,Matrix4x4[]>();
    Matrix4x4 ostatnia;
    bool zamienniki;

    public bool Zajmij(int id, int widz)
    {
        if (!indeksy.ContainsKey(id) || rezerwacje.ContainsKey(id) || osoby.ContainsKey(widz)) return false;
        rezerwacje.Add(id,widz);
        osoby.Add(widz,id);
        return true;
    }
    public bool Zwolnij(int id, int widz)
    {
        if (!rezerwacje.TryGetValue(id,out var kto) || kto != widz) return false;
        osoby.Remove(widz);
        return rezerwacje.Remove(id);
    }
    public bool Pozycja(int id, out Vector3 siedzisko, out Quaternion przod)
    {
        siedzisko = Vector3.zero;
        przod = Quaternion.identity;
        if (!indeksy.TryGetValue(id,out int i)) return false;
        var f = miejsca[i];
        przod = transform.rotation * Quaternion.Euler(0,f.kat,0);
        siedzisko = transform.TransformPoint(f.stopa + Vector3.up * (f.VIP ? .505f : .477f)) + przod * Vector3.forward * .043f;
        return true;
    }
    void Awake()
    {
        if (miejsca == null || wzory == null) return;
        for (int i=0;i<miejsca.Length;i++) indeksy.Add(miejsca[i].Id,i);
        Przelicz();
    }
    void Przelicz()
    {
        ostatnia=transform.localToWorldMatrix;
        var bloki = new Dictionary<int,List<Matrix4x4>>();
        foreach (var f in miejsca)
        {
            var rot=Quaternion.Euler(0,f.kat,0);
            if (!SystemInfo.supportsInstancing)
            {
                if (!zamienniki)
                {
                    var o=new GameObject("Fotel "+f.Id);
                    o.transform.SetParent(transform,false);
                    o.transform.localPosition=f.stopa;
                    o.transform.localRotation=rot;
                    o.layer=gameObject.layer;
                    o.AddComponent<MeshFilter>().sharedMesh=wzory[f.typ].siatka;
                    o.AddComponent<MeshRenderer>().sharedMaterials=wzory[f.typ].materialy;
                }
                continue;
            }
            int key=f.sektor*3+f.typ;
            if (!bloki.TryGetValue(key,out var lista)) bloki[key]=lista=new List<Matrix4x4>();
            lista.Add(ostatnia * Matrix4x4.TRS(f.stopa,rot,Vector3.one));
        }
        zamienniki=!SystemInfo.supportsInstancing;
        grupy.Clear();
        foreach (var para in bloki) grupy[para.Key]=para.Value.ToArray();
    }
    void LateUpdate()
    {
        if (miejsca==null || wzory==null || zamienniki) return;
        if (ostatnia!=transform.localToWorldMatrix) Przelicz();
        foreach (var para in grupy)
        {
            var w=wzory[para.Key%3];
            for (int i=0;i<w.materialy.Length;i++)
                Graphics.DrawMeshInstanced(w.siatka,i,w.materialy[i],para.Value,para.Value.Length,null,
                    ShadowCastingMode.On,true,gameObject.layer,null,LightProbeUsage.Off);
        }
    }
}

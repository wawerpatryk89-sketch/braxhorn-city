using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

// Metry modelu Blender są przeliczane na jednostki gry przez jeden obiekt nadrzędny.
// Fasady z BYD2 są stałe. Lokale i schody są współdzielone w obrębie zestawu.
[DisallowMultipleComponent]
public sealed class BraxDomyR1 : MonoBehaviour
{
    public Shader shaderLokali;
    sealed class Model
    {
        public string id;
        public byte[] packed;
        public Mesh mesh, collider;
        public Material[] faces;
    }
    struct Part
    {
        public int index;
        public Vector3 pos;
        public float yaw, slide;
        public string address;
    }
    sealed class Block
    {
        public Transform tr;
        public float w,d,front,baseY,step;
        public Part[][] levels;
        public GameObject[] loaded;
        public bool roof;
        public Transform exit, objective;
    }
    readonly List<Block> blocks = new List<Block>();
    Material[] materials;
    Model[] data;
    Transform player;
    float next;
    static string Text(BinaryReader r)
    {
        int n=r.ReadInt32();
        if (n<0 || n>4096) throw new InvalidDataException("R1 nazwa");
        return Encoding.UTF8.GetString(r.ReadBytes(n));
    }
    static Vector3 XYZ(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Transform Child(Transform parent,string label,Vector3 p,float yaw=0)
    {
        var t=new GameObject(label).transform;
        t.SetParent(parent,false);
        t.localPosition=p;
        t.localRotation=Quaternion.Euler(0,yaw,0);
        return t;
    }
    static Transform Mission(Transform root,string label,BinaryReader r)
    {
        var a=XYZ(r);
        return Child(root,label,new Vector3(a.x,a.z+.08f,a.y));
    }
    public bool Dach(string id,out Vector3 wyjscie,out Vector3 punkt)
    {
        wyjscie=punkt=Vector3.zero;
        foreach(var b in blocks) if(b.roof && b.tr.name==id)
        {
            wyjscie=b.exit.position;
            punkt=b.objective.position;
            return true;
        }
        return false;
    }
    void Start()
    {
        var catalog=Resources.Load<TextAsset>("R1Domy/moduly");
        if(!catalog || !shaderLokali) { enabled=false; Debug.LogError("R1 brak katalogu lub shadera mieszkań"); return; }
        using var r=new BinaryReader(new MemoryStream(catalog.bytes,false));
        if(Text(r)!="R1BD3") throw new InvalidDataException("Wersja mieszkań R1");
        materials=new Material[r.ReadInt32()];
        for(int i=0;i<materials.Length;i++)
        {
            string key=Text(r),map=Text(r);
            float scale=r.ReadSingle();
            var color=XYZ(r);
            var m=new Material(shaderLokali){name="Lokale R1 "+key};
            m.color=new Color(color.x,color.y,color.z,1);
            if(map.Length>0)
            {
                m.mainTexture=Resources.Load<Texture2D>("R1Domy/"+map);
                m.mainTextureScale=Vector2.one/scale;
            }
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.17f);
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.17f);
            if(m.HasProperty("_EmissionColor") && key=="lampa biała")
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",new Color(1f,.88f,.67f));
            }
            materials[i]=m;
        }
        data=new Model[r.ReadInt32()];
        for(int i=0;i<data.Length;i++)data[i]=new Model{id=Text(r),packed=r.ReadBytes(r.ReadInt32())};
        int count=r.ReadInt32();
        for(int i=0;i<count;i++)
        {
            string key=Text(r);
            float x=r.ReadSingle(),z=r.ReadSingle(),yaw=r.ReadSingle();
            var b=new Block{tr=Child(transform,key,new Vector3(x,0,z),yaw),w=r.ReadSingle(),d=r.ReadSingle(),
                front=r.ReadSingle(),baseY=r.ReadSingle(),step=r.ReadSingle()};
            int floors=r.ReadInt32(); b.roof=r.ReadInt32()==1;
            if(b.roof)
            {
                b.exit=Mission(b.tr,"DACH_wyjscie",r);
                b.objective=Mission(b.tr,"DACH_punkt",r);
                floors++;
            }
            b.loaded=new GameObject[floors]; b.levels=new Part[floors][];
            for(int j=0;j<floors;j++)
            {
                var parts=b.levels[j]=new Part[r.ReadInt32()];
                for(int k=0;k<parts.Length;k++)
                    parts[k]=new Part{index=r.ReadInt32(),pos=XYZ(r),yaw=r.ReadSingle(),slide=r.ReadSingle(),address=Text(r)};
            }
            blocks.Add(b);
        }
        if(r.BaseStream.Position!=r.BaseStream.Length || blocks.Count!=22) throw new InvalidDataException("Niepełne dane R1");
        Resources.UnloadAsset(catalog);
        Refresh();
    }
    static int[] Indices(BinaryReader r)
    {
        var data=new int[r.ReadInt32()];
        Buffer.BlockCopy(r.ReadBytes(data.Length*4),0,data,0,data.Length*4);
        return data;
    }
    static Mesh Create(string label,Vector3[] v)
    {
        var m=new Mesh{name=label,indexFormat=v.Length>65534 ? IndexFormat.UInt32:IndexFormat.UInt16};
        m.vertices=v;
        return m;
    }
    void Decode(Model m)
    {
        using var r=new BinaryReader(new GZipStream(new MemoryStream(m.packed,false),CompressionMode.Decompress));
        var v=new Vector3[r.ReadInt32()];var uv=new Vector2[v.Length];
        for(int i=0;i<v.Length;i++){v[i]=XYZ(r);uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}
        var mesh=Create(m.id,v);mesh.uv=uv;
        int n=r.ReadInt32(); mesh.subMeshCount=n;m.faces=new Material[n];
        for(int i=0;i<n;i++){m.faces[i]=materials[r.ReadInt32()];mesh.SetTriangles(Indices(r),i,false);}
        mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
        var cv=new Vector3[r.ReadInt32()];
        for(int i=0;i<cv.Length;i++)cv[i]=XYZ(r);
        var ci=Indices(r);
        if(ci.Length>0)
        {
            m.collider=Create("Kolizja "+m.id,cv);
            m.collider.triangles=ci; m.collider.RecalculateBounds();
        }
        m.mesh=mesh;m.packed=null;
    }
    void Load(Block b,int level)
    {
        var root=Child(b.tr,b.roof && level==b.loaded.Length-1 ? "Dach" : "Poziom "+level,Vector3.zero).gameObject;
        root.SetActive(false);
        foreach(var p in b.levels[level])
        {
            var m=data[p.index]; if(!m.mesh) Decode(m);
            Transform item=Child(root.transform,p.address.Length>0?p.address:m.id,p.pos,p.yaw);
            if(p.slide>0)
            {
                var motor=item.gameObject.AddComponent<BraxDrzwiAutomatyczne>();
                motor.przesuw=p.slide;motor.nazwa=p.address;motor.zasieg=2.35f;
                item=motor.skrzydloP=Child(item,"Panel",Vector3.zero);
                var box=item.gameObject.AddComponent<BoxCollider>();
                box.center=m.collider.bounds.center;box.size=m.collider.bounds.size;
            }
            else if(m.collider)item.gameObject.AddComponent<MeshCollider>().sharedMesh=m.collider;
            item.gameObject.AddComponent<MeshFilter>().sharedMesh=m.mesh;
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterials=m.faces;
        }
        b.loaded[level]=root;root.SetActive(true);
    }
    void Update(){if(Time.time>=next)Refresh();}
    void Refresh()
    {
        next=Time.time+.17f;
        if(!player)
        {
            var actor=FindAnyObjectByType<BraxGymPlayer>();
            if(!actor){next=Time.time+.5f;return;}
            player=actor.transform;
        }
        foreach(var b in blocks)
        {
            Vector3 p=b.tr.InverseTransformPoint(player.position);
            float dx=p.x-Mathf.Clamp(p.x,0f,b.w), dz=p.z-Mathf.Clamp(p.z,b.front,b.d);
            float distance2=dx*dx+dz*dz;
            int current=Mathf.Clamp(Mathf.FloorToInt((p.y+.15f-b.baseY)/b.step),0,b.loaded.Length-1);
            for(int i=0;i<b.loaded.Length;i++)
            {
                bool on=b.loaded[i]!=null;
                bool roof=b.roof && i==b.loaded.Length-1;
                float limit=(roof?98f:13f)+(on?4f:0f);
                bool want=distance2<limit*limit && (roof || Mathf.Abs(current-i)<=1 || (i==0 && p.y<4));
                if(want && !on)Load(b,i);
                else if(on && !want){b.loaded[i].SetActive(false);Destroy(b.loaded[i]);b.loaded[i]=null;}
            }
        }
    }
    void OnDestroy()
    {
        if(data!=null)foreach(var m in data)if(m!=null){if(m.mesh)Destroy(m.mesh);if(m.collider)Destroy(m.collider);}
        if(materials!=null)foreach(var m in materials)if(m)Destroy(m);
    }
}

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

// MM127_Wieze_V10.blend • structures above the original lobby only.
// Source positions are relative to the lot centre, in Unity world metres.
internal static class BraxWiezeV10
{
    const string Assets = "Assets/Braxhorn/WiezeV10/";
    const string Interior = "MM127 V10 | piętra";
    const string Exterior = "MM127 V10 | fasada";

    static Transform Group(Transform parent,string label,float yaw,float k)
    {
        var t=new GameObject(label).transform;
        t.SetParent(parent,false);
        // The podium's parent applies yaw and K at the end of Generate.
        t.localRotation=Quaternion.Euler(0f,-yaw,0f);
        t.localScale=Vector3.one/k;
        return t;
    }

    static int Count(BinaryReader f,int max)
    {
        int n=f.ReadInt32();
        if(n<1 || n>max)throw new InvalidDataException("Wieże V10 | wymiar "+n);
        return n;
    }
    static Vector3 V(BinaryReader f) => new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
    static Color RGB(BinaryReader f) => new Color(f.ReadSingle(),f.ReadSingle(),f.ReadSingle(),1f).gamma;

    static Material ReadMaterial(BinaryReader f,string path)
    {
        string label=f.ReadString();
        Color color=RGB(f);
        float metal=f.ReadSingle(),rough=f.ReadSingle();
        Color emission=RGB(f);
        int texture=f.ReadByte();
        var shader=Shader.Find(BraxCityMaterials.ShaderName);
        if(!shader)throw new InvalidDataException("Wieże V10 | brak CityStaticPBR");
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        bool create=!mat;
        if(create)mat=new Material(shader);
        mat.name=label;
        mat.shader=shader;
        mat.enableInstancing=true;
        mat.SetColor("_Color",color);
        mat.SetFloat("_Roughness",rough);
        mat.SetFloat("_Metallic",metal);
        mat.SetColor("_EmissionColor",emission);
        mat.SetFloat("_VertexTint",0);
        mat.SetVector("_SunDirection",BraxCityMaterials.SunDirection);
        if(texture!=0)
        {
            var tiling=texture==15?new Vector2(1f/4.64f,1f/3):new Vector2(1f/2.192f,1f/1.312f);
            foreach(string slot in new[]{"_MainTex","_BumpMap"})
            {
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Assets+"T"+texture+
                    (slot=="_MainTex"?"_DIFFUSE.png":"_NORMAL.png"));
                if(!tex)throw new InvalidDataException("Wieże V10 | "+label+" "+slot);
                mat.SetTexture(slot,tex);
                mat.SetTextureScale(slot,tiling);
            }
            mat.SetFloat("_NormalEncoding",1f);
        }
        if(create)AssetDatabase.CreateAsset(mat,path);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    static int[] Indices(BinaryReader f,int size,int nv)
    {
        if(size%3!=0)throw new InvalidDataException("Wieże V10 | liczba indeksów");
        var tri=new int[size];
        for(int i=0;i<size;i++)
        {
            int j=f.ReadInt32();
            if(j<0 || j>=nv)throw new InvalidDataException("Wieże V10 | indeks "+j);
            tri[i]=j;
        }
        return tri;
    }

    static Mesh ReadMesh(BinaryReader f,string path,Material[] palette,out Material[] slots)
    {
        bool solid=f.ReadByte()==1;
        int nv=Count(f,500000),count=Count(f,solid?1500000:palette.Length);
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool create=!mesh;
        if(create)mesh=new Mesh();
        else mesh.Clear();
        mesh.name=Path.GetFileNameWithoutExtension(path);
        mesh.indexFormat=nv>65534?IndexFormat.UInt32:IndexFormat.UInt16;
        var vertices=new Vector3[nv];
        if(solid)
        {
            slots=null;
            for(int i=0;i<nv;i++)vertices[i]=V(f);
            mesh.vertices=vertices;
            mesh.triangles=Indices(f,count,nv);
        }
        else
        {
            var normals=new Vector3[nv];
            var uv=new Vector2[nv];
            for(int i=0;i<nv;i++)
            {
                vertices[i]=V(f);
                normals[i]=V(f);
                uv[i]=new Vector2(f.ReadSingle(),f.ReadSingle());
            }
            mesh.vertices=vertices;
            mesh.normals=normals;
            mesh.uv=uv;
            slots=new Material[count];
            mesh.subMeshCount=count;
            for(int i=0;i<count;i++)
            {
                slots[i]=palette[f.ReadInt32()];
                mesh.SetTriangles(Indices(f,Count(f,1500000),nv),i,false);
            }
            if(slots.Any(m=>m.GetTexture("_BumpMap")))mesh.RecalculateTangents();
        }
        mesh.RecalculateBounds();
        if(create)AssetDatabase.CreateAsset(mesh,path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    internal static void Montuj(string id,float yaw,float k,Transform outside,Transform inside,string folder)
    {
        var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(Assets+id+".bytes");
        if(!asset)throw new InvalidDataException("Brak nadbudowy V10 "+id);
        string dir=folder+"/Meshes/WiezeV10/"+id;
        BraxChampionsMeshBatch.Folder(dir);
        using(var stream=new DeflateStream(new MemoryStream(asset.bytes,false),CompressionMode.Decompress))
        using(var f=new BinaryReader(stream))
        {
            if(f.ReadUInt32()!=0x31545842u || f.ReadString()!=id || Mathf.Abs(f.ReadSingle()-k)>.00001f)
                throw new InvalidDataException("Wieże V10 | format, działka lub skala "+id);
            int nm=Count(f,64),ng=Count(f,500),no=Count(f,600);
            var palette=new Material[nm];
            var meshes=new Mesh[ng];
            var slots=new Material[ng][];
            for(int i=0;i<nm;i++)palette[i]=ReadMaterial(f,dir+"/M"+i+".mat");
            for(int i=0;i<ng;i++)meshes[i]=ReadMesh(f,dir+"/G"+i+".asset",palette,out slots[i]);
            Transform shell=Group(outside,Exterior,yaw,k), floors=Group(inside,Interior,yaw,k);
            for(int i=0;i<no;i++)
            {
                string name=f.ReadString();
                int role=f.ReadByte();
                Vector3 pos=V(f);
                int visible=f.ReadInt32(),solid=f.ReadInt32();
                if(role<1 || role>4 || slots[visible]==null || (solid>=0 && slots[solid]!=null))
                    throw new InvalidDataException("Wieże V10 | typ siatki "+name);
                var go=new GameObject(name);
                go.transform.SetParent(role==1?shell:floors,false);
                go.transform.localPosition=pos;
                go.AddComponent<MeshFilter>().sharedMesh=meshes[visible];
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials=slots[visible];
                if(solid>=0)go.AddComponent<MeshCollider>().sharedMesh=meshes[solid];
                if(role==4)
                {
                    // Small details (furniture, numbers and stair rails) are local.
                    // Floors and all collision meshes stay active across the entire area.
                    var lod=go.AddComponent<LODGroup>();
                    lod.SetLODs(new[]{new LOD(.035f,new Renderer[]{renderer})});
                    lod.RecalculateBounds();
                }
            }
            if(stream.ReadByte()!=-1)throw new InvalidDataException("Wieże V10 | nadmiarowe dane "+id);
        }
    }

    internal static void Sprawdz(string id,GameObject root)
    {
        if(!root)throw new InvalidDataException("Brak wieży "+id);
        var shell=root.transform.Find("exterior/"+Exterior);
        var floors=root.transform.Find("lobby (finished)/"+Interior);
        if(!shell || shell.childCount!=1 || !floors || floors.childCount!=(id=="T15"?199:id=="T16"?227:324))
            throw new InvalidDataException("Wieże V10 | niepełny montaż "+id);
        var nodes=floors.GetComponentsInChildren<MeshFilter>(true);
        var colliders=floors.GetComponentsInChildren<MeshCollider>(true);
        if(nodes.Length!=floors.childCount || nodes.Any(m=>!m.sharedMesh) ||
           !shell.GetComponentInChildren<MeshFilter>(true)?.sharedMesh ||
           colliders.Length!=(id=="T15"?150:id=="T16"?171:245) ||
           colliders.Any(c=>!c.enabled || !c.sharedMesh || c.isTrigger))
            throw new InvalidDataException("Wieże V10 | siatki i kolizje "+id);
        foreach(string wing in id=="T19"?new[]{"T19W","T19E"}:new[]{id})
        {
            int count=wing=="T15"?49:wing=="T16"?56:wing=="T19W"?44:35;
            for(int i=1;i<=count;i++)
            {
                string label=wing+" • "+i.ToString("D2")+" / ";
                foreach(string part in new[]{"Strop","Schody 1","Wyposażenie"})
                    if(!colliders.Any(c=>c.name==label+part))throw new InvalidDataException(label+part);
            }
        }
        if(id=="T19" && colliders.Count(c=>c.name.StartsWith("T19 • łącznik /",StringComparison.Ordinal))!=2)
            throw new InvalidDataException("T19 | łączniki");
    }
}

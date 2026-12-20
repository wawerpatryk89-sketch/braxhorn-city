using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// MM127. Dwa oryginalne modele autora. Osie w eksporcie to (-y,z,x) i (-x,z,-y).
// Jedyna zmiana skali odbywa się na poziomie korzenia danej posesji.
public static class BraxSluzbyMM
{
    public const string Policja = "MIASTO MISTRZÓW | KOMISARIAT X400";
    public const string Szpital = "MIASTO MISTRZÓW | SZPITAL Z650";
    const string In = "Assets/Braxhorn/", Out = "Assets/PlayableGenerated/Mistrzowie/";
    static float K => BraxClaudeOsiedle.K;
    [Serializable] sealed class Surface
    {
        public string name="", tex="", normal="";
        public float[] color=Array.Empty<float>();
        public float rough=0f, metal=0f, glow=0f;
    }
    [Serializable] sealed class Palette { public Surface[] items=Array.Empty<Surface>(); }

    static T Get<T>(string path) where T : UnityEngine.Object
    {
        var obj = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!obj) throw new InvalidDataException("Służby MM127 | " + path);
        return obj;
    }

    static Material[] Surfaces(string dir, string dst)
    {
        var shader = Shader.Find("Standard");
        if (!shader) throw new InvalidDataException("Brak Standard dla X400/Z650");
        Texture2D Map(string file, bool normal)
        {
            var path = file.StartsWith("@",StringComparison.Ordinal) ? In+"Komisariat/"+file.Substring(1) : dir+file;
            if (normal && AssetImporter.GetAtPath(path) is TextureImporter imp && imp.textureType != TextureImporterType.NormalMap)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.sRGBTexture = false;
                imp.SaveAndReimport();
            }
            return Get<Texture2D>(path);
        }
        var surfaces = JsonUtility.FromJson<Palette>(Get<TextAsset>(dir+"Surfaces.json").text).items;
        return surfaces.Select((s,i) =>
        {
            var c = new Color(s.color[0],s.color[1],s.color[2],s.color[3]);
            var m = new Material(shader) { name=s.name, color=c, enableInstancing=true };
            m.SetFloat("_Metallic",s.metal);
            m.SetFloat("_Glossiness",1f-s.rough);
            if (!string.IsNullOrEmpty(s.tex)) m.mainTexture = Map(s.tex,false);
            if (!string.IsNullOrEmpty(s.normal))
            {
                m.SetTexture("_BumpMap",Map(s.normal,true));
                m.EnableKeyword("_NORMALMAP");
            }
            if (s.glow>0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*s.glow); }
            if (c.a<.999f)
            {
                m.SetFloat("_Mode",3f);
                m.SetOverrideTag("RenderType","Transparent");
                m.SetInt("_SrcBlend",(int)BlendMode.One);
                m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite",0);
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue=(int)RenderQueue.Transparent;
            }
            BraxZapisAssetu.Utworz(m,dst+"M"+i+".mat");
            return m;
        }).ToArray();
    }

    static int Count(BinaryReader b,int max)
    {
        int n=b.ReadInt32();
        if (n<0 || n>max) throw new InvalidDataException("X4M2 | rozmiar " + n);
        return n;
    }
    static Vector3 Point(BinaryReader b) => new Vector3(b.ReadInt32(),b.ReadInt32(),b.ReadInt32())*.0001f;
    static int[] Triangles(BinaryReader b,Vector3[] vertices)
    {
        int n=Count(b,6000000);
        if (n==0 || n%3!=0) throw new InvalidDataException("X4M2 | indeksy trójkątów");
        int[] t=new int[n];
        // Oba przeliczenia osi zmieniają orientację układu (wyznacznik -1).
        // Kolejność z Blendera trzeba odwrócić raz, również dla ścian i nawierzchni fizycznych.
        for (int j=0;j<n;j+=3)
        {
            t[j]=b.ReadInt32();
            t[j+2]=b.ReadInt32();
            t[j+1]=b.ReadInt32();
        }
        // Drobne fazy i litery po kwantyzacji mogą złożyć się w odcinek.
        int kept=0;
        for (int i=0;i<t.Length;i+=3)
        {
            Vector3 a=vertices[t[i]], ab=vertices[t[i+1]]-a, ac=vertices[t[i+2]]-a;
            if (Vector3.Cross(ab,ac).sqrMagnitude<=1e-20f) continue;
            t[kept++]=t[i];
            t[kept++]=t[i+1];
            t[kept++]=t[i+2];
        }
        if (kept!=n) Array.Resize(ref t,kept);
        return t;
    }
    static Mesh NewMesh(string name,Vector3[] v) => new Mesh
    {
        name=name, indexFormat=v.Length>65534 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices=v
    };
    static void Part(BinaryReader b, Transform root, Material[] palette, string dst)
    {
        string name=Encoding.UTF8.GetString(b.ReadBytes(Count(b,512)));
        bool movable=Count(b,1)!=0;
        var g=new GameObject(name);
        g.transform.SetParent(root,false);
        g.transform.localPosition=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
        int count=Count(b,2000000);
        var pos=new Vector3[count];
        var normals=new Vector3[count];
        var uv=new Vector2[count];
        for (int j=0;j<count;j++)
        {
            pos[j]=Point(b);
            normals[j]=new Vector3(b.ReadSByte(),b.ReadSByte(),b.ReadSByte()).normalized;
            uv[j]=new Vector2(b.ReadInt32(),b.ReadInt32())/65536f;
        }
        var mesh=NewMesh(name,pos);
        mesh.normals=normals;
        mesh.uv=uv;
        var mats=new Material[Count(b,palette.Length)];
        mesh.subMeshCount=mats.Length;
        for (int j=0;j<mats.Length;j++)
        {
            mats[j]=palette[Count(b,palette.Length-1)];
            mesh.SetTriangles(Triangles(b,pos),j,false);
        }
        mesh.RecalculateBounds();
        if (mats.Any(m=>m.IsKeywordEnabled("_NORMALMAP"))) mesh.RecalculateTangents();
        BraxZapisAssetu.Utworz(mesh,dst+".asset");
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        g.AddComponent<MeshRenderer>().sharedMaterials=mats;

        // Podłoża i ściany pochodzą z geometrii źródłowej bez faz i napisów.
        int n=Count(b,2000000);
        if (n>0)
        {
            var p=new Vector3[n];
            for (int j=0;j<n;j++) p[j]=Point(b);
            var col=NewMesh(name+" COL",p);
            col.triangles=Triangles(b,p);
            col.RecalculateBounds();
            BraxZapisAssetu.Utworz(col,dst+"_C.asset");
            g.AddComponent<MeshCollider>().sharedMesh=col;
        }
        if (!movable) return;
        var box=g.AddComponent<BoxCollider>();
        box.center=mesh.bounds.center;
        box.size=mesh.bounds.size;
        // W oryginale obie bramy H4 są rozsunięte, oba szlabany stoją pionowo.
        if (!name.StartsWith("Brama • H4",StringComparison.Ordinal) && !name.StartsWith("Ramię •",StringComparison.Ordinal))
            g.AddComponent<BraxDrzwiSluzb>();
    }

    public static void Montuj(bool szpital)
    {
        string folder=szpital ? "Szpital" : "Komisariat";
        string dir=In+folder+"/", dst=Out+"Meshes/"+folder+"MM127/";
        Directory.CreateDirectory(dst);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var palette=Surfaces(dir,dst);
        var root=new GameObject(szpital ? Szpital : Policja).transform;
        root.position=(szpital ? new Vector3(285f,.16f,598f) : new Vector3(358f,.16f,425f))*K;
        root.localScale=Vector3.one*K;
        // Plik służy tylko do przygotowania sceny. Nie przechowuj jego drugiej kopii w pamięci.
        using (var b=new BinaryReader(File.OpenRead(dir+"Model.bytes")))
        {
            if (Encoding.ASCII.GetString(b.ReadBytes(4))!="X4M2") throw new InvalidDataException(folder);
            int groups=Count(b,500);
            if (groups!=(szpital ? 146 : 134) || b.ReadInt32()!=palette.Length) throw new InvalidDataException(folder+" | paleta/grupy");
            for (int j=0;j<groups;j++) Part(b,root,palette,dst+"G"+j);
            if (b.BaseStream.Position!=b.BaseStream.Length) throw new InvalidDataException(folder+" | rozmiar");
        }
        Dojazdy(szpital,dst);
        Physics.SyncTransforms();
        Sprawdz(root.gameObject.scene,szpital);
    }

    static void Dojazdy(bool szpital,string dst)
    {
        var drogi=new GameObject(szpital ? "Z650 | dojazdy SOR i szpitala" : "X400 | dojazdy i bramy depozytu").transform;
        var asfalt=Get<Material>(Out+"Materials/asphalt.mat");
        var chodnik=Get<Material>(Out+"Materials/paving.mat");
        var granit=BraxChampionsPromenadeFurniture.Kerb;
        if (!granit) granit=BraxChampionsFoundation.SourceMaterial("sluzby_granit","granite_tile_03",1.6f,Color.white);
        void Zjazd(string id,bool alongX,float a,float b)
        {
            BraxChampionsDriveMouth.Build(drogi,new BraxChampionsDriveMouth.Spec {
                id=id, alongX=alongX, edge=alongX?640f:390f, dir=-1f, u0=a, u1=b,
                R=3f, depth=7f, topEnd=.16f, unit=K, assetDir=dst.TrimEnd('/')
            },asfalt,chodnik,granit);
        }
        if (szpital)
        {
            Zjazd("SZP_Z650_A",true,221f,229f);
            Zjazd("SZP_Z650_B",true,241f,249f);
            Zjazd("SZP_Z650_C",true,261f,269f);
            Zjazd("SZP_Z650_D",true,301f,309f);
            Zjazd("SZP_Z650_SOR",true,340f,350f);
            Zjazd("SZP_X400_SOR",false,560f,570f);
        }
        else
        {
            Zjazd("POL_X400_A",false,400f,410f);
            Zjazd("POL_X400_B",false,441f,449f);
            Zjazd("POL_X400_H4_IN",false,460f,470f);
            Zjazd("POL_X400_H4_OUT",false,500f,510f);
        }
    }

    public static void Sprawdz(Scene scene,bool szpital)
    {
        string name=szpital ? Szpital : Policja;
        var root=scene.GetRootGameObjects().SingleOrDefault(o=>o.name==name);
        if (!root || !root.activeInHierarchy || !root.transform.Find("Nawierzchnia") ||
            !root.transform.Find("Nawierzchnia").GetComponent<MeshCollider>() ||
            root.GetComponentsInChildren<BraxDrzwiSluzb>(true).Length!=(szpital ? 69 : 51))
            throw new InvalidDataException(name+" | drzwi lub podłoże");
        var groups=root.transform.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()).ToArray();
        int rzedy=groups.Count(t=>t.name.StartsWith("Rząd ",StringComparison.Ordinal));
        if (groups.Length!=(szpital ? 146 : 134) || rzedy!=(szpital ? 4 : 10) ||
            groups.Any(t=>!t.GetComponent<MeshFilter>().sharedMesh || !t.GetComponent<MeshRenderer>() ||
                t.GetComponent<MeshRenderer>().sharedMaterials.Any(m=>!m)) ||
            root.GetComponentsInChildren<MeshCollider>().Any(c=>!c.sharedMesh))
            throw new InvalidDataException(name+" | niepełny model, parking lub kolizje");
        Debug.Log("MM127_SLUZBY_OK | "+name+" | rzędy "+rzedy);
    }
}

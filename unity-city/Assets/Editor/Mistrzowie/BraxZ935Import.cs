using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Braxhorn.Mistrzowie;

public static class BraxZ935Import
{
    const string Src="Assets/Source/Mistrzowie/Z935/";
    const string A2="Assets/Source/Mistrzowie/Arena2Premium/";
    const string Dst="Assets/PlayableGenerated/Mistrzowie/Meshes/Z935/";
    static readonly Dictionary<string,Material> materialy=new Dictionary<string,Material>();
#pragma warning disable 0649
    [Serializable] class Powierzchnia { public string key,col,tex; public float r,m,glow; }
    [Serializable] class Paleta { public Powierzchnia[] items; }
    [Serializable] class Element
    {
        public float[] p,s;
        public string n,k,id;
        public float a,t,w,dx;
        public bool cell;
    }
    [Serializable] class Poziom
    {
        public string id,name;
        public Element[] coll,door,use,tv,cer;
    }
    [Serializable] class Roslina { public int parcel; public string model; public float x,y,angle,size; }
    [Serializable] class OgrodyDane { public Roslina[] items; }
#pragma warning restore 0649
    static void Wymagaj(bool ok,string opis)
    {
        if (!ok) throw new InvalidDataException("Z935 • "+opis);
    }
    static T Zasob<T>(string path) where T:UnityEngine.Object
    {
        var obj=AssetDatabase.LoadAssetAtPath<T>(path);
        Wymagaj(obj,path);
        return obj;
    }
    public static void Przygotuj()
    {
        materialy.Clear();
        Directory.CreateDirectory(Dst);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var shader=Shader.Find("Standard");
        Wymagaj(shader,"Standard");
        foreach (var s in JsonUtility.FromJson<Paleta>(Zasob<TextAsset>(Src+"Surfaces.json").text).items)
        {
            Wymagaj(ColorUtility.TryParseHtmlString("#"+s.col,out var tint),s.key);
            var mat=new Material(shader){name="Z935_"+s.key,color=tint,enableInstancing=true};
            mat.SetFloat("_Glossiness",1f-s.r);
            mat.SetFloat("_Metallic",s.m);
            if (!string.IsNullOrEmpty(s.tex))
            {
                if (s.tex=="gold" || s.tex=="silver" || s.tex=="marble")
                {
                    mat.mainTexture=Zasob<Texture2D>(A2+s.tex+"_Color.jpg");
                    string n=A2+s.tex+"_NormalGL.jpg";
                    var ti=AssetImporter.GetAtPath(n) as TextureImporter;
                    Wymagaj(ti,n);
                    if (ti.textureType!=TextureImporterType.NormalMap)
                    {
                        ti.textureType=TextureImporterType.NormalMap;
                        ti.sRGBTexture=false;
                        ti.SaveAndReimport();
                    }
                    mat.SetTexture("_BumpMap",Zasob<Texture2D>(n));
                    mat.EnableKeyword("_NORMALMAP");
                }
                else mat.mainTexture=Zasob<Texture2D>(Src+s.tex+(s.tex.StartsWith("S")?".png":".jpg"));
            }
            if (s.glow>0)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",tint*s.glow);
                if (mat.mainTexture) mat.SetTexture("_EmissionMap",mat.mainTexture);
            }
            BraxZapisAssetu.Utworz(mat,Dst+mat.name+".mat");
            materialy.Add(s.key,mat);
        }
    }
    static Transform Dziecko(Transform parent,string n,Vector3 p)
    {
        var t=new GameObject(n).transform;
        t.SetParent(parent,false); t.localPosition=p;
        return t;
    }
    static Vector3 V(float[] xyz) => new Vector3(xyz[0],xyz[2],xyz[1]);
    static Quaternion Q(float a) => Quaternion.Euler(0,-a,0);
    static string Tekst(BinaryReader b)
    {
        int n=b.ReadInt32();
        Wymagaj(n>=0 && n<=1048576,"długość nazwy");
        var bytes=b.ReadBytes(n);
        Wymagaj(bytes.Length==n,"koniec pliku");
        return Encoding.UTF8.GetString(bytes);
    }
    static Vector3 Vec(BinaryReader b)
    {
        float x=b.ReadSingle(),d=b.ReadSingle(),z=b.ReadSingle();
        return new Vector3(x,z,d);
    }
    static Mesh Siatka(BinaryReader b,string nazwa)
    {
        int v=b.ReadInt32(),n=b.ReadInt32();
        Wymagaj(v>=3 && v<500000 && n>0 && n<=2000000 && n%3==0,nazwa);
        var p=new Vector3[v]; var norm=new Vector3[v]; var uv=new Vector2[v];
        var indeksy=new int[n];
        for (int i=0;i<v;i++)
        {
            p[i]=Vec(b); norm[i]=Vec(b);
            uv[i]=new Vector2(b.ReadSingle(),b.ReadSingle());
        }
        for (int i=0;i<n;i+=3)
        {
            indeksy[i]=b.ReadInt32();
            indeksy[i+2]=b.ReadInt32();
            indeksy[i+1]=b.ReadInt32();
        }
        Wymagaj(indeksy.All(a=>a>=0 && a<v),"indeksy "+nazwa);
        var mesh=new Mesh{name=nazwa,indexFormat=v>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.vertices=p; mesh.normals=norm; mesh.uv=uv; mesh.triangles=indeksy;
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        BraxZapisAssetu.Utworz(mesh,Dst+nazwa+".asset");
        return mesh;
    }
    public static void Wstaw(Transform parent,bool szpital,int poziom,Vector3 poczatek,float k)
    {
        string id=(szpital?"H":"P")+poziom;
        using var b=new BinaryReader(new MemoryStream(Zasob<TextAsset>(Src+id+".bytes").bytes));
        Wymagaj(Encoding.ASCII.GetString(b.ReadBytes(4))=="Z935",id);
        var data=JsonUtility.FromJson<Poziom>(Tekst(b));
        Wymagaj(data.id==id,"identyfikator piętra "+id);
        var t=Dziecko(parent,id+" • "+data.name,Vector3.zero);
        t.position=poczatek; t.localScale=Vector3.one*k;
        var pietro=t.gameObject.AddComponent<BraxZ935Pietro>();
        pietro.id=id; pietro.nazwa=data.name;
        foreach (var c in data.coll)
        {
            var tr=Dziecko(t,c.n,V(c.p));
            tr.localRotation=Q(c.a)*Quaternion.Euler(0,0,-c.t);
            tr.gameObject.AddComponent<BoxCollider>().size=V(c.s);
        }
        var ruchome=new Dictionary<string,Transform>();
        pietro.drzwi=data.door.Select(d=>{
            var skr=Dziecko(t,"Drzwi "+d.n,V(d.p));
            var col=skr.gameObject.AddComponent<BoxCollider>();
            col.size=new Vector3(d.w+.016f,2.31f,.08f); col.center=Vector3.up*1.163f;
            ruchome.Add(d.id,skr);
            return new BraxZ935Pietro.Przejscie{skrzydlo=skr,prog=V(d.p),opis=d.n,przesuw=d.dx,cela=d.cell};
        }).ToArray();
        pietro.punkty=data.use.Select(u=>{
            var q=new BraxZ935Pietro.Punkt{pc=u.k=="pc",lokalnie=V(u.p),opis=u.n};
            var tr=Dziecko(t,u.n,q.lokalnie); tr.localRotation=Q(u.a);
            if (!q.pc)
            {
                var s=tr.gameObject.AddComponent<BraxSeat>();
                s.enabled=false;
                s.lie=u.k=="lie"; s.surfaceY=tr.position.y; s.label=u.n;
                q.miejsce=s;
            }
            return q;
        }).ToArray();
        int liczba=b.ReadInt32();
        Wymagaj(liczba>0 && liczba<256,"liczba siatek "+id);
        for (int i=0;i<liczba;i++)
        {
            string grupa=Tekst(b), klucz=Tekst(b);
            var mesh=Siatka(b,"Z935_"+id+"_"+i);
            bool rusza=ruchome.TryGetValue(grupa,out var drzwi);
            var tr=Dziecko(rusza?drzwi:t,klucz+" "+grupa,rusza?-drzwi.localPosition:Vector3.zero);
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=tr.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial=materialy[klucz];
            if (grupa.StartsWith("TV"))
            {
                var ekran=data.tv.Single(a=>a.id==grupa);
                var tv=tr.gameObject.AddComponent<BraxTelewizor>();
                tv.obraz=materialy[klucz]; tv.wylaczony=materialy["black"];
                tv.zasieg=14*k; tv.zasiegPrzycisku=2.1f*k;
                tv.maMiejsce=true; tv.srodekLokalny=V(ekran.p); tv.przodLokalny=Q(ekran.a)*Vector3.forward;
            }
            else Wymagaj(rusza || string.IsNullOrEmpty(grupa),"grupa "+grupa);
        }
        Wymagaj(b.BaseStream.Position==b.BaseStream.Length,id+" rozmiar danych");
        var cer=Dziecko(parent,"Ceramika "+id,Vector3.zero);
        cer.position=Vector3.zero; cer.rotation=Quaternion.identity;
        BraxUliceKit.UstawGrupe("WC "+id,32f);
        int j=0;
        foreach (var wc in data.cer)
        {
            var p=t.TransformPoint(V(wc.p));
            var prawo=Q(wc.a)*Vector3.right;
            var przod=Q(wc.a)*Vector3.forward;
            if (++j%2==1) BraxCeramika.MiskaWiszaca(p,prawo,przod);
            else BraxCeramika.ZestawUmywalkowy(parent,"Umywalka "+id+" "+j,p,prawo,przod,.62f*k);
        }
        Wymagaj(BraxUliceKit.Zapisz(cer,"z935_wc_"+id)>0,"ceramika "+id);
    }
    public static void Ogrody(Transform g,float k)
    {
        var ogrod=JsonUtility.FromJson<OgrodyDane>(Zasob<TextAsset>(Src+"Flora.json").text);
        var plan=new ZielenA2.Plan{items=ogrod.items.Select(r=>{
            bool szpital=r.parcel==0;
            var b=szpital?BraxChampionsSzpitalPolicja.Szpital:BraxChampionsSzpitalPolicja.Policja;
            float tyl=(szpital?884f:880f)*k;
            float x=b.xMin+r.x, z=tyl+r.y;
            Wymagaj(x>b.xMin && x<b.xMax && z>tyl && z<b.yMin,"roślina poza ogrodem");
            return new ZielenA2.Dane{model=r.model,x=-x,y=-z,angle=r.angle,size=r.size};
        }).ToArray()};
        ZielenA2.Wstaw(g,Vector3.up*(BraxChampionsSzpitalPolicja.ChodnikMiasta*k),plan);
    }
    public static void Sprawdz(Transform g)
    {
        var p=g.GetComponentsInChildren<BraxZ935Pietro>(true);
        string[] ids={"H0","H1","H2","H3","P0","P1","P2","P3"};
        Wymagaj(p.Length==8 && ids.All(x=>p.Count(f=>f.id==x)==1),"osiem kondygnacji");
        foreach (var f in p)
        {
            var mf=f.GetComponentsInChildren<MeshFilter>(true);
            Wymagaj(mf.Length>0 && mf.All(m=>m.sharedMesh && m.GetComponent<MeshRenderer>() && m.GetComponent<MeshRenderer>().sharedMaterial),f.id+" geometria");
            Wymagaj(f.drzwi.All(d=>d.skrzydlo && d.skrzydlo.GetComponent<BoxCollider>() && d.skrzydlo.childCount>0),f.id+" drzwi");
            Wymagaj(f.punkty.All(q=>q.pc || q.miejsce),f.id+" siedziska");
        }
        var u=p.SelectMany(f=>f.punkty).ToArray();
        Wymagaj(p.Sum(f=>f.drzwi.Length)==24 && p.Single(f=>f.id=="P2").drzwi.Count(d=>d.cela)==3,"cele i drzwi");
        Wymagaj(u.Count(q=>q.pc)==24 && u.Count(q=>q.miejsce && q.miejsce.lie)==17 && u.Count(q=>q.miejsce && !q.miejsce.lie)==60,"meble i terminale");
        Wymagaj(p.Sum(f=>f.GetComponentsInChildren<BraxTelewizor>(true).Length)==7,"ekrany");
        var z=g.Find("Z935 • Zieleń BRAXHORN Flora 32");
        Wymagaj(z && z.childCount==108 && z.GetComponentsInChildren<LODGroup>(true).Count(l=>l.lodCount==3)==108 && z.GetComponentsInChildren<CapsuleCollider>(true).Length==12,"zieleń i drzewa");
        Debug.Log("Z935_WNETRZA_OK 8 poziomów, 3 cele, 108 nasadzeń");
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Źródło BA22 jest eksportem trójkątów, normalnych, UV i obiektów powiązanych z Arena_2_Premium.blend.
// Hala dostaje ten sam obrót o 180 stopni co parking. Blender +Y to północ po obrocie korzenia.
public static class BraxArena2Blender
{
    public const string Src = "Assets/Source/Mistrzowie/Arena2Premium/";
    const string Dst = "Assets/PlayableGenerated/Mistrzowie/Meshes/Arena2Premium/";
    static string Tekst(BinaryReader r)
    {
        int n=r.ReadInt32();
        if (n<0 || n>512) throw new InvalidDataException("A2 • długość nazwy");
        return Encoding.UTF8.GetString(r.ReadBytes(n));
    }
    static Vector3 V(BinaryReader r)
    {
        float x=r.ReadSingle(), y=r.ReadSingle(), z=r.ReadSingle();
        return new Vector3(-x,z,-y);
    }
    static Transform Nowy(Transform t,string n)
    {
        var g=new GameObject(n);
        g.transform.SetParent(t,false);
        return g.transform;
    }
    static Texture2D Mapa(string sciezka)
    {
        var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Src+sciezka);
        if (!t) throw new FileNotFoundException(Src+sciezka);
        return t;
    }
    static Material Mat(BinaryReader r,Shader shader)
    {
        string k=Tekst(r),plik=Tekst(r);
        var m=new Material(shader){name="A2_"+k,enableInstancing=true};
        var c=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),1);
        float metal=r.ReadSingle(),szorstkosc=r.ReadSingle(),blask=r.ReadSingle(),alfa=r.ReadSingle(),sila=r.ReadSingle();
        m.color=c.gamma;
        m.SetFloat("_Metallic",metal);
        m.SetFloat("_Glossiness",1f-szorstkosc);
        if (plik.EndsWith(".png",StringComparison.Ordinal)) m.mainTexture=Mapa(plik);
        else if (plik.Length>0)
        {
            m.mainTexture=Mapa(plik+"_Color.jpg");
            m.SetTexture("_BumpMap",Mapa(plik+"_NormalGL.jpg"));
            m.SetFloat("_BumpScale",sila);
            m.SetTexture("_MetallicGlossMap",Mapa(plik+"_Mask.png"));
            m.SetFloat("_GlossMapScale",1f);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICGLOSSMAP");
        }
        if (alfa>.5f)
        {
            m.SetFloat("_Mode",1f);
            m.SetOverrideTag("RenderType","TransparentCutout");
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cutoff",.29f);
            m.renderQueue=(int)RenderQueue.AlphaTest;
        }
        if (blask>0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",c*blask);
            if (m.mainTexture) m.SetTexture("_EmissionMap",m.mainTexture);
        }
        BraxZapisAssetu.Utworz(m,Dst+m.name+".mat");
        return m;
    }
    static Mesh Czytaj(BinaryReader r, Material[] paleta, int nr, out Material[] materialy)
    {
        var m=new Mesh{name=Tekst(r)};
        int n=r.ReadInt32();
        if(n<=0 || n>200000) throw new InvalidDataException(m.name);
        var v=new Vector3[n]; var normalne=new Vector3[n]; var uv=new Vector2[n];
        for (int j=0;j<n;j++)
        {
            v[j]=V(r); normalne[j]=V(r);
            uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
        }
        m.indexFormat=n>65534?IndexFormat.UInt32:IndexFormat.UInt16;
        m.vertices=v;m.normals=normalne;m.uv=uv;
        int ns=r.ReadInt32();
        m.subMeshCount=ns;
        materialy=new Material[ns];
        for (int j=0;j<ns;j++)
        {
            materialy[j]=paleta[r.ReadInt32()];
            var tri=new int[r.ReadInt32()];
            for(int k=0;k<tri.Length;k+=3)
            {
                tri[k]=r.ReadInt32();tri[k+2]=r.ReadInt32();tri[k+1]=r.ReadInt32();
            }
            m.SetTriangles(tri,j,false);
        }
        m.RecalculateBounds();
        m.RecalculateTangents();
        BraxZapisAssetu.Utworz(m,Dst+"A2_"+nr.ToString("D3")+".asset");
        return m;
    }
    static void Podest(Transform root,float promien,float h)
    {
        var mesh=new Mesh{name="A2 Podest"};
        var v=new List<Vector3>{new Vector3(0,h,0),Vector3.zero};
        var t=new List<int>();
        for(int i=0;i<8;i++)
        {
            float a=Mathf.PI*(2*i-1)/8;
            var d=new Vector3(-Mathf.Cos(a)*promien,0,-Mathf.Sin(a)*promien);
            v.Add(d+Vector3.up*h);v.Add(d);
            int p=2+2*i,q=2+2*((i+1)%8);
            t.AddRange(new[]{0,q,p,1,p+1,q+1,p,q,q+1,p,q+1,p+1});
        }
        mesh.SetVertices(v);mesh.SetTriangles(t,0);
        BraxZapisAssetu.Utworz(mesh,Dst+"A2_podest.asset");
        Nowy(root,"kolizja podestu oktagonu").gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    public static int Wstaw(Transform root,Vector3 srodek)
    {
        var shader=Shader.Find("Standard");
        if(!shader) throw new InvalidDataException("A2 • brak Standard");
        Directory.CreateDirectory(Dst);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var t=Nowy(root,"Arena 2 • Blender");
        t.localPosition=srodek;
        var bilety=t.gameObject.AddComponent<BraxArena2Miejsca>();
        bilety.wzory=new BraxArena2Miejsca.Wzor[3];
        using(var r=new BinaryReader(File.OpenRead(Src+"A2.bytes")))
        {
            if(Encoding.ASCII.GetString(r.ReadBytes(4))!="BA22") throw new InvalidDataException("A2 • wersja");
            var paleta=new Material[r.ReadInt32()];
            int mapy=0;
            for(int i=0;i<paleta.Length;i++)
            {
                paleta[i]=Mat(r,shader);
                if (paleta[i].mainTexture) mapy++;
            }
            int obiekty=r.ReadInt32();
            for(int i=0;i<obiekty;i++)
            {
                var mesh=Czytaj(r,paleta,i,out var mats);
                if(i<3)
                {
                    if(mesh.name!=new[]{"Model_Welur","Model_Wino","Model_FotelVIP"}[i]) throw new InvalidDataException("A2 • typ fotela");
                    bilety.wzory[i]=new BraxArena2Miejsca.Wzor{siatka=mesh,materialy=mats};
                    continue;
                }
                var go=Nowy(t,mesh.name).gameObject;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials=mats;
            }
            int n=r.ReadInt32(),vip=0;
            if(n!=1196) throw new InvalidDataException("A2 • liczba foteli");
            var ids=new HashSet<int>();
            bilety.miejsca=new BraxArena2Miejsca.Fotel[n];
            for(int i=0;i<n;i++)
            {
                var f=new BraxArena2Miejsca.Fotel{sektor=r.ReadInt32(),rzad=r.ReadInt32(),numer=r.ReadInt32(),typ=r.ReadInt32(),
                    stopa=V(r),kat=-r.ReadSingle()*Mathf.Rad2Deg};
                if(!ids.Add(f.Id) || f.typ<0 || f.typ>2) throw new InvalidDataException("A2 • identyfikator");
                if(f.VIP)vip++;
                bilety.miejsca[i]=f;
            }
            int liczba=r.ReadInt32(),siatki=0;
            var fizyka=Nowy(t,"Przejścia i kolizje");
            for(int i=0;i<liczba;i++)
            {
                var p=Nowy(fizyka,Tekst(r));p.localPosition=V(r);
                var d=V(r);
                float a=-r.ReadSingle()*Mathf.Rad2Deg, b=r.ReadSingle()*Mathf.Rad2Deg;
                p.localRotation=Quaternion.Euler(0,a,0)*Quaternion.Euler(b,0,0);
                p.gameObject.AddComponent<BoxCollider>().size=new Vector3(-d.x,d.y,-d.z);
                if(p.name=="kolizja siatki oktagonu")siatki++;
            }
            float promienTV = r.ReadSingle(), mataTV = r.ReadSingle();
            Podest(fizyka,promienTV,mataTV);
            BraxChampionsFoundation.Optional("sędzia A2", () =>
                BraxSedziaImport.Montuj(t,2,Vector3.up*mataTV,promienTV));
            BraxChampionsFoundation.Optional("kamery A2", () =>
                BraxArenaTVMocowanie.Montuj(t,2,Vector3.up*mataTV,promienTV,2.82f-mataTV,7.72f-mataTV,null));
            if(vip!=72 || siatki!=7 || r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("A2 • kontrola końcowa");
            for (int i=0;i<9;i++)
            {
                var g=Nowy(t,"Światło areny");
                float a=i*Mathf.PI/4;
                g.localPosition=i==8?new Vector3(0,7,0):new Vector3(Mathf.Cos(a)*15,9,Mathf.Sin(a)*15);
                var l=g.gameObject.AddComponent<Light>();
                l.type=LightType.Point;l.range=i==8?16f:17f;l.intensity=i==8?2.6f:1.8f;
                l.color=i==8?Color.white:new Color(1f,.84f,.67f);
                l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForceVertex;
            }
            // Pod niskimi stropami zaplecza światło hali jest zasłonięte.
            foreach(float x in new[]{-16.4f,-10.2f,-4.1f,0f,4.1f,10.2f,16.4f})
            {
                var g=Nowy(t,"Oświetlenie zaplecza");
                g.localPosition=new Vector3(x,2.97f,-27.55f);
                var l=g.gameObject.AddComponent<Light>();
                l.type=LightType.Point;
                l.color=new Color(1f,.89f,.79f);
                l.range=5.25f;
                l.intensity=1.65f;
                l.shadows=LightShadows.None;
                l.renderMode=LightRenderMode.ForceVertex;
            }
            Debug.Log("A2_BLENDER 80x60x20 1196 miejsc / 72 VIP • "+mapy+" materiałów z mapami");
            return mapy;
        }
    }
}

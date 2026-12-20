using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.AssetImporters;

// Dane są odczytywane tylko w edytorze. Do sceny trafiają siatki i komponenty.
[ScriptedImporter(5,"bxmma")]
public sealed class BraxMmaImporter : ScriptedImporter
{
    public const string PathMma="Assets/Mistrzowie/MMA/BRAXHORN.bxmma";
    static int Count(BinaryReader r,int max)
    {
        int n=r.ReadInt32();
        if(n<0 || n>max) throw new InvalidDataException("Liczba elementów "+n);
        return n;
    }
    static string Str(BinaryReader r)
    {
        int n=Count(r,512);
        var a=r.ReadBytes(n);
        if(a.Length!=n) throw new EndOfStreamException();
        return System.Text.Encoding.UTF8.GetString(a);
    }
    static Vector3 V(BinaryReader r) {return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    static Transform Node(Transform parent,string name,Vector3 pos)
    {
        var obj=new GameObject(name).transform;
        obj.SetParent(parent,false);obj.localPosition=pos;
        return obj;
    }
    static Mesh Prism(int n,Vector3 size)
    {
        var v=new Vector3[n*2];var idx=new List<int>();
        for(int i=0;i<n;i++)
        {
            float a=(2*Mathf.PI*i+Mathf.PI)/n;
            v[i]=new Vector3(size.x*Mathf.Cos(a),-size.y,size.z*Mathf.Sin(a))*.5f;
            v[i+n]=v[i]+Vector3.up*size.y;
            int j=(i+1)%n;
            idx.AddRange(new int[]{i,i+n,j,j,i+n,j+n});
            if(i>0 && i<n-1) idx.AddRange(new int[]{0,i,i+1,n,n+i+1,n+i});
        }
        var m=new Mesh{name="Kolizja "+n,vertices=v,triangles=idx.ToArray()};
        m.RecalculateBounds();return m;
    }
    public override void OnImportAsset(AssetImportContext ctx)
    {
        using(var file=File.OpenRead(ctx.assetPath))
        using(var gz=new GZipStream(file,CompressionMode.Decompress))
        using(var r=new BinaryReader(gz))
        {
            if(Str(r)!="MMA-Z70-1")throw new InvalidDataException("Nieznana wersja geometrii MMA");
            var std=Shader.Find("Standard");
            if(!std)throw new InvalidDataException("Brak shadera Standard w projekcie");
            var mats=new Material[Count(r,256)];
            for(int i=0;i<mats.Length;i++)
            {
                string name=Str(r);var rgb=V(r);float alpha=r.ReadSingle();
                var c=new Color(rgb.x,rgb.y,rgb.z,alpha).gamma;
                float met=r.ReadSingle(),rough=r.ReadSingle(),emit=r.ReadSingle();
                var mat=new Material(std){name=name,color=c,enableInstancing=true};
                mat.SetFloat("_Metallic",met);mat.SetFloat("_Glossiness",1-rough);
                if(emit>0)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",c*Mathf.Min(emit,2.4f));
                    mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                if(alpha<.99f)
                {
                    mat.SetOverrideTag("RenderType","Transparent");
                    mat.SetFloat("_Mode",2);
                    mat.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);mat.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite",0);mat.EnableKeyword("_ALPHABLEND_ON");mat.renderQueue=3000;
                    if(name.Contains("matowe")) {c.a=.67f;mat.color=c;}
                    if(name.Contains("strumień")) {c.a=.65f;mat.color=c;}
                }
                ctx.AddObjectToAsset("mat/"+i,mat);mats[i]=mat;
            }
            var root=new GameObject("BRAXHORN • Akademia MMA");
            var gym=root.AddComponent<BraxMmaAcademy>();
            var byId=new Dictionary<string,Transform>{{"",root.transform}};
            var groups=new Dictionary<string,Transform>();
            foreach(string id in new[]{"ex","es","in"})groups[id]=Node(root.transform,id,Vector3.zero);
            gym.inside=groups["in"].gameObject;
            gym.rig=new Transform[Count(r,512)];
            for(int i=0;i<gym.rig.Length;i++)
            {
                string key=Str(r);
                var obj=Node(root.transform,key,V(r));
                gym.rig[i]=obj;byId.Add(key,obj);
            }
            int nm=Count(r,2000);
            for(int k=0;k<nm;k++)
            {
                string key=Str(r),section=Str(r);var mat=mats[Count(r,mats.Length-1)];
                var o=Node(key.Length==0?groups[section]:byId[key],mat.name,Vector3.zero).gameObject;
                int n=Count(r,2000000);
                var pos=new Vector3[n];var norms=new Vector3[n];
                for(int i=0;i<n;i++) {pos[i]=V(r);norms[i]=V(r);}
                int m=Count(r,6000000);var tri=new int[m];
                for(int i=0;i<m;i++)tri[i]=Count(r,n-1);
                var mesh=new Mesh{name="MMA "+k+" "+mat.name,indexFormat=n>65534?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.vertices=pos;mesh.normals=norms;mesh.triangles=tri;mesh.RecalculateBounds();
                ctx.AddObjectToAsset("mesh/"+k,mesh);
                o.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=o.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
                if(mat.renderQueue>=3000||mat.IsKeywordEnabled("_EMISSION"))renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            int nc=Count(r,1000),bag=0,speed=0,dummy=0;
            for(int k=0;k<nc;k++)
            {
                string key=Str(r),name=Str(r);var t=Node(byId[key],"Fizyka • "+name,V(r));
                var size=V(r);t.localRotation=Quaternion.Euler(0,r.ReadSingle(),0);
                int n=Count(r,32);
                // Siatka i bryła celu poruszają się wokół tego samego zawiesia.
                if(name=="Worki")t.SetParent(byId["bag"+(++bag)],true);
                if(name=="Gruszki")t.SetParent(byId["speed"+(++speed)],true);
                if(name=="Manekiny")t.SetParent(byId["dummy"+(++dummy)],true);
                // Balia ma pusty środek i dno. Woda nie jest pełnym walcem.
                if(name=="Balia")
                {
                    var v=new List<Vector3>();var idx=new List<int>();
                    float top=size.y*.5f,low=-top,outer=size.x*.5f;
                    for(int a=0;a<24;a++)
                    {
                        float t0=a*(Mathf.PI/12);
                        var u=new Vector3(Mathf.Cos(t0),0,Mathf.Sin(t0));
                        v.Add(u*outer+Vector3.up*low);v.Add(u*outer+Vector3.up*top);
                        v.Add(u*.947f+Vector3.up*top);v.Add(u*.947f+Vector3.up*(low+.03f));
                        int l=a*4,h=(a+1)%24*4;
                        for(int j=0;j<3;j++)idx.AddRange(new int[]{l+j,l+j+1,h+j,h+j,l+j+1,h+j+1});
                        if(a>0&&a<23)idx.AddRange(new int[]{3,h+3,l+3});
                    }
                    var tub=new Mesh{name="Balia",vertices=v.ToArray(),triangles=idx.ToArray()};
                    tub.RecalculateBounds();ctx.AddObjectToAsset("balia",tub);
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh=tub;
                }
                else if(n==0)t.gameObject.AddComponent<BoxCollider>().size=size;
                else
                {
                    var shape=Prism(n,size);ctx.AddObjectToAsset("shape/"+k,shape);
                    var col=t.gameObject.AddComponent<MeshCollider>();col.sharedMesh=shape;col.convex=true;
                }
            }
            if(gz.ReadByte()!=-1 || byId.Count!=113 || nc!=166 || nm!=583)throw new InvalidDataException("Niezgodne dane MMA");
            foreach(var obj in gym.rig)
                if(obj.name.StartsWith("shower")||obj.name.StartsWith("tap"))obj.gameObject.SetActive(false);
            People(ctx,gym,groups["in"],std);
            ctx.AddObjectToAsset("MMA",root);
            ctx.SetMainObject(root);
        }
    }
    static void People(AssetImportContext ctx,BraxMmaAcademy gym,Transform parent,Shader std)
    {
        const string path="Assets/Mistrzowie/MMA/Zespol.bytes";
        ctx.DependsOnSourceAsset(path);
        using(var f=File.OpenRead(path))
        using(var zip=new GZipStream(f,CompressionMode.Decompress))
        using(var r=new BinaryReader(zip))
        {
            if(r.ReadInt32()!=22)throw new InvalidDataException("Wersja obsady MMA");
            var images=new Dictionary<int,Texture2D>();
            int textures=Count(r,20);
            for(int i=0;i<textures;i++)
            {
                int no=Count(r,20),len=Count(r,8000000);
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,true){name="MMA "+no};
                if(!ImageConversion.LoadImage(tex,r.ReadBytes(len),true))throw new InvalidDataException("Tekstura MMA "+no);
                ctx.AddObjectToAsset("obraz/"+i,tex);images.Add(no,tex);
            }
            if(r.ReadInt32()!=10)throw new InvalidDataException("Obsada MMA");
            gym.people=new BraxMmaActor[10];
            for(int i=0;i<10;i++)
            {
                var person=new BraxMmaActor{title=Str(r),role=Str(r),home=V(r),heading=r.ReadSingle(),period=Count(r,650)/25f};
                gym.people[i]=person;
                var obj=Node(parent,person.title,person.home);
                obj.localRotation=Quaternion.Euler(0,person.heading,0);person.node=obj;
                int nb=Count(r,100);person.bones=new Transform[nb];var bind=new Matrix4x4[nb];
                for(int k=0;k<nb;k++)
                {
                    string name=Str(r);var anchor=V(r);person.bones[k]=Node(obj,name,anchor);
                    bind[k]=Matrix4x4.Translate(anchor*(-1f));
                }
                int nm=Count(r,64);var materials=new Material[nm];
                string prefix="osoba/"+i+"/";
                for(int m=0;m<nm;m++)
                {
                    string label=Str(r);var c=V(r);float rough=r.ReadSingle(),metal=r.ReadSingle();int img=r.ReadInt32();
                    var mat=new Material(std){name=label,color=new Color(c.x,c.y,c.z,1).gamma};
                    if(img>=0)mat.mainTexture=images[img];
                    if(img>=13&&img<=18)
                    {
                        mat.SetOverrideTag("RenderType","TransparentCutout");
                        mat.SetFloat("_Mode",1);mat.SetFloat("_Cutoff",img==17?.34f:img==18?.42f:.295f);
                        mat.EnableKeyword("_ALPHATEST_ON");mat.SetInt("_ZWrite",1);mat.renderQueue=2450;
                    }
                    else if(img==20)
                    {
                        mat.SetOverrideTag("RenderType","Transparent");
                        mat.SetFloat("_Mode",2);mat.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
                        mat.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                        mat.SetInt("_ZWrite",0);mat.EnableKeyword("_ALPHABLEND_ON");mat.renderQueue=3000;
                    }
                    mat.SetFloat("_Glossiness",1-rough);mat.SetFloat("_Metallic",metal);
                    materials[m]=mat;ctx.AddObjectToAsset(prefix+"mat"+m,mat);
                }
                int n=Count(r,131000);var pos=new Vector3[n];var norm=new Vector3[n];var uv=new Vector2[n];var skin=new BoneWeight[n];
                for(int j=0;j<n;j++){pos[j]=V(r);norm[j]=V(r);uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());}
                for(int j=0;j<n;j++)
                {
                    skin[j].boneIndex0=r.ReadByte();skin[j].boneIndex1=r.ReadByte();
                    skin[j].boneIndex2=r.ReadByte();skin[j].boneIndex3=r.ReadByte();
                    if(skin[j].boneIndex0>=nb||skin[j].boneIndex1>=nb||skin[j].boneIndex2>=nb||skin[j].boneIndex3>=nb)throw new InvalidDataException("Kość MMA");
                }
                for(int j=0;j<n;j++)
                {
                    skin[j].weight0=r.ReadSingle();skin[j].weight1=r.ReadSingle();
                    skin[j].weight2=r.ReadSingle();skin[j].weight3=r.ReadSingle();
                    var sw=skin[j];
                    if(!(sw.weight0>=sw.weight1&&sw.weight1>=sw.weight2&&sw.weight2>=sw.weight3&&
                         sw.weight3>=0f&&Math.Abs(sw.weight0+sw.weight1+sw.weight2+sw.weight3-1f)<.0001f))
                        throw new InvalidDataException("Niepoprawne wagi modelu "+person.title+" / "+j);
                }
                var mesh=new Mesh{name=person.title,indexFormat=n>65534?IndexFormat.UInt32:IndexFormat.UInt16,
                    vertices=pos,normals=norm,uv=uv,bindposes=bind,boneWeights=skin,subMeshCount=nm};
                for(int j=0;j<nm;j++)
                {
                    int m=Count(r,900000);var idx=new int[m];
                    for(int k=0;k<m;k++)idx[k]=Count(r,n-1);
                    if(materials[j].renderQueue==2450||materials[j].name.StartsWith("Pasma ")||materials[j].name.StartsWith("Haft ")||materials[j].name=="Obszycie")
                    {
                        int n0=idx.Length;Array.Resize(ref idx,n0*2);
                        for(int t=0;t<n0;t+=3){idx[n0+t]=idx[t];idx[n0+t+1]=idx[t+2];idx[n0+t+2]=idx[t+1];}
                    }
                    mesh.SetTriangles(idx,j);
                }
                int shapes=Count(r,20);
                if(shapes!=(i==0?7:6))throw new InvalidDataException("Mimika MMA");
                for(int j=0;j<shapes;j++)
                {
                    string label=Str(r);var offset=new Vector3[n];int count=Count(r,n);
                    for(int k=0;k<count;k++){int v=Count(r,n-1);offset[v]=V(r);}
                    mesh.AddBlendShapeFrame(label,100,offset,null,null);
                }
                mesh.RecalculateBounds();ctx.AddObjectToAsset(prefix+"model",mesh);
                var smr=obj.gameObject.AddComponent<SkinnedMeshRenderer>();
                smr.quality=SkinQuality.Bone4;
                smr.sharedMesh=mesh;smr.sharedMaterials=materials;smr.bones=person.bones;smr.rootBone=obj;
                smr.localBounds=new Bounds(new Vector3(0,1,0),new Vector3(3,2.9f,3));
                person.body=smr;
                person.clips=new BraxMmaMotion[Count(r,32)];
                if(person.clips.Length!=(i==0?6:i<3?1:27))throw new InvalidDataException("Liczba ruchów MMA");
                for(int j=0;j<person.clips.Length;j++)
                {
                    int frames=Count(r,1600);
                    var clip=new BraxMmaMotion{time=new float[frames],pos=new Vector3[frames*nb],rot=new Quaternion[frames*nb]};
                    for(int k=0;k<frames;k++)
                    {
                        clip.time[k]=r.ReadSingle();
                        if(k!=0&&clip.time[k]<=clip.time[k-1])throw new InvalidDataException("Kolejność klatek MMA");
                        for(int h=0;h<nb;h++)
                        {
                            int at=k*nb+h;clip.pos[at]=V(r);
                            clip.rot[at]=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        }
                    }
                    person.clips[j]=clip;
                }
                person.Sample(0,0);
            }
            if(zip.ReadByte()!=-1)throw new InvalidDataException("Nadmiarowe dane obsady");
        }
    }

    public static void Postaw(Transform parent,string nazwa,Vector3 wejscie)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(PathMma);
        if(!asset||!asset.GetComponent<BraxMmaAcademy>())throw new InvalidOperationException("Brak importu "+PathMma);
        var obj=UnityEngine.Object.Instantiate(asset);
        obj.name=nazwa+" | Z70";
        obj.transform.SetPositionAndRotation(wejscie,Quaternion.Euler(0,180,0));
        if(parent)obj.transform.SetParent(parent,true);
    }
    [MenuItem("BRAXHORN/Mistrzowie/MMA/Sprawdź import")]
    static void Check()
    {
        AssetDatabase.ImportAsset(PathMma,ImportAssetOptions.ForceSynchronousImport);
        var p=AssetDatabase.LoadAssetAtPath<GameObject>(PathMma);
        if(!p||p.GetComponent<BraxMmaAcademy>().rig.Length!=112||
           p.GetComponentsInChildren<Collider>(true).Length!=166||
           p.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length!=10||p.GetComponentsInChildren<MeshFilter>(true).Length!=583)throw new InvalidOperationException("Niezgodne liczby elementów w MMA.");
        foreach(var x in p.GetComponentsInChildren<MeshRenderer>(true))
            if(!x.sharedMaterial || !x.sharedMaterial.shader || !x.sharedMaterial.shader.isSupported)
                throw new InvalidOperationException("Niepoprawny materiał "+x.name);
        Debug.Log("MMA Z70 / Import prefabrykatu przeszedł kontrolę");
    }
}

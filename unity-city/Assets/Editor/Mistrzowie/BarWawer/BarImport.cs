using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using Braxhorn.Wawer;
// Creates a new prefab, leaves the open scene untouched.
public static class BarImport {
    const string Src="Assets/Editor/Mistrzowie/BarWawer/Model";
    const string Runtime="Assets/Mistrzowie/BarWawer";
    static void Check(bool ok,string part){if(!ok)throw new InvalidDataException("B01 / "+part);}
    static GameObject Child(Transform p,string n,Vector3 v){
        var g=new GameObject(n);g.transform.SetParent(p,false);g.transform.localPosition=v;return g;
    }
    static void Box(GameObject g,Vector3 pos,Vector3 size){var c=g.AddComponent<BoxCollider>();c.center=pos;c.size=size;}
    static AudioSource Sound(Transform p,string name,Vector3 pos,float vol){
        var a=Child(p,name,pos).AddComponent<AudioSource>();a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Runtime+"/"+name+".wav");
        Check(a.clip&&Mathf.Abs(a.clip.length-60)<.01f,name);
        a.volume=vol;a.spatialBlend=1;a.playOnAwake=false;a.dopplerLevel=0;a.minDistance=2.2f;a.maxDistance=8;
        a.rolloffMode=AudioRolloffMode.Linear;return a;
    }
    static T Read<T>(string path) where T:UnityEngine.Object{
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var a=AssetDatabase.LoadAssetAtPath<T>(path);Check(a,path);return a;
    }
    static Material Mat(string folder,Shader sh,int actor,int mode,string n){
        var mat=new Material(sh);mat.name=n;
        mat.SetFloat("_Mode",mode);mat.SetFloat("_Moving",actor==0?0:1);
        if(mode==2){
            mat.SetFloat("_Src",5);mat.SetFloat("_Dst",10);mat.SetFloat("_WriteZ",0);
            mat.renderQueue=3000;mat.SetOverrideTag("RenderType","Transparent");
        }
        if(mode==1){
            string file=(actor==1?"Leon":"Bruno")+".jpg",dest=folder+"/"+file;
            File.Copy(Src+"/"+file,dest);Read<Texture2D>(dest);
            var ti=(TextureImporter)AssetImporter.GetAtPath(dest);
            ti.sRGBTexture=true;ti.textureCompression=TextureImporterCompression.CompressedHQ;
            ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=2048;ti.npotScale=TextureImporterNPOTScale.None;ti.SaveAndReimport();
            mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
        }
        AssetDatabase.CreateAsset(mat,folder+"/"+n+".mat");return mat;
    }
    static MeshRenderer Add(Transform p,Mesh mesh,Material mat,string dir){
        AssetDatabase.CreateAsset(mesh,dir+"/"+mesh.name+".asset");var g=Child(p,mesh.name,Vector3.zero);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=g.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
        mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;return mr;
    }
    static Vector4 Four(BinaryReader r,float d){
        return new Vector4(r.ReadByte()/d,r.ReadByte()/d,r.ReadByte()/d,r.ReadByte()/d);
    }
    static Mesh Group(BinaryReader r,string name,int actor,int nv,int nf){
        Check(nv>0&&nv<=400000&&nf>0&&nf<=420000,"mesh header");
        var m=new Mesh();m.name=name;m.indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16;
        var p=new Vector3[nv];var n=new Vector3[nv];var uv=new Vector2[nv];var ms=new Vector2[nv];var c=new Color32[nv];
        var delta=new List<Vector4>(actor>0?nv:0);var ids=new List<Vector4>(delta.Capacity);var wt=new List<Vector4>(delta.Capacity);
        for(int i=0;i<nv;i++){
            float x=r.ReadInt32()/100000f,y=r.ReadInt32()/100000f,z=r.ReadInt32()/100000f;
            p[i]=new Vector3(x,z,y);
            x=r.ReadSByte()/127f;y=r.ReadSByte()/127f;z=r.ReadSByte()/127f;n[i]=new Vector3(x,z,y);
            c[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            uv[i]=new Vector2(r.ReadInt16()/32767f,r.ReadInt16()/32767f);
            ms[i]=new Vector2(r.ReadByte()/255f,r.ReadByte()/255f);
            var bone=Four(r,1);var w=Four(r,255);
            var d=new Vector4(r.ReadInt16()/1e6f,r.ReadInt16()/1e6f,r.ReadInt16()/1e6f,r.ReadByte());
            if(actor>0){
                float sw=w.x+w.y+w.z+w.w;int limit=actor==1?BarWawerB01.L:BarWawerB01.R;
                Check(bone.x<limit&&bone.y<limit&&bone.z<limit&&bone.w<limit&&d.w<4&&(sw==0||Mathf.Abs(sw-1)<.0001f),"skin");
                ids.Add(bone);wt.Add(w);delta.Add(d);
            }
        }
        int[] idx=new int[nf*3];for(int i=0;i<idx.Length;i++){idx[i]=r.ReadInt32();Check((uint)idx[i]<(uint)nv,"index");}
        m.vertices=p;m.normals=n;m.uv=uv;m.uv2=ms;m.colors32=c;
        if(actor!=0){m.SetUVs(2,delta);m.SetUVs(3,ids);m.SetUVs(4,wt);}
        m.triangles=idx;m.RecalculateBounds();
        if(actor!=0)m.bounds=new Bounds(new Vector3(actor==1?-1.29f:1.29f,1f,.55f),new Vector3(2.55f,2.24f,2.18f));
        return m;
    }
    // Sample the four actual glasses from the bar by the centre of their coasters.
    static void Glasses(BarWawerB01 b,Mesh src,Material mat,string dir){
        var centers=new float[]{-1.779f,1.779f,2.021f,-2.021f};
        var p=src.vertices;var n=src.normals;var c=src.colors32;var ms=src.uv2;var tri=src.triangles;
        for(int j=0;j<4;j++){
            var center=new Vector3(centers[j],1.105f,-.054f);var map=new Dictionary<int,int>();
            var verts=new List<Vector3>();var norms=new List<Vector3>();var colors=new List<Color32>();var pars=new List<Vector2>();var indices=new List<int>();
            for(int k=0;k<tri.Length;k+=3){
                var a=p[tri[k]]-center;
                if(a.y<-.00015f||a.y>.235f||Mathf.Abs(a.x)>.095f||Mathf.Abs(a.z)>.098f)continue;
                for(int h=0;h<3;h++){
                    int id=tri[k+h],to;
                    if(!map.TryGetValue(id,out to)){
                        var v=p[id]-center;Check(Mathf.Abs(v.x)<.106f&&Mathf.Abs(v.z)<.11f&&v.y>=-.001f&&v.y<.25f,"coupe");
                        to=verts.Count;map.Add(id,to);verts.Add(v);norms.Add(n[id]);colors.Add(c[id]);pars.Add(ms[id]);
                    }
                    indices.Add(to);
                }
            }
            if(verts.Count==0)continue;
            var mesh=new Mesh();mesh.name=BarWawerB01.Nazwy[j]+"_"+src.name;
            mesh.vertices=verts.ToArray();mesh.normals=norms.ToArray();mesh.colors32=colors.ToArray();mesh.uv2=pars.ToArray();
            mesh.triangles=indices.ToArray();mesh.RecalculateBounds();Add(b.zamowienia[j].transform,mesh,mat,dir);
        }
    }
    public static string Build(){
        string dir=AssetDatabase.GenerateUniqueAssetPath("Assets/WawerB01");
        var sh=AssetDatabase.LoadAssetAtPath<Shader>(Runtime+"/BarB01.shader");Check(sh&&!ShaderUtil.ShaderHasError(sh),"shader");
        Check(!string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets",Path.GetFileName(dir))),"destination");
        var root=new GameObject("WAWER B01 • Cocktail Bar");
        try{
            var b=root.AddComponent<BarWawerB01>();var p=root.transform;
            var levels=new Renderer[][]{new Renderer[7],new Renderer[7],new Renderer[7]};
            b.leon=new Renderer[6];b.bruno=new Renderer[6];b.zamowienia=new GameObject[4];
            for(int j=0;j<4;j++){var ob=Child(p,BarWawerB01.Nazwy[j],Vector3.zero);ob.SetActive(false);b.zamowienia[j]=ob;}
            using(var r=new BinaryReader(File.OpenRead(Src+"/BarB01.bytes"))){
                Check(r.ReadUInt32()==0x31524257&&r.ReadInt32()==7&&r.ReadInt32()==BarWawerB01.L&&r.ReadInt32()==BarWawerB01.R&&r.ReadInt32()==BarWawerB01.Klatki&&r.ReadInt32()==BarWawerB01.Fps&&r.ReadInt32()==40,"header");
                string[] names={"Bar","Krysztal","Onyks","Leon_Serwis","Leon_Postac","Bruno_Serwis","Bruno_Postac"};
                int[] expected={0,2,3,10,11,20,21};
                for(int k=0;k<7;k++){
                    int a=r.ReadInt32(),mode=r.ReadInt32(),nv=r.ReadInt32(),nf=r.ReadInt32();Check(10*a+mode==expected[k],"group");
                    var mat=Mat(dir,sh,a,mode,names[k]);var mesh=Group(r,names[k],a,nv,nf);
                    var renderer=Add(p,mesh,mat,dir);
                    levels[0][k]=renderer;if(a>0)(a==1?b.leon:b.bruno)[mode]=renderer;
                    if(a==0&&mode!=3)Glasses(b,mesh,mat,dir);
                }
                int bytes=4*BarWawerB01.Klatki*BarWawerB01.Stride;
                var frames=r.ReadBytes(bytes);Check(frames.Length==bytes&&r.ReadUInt32()==0x454E4F44&&r.BaseStream.Position==r.BaseStream.Length,"animation");
                for(int offset=0;offset<frames.Length;offset+=4){float f=BitConverter.ToSingle(frames,offset);Check(!float.IsNaN(f)&&!float.IsInfinity(f),"transform");}
                var file=dir+"/Minuta.bytes";File.WriteAllBytes(file,frames);b.ruch=Read<TextAsset>(file);
            }
            for(int level=1;level<=2;level++){
                using(var r=new BinaryReader(File.OpenRead(Src+"/L"+level+".bytes"))){
                    Check(r.ReadUInt32()==0x31524257&&r.ReadInt32()==7&&r.ReadInt32()==BarWawerB01.L&&r.ReadInt32()==BarWawerB01.R&&r.ReadInt32()==1440&&r.ReadInt32()==24&&r.ReadInt32()==40,"lod header");
                    int[] order={0,2,3,10,11,20,21};
                    for(int h=0;h<7;h++){
                        int a=r.ReadInt32(),mode=r.ReadInt32(),nv=r.ReadInt32(),nf=r.ReadInt32();
                        Check(10*a+mode==order[h],"lod order");
                        var mesh=Group(r,"L"+level+"_"+h,a,nv,nf);
                        var mr=Add(p,mesh,levels[0][h].sharedMaterial,dir);
                        levels[level][h]=mr;
                        if(a>0)(a==1?b.leon:b.bruno)[level*2+mode]=mr;
                    }
                    Check(r.ReadUInt32()==0x454E4F44&&r.BaseStream.Position==r.BaseStream.Length,"lod end");
                }
            }
            var lod=root.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.53f,levels[0]),new LOD(.23f,levels[1]),new LOD(.036f,levels[2])});
            lod.localReferencePoint=new Vector3(0,1.62f,.61f);lod.size=3.66f;
            b.lewy=Sound(p,"Leon",new Vector3(-1.29f,1.65f,.54f),.98f);
            b.prawy=Sound(p,"Bruno",new Vector3(1.29f,1.69f,.54f),.98f);
            b.szklo=Sound(p,"Szklo",new Vector3(0,1.2f,.08f),.83f);
            Box(root,new Vector3(0,.55f,-.09f),new Vector3(9.05f,1.1f,.99f));
            Box(root,new Vector3(0,1.70f,1.994f),new Vector3(9.42f,3.40f,.98f));
            Box(root,new Vector3(0,3.412f,.862f),new Vector3(9.48f,.49f,3f));
            foreach(float x in new[]{-3.06f,-2.06f,-1.05f,1.05f,2.06f,3.06f}){
                var c=root.AddComponent<CapsuleCollider>();c.center=new Vector3(x,.536f,-1.11f);c.height=1.072f;c.radius=.292f;c.direction=1;
            }
            foreach(var x in new[]{-1.29f,1.29f}){
                var c=root.AddComponent<CapsuleCollider>();c.center=new Vector3(x,.90f,.665f);c.radius=.27f;c.height=1.8f;c.direction=1;
            }
            AssetDatabase.SaveAssets();string prefab=dir+"/WawerB01.prefab";
            Check(PrefabUtility.SaveAsPrefabAsset(root,prefab),"prefab");return prefab;
        }finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    [MenuItem("BRAXHORN/Wawer/B01 - Utwórz bar z obsługą")]
    public static void Import(){Debug.Log("B01  "+Build());}
}

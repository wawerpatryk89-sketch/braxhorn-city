using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Braxhorn.Arena;
// Explicitly invoked, additive import. No open scene, other model, project setting or build is edited.
public static class ApexImport {
    const string Src="Assets/Editor/Mistrzowie/Apex16/Modele";
    const string Dest="Assets/WawerApex16";
    static string ReadName(BinaryReader r,int n){return Encoding.ASCII.GetString(r.ReadBytes(n)).TrimEnd((char)0);}
    static Vector3 Point(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    static GameObject Child(Transform parent,string name,Vector3 pos){
        var ob=new GameObject(name);ob.transform.SetParent(parent,false);ob.transform.localPosition=pos;return ob;
    }
    static void Box(Transform t,float x,float y,float z,float w,float h,float d){
        var col=t.gameObject.AddComponent<BoxCollider>();col.center=new Vector3(x,y,z);col.size=new Vector3(w,h,d);
    }
    static Material MaterialFor(Shader shader,string folder,int mode,string tex,int index){
        var mat=new Material(shader);mat.SetFloat("_Mode",mode);
        if(mode==1){mat.SetFloat("_Src",5);mat.SetFloat("_Dst",10);mat.SetFloat("_WriteZ",0);
            mat.renderQueue=3000;mat.SetOverrideTag("RenderType","Transparent");}
        if(tex.Length>0){
            if(tex.Length!=5 || tex[2]!='_' || !int.TryParse(tex.Replace("_",""),out var ignored))throw new InvalidDataException(tex);
            string path=folder+"/"+tex+".jpg";
            if(!File.Exists(path)){
                File.Copy(Src+"/"+tex+".jpg",path);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.wrapMode=TextureWrapMode.Clamp;importer.sRGBTexture=true;importer.mipmapEnabled=true;importer.npotScale=TextureImporterNPOTScale.None;
                importer.maxTextureSize=mode==2?4096:2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(mat.mainTexture==null)throw new InvalidDataException("Texture "+path);
        }
        AssetDatabase.CreateAsset(mat,folder+"/M"+index+".mat");return mat;
    }
    static Mesh Geometry(BinaryReader r,int nv,int nf,string name){
        if(nv<1||nv>1000000||nf<1||nf>2000000)throw new InvalidDataException(name);
        var vertices=new Vector3[nv];var normals=new Vector3[nv];var colors=new Color32[nv];
        var uv=new Vector2[nv];var ms=new Vector2[nv];
        for(int j=0;j<nv;j++){
            vertices[j]=new Vector3(r.ReadInt32(),r.ReadInt32(),r.ReadInt32())*.00001f;
            normals[j]=new Vector3(r.ReadSByte(),r.ReadSByte(),r.ReadSByte()).normalized;
            uv[j]=new Vector2(r.ReadInt16()/32767f,r.ReadInt16()/32767f);
            colors[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
            ms[j]=new Vector2(r.ReadByte()/255f,r.ReadByte()/255f);
        }
        int[] tr=new int[nf*3];for(int j=0;j<tr.Length;j++){tr[j]=r.ReadInt32();if(tr[j]<0||tr[j]>=nv)throw new InvalidDataException("Index");}
        var mesh=new Mesh();mesh.name=name;mesh.indexFormat=nv>65535?IndexFormat.UInt32:IndexFormat.UInt16;
        mesh.vertices=vertices;mesh.normals=normals;mesh.colors32=colors;mesh.uv=uv;mesh.uv2=ms;mesh.triangles=tr;mesh.RecalculateBounds();
        return mesh;
    }
    static string BuildArena(string folder,Shader shader){
        using(var r=new BinaryReader(File.OpenRead(Src+"/09.bytes"))){
            if(ReadName(r,4)!="APX9"||r.ReadInt32()!=9||r.ReadInt32()!=16||r.ReadInt32()!=7)
                throw new InvalidDataException("APX9");
            var root=new GameObject("WAWER 09 APEX 16");
            try {
                var s=root.AddComponent<ApexStation>();
                s.eyes=new Vector3[16];s.seats=new BraxSeat[16];s.panels=new Renderer[16];
                var stations=new Transform[16];
                Box(root.transform,0,2.74f,4.58f,16.86f,5.48f,3.02f);
                Box(root.transform,0,.44f,2.98f,4.21f,.88f,.30f);
                for(int i=0;i<16;i++){
                    var p=Point(r);s.eyes[i]=Point(r);float heading=-r.ReadSingle()*Mathf.Rad2Deg;
                    string code=(i+1).ToString("00");
                    if(Mathf.Abs(heading)>24||Mathf.Abs(p.x)>7||Mathf.Abs(p.z)>6)throw new InvalidDataException(code);
                    var obj=Child(root.transform,"STACJA_"+code,new Vector3(p.x,0,p.z));
                    var t=stations[i]=obj.transform;t.localRotation=Quaternion.Euler(0,heading,0);
                    var b=Child(t,"SIAD_"+code,new Vector3(0,p.y,0));
                    s.seats[i]=b.AddComponent<BraxSeat>();s.seats[i].label="APEX 16 · "+code;
                    Box(t,0,.485f,.792f,1.012f,.97f,.782f);
                    Box(t,0,.31f,0,.58f,.62f,.62f);
                    Box(t,0,.77f,-.29f,.55f,.49f,.14f);
                }
                var sources=new HashSet<string>();
                for(int j=0;j<7;j++){
                    string part=ReadName(r,16);var origin=Point(r);int mode=r.ReadInt32();string tex=ReadName(r,8);
                    if(!sources.Add(part+"_"+mode))throw new InvalidDataException("Duplicate "+part);
                    int from=0,to=1;bool stage=part=="BODY";
                    if(stage){if(mode!=0&&mode!=2)throw new InvalidDataException("BODY");}
                    else if(part=="PAD"&&mode==3)to=16;
                    else if(part.Length==5&&part.StartsWith("DESK")&&mode==0&&part[4]>='0'&&part[4]<='3'){from=(part[4]-'0')*4;to=from+4;}
                    else throw new InvalidDataException(part);
                    var mesh=Geometry(r,r.ReadInt32(),r.ReadInt32(),part+"_"+j);
                    AssetDatabase.CreateAsset(mesh,folder+"/"+mesh.name+".asset");
                    var mat=MaterialFor(shader,folder,mode,tex,j);
                    for(int k=from;k<to;k++){
                        var ob=Child(stage?root.transform:stations[k],mesh.name,origin);
                        ob.AddComponent<MeshFilter>().sharedMesh=mesh;
                        var renderer=ob.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
                        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                        if(mode==2)s.board=renderer;
                        if(mode==3)s.panels[k]=renderer;
                    }
                }
                if(ReadName(r,4)!="END9"||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailer");
                var lod=root.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.064f,root.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();
                string path=folder+"/WAWER_09_APEX_16.prefab";
                if(!PrefabUtility.SaveAsPrefabAsset(root,path))throw new Exception(path);
                return path;
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
    [MenuItem("BRAXHORN/Wawer/09 • APEX 16 • Zbuduj i sprawdź prefab")]
    public static void Import(){ BuildOne(); }
    public static GameObject BuildOne(){
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Mistrzowie/Apex16/ApexMetal.shader");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("ApexMetal shader");
        string dest=AssetDatabase.GenerateUniqueAssetPath(Dest);
        if(string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets",Path.GetFileName(dest))))throw new InvalidOperationException(dest);
        string path=BuildArena(dest,shader);
        var go=AssetDatabase.LoadAssetAtPath<GameObject>(path);var s=go.GetComponent<ApexStation>();
        if(!s||!s.board||s.seats.Length!=16||s.panels.Length!=16||s.eyes.Length!=16||
            go.GetComponentsInChildren<Collider>().Length!=50||go.GetComponentsInChildren<Renderer>().Length!=34)throw new Exception("Setup "+path);
        for(int i=0;i<16;i++)if(!s.seats[i]||!s.panels[i])throw new Exception("Station "+i);
        AssetDatabase.SaveAssets();Debug.Log("APEX16_IMPORT_OK 16/16 · "+path);
        return go;
    }
}

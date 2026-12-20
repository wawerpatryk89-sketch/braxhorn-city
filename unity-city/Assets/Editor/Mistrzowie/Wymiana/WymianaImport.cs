using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Braxhorn.Wawer;
// Explicitly invoked, additive import. No open scene, other model, project setting or build is edited.
public static class WymianaImport {
    const string Src="Assets/Editor/Mistrzowie/Wymiana/Model";
    const string Dest="Assets/WawerK01";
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
            if(tex!="K01_"+mode||mode<2||mode>4)throw new InvalidDataException(tex);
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
    static string Build(string folder,Shader shader){
        using(var r=new BinaryReader(File.OpenRead(Src+"/K01.bytes"))){
            if(ReadName(r,4)!="WK01"||r.ReadInt32()!=1||r.ReadInt32()!=6)throw new InvalidDataException("WK01");
            var root=new GameObject("WAWER • K01");
            try{
                var script=root.AddComponent<WymianaK01>();
                script.approach=Point(r);script.eye=Point(r);script.target=Point(r);
                var mats=new Dictionary<int,Material>();
                var parts=new HashSet<string>();
                for(int j=0;j<6;j++){
                    string part=ReadName(r,16);var pos=Point(r);int mode=r.ReadInt32();string tex=ReadName(r,8);
                    if(!parts.Add(part))throw new InvalidDataException(part);
                    var geo=Geometry(r,r.ReadInt32(),r.ReadInt32(),part);
                    AssetDatabase.CreateAsset(geo,folder+"/"+part+".asset");
                    Material mat;
                    if(!mats.TryGetValue(mode,out mat)){mat=MaterialFor(shader,folder,mode,tex,j);mats.Add(mode,mat);}
                    var child=Child(root.transform,part,pos);
                    child.AddComponent<MeshFilter>().sharedMesh=geo;
                    var rend=child.AddComponent<MeshRenderer>();rend.sharedMaterial=mat;
                    rend.shadowCastingMode=ShadowCastingMode.Off;rend.receiveShadows=false;
                    switch(part){
                        case "BODY":break;
                        case "DISPLAY":script.lcd=rend;break;
                        case "DRAWER":script.drawer=child.transform;script.drawer.localPosition=new Vector3(0,0,.087f);break;
                        case "CHIPS":script.chips=child.transform;child.SetActive(false);break;
                        case "RECEIPT":script.receipt=child.transform;child.SetActive(false);break;
                        case "NOTES":script.notes=child.transform;child.SetActive(false);break;
                        default:throw new InvalidDataException(part);
                    }
                }
                if(ReadName(r,4)!="ENDK"||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("ENDK");
                Box(root.transform,0,1.029f,0,.92f,2.058f,.688f);
                Box(root.transform,0,.92f,-.447f,.796f,.41f,.215f);
                string path=folder+"/K01.prefab";
                if(!PrefabUtility.SaveAsPrefabAsset(root,path))throw new Exception(path);
                return path;
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
    [MenuItem("BRAXHORN/Wawer/K01 - Utwórz prefab kasy")]
    public static void Import(){ BuildOne(); }
    public static GameObject BuildOne(){
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Mistrzowie/Wymiana/Wymiana.shader");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("K01 shader");
        string dest=AssetDatabase.GenerateUniqueAssetPath(Dest);
        if(string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets",Path.GetFileName(dest))))throw new InvalidOperationException(dest);
        string path=Build(dest,shader);
        var go=AssetDatabase.LoadAssetAtPath<GameObject>(path);var s=go.GetComponent<WymianaK01>();
        if(!s||!s.lcd||!s.chips||!s.receipt||!s.notes||!s.drawer||go.GetComponentsInChildren<Collider>().Length!=2)
            throw new Exception("K01 "+path);
        var row=new GameObject("WAWER • Kasa 3 × K01");
        string group=dest+"/K01_Trzy.prefab";
        try{
            for(int i=-1;i<=1;i++){
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(go);
                if(!instance)throw new InvalidOperationException("K01 instance");
                instance.transform.SetParent(row.transform,false);
                instance.transform.localPosition=new Vector3(1.32f*i,0,0);
                instance.name="K01_"+(i+2);
            }
            if(!PrefabUtility.SaveAsPrefabAsset(row,group))throw new InvalidOperationException(group);
        }finally{UnityEngine.Object.DestroyImmediate(row);}
        AssetDatabase.SaveAssets();
        var saved=AssetDatabase.LoadAssetAtPath<GameObject>(group);
        if(!saved||saved.GetComponentsInChildren<WymianaK01>().Length!=3)throw new Exception("K01 row");
        Debug.Log("K01_IMPORT_OK "+path+" + "+group);
        return go;
    }
}

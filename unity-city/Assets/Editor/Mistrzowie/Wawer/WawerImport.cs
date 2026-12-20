using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Braxhorn.Wawer;
// Explicitly invoked, additive import. No open scene, other model, project setting or build is edited.
public static class WawerImport {
    const string Src="Assets/Editor/Mistrzowie/Wawer/Modele";
    const string Dest="Assets/WawerT11";
    static string ReadName(BinaryReader r,int n){return Encoding.ASCII.GetString(r.ReadBytes(n)).TrimEnd((char)0);}
    static Vector3 Point(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}
    static GameObject Child(Transform parent,string name,Vector3 pos){
        var ob=new GameObject(name);ob.transform.SetParent(parent,false);ob.transform.localPosition=pos;return ob;
    }
    static void Box(Transform t,float x,float y,float z,float w,float h,float d){
        var col=t.gameObject.AddComponent<BoxCollider>();col.center=new Vector3(x,y,z);col.size=new Vector3(w,h,d);
    }
    static void Round(Transform t,float x,float z,float r,float h){
        var s=t.gameObject.AddComponent<CapsuleCollider>();s.center=new Vector3(x,h*.5f,z);
        s.direction=1;s.radius=r;s.height=h;
    }
    static void PhysicsShell(Transform root,int k,Vector3[] seat){
        switch(k){
          case 1:
            Box(root,0,1.11f,0,.73f,2.22f,.67f);
            Box(root,0,.47f,-.881f,.53f,.94f,.55f);
            break;
          case 2:case 3:case 6:
            Box(root,0,.47f,0,1.58f,.94f,1.58f);
            if(k==2)Box(root,0,1.98f,0,1.3f,3.96f,1.3f);
            foreach(Vector3 p in seat){var d=new Vector3(p.x,0,p.z).normalized;
                var f=Child(root,"Konsola",d*1.09f);f.transform.localRotation=Quaternion.LookRotation(d);
                Box(f.transform,0,.47f,0,.85f,.94f,.56f);}
            break;
          case 4:Box(root,0,1.42f,.18f,3.05f,2.84f,.65f);
            foreach(var s in seat)Box(root,s.x*.68f,.49f,s.z*.68f,.83f,.98f,.77f);break;
          case 5:Box(root,0,.49f,0,7.00f,.98f,4.85f);Box(root,0,.49f,0,9.54f,.98f,3.4f);
            Box(root,0,.49f,0,10.84f,.98f,1.8f);break;
          case 7:Box(root,0,.47f,0,2.46f,.94f,1.74f);Box(root,0,.47f,0,3.24f,.94f,.94f);break;
          case 8:Box(root,0,1.99f,.13f,2.94f,3.98f,.88f);
            foreach(var s in seat)Box(root,s.x*.76f,.49f,s.z*.75f,.71f,.98f,.58f);break;
        }
        if(k!=1)foreach(Vector3 v in seat)Round(root,v.x,v.z,.235f,.61f);
    }
    static Material MaterialFor(Shader shader,string folder,int mode,string tex,int index){
        var mat=new Material(shader);mat.enableInstancing=true;mat.SetFloat("_Mode",mode);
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
                importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(mat.mainTexture==null)throw new InvalidDataException("Texture "+path);
        }
        AssetDatabase.CreateAsset(mat,folder+"/M"+index+".mat");return mat;
    }
    internal static Mesh Geometry(BinaryReader r,int nv,int nf,string name){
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
    static string One(int id,string dst,Shader shader){
        var code=id.ToString("00");string folder=dst+"/"+code;AssetDatabase.CreateFolder(dst,code);
        using(var r=new BinaryReader(File.OpenRead(Src+"/"+code+".bytes"))){
            if(ReadName(r,4)!="WAV8"||r.ReadInt32()!=id)throw new InvalidDataException(code);
            int n=r.ReadInt32(),g=r.ReadInt32();if(n<1||n>12||g<1||g>32)throw new InvalidDataException(code);
            var root=new GameObject("WAWER "+code+" "+WawerStation.Titles[id]);
            try{
                WawerStation s=root.AddComponent<WawerStation>();s.kind=id;
                s.eyes=new Vector3[n];s.seats=new BraxSeat[n];s.dice=new Transform[2];s.horses=new Transform[6];
                var seats=new Vector3[n];
                for(int j=0;j<n;j++){
                    seats[j]=Point(r);s.eyes[j]=Point(r);
                    var o=Child(root.transform,"SIAD_"+(j+1).ToString("00"),seats[j]);
                    var v=seats[j];var dir=id==1?Vector3.forward:id==5?new Vector3(0,0,-v.z):new Vector3(-v.x,0,-v.z);
                    o.transform.localRotation=Quaternion.LookRotation(dir);
                    s.seats[j]=o.AddComponent<BraxSeat>();s.seats[j].label=WawerStation.Titles[id]+" · "+(j+1);
                }
                // Keep the LCDs, glass and animated parts on every level. Only the shell changes.
                var levels=new[]{new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
                var moving=new Dictionary<string,Transform>();var screens=new List<Renderer>();
                for(int j=0;j<g;j++){
                    string part=ReadName(r,16);var origin=Point(r);int mode=r.ReadInt32();string tex=ReadName(r,8);
                    if(!moving.TryGetValue(part,out var pivot)){
                        pivot=Child(root.transform,part,origin).transform;moving[part]=pivot;
                        if(part=="ROTOR")s.rotor=pivot;else if(part=="BALL")s.ball=pivot;
                        else if(part.StartsWith("KOSC_"))s.dice[int.Parse(part.Substring(5))-1]=pivot;
                        else if(part.StartsWith("TOR_"))s.horses[int.Parse(part.Substring(4))-1]=pivot;
                    }
                    var mesh=Geometry(r,r.ReadInt32(),r.ReadInt32(),part+"_"+j);
                    var child=Child(pivot,mesh.name,Vector3.zero);
                    AssetDatabase.CreateAsset(mesh,folder+"/"+mesh.name+".asset");
                    child.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial=MaterialFor(shader,folder,mode,tex,j);
                    renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                    if(mode>=3)screens.Add(renderer);
                    int level=part=="HIGH"?0:part=="MID"?1:part=="FAR"?2:-1;
                    if(level>=0)levels[level].Add(renderer);
                    else foreach(var list in levels)list.Add(renderer);
                }
                if(ReadName(r,4)!="END8"||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailer");
                s.panels=screens.ToArray();PhysicsShell(root.transform,id,seats);
                if(!moving.ContainsKey("HIGH")||!moving.ContainsKey("MID")||!moving.ContainsKey("FAR"))
                    throw new InvalidDataException("Wawer LOD "+code);
                var lod=root.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.51f,levels[0].ToArray()),new LOD(.21f,levels[1].ToArray()),new LOD(.031f,levels[2].ToArray())});
                lod.RecalculateBounds();
                var path=folder+"/"+root.name.Replace(" ","_")+".prefab";
                var saved=PrefabUtility.SaveAsPrefabAsset(root,path);if(!saved)throw new Exception("Prefab "+code);
                return path;
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
    [MenuItem("BRAXHORN/Wawer/01-08 • Zbuduj i sprawdź prefaby")]
    public static void Import(){ BuildAll(); }
    public static GameObject[] BuildAll(){
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Mistrzowie/Wawer/WawerMetal.shader");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("WawerMetal shader");
        for(int i=1;i<=8;i++)if(!File.Exists(Src+"/"+i.ToString("00")+".bytes"))throw new FileNotFoundException("Wawer "+i);
        string dest=AssetDatabase.GenerateUniqueAssetPath(Dest);
        if(string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets",Path.GetFileName(dest))))throw new InvalidOperationException(dest);
        var models=new GameObject[9];
        int seats=0;
        for(int i=1;i<=8;i++){
            var path=One(i,dest,shader);
            var go=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var s=go.GetComponent<WawerStation>();
            if(!s||s.kind!=i||s.panels.Length==0||s.seats.Length!=s.eyes.Length||go.GetComponentsInChildren<Collider>().Length==0)throw new Exception("Setup "+path);
            foreach(var b in s.seats)if(!b)throw new Exception("Seat "+path);
            if(i==3&&(!s.rotor||!s.ball)||i==8&&!s.rotor||i==6&&Array.Exists(s.dice,t=>!t)||i==5&&Array.Exists(s.horses,t=>!t))throw new Exception("Motion "+path);
            models[i]=go;seats+=s.seats.Length;
        }
        if(seats!=48)throw new Exception("Seats "+seats);
        AssetDatabase.SaveAssets();Debug.Log("WAWER_IMPORT_OK 8/8 · 48 miejsc · "+dest);
        return models;
    }
}

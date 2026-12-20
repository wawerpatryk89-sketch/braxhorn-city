using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
namespace Braxhorn.H4.Editor
{
    // Geometry packed at 1/6000 m, shared material palette and three mesh levels.
    [ScriptedImporter(4,"bxh4")]
    public sealed class H4Importer : ScriptedImporter
    {
        static Texture2D Atlas(AssetImportContext ctx,string label,Color[] palette,bool linear)
        {
            var tex=new Texture2D(palette.Length,1,TextureFormat.RGBA32,false,linear);
            tex.name=label;tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Point;
            tex.SetPixels(palette);tex.Apply(false,true);ctx.AddObjectToAsset(label,tex);return tex;
        }
        static Material ReadMat(AssetImportContext ctx,BinaryReader bin,int count)
        {
            Color[] color=new Color[32],gloss=new Color[32],lit=new Color[32];
            for(int i=0;i<count;i++)
            {
                color[i]=new Color(bin.ReadByte()/255f,bin.ReadByte()/255f,bin.ReadByte()/255f,1);
                gloss[i]=new Color(bin.ReadByte()/255f,0,0,bin.ReadByte()/255f);
                lit[i]=color[i]*Mathf.Sqrt(bin.ReadByte()/160f);
            }
            var shader=Shader.Find("Standard");
            if(!shader)throw new InvalidDataException("Brak shadera Standard");
            var mat=new Material(shader){name="H4 • lakier i metal",enableInstancing=true};
            mat.mainTexture=Atlas(ctx,"Albedo",color,false);
            mat.SetTexture("_MetallicGlossMap",Atlas(ctx,"MetalSmooth",gloss,true));
            mat.SetFloat("_GlossMapScale",1);mat.EnableKeyword("_METALLICGLOSSMAP");
            mat.SetTexture("_EmissionMap",Atlas(ctx,"LED",lit,false));
            mat.SetColor("_EmissionColor",Color.white*2.35f);mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            ctx.AddObjectToAsset("Finish",mat);return mat;
        }
        static Material Glass(AssetImportContext ctx,Shader shader)
        {
            var mat=new Material(shader){name="H4 • szkło laminowane",enableInstancing=true};
            mat.SetFloat("_Mode",3f);
            mat.SetOverrideTag("RenderType","Transparent");
            mat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite",0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.color=new Color(.5255f,.7137f,.7725f,.115f);
            mat.SetFloat("_Metallic",0);
            mat.SetFloat("_Glossiness",.895f);
            ctx.AddObjectToAsset("Glass",mat);
            return mat;
        }
        static Mesh ReadMesh(BinaryReader bin,string name,bool pane)
        {
            int nv=bin.ReadInt32(),ni=bin.ReadInt32();
            if(nv<1||nv>65000||ni<3||ni%3!=0||ni>2000000)throw new InvalidDataException(name);
            var vertices=new Vector3[nv];var normals=new Vector3[nv];var uv=new Vector2[nv];var tris=new int[ni];
            for(int i=0;i<nv;i++)
            {
                float x=bin.ReadInt16()/6000f,z=bin.ReadInt16()/6000f,y=bin.ReadInt16()/6000f;
                vertices[i]=new Vector3(x,y,z);
                x=bin.ReadInt16()/32767f;z=bin.ReadInt16()/32767f;y=bin.ReadInt16()/32767f;
                normals[i]=new Vector3(x,y,z).normalized;uv[i]=new Vector2((bin.ReadByte()+.5f)/32f,.5f);
            }
            for(int i=0;i<ni;i+=3)
            {
                tris[i]=bin.ReadUInt16();tris[i+2]=bin.ReadUInt16();tris[i+1]=bin.ReadUInt16();
            }
            // Standard culls back faces. Add the inward-facing side only to panes.
            if(pane)
            {
                if(nv>32500)throw new InvalidDataException(name);
                Array.Resize(ref vertices,nv*2);
                Array.Resize(ref normals,nv*2);
                Array.Resize(ref uv,nv*2);
                Array.Resize(ref tris,ni*2);
                for(int i=0;i<nv;i++)
                {
                    vertices[nv+i]=vertices[i];
                    uv[nv+i]=uv[i];
                    normals[nv+i]=-normals[i];
                }
                for(int i=0;i<ni;i+=3)
                {
                    tris[ni+i]=nv+tris[i];
                    tris[ni+i+1]=nv+tris[i+2];
                    tris[ni+i+2]=nv+tris[i+1];
                }
            }
            var mesh=new Mesh{name=name,vertices=vertices,normals=normals,uv=uv,triangles=tris};
            mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
        }
        static void Body(GameObject o,Vector3 c,Vector3 size)
        {
            var b=o.AddComponent<BoxCollider>();b.center=c;b.size=size;
        }
        static void Motor(AssetImportContext ctx,GameObject root,bool sedan)
        {
            var engine=root.AddComponent<H4Equipment>();engine.sedan=sedan;
            string folder=Path.GetDirectoryName(Path.GetDirectoryName(ctx.assetPath)).Replace((char)92,'/')+"/Audio/";
            AudioClip Audio(string key)
            {
                string path=folder+key+".wav";
                ctx.DependsOnSourceAsset(path);
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if(!clip)throw new InvalidDataException("Brak nagrania "+path);
                return clip;
            }
            string tag=sedan?"Sedan":"H4";
            engine.start=Audio(tag+"Start");engine.stop=Audio(tag+"Stop");
            engine.idle=Audio(tag+"Idle");engine.middle=Audio(tag+"Mid");engine.high=Audio(tag+"High");
            if(!sedan)
            {
                engine.revLow=Audio("H4RevLow");engine.rev=Audio("H4Rev");
                engine.hydraulic=Audio("Hydraulic");engine.doorOpen=Audio("DoorOpen");engine.doorClose=Audio("DoorClose");
            }
            var shader=Shader.Find("Sprites/Default");
            if(!shader)throw new InvalidDataException("Brak shadera Sprites/Default");
            var tex=new Texture2D(64,64,TextureFormat.RGBA32,true);
            tex.name="BRAXHORN • spaliny";tex.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f;
                float falloff=Mathf.Max(0,1-dx*dx-dy*dy);
                float turb=.49f+.89f*Mathf.PerlinNoise(x*.156f,y*.156f);
                tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(falloff*falloff*turb)));
            }
            tex.Apply(true,true);ctx.AddObjectToAsset("PlumeMap",tex);
            var mist=new Material(shader){name="H4 • spaliny",mainTexture=tex};
            ctx.AddObjectToAsset("Plume",mist);engine.exhaustMaterial=mist;
        }
        public override void OnImportAsset(AssetImportContext ctx)
        {
            GameObject root=null;
            try
            {
                using(var bin=new BinaryReader(File.OpenRead(ctx.assetPath)))
                {
                    if(Encoding.ASCII.GetString(bin.ReadBytes(4))!="BH41")throw new InvalidDataException("Wersja H4");
                    int nm=bin.ReadByte();bool isProbe=bin.ReadByte()!=0;int count=bin.ReadByte();
                    root=new GameObject(isProbe?"BRAXHORN Sedan":"BRAXHORN H4");
                    root.transform.localScale=Vector3.one*H4Rig.K;
                    var material=ReadMat(ctx,bin,nm);
                    var glass=Glass(ctx,material.shader);
                    var sets=new List<Renderer>[] {new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
                    for(int i=0;i<count;i++)
                    {
                        string id=Encoding.ASCII.GetString(bin.ReadBytes(bin.ReadByte()));
                        bool pane=id.EndsWith("Glass",StringComparison.Ordinal);
                        var pivot=new GameObject(id).transform;bool wing=pane&&id.StartsWith("Door",StringComparison.Ordinal);
                        var parent=wing?root.transform.Find(id.Substring(0,5)):root.transform;
                        if(!parent)throw new InvalidDataException("Brak zawiasu "+id);
                        pivot.SetParent(parent,false);
                        float px=bin.ReadSingle(),pz=bin.ReadSingle(),py=bin.ReadSingle();
                        float tx=bin.ReadSingle(),tz=bin.ReadSingle(),ty=bin.ReadSingle();
                        pivot.localPosition=new Vector3(px,py,pz);
                        pivot.localRotation=Quaternion.Euler(-tx*Mathf.Rad2Deg,-ty*Mathf.Rad2Deg,-tz*Mathf.Rad2Deg);
                        if(id=="DoorL"||id=="DoorR")
                        {
                            float side=id=="DoorL"?-1:1;
                            Body(pivot.gameObject,new Vector3(-side*.076f,.25f,-.803f),new Vector3(.238f,1.854f,1.555f));
                            Body(pivot.gameObject,new Vector3(side*.207f,.581f,-.125f),new Vector3(.231f,.801f,.209f));
                        }
                        for(int j=0;j<3;j++)
                        {
                            string key=id+"_LOD"+j;
                            var mesh=ReadMesh(bin,key,pane);ctx.AddObjectToAsset(key,mesh);
                            var go=new GameObject(key);go.transform.SetParent(pivot,false);
                            go.AddComponent<MeshFilter>().sharedMesh=mesh;
                            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=pane?glass:material;
                            if(pane)
                            {
                                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                                renderer.receiveShadows=false;
                            }
                            sets[j].Add(renderer);
                        }
                    }
                    var group=root.AddComponent<LODGroup>();
                    group.SetLODs(new[]{new LOD(.17f,sets[0].ToArray()),new LOD(.053f,sets[1].ToArray()),new LOD(.00001f,sets[2].ToArray())});
                    group.localReferencePoint=isProbe?new Vector3(0,.74f,0):new Vector3(0,1.98f,0);
                    group.size=isProbe?4.8f:10.1f;
                    var rb=root.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
                    if(isProbe)
                    {
                        Body(root,new Vector3(0,.76f,0),new Vector3(1.94f,1.50f,4.76f));
                        var car=root.AddComponent<H4Cargo>();car.roof=1.5f;
                    }
                    else
                    {
                        Body(root,new Vector3(0,.57f,0),new Vector3(2.51f,.98f,8.76f));
                        Body(root,new Vector3(0,1.092f,3.286f),new Vector3(2.32f,.16f,1.923f));
                        Body(root,new Vector3(0,2.051f,2.384f),new Vector3(2.31f,1.88f,.146f));
                        Body(root,new Vector3(0,2.034f,4.158f),new Vector3(2.24f,1.826f,.281f));
                        Body(root,new Vector3(0,3.01f,3.186f),new Vector3(2.37f,.201f,1.792f));
                        Body(root,new Vector3(0,1.77f,1.84f),new Vector3(.84f,1.42f,.83f));
                        var rig=root.AddComponent<H4Rig>();
                        rig.operatorSeat=new GameObject("Fotel_Kierowcy").transform;
                        rig.operatorSeat.SetParent(root.transform,false);rig.operatorSeat.localPosition=new Vector3(-.566f,1.58f,3.153f);
                        root.AddComponent<H4Service>();
                    }
                    Motor(ctx,root,isProbe);
                    ctx.AddObjectToAsset("root",root);ctx.SetMainObject(root);
                }
            }
            catch(Exception e)
            {
                if(root)UnityEngine.Object.DestroyImmediate(root);
                ctx.LogImportError("H4 • "+e.Message);
            }
        }
    }
}

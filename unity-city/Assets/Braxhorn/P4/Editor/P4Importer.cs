using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
namespace Braxhorn.P4.Editor
{
    // Geometry packed at 1/6000 m, shared material palette and three mesh levels.
    [ScriptedImporter(1,"bxp4")]
    public sealed class P4Importer : ScriptedImporter
    {
        static Texture2D Atlas(AssetImportContext ctx,string label,Color[] palette,bool linear)
        {
            var tex=new Texture2D(palette.Length,1,TextureFormat.RGBA32,false,linear);
            tex.name=label;tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Point;
            tex.SetPixels(palette);tex.Apply(false,true);ctx.AddObjectToAsset(label,tex);return tex;
        }
        static Material ReadMat(AssetImportContext ctx,BinaryReader bin,int count)
        {
            Color[] color=new Color[64],gloss=new Color[64],lit=new Color[64];
            for(int i=0;i<count;i++)
            {
                color[i]=new Color(bin.ReadByte()/255f,bin.ReadByte()/255f,bin.ReadByte()/255f,1);
                gloss[i]=new Color(bin.ReadByte()/255f,0,0,bin.ReadByte()/255f);
                lit[i]=color[i]*Mathf.Sqrt(bin.ReadByte()/160f);
            }
            var shader=Shader.Find("Standard");
            if(!shader)throw new InvalidDataException("Brak shadera Standard");
            var mat=new Material(shader){name="P4 • lakier i metal",enableInstancing=true};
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
            var mat=new Material(shader){name="P4 • szkło laminowane",enableInstancing=true};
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
                normals[i]=new Vector3(x,y,z).normalized;uv[i]=new Vector2((bin.ReadByte()+.5f)/64f,.5f);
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

        static Material Signal(AssetImportContext ctx,Shader shader,string id,Color c)
        {
            var mat=new Material(shader){name="P4 "+id,enableInstancing=true};
            mat.color=c;mat.SetFloat("_Glossiness",.84f);
            mat.SetColor("_EmissionColor",c*.06f);mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            ctx.AddObjectToAsset("Lens_"+id,mat);return mat;
        }
        public override void OnImportAsset(AssetImportContext ctx)
        {
            GameObject root=null;
            try
            {
                using(var bin=new BinaryReader(File.OpenRead(ctx.assetPath)))
                {
                    if(Encoding.ASCII.GetString(bin.ReadBytes(4))!="BP41")throw new InvalidDataException("Wersja P4");
                    int nm=bin.ReadByte();bin.ReadByte();int count=bin.ReadByte();
                    if(nm<1||nm>64||count!=29)throw new InvalidDataException("Paleta lub części");
                    root=new GameObject("BRAXHORN P4 - M 214");
                    var material=ReadMat(ctx,bin,nm);var glass=Glass(ctx,material.shader);
                    var blue=Signal(ctx,material.shader,"Blue",new Color(.024f,.21f,.98f));
                    var red=Signal(ctx,material.shader,"Red",new Color(.89f,.02f,.04f));
                    var orange=Signal(ctx,material.shader,"Amber",new Color(.97f,.38f,.016f));
                    var sets=new List<Renderer>[] {new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
                    var a=new List<Renderer>();var b=new List<Renderer>();
                    var amber=new List<Renderer>();var brake=new List<Renderer>();
                    for(int i=0;i<count;i++)
                    {
                        string id=Encoding.ASCII.GetString(bin.ReadBytes(bin.ReadByte()));
                        bool pane=id.EndsWith("Glass",StringComparison.Ordinal);
                        bool door=id.StartsWith("Door",StringComparison.Ordinal);
                        bool child=door&&id.Length>6;
                        var tr=new GameObject(id).transform;
                        var parent=child?root.transform.Find(id.Substring(0,6)):root.transform;
                        if(!parent)throw new InvalidDataException("Brak zawiasu "+id);
                        tr.SetParent(parent,false);
                        float x=bin.ReadSingle(),z=bin.ReadSingle(),y=bin.ReadSingle();
                        for(int k=0;k<3;k++)bin.ReadSingle();
                        tr.localPosition=child?Vector3.zero:new Vector3(x,y,z);
                        if(door&&!child)
                        {
                            float dir=id.EndsWith("L",StringComparison.Ordinal)?-1:1;
                            float length=id[4]=='F'?1.106f:.82f;
                            Body(tr.gameObject,new Vector3(-dir*.087f,-.044f,-length*.5f),new Vector3(.18f,.686f,length));
                            Body(tr.gameObject,new Vector3(-dir*.14f,.497f,id[4]=='F'?-.742f:-.407f),new Vector3(.09f,.394f,id[4]=='F'?.58f:.635f));
                        }
                        bool turn=id.EndsWith("LeftLED",StringComparison.Ordinal)||id.EndsWith("RightLED",StringComparison.Ordinal);
                        bool pod=id=="LampA"||id=="LampB";
                        for(int j=0;j<3;j++)
                        {
                            string key=id+"_LOD"+j;
                            var mesh=ReadMesh(bin,key,pane);ctx.AddObjectToAsset(key,mesh);
                            var go=new GameObject(key);go.transform.SetParent(tr,false);
                            go.AddComponent<MeshFilter>().sharedMesh=mesh;
                            var renderer=go.AddComponent<MeshRenderer>();
                            renderer.sharedMaterial=pane?glass:pod?blue:turn?orange:id=="StopLED"?red:material;
                            if(pane||turn||pod||id=="StopLED")
                            {
                                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                                renderer.receiveShadows=false;
                            }
                            if(id=="LampA")a.Add(renderer);
                            if(id=="LampB")b.Add(renderer);
                            if(turn)amber.Add(renderer);
                            if(id=="StopLED")brake.Add(renderer);
                            sets[j].Add(renderer);
                        }
                    }
                    if(bin.BaseStream.Position!=bin.BaseStream.Length || a.Count!=3 || b.Count!=3 || brake.Count!=3 || amber.Count!=12)
                        throw new InvalidDataException("Kanały lamp");
                    var group=root.AddComponent<LODGroup>();
                    group.SetLODs(new[]{new LOD(.245f,sets[0].ToArray()),new LOD(.081f,sets[1].ToArray()),new LOD(.00001f,sets[2].ToArray())});
                    group.localReferencePoint=new Vector3(0,.84f,0);group.size=4.94f;
                    var rb=root.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
                    Body(root,new Vector3(0,.236f,0),new Vector3(1.79f,.171f,4.473f));
                    Body(root,new Vector3(0,.56f,1.687f),new Vector3(1.815f,.501f,1.435f));
                    Body(root,new Vector3(0,.567f,-1.676f),new Vector3(1.811f,.628f,1.389f));
                    Body(root,new Vector3(0,1.439f,-.432f),new Vector3(1.387f,.078f,1.372f));
                    Body(root,new Vector3(0,1.583f,-.182f),new Vector3(1.221f,.182f,.229f));
                    var m=root.AddComponent<P4Patrol>();
                    m.flashesLeft=a.ToArray();m.flashesRight=b.ToArray();m.amber=amber.ToArray();m.stops=brake.ToArray();
                    m.doors=new Transform[4];m.wheels=new Transform[4];
                    string[] suffix={"FL","FR","RL","RR"};
                    for(int i=0;i<4;i++)
                    {
                        m.doors[i]=root.transform.Find("Door"+suffix[i]);m.wheels[i]=root.transform.Find("Wheel"+suffix[i]);
                        if(!m.doors[i]||!m.wheels[i])throw new InvalidDataException("Koło lub drzwi "+suffix[i]);
                        var seat=new GameObject("Seat"+suffix[i]).transform;seat.SetParent(root.transform,false);
                        seat.localPosition=new Vector3((i%2==0?-1:1)*.402f,.557f,i<2?.07f:-.728f);
                        Body(root,m.wheels[i].localPosition,new Vector3(.208f,.618f,.605f));
                    }
                    var folder=Path.GetDirectoryName(ctx.assetPath).Replace((char)92,'/')+"/";
                    AudioClip Clip(string key)
                    {
                        string path=folder+key+".wav";
                        ctx.DependsOnSourceAsset(path);
                        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                        if(!clip)throw new InvalidDataException(path);
                        return clip;
                    }
                    m.wail=Clip("Sygnal1");m.yelp=Clip("Sygnal2");
                    m.unlatch=Clip("DoorOpen");m.latch=Clip("DoorClose");
                    ctx.AddObjectToAsset("root",root);ctx.SetMainObject(root);
                }
            }
            catch(Exception e)
            {
                if(root)UnityEngine.Object.DestroyImmediate(root);
                ctx.LogImportError("P4 • "+e.Message);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;

// Editor only. Each prototype is saved once. Neither the source archive nor the import code
// is required by the Android player. Poses are in metres relative to the finished floor.
public static partial class BraxChampionsE1
{
    const string E1Source = "unity-tools/mistrzowie/e1_blender/E1Fala.bytes";
    const string FalaFolder = Folder + "/Fala";

    static string NameFrom(BinaryReader r)
    {
        int size = r.ReadUInt16();
        if (size > 1024) throw new InvalidDataException("E1: invalid part name");
        return Encoding.UTF8.GetString(r.ReadBytes(size));
    }

    static Material ReadSurface(BinaryReader r, int id)
    {
        string kind = NameFrom(r);
        float red = r.ReadSingle(), green = r.ReadSingle(), blue = r.ReadSingle(), alpha = r.ReadSingle();
        float roughness = r.ReadSingle(), metallic = r.ReadSingle(), power = r.ReadSingle();
        string key = "fala_" + id;
        Material mat;
        switch (kind)
        {
            case "Oak": mat = Tex(key,"oak_wood_planks",2.2f,new Color(1.46f,1.63f,1.8f)); break;
            case "Maple": mat = Tex(key,"laminate_floor_02",1f,new Color(1.40f,1.60f,1.92f)); break;
            case "Cloth": mat = Tex(key,"poly_wool_herringbone",.35f,new Color(1.44f,1.44f,1.44f)); break;
            case "Stone": mat = BraxChampionsFoundation.LibraryMarbleWhite("e1_"+key,Color.white,2.6f); break;
            default:
                if (kind=="Metal") { metallic=.76f; roughness=.24f; }
                if (kind=="Satin") { metallic=.27f; roughness=.31f; }
                if (kind=="Matte") { metallic=.05f; roughness=.65f; }
                Color? emission = null;
                if (power>.3f) emission = new Color(Mathf.Sqrt(power*red),Mathf.Sqrt(power*green),Mathf.Sqrt(power*blue));
                mat = S(key,new Color(1f,1f,1f,alpha),roughness,metallic,emission,alpha<.99f);
                if (kind=="Leaf") mat.SetFloat("_Cull",0f);
                break;
        }
        mat.SetFloat("_VertexTint",1f);
        mat.enableInstancing = true;
        return Inside(mat,.88f);
    }

    static Vector3 ReadVector(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Mesh ReadPart(BinaryReader r, string key, float[] linear)
    {
        int nv=r.ReadUInt16(), ni=r.ReadInt32();
        if (nv<3 || nv>65000 || ni<3 || ni%3!=0 || ni>900000)
            throw new InvalidDataException("E1: invalid mesh size "+key);
        var vertices=new Vector3[nv];
        var normals=new Vector3[nv];
        var colours=new Color[nv];
        var uv=new Vector2[nv];
        for (int i=0;i<nv;i++)
        {
            var p=new Vector3(r.ReadInt32(),r.ReadInt32(),r.ReadInt32())*.00005f;
            var n=new Vector3(r.ReadSByte(),r.ReadSByte(),r.ReadSByte()).normalized;
            vertices[i]=p*K;
            normals[i]=n;
            colours[i]=new Color(linear[r.ReadByte()],linear[r.ReadByte()],linear[r.ReadByte()]);
            uv[i]=Mathf.Abs(n.y)>.65f ? new Vector2(p.x,p.z) :
                Mathf.Abs(n.x)>.65f ? new Vector2(p.z,p.y) : new Vector2(p.x,p.y);
        }
        var triangles=new int[ni];
        for(int i=0;i<ni;i++)
        {
            triangles[i]=r.ReadUInt16();
            if(triangles[i]>=nv) throw new InvalidDataException("E1: invalid index "+key);
        }
        var mesh=new Mesh { name=key, vertices=vertices, normals=normals, colors=colours, uv=uv, triangles=triangles };
        mesh.RecalculateUVDistributionMetrics();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
#if UNITY_EDITOR
        MeshUtility.SetMeshCompression(mesh,ModelImporterMeshCompression.Low);
        mesh.colors32=Array.ConvertAll(colours, c => (Color32)c);
#endif
        string path=FalaFolder+"/"+key+".asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!saved) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
        EditorUtility.CopySerialized(mesh,saved);
        UnityEngine.Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(saved);
        return saved;
    }

    static void ReadPrototype(BinaryReader r, string code, string id, Material[] surfaces, float[] linear)
    {
        // Podzial classifies direct children by prefix and by their individual bounds.
        // Keep the outer walls of zone 01B visible without pinning the shoe and ball racks.
        string name=NameFrom(r);
        bool shell=code=="10" || (code=="01B" && name=="S01B");
        bool site=code=="10B" || code=="10C";
        string prefix=shell?"E1 shell | ":site?"E1 site | ":"E1 interior | ";
        var group=Group(root,prefix+"Fala "+code+" "+name);
        group.localPosition=Vector3.up*(FFL*K);
        int count=r.ReadUInt16();
        if(count<1 || count>500) throw new InvalidDataException("E1: invalid instance count "+id);
        var nodes=new Transform[count];
        var detail=new Transform[count,3];
        for(int j=0;j<count;j++)
        {
            var node=nodes[j]=Group(group,NameFrom(r));
            node.localPosition=ReadVector(r)*K;
            node.localScale=Vector3.one*r.ReadSingle();
            node.localRotation=Quaternion.LookRotation(ReadVector(r),ReadVector(r));
        }
        int parts=r.ReadUInt16();
        for(int i=0;i<parts;i++)
        {
            int level=r.ReadByte(), paint=r.ReadByte();
            var mesh=ReadPart(r,id+"_"+i,linear);
            Material mat=surfaces[paint];
            for(int j=0;j<count;j++)
            {
                if(!detail[j,level]) detail[j,level]=Group(nodes[j],"E1 detal "+level);
                var part=Group(detail[j,level],mesh.name);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var mr=part.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial=mat;
                mr.shadowCastingMode=level==0 && mat.renderQueue<3000 ?
                    UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows=mat.renderQueue<3000;
                GameObjectUtility.SetStaticEditorFlags(part.gameObject,StaticEditorFlags.OccludeeStatic);
            }
        }
        // Permanent shell, medium fittings and small details. A renderer belongs to only one LODGroup.
        for(int j=0;j<count;j++) for(int l=1;l<=2;l++)
        {
            var t=detail[j,l];
            if(!t) continue;
            var lod=t.gameObject.AddComponent<LODGroup>();
            var renderers=t.GetComponentsInChildren<Renderer>(true);
            lod.SetLODs(new[]{new LOD(l==1?.025f:.06f,renderers)});
            lod.RecalculateBounds();
#if UNITY_EDITOR
            // World-space thresholds from the room centre. Tiny parts never disappear close to the player.
            lod.size=(l==1?2.6f:1.85f)*K/Mathf.Max(.01f,t.lossyScale.x);
#endif
        }
    }

    // Verify the export before writing into shared Unity mesh or material assets.
    static byte[] ReadE1Source()
    {
        string path=File.Exists(E1Source)?E1Source:"../"+E1Source;
        var data=File.ReadAllBytes(path);
        const string fingerprint="29012a54038e32c7632f58aa9e8edb6bc61768c4b06f4b15e43c57e436405c46";
        using(var digest=System.Security.Cryptography.SHA256.Create())
        {
            string actual=BitConverter.ToString(digest.ComputeHash(data)).Replace("-","");
            if(!string.Equals(actual,fingerprint,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("E1: damaged or mismatched Blender export");
        }
        return data;
    }

    static void InstallBlender(byte[] data)
    {
        BraxChampionsMeshBatch.Folder(FalaFolder);
        using(var stream=new MemoryStream(data,false))
        using(var zip=new GZipStream(stream,CompressionMode.Decompress))
        using(var r=new BinaryReader(zip))
        {
            if(Encoding.ASCII.GetString(r.ReadBytes(4))!="E1F2") throw new InvalidDataException("E1: format");
            var surfaces=new Material[r.ReadByte()];
            for(int i=0;i<surfaces.Length;i++) surfaces[i]=ReadSurface(r,i);
            var linear=new float[256];
            for(int i=0;i<256;i++) linear[i]=Mathf.Pow(i/255f,2.2f);
            var expected=new HashSet<string>{"01","01B","02","03","04M","05","06","07","08","10","10B","10C"};
            int zones=r.ReadUInt16();
            for(int z=0;z<zones;z++)
            {
                string code=NameFrom(r);
                if(!expected.Remove(code)) throw new InvalidDataException("E1: unexpected zone "+code);
                int groups=r.ReadUInt16();
                if(groups==0) throw new InvalidDataException("E1: empty zone "+code);
                for(int i=0;i<groups;i++) ReadPrototype(r,code,"E1_"+code+"_"+i,surfaces,linear);
            }
            if(expected.Count!=0 || Encoding.ASCII.GetString(r.ReadBytes(4))!="END!" || zip.ReadByte()!=-1)
                throw new InvalidDataException("E1: incomplete Blender source");
        }
    }
}

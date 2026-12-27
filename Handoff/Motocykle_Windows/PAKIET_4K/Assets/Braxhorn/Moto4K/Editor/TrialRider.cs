using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Braxhorn.Moto4K.EditorTools
{
    // Geometry from the same fitted suit as the preview. Two weights per vertex.
    internal static class TrialRider
    {
        static Vector3 Read(BinaryReader b) => new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
        internal static void Attach(Transform root, Transform fork, string id, string output, Shader shader)
        {
            string src=Finish4K.Base+"Editor/Riders/"+id+".bytes";
            if(!fork||!File.Exists(src)) throw new InvalidDataException(src);
            using var stream=File.OpenRead(src);
            using var b=new BinaryReader(new GZipStream(stream,CompressionMode.Decompress));
            if(b.ReadUInt32()!=0x31524D42)throw new InvalidDataException(src);
            int m=b.ReadInt32(),n=b.ReadInt32();
            if(m!=9||n<1||n>65535)throw new InvalidDataException(src);
            var pts=new Vector3[n];var normals=new Vector3[n];var weights=new BoneWeight[n];
            for(int i=0;i<n;i++)
            {
                pts[i]=Read(b);normals[i]=Read(b);
                float w=b.ReadSingle();
                if(!(w>=0&&w<=1))throw new InvalidDataException("Wagi rąk "+id);
                weights[i]=w>.5f ? new BoneWeight{boneIndex0=1,boneIndex1=0,weight0=w,weight1=1-w}
                    :new BoneWeight{boneIndex0=0,boneIndex1=1,weight0=1-w,weight1=w};
            }
            var mount=new GameObject("Rider_"+id);
            mount.transform.SetParent(root,false);
            var mesh=new Mesh{name="Suit_"+id,vertices=pts,normals=normals,subMeshCount=m};
            mesh.bindposes=new[]{root.worldToLocalMatrix*mount.transform.localToWorldMatrix,
                fork.worldToLocalMatrix*mount.transform.localToWorldMatrix};
            mesh.boneWeights=weights;
            var mats=new Material[m];
            for(int j=0;j<m;j++)
            {
                var albedo=Read(b);
                float metal=b.ReadSingle(), rough=b.ReadSingle();
                b.ReadSingle();float coat=b.ReadSingle();
                int count=b.ReadInt32();
                if(count<=0||count%3!=0||count>400000)throw new InvalidDataException(src);
                var idx=new int[count];
                for(int k=0;k<count;k+=3)
                {
                    idx[k]=b.ReadUInt16();idx[k+2]=b.ReadUInt16();idx[k+1]=b.ReadUInt16();
                    if(idx[k]>=n||idx[k+1]>=n||idx[k+2]>=n)throw new InvalidDataException(src);
                }
                mesh.SetTriangles(idx,j,false);
                var mat=new Material(shader){name=id+"_Suit_"+j};
                mat.SetColor("_BaseColor",new Color(albedo.x,albedo.y,albedo.z));
                mat.SetFloat("_Metallic",metal);mat.SetFloat("_Smoothness",1-rough);
                mat.SetFloat("_Cull",(float)CullMode.Off);
                if(mat.HasProperty("_ClearCoatMask")&&coat>0)
                {
                    mat.SetFloat("_ClearCoatMask",coat);mat.EnableKeyword("_CLEARCOAT");
                    if(mat.HasProperty("_ClearCoatSmoothness"))mat.SetFloat("_ClearCoatSmoothness",.87f);
                }
                mats[j]=mat;
                AssetDatabase.CreateAsset(mat,output+"/"+mat.name+".mat");
            }
            if(b.BaseStream.ReadByte()!=-1)throw new InvalidDataException(src);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,output+"/"+mesh.name+".asset");
            var r=mount.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=mesh;r.rootBone=root;
            r.bones=new[]{root,fork};r.sharedMaterials=mats;r.quality=SkinQuality.Bone2;
            var volume=mesh.bounds;volume.Expand(.49f);r.localBounds=volume;
            r.shadowCastingMode=ShadowCastingMode.TwoSided;
        }
    }
}

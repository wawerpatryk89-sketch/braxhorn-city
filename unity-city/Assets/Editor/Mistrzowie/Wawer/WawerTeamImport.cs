using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Braxhorn.Wawer;

internal static class WawerTeamImport
{
    const string Source = "Assets/Editor/Mistrzowie/Wawer/";
    const string Runtime = "Assets/Mistrzowie/Wawer/";
    [Serializable] sealed class Cast { public WawerTeam.Actor[] team; }

    static T Asset<T>(string file) where T : UnityEngine.Object
    {
        var obj = AssetDatabase.LoadAssetAtPath<T>(file);
        if (!obj) throw new InvalidDataException(file);
        return obj;
    }
    static Vector4 Four(BinaryReader r)
    {
        return new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }
    static Vector3 Three(BinaryReader r)
    {
        return new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }

    static Mesh Geometry(BinaryReader reader, int nv, int nf, string name)
    {
        if (nv < 1 || nv >= 65000 || nf < 1 || nf > 65000) throw new InvalidDataException(name);
        var pos = new Vector3[nv];
        var norm = new Vector3[nv];
        var uv = new List<Vector4>(nv);
        var weights = new List<Vector4>(nv);
        var bones = new List<Vector4>(nv);
        var jaw = new List<Vector3>(nv);
        var lips = new List<Vector3>(nv);
        var area = new List<Vector4>(nv);
        var extra = new List<Vector2>(nv);
        for (int j = 0; j < nv; ++j)
        {
            pos[j] = Three(reader);
            norm[j] = Three(reader);
            weights.Add(Four(reader));
            bones.Add(Four(reader));
            jaw.Add(Three(reader));
            lips.Add(Three(reader));
            area.Add(Four(reader));
            extra.Add(new Vector2(reader.ReadSingle(), reader.ReadSingle()));
            uv.Add(Four(reader));
        }
        var indices = new int[3 * nf];
        for (int j = 0; j < indices.Length; ++j)
        {
            indices[j] = reader.ReadInt32();
            if (indices[j] < 0 || indices[j] >= nv) throw new InvalidDataException(name);
        }
        var mesh = new Mesh {name = name, vertices = pos, normals = norm};
        mesh.SetUVs(0, uv);
        mesh.SetUVs(1, weights);
        mesh.SetUVs(2, bones);
        mesh.SetUVs(3, jaw);
        mesh.SetUVs(4, lips);
        mesh.SetUVs(5, area);
        mesh.SetUVs(6, extra);
        mesh.triangles = indices;
        mesh.bounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(3, 3, 3));
        return mesh;
    }

    public static void Install(Transform group, string folder)
    {
        var roster = JsonUtility.FromJson<Cast>(File.ReadAllText(Source + "TeamV15.json")).team;
        var shader = Asset<Shader>(Runtime + "WawerTeam.shader");
        if (roster.Length != 7 || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Obsada V15");
        var holder = new GameObject("Wawer | obsada");
        holder.transform.SetParent(group, false);
        for (int i = 0; i < roster.Length; ++i)
        {
            var a = roster[i];
            var obj = new GameObject(a.person + " | " + a.role);
            obj.transform.SetParent(holder.transform, false);
            obj.transform.localPosition = a.at;
            // The baked poses already face their service desk. Cancel K for the metre-sized actor mesh only.
            obj.transform.localScale = Vector3.one * (1.80f / 2.33f);
            string dest = folder + "/Team" + i;
            using (var r = new BinaryReader(File.OpenRead(Source + "Zespol/Team" + i + ".bytes")))
            {
                if (r.ReadUInt32() != 0x35315757 || r.ReadInt32() != i) throw new InvalidDataException(a.person);
                int nv = r.ReadInt32(), nf = r.ReadInt32();
                a.frames = r.ReadInt32();
                a.askFrame = r.ReadInt32();
                a.replyFrame = r.ReadInt32();
                if (a.frames < 1 || a.frames > 480 || a.askFrame < 0 || a.replyFrame <= a.askFrame || a.replyFrame >= a.frames)
                    throw new InvalidDataException(a.person);
                var mesh = Geometry(r, nv, nf, "Wawer_" + a.person);
                AssetDatabase.CreateAsset(mesh, dest + ".asset");
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                int size = (a.frames + WawerTeam.IdleFrames) * WawerTeam.Stride * 4;
                var data = r.ReadBytes(size);
                if (data.Length != size || r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException(a.person);
                File.WriteAllBytes(dest + ".bytes", data);
                AssetDatabase.ImportAsset(dest + ".bytes", ImportAssetOptions.ForceSynchronousImport);
                a.motion = Asset<TextAsset>(dest + ".bytes");
            }
            var material = new Material(shader);
            material.SetTexture("_MainTex", Asset<Texture2D>(Runtime + "Zespol/T" + i + ".png"));
            material.SetTexture("_Mimic", Asset<Texture2D>(Runtime + "Zespol/F" + i + ".png"));
            material.SetFloat("_Person", i);
            AssetDatabase.CreateAsset(material, dest + ".mat");
            a.body = obj.AddComponent<MeshRenderer>();
            a.body.sharedMaterial = material;
            a.body.shadowCastingMode = ShadowCastingMode.Off;
            a.ask = Asset<AudioClip>(Runtime + "Zespol/Q" + i + ".wav");
            a.reply = Asset<AudioClip>(Runtime + "Zespol/A" + i + ".wav");
            a.voice = obj.AddComponent<AudioSource>();
            a.voice.playOnAwake = false;
            a.voice.spatialBlend = .75f;
            a.voice.minDistance = 3;
            a.voice.maxDistance = 8;
            a.voice.dopplerLevel = 0;
            var collision = obj.AddComponent<CapsuleCollider>();
            collision.height = 2.15f;
            collision.radius = .27f;
            collision.center = new Vector3(0, 1.075f, 0);
        }
        holder.AddComponent<WawerTeam>().team = roster;
    }
}

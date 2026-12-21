using System;
using System.IO;
using System.Linq;
using Braxhorn.Fauna;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Travel = Braxhorn.Fauna.FaunaRoute.Travel;

// Konary i liście z Po_drzewach.blend. Położenia łap w metrach z tej samej sceny.
public static class BraxDebyMM
{
    const string Dir = "Assets/Braxhorn/DebyMM/";
    const string FBX = Dir+"RedSquirrel.fbx";
    const string Name = "Fauna | Wiewiorka";
    static float K => BraxClaudeOsiedle.K;

    public static void Postaw(Transform rig, Transform widz)
    {
        var stary = rig.Find(Name);
        if (stary && stary.GetComponentInChildren<FaunaRoute>(true) is FaunaRoute f && f.Ready) return;
        var importer = (ModelImporter)AssetImporter.GetAtPath(FBX);
        if (!importer) throw new InvalidDataException(FBX);
        if (!importer.importAnimation || importer.animationType != ModelImporterAnimationType.Generic ||
            importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel || importer.optimizeGameObjects ||
            importer.animationCompression != ModelImporterAnimationCompression.Off)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.SaveAndReimport();
        }
        var clips = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<AnimationClip>()
            .Where(c=>!c.legacy && c.length>0 && !c.name.StartsWith("__preview__")).ToArray();
        AnimationClip Clip(string key) => clips.Single(c=>c.name.EndsWith(key,StringComparison.OrdinalIgnoreCase));
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"textures/Sciurus_vulgaris_Albedo.png");
        var shader = Shader.Find("Standard");
        var deby = AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Deby.glb");
        var zwierze = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
        if (!shader || !atlas || !deby || !zwierze) throw new InvalidDataException("Wiewiórka | model, atlas lub dęby");
        var root = new GameObject(Name).transform;
        root.SetParent(rig,false);
        var p = new Vector3(181f,.16f,-152.5f)*K;
        p.y = BraxFaunaBuild.Powierzchnia(p,p.y,.4f*K) + 1.89f*K;
        root.position = p;
        root.localScale = Vector3.one*K;
        var park = Object.Instantiate(deby,root,false);
        park.name = "Dęby";
        foreach (var x in new[]{.55f,-1.19f})
        {
            var trunk = park.AddComponent<CapsuleCollider>();
            trunk.center = new Vector3(x,-.52f,0);
            trunk.height = 2.76f; trunk.radius = .128f;
        }
        FaunaRoute.Stop Point(string id, float x,float y,float z,Travel tryb,float pause)
        {
            var t = new GameObject(id).transform;
            t.SetParent(root,false);
            t.localPosition = new Vector3(-x,z,-y);
            if (tryb == Travel.Climb) t.up = new Vector3(x<0 ? -.605f : .61f,0,.796f);
            return new FaunaRoute.Stop {point=t,next=tryb,pause=pause};
        }
        var trasa = new[] {
            Point("Pień A",-.478f,-.095f,-1.48f,Travel.Climb,.55f),
            Point("Kora A",-.478f,-.095f,-.128f,Travel.Climb,0f),
            Point("Rozwidlenie A",-.443f,-.107f,-.004f,Travel.Move,.15f),
            Point("Konar A",-.231f,0,.001f,Travel.Move,0),
            Point("Wybicie",-.019f,0,.004f,Travel.Jump,.28f),
            Point("Lądowanie",.493f,0,.004f,Travel.Move,.17f),
            Point("Konar B",.823f,0,.001f,Travel.Move,1.9f),
            Point("Rozwidlenie B",1.105f,-.093f,0,Travel.Climb,.2f),
            Point("Pień B",1.105f,-.093f,-1.43f,Travel.Move,.75f)
        };
        var actor = new GameObject("Ruda").transform;
        actor.SetParent(root,false);
        actor.position = trasa[0].point.position;
        actor.rotation = Quaternion.LookRotation(Vector3.up,trasa[0].point.up);
        var pivot = new GameObject("Oś FBX").transform;
        pivot.SetParent(actor,false);
        var view = Object.Instantiate(zwierze,pivot,false);
        var bones = view.GetComponentsInChildren<Transform>(true);
        foreach (var t in bones) t.gameObject.isStatic=false;
        var axis = pivot.InverseTransformDirection(bones.Single(t=>t.name=="Head").position -
                        bones.Single(t=>t.name=="Pelvis").position);
        pivot.localRotation = Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(axis,Vector3.up)));
        var animator = view.GetComponent<Animator>();
        if (!animator) animator = view.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var skin = view.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single();
        var mats = skin.sharedMaterials;
        for (int i=0; i<mats.Length; i++)
        {
            var m = new Material(shader) { mainTexture=atlas };
            m.SetFloat("_Glossiness",mats[i] && mats[i].name.ToLowerInvariant().Contains("gloss") ? .82f : .24f);
            string path = BraxZapisAssetu.Utworz(m,"Assets/PlayableGenerated/Mistrzowie/Fauna/Ruda"+i+".mat");
            mats[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
        }
        skin.sharedMaterials=mats;
        var ruch = actor.gameObject.AddComponent<FaunaRoute>();
        ruch.Configure(animator,Clip("Idle"),Clip("Run"),Clip("Climb"),Clip("Jump"),trasa);
        ruch.InWorld(widz,K);
        if (!ruch.Ready) throw new InvalidDataException("Wiewiórka | trasa");
        if (stary) Object.DestroyImmediate(stary.gameObject);
    }

    public static void Sprawdz(Scene scene)
    {
        var f=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<FaunaRoute>(true)).Single();
        if (!f.Ready || !f.isActiveAndEnabled || f.transform.parent.name!=Name ||
            !f.transform.parent.Find("Dęby") ||
            f.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single().sharedMaterials.Any(m=>!m || !m.mainTexture))
            throw new InvalidDataException("Wiewiórka | brak trasy, modelu lub atlasu po zapisie");
    }
}

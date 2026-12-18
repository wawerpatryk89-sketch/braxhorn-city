using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

public static class BraxObozKuchnia
{
    const string Folder="Assets/Source/Rocketbox/";
    const string Chef=Folder+"Avatars/Chef_Female_01/";
    static Material Uniform(bool head)
    {
        string part=head?"head":"body",suffix=head?"_a":"";
        Texture2D Map(string name)
        {
            string path=Chef+"Textures/f110_"+part+"_"+name+suffix+".png";
            // The pinned source was downloaded and imported in #71, but its
            // restored artifact was not available as Texture2D. Repair the
            // importer before loading; never substitute or resize the pixels.
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer)throw new InvalidOperationException("Chef · brak importera mapy: "+path);
            bool normal=name=="normal";
            var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            bool changed=importer.textureShape!=TextureImporterShape.Texture2D ||
                importer.textureType!=type || importer.sRGBTexture==normal;
            importer.textureShape=TextureImporterShape.Texture2D;
            importer.textureType=type;importer.sRGBTexture=!normal;
            if(changed)importer.SaveAndReimport();
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!tex)throw new InvalidOperationException("Chef · nie zaimportowano mapy jako Texture2D: "+
                path+"; shape="+importer.textureShape+"; mainAsset="+
                AssetDatabase.LoadMainAssetAtPath(path)?.GetType().FullName);
            return tex;
        }
        var mat=BraxObozMaterials.Plain("chef-"+part,Color.white,.27f);
        mat.mainTexture=Map("color");
        mat.SetTexture("_BumpMap",Map("normal"));mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);
        return mat;
    }
    // Same Biped and clips as the estate. Keep local sway but consume forward
    // displacement only once, in the path controller. Original FBX stays intact.
    static AnimationClip Ruch(string nazwa, out float speed,float scale)
    {
        var src=AssetDatabase.LoadAllAssetsAtPath(Folder+"Animations/"+nazwa+".fbx")
            .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
        var dst=new AnimationClip{name=nazwa,legacy=true,frameRate=src.frameRate,wrapMode=WrapMode.Loop};
        float travel=0,len=Mathf.Max(.001f,src.length);
        foreach(var b in AnimationUtility.GetCurveBindings(src))
        {
            if(b.type!=typeof(Transform)||b.propertyName.StartsWith("m_LocalScale"))continue;
            string path=b.path.Replace("Bip02","Bip01");
            if(path.EndsWith("Nub")||path.Contains("Footsteps")||path.Contains("MotionExtraction"))continue;
            var c=AnimationUtility.GetEditorCurve(src,b);
            if(c==null||c.length==0)continue;
            if(path=="Bip01" && (b.propertyName=="m_LocalPosition.x"||b.propertyName=="m_LocalPosition.z"))
            {
                float d=c.Evaluate(len)-c.Evaluate(0);
                var keys=c.keys;
                for(int i=0;i<keys.Length;i++)
                {
                    keys[i].value-=d*keys[i].time/len;
                    keys[i].inTangent-=d/len;keys[i].outTangent-=d/len;
                }
                c.keys=keys;travel+=d*d;
            }
            AnimationUtility.SetEditorCurve(dst,EditorCurveBinding.FloatCurve(path,typeof(Transform),b.propertyName),c);
        }
        speed=Mathf.Sqrt(travel)*scale/len;
        dst.EnsureQuaternionContinuity();
        string file=BraxObozCharacters.Generated+"/chef-"+nazwa+".anim";
        var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
        if(!old){AssetDatabase.CreateAsset(dst,file);return dst;}
        EditorUtility.CopySerialized(dst,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(dst);return old;
    }
    // Punkty kucharki z rzeczywistej kuchenki w aneksie (rama sali, metry przed K): stanie przed blatem, taca na
    // wolnej połowie blatu (z dala od rusztu z garnkiem), środek aneksu, próg drzwi, pierwszy krok w sali.
    static Vector3[] PunktyAneksu(Transform room)
    {
        var blat=room.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Kuchenka z oryginalnym blatem — 0,90 m");
        if(!blat)return null;
        var cb=BraxObozPlacement.BoundsInFrame(room,blat.GetComponentsInChildren<Renderer>(true));
        if(cb.center.z<BraxObozServices.AneksZ.x||cb.center.x<BraxObozServices.AneksX.x||cb.center.x>BraxObozServices.AneksX.y)return null;
        var stol=blat.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.StartsWith("CookingTable.001_",StringComparison.Ordinal));
        var ruszt=blat.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.StartsWith("PortableStove_Grate_L_LP.001_",StringComparison.Ordinal));
        float wierzch=stol?BraxObozPlacement.BoundsInFrame(room,stol.GetComponentsInChildren<Renderer>(true)).max.y:.16f+.874f;
        float x=cb.center.x;
        if(ruszt)
        {
            float rx=BraxObozPlacement.BoundsInFrame(room,ruszt.GetComponentsInChildren<Renderer>(true)).center.x;
            x=cb.center.x-Mathf.Sign(rx-cb.center.x)*cb.extents.x*.5f;
        }
        float front=cb.min.z;
        var stoi=new Vector3(x,.16f,front-.47f);
        var taca=new Vector3(x,wierzch+.03f,front+.18f);
        float dx=BraxObozServices.DrzwiKuchniX;
        return new[]{stoi,taca,new Vector3(dx,.16f,Mathf.Min(stoi.z,BraxObozServices.AneksZ.x+.9f)),
            new Vector3(dx,.16f,3.75f),new Vector3(dx,.16f,3.09f)};
    }
    public static void Obsluga(Transform room,BraxObozPosilek meal)
    {
        if(meal.obsluga)return;
        AssetDatabase.ImportAsset(Chef+"Chef_Female_01.fbx",ImportAssetOptions.ForceSynchronousImport);
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(Chef+"Chef_Female_01.fbx");
        if(!src)throw new InvalidOperationException("Stołówka · brak Chef_Female_01");
        var root=new GameObject("Kucharka — obsługa stolików").transform;
        try
        {
        root.SetParent(room,false);root.localPosition=new Vector3(-2.14f,.16f,3.09f);
        var punktyAneksu=PunktyAneksu(room);
        if(punktyAneksu!=null)root.localPosition=punktyAneksu[0];
        var pod=Object.Instantiate(src,root,false);
        foreach(var anim in pod.GetComponentsInChildren<Animation>(true))Object.DestroyImmediate(anim);
        var smr=pod.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if(!smr)throw new InvalidOperationException("Stołówka · Chef_Female_01 nie ma oryginalnej skóry");
        smr.sharedMaterials=smr.sharedMaterials.Select(m=>Uniform(m.name.ToLowerInvariant().Contains("head"))).ToArray();
        var kosci=pod.GetComponentsInChildren<Transform>(true);
        Transform T(string key)=>kosci.First(t=>t.name=="Bip01 "+key);
        Transform[] Para(string key)=>new[]{T("L "+key),T("R "+key)};
        var f=T("L Toe0").position-T("L Foot").position+T("R Toe0").position-T("R Foot").position;
        f.y=0;
        pod.transform.rotation=Quaternion.AngleAxis(Vector3.SignedAngle(f,root.forward,Vector3.up),Vector3.up)*pod.transform.rotation;
        // Height includes the chef's hat. Measure the actual soles on the bind mesh.
        var baked=new Mesh();
        try
        {
            smr.BakeMesh(baked);
            float dol=baked.vertices.Min(v=>root.InverseTransformPoint(smr.transform.TransformPoint(v)).y);
            pod.transform.localPosition-=Vector3.up*dol;
        }
        finally{Object.DestroyImmediate(baked);}
        var ob=root.gameObject.AddComponent<BraxObozObsluga>();
        ob.sala=room;ob.model=pod.transform;ob.stol=meal;
        if(punktyAneksu!=null)
        {
            ob.aneks=true;ob.kuchnia=punktyAneksu[0];ob.podajnik=punktyAneksu[1];
            ob.wAneksie=punktyAneksu[2];ob.drzwiAneksu=punktyAneksu[3];ob.zaDrzwiami=punktyAneksu[4];
            Debug.Log("BRAXHORN_OBOZ_KUCHNIA aneks kuchnia="+ob.kuchnia+" taca="+ob.podajnik+" drzwi="+ob.drzwiAneksu);
        }
        else BraxBuildQuality.Warn("OBÓZ STOŁÓWKA: brak kuchenki w aneksie — kucharka przy dawnej wydawce");
        ob.grzbiet=T("Spine");ob.glowa=T("Head");
        ob.miednica=T("Pelvis");ob.uda=Para("Thigh");ob.kolana=Para("Calf");ob.stopy=Para("Foot");
        ob.bark=Para("UpperArm");ob.lokiec=Para("Forearm");ob.dlon=Para("Hand");ob.palec=Para("Finger2");
        float scale=Mathf.Abs(pod.transform.localScale.x);
        ob.postoj=Ruch("f_idle_neutral_01",out _,scale);
        ob.krok=Ruch("f_walk_neutral_01",out ob.metryNaSekunde,scale);
        if(ob.metryNaSekunde<.35f||ob.metryNaSekunde>2.3f)ob.metryNaSekunde=1.21f;
        meal.obsluga=ob;
        }
        catch
        {
            Object.DestroyImmediate(root.gameObject);
            throw;
        }
    }
}

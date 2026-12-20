using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class BraxBiuraMM127
{
    const string Folder="Assets/Braxhorn/BiuraMM127/";
    public static AudioClip Audio(string path)
    {
        var c=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (!c) throw new InvalidOperationException("Brak głosu "+path);
        return c;
    }
    public static BraxRozmowaMM127 Obsada(Transform parent, string path, string name, Vector3 local)
    {
        var model=BraxNabrzezeMM127.Model(path,parent);
        var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Single(x=>x.length>0 && !x.name.StartsWith("__preview__",StringComparison.Ordinal));
        foreach(var p in model.GetComponentsInChildren<Animation>(true)) { p.playAutomatically=false; p.enabled=false; }
        foreach(var p in model.GetComponentsInChildren<Animator>(true)) p.enabled=false;
        foreach(var t in model.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
        var source=new GameObject("Rozmowa | "+name);
        source.transform.SetParent(parent,false);
        source.transform.localPosition=local;
        var actor=source.AddComponent<BraxRozmowaMM127>();
        actor.imie=name; actor.model=model.gameObject; actor.ruch=clip;
        actor.glos=source.AddComponent<AudioSource>();
        actor.glos.playOnAwake=false; actor.glos.spatialBlend=1; actor.glos.minDistance=2;
        actor.glos.maxDistance=10; actor.glos.dopplerLevel=0; actor.glos.rolloffMode=AudioRolloffMode.Linear;
        Twarz(actor);
        return actor;
    }

    static void Twarz(BraxRozmowaMM127 a)
    {
        if (!a.model || !a.ruch || !a.glos ||
            !a.model.GetComponentsInChildren<SkinnedMeshRenderer>(true)
               .Any(r=>r.sharedMesh && r.sharedMesh.blendShapeCount>=37))
            throw new InvalidOperationException("Brak twarzy, klipu lub głosu "+a.imie);
    }

    static Transform Wstaw(Transform parent,string name,Vector3 position,float datum)
    {
        // Eksport zawiera współrzędne miasta. Przy podpięciu pod budynek zachowujemy pozycję świata.
        var site=new GameObject("WAWER MM127 | "+name).transform;
        var room=BraxNabrzezeMM127.Model(Folder+"Biuro"+name+".glb",site);
        var person=Obsada(site,Folder+"Agent"+name+".glb",name,position+Vector3.up*1.3f);
        person.biuro=true;
        person.powitanie=Audio(Folder+name+".wav");
        site.position=Vector3.up*datum;
        site.SetParent(parent,true);
        return room;
    }

    internal static void Plaza(Transform site,Transform original)
    {
        var room=Wstaw(site,"Monika",new Vector3(1042.88f,.2395f,-142.306f),0);
        // Zachowaj sterowanie obu skrzydeł, bryły kolizji i 15 istniejących foteli.
        foreach(var renderer in original.GetComponentsInChildren<MeshRenderer>(true))
        {
            bool door=false;
            for(var t=renderer.transform;t && t!=original;t=t.parent)
                if(t.name=="Door_L" || t.name=="Door_R") {door=true;break;}
            if(door) continue;
            var filter=renderer.GetComponent<MeshFilter>();
            Object.DestroyImmediate(renderer);
            if(filter) Object.DestroyImmediate(filter);
        }
        foreach(var f in room.GetComponentsInChildren<MeshFilter>())
            if(f.sharedMesh && (f.name.Contains("Skrzynie") || f.name.Contains("Stojak Moniki")))
                f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
        var photos=room.GetComponentsInChildren<Transform>(true).Count(t=>t.name.Contains("Poznaj Monikę") || t.name.Contains("Portret Moniki"));
        if(photos<3) throw new InvalidOperationException("Niekompletna galeria Moniki");
    }

    internal static void Tower(Transform inside,float datum)
    {
        var room=Wstaw(inside,"Ewa",new Vector3(774.078f,.233f,594.444f),datum);
        foreach(var f in room.GetComponentsInChildren<MeshFilter>())
            if(f.sharedMesh && (f.name.Contains("Recepcja") || f.name.Contains("Stół i sześć") ||
                f.name.Contains("Kawa i czytelnia") || f.name.Contains("Galeria")))
                f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
        // Sześć miejsc konferencyjnych z obiektów COL 6–11 w pliku wykonawcy.
        foreach(float x in new[]{772.378f,773.600f,774.822f})
        foreach(float z in new[]{602.753f,605.658f})
        {
            var t=new GameObject("T12 | fotel konferencyjny").transform;
            t.SetParent(inside,false);
            t.position=new Vector3(x,.233f+datum+.46f*BraxClaudeOsiedle.K,z);
            t.rotation=Quaternion.Euler(0,z<604f?0:180,0);
            var seat=t.gameObject.AddComponent<BraxSeat>();
            seat.label="WAWER NIERUCHOMOŚCI";
            seat.surfaceY=t.position.y;
        }
    }

    internal static void Sprawdz(Scene scene)
    {
        var all=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<BraxRozmowaMM127>(true))
            .Where(a=>a.biuro).ToArray();
        if(all.Length!=2) throw new InvalidOperationException("Wymagane są dokładnie dwa biura WAWER");
        foreach(var name in new[]{"Monika","Ewa"})
        {
            var a=all.Single(x=>x.imie==name);
            Twarz(a);
            Vector3 p=a.transform.position;
            var target=name=="Monika"?new Vector2(1042.88f,-142.306f):new Vector2(774.078f,594.444f);
            if(!a.powitanie || Vector2.Distance(new Vector2(p.x,p.z),target)>.1f)
                throw new InvalidOperationException("WAWER – błędne położenie lub brak głosu "+name);
        }
    }
}

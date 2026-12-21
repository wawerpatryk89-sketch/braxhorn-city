using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Położenia z BRAXHORN_Zaloga.blend są już w metrach MM127.
internal static class BraxZalogaMM127
{
    const string Folder="Assets/Braxhorn/EkipaPlaza/";
    static readonly (string osoba,Vector3 punkt)[] Punkty={
        ("Ada",new Vector3(319.89999f,0.39911f,-131.67999f)),
        ("Bruno",new Vector3(779.84003f,0.64720f,-125.85000f)),
        ("Igor",new Vector3(394.98999f,0.24100f,-119.55000f)),
        ("Klara",new Vector3(197.43001f,0.23300f,-133.80000f)),
        ("Leon",new Vector3(805.14502f,-0.07663f,-240.14999f)),
        ("Maja",new Vector3(1198.11206f,0.23800f,-122.29000f)),
        ("Nina",new Vector3(782.69000f,0.64720f,-125.84000f)),
        ("Ola",new Vector3(397.67001f,0.24100f,-119.83000f)),
        ("Oskar",new Vector3(317.26001f,0.39911f,-134.32001f)),
        ("Robert",new Vector3(1201.78796f,0.23800f,-122.29000f)),
    };

    internal static void Podlacz(Transform parent,params string[] names)
    {
        foreach(string name in names)
        {
            var row=Punkty.Single(p=>p.osoba==name);
            var site=new GameObject("MM127 | "+name).transform;
            var a=BraxBiuraMM127.Obsada(site,Folder+name+".glb",name,row.punkt+Vector3.up*1.3f);
            a.plaza=true;
            a.powitanie=BraxBiuraMM127.Audio(Folder+name+".wav");
            a.glos.priority=32;
            a.zasieg=3.8f;
            site.SetParent(parent,true);
        }
    }

    internal static void Sprawdz(Scene scene)
    {
        var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BraxRozmowaMM127>(true))
            .Where(a=>a.plaza).ToArray();
        if(all.Length!=Punkty.Length) throw new InvalidOperationException("MM127 – wymagana pełna obsada plaży");
        foreach(var p in Punkty)
        {
            var a=all.Single(x=>x.imie==p.osoba);
            if(a.biuro || !a.model || !a.glos || !a.ruch || !a.powitanie ||
                a.powitanie!=BraxBiuraMM127.Audio(Folder+p.osoba+".wav") ||
                a.ruch.length<a.powitanie.length+.5f ||
                Vector3.Distance(a.transform.position,p.punkt+Vector3.up*1.3f)>.03f ||
                !a.model.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Any(r=>r.sharedMesh && r.sharedMesh.blendShapeCount>=37))
                throw new InvalidOperationException("MM127 – niespójny model, głos lub położenie "+p.osoba);
        }
    }
}

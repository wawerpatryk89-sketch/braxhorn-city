using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using BRAXHORN.Isola;
using BRAXHORN.Isola.EditorTools;
using Object=UnityEngine.Object;

public static class BraxIsolaMontaz
{
    const string Dir="Assets/Braxhorn/IsolaV2/";
    [Serializable] class Stopien { public float x,y,z,dx,dz; }
    [Serializable] class Lista { public string[] names; public Stopien[] steps; }

    static T Asset<T>(string path) where T:Object
    {
        var a=AssetDatabase.LoadAssetAtPath<T>(Dir+path);
        if(!a)throw new InvalidOperationException("Isola | Brak "+path);
        return a;
    }
    public static void Zbuduj(Transform parent)
    {
        var template=parent.GetComponentsInChildren<BraxTelewizor>(true).FirstOrDefault(
            t=>!t.pion && t.obraz && t.wylaczony && t.obraz.HasProperty("_MainTex"));
        if(!template)throw new InvalidOperationException("Brak wzorca miejskiego TV dla Isola.");
        var root=new GameObject("ISOLA D’ORO | wyspa prywatna • 49 000 000 zł").transform;
        root.SetParent(parent,false);
        float k=BraxClaudeOsiedle.K;
        root.position=new Vector3(350,-2,-388)*k;
        root.localScale=Vector3.one*k;
        var model=Object.Instantiate(Asset<GameObject>("Model/BRAXHORN_Isola_dOro.glb"),root,false).transform;
        model.localRotation=Quaternion.Euler(0,180,0);
        model.localPosition=Vector3.zero;
        model.localScale=Vector3.one;
        foreach(var c in model.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        var cfg=JsonUtility.FromJson<Lista>(Asset<TextAsset>("Kolizje.json").text);
        string Key(string s)=>s.Replace('/','_');
        var names=new HashSet<string>(cfg.names.Select(Key));
        var meshes=model.GetComponentsInChildren<MeshFilter>(true);
        if(meshes.Length!=1304 || names.Count!=769 || cfg.steps.Length!=100)
            throw new InvalidOperationException("Wersja geometrii wyspy nie odpowiada kontroli V2.");
        foreach(var f in meshes)
        {
            if(!names.Remove(Key(f.name)))continue;
            if(!f.sharedMesh)throw new InvalidOperationException(f.name);
            f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
        }
        if(names.Count!=0)throw new InvalidOperationException("Brak kolizji Isola "+string.Join(", ",names));
        var schody=new GameObject("Schody • dojście, salon, taras").transform;
        schody.SetParent(root,false);
        foreach(var s in cfg.steps)
        {
            var box=schody.gameObject.AddComponent<BoxCollider>();
            box.center=new Vector3(s.x,s.y-.091f,s.z);
            box.size=new Vector3(s.dx,.182f,s.dz);
        }
        var w=root.gameObject.AddComponent<BraxIsolaWater>();
        w.waterShader=Asset<Shader>("IsolaWater/IsolaAcqua.shader");
        w.Resolve();
        var fx=root.gameObject.AddComponent<BraxIsolaFX>();
        fx.atmosphere=Asset<Shader>("IsolaFX/IsolaAtmosfera.shader");
        fx.fireAtlas=Asset<Texture2D>("FX/IsolaFire.png");
        BraxIsolaFXTools.ImportAtlas(fx);
        fx.fireplaceLoop=Asset<AudioClip>("FX/Ambience/Fire.ogg");
        fx.fountainLoop=Asset<AudioClip>("FX/Ambience/Fountain.ogg");
        bool gpu=SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
        string error=w.Problem(gpu)??fx.CheckInstallation(gpu);
        if(error!=null || !w.spa || !w.overflow || w.ReadBounds(w.pool).center.z>=0)
            throw new InvalidOperationException(error??"Isola | Sprawdź orientację morza lub elementy basenu.");
        BraxIsolaTV.Zamontuj(root,template);
        var site=root.gameObject.AddComponent<BraxIsolaDoro>();
        site.oferta=Asset<TextAsset>("Oferta.json");
        site.opis=Asset<TextAsset>("Reklama/Isola_dOro_V2_Oferta.txt");
        site.wnetrza=model.GetComponentsInChildren<Transform>(true)
            .Where(t=>t.name.StartsWith("04 | ") || t.name.StartsWith("06 | ")).Select(t=>t.gameObject).ToArray();
        if(site.wnetrza.Length!=3)throw new InvalidOperationException("Isola | Sprawdź hierarchię wnętrz.");
        site.Wczytaj();
        Debug.Log("ISOLA_DORO | 1304 obiekty, 769 siatek kolizji, 100 stopni, TV, woda, FX, marina A/B/C bez pojazdów");
    }
}

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class BraxObozPucharBudowa
{
    public const string Source="Assets/Source/Prywatne/Oboz/OwnerAssets/Trophy/BRAXHORN_CAMP_Trophy.glb";
    const string Preview="Assets/Source/Prywatne/Oboz/OwnerAssets/Trophy/BRAXHORN_CAMP_Trophy_Preview.png";
    const string SourceSha="227e9d85b11c5ae6e57cabfdfd40affcaa4720b7a286fc1ace0c4c405e10d973";
    const float K=BraxObozPlacement.K;
    // Północno-wschodnia część hali, poza wrotami, dywanem i trybunami.
    public static readonly Vector3 MiejsceMetry=new Vector3(50.4f,.15f,-62f);
    static Transform Node(string name,Transform parent,Vector3 position)
    {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position*K;return t;}
    static GameObject Slab(Transform parent,string name,Vector3 center,Vector3 size,Material material,bool solid)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;
        go.transform.SetParent(parent,false);go.transform.localPosition=center*K;go.transform.localScale=size*K;
        go.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid)Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
    static string Hash(string path)
    {
        using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    public static BraxObozPuchar Buduj(Transform root)
    {
        var existing=root.GetComponentInChildren<BraxObozPuchar>(true);
        if(existing)return existing;
        if(!root.Find("OBÓZ NOWE · arena2"))
        {BraxBuildQuality.Warn("OBÓZ PUCHAR: brak hali turniejowej; nie stawiam nagrody poza jej posadzką");return null;}
        if(!File.Exists(Source)||Hash(Source)!=SourceSha)
        {BraxBuildQuality.Warn("OBÓZ PUCHAR: brak zgodnego oryginalnego GLB właściciela; uruchom trophy_assets.py z dostarczoną paczką");return null;}
        AssetDatabase.ImportAsset(Source,ImportAssetOptions.ForceSynchronousImport);
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
        if(!source){BraxBuildQuality.Warn("OBÓZ PUCHAR: GLB nie zaimportował się jako model");return null;}
        var display=Node("PUCHAR CAMP — oryginał właściciela",root,MiejsceMetry);
        try
        {
            var stand=Node("Podświetlony postument pucharu",display,Vector3.zero);
            var wood=BraxObozMaterials.Pbr("wood");
            var steel=BraxObozMaterials.Plain("puchar-postument-stal",new Color(.045f,.048f,.052f),.34f,.78f);
            var brass=BraxObozMaterials.Plain("puchar-postument-mosiadz",new Color(.65f,.40f,.12f),.65f,.88f);
            Slab(stand,"Stopa postumentu",new Vector3(0,.045f,0),new Vector3(.98f,.09f,.86f),steel,true);
            Slab(stand,"Korpus z drewna obozu",new Vector3(0,.475f,0),new Vector3(.76f,.77f,.64f),wood,true);
            var top=Slab(stand,"Blat pod oryginalną podstawą pucharu",new Vector3(0,.88f,0),new Vector3(.90f,.04f,.78f),steel,true);
            Slab(stand,"Obrzeże z mosiądzu",new Vector3(0,.85f,0),new Vector3(.92f,.02f,.80f),brass,false);
            var standRenderers=stand.GetComponentsInChildren<Renderer>(true);
            if(!BraxObozPlacement.OnGround(stand,standRenderers,display.position,"postument na posadzce hali"))
                throw new InvalidOperationException("brak podparcia postumentu na posadzce hali");
            var trophy=(GameObject)PrefabUtility.InstantiatePrefab(source);
            if(!trophy)trophy=Object.Instantiate(source);
            trophy.name="ORYGINAŁ BRAXHORN CAMP Trophy — bez zmiany modelu i materiałów";
            trophy.transform.SetParent(display,false);
            var visible=trophy.GetComponentsInChildren<Renderer>(true);
            BraxObozPlacement.NativeMetres(trophy.transform,visible,"puchar właściciela — źródło w metrach");
            // Rozpoznaj rzeczywisty przód po rzeźbie byka, niezależnie od
            // konwersji osi glTF → Unity; nie odwracaj samych siatek ani liter.
            var head=visible.FirstOrDefault(r=>r.name.Contains("Bull_Sculpted_Gold_Head")||
                r.transform.parent&&r.transform.parent.name.Contains("Bull_Sculpted_Gold_Head"));
            if(head)
            {
                var forward=head.bounds.center-BraxObozPlacement.Bounds(visible).center;forward.y=0;
                if(forward.sqrMagnitude>.000001f)trophy.transform.rotation=
                    // Tylko obrót wokół pionu: FromToRotation przy dokładnie przeciwnym
                    // kierunku wybiera dowolną oś i stawiał puchar do góry nogami.
                    Quaternion.AngleAxis(Vector3.SignedAngle(forward,Vector3.back,Vector3.up),Vector3.up)*trophy.transform.rotation;
            }
            else BraxBuildQuality.Warn("OBÓZ PUCHAR: nie odczytano osi rzeźby byka; sprawdź przód po imporcie");
            BraxObozPlacement.VerifyDimension(visible,.7082f,BraxObozPlacement.Axis.Y,"wysokość oryginalnego pucharu",.005f);
            var table=top.GetComponent<Renderer>().bounds;
            if(!BraxObozServices.PlaceOnOwnerSurface(trophy,top.transform,
                new Vector3(table.center.x,table.max.y,table.center.z),"oryginalny puchar na blacie"))
                throw new InvalidOperationException("nie potwierdzono styku podstawy pucharu z blatem");
            var lamp=BraxObozMaterials.Plain("puchar-cieply-led",new Color(1f,.77f,.40f),.5f);
            lamp.EnableKeyword("_EMISSION");lamp.SetColor("_EmissionColor",new Color(1f,.68f,.27f)*2f);
            foreach(float side in new[]{-1f,1f})
            {
                Slab(stand,"Ciepły pas światła pod blatem",new Vector3(side*.39f,.845f,0),new Vector3(.012f,.018f,.64f),lamp,false);
                var light=Node("Światło postumentu bez cieni",stand,new Vector3(side*.31f,.91f,-.31f)).gameObject.AddComponent<Light>();
                light.type=LightType.Point;light.color=new Color(1f,.80f,.53f);light.intensity=.7f;
                light.range=2.2f*K;light.shadows=LightShadows.None;
            }
            Slab(stand,"Tabliczka zwycięzcy na postumencie",new Vector3(0,.51f,-.329f),new Vector3(.62f,.24f,.014f),steel,false);
            var title=Node("Zwycięzca obozu",stand,new Vector3(0,.51f,-.339f)).gameObject.AddComponent<TextMesh>();
            title.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");title.fontSize=48;
            title.characterSize=.011f*K;title.anchor=TextAnchor.MiddleCenter;title.alignment=TextAlignment.Center;
            title.color=new Color(.94f,.78f,.43f);
            title.GetComponent<Renderer>().sharedMaterial=BraxObozMaterials.SignText(title.font);
            var marker=display.gameObject.AddComponent<BraxObozPuchar>();
            marker.model=trophy.transform;marker.podium=stand;marker.podpis=title;
            if(File.Exists(Preview))
            {
                try
                {
                    AssetDatabase.ImportAsset(Preview,ImportAssetOptions.ForceSynchronousImport);
                    marker.podglad=BraxObozMaterials.OriginalColorMap(Preview,1100,"oryginalny render pucharu");
                }
                catch(Exception e){BraxBuildQuality.Warn("OBÓZ PUCHAR: render podglądu niezaimportowany; model 3D zachowany — "+e.Message);}
            }
            marker.PokazZwyciezce("","");
            Debug.Log("BRAXHORN_CAMP_TROPHY sourceSha256="+SourceSha+
                " sourceTriangles=138996 sourceMaterials=5 sourceHeightMetres=.7082 standHeightMetres=.90 visualRuntimeVerified=false");
            return marker;
        }
        catch(Exception e)
        {Object.DestroyImmediate(display.gameObject);BraxBuildQuality.Warn("OBÓZ PUCHAR: "+e);return null;}
    }
}

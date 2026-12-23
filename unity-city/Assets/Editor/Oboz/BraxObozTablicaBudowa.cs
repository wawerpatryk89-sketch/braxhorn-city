using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class BraxObozTablicaBudowa
{
    const string Model="Assets/Oboz/Tablica3D/",Plansze="Assets/Resources/Oboz/TablicaPlansze/";
    const float K=BraxObozSceneInfo.WorldScale;
    [Serializable] sealed class Kontrola
    {
        public Vector3 pozycja,podejscie;
        public int miejsca=10,plansze=30;
        public bool zderzeniaSprawdzone,nawigacjaSprawdzona,unityRuntimeVerified;
        public string ekran="4.8 × 2.7 m · 16:9 · K na instancji";
    }
    public static BraxObozTablica Postaw(BraxObozSceneInfo info,BraxObozLiga liga)
    {
        var old=info.GetComponentInChildren<BraxObozTablica>(true);
        if(old)Object.DestroyImmediate(old.gameObject);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Model+"BraxhornCampBoard.fbx");
        if(!model)throw new InvalidOperationException("OBÓZ · brak modelu 3D tablicy wyników");
        for(int i=0;i<BraxObozWidokTablicy.Kategorie;i++)
        {
            string id=i==28?"SparingPary":i==29?"TurniejPary":((BraxLigaTabela.Proba)i).ToString();
            string path=Plansze+id+".png";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!texture)throw new InvalidOperationException("OBÓZ · brak wymaganej planszy "+id);
            if(AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.GetSourceTextureWidthAndHeight(out int width,out int height);
                if(width!=3840||height!=2160)
                    BraxBuildQuality.Warn("OBOZ_TABLICA_WYMIARY "+id+" źródło="+width+"×"+height+" oczekiwane=3840×2160");
            }
        }
        var coach=info.GetComponentInChildren<BraxObozTrener>(true);
        if(!coach)throw new InvalidOperationException("Tablica wymaga placu zbiórki z trenerem");
        // 22.12.2026: miejsce obejrzane w Blenderze — obok chodnika, nie na nim; zapasowo dotychczasowe szukanie przy trenerze.
        if(!Wybrane(out var position,out var rotation,out var approach)&&!Miejsce(coach.transform,out position,out rotation,out approach))
            throw new InvalidOperationException("OBÓZ · brak wolnego miejsca przy zbiórce dla tablicy i podejścia. Nie ustawiono jej w przejściu.");
        var root=new GameObject("BRAXHORN CAMP · TABLICA OSIĄGNIĘĆ");
        root.transform.SetParent(info.transform,false);root.transform.SetPositionAndRotation(position,rotation);
        root.transform.localScale=Vector3.one*K;
        var go=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
        go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;go.transform.localScale=Vector3.one;
        var screen=go.GetComponentsInChildren<Renderer>(true).SingleOrDefault(r=>r.name=="Screen");
        if(!screen)throw new InvalidOperationException("Tablica · model musi mieć pojedynczą siatkę Screen");
        var board=root.AddComponent<BraxObozTablica>();board.gracz=info.player;board.liga=liga;board.ekran=screen;board.promien=5.8f*K;
        var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(Model+"BraxhornBoard_Albedo.png");
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(Model+"BraxhornBoard_Normal.png");
        var metal=AssetDatabase.LoadAssetAtPath<Texture2D>(Model+"BraxhornBoard_MetallicSmoothness.png");
        if(!albedo||!normal||!metal)throw new InvalidOperationException("Tablica · brak kompletu tekstur PBR");
        foreach(var r in go.GetComponentsInChildren<Renderer>(true))
        {
            bool isScreen=r==screen,isLed=r.sharedMaterials.Any(m=>m&&m.name.StartsWith("Braxhorn_LED",StringComparison.Ordinal));
            if(isScreen)
            {
                r.sharedMaterial=Zapisz(new Material(Shader.Find("Braxhorn/ObozTablica")){name="Tablica · ekran",
                    mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Plansze+"Sprint.png")},"ekran");
                r.sharedMaterial.SetTexture("_Deska",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Oboz/Premium/kafle/deska_k.jpg"));EditorUtility.SetDirty(r.sharedMaterial);
                if(Odbita(r,root.transform)){r.sharedMaterial.mainTextureScale=new Vector2(-1,1);r.sharedMaterial.mainTextureOffset=new Vector2(1,0);EditorUtility.SetDirty(r.sharedMaterial);}
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
            }
            else
            {
                var mat=new Material(Shader.Find("Standard")){name=isLed?"Tablica · światło listwy":"Tablica · PBR",enableInstancing=true};
                if(isLed)
                {
                    mat.color=new Color(.8f,.68f,.42f);mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",mat.color*.55f);
                    mat.SetFloat("_Metallic",.3f);mat.SetFloat("_Glossiness",.5f);
                }
                else
                {
                    mat.color=Color.white;mat.mainTexture=albedo;mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_MetallicGlossMap",metal);mat.EnableKeyword("_METALLICGLOSSMAP");
                    mat.SetFloat("_GlossMapScale",1f);mat.SetFloat("_BumpScale",1f);
                }
                mat=Zapisz(mat,isLed?"led":"pbr");
                r.sharedMaterials=Enumerable.Repeat(mat,r.sharedMaterials.Length).ToArray();
                var filter=r.GetComponent<MeshFilter>();
                if(!isLed&&filter&&filter.sharedMesh)
                {var col=r.gameObject.AddComponent<MeshCollider>();col.sharedMesh=filter.sharedMesh;col.convex=false;}
            }
        }
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var fontMaterial=BraxObozMaterials.SignText(font);
        board.pola=new TextMesh[50];
        for(int i=0;i<50;i++)board.pola[i]=Tekst(root.transform,"Wynik "+(i/5+1)+" / "+(i%5+1),font,fontMaterial,Vector3.zero);
        board.termin=Tekst(root.transform,"Dzień i obóz",font,fontMaterial,BraxObozTablica.Punkt(2408,338));
        board.liderDnia=Tekst(root.transform,"Najlepszy dnia",font,fontMaterial,BraxObozTablica.Punkt(2408,1898));
        board.liderTygodnia=Tekst(root.transform,"Najlepszy tygodnia",font,fontMaterial,BraxObozTablica.Punkt(2408,1954));
        board.stopka=Tekst(root.transform,"Opis danych",font,fontMaterial,BraxObozTablica.Punkt(2408,2080));
        Physics.SyncTransforms();
        Directory.CreateDirectory(BraxObozCharacters.Generated);
        File.WriteAllText(BraxObozCharacters.Generated+"/tablica-placement-review.json",JsonUtility.ToJson(new Kontrola{
            pozycja=position/K,podejscie=approach/K,zderzeniaSprawdzone=true,nawigacjaSprawdzona=false,unityRuntimeVerified=false},true));
        Debug.Log("OBOZ_TABLICA 16:9 10 miejsc 30 plansz, pozycja="+(position/K)+" · Play Mode / telefon niezweryfikowane");
        return board;
    }
    // Czytający patrzy wzdłuż +Z tablicy, więc plansza ma rosnąć w prawo, czyli wzdłuż +X. Siatka FBX ma ją odwrotnie (zdjęcia z 23.12: napisy w lustrze).
    static bool Odbita(Renderer r,Transform tablica)
    {
        var f=r.GetComponent<MeshFilter>();if(!f||!f.sharedMesh)return false;
        var v=f.sharedMesh.vertices;var uv=f.sharedMesh.uv;if(v.Length<3||uv.Length!=v.Length)return false;float suma=0,sx=0,su=0;
        for(int i=0;i<v.Length;i++){sx+=tablica.InverseTransformPoint(r.transform.TransformPoint(v[i])).x;su+=uv[i].x;}
        sx/=v.Length;su/=v.Length;
        for(int i=0;i<v.Length;i++)suma+=(tablica.InverseTransformPoint(r.transform.TransformPoint(v[i])).x-sx)*(uv[i].x-su);
        Debug.Log("OBOZ_TABLICA plansza odbita="+(suma<0));return suma<0;
    }
    static Material Zapisz(Material material,string id)
    {
        string folder=BraxObozCharacters.Generated+"/Materials";Directory.CreateDirectory(folder);
        string path=folder+"/tablica-"+id+".mat";
        var old=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(old){EditorUtility.CopySerialized(material,old);Object.DestroyImmediate(material);EditorUtility.SetDirty(old);return old;}
        AssetDatabase.CreateAsset(material,path);return material;
    }
    static TextMesh Tekst(Transform parent,string name,Font font,Material material,Vector3 point)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=point;
        var t=go.AddComponent<TextMesh>();t.font=font;t.fontSize=128;t.characterSize=.009f;t.anchor=TextAnchor.MiddleCenter;
        t.alignment=TextAlignment.Center;t.color=Color.white;
        var renderer=t.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        return t;
    }
    static bool Wybrane(out Vector3 position,out Quaternion rotation,out Vector3 approach)
    {
        Physics.SyncTransforms();int mask=~((1<<8)|(1<<29));
        // Tył tablicy w Blenderze: obrót 113,7° wokół pionu.
        var tyl=new Vector3(.91566f,0,-.40195f);rotation=Quaternion.LookRotation(tyl);position=approach=new Vector3(12.2f,0,-18.7f)*K;
        if(!File.Exists("Assets/Oboz/Premium/tablica.bytes")||!Grunt(position,mask,out var ground))return false;
        position.y=ground+.06f*K; // plansza 4,8 × 2,7 m mieści się w ramie z bali (5,0 × 2,93 m)
        approach=position-tyl*(2.3f*K);
        position+=tyl*(.095f*K);
        if(!Grunt(approach,mask,out var ay))return false;approach.y=ay;
        if(Physics.CheckBox(approach+Vector3.up*(1.1f*K),new Vector3(1.5f,.85f,.7f)*K,rotation,mask,QueryTriggerInteraction.Ignore))
        {Debug.Log("OBOZ_TABLICA miejsce z Blendera zajęte — szukam przy trenerze");return false;}
        return true;
    }
    static bool Miejsce(Transform coach,out Vector3 position,out Quaternion rotation,out Vector3 approach)
    {
        Physics.SyncTransforms();position=approach=Vector3.zero;rotation=Quaternion.identity;
        // Beside the briefing area. The central 6 m aisle and athlete rows stay free.
        var offsets=new[]{new Vector2(9,-1.5f),new Vector2(-9,-1.5f),new Vector2(11,-3),new Vector2(-11,-3),
            new Vector2(12,1),new Vector2(-12,1),new Vector2(14,-2),new Vector2(-14,-2)};
        int mask=~((1<<8)|(1<<29));
        foreach(var offset in offsets)
        {
            var p=coach.position+(coach.right*offset.x+coach.forward*offset.y)*K;
            if(!Grunt(p,mask,out var ground))continue;p.y=ground+.006f*K;
            var face=Vector3.ProjectOnPlane(coach.position+coach.forward*(3.3f*K)-p,Vector3.up).normalized;
            var q=Quaternion.LookRotation(-face);
            bool level=true;
            foreach(float x in new[]{-2.45f,0f,2.45f})
            {
                var foot=p+q*new Vector3(x,0,0)*K;
                if(!Grunt(foot,mask,out float fy)||Mathf.Abs(fy-ground)>.09f*K){level=false;break;}
            }
            if(!level||Physics.CheckBox(p+Vector3.up*(1.94f*K),new Vector3(2.72f,1.85f,.48f)*K,q,mask,QueryTriggerInteraction.Ignore))continue;
            var a=p+face*(2.3f*K);
            if(!Grunt(a,mask,out float ay)||Mathf.Abs(ay-ground)>.12f*K)continue;a.y=ay;
            if(Physics.CheckBox(a+Vector3.up*(1.1f*K),new Vector3(1.7f,.95f,.8f)*K,q,mask,QueryTriggerInteraction.Ignore))continue;
            position=p;rotation=q;approach=a;return true;
        }
        return false;
    }
    static bool Grunt(Vector3 point,int mask,out float y)
    {
        y=0;
        if(!Physics.Raycast(point+Vector3.up*3.2f*K,Vector3.down,out var hit,6f*K,mask,QueryTriggerInteraction.Ignore)||hit.normal.y<.97f)return false;
        y=hit.point.y;return true;
    }
}

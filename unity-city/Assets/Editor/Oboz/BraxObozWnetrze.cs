using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

public sealed partial class BraxObozWyposazenie
{
    Mesh Szklanka()
    {
        Turn(0,Vector3.zero,U,36,0,0,.03f,0,.032f,.004f,.037f,.132f,.036f,.133f,.034f,.132f,.029f,.009f,0,.009f);
        return Finish("Szkło • tumbler",1);
    }
    Mesh Taca()
    {
        Turn(0,Vector3.zero,U,56,0,0,.95f,0,1,.006f,1,.016f,.98f,.019f,.955f,.018f,.928f,.009f,0,.009f);
        for(int i=0;i<vertices.Count;i++)
        {
            var p=vertices[i];float r=Mathf.Sqrt(p.x*p.x+p.z*p.z);
            if(r>0){p.x=.205f*r*Mathf.Sign(p.x)*Mathf.Sqrt(Mathf.Abs(p.x/r));p.z=.122f*r*Mathf.Sign(p.z)*Mathf.Sqrt(Mathf.Abs(p.z/r));}
            vertices[i]=p;
        }
        for(int i=0;i<uv.Count;i++)uv[i]=new Vector2(vertices[i].x*1.8f,vertices[i].z*1.8f);
        foreach(float sign in new[]{-1f,1f})Shaft(1,R*.199f*sign-F*.051f+U*.02f,R*.199f*sign+F*.051f+U*.02f,.004f);
        return Finish("Taca • drewno i stal",2);
    }
    internal Mesh Oprawa()
    {
        Turn(0,Vector3.zero,U,32,.16f,0,.162f,.048f,.108f,.124f,.029f,.148f,.024f,.173f,0,.173f);
        Turn(1,Vector3.zero,U,32,.166f,0,.166f,.009f,.16f,.011f,.16f,0,.166f,0);
        Shaft(2,Vector3.zero-U*.002f,U*.012f,.156f,32);
        Shaft(0,U*.17f,U*.49f,.006f);
        Shaft(1,U*.48f,U*.51f,.05f);
        return Finish("Klosz z dyfuzorem",3);
    }
    static GameObject Panel(Transform p,string n,Vector3 at,Vector3 size,Material m,bool bryla=false)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name=n;o.transform.SetParent(p,false);o.transform.localPosition=at;o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=m;
        if(!bryla)Object.DestroyImmediate(o.GetComponent<BoxCollider>());
        return o;
    }
    static readonly string[] grafiki={
        "6B6E1CA3-605A-47FB-BF0E-F23B1D2C3301(1).jpeg","87405F34-A95B-4AD6-8637-A19599AADA61.jpeg",
        "6C3045DC-051D-4B53-8F6E-FEA579A0DE21.jpeg","35502A48-F7AB-4650-9874-3266881B2DF6.jpeg"};
    static void Fotografia(Transform rodzic,Vector3 at,float yaw,float width,int id,Material mosiadz,Material grafit,
        bool wStolowce=false)
    {
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Source/Prywatne/Oboz/OwnerAssets/Murale/"+grafiki[id]);
        if(!tex){BraxBuildQuality.Warn("Brak zdjęcia do ramy "+grafiki[id]);return;}
        var r=new GameObject("Kolekcja BRAXHORN • "+(id+1)).transform;
        r.SetParent(rodzic,false);r.localPosition=at;r.localRotation=Quaternion.Euler(0,yaw,0);
        float a=tex.width/(float)tex.height;float h=Mathf.Min(1.02f,width/a);width=h*a;
        const float gruboscRamy=.045f;
        Panel(r,"Rama",Vector3.zero,new Vector3(width+.104f,h+.104f,gruboscRamy),grafit);
        Panel(r,"Profil satynowy",-F*.024f,new Vector3(width+.049f,h+.049f,.008f),mosiadz);
        var o=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(o.GetComponent<Collider>());
        o.name="Odbitka";o.transform.SetParent(r,false);o.transform.localPosition=-F*.031f;
        o.transform.localScale=new Vector3(width,h,1);
        var mat=BraxObozMaterials.Plain("foto-oboz-"+id,Color.white,.08f);mat.mainTexture=tex;
        EditorUtility.SetDirty(mat);o.GetComponent<Renderer>().sharedMaterial=mat;
        if(!wStolowce)return;
        // Canteen shell in build_oboz_service_models.py: the 14 cm wall
        // collider extends 1 cm farther into the room than the 12 cm boards.
        // Local +Z points into the wall, the unchanged print faces local -Z.
        Physics.SyncTransforms();
        var record=BraxObozPlacementRecord.For(r);
        record.SetMembers(r.GetComponentsInChildren<Renderer>(true));
        record.support=BraxObozPlacementRecord.SupportKind.Wall;
        record.wallDirection=r.forward;record.label=r.name;
        if(Physics.Raycast(r.TransformPoint(-F*.25f),r.forward,out var hit,
            .5f*BraxObozSceneInfo.WorldScale,~0,QueryTriggerInteraction.Ignore) &&
            hit.collider is BoxCollider sciana && sciana.transform.parent==rodzic &&
            Vector3.Dot(hit.normal,-r.forward)>.99f)
        {
            var kierunek=rodzic.InverseTransformDirection(r.forward);
            float gruboscKolizji=Mathf.Abs(kierunek.x)>.5f?sciana.size.x:sciana.size.z;
            float odsuniecie=(gruboscKolizji-.12f-gruboscRamy)*.5f;
            r.localPosition=rodzic.InverseTransformPoint(hit.point)+kierunek*odsuniecie;
        }
        else BraxBuildQuality.Warn("OBÓZ STOŁÓWKA: brak pomiaru ściany dla "+r.name);
    }
    public static void Wnetrze(Transform sala,int numer)
    {
        var grafit=BraxObozMaterials.Plain("camp-wnetrze-grafit",new Color(.067f,.081f,.088f),.39f,.5f);
        var mosiadz=BraxObozMaterials.Plain("camp-wnetrze-mosiadz",new Color(.78f,.55f,.28f),.53f,.79f);
        var mleko=BraxObozMaterials.Plain("camp-wnetrze-opal",new Color(.98f,.85f,.67f),.33f);
        mleko.EnableKeyword("_EMISSION");mleko.SetColor("_EmissionColor",new Color(1,.78f,.51f)*1.45f);
        EditorUtility.SetDirty(mleko);
        var drewno=BraxObozMaterials.Pbr("wood");
        var klosz=new BraxObozWyposazenie().Oprawa();
        void Swiatlo(Vector3 p)
        {
            var t=Mount(sala,p,"Lampa stołowa • mosiądz",klosz,grafit,mosiadz,mleko);
            var os=new GameObject("Ciepłe światło").transform;os.SetParent(t,false);os.localPosition=-U*.12f;
            var l=os.gameObject.AddComponent<Light>();l.type=LightType.Point;l.shadows=LightShadows.None;
            l.color=new Color(1,.826f,.65f);l.range=4.05f*BraxObozSceneInfo.WorldScale;l.intensity=.83f;
            l.enabled=false;os.gameObject.AddComponent<BraxObozLocalLight>().source=l;
        }
        if(numer==0)
        {
            // The new roof's bottom chords support both rails. Oprawa ends
            // 51 cm above its origin, directly against the underside of a rail.
            const float wierzchWiazara=2.94f-.18f+.24f*.5f;
            const float wysokoscBelki=.10f;
            foreach(float x in new[]{-2.7f,2.7f})foreach(float z in new[]{-1.8f,1.4f})
                Swiatlo(new Vector3(x,wierzchWiazara-.51f,z));
            foreach(float sign in new[]{-1f,1f})
            {
                Panel(sala,"Belka lamp",new Vector3(2.7f*sign,wierzchWiazara+wysokoscBelki*.5f,0),
                    new Vector3(.145f,wysokoscBelki,8.84f),drewno);
                Fotografia(sala,new Vector3(3*sign,1.72f,-4.38f),180,2.8f,sign<0?0:1,mosiadz,grafit,true);
            }
            Fotografia(sala,new Vector3(.18f,1.86f,4.38f),0,2.07f,2,mosiadz,grafit,true);
            Fotografia(sala,new Vector3(5.864f,1.74f,2.72f),90,1.96f,3,mosiadz,grafit,true);
            var p=new Vector3(-2.14f,.16f,3.934f);
            Panel(sala,"Korpus wydawki",p+U*.422f,new Vector3(2.02f,.844f,.753f),grafit,true);
            Panel(sala,"Blat dębowy",p+U*.874f,new Vector3(2.14f,.06f,.821f),drewno,true);
            for(int i=-12;i<=12;i++)Panel(sala,"Lamela",p+R*i*.08f+U*.455f-F*.389f,new Vector3(.056f,.772f,.025f),drewno);
            // Rear face on the slats (.4015), front flush with the oak top (.4105).
            Panel(sala,"Listwa mosiężna",p+U*.818f-F*.406f,new Vector3(2.02f,.018f,.009f),mosiadz);
        }
        else
        {
            Fotografia(sala,new Vector3(0,1.76f,3.83f),0,1.56f,(numer-1)%4,mosiadz,grafit);
            Panel(sala,"Belka lampy",new Vector3(0,2.868f,1.42f),new Vector3(5.91f,.098f,.154f),drewno);
            Swiatlo(new Vector3(0,2.31f,1.42f));
            foreach(float strona in new[]{-1f,1f})
            {
                var p=new Vector3(1.95f*strona,.16f,3.39f);
                Panel(sala,"Szafka nocna",p+U*.258f,new Vector3(.582f,.516f,.443f),drewno,true);
                Panel(sala,"Blat szafki",p+U*.535f,new Vector3(.615f,.038f,.475f),grafit,true);
                for(int i=0;i<2;i++)
                {
                    var s=p+U*(.15f+i*.238f)-F*.23f;
                    Panel(sala,"Front",s,new Vector3(.538f,.218f,.023f),grafit);
                    Panel(sala,"Uchwyt",s-F*.027f,new Vector3(.14f,.017f,.036f),mosiadz);
                }
            }
        }
    }
}

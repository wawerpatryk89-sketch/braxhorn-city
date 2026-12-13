using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Mesh profiles are expressed in local metres. The building already carries K.
public sealed partial class BraxObozWyposazenie : BraxObozProfilSprzetu
{
    static readonly Vector3 U=Vector3.up,F=Vector3.forward,R=Vector3.right;
    Mesh Finish(string title,int count)
    {
        var m=new Mesh{name=title};
        m.SetVertices(vertices);m.SetUVs(0,uv);m.subMeshCount=count;
        for(int i=0;i<count;i++)m.SetTriangles(indices[i],i);
        m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
        return BraxObozStableMesh.Save(m);
    }
    static Transform Mount(Transform parent,Vector3 pos,string name,Mesh mesh,params Material[] materials)
    {
        var part=new GameObject(name);
        part.transform.SetParent(parent,false);part.transform.localPosition=pos;
        part.AddComponent<MeshFilter>().sharedMesh=mesh;
        part.AddComponent<MeshRenderer>().sharedMaterials=materials;
        return part.transform;
    }
    // Floor riser beyond the back edge of the real tray. The water axis is
    // independent of the original GLB origin, as are both mixer handles.
    public static void Prysznic(Transform stall,Bounds tray,Material rubber,
        Func<Transform,Vector3,bool,bool,ParticleSystem> emit)
    {
        var g=new BraxObozWyposazenie();
        var chrome=BraxObozMaterials.Plain("laznia-chrom-satyna",new Color(.72f,.77f,.8f),.76f,.88f);
        var blue=BraxObozMaterials.Plain("laznia-woda-zimna",new Color(.04f,.29f,.82f),.55f);
        var red=BraxObozMaterials.Plain("laznia-woda-ciepla",new Color(.76f,.055f,.03f),.55f);
        float dz=tray.extents.z+.135f;
        var foot=new Vector3(tray.center.x,.24f,tray.min.z-.135f);

        float y=tray.max.y-foot.y+2.18f;
        var disc=F*dz+U*y;
        g.Turn(0,Vector3.zero,U,32,0,0,.108f,0,.108f,.012f,.093f,.025f,.044f,.033f,.033f,.064f,.033f,.091f,0,.091f);
        g.Shaft(0,U*.075f,U*(y+.135f),.024f,22);
        g.Shaft(0,U*(y+.105f)-F*.02f,disc+U*.105f,.024f,22);
        g.Shaft(0,disc+U*.105f,disc+U*.032f,.017f);
        // Thermostat, knurled grips and hot/cold identification rings.
        var mixer=U*1.13f+F*.09f;
        g.Shaft(0,U*1.13f,mixer,.03f);
        g.Shaft(0,mixer-R*.112f,mixer+R*.112f,.036f,24);
        foreach(int sign in new[]{-1,1})
        {
            var axis=sign*R;
            g.Shaft(sign>0?2:3,mixer+axis*.107f,mixer+axis*.119f,.037f,24);
            g.Shaft(0,mixer+axis*.119f,mixer+axis*.173f,.04f,32);
            for(int i=0;i<18;i++)
            {
                var d=Quaternion.AngleAxis(20*i,axis)*U*.04f;
                g.Shaft(1,mixer+axis*.126f+d,mixer+axis*.165f+d,.0018f,6);
            }
        }
        g.Turn(0,disc,U,48,0,.006f,.149f,.006f,.156f,.011f,.156f,.022f,.148f,.027f,.029f,.04f,.027f,.052f,0,.052f);
        g.Shaft(1,disc+U*.003f,disc+U*.008f,.146f,48);
        for(int ring=0;ring<4;ring++)
        {
            int n=ring==0?1:ring*12;
            for(int i=0;i<n;i++)
            {
                var hole=disc+Quaternion.AngleAxis(360f*i/n,U)*F*(ring*.043f);
                g.Shaft(0,hole,hole+U*.004f,.004f,8);
            }
        }
        var post=Mount(stall,foot,"Kolumna termostatyczna · 73 dysze",g.Finish("Deszczownica",4),chrome,rubber,blue,red);
        var collider=post.gameObject.AddComponent<CapsuleCollider>();
        collider.radius=.055f;collider.height=y+.14f;collider.center=U*(collider.height*.5f);
        var sensor=new GameObject("Włącznik w kabinie").transform;
        sensor.SetParent(stall,false);sensor.localPosition=tray.center;
        var control=sensor.gameObject.AddComponent<BraxObozFacility>();
        control.kind=BraxObozFacility.Kind.Shower;control.range=1.25f*BraxObozZawodnik.K;
        control.effect=emit(post,disc-U*.002f,false,false);
        var rain=control.effect;
        var main=rain.main;main.maxParticles=380;main.startSpeed=4.35f;
        main.startLifetime=(y+foot.y-tray.max.y-.012f)/4.35f;main.startSize=.012f;
        var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.13f;shape.angle=3.3f;
        var flow=rain.emission;flow.rateOverTime=690f;
        var streak=rain.GetComponent<ParticleSystemRenderer>();
        streak.renderMode=ParticleSystemRenderMode.Stretch;streak.velocityScale=.012f;streak.lengthScale=2.25f;
        // Short contact spray is a child of the main effect. Play, pause,
        // turning the mixer off, walking away and unloading affect both.
        var spray=emit(rain.transform,Vector3.zero,false,false);
        spray.transform.position=stall.TransformPoint(new Vector3(tray.center.x,tray.max.y+.009f,tray.center.z));
        spray.transform.rotation=Quaternion.LookRotation(U,F);
        var droplets=spray.main;droplets.startLifetime=.115f;droplets.startSpeed=.68f;droplets.startSize=.011f;
        droplets.startDelay=main.startLifetime.constant;droplets.maxParticles=30;
        var scatter=spray.shape;scatter.angle=58;scatter.radius=.225f;
        var splashes=spray.emission;splashes.rateOverTime=135;
    }

    Mesh Talerz()
    {
        Turn(0,Vector3.zero,U,48,0,0,.069f,0,.071f,.002f,.104f,.016f,.108f,.019f,.108f,.021f,.10f,.021f,.069f,.007f,0,.007f);
        return Finish("Pusty talerz",1);
    }
    Mesh Widelec()
    {
        Shaft(0,-F*.055f,F*.131f,.0065f);
        Shaft(0,F*.133f-R*.014f,F*.133f+R*.014f,.0042f);
        for(int i=-3;i<=3;i+=2)
            Shaft(0,F*.133f+R*i*.0042f,F*.18f+R*i*.0042f-U*.003f,.0018f,9);
        return Finish("Widelec",1);
    }
    public static void Nakrycia(Transform room)
    {
        var seats=room.GetComponentsInChildren<BraxSeat>(true);
        var ceramic=BraxObozMaterials.Plain("stolowka-porcelana",new Color(.87f,.9f,.93f),.71f);
        var stainless=BraxObozMaterials.Plain("stolowka-stal",new Color(.74f,.78f,.84f),.78f,.84f);
        var spoon=new BraxObozWyposazenie().Widelec();
        var meal=room.GetComponent<BraxObozPosilek>();
        if(!meal)meal=room.gameObject.AddComponent<BraxObozPosilek>();
        meal.miejsca=Array.FindAll(seats,s=>s.label=="STOŁÓWKA" && !s.lie);
        meal.sztucce=new Transform[meal.miejsca.Length];
        meal.dania=Array.Empty<BraxObozPosilek.Produkt>();
        meal.napoje=Array.Empty<BraxObozPosilek.Produkt>();
        var templates=new GameObject("Karta • modele porcji").transform;
        templates.SetParent(room,false);templates.gameObject.SetActive(false);
        BraxObozPosilek.Produkt Pozycja(string id,string tytul,string opis,float miara,float poziom)
        {
            string path="Assets/Source/Prywatne/Oboz/Menu/"+id;
            if(!File.Exists(path+".glb"))
            {
                BraxBuildQuality.Warn("OBÓZ STOŁÓWKA BRAK PORCJI 3D: "+path+".glb; odtwórz oryginał przez dining_assets, bez zamiennika");
                return null;
            }
            AssetDatabase.ImportAsset(path+".glb",ImportAssetOptions.ForceSynchronousImport);
            var src=AssetDatabase.LoadAssetAtPath<GameObject>(path+".glb");
            if(!src || src.GetComponentsInChildren<Renderer>(true).Length==0)
            {
                BraxBuildQuality.Warn("OBÓZ STOŁÓWKA: nie zaimportowano geometrii oryginalnej porcji "+path+".glb");
                return null;
            }
            Texture2D foto=null;
            if(File.Exists(path+".png"))
            {
                // Błąd obrazka karty nie może usuwać realnego dania ani kucharki.
                // Zachowaj rozdzielczość i piksele; napraw tylko typ importera.
                try
                {
                    AssetDatabase.ImportAsset(path+".png",ImportAssetOptions.ForceSynchronousImport);
                    var importer=AssetImporter.GetAtPath(path+".png") as TextureImporter;
                    if(importer && (importer.textureType!=TextureImporterType.Default ||
                        importer.textureShape!=TextureImporterShape.Texture2D))
                    {
                        importer.textureType=TextureImporterType.Default;
                        importer.textureShape=TextureImporterShape.Texture2D;
                        importer.SaveAndReimport();
                    }
                    foto=AssetDatabase.LoadAssetAtPath<Texture2D>(path+".png");
                }
                catch(Exception e){BraxBuildQuality.Warn("OBÓZ STOŁÓWKA: miniatura "+id+" — "+e.Message);}
            }
            if(!foto)BraxBuildQuality.Warn("OBÓZ STOŁÓWKA: brak miniatury "+path+".png; oryginalna porcja 3D pozostaje dostępna");
            var ob=new GameObject(tytul).transform;ob.SetParent(templates,false);
            var model=UnityEngine.Object.Instantiate(src,ob,false);
            model.transform.localScale*=miara;
            return new BraxObozPosilek.Produkt{model=ob,nazwa=tytul,opis=opis,miniatura=foto,wysokosc=poziom};
        }
        BraxObozPosilek.Produkt Load(string id,string title,string description,float size,float height)
        {
            try{return Pozycja(id,title,description,size,height);}
            catch(Exception e){BraxBuildQuality.Warn("OBÓZ STOŁÓWKA: oryginalny produkt "+id+" — "+e);return null;}
        }
        var odcienie=new[]{new Color(.48f,.23f,.11f),new Color(.96f,.51f,.27f),new Color(.83f,.48f,.19f),
            new Color(.79f,.42f,.12f),new Color(.91f,.52f,.16f)};
        meal.dania=Array.FindAll(new[]{
            Load("stek","Stek z grilla","Szparagi, ziemniaki i masło ziołowe",.216f,.033f),
            Load("losos","Łosoś z ryżem","Brokuły i cytryna",.216f,.04f),
            Load("kurczak","Pieczony kurczak","Frytki i surówka",.216f,.032f),
            Load("schabowy","Kotlet panierowany","Ziemniaki z koperkiem i buraczki",.216f,.044f),
            Load("spaghetti","Spaghetti bolognese","Sos mięsny, ser i bazylia",.216f,.079f)},p=>p!=null);
        for(int i=0;i<meal.dania.Length;i++)
        {
            var kes=new BraxObozWyposazenie();
            kes.Turn(0,Vector3.zero,U,9,0,-.010f,.012f,-.009f,.016f,-.002f,.014f,.006f,.009f,.010f,0,.011f);
            meal.dania[i].kes=Mount(templates,Vector3.zero,"Kęs "+i,kes.Finish("Porcja na widelcu",1),
                BraxObozMaterials.Plain("oboz-kes-"+i,odcienie[i],.21f));
        }
        meal.napoje=Array.FindAll(new[]{
            Load("woda","Woda gazowana","Z kostkami lodu",.106f,.106f),
            Load("sok","Sok pomarańczowy","Na zimno",.14f,.14f),
            Load("kawa","Kawa mrożona","Z mlekiem i lodem",.155f,.155f),
            Load("koktajl","Koktajl truskawkowy","Z kawałkiem truskawki",.166f,.166f)},p=>p!=null);
        meal.pustyTalerz=Mount(templates,Vector3.zero,"Talerz po posiłku",new BraxObozWyposazenie().Talerz(),ceramic);
        var glass=BraxObozMaterials.Plain("stolowka-szklo",new Color(.76f,.93f,.97f,.235f),.8f);
        glass.SetFloat("_Mode",3);glass.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);
        glass.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        glass.SetInt("_ZWrite",0);glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        glass.SetOverrideTag("RenderType","Transparent");glass.renderQueue=3000;
        meal.pustaSzklanka=Mount(templates,Vector3.zero,"Pusta szklanka",new BraxObozWyposazenie().Szklanka(),glass);
        var drewno=BraxObozMaterials.Pbr("wood");
        meal.szablon=Mount(templates,Vector3.zero,"Taca",new BraxObozWyposazenie().Taca(),drewno,stainless);
        meal.szablon.gameObject.SetActive(false);
        for(int i=0;i<meal.miejsca.Length;i++)
        {
            var seat=meal.miejsca[i].transform;
            // The right side of the tray has a clear 8 cm strip for the fork.
            Vector3 spot=U*.30f+F*.58f;

            var handle=Mount(seat,spot+R*.146f-F*.060f+U*.019f,"Widelec",spoon,stainless);
            handle.localRotation=Quaternion.identity;
            handle.gameObject.SetActive(false);
            meal.sztucce[i]=handle;
        }
        try{Wnetrze(room,0);}
        catch(Exception e){BraxBuildQuality.Warn("OBÓZ STOŁÓWKA: dodatkowe wnętrze — "+e);}
        // Obsługa jest niezależna od brakującego pojedynczego produktu/obrazka.
        try{BraxObozKuchnia.Obsluga(room,meal);}
        catch(Exception e){BraxBuildQuality.Warn("OBÓZ STOŁÓWKA BRAK KUCHARKI: "+e);}
        Debug.Log("BRAXHORN_OBOZ_MEAL_SOURCES seats="+meal.miejsca.Length+" dishes="+meal.dania.Length+
            "/5 drinks="+meal.napoje.Length+"/4 chef="+(meal.obsluga!=null)+" visualRuntimeVerified=false");
    }
}

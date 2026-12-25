using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using W=BraxWnetrzaKit;

// MIESZKANIE GRACZA: apartamenty SOLARIS (T05), parter, nr 01. Na starcie stoją zwykłe meble z katalogu miasta, każdy rodzaj we
// własnej grupie. Mebel kupiony w salonie (BraxSalonMebli) staje w tym samym miejscu, a stary znika z kolizją i siedzeniami (BraxMojDom).
// Miejsca są dobrane tak, żeby każda mieszanka starych i nowych mebli zostawiała przejście.
public static partial class BraxChampionsApartments
{
    public const string MojBudynek="T05",MojNumer="01";
    static void MojDom(Func<float,float> X,float dirU,float s,float lu,float uB2,float uHall,float w,float zfL,float zGlass,float zs,float zc,float yF)
    {
        var dom=new GameObject("MÓJ DOM | mieszkanie gracza "+MojNumer).transform;dom.SetParent(inside,false);
        var rodzaje=new List<string>();var stare=new List<GameObject>();var miejsca=new List<Vector3>();var obroty=new List<float>();
        var toU=new Vector3(dirU,0,0);var toLiving=-toU;var doOkna=new Vector3(0,0,-s);
        float zTV=(zfL+zs)*.5f,zB=(zGlass+zs)*.5f,xw=X(lu)-dirU*(Partition*.5f+.012f),sufit=CeilingOf(0)-.012f;
        GameObject Grupa(string nazwa,Action<BraxKatalog.Ctx> stary)
        {
            var g=new GameObject("MÓJ DOM | "+nazwa);g.transform.SetParent(dom,false);var stareG=W.Grupa;W.Grupa=g.transform;
            var mb=new BraxChampionsMeshBatch();
            stary(new BraxKatalog.Ctx{m=mb,root=g.transform,cols=g.transform,unit=1f,water=null,inst=g.transform,seat=(p,f,l)=>W.Siedzisko(p,f,l+" "+MojNumer,BraxKatalog.Lezy(l))});
            mb.Build(g.transform,plotId+" | mój dom | "+nazwa,"Assets/PlayableGenerated/Mistrzowie/Meshes/"+plotId,false,1f);W.Grupa=stareG;return g;
        }
        void Miejsce(string rodzaj,Vector3 nowe,Vector3 przod,Action<BraxKatalog.Ctx> stary)
        {
            rodzaje.Add(rodzaj);miejsca.Add(nowe);obroty.Add(Mathf.Atan2(przod.x,przod.z)*Mathf.Rad2Deg);stare.Add(stary==null?null:Grupa("stary "+rodzaj.ToLowerInvariant(),stary));
        }
        // salon: telewizor na ściance, naprzeciw sofa ze stolikiem na dywanie, fotel z boku, lampa przy sofie, żyrandol nad stolikiem
        Miejsce("DYWAN",new Vector3(X(lu-2.0f),yF,zTV),toU,c=>BraxKatalog.Rug(c,new Vector3(X(lu-2.1f),yF,zTV),Vector3.forward,2.6f,2.4f,false));
        Miejsce("SOFA",new Vector3(X(lu-3.0f),yF,zTV),toU,c=>BraxKatalog.Sofa(c,new Vector3(X(lu-2.3f),yF+.012f,zTV),toU,2.4f,0,"sofa"));
        Miejsce("STOLIK",new Vector3(X(lu-1.55f),yF+.018f,zTV+s*.25f),toU,c=>BraxKatalog.CoffeeTable(c,new Vector3(X(lu-1.25f),yF+.012f,zTV),toU,1.1f,.6f));
        Miejsce("SZAFKA",new Vector3(xw,yF,zTV)+toLiving*.235f,toLiving,c=>BraxKatalog.MediaUnit(c,new Vector3(xw,yF,zTV)+toLiving*.44f,toLiving,2.0f,BraxKatalog.Walnut,65f,0,"szafka RTV",false));
        var tv=Grupa("telewizor",c=>BraxKatalog.Tv(c,new Vector3(xw,yF+.50f,zTV)+toLiving*.22f,toLiving,65f,0,true,"szafka RTV telewizor"));
        var bok=(toLiving*.45f+doOkna).normalized;var pf=new Vector3(X(lu-1.15f),yF,zTV+s*1.85f);
        Miejsce("FOTEL",pf,bok,c=>BraxKatalog.Sofa(c,pf+bok*.47f,bok,.9f,1,"fotel"));
        Miejsce("LAMPA",new Vector3(X(lu-3.5f),yF,zTV+s*1.92f),new Vector3(0,0,-dirU),c=>BraxKatalog.FloorLamp(c,new Vector3(X(lu-3.6f),yF,zTV+s*1.92f)));
        Miejsce("ZYRANDOL",new Vector3(X(lu-1.75f),sufit,zTV),toU,null);
        // jadalnia w głębi, przy ścianie od korytarza
        var st=new Vector3(X(1.30f),yF,zc-s*1.42f);
        Miejsce("STOL",st,toU,c=>BraxKatalog.DiningSet(c,st+doOkna*.45f,doOkna,"krzesło"));
        // kuchnia pod ścianą od korytarza (najdłuższa na wymiar ma 3,0 m i kończy się przed przejściem), przed nią wyspa; na początku pusto
        Miejsce("KUCHNIA",new Vector3(X(lu-1.92f),yF,zc-s*.022f),doOkna,null);
        Miejsce("WYSPA",new Vector3(X(lu-2.45f),yF,zc-s*2.02f),-doOkna,null);
        // sypialnia i garderoba
        Miejsce("LOZKO",new Vector3(X(lu+Partition*.5f+.02f+1.18f),yF,zB),toU,c=>BraxKatalog.Bed(c,new Vector3(X(lu+Partition*.5f+.02f+2.20f),yF+.012f,zB),toU,1.6f,"łóżko"));
        Miejsce("SZAFA",new Vector3(X(uB2+Partition*.5f+.335f),yF,zB),toU,c=>BraxKatalog.Wardrobe(c,new Vector3(X(uB2+Partition*.5f+.625f),yF,zB),toU,2.0f,BraxKatalog.Oak,BraxKatalog.Oak,2.20f,"szafa"));
        Miejsce("KOMODA",new Vector3(X(w-.245f),yF,zB),toLiving,c=>BraxKatalog.Dresser(c,new Vector3(X(w-.47f),yF,zB),toLiving,1.4f,3,2,BraxKatalog.Oak,BraxKatalog.BlackMatt,true,.82f,false,"komoda"));
        Miejsce("LUSTRO",new Vector3(X(w-.004f),yF+1.72f,zB),toLiving,null);

        // rzeczy, których na początku nie ma: biurko pod oknem w garderobie, regał w sypialni, pufy przy telewizorze, obrazy w przedpokoju
        var wGlab=-doOkna;
        Miejsce("BIURKO",new Vector3(X((uB2+w)*.5f),yF,zGlass+s*.72f),wGlab,null);
        Miejsce("REGAL",new Vector3(X(uB2-Partition*.5f-.195f),yF,zB),toLiving,null);
        Miejsce("PUFA",new Vector3(X(lu-.95f),yF,zfL+s*.52f),wGlab,null);
        Miejsce("OBRAZY",new Vector3(X(uHall-1.10f),yF+1.62f,zc-s*.012f),doOkna,null);
        // łazienka: wanna pod ścianą sypialni, umywalka przy ścianie od korytarza (stara szafka znika)
        Miejsce("WANNA",new Vector3(X((uHall+w)*.5f+.02f),yF,zs+s*(Partition*.5f+.47f)),wGlab,null);
        Miejsce("UMYWALKA",new Vector3(X(uHall+.74f),yF,zc-s*.022f),doOkna,c=>BraxKatalog.Place(c,"umywalka 0.8 dąb",cc=>BraxKatalog.Vanity(cc,Vector3.zero,Vector3.forward,.8f,BraxKatalog.Oak,"umywalka"),new Vector3(X(uHall+.74f),yF,zc-s*.02f),doOkna,null));

        var d=dom.gameObject.AddComponent<BraxMojDom>();d.rodzaje=rodzaje.ToArray();d.stare=stare.ToArray();d.miejsca=miejsca.ToArray();d.obroty=obroty.ToArray();d.telewizor=tv.transform;
        // panel do ustawiania mebli: przy przejściu z korytarza do salonu, po stronie salonu
        float zP=(zs+zc)*.5f+s*.98f;var pp=new Vector3(X(lu)-dirU*(Partition*.5f),yF+1.32f,zP);
        d.panel=new Vector3(X(lu)-dirU*.55f,yF,zP);d.obszar=new Vector4(Mathf.Min(X(.05f),X(w-.02f)),Mathf.Max(X(.05f),X(w-.02f)),Mathf.Min(zfL+s*.05f,zc-s*.05f),Mathf.Max(zfL+s*.05f,zc-s*.05f));
        {
            var mb=new BraxChampionsMeshBatch();mb.RoundedBox(black,pp-toU*.024f,new Vector3(.018f,.20f,.13f),.008f,Quaternion.identity,3);mb.RoundedBox(led,pp-toU*.034f,new Vector3(.004f,.15f,.004f),.001f,Quaternion.identity,1);
            mb.Build(dom,plotId+" | mój dom | panel","Assets/PlayableGenerated/Mistrzowie/Meshes/"+plotId,false,1f);
        }
        var ids=new List<string>();var modele=new List<GameObject>();
        foreach(var wz in BraxMeble.Wzory){var g=BraxMebleModele.Daj(wz.id);if(!g)continue;ids.Add(wz.id);modele.Add(g);}
        d.ids=ids.ToArray();d.modele=modele.ToArray();
        Debug.Log("APT_"+plotId+"_MOJ_DOM miejsc="+rodzaje.Count+" modeli="+modele.Count);
    }
}

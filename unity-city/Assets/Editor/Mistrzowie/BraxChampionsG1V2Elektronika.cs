using System;
using UnityEditor;
using UnityEngine;

// ELEKTRONIKA WŁAŚCICIELA w sklepach galerii (paczka BRAXHORN_Elektronika_QA_V2 z 23.12.2026: telewizory VISION, laptopy, telefony, konsola, audio).
// Modele leżą w zaszyfrowanej paczce; gdy jej nie ma, sklepy stoją z dotychczasowym towarem. Metry 1:1, przód modelu = +z.
public static partial class BraxChampionsD2
{
    static readonly string[] V2ElekKat={"Assets/Windows/Modele/Elektronika/","Assets/Source/Mistrzowie/Elektronika/"};
    public static int V2ElekSztuk;
    static GameObject V2ElekModel(string n){foreach(var k in V2ElekKat)if(System.IO.File.Exists(k+"BRAXHORN_"+n+".glb")){var g=AssetDatabase.LoadAssetAtPath<GameObject>(k+"BRAXHORN_"+n+".glb");if(g)return g;}return null;}
    static bool V2Postaw(string n,Vector3 p,Vector3 f,float pochyl=0f,float skala=1f)
    {
        if(!G1V2)return false;var src=V2ElekModel(n);if(!src)return false;f.y=0f;f.Normalize();
        var o=(GameObject)UnityEngine.Object.Instantiate(src);o.name="BRAXHORN "+n;o.transform.SetParent(goodsInst?goodsInst:g1Goods,false);
        o.transform.position=Wld(p);o.transform.rotation=root.rotation*Quaternion.LookRotation(f,Vector3.up)*Quaternion.Euler(-pochyl,0f,0f);o.transform.localScale=src.transform.localScale*(K*skala);
        foreach(var c in o.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
        var lod=o.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.018f,o.GetComponentsInChildren<Renderer>(true))});lod.RecalculateBounds();V2ElekSztuk++;return true;
    }
    static bool V2Urzadzenie(string rodzaj,Vector3 p,Vector3 f)
    {
        if(!G1V2)return false;int h=Math.Abs(Mathf.RoundToInt(p.x*7.3f+p.z*4.9f+p.y*3.1f));f.y=0f;f.Normalize();var b=Vector3.Cross(Vector3.up,f).normalized;
        switch(rodzaj)
        {
            case "Laptop":return V2Postaw("LAPTOP_"+new[]{"GAMING","SILVER","GOLD"}[h%3],p,f);
            case "Phone":
                if(!V2Postaw(new[]{"PHONE","PHONE_SILVER","PHONE_SPORT"}[h%3],p+Vector3.up*.100f-f*.004f,f,16f))return false;
                m.RoundedBox(eKey,p+Vector3.up*.012f,new Vector3(.085f,.024f,.07f),.006f,Quaternion.LookRotation(f,Vector3.up),2);return true;
            case "Headphones":return V2Postaw("STUDIO_HEADPHONES",p,f);
            case "Speaker":return h%4==3?V2Postaw("RADIO_DAB",p,f):V2Postaw("SPEAKER",p,f);
            case "Console":if(!V2Postaw("PLAY_CONSOLE",p,f))return false;V2Postaw("PLAY_CONTROLLER",p+b*.27f+f*.03f,f);return true;
        }
        return false;
    }
    // telewizor najbliższy szerokością; ścienny wisi na ścianie, stojący stoi na nogach
    static bool V2Telewizor(Vector3 c,Vector3 n,float w,bool nogi,float yStop)
    {
        if(!G1V2||w<.8f)return false;var L=nogi?new[]{("VISION_43",.966f),("VISION_55",1.232f),("VISION_65",1.452f),("VISION_85",1.896f)}:new[]{("VISION_WALL_75",1.67f),("VISION_WALL_85",1.89f),("VISION_WALL_98",2.178f),("VISION_WALL_115",2.554f)};
        string naj=null;float r=9f;foreach(var (a,s) in L){float d=s>w+.12f?9f:Mathf.Abs(s-w);if(d<r){r=d;naj=a;}}if(naj==null)naj=nogi?"VISION_43":null;if(naj==null)return false;
        n.y=0f;n.Normalize();return nogi?V2Postaw(naj,new Vector3(c.x,yStop,c.z),n):V2Postaw(naj,c-n*.09f,n);
    }
    static void G1Tv(Vector3 p,Vector3 f,float cale,int k,bool stoi,string nazwa,Material obraz)
    {
        float w=cale*.0254f*.8716f+.02f;if(G1V2&&V2Telewizor(stoi?p:p+f.normalized*.09f,f,stoi?w:Mathf.Max(1.60f,w),stoi,p.y))return;BraxKatalog.Tv(Kat(),p,f,cale,k,stoi,nazwa,obraz);
    }
}

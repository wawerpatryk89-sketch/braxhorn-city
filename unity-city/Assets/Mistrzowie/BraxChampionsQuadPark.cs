using System.Collections.Generic;
using UnityEngine;

public sealed class BraxChampionsQuadPark : MonoBehaviour
{
    public Transform obiekt;
    public Vector3[] bramki;
    public float skala, poziom;
    public Material woda;
    readonly Dictionary<BraxChampionsKlad,Pose> miejsca=new Dictionary<BraxChampionsKlad,Pose>();
    readonly List<Transform> dysze=new List<Transform>();
    BraxChampionsKlad sledzony,oddawany;
    float od,mycie,hamulec,potwierdz,zwrot,rekord,brud=-1;
    int cel=-1;
    bool serwis,umyty;
    string napis;
    Vector3 poprzedni;
    const string Klucz="BH_QUAD_SLALOM_8";
    void Start()
    {
        rekord=PlayerPrefs.GetFloat(Klucz,0);
        foreach(var q in obiekt.GetComponentsInChildren<BraxChampionsKlad>(true))
            if(!q.tylkoRywal && q.numerParku>0) miejsca[q]=new Pose(q.transform.position,q.transform.rotation);
    }
    void Woda(float t)
    {
        if(t>0 && dysze.Count==0)
        {
            for(int i=0;i<8;i++)
            {
                var go=new GameObject("Natrysk");
                go.transform.SetParent(transform,false);
                var lr=go.AddComponent<LineRenderer>(); lr.positionCount=3;
                lr.useWorldSpace=true;lr.sharedMaterial=woda;lr.startWidth=.028f*skala;lr.endWidth=.091f*skala;
                lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                dysze.Add(lr.transform);
            }
        }
        for(int i=0;i<dysze.Count;i++)
        {
            dysze[i].gameObject.SetActive(t>0);
            if(t<=0)continue;
            float bok=i<4?-1:1;
            var a=new Vector3(-96+1.85f*bok,poziom+.575f+.49f*(i%4),985);
            var b=new Vector3(-96+bok*.45f,poziom+.38f+.14f*(i%4),985+.85f*Mathf.Sin(t*4.8f+i*.53f));
            var lr=dysze[i].GetComponent<LineRenderer>();
            lr.SetPosition(0,a*skala);lr.SetPosition(1,((a+b)*.5f+Vector3.up*.12f)*skala);lr.SetPosition(2,b*skala);
        }
    }
    public static bool Przejazd(Vector3 a, Vector3 b, Vector3 p, int i)
    {
        float d=i<5?-1f:1f;
        float od=i==5?p.z-a.z:(a.x-p.x)*d, doPkt=i==5?p.z-b.z:(b.x-p.x)*d;
        if (od>=0 || doPkt<0 || (a-b).sqrMagnitude>36) return false;
        Vector3 c=Vector3.Lerp(a,b,-od/(doPkt-od));
        return Mathf.Abs(i==5?c.x-p.x:c.z-p.z)<=1.15f;
    }
    void Proba(BraxChampionsKlad q,Vector3 p)
    {
        if(p.x< -147 || p.x> -107 || p.z<976 || p.z>998 || Time.time-od>120) cel=-1;
        if (cel<0 && Przejazd(poprzedni,p,bramki[0],0))
        { od=Time.time;cel=1;hamulec=0; }
        if(cel<0)return;
        for(int i=cel;i<bramki.Length;i++)
        {
            if(!Przejazd(poprzedni,p,bramki[i],i))continue;
            if(i!=cel) { cel=-1;BraxChampionsGry.Pokaz("POMINIĘTA BRAMKA · WRÓĆ NA START",2);return; }
            cel++;break;
        }
        float czas=Time.time-od;
        bool meta=cel==bramki.Length;
        napis=(meta?"ZATRZYMAJ W POLU":"SLALOM  "+(cel-1)+"/8")+"     "+BraxChampionsTorCzas.Czas(czas);
        bool stop=meta && p.x>=-116.5f && p.x<=-110.5f && p.z>=979 && p.z<=984.5f && q.NaZiemi && q.Szybkosc<1;
        hamulec=stop?hamulec+Time.deltaTime:0;
        if (hamulec<.8f)return;
        cel=-1;napis=null;
        if(rekord<=0 || czas<rekord){rekord=czas; PlayerPrefs.SetFloat(Klucz,czas);PlayerPrefs.Save();}
        BraxChampionsGry.Pokaz("SLALOM  "+BraxChampionsTorCzas.Czas(czas)+"   REKORD  "+BraxChampionsTorCzas.Czas(rekord),5);
    }
    bool Zajete(BraxChampionsKlad q,Pose p)
    {
        foreach(var c in Physics.OverlapBox(p.position+Vector3.up*.65f*skala,new Vector3(.72f,.46f,1.09f)*skala,p.rotation,~0,QueryTriggerInteraction.Ignore))
            if(!c.transform.IsChildOf(q.transform))return true;
        return false;
    }
    void Update()
    {
        if(oddawany && Time.time>=zwrot)
        {
            var m=miejsca[oddawany];
            if(!oddawany.Zajety && !Zajete(oddawany,m))
            {
                oddawany.Ustaw(m.position,m.rotation,Vector3.zero);oddawany.OddajKlucz();
                BraxChampionsGry.Pokaz("ZWROT PRZYJĘTY",2);
            }
            else BraxChampionsGry.Pokaz("ZWROT NIEUDANY · NAJEM POZOSTAJE AKTYWNY",3);
            oddawany=null;
        }
        var q=BraxChampionsKlad.Jedzie;
        if(sledzony!=q)
        {
            sledzony=q;cel=-1;serwis=false;napis=null;potwierdz=mycie=0;umyty=false;brud=-1;Woda(0);
            if(q)poprzedni=q.transform.position/skala;
        }
        if(!q || !miejsca.ContainsKey(q))return;
        var p=q.transform.position/skala;
        napis=null; Proba(q,p);poprzedni=p;
        bool stop=q.NaZiemi && q.Szybkosc<1 && Mathf.Abs(p.z-985)<2.1f;
        serwis=stop && Mathf.Abs(p.x+90)<1.02f;
        if(!serwis)potwierdz=0;
        if(stop && Mathf.Abs(p.x+96)<.83f)
        {
            mycie+=Time.deltaTime;
            if(mycie>1 && !umyty)
            {
                Woda(mycie);
                q.Brud=Mathf.MoveTowards(q.Brud,0,Time.deltaTime/6);
                if(mycie>=7){umyty=true;Woda(0);}
            }
            napis=umyty?"CZYSTY · WYJAZD":mycie<1?"MYJNIA · PRZYGOTOWANIE":"MYCIE   "+Mathf.CeilToInt(7-mycie)+" S";
        }
        else if(mycie>0){mycie=0;umyty=false;Woda(0);}
        if(Mathf.Abs(brud-q.Brud)>.047f || (q.Brud==0 && brud!=0))
        {
            brud=q.Brud;q.ZabarwBloto(brud);
        }
        if(serwis) napis="PODPARCIE  "+q.Podparcie+"/4   ·   BRUD  "+Mathf.RoundToInt(q.Brud*100)+"%   ·   "+Mathf.CeilToInt(q.Pozostalo/60)+" MIN";
    }
    void OnGUI()
    {
        if(string.IsNullOrEmpty(napis))return;
        float u=Mathf.Min(Screen.width/1120f,Screen.height/720f);
        var styl=new GUIStyle(GUI.skin.box){fontSize=Mathf.RoundToInt(21*u),alignment=TextAnchor.MiddleCenter};
        float x=Screen.width*.5f-265*u;
        GUI.Box(new Rect(x,15*u,530*u,60*u),napis,styl);
        if (!serwis || !sledzony) return;
        var g=new GUIStyle(GUI.skin.button){fontSize=Mathf.RoundToInt(20*u)};
        if(!GUI.Button(new Rect(x,82*u,530*u,58*u),Time.time<potwierdz?"POTWIERDŹ KONIEC NAJMU":"ODDAJ QUAD",g))return;
        if(potwierdz<=Time.time){potwierdz=Time.time+4;return;}
        potwierdz=0;
        if(Zajete(sledzony,miejsca[sledzony])){BraxChampionsGry.Pokaz("MIEJSCE POSTOJU ZAJĘTE",2);return;}
        if (sledzony.Zsiadz()){oddawany=sledzony;zwrot=Time.time+.56f;}
    }
}

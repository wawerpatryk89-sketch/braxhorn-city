using System;
using UnityEngine;

public sealed class BraxIsolaDoro : MonoBehaviour
{
    [Serializable] public class Stanowisko
    {
        public string id;
        public bool empty;
        public float[] center_Blender_m,size_Length_Beam_m;
    }
    [Serializable] public class Oferta
    {
        public string asset,title,listing_office,advert;
        public int numeric_price;
        public string[] vehicles_included;
        public bool live;
        public Stanowisko[] port;
    }
    public TextAsset oferta,opis;
    public GameObject[] wnetrza;
    public Oferta Dane {get;private set;}
    static BraxIsolaDoro aktywna;
    bool blisko=true;
    float nastepny;
    static readonly Vector3[] wyjscia={
        new Vector3(60,.95f,-4),new Vector3(56.4f,.95f,-8.3f),new Vector3(55.75f,.27f,-5)};
    public void Wczytaj()
    {
        Dane=JsonUtility.FromJson<Oferta>(oferta.text);
        if(Dane.asset!="ISOLA_DORO" || Dane.numeric_price!=49000000 || Dane.live ||
           Dane.vehicles_included.Length!=0 || Dane.port.Length!=3)throw new InvalidOperationException("Błąd oferty Isola V2.");
        for(int i=0;i<3;i++)
        {
            var b=Dane.port[i];
            if(!b.empty || b.id!="ABC"[i].ToString() || b.center_Blender_m.Length!=3 || b.size_Length_Beam_m.Length!=2)
                throw new InvalidOperationException("Błąd stanowiska wyspy "+i);
        }
    }
    void OnEnable(){Wczytaj();aktywna=this;}
    void OnDisable(){if(aktywna==this)aktywna=null;}
    void Update()
    {
        if(Time.unscaledTime<nastepny)return;
        nastepny=Time.unscaledTime+.5f;
        var player=BraxChampionsGry.Gracz;
        if(!player)return;
        float limit=blisko?180f:155f;
        bool teraz=transform.InverseTransformPoint(player.transform.position).sqrMagnitude<limit*limit;
        if(teraz==blisko)return;
        blisko=teraz;
        foreach(var strefa in wnetrza)if(strefa)strefa.SetActive(blisko);
    }
    // Używamy wyłącznie jednostki, którą gracz dopłynął. Nie zmieniamy portu zwrotu ani umowy.
    public static bool Pomost(BraxVessel v,out Vector3 keja)
    {
        keja=Vector3.zero;
        if(!aktywna || !v || string.IsNullOrEmpty(v.kodYachtClub) || Mathf.Abs(v.Speed)>BraxVessel.PredkoscPostoju)return false;
        int i="JLS".IndexOf(v.kodYachtClub[0]);
        if(i<0)return false;
        var t=aktywna.transform;
        var b=aktywna.Dane.port[i];
        Vector3 p=t.InverseTransformPoint(v.transform.position);
        float dx=Mathf.Abs(p.x-b.center_Blender_m[0]),dz=Mathf.Abs(p.z-b.center_Blender_m[1]);
        if(dx>3 || dz>4 || Mathf.Abs(p.y)>1)return false;
        var dir=t.InverseTransformDirection(v.transform.forward);
        float sine=Mathf.Abs(dir.x),cosine=Mathf.Abs(dir.z);
        float k=t.lossyScale.x;
        if(dx*2+(cosine*v.width+sine*v.length)/k>b.size_Length_Beam_m[1] ||
           dz*2+(cosine*v.length+sine*v.width)/k>b.size_Length_Beam_m[0])return false;
        keja=t.TransformPoint(wyjscia[i]);
        return true;
    }
}

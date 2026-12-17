using System;
using System.Collections;
using UnityEngine;

// Kontroler jednego poziomu Z935. Miejsca są obsługiwane przez akcję piętra,
// aby zapytanie z parteru nie znalazło krzesła na wyższej kondygnacji.
public sealed class BraxZ935Pietro : MonoBehaviour, IBraxInterakcja
{
    [Serializable] public class Przejscie
    {
        public Transform skrzydlo;
        public Vector3 prog;
        public string opis;
        public float przesuw;
        public bool cela;
        [NonSerialized] public bool ruch, otwarte;
    }
    [Serializable] public class Punkt
    {
        public Vector3 lokalnie;
        public BraxSeat miejsce;
        public string opis;
        public bool pc;
    }
    public string id, nazwa;
    public Przejscie[] drzwi;
    public Punkt[] punkty;
    int terminal = -1;
    Vector3 Lokalnie(Vector3 p) => transform.InverseTransformPoint(p);
    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        terminal = -1;
        StopAllCoroutines();
        if (drzwi == null) return;
        foreach (var d in drzwi)
        {
            if (d.ruch && d.skrzydlo)
            {
                d.otwarte = true;
                d.skrzydlo.localPosition = d.prog + Vector3.right * d.przesuw;
            }
            d.ruch = false;
        }
    }
    static float Odleglosc(Vector3 a, Vector3 b)
    {
        float x = a.x-b.x, z = a.z-b.z;
        return x*x+z*z;
    }
    bool Widac(Vector3 p, Vector3 q)
    {
        p.y = q.y = 1.43f;
        return !Physics.Linecast(transform.TransformPoint(p), transform.TransformPoint(q),
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }
    int Znajdz(Vector3 pozycja, out string tekst)
    {
        tekst = "";
        Vector3 p = Lokalnie(pozycja);
        if (Mathf.Abs(p.y) > 1.25f || Mathf.Abs(p.x)>10.6f || p.z<0 || p.z>13.1f) return -1;
        if (terminal>=0 && Odleglosc(p,punkty[terminal].lokalnie)<4f)
        {
            tekst="ZAMKNIJ KOMPUTER";
            return -2;
        }
        for (int i=0; i<drzwi.Length; ++i)
        {
            var d = drzwi[i];
            if (d.ruch || Mathf.Abs(p.x-d.prog.x)>.97f || Mathf.Abs(p.z-d.prog.z)>1.26f) continue;
            if (d.otwarte && WProgu(d,p)) continue;
            tekst=(d.otwarte ? "ZAMKNIJ  " : "OTWÓRZ  ")+d.opis;
            return i;
        }
        int wybor=-1;
        float min=2.25f;
        for (int i=0; i<punkty.Length; ++i)
        {
            var q = punkty[i];
            float od = Odleglosc(p,q.lokalnie);
            if (od>=min || (!q.pc && (!q.miejsce || q.miejsce.Occupied)) || !Widac(p,q.lokalnie)) continue;
            wybor=drzwi.Length+i;
            tekst=q.pc ? "KOMPUTER" : (q.miejsce.lie ? "POŁÓŻ SIĘ  " : "USIĄDŹ  ")+q.opis;
            min=od;
        }
        return wybor;
    }
    public string Kontekst(Vector3 p) { Znajdz(p, out var t); return t; }
    public bool Wykonaj(Vector3 p)
    {
        int j=Znajdz(p,out _);
        if (j==-1) return false;
        if (j==-2) { terminal=-1; return true; }
        if (j<drzwi.Length) { StartCoroutine(Przesun(drzwi[j])); return true; }
        int i=j-drzwi.Length;
        if (punkty[i].pc) { terminal=i; return true; }
        var g=BraxChampionsGry.Gracz;
        if (!g || g.seat) return false;
        punkty[i].miejsce.Use(g);
        return true;
    }
    static bool WProgu(Przejscie d, Vector3 p) =>
        Mathf.Abs(p.y)<1.45f && Mathf.Abs(p.x-d.prog.x)<1.11f && Mathf.Abs(p.z-d.prog.z)<.53f;
    IEnumerator Przesun(Przejscie d)
    {
        d.ruch=true;
        var start=d.skrzydlo.localPosition;
        var bok=d.prog+Vector3.right*d.przesuw;
        bool otworz=!d.otwarte;
        for (float t=0; t<1f; t+=Time.deltaTime/.62f)
        {
            var g=BraxChampionsGry.Gracz;
            if (!otworz && g && WProgu(d,Lokalnie(g.transform.position)))
            {
                otworz=true;
                start=d.skrzydlo.localPosition;
                t=0;
            }
            d.skrzydlo.localPosition=Vector3.Lerp(start,otworz ? bok : d.prog,Mathf.SmoothStep(0,1,t));
            yield return null;
        }
        d.skrzydlo.localPosition=otworz ? bok : d.prog;
        d.otwarte=otworz;
        d.ruch=false;
    }
    void Update()
    {
        if (terminal<0) return;
        var g=BraxChampionsGry.Gracz;
        if (!g) { terminal=-1; return; }
        Vector3 p=Lokalnie(g.transform.position);
        if (Mathf.Abs(p.y)>1.25f || Odleglosc(p,punkty[terminal].lokalnie)>=4f) terminal=-1;
    }
    void OnGUI()
    {
        if (terminal<0) return;
        var stara=GUI.matrix;
        float k=Mathf.Min(Screen.width/760f,Screen.height/530f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f-314*k,Screen.height*.5f-196*k,0),Quaternion.identity,Vector3.one*k);
        try
        {
            int wolne=0, miejsca=0, lozka=0;
            foreach (var q in punkty)
            {
                if (!q.miejsce) continue;
                miejsca++;
                if (q.miejsce.lie) lozka++;
                if (!q.miejsce.Occupied) wolne++;
            }
            var styl=new GUIStyle(GUI.skin.label){fontSize=20};
            var button=new GUIStyle(GUI.skin.button){fontSize=21};
            var color=GUI.color;
            GUI.color=new Color(.035f,.095f,.15f,.98f);
            GUI.DrawTexture(new Rect(0,0,628,395),Texture2D.whiteTexture);
            GUI.color=color;
            styl.normal.textColor=new Color(.55f,.88f,.81f);
            GUI.Label(new Rect(26,16,571,35),(id[0]=='H' ? "SZPITAL MIEJSKI" : "KOMISARIAT POLICJI")+"     /     0"+id[1],styl);
            styl.fontSize=26; styl.normal.textColor=Color.white;
            GUI.Label(new Rect(26,53,580,43),nazwa,styl);
            styl.fontSize=19;
            GUI.Label(new Rect(26,102,579,30),"Wolne miejsca   "+wolne+" / "+miejsca+"      •      Leżące ogółem   "+lozka,styl);
            int n=0;
            foreach (var d in drzwi)
            {
                float y=145+34*n++;
                GUI.Label(new Rect(26,y,405,32),d.opis,styl);
                GUI.Label(new Rect(455,y,162,32),d.ruch ? "W RUCHU" : d.otwarte ? "OTWARTE" : "ZAMKNIĘTE",styl);
            }
            if (GUI.Button(new Rect(27,326,574,48),"Zakończ",button)) terminal=-1;
        }
        finally { GUI.matrix=stara; }
    }
}

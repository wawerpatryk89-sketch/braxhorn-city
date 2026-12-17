using System;
using UnityEngine;

// Whole-group staging shares the same native actors and collision checked routes
// as races. There is no second roster, no invisible completion or timed teleport.
public sealed partial class BraxObozLiga
{
    public bool ScenaDnia { get; private set; }
    readonly bool[] uCeluDnia=new bool[BraxLigaTabela.Limit];
    Vector3[] celeDnia;
    Quaternion[] obrotyDnia;
    Vector3[][] drogiDnia;
    int[] odcinekDnia;
    bool[] maTraseDnia;
    float[] ponowTrasePo;
    float czasDojscia;
    bool bladDojscia;
    BraxObozLozko[] wyjscieDnia;
    bool powrotDoLozek,wejscieDoStolowki,wyjscieZeStolowki;
    readonly RaycastHit[] testSkrzydla = new RaycastHit[24];
    // The porch step is climbed by the normal movement solver. Only
    // moving leaves should block this advance check above the ground.
    bool SkrzydloNaDrodze(int i,BraxCityDoor door,Vector3 delta,out RaycastHit leaf)
    {
        leaf=default;
        if(!door||door.leaves==null||delta.sqrMagnitude<=.0001f)return false;
        var start=Aktor(i).position;
        int n=Physics.CapsuleCastNonAlloc(start+Vector3.up*.36f*K,start+Vector3.up*1.5f*K,
            .29f*K,delta.normalized,testSkrzydla,delta.magnitude+.35f*K,WarstwyZajec,QueryTriggerInteraction.Ignore);
        for(int j=0;j<n;j++)
        {
            var hit=testSkrzydla[j];
            foreach(var t in door.leaves)
                if(t&&hit.collider&&hit.collider.transform.IsChildOf(t)){leaf=hit;return true;}
        }
        return false;
    }
    readonly float[] przyLozkuOd=new float[BraxLigaTabela.Limit];
    public bool PrzyLozku(int i)=>ScenaDnia&&powrotDoLozek&&i>=0&&i<T.N&&uCeluDnia[i];
    readonly bool[] opisanoPostoj=new bool[BraxLigaTabela.Limit];
    readonly float[] ostatniPostep=new float[BraxLigaTabela.Limit];
    readonly float[] najmniejDoZakretu=new float[BraxLigaTabela.Limit];
    public int OdcinekDnia(int i)=>ScenaDnia&&celeDnia!=null?odcinekDnia[i]:-1;
    // Leave a walking gap on the shared aisle. The door and body sweeps
    // still decide whether either athlete may take the next step.
    public bool CzekaWDomku(int i)
    {
        if(!ScenaDnia||powrotDoLozek||wyjscieDnia==null||i<=0||i>=T.N||(i&1)==0||
           odcinekDnia[i]!=0||odcinekDnia[i-1]>0)return false;
        var leader=Aktor(i-1);
        var start=wyjscieDnia[i-1].wyjscie;
        if(!leader||!start)return true;
        Vector3 aisle=Vector3.ProjectOnPlane(wyjscieDnia[i-1].przejscie.position-start.position,Vector3.up);
        return Vector3.Dot(leader.position-start.position,aisle.normalized)<1.25f*K;
    }
    public bool ZastojDnia {get;private set;}
    void RaportPostoju(int i,string przeszkoda,Vector3 cel)
    {
        if(opisanoPostoj[i]||celeDnia==null)return;
        opisanoPostoj[i]=true;
        Debug.LogWarning($"OBOZ_POSTOJ zawodnik={BraxLigaTabela.Imiona[i]} odcinek={odcinekDnia[i]} z={Aktor(i).position:F3} cel={cel:F3} przeszkoda={przeszkoda}");
    }
    bool OdcinekDomku(int i)=>wyjscieDnia!=null && (powrotDoLozek?odcinekDnia[i]>0:odcinekDnia[i]<3);
    bool WStolowce(int i)=>wejscieDoStolowki&&odcinekDnia[i]>1 || wyjscieZeStolowki&&odcinekDnia[i]<5;
    bool WytyczOdcinek(int i)
    {
        var punkt=drogiDnia[i][odcinekDnia[i]];
        if(!OdcinekDomku(i)&&!WStolowce(i))return DrogaDoBiegu(i,punkt);
        // Walk the authored centreline. A navmesh baked against closed
        // leaves can otherwise snap the threshold to the wrong side.
        // Each step still uses the ordinary sweeps, floor and crowd checks.
        var state=obwody[i];
        state.odleglosc=float.PositiveInfinity;state.bezPostepu=0f;
        state.zakrety=Array.Empty<Vector3>();state.zakret=0;
        return ZawodyPrzejely(i);
    }
    void NowyOdcinek(int i)
    {
        ostatniPostep[i]=czasDojscia;najmniejDoZakretu[i]=float.PositiveInfinity;
        opisanoPostoj[i]=false;ponowTrasePo[i]=czasDojscia;
        maTraseDnia[i]=WytyczOdcinek(i);
    }
    public bool GrupaNaMiejscu
    {
        get {if(!ScenaDnia||celeDnia==null)return false;for(int i=0;i<T.N;i++)if(!uCeluDnia[i])return false;return true;}
    }
    public bool DojscieZablokowane=>bladDojscia;
    public int OsobNaMiejscu
    {get {int n=0;for(int i=0;i<T.N;i++)if(uCeluDnia[i])n++;return n;}}
    public Transform ModelZawodnika(int i)
    {
        if(i<0||i>=T.N)return null;
        return i==gra&&i==0?Gracz.poza.transform:i==rywal&&i==1&&!partnerSamodzielny?Partner.poza.transform:modele[i].transform;
    }
    public BraxObozRuchLigi RuchSceny(int i)=>ruchZawodow!=null&&i>=0&&i<T.N?ruchZawodow[i]:null;

    public void PrzygotujObsadePoWczytaniu(Transform trener)
    {
        if(ustawieni||!MiejscaPrzedTrenerem(trener,out var p,out var q))return;
        ustawieni=true;
        for(int i=0;i<T.N;i++)
        {
            miejsca[i]=p[i];kierunki[i]=q[i];
            if(i!=T.zawodnik&&i!=T.partner)dom[i].SetPositionAndRotation(p[i],q[i]);
        }
        Partner.Postaw(p[T.partner],trener.position);Obsada();
    }
    public bool PrzejmijSceneDnia()
    {
        if(ScenaDnia)return true;
        if(wRingu||!Gracz.Gotowy||!Partner.Gotowa||BraxObozWyscig.Trwa)return false;
        ZatrzymajZajecia();zbiorkaTrwa=false;ustawieni=true;Obsada();
        for(int i=0;i<T.N;i++)
        {
            if(ZajmijDoBiegu(i,out var actor,out var motion))continue;
            for(int j=0;j<i;j++)OddajPoBiegu(j);
            Partner.ProwadzonyPrzezLige=false;
            Debug.LogWarning("OBÓZ · nie można przejąć modelu: "+BraxLigaTabela.Imiona[i]);return false;
        }
        ScenaDnia=true;
        Gracz.PrzywrocSpoczynek();Partner.PrzywrocSpoczynek();
        for(int i=0;i<T.N;i++)RuchSceny(i)?.PrzywrocSpoczynek();
        Gracz.ProwadzonyPrzezLige=true;Partner.ProwadzonyPrzezLige=true;walka.gracz.ProwadzonyPrzezLige=true;
        if(walka.gracz.body)walka.gracz.body.enabled=false;
        bladDojscia=ZastojDnia=false;
        Array.Clear(uCeluDnia,0,uCeluDnia.Length);
        return true;
    }
    public void OddajSceneDnia()
    {
        if(!ScenaDnia)return;
        for(int i=0;i<T.N;i++)OddajPoBiegu(i);
        ScenaDnia=false;wyjscieDnia=null;powrotDoLozek=wejscieDoStolowki=wyjscieZeStolowki=false;ZastojDnia=bladDojscia=false;celeDnia=null;obrotyDnia=null;zbiorkaTrwa=false;
        Gracz.ProwadzonyPrzezLige=false;Partner.ProwadzonyPrzezLige=false;walka.gracz.ProwadzonyPrzezLige=false;
        if(walka.gracz.body)walka.gracz.body.enabled=true;
        walka.gracz.PrzywrocPoBiezni();Obsada();
    }
    public bool RozpocznijDojscie(Vector3[] cele,Quaternion[] kierunkiCelu)
    {
        if(cele==null||cele.Length!=T.N)return false;
        var paths=new Vector3[T.N][];
        for(int i=0;i<T.N;i++)paths[i]=new[]{cele[i]};
        return RozpocznijDrogiDnia(paths,kierunkiCelu);
    }
    public bool RozpocznijDrogiDnia(Vector3[][] drogi,Quaternion[] kierunkiCelu,BraxObozLozko[] domki=null,bool powrot=false,bool doStolu=false,bool odStolu=false)
    {
        if(drogi==null||kierunkiCelu==null||drogi.Length!=T.N||kierunkiCelu.Length!=T.N)return false;
        for(int i=0;i<T.N;i++)if(drogi[i]==null||drogi[i].Length==0)return false;
        if(powrot&&domki==null)return false;
        if(domki!=null&&(domki.Length!=T.N||T.N%2!=0))return false;
        if(domki!=null)for(int i=0;i<T.N;i++)if(!domki[i]||drogi[i].Length!=4)return false;
        if(doStolu||odStolu)
        {
            if(doStolu&&odStolu||domki!=null)return false;
            for(int i=0;i<T.N;i++)if(drogi[i].Length!=(doStolu?7:6))return false;
        }
        if(!PrzejmijSceneDnia())return false;
        wejscieDoStolowki=doStolu;wyjscieZeStolowki=odStolu;
        wyjscieDnia=domki;powrotDoLozek=powrot;ZastojDnia=false;
        celeDnia=new Vector3[T.N];drogiDnia=new Vector3[T.N][];odcinekDnia=new int[T.N];
        maTraseDnia=new bool[T.N];ponowTrasePo=new float[T.N];
        obrotyDnia=(Quaternion[])kierunkiCelu.Clone();czasDojscia=0f;bladDojscia=false;
        for(int i=0;i<T.N;i++)
        {
            drogiDnia[i]=(Vector3[])drogi[i].Clone();celeDnia[i]=drogi[i][drogi[i].Length-1];
            uCeluDnia[i]=false;NowyOdcinek(i);
            if(!maTraseDnia[i])bladDojscia=true;
        }
        // Accepted routes may wait for a door or another athlete. A missing
        // path never completes a stage, and is retried without resetting others.
        return true;
    }
    public bool KrokDojscia(float dt,bool odKonca=false)
    {
        if(!ScenaDnia||celeDnia==null)return false;
        czasDojscia+=dt;bladDojscia=false;
        for(int i=0;i<T.N;i++)
        {
            // At the canteen exit let the guests nearest the aisle lead.
            int kolejnosc=odKonca?T.N-1-i:i;
            if(PrzyLozku(i))
            {
                // An early arrival sits on their own bed while others walk.
                float sit=.55f*Mathf.SmoothStep(0f,1f,(czasDojscia-przyLozkuOd[i])/1.32f);
                if(RuchSceny(i)?.PozaOdpoczynku(wyjscieDnia[i].miejsce,sit,dt)!=true)
                {ZastojDnia=true;RaportPostoju(i,"siad na łóżku",celeDnia[i]);}
                continue;
            }
            if(uCeluDnia[i]||czasDojscia<kolejnosc*(odKonca?.52f:.28f)){RuchSceny(i)?.Spoczynek(dt);continue;}
            // Front benches fill outside-in, then empty inside-out. Wait
            // at the assigned place, not in the 90 cm doorway. Waiting is
            // not a blocked path; the leader retains its own stall timeout.
            if(wejscieDoStolowki&&i>0&&odcinekDnia[i]==1&&odcinekDnia[i-1]<4 ||
               wyjscieZeStolowki&&i+1<T.N&&odcinekDnia[i]==0&&odcinekDnia[i+1]<3)
            {ostatniPostep[i]=czasDojscia;RuchSceny(i)?.Spoczynek(dt);continue;}
            if(CzekaWDomku(i))
            {ostatniPostep[i]=czasDojscia;RuchSceny(i)?.Spoczynek(dt);continue;}
            var target=drogiDnia[i][odcinekDnia[i]];
            if(czasDojscia-ostatniPostep[i]>=9f)
            {ZastojDnia=true;RaportPostoju(i,"brak postępu",target);}
            if(OdcinekDomku(i)&&odcinekDnia[i]==1)
            {
                var b=wyjscieDnia[i];
                if(b.drzwiSterownik)b.drzwiSterownik.PodtrzymajOtwarcie(Aktor(i).position);
                // IsOpen is a requested angle. Wait for the real opening.
                var v=b.prog.position-Aktor(i).position;v.y=0;
                if(SkrzydloNaDrodze(i,b.drzwiSterownik,v,out var leaf))
                {
                    if(czasDojscia-ostatniPostep[i]>2f)RaportPostoju(i,leaf.collider.name,target);
                    RuchSceny(i)?.Spoczynek(dt);continue;
                }
            }
            if(!maTraseDnia[i])
            {
                if(czasDojscia>=ponowTrasePo[i]){maTraseDnia[i]=WytyczOdcinek(i);ponowTrasePo[i]=czasDojscia+1f;}
                if(!maTraseDnia[i])
                {
                    if(czasDojscia-ostatniPostep[i]>=2f)RaportPostoju(i,"brak trasy",target);
                    bladDojscia=true;RuchSceny(i)?.Spoczynek(dt);continue;
                }
            }
            var d=Vector3.ProjectOnPlane(target-Aktor(i).position,Vector3.up);
            var q=odcinekDnia[i]==drogiDnia[i].Length-1?obrotyDnia[i]:d.sqrMagnitude>.0001f?Quaternion.LookRotation(d):Aktor(i).rotation;
            int poprzedniZakret=obwody[i].zakret;
            if(PodejdzDoBiegu(i,target,q,dt,OdcinekDomku(i)||powrotDoLozek||WStolowce(i)))
            {
                odcinekDnia[i]++;
                if(odcinekDnia[i]>=drogiDnia[i].Length)
                {uCeluDnia[i]=true;przyLozkuOd[i]=czasDojscia;}
                else NowyOdcinek(i);
            }
            else
            {
                var state=obwody[i];
                if(state.zakret!=poprzedniZakret||state.odleglosc<najmniejDoZakretu[i]-.06f*K)
                {
                    ostatniPostep[i]=czasDojscia;najmniejDoZakretu[i]=state.odleglosc;
                    opisanoPostoj[i]=false;
                }
                // One replan cannot restart the independent recovery clock.
                if(BiegZablokowany(i)||state.bezPostepu>3f)
                {maTraseDnia[i]=false;bladDojscia=true;ponowTrasePo[i]=czasDojscia+.5f;}
            }
        }
        if(!GrupaNaMiejscu)return false;
        if(powrotDoLozek)
        {
            if(ZastojDnia)return false;
            for(int i=0;i<T.N;i++)if(czasDojscia-przyLozkuOd[i]<1.32f)return false;
        }
        ZastojDnia=false;
        return true;
    }
    public void SpoczynekGrupy(float dt)
    {if(ScenaDnia)for(int i=0;i<T.N;i++)RuchSceny(i)?.Spoczynek(dt);}

    public bool MiejscaPrzedTrenerem(Transform trener,out Vector3[] p,out Quaternion[] q)=>
        WyznaczSzereg(trener,T.N,out p,out q);
    // The editor checks the same ten destinations without loading PlayerPrefs.
    public static bool WyznaczSzereg(Transform trener,int liczba,out Vector3[] p,out Quaternion[] q)
    {
        if(liczba<1||liczba>BraxLigaTabela.Limit)
        {p=Array.Empty<Vector3>();q=Array.Empty<Quaternion>();return false;}
        p=new Vector3[liczba];q=new Quaternion[liczba];
        if(!trener)return false;
        for(int proba=0;proba<3;proba++)
        {
            bool wolne=true;
            for(int i=0;i<liczba;i++)
            {
                p[i]=trener.position+trener.forward*(4.2f+proba*1.4f)*K+trener.right*((i-(liczba-1)*.5f)*1.1f*K);
                if(!Wolne(ref p[i])){wolne=false;break;}
                q[i]=Quaternion.LookRotation(Vector3.ProjectOnPlane(trener.position-p[i],Vector3.up));
            }
            if(wolne)return true;
        }
        return false;
    }
    public bool RozpocznijZbiorkePieszo(Transform trener)
    {
        if(!MiejscaPrzedTrenerem(trener,out var p,out var q)||!RozpocznijDojscie(p,q))return false;
        for(int i=0;i<T.N;i++){miejsca[i]=p[i];kierunki[i]=q[i];}
        zbiorkaTrwa=true;return true;
    }
    public void Spij(BraxObozLozko[] lozka,float udzial,float dt,bool pierwszyStart=false)
    {
        if(!ScenaDnia||lozka==null||lozka.Length!=T.N)return;
        for(int i=0;i<T.N;i++)
        {
            var l=lozka[i];if(!l||!l.miejsce)continue;
            if(pierwszyStart)
            {
                var p=l.wyjscie?l.wyjscie.position:l.miejsce.transform.position;
                var facing=Vector3.ProjectOnPlane(p-l.miejsce.transform.position,Vector3.up);
                UstawDoBiegu(i,p,facing.sqrMagnitude>.0001f?Quaternion.LookRotation(facing):l.miejsce.transform.rotation);
            }
            RuchSceny(i)?.PozaOdpoczynku(l.miejsce,udzial,dt);
        }
    }
    public void SiedzPrzyOgnisku(BraxObozMiejsceOgniska[] miejscaOgniska,float udzial,float dt)
    {
        if(!ScenaDnia||miejscaOgniska==null||miejscaOgniska.Length!=T.N)return;
        for(int i=0;i<T.N;i++)if(miejscaOgniska[i]&&miejscaOgniska[i].miejsce)
            RuchSceny(i)?.PozaOdpoczynku(miejscaOgniska[i].miejsce,udzial,dt);
    }
    public bool PrzyjmijUpomnienie(int i)
    {
        if(i<0||i>=T.N||wRingu||ZawodyPrzejely(i)&&!ScenaDnia)return false;
        if(ScenaDnia)return RuchSceny(i)!=null&&RuchSceny(i).OtrzymajCios();
        if(i==gra)return Gracz.OtrzymajCios();
        if(i==rywal&&!partnerSamodzielny)return Partner.OtrzymajCios();
        return RuchZawodnika(i)!=null&&RuchZawodnika(i).OtrzymajCios();
    }
}

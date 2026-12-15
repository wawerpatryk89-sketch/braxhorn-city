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
            Debug.LogWarning("OBÓZ · nie można przejąć modelu: "+BraxLigaTabela.Imiona[i]);return false;
        }
        ScenaDnia=true;
        Gracz.PrzywrocSpoczynek();Partner.PrzywrocSpoczynek();
        for(int i=0;i<T.N;i++)RuchSceny(i)?.PrzywrocSpoczynek();
        Gracz.ProwadzonyPrzezLige=true;Partner.ProwadzonyPrzezLige=true;walka.gracz.ProwadzonyPrzezLige=true;
        if(walka.gracz.body)walka.gracz.body.enabled=false;
        return true;
    }
    public void OddajSceneDnia()
    {
        if(!ScenaDnia)return;
        for(int i=0;i<T.N;i++)OddajPoBiegu(i);
        ScenaDnia=false;celeDnia=null;obrotyDnia=null;zbiorkaTrwa=false;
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
    public bool RozpocznijDrogiDnia(Vector3[][] drogi,Quaternion[] kierunkiCelu)
    {
        if(drogi==null||kierunkiCelu==null||drogi.Length!=T.N||kierunkiCelu.Length!=T.N)return false;
        for(int i=0;i<T.N;i++)if(drogi[i]==null||drogi[i].Length==0)return false;
        if(!PrzejmijSceneDnia())return false;
        celeDnia=new Vector3[T.N];drogiDnia=new Vector3[T.N][];odcinekDnia=new int[T.N];
        maTraseDnia=new bool[T.N];ponowTrasePo=new float[T.N];
        obrotyDnia=(Quaternion[])kierunkiCelu.Clone();czasDojscia=0f;bladDojscia=false;
        for(int i=0;i<T.N;i++)
        {
            drogiDnia[i]=(Vector3[])drogi[i].Clone();celeDnia[i]=drogi[i][drogi[i].Length-1];
            uCeluDnia[i]=false;maTraseDnia[i]=DrogaDoBiegu(i,drogiDnia[i][0]);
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
            if(uCeluDnia[i]||czasDojscia<kolejnosc*(odKonca?.52f:.28f)){RuchSceny(i)?.Spoczynek(dt);continue;}
            var target=drogiDnia[i][odcinekDnia[i]];
            if(!maTraseDnia[i])
            {
                if(czasDojscia>=ponowTrasePo[i]){maTraseDnia[i]=DrogaDoBiegu(i,target);ponowTrasePo[i]=czasDojscia+1f;}
                if(!maTraseDnia[i]){bladDojscia=true;RuchSceny(i)?.Spoczynek(dt);continue;}
            }
            var d=Vector3.ProjectOnPlane(target-Aktor(i).position,Vector3.up);
            var q=odcinekDnia[i]==drogiDnia[i].Length-1?obrotyDnia[i]:d.sqrMagnitude>.0001f?Quaternion.LookRotation(d):Aktor(i).rotation;
            if(PodejdzDoBiegu(i,target,q,dt))
            {
                odcinekDnia[i]++;
                if(odcinekDnia[i]>=drogiDnia[i].Length)uCeluDnia[i]=true;
                else maTraseDnia[i]=DrogaDoBiegu(i,drogiDnia[i][odcinekDnia[i]]);
            }
            else if(BiegZablokowany(i)){maTraseDnia[i]=false;bladDojscia=true;ponowTrasePo[i]=czasDojscia+1f;}
        }
        return GrupaNaMiejscu;
    }
    public void SpoczynekGrupy(float dt)
    {if(ScenaDnia)for(int i=0;i<T.N;i++)RuchSceny(i)?.Spoczynek(dt);}

    public bool MiejscaPrzedTrenerem(Transform trener,out Vector3[] p,out Quaternion[] q)
    {
        p=new Vector3[T.N];q=new Quaternion[T.N];
        if(!trener)return false;
        for(int proba=0;proba<3;proba++)
        {
            bool wolne=true;
            for(int i=0;i<T.N;i++)
            {
                p[i]=trener.position+trener.forward*(4.2f+proba*1.4f)*K+trener.right*((i-(T.N-1)*.5f)*1.1f*K);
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
                UstawDoBiegu(i,p,l.wyjscie?l.wyjscie.rotation:l.miejsce.transform.rotation);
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

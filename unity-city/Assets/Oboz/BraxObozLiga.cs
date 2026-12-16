using System;
using System.Collections.Generic;
using Braxhorn.Arena;
using UnityEngine;

// The two station controllers own the calibrated contact targets. The visible
// athlete follows them after station IK. Inside the ring the duel owns the
// selected athlete's native model, clips and contact bones directly.
[DefaultExecutionOrder(950)]
public sealed partial class BraxObozLiga : MonoBehaviour
{
    public BraxObozWalka walka;
    public BraxObozRozmowy Rozmowy { get; internal set; }
    public FighterDefinition[] dane;
    public FighterPosePlayer[] modele;
    public UnityEngine.AI.NavMeshData nawigacjaZajec;
    const float K=BraxObozZawodnik.K;
    BraxLigaTabela T=>BraxObozPlan.Liga;
    BraxObozZawodnik Gracz=>walka.brax;
    BraxObozNyxa Partner=>walka.nyxa;
    readonly Vector3[] miejsca=new Vector3[BraxLigaTabela.Limit];
    readonly Quaternion[] kierunki=new Quaternion[BraxLigaTabela.Limit];
    Transform[] dom;
    Renderer[][] sterowniki;
    Ruch[,] ruch;
    bool ustawieni,wRingu,zbiorkaTrwa,partnerSamodzielny;
    float partnerWrocPo;
    int gra=-1,rywal=-1;
    public bool ZbiorkaTrwa=>ustawieni&&zbiorkaTrwa;
    public void ZakonczZbiorke(){zbiorkaTrwa=false;}
    public FighterDefinition Dane(int strona)=>dane[strona==0?T.zawodnik:T.partner];
    public bool Wolni=>!ScenaDnia && !wRingu && !ZbiorkaTrwa && !BraxObozInstrukcja.Trwa && !BraxEkranStartowy.Czeka && Gracz.Gotowy && Partner.Gotowa && !Gracz.Przejete &&
        !Gracz.Zajete && !Partner.Przejeta && !Partner.NaLapach && !Partner.WDrodze && !walka.gracz.seat &&
        !BraxMinigra.Trwa && !BraxObozWahadlo.Trwa && !BraxObozCwiczenie.Trwa && !BraxObozWyscig.Trwa && !BraxObozBieznia.Trwa;

    sealed class Ruch
    {
        struct Kosc
        {
            public Transform od,do_;
            public Quaternion korekta;
        }
        readonly List<Kosc> mapa=new List<Kosc>();
        readonly Transform biodra,wzor;
        readonly Transform[,] stawy=new Transform[4,5];
        static Dictionary<string,Transform> Kosci(Transform model)
        {
            var wykaz=new Dictionary<string,Transform>();
            foreach(var t in model.GetComponentsInChildren<Transform>(true))
                if(t.name.StartsWith("mixamorig",StringComparison.Ordinal))wykaz[t.name]=t;
            return wykaz;
        }
        static Vector3 Os(Transform t)
        {
            for(int i=0;i<t.childCount;i++)
            {
                var b=t.GetChild(i);
                if(b.name.StartsWith("mixamorig",StringComparison.Ordinal) &&
                   (!t.name.EndsWith("Hand",StringComparison.Ordinal)||b.name.EndsWith("Middle1",StringComparison.Ordinal)))
                    return b.position-t.position;
            }
            return Vector3.zero;
        }
        public Ruch(Transform z,Transform doModelu)
        {
            var a=Kosci(z);var b=Kosci(doModelu);
            wzor=a["mixamorigHips"];biodra=b["mixamorigHips"];
            var doWspolnej=Quaternion.Inverse(z.parent.rotation);
            var zCelu=Quaternion.Inverse(doModelu.parent.rotation);
            // Bind matrices are read once, before any Start() samples an animation.
            foreach(var t in doModelu.GetComponentsInChildren<Transform>(true))
            {
                if(!a.TryGetValue(t.name,out var s))continue;
                var x=zCelu*Os(t);var y=doWspolnej*Os(s);
                var obr=x.sqrMagnitude>1e-8f&&y.sqrMagnitude>1e-8f?Quaternion.FromToRotation(x,y):Quaternion.identity;
                mapa.Add(new Kosc{od=s,do_=t,korekta=Quaternion.Inverse(doWspolnej*s.rotation)*obr*zCelu*t.rotation});
            }
            string[] pocz={"Arm","UpLeg"},srodek={"ForeArm","Leg"},koniec={"Hand","Foot"};
            for(int i=0;i<4;i++)
            {
                var l="mixamorig"+(i%2==0?"Left":"Right");int j=i/2;
                stawy[i,0]=b[l+pocz[j]];stawy[i,1]=b[l+srodek[j]];stawy[i,2]=b[l+koniec[j]];
                stawy[i,3]=a[l+koniec[j]];stawy[i,4]=a[l+srodek[j]];
            }
        }
        public void Pokaz(bool kontakt)
        {
            biodra.position=wzor.position;
            foreach(var k in mapa)k.do_.rotation=k.od.rotation*k.korekta;
            for(int i=kontakt?0:2;i<4;i++)
            {
                var a=stawy[i,0];var b=stawy[i,1];var c=stawy[i,2];
                var q=c.rotation;
                BraxObozPosilek.Ustaw(a,b,c,stawy[i,3].position,stawy[i,4].position-a.position);
                c.rotation=q;
            }
        }
    }

    void Awake()
    {
        if(!walka||dane==null||modele==null||dane.Length!=T.N||modele.Length!=T.N)
        {Debug.LogError("OBÓZ · niepełny skład Ligi");enabled=false;return;}
        dom=new Transform[T.N];ruch=new Ruch[T.N,2];
        sterowniki=new[]{Gracz.poza.GetComponentsInChildren<Renderer>(true),Partner.poza.GetComponentsInChildren<Renderer>(true)};
        for(int i=0;i<T.N;i++)
        {
            if(!dane[i]||dane[i].id!=BraxLigaTabela.Id[i]||!modele[i])throw new InvalidOperationException("Skład Ligi "+i);
            var t=modele[i].transform;dom[i]=t.parent;
            var anim=t.GetComponent<Animator>();if(anim)anim.enabled=false;
            ruch[i,0]=new Ruch(Gracz.poza.transform,t);
            ruch[i,1]=new Ruch(Partner.poza.transform,t);
            dom[i].gameObject.SetActive(false);
        }
        // Calibration reads the bind pose first. Only then may the native
        // sampler initialise the studio idle and the autonomous activities.
        PrzygotujZajecia();
        for(int i=0;i<T.N;i++)Odpoczynek(i,0f);
        Obsada();
    }
    void Obsada(bool umiesc=false)
    {
        gra=T.zawodnik;rywal=T.partner;
        for(int s=0;s<2;s++)
            foreach(var r in sterowniki[s])if(r)r.forceRenderingOff=(s==0?gra:rywal)!=s||s==1&&partnerSamodzielny;
        for(int i=0;i<T.N;i++)
        {
            if(ZawodnikWalczy(i))continue;
            bool aktywny=i==gra||i==rywal;
            bool oryginal=i==gra&&i==0||i==rywal&&i==1&&!partnerSamodzielny;
            dom[i].gameObject.SetActive(!oryginal && (ustawieni||aktywny));
            if(!aktywny&&ustawieni&&umiesc)dom[i].SetPositionAndRotation(miejsca[i],kierunki[i]);
            var t=modele[i].transform;t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;t.localScale=Vector3.one;
        }
    }
    void RozpocznijSamodzielnegoPartnera()
    {
        if(partnerSamodzielny||rywal<0||wRingu||ScenaDnia||ZawodyPrzejely(rywal)||!Partner.Gotowa)return;
        var p=Partner.transform.position;var q=Partner.transform.rotation;
        Partner.Stoj();Partner.ProwadzonyPrzezLige=true;
        dom[rywal].SetPositionAndRotation(p,q);partnerSamodzielny=true;Obsada();
    }
    void OddajSamodzielnegoPartnera()
    {
        if(!partnerSamodzielny)return;
        ZwolnijZajecia(rywal);
        Partner.transform.SetPositionAndRotation(dom[rywal].position,dom[rywal].rotation);
        Partner.ProwadzonyPrzezLige=false;partnerSamodzielny=false;Obsada();
    }
    public void PrzygotujPartneraDoInterakcji()
    {OddajSamodzielnegoPartnera();partnerWrocPo=Time.time+5f;}
    // Querying the start line must not take the partner away from a station.
    // Only an individual circuit can be interrupted for a voluntary sprint.
    internal bool PartnerDostepnyDoSprintu =>
        isActiveAndEnabled && rywal>=0 && rywal==T.partner && !ScenaDnia && !ZbiorkaTrwa && !wRingu &&
        !ZawodyPrzejely(rywal) && !ZawodnikWalczy(rywal) && !Partner.NaLapach &&
        (!Partner.Przejeta || (zajeciaAktywne && partnerSamodzielny && Partner.ProwadzonyPrzezLige &&
                               !Partner.NaBiegu && !Partner.PrzyStole && !Partner.PrzyLinie));
    internal void WznowPartneraPoSprincie(int starter)
    {
        if(starter!=rywal || !zajeciaAktywne || !PartnerDostepnyDoSprintu || Partner.Przejeta || Partner.WDrodze)return;
        RozpocznijSamodzielnegoPartnera();
    }
    public bool Wybierz(int i,bool gracz)
    {
        if(!Wolni||i<0||i>=T.N||BraxObozPlan.DzienTurniejowy||ZawodnikWalczy(rywal)||ZawodnikWalczy(i))return false;
        if(!gracz&&i==T.zawodnik)return false;
        if(gracz&&!BraxObozPlan.MoznaWybrac)return false;
        OddajSamodzielnegoPartnera();OddajOczekiwanie(i);ZachowajPozycje(i,gracz);
        ZwolnijZajecia(gra);ZwolnijZajecia(rywal);ZwolnijZajecia(i);
        if(gracz)
        {
            var tabela=T;
            if(i==tabela.partner)tabela.partner=tabela.zawodnik;
            tabela.zawodnik=i;
        }
        else if(i!=T.zawodnik)T.partner=i;
        else return false;
        Obsada(true);BraxObozPlan.ZapiszTeraz();return true;
    }
    void ZachowajPozycje(int wybrany,bool gracz=false)
    {
        if(!ustawieni)return;
        for(int i=0;i<T.N;i++)
        {
            var t=Aktor(i);if(!t)continue;
            miejsca[i]=t.position;kierunki[i]=t.rotation;
        }
        // Both controller slots stay occupied when the player and partner
        // swap roles. Only a selection from the reserves vacates a spot.
        if(wybrany==gra||wybrany==rywal)return;
        if(gracz)
        {
            // Keep the controlled body and camera in place. The former
            // player takes the selected athlete's now vacant position.
            miejsca[gra]=miejsca[wybrany];kierunki[gra]=kierunki[wybrany];
        }
        else
        {
            // Changing a scheduled opponent must not move either athlete.
            // Transfer the controller to the new opponent's actual spot.
            Partner.transform.SetPositionAndRotation(miejsca[wybrany],kierunki[wybrany]);
        }
    }
    public void UstawTurniej()
    {
        var mecz = T.NastepnyMeczGracza(BraxObozPlan.Dzien);
        if (wRingu || !BraxObozPlan.DzisWalki || !BraxObozPlan.MoznaWalke(mecz)) return;
        int next = mecz.zawodnikA == T.zawodnik ? mecz.zawodnikB : mecz.zawodnikA;
        if (next < 0 || ZawodnikWalczy(next) || ZawodnikWalczy(T.partner)) return;
        OddajOczekiwanie(next);
        if (T.partner == next) return;
        PrzygotujPartneraDoInterakcji(); ZachowajPozycje(next); ZwolnijZajecia(rywal); ZwolnijZajecia(next);
        T.partner = next; Obsada(true); BraxObozPlan.ZapiszTeraz();
    }
    public FighterPosePlayer Wejdz(int strona,Transform aktor,FighterPosePlayer stary)
    {
        wRingu=true;
        int i=strona==0?gra:rywal;
        if(i==strona)return stary;
        dom[i].gameObject.SetActive(true);
        var t=modele[i].transform;t.SetParent(aktor,false);
        t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;t.localScale=Vector3.one;
        return modele[i];
    }
    public void Wyjdz()
    {
        for(int i=0;i<modele.Length;i++)
            if(!ZawodnikWalczy(i)&&modele[i]&&modele[i].transform.parent!=dom[i])modele[i].transform.SetParent(dom[i],false);
        wRingu=false;Obsada();UstawTurniej();
    }
    public bool Zbiorka(Transform trener)
    {
        if(ScenaDnia)return trener&&GrupaNaMiejscu;
        if(!trener||!enabled||dom==null||wRingu)return false;
        var miejscaWolne=new List<Vector3>();
        var doGracza=Vector3.ProjectOnPlane(walka.gracz.transform.position-trener.position,Vector3.up);
        var przod=trener.forward;
        if(!ustawieni && doGracza.sqrMagnitude>.25f)przod=doGracza.normalized;
        var prawo=Vector3.Cross(Vector3.up,przod);
        // Leave a clear central aisle for the third person camera.
        int[] boki={-1,1,-2,2,-3,3,-4,4};
        for(int r=0;r<4 && miejscaWolne.Count<T.N-1;r++)
            foreach(int x in boki)
            {
                if(Mathf.Abs(x)>2 && r<2)continue;
                var p=trener.position+(przod*(2.7f+r*1.52f)+prawo*(x*1.46f))*K;
                if(Wolne(ref p))miejscaWolne.Add(p);
                if(miejscaWolne.Count>=T.N-1)break;
            }
        Vector3 start=trener.position+przod*(4.25f*K);
        if(!Wolne(ref start)) { start=trener.position+przod*(2.7f*K);if(!Wolne(ref start))return false; }
        if(miejscaWolne.Count<T.N-1){Debug.LogWarning("LIGA · za mało wolnych miejsc przed trenerem");return false;}
        int n=1;
        for(int i=0;i<T.N;i++)
        {
            miejsca[i]=i==T.zawodnik?start:i==T.partner?miejscaWolne[0]:miejscaWolne[n++];
            kierunki[i]=Quaternion.LookRotation(Vector3.ProjectOnPlane(trener.position-miejsca[i],Vector3.up));
        }
        ZatrzymajZajecia();
        ustawieni=true;zbiorkaTrwa=true;
        walka.gracz.TravelTo(start,Mathf.Atan2(przod.x,przod.z)*Mathf.Rad2Deg);
        Partner.Postaw(miejsca[T.partner],trener.position);
        Obsada(true);return true;
    }
    internal bool ZajeteZejscie(Vector3 point)
    {
        for (int i = 0; i < T.N; i++)
        {
            if (i == T.zawodnik) continue;
            Transform other = Aktor(i);
            if (!other || !other.gameObject.activeInHierarchy) continue;
            var delta = point - other.position;
            if (Mathf.Abs(delta.y) < K && Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude < .75f * .75f * K * K)
                return true;
        }
        return false;
    }
    internal static bool Wolne(ref Vector3 p)
    {
        if(!Physics.Raycast(p+Vector3.up*1.25f*K,Vector3.down,out var hit,2f*K,~(1<<8),QueryTriggerInteraction.Ignore)
            ||hit.normal.y<.89f||Mathf.Abs(hit.point.y-p.y)>.35f*K)return false;
        p.y=hit.point.y+.005f*K;
        return !Physics.CheckCapsule(p+Vector3.up*.46f*K,p+Vector3.up*1.55f*K,.36f*K,~(1<<8),QueryTriggerInteraction.Ignore);
    }
    BraxWorek[] workiObozu=Array.Empty<BraxWorek>();
    Transform modelCiosu;
    BraxPojedynek3D.ContactBones kosciCiosu;
    BraxWalka25D.Move poprzedniCios;
    readonly Vector3[] poprzedniePunkty=new Vector3[6];
    bool trafionyWorek;
    float poprzedniCzasCiosu;
    Transform PunktCiosu(int n)=>n<4?kosciCiosu.Points[n]:kosciCiosu.Body[n+4];

    // Po odwzorowaniu pozy na aktualnie widocznym szkielecie. Jedna akcja,
    // w tym COMBO, może dać jeden impuls i jedno zgłoszenie do planu i statystyk.
    void RozliczWorekGracza()
    {
        var cios=Gracz.SwobodnyCios;
        if(cios==null||Gracz.Przejete||Gracz.BezPrzesuniecia||wRingu||walka.gracz.BlokadaObozu||
            BraxMinigra.Trwa||BraxObozWahadlo.Trwa||ZawodyPrzejely(gra))
        {poprzedniCios=null;return;}
        var model=ModelZawodnika(gra);
        if(!model||!model.gameObject.activeInHierarchy){poprzedniCios=null;return;}
        if(modelCiosu!=model)
        {
            modelCiosu=model;kosciCiosu=new BraxPojedynek3D.ContactBones(model);poprzedniCios=null;
        }
        float czas=Gracz.CzasCiosu;
        if(cios!=poprzedniCios||czas<poprzedniCzasCiosu)trafionyWorek=false;
        else if(!trafionyWorek&&czas>poprzedniCzasCiosu)
        {
            var kontakt=new BraxWorek.Kontakt();
            foreach(var swing in cios.Swings)
            {
                int n=swing.Bone;
                if(n<0||n>3||!swing.Open(Mathf.Clamp(swing.Peak,poprzedniCzasCiosu,czas)))continue;
                bool kop=n>=2;
                var punkt=PunktCiosu(n);
                if(punkt)kontakt.Sprawdz(workiObozu,poprzedniePunkty[n],punkt.position,(kop?.11f:.095f)*K,kop);
                if(!kop)continue;
                var kostka=PunktCiosu(n+2);
                if(kostka)kontakt.Sprawdz(workiObozu,poprzedniePunkty[n+2],kostka.position,.105f*K,true);
            }
            trafionyWorek=kontakt.Zastosuj(walka.gracz.transform.forward);
        }
        poprzedniCios=cios;poprzedniCzasCiosu=czas;
        for(int n=0;n<poprzedniePunkty.Length;n++)
        {
            var punkt=PunktCiosu(n);if(punkt)poprzedniePunkty[n]=punkt.position;
        }
    }

    void LateUpdate()
    {
        if(walka.gracz.Paused||BraxEkranStartowy.Czeka)return;
        if(gra!=T.zawodnik||rywal!=T.partner)Obsada();
        for(int i=0;i<T.N;i++)
        {
            if(ZawodyPrzejely(i))continue;
            bool lewy=i==gra;
            if(lewy||i==rywal&&!partnerSamodzielny)
            {
                if(wRingu)continue;
                if(lewy&&i==0||!lewy&&i==1)continue;
                var z=lewy?Gracz.ramka:Partner.ramka;
                bool pokaz=lewy||sterowniki[1].Length==0||sterowniki[1][0].enabled;
                if(dom[i].gameObject.activeSelf!=pokaz)dom[i].gameObject.SetActive(pokaz);
                if(!pokaz)continue;
                dom[i].SetPositionAndRotation(z.position,z.rotation);
                ruch[i,lewy?0:1].Pokaz(Gracz.Przejete||Gracz.BezPrzesuniecia||Partner.NaLapach||Partner.Przejeta||walka.gracz.seat);
                continue;
            }
            if(!ustawieni)continue;
            if(!dom[i].gameObject.activeSelf)dom[i].gameObject.SetActive(true);
            // Routes, reservations and exercise progress continue outside the
            // camera. Native idle also runs for the whole spoken briefing.
            Zajecia(i,Time.deltaTime);
        }
        RozliczWorekGracza();
    }
}

using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(220)]
public sealed class BraxObozWahadlo : MonoBehaviour, IBraxInterakcja
{
    static readonly List<BraxObozWahadlo> Gruszki = new List<BraxObozWahadlo>();
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public enum Tryb { Uniki, Szybka, Refleks }
    public Tryb tryb;
    public float dlugosc;
    public Transform gumaGora, gumaDol;
    public float gumaGoraDlugosc, gumaDolDlugosc;
    Vector3 punktSpoczynku, predkoscGumy;
    int trafienia;
    const int CelUnikow = 12;
    const float MinimumRozbujania=.52f, KatDocelowy=64f, MaksKat=70f, Tlumienie=.18f;
    float minimumStanowiska=MinimumRozbujania;
    public float ProgRozbujania=>minimumStanowiska;
    public CapsuleCollider kolizjaGruszki;
    public static bool Trwa => aktywnaSeria;
    public static BraxObozWahadlo Wybrana => aktywnaSeria;
    string klipCiosu;
    int indeksKlipu;
    static readonly string[] KlipyRozbujania={"LIGHT_PUNCH","DOUBLE_PUNCH","JAB","STRAIGHT_PUNCH","HEAVY_PUNCH","HOOK","UPPERCUT"};
    Transform piesc;
    Vector3 poprzedniaPiescLokalna, kierunekStanowiska;
    bool czekaNaKontakt, pierwszeRozbujanie, unikNacisniety, bladRozbujania;
    float czasSerii, czasCiosu;
    int lastOutsideFrame=-1;
    string outsideAction="";
    bool outsideHit, outsideSample;
    Vector3 previousLeft,previousRight,previousLeftWorld,previousRightWorld;
    const float SpringStiffness=90f, SpringDamping=4.5f, SpringTravel=.48f, SpringImpulse=3.2f;
    Transform knuckleLeft,knuckleRight;
    bool unikWPrzejsciu;
    int oczekiwanyUnik=-1, wybranyUnik;
    bool falaGotowa, probaFali;
    struct OdcinekUniku { public int start,end; public Vector3 peak; public bool valid; }
    OdcinekUniku unikLewy,unikPrawy;
    bool glowaPoWlasciwejStronie;
    int poczatekTrafienia, koniecTrafienia;
    public float Rozbujanie
    {
        get
        {
            // Energy-equivalent amplitude, not instantaneous speed (zero at a normal turning point).
            float omega=Mathf.Sqrt(9.81f/Mathf.Max(.1f,dlugosc));
            float energy=1f-Mathf.Cos(kat*Mathf.Deg2Rad)+.5f*Mathf.Pow(predkosc*Mathf.Deg2Rad/omega,2f);
            return Mathf.Clamp01(Mathf.Acos(Mathf.Clamp(1f-energy,-1f,1f))*Mathf.Rad2Deg/KatDocelowy);
        }
    }
    float DystansPoziomy(Vector3 p)
    { Vector3 d=p-punktSpoczynku;d.y=0f;return d.sqrMagnitude; }
    public string Kontekst(Vector3 p)
    {
        if((tryb!=Tryb.Uniki && tryb!=Tryb.Refleks) || Trwa || BraxObozWyscig.Trwa || BraxObozBieznia.Trwa || !kolizjaGruszki || !kolizjaGruszki.enabled || !gracz || !gracz.ready || gracz.Paused ||
            gracz.seat || gracz.vessel || gracz.autoGracza || !brax || !brax.Gotowy || brax.Przejete ||
            brax.BezPrzesuniecia || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozWalka.Trwa)return "";
        float d=DystansPoziomy(p);
        if(d>1.55f*1.55f*BraxObozZawodnik.K*BraxObozZawodnik.K)return "";
        foreach(var inna in Gruszki)
            if(inna && inna!=this && (inna.tryb==Tryb.Uniki || inna.tryb==Tryb.Refleks) && inna.kolizjaGruszki && inna.kolizjaGruszki.enabled &&
                inna.DystansPoziomy(p)<d-.0001f)return "";
        return tryb==Tryb.Refleks ? "TRENUJ · GRUSZKA SPRĘŻYNOWA" : "TRENUJ · GRUSZKA "+(numerStanowiska+1);
    }
    public int numerStanowiska;
    BraxObozPlan.ProbaTreningowa proba;
    public bool Wykonaj(Vector3 p)
    {
        if(string.IsNullOrEmpty(Kontekst(p)))return false;
        var instrukcja=tryb==Tryb.Refleks?BraxObozInstrukcja.Typ.Gruszka:BraxObozInstrukcja.Typ.Uniki;
        proba=new BraxObozPlan.ProbaTreningowa(BraxLigaTabela.Proba.Uniki);
        bool sprawdzEnergie=tryb==Tryb.Refleks||proba.Punktowana;
        if(BraxObozInstrukcja.Przed(this,gracz,instrukcja,()=>Wykonaj(gracz.transform.position),sprawdzEnergie))return true;
        if(sprawdzEnergie&&!BraxStatystyki.MaEnergie()){BraxSport.Pokaz("ZA MAŁO ENERGII",2f);return true;}
        if(!ZnajdzRuchy()){BraxSport.Pokaz("BRAK KLIPU CIOSU LUB UNIKU",3f);return true;}
        if(tryb==Tryb.Refleks){predkoscGumy=Vector3.zero;transform.position=punktSpoczynku;UstawGumy();Physics.SyncTransforms();}
        // All three are arranged along Z. Approach from either X side,
        // so swinging bags do not enter adjacent stations.
        kierunekStanowiska=p.x<=punktSpoczynku.x?Vector3.right:Vector3.left;
        kat=predkosc=0f;transform.localRotation=spoczynek;Physics.SyncTransforms();
        Vector3 miejsce=SrodekGruszki()-kierunekStanowiska*(.55f*BraxObozZawodnik.K);
        Vector3 ray=new Vector3(miejsce.x,p.y+.55f*BraxObozZawodnik.K,miejsce.z);
        if(!ZnajdzPodloze(ray,2f*BraxObozZawodnik.K,out var floor))return false;
        miejsce.y=floor.point.y+.025f;
        // Ignore the selected hanging bag when finding the floor: ray is offset.
        kat=predkosc=0f;os=Vector3.Cross(kierunekStanowiska,Vector3.up);
        transform.localRotation=spoczynek;
        Physics.SyncTransforms();
        gracz.TravelTo(miejsce,Quaternion.LookRotation(-kierunekStanowiska).eulerAngles.y);
        brax.BezPrzesuniecia=true;brax.DoGardy();
        // Look for one stance from which BOTH actual hands can reach.
        // Do not warp the root or mirror a right punch on the left button.
        profilL=profilP=null;
        bool skalibrowana=tryb==Tryb.Refleks&&KalibrujObieRece(miejsce);
        if(!skalibrowana)skalibrowana=KalibrujStanowisko(miejsce);
        while(!skalibrowana && ZnajdzRuchy(indeksKlipu+1))
        {
            gracz.TravelTo(miejsce,Quaternion.LookRotation(-kierunekStanowiska).eulerAngles.y);
            skalibrowana=KalibrujStanowisko(miejsce);
        }
        if(!skalibrowana)
        {
            // The approach side can be invalid next to the frame or with a
            // particular authored pose. Retry the opposite side, never fake contact.
            kierunekStanowiska=-kierunekStanowiska;
            os=Vector3.Cross(kierunekStanowiska,Vector3.up);
            miejsce=SrodekGruszki()-kierunekStanowiska*(.55f*BraxObozZawodnik.K);
            ray=new Vector3(miejsce.x,p.y+.55f*BraxObozZawodnik.K,miejsce.z);
            if(ZnajdzPodloze(ray,2f*BraxObozZawodnik.K,out floor))
            {
                miejsce.y=floor.point.y+.025f;
                if(ZnajdzRuchy())
                {
                    do
                    {
                        gracz.TravelTo(miejsce,Quaternion.LookRotation(-kierunekStanowiska).eulerAngles.y);
                        skalibrowana=KalibrujStanowisko(miejsce);
                    }while(!skalibrowana && ZnajdzRuchy(indeksKlipu+1));
                }
            }
        }
        if(!skalibrowana)
        {
            brax.BezPrzesuniecia=false;brax.WrocDoSwobodnegoRuchu();gracz.TravelTo(p);
            BraxSport.Pokaz("GRUSZKA · BŁĄD KALIBRACJI ZASIĘGU",3f);return true;
        }
        if(tryb==Tryb.Refleks && profilL==null && profilP==null)
        {
            // Older rigs may have only one reachable strike. Keep its real side.
            var single=new CiosGruszki { clip=klipCiosu, fist=piesc, first=poczatekTrafienia, last=koniecTrafienia };
            if(piesc==lewa||piesc.IsChildOf(lewa))profilL=single;
            else profilP=single;
        }
        ZacznijSerie();aktywnaKamera=true;
        Debug.Log("BRAXHORN_OBOZ_GRUSZKA start "+numerStanowiska+" clip="+klipCiosu+" collider="+kolizjaGruszki.enabled);
        return true;
    }
    sealed class CiosGruszki
    {
        public string clip;
        public Transform fist;
        public int first,last;
        public readonly List<Vector3> path=new List<Vector3>(11);
    }
    CiosGruszki profilL,profilP;

    bool KalibrujObieRece(Vector3 miejsce)
    {
        Transform left=null,right=null;
        foreach(var bone in brax.poza.GetComponentsInChildren<Transform>(true))
        {
            if(bone.name=="mixamorigLeftHandMiddle1")left=bone;
            if(bone.name=="mixamorigRightHandMiddle1")right=bone;
        }
        if(!left||!right)return false;
        float K=BraxObozZawodnik.K;
        var root=gracz.transform.position;
        var moves=new List<CiosGruszki>();
        foreach(string id in KlipyRozbujania)
        {
            if(!brax.HasClip(id)||!brax.ZmierzCios(id,out string side,out int first,out int last))continue;
            var move=new CiosGruszki { clip=id, fist=side=="LeftHand"?left:right, first=first,last=last };
            for(int frame=first;frame<=last;frame++)
                if(brax.ProbkaGruszki(id,frame))move.path.Add(move.fist.position-root);
            if(move.path.Count>0)moves.Add(move);
        }
        brax.DoGardy();brax.ProbkaGruszki("IDLE",0);
        if(!moves.Exists(m=>m.fist==left)||!moves.Exists(m=>m.fist==right))return false;
        var cel=SrodekGruszki();
        var bok=Vector3.Cross(Vector3.up,kierunekStanowiska);
        float bestCost=float.PositiveInfinity;
        Vector3 best=root;
        for(int d=0;d<=24;d++)
        for(int z=-8;z<=8;z++)
        {
            float reach=(.25f+d*.04f)*K;
            float cost=Mathf.Abs(reach/K-.55f)+Mathf.Abs(z)*.015f;
            if(cost>=bestCost)continue;
            var q=cel-kierunekStanowiska*reach+bok*(z*.035f*K);
            q.y=miejsce.y;
            if(!ZnajdzPodloze(q+Vector3.up*.45f*K,.9f*K,out var floor))continue;
            q.y=floor.point.y+.025f;
            if(ZablokowaneMiejsce(q))continue;
            CiosGruszki l=null,r=null;
            float gapL=float.PositiveInfinity,gapR=float.PositiveInfinity;
            foreach(var move in moves)
            {
                float gap=float.PositiveInfinity;
                foreach(var offset in move.path)gap=Mathf.Min(gap,OdlegloscOdGruszki(q+offset));
                if(gap>.065f*K)continue;
                if(move.fist==left && gap<gapL){l=move;gapL=gap;}
                if(move.fist==right && gap<gapR){r=move;gapR=gap;}
            }
            if(l==null||r==null)continue;
            cost+=4f*Mathf.Max(gapL,gapR)/K;
            if(cost>=bestCost)continue;
            best=q;bestCost=cost;profilL=l;profilP=r;
        }
        if(profilL==null||profilP==null)return false;
        gracz.TravelTo(best,Quaternion.LookRotation(-kierunekStanowiska).eulerAngles.y);
        brax.DoGardy();brax.ProbkaGruszki("IDLE",0);
        UstawCios(profilL);
        Debug.Log("OBOZ_GRUSZKA L="+profilL.clip+" P="+profilP.clip);
        return true;
    }
    void UstawCios(CiosGruszki move)
    {
        klipCiosu=move.clip;piesc=move.fist;
        poczatekTrafienia=move.first;koniecTrafienia=move.last;
    }
    bool UderzReka(CiosGruszki move)
    {
        if(!GotowyDoAkcji||move==null||!move.fist)return false;
        UstawCios(move);return Uderz();
    }
    bool KalibrujStanowisko(Vector3 miejsce)
    {
        float K=BraxObozZawodnik.K;
        Vector3 cel=SrodekGruszki();
        if(tryb==Tryb.Uniki&&!ZmierzDwaUniki())return false;
        if(!brax.ProbkaGruszki(klipCiosu,poczatekTrafienia))return false;
        // Measure the existing clip and real capsule in world coordinates.
        // Find a ground position that allows both a real punch and an incoming
        // swing through the neutral head region, rather than assuming a reach.
        Vector3 root=gracz.transform.position;
        Vector3 bok=Vector3.Cross(Vector3.up,kierunekStanowiska);
        var samples=new List<Vector3>();
        for(int frame=poczatekTrafienia;frame<=koniecTrafienia;frame++)
            if(brax.ProbkaGruszki(klipCiosu,frame))samples.Add(piesc.position-root);
        brax.DoGardy();brax.ProbkaGruszki("IDLE",0);
        Vector3 headOffset=glowa.position+Vector3.up*.06f*K-root;
        Vector3 best= root;float score=float.PositiveInfinity,bestAngle=0f,bestGap=0f;
        for(int d=0;d<=24;d++)
        for(int z=-8;z<=8;z++)
        {
            float reach=(.25f+d*.04f)*K;
            Vector3 q=cel-kierunekStanowiska*reach+bok*(z*.035f*K);
            q.y=miejsce.y;
            // Keep feet on real ground and reject a root intersecting equipment.
            if(!ZnajdzPodloze(q+Vector3.up*.45f*K,.9f*K,out var hit))continue;
            q.y=hit.point.y+.025f;
            if(ZablokowaneMiejsce(q))continue;
            float gap=float.PositiveInfinity;
            foreach(var hand in samples)gap=Mathf.Min(gap,OdlegloscOdGruszki(q+hand));
            if(gap>.065f*K)continue;
            Vector3 head=q+headOffset;
            float angle=tryb==Tryb.Refleks?24f:-1f;
            bool obieStronyBezpieczne=true;
            Vector3 headL=q+gracz.transform.rotation*unikLewy.peak;
            Vector3 headR=q+gracz.transform.rotation*unikPrawy.peak;
            for(int k=1;tryb!=Tryb.Refleks && k<=MaksKat;k++)
            {
                // Inverse of the actual negative return angle.
                Quaternion inv=Quaternion.AngleAxis(k,os);
                Vector3 test=transform.position+inv*(head-transform.position);
                if(OdlegloscOdGruszki(test)>.105f*K)continue;
                if(angle<0f)angle=k;
                Vector3 l=transform.position+inv*(headL-transform.position);
                Vector3 r=transform.position+inv*(headR-transform.position);
                if(OdlegloscOdGruszki(l)<=.12f*K||OdlegloscOdGruszki(r)<=.12f*K)obieStronyBezpieczne=false;
            }
            if(angle<0f||!obieStronyBezpieczne)continue;
            float cost=gap/K*4f+Mathf.Abs(reach/K-.55f)+Mathf.Abs(z)*.015f+Mathf.Abs(angle-24f)*.012f;
            if(cost>=score)continue;
            score=cost;best=q;bestAngle=angle;bestGap=gap;
        }
        if(float.IsPositiveInfinity(score))
        {
            Debug.LogWarning("BRAXHORN_OBOZ_GRUSZKA brak fizycznego kontaktu "+numerStanowiska+" clip="+klipCiosu);
            return false;
        }
        gracz.TravelTo(best,Quaternion.LookRotation(-kierunekStanowiska).eulerAngles.y);
        brax.DoGardy();brax.ProbkaGruszki("IDLE",0);
        minimumStanowiska=Mathf.Clamp((bestAngle+5f)/KatDocelowy,MinimumRozbujania,.96f);
        Debug.Log("BRAXHORN_OBOZ_GRUSZKA kalibracja "+numerStanowiska+" luka_piesci_m="+bestGap/K+" kat_glowy="+bestAngle+" prog="+minimumStanowiska);
        return true;
    }

    bool WlasnaKolizja(Collider c)
    {return !c||c.transform==gracz.transform||c.transform.IsChildOf(gracz.transform);}

    bool ZnajdzPodloze(Vector3 origin,float distance,out RaycastHit result)
    {
        result=default;float best=float.PositiveInfinity;
        foreach(var hit in Physics.RaycastAll(origin,Vector3.down,distance,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore))
        {
            if(WlasnaKolizja(hit.collider)||hit.collider.GetComponentInParent<BraxObozWahadlo>()||hit.normal.y<.65f||hit.distance>=best)continue;
            best=hit.distance;result=hit;
        }
        return !float.IsPositiveInfinity(best);
    }

    bool ZablokowaneMiejsce(Vector3 q)
    {
        var body=gracz.body;if(!body)return true;
        float radius=Mathf.Max(.05f,body.radius-Mathf.Max(.02f,body.skinWidth));
        Vector3 center=q+gracz.transform.rotation*body.center;
        float half=Mathf.Max(0f,body.height*.5f-body.radius);
        foreach(var c in Physics.OverlapCapsule(center-Vector3.up*half,center+Vector3.up*half,radius,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore))
            if(!WlasnaKolizja(c))return true;
        return false;
    }

    // Extract the genuine left/right head excursions, without mirrored poses.
    bool ZmierzDwaUniki()
    {
        unikLewy=default;unikPrawy=default;
        if(brax.MaOsobneUniki)
        {
            if(!glowa || !brax.ProbkaGruszki("IDLE",0))return false;
            Vector3 neutral=Quaternion.Inverse(gracz.transform.rotation)*(glowa.position+Vector3.up*.06f*BraxObozZawodnik.K-gracz.transform.position);
            unikLewy=ZmierzKlip(BraxObozZawodnik.UnikLewy,brax.unikLewy,-1,neutral);
            unikPrawy=ZmierzKlip(BraxObozZawodnik.UnikPrawy,brax.unikPrawy,1,neutral);
            brax.ProbkaGruszki("IDLE",0);
            return unikLewy.valid&&unikPrawy.valid;
        }
        if(!glowa||!brax.HasClip("LEAN")||!brax.ProbkaGruszki("IDLE",0))return false;
        float K=BraxObozZawodnik.K;
        Vector3 root=gracz.transform.position;
        Quaternion inv=Quaternion.Inverse(gracz.transform.rotation);
        Vector3 baseHead=inv*(glowa.position+Vector3.up*.06f*K-root);
        int count=Mathf.FloorToInt(brax.postac.FindAction("LEAN").clip.length*60f);
        if(count<12)return false;
        var heads=new Vector3[count+1];
        for(int i=0;i<=count;i++)
        {
            if(!brax.ProbkaGruszki("LEAN",i))return false;
            heads[i]=inv*(glowa.position+Vector3.up*.06f*K-root);
        }
        baseHead.x=heads[0].x;
        unikLewy=ZnajdzOdcinek(heads,baseHead,-1,K);
        unikPrawy=ZnajdzOdcinek(heads,baseHead,1,K);
        brax.ProbkaGruszki("IDLE",0);
        bool separate=unikLewy.end<=unikPrawy.start||unikPrawy.end<=unikLewy.start;
        bool ok=unikLewy.valid&&unikPrawy.valid&&separate;
        Debug.Log("BRAX_CAMP_DODGE_CLIPS left="+unikLewy.start+".."+unikLewy.end+" right="+unikPrawy.start+".."+unikPrawy.end+" valid="+ok);
        return ok;
    }

    OdcinekUniku ZmierzKlip(string id,AnimationClip clip,int strona,Vector3 neutral)
    {
        int count=Mathf.RoundToInt(clip.length*60f);
        var heads=new Vector3[count+1];
        for(int i=0;i<=count;i++)
        {
            if(!brax.ProbkaGruszki(id,i))return default;
            heads[i]=Quaternion.Inverse(gracz.transform.rotation)*(glowa.position+Vector3.up*.06f*BraxObozZawodnik.K-gracz.transform.position);
        }
        var wynik=ZnajdzOdcinek(heads,neutral,strona,BraxObozZawodnik.K);
        wynik.start=0;
        wynik.end=count;
        return wynik;
    }

    static OdcinekUniku ZnajdzOdcinek(Vector3[] heads,Vector3 neutral,int side,float K)
    {
        int peak=0;float best=0f;
        for(int i=0;i<heads.Length;i++)
        {
            float x=side*(heads[i].x-neutral.x);
            if(x>best){best=x;peak=i;}
        }
        if(best<.12f*K)return default;
        int first=peak,last=peak;float threshold=.045f*K;
        while(first>0&&side*(heads[first].x-neutral.x)>threshold)first--;
        while(last<heads.Length-1&&side*(heads[last].x-neutral.x)>threshold)last++;
        bool neutralEnds=Mathf.Abs(heads[first].x-neutral.x)<=.08f*K&&Mathf.Abs(heads[last].x-neutral.x)<=.08f*K;
        return new OdcinekUniku{start=first,end=last,peak=heads[peak],valid=neutralEnds&&last-first>=12};
    }

    bool ZnajdzRuchy(int od=0)
    {
        if(tryb==Tryb.Uniki && !brax.MaOsobneUniki && !brax.HasClip("LEAN"))return false;
        foreach(var kosc in brax.poza.GetComponentsInChildren<Transform>(true))
        {
            if(kosc.name=="mixamorigHead")glowa=kosc;
            if(kosc.name=="mixamorigLeftHand")lewa=kosc;
            if(kosc.name=="mixamorigRightHand")prawa=kosc;
        }
        if(!glowa||!lewa||!prawa)return false;
        for(int i=od;i<KlipyRozbujania.Length;i++)
        {
            string id=KlipyRozbujania[i];
            if(!brax.HasClip(id))continue;
            if(!brax.ZmierzCios(id,out string bone,out int first,out int last))continue;
            indeksKlipu=i;klipCiosu=id;poczatekTrafienia=first;koniecTrafienia=last;
            piesc=bone=="LeftHand"?lewa:prawa;
            foreach(var kosc in brax.poza.GetComponentsInChildren<Transform>(true))
                if(kosc.name=="mixamorig"+bone+"Middle1") {piesc=kosc;break;}
            return true;
        }
        return false;
    }
    bool GotowyDoAkcji=>aktywnaSeria==this && !czekaNaKontakt && !brax.CiosWToku && !przejscie;
    public bool Uderz()
    {
        if(!GotowyDoAkcji||!brax.ZagrajTeraz(klipCiosu))return false;
        czekaNaKontakt=true;czasCiosu=Time.time;
        poprzedniaPiescLokalna=kolizjaGruszki.transform.InverseTransformPoint(piesc.position);
        return true;
    }
    bool GotowyDoUniku=>tryb==Tryb.Uniki&&aktywnaSeria==this&&!czekaNaKontakt&&pierwszeRozbujanie&&
        Rozbujanie>=ProgRozbujania&&!brax.CiosWToku&&falaGotowa&&!probaFali&&predkosc< -4f;
    public int KierunekUniku=>GotowyDoUniku?oczekiwanyUnik:0;
    public bool Unik(int side)
    {
        if(!GotowyDoUniku||(side!=-1&&side!=1))return false;
        var segment=side<0?unikLewy:unikPrawy;
        if(!segment.valid||!brax.ZagrajUnikGruszki(side,segment.start,segment.end))return false;
        probaFali=true;wybranyUnik=side;unikNacisniety=true;
        if(przejscie)unikWPrzejsciu=side==oczekiwanyUnik;
        if(side!=oczekiwanyUnik)BraxSport.Pokaz("ZŁA STRONA · "+(oczekiwanyUnik<0?"LEWY":"PRAWY"),1.2f);
        return true;
    }
    public bool Unik()=>false; // No automatic choice of side.
    Vector3 SrodekGruszki()=>kolizjaGruszki?kolizjaGruszki.transform.TransformPoint(kolizjaGruszki.center):transform.position-transform.up*dlugosc;
    float OdlegloscOdGruszki(Vector3 p)=>Vector3.Distance(kolizjaGruszki.ClosestPoint(p),p);
    static float DodajImpuls(float speed,float omega,float sign)
    {
        // Every real hit adds momentum, even when the bag is already moving.
        // Limit speed and amplitude for the existing apparatus.
        float target=omega*Mathf.Sqrt(2f*(1f-Mathf.Cos(KatDocelowy*Mathf.Deg2Rad)))*Mathf.Rad2Deg;
        float limit=omega*Mathf.Sqrt(2f*(1f-Mathf.Cos(MaksKat*Mathf.Deg2Rad)))*Mathf.Rad2Deg;
        return Mathf.Clamp(speed+sign*target,-limit,limit);
    }
    bool KontaktPrzejscia(Vector3 poprzedniLokalny,Vector3 teraz,float tolerancja)
    {
        Vector3 start=kolizjaGruszki.transform.TransformPoint(poprzedniLokalny);
        for(int i=0;i<=10;i++)
            if(OdlegloscOdGruszki(Vector3.Lerp(start,teraz,i/10f))<=tolerancja)return true;
        return false;
    }
    void RozliczUderzenie()
    {
        if(!czekaNaKontakt)return;
        Vector3 f=piesc.position;
        float K=BraxObozZawodnik.K;
        // Swept relative fist/bag trajectory across a rendered frame. The
        // authored hit window is necessary but never enough to grant impulse.
        bool klatka=brax.Akcja==klipCiosu && brax.Klatka>=poczatekTrafienia-1 && brax.Klatka<=koniecTrafienia+2;
        bool kontakt=OdlegloscOdGruszki(f)<=.07f*K || KontaktPrzejscia(poprzedniaPiescLokalna,f,.065f*K);
        // A hanging bag rotates as well as translates. Preserve the previous
        // fist position in collider-local coordinates for a relative sweep.
        poprzedniaPiescLokalna=kolizjaGruszki.transform.InverseTransformPoint(f);
        if(klatka&&kontakt)
        {
            if(tryb==Tryb.Refleks)
            {
                predkoscGumy=Vector3.ClampMagnitude(predkoscGumy+kierunekStanowiska*SpringImpulse,4.5f);
                trafienia++;czekaNaKontakt=false;
                BraxSport.Pokaz("GRUSZKA · TRAFIENIA "+trafienia,1f);return;
            }
            float omega=Mathf.Sqrt(9.81f/Mathf.Max(.1f,dlugosc));
            // A real punch adds energy in the outgoing direction; avoid a
            // misleading backwards impulse if the hinge orientation changes.
            predkosc=DodajImpuls(predkosc,omega,1f);
            if(!pierwszeRozbujanie)predkosc=Mathf.Max(predkosc,omega*Mathf.Sqrt(2f*(1f-Mathf.Cos(KatDocelowy*Mathf.Deg2Rad)))*Mathf.Rad2Deg);
            rozbujania++;pierwszeRozbujanie=true;bladRozbujania=false;ostatniImpuls=Time.time;
            przejscie=poprzedniaProba=falaGotowa=probaFali=false;czekaNaKontakt=false;
            BraxSport.Pokaz("TRAFIENIE · ROZBUJANA",1f);return;
        }
        if(brax.Akcja!=klipCiosu||!brax.CiosWToku||Time.time-czasCiosu>Mathf.Max(2f,brax.postac.FindAction(klipCiosu).clip.length+.2f))
        {czekaNaKontakt=false;BraxSport.Pokaz("PUDŁO · POCZEKAJ NA GRUSZKĘ",1f);}
    }
    static BraxObozWahadlo aktywnaSeria;
    int uniki, bledy, seria, najlepsza, rozbujania;
    bool przejscie, trafionyWPrzejsciu, skonczone;
    Vector3 korzenSerii, srodekKamerySerii, glowaNeutralna, poprzedniSrodek, poprzedniaGlowa;
    Vector3 neutralnaLokalna, glowaLokalna;
    bool poprzedniaProba;
    float ostatniImpuls;
    Transform glowa, lewa, prawa;
    Quaternion spoczynek;
    bool dotyka, cios;
    float kat, predkosc;
    Vector3 os, kierunekCiosu;

    void Cios(Vector3 skad, Vector3 kierunek, bool kop)
    {
        if (Trwa || kop || !gracz || !brax || brax.Przejete || BraxMinigra.Trwa) return;
        if ((skad - gracz.transform.position).sqrMagnitude > .01f ||
            (skad - SrodekGruszki()).sqrMagnitude > 3f * 3f) return;
        cios = true;
        kierunekCiosu = Vector3.ProjectOnPlane(kierunek, Vector3.up).normalized;
    }

    public static bool Blisko(Vector3 p)
    {
        foreach (var gruszka in Gruszki)
        {
            if (!gruszka || gruszka.tryb != Tryb.Uniki) continue;
            Vector3 odstep = p - gruszka.transform.position;
            odstep.y = 0f;
            if (odstep.sqrMagnitude < 2.4f * 2.4f) return true;
        }
        return false;
    }

    // Only activate the dedicated camera during a deliberate bag interaction,
    // never merely because the player walks past the station.
    public static bool KameraCwiczenia(BraxGymPlayer player, out Vector3 target, out Vector3 side)
        =>KameraCwiczenia(player,out target,out side,out _,out _,out _);
    public static bool KameraCwiczenia(BraxGymPlayer player,out Vector3 target,out Vector3 side,
        out Bounds envelope,out Transform apparatus,out Rect usableGui)
    {
        target = side = Vector3.zero;
        envelope=default;apparatus=null;usableGui=default;
        if (!player || player.ruchy == null || player.ruchy.Przejete || BraxMinigra.Trwa) return false;
        foreach (var bag in Gruszki)
        {
            if (!bag || bag.gracz != player || !bag.aktywnaKamera || (bag.tryb==Tryb.Uniki && aktywnaSeria!=bag)) continue;
            var p = player.transform.position;
            var delta = bag.punktSpoczynku - p; delta.y = 0f;
            if (delta.sqrMagnitude > 2.6f * 2.6f || delta.sqrMagnitude < .01f)
            { bag.ZakonczSerie(); continue; }
            // Include the complete original support, all bags on that frame,
            // the permitted swing and the actual visible athlete.
            envelope=bag.ObrysKamery(player);target=envelope.center;apparatus=bag.transform;
            var safe=BraxGui.BezpiecznyProstokat();float h=Mathf.Min(Screen.width,Screen.height);
            float top=bag.tryb==Tryb.Uniki?.28f:.16f;
            usableGui=new Rect(safe.xMin+.02f*h,safe.yMin+top*h,safe.width-.04f*h,
                Mathf.Max(.05f*h,safe.height-(top+.20f)*h));
            side = Quaternion.AngleAxis(22f, Vector3.up) * -delta.normalized;
            return true;
        }
        return false;
    }

    Bounds obrysRamy;
    bool ramaZmierzona;
    readonly List<BraxObozWahadlo> wspolnaRama=new List<BraxObozWahadlo>();
    BraxObozLiga ligaKadru;
    Transform modelKadru;
    Renderer[] rendereryKadru;
    void ZmierzRame(BraxGymPlayer player)
    {
        const float K=BraxObozZawodnik.K;
        wspolnaRama.Clear();var anchors=new Bounds(punktSpoczynku,Vector3.zero);
        foreach(var bag in Gruszki)
        {
            if(!bag||bag.tryb!=tryb||bag.transform.parent!=transform.parent||
                Vector3.ProjectOnPlane(bag.punktSpoczynku-punktSpoczynku,Vector3.up).sqrMagnitude>4f*4f*K*K)continue;
            wspolnaRama.Add(bag);anchors.Encapsulate(bag.punktSpoczynku);
            if(bag.gumaGora)anchors.Encapsulate(bag.gumaGora.position);
            if(bag.gumaDol)anchors.Encapsulate(bag.gumaDol.position);
        }
        // The yard is batched by material, not by station. Measure the real
        // mesh vertices inside the original support's local search envelope;
        // taking the parent renderer bounds would include the entire camp.
        var probe=anchors;
        probe.Expand(tryb==Tryb.Uniki?new Vector3(.9f,.9f,3.8f)*K:new Vector3(2.6f,1.8f,1.3f)*K);
        var min=probe.min;min.y=player.transform.position.y-.12f*K;
        var max=probe.max;max.y=Mathf.Max(max.y,player.transform.position.y+3.35f*K);
        probe.SetMinMax(min,max);
        obrysRamy=anchors;bool measured=false,supportMeasured=false;
        if(transform.parent)foreach(var filter in transform.parent.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer=filter.GetComponent<Renderer>();var mesh=filter.sharedMesh;
            if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy||!mesh||!mesh.isReadable||
                !renderer.bounds.Intersects(probe))continue;
            foreach(var vertex in mesh.vertices)
            {
                var world=filter.transform.TransformPoint(vertex);
                if(!probe.Contains(world))continue;
                obrysRamy.Encapsulate(world);measured=true;
                if(filter.name.StartsWith("zadania#",System.StringComparison.Ordinal))supportMeasured=true;
            }
        }
        if(!measured||!supportMeasured)
        {
            // A non-readable imported mesh cannot be measured here. Reserve
            // the whole authored search envelope, never a small bag-only box.
            obrysRamy=probe;
            Debug.LogWarning("OBÓZ · gruszki: rama bez odczytu siatki; kadr zachowuje pełny obszar źródłowego stojaka",this);
        }
        ramaZmierzona=true;
    }
    Bounds ObrysKamery(BraxGymPlayer player)
    {
        const float K=BraxObozZawodnik.K;
        if(!ramaZmierzona)ZmierzRame(player);
        var frame=obrysRamy;
        foreach(var bag in wspolnaRama)
        {
            if(!bag)continue;
            frame.Encapsulate(bag.punktSpoczynku);
            if(bag.tryb==Tryb.Refleks)
            {
                float radius=SpringTravel*K+.16f*K;
                frame.Encapsulate(new Bounds(bag.punktSpoczynku,new Vector3(2f*radius,.34f*K,2f*radius)));
                if(bag.gumaGora)frame.Encapsulate(bag.gumaGora.position);
                if(bag.gumaDol)frame.Encapsulate(bag.gumaDol.position);
            }
            else
            {
                var axis=bag.os.sqrMagnitude>.5f?bag.os:Vector3.Cross(kierunekStanowiska,Vector3.up);
                if(axis.sqrMagnitude<.5f)axis=Vector3.forward;
                var rest=bag.transform.parent?bag.transform.parent.rotation*bag.spoczynek:bag.spoczynek;
                float limit=bag.tryb==Tryb.Uniki?MaksKat:76f;
                for(int sample=0;sample<=32;sample++)
                {
                    float angle=Mathf.Lerp(-limit,limit,sample/32f);
                    var end=bag.punktSpoczynku+Quaternion.AngleAxis(angle,axis)*(rest*Vector3.down)*bag.dlugosc;
                    frame.Encapsulate(new Bounds(end,Vector3.one*(.36f*K)));
                }
            }
        }
        if(!ligaKadru)ligaKadru=FindAnyObjectByType<BraxObozLiga>();
        var visual=ligaKadru?ligaKadru.ModelZawodnika(BraxObozPlan.Liga.zawodnik):player.visual;
        if(visual!=modelKadru)
        {modelKadru=visual;rendereryKadru=visual?visual.GetComponentsInChildren<Renderer>(true):null;}
        if(rendereryKadru!=null)foreach(var renderer in rendereryKadru)
            if(renderer&&renderer.enabled&&renderer.gameObject.activeInHierarchy&&!renderer.forceRenderingOff)frame.Encapsulate(renderer.bounds);
        frame.Encapsulate(player.transform.position-Vector3.up*.06f*K);
        frame.Encapsulate(player.transform.position+Vector3.up*2.05f*K);
        frame.Expand(.12f*K);return frame;
    }

    bool aktywnaKamera;
    void ZacznijSerie()
    {
        ramaZmierzona=false;
        if (aktywnaSeria && aktywnaSeria != this) aktywnaSeria.ZakonczSerie();
        aktywnaSeria = this;
        uniki = bledy = seria = najlepsza = rozbujania = 0;
        przejscie = trafionyWPrzejsciu = skonczone = poprzedniaProba = unikWPrzejsciu = false;
        korzenSerii = gracz.transform.position;
        srodekKamerySerii=SrodekGruszki();if(tryb==Tryb.Refleks)trafienia=0;
        // The actual standing head region, sampled from the character/controller.
        glowaNeutralna = glowa.position + Vector3.up * (.06f*BraxObozZawodnik.K);
        czekaNaKontakt=pierwszeRozbujanie=unikNacisniety=bladRozbujania=dotyka=false;czasSerii=0f;
        oczekiwanyUnik=-1;wybranyUnik=0;falaGotowa=probaFali=false;
    }

    public static void Przerwij(BraxGymPlayer player)
    {
        foreach(var bag in Gruszki)if(bag && bag.gracz==player)bag.ZakonczSerie();
    }

    void ZakonczSerie()
    {
        aktywnaKamera = false; przejscie = poprzedniaProba = false;
        if (aktywnaSeria == this)
        {
            aktywnaSeria = null;czekaNaKontakt=false;
            if(brax){brax.BezPrzesuniecia=false;brax.WrocDoSwobodnegoRuchu();}
        }
    }

    // Swept distance in world coordinates; does not award points for button taps.
    static float OdlegloscOdcinka(Vector3 a, Vector3 b, Vector3 p)
    {
        var ab = b-a;
        float t = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p-a,ab)/ab.sqrMagnitude);
        return Vector3.Distance(a+ab*t,p);
    }

    void RozliczUnik(Vector3 srodek, Vector3 glowaSrodek, float zasieg)
    {
        if (aktywnaSeria != this || skonczone || !pierwszeRozbujanie || bladRozbujania) return;
        var odstep = gracz.transform.position-korzenSerii; odstep.y=0f;
        // Stay in the drill, rather than earning dodges by walking away.
        if (odstep.sqrMagnitude > .8f*.8f) { ZakonczSerie(); return; }
        if (!poprzedniaProba)
        {
            poprzedniSrodek=srodek; poprzedniaGlowa=glowaSrodek;
            neutralnaLokalna=kolizjaGruszki.transform.InverseTransformPoint(glowaNeutralna);
            glowaLokalna=kolizjaGruszki.transform.InverseTransformPoint(glowaSrodek);
            poprzedniaProba=true; return;
        }
        float tol=.105f*BraxObozZawodnik.K;
        bool neutralna=KontaktPrzejscia(neutralnaLokalna,glowaNeutralna,tol);
        bool rzeczywista=KontaktPrzejscia(glowaLokalna,glowaSrodek,tol);
        neutralnaLokalna=kolizjaGruszki.transform.InverseTransformPoint(glowaNeutralna);
        glowaLokalna=kolizjaGruszki.transform.InverseTransformPoint(glowaSrodek);
        poprzedniSrodek=srodek; poprzedniaGlowa=glowaSrodek;
        bool ruch = Mathf.Abs(predkosc)>4f;
        // Arm a single incoming return, never the outgoing punch or button taps.
        // A weak return that never reached the head must not leave the next turn locked.
        if(kat>=0f&&predkosc>4f&&!przejscie&&falaGotowa)
        {falaGotowa=false;probaFali=false;wybranyUnik=0;unikNacisniety=false;}
        if(kat>=0f&&predkosc< -4f&&!falaGotowa&&!przejscie)
        {falaGotowa=true;probaFali=false;wybranyUnik=0;unikNacisniety=false;}
        if(!przejscie&&falaGotowa&&predkosc< -4f&&neutralna)
        {
            przejscie=true;trafionyWPrzejsciu=false;glowaPoWlasciwejStronie=false;
            unikWPrzejsciu=unikNacisniety&&wybranyUnik==oczekiwanyUnik&&brax.UnikGruszkiWToku;
        }
        if (przejscie)
        {
            if(neutralna && unikWPrzejsciu)
            {
                float przesuniecie=Vector3.Dot(glowaSrodek-glowaNeutralna,gracz.transform.right);
                if(przesuniecie*oczekiwanyUnik>=.075f*BraxObozZawodnik.K)glowaPoWlasciwejStronie=true;
            }
            if (rzeczywista) trafionyWPrzejsciu=true;
            if (OdlegloscOdGruszki(glowaNeutralna)>tol+.10f*BraxObozZawodnik.K || (!ruch&&kat>=0f))
            {
                przejscie=false;
                if (trafionyWPrzejsciu || !unikWPrzejsciu || !glowaPoWlasciwejStronie || Rozbujanie<ProgRozbujania) { bledy++; seria=0; }
                else if (unikWPrzejsciu && Rozbujanie>=ProgRozbujania)
                {
                    uniki++; seria++; najlepsza=Mathf.Max(najlepsza,seria);
                    BraxSport.Pokaz("UNIK "+uniki+"/"+CelUnikow+" · SERIA "+seria,1.2f);
                }
                oczekiwanyUnik=-oczekiwanyUnik;falaGotowa=probaFali=false;
                unikNacisniety=false;unikWPrzejsciu=false;wybranyUnik=0;
                if (uniki >= CelUnikow)
                {
                    skonczone=true;
                    if(!proba.Punktowana)
                    {
                        BraxSport.Pokaz("UNIKI "+uniki+" · BŁĘDY "+bledy+" · BEZ ZAPISU",4f);
                        ZakonczSerie();return;
                    }
                    BraxObozPlan.Zmierz(BraxLigaTabela.Proba.Uniki,Mathf.RoundToInt(100f*uniki/(uniki+bledy)));
                    BraxStatystyki.ZuzyjEnergie(BraxStatystyki.KosztTreningu);
                    BraxStatystyki.Dodaj(BraxStatystyki.Stat.Technika,6f);
                    BraxStatystyki.Dodaj(BraxStatystyki.Stat.Odpornosc,3f);
                    BraxSport.Pokaz("TRENING UKOŃCZONY · UNIKI "+uniki+" · BŁĘDY "+bledy+" · "+czasSerii.ToString("0.0")+" s",4f);
                    ZakonczSerie();
                }
            }
        }
    }

    void OnGUI()
    {
        if (aktywnaSeria != this || !gracz || gracz.Paused || skonczone) return;
        BraxObozPodpowiedzi.Rysuj(this);
        var r = BraxGui.BezpiecznyProstokat();
        float h = Mathf.Min(Screen.height,Screen.width);
        if(tryb==Tryb.Refleks)
        {
            BraxObozPodpowiedzi.Tekst(new Rect(r.xMin+h*.03f,r.yMin+h*.06f,r.width*.65f,h*.07f),
                "GRUSZKA SPRĘŻYNOWA · TRAFIENIA "+trafienia,
                BraxGui.Styl(Mathf.RoundToInt(h*.032f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
            if(Przycisk(new Rect(r.xMax-h*.43f,r.yMin+h*.03f,h*.24f,h*.08f),"ZAKOŃCZ",h)){ZakonczSerie();return;}
            bool before=GUI.enabled;
            GUI.enabled=before&&GotowyDoAkcji&&profilL!=null;
            if(Przycisk(new Rect(r.xMin+h*.04f,r.yMax-h*.18f,h*.36f,h*.13f),profilL!=null?"LEWA":"L —",h))UderzReka(profilL);
            GUI.enabled=before&&GotowyDoAkcji&&profilP!=null;
            if(Przycisk(new Rect(r.xMax-h*.40f,r.yMax-h*.18f,h*.36f,h*.13f),profilP!=null?"PRAWA":"P —",h))UderzReka(profilP);
            GUI.enabled=before;return;
        }
        BraxObozPodpowiedzi.Tekst(new Rect(r.xMin+h*.03f,r.yMin+h*.06f,r.width*.65f,h*.07f),
            "UNIKI "+uniki+"/"+CelUnikow+" · BŁĘDY "+bledy+" · SERIA "+seria+" · ROZBUJANIA "+rozbujania,
            BraxGui.Styl(Mathf.RoundToInt(h*.032f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
        var pasek=new Rect(r.xMin+h*.04f,r.yMin+h*.15f,h*.8f,h*.055f);
        BraxGui.Pigulka(pasek,BraxGui.Ciemny);
        BraxGui.Prostokat(new Rect(pasek.x,pasek.y,pasek.width*Rozbujanie,pasek.height),
            Rozbujanie<ProgRozbujania?new Color(.72f,.15f,.12f):new Color(.25f,.75f,.35f));
        BraxGui.Prostokat(new Rect(pasek.x+pasek.width*ProgRozbujania-h*.004f,pasek.y-h*.012f,h*.008f,pasek.height+h*.024f),new Color(1f,.18f,.15f));
        BraxObozPodpowiedzi.Tekst(new Rect(pasek.x,pasek.yMax,h*.95f,h*.055f),
            !pierwszeRozbujanie?"UDERZ, ABY ROZBUJAĆ":Rozbujanie<ProgRozbujania?"ROZBUJAJ POWYŻEJ CZERWONEJ LINII":"NASTĘPNY UNIK: "+(oczekiwanyUnik<0?"LEWY":"PRAWY")+" · "+czasSerii.ToString("0.0")+" s",
            BraxGui.Styl(Mathf.RoundToInt(h*.026f),true,TextAnchor.MiddleLeft),BraxGui.Biel);
        if(Przycisk(new Rect(r.xMax-h*.43f,r.yMin+h*.03f,h*.24f,h*.08f),"ZAKOŃCZ",h)){ZakonczSerie();return;}
        bool old=GUI.enabled;
        GUI.enabled=old&&GotowyDoAkcji;
        if(Przycisk(new Rect(r.center.x-h*.16f,r.yMax-h*.18f,h*.32f,h*.13f),"UDERZ",h))Uderz();
        int kierunek=KierunekUniku;
        GUI.enabled=old&&kierunek!=0;
        if(Przycisk(new Rect(r.xMin+h*.04f,r.yMax-h*.18f,h*.32f,h*.13f),"UNIK L",h,kierunek<0))Unik(-1);
        if(Przycisk(new Rect(r.xMax-h*.36f,r.yMax-h*.18f,h*.32f,h*.13f),"UNIK P",h,kierunek>0))Unik(1);
        GUI.enabled=old;
    }
    static bool Przycisk(Rect r,string napis,float h,bool podswietl=false)
    {
        BraxGui.Pigulka(r,GUI.enabled&&podswietl?BraxGui.AkcentCiemny:BraxGui.Ciemny);
        BraxObozPodpowiedzi.Klawisz(r,napis,BraxGui.Styl(Mathf.RoundToInt(h*.04f),true,TextAnchor.MiddleCenter),BraxGui.Biel);
        return GUI.enabled&&BraxDotyk.Klik(r);
    }

    void Start()
    {
        // Also upgrade previously saved scenes which did not serialize
        // a collider for the double-end bags. Geometry stays untouched.
        if(tryb!=Tryb.Refleks&&tryb!=Tryb.Uniki)return;
        if(!kolizjaGruszki)kolizjaGruszki=GetComponent<CapsuleCollider>();
        if(!kolizjaGruszki)kolizjaGruszki=gameObject.AddComponent<CapsuleCollider>();
        float K=BraxObozZawodnik.K;
        kolizjaGruszki.direction=1;kolizjaGruszki.center=tryb==Tryb.Refleks?Vector3.zero:Vector3.down*(dlugosc-.027f*K);
        kolizjaGruszki.radius=tryb==Tryb.Refleks?.115f*K:.106f*.78f*K;
        kolizjaGruszki.height=tryb==Tryb.Refleks?.26f*K:.30f*.82f*K;
        kolizjaGruszki.isTrigger=false;kolizjaGruszki.enabled=true;
        var rb=GetComponent<Rigidbody>();if(!rb)rb=gameObject.AddComponent<Rigidbody>();
        rb.isKinematic=true;rb.useGravity=false;
        Physics.SyncTransforms();
    }

    void OnEnable()
    {
        spoczynek = transform.localRotation;
        punktSpoczynku = transform.position;
        Gruszki.Add(this);
        BraxInterakcje.Dodaj(this);
        BraxGymPlayer.OnCios += Cios;
    }

    void OnDisable()
    {
        BraxGymPlayer.OnCios -= Cios;
        Gruszki.Remove(this);
        BraxInterakcje.Usun(this);
        ZakonczSerie();
        transform.localRotation = spoczynek;
        dotyka = cios = aktywnaKamera = false;
        kat = predkosc = 0f;
        predkoscGumy = Vector3.zero;
        if (tryb == Tryb.Refleks)
        {
            transform.position = punktSpoczynku;
            UstawGumy();
        }
    }

    void LateUpdate()
    {
        if (!gracz || !brax || !brax.Gotowy || brax.Przejete || BraxMinigra.Trwa)
        { ZakonczSerie(); return; }
        if (gracz.Paused)
        {
            if (aktywnaSeria==this) { czasCiosu+=Time.deltaTime; ostatniImpuls+=Time.deltaTime; }
            return;
        }
        if(tryb==Tryb.Uniki){AktualizujStanowisko();return;}
        if(tryb==Tryb.Refleks){AktualizujSprezyny();return;}

        if (!glowa)
        {
            foreach (var kosc in brax.poza.GetComponentsInChildren<Transform>(true))
            {
                if (kosc.name == "mixamorigHead") glowa = kosc;
                if (kosc.name == "mixamorigLeftHand") lewa = kosc;
                if (kosc.name == "mixamorigRightHand") prawa = kosc;
            }
            if (!glowa || !lewa || !prawa) { enabled = false; return; }
        }

        Vector3 srodek = transform.position - transform.up * dlugosc;
        if (cios)
        {
            cios = false;
            float zasiegDloni = .21f * BraxObozZawodnik.K;
            if (kierunekCiosu.sqrMagnitude > .5f &&
                Mathf.Min((lewa.position - srodek).sqrMagnitude, (prawa.position - srodek).sqrMagnitude)
                <= zasiegDloni * zasiegDloni)
            {
                if (tryb == Tryb.Uniki)
                {
                    if (aktywnaSeria != this)
                    {
                        proba=new BraxObozPlan.ProbaTreningowa(BraxLigaTabela.Proba.Uniki);
                        if (proba.Punktowana && !BraxStatystyki.MaEnergie()) { BraxSport.Pokaz("ZA MAŁO ENERGII",2f); return; }
                        ZacznijSerie();
                    }
                    rozbujania++; ostatniImpuls=Time.time;
                    // Do not count the outgoing punch as an incoming dodge.
                    przejscie = poprzedniaProba = false;
                }
                aktywnaKamera = true;
                if (tryb == Tryb.Refleks)
                    predkoscGumy = Vector3.ClampMagnitude(predkoscGumy + kierunekCiosu * 3.2f, 4.5f);
                else
                {
                    Vector3 nowaOs = Vector3.Cross(kierunekCiosu, Vector3.up);
                    float impuls = tryb == Tryb.Szybka ? 320f : 145f;
                    if (Mathf.Abs(kat) < 1f && Mathf.Abs(predkosc) < 2f) os = nowaOs;
                    predkosc = Mathf.Clamp(predkosc + impuls * Vector3.Dot(nowaOs, os), -impuls, impuls);
                }
                if (tryb != Tryb.Uniki)
                    BraxSport.Pokaz("GRUSZKA · TRAFIENIA " + ++trafienia, 1.2f);
            }
        }

        // The two interactive variants were handled above. Use the entire
        // frame for the speed bag, with short, stable integration steps.
        float elapsed=Mathf.Min(Time.deltaTime,.12f);
        int steps=Mathf.Max(1,Mathf.CeilToInt(elapsed/.01f));
        float dt=elapsed/steps;
        for(int i=0;i<steps;i++)
        {
            predkosc -= (9.81f / dlugosc * Mathf.Sin(kat * Mathf.Deg2Rad) * Mathf.Rad2Deg + 1.1f * predkosc) * dt;
            kat += predkosc * dt;
            if (tryb == Tryb.Szybka && Mathf.Abs(kat) > 76f)
            {
                kat = Mathf.Sign(kat) * 76f;
                predkosc *= -.76f;
            }
        }
        if (Mathf.Abs(kat) < .1f && Mathf.Abs(predkosc) < .25f) kat = predkosc = 0f;
        if (tryb == Tryb.Uniki && aktywnaKamera && Mathf.Abs(kat) < 4f && Mathf.Abs(predkosc) < 12f)
            BraxSport.Pokaz("UDERZ GRUSZKĘ, ABY JĄ ROZBUJAĆ", .2f);
        Quaternion baza = transform.parent ? transform.parent.rotation * spoczynek : spoczynek;
        transform.rotation = kat == 0f ? baza : Quaternion.AngleAxis(kat, os) * baza;

        if (tryb != Tryb.Uniki) return;
        srodek = transform.position - transform.up * dlugosc;
        Vector3 glowaSrodek = glowa.position + Vector3.up * (.08f * BraxObozZawodnik.K);
        float zasieg = .23f * BraxObozZawodnik.K;
        bool kontakt = Mathf.Abs(predkosc) > 4f && (srodek - glowaSrodek).sqrMagnitude <= zasieg * zasieg;
        if (kontakt && !dotyka)
        {
            if (aktywnaSeria == this && przejscie) trafionyWPrzejsciu = true;
            brax.Reakcja("HeadHit");
            BraxSport.Pokaz("TRAFIENIE GRUSZKĄ", 1f);
        }
        dotyka = kontakt;
        if (Time.time - ostatniImpuls > .35f) RozliczUnik(srodek,glowaSrodek,zasieg);
    }

    void AktualizujStanowisko()
    {
        // Integrate every hanging bag, including the unselected two. Their
        // colliders are never disabled during or outside the exercise.
        float dt=Mathf.Min(Time.deltaTime,.1f);
        if(dlugosc<=.01f)return;
        int kroki=Mathf.Max(1,Mathf.CeilToInt(dt/.008f));
        float step=dt/kroki;
        for(int i=0;i<kroki;i++)
        {
            predkosc-=(9.81f/dlugosc*Mathf.Sin(kat*Mathf.Deg2Rad)*Mathf.Rad2Deg+Tlumienie*predkosc)*step;
            kat+=predkosc*step;
            if(Mathf.Abs(kat)>MaksKat){kat=Mathf.Sign(kat)*MaksKat;predkosc*=-.65f;}
        }
        if(Mathf.Abs(kat)<.08f&&Mathf.Abs(predkosc)<.25f)kat=predkosc=0f;
        Quaternion baza=transform.parent?transform.parent.rotation*spoczynek:spoczynek;
        transform.rotation=kat==0f?baza:Quaternion.AngleAxis(kat,os)*baza;
        Physics.SyncTransforms();
        if(aktywnaSeria!=this)
        {
            // Continuous relative fist sweeps on EVERY bag, not just an
            // instantaneous global attack notification. The selected drill
            // has its own contact gate and cannot receive duplicate impulses.
            SprawdzSwobodneUderzenie();
            return;
        }
        czasSerii+=Time.deltaTime;
        RozliczUderzenie();
        // Momentum may decay naturally. A new real hit restores it; do not erase earned dodges.
        Vector3 srodek=SrodekGruszki(),glowaSrodek=glowa.position+Vector3.up*(.06f*BraxObozZawodnik.K);
        float zasieg=Mathf.Max(kolizjaGruszki.bounds.extents.x,kolizjaGruszki.bounds.extents.z)+.105f*BraxObozZawodnik.K;
        bool kontakt=pierwszeRozbujanie && Mathf.Abs(predkosc)>4f &&
            (OdlegloscOdGruszki(glowaSrodek)<=.105f*BraxObozZawodnik.K ||
             (poprzedniaProba && KontaktPrzejscia(glowaLokalna,glowaSrodek,.105f*BraxObozZawodnik.K)));
        if(kontakt && !dotyka && Time.time-ostatniImpuls>.25f)
        {
            if(przejscie)trafionyWPrzejsciu=true;
            brax.Reakcja("HeadHit");unikNacisniety=false;unikWPrzejsciu=false;
            BraxSport.Pokaz("TRAFIENIE GRUSZKĄ",1f);
        }
        dotyka=kontakt;
        if(Time.time-ostatniImpuls>.25f)RozliczUnik(srodek,glowaSrodek,zasieg);
        if(!brax.UnikGruszkiWToku&&!przejscie)unikNacisniety=false;
    }

    void SprawdzSwobodneUderzenie()
    {
        cios=false;
        if(!kolizjaGruszki || !kolizjaGruszki.enabled || Trwa){outsideSample=false;return;}
        if(!knuckleLeft||!knuckleRight)
        {
            foreach(var bone in brax.poza.GetComponentsInChildren<Transform>(true))
            {
                if(bone.name=="mixamorigLeftHandMiddle1")knuckleLeft=bone;
                if(bone.name=="mixamorigRightHandMiddle1")knuckleRight=bone;
            }
        }
        if(!knuckleLeft||!knuckleRight)return;
        string action=brax.Akcja;int frame=brax.Klatka;
        bool punching=brax.CiosWToku&&(action.Contains("PUNCH")||action=="HOOK"||action=="UPPERCUT"||action=="COMBO");
        if(!punching){outsideSample=false;outsideHit=false;outsideAction="";lastOutsideFrame=-1;return;}
        Vector3 l=knuckleLeft.position,r=knuckleRight.position;
        if(action!=outsideAction||frame<lastOutsideFrame){outsideSample=false;outsideHit=false;}
        float K=BraxObozZawodnik.K;
        if(outsideSample&&!outsideHit)
        {
            var oldL=kolizjaGruszki.transform.TransformPoint(previousLeft);
            var oldR=kolizjaGruszki.transform.TransformPoint(previousRight);
            var center=SrodekGruszki();
            bool hitL=Vector3.Distance(previousLeftWorld,l)>.003f*K&&Vector3.Distance(l,center)<Vector3.Distance(oldL,center)&&KontaktPrzejscia(previousLeft,l,.065f*K);
            bool hitR=Vector3.Distance(previousRightWorld,r)>.003f*K&&Vector3.Distance(r,center)<Vector3.Distance(oldR,center)&&KontaktPrzejscia(previousRight,r,.065f*K);
            if(hitL||hitR)
            {
                Vector3 dir=Vector3.ProjectOnPlane(center-gracz.transform.position,Vector3.up).normalized;
                if(dir.sqrMagnitude>.5f)
                {
                    if(tryb==Tryb.Refleks)
                    {
                        Vector3 fistVelocity=(hitL?l-previousLeftWorld:r-previousRightWorld)/Mathf.Max(.001f,Time.deltaTime);
                        Vector3 impulse=Vector3.ProjectOnPlane(fistVelocity,Vector3.up);
                        if(impulse.sqrMagnitude<.01f)impulse=dir;
                        predkoscGumy=Vector3.ClampMagnitude(predkoscGumy+impulse.normalized*SpringImpulse,4.5f);
                    }
                    else
                    {
                        Vector3 newAxis=Vector3.Cross(dir,Vector3.up);
                        float omega=Mathf.Sqrt(9.81f/Mathf.Max(.1f,dlugosc));
                        if(Mathf.Abs(kat)<.1f&&Mathf.Abs(predkosc)<.25f)os=newAxis;
                        predkosc=DodajImpuls(predkosc,omega,Vector3.Dot(newAxis,os)>=0f?1f:-1f);
                    }
                    outsideHit=true;BraxSport.Pokaz("GRUSZKA · TRAFIENIA "+ ++trafienia,1f);
                }
            }
        }
        previousLeft=kolizjaGruszki.transform.InverseTransformPoint(l);
        previousRight=kolizjaGruszki.transform.InverseTransformPoint(r);
        previousLeftWorld=l;previousRightWorld=r;
        outsideSample=true;outsideAction=action;lastOutsideFrame=frame;
    }

    void AktualizujSprezyny()
    {
        // Dedicated double-end bag physics, independent state per instance.
        // A damped restoring spring keeps the centre between its real anchors.
        float dt=Mathf.Min(Time.deltaTime,.1f);
        int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.005f));float h=dt/steps;
        Vector3 offset=Vector3.ProjectOnPlane(transform.position-punktSpoczynku,Vector3.up);
        for(int i=0;i<steps;i++)
        {
            predkoscGumy+=(-SpringStiffness*offset-SpringDamping*predkoscGumy)*h;
            offset+=predkoscGumy*h;
            if(offset.magnitude>SpringTravel*BraxObozZawodnik.K)
            {
                Vector3 n=offset.normalized;offset=n*(SpringTravel*BraxObozZawodnik.K);
                float outward=Vector3.Dot(predkoscGumy,n);
                if(outward>0f)predkoscGumy-=1.4f*outward*n;
            }
        }
        if(offset.sqrMagnitude<.000001f&&predkoscGumy.sqrMagnitude<.0001f){offset=Vector3.zero;predkoscGumy=Vector3.zero;}
        transform.position=punktSpoczynku+offset;
        UstawGumy();Physics.SyncTransforms();
        if(aktywnaSeria==this){czasSerii+=dt;RozliczUderzenie();}
        else SprawdzSwobodneUderzenie();
    }

    void UstawGumy()
    {
        UstawGume(gumaGora, gumaGoraDlugosc, transform.position + Vector3.up * (.15f * BraxObozZawodnik.K), -1f);
        UstawGume(gumaDol, gumaDolDlugosc, transform.position - Vector3.up * (.16f * BraxObozZawodnik.K), 1f);
    }

    static void UstawGume(Transform guma, float dlugosc, Vector3 doPunktu, float zwrot)
    {
        if (!guma || dlugosc <= 0f) return;
        Vector3 odcinek = doPunktu - guma.position;
        guma.rotation = Quaternion.FromToRotation(Vector3.up * zwrot, odcinek);
        guma.localScale = new Vector3(1f, odcinek.magnitude / dlugosc, 1f);
    }
}

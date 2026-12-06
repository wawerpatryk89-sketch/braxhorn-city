using UnityEngine;

// A single animal in the deep offshore sea. The warning fixes the target;
// the jaw and the swimmer must physically meet during the closing part of bite.
[DisallowMultipleComponent]
[DefaultExecutionOrder(5300)]
public sealed class BraxChampionsRekin : MonoBehaviour
{
    public enum Stan { PozaZasiegiem, Patrol, Ostrzezenie, Szarza, Odplywa, PatrolDomowy, Powrot }
    public Stan Faza { get; private set; }
    public GameObject model;
    public Animation ruch;
    public BraxGymPlayer gracz;
    public BraxChampionsKrewWodzie krew;
    public float K=1f, powierzchnia, krokBrzegu, poczatekBrzegu, kontakt=.47f, zwarcie=.58f, rozwarcie=.4f;
    public float[] brzeg = System.Array.Empty<float>();
    public Rect[] wille = System.Array.Empty<Rect>();
    public Vector3 pysk, polWymiaru, dom;
    public Vector2 promienieRewiru;
    public bool domSprawdzony;
    public const float ZasiegZainteresowaniaM=48f, WidocznoscM=155f;
    public const float OstrzezenieS=2.4f, OdBrzeguM=130f, MinGlebokoscM=10f;
    static readonly float[] KierunkiObejscia={55f,-55f,100f,-100f};
    const int Przeszkody = ~((1<<8)|(1<<29));
    const float PrzedKontaktem=.025f, PoKontakcie=.065f, CzasChwytu=.62f;
    float czasChwytu;
    static BraxChampionsRekin jedyny;
    bool wlasciciel, trafiony, zamrozony;
    float katPatrolu, obieg=1f, omijajDo;
    Vector3 obejscie;
    float czas, czekaj, sprawdzZa;
    Vector3 pozycjaAtaku, zapisanyCel, kierunekAtaku, sektorPatrolu, staryTulow;
    float predkoscAtaku, dnoPlywaka;

    void OnEnable()
    {
        if (jedyny && jedyny!=this) { if(model)model.SetActive(false); return; }
        jedyny=this; wlasciciel=true; Wylacz();
    }
    void OnDisable()
    {
        if (wlasciciel){if(trafiony && gracz)gracz.WypuscZeSzczek();Wylacz();if(jedyny==this)jedyny=null;wlasciciel=false;}
    }
    void Wylacz()
    {
        Faza=Stan.PozaZasiegiem; czas=0f; czekaj=0f; sprawdzZa=0f;
        if(model && model.activeSelf)model.SetActive(false);
    }
    public bool Daleko(Vector3 p)
    {
        if (brzeg.Length<2 || krokBrzegu<=0f) return false;
        float x=(p.x-poczatekBrzegu)/krokBrzegu;
        if(x<0f || x>=brzeg.Length-1)return false;
        int i=Mathf.FloorToInt(x);
        if(p.z>Mathf.Lerp(brzeg[i],brzeg[i+1],x-i)-OdBrzeguM*K)return false;
        foreach (var okno in wille)
        {
            float dx=Mathf.Max(0f,Mathf.Max(okno.xMin-p.x,p.x-okno.xMax));
            float dz=Mathf.Max(0f,Mathf.Max(okno.yMin-p.z,p.z-okno.yMax));
            if(dx*dx+dz*dz<OdBrzeguM*OdBrzeguM*K*K)return false;
        }
        return true;
    }
    bool Glebia(Vector3 p,out float dno)
    {
        dno=powierzchnia;
        if(!Daleko(p)||!Physics.Raycast(new Vector3(p.x,powierzchnia+22f*K,p.z),Vector3.down,out var hit,
             120f*K,Przeszkody,QueryTriggerInteraction.Ignore) || hit.collider.name!=BraxChampionsRafa.DnoDalekie)return false;
        dno=hit.point.y;
        return powierzchnia-dno>=MinGlebokoscM*K;
    }
    bool WodaDlaCiala(Vector3 p)
    {
        return Glebia(p,out var dno) && p.y>=dno+polWymiaru.y+.45f*K &&
               p.y<=GornaGranica();
    }
    float GornaGranica()
    {
        // During a surface strike the dorsal fin can break the surface. The
        // mouth stays in the water. The offshore patrol remains fully submerged.
        bool przyPowierzchni=Faza==Stan.Patrol || Faza==Stan.Ostrzezenie ||
                             Faza==Stan.Szarza || Faza==Stan.Odplywa || Faza==Stan.Powrot;
        return przyPowierzchni ? powierzchnia-pysk.y-.035f*K : powierzchnia-polWymiaru.y-.035f*K;
    }
    bool Droga(Vector3 od,Vector3 cel,Vector3 przod)
    {
        float r=Mathf.Max(polWymiaru.x,polWymiaru.y);
        float pol=Mathf.Max(0f,polWymiaru.z-r);
        var dz=przod.normalized*pol;
        if(!WodaDlaCiala(cel+dz)||!WodaDlaCiala(cel-dz))return false;
        if(Physics.CheckCapsule(cel-dz,cel+dz,r,Przeszkody,QueryTriggerInteraction.Ignore))return false;
        var d=cel-od; float dl=d.magnitude;
        return dl<.0001f || !Physics.CapsuleCast(od-dz,od+dz,r,d/dl,dl,Przeszkody,QueryTriggerInteraction.Ignore);
    }
    void Klip(string nazwa,float fade=.16f)
    {
        var klip=ruch[nazwa];
        if(klip==null)return;
        klip.speed=1f;klip.wrapMode=WrapMode.Loop;
        if(!ruch.IsPlaying(nazwa))ruch.CrossFade(nazwa,fade,PlayMode.StopAll);
    }
    // This loop is baked against the finished scene, including the actual deep-water
    // floor. Its clock and world position keep moving while the skin is out of range.
    public Vector3 PunktPatrolu(float kat) => dom+new Vector3(
        Mathf.Cos(kat)*promienieRewiru.x,.22f*K*Mathf.Sin(2f*kat),Mathf.Sin(kat)*promienieRewiru.y);

    public bool SprawdzRewir()
    {
        if(promienieRewiru.x<=0f || promienieRewiru.y<=0f || !Glebia(dom,out _))return false;
        var od=PunktPatrolu(0f);
        for(int i=1;i<=64;i++)
        {
            var cel=PunktPatrolu(i*Mathf.PI/32f);
            if(!Droga(od,cel,(cel-od).normalized))return false;
            od=cel;
        }
        return true;
    }
    void Widocznosc(bool pokaz)
    {
        if(model.activeSelf==pokaz)return;
        model.SetActive(pokaz);
        if(pokaz){ruch.enabled=true;Klip("swim",0f);}
    }
    void ZacznijPatrol()
    {
        katPatrolu=0f;obieg=1f;
        var start=PunktPatrolu(0f);
        model.transform.SetPositionAndRotation(start,Quaternion.LookRotation(PunktPatrolu(.01f)-start));
        Faza=Stan.PatrolDomowy;
    }
    void DoDomu(float zwloka)
    {
        var p=model.transform.position-dom;
        katPatrolu=Mathf.Atan2(p.z/promienieRewiru.y,p.x/promienieRewiru.x);
        czekaj=zwloka;czas=0f;sprawdzZa=0f;omijajDo=0f;trafiony=false;Faza=Stan.Powrot;
        if(model.activeSelf)Klip("swim");
    }
    void PatrolDomowy(float dt,bool blisko)
    {
        var t=model.transform;
        float dx=promienieRewiru.x*Mathf.Sin(katPatrolu), dz=promienieRewiru.y*Mathf.Cos(katPatrolu);
        float dalej=katPatrolu+obieg*1.35f*K*dt/Mathf.Max(K,Mathf.Sqrt(dx*dx+dz*dz));
        var cel=PunktPatrolu(dalej);
        var d=cel-t.position;
        if(d.sqrMagnitude<.0000001f)return;
        if(blisko && !Droga(t.position,cel,d.normalized)){obieg=-obieg;return;}
        katPatrolu=Mathf.Repeat(dalej,Mathf.PI*2f);
        var q=Quaternion.RotateTowards(t.rotation,Quaternion.LookRotation(d),100f*dt);
        t.SetPositionAndRotation(cel,q);
    }
    void Powrot(float dt)
    {
        var t=model.transform;var cel=PunktPatrolu(katPatrolu);
        if((t.position-cel).sqrMagnitude<=.0025f*K*K)
        {
            t.position=cel;Faza=Stan.PatrolDomowy;return;
        }
        if(omijajDo>0f && (t.position-obejscie).sqrMagnitude>.04f*K*K)
        {
            omijajDo-=dt;
            if(Przesun(obejscie,2.6f*K,dt))return;
        }
        omijajDo=0f;
        if(Przesun(cel,2.6f*K,dt))return;
        var kierunek=Vector3.ProjectOnPlane(cel-t.position,Vector3.up).normalized;
        foreach(float kat in KierunkiObejscia)
        {
            var d=Quaternion.Euler(0f,kat,0f)*kierunek;
            obejscie=t.position+d*4f*K;
            if(!Droga(t.position,obejscie,d))continue;
            omijajDo=2f;return;
        }
    }
    void RozpocznijPolowanie(Vector3 tulow)
    {
        var bok=Vector3.ProjectOnPlane(model.transform.position-tulow,Vector3.up);
        var bokPlywaka=Vector3.ProjectOnPlane(gracz.transform.right,Vector3.up).normalized;
        sektorPatrolu=Vector3.Dot(bok,bokPlywaka)<0f?-bokPlywaka:bokPlywaka;
        Widocznosc(true);Klip("swim");staryTulow=tulow;trafiony=false;czas=0f;
        Faza=Stan.Patrol;
    }
    bool Przesun(Vector3 cel,float predkosc,float dt)
    {
        var t=model.transform;var d=cel-t.position;
        if(d.sqrMagnitude<.000001f*K*K)return true;
        var nowa=Vector3.MoveTowards(t.position,cel,predkosc*dt);
        var przod=Quaternion.RotateTowards(t.rotation,Quaternion.LookRotation(d),100f*dt)*Vector3.forward;
        // During the approach to a surface swimmer, level the head and tail
        // before either reaches the surface. Use the animated hull dimensions.
        float zapas=GornaGranica()-nowa.y-.015f*K;
        float sinMax=Mathf.Clamp(zapas/Mathf.Max(.01f*K,polWymiaru.z),0f,.32f);
        float sin=Mathf.Clamp(przod.y,-sinMax,sinMax);
        var poziom=Vector3.ProjectOnPlane(przod,Vector3.up).normalized;
        if(poziom.sqrMagnitude<.01f)poziom=Vector3.ProjectOnPlane(t.forward,Vector3.up).normalized;
        var q=Quaternion.LookRotation(poziom*Mathf.Sqrt(1f-sin*sin)+Vector3.up*sin);
        if(!Droga(t.position,nowa,q*Vector3.forward))return false;
        t.SetPositionAndRotation(nowa,q);return true;
    }
    void Zasygnalizuj(Vector3 tulow)
    {
        // Aim once. A sideways swim, dive, ladder, boat, or leaving the deep
        // water during the warning can clear the committed line.
        zapisanyCel=tulow;
        zapisanyCel.y=Mathf.Clamp(zapisanyCel.y-pysk.y,dnoPlywaka+polWymiaru.y+.52f*K,
                                 GornaGranica()-.04f*K)+pysk.y;
        czas=0f;Faza=Stan.Ostrzezenie;
        Klip("swim");
        BraxChampionsGry.Pokaz("REKIN! PŁYŃ W BOK!",OstrzezenieS);
    }
    bool RozpocznijAtak()
    {
        var t=model.transform;
        var d=Vector3.ProjectOnPlane(zapisanyCel-t.position,Vector3.up);
        if(d.sqrMagnitude<K*K)return false;
        kierunekAtaku=d.normalized;
        var q=Quaternion.LookRotation(kierunekAtaku);
        // A slight vertical/lateral offset of the real jaw relative to the
        // centre is retained. Its contact anchor reaches the locked point at
        // exactly the authored jaw closure time.
        pozycjaAtaku=t.position;
        var doCelu=zapisanyCel-(pozycjaAtaku+q*pysk);
        if(doCelu.sqrMagnitude<.04f*K*K)return false;
        kierunekAtaku=doCelu.normalized;
        predkoscAtaku=doCelu.magnitude/Mathf.Max(.1f,kontakt);
        float koniec=kontakt+PoKontakcie+.16f;
        if(!Droga(pozycjaAtaku,pozycjaAtaku+kierunekAtaku*predkoscAtaku*koniec,q*Vector3.forward))return false;
        t.rotation=q;czas=0;czasChwytu=0;Faza=Stan.Szarza;
        var klip=ruch["bite"];klip.wrapMode=WrapMode.ClampForever;klip.speed=0;
        ruch.Play("bite");klip.time=0;ruch.Sample();
        return true;
    }
    public static bool Trafia(Vector3 p0,Vector3 p1,Vector3 b0,Vector3 b1,float promien,out float t)
    {
        var a=p0-b0;var zmiana=(p1-b1)-a;
        t=zmiana.sqrMagnitude>1e-9f ? Mathf.Clamp01(-Vector3.Dot(a,zmiana)/zmiana.sqrMagnitude) : 0f;
        return (a+t*zmiana).sqrMagnitude<=promien*promien;
    }
    void Ucieka()
    {
        if(trafiony)gracz.WypuscZeSzczek();
        Faza=Stan.Odplywa;czas=0f;
        var t=model.transform;
        kierunekAtaku=Vector3.ProjectOnPlane(t.forward,Vector3.up).normalized;
        if(kierunekAtaku.sqrMagnitude<.01f)kierunekAtaku=sektorPatrolu;
        Klip("swim_fast");
    }
    void KrokAtaku(float dt,Vector3 tulow)
    {
        var t=model.transform;
        if(trafiony)
        {
            // Keep the waist between the same two dental rows throughout the
            // clamp. Tug once, reopen the actual jaw, then release the swimmer.
            czasChwytu+=dt;
            var klipChwytu=ruch["bite"];
            klipChwytu.time=czasChwytu<CzasChwytu
                ? Mathf.Lerp(kontakt,zwarcie,Mathf.Clamp01(czasChwytu/.34f))
                : Mathf.Lerp(zwarcie,rozwarcie,Mathf.Clamp01((czasChwytu-CzasChwytu)/.18f));
            ruch.Sample();
            if(czasChwytu<CzasChwytu)
            {
                var p=t.position+t.forward*(.56f*K*dt);
                if(Droga(t.position,p,t.forward))t.position=p;
            }
            gracz.PrzytrzymajWSzczekach(t.TransformPoint(pysk));
            if(czasChwytu>=CzasChwytu+.18f)Ucieka();
            return;
        }
        float od=czas;czas+=dt;
        var p0=t.TransformPoint(pysk);var nowa=pozycjaAtaku+kierunekAtaku*predkoscAtaku*czas;
        if(!Droga(t.position,nowa,t.forward)){Ucieka();return;}
        t.position=nowa;
        var klip=ruch["bite"];klip.time=Mathf.Min(klip.length,czas);ruch.Sample();
        float start=Mathf.Max(od,kontakt-PrzedKontaktem),koniec=Mathf.Min(czas,kontakt+PoKontakcie);
        if(!trafiony && start<=koniec)
        {
            float a=Mathf.InverseLerp(od,czas,start), b=Mathf.InverseLerp(od,czas,koniec);
            var p1=t.TransformPoint(pysk);var u=Vector3.Lerp(p0,p1,a);var v=Vector3.Lerp(p0,p1,b);
            if(Trafia(u,v,Vector3.Lerp(staryTulow,tulow,a),Vector3.Lerp(staryTulow,tulow,b),
                       Mathf.Min(gracz.body.radius,.20f*K),out var f) && gracz.UgryzienieRekina(dnoPlywaka,powierzchnia,t.forward))
            {
                trafiony=true;
                // Clamp on the swept contact, including coarse mobile frames.
                t.position+=Vector3.Lerp(u,v,f)-p1;
                gracz.PrzytrzymajWSzczekach(t.TransformPoint(pysk));
                klip.time=kontakt;ruch.Sample();
                krew.Pokaz(Vector3.Lerp(u,v,f),t.forward,K);
            }
        }
        if(!trafiony && czas>=kontakt+PoKontakcie+.16f)Ucieka();
    }
    bool MozePolowac() => gracz && gracz.ready && !gracz.Martwy && gracz.Swimming && gracz.body && gracz.body.enabled &&
        !gracz.seat && !gracz.vessel && !gracz.championsCar && !(gracz.waterMotion && gracz.waterMotion.Busy) &&
        gracz.cityWorld && !gracz.cityWorld.loading && gracz.cityWorld.area=="mistrzowie";

    void LateUpdate()
    {
        if(!wlasciciel){if(jedyny)return;jedyny=this;wlasciciel=true;Wylacz();}
        if(!gracz || !model || !ruch || !krew || !domSprawdzony)return;
        bool pauza=gracz.Wstrzymany || Time.timeScale<=0f;
        if(pauza!=zamrozony){ruch.enabled=!pauza;zamrozony=pauza;}
        if(pauza)return;
        float dt=Mathf.Min(Time.deltaTime,.16f);
        if(dt<=0f)return;
        if(Faza==Stan.PozaZasiegiem)ZacznijPatrol();
        if(Faza==Stan.PatrolDomowy || Faza==Stan.Powrot)
        {
            var pozycja=model.transform.position;
            var oko=gracz.view?gracz.view.transform.position:gracz.transform.position;
            bool blisko=(oko-pozycja).sqrMagnitude<=WidocznoscM*WidocznoscM*K*K;
            Widocznosc(blisko);
            if(Faza==Stan.PatrolDomowy)PatrolDomowy(dt,blisko);else Powrot(dt);
            czekaj=Mathf.Max(0f,czekaj-dt);sprawdzZa-=dt;
            if(Faza==Stan.PatrolDomowy && czekaj<=0f && sprawdzZa<=0f && MozePolowac())
            {
                sprawdzZa=.25f;
                var plywak=gracz.TulowPlywaka;
                if((plywak-model.transform.position).sqrMagnitude<=ZasiegZainteresowaniaM*ZasiegZainteresowaniaM*K*K &&
                   Glebia(plywak,out dnoPlywaka))RozpocznijPolowanie(plywak);
            }
            return;
        }
        bool poTrafieniu=trafiony && gracz.Martwy && (Faza==Stan.Szarza || Faza==Stan.Odplywa);
        if(!poTrafieniu && !MozePolowac()){DoDomu(5f);return;}
        var tulow=gracz.TulowPlywaka;
        if(!poTrafieniu && (!Daleko(tulow) || (tulow-staryTulow).sqrMagnitude>16f*K*K ||
           (tulow-dom).sqrMagnitude>110f*110f*K*K)){DoDomu(5f);return;}
        sprawdzZa-=dt;
        if(!poTrafieniu && sprawdzZa<=0f)
        {
            sprawdzZa=.25f;
            if(!Glebia(tulow,out dnoPlywaka)){DoDomu(5f);return;}
        }
        var t=model.transform;
        if(Faza==Stan.Patrol)
        {
            czas+=dt;
            var bok=Quaternion.Euler(0f,Mathf.Sin(czas*.55f)*15f,0f)*sektorPatrolu;
            var cel=tulow+bok*7.2f*K;
            cel.y=Mathf.Clamp(tulow.y-pysk.y,dnoPlywaka+polWymiaru.y+.52f*K,GornaGranica()-.04f*K);
            if(!Przesun(cel,2.35f*K,dt)){DoDomu(6f);return;}
            if(czas>=3f && Vector3.Distance(t.position,cel)<.8f*K)Zasygnalizuj(tulow);
        }
        else if(Faza==Stan.Ostrzezenie)
        {
            czas+=dt;
            var d=Vector3.ProjectOnPlane(zapisanyCel-t.position,Vector3.up);
            if(d.sqrMagnitude>.001f)
            {
                var q=Quaternion.RotateTowards(t.rotation,Quaternion.LookRotation(d),100f*dt);
                var p=t.position;p.y=Mathf.MoveTowards(p.y,zapisanyCel.y-pysk.y,dt*1.25f*K);
                if(!Droga(t.position,p,q*Vector3.forward)){Ucieka();return;}
                t.SetPositionAndRotation(p,q);
            }
            if(czas>=OstrzezenieS && !RozpocznijAtak())Ucieka();
        }
        else if(Faza==Stan.Szarza)KrokAtaku(dt,tulow);
        else
        {
            czas+=dt;
            var cel=t.position+kierunekAtaku*6f*K;cel.y=Mathf.MoveTowards(cel.y,powierzchnia-2.7f*K,dt*K);
            if(!Przesun(cel,2.9f*K,dt) || czas>=4.4f)DoDomu(18f);
        }
        staryTulow=tulow;
    }
}

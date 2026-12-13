using System;
using System.Collections.Generic;
using UnityEngine;

// One station per cruise ship. +Z is out to sea, Y=0 is the platform surface.
// The player's water controller owns input, pausing, resetting and buoyancy.
public sealed class BraxLinaStatku : MonoBehaviour
{
    public BoxCollider podest;
    public Vector3 chwyt;
    public float metrow, wysokosc;
    const int Maska = ~((1 << 8) | (1 << 29));
    const float Grawitacja = 18f; // same world units as BraxGymPlayer
    const float Zanurzenie = 1.48f;
    const float ZasiegChwytu = 2.25f, GlebokoscChwytu = 3.2f;
    static readonly List<BraxLinaStatku> miejsca = new List<BraxLinaStatku>();
    enum Stan { Wolna, Skok, Chwyt, Lina, Wyjscie, Stopy }
    Stan stan;
    BraxRejsStatku rejs;
    BraxGymPlayer gracz;
    Transpozycja oboz;
    Vector3 start, cel;
    Quaternion kierunek;
    float czas, koniec, opad, lot, chwytY;
    float Tafla => transform.position.y - wysokosc;
    Vector3 Hak => transform.TransformPoint(chwyt);
    Vector3 Podloga => transform.TransformPoint(new Vector3(0,0,-.86f * metrow));
    bool WTrasie => rejs && rejs.WTrasie;
    float ochrona;
    void OnEnable()
    {
        rejs = GetComponentInParent<BraxRejsStatku>();
        if (!miejsca.Contains(this)) miejsca.Add(this);
    }
    void OnDisable()
    {
        miejsca.Remove(this);
        if (gracz) Awaryjnie();
    }
    public static bool NaLinie(BraxGymPlayer p)
    {
        foreach (var l in miejsca)
            if (l && l.stan != Stan.Wolna && l.gracz == p) return true;
        return false;
    }
    public static bool Zajeta(Transform statek)
    {
        foreach (var l in miejsca)
            if (l && l.stan != Stan.Wolna && l.transform.IsChildOf(statek)) return true;
        return false;
    }

    // The swimmer can be on the far side of the buoy after a dive. Directions
    // follow the current camera yaw, like the movement joystick.
    public static string Drogowskaz(BraxGymPlayer p)
    {
        if (!p || !p.Swimming || !p.view || !p.waterMotion || p.waterMotion.Busy) return null;
        BraxLinaStatku l = null;
        float min = float.PositiveInfinity;
        Vector3 doLiny = Vector3.zero;
        foreach (var s in miejsca)
        {
            if (!s || s.WTrasie || !s.podest || !s.podest.enabled || p.transform.position.y > s.Tafla + .5f) continue;
            var d = Vector3.ProjectOnPlane(s.Hak-p.transform.position,Vector3.up);
            if (d.sqrMagnitude>32f*32f*s.metrow*s.metrow || d.sqrMagnitude>=min) continue;
            min=d.sqrMagnitude; l=s; doLiny=d;
        }
        if (!l || Znajdz(p)) return null;
        if (min <= ZasiegChwytu*ZasiegChwytu && p.transform.position.y < l.Tafla-GlebokoscChwytu)
            return BraxTeksty.T("hud.lina.tafla");
        var widok = Vector3.ProjectOnPlane(p.view.transform.forward,Vector3.up);
        float kat = Vector3.SignedAngle(widok,doLiny,Vector3.up);
        string kier = Mathf.Abs(kat) <= 30f ? "hud.lina.przod" :
            Mathf.Abs(kat) >= 150f ? "hud.lina.tyl" : kat < 0 ? "hud.lina.lewo" : "hud.lina.prawo";
        return BraxTeksty.F(kier, Mathf.CeilToInt(Mathf.Sqrt(min) / l.metrow));
    }

    public static BraxLinaStatku Znajdz(BraxGymPlayer p)
    {
        if (!p || !p.ready || p.Martwy || p.vessel || p.seat || p.championsCar || !p.body || !p.body.enabled) return null;
        foreach (var l in miejsca)
        {
            if (!l || l.stan != Stan.Wolna || l.WTrasie || !l.podest || !l.podest.enabled) continue;
            var tutaj = l.transform.InverseTransformPoint(p.transform.position);
            if (p.Swimming)
            {
                var d = tutaj - l.chwyt;
                if (Mathf.Abs(tutaj.y + l.wysokosc) > GlebokoscChwytu || d.z < -1.25f ||
                    d.x*d.x + d.z*d.z > ZasiegChwytu*ZasiegChwytu) continue;
                if (!l.WolneWyjscie(p.body)) continue;
                return l;
            }
            if (Time.time < l.ochrona || Mathf.Abs(tutaj.y) > .33f || tutaj.z < -2.45f*l.metrow || tutaj.z > .08f || !p.body.isGrounded) continue;
            if (!l.podest.Raycast(new Ray(p.transform.position + Vector3.up*.4f,Vector3.down),out _, .85f)) continue;
            return l;
        }
        return null;
    }

    bool WolnyChwyt(BraxGymPlayer p)
    {
        // A smaller craft may now be beside the line. Check both the approach
        // from the swimmer's shoulders and the vertical climb outside the lip.
        var c = p.body;
        var b = Hak + transform.forward*(c.radius+c.skinWidth);
        var a = b; a.y = Tafla-Zanurzenie+c.radius;
        var startChwytu = p.transform.position + Vector3.up*(c.height*.62f);
        return !Physics.CheckCapsule(a,b,c.radius,Maska,QueryTriggerInteraction.Ignore) &&
            !Physics.CheckCapsule(startChwytu,a+Vector3.up, c.radius*.8f,Maska,QueryTriggerInteraction.Ignore);
    }
    bool WolneWyjscie(CharacterController c)
    {
        var a = Podloga + Vector3.up*(c.radius+c.skinWidth+.03f);
        var b = Podloga + Vector3.up*(c.height-c.radius+.04f);
        return !Physics.CheckCapsule(a,b,c.radius,Maska,QueryTriggerInteraction.Ignore);
    }

    // Run To Dive ends after only 2.0554 units of descent. Continue with its
    // last measured velocity until the actual sea, never the pool or ship roof.
    Vector3 Tor(float t)
    {
        var clip = BraxChampionsWater.DiveTravel(Mathf.Clamp01(t / koniec));
        float dalej = Mathf.Max(0f, t-koniec);
        var delta = BraxChampionsWater.DiveTravel(1f) - BraxChampionsWater.DiveTravel(.95f);
        float x = clip.x + dalej * delta.x / (.05f * koniec);
        float y = clip.y - opad*dalej - .5f*Grawitacja*dalej*dalej;
        // Keep the soles on deck through the crouch; lift off before the lip.
        return start + transform.forward*x + Vector3.up*(x < 2f ? Mathf.Max(0f,y) : y);
    }
    bool SprawdzSkok(BraxGymPlayer p)
    {
        koniec = p.clips["WaterDive"].length;
        var koncowka = BraxChampionsWater.DiveTravel(1f);
        opad = (BraxChampionsWater.DiveTravel(.95f).y - koncowka.y) / (.05f * koniec);
        float h = start.y + koncowka.y - Tafla + Zanurzenie;
        if (h <= 0f || opad <= 0f) return false;
        lot = koniec + 2f*h / (Mathf.Sqrt(opad*opad + 2f*Grawitacja*h) + opad);
        var koniecSkoku = Tor(lot) - transform.right * (Vector3.Dot(start-transform.position,transform.right)+.18f*metrow);
        var woda = BraxChampionsWater.StrefaMorza(koniecSkoku);
        if (!woda || !woda.Obszar.Contains(koniecSkoku) || Mathf.Abs(woda.waterSurface.position.y - Tafla) > .25f) return false;
        // A box over the water beneath the flight path also catches a yacht that
        // has moored beneath the platform. Do not include the launch floor.
        var a = transform.position + transform.forward*.75f - transform.right*(.18f*metrow);
        var rozmiar = new Vector3(.65f,(wysokosc + Zanurzenie + 4f)*.5f,Vector3.Dot(koniecSkoku-a,transform.forward)*.5f+.19f);
        var srodek = (a + koniecSkoku)*.5f + Vector3.up*.65f;
        return rozmiar.z > 0f && !Physics.CheckBox(srodek,rozmiar,transform.rotation,Maska,QueryTriggerInteraction.Ignore);
    }
    public bool Zacznij(BraxGymPlayer p)
    {
        if (Znajdz(p) != this || !p.clips) return false;
        foreach (var klip in new[]{"WaterDive","WaterEdge","WaterPull","Idle","WaterSwim"})
            if (p.clips[klip]==null || p.clips[klip].length <= 0f) return false;
        start = p.transform.position; kierunek = p.transform.rotation;
        if (!p.Swimming)
        {
            // Carry sideways alignment through the first part of the run.
            if (!SprawdzSkok(p))
            {
                var hud = FindAnyObjectByType<BraxTouchControls>();
                if (hud) hud.Komunikat(BraxTeksty.T("hud.lina.blokada"), 2f);
                return false;
            }
            stan = Stan.Skok;
        }
        else
        {
            if (!WolnyChwyt(p))
            {
                var hud = FindAnyObjectByType<BraxTouchControls>();
                if (hud) hud.Komunikat(BraxTeksty.T("hud.lina.przeszkoda"), 2f);
                return false;
            }
            if (oboz == null || oboz.model != p.visual) oboz = new Transpozycja(p.visual);
            if (!oboz.Gotowa) { Debug.LogWarning("BRAX_LINA brak kości modelu"); return false; }
            stan = Stan.Chwyt;
        }
        gracz = p; czas = 0f;
        // Explicit samples prevent root motion from overwriting the world path.
        p.MoveInput("0,0");
        p.clips.Stop();
        if (stan != Stan.Skok) p.body.enabled = false;
        return true;
    }

    void Probka(string nazwa, float u)
    {
        var c = gracz.clips.GetClip(nazwa);
        c.SampleAnimation(gracz.clips.gameObject, Mathf.Clamp01(u)*c.length);
    }
    public bool Krok(float dt)
    {
        if (stan == Stan.Wolna) return false;
        if (!gracz || !gracz.body || !gracz.clips || !podest || !podest.enabled || WTrasie) { Awaryjnie(); return false; }
        if (gracz.Wstrzymany || dt <= 0f) return true;
        czas += dt;
        var g = gracz.transform;
        var f = transform.forward;
        if (stan == Stan.Skok)
        {
            g.rotation = Quaternion.Slerp(kierunek, transform.rotation, Mathf.Clamp01(czas*5f));
            Probka("WaterDive", czas / koniec);
            var p = Tor(Mathf.Min(czas,lot));
            float bok = Vector3.Dot(start-transform.position,transform.right);
            p -= transform.right * ((bok+.18f*metrow) * Mathf.SmoothStep(0f,1f,czas/.32f));
            var przeszkody = gracz.body.Move(p-g.position);
            if ((przeszkody & (CollisionFlags.Sides|CollisionFlags.Above)) != 0 ||
                ((przeszkody & CollisionFlags.Below) != 0 && czas > koniec*.8f))
                return Koniec(BraxChampionsWater.StrefaMorza(g.position));
            if (czas >= lot) return Koniec(BraxChampionsWater.StrefaMorza(g.position));
            return true;
        }

        // Position the camera over open water off the shoulder as in the camp.
        // Use the player's collision-aware camera, including its anti-clipping.
        if (gracz.view && (stan == Stan.Chwyt || (stan == Stan.Lina && czas < .75f)))
        {
            var rot = gracz.view.transform.eulerAngles;
            gracz.LookDelta(Mathf.MoveTowards(0f,Mathf.DeltaAngle(rot.y,transform.eulerAngles.y+145f),125f*dt),
                            Mathf.MoveTowards(0f,Mathf.DeltaAngle(rot.x,12f),48f*dt));
        }
        g.rotation = Quaternion.Slerp(kierunek,Quaternion.LookRotation(-f),stan == Stan.Chwyt ? Mathf.Clamp01(czas*3f) : 1f);
        if (stan == Stan.Chwyt)
        {
            float u = Mathf.Clamp01(czas/.85f);
            Probka("WaterEdge", .64f+u*.36f);
            var celChwytu = Hak; celChwytu.y = Tafla + .48f;
            var punkt = celChwytu - (oboz.Dlonie-g.position);
            g.position = Vector3.Lerp(start,punkt,Mathf.SmoothStep(0f,1f,u));
            if (u>=1f)
            {
                start = g.position;
                chwytY = celChwytu.y;
                czas=0f; stan=Stan.Lina;
            }
        }
        else if (stan == Stan.Lina)
        {
            Probka("Idle", .30f);
            if (oboz.Wspinaj(g, Hak, start, chwytY, czas, metrow))
            {
                start=g.position; czas=0f; stan=Stan.Wyjscie;
            }
        }
        else if (stan == Stan.Wyjscie)
        {
            float u=Mathf.Clamp01(czas / gracz.clips["WaterPull"].length);
            Probka("WaterPull",u);
            var uchwyt = transform.position - (oboz.Dlonie-g.position) + transform.right*(chwyt.x*.56f);
            var korzen = Podloga - Vector3.ProjectOnPlane(oboz.Stopy-g.position,Vector3.up)
                + Vector3.up*(gracz.body.skinWidth+g.position.y-oboz.Podeszwa);
            var w = Vector3.Lerp(uchwyt,korzen,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.50f,.94f,u)));
            g.position = Vector3.Lerp(start,w,Mathf.SmoothStep(0f,1f,u*7f));
            if (u >= 1f)
            {
                if (!WolneWyjscie(gracz.body)) { Awaryjnie(); return false; }
                start=g.position; cel=Podloga+Vector3.up*gracz.body.skinWidth;
                czas=0f; stan=Stan.Stopy;
                gracz.clips.CrossFade("Idle",.28f,PlayMode.StopAll);
            }
        }
        else
        {
            g.position=Vector3.Lerp(start,cel,Mathf.SmoothStep(0f,1f,czas/.3f));
            if(czas>=.3f) { ochrona=Time.time+1.2f; return Koniec(null); }
        }
        return true;
    }
    bool Koniec(BraxChampionsPoolSwimVolume woda)
    {
        var p=gracz;
        bool doMorza=woda && woda.waterSurface && woda.Obszar.Contains(p.transform.position);
        Przerwij();
        if (doMorza) p.EnterSwimmingZone(woda.GetInstanceID(),woda.waterSurface.position.y);
        p.FinishWaterAction(doMorza);
        return false;
    }
    public void Przerwij()
    {
        if (gracz && gracz.body) gracz.body.enabled=true;
        stan=Stan.Wolna; gracz=null;
    }
    void Awaryjnie()
    {
        if(!gracz || !gracz.body || !gracz.clips) { Przerwij(); return; }
        if (stan!=Stan.Skok)
        {
            var p=Hak+transform.forward*1.15f; p.y=Tafla-Zanurzenie;
            gracz.transform.position=p;
        }
        Koniec(BraxChampionsWater.StrefaMorza(gracz.transform.position));
    }

    // Port of Obóz c287ea3 drazek_i_lina.py:rope_climb and BraxObozLina.IK.
    // The camp exports OBOZ_LINA to its Arena rig at preparation time. The
    // city uses a legacy Animation on BraxOriginal at .024. Retain that rig,
    // measuring both arms and solving the same two successive grips on it.
    sealed class Transpozycja
    {
        public readonly Transform model;
        readonly Konczyna lewa, prawa;
        readonly Transform glowa, biodra;
        public bool Gotowa => lewa.Gotowa && prawa.Gotowa && glowa && biodra;
        public float Podeszwa => Mathf.Min(lewa.Podeszwa,prawa.Podeszwa);
        public Vector3 Dlonie => (lewa.dlon.position+prawa.dlon.position)*.5f;
        public Vector3 Stopy => (lewa.stopa.position+prawa.stopa.position)*.5f;
        public Transpozycja(Transform korzen)
        {
            model=korzen;
            var kosci=korzen.GetComponentsInChildren<Transform>(true);
            Transform Kosc(string nazwa)
            {
                foreach(var k in kosci)
                    if (k.name.EndsWith(nazwa,StringComparison.Ordinal)) return k;
                return null;
            }
            glowa=Kosc("Head"); biodra=Kosc("Hips");
            lewa=new Konczyna(Kosc,"Left");
            prawa=new Konczyna(Kosc,"Right");
        }
        static float S(float u) => Mathf.SmoothStep(0f,1f,Mathf.Clamp01(u));
        public bool Wspinaj(Transform root, Vector3 hak, Vector3 start, float poziom, float czas, float k)
        {
            // The city Idle is a sideways boxing stance. Square the shoulders
            // to the rope before solving both planted hands and both legs.
            float blend=S(czas/.28f);
            var osBarkow=Vector3.ProjectOnPlane(prawa.ramie.position-lewa.ramie.position,Vector3.up);
            var obrot=Quaternion.FromToRotation(osBarkow,root.right);
            biodra.rotation=Quaternion.Slerp(Quaternion.identity,obrot,blend)*biodra.rotation;
            float zasieg=Mathf.Min(lewa.Zasieg,prawa.Zasieg);
            int cykle=Mathf.Max(1,Mathf.CeilToInt((hak.y-poziom)/(2f*.39f*zasieg)));
            float krok=(hak.y-poziom)/(2*cykle);
            // Last high hand reaches the cleat exactly. Each pull follows
            // the grip by .12 of a cycle, with one hand planted at all times.
            float faza=Mathf.Min(cykle,Mathf.Max(0f,czas-.28f)/.88f);
            int numer=Mathf.Min(cykle-1,Mathf.FloorToInt(faza));
            float t=faza-numer;
            float ruch=krok*(S((t-.12f)/.36f)+S((t-.62f)/.36f));
            float poziomDolny=poziom+(2*numer-1)*krok;
            float jednostka=Mathf.Max(1f,glowa.position.y-Stopy.y);
            var barki=(lewa.ramie.position+prawa.ramie.position)*.5f-root.position;
            var f=root.forward;
            var r=root.right;
            var p=hak-f*(.43f*zasieg)-barki;
            p.y=poziomDolny+ruch+.19f*zasieg-barki.y;
            root.position=Vector3.Lerp(start,p,blend);
            for(int i=0;i<2;i++)
            {
                var strona=i==0?lewa:prawa;
                var bok=i==0?-r:r;
                float chwyt=S((t-i*.5f)/.24f);
                float otwarcie=Mathf.Sin(chwyt*Mathf.PI);
                var cel=hak-f*(jednostka*.07f*otwarcie);
                cel.y=poziomDolny+krok*(i+2f*chwyt);
                strona.Chwyc(cel,bok,f,k,otwarcie,blend);
                float kolano=.5f-.5f*Mathf.Cos(4f*Mathf.PI*(t-.06f));
                var stopa=root.position+(bok*.047f+f*(.16f+.045f*kolano)
                    +Vector3.up*(.14f+.14f*kolano+(i==0?.05f:0f)))*jednostka;
                IK(strona.udo,strona.lydka,strona.stopa,stopa,f+bok*.4f,blend);
            }
            return faza>=cykle;
        }

        sealed class Konczyna
        {
            public readonly Transform ramie, przedramie, dlon, udo, lydka, stopa;
            readonly Transform palceStopy;
            public float Podeszwa => palceStopy ? Mathf.Min(stopa.position.y,palceStopy.position.y) : stopa.position.y;
            readonly Transform[,] palce=new Transform[5,4];
            readonly bool lewa;
            public bool Gotowa => ramie && przedramie && dlon && udo && lydka && stopa;
            public float Zasieg => Vector3.Distance(ramie.position,przedramie.position)+Vector3.Distance(przedramie.position,dlon.position);
            public Konczyna(Func<string,Transform> kosc,string s)
            {
                lewa=s=="Left";
                ramie=kosc(s+"Arm"); przedramie=kosc(s+"ForeArm"); dlon=kosc(s+"Hand");
                udo=kosc(s+"UpLeg"); lydka=kosc(s+"Leg"); stopa=kosc(s+"Foot"); palceStopy=kosc(s+"ToeBase");
                var nazwy = new[]{"Index","Middle","Ring","Pinky","Thumb"};
                for (int i=0;i<5;i++)
                    for (int j=0;j<4;j++) palce[i,j]=kosc(s+"Hand"+nazwy[i]+(j+1));
            }
            public void Chwyc(Vector3 cel,Vector3 bok,Vector3 f,float k,float otwarcie,float blend)
            {
                var pole=bok-Vector3.up*.8f;
                if(!palce[0,0] || !palce[1,0] || !palce[3,0])
                {
                    IK(ramie,przedramie,dlon,cel+bok*.04f*k-f*.10f*k,pole,blend);
                    return;
                }
                // Pose the grip around the shaft, not the wrist joint. Keep
                // the thumb opposing the fingers, then open only the reaching hand.
                Vector3 os=lewa?Vector3.up:Vector3.down;
                Vector3 wzdluz=(f-bok*.72f).normalized;
                Vector3 doLiny=-bok*.81f-f*.58f;
                Vector3 rozstaw=palce[0,0].position-palce[3,0].position;
                Vector3 knykcie=palce[1,0].position-dlon.position;
                var obrot=Quaternion.LookRotation(wzdluz,os)*Quaternion.Inverse(Quaternion.LookRotation(knykcie,rozstaw));
                var orientacja=obrot*dlon.rotation;
                var nadgarstek=cel-obrot*knykcie-doLiny*(.043f*k)+wzdluz*(.005f*k);
                IK(ramie,przedramie,dlon,nadgarstek,pole,blend);
                dlon.rotation=Quaternion.Slerp(dlon.rotation,orientacja,blend);
                float zacisk=blend*(1f-.84f*otwarcie);
                for(int i=0;i<4;i++)
                {
                    for(int j=0;j<3;j++)
                    {
                        var a=palce[i,j]; var b=palce[i,j+1];
                        if (!a || !b) continue;
                        var radial=Vector3.ProjectOnPlane(a.position-cel,os);
                        float dl=(b.position-a.position).magnitude, promien=radial.magnitude;
                        if (dl<.0001f || promien<.0001f) continue;
                        float dotyk=Mathf.Max(Mathf.Sqrt(.035f*.035f*k*k+dl*dl*.53f*.53f),dl-promien+.001f);
                        float cos=Mathf.Clamp((promien*promien+dotyk*dotyk-dl*dl)/(2f*promien*dotyk),-1f,1f);
                        float znak=Vector3.Dot(Vector3.Cross(os,-doLiny),wzdluz)>0f?1f:-1f;
                        var kierunek=Quaternion.AngleAxis(znak*Mathf.Acos(cos)*Mathf.Rad2Deg,os)*radial.normalized*dotyk-radial;
                        var obrotPalca=Quaternion.FromToRotation(b.position-a.position,kierunek);
                        a.rotation=Quaternion.Slerp(a.rotation,obrotPalca*a.rotation,zacisk);
                    }
                }
                if(palce[4,0] && palce[4,1] && palce[4,2])
                    IK(palce[4,0],palce[4,1],palce[4,2],cel+(os*.045f-wzdluz*.044f)*k,os-doLiny*.3f,zacisk);
            }
        }
        static void IK(Transform a,Transform b,Transform c,Vector3 cel,Vector3 biegun,float w)
        {
            float la=Vector3.Distance(a.position,b.position),lb=Vector3.Distance(b.position,c.position);
            var wektor=cel-a.position;
            if(la<.001f || lb<.001f || wektor.sqrMagnitude<1e-8f) return;
            float d=Mathf.Clamp(wektor.magnitude,Mathf.Abs(la-lb)+.0001f,la+lb-.0001f);
            var os=wektor.normalized;
            var bok=Vector3.ProjectOnPlane(biegun,os);
            if(bok.sqrMagnitude<1e-6f) bok=Vector3.Cross(os,Vector3.right);
            float wzdluz=(la*la+d*d-lb*lb)/(2f*d);
            var lokiec=a.position+os*wzdluz+bok.normalized*Mathf.Sqrt(Mathf.Max(0f,la*la-wzdluz*wzdluz));
            var ruch=Quaternion.FromToRotation(b.position-a.position,lokiec-a.position);
            a.rotation=Quaternion.Slerp(a.rotation,ruch*a.rotation,w);
            ruch=Quaternion.FromToRotation(c.position-b.position,a.position+os*d-b.position);
            b.rotation=Quaternion.Slerp(b.rotation,ruch*b.rotation,w);
        }
    }
}

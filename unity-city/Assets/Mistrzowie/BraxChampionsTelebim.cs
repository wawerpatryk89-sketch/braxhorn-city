using UnityEngine;

// THE QUAD TRACK'S BIG SCREEN, LIVE (owner 9.12.2026 13:24-13:26: "stara pikselowa tablica ma być usunięta ... Kamery ustawimy na
// torze i będzie można oglądać przejazd tam. Jak będę jechał ... Widzowie będą mogli patrzeć i będą mogli oglądać tam na bieżąco
// trasę", "Na drugiej tablicy można tak zrobić?", "Tak samo start będzie pokazywać ta tablica", "Dobry pomysł"; 13:26 "mamy ten
// taras u góry, tam też można by było ... coś dać, żeby można było oglądać ... żeby nie było za ciężko na telefon, ale zrób jak
// najlepiej"). Where the race board's pixels were, the live picture of the track's TV cameras on their poles: the start's camera
// (the gate) while nobody rides or the race counts down, else the camera nearest the ridden quad, its head turning after it and
// zooming to it - cut no sooner than 2.5 s after the last cut, as a director does; the VIP terrace's screen shows the same.
// For a phone: ONE picture for every screen (512 x 256), rendered by hand twelve times a second and only while a screen is on
// screen and near (the casino's monitoring does the same), the cameras themselves never on; their bodies' heads turn with them.
[DisallowMultipleComponent]
public sealed class BraxChampionsTelebim : MonoBehaviour
{
    public Renderer[] ekrany = new Renderer[0];          // the big screen, the terrace's screen
    public float[] zasiegi = new float[0];              // each screen's distance it is watched from (world units)
    public Camera pokladowa;
    public Camera[] kamery = new Camera[0];             // the trackside cameras, [0] the start's
    public BraxChampionsWyscig wyscig;
    public int szer = 512, wys = 256;
    public float klatek = 12f, ramka = 7f, ciecie = 2.5f;   // pictures a second; the frame's width on the rider (world units); a cut's least gap

    RenderTexture rt; Quaternion[] spoczynek = new Quaternion[0]; float[] fov = new float[0];
    readonly Plane[] widok = new Plane[6];
    Material[] oryginal, transmisja;
    bool[] ukryty;
    int aktywna; float nastepna, ostatnieCiecie = -99f; Vector3 cel;

    void Start()
    {
        if (kamery.Length == 0 || ekrany.Length == 0) { enabled = false; return; }
        rt = new RenderTexture(szer, wys, 24, RenderTextureFormat.ARGB32) { name = "tor kładów telebim na żywo" };
        oryginal = new Material[ekrany.Length];
        transmisja = new Material[ekrany.Length];
        ukryty = new bool[ekrany.Length];
        for (int i = 0; i < ekrany.Length; i++)
        {
            var e = ekrany[i];
            if (!e || !e.sharedMaterial) continue;
            oryginal[i] = e.sharedMaterial;
            var m = new Material(e.sharedMaterial) { name = e.sharedMaterial.name + " (na żywo)" };
            m.mainTexture = rt; if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", rt);
            e.sharedMaterial = transmisja[i] = m;
        }
        spoczynek = new Quaternion[kamery.Length]; fov = new float[kamery.Length];
        for (int i = 0; i < kamery.Length; i++)
        {
            if (!kamery[i]) continue;
            kamery[i].enabled = false; kamery[i].targetTexture = rt;
            spoczynek[i] = kamery[i].transform.rotation; fov[i] = kamery[i].fieldOfView;
        }
        if (pokladowa) { pokladowa.enabled = false; pokladowa.targetTexture = rt; }
        klatek = Mathf.Clamp(klatek, 1f, 12f);
        if (kamery[0]) Renderuj(kamery[0]);                                    // the start's picture from the first frame
        nastepna = Time.time + 1f / klatek;
    }

    void Renderuj(Camera k)
    {
        // Android may have discarded the texture while backgrounded. Never sample
        // the target we are writing, even if a camera pans across the other screen.
        if (!rt.IsCreated() && !rt.Create()) return;
        for (int i = 0; i < ekrany.Length; i++)
        {
            if (!ekrany[i]) continue;
            ukryty[i] = ekrany[i].forceRenderingOff;
            ekrany[i].forceRenderingOff = true;
        }
        try { k.Render(); }
        finally
        {
            for (int i = 0; i < ekrany.Length; i++)
                if (ekrany[i]) ekrany[i].forceRenderingOff = ukryty[i];
        }
    }

    bool Ogladany()
    {
        var oko = Camera.main; if (!oko) return false;
        bool mamyWidok = false;
        for (int i = 0; i < ekrany.Length; i++)
        {
            if (!ekrany[i] || !ekrany[i].isVisible) continue;
            float z = i < zasiegi.Length ? zasiegi[i] : 300f;
            // Both meshes use the track origin as their pivot. Their vertices
            // place the displays at the infield and on the terrace respectively.
            var granice = ekrany[i].bounds;
            if (granice.SqrDistance(oko.transform.position) >= z * z) continue;
            if (!mamyWidok) { GeometryUtility.CalculateFrustumPlanes(oko, widok); mamyWidok = true; }
            if (GeometryUtility.TestPlanesAABB(widok, granice)) return true;
        }
        return false;
    }

    BraxGymPlayer widz;
    BraxChampionsKlad celTv;
    float kontakt, ujecie, szukaj, stan, lotDo;
    int plan;
    bool pelny;
    Texture2D pasek;
    readonly Color32[] pix = new Color32[384*14];
    bool NaTrybunie => widz && widz.seat && widz.seat.Occupied && widz.seat.label=="TRYBUNA QUAD";
    void Wyniki()
    {
        if (Time.time<stan) return;
        stan=Time.time+.25f;
        if (!pasek)
        {
            pasek=new Texture2D(384,14,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            foreach(var m in transmisja) if(m && m.HasProperty("_TV")) m.SetTexture("_TV",pasek);
        }
        Color32 jasny=new Color32(245,246,239,255), gold=new Color32(255,188,56,255);
        BraxChampionsPiksele.Wypelnij(pix,new Color32(9,20,28,255));
        void Napis(int x,string msg,Color32 c) => BraxChampionsPiksele.Tekst(pix,384,14,msg,x,3,1,c);
        Napis(5,"BRAXHORN",gold);
        var w=wyscig;
        if (w && (w.Trwa || w.FazaNr==3))
        {
            Napis(61,w.Rodzaj,jasny);
            Napis(112,w.Odlicza ? (w.Sekunda>3?"START":w.Sekunda.ToString()) : w.FazaNr==3?"META":w.OkrazenieTv+"/"+(w.Klub?1:w.okrazen),gold);
            Napis(151,BraxChampionsTorCzas.Czas(w.CzasTv),jasny);
            for(int i=1;i<=w.Ilosc;i++)
                Napis(208+34*(i-1),i+"."+(w.Numer(i)>0?w.Numer(i).ToString("D2"):"TY"),i==1?gold:jasny);
        }
        else Napis(63,"QUAD PARK    /    JAZDA WOLNA",jasny);
        pasek.SetPixels32(pix);pasek.Apply(false);
    }
    void OnGUI()
    {
        if(!NaTrybunie || !rt) return;
        float w=Screen.width,h=Screen.height,u=Mathf.Min(w/1100f,h/620f);
        int depth=GUI.depth;GUI.depth=-106;
        if(pelny)
        {
            float a=Mathf.Min(w,h*2f),x=(w-a)/2,y=(h-a*.5f)/2;
            GUI.DrawTexture(new Rect(x,y,a,a*.5f),rt);
            if(pasek)GUI.DrawTexture(new Rect(x,y,a,a*14/384),pasek);
        }
        var g=new GUIStyle(GUI.skin.button){fontSize=Mathf.RoundToInt(u*20)};
        if(GUI.Button(new Rect(w-275*u,h-100*u,238*u,58*u),pelny?"WRÓĆ NA TRYBUNĘ":"POWIĘKSZ TRANSMISJĘ",g)) pelny=!pelny;
        GUI.depth=depth;
    }
    bool Wolny(Vector3 p,Vector3 celP,BraxChampionsKlad q)
    {
        var d=p-celP;
        if(Physics.CheckSphere(p,.14f*q.K,~0,QueryTriggerInteraction.Ignore)) return false;
        return !Physics.Linecast(p,celP,out var hit,~0,QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(q.transform) || (hit.point-celP).sqrMagnitude<.8f*q.K*q.K;
    }
    Camera Realizacja(Camera slup,BraxChampionsKlad q)
    {
        if (!pokladowa || !q || (wyscig && wyscig.Odlicza)) return slup;
        float k=q.K;
        Vector3 f=Vector3.ProjectOnPlane(q.transform.forward,Vector3.up).normalized;
        if(f.sqrMagnitude<.1f) return slup;
        var bok=Vector3.Cross(Vector3.up,f);
        var center=q.transform.position+Vector3.up*(1.05f*k);
        bool skacze=q.Wyprost>.42f && q.Szybkosc>20f;
        if(skacze) lotDo=Time.time+.68f;
        bool skok=Time.time<lotDo;
        if(!skok && Time.time>=ujecie)
        { plan=(plan+1)%7; ujecie=Time.time+3.8f; }
        int tryb=skok?2:plan;
        if(tryb==0 && slup && (slup.transform.position-center).sqrMagnitude<60f*60f*k*k
            && Wolny(slup.transform.position+slup.transform.forward*.7f*k,center,q))return slup;
        var kamera=pokladowa;
        if(tryb==6 && q.kierownica && q.Szybkosc>6)
        {
            var on=q.kierownica.position+Vector3.up*(.42f*k)+f*(.05f*k);
            kamera.transform.SetPositionAndRotation(on,Quaternion.LookRotation(f-Vector3.up*.13f,Vector3.up));
            kamera.fieldOfView=60;
            return kamera;
        }
        for(int i=0;i<5;i++)
        {
            Vector3 d;
            if(i>=2) d=i==2 ? -f*4f+Vector3.up*2.1f : i==3?Vector3.up*6.4f-f*1.6f:-f*2.3f+Vector3.up*1.35f;
            else
            {
                float strona=i==0 ? 1f:-1f;
                d=tryb==1 ? f*7f+bok*(strona*1.35f)+Vector3.up*1.05f :
                    tryb==2 || tryb==4 ? bok*(strona*(tryb==4?-7:skok?9:7))+f*1.25f+Vector3.up*(skok?1.9f:1.15f) :
                    tryb==5 ? -f*6.8f+bok*(strona*3.8f)+Vector3.up*4.4f :
                    -f*5.2f+bok*strona*.8f+Vector3.up*1.6f;
            }
            var p=center+d*k;
            if(!Wolny(p,center,q))continue;
            var aim=center+f*((tryb==1?-.2f:.62f)*k);
            kamera.transform.SetPositionAndRotation(p,Quaternion.LookRotation(aim-p,Vector3.up));
            kamera.fieldOfView=i>=2?53f:skok?34f:31f;
            return kamera;
        }
        return slup;
    }
    void LateUpdate()
    {
        if (!widz && Time.unscaledTime>=szukaj) { widz=FindAnyObjectByType<BraxGymPlayer>(); szukaj=Time.unscaledTime+1; }
        if (!NaTrybunie) pelny=false;
        if (!rt || Time.time<nastepna) return;
        if (!NaTrybunie && !Ogladany()) return;
        int celX=NaTrybunie ? 960 : szer;
        if(rt.width!=celX)
        {
            rt.Release(); rt.width=celX; rt.height=NaTrybunie?480:wys;
            if(!rt.Create()) { rt.width=szer;rt.height=wys;if(!rt.Create())return; }
        }
        nastepna=Time.time+1f/(NaTrybunie?24f:klatek);
        var kandydat=wyscig ? wyscig.Obiektyw():BraxChampionsKlad.Jedzie;
        if (!celTv || !kandydat || !celTv.Rywal && !celTv.ZGraczem || Time.time>kontakt && Time.time>=lotDo)
        {
            if(celTv!=kandydat) { celTv=kandydat; kontakt=Time.time+2.7f; cel=Vector3.zero; }
        }
        Rezyseruj();
        var k=Realizacja(kamery[aktywna],celTv);
        if(k)Renderuj(k);
        Wyniki();
    }


    /// <summary>Which camera, where it looks.</summary>
    void Rezyseruj()
    {
        var klad = celTv;
        if (!klad || (wyscig && wyscig.Odlicza))
        {
            cel = Vector3.zero;
            // the start: its camera at rest on the gate
            if (aktywna != 0) { Spocznij(aktywna); aktywna = 0; ostatnieCiecie = Time.time; }
            var s = kamery[0]; if (s) { s.transform.rotation = Quaternion.Slerp(s.transform.rotation, spoczynek[0], .25f); s.fieldOfView = Mathf.Lerp(s.fieldOfView, fov[0], .25f); }
            return;
        }
        var p = klad.transform.position + Vector3.up * .8f * (ramka / 7f);
        // the nearest camera (a cut no sooner than 2.5 s after the last, and only to one clearly nearer)
        int best = aktywna; float bd = Odl(aktywna, p);
        for (int i = 0; i < kamery.Length; i++) { float d = Odl(i, p); if (d < bd * .8f) { bd = d; best = i; } }
        if (best != aktywna && Time.time - ostatnieCiecie >= ciecie) { Spocznij(aktywna); aktywna = best; ostatnieCiecie = Time.time; cel = p; }
        var cam = kamery[aktywna]; if (!cam) return;
        // Limit lag to 10% of the frame, including after the screen returns to view.
        cel = cel == Vector3.zero ? p : p + Vector3.ClampMagnitude((cel - p) * .55f, ramka * .1f);
        var kier = cel - cam.transform.position; if (kier.sqrMagnitude < .01f) return;
        cam.transform.rotation = Quaternion.LookRotation(kier.normalized, Vector3.up);
        // the zoom: the frame about 7 m wide (x K) on the rider, between a tele and a wide shot
        float naFov = 2f * Mathf.Atan(ramka * .5f / Mathf.Max(1f, kier.magnitude)) * Mathf.Rad2Deg;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Clamp(naFov, 9f, 55f), .3f);
    }
    float Odl(int i, Vector3 p) => kamery[i] ? (kamery[i].transform.position - p).sqrMagnitude : float.MaxValue;
    void Spocznij(int i) { if (i < kamery.Length && kamery[i]) { kamery[i].transform.rotation = spoczynek[i]; kamery[i].fieldOfView = fov[i]; } }

    void OnDestroy()
    {
        if (!rt) return;
        if (pokladowa && pokladowa.targetTexture == rt) pokladowa.targetTexture = null;
        foreach (var cam in kamery) if (cam && cam.targetTexture == rt) cam.targetTexture = null;
        for (int i = 0; i < transmisja.Length; i++)
        {
            if (ekrany[i] && ekrany[i].sharedMaterial == transmisja[i]) ekrany[i].sharedMaterial = oryginal[i];
            if (transmisja[i]) Destroy(transmisja[i]);
        }
        if(pasek) Destroy(pasek);
        rt.Release(); Destroy(rt);
    }
}

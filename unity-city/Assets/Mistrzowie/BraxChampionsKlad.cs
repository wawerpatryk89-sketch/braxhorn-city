using System;
using System.Collections;
using UnityEngine;

// A QUAD BIKE OF THE BRAXHORN QUAD TRACK (owner 24.11.2026 11:31-11:45: "tu są kłady ... tor do kładów", "to są całe koła, to
// chyba trzeba będzie zrobić, żeby się kręciły, kierownica, żeby się kręciła tak samo", "minimum 4 kłady ... każdy inny kolor").
// The owner's two Tripo quads, cut into a body, four wheels and the handlebar (unity-tools/mistrzowie/klady), built by
// BraxChampionsKlady at the track's rental booth.
//
// AKCJA beside a parked quad = WSIĄDŹ: the rider stands on the machine’s footboards, holds its moving bar ends and rides
// with the quad; the walking controls rest (as at the casino's games) and the quad's own touch controls take the fingers -
// the left thumb steers (drag left / right), GAZ and HAMULEC under the right thumb, ZSIĄDŹ at the top; on a desktop W/S/A/D or
// the arrows, E to get off, R to set the quad on its wheels.
// The ride is a real rigid body on four ray-cast wheels (the way the racing games do it): a spring and a damper under each
// wheel (the sag and the travel of the real machine), each wheel's grip limited by the load on it, the rear (or all four)
// driven, the front steered; in the air it flies on gravity x K (the world is K times the real one, so a jump keeps the
// real machine's flight), the throttle lifts the nose and the brake drops it. The wheels roll at the ground's speed, the
// front ones turn with the bars, the hubs rise and fall with the suspension.
// The race's rivals (BraxChampionsKladRywal) ride the same machines through the same physics: their inputs come from the AI
// (Wejscie) instead of the fingers; a rival's quad is never offered to the player.
[DisallowMultipleComponent]
[DefaultExecutionOrder(5100)]                                   // the camera after the player's own and the casino seat's
public sealed class BraxChampionsKlad : MonoBehaviour, IBraxInterakcja
{
    // ---------------------------------------------------------------- set by the builder (BraxChampionsKlady)
    public string nazwa = "KŁAD";                // the AKCJA label: "KŁAD · CZERWONY"
    public float K = 1f;                         // world metres per real metre
    public Transform[] piasty = new Transform[4];  // the hubs FL, FR, RL, RR (the suspension moves them; the front ones steer)
    public Transform[] kola = new Transform[4];    // the spinning wheels (children of the hubs)
    public Vector3[] spoczynek = new Vector3[4];   // the hubs' rest positions, root-local (the model's own stance)
    public Transform kierownica;                 // the handlebar's pivot on the steering axis
    public Vector3 osKierownicy = Vector3.up;    // the steering axis in the pivot's parent space
    public Quaternion kierownicaSpoczynek = Quaternion.identity;
    public Transform siodlo;                     // where the rider's hips sit (root-local point on the seat)
    public Transform chwytL, chwytP, podestL, podestP;
    public BoxCollider korpus;
    public float promien = .30f;                 // the tyre's radius, real metres
    public float masa = 330f;                    // machine + rider, kg
    public float vMaxKmh = 80f;                  // real top speed
    public float przyspieszenie = 3.6f;          // real launch acceleration, m/s2
    public bool naprzod4x4;                      // all four wheels driven (the utility quad)
    public float skok = .22f;                    // suspension travel, real metres (the sag is 40 % of it)
    public float maxSkret = 32f;                 // front wheels' lock at walking pace, degrees (at top speed 45 % of it)
    // 7.12 (owner, APK 95, his phone's video - off the bunker road's bend at 55-66 km/h with the thumb at full lock: "Kłady
    // trochę lepiej skrętne muszą być"). A numerical copy of FixedUpdate (flat ground, both machines) showed why: the quad held
    // 0.70 g, its bend at 60 km/h 39 m wide (the road's is 29.5 m), and a quick change of direction at 50-95 km/h stood it on two
    // wheels (46-58 degrees) - more grip alone rolled it over. Four changes together, each needed by the next:
    //   - the front tyres hold 1.25 (was 1.05), the wider rear ones 1.25 x that (przyczepnoscTyl: the tail follows the nose -
    //     with one grip for all four the firmer quad spun on the brake);
    //   - the tyre's side force is taken bocznaNad over the ground (the racing games' way against roll-over: the same force,
    //     a shorter arm to the centre of mass), so the grip turns the quad instead of tipping it;
    //   - each wheel brakes by the load on it (below: the light rear wheels were asked for a quarter of the whole braking
    //     each, lost their side grip and the quad came round);
    //   - 45 % of the lock stays at top speed (Skret, was 30 %).
    // The copy's result: the bend 12-25 % tighter at every speed (60 km/h: 39 -> 34 m, the Rancher at 45 km/h: 18 -> 15 m),
    // the lean in a quick change of direction under 15 degrees (was 46-58), no spin on the brake or off the throttle in a
    // bend (unity-tools/mistrzowie/klady/symulacja_skretu.py, test_klad_auto_skret_kolizja_20261207.py).
    // Counted, not ridden: to be confirmed on the phone.
    public float przyczepnosc = 1.29f;           // front tyres' friction on packed dirt (arcade, the way the racing games tune it)
    public float przyczepnoscTyl = 1.25f;        // the rear tyres hold this many times the front ones' grip
    public float bocznaNad = .14f;               // the side force's point over the ground, real metres
    public AudioClip silnikWolne, silnikJazda;   // real recordings (CC0 BigSoundBank #711 / #713, Audio/Klad)
    public BraxChampionsTorCzas tor;             // the lap timer of the track (optional)
    public bool tylkoRywal;                      // a race rival's machine (its rider sits on it), never the player's
    // 5.12 (owner: "za wszystko trzeba płacić, tak samo wynajęcie kładów ... jak w normalnym życiu"): a quad is RENTED - 150 zł
    // for 30 minutes from the player's wallet (BraxPortfel), paid when he gets on with no time left on it; the time left at AKCJA
    public const int CenaWynajmu = 150; public const float CzasWynajmu = 1800f;
    float wynajetyDo = -1f;
    public int numerParku;
    public string modelParku;
    public float Pozostalo => Mathf.Max(0f, wynajetyDo - Time.realtimeSinceStartup);
    public bool Wynajety => Time.realtimeSinceStartup < wynajetyDo;

    // ---------------------------------------------------------------- state
    public static BraxChampionsKlad Jedzie { get; private set; }      // the quad the player rides (one at a time)
    public bool Zajety => gracz;
    public bool Rywal { get; private set; }                          // ridden by the AI now
    public bool NaZiemi { get; private set; }                        // a wheel on the ground at the last physics step
    public bool ZGraczem => gracz;
    public float PredkoscKmh => rb ? Vector3.Dot(Vel, transform.forward) * 3.6f / Mathf.Max(.01f, K) : 0f;

    Rigidbody rb;
    // Unity 6 renamed velocity (linearVelocity), as BraxChampionsBilard
    Vector3 Vel
    {
        get
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }
        set
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = value;
#else
            rb.velocity = value;
#endif
        }
    }
    BraxGymPlayer gracz; BraxSeat miejsce; BraxTouchControls tc; bool symulacja;
    Transform rodzicGracza; Vector3 przedPoz; Quaternion przedRot;
    float gaz, hamulec, skretWej, skret, obrot, odWsiadania, doGory, stoi;
    readonly bool[] naZiemi = new bool[4];
    readonly float[] kompresja = new float[4];
    readonly Vector3[] punktKontaktu = new Vector3[4];
    readonly Vector3[] normalnaKontaktu = new Vector3[4];
    readonly RaycastHit[] trafienia = new RaycastHit[12];
    AudioSource wolne, jazda;
    Camera kam; Vector3 kamPoz, kamKier; bool kamOk;
    const int WarstwaGracza = 8;

    // ---------------------------------------------------------------- freestyle (owner 24.11 12:57: "rampy po bokach")
    // In the air (a jump of the track; the freestyle zone was removed 30.11) OBRÓT turns the quad a flat 360 and SALTO a backflip
    // (the FMX quad riders' trick); a clean landing (on its wheels, under 44 degrees of tilt) scores, a trick still turning
    // when the wheels or the body meet the ground is a crash and the jump scores nothing.
    enum Trik { Brak, Obrot, Salto }
    public const int PunktyObrot = 150, PunktySalto = 400;
    public const float CzasObrotu = .9f, CzasSalta = 1.05f, Kombo = 1.5f, PunktyZaSekunde = 40f;
    const string KluczRekordu = "BRAX_KLAD_REKORD_SKOKU";
    Trik trik; float trikKat, trikW, lot, vKol; int trikKroki, trikiSkoku, punktySkoku; Vector3 trikOs;
    bool chceObrot, chceSalto, rozbity; string nazwyTrikow = "";
    string napis = ""; float napisDo; Color napisKolor = Color.white;
    public int Punkty { get; private set; }                          // this ride's points
    static int rekordSkoku = -1;                                      // the best single jump, kept on the phone
    public static int RekordSkoku { get { if (rekordSkoku < 0) { try { rekordSkoku = PlayerPrefs.GetInt(KluczRekordu, 0); } catch { rekordSkoku = 0; } } return rekordSkoku; } }
    bool MozeTrik => rb && !rb.isKinematic && lot > .09f && trik == Trik.Brak && !rozbity;

    // ---------------------------------------------------------------- life
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (!rb) rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = masa; rb.isKinematic = true; rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rb.angularDampingCompat(.6f); rb.linearDampingCompat(.02f);
        rb.centerOfMass = new Vector3(0f, .42f * K, -.05f * K);    // low: the engine and the rider's hips
        rb.maxAngularVelocity = 9f;
        Dzwiek();
    }

    // Bind the original CC0 quad recordings after the editor has loaded them.
    // The sources are also created lazily if this happens after Awake.
    public void KonfigurujDzwiek(AudioClip wolny, AudioClip jazdaQuad)
    {
        silnikWolne = wolny; silnikJazda = jazdaQuad;
        if (Application.isPlaying) Dzwiek();
    }

    static readonly System.Collections.Generic.List<BraxChampionsKlad> aktywne = new System.Collections.Generic.List<BraxChampionsKlad>();
    void OnEnable() { if(!aktywne.Contains(this)) aktywne.Add(this); BraxInterakcje.Dodaj(this); }
    void OnDisable()
    {
        aktywne.Remove(this); BraxInterakcje.Usun(this);
        if (gracz) Zsiadz(true);
    }

    // ---------------------------------------------------------------- AKCJA
    public string Kontekst(Vector3 p)
    {
        if (gracz || Jedzie || tylkoRywal) return "";
        var d = p - transform.position; d.y = 0f;
        if (d.sqrMagnitude > (2.6f * K) * (2.6f * K) || Mathf.Abs(p.y - transform.position.y) > 2.2f * K) return "";
        // Adjacent bays overlap the interaction radius. The nearest rental wins.
        for (int i=0; i<aktywne.Count; i++)
        {
            var q=aktywne[i];
            if (!q || q==this || q.tylkoRywal || q.Zajety || q.tor!=tor) continue;
            var o=p-q.transform.position; if(Mathf.Abs(o.y)>2.2f*q.K) continue; o.y=0;
            if(o.sqrMagnitude<d.sqrMagnitude || (o.sqrMagnitude==d.sqrMagnitude && q.numerParku<numerParku)) return "";
        }
        return "WSIĄDŹ · " + nazwa + (Wynajety ? " · ZOSTAŁO " + Mathf.CeilToInt((wynajetyDo - Time.realtimeSinceStartup) / 60f) + " MIN"
                                             : " · WYNAJEM " + CenaWynajmu + " ZŁ / " + Mathf.RoundToInt(CzasWynajmu / 60f) + " MIN");
    }
    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        var g = BraxChampionsGry.Gracz;
        if (!g) return false;
        if (!Oplac()) return true;
        Wsiadz(g);
        return true;
    }

    public bool Oplac()
    {
        if (!isActiveAndEnabled || tylkoRywal || Zajety || Jedzie) return false;
        if (!Wynajety)
        {
            if (!BraxPortfel.Zaplac(CenaWynajmu, "wynajem kłada · " + nazwa + " · 30 min")) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3f); return false; }
            wynajetyDo = Time.realtimeSinceStartup + CzasWynajmu;
            BraxChampionsGry.Pokaz(nazwa + " WYNAJĘTY NA " + Mathf.RoundToInt(CzasWynajmu / 60f) + " MIN · " + BraxPortfel.Kwota(CenaWynajmu), 2.4f);
        }
        return true;
    }

    void Wsiadz(BraxGymPlayer g)
    {
        PuscPrzyciski();
        gracz = g; Jedzie = this; odWsiadania = Time.time;
        // the seat that tells the player's controller he sits (the walking stops, AKCJA would stand him up): never offered
        // to anyone (its object is not active, so it is not in BraxSeat.All)
        if (!miejsce)
        {
            var o = new GameObject("KŁAD | miejsce kierowcy"); o.SetActive(false);
            o.transform.SetParent(siodlo ? siodlo : transform, false);
            miejsce = o.AddComponent<BraxSeat>(); miejsce.label = nazwa;
        }
        przedPoz = g.transform.position; przedRot = g.transform.rotation; rodzicGracza = g.transform.parent;
        g.MoveInput("0,0");
        g.seat = miejsce;
        if (g.body) g.body.enabled = false;
        // Capture the player's own upright boot/ankle offsets. Keep the live idle
        // underneath the standing IK, including breathing and head movement.
        if (g.clips && g.clips["Idle"] != null)
        {
            var idle = g.clips["Idle"]; idle.speed = 1f; idle.wrapMode = WrapMode.Loop;
            g.clips.Play("Idle"); idle.time = 0f; g.clips.Sample();
        }
        pozaKladu = BraxPose.Get(g);
        pozaKladu.Set(BraxPose.Mode.Klad, transform);
        pozaKladu.SetGrips(chwytL, chwytP);
        pozaKladu.StopyNaPodestach(podestL, podestP);
        pozaKladu.SiodloKlada(siodlo);                           // 7.12: he sits on it on the ground, stands in the air (BraxPose)
        var s = siodlo ? siodlo : transform;
        var celPoz = podestL && podestP ? (podestL.position + podestP.position)*.5f : s.position - transform.up*(.42f*K);
        g.transform.SetParent(s, true);
        naSiodle = false; pochyl = 0f; osadzenie = 0f; wyprostWLocie = 0f;
        StartCoroutine(NaSiodlo(g, s.InverseTransformPoint(celPoz), Quaternion.Inverse(s.rotation) * transform.rotation));
        // the walking controls rest; the quad's buttons take the fingers
        tc = FindAnyObjectByType<BraxTouchControls>();
        if (tc && tc.enabled) tc.enabled = false; else tc = null;
        symulacja = Input.simulateMouseWithTouches; Input.simulateMouseWithTouches = false;
        kam = g.view ? g.view : Camera.main; kamOk = false;
        rb.isKinematic = false; Vel = Vector3.zero; rb.angularVelocity = Vector3.zero;
        Dzwiek();
        if (!silnikWolne || !silnikJazda)
            Debug.LogError("BRAX_KLAD_AUDIO_BRAK " + nazwa + ": brakuje autentycznego silnika quada (BigSoundBank 711/713)");
        if (wolne) { wolne.spatialBlend = .45f; if (!wolne.isPlaying) wolne.Play(); }
        if (jazda) { jazda.spatialBlend = .45f; if (!jazda.isPlaying) jazda.Play(); }
        if (tor) tor.Zacznij(this);
        Debug.Log("BRAX_KLAD wsiada " + nazwa);
    }

    /// <summary>Off the quad, at its left side on the ground (force: wherever it is, the quad being switched off).</summary>
    public bool Zsiadz(bool force = false)
    {
        if (!gracz) return false;
        if (!force && Mathf.Abs(PredkoscKmh) > 8f) return false;
        var g = gracz; gracz = null; BlokadaToru=false; if (Jedzie == this) Jedzie = null;
        if (tor) tor.Zakoncz(this);
        BraxPose.Get(g).Set(BraxPose.Mode.None, null); pozaKladu = null;
        if (g.clips && g.clips["Idle"] != null) g.clips["Idle"].speed = 1f;
        g.transform.SetParent(rodzicGracza, true);
        var bok = transform.position - Flat(transform.right) * 1.25f * K;
        var p = bok + Vector3.up * 2.5f * K;
        Vector3 cel = force && !isActiveAndEnabled ? przedPoz : bok;
        if (Physics.Raycast(p, Vector3.down, out var hit, 6f * K, ~(1 << WarstwaGracza), QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform))
            cel = hit.point + Vector3.up * .05f;
        var obrotZejscia = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        naSiodle = false; wsiadanie = false;
        // 5.12: off the saddle in .4 s, the leg over it, the feet on the ground beside the quad (was: in one frame)
        if (!force && isActiveAndEnabled) StartCoroutine(ZSiodla(g, cel, obrotZejscia));
        else
        {
            g.transform.SetPositionAndRotation(cel, obrotZejscia);
            g.seat = null;
            if (g.body) { g.body.enabled = false; g.body.enabled = true; }
        }
        if (tc) { tc.enabled = true; } tc = null;
        Input.simulateMouseWithTouches = symulacja;
        if (!rb.isKinematic) { Vel = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        rb.isKinematic = true;
        if (wolne) wolne.Stop(); if (jazda) jazda.Stop();
        PuscPrzyciski();
        trik = Trik.Brak; lot = 0f; Zeruj(); Punkty = 0;
        Debug.Log("BRAX_KLAD zsiada " + nazwa);
        return true;
    }

    /// <summary>R / POSTAW KŁAD: back on its wheels where it lies, facing the way it went.</summary>
    public void Postaw()
    {
        var f = Flat(transform.forward); if (f.sqrMagnitude < .01f) f = Flat(transform.up);
        if (!rb.isKinematic) { Vel = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        rb.position = transform.position + Vector3.up * .8f * K;
        rb.rotation = Quaternion.LookRotation(f, Vector3.up);
        PuscPrzyciski();
        doGory = stoi = 0f;
        trik = Trik.Brak; lot = 0f; Zeruj();
        Debug.Log("BRAX_KLAD postawiony " + nazwa);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.zero; }

    // ---------------------------------------------------------------- input (touch, mouse, keys)
    int palecSkretu = -99, palecGazu = -99, palecHamulca = -99;
    float poczatekSteru, skretX0, gazDotyk, hamDotyk, osY;
    bool gest, lotStart;
    Vector2 poczatekLotu;
    Rect rGaz,rHamulec,rZsiadz,rPostaw,rWroc,rSkret,rObrot,rSalto,obszar;
    float jednostka => Mathf.Min(obszar.height/720f,obszar.width/1120f);
    static Rect Kolo(float x,float y,float r) => new Rect(x-r,y-r,r*2f,r*2f);
    static bool Trafia(Rect r,Vector2 p) => (p-r.center).sqrMagnitude <= r.width*r.width*.25f;
    void Uklad()
    {
        var safe=Screen.safeArea;
        obszar=safe.width > 1f && safe.height > 1f ? new Rect(safe.x,Screen.height-safe.yMax,safe.width,safe.height)
                                                   : new Rect(0f,0f,Screen.width,Screen.height);
        float u=jednostka,x=obszar.xMax,y=obszar.yMax,l=obszar.x,t=obszar.y;
        rGaz=Kolo(x-120*u,y-158*u,93*u);
        rHamulec=Kolo(x-303*u,y-112*u,72*u);
        rZsiadz=new Rect(l+21*u,t+18*u,151*u,58*u);
        rPostaw=new Rect(obszar.center.x-125*u,t+106*u,250*u,58*u);
        rWroc=new Rect(l+21*u,t+89*u,196*u,58*u);
        rSkret=new Rect(l,t+obszar.height*.36f,obszar.width*.46f,obszar.height*.64f);
        rObrot=Kolo(x-291*u,y-288*u,58*u);
        rSalto=Kolo(x-127*u,y-346*u,58*u);
    }

    // Comfortable centre, short turn-in, identical reach on 16:9 and very wide screens.
    static float Odpowiedz(float dx,float span)
    {
        float x=Mathf.Clamp01((Mathf.Abs(dx)/span-.042f)/.958f);
        return Mathf.Sign(dx)*x*(.64f+.36f*x);
    }
    void PuscPrzyciski()
    {
        palecGazu=palecHamulca=palecSkretu=-99;
        gaz=hamulec=skretWej=skret=gazDotyk=hamDotyk=0f;
        lotStart=gest=chceSalto=chceObrot=false;
    }
    void OnApplicationFocus(bool active){if(!active && gracz) PuscPrzyciski();}
    void OnApplicationPause(bool paused){if(paused && gracz) PuscPrzyciski();}
    void GestLotu(Vector2 p)
    {
        if (NaZiemi || lot<=0f) { gest=lotStart=false; return; }
        if (!lotStart) { poczatekLotu=p;lotStart=true; }
        if (!MozeTrik || gest || lot>.75f) return;
        Vector2 d=(p-poczatekLotu)/jednostka;
        if (d.y < -58f && -d.y>Mathf.Abs(d.x)*1.25f) { chceSalto=true;gest=true; }
        else if(Mathf.Abs(d.x)>64f && Mathf.Abs(d.x)>Mathf.Abs(d.y)*1.25f){chceObrot=true;gest=true;}
    }

    static Vector2 Gui(Vector2 ekran) => new Vector2(ekran.x, Screen.height - ekran.y);

    void Sterowanie()
    {
        Uklad();
        float g = 0f, b = 0f; float s = 0f; bool trzymaSkret = false;
        bool zsiadz = false, postaw = false, wroc = false;
        int n = Input.touchCount;
        for (int i = -1; i < n; i++)
        {
            int id; Vector2 p; TouchPhase faza;
            if (i < 0)
            {
                if (n > 0 || !(Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))) continue;   // the mouse = one finger (editor)
                id = -1; p = Gui(Input.mousePosition);
                faza = Input.GetMouseButtonDown(0) ? TouchPhase.Began : Input.GetMouseButtonUp(0) ? TouchPhase.Ended : TouchPhase.Moved;
            }
            else { var t = Input.GetTouch(i); id = t.fingerId; p = Gui(t.position); faza = t.phase; }
            bool koniec = faza == TouchPhase.Ended || faza == TouchPhase.Canceled;
            if (faza == TouchPhase.Began)
            {
                if (Mathf.Abs(PredkoscKmh)<=8f && rZsiadz.Contains(p)) { zsiadz = true; continue; }
                if (rPostaw.Contains(p) && Przewrocony) { postaw = true; continue; }
                if (rWroc.Contains(p) && tor && tor.ProsiPowrotu) { wroc = true; continue; }
                if (MozeTrik && Trafia(rSalto,p)) { chceSalto = true; continue; }
                if (MozeTrik && Trafia(rObrot,p)) { chceObrot = true; continue; }
                if (Trafia(rGaz,p) && palecGazu==-99) { palecGazu=id; lotStart=false; }
                else if (Trafia(rHamulec,p) && palecHamulca==-99) palecHamulca=id;
                else if (rSkret.Contains(p) && palecSkretu==-99)
                {
                    palecSkretu=id; poczatekSteru=p.x;
                    float margin=110f*jednostka;
                    skretX0=Mathf.Clamp(p.x,obszar.x+margin,rSkret.xMax-margin);
                    osY=Mathf.Clamp(p.y,rSkret.y+margin,obszar.yMax-margin);
                }
            }
            if (id == palecGazu)
            {
                if (koniec) { palecGazu=-99;lotStart=false; }
                else { g=1f; GestLotu(p); }
            }
            if (id == palecHamulca) { if (koniec) palecHamulca = -99; else b = 1f; }
            if (id == palecSkretu)
            {
                if (koniec) palecSkretu = -99;
                else { s = Odpowiedz(p.x - poczatekSteru,106f*jednostka); trzymaSkret = true; }
            }
        }
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) g = 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) b = 1f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) { s = -1f; trzymaSkret = true; }
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) { s = 1f; trzymaSkret = true; }
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Escape)) zsiadz = true;
        if (Input.GetKeyDown(KeyCode.R)) postaw = true;
        if (Input.GetKeyDown(KeyCode.T) && tor && tor.ProsiPowrotu) wroc = true;
        if (MozeTrik && Input.GetKeyDown(KeyCode.Q)) chceObrot = true;
        if (MozeTrik && Input.GetKeyDown(KeyCode.Space)) chceSalto = true;
        if(g==0f && palecGazu!=-99) { palecGazu=-99;lotStart=false; }
        if(b==0f) palecHamulca=-99;
        if(!trzymaSkret) palecSkretu=-99;
        // No reverse thrust while braking against a held throttle. Release gas
        // before the normal brake-to-reverse behaviour at walking speed.
        float dt=Mathf.Min(Time.deltaTime,.06f);
        gazDotyk=Mathf.MoveTowards(gazDotyk,b>0f ? 0f : g,dt*(g>0f?8f:16f));
        hamDotyk=Mathf.MoveTowards(hamDotyk,b,dt*(b>0f?14f:20f));
        gaz=hamDotyk>0f ? 0f : gazDotyk;
        hamulec=g>0f && PredkoscKmh<=2.9f ? 0f : hamDotyk;
        skretWej=trzymaSkret?s:0f;
        if (zsiadz && Time.time - odWsiadania > .5f) Zsiadz();
        if (postaw) Postaw();
        if (!BlokadaToru) { if (wroc) tor.WrocNaTor(this); }
    }

    bool Przewrocony => transform.up.y < .35f && trik == Trik.Brak;

    // ---------------------------------------------------------------- the ride
    void Update()
    {
        if (!gracz) { if (Rywal) { Kierownica(); Silnik(); } return; }
        // the player was taken off some other way (the game reset him): the quad lets go of him
        if (!gracz.transform.IsChildOf(transform) || gracz.seat != miejsce) { var g = gracz; gracz = null; BlokadaToru=false; if (Jedzie == this) Jedzie = null; rb.isKinematic = true; if (wolne) wolne.Stop(); if (jazda) jazda.Stop(); if (tc) tc.enabled = true; tc = null; return; }
        if (gracz.clips && gracz.clips["Idle"] != null) gracz.clips["Idle"].speed = 0f;
        Sterowanie();
        Kierownica();
        // over / stuck
        doGory = Przewrocony ? doGory + Time.deltaTime : 0f;
        if (doGory > 2.5f) Postaw();
        if (transform.position.y < -60f * K) { Postaw(); rb.position = tor ? tor.PunktStartu : transform.position + Vector3.up * 80f * K; }
        Silnik();
    }

    // the bars follow the thumb (full lock in ~.3 s, back in ~.2 s); the lock closes with the speed
    public float Skret(float v01) => maxSkret * Mathf.Lerp(1f, .48f, Mathf.Clamp01(v01));
    void Kierownica()
    {
        float lockDeg = Skret(Mathf.Abs(PredkoscKmh) / Mathf.Max(1f, vMaxKmh));
        float rate=skretWej==0f ? 160f : 110f;
        if(gracz)
        {
            float speed=Mathf.Clamp01(Mathf.Abs(PredkoscKmh)/90f);
            rate=skretWej==0f ? 190f : skret*skretWej < 0f ? 202f : Mathf.Lerp(161f,113f,speed);
        }
        skret=Mathf.MoveTowards(skret,skretWej*lockDeg,rate*Time.deltaTime);
    }

    // ---------------------------------------------------------------- the race (BraxChampionsWyscig, BraxChampionsKladRywal)
    /// <summary>The AI rides it (true: a dynamic body, the engine on, heard in 3D) or it is parked (false).</summary>
    public void Sam(bool jedzie)
    {
        if (gracz) return;
        Rywal = jedzie; gaz = hamulec = skretWej = 0f;
        Dzwiek(); // rivals must also make engine noise
        if (wolne) { wolne.spatialBlend = 1f; if (jedzie && silnikWolne) wolne.Play(); else wolne.Stop(); }
        if (jazda) { jazda.spatialBlend = 1f; if (jedzie && silnikJazda) jazda.Play(); else jazda.Stop(); }
        if (!jedzie && !rb.isKinematic) { Vel = Vector3.zero; rb.angularVelocity = Vector3.zero; }   // (a kinematic body takes no velocity)
        rb.isKinematic = !jedzie;
    }
    /// <summary>The AI's hands: throttle, brake (and reverse), the bars (-1 .. 1 of the lock).</summary>
    public void Wejscie(float g, float b, float s) { if (gracz) return; gaz = Mathf.Clamp01(g); hamulec = Mathf.Clamp01(b); skretWej = Mathf.Clamp(s, -1f, 1f); }
    /// <summary>Held still (the start gate's countdown) or let go.</summary>
    public void Trzymaj(bool stoj)
    {
        if (stoj) { if (!rb.isKinematic) { Vel = Vector3.zero; rb.angularVelocity = Vector3.zero; } rb.isKinematic = true; gaz = hamulec = 0f; }
        else if (gracz || Rywal) rb.isKinematic = false;
    }
    /// <summary>Put at p facing r (a start place, a rival back on the line), moving at v (world).</summary>
    public void Ustaw(Vector3 p, Quaternion r, Vector3 v)
    {
        transform.SetPositionAndRotation(p, r); rb.position = p; rb.rotation = r;
        if (!rb.isKinematic) { Vel = v; rb.angularVelocity = Vector3.zero; }
        for (int i = 0; i < 4; i++) kompresja[i] = 0f;
        doGory = stoi = lot = wyprostWLocie = 0f; odbicie = -2f; trik = Trik.Brak; kamOk = false; vKol = Vector3.Dot(v, r * Vector3.forward);
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (rb.isKinematic) { Kola(dt, 0f); return; }
        if (gracz && BlokadaToru)
        {
            var plan=rb.position/K;
            if (plan.x> -94f && plan.x< -76f && plan.z<946f && plan.z>924f)
            {
                var v=Vel;
                float limit=Mathf.Max(0,plan.z-938f)*2.3f*K;
                if(v.z< -limit) { v.z=-limit; Vel=v; }
            }
        }
        float g = 9.81f * K;
        rb.AddForce(Vector3.down * (g + Physics.gravity.y), ForceMode.Acceleration);   // the world is K x the real one
        float vMax = vMaxKmh / 3.6f * K;
        var up = transform.up; var fwd = transform.forward;
        float vNaprzod = Vector3.Dot(Vel, fwd);
        float kSpr = masa * g * .25f / (.4f * skok * K);                     // 40 % sag at rest
        float cTl = 2f * .42f * Mathf.Sqrt(kSpr * masa * .25f);              // 0.42 of critical
        float zasieg = skok * K + promien * K;
        int ileNaZiemi = 0;
        var maska = ~(1 << WarstwaGracza);
        for (int i = 0; i < 4; i++)
        {
            var gora = transform.TransformPoint(spoczynek[i] + Vector3.up * (.6f * skok * K));
            naZiemi[i] = false;
            int n = Physics.RaycastNonAlloc(gora, -up, trafienia, zasieg, maska, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; int bi = -1;
            for (int k = 0; k < n; k++)
            {
                var h = trafienia[k];
                if (h.collider.attachedRigidbody == rb || h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < best) { best = h.distance; bi = k; }
            }
            float stara = kompresja[i];
            if (bi < 0) { kompresja[i] = 0f; continue; }
            var hit = trafienia[bi];
            naZiemi[i] = true; ileNaZiemi++;
            kompresja[i] = zasieg - hit.distance;
            punktKontaktu[i] = hit.point; normalnaKontaktu[i] = hit.normal;
            float c = kompresja[i], vc = (c - stara) / dt;
            float sila = kSpr * c + cTl * vc;
            if (c > .92f * skok * K) sila += kSpr * 6f * (c - .92f * skok * K);    // the bump stop
            sila = Mathf.Max(0f, sila);
            rb.AddForceAtPosition(up * sila, gora);
            // the tyre: grip across, drive and brake along, each limited by its load (the friction circle, arcade)
            var n0 = hit.normal;
            Quaternion st = i < 2 ? Quaternion.AngleAxis(skret, up) : Quaternion.identity;
            var wf = Vector3.ProjectOnPlane(st * fwd, n0).normalized; var wr = Vector3.Cross(n0, wf);
            var vp = rb.GetPointVelocity(hit.point);
            float vLat = Vector3.Dot(vp, wr), vLon = Vector3.Dot(vp, wf);
            bool bl = BraxChampionsBloto.WBlocie(hit.point);
            if (gracz && Mathf.Abs(vNaprzod) > K) Brud = Mathf.Clamp01(Brud + dt * (bl ? .055f : .0008f));                // the mud pit: the tyre holds 55 %
            float lim = przyczepnosc * (i >= 2 ? przyczepnoscTyl : 1f) * sila * (bl ? .55f : 1f);
            float boczna = Mathf.Clamp(-vLat * masa * .25f / dt * .55f, -lim, lim);
            float wzdluz = 0f;
            bool napedowe = naprzod4x4 || i >= 2;
            if (gaz > 0f && napedowe)
            {
                float a = przyspieszenie * K * (1f - Mathf.Clamp01(vNaprzod / vMax) * Mathf.Clamp01(vNaprzod / vMax));
                wzdluz += gaz * a * masa / (naprzod4x4 ? 4f : 2f);
            }
            if (hamulec > 0f)
            {
                if (vNaprzod > .8f * K) wzdluz -= hamulec * 7.5f * K * sila / g;                                  // the brakes: each wheel by the load on it (7.5 m/s2 in all, as before)
                else if (napedowe && vNaprzod > -14f / 3.6f * K) wzdluz -= hamulec * przyspieszenie * .6f * K * masa / (naprzod4x4 ? 4f : 2f);   // reverse, 14 km/h
            }
            if (gaz == 0f && hamulec == 0f) wzdluz -= Mathf.Clamp(vLon * masa * .25f * .35f, -lim * .3f, lim * .3f);   // engine braking, rolling
            float razem = Mathf.Sqrt(boczna * boczna + wzdluz * wzdluz);
            if (razem > lim && razem > 0f) { boczna *= lim / razem; wzdluz *= lim / razem; }
            // the deep wet mud drags at the tyre (rolling resistance 0.25 of its load), never past stopping it
            if (bl) wzdluz -= Mathf.Clamp(vLon * masa * .25f / dt, -.25f * sila, .25f * sila);
            // the side force a little over the ground (bocznaNad), the drive and the brake at the tyre's contact
            rb.AddForceAtPosition(wr * boczna, hit.point + up * (bocznaNad * K));
            rb.AddForceAtPosition(wf * wzdluz, hit.point);
            if (i >= 2) Wyrzut(hit.point, vLon, bl, wf);
        }
        // the yaw of a steered machine never faster than its tyres hold (as the A1 car: ~1.6 g at the arcade grip)
        if (ileNaZiemi >= 2)
        {
            // keep it on its wheels in the berms: a roll past 28 degrees is pushed back (the rider's weight, the anti-roll bar)
            float roll = Vector3.SignedAngle(Vector3.ProjectOnPlane(up, fwd), Vector3.ProjectOnPlane(Vector3.up, fwd), fwd);
            if (Mathf.Abs(roll) > 28f) rb.AddTorque(fwd * Mathf.Sign(roll) * (Mathf.Abs(roll) - 28f) * masa * .12f * K, ForceMode.Force);
        }
        else if (trik == Trik.Brak)
        {
            // in the air: the nose follows the flight (the rider's body, the way he lands a jump), the throttle lifts it and
            // the brake drops it on top (the wheels' gyro), the thumb yaws a little; the roll settles
            var right = transform.right;
            var tor3 = Vector3.ProjectOnPlane(Vel, right);
            if (lot > .25f && tor3.sqrMagnitude > 9f * K * K && Vector3.Dot(tor3, fwd) > 0f)
            {
                float blad = Mathf.Clamp(Vector3.SignedAngle(fwd, tor3, right), -60f, 60f) * Mathf.Deg2Rad;
                rb.AddTorque(right * (blad * 5f - Vector3.Dot(rb.angularVelocity, right) * 3f), ForceMode.Acceleration);
            }
            rb.AddTorque(right * (hamulec - gaz) * 2.4f, ForceMode.Acceleration);
            rb.AddTorque(up * skretWej * .9f, ForceMode.Acceleration);
            float roll = Vector3.SignedAngle(Vector3.ProjectOnPlane(up, fwd), Vector3.ProjectOnPlane(Vector3.up, fwd), fwd);
            rb.AddTorque(fwd * roll * .02f, ForceMode.Acceleration);
        }
        NaZiemi = ileNaZiemi > 0;
        Podparcie=ileNaZiemi; Postawa(dt);
        Freestyle(dt, ileNaZiemi);
        // stuck on its belly (a mound between the wheels): it slides on, as a real quad rocks off
        stoi = ileNaZiemi == 0 && trik == Trik.Brak && Vel.sqrMagnitude < .3f * K * K && gaz > 0f ? stoi + dt : 0f;
        if (stoi > 2.5f) Postaw();
        // the wheels keep the speed they left the ground with (a flip turns the quad, not its tyres)
        vKol = ileNaZiemi > 0 ? vNaprzod : vKol * (1f - .3f * dt);
        Kola(dt, vKol);
    }

    // what a rear wheel throws: clumps back and up out of the mud (more on the throttle), a dust cloud off the dry track at speed
    void Wyrzut(Vector3 p, float vLon, bool bl, Vector3 wf)
    {
        float v = Mathf.Abs(vLon) / Mathf.Max(.01f, K);                      // real m/s
        if (bl)
        {
            if (UnityEngine.Random.value < Mathf.Clamp01((v + gaz * 6f) / 12f) * .6f)
                BraxChampionsBloto.Wyrzuc(p + Vector3.up * (.1f * K), (-wf * (v * .45f + gaz * 3f) + Vector3.up * UnityEngine.Random.Range(2f, 4.5f) + UnityEngine.Random.insideUnitSphere * 1.2f) * K, true);
        }
        else if (v > 7f && UnityEngine.Random.value < Mathf.Clamp01((v - 7f) / 18f) * .35f)
            BraxChampionsBloto.Wyrzuc(p + Vector3.up * (.2f * K), (-wf * v * .15f + Vector3.up * .8f + UnityEngine.Random.insideUnitSphere * .8f) * K, false);
    }

    // ---------------------------------------------------------------- freestyle: the time in the air, the tricks, the landing
    void Freestyle(float dt, int ileNaZiemi)
    {
        if (!gracz) { lot = ileNaZiemi == 0 ? lot + dt : 0f; trik = Trik.Brak; return; }    // a rival: no tricks, no score
        if (ileNaZiemi == 0)
        {
            lot += dt;
            if (trik == Trik.Brak && (chceSalto || chceObrot)) TrikStart(chceSalto ? Trik.Salto : Trik.Obrot);
        }
        else
        {
            if (trik != Trik.Brak) Wywrotka();                 // a wheel down mid-trick
            else if (!rozbity && lot >= .45f) Ladowanie();
            lotStart=gest=false;lot = 0f; rozbity = false;
        }
        chceObrot = chceSalto = false;
        if (trik == Trik.Brak) return;
        // the angle the last physics step turned (read back: the damping and the step are the engine's own)
        if (trikKroki++ > 0) trikKat += Mathf.Abs(Vector3.Dot(rb.angularVelocity, trikOs)) * Mathf.Rad2Deg * dt;
        if (trikKat >= 360f - trikW * dt * .5f)
        {
            rb.angularVelocity = Vector3.zero;                 // out of it as it went in
            trikiSkoku++; punktySkoku += trik == Trik.Salto ? PunktySalto : PunktyObrot;
            nazwyTrikow += (nazwyTrikow.Length > 0 ? " + " : "") + (trik == Trik.Salto ? "SALTO" : "OBRÓT 360");
            Debug.Log("BRAX_KLAD_TRIK " + trik + " air=" + lot.ToString("F2"));
            trik = Trik.Brak;
            return;
        }
        float w = Mathf.Min(trikW, (360f - trikKat) / dt);
        rb.angularVelocity = trikOs * (w * Mathf.Deg2Rad / (1f - .6f * dt));   // the angular damping (.6) made good
    }

    void TrikStart(Trik t)
    {
        trik = t; trikKat = 0f; trikKroki = 0;
        // the backflip: the nose up and over, about the quad's own axle line; the 360: about the vertical, the way the thumb leans
        trikOs = t == Trik.Salto ? -transform.right : Vector3.up * (skretWej < 0f ? -1f : 1f);
        trikW = 360f / (t == Trik.Salto ? CzasSalta : CzasObrotu);
    }

    void Ladowanie()
    {
        if (transform.up.y <= .72f)
        {
            if (trikiSkoku > 0 || lot >= .8f) Napis("WYWROTKA!", new Color(1f, .35f, .3f), 2.2f);
            Zeruj(); return;
        }
        int pkt = trikiSkoku >= 2 ? Mathf.RoundToInt(punktySkoku * Kombo) : punktySkoku;
        if (lot >= .8f) pkt += Mathf.RoundToInt(lot * PunktyZaSekunde);
        if (pkt > 0)
        {
            Punkty += pkt;
            bool rekord = pkt > RekordSkoku;
            if (rekord) { rekordSkoku = pkt; try { PlayerPrefs.SetInt(KluczRekordu, pkt); PlayerPrefs.Save(); } catch { } }
            int top = BraxChampionsWynikiKladow.Dodaj(BraxChampionsWynikiKladow.Rodzaj.Skok, pkt, BraxChampionsWynikiKladow.Gracz, BraxChampionsWynikiKladow.Kolor(this));   // the TOP 10 board
            string co = trikiSkoku > 0 ? (trikiSkoku >= 2 ? "KOMBO! " : "") + nazwyTrikow + "!" : "SKOK " + lot.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s";
            Napis(co + "  +" + pkt + (rekord ? "\nREKORD SKOKU!" : top > 0 ? "\nTOP 10: " + top + "." : ""), new Color(.93f, .76f, .36f), 2.6f);
            Debug.Log("BRAX_KLAD_SKOK pkt=" + pkt + " triki=" + trikiSkoku + " air=" + lot.ToString("F2") + " razem=" + Punkty);
        }
        Zeruj();
    }

    void Wywrotka()
    {
        trik = Trik.Brak; rozbity = true;                       // nothing more scores until it is down
        Napis("WYWROTKA!", new Color(1f, .35f, .3f), 2.2f);
        Debug.Log("BRAX_KLAD_SKOK wywrotka air=" + lot.ToString("F2"));
        Zeruj();
    }
    void Zeruj() { trikiSkoku = punktySkoku = 0; nazwyTrikow = ""; }
    void Napis(string t, Color c, float s) { napis = t; napisKolor = c; napisDo = Time.time + s; }

    // the body meets something while a trick still turns: the crash
    void OnCollisionEnter(Collision c) { if (gracz && trik != Trik.Brak) Wywrotka(); }

    // the wheels: roll at the ground's speed, the front ones turn with the bars, the hubs ride the suspension
    void Kola(float dt, float vNaprzod)
    {
        float R = Mathf.Max(.05f, promien * K);
        obrot += vNaprzod / R * Mathf.Rad2Deg * dt;
        if (obrot > 3600f || obrot < -3600f) obrot %= 360f;
        for (int i = 0; i < 4; i++)
        {
            var piasta = piasty[i]; if (!piasta) continue;
            float wysuniecie = rb && !rb.isKinematic ? (naZiemi[i] ? kompresja[i] - .4f * skok * K : -.6f * skok * K) : 0f;
            piasta.localPosition = spoczynek[i] + Vector3.up * Mathf.Clamp(wysuniecie, -.6f * skok * K, .6f * skok * K);
            if (i < 2) piasta.localRotation = Quaternion.Euler(0f, skret, 0f);
            if (kola[i]) kola[i].localRotation = Quaternion.Euler(obrot, 0f, 0f);
        }
        if (kierownica) kierownica.localRotation = Quaternion.AngleAxis(skret * .9f, osKierownicy) * kierownicaSpoczynek;
    }

    // ---------------------------------------------------------------- the camera: behind and over, the way the ride goes
    // ---------------------------------------------------------------- the rider (5.12, owner APK 88: "animacja jazdy na kładzie")
    BraxPose pozaKladu;
    float pochyl, osadzenie, wyprostWLocie; bool naSiodle, wsiadanie;

    IEnumerator NaSiodlo(BraxGymPlayer g, Vector3 celLok, Quaternion celRotLok)
    {
        wsiadanie = true;
        var t = g.transform; Vector3 od = t.localPosition; Quaternion odRot = t.localRotation;
        const float czas = .45f;
        for (float c = 0f; c < czas && gracz == g; c += Time.deltaTime)
        {
            float x = Mathf.SmoothStep(0f, 1f, c / czas);
            t.localPosition = Vector3.Lerp(od, celLok, x) + Vector3.up * (Mathf.Sin(x * Mathf.PI) * .12f * K);   // the hips over the seat
            t.localRotation = Quaternion.Slerp(odRot, celRotLok, x);
            osadzenie = Mathf.InverseLerp(.55f, 1f, x);
            yield return null;
        }
        if (gracz == g) { t.localPosition = celLok; t.localRotation = celRotLok; osadzenie = 1f; naSiodle = true; }
        wsiadanie = false;
    }

    IEnumerator ZSiodla(BraxGymPlayer g, Vector3 cel, Quaternion rot)
    {
        var t = g.transform; Vector3 od = t.position; Quaternion odRot = t.rotation;
        const float czas = .4f;
        for (float c = 0f; c < czas && g && !gracz; c += Time.deltaTime)
        {
            float x = Mathf.SmoothStep(0f, 1f, c / czas);
            t.SetPositionAndRotation(Vector3.Lerp(od, cel, x) + Vector3.up * (Mathf.Sin(x * Mathf.PI) * .1f * K), Quaternion.Slerp(odRot, rot, x));
            yield return null;
        }
        if (!g) yield break;
        if (!gracz) t.SetPositionAndRotation(cel, rot);
        if (g.seat == miejsce) g.seat = null;
        if (g.body) { g.body.enabled = false; g.body.enabled = true; }
    }

    public float Brud { get; set; }
    public float Szybkosc => rb ? Vel.magnitude * 3.6f / Mathf.Max(.01f,K) : 0f;
    public void OddajKlucz() { if (!Zajety && !tylkoRywal) wynajetyDo = -1f; }
    public bool BlokadaToru { get; set; }
    public float Wyprost => wyprostWLocie;
    float odbicie = -2f;
    public static float CelPostawy(bool ziemia, float najazd, float odLadowania)
    {
        if (!ziemia) return 1f;
        float w = Mathf.SmoothStep(0f, 1f, najazd);
        if (odLadowania < .12f) w = Mathf.Max(w,Mathf.Lerp(1f,.4f,odLadowania/.12f));
        else if (odLadowania < .25f) w = Mathf.Max(w,Mathf.Lerp(.4f,.64f,(odLadowania-.12f)/.13f));
        else if (odLadowania < .75f) w = Mathf.Max(w,Mathf.SmoothStep(.64f,0f,(odLadowania-.25f)*2f));
        return w;
    }
    void Postawa(float dt)
    {
        if (lot >= .14f && NaZiemi) odbicie = Time.time;
        var p = transform.position / K;
        float najazd = 0f;
        if (PredkoscKmh > 15f)
        {
            najazd = Mathf.InverseLerp(.10f,.22f,transform.forward.y);
            if (transform.forward.x > .65f)
            {
                if (Mathf.Abs(p.z-700f)<6.5f && p.x < -132f) najazd=Mathf.Max(najazd,Mathf.InverseLerp(-152f,-140f,p.x));
                if (Mathf.Abs(p.z-868f)<6.5f && p.x < -110f) najazd=Mathf.Max(najazd,Mathf.InverseLerp(-133f,-119f,p.x));
            }
        }
        float celWyprostu = CelPostawy(NaZiemi, najazd, Time.time - odbicie);
        wyprostWLocie = Mathf.MoveTowards(wyprostWLocie, celWyprostu, dt * (celWyprostu > wyprostWLocie ? 8f : 5.5f));
    }

    public int Podparcie { get; private set; }
    Renderer[] karoseria;
    MaterialPropertyBlock blok;
    public void ZabarwBloto(float w)
    {
        if(karoseria==null){karoseria=GetComponentsInChildren<MeshRenderer>(true);blok=new MaterialPropertyBlock();}
        foreach (var m in karoseria)
        {
            if(!m || !m.sharedMaterial || !m.sharedMaterial.HasProperty("_Color"))continue;
            m.GetPropertyBlock(blok);
            blok.SetColor("_Color",Color.Lerp(Color.white,new Color(.53f,.35f,.20f,1),w));
            m.SetPropertyBlock(blok);
        }
    }


    void Pochyl()
    {
        if (!gracz || !pozaKladu || (!naSiodle && !wsiadanie)) return;
        float szybko = Mathf.Clamp01(Mathf.Abs(PredkoscKmh) / 35f);
        float cel = -Mathf.Clamp(skret / Mathf.Max(1f, maxSkret), -1f, 1f) * szybko * 13f;   // right turn: the body to the right
        pochyl = Mathf.MoveTowards(pochyl, cel, 40f * Time.deltaTime);
        // Keep both boots on the ATV footboards through takeoff, flight and landing.
        // 7.12 (owner: "żeby on siedział normalnie, a stać ma przy wyskokach"): seated on the saddle while the wheels are down;
        // off the ground he rises onto the footboards and straightens, then settles back onto the saddle.
        pozaKladu.StojNaKladzie(pochyl, osadzenie, wyprostWLocie);
    }

    float kameraY;
    void LateUpdate()
    {
        Pochyl();
        if (!gracz || !kam) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        var v = Vel; var kier = Flat(transform.forward);
        var fv = Flat(v); if (v.sqrMagnitude > 4f * K * K && Vector3.Dot(fv, kier) > 0f) kier = Flat(Vector3.Slerp(kier, fv, .5f));
        // in the air the camera follows the flight, not the quad (a backflip or a 360 turns under a still camera)
        if (lot > .1f || trik != Trik.Brak) kier = fv.sqrMagnitude > .5f && new Vector2(v.x, v.z).sqrMagnitude > 4f * K * K ? fv : kamKier;
        if (kier.sqrMagnitude < .5f) kier = kamKier.sqrMagnitude > .5f ? kamKier : Vector3.forward;
        kamKier = kamOk && kamKier.sqrMagnitude > .5f ? Flat(Vector3.Slerp(kamKier, kier, 1f - Mathf.Exp(-dt * 6f))) : kier;
        kier = kamKier;
        float szybko = Mathf.Clamp01(Mathf.Abs(PredkoscKmh) / Mathf.Max(1f, vMaxKmh));
        // Damp heave independently of heading. Look further down the track in flight.
        float desiredY=transform.position.y+1.25f*K;
        kameraY=kamOk?Mathf.Lerp(kameraY,desiredY,1f-Mathf.Exp(-dt*(NaZiemi?14f:9f))):desiredY;
        var cel=transform.position; cel.y=Mathf.Clamp(kameraY,desiredY-.46f*K,desiredY+.46f*K);
        float ahead=2.2f+szybko*1.25f+Mathf.Clamp01(lot*2f)*1.05f;
        var chce = cel - kier * (4.6f + 1.6f * szybko) * K + Vector3.up * (1.55f + .3f * szybko) * K;
        // no camera inside a mound or a fence
        var d = chce - cel; float dl = d.magnitude;
        if (dl > .01f && Physics.SphereCast(cel, .25f * K, d / dl, out var hit, dl, ~(1 << WarstwaGracza), QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform))
            chce = cel + d / dl * Mathf.Max(.8f * K, hit.distance - .1f * K);
        if (!kamOk) { kamPoz = chce; kamOk = true; }
        kamPoz = Vector3.Lerp(kamPoz, chce, 1f - Mathf.Exp(-dt * 8.5f));
        var vcam=kamPoz-cel;
        if(vcam.sqrMagnitude>.01f && Physics.SphereCast(cel,.23f*K,vcam.normalized,out var obstruction,vcam.magnitude,~(1<<WarstwaGracza),QueryTriggerInteraction.Ignore) && !obstruction.collider.transform.IsChildOf(transform))
            kamPoz=cel+vcam.normalized*Mathf.Max(.15f*K,obstruction.distance-.08f*K);
        kam.transform.SetPositionAndRotation(kamPoz, Quaternion.LookRotation(cel + kier * ahead * K - kamPoz, Vector3.up));
    }

    // ---------------------------------------------------------------- the engine: the idle and the ride loop, real recordings
    void Dzwiek()
    {
        // Idempotent. Do not duplicate voices after boarding or respawning.
        // Play the original 711/713 ATV recordings, never a car or synthetic tone.
        if (silnikWolne)
        {
            if (!wolne) { wolne = gameObject.AddComponent<AudioSource>(); wolne.volume = .55f; }
            if (wolne.clip != silnikWolne) wolne.clip = silnikWolne;
            wolne.loop = true; wolne.playOnAwake = false;
            wolne.spatialBlend = gracz ? .45f : 1f; wolne.rolloffMode = AudioRolloffMode.Logarithmic;
            wolne.minDistance = 3f * K; wolne.maxDistance = 60f * K;
            wolne.dopplerLevel = 0f; wolne.priority = 75;
        }
        if (silnikJazda)
        {
            if (!jazda) { jazda = gameObject.AddComponent<AudioSource>(); jazda.volume = 0f; }
            if (jazda.clip != silnikJazda) jazda.clip = silnikJazda;
            jazda.loop = true; jazda.playOnAwake = false;
            jazda.spatialBlend = gracz ? .45f : 1f; jazda.rolloffMode = AudioRolloffMode.Logarithmic;
            jazda.minDistance = 3f * K; jazda.maxDistance = 90f * K;
            jazda.dopplerLevel = 0f; jazda.priority = 75;
        }
    }
    float obroty;
    void Silnik()
    {
        if ((silnikWolne && !wolne) || (silnikJazda && !jazda)) Dzwiek();
        if (!wolne && !jazda) return;
        // Rental and AI riders can activate the engine after scene Awake.
        if (gracz || Rywal)
        {
            if (wolne && !wolne.isPlaying) wolne.Play();
            if (jazda && !jazda.isPlaying) jazda.Play();
        }
        float v = Mathf.Clamp01(Mathf.Abs(PredkoscKmh) / Mathf.Max(1f, vMaxKmh));
        // a CVT quad: the revs follow the throttle first, then the speed; in the air with the throttle open the wheels spin free
        // and the revs climb (the jump's scream), on landing they fall back to the speed's
        float cel = Mathf.Max(gaz * .55f, v);
        if (!NaZiemi && gaz > 0f) cel = Mathf.Max(cel, .6f + .4f * gaz);
        obroty = Mathf.MoveTowards(obroty, cel, Time.deltaTime * (gaz > 0f ? (NaZiemi ? 1.6f : 2.8f) : .9f));
        // Each vehicle has an independently mastered loop pair. The motor
        // speed curve is also used at the rental desk for listening tests.
        GlosSilnika(wolne, jazda, obroty);
    }

    public static void GlosSilnika(AudioSource idle, AudioSource drive, float rpm)
    {
        rpm = Mathf.Clamp01(rpm);
        float udzial = Mathf.Clamp01(rpm * 2.2f);
        if (idle) { idle.volume = .5f * (1f - udzial) + .08f; idle.pitch = 1f + rpm * .25f; }
        if (drive) { drive.volume = udzial * .75f; drive.pitch = .78f + rpm * .62f; }
    }

    // Reusable antialiased masks. No new textures, mesh uploads or per-pixel work on touch.
    static GUIStyle styl,stylMaly,cyfry;
    static Texture2D[] tarcze;
    static readonly Color zloto=new Color(1f,.735f,.185f);
    static readonly Color grafit=new Color(.036f,.055f,.078f,.83f);
    static readonly Color jasny=new Color(.94f,.96f,1f,.9f);
    static readonly Color czerwony=new Color(1f,.305f,.21f);
    static Texture2D Maska(int id)
    {
        if (tarcze==null) tarcze=new Texture2D[9];
        if(tarcze[id])return tarcze[id];
        int n=id==8 ? 64 : 192;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        var pixels=new Color32[n*n];
        for(int k=0;k<pixels.Length;k++)
        {
            float x=((k%n)+.5f)*2f/n-1f,y=((k/n)+.5f)*2f/n-1f;
            float r=Mathf.Sqrt(x*x+y*y),a=Mathf.Abs(x),b=Mathf.Abs(y);
            float f;
            switch(id)
            {
                case 1: f=.011f-Mathf.Abs(r-.938f);break;
                case 2: f=Mathf.Min(.027f-Mathf.Abs(r-.916f),b-.635f);break;
                case 3: // throttle
                    f=Mathf.Min(.38f-a, .067f-Mathf.Abs(Mathf.Abs(y+a*.68f-.12f)-.144f));break;
                case 4: // brake discs and pads
                    f=Mathf.Max(.045f-Mathf.Abs(r-.313f),Mathf.Min(.044f-Mathf.Abs(r-.515f),a-.32f));
                    f=Mathf.Max(f,Mathf.Min(.052f-a,.177f-b));break;
                case 5: // steering arrows
                    f=Mathf.Min(.18f-b,.037f-Mathf.Abs(a-.806f+b*.77f));break;
                case 6: f=Mathf.Min(.012f-Mathf.Abs(r-.977f),a-.54f);break;
                case 7: f=Mathf.Min(.18f-b,.012f-Mathf.Abs(a-.27f));break;
                case 8:
                    float dx=Mathf.Max(0f,a-.75f),dy=Mathf.Max(0f,b-.56f);
                    f=.435f-Mathf.Sqrt(dx*dx*3.15f+dy*dy);break;
                default:f=.987f-r;break;
            }
            pixels[k]=new Color32(255,255,255,(byte)(255f*Mathf.Clamp01(.5f+f*n*.44f)));
        }
        tex.SetPixels32(pixels);tex.Apply(false,true);return tarcze[id]=tex;
    }
    static void Ikona(Rect r, int id, Color c)
    {
        var prev=GUI.color;GUI.color=c;GUI.DrawTexture(r,Maska(id));GUI.color=prev;
    }
    static void Tekst(Rect r,string t,GUIStyle f,Color c)
    {
        var prev=GUI.color;GUI.color=c;GUI.Label(r,t,f);GUI.color=prev;
    }
    static void Etykieta(Rect r,string label,Color c)
    {
        Ikona(r,8,grafit);Tekst(r,label,stylMaly,c);
    }
    static void Pedal(Rect r,int pic,bool active,Color color)
    {
        Ikona(r,0,active?color:grafit);Ikona(r,1,active?grafit:jasny);
        Ikona(r,2,active?Color.white:color);Ikona(r,pic,active?grafit:color);
    }
    void OnGUI()
    {
        if (!gracz || Event.current.type!=EventType.Repaint) return;
        GUI.depth=-25;Uklad();float u=jednostka;
        if(styl==null)
        {
            styl=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,wordWrap=false,padding=new RectOffset(0,0,0,0)};
            stylMaly=new GUIStyle(styl);cyfry=new GUIStyle(styl){fontStyle=FontStyle.BoldAndItalic};
        }
        styl.fontSize=Mathf.RoundToInt(22*u);stylMaly.fontSize=Mathf.RoundToInt(17*u);cyfry.fontSize=Mathf.RoundToInt(43*u);
        float l=obszar.x,h=obszar.yMax,top=obszar.y,right=obszar.xMax,cx=obszar.center.x;
        bool active=palecSkretu!=-99;
        float sx=active?skretX0:l+160*u,sy=active?osY:h-155*u;
        var baseR=Kolo(sx,sy,107*u);
        Ikona(baseR,0,new Color(.035f,.052f,.074f,.58f)); Ikona(baseR,1,new Color(1,1,1,.48f));Ikona(baseR,6,zloto);Ikona(baseR,5,jasny);
        var thumb=Kolo(sx+skretWej*69*u,sy,38*u);
        Ikona(thumb,0,active?zloto:grafit);Ikona(thumb,1,active?jasny:zloto);Ikona(thumb,7,active?grafit:jasny);
        Pedal(rGaz,3,gaz>.08f,zloto);Pedal(rHamulec,4,hamulec>.08f,czerwony);
        if (Mathf.Abs(PredkoscKmh)<=8f) Etykieta(rZsiadz,"ZSIĄDŹ",jasny);
        if (PredkoscKmh< -1f) Etykieta(new Rect(cx-72*u,h-72*u,144*u,44*u),"WSTECZ",czerwony);
        if(tor && tor.ProsiPowrotu && !BlokadaToru) Etykieta(rWroc,"WRÓĆ NA TOR",zloto);
        if(Przewrocony) Etykieta(rPostaw,"POSTAW QUAD",zloto);
        else if(tor && tor.PodPrad) Etykieta(new Rect(cx-169*u,top+115*u,338*u,57*u),"POD PRĄD! ZAWRÓĆ",czerwony);
        if(MozeTrik)
        {
            Ikona(rObrot,0,grafit);Ikona(rObrot,1,zloto);Tekst(rObrot,"360°",styl,jasny);
            Ikona(rSalto,0,grafit);Ikona(rSalto,1,zloto);Tekst(rSalto,"SALTO",stylMaly,jasny);
        }
        float x=right-204*u;
        Ikona(new Rect(x,top+18*u,184*u,69*u),8,grafit);
        Tekst(new Rect(x+6*u,top+15*u,105*u,70*u),Mathf.RoundToInt(Mathf.Abs(PredkoscKmh)).ToString(),cyfry,Color.white);
        Tekst(new Rect(x+101*u,top+23*u,68*u,62*u),"km/h",stylMaly,zloto);
        if(tor)
        {
            Etykieta(new Rect(right-257*u,top+95*u,237*u,42*u),"OKR.    "+BraxChampionsTorCzas.Czas(tor.Biezace),jasny);
            if(tor.Najlepsze>0f && Mathf.Abs(PredkoscKmh)<8f) Etykieta(new Rect(right-257*u,top+143*u,237*u,42*u),"REKORD   "+BraxChampionsTorCzas.Czas(tor.Najlepsze),zloto);
        }
        if(Punkty>0 || (RekordSkoku>0 && Mathf.Abs(PredkoscKmh)<8f))
            Etykieta(new Rect(l+20*u,top+163*u,246*u,42*u),Punkty+" PKT  /  MAX "+RekordSkoku,jasny);
        var note=new Rect(cx-254*u,top+189*u,508*u,55*u);
        if(Time.time<napisDo && napis.Length>0) Etykieta(note,napis,napisKolor);
        else if(tor && Time.time<tor.KomunikatDo) Etykieta(note,tor.Komunikat,zloto);
    }
}

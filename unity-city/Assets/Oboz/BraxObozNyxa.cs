using System;
using Braxhorn.Arena;
using UnityEngine;

/// <summary>
/// OBÓZ — NYXA Z GRY ARENA: partnerka do treningu i sparingów Braxa (właściciel 1.12: „masz stawić Braxa i jeszcze
/// jednego przeciwnika, z którym będę trenował sobie i robił sparingi” — wybór: Nyxa). Postać, PBR i 169 akcji
/// z eksportu Areny. Poza walką stoi przy swoim miejscu walki w postawie, obraca się do Braxa, gdy ten podchodzi;
/// rozmowa z nią (AKCJA) zaczyna trening, sparing albo turniej zależnie od planu dnia. W walce pozę prowadzi BraxObozWalka.
/// </summary>
public sealed class BraxObozNyxa : MonoBehaviour, IBraxInterakcja
{
    public const float K = 1.294f;
    public FighterDefinition postac;
    public FighterPosePlayer poza;
    public Transform ramka;               // model obozu, lokalne +Z = przód postaci
    public BraxGymPlayer gracz;
    public BraxObozWalka walka;
    public BraxObozMiejsceWalki dom;      // tu walczy, gdy zaczepi się ją poza ringiem
    public float zasieg = 3.2f;

    bool HasClip(string id)=>!string.IsNullOrEmpty(id)&&postac&&postac.FindAction(id)?.clip!=null;
    // 1.12 wieczór: TRENING NA ŁAPACH (BraxObozTarcze) — Nyxa stoi na macie stanowiska w gardzie i trzyma łapy.
    public bool NaLapach { get; private set; }
    public Transform DlonL { get; private set; }
    public Transform DlonP { get; private set; }
    Vector3 domPozycja; Quaternion domObrot; string jednorazowa;
    // 2.12.2026 (właściciel: „trener ma wołać zawodników, my musimy przybiegać, wykonywać polecenia, tam gdzie mówi mamy
    // iść”): Nyxa biegnie tam, gdzie trener każe (do niego, na worki, na matę tarcz, do ringu). Bieg w kierunku celu;
    // przeszkoda albo daleka droga poza kadrem = Nyxa pojawia się na miejscu, gdy gracz na nią nie patrzy.
    Vector3 celDrogi, celPatrz; bool wDrodze, cien; float drogaOd, zablokowana, cienCo;
    public bool WDrodze => wDrodze;
    public bool NaMiejscu { get; private set; }
    public bool Gotowa { get; private set; }
    public bool ProwadzonyPrzezLige { get; set; }
    public bool PrzyLinie { get; private set; }
    bool wWalce;
    public bool Przejeta { get => ProwadzonyPrzezLige || wWalce || PrzyLinie || NaBiegu || PrzyStole; private set => wWalce=value; }

    public bool PrzyStole { get; private set; }
    BraxObozLiga ligaInterakcji;
    void PrzygotujInterakcje()
    {
        if(!ligaInterakcji)ligaInterakcji=FindAnyObjectByType<BraxObozLiga>();
        // A deliberate interaction can interrupt the partner's individual
        // exercise, but never the director's assembly, race or group meal.
        if(ligaInterakcji&&!ligaInterakcji.ScenaDnia)ligaInterakcji.PrzygotujPartneraDoInterakcji();
    }
    public bool UsiadzDoStolu(Transform miejsce)
    {
        PrzygotujInterakcje();
        if(!isActiveAndEnabled||!Gotowa||Przejeta||NaLapach||WDrodze||!poza||!miejsce||BraxObozWalka.Trwa)return false;
        domPozycja=transform.position;domObrot=transform.rotation;
        PrzyStole=true;Widoczna(true);akcja=null;
        transform.SetPositionAndRotation(miejsce.position-Vector3.up*.45f*K,miejsce.rotation);
        return true;
    }
    public void PrzyStoleKrok(float dt){if(PrzyStole)Graj(Rest,dt,false);}
    public void WstanOdStolu()
    {
        if(!PrzyStole)return;
        transform.SetPositionAndRotation(domPozycja,domObrot);
        PrzyStole=false;akcja=null;jednorazowa=null;
        if(Gotowa && poza)Graj(Stand,.14f,false);
    }

    public bool NaBiegu { get; private set; }
    public bool ZajmijBieg()
    {
        if(!isActiveAndEnabled || !Gotowa || Przejeta || NaLapach || !poza)return false;
        domPozycja=transform.position;domObrot=transform.rotation;
        NaBiegu=true;Widoczna(true);akcja=null;
        return true;
    }
    public void KrokBiegowy(float ms,float dt)
    {
        if(!NaBiegu)return;
        string ruch=ms<.06f?Rest:ms>2.15f?Run:Walk;
        float predkosc=cykle[ruch].StrideSpeed;
        Graj(ruch,dt,false,ms<.06f?1f:Mathf.Clamp(ms/Mathf.Max(.1f,predkosc),.2f,2f));
    }
    public void OddajBieg(bool wroc=true)
    {
        if(!NaBiegu)return;
        NaBiegu=false;
        if(wroc)transform.SetPositionAndRotation(domPozycja,domObrot);
        akcja=null;jednorazowa=null;
        if(poza && Gotowa)Graj(Stand,.14f,false);
        if(wDrodze)drogaOd=Time.time;
    }
    public bool ZajmijLine()
    {
        if(!isActiveAndEnabled||!Gotowa||Przejeta||NaLapach||!poza)return false;
        domPozycja=transform.position;domObrot=transform.rotation;
        PrzyLinie=true;Widoczna(true);
        return true;
    }

    public void OddajLine()
    {
        if(!PrzyLinie)return;
        transform.SetPositionAndRotation(domPozycja,domObrot);
        PrzyLinie=false;akcja=null;jednorazowa=null;
        if(poza && Gotowa)Graj(Stand,.14f,false);
        if(wDrodze)drogaOd=Time.time;
    }

    const string Rest = BraxObozCyklKroku.Rest, Guard = BraxObozCyklKroku.Guard;
    const string Walk = BraxObozCyklKroku.Walk, Run = BraxObozCyklKroku.Run;
    float campTime, guardLeft, blendTime;
    bool reakcjaNaCios;
    Transform[] joints;
    Quaternion[] rotations;
    Vector3[] positions;
    string Stand => guardLeft > 0f ? Guard : Rest;
    void RememberPose()
    {
        if(joints==null)
        {
            joints = poza.GetComponentsInChildren<Transform>(true);
            positions = new Vector3[joints.Length];
            rotations = new Quaternion[joints.Length];
        }
        for (int i=0;i<joints.Length;i++)
        {
            positions[i] = joints[i].localPosition;
            rotations[i] = joints[i].localRotation;
        }
        blendTime = 0f;
    }
    void BlendPose(float dt)
    {
        if(joints==null || blendTime>=.14f) return;
        blendTime+=dt;
        float w=Mathf.SmoothStep(0f,1f,blendTime/.14f);
        for(int i=0;i<joints.Length;i++)
        {
            joints[i].localPosition=Vector3.Lerp(positions[i],joints[i].localPosition,w);
            joints[i].localRotation=Quaternion.Slerp(rotations[i],joints[i].localRotation,w);
        }
    }
    BraxPojedynek3D.ContactBones kosciNyxy, kosciBraxa;
    void LateUpdate()
    {
        if(!Gotowa||Przejeta||NaLapach||!gracz||gracz.Paused||BraxObozWalka.Trwa||BraxMinigra.Trwa)return;
        if(!(gracz.ruchy is BraxObozZawodnik brax)||!brax.Gotowy||brax.Przejete||brax.BezPrzesuniecia)return;
        if((gracz.transform.position-transform.position).sqrMagnitude>4f*K*K)return;
        var odBraxa=brax.SwobodnyCios;
        var odNyxy=cien && jednorazowa!=null ? BraxWalka25D.Nyxa.StrikeClip(jednorazowa) : null;
        if(odBraxa==null&&odNyxy==null)return;
        if(kosciNyxy==null)kosciNyxy=new BraxPojedynek3D.ContactBones(poza.transform);
        if(kosciBraxa==null)kosciBraxa=new BraxPojedynek3D.ContactBones(brax.poza.transform);
        if(kosciBraxa.Touches(odBraxa,brax.CzasCiosu,kosciNyxy,K))guardLeft=BraxObozCyklKroku.GuardSeconds;
        if(kosciNyxy.Touches(odNyxy,campTime,kosciBraxa,K))brax.Walcz();
    }

    string akcja;
    string campPadPose;
    float campPadSeconds;
    Vector3 campRigScale=Vector3.one;
    readonly System.Collections.Generic.Dictionary<string,Quaternion> campPadFacing=new System.Collections.Generic.Dictionary<string,Quaternion>();
    Renderer[] rendery; bool widoczna = true;
    // Wydajność (właściciel 1.12: „gra muli”): siatka Areny ma ogromne granice (nie znika poza kadrem), więc daleko od
    // Braxa Nyxa nie jest rysowana ani animowana. 70 jednostek ≈ 54 m — z dalszej odległości i tak jej nie widać za halą.
    public float zasiegRysowania = 70f;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); if(PrzyLinie)BraxMinigra.Przerwij(); }

    void Start()
    {
        if(!postac||!poza)return;
        // Migrate the visual parent of previously saved camp scenes before sampling clips.
        if (ramka) ramka.localRotation = Quaternion.identity;
        campRigScale=poza.transform.localScale;
        var animator=poza.GetComponent<Animator>();
        if(animator){animator.applyRootMotion=false;animator.enabled=false;}
        PrzygotujKroki();
        Gotowa=cykle.ContainsKey(Rest) && cykle.ContainsKey(Guard) && cykle.ContainsKey(Walk) && cykle.ContainsKey(Run);
        if (!Gotowa) Debug.LogError("BRAX_CAMP_NYXA brak danych ruchu 3D",this);
    }
    void Update()
    {
        if(ProwadzonyPrzezLige)return;
        if (!Gotowa || Przejeta || (gracz && gracz.Paused)) { Widoczna(true); return; }
        float dt = Mathf.Min(Time.deltaTime, .1f);
        if(jednorazowa==null)guardLeft=Mathf.Max(0f,guardLeft-dt);
        if(reakcjaNaCios)
        {
            Graj(jednorazowa??Stand,dt,jednorazowa!=null);
            if(jednorazowa==null)reakcjaNaCios=false;
            return;
        }
        if(walka&&walka.liga&&walka.liga.ZbiorkaTrwa){Graj(Stand,dt,false);return;}
        if (NaLapach) return; // Stanowisko ustawia korzeń i próbkuje pozę raz, przed IK.
        if (wDrodze) { Droga(dt); return; }
        if (cien) { Cien(dt); return; }
        bool blisko = false;
        if (gracz)
        {
            var d = gracz.transform.position - transform.position; d.y = 0f;
            bool wZasiegu = d.sqrMagnitude < zasiegRysowania * zasiegRysowania;
            Widoczna(wZasiegu);
            if (!wZasiegu) return;
            blisko = d.sqrMagnitude < 64f;
            if (blisko && d.sqrMagnitude > .04f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-dt * 4f));
        }
        Graj(Stand,dt,false);
    }

    // ---------------- polecenia trenera: bieg na miejsce, trening w cieniu ----------------
    /// <summary>Nyxa biegnie na wskazane miejsce i staje przodem do punktu `patrz`. Po dojściu: cien = trening w cieniu.</summary>
    public bool Idz(Vector3 cel, Vector3 patrz, bool potemCien = false)
    {
        PrzygotujInterakcje();
        if (!Gotowa || Przejeta || NaLapach) return false;
        celDrogi = cel; celPatrz = patrz; wDrodze = true; cien = potemCien; NaMiejscu = false;
        drogaOd = Time.time; zablokowana = 0f; akcja = null; jednorazowa = null; Widoczna(true);
        return true;
    }

    public void Stoj() { wDrodze = false; cien = false; akcja = null; jednorazowa = null; }

    public void PrzywrocSpoczynek()
    {
        Stoj();guardLeft=0f;campTime=0f;reakcjaNaCios=false;
        if(Gotowa && !Przejeta && !NaLapach)Graj(Rest,0f,false);
    }
    public bool OtrzymajCios(bool wGlowe=true)
    {
        if(!Gotowa || Przejeta || NaLapach)return false;
        guardLeft=BraxObozCyklKroku.GuardSeconds;
        string id=null;
        var lista=wGlowe?postac.headReactions:postac.bodyReactions;
        if(lista!=null)foreach(var n in lista)if(HasClip(n)){id=n;break;}
        if(id==null)foreach(var n in wGlowe?new[]{"HIT_R1_HEAD","HIT_HEAD","HIT_BODY"}:new[]{"HIT_R1_BODY","HIT_BODY","HIT_HEAD"})
            if(HasClip(n)){id=n;break;}
        if(id==null)return false;
        wDrodze=false;cien=false;jednorazowa=id;akcja=null;campTime=0f;reakcjaNaCios=true;
        Widoczna(true);Graj(id,0f,true);return true;
    }

    /// <summary>Ustawienie na miejscu bez biegu (zbiórka przy trenerze na starcie obozu), przodem do punktu `patrz`.</summary>
    public bool Postaw(Vector3 miejsce, Vector3 patrz)
    {
        if (Przejeta || NaLapach) return false;
        wDrodze = false; cien = false; NaMiejscu = true; akcja = null; jednorazowa = null;
        transform.position = NaGruncie(miejsce);
        var p = patrz - transform.position; p.y = 0f;
        if (p.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(p);
        return true;
    }

    // Prędkości trasy. Tempo animacji wynika z faktycznego kroku i ruchu stóp w klipie.
    public const float BiegMs = 4.0f, ChodMs = 1.35f;
    // Znika w drodze (pojawia się na miejscu) tylko poza kadrem i daleko od Braxa — przy Braxie zawsze biegnie widocznie.
    public const float ZnikaDalejNiz = 30f;
    readonly System.Collections.Generic.Dictionary<string,BraxObozCyklKroku> cykle = new System.Collections.Generic.Dictionary<string,BraxObozCyklKroku>();


    void PrzygotujKroki()
    {

        var left = Kosc("mixamorigLeftArm"); var right = Kosc("mixamorigRightArm");
        var hips = Kosc("mixamorigHips");
        var leftFoot = Kosc("mixamorigLeftFoot"); var rightFoot = Kosc("mixamorigRightFoot");
        foreach (var id in new[]{Rest, Walk, Run, Guard, "PREFIGHT_IDLE"})
        {
            if (!HasClip(id)) continue;
            var gait = BraxObozCyklKroku.Measure(postac.FindAction(id).clip, poza.transform, campRigScale,
                left, right, hips, leftFoot, rightFoot, transform.forward, id == Walk || id == Run);
            if (gait == null) continue;
            cykle[id] = gait;
            campPadFacing[id] = id == Guard && cykle.ContainsKey(Walk) ? cykle[Walk].Facing : gait.Facing;
        }
        Graj(Rest, 0f, false);
    }

    bool DalekoOdBraxa(float metry)
    {
        if (!gracz) return true;
        var d = gracz.transform.position - transform.position; d.y = 0f;
        return d.sqrMagnitude > metry * K * metry * K;
    }

    void Droga(float dt)
    {
        Vector3 d = celDrogi - transform.position; d.y = 0f;
        float dl = d.magnitude;
        if (dl < .025f * K)
        {
            Vector3 patrz = Vector3.ProjectOnPlane(celPatrz - transform.position, Vector3.up);
            if (patrz.sqrMagnitude > .0001f)
            {
                var obrot = Quaternion.LookRotation(patrz);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, obrot, 480f * dt);
                if (Quaternion.Angle(transform.rotation, obrot) > 1f)
                {
                    Graj(Stand, dt, false);
                    return;
                }
            }
            Dojdz(); return;
        }
        // zablokowana albo daleko od Braxa, a gracz nie patrzy — pojawia się na miejscu (bez przenikania przez ściany)
        if (!Widac() && (zablokowana > .4f || Time.time - drogaOd > 25f || dl > 7f * K && DalekoOdBraxa(ZnikaDalejNiz))) { Dojdz(); return; }
        Vector3 kier = d / dl;
        float vm = dl > 1.6f * K ? BiegMs : ChodMs, v = vm * K;
        float krok = Mathf.Min(dl, v * dt);
        var start = transform.position + Vector3.up * (.9f * K);
        bool Zablokowany(Vector3 direction, float distance) =>
            Physics.SphereCast(start, .26f * K, direction, out _, distance + .025f * K,
                ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore);
        if (Zablokowany(kier,krok))
        {
            zablokowana += dt;
            var bok = Quaternion.Euler(0f, zablokowana % 1.2f < .6f ? 50f : -50f, 0f) * kier;
            if (!Zablokowany(bok,krok)) kier = bok;
        }
        else zablokowana = Mathf.Max(0f, zablokowana - dt);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(kier), 480f * dt);
        Vector3 przod = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        float dystans = krok * Mathf.Clamp01(Vector3.Dot(przod, kier));
        if (dystans > .00001f && !Zablokowany(przod,dystans))
            transform.position = NaGruncie(transform.position + przod * dystans);
        else dystans = 0f;
        float predkosc = dt > 0f ? dystans / (dt * K) : 0f;
        string cel = predkosc < .06f ? Stand : predkosc > (akcja==Run ? 2.1f : 2.5f) ? Run : Walk;
        float nominalna = cel == Walk ? ChodMs : BiegMs;
        float naturalna = cykle.TryGetValue(cel,out var gait) && gait.StrideSpeed > 0f ? gait.StrideSpeed : nominalna;
        Graj(cel, dt, false, predkosc < .06f ? 1f : Mathf.Clamp(predkosc / naturalna, .1f, 2f));
    }

    void Dojdz()
    {
        wDrodze = false; NaMiejscu = true; akcja = null;
        transform.position = NaGruncie(celDrogi);
        var p = celPatrz - transform.position; p.y = 0f;
        if (p.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(p);
        cienCo = Time.time + 1.2f;
    }

    /// Trening w cieniu przy workach: garda bokserska i co chwilę cios/kopnięcie w powietrze, z dala od worka (bez dotyku).
    void Cien(float dt)
    {
        if (jednorazowa == null && Time.time >= cienCo)
        {
            var ciosy = BraxWalka25D.Nyxa.Attacks;
            var c = ciosy[UnityEngine.Random.Range(0, ciosy.Length)].Clip;
            if (HasClip(c)) { jednorazowa = c; guardLeft=BraxObozCyklKroku.GuardSeconds; }
            cienCo = Time.time + UnityEngine.Random.Range(1.6f, 3.2f);
        }
        Graj(jednorazowa ?? Stand, dt, jednorazowa != null);
    }

    void Graj(string cel,float dt,bool cios,float tempo=1f)
    {
        if(!HasClip(cel))return;
        var clip=postac.FindAction(cel).clip;
        if(akcja!=cel)
        {
            if(Gotowa)RememberPose();
            float phase = (akcja==Walk||akcja==Run) && (cel==Walk||cel==Run)
                ? campTime/postac.FindAction(akcja).clip.length : 0f;
            akcja=cel;
            campTime=phase*clip.length;
        }
        campTime+=Mathf.Max(0f,dt)*tempo;
        campTime=cios ? Mathf.Min(campTime,clip.length) : campTime % Mathf.Max(.001f,clip.length);
        float sampleTime = campTime;
        clip.SampleAnimation(poza.gameObject,sampleTime);
        poza.transform.localPosition=cykle.TryGetValue(cel,out var gait) ? gait.Offset(sampleTime / clip.length) : Vector3.zero;
        poza.transform.localRotation=Quaternion.identity;
        poza.transform.localScale=campRigScale;
        WyrownajKierunek(cel);
        BlendPose(dt);
        if(cios&&campTime>=clip.length)jednorazowa=null;
    }

    static Vector3 NaGruncie(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * (1.2f * K), Vector3.down, out RaycastHit g, 3f * K, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore))
            p.y = g.point.y + .004f * K;
        return p;
    }

    bool Widac()
    {
        var kam = Camera.main;
        if (!kam) return false;
        var v = kam.WorldToViewportPoint(transform.position + Vector3.up * (1f * K));
        return v.z > 0f && v.x > -.05f && v.x < 1.05f && v.y > -.05f && v.y < 1.05f && v.z < 45f * K;
    }

    // ---------------- trening na łapach ----------------
    /// <summary>Nyxa przechodzi na matę stanowiska (pozycja, przodem do Braxa) i staje w gardzie z łapami.</summary>
    public bool Lapy(Vector3 pozycja, Vector3 doBraxa)
    {
        PrzygotujInterakcje();
        if (!Gotowa || Przejeta || NaLapach) return false;
        // Update already suspends the route while NaLapach is true.
        domPozycja = transform.position; domObrot = transform.rotation;
        transform.position = pozycja; doBraxa.y = 0f;
        if (doBraxa.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(doBraxa);
        if (!DlonL) DlonL = Znajdz("mixamorigLeftHand"); if (!DlonP) DlonP = Znajdz("mixamorigRightHand");
        NaLapach = true; Widoczna(true); akcja = null; jednorazowa = null;
        campPadPose=null; campPadSeconds=0f;
        PozaNaLapach(0f);
        return true;
    }

    /// <summary>Koniec treningu: Nyxa wraca na swoje miejsce przy ringu.</summary>
    public void KoniecLap()
    {
        if (!NaLapach) return;
        KroczyZTarczami = false; NaLapach = false; transform.position = domPozycja; transform.rotation = domObrot; akcja = null; jednorazowa = null;
        campPadPose=null; campPadSeconds=0f;
        if(wDrodze)drogaOd=Time.time;
        if(Gotowa && poza)Graj(Stand,.14f,false);
    }

    /// <summary>Jednorazowy ruch Areny (np. zamach łapą przy „DÓŁ”), potem z powrotem garda.</summary>
    public void Zagraj(string id) { if (NaLapach && HasClip(id)) jednorazowa = id; }

    public bool KroczyZTarczami { get; set; }
    public void PozaNaLapach(float dt)
    {
        // Original clips only; the Camp owns the pad stance and follow timing.
        // Reapply a fresh base pose every frame before the pad IK, so arm
        // corrections never accumulate from the previous frame.
        string cel = jednorazowa ?? (HasClip("PREFIGHT_IDLE") ? "PREFIGHT_IDLE" : "IDLE");
        var data=postac.FindAction(cel);
        if(data==null || !data.clip || data.clip.length<=0f)return;
        if(campPadPose!=cel){campPadPose=cel;campPadSeconds=0f;}
        if(jednorazowa!=null)
        {
            campPadSeconds=Mathf.Min(data.clip.length,campPadSeconds+dt);
            if(campPadSeconds>=data.clip.length)jednorazowa=null;
        }
        else campPadSeconds=0f;
        data.clip.SampleAnimation(poza.gameObject,campPadSeconds);
        poza.transform.localPosition=Vector3.zero;
        poza.transform.localRotation=Quaternion.identity;
        poza.transform.localScale=campRigScale;
        WyrownajKierunek(cel);
    }

    void WyrownajKierunek(string cel)
    {
        // Align the actual imported skeleton, not only its GameObject.
        if(!campPadFacing.TryGetValue(cel,out var facing))
        {
            var left=Kosc("mixamorigLeftArm");var right=Kosc("mixamorigRightArm");
            var parent=poza.transform.parent;
            if(left&&right&&parent)
            {
                Vector3 side=parent.InverseTransformDirection(right.position-left.position);side.y=0f;
                Vector3 forward=parent.InverseTransformDirection(transform.forward);forward.y=0f;
                if(side.sqrMagnitude>.0001f&&forward.sqrMagnitude>.0001f)
                {
                    facing=Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.Cross(side,Vector3.up),forward,Vector3.up),Vector3.up);
                    campPadFacing[cel]=facing;
                }
                else facing=Quaternion.identity;
            }
            else facing=Quaternion.identity;
        }
        poza.transform.localRotation=facing;
    }

    public void OdswiezPozeTarcz(){if(NaLapach)PozaNaLapach(0f);}

    /// <summary>Tarcze (1.12 noc): pozycja Nyxy na macie prowadzona przez scenę treningu (krok bliżej przy haku).</summary>
    public void UstawNaMacie(Vector3 pozycja, Quaternion obrot) { if (NaLapach) { transform.position = pozycja; transform.rotation = obrot; } }

    readonly System.Collections.Generic.Dictionary<string, Transform> kosci = new System.Collections.Generic.Dictionary<string, Transform>();
    /// <summary>Kość szkieletu Areny po nazwie (np. „mixamorigLeftForeArm”) — do IK rąk z tarczami.</summary>
    public Transform Kosc(string nazwa)
    {
        if (!kosci.TryGetValue(nazwa, out var t) || !t) kosci[nazwa] = t = Znajdz(nazwa);
        return t;
    }

    Transform Znajdz(string nazwa)
    {
        if (!poza) return null;
        foreach (var t in poza.GetComponentsInChildren<Transform>(true)) if (t.name == nazwa) return t;
        return null;
    }

    void Widoczna(bool v)
    {
        if (v == widoczna) return;
        widoczna = v;
        if (rendery == null && poza) rendery = poza.GetComponentsInChildren<Renderer>(true);
        if (rendery != null) foreach (var r in rendery) if (r) r.enabled = v;
    }

    // Walka przejmuje szkielet (dziecko aktora meczu) i oddaje go po wyjściu.
    public void Przejmij(Transform aktor)
    {
        Widoczna(true); Przejeta = true; wDrodze = false; cien = false; jednorazowa=null; guardLeft=0f;
        poza.transform.SetParent(aktor, false);
        poza.transform.localPosition = Vector3.zero; poza.transform.localRotation = Quaternion.identity; poza.transform.localScale = Vector3.one;
    }

    public void Oddaj()
    {
        if (poza) poza.transform.SetParent(ramka, false);
        Przejeta = false; akcja = null;
        if (Gotowa && poza) { Graj(Rest, .14f, false); }
    }

    public BraxObozTrainingStation stanowiskoTarcz;
    public string Kontekst(Vector3 p)
    {
        if (!Gotowa || Przejeta || NaLapach || !walka || walka.Aktywna || !gracz || !gracz.ready || gracz.Paused || BraxMinigra.Trwa) return "";
        var d = p - transform.position; d.y = 0f;
        if (d.sqrMagnitude > zasieg * zasieg) return "";
        // Only the physical venue opens a fight. Proximity to Nyxa can
        // never send a pad session to her tournament venue.
        return stanowiskoTarcz?stanowiskoTarcz.Kontekst(p):"";
    }

    public bool Wykonaj(Vector3 p)
    {
        PrzygotujInterakcje();
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        return stanowiskoTarcz && stanowiskoTarcz.Wykonaj(p);
    }
}

using UnityEngine;
using Cios = BraxObozTarczeDane.Cios;
using Reka = BraxObozTarczeDane.Reka;

/// <summary>Camp: one two-handed kick shield, four original strikes, real contact.</summary>
[DefaultExecutionOrder(200)]
public sealed class BraxObozTarcze : MonoBehaviour
{
    const float K = BraxObozZawodnik.K;
    public BraxObozNyxa nyxa;
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public Transform tarczaL, tarczaP; // Existing Thai pads remain on the rack.
    public Transform tarczaJedna; // One active kick shield, common rigid grip frame.
    const float ShieldHalfWidth=.18f,ShieldHalfHeight=.30f,ShieldFace=.145f,GripX=.115f,GripZ=-.03f;
    float recoil;
    Vector3 shieldLocal,shieldFrom;
    bool gripOK,shieldInitialized;
    public Transform lapaL, lapaP;                 // łapy bokserskie (zostają na stojaku — trening z trenerem)
    public Vector3 punktNyxy, punktBraxa;          // miejsca na macie (świat)
    public string stanowisko = "TARCZE";
    public Transform[] maty;
    Transform wybrana;
    Vector3 powrot;
    float yawPowrotu;
    static BraxObozTarcze aktywne;

    Transform Mata(Vector3 p)
    {
        if(maty==null)return null;
        foreach(Transform t in maty)
        {
            if(!t)continue;
            Vector3 d=Quaternion.Inverse(t.rotation)*(p-t.position);
            if(Mathf.Abs(d.x)<=3.02f*K&&Mathf.Abs(d.z)<=3.02f*K&&Mathf.Abs(d.y)<.75f*K)return t;
        }
        return null;
    }
    public bool NaMacie(Vector3 p)=>Mata(p);
    public bool WybierzMate(Vector3 p)
    {
        wybrana=Mata(p);
        if(!wybrana)return false;
        Transform a=wybrana.Find("Zawodnik"),b=wybrana.Find("Partner");
        if(!a||!b)return false;
        punktBraxa=a.position;punktNyxy=b.position;
        return true;
    }
    Vector3 Wewnatrz(Vector3 p,float margin)
    {
        if(!wybrana)return p;
        var q=Quaternion.Inverse(wybrana.rotation)*(p-wybrana.position);
        float limit=(3f-margin)*K;
        q.x=Mathf.Clamp(q.x,-limit,limit);q.z=Mathf.Clamp(q.z,-limit,limit);
        return wybrana.position+wybrana.rotation*q;
    }
    public static Vector3 Krok(BraxGymPlayer player,Vector3 delta)
    {
        if(!aktywne||aktywne.gracz!=player)return delta;
        Vector3 start=player.transform.position;
        return aktywne.Wewnatrz(start+delta,.43f)-start;
    }
    public bool Trwa { get; private set; }

    Vector3 korzen, przod, prawo;                  // ramka Braxa na macie: przód = do Nyxy
    float dNyxy, zNyxy;                            // pozycja Nyxy w ramce Braxa (metry Areny)
    // Przejście między ułożeniami ma KONIEC w czasie (nie dogania celu w nieskończoność): tarcza stoi na miejscu,
    // zanim pięść / stopa do niej dojdzie.
    float przejscieOd, przejscieTrwa = .25f, dStart, zStart, przysiadStart;
    // One shield and both hands recoil together.
    readonly Cios[] wolane = new Cios[2];
    public const int LiczbaCiosow=4;
    readonly Cios[] campStrikes = new Cios[LiczbaCiosow];

    readonly System.Collections.Generic.Dictionary<string,Vector3> campStrikeDirection=new System.Collections.Generic.Dictionary<string,Vector3>();
    Vector3 previousStrikeLocal;
    bool previousStrikeValid;
    public bool DostepnyCios(int i)=>i>=0 && i<campStrikes.Length && campStrikes[i]!=null;
    int pokazuje = -1;              // który cios z wołania Nyxa wystawia (−1 = garda)
    Cios biezacy, oczekujacy,polecony; int krokBiezacy,probaBiezaca; bool trafil;
    float startCiosu;

    Transform[] rekaL, rekaP;                       // ramię, przedramię, dłoń
    Quaternion dlonL, dlonP;                        // układ dłoni w kości dłoni: +z = środek dłoni, +y = palce
    Quaternion obrotNyxy;
    Vector3 kotwicaNyxy;
    readonly System.Collections.Generic.Dictionary<string,Vector3> kontaktRuntime = new System.Collections.Generic.Dictionary<string,Vector3>();
    Transform[] nogaL, nogaP; Transform biodra;     // udo, podudzie, stopa — przysiad przy niskich tarczach
    readonly Vector3[] stopyNaMacie = new Vector3[2];
    int przenoszonaStopa = -1, ostatniaStopa = -1;
    float czasKroku;
    Vector3 poczatekKroku, koniecKroku;
    float przysiad;
    float nastepnyRaportTarczy;
    AudioSource dzwiek; AudioClip pac;



    void Awake()
    {
        dzwiek = gameObject.AddComponent<AudioSource>(); dzwiek.playOnAwake = false; dzwiek.spatialBlend = .6f; dzwiek.volume = .8f;
        dzwiek.minDistance = 3f; dzwiek.maxDistance = 25f; dzwiek.rolloffMode = AudioRolloffMode.Linear;
        pac = Klip();
        if(!tarczaJedna)tarczaJedna=UtworzTarcze();
        if(tarczaJedna)tarczaJedna.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        BraxMinigra.Rozpoczeta += Start_; BraxMinigra.Kombinacja += Kombinacja; BraxMinigra.Zakonczona += Koniec;
    }

    void OnDisable()
    {
        BraxMinigra.Rozpoczeta -= Start_; BraxMinigra.Kombinacja -= Kombinacja; BraxMinigra.Zakonczona -= Koniec;
        if (Trwa && BraxMinigra.TarczeTrwaja) BraxMinigra.Przerwij();
        Koniec(-1f);
    }

    // ---------------- przebieg ----------------
    void Start_(BraxMinigra.Rodzaj rodzaj, string tytul)
    {
        if (Trwa || rodzaj != BraxMinigra.Rodzaj.Tarcze || tytul == null || !tytul.Contains(stanowisko)) return;
        if(nyxa&&nyxa.walka&&nyxa.walka.liga)nyxa.walka.liga.PrzygotujPartneraDoInterakcji();
        if (!nyxa || !nyxa.Gotowa || nyxa.Przejeta || !brax || !brax.Gotowy || !gracz || !tarczaJedna) return;
        if(!WybierzMate(gracz.transform.position))return;
        powrot=gracz.transform.position;yawPowrotu=gracz.transform.eulerAngles.y+180f;
        korzen = Podloga(punktBraxa);
        przod = punktNyxy - punktBraxa; przod.y = 0f;
        if (przod.sqrMagnitude < 1e-4f) return;
        przod.Normalize(); prawo = Vector3.Cross(Vector3.up, przod);
        dNyxy = dStart = 1.13f; zNyxy = zStart = 0f; przysiadStart = 0f;
        przejscieOd = Time.time; recoil=0f;shieldInitialized=false;
        // Nyxa stoi barkami bardziej równolegle do Braxa niż w postawie bokserskiej (kierunek z danych, ramka Braxa)
        var patrzy = -przod; // Nyxa faces the actual 3D player, never the Arena screen axis.
        obrotNyxy = Quaternion.LookRotation(patrzy.normalized, Vector3.up);
        bool success=false;
        try
        {
        gracz.TravelTo(korzen, Quaternion.LookRotation(-przod).eulerAngles.y);
        brax.WrocDoSwobodnegoRuchu();
        if(!PrepareCampStrikes())
        {
            Debug.LogError("BRAX_CAMP_PADS no usable original strike clips");
            brax.WrocDoSwobodnegoRuchu();return;
        }
        brax.WrocDoSwobodnegoRuchu();
        kotwicaNyxy = PozycjaNyxy();
        if (!nyxa.Lapy(kotwicaNyxy, patrzy)) return;
        rekaL = Reka_("Left", out dlonL); rekaP = Reka_("Right", out dlonP);
        if (rekaL == null || rekaP == null) { nyxa.KoniecLap(); return; }
        nogaL = Noga("Left"); nogaP = Noga("Right"); biodra = nyxa.Kosc("mixamorigHips"); przysiad = 0f;
        if(!KalibrujPare())
        {
            nyxa.KoniecLap();tarczaJedna.gameObject.SetActive(false);
            brax.WrocDoSwobodnegoRuchu();Debug.LogError("BRAX_CAMP_PADS four-strike physical calibration failed");return;
        }
        przenoszonaStopa = ostatniaStopa = -1;
        if (nogaL != null && nogaP != null)
        {
            stopyNaMacie[0] = nogaL[2].position;
            stopyNaMacie[1] = nogaP[2].position;
        }
        Trwa = true; tarczaJedna.gameObject.SetActive(true);BraxMinigra.PodepnijTarcze(this); brax.BezPrzesuniecia = false;
        brax.DoGardy();gracz.UstawKamereTarcz(przod);
        pokazuje = -1; biezacy = oczekujacy = polecony = null;recoil=0f;
        aktywne=this;success=true;
        }
        finally
        {
            if(!success)
            {
                Trwa=false;nyxa.KoniecLap();tarczaJedna.gameObject.SetActive(false);
                brax.WrocDoSwobodnegoRuchu();gracz.TravelTo(powrot,yawPowrotu);
            }
        }
    }

    Transform[] Reka_(string s, out Quaternion ukladDloni)
    {
        ukladDloni = Quaternion.identity;
        var t = new[] { nyxa.Kosc("mixamorig" + s + "Arm"), nyxa.Kosc("mixamorig" + s + "ForeArm"), nyxa.Kosc("mixamorig" + s + "Hand") };
        var m1 = nyxa.Kosc("mixamorig" + s + "HandMiddle1"); var m3 = nyxa.Kosc("mixamorig" + s + "HandMiddle3");
        if (!t[0] || !t[1] || !t[2] || !m1 || !m3) return null;
        // Układ dłoni z kości palców (bez zgadywania osi kości): palce = nadgarstek → knykieć środkowego palca,
        // środek dłoni = strona, w którą zgina się palec (pięść w gardzie). Lokalnie w kości dłoni — stałe.
        var palce = t[2].InverseTransformPoint(m1.position).normalized;
        var zgiecie = t[2].InverseTransformPoint(m3.position) - t[2].InverseTransformPoint(m1.position);
        zgiecie -= palce * Vector3.Dot(zgiecie, palce);
        if (zgiecie.sqrMagnitude < 1e-10f) return null;
        ukladDloni = Quaternion.LookRotation(zgiecie.normalized, palce);
        return t;
    }

    Transform[] Noga(string s)
    {
        var t = new[] { nyxa.Kosc("mixamorig" + s + "UpLeg"), nyxa.Kosc("mixamorig" + s + "Leg"), nyxa.Kosc("mixamorig" + s + "Foot") };
        return t[0] && t[1] && t[2] ? t : null;
    }

    // Only named original clips. Missing left/right variants remain unavailable,
    // never substitute an uppercut or a high kick under a false label.
    // Owner 05.12: only four original clips, two hands and two legs.
    // Runtime checks use the actual bones; no mirrored or invented animations.
    static readonly string[][] ClipCandidates = {
        new[]{"LIGHT_PUNCH"},
        new[]{"DOUBLE_PUNCH"},
        new[]{"HEAVY_KICK"},
        new[]{"LIGHT_KICK"}
    };
    static readonly string[] StrikeBones={"LeftHand","RightHand","RightFoot","RightFoot"};
    Cios Wybierz(int typ)=>DostepnyCios(typ)?campStrikes[typ]:null;
    bool PrepareCampStrikes()
    {
        System.Array.Clear(campStrikes,0,campStrikes.Length);
        kontaktRuntime.Clear();campStrikeDirection.Clear();int ready=0;
        for(int i=0;i<campStrikes.Length;i++)
        {
            foreach(var id in ClipCandidates[i])
            {
                if(!brax.HasClip(id))continue;
                var clip=brax.postac.FindAction(id).clip;
                if(!clip||clip.length<.12f)continue;
                int count=Mathf.Max(2,Mathf.CeilToInt(clip.length*60f));
                bool leftPad=StrikeBones[i].StartsWith("Right",System.StringComparison.Ordinal);
                var c=new Cios {id="camp_"+i,typ=i,akcja=id,kosc=StrikeBones[i],klatkaKonca=count,czasKonca=clip.length,
                    lewa=new Reka {rola=leftPad?"cel":"garda"},prawa=new Reka {rola=leftPad?"garda":"cel"},
                    wgnLewa=leftPad,wgn=new Vector4(0f,-.11f,.04f,.025f)};
                if(!brax.ProbkaTarcz(c,0)||!PunktCiosu(c,out var first))continue;
                Vector3 p0=PunktWRamceBraxa(first);
                float best=0f;int peak=0;Vector3 hit=Vector3.zero;
                for(int f=1;f<=count;f++)
                {
                    if(!brax.ProbkaTarcz(c,f)||!PunktCiosu(c,out var world))continue;
                    Vector3 p=PunktWRamceBraxa(world);
                    if(i==3 && (p.y<.24f||p.y>.85f))continue;
                    if(i==2 && p.y<1.05f)continue;
                    if(i<2 && p.y<1.05f)continue;
                    if(p.z<.25f)continue;
                    float travel=p.z-p0.z;
                    if(travel>best){best=travel;peak=f;hit=p;}
                }
                if(peak==0||best<.12f)continue;
                c.klatka=peak;
                c.d=Mathf.Clamp(hit.z+.42f,.90f,1.80f);
                c.z=0f;c.przysiad=i==3?.26f:0f;c.kontakt=hit;
                // Keep the entire original clip, including its return phase.
                campStrikes[i]=c;kontaktRuntime[c.id]=hit;ready++;
                if(brax.ProbkaTarcz(c,Mathf.Max(0,peak-5))&&PunktCiosu(c,out var prior))
                {
                    Vector3 delta=hit-PunktWRamceBraxa(prior);
                    if(delta.sqrMagnitude>.0001f)campStrikeDirection[c.id]=delta.normalized;
                }
                Debug.Log("BRAX_CAMP_PADS slot="+i+" clip="+id+" bone="+c.kosc+" contact="+hit+" peak="+peak);
                break;
            }
            if(campStrikes[i]==null)Debug.LogWarning("BRAX_CAMP_PADS missing verified clip slot="+i);
        }
        return ready==LiczbaCiosow;
    }

    Vector3 PunktWRamceBraxa(Vector3 world)
    {
        Vector3 p=world-gracz.transform.position;
        return new Vector3(Vector3.Dot(p,prawo),p.y,Vector3.Dot(p,przod))/K;
    }

    // Fit each pose to the actual rigs and physical pad face before entering training.
    bool KalibrujPare()
    {
        bool all=true;
        foreach(var c in campStrikes)
        {
            wolane[0]=c;pokazuje=0;
            float best=float.PositiveInfinity,bestD=c.d,bestSquat=c.przysiad;
            for(int i=0;i<=18;i++)
            for(int j=0;j<(c.typ==3?4:1);j++)
            {
                c.d=.90f+i*.05f;c.przysiad=c.typ==3?.16f+j*.07f:0f;
                nyxa.UstawNaMacie(Podloga(korzen+przod*c.d*K),obrotNyxy);
                nyxa.OdswiezPozeTarcz();if(c.przysiad>0f)Przysiad(c.przysiad*K);
                shieldInitialized=false;
                UstawJednaTarcze(c,1f);
                Transform pad=tarczaJedna;
                Vector3 center=pad.position+K*pad.forward*ShieldFace;
                float score=(CelCiosu(c)-center).magnitude/K+.025f*c.przysiad;
                if(!TarczaUstawiona(c)||score>=best)continue;
                best=score;bestD=c.d;bestSquat=c.przysiad;
            }
            c.d=bestD;c.przysiad=bestSquat;
            if(float.IsPositiveInfinity(best))all=false;
            Debug.Log("BRAX_CAMP_PADS pose calibration slot="+c.typ+" separation="+bestD+" error="+best);
        }
        pokazuje=-1;wolane[0]=wolane[1]=null;shieldInitialized=false;
        dNyxy=dStart=(campStrikes[0].d+campStrikes[1].d)*.5f;
        kotwicaNyxy=PozycjaNyxy();nyxa.UstawNaMacie(kotwicaNyxy,obrotNyxy);nyxa.OdswiezPozeTarcz();
        UstawJednaTarcze(null,1f);
        return all&&gripOK;
    }

    void Kombinacja(int a, int b)
    {
        if (!Trwa) return;
        polecony=Wybierz(a);
        // A new three-second prompt may arrive during the previous clip's
        // recovery. Keep that shield steady until the original motion ends.
        if(biezacy!=null||oczekujacy!=null)return;
        wolane[0] = polecony; wolane[1] = null;
        Pokaz(0, .25f);
    }

    /// <summary>Zmiana ułożenia Nyxy (−1 = garda): przejście trwa „trwa” sekund i wtedy się kończy.</summary>
    void Pokaz(int ktory, float trwa)
    {
        pokazuje = ktory; przejscieOd = Time.time; przejscieTrwa = Mathf.Max(.06f, trwa);
        dStart = dNyxy; zStart = zNyxy; przysiadStart = przysiad;
        shieldFrom=shieldLocal; // Interpolate the common shield frame, not separate hands.
    }

    public bool GotowaDoCiosu(int krok) =>
        Trwa && gracz && !gracz.Paused && biezacy == null && oczekujacy == null && pokazuje == krok && krok>=0 && krok<wolane.Length && wolane[krok]!=null;

    // Informational readiness, not an input lock. Only actual contact scores.
    public bool TarczaWZasiegu(int krok) =>
        GotowaDoCiosu(krok) && TarczaUstawiona(wolane[krok]);

    public void Pomylka(int krok)
    {
        if (!GotowaDoCiosu(krok)) return;
        Dalej(krok);
        brax.DoGardy();
    }

    bool TarczaUstawiona(Cios c)
    {
        if(c==null||!tarczaJedna||!gripOK)return false;
        var pad=tarczaJedna;
        var v=CelCiosu(c)-pad.position;
        return Mathf.Abs(Vector3.Dot(v,pad.right)/K)<=ShieldHalfWidth-.025f &&
               Mathf.Abs(Vector3.Dot(v,pad.up)/K)<=ShieldHalfHeight-.025f &&
               Mathf.Abs(Vector3.Dot(v,pad.forward)/K-ShieldFace)<=.045f;
    }

    public bool Uderz(int krok) => krok>=0 && krok<wolane.Length && wolane[krok]!=null && Uderz(krok,wolane[krok].typ);

    public bool Uderz(int krok, int wybor)
    {
        if (!GotowaDoCiosu(krok)) return false;
        var c = Wybierz(wybor);
        if (c == null) return false;
        wolane[krok] = c;
        Pokaz(krok,.20f);
        oczekujacy=c; krokBiezacy=krok; trafil=false;
        probaBiezaca=BraxMinigra.ProbaTarcz;
        startCiosu=Time.time+.20f; previousStrikeValid=false;
        return true;
    }

    void UruchomOczekujacyCios()
    {
        if (oczekujacy == null || Time.time < startCiosu) return;
        var c=oczekujacy;
        oczekujacy=null;
        if (!brax.ZagrajTarcze(c))
        {
            Dalej(krokBiezacy);
            BraxMinigra.RozliczTarcze(this,false,probaBiezaca);
            return;
        }
        biezacy=c;
        previousStrikeValid=false;
    }

    void Dalej(int krok)
    {
        // Return to the current requested strike, including after a mistake.
        // The minigame clock alone selects the next prompt.
        wolane[0]=polecony;wolane[1]=null;
        Pokaz(polecony!=null?0:-1,.25f);
    }

    void RozliczCiosPoUstawieniuTarcz()
    {
        if (!Trwa || biezacy == null) return;
        bool trwaAkcja = brax.Akcja == biezacy.akcja;
        if (trwaAkcja && !trafil && KontaktZTarcza(biezacy))
        {
            trafil = true;
            Trafienie(biezacy);
            // Score at real contact, not after the recovery finishes. A late
            // callback from an older prompt cannot score a new prompt.
            BraxMinigra.RozliczTarcze(this, trafil,probaBiezaca);
        }
        if (trwaAkcja && brax.Klatka < biezacy.klatkaKonca) return; // movement remains free; only actual contact scores
        biezacy = null;
        Dalej(krokBiezacy);
        brax.DoGardy();
        if(!trafil)BraxMinigra.RozliczTarcze(this, trafil,probaBiezaca);
    }

    // Runtime proximity gate; the authored frame alone is not proof of contact.
    // Compare the striking bone to the actual pad face, in world metres.
    bool PunktCiosu(Cios c,out Vector3 punkt)
    {
        punkt=Vector3.zero;
        Transform kosc = null, druga = null;
        string nazwa = "mixamorig" + c.kosc;
        bool noga = c.kosc.EndsWith("Foot");
        string punktKontaktu = noga ? nazwa.Replace("Foot", "ToeBase") : nazwa + "Middle1";
        foreach (var t in brax.poza.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == nazwa) kosc = t;
            if (t.name == punktKontaktu) druga = t;
        }
        if (!kosc || !druga) return false;
        punkt = noga ? (kosc.position + druga.position) * .5f : druga.position;
        return true;
    }

    Vector3 CelCiosu(Cios c)
    {
        if(kontaktRuntime.TryGetValue(c.id,out var p))return korzen+(prawo*p.x+Vector3.up*p.y+przod*p.z)*K;
        return korzen+(prawo*c.kontakt.x+Vector3.up*c.kontakt.y+przod*c.kontakt.z)*K;
    }

    bool KontaktZTarcza(Cios c)
    {
        if(!PunktCiosu(c,out var point))return false;
        var pad=tarczaJedna;
        if(!pad||!gripOK)return false;
        Vector3 v=point-pad.position;
        Vector3 local=new Vector3(Vector3.Dot(v,pad.right),Vector3.Dot(v,pad.up),Vector3.Dot(v,pad.forward))/K;
        Vector3 previous=previousStrikeLocal;bool valid=previousStrikeValid;
        previousStrikeLocal=local;previousStrikeValid=true;
        if(!valid || brax.Klatka<c.klatka-4 || brax.Klatka>c.klatka+12)return false;
        // A real relative sweep must move towards the pad face, not away
        // from it or merely remain inside a generous hit window.
        if(previous.z-local.z<.001f)return false;
        for(int i=0;i<=12;i++)
        {
            Vector3 p=Vector3.Lerp(previous,local,i/12f);
            if(Mathf.Abs(p.x)<=ShieldHalfWidth && Mathf.Abs(p.y)<=ShieldHalfHeight &&
               Mathf.Abs(p.z-ShieldFace)<=.045f)return true;
        }
        return false;
    }

    void Trafienie(Cios c)
    {
        bool kop=c.kosc.EndsWith("Foot");
        recoil=kop?.055f:.035f;
        if(dzwiek&&pac){dzwiek.pitch=kop?.85f:1f;dzwiek.PlayOneShot(pac,kop?1f:.85f);}
    }

    void Koniec(float wynik)
    {
        if (!Trwa) return;
        Trwa = false;
        if(aktywne==this)aktywne=null;
        if (gracz) gracz.WylaczKamereTarcz();
        biezacy = oczekujacy = polecony = null; pokazuje = -1;
        if (brax) { brax.BezPrzesuniecia = false; brax.WrocDoSwobodnegoRuchu(); }
        if (nyxa) nyxa.KoniecLap();
        if(tarczaJedna)tarczaJedna.gameObject.SetActive(false);
    }

    // ---------------- ręce Nyxy i tarcze (po pozie Areny Nyxy) ----------------
    Vector3 PozycjaNyxy() => Podloga(korzen + (prawo * zNyxy + przod * dNyxy) * K);

    void LateUpdate()
    {
        if (!Trwa) return;
        if (!nyxa || !nyxa.NaLapach || !brax || !gracz) { BraxMinigra.Przerwij(); return; }
        if (gracz.Paused)
        {
            przejscieOd += Time.deltaTime;
            startCiosu += Time.deltaTime;
            nastepnyRaportTarczy += Time.deltaTime;
            return;
        }
        float dt = Time.deltaTime, f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - przejscieOd) / przejscieTrwa));
        var c = pokazuje >= 0 ? wolane[pokazuje] : null;
        // krok bliżej / dalej i w bok pod cios (hak: bokiem do pięści, kopnięcie niskie: z boku toru nogi), potem z powrotem
        dNyxy = Mathf.Lerp(dStart, c != null ? c.d : 1.13f, f);
        zNyxy = 0f;
        // The real player is the coordinate origin. Apply the calibrated
        // lateral and forward offsets once, never infer Brax's facing from Nyxa.
        korzen = gracz.transform.position;
        przod = Vector3.ProjectOnPlane(gracz.transform.forward,Vector3.up).normalized;
        prawo = Vector3.Cross(Vector3.up,przod);
        // Follow Brax in world space and recover a frontal pad position when he turns.
        // Keep the approach zone: a step forward alone must not make Nyxa retreat.
        Vector3 radial=Vector3.ProjectOnPlane(kotwicaNyxy-korzen,Vector3.up);
        float actual=radial.magnitude;
        Vector3 dir=actual>.001f?radial/actual:przod;
        float nominal=Mathf.Max(.72f,dNyxy)*K;
        float targetDistance=actual;
        // Recover the measured stance distance, not just an arbitrary approach zone.
        if(Mathf.Abs(actual-nominal)>.045f*K)targetDistance=nominal;
        // Turn around Brax along a bounded arc, never take a shortcut through him.
        // Inside the approach zone no radial retreat is needed; only alignment changes.
        float angle=Vector3.SignedAngle(dir,przod,Vector3.up);
        float turn=Mathf.Clamp(angle,-120f*Mathf.Max(0f,dt),120f*Mathf.Max(0f,dt));
        if(Mathf.Abs(angle)>5f)dir=Quaternion.AngleAxis(turn,Vector3.up)*dir;
        float step=2.0f*K*Mathf.Max(0f,dt);
        Vector3 celKroku=Wewnatrz(korzen+dir*targetDistance,.38f);
        Vector3 krok=Vector3.MoveTowards(kotwicaNyxy,new Vector3(celKroku.x,kotwicaNyxy.y,celKroku.z),step);
        // Sweep the existing NPC body against scenery (not Brax's layer).
        // A blocked step leaves Nyxa in a safe position rather than teleporting.
        krok=Podloga(krok);
        Vector3 od=kotwicaNyxy, delta=krok-od;
        Vector3 horizontal=Vector3.ProjectOnPlane(delta,Vector3.up);
        float radius=.29f*K;
        if(horizontal.sqrMagnitude>.000001f)
        {
            Vector3 low=od+Vector3.up*(radius+.03f*K);
            Vector3 high=od+Vector3.up*(1.78f*K-radius);
            if(Physics.CapsuleCast(low,high,radius,horizontal.normalized,out var przeszkoda,horizontal.magnitude,~((1<<8)|(1<<29)),QueryTriggerInteraction.Ignore))
                krok=Podloga(od+horizontal.normalized*Mathf.Max(0f,przeszkoda.distance-.025f*K));
        }
        // A blocked destination is not locomotion. Animate footsteps only for actual displacement.
        nyxa.KroczyZTarczami = Vector3.ProjectOnPlane(krok-kotwicaNyxy,Vector3.up).sqrMagnitude > .000001f;
        kotwicaNyxy = krok;
        // Face the real player after the collision-limited following step.
        Vector3 doBraxa=Vector3.ProjectOnPlane(korzen-kotwicaNyxy,Vector3.up);
        if(doBraxa.sqrMagnitude>.001f) obrotNyxy=Quaternion.LookRotation(doBraxa,Vector3.up);
        Quaternion docelowyObrot=obrotNyxy;
        nyxa.UstawNaMacie(kotwicaNyxy, Quaternion.RotateTowards(nyxa.transform.rotation,docelowyObrot,720f*dt));
        nyxa.PozaNaLapach(dt);
        gracz.AktualizujCelKameryTarcz(kotwicaNyxy);
        przysiad = Mathf.Lerp(przysiadStart, c != null ? c.przysiad : 0f, f);
        if (przysiad > .002f) Przysiad(Mathf.Min(przysiad, .37f) * K);
        KrokiNaMacie(dt, kotwicaNyxy - od);
        recoil=Mathf.MoveTowards(recoil,0f,dt*.35f);
        UstawJednaTarcze(c,f);
        if(!gripOK)
        {
            // Do not display a floating shield or score a hit with an invalid grip.
            Debug.LogError("BRAX_CAMP_PADS shared shield grip lost");
            BraxMinigra.Przerwij();BraxSport.Pokaz("TARCZA · UTRACONY CHWYT",2f);return;
        }
        UruchomOczekujacyCios();
        RozliczCiosPoUstawieniuTarcz();
        if (pokazuje >= 0 && biezacy == null && Time.time > przejscieOd + przejscieTrwa + 1.5f &&
            !nyxa.KroczyZTarczami && Quaternion.Angle(nyxa.transform.rotation,obrotNyxy)<2f && !TarczaUstawiona(wolane[pokazuje]))
        {
            if(Time.time>=nastepnyRaportTarczy)
            {
                nastepnyRaportTarczy=Time.time+2f;
                Debug.LogWarning("BRAXHORN_OBOZ_TARCZE poza nie osiagnela celu " + wolane[pokazuje]?.id);
                BraxSport.Pokaz("USTAW SIĘ NAPRZECIW TARCZY",1.2f);
            }
        }
    }

    // A holder faces the striker while stepping forward, backward or across the mat.
    // Keep the support foot in world space and move only the other foot into the new stance.
    void KrokiNaMacie(float dt, Vector3 przesuniecie)
    {
        if (nogaL == null || nogaP == null || dt <= 0f) return;
        const float czas = .17f;
        Vector3 l = nogaL[2].position, r = nogaP[2].position;
        if (przenoszonaStopa < 0)
        {
            float dl = Vector3.Distance(l, stopyNaMacie[0]), dr = Vector3.Distance(r, stopyNaMacie[1]);
            int stopa = ostatniaStopa < 0 ? (dl >= dr ? 0 : 1) : 1 - ostatniaStopa;
            float prog = nyxa.KroczyZTarczami ? .085f * K : .025f * K;
            if ((stopa == 0 ? dl : dr) < prog) stopa = 1 - stopa;
            if ((stopa == 0 ? dl : dr) >= prog)
            {
                przenoszonaStopa = stopa;
                poczatekKroku = stopyNaMacie[stopa];
                Vector3 wyprzedzenie = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(przesuniecie,Vector3.up) / dt * czas, .20f * K);
                koniecKroku = (stopa == 0 ? l : r) + wyprzedzenie;
                czasKroku = 0f;
            }
        }
        if (przenoszonaStopa >= 0)
        {
            czasKroku = Mathf.Min(czasKroku + dt, czas);
            float f = czasKroku / czas;
            stopyNaMacie[przenoszonaStopa] = Vector3.Lerp(poczatekKroku, koniecKroku, Mathf.SmoothStep(0f,1f,f))
                + Vector3.up * (.055f * K * Mathf.Sin(Mathf.PI * f));
            if (czasKroku >= czas) { ostatniaStopa = przenoszonaStopa; przenoszonaStopa = -1; }
        }
        for (int i = 0; i < 2; i++)
        {
            var noga = i == 0 ? nogaL : nogaP;
            if ((noga[2].position - stopyNaMacie[i]).sqrMagnitude < .000001f) continue;
            var obrot = noga[2].rotation;
            IK(noga[0], noga[1], noga[2], stopyNaMacie[i], noga[1].position + nyxa.transform.forward * .5f * K);
            noga[2].rotation = obrot;
        }
    }

    void Przysiad(float h)
    {
        if (!biodra || nogaL == null || nogaP == null) return;
        Vector3 sL = nogaL[2].position, sP = nogaP[2].position; Quaternion rL = nogaL[2].rotation, rP = nogaP[2].rotation;
        biodra.position -= Vector3.up * h;
        var przodN = nyxa.transform.forward;
        IK(nogaL[0], nogaL[1], nogaL[2], sL, nogaL[1].position + przodN * .5f * K); nogaL[2].rotation = rL;
        IK(nogaP[0], nogaP[1], nogaP[2], sP, nogaP[1].position + przodN * .5f * K); nogaP[2].rotation = rP;
    }

    // Reuse the existing red model, leaving the rack originals unchanged.
    Transform UtworzTarcze()
    {
        if(!tarczaL)return null;
        // Reuse the owner's original red Thai-pad model, including its mesh,
        // UVs, PBR leather and black backing. Never regenerate the cushion.
        Material originalHandle=null;bool originalRed=false;
        foreach(var renderer in tarczaL.GetComponentsInChildren<Renderer>(true))
        foreach(var material in renderer.sharedMaterials)
        {
            if(!material)continue;
            if(material.name.Contains("skora_czerwona"))originalRed=true;
            if(material.name.Contains("stal_czarna"))originalHandle=material;
        }
        if(!originalRed||!originalHandle)
        {
            Debug.LogError("BRAX_CAMP_PADS original red pad or handle material missing");
            return null;
        }
        var root=new GameObject("NYXA · oryginalna czerwona tarcza").transform;
        root.SetParent(transform,false);
        root.localScale=Vector3.one;
        // Original pad dimensions are 21 x 40 cm. Only the previously agreed
        // width and height are adjusted for two hands; thickness is unchanged.
        var model=Instantiate(tarczaL.gameObject,root,false).transform;
        model.name="Oryginalny model czerwonej tarczy";
        model.localRotation=Quaternion.identity;
        model.localScale=new Vector3(2f*ShieldHalfWidth/.21f,2f*ShieldHalfHeight/.40f,1f);
        model.localPosition=Vector3.up*(.11f*K*model.localScale.y);
        foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            bool oldHandle=false;
            foreach(var material in renderer.sharedMaterials)
                if(material&&material.name.Contains("stal_czarna"))oldHandle=true;
            // Hide only the copied single-hand metal handle. Leave rack
            // originals, red leather, backing and all their materials intact.
            if(oldHandle)renderer.enabled=false;
        }
        foreach(var col in model.GetComponentsInChildren<Collider>(true))col.enabled=false;
        for(int sign=-1;sign<=1;sign+=2)
        {
            float x=sign*GripX;
            DodajUchwyt(root,originalHandle,new Vector3(x,-.067f,GripZ),new Vector3(x,.067f,GripZ),.014f);
            for(int y=-1;y<=1;y+=2)DodajUchwyt(root,originalHandle,new Vector3(x,y*.067f,GripZ),new Vector3(x,y*.067f,.04f),.012f);
        }
        return root;
    }

    static void DodajUchwyt(Transform root,Material mat,Vector3 a,Vector3 b,float radius)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name="Uchwyt oburącz";go.transform.SetParent(root,false);
        go.transform.localPosition=(a+b)*(.5f*K);
        go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        go.transform.localScale=new Vector3(radius*2f,(b-a).magnitude*.5f,radius*2f)*K;
        go.GetComponent<Renderer>().sharedMaterial=mat;
        var col=go.GetComponent<Collider>();if(col){col.enabled=false;Destroy(col);}
    }

    void UstawJednaTarcze(Cios c,float f)
    {
        var t=nyxa.transform;
        var shoulder=(rekaL[0].position+rekaP[0].position)*.5f;
        float shoulderY=(shoulder.y-t.position.y)/K;
        Vector3 target=new Vector3(0,shoulderY-.22f,.34f);
        if(c!=null)
        {
            // Strike point may be above/below shield centre, keeping both hands reachable.
            float y=c.kontakt.y+(c.typ==3?.18f:-.08f);
            target=new Vector3(-c.kontakt.x*.50f,Mathf.Clamp(y,shoulderY-.49f,shoulderY+.12f),c.d-c.kontakt.z-ShieldFace);
        }
        target.z=Mathf.Clamp(target.z,.19f,.56f);
        if(!shieldInitialized){shieldFrom=target;shieldLocal=target;shieldInitialized=true;}
        shieldLocal=Vector3.Lerp(shieldFrom,target,f);
        Vector3 pos=t.position+K*(t.right*shieldLocal.x+Vector3.up*shieldLocal.y+t.forward*(shieldLocal.z-recoil));
        tarczaJedna.SetPositionAndRotation(pos,Quaternion.LookRotation(t.forward,Vector3.up));
        bool l=Uchwyt(rekaL,dlonL,-1);
        bool r=Uchwyt(rekaP,dlonP,1);
        gripOK=l&&r;
    }

    bool Uchwyt(Transform[] arm,Quaternion handFrame,int sign)
    {
        var pad=tarczaJedna;
        var knuckle=nyxa.Kosc(sign<0?"mixamorigLeftHandMiddle1":"mixamorigRightHandMiddle1");
        if(!knuckle)return false;
        Vector3 grip=pad.position+K*(pad.right*(sign*GripX)+pad.forward*GripZ);
        // Fingers point up along the vertical handle, palm towards shield centre.
        Quaternion handRotation=Quaternion.LookRotation(-sign*pad.right,pad.up)*Quaternion.Inverse(handFrame);
        Vector3 localKnuckle=arm[2].InverseTransformPoint(knuckle.position);
        Vector3 wrist=grip-handRotation*Vector3.Scale(localKnuckle,arm[2].lossyScale);
        Vector3 shoulder=arm[0].position;
        float upper=Vector3.Distance(arm[0].position,arm[1].position),lower=Vector3.Distance(arm[1].position,arm[2].position);
        float reach=upper+lower,d=Vector3.Distance(shoulder,wrist);
        if(d>reach*.96f||d<Mathf.Abs(upper-lower)+.015f*K)return false;
        Vector3 elbow=shoulder+pad.right*(sign*.18f*K)-Vector3.up*(upper*.75f)+pad.forward*(upper*.22f);
        Quaternion a=arm[0].localRotation,b=arm[1].localRotation,h=arm[2].localRotation;
        IKZawias(arm[0],arm[1],arm[2],wrist,elbow);
        arm[2].rotation=handRotation;
        if(Quaternion.Angle(a,arm[0].localRotation)>85f||Quaternion.Angle(b,arm[1].localRotation)>110f)
        {
            arm[0].localRotation=a;arm[1].localRotation=b;arm[2].localRotation=h;return false;
        }
        return Vector3.Distance(knuckle.position,grip)<=.025f*K;
    }

    /// <summary>IK ręki z zawiasem łokcia (jak arena_rig.ik_zawias w generatorze): ramię celuje w łokieć i skręca się
    /// wokół własnej osi tak, żeby oś zgięcia łokcia z pozy animacji została osią zgięcia nowej pozy — łokieć zgina
    /// się jak łokieć, nie w bok; przedramię obraca się już tylko w tej płaszczyźnie.</summary>
    static void IKZawias(Transform a, Transform b, Transform c, Vector3 cel, Vector3 lokiec)
    {
        Vector3 A = a.position, B = b.position, C = c.position;
        float la = Vector3.Distance(A, B), lb = Vector3.Distance(B, C);
        var osStara = Vector3.Cross(B - A, C - B);
        var doCelu = cel - A; float d = Mathf.Clamp(doCelu.magnitude, Mathf.Abs(la - lb) + 1e-4f, (la + lb) * .999f);
        var kier = doCelu.sqrMagnitude>1e-8f?doCelu.normalized:(C-A).normalized;
        if(kier.sqrMagnitude<1e-8f || la<.001f || lb<.001f)return;
        var bok = (lokiec - A) - kier * Vector3.Dot(lokiec - A, kier);
        if (bok.sqrMagnitude < 1e-8f) bok = Vector3.Cross(kier, Vector3.right);
        bok.Normalize();
        float x = (la * la - lb * lb + d * d) / (2f * d), h = Mathf.Sqrt(Mathf.Max(la * la - x * x, 0f));
        Vector3 B2 = A + kier * x + bok * h, C2 = A + kier * d;
        var r1 = Quaternion.FromToRotation(B - A, B2 - A);
        a.rotation = r1 * a.rotation;
        var osNowa = Vector3.Cross(B2 - A, C2 - B2);
        if (osStara.sqrMagnitude > 1e-10f && osNowa.sqrMagnitude > 1e-10f)
        {
            var os = (B2 - A).normalized;
            float skret = Vector3.SignedAngle(Vector3.ProjectOnPlane(r1 * osStara, os), Vector3.ProjectOnPlane(osNowa, os), os);
            a.rotation = Quaternion.AngleAxis(skret, os) * a.rotation;
        }
        b.rotation = Quaternion.FromToRotation(c.position - b.position, C2 - b.position) * b.rotation;
    }

    /// <summary>Dwukostkowe IK nóg przy przysiadzie (jak BraxObozLina): udo celuje w kolano, podudzie w stopę.</summary>
    internal static void IK(Transform a, Transform b, Transform c, Vector3 cel, Vector3 biegun)
    {
        float la = Vector3.Distance(a.position, b.position), lb = Vector3.Distance(b.position, c.position);
        var doCelu = cel - a.position; float d = Mathf.Clamp(doCelu.magnitude, Mathf.Abs(la - lb) + 1e-3f, la + lb - 1e-3f);
        var kier = doCelu.normalized;
        var bok = (biegun - a.position) - kier * Vector3.Dot(biegun - a.position, kier);
        if (bok.sqrMagnitude < 1e-6f) bok = Vector3.Cross(kier, Vector3.right);
        bok.Normalize();
        float cosA = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
        var lokiec = a.position + kier * (cosA * la) + bok * (Mathf.Sqrt(1f - cosA * cosA) * la);
        a.rotation = Quaternion.FromToRotation(b.position - a.position, lokiec - a.position) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + kier * d - b.position) * b.rotation;
    }

    // „Pac” w skórzaną tarczę na piance: krótki jasny szum (skóra) + niski ton (pianka), bez plików.
    static AudioClip Klip()
    {
        const int rate = 22050; var d = new float[rate / 5]; var r = new System.Random(36); float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / rate;
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * .45f;
            float skora = lp * Mathf.Exp(-t * 90f) * 2.2f;
            float pianka = Mathf.Sin(2f * Mathf.PI * (115f - 160f * t) * t) * Mathf.Exp(-t * 30f);
            d[i] = Mathf.Clamp((skora + pianka) * .75f, -1f, 1f);
        }
        var c = AudioClip.Create("Tarcza: uderzenie w skórę", d.Length, 1, rate, false); c.SetData(d, 0); return c;
    }

    static Vector3 Podloga(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 3f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore)) return hit.point;
        return p;
    }
}

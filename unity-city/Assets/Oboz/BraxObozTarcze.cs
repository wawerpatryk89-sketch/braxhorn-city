using UnityEngine;
using Cios = BraxObozTarczeDane.Cios;
using Reka = BraxObozTarczeDane.Reka;

/// <summary>
/// OBÓZ — TRENING NA TARCZACH TAJSKICH (właściciel 1.12, 21:22: „tarcze … ze skóry, gąbki … żeby było funkcjonalne,
/// można było to złapać”; 21:36: „jeden trzyma tarczę i potem jest akcja i drugiemu dobierasz dwa ciosy, czy tam rękami
/// i nogami … albo nogi, albo górna tarcza, albo dolna tarcza … musi wszystko dobrze być skonstruowane”).
/// Stanowisko „TARCZE I ŁAPY Z TRENEREM” na placu zadań, minigra BraxMinigra.Rodzaj.Tarcze:
///  • start: Nyxa zdejmuje ze stojaka dwie tarcze tajskie (ruchome grupy z generatora: uchwyt = punkt chwytu dłoni,
///    +y wzdłuż przedramienia, +z = przód) i staje naprzeciw Braxa; Brax staje na macie przodem do niej;
///  • Nyxa wystawia tarczę kolejno pod dwa ciosy, potem wraca do gardy.
/// • Gracz uruchamia przygotowany cios, gdy Nyxa ustawi tarczę. Trafienie liczy się w klatce kontaktu.
///  • ułożenie rąk Nyxy (nadgarstek, łokieć, przód tarczy) policzone z kości Braxa w klatce trafienia i z zasięgu jej
///    ramion (BraxObozTarczeDane, wygenerowane z eksportu Areny) i sprawdzone na naturalność (właściciel 22:35:
///    „deformacje”, „brak ręki”): łokieć zgina się w swojej osi (ramię skręca się wokół własnej osi, nie łokieć
///    w bok), ręka poza tułowiem i głową, nie złożona; tarcza leży na grzbiecie przedramienia, dłoń na uchwycie
///    środkiem do Nyxy — skręt bierze nadgarstek schowany za tarczą, przedramię zostaje bez skrętu;
///  • koniec minigry: tarcze wracają na haki, Nyxa na swoje miejsce przy ringu.
/// </summary>
[DefaultExecutionOrder(200)]
public sealed class BraxObozTarcze : MonoBehaviour
{
    const float K = BraxObozZawodnik.K;
    public BraxObozNyxa nyxa;
    public BraxObozZawodnik brax;
    public BraxGymPlayer gracz;
    public Transform tarczaL, tarczaP;             // tarcze tajskie ze stojaka (w lewej / prawej ręce Nyxy)
    public Transform lapaL, lapaP;                 // łapy bokserskie (zostają na stojaku — trening z trenerem)
    public Vector3 punktNyxy, punktBraxa;          // miejsca na macie (świat)
    public string stanowisko = "TARCZE";
    public bool Trwa { get; private set; }

    Vector3 domL, domP; Quaternion obrotL, obrotP;
    Vector3 korzen, przod, prawo;                  // ramka Braxa na macie: przód = do Nyxy
    float dNyxy, zNyxy;                            // pozycja Nyxy w ramce Braxa (metry Areny)
    // Przejście między ułożeniami ma KONIEC w czasie (nie dogania celu w nieskończoność): tarcza stoi na miejscu,
    // zanim pięść / stopa do niej dojdzie.
    float przejscieOd, przejscieTrwa = .25f, dStart, zStart, przysiadStart;
    float ugL, ugP;                                // ugięcie tarczy pod ciosem (metry Areny) — tarcza ustępuje razem z ręką
    BraxObozWgniecenieTarczy wgniecenie; bool wgniecenieLewa;   // dołek w poduszce pod ostatnim ciosem
    readonly Cios[] wolane = new Cios[2];
    public const int LiczbaCiosow=4;
    readonly Cios[] campStrikes = new Cios[LiczbaCiosow];
    readonly Reka guardL=new Reka {rola="garda"}, guardR=new Reka {rola="garda"};
    readonly System.Collections.Generic.Dictionary<string,Vector3> campStrikeDirection=new System.Collections.Generic.Dictionary<string,Vector3>();
    Vector3 previousStrikeLocal;
    bool previousStrikeValid;
    public bool DostepnyCios(int i)=>i>=0 && i<campStrikes.Length && campStrikes[i]!=null;
    int pokazuje = -1;              // który cios z wołania Nyxa wystawia (−1 = garda)
    Cios biezacy, oczekujacy; int krokBiezacy; bool trafil;
    float startCiosu;
    float odskokL, odskokP;
    readonly Stan stanL = new Stan(), stanP = new Stan();
    Transform[] rekaL, rekaP;                       // ramię, przedramię, dłoń
    Quaternion dlonL, dlonP;                        // układ dłoni w kości dłoni: +z = środek dłoni, +y = palce
    Quaternion obrotNyxy;
    Vector3 kotwicaNyxy;
    readonly System.Collections.Generic.Dictionary<string,Vector3> kontaktRuntime = new System.Collections.Generic.Dictionary<string,Vector3>();
    Transform[] nogaL, nogaP; Transform biodra;     // udo, podudzie, stopa — przysiad przy niskich tarczach
    float przysiad;
    float nastepnyRaportTarczy;
    AudioSource dzwiek; AudioClip pac;

    sealed class Stan { public Vector3 nadgarstek, lokiec, U, N, nadgarstek0, lokiec0, U0, N0; public Reka cel; public bool jest; }

    void Awake()
    {
        if (tarczaL) { domL = tarczaL.position; obrotL = tarczaL.rotation; }
        if (tarczaP) { domP = tarczaP.position; obrotP = tarczaP.rotation; }
        dzwiek = gameObject.AddComponent<AudioSource>(); dzwiek.playOnAwake = false; dzwiek.spatialBlend = .6f; dzwiek.volume = .8f;
        dzwiek.minDistance = 3f; dzwiek.maxDistance = 25f; dzwiek.rolloffMode = AudioRolloffMode.Linear;
        pac = Klip();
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
        if (!nyxa || !brax || !brax.Gotowy || !gracz || !tarczaL || !tarczaP) return;
        korzen = Podloga(punktBraxa);
        przod = punktNyxy - punktBraxa; przod.y = 0f;
        if (przod.sqrMagnitude < 1e-4f) return;
        przod.Normalize(); prawo = Vector3.Cross(Vector3.up, przod);
        dNyxy = dStart = 1.13f; zNyxy = zStart = 0f; przysiadStart = 0f;
        przejscieOd = Time.time; ugL = ugP = 0f;
        // Nyxa stoi barkami bardziej równolegle do Braxa niż w postawie bokserskiej (kierunek z danych, ramka Braxa)
        var patrzy = -przod; // Nyxa faces the actual 3D player, never the Arena screen axis.
        obrotNyxy = Quaternion.LookRotation(patrzy.normalized, Vector3.up);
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
            nyxa.KoniecLap();tarczaL.SetPositionAndRotation(domL,obrotL);tarczaP.SetPositionAndRotation(domP,obrotP);
            brax.WrocDoSwobodnegoRuchu();Debug.LogError("BRAX_CAMP_PADS four-strike physical calibration failed");return;
        }
        Trwa = true; BraxMinigra.PodepnijTarcze(this); brax.BezPrzesuniecia = false;
        brax.DoGardy();gracz.UstawKamereTarcz(przod);
        pokazuje = -1; biezacy = oczekujacy = null; odskokL = odskokP = 0f; stanL.jest = stanP.jest = false; stanL.cel = stanP.cel = null;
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
                stanL.jest=stanP.jest=false;stanL.cel=stanP.cel=null;
                Trzymaj(rekaL,dlonL,stanL,c.lewa,tarczaL,0f,1f);
                Trzymaj(rekaP,dlonP,stanP,c.prawa,tarczaP,0f,1f);
                Transform pad=c.lewa.rola=="cel"?tarczaL:tarczaP;
                Vector3 center=pad.position+K*(pad.forward*BraxObozTarczeDane.PrzodTarczy-pad.up*BraxObozTarczeDane.SrodekPoduszki);
                float score=(CelCiosu(c)-center).magnitude/K+.025f*c.przysiad;
                if(!TarczaUstawiona(c)||score>=best)continue;
                best=score;bestD=c.d;bestSquat=c.przysiad;
            }
            c.d=bestD;c.przysiad=bestSquat;
            if(float.IsPositiveInfinity(best))all=false;
            Debug.Log("BRAX_CAMP_PADS pose calibration slot="+c.typ+" separation="+bestD+" error="+best);
        }
        pokazuje=-1;wolane[0]=wolane[1]=null;stanL.jest=stanP.jest=false;stanL.cel=stanP.cel=null;
        dNyxy=dStart=(campStrikes[0].d+campStrikes[1].d)*.5f;
        kotwicaNyxy=PozycjaNyxy();nyxa.UstawNaMacie(kotwicaNyxy,obrotNyxy);nyxa.OdswiezPozeTarcz();
        Trzymaj(rekaL,dlonL,stanL,guardL,tarczaL,0f,1f);Trzymaj(rekaP,dlonP,stanP,guardR,tarczaP,0f,1f);
        return all;
    }

    void Kombinacja(int a, int b)
    {
        if (!Trwa) return;
        wolane[0] = Wybierz(a); wolane[1] = Wybierz(b);
        Pokaz(0, .25f);                                                  // Nyxa zna wołanie — od razu tarcza pod pierwszy cios
    }

    /// <summary>Zmiana ułożenia Nyxy (−1 = garda): przejście trwa „trwa” sekund i wtedy się kończy.</summary>
    void Pokaz(int ktory, float trwa)
    {
        pokazuje = ktory; przejscieOd = Time.time; przejscieTrwa = Mathf.Max(.06f, trwa);
        dStart = dNyxy; zStart = zNyxy; przysiadStart = przysiad;
        stanL.cel = stanP.cel = null;                                    // ręce zapamiętają bieżące ułożenie jako początek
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
        if (c == null) return false;
        var pad = c.lewa.rola == "cel" ? tarczaL : tarczaP;
        if (!pad) return false;
        var cel = CelCiosu(c);
        var v = cel - pad.position;
        // Use calibrated strike point on actual pad face, not a virtual target.
        return Mathf.Abs(Vector3.Dot(v, pad.right) / K) <= .105f &&
               Mathf.Abs(Vector3.Dot(v, pad.up) / K + BraxObozTarczeDane.SrodekPoduszki) <= .20f &&
               Mathf.Abs(Vector3.Dot(v, pad.forward) / K - BraxObozTarczeDane.PrzodTarczy) <= .045f;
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
            BraxMinigra.RozliczTarcze(this,false);
            return;
        }
        biezacy=c;
        previousStrikeValid=false;
    }

    void Dalej(int krok)
    {
        // Drugie ułożenie musi stać, zanim drugi cios dojdzie: przejście kończy się w połowie czasu do jego trafienia.
        if (krok == 0 && pokazuje == 0) Pokaz(1, wolane[1] != null ? Mathf.Clamp(.5f * wolane[1].klatka / 60f, .08f, .25f) : .25f);
        else if (krok == 1 && pokazuje == 1) Pokaz(-1, .3f);
    }

    void RozliczCiosPoUstawieniuTarcz()
    {
        if (!Trwa || biezacy == null) return;
        bool trwaAkcja = brax.Akcja == biezacy.akcja;
        if (trwaAkcja && !trafil && KontaktZTarcza(biezacy))
        {
            trafil = true;
            Trafienie(biezacy);
        }
        if (trwaAkcja && brax.Klatka < biezacy.klatkaKonca) return; // movement remains free; only actual contact scores
        biezacy = null;
        Dalej(krokBiezacy);
        brax.DoGardy();
        BraxMinigra.RozliczTarcze(this, trafil);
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
        var pad=c.lewa.rola=="cel"?tarczaL:tarczaP;
        if(!pad)return false;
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
            if(Mathf.Abs(p.x)<=.17f && Mathf.Abs(p.y+BraxObozTarczeDane.SrodekPoduszki)<=.26f &&
               Mathf.Abs(p.z-BraxObozTarczeDane.PrzodTarczy)<=.075f)return true;
        }
        return false;
    }

    void Trafienie(Cios c)
    {
        // tarcza „cel” odskakuje (przy kopnięciu górnym obie — trzymane razem)
        bool lewaCel = c.lewa.rola == "cel" || c.lewa.rola == "para", prawaCel = c.prawa.rola == "cel" || c.prawa.rola == "para";
        bool kop = c.kosc.EndsWith("Foot");
        float sila = kop ? 1.6f : 1f;
        if (lewaCel) {odskokL=sila;ugL=.035f*sila;} if (prawaCel) {odskokP=sila;ugP=.035f*sila;}
        // skóra poduszki ugina się pod pięścią / stopą i odbija; tarcza o tyle samo wychodzi ciosowi naprzeciw (LateUpdate)
        if (c.wgn.w > 0f)
        {
            wgniecenie = BraxObozWgniecenieTarczy.Dla(c.wgnLewa ? tarczaL : tarczaP); wgniecenieLewa = c.wgnLewa;
            // Dane są w osiach generatora (x = U × N w układzie prawoskrętnym); ramki (prawo, góra, przód) w Unity są
            // lewoskrętne, więc „w prawo” uchwytu tarczy ma tu przeciwny znak.
            if (wgniecenie) wgniecenie.Uderz(new Vector2(-c.wgn.x, c.wgn.y), c.wgn.z, BraxObozTarczeDane.WgnSigma, c.wgn.w);
        }
        if (dzwiek && pac) { dzwiek.pitch = kop ? .85f : 1f + Random.Range(-.05f, .05f); dzwiek.PlayOneShot(pac, kop ? 1f : .85f); }
    }

    void Koniec(float wynik)
    {
        if (!Trwa) return;
        Trwa = false;
        if (gracz) gracz.WylaczKamereTarcz();
        biezacy = oczekujacy = null; pokazuje = -1;
        if (brax) { brax.BezPrzesuniecia = false; brax.WrocDoSwobodnegoRuchu(); }
        if (nyxa) nyxa.KoniecLap();
        if (tarczaL) { tarczaL.position = domL; tarczaL.rotation = obrotL; }
        if (tarczaP) { tarczaP.position = domP; tarczaP.rotation = obrotP; }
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
        Vector3 celKroku=korzen+dir*targetDistance;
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
        gracz.AktualizujCelKameryTarcz(kotwicaNyxy);
        odskokL = Mathf.MoveTowards(odskokL, 0f, dt * 7f); odskokP = Mathf.MoveTowards(odskokP, 0f, dt * 7f);
        // niska tarcza (hak na korpus, kopnięcie dół): Nyxa ugina nogi — biodra niżej, stopy zostają na macie
        przysiad = Mathf.Lerp(przysiadStart, c != null ? c.przysiad : 0f, f);
        if (przysiad > .002f) Przysiad(Mathf.Min(przysiad, .37f) * K);
        // Camp recoil is bounded and generated only after real contact.
        ugL=Mathf.MoveTowards(ugL,0f,dt*.6f);
        ugP=Mathf.MoveTowards(ugP,0f,dt*.6f);
        // Dołek w poduszce: tarcza wychodzi ciosowi naprzeciw o głębokość dołka (pięść / stopa siedzi w dołku), a odskok
        // ręki przychodzi dopiero, gdy skóra odbija.
        float wys = wgniecenie ? wgniecenie.Wysuniecie : 0f, faza = wgniecenie ? wgniecenie.Faza : 0f;
        float wysL = wgniecenieLewa ? wys : 0f, wysP = wgniecenieLewa ? 0f : wys;
        Trzymaj(rekaL, dlonL, stanL, c != null ? c.lewa : guardL, tarczaL, ugL + .025f * odskokL * (1f - faza) - wysL, f);
        Trzymaj(rekaP, dlonP, stanP, c != null ? c.prawa : guardR, tarczaP, ugP + .025f * odskokP * (1f - faza) - wysP, f);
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

    void Przysiad(float h)
    {
        if (!biodra || nogaL == null || nogaP == null) return;
        Vector3 sL = nogaL[2].position, sP = nogaP[2].position; Quaternion rL = nogaL[2].rotation, rP = nogaP[2].rotation;
        biodra.position -= Vector3.up * h;
        var przodN = nyxa.transform.forward;
        IK(nogaL[0], nogaL[1], nogaL[2], sL, nogaL[1].position + przodN * .5f * K); nogaL[2].rotation = rL;
        IK(nogaP[0], nogaP[1], nogaP[2], sP, nogaP[1].position + przodN * .5f * K); nogaP[2].rotation = rP;
    }

    // Ramka Nyxy: (prawo, góra, przód) jej korzenia; metry Areny × K.
    Vector3 Swiat(Vector3 r) { var t = nyxa.transform; return t.position + (t.right * r.x + Vector3.up * r.y + t.forward * r.z) * K; }
    Vector3 Kier(Vector3 r) { var t = nyxa.transform; return (t.right * r.x + Vector3.up * r.y + t.forward * r.z).normalized; }

    /// <param name="cofniecie">O ile (metry Areny) tarcza z całą ręką jest cofnięta od ciosu wzdłuż swojej normalnej.</param>
    /// <param name="f">Faza przejścia 0…1 do ułożenia „cel”.</param>
    void Trzymaj(Transform[] k, Quaternion ukladDloni, Stan s, Reka cel, Transform tarcza, float cofniecie, float f)
    {
        if (k == null || cel == null || !tarcza) return;
        // Pad position belongs to Nyxa's anatomy, not to the moving player's fist.
        // Generate a reachable stance from the current real shoulder/arm lengths.
        var c=pokazuje>=0?wolane[pokazuje]:null;
        bool active=c!=null&&cel.rola=="cel";
        Vector3 front=nyxa.transform.forward,side=nyxa.transform.right;
        float sign=k==rekaL?-1f:1f;
        Vector3 shoulder=k[0].position;
        float upper=Vector3.Distance(k[0].position,k[1].position),lower=Vector3.Distance(k[1].position,k[2].position);
        float reach=upper+lower;
        if(reach<.1f*K)return;
        Vector3 n=front;
        bool low=active&&c.typ==3;
        Vector3 u=low?-Vector3.up:Vector3.up;
        Vector3 l=shoulder+side*(sign*.12f*K)-Vector3.up*(upper*.85f)+front*(upper*.25f);
        Vector3 w=shoulder+front*(reach*.42f)-Vector3.up*(reach*.12f)+side*(sign*.07f*K);
        if(active)
        {
            if(campStrikeDirection.TryGetValue(c.id,out var incoming))
            {
                Vector3 normal=side*incoming.x-Vector3.up*incoming.y+front*incoming.z;
                if(normal.sqrMagnitude>.001f)
                    n=Vector3.RotateTowards(front,normal.normalized,35f*Mathf.Deg2Rad,0f);
            }
            // Anchor the target in Nyxa's stance. Solve backwards from the pad face to the handle.
            Vector3 face=nyxa.transform.position+K*(-side*c.kontakt.x+Vector3.up*c.kontakt.y+front*(c.d-c.kontakt.z));
            w=face+K*(u*(BraxObozTarczeDane.SrodekPoduszki-BraxObozTarczeDane.Chwyt)-n*BraxObozTarczeDane.PrzodTarczy);
            float shoulderSide=Vector3.Dot(shoulder-nyxa.transform.position,side);
            float wristSide=Vector3.Dot(w-nyxa.transform.position,side);
            float safeSide=sign*Mathf.Max(.065f*K,sign*Mathf.Clamp(wristSide,shoulderSide-.20f*K,shoulderSide+.20f*K));
            w+=side*(safeSide-wristSide);
            if(low)l=shoulder+side*(sign*.16f*K)-Vector3.up*(upper*.38f)+front*(upper*.55f);
        }
        Vector3 fromShoulder=w-shoulder;
        if(fromShoulder.magnitude>reach*.88f)w=shoulder+fromShoulder.normalized*reach*.88f;
        // Never point a target behind the shoulder or across her torso.
        if(Vector3.Dot(w-shoulder,front)<.08f*K)w+=front*(.08f*K-Vector3.Dot(w-shoulder,front));
        if (!s.jest) { s.nadgarstek = w; s.lokiec = l; s.U = u; s.N = n; s.jest = true; }
        if (s.cel != cel) { s.cel = cel; s.nadgarstek0 = s.nadgarstek; s.lokiec0 = s.lokiec; s.U0 = s.U; s.N0 = s.N; }
        // początek przejścia jest zapamiętany w świecie, cel liczony co klatkę z bieżącej pozycji Nyxy
        s.nadgarstek = Vector3.Lerp(s.nadgarstek0, w, f); s.lokiec = Vector3.Lerp(s.lokiec0, l, f);
        s.U = Vector3.Slerp(s.U0, u, f); s.N = Vector3.Slerp(s.N0, n, f);
        // ustępowanie pod ciosem: cała ręka z tarczą wzdłuż −N (nie sama tarcza w przedramię)
        var cofka = -s.N.normalized * (cofniecie * K);
        var ramieBazowe = k[0].localRotation;
        var przedramieBazowe = k[1].localRotation;
        var dlonBazowa = k[2].localRotation;
        IKZawias(k[0], k[1], k[2], s.nadgarstek + cofka, s.lokiec + cofka);
        // Bound corrections relative to the sampled pose, not accumulated world rotations.
        // Limits are conservative initial QA values; final anatomy needs rig review.
        // Bound both arms, including the one holding the active target.
        k[0].localRotation = Quaternion.RotateTowards(ramieBazowe, k[0].localRotation, 55f);
        k[1].localRotation = Quaternion.RotateTowards(przedramieBazowe, k[1].localRotation, 75f);
        // tarcza na grzbiecie przedramienia: +y wzdłuż przedramienia, +z (przód) jak w ułożeniu, uchwyt w dłoni
        var przedramie = k[2].position - k[1].position;
        var U = przedramie.sqrMagnitude > 1e-8f ? przedramie.normalized : s.U;
        var N = s.N - U * Vector3.Dot(s.N, U); N = N.sqrMagnitude > 1e-6f ? N.normalized : Vector3.ProjectOnPlane(nyxa.transform.right,U).normalized;
        if(N.sqrMagnitude<.0001f)N=Vector3.Cross(U,Vector3.up).normalized;
        if(N.sqrMagnitude<.0001f)return;
        if(Vector3.Dot(N,nyxa.transform.forward)<0f)N=-N;
        // dłoń na uchwycie: palce wzdłuż przedramienia, środek dłoni do Nyxy (grzbiet dłoni do tarczy)
        k[2].rotation = Quaternion.LookRotation(-N, U) * Quaternion.Inverse(ukladDloni);
        k[2].localRotation = Quaternion.RotateTowards(dlonBazowa, k[2].localRotation, 45f);
        tarcza.SetPositionAndRotation(k[2].position + U * (BraxObozTarczeDane.Chwyt * K), Quaternion.LookRotation(N, U));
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
    static void IK(Transform a, Transform b, Transform c, Vector3 cel, Vector3 biegun)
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

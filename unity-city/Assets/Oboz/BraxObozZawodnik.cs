using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Braxhorn.Arena;
using Braxhorn.Arena.Domain;
using UnityEngine;

// OBÓZ — GRACZ = BRAX Z GRY ARENA (właściciel 1.12, 19:01–19:11: „Brax ma być ten z areny, z tym stylem walki, plus
// będzie miał dorabiane jeszcze animacje pod grę”; „W mieście nie patrz, bo w mieście jest stary Brax”).
// Postać, szkielet, PBR i wszystkie akcje pochodzą z eksportu Areny (v271), a czas ciosów, klatki trafień, tempo,
// bufor następnego ciosu i wybór ciosu z przycisku liczą te same klasy co Arena (ActionClock, CombatRules) — bez
// przerabiania. Tu jest tylko „chodzenie po obozie”: lokomocja 3D, worki i przekazanie postaci do walki w ringu.
//  • P1 / P2 / K1 / K2 jak w Arenie; z joystickiem do przodu: P1 = PODWÓJNY CIOS, P2 = PODBRÓDKOWY (CombatRules.ButtonMove).
//  • COMBO (pełna seria Areny), ENERGIA (cios specjalny; w Arenie także COMBO z GARDĄ), UNIK (LEAN), ODSKOK (BACKFLIP).
//  • GARDA (trzymana) — BLOCK, z DÓŁ — BLOCK_LOW. Cios wciśnięty w ostatnich 100 ms poprzedniego wchodzi zaraz po nim.
//  • Trafienie = klatka trafienia z danych Areny: worek przed Braxem dostaje impuls (BraxGymPlayer.ZglosCios), statystyki
//    liczą się jak dotąd (BraxWorek.TrafionyPrzezGracza → BraxStatystyki.Worek).
public sealed class BraxObozZawodnik : MonoBehaviour, BraxGymPlayer.IRuchy
{
    public const float K = 1.294f;
    public FighterDefinition postac;     // BRAX — FighterDefinition z importu Areny
    public BraxGymPlayer gracz;
    public Transform ramka;              // ramka Areny pod graczem: lokalne +X = przód, skala K
    public FighterPosePlayer poza;       // szkielet z prefabu Areny (dziecko ramki)

    public CombatConfiguration Konfiguracja { get; private set; }
    public bool Gotowy => Konfiguracja != null && poza;
    public string Blad { get; private set; } = "";
    // Walka w ringu (BraxObozWalka) przejmuje postać: zegar obozu stoi, pozę prowadzi mecz Areny.
    public bool WRingu { get; set; }
    // Trzymane przyciski (HUD obozu albo klawiatura).
    public bool Garda, Dol;
    public string Akcja => akcja ?? "";
    public int Ciosy { get; private set; }      // trafienia z klatek ciosów (do raportu / HUD)

    readonly ActionClock zegar = new ActionClock();
    readonly HashSet<int> grupy = new HashSet<int>();
    Task<CombatConfiguration> wczytywanie;
    string akcja, bufor;
    bool zablokowany;
    float walkaDo, tempoRuchu = 1f;
    double czas;
    Vector3 przesuniecie;
    float naturalnyChod = 1.37f, naturalnyBieg = 4.6f, naturalnyBojowy = 1.28f;
    readonly Dictionary<string,float> obrotLokomocji = new Dictionary<string,float>();

    // Free camp locomotion is independent of the Arena action clock and screen-space pose offsets.
    const string RawIdle = "PREFIGHT_IDLE", RawWalk = "ADVENTURE_WALK", RawRun = "ENTRY_RUN";
    readonly Dictionary<string, Quaternion> rawFacing = new Dictionary<string, Quaternion>();
    readonly Dictionary<string, float> rawGround = new Dictionary<string, float>();
    string rawAction;
    double rawTime;
    Vector3 rawScale = Vector3.one;
    float rawWalkSpeed = 1.37f, rawRunSpeed = 4.2f;
    BraxObozTarczeDane.Cios campPadStrike;
    float campPadTime;
    Transform[] campBones;
    Vector3[] campFromPosition, campFromScale;
    Quaternion[] campFromRotation;
    float campBlendElapsed;
    const float CampBlendSeconds = .12f;

    // Camp's own clip player. No Arena pose sampler, action rules or timeline.
    // The existing Animator graph uses manual time and is evaluated only in the
    // legacy combat paths; free locomotion samples the original clip directly.
    void CaptureCampPose()
    {
        if (campBones == null)
        {
            var bones = new List<Transform>(poza.GetComponentsInChildren<Transform>(true));
            bones.Remove(poza.transform);
            campBones = bones.ToArray();
            campFromPosition = new Vector3[campBones.Length];
            campFromRotation = new Quaternion[campBones.Length];
            campFromScale = new Vector3[campBones.Length];
        }
        for (int i = 0; i < campBones.Length; i++)
        {
            campFromPosition[i] = campBones[i].localPosition;
            campFromRotation[i] = campBones[i].localRotation;
            campFromScale[i] = campBones[i].localScale;
        }
        campBlendElapsed = 0f;
    }

    void SampleCampClip(AnimationClip clip, float seconds)
    {
        clip.SampleAnimation(poza.gameObject, Mathf.Clamp(seconds, 0f, clip.length));
    }

    void BlendCampPose(float dt)
    {
        if (campBones == null || campBlendElapsed >= CampBlendSeconds) return;
        campBlendElapsed = Mathf.Min(CampBlendSeconds, campBlendElapsed + Mathf.Max(0f, dt));
        float w = Mathf.SmoothStep(0f, 1f, campBlendElapsed / CampBlendSeconds);
        for (int i = 0; i < campBones.Length; i++)
        {
            var bone = campBones[i];
            bone.localPosition = Vector3.Lerp(campFromPosition[i], bone.localPosition, w);
            bone.localRotation = Quaternion.Slerp(campFromRotation[i], bone.localRotation, w);
            bone.localScale = Vector3.Lerp(campFromScale[i], bone.localScale, w);
        }
    }

    // 1.12 wieczór: WSPINACZKA PO LINIE (BraxObozLina) przejmuje postać jak ring — pozycję i pozę prowadzi lina.
    public bool NaLinie { get; set; }
    // TRENING NA TARCZACH (BraxObozTarcze): ciosy bez przesuwania postaci (stoi naprzeciw Nyxy na macie).
    public bool BezPrzesuniecia { get; set; }
    public bool Przejete => WRingu || NaLinie;
    // 2.12 noc (film właściciela IMG_3339, 5–8 s): telefon czyta dane Areny ~8 s po starcie — do tej pory Brax nie ma pozy
    // ani chodu, więc NIE MOŻE się ruszać (inaczej sunie po ziemi sztywny, bokiem). Niegotowy = zajęty: bez ruchu i obrotu.
    public bool Zajete => !Gotowy || zablokowany || Garda || BezPrzesuniecia;
    public float Chod => rawWalkSpeed * K;
    // Camp run speed is calibrated from the imported clip, independently of Arena metadata.
    public float Bieg => rawRunSpeed * K;

    void Awake()
    {
        if (gracz) gracz.ruchy = this;
    }

    void Start()
    {
        if (!postac || !postac.configuration || !poza) { Blad = "Brak postaci Braxa z Areny"; Debug.LogError("BRAXHORN_OBOZ_BRAX " + Blad); return; }
        rawScale = poza.transform.localScale;
        poza.Initialize(postac);
        var bajty = postac.configuration.bytes; var id = postac.baseId;
        wczytywanie = Task.Run(() => CombatConfiguration.Read(id, bajty));   // jak Arena: JSON walki poza wątkiem gry
    }

    void Update()
    {
        if (wczytywanie == null || !wczytywanie.IsCompleted) return;
        if (wczytywanie.IsFaulted) { Blad = wczytywanie.Exception?.GetBaseException().Message ?? "konfiguracja"; Debug.LogError("BRAXHORN_OBOZ_BRAX " + Blad); wczytywanie = null; return; }
        Konfiguracja = wczytywanie.Result; wczytywanie = null;
        naturalnyChod = Has("ADVENTURE_WALK") ? ObozArenaWidok.PredkoscNaturalna(Konfiguracja["ADVENTURE_WALK"], 1.37f) : 1.28f;
        naturalnyBieg = Has("ENTRY_RUN") ? ObozArenaWidok.PredkoscNaturalna(Konfiguracja["ENTRY_RUN"], 4.6f) : 1.62f;
        ZmierzKierunkiLokomocji();
        if (!PrepareRawLocomotion())
        {
            Blad = "Brak prawidłowych oryginalnych klipów chodu, biegu lub spoczynku";
            Konfiguracja = null;
            Debug.LogError("BRAXHORN_OBOZ_BRAX " + Blad);
            return;
        }
        PlayRawLocomotion(0f, 0f);
        Debug.Log("BRAXHORN_OBOZ_BRAX gotowy: " + Konfiguracja.Actions.Count + " akcji Areny, chód " + rawWalkSpeed.ToString("0.00") + " m/s, bieg " + rawRunSpeed.ToString("0.00") + " m/s");
    }

    // Sample only existing Arena clips on the actual rig, before handing
    // control to the player. Determine the direction from the stance foot's
    // backward displacement; leave combat poses and original clips untouched.
    Transform barkLewy, barkPrawy;

    void ZmierzKierunkiLokomocji()
    {
        Transform l=null,p=null;
        foreach(var t in poza.GetComponentsInChildren<Transform>(true))
        {
            if(t.name=="mixamorigLeftArm") l=t;
            if(t.name=="mixamorigRightArm") p=t;
        }
        barkLewy=l; barkPrawy=p;
        if(!l||!p||!ramka)
        {
            Debug.LogError("BRAXHORN_OBOZ_KIERUNEK brak kosci barkow");
            return;
        }
        // A stance foot can move diagonally/backwards even while the chest
        // faces the travel direction. Use anatomical shoulders instead.
        foreach(string id in new[]{"ADVENTURE_WALK","ENTRY_RUN","RUN","WALK_FORWARD","APPROACH","PREFIGHT_IDLE"})
        {
            if(!Has(id)) continue;
            var klip=postac.FindAction(id);
            if(klip==null || !klip.clip || klip.duration<.05f) continue;
            poza.transform.localRotation=Quaternion.identity;
            poza.transform.localPosition=Vector3.zero;
            poza.transform.localScale=Vector3.one*(float)Konfiguracja[id].Scale;
            const int n=32;
            Vector3 suma=Vector3.zero;
            int liczba=0;
            for(int i=0;i<n;i++)
            {
                poza.Sample(id,klip.duration*i/n,0,0);
                Vector3 prawo=ramka.InverseTransformPoint(p.position)-ramka.InverseTransformPoint(l.position);
                prawo.y=0;
                if(prawo.sqrMagnitude<.0025f) continue;
                suma+=Vector3.Cross(prawo.normalized,Vector3.up);
                liczba++;
            }
            if(liczba>=8 && suma.magnitude/liczba>.70f)
            {
                // Measure in the actual parent frame: Arena +X is intentional, but the capsule faces +Z.
                Vector3 cel = gracz ? ramka.InverseTransformDirection(gracz.transform.forward) : Vector3.right;
                cel.y=0f;
                if(cel.sqrMagnitude<.01f) cel=Vector3.right;
                float yaw=Vector3.SignedAngle(suma,cel.normalized,Vector3.up);
                obrotLokomocji[id]=yaw;
                Debug.Log("BRAXHORN_OBOZ_KIERUNEK "+id+" yaw="+yaw.ToString("0.0")+" measured=true shoulders");
            }
            else Debug.LogError("BRAXHORN_OBOZ_KIERUNEK "+id+" measured=false shoulders");
        }
        poza.Initialize(postac);
    }

    // Only original 3D clips, Unity's direct clip sampling and the camp's physical capsule.
    // The animation's root cannot change the controller's position, rotation or scale.
    bool PrepareRawLocomotion()
    {
        if (!gracz || !ramka || !barkLewy || !barkPrawy) return false;
        Transform leftFoot = null, rightFoot = null;
        foreach (var bone in poza.GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "mixamorigLeftFoot") leftFoot = bone;
            if (bone.name == "mixamorigRightFoot") rightFoot = bone;
        }
        if (!leftFoot || !rightFoot) return false;
        var target = ramka.InverseTransformDirection(gracz.transform.forward);
        target.y = 0f;
        if (target.sqrMagnitude < .01f) return false;
        target.Normalize();
        float idleFloor = 0f;
        foreach (string id in new[]{RawIdle, RawWalk, RawRun})
        {
            var data = postac.FindAction(id);
            if (data == null || !data.clip || data.clip.length < .05f) return false;
            const int count = 48;
            float duration = data.clip.length;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                SampleCampClip(data.clip, duration * i / count);
                poza.transform.localPosition = Vector3.zero;
                poza.transform.localRotation = Quaternion.identity;
                poza.transform.localScale = rawScale;
                Vector3 side = ramka.InverseTransformPoint(barkPrawy.position) - ramka.InverseTransformPoint(barkLewy.position);
                side.y = 0f;
                if (side.sqrMagnitude > .0025f) sum += Vector3.Cross(side.normalized, Vector3.up);
            }
            if (sum.magnitude < count * .5f) return false;
            rawFacing[id] = Quaternion.AngleAxis(Vector3.SignedAngle(sum, target, Vector3.up), Vector3.up);
            var left = new Vector3[count + 1];
            var right = new Vector3[count + 1];
            float lowL = float.PositiveInfinity, lowR = float.PositiveInfinity;
            for (int i = 0; i <= count; i++)
            {
                SampleCampClip(data.clip, duration * i / count);
                poza.transform.localPosition = Vector3.zero;
                poza.transform.localRotation = rawFacing[id];
                poza.transform.localScale = rawScale;
                left[i] = ramka.InverseTransformPoint(leftFoot.position);
                right[i] = ramka.InverseTransformPoint(rightFoot.position);
                lowL = Mathf.Min(lowL, left[i].y);
                lowR = Mathf.Min(lowR, right[i].y);
            }
            // Fixed per-clip floor offset relative to the original idle; never a per-frame Arena anchor.
            float floor = Mathf.Min(lowL, lowR);
            if (id == RawIdle) idleFloor = floor;
            rawGround[id] = idleFloor - floor;
            if (id != RawIdle)
            {
                var speeds = new List<float>();
                int Collect(Vector3[] foot, float low)
                {
                    int accepted = 0;
                    for (int i = 0; i < count; i++)
                    {
                        if (Mathf.Max(foot[i].y, foot[i+1].y) > low + .05f) continue;
                        float speed = -Vector3.Dot(foot[i+1]-foot[i], target) * count / duration;
                        if (speed > .1f && speed < 9f) { speeds.Add(speed); accepted++; }
                    }
                    return accepted;
                }
                int l = Collect(left, lowL), r = Collect(right, lowR);
                if (l >= 2 && r >= 2)
                {
                    speeds.Sort();
                    float measured = speeds[speeds.Count / 2];
                    if (id == RawWalk) rawWalkSpeed = Mathf.Clamp(measured, .65f, 2.2f);
                    else rawRunSpeed = Mathf.Clamp(measured, 2.5f, 5.2f);
                    Debug.Log("BRAX_CAMP_RAW_STRIDE " + id + " measured=" + measured);
                }
                else Debug.LogWarning("BRAX_CAMP_RAW_STRIDE " + id + " insufficient stance samples; nominal speed, device review required");
            }
        }
        return true;
    }

    bool FreeLocomotion => !zablokowany && !Garda && (!BezPrzesuniecia || BraxMinigra.TarczeTrwaja) && !WRingu && !NaLinie;

    void PlayRawLocomotion(float metresPerSecond, float dt)
    {
        string id = metresPerSecond < .05f ? RawIdle : metresPerSecond > (rawWalkSpeed + rawRunSpeed) * .5f ? RawRun : RawWalk;
        var data = postac.FindAction(id);
        float natural = id == RawRun ? rawRunSpeed : rawWalkSpeed;
        float rate = id == RawIdle ? 1f : Mathf.Clamp(metresPerSecond / Mathf.Max(.1f, natural), .25f, 2f);
        if (rawAction != id)
        {
            CaptureCampPose();
            // First pose must be visible immediately; no blend from calibration samples.
            if (rawAction == null && czas <= 0) campBlendElapsed = CampBlendSeconds;
            double phase = rawAction == RawWalk || rawAction == RawRun
                ? rawTime / Math.Max(.05, postac.FindAction(rawAction).clip.length) : 0;
            rawTime = id == RawIdle ? 0 : (phase % 1) * data.clip.length;
            rawAction = id;
        }
        rawTime = (rawTime + Math.Max(0f,dt) * rate) % data.clip.length;
        czas += dt;
        akcja = id;
        SampleCampClip(data.clip, (float)rawTime);
        BlendCampPose(dt);
        poza.transform.localPosition = Vector3.up * rawGround[id];
        poza.transform.localRotation = rawFacing[id];
        poza.transform.localScale = rawScale;
    }

    bool Has(string id) => Konfiguracja != null && Konfiguracja.Has(id);

    // ---------------- przyciski (te same znaczenia co w Arenie) ----------------
    public bool Polecenie(string key)
    {
        switch (key)
        {
            case "punch": return Przycisk(FightButton.Punch);
            case "heavy": return Przycisk(FightButton.Heavy);
            case "kick": return Przycisk(FightButton.Kick);
            case "kick2": return Przycisk(FightButton.HeavyKick);
            case "combo": return Przycisk(FightButton.Combo);
            case "energy": return Przycisk(FightButton.Energy);
            case "evade": return Przycisk(FightButton.Evade);
            case "retreat": return Przycisk(FightButton.Retreat);
            case "jump": return Przycisk(FightButton.Jump);   // Brax w Arenie nie ma skoku — przycisk nic nie robi
        }
        return false;
    }

    // Do przodu = joystick w stronę, w którą patrzy Brax (jak „kierunek do rywala” w Arenie).
    bool NaPrzod => gracz && gracz.view && Predkosc > .05f;
    float Predkosc { get; set; }

    public bool Przycisk(FightButton b)
    {
        if (!Gotowy || WRingu || BezPrzesuniecia || (gracz && gracz.Paused)) return false;
        // Arena: COMBO z trzymaną GARDĄ u Braxa = ENERGY_SPECIAL.
        if (b == FightButton.Combo && Garda && Has("ENERGY_SPECIAL")) b = FightButton.Energy;
        string id = null;
        if (b == FightButton.Retreat)
        {
            if (zablokowany) return false;
            foreach (var r in new[] { "BACKFLIP", "BACK_ROLL", "QUICK_BACK" }) if (Has(r)) { id = r; break; }
        }
        else
        {
            string kind = b == FightButton.Punch ? "punch" : b == FightButton.Heavy ? "heavy" : b == FightButton.Kick ? "kick" : b == FightButton.HeavyKick ? "kick2" : null;
            if (kind != null) id = CombatRules.ButtonMove(Konfiguracja, kind, NaPrzod, Dol, Predkosc > 2.2f);
            else id = b == FightButton.Evade ? "LEAN" : b == FightButton.Jump ? "JUMP" : b == FightButton.Combo ? "COMBO" : b == FightButton.Energy ? "ENERGY_SPECIAL" : null;
        }
        if (!Has(id)) return false;
        if (zablokowany)
        {
            var c = zegar.Action;
            if (c.Attack && c.Id != "COMBO" && bufor == null && zegar.RemainingMs(Tempo) <= 100) { bufor = id; return true; }
            return false;
        }
        Zacznij(id, true);
        return true;
    }

    /// <summary>Ruch Areny po nazwie (trening na łapach: LIGHT_PUNCH, HEAVY_PUNCH, LEAN, DOUBLE_PUNCH…).</summary>
    public bool Zagraj(string id)
    {
        if (!Gotowy || WRingu || NaLinie || !Has(id) || zablokowany) return false;
        Zacznij(id, true); return true;
    }

    // TRENING NA TARCZACH (BraxObozTarcze, 1.12 noc): cios z wołania trenera startuje od razu (także w trakcie
    // poprzedniego, gdy ten minął już klatkę powrotu), klatka zegara Areny mówi, kiedy pięść / stopa jest w tarczy.
    public int Klatka => campPadStrike != null ? Mathf.Min(campPadStrike.klatkaKonca, Mathf.FloorToInt(campPadTime / Mathf.Max(.001f,campPadStrike.czasKonca) * campPadStrike.klatkaKonca + .001f)) : rawAction == null && zegar.Action != null ? zegar.Frame : -1;
    public bool CiosWToku => zablokowany || campPadStrike != null;
    /// <summary>Sekunda klipu, za którą poza bieżącego ciosu już nie wychodzi (−1 = bez granicy). Zerowana przy każdej nowej akcji.</summary>
    public double GranicaPozy = -1;
    // Independent camp pad playback: original clip and camp-calibrated end time.
    // The sample and actual strike share the same fixed 3D transform.
    public bool ProbkaTarcz(BraxObozTarczeDane.Cios c,int frame)
    {
        if (!Gotowy || c == null || !rawFacing.TryGetValue(RawIdle,out var facing)) return false;
        var clip=postac.FindAction(c.akcja);
        if (clip==null || !clip.clip || c.klatkaKonca<=0) return false;
        SampleCampClip(clip.clip,c.czasKonca*Mathf.Clamp01((float)frame/c.klatkaKonca));
        poza.transform.localPosition=Vector3.zero;
        poza.transform.localRotation=facing;
        poza.transform.localScale=rawScale;
        return true;
    }

    public bool ZagrajTarcze(BraxObozTarczeDane.Cios c)
    {
        if (!Gotowy || WRingu || NaLinie || campPadStrike!=null || c==null) return false;
        if (!ProbkaTarcz(c,0)) return false;
        rawAction=null; campPadStrike=c; campPadTime=0f;
        akcja=c.akcja; zablokowany=true;
        return true;
    }

    void GrajCiosTarcz(float dt)
    {
        var c=campPadStrike;
        var clip=postac.FindAction(c.akcja);
        campPadTime=Mathf.Min(c.czasKonca,campPadTime+Mathf.Max(0f,dt));
        SampleCampClip(clip.clip,campPadTime);
        poza.transform.localPosition=Vector3.zero;
        poza.transform.localRotation=rawFacing[RawIdle];
        poza.transform.localScale=rawScale;
    }

    public bool ZagrajTeraz(string id)
    {
        if (!Gotowy || WRingu || NaLinie || !Has(id)) return false;
        bufor = null; Zacznij(id, true); return true;
    }
    /// <summary>Koniec ciosu przed końcem klipu (powrót do gardy z przejściem Areny).</summary>
    public void DoGardy()
    {
        if (!Gotowy || WRingu || NaLinie) return;
        bufor = null; zablokowany = false; campPadStrike=null;
        if (BraxMinigra.TarczeTrwaja) { rawAction=null; PlayRawLocomotion(0f,0f); return; }
        walkaDo = Time.time + 6f; akcja = null; WybierzLokomocje();
    }

    /// <summary>Poza z klipu Areny w podanej sekundzie — gdy postać prowadzi lina (NaLinie), bez zegara obozu.</summary>
    public void WrocDoSwobodnegoRuchu()
    {
        if (!Gotowy || WRingu || NaLinie) return;
        bufor = null; zablokowany = false; campPadStrike=null; Garda = Dol = false;
        przesuniecie = Vector3.zero; walkaDo = 0f; Predkosc = 0f;
        akcja = null; rawAction = null;
        if (FreeLocomotion) PlayRawLocomotion(0f, 0f);
        else { WybierzLokomocje(); Pokaz(0f); }
    }

    public void PozaRecznie(string id, double sekundy)
    {
        if (!Gotowy || !Has(id)) return;
        czas += Time.deltaTime;
        poza.Sample(id, sekundy, czas, .15f);
        poza.transform.localPosition = Vector3.zero; poza.transform.localRotation = Quaternion.identity;
        poza.transform.localScale = Vector3.one * (float)Konfiguracja[id].Scale;
    }

    // Sample the actual Arena clip with its original pivot and scale.
    public bool ProbkaGruszki(string id,int frame)
    {
        if(!Gotowy || !Has(id))return false;
        var c=Konfiguracja[id];
        frame=Mathf.Clamp(frame,0,c.Durations.Length-1);
        poza.Sample(id,c.Starts[frame]/1000.0,czas,0f);
        poza.transform.localPosition=ObozArenaWidok.Przesuniecie(c,frame,1);
        poza.transform.localRotation=Quaternion.Euler(0f,ObozArenaWidok.ObrotY(c,1),0f);
        poza.transform.localScale=Vector3.one*(float)c.Scale;
        return true;
    }

    public bool Reakcja(string name)
    {
        if (!Gotowy || WRingu) return false;
        string id = name == "HitToBody" ? "HIT_R1_BODY" : "HIT_R1_HEAD";
        if (!Has(id)) id = Has("HIT_BODY") ? "HIT_BODY" : null;
        if (id == null) return false;
        Zacznij(id, true); return true;
    }

    // ---------------- zegar akcji (jak ArenaMatch.Start / AdvancePose / FinishAction) ----------------
    void Zacznij(string id, bool locked)
    {
        var a = Konfiguracja[id];
        rawAction = null; campPadStrike=null;
        akcja = id; zablokowany = locked; grupy.Clear(); GranicaPozy = -1;
        zegar.Start(a, a.StartFrame);
        if (locked) walkaDo = Time.time + 6f;
    }

    static bool Lokomocja(string id) => id == "ADVENTURE_WALK" || id == "ENTRY_RUN" || id == "RUN" || id == "WALK_FORWARD" || id == "APPROACH";

    double Tempo(int frame)
    {
        var a = zegar.Action;
        if (Lokomocja(a.Id)) return tempoRuchu;
        if (a.Id == "IDLE" || a.Id == "PREFIGHT_IDLE" || a.Id == "BLOCK" || a.Id == "BLOCK_LOW") return CombatRules.ActionSpeed;
        return CombatRules.ActionTempo(Konfiguracja.Character, a, frame);
    }

    public void Ruch(float predkosc, bool naZiemi, float dt)
    {
        if (!Gotowy || WRingu) return;
        Predkosc = predkosc / K;   // m/s
        if (campPadStrike != null) { GrajCiosTarcz(dt); return; }
        if (FreeLocomotion)
        {
            if (naZiemi && Predkosc > (rawWalkSpeed + rawRunSpeed) * .5f) BraxObozPlan.Bieg(Predkosc * dt);
            PlayRawLocomotion(Predkosc, dt);
            return;
        }
        if (rawAction != null) { rawAction = null; akcja = null; }
        if (!zablokowany) WybierzLokomocje();
        // Plan obozu: bieg liczony z prawdziwego biegu Braxa (metry rzeczywiste, nie jednostki świata).
        if (!zablokowany && naZiemi && Predkosc > 2.2f) BraxObozPlan.Bieg(Predkosc * dt);
        var a = zegar.Action; double przed = zegar.PoseSeconds;
        zegar.Advance(Math.Max(0, dt) * 1000.0, Tempo, Odwiedz, !zablokowany);
        if (zablokowany && zegar.Action == a)
        {
            double m = ObozArenaWidok.RuchAutorski(a, przed, zegar.PoseSeconds);
            if (m != 0 && gracz && !BezPrzesuniecia) przesuniecie += gracz.transform.forward * (float)(m * K);
        }
        if (zablokowany && zegar.Finished) Koniec();
        Pokaz(dt);
    }

    void WybierzLokomocje()
    {
        bool bojowy = BezPrzesuniecia || Time.time < walkaDo;
        string cel;
        if (Garda) cel = Dol && Has("BLOCK_LOW") ? "BLOCK_LOW" : Has("BLOCK") ? "BLOCK" : "IDLE";
        else if (Predkosc < .05f) cel = bojowy || !Has("PREFIGHT_IDLE") ? "IDLE" : "PREFIGHT_IDLE";
        else if (Predkosc > 2.2f) cel = Has("ENTRY_RUN") ? "ENTRY_RUN" : "RUN";
        else cel = !Has("ADVENTURE_WALK") ? "WALK_FORWARD" : "ADVENTURE_WALK";
        // Tempo klipu z prędkości gracza — stopy w tym samym rytmie co ruch.
        float natural = cel == "ENTRY_RUN" || cel == "RUN" ? naturalnyBieg : cel == "ADVENTURE_WALK" ? naturalnyChod : naturalnyBojowy;
        tempoRuchu = Mathf.Clamp(Predkosc / Mathf.Max(.1f, natural), .55f, 1.6f);
        if (akcja != cel) Zacznij(cel, false);
    }

    bool Odwiedz(int frame)
    {
        var a = zegar.Action;
        if (a.Attack && a.Hits.TryGetValue(frame, out var hit) && grupy.Add(hit.Group))
        {
            Ciosy++;
            if (gracz && !BezPrzesuniecia) BraxGymPlayer.ZglosCios(gracz.transform.position, gracz.transform.forward, ObozArenaWidok.Kopniecie(hit));
        }
        return true;
    }

    void Koniec()
    {
        var next = bufor; bufor = null; zablokowany = false;
        walkaDo = Time.time + 6f;
        if (next != null && Has(next) && next != "COMBO" && next != "ENERGY_SPECIAL") { Zacznij(next, true); return; }
        akcja = null; WybierzLokomocje();
    }

    public Vector3 ZabierzPrzesuniecie() { var p = przesuniecie; przesuniecie = Vector3.zero; return p; }

    void Pokaz(float dt)
    {
        czas += dt;
        var c = zegar.Action; if (c == null || !poza) return;
        // BLOKADA CIAŁA: gdy cios ma granicę (pięść / stopa doszła do tarczy), poza nie idzie dalej niż ta sekunda klipu,
        // choćby zegar przeskoczył ją między klatkami obrazu.
        double sekunda = GranicaPozy >= 0 ? Math.Min(zegar.PoseSeconds, GranicaPozy) : zegar.PoseSeconds;
        poza.Sample(c.Id, sekunda, czas, (float)c.TransitionMs / 1000f);
        var t = poza.transform;
        // Free-world motion belongs to the controller. Arena's screen-space pivot
        // must not move the visible runner ahead/sideways independently of the capsule.
        var offset = ObozArenaWidok.Przesuniecie(c, zegar.Frame, 1);
        if (Lokomocja(c.Id)) offset.x = 0f;
        if (Lokomocja(c.Id)) offset.z = 0f; // the controller owns both horizontal axes
        t.localPosition = offset;
        float yaw=ObozArenaWidok.ObrotY(c,1);
        if((Lokomocja(c.Id) || c.Id=="PREFIGHT_IDLE") && obrotLokomocji.TryGetValue(c.Id,out var korekta)) yaw=korekta;
        t.localRotation = Quaternion.Euler(0f,yaw,0f);
        t.localScale = Vector3.one * (float)c.Scale;
        if (Lokomocja(c.Id) && (!BezPrzesuniecia || BraxMinigra.TarczeTrwaja) && !WRingu && !NaLinie && gracz && barkLewy && barkPrawy)
        {
            Vector3 przodModelu = Vector3.Cross(barkPrawy.position - barkLewy.position, Vector3.up);
            if (przodModelu.sqrMagnitude > .0001f)
            {
                float blad = Vector3.SignedAngle(przodModelu, gracz.transform.forward, Vector3.up);
                // Preserve the authored shoulder swing; correct a sideways or reversed rig.
                if (Mathf.Abs(blad) > 45f)
                    t.rotation = Quaternion.AngleAxis(blad, Vector3.up) * t.rotation;
            }
        }
    }

    // Walka w ringu oddaje postać — zegar obozu startuje od spokojnej postawy.
    public void PoWalce()
    {
        WRingu = false; bufor = null; zablokowany = false; Garda = Dol = false; przesuniecie = Vector3.zero;
        if (!Gotowy) return;
        if (poza.transform.parent != ramka) { poza.transform.SetParent(ramka, false); }
        WrocDoSwobodnegoRuchu();
    }

    // Klawiatura w edytorze / przeglądarce — te same klawisze co Arena (J K U I L O P, Ctrl = garda, S = dół).
    void LateUpdate()
    {
        if (!Gotowy || WRingu || NaLinie || BezPrzesuniecia || !Application.isEditor && Application.isMobilePlatform) return;
        Garda = Input.GetKey(KeyCode.LeftControl) || BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Garda);
        Dol = Input.GetKey(KeyCode.S) && Garda || BraxObozPrzyciski.Trzymany(BraxObozPrzyciski.Dol);
        if (Input.GetKeyDown(KeyCode.J)) Przycisk(FightButton.Punch);
        if (Input.GetKeyDown(KeyCode.K)) Przycisk(FightButton.Heavy);
        if (Input.GetKeyDown(KeyCode.U)) Przycisk(FightButton.Kick);
        if (Input.GetKeyDown(KeyCode.I)) Przycisk(FightButton.HeavyKick);
        if (Input.GetKeyDown(KeyCode.L)) Przycisk(FightButton.Evade);
        if (Input.GetKeyDown(KeyCode.O)) Przycisk(FightButton.Combo);
        if (Input.GetKeyDown(KeyCode.P)) Przycisk(FightButton.Energy);
        if (Input.GetKeyDown(KeyCode.B)) Przycisk(FightButton.Retreat);
    }
}

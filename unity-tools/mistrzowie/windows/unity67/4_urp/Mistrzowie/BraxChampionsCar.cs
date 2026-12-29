using System;
using System.Collections;
using UnityEngine;

// One owner car from the existing estate, parked beside Champion Arena A1.
// Interacts through the EXISTING city action button + joystick + follow camera.
// No invisible barrier, new road, traffic NPC or substitute car mesh is generated.
[DisallowMultipleComponent]
public sealed partial class BraxChampionsCar : MonoBehaviour, IBraxInterakcja
{
    public Transform driverSeat, doorApproach, doorHinge;
    public bool tylkoSPKP;
    public BraxBusSPKP busSPKP;
    bool DostepSPKP(BraxGymPlayer p) => !tylkoSPKP || (busSPKP && busSPKP.Gotowy && BraxBusSPKP.Moze(p));
    bool KierowcaSPKP(BraxGymPlayer p) => DostepSPKP(p) && (!tylkoSPKP || busSPKP.Zamkniete);
    // Hinge axis in the hinge's local space. Up = ordinary swing door; the
    // owner's Revuelto uses scissor doors (lateral axis, set by the builder).
    public Vector3 doorAxis = Vector3.up;
    public BraxChampionsDrzwiSalonu drzwiModelu;
    public BoxCollider bodyCollider;
    public float maxSpeed = 200f / 3.6f, reverseMaxSpeed = 30f / 3.6f; // owner 10.11 00:43: "samochód ma jeździć 200 jednak"
    // World units per real metre (K). Speeds are stored in world units; the
    // builder sets maxSpeed = 120/3.6 x K so a real 120 km/h is reached.
    public float worldScale = 1f;
    // wysokie auto terenowe: kamera stoi dalej i patrzy wyżej (właściciel 26.12, 20:51: „kamera tak jak w mieście, oddalona trochę od samochodu”)
    public float kameraDal = 1f, kameraWyzej = 0f;
    /// <summary>ile nad ziemią zaczyna się bryła zderzeń (jeep przejeżdża kłodę), żeby auto nie siadało na niej jak na podwoziu</summary>
    public float przeswit = 0f;
    // Acceleration fades toward top speed: 7.2 m/s2 launch, 0-120 km/h in ~6.7 s.
    public float topEndAccelerationFactor = .45f;
    // Owner 10.11 13:00: "bardziej przy wolnej skręca ostro" - 34 deg of lock turned the car on the spot at walking pace.
    // 26 deg of lock, the curved stick (below) and an absolute cap of maxYawRate deg/s at any speed.
    // Owner 23.11 15:54: "Auto też ma lepiej skręcać, bo za słabo skręca przy dużej prędkości": at full speed 35 % of the lock
    // stays (was 16 %, 4 deg at 200 km/h), and the tyres hold 2.0 g (below) - the arcade grip of GTA's cars.
    // Owner 7.12 (APK 95): "Samochód chyba za bardzo skrętny jest przy wolnej prędkości, a przy szybszej musi być trochę
    // bardziej". The turn was 50 deg/s flat from 17 to 81 km/h and fell with the grip above it. Now: 23 deg of lock (was 26:
    // the tightest circle 6.4 m, was 5.5), the cap lowSpeedYawRate up to lowYawKph rising to maxYawRate at fullYawKph, and
    // the tyres hold 2.3 g (lateralGrip below, was 2.0 g). Deg/s before -> now: 10 km/h 29 -> 25, 20-40 km/h 50 -> 40,
    // 60 km/h 50 -> 45, 80 km/h 50 -> 50, 100 km/h 40 -> 46, 150 km/h 27 -> 31, 200 km/h 20 -> 23.
    public float wheelbase = 2.7f, maxSteer = 23f, highSpeedSteerFactor = .35f, maxYawRate = 50f;
    public float lowSpeedYawRate = 40f, lowYawKph = 40f, fullYawKph = 80f;
    public float interactionRadius = 3.8f;
    public float acceleration = 5.5f, braking = 9.5f;
    // Owner 10.11 08:40: "hamulec ręczny, bo się trochę pobawię" and "joystickiem: jak lekko - jedzie wolno, jak na
    // maksa - zapierdala, regulacja tym joystickiem". The JUMP button (and Space on a desktop) pulls the handbrake for
    // handbrakeHold seconds per press: hard rear braking, no throttle, the car rotates more than it travels (drift).
    public float handbrakeHold = .9f, handbrakeBrakeFactor = 1.25f, driftSteerBoost = 1.7f;
    public float driftGrip = 2.2f, normalGrip = 10f;
    // Throttle = how far the stick is pushed (its whole length, so a diagonal push while steering keeps the gas),
    // beyond the .08 dead zone, raised to throttleCurve: 20 % = ~8 km/h, half = ~57 km/h, full = 200 km/h.
    // Easing the stick lets the car roll down at coastDecel (engine braking); pulling it back brakes at `braking`.
    public float throttleCurve = 1.6f, coastDecel = 4.5f;
    public float enterSkipSeconds = 2.0f;
    // Owner 10.11 12:41 (APK 37): "gwałtownie skręca nagle". The wheel jumped to the stick's sideways value in one
    // frame and nothing limited the yaw rate (at 100 km/h a half push swung the car ~140 deg/s). Now: dead zone + curve
    // on the stick (a light touch = a light correction), the wheel turns at steerRate (full lock ~.45 s) and comes back
    // at steerReturn, and the yaw rate never exceeds what the tyres hold: lateralGrip (m/s2, ~0.9 g) / speed.
    public float steerDeadZone = .10f, steerCurve = 1.6f, steerRate = 2.2f, steerReturn = 4.0f;
    // 23.11: 2.0 g (was 0.9 g: 9 deg/s at 200 km/h, a 90 deg corner at 150 km/h took 7.4 s; now 27 deg/s there, ~3.3 s; at
    // 100 km/h 40 deg/s, still under the 50 deg/s cap of 10.11's "gwałtownie skręca")
    // 7.12: 2.3 g (above 93 km/h the turn is the grip's: 15 % more than at 2.0 g; under it the caps above decide)
    public float lateralGrip = 22.5f, driftLateralFactor = 1.7f;
    public float groundProbeReach = 2.5f, maxGroundStep = .80f, collisionSkin = .10f;
    // Owner phone video 9.11: the car stopped at the first kerb/parking stop.
    // Low edges (kerbs ~.19-.26 m in game scale, parking stops, tactile strips)
    // are driven over like real tyres; anything taller still blocks.
    public float climbStep = .38f, climbRate = 3.2f, dropRate = 5.5f;
    public Transform[] rollingWheels = new Transform[0];
    [System.NonSerialized] public float promienToczenia = .34f; // w metrach, z modelu kupionego w salonie
    public Transform[] steeringWheels = new Transform[0];

    // Issue #30 engine audio: real recorded clips only. No procedural fake engine.
    public Transform engineAudioAnchor;
    // Owner 9.11 "zrób V8": three cross-plane V8 loops (idle 850, low 2200,
    // high 4800 rpm). engineRevClip keeps its field name = the 2200 rpm loop.
    public AudioClip engineIdleClip, engineRevClip, engineHighClip;
    public float engineMinDistance = 2.2f, engineMaxDistance = 36f;

    // Proxy mode (16.11 22:00, the BRAXHORN helicopter): this component only carries the player's vehicle hook - the city
    // joystick (Steer) and the follow camera (BraxGymPlayer.championsCar) - for BraxChampionsHelikopter; no car, no audio.
    public BraxChampionsHelikopter helikopter;
    bool Proxy => helikopter;
    public BraxGymPlayer Driver => Proxy ? helikopter.Pilot : driver;
    public bool HandbrakeOn => Time.time < handbrakeUntil;
    public void PullHandbrake()
    {
        if (Proxy || !driver || transition) return;
        if (!HandbrakeOn) Debug.Log("A1_CAR_HANDBRAKE speedKph=" + SpeedKph.ToString("F0"));
        handbrakeUntil = Time.time + handbrakeHold;
    }
    /// <summary>Handbrake held by the on-screen button (BraxChampionsCarHud): on while the finger stays on it.</summary>
    public void HoldHandbrake(float seconds)
    {
        if (Proxy || !driver || transition) return;
        if (!HandbrakeOn) Debug.Log("A1_CAR_HANDBRAKE button speedKph=" + SpeedKph.ToString("F0"));
        handbrakeUntil = Mathf.Max(handbrakeUntil, Time.time + seconds);
    }
    public float Speed => speed;
    public float SpeedKph => Mathf.Abs(speed) * 3.6f / Mathf.Max(.01f, worldScale);
    public bool Transitioning => Proxy ? helikopter.Transitioning : transition;
    const int PlayerLayer = 8;
    readonly RaycastHit[] groundHits = new RaycastHit[24];
    readonly RaycastHit[] obstacleHits = new RaycastHit[24];
    Rigidbody physicsBody;
    BraxGymPlayer driver;
    Vector2 control;
    float speed, doorAngle, wheelAngle, handbrakeUntil, steerInput;
    Vector3 travelDir;
    float groundPivotOffset, nextBlockDiagnostic;
    float engineLoad, idleGain;
    float nextRevAllowed, engineRpm = 850f;
    int engineGear = 1;
    AudioSource engineHighSource;
    bool revArmed = true;
    bool transition;
    Quaternion doorRest;
    AudioSource engineIdleSource, engineRevSource;
    // 5.12 (owner: "A auta klasyki mają być na wynajem"): a classic of the STAJNIA PRL is rented at the car (BraxGaraz); its
    // bay in the stable is where it goes back when the rent is over
    bool klasyk, ostrzezony; string idWynajmu, modelWynajmu, panelWynajmu; int panelMinut; Vector3 dom; Quaternion domObrot; float nastepnyWynajem;

    void Awake()
    {
        if (!helikopter) helikopter = GetComponentInParent<BraxChampionsHelikopter>();
        if (Proxy) return;
        physicsBody = GetComponent<Rigidbody>();
        if (!physicsBody || !bodyCollider || !driverSeat || !doorApproach)
            throw new InvalidOperationException("A1 owner's car is incomplete: real chassis, driver seat and entrance required");
        physicsBody.isKinematic = true;
        physicsBody.useGravity = false;
        physicsBody.interpolation = RigidbodyInterpolation.Interpolate;
        Physics.SyncTransforms();
        // Preserve the authored wheel/body clearance: the vehicle root is not necessarily at tyre level.
        groundPivotOffset = transform.position.y - bodyCollider.bounds.min.y + przeswit;
        if (doorHinge) doorRest = doorHinge.localRotation;
        klasyk = BraxGaraz.Klasyk(gameObject.name);
        dom = transform.position; domObrot = transform.rotation;
        idWynajmu = gameObject.name + " @ " + Mathf.RoundToInt(dom.x) + "," + Mathf.RoundToInt(dom.z);
        modelWynajmu = BraxGaraz.Model(gameObject.name);
        SetupEngineAudio();
    }

    void OnEnable()
    {
        if (Proxy) return;
        BraxInterakcje.Dodaj(this);
        StartIdleIfReady();
    }
    void OnDisable()
    {
        if (Proxy) return;
        BraxInterakcje.Usun(this);
        EmergencyExit();
        if (engineIdleSource) engineIdleSource.Stop();
        if (engineRevSource) engineRevSource.Stop();
    }

    public string Kontekst(Vector3 position)
    {
        if (Proxy) return helikopter.Kontekst(position);    // the AKCJA label while flying (BraxGymPlayer.Context asks the hook)
        if (driver)
            return "";      // żadnego napisu w aucie (właściciel 28.12.2026, 19:23)
        if (transition || !doorApproach) return "";
        if (tylkoSPKP)
        {
            if ((position-transform.position).sqrMagnitude > 36f * worldScale * worldScale) return "";
            var p = FindAnyObjectByType<BraxGymPlayer>();
            if (!DostepSPKP(p) || p.seat || p.vessel || p.championsCar) return "";
            if (busSPKP.PrzyDrzwiach(p.transform.position))
                return busSPKP.Zamkniete ? "OTWÓRZ DRZWI BOCZNE" : busSPKP.Otwarte ? "ZAMKNIJ DRZWI BOCZNE" : "ZMIEŃ KIERUNEK DRZWI";
            if (!busSPKP.Zamkniete || transform.InverseTransformPoint(p.transform.position).x >= 0f) return "";
        }
        if ((position - doorApproach.position).sqrMagnitude > interactionRadius * interactionRadius) return "";
        // 5.12 the car's own model on the button (the arena's cars are the owner's for driving; the salon's are bought there:
        // BraxChampionsSalonSprzedaz; the classics of the STAJNIA PRL are rented for an hour)
        if (klasyk)
            return BraxGaraz.Wynajety(idWynajmu)
                ? "WSIĄDŹ · " + BraxGaraz.Model(gameObject.name) + " · WYNAJEM · ZOSTAŁO " + (int)Math.Ceiling(BraxGaraz.Zostalo(idWynajmu)) + " MIN"
                : "WYNAJMIJ · " + BraxGaraz.Model(gameObject.name) + " · " + BraxGaraz.Stawka(gameObject.name) + " ZŁ / GODZ.";
        return "WSIĄDŹ · " + BraxGaraz.Model(gameObject.name);
    }

    public bool Wykonaj(Vector3 position)
    {
        if (Proxy) return helikopter.Wykonaj(position);
        if (driver)
        {
            if (!transition && !Trzymane && !Spada && (Mathf.Abs(speed) < .25f || Time.time - zablOd < .8f && Mathf.Abs(speed) < 4f * worldScale || Time.time - wstrzasOd < 1.6f && Mathf.Abs(speed) < 4f * worldScale))   /* 29.12, 00:25: "nie moge wyjsc z samochodu" - cios goryla popychal auto, a wysiasc wolno bylo tylko ze stojacego */
            {
                Vector3 exit;
                if (SafeExit(out exit)) StartCoroutine(Exit(exit));
                else Debug.LogWarning("A1_CAR_EXIT_PATH_ADVISORY: real ground or free player capsule missing");
            }
            return true;
        }
        if (transition || !doorApproach) return false;
        var player = FindAnyObjectByType<BraxGymPlayer>();
        if (tylkoSPKP)
        {
            if (!DostepSPKP(player)) return false;
            position = player.transform.position;
            if (busSPKP.PrzyDrzwiach(position)) return busSPKP.Przelacz(player);
            if (!busSPKP.Zamkniete || transform.InverseTransformPoint(position).x >= 0f) return false;
        }
        if ((position - doorApproach.position).sqrMagnitude > interactionRadius * interactionRadius) return false;
        if (!player || !player.body || !player.clips || !player.cityWorld ||
            player.cityWorld.area != "mistrzowie" || player.seat || player.vessel ||
            player.championsCar) return false;
        foreach (var name in new[] { "EnteringCar", "Driving", "ExitingCar" })
            if (!player.clips.GetClip(name))
            {
                Debug.LogWarning("A1_CAR_MIXAMO_REQUIRED: missing owner Brax clip " + name);
                return false;
            }
        if (klasyk && !BraxGaraz.Wynajety(idWynajmu))
        {
            if (!BraxGaraz.Wynajmij(idWynajmu, gameObject.name)) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3.5f); return true; }
            BraxChampionsGry.Pokaz(BraxGaraz.Model(gameObject.name) + " WYNAJĘTY NA GODZINĘ · " + BraxPortfel.Kwota(BraxGaraz.Stawka(gameObject.name)), 3f);
        }
        StartCoroutine(Board(player));
        return true;
    }

    public void Steer(Vector2 input)
    {
        if (Proxy) { helikopter.Steer(input); return; }
        control = Vector2.ClampMagnitude(input, 1f);
    }

    AudioSource CreateEngineSource(string name, AudioClip clip, bool loop)
    {
        var host = engineAudioAnchor ? engineAudioAnchor.gameObject : gameObject;
        var source = host.AddComponent<AudioSource>();
        source.name = name;
        source.clip = clip;
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = engineMinDistance;
        source.maxDistance = engineMaxDistance;
        source.dopplerLevel = .18f;
        source.spread = 35f;
        source.priority = 96;
        source.volume = 0f;
        return source;
    }

    void SetupEngineAudio()
    {
        if (!engineIdleClip || !engineRevClip)
        {
            Debug.LogWarning("A1_CAR_AUDIO_PENDING: Issue #30 requires real idle+rev recordings; binary clips are not assigned");
            return;
        }
        if (!engineAudioAnchor) engineAudioAnchor = transform;
        if (!engineIdleSource) engineIdleSource = CreateEngineSource("BRAXHORN engine | idle 3D", engineIdleClip, true);
        if (!engineRevSource) engineRevSource = CreateEngineSource("BRAXHORN V8 | 2200 rpm loop 3D", engineRevClip, true);
        if (!engineHighSource && engineHighClip) engineHighSource = CreateEngineSource("BRAXHORN V8 | 4800 rpm loop 3D", engineHighClip, true);
        StartIdleIfReady();
        Debug.Log("A1_CAR_AUDIO_READY idle=" + engineIdleClip.name + " rev=" + engineRevClip.name
            + " spatial=3D min=" + engineMinDistance.ToString("F1")
            + " max=" + engineMaxDistance.ToString("F1"));
    }

    void StartIdleIfReady()
    {
        if (!engineIdleSource || !engineIdleClip || engineIdleSource.isPlaying) return;
        engineIdleSource.pitch = 1f;
        engineIdleSource.volume = 0f;
        idleGain = 0f;
        engineRpm = V8IdleRpm;
        engineIdleSource.Play();
        if (engineRevSource && engineRevClip && !engineRevSource.isPlaying) engineRevSource.Play();
        if (engineHighSource && engineHighClip && !engineHighSource.isPlaying) engineHighSource.Play();
    }


    // Engine model (owner 9.11: "chodzi źle i źle się jeździ"): the old
    // Lada recording only moved its pitch +-7%, so 30 and 120 km/h sounded the
    // same. Now a 6-speed box turns REAL speed into rpm; three V8 loops are
    // pitched to that rpm and crossfaded in log-rpm, with real upshifts.
    const float V8IdleRpm = 850f, V8Redline = 6800f, V8Upshift = 6200f, V8Downshift = 3400f;
    static readonly float[] V8LoopRpm = { 850f, 2200f, 4800f };
    // real km/h at redline per gear (gear 6 reaches the 200 km/h limit at ~6000 rpm)
    static readonly float[] V8GearTopKph = { 0f, 62f, 98f, 134f, 168f, 198f, 228f };

    // Silnik pali dopiero, gdy kierowca siedzi i zamknął drzwi (właściciel 28.12.2026, 23:52: „auto się odpala przed wsiądzięciem”): chwila rozrusznika z tego samego nagrania, puszczonego wolno i szarpanego, potem obroty skaczą i opadają.
    float palOd = -1f; bool silnik; void Odpal() { if (!silnik && palOd < 0f) palOd = Time.unscaledTime; } void Zgas() { silnik = false; palOd = -1f; }
    void UpdateEngineAudio()
    {
        if (!engineIdleSource || !engineIdleClip) return;
        if (!driver) Zgas();
        if (palOd > 0f)
        {
            if (!engineIdleSource.isPlaying) StartIdleIfReady(); float tp = Time.unscaledTime - palOd; var roz = engineRevSource ? engineRevSource : engineIdleSource; engineIdleSource.volume = 0f; if (engineHighSource) engineHighSource.volume = 0f;
            roz.pitch = .46f + .05f * Mathf.Sin(tp * 57f) + .10f * tp; roz.volume = .42f * Mathf.Clamp01(tp * 14f) * (.50f + .50f * Mathf.Abs(Mathf.Sin(tp * 29f)));
            if (tp < .72f) return; palOd = -1f; silnik = true; engineRpm = 2150f; idleGain = .5f;
        }
        if (!engineIdleSource.isPlaying) StartIdleIfReady();

        float dt = Mathf.Max(.001f, Time.unscaledDeltaTime);
        float throttle = Mathf.Clamp01(Mathf.Abs(control.y));
        float kph = Mathf.Abs(SpeedKph);
        engineLoad = Mathf.MoveTowards(engineLoad, throttle, dt * (throttle > engineLoad ? 4f : 2.5f));

        // gearbox with hysteresis
        float GearRpm(int g) => kph / V8GearTopKph[g] * V8Redline;
        if (engineGear < 6 && GearRpm(engineGear) > V8Upshift) engineGear++;
        else if (engineGear > 1 && GearRpm(engineGear) < V8Downshift && GearRpm(engineGear - 1) < V8Upshift - 400f) engineGear--;
        if (kph < 3f) engineGear = 1;
        float rolling = Mathf.Max(V8IdleRpm * 1.15f, GearRpm(engineGear));
        float target = kph < 3f ? V8IdleRpm + engineLoad * 2600f : Mathf.Max(rolling, V8IdleRpm + engineLoad * 900f);
        if (!driver) target = V8IdleRpm;
        engineRpm = Mathf.MoveTowards(engineRpm, Mathf.Min(target, V8Redline),
            dt * (target > engineRpm ? 7000f : 9000f));

        float master = driver && silnik ? Mathf.Lerp(.42f, .86f, engineLoad) : 0f;
        idleGain = Mathf.MoveTowards(idleGain, master, dt / .25f);
        // log-rpm crossfade between the three loops
        float l = Mathf.Log(engineRpm);
        float l0 = Mathf.Log(V8LoopRpm[0]), l1 = Mathf.Log(V8LoopRpm[1]), l2 = Mathf.Log(V8LoopRpm[2]);
        float w0 = Mathf.Clamp01((l1 - l) / (l1 - l0));
        float w2 = engineHighSource ? Mathf.Clamp01((l - l1) / (l2 - l1)) : 0f;
        float w1 = Mathf.Clamp01(1f - w0 - w2);
        if (!engineRevSource) { w0 = 1f; w1 = 0f; w2 = 0f; }
        void Drive(AudioSource src, float weight, float loopRpm)
        {
            if (!src) return;
            src.volume = idleGain * Mathf.Sqrt(weight);           // equal-power crossfade
            src.pitch = Mathf.Clamp(engineRpm / loopRpm, .5f, 2.2f);
        }
        Drive(engineIdleSource, w0, V8LoopRpm[0]);
        Drive(engineRevSource, w1, V8LoopRpm[1]);
        Drive(engineHighSource, w2, V8LoopRpm[2]);
    }

    void Update()
    {
        if (Proxy) return;
        UpdateEngineAudio();
        if (klasyk) Wynajem();
#if UNITY_EDITOR || UNITY_STANDALONE
        if (driver && !transition && Input.GetKey(KeyCode.Space)) handbrakeUntil = Mathf.Max(handbrakeUntil, Time.time + .12f);
#endif
    }

    // the classic's rent: its time on the top panel while he drives it, a warning five minutes before the end; an hour over at
    // the wheel pays the next started hour by itself (the rental's rule) - short of money: the car stays his till he gets
    // out. Over and left: back to its bay in the stable once the player is 60 m from it and from the bay (not before his eyes).
    void Wynajem()
    {
        if (!driver && (transition || Time.unscaledTime < nastepnyWynajem)) return;
        double min = BraxGaraz.Zostalo(idWynajmu);
        string model = modelWynajmu;
        if (driver)
        {
            if (min <= 0.0 && Time.unscaledTime >= nastepnyWynajem)
            {
                nastepnyWynajem = Time.unscaledTime + 30f;
                if (BraxGaraz.Wynajmij(idWynajmu, gameObject.name)) BraxChampionsGry.Pokaz("WYNAJEM PRZEDŁUŻONY O GODZINĘ · " + model + " · " + BraxPortfel.Kwota(BraxGaraz.Stawka(gameObject.name)), 4f);
                else BraxChampionsGry.Pokaz("WYNAJEM MINĄŁ · " + BraxPortfel.Brak + " · ODSTAW AUTO", 4f);
                min = BraxGaraz.Zostalo(idWynajmu);
            }
            else if (min > 0.0 && min <= 5.0 && !ostrzezony)
            {
                ostrzezony = true;
                BraxChampionsGry.Pokaz("WYNAJEM · ZOSTAŁO 5 MIN · KOLEJNA GODZINA " + BraxGaraz.Stawka(gameObject.name) + " ZŁ", 4f);
            }
            if (min > 5.0) ostrzezony = false;
            int zostalo = min > 0.0 ? (int)Math.Ceiling(min) : 0;
            if (panelWynajmu == null || zostalo != panelMinut)    // the panel's text made once a minute (no garbage every frame)
            {
                panelMinut = zostalo;
                panelWynajmu = "STAJNIA PRL · WYNAJEM · " + model + (zostalo > 0 ? " · ZOSTAŁO " + zostalo + " MIN" : " · CZAS MINĄŁ");
            }
            if (!transition) BraxChampionsGry.Ustaw(panelWynajmu);
            return;
        }
        nastepnyWynajem = Time.unscaledTime + 2f;
        if (min > 0.0 || (transform.position - dom).sqrMagnitude < .25f) return;
        var g = BraxChampionsGry.Gracz;
        float daleko = 60f * Mathf.Max(.01f, worldScale);
        if (g && ((g.transform.position - transform.position).sqrMagnitude < daleko * daleko || (g.transform.position - dom).sqrMagnitude < daleko * daleko)) return;
        transform.SetPositionAndRotation(dom, domObrot);
        physicsBody.position = dom; physicsBody.rotation = domObrot;
        Debug.Log("BRAXHORN_WYNAJEM " + model + " wrócił na swoje miejsce w stajni PRL");
    }

    static float TransitionSeconds(AnimationClip clip)
        => clip ? Mathf.Clamp(clip.length, .45f, 3.4f) : 1f;

    static string BoneName(string raw)
    {
        string s = raw ?? "";
        int slash = s.LastIndexOf('/');
        if (slash >= 0) s = s.Substring(slash + 1);
        int pipe = s.LastIndexOf('|');
        if (pipe >= 0) s = s.Substring(pipe + 1);
        int colon = s.LastIndexOf(':');
        if (colon >= 0) s = s.Substring(colon + 1);
        s = s.Trim();
        if (s.StartsWith("mixamorig", StringComparison.OrdinalIgnoreCase))
            s = s.Substring("mixamorig".Length).TrimStart(':', '_', '-', '.', ' ');
        return s;
    }

    static Transform FindDriverHips(Transform root)
    {
        if (!root) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (string.Equals(BoneName(t.name), "Hips", StringComparison.OrdinalIgnoreCase))
                return t;
        return null;
    }

    IEnumerator MoveDoor(float target, float seconds)
    {
        if (!doorHinge) yield break; // No new pretend doors when source mesh is merged.
        float from = doorAngle;
        float duration = Mathf.Max(.1f, seconds);
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            doorAngle = Mathf.Lerp(from, target, Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / duration)));
            if (drzwiModelu) drzwiModelu.UstawKierowcy(-doorAngle / 65f); else doorHinge.localRotation = doorRest * Quaternion.AngleAxis(doorAngle, doorAxis);
            yield return null;
        }
        doorAngle = target;
        if (drzwiModelu) drzwiModelu.UstawKierowcy(-doorAngle / 65f); else doorHinge.localRotation = doorRest * Quaternion.AngleAxis(doorAngle, doorAxis);
    }

    // ---------------------------------------------------------------- getting in, driving, getting out (5.12.2026)
    // Owner, APK 88: "animacja wsiadania do samochodu jest tragiczna", "wszystko ma być zrobione perfekcyjnie". Before: the clip
    // (bone rotations only - BraxChampionsCarClips) played while the code slid the root along a curve from wherever Brax stood
    // to the seat and turned him over the whole time: the legs stepped on the spot while the body glided, the hips stayed at
    // standing height until a jump onto the seat, every car skipped the door pull (the scissor car's cut), the door opened by
    // itself. Now, the same owner clips, nothing new: Brax walks to the door with his own walk and turns where the clip begins;
    // the clip's measured hips height (BraxPojazdRuch) keeps his feet on the ground while the legs are straight and lets the
    // hips down onto the seat as the knees bend; the root is set once so the clip's own turn ends facing the seat (no spin at
    // either end); a hinged door opens while the hand pulls it (drzwiOtworzOd..Do of the clip) - only a scissor door or a car
    // without its own door skips the pull. Driving: the hands hold the wheel and turn it with the steering (BraxPose.Auto).
    public float drzwiOtworzOd = .16f, drzwiOtworzDo = .36f;   // a hinged door opens over this part of the entering clip
    public float kierownicaObrot = 85f;                        // the hands turn the wheel this far at full lock (degrees)
    Transform kolo, chwytL, chwytP; Quaternion koloSpoczynek;
    // 9.12 (owner 22:46: "Kierownica ma się kręcić"): the car's own steering wheel when its model has one on its own node
    // (BX_Kierownica: the wheel's centre, its +z along the column away from the driver) turns with the steering as the hands do
    public Transform kierownicaModelu;
    Quaternion kierownicaModeluSpoczynek; bool kierownicaModeluOk;
    /// <summary>A door on a vertical hinge that the hand pulls (not a scissor door lifting by itself, not a car without one).</summary>
    bool DrzwiZawiasowe => doorHinge && Mathf.Abs(Vector3.Dot(doorAxis.normalized, Vector3.up)) > .7f;
    static float Yaw(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 1e-8f ? 0f : Quaternion.LookRotation(v.normalized, Vector3.up).eulerAngles.y; }
    static float Gladko(float a, float b, float v) { if (b <= a) return v >= b ? 1f : 0f; float x = Mathf.Clamp01((v - a) / (b - a)); return x * x * (3f - 2f * x); }

    static Transform Kosc(Transform root, string nazwa)
    {
        if (!root) return null;
        foreach (var k in root.GetComponentsInChildren<Transform>(true))
            if (string.Equals(BoneName(k.name), nazwa, StringComparison.OrdinalIgnoreCase)) return k;
        return null;
    }

    /// <summary>The walkable ground under p (the car itself and the player left out); false when there is none.</summary>
    bool GruntPod(Vector3 p, out float y)
    {
        y = p.y;
        int n = Physics.RaycastNonAlloc(p + Vector3.up * 2f, Vector3.down, groundHits, 5f, ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore);
        bool jest = false; float best = float.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            var h = groundHits[i];
            if (!h.collider || h.collider.transform.IsChildOf(transform) || h.normal.y < .65f) continue;
            if (h.point.y > best) { best = h.point.y; jest = true; }
        }
        if (jest) y = best;
        return jest;
    }

    /// <summary>Brax walks (his own Walk clip, a calm 1.45 m/s) to the door's approach point, then turns on the spot to yaw.</summary>
    IEnumerator DoDrzwi(BraxGymPlayer p, Vector3 cel, float yaw)
    {
        var t = p.transform;
        float skala = Mathf.Max(.01f, worldScale);
        Vector3 droga = cel - t.position; droga.y = 0f;
        float y0 = t.position.y, cy = cel.y, calosc = Mathf.Max(.01f, droga.magnitude);
        if (GruntPod(cel, out float gy)) cy = gy;
        if (droga.magnitude > .2f * skala && p.clips.GetClip("Walk"))
        {
            p.clips.CrossFade("Walk", .2f, PlayMode.StopAll);
            float limit = Time.time + 5f;
            while (Time.time < limit)
            {
                droga = cel - t.position; droga.y = 0f;
                float zostalo = droga.magnitude;
                if (zostalo <= .03f * skala) break;
                Vector3 kier = droga / zostalo;
                t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(kier, Vector3.up), 540f * Time.deltaTime);
                Vector3 nast = t.position + kier * Mathf.Min(zostalo, 1.45f * skala * Time.deltaTime);
                nast.y = Mathf.Lerp(y0, cy, 1f - Mathf.Clamp01(zostalo / calosc));
                t.position = nast;
                yield return null;
            }
        }
        t.position = new Vector3(cel.x, cy, cel.z);
        if (p.clips.GetClip("Idle")) p.clips.CrossFade("Idle", .2f, PlayMode.StopAll);
        var docel = Quaternion.Euler(0f, yaw, 0f);
        for (float czas = 0f; czas < .6f && Quaternion.Angle(t.rotation, docel) > .5f; czas += Time.deltaTime)
        {
            t.rotation = Quaternion.RotateTowards(t.rotation, docel, 300f * Time.deltaTime);
            yield return null;
        }
        t.rotation = docel;
    }

    IEnumerator Board(BraxGymPlayer p)
    {
        if (!KierowcaSPKP(p)) yield break;
        transition = true;
        driver = p;
        p.championsCar = this;
        control = Vector2.zero;
        speed = 0f;
        travelDir = transform.forward;
        handbrakeUntil = 0f; steerInput = 0f;
        // the touch buttons SendMessage Command(key) to the player: this relay turns JUMP into the handbrake
        if (!p.GetComponent<BraxChampionsCarCommands>()) p.gameObject.AddComponent<BraxChampionsCarCommands>();
        // Owner 10.11 12:41: "nie ma żadnego hamulca ręcznego, żaden się przycisk nie pokazuje" - the city touch controls
        // hide every fight button (JUMP too) while driving, so the car draws its own HAMULEC button.
        if (!GetComponent<BraxChampionsCarHud>()) gameObject.AddComponent<BraxChampionsCarHud>().car = this;
        p.body.enabled = false;
        if (WysokieAuto && KosciWs(p.transform)) { yield return WsiadzTeren(p); yield break; }      // jeep na wyspie: BraxWsiadanieWyspa
        var t = p.transform;
        var clip = p.clips.GetClip("EnteringCar");
        var ruch = p.GetComponentInChildren<BraxPojazdRuch>(true);
        Transform hips = FindDriverHips(t);
        if (!hips)
            Debug.LogWarning("A1_CAR_DRIVER_HIPS_MISSING: fallback root-to-seat used; verify original Brax skeleton");
        // Owner 10.11 12:59 (video IMG_0865): "akurat do tego auta trzeba było skrócić animację, żeby było bez otwierania
        // drzwi". The Mixamo Entering Car clip (5.45 s) spends its first ~2 s reaching for and pulling a hinged door: only a
        // scissor door (it lifts by itself) or a car without its own door skips that part.
        bool zawiasowe = DrzwiZawiasowe;
        float skip = clip && !zawiasowe ? Mathf.Min(enterSkipSeconds, clip.length * .6f) : 0f;
        float duration = clip ? Mathf.Clamp(clip.length - skip, .45f, 6f) : TransitionSeconds(clip);
        float f0 = clip ? skip / clip.length : 0f;
        float[] biodra = ruch ? ruch.wejscieBiodra : null, obrot = ruch ? ruch.wejscieObrot : null;
        BraxPojazdRuch.Fazy(biodra, f0, true, out float siadaOd, out float siadaDo);
        float yawSiedzenia = Yaw(driverSeat.forward);
        float obrotStart = BraxPojazdRuch.Kat(obrot, f0), obrotKoniec = BraxPojazdRuch.Kat(obrot, 1f);
        float yawKorzenia = yawSiedzenia - obrotKoniec;                    // the clip's own turn ends facing the seat
        yield return DoDrzwi(p, doorApproach.position, yawKorzenia + obrotStart);
        // standing at the door: the hips stay where the rig puts them over the root (the clip turns bones only), so the root's
        // height decides where the hips are
        float podloze = t.position.y;
        float korzenBiodra = hips ? hips.position.y - t.position.y : .95f * Mathf.Max(.01f, worldScale);
        Vector3 biodraPoziomo = hips ? hips.position - t.position : Vector3.zero; biodraPoziomo.y = 0f;
        Vector3 startPoziomo = t.position, koniecPoziomo = driverSeat.position - biodraPoziomo;
        float biodraFotel = driverSeat.position.y;
        p.clips.CrossFade("EnteringCar", .14f, PlayMode.StopAll);
        if (clip && p.clips["EnteringCar"]) p.clips["EnteringCar"].time = skip;
        if (!zawiasowe) yield return MoveDoor(-65f, .25f);                  // scissor: lifts first; no door of its own: nothing
        bool drzwiOtwarte = !zawiasowe;
        for (float czas = 0f; czas < duration; czas += Time.deltaTime)
        {
            float f = f0 + (1f - f0) * Mathf.Clamp01(czas / duration);
            if (!drzwiOtwarte && f >= drzwiOtworzOd)
            {
                drzwiOtwarte = true;
                StartCoroutine(MoveDoor(-65f, Mathf.Max(.25f, (drzwiOtworzDo - drzwiOtworzOd) * (clip ? clip.length : 1f))));
            }
            // the crossfade into the clip: the root turns as the clip's own turn comes in - the body itself does not spin
            float yaw = yawKorzenia + obrotStart * (1f - Mathf.Clamp01(czas / .14f));
            float siad = Gladko(siadaOd, siadaDo, f);
            float wPoziomie = Gladko(Mathf.Max(f0, siadaOd - .12f), siadaDo, f);
            float biodraCel = Mathf.Lerp(podloze + korzenBiodra * BraxPojazdRuch.Probka(biodra, f, 1f), biodraFotel, siad);
            Vector3 poz = Vector3.Lerp(startPoziomo, koniecPoziomo, wPoziomie);
            poz.y = biodraCel - korzenBiodra;
            t.SetPositionAndRotation(poz, Quaternion.Euler(0f, yaw, 0f));
            yield return null;
        }
        // into the seat: the Driving clip comes in while the root turns by the clip's own last turn (no spin)
        // a player without a Driving clip (Patryk if his car moves did not import, 17.11) still drives - only the pose stays
        var driving = p.clips["Driving"];
        if (driving != null) { driving.wrapMode = WrapMode.Loop; p.clips.CrossFade("Driving", .3f, PlayMode.StopAll); }
        for (float czas = 0f; czas < .3f; czas += Time.deltaTime)
        {
            t.rotation = Quaternion.Euler(0f, yawKorzenia + obrotKoniec * Mathf.Clamp01(czas / .3f), 0f);
            if (hips) t.position += driverSeat.position - hips.position;
            yield return null;
        }
        // driverSeat is a HIPS target, not Brax's root/feet target.
        // Parenting the character root directly to the seat put a tall Brax on the roof.
        t.SetParent(driverSeat, true);
        t.localRotation = Quaternion.identity;
        if (hips) t.position += driverSeat.position - hips.position;
        else t.localPosition = Vector3.zero;
        yield return null;
        if (hips) t.position += driverSeat.position - hips.position;
        yield return MoveDoor(0f, .35f);
        UstawKierownice(p);
        transition = false; Odpal();
        float hipError = hips ? Vector3.Distance(hips.position, driverSeat.position) : -1f;
        Debug.Log("A1_CAR_BOARDED: original owner car_rev + original Brax Mixamo Driving"
            + " hipsAnchored=" + (hips != null) + " hipSeatError=" + hipError.ToString("F3") + "m door=" + (zawiasowe ? "hinged" : doorHinge ? "scissor" : "none")
            + " measured=" + (ruch != null) + " sits=" + siadaOd.ToString("F2") + "-" + siadaDo.ToString("F2"));
    }

    /// <summary>The wheel the hands hold: where the Driving clip puts the hands, a point between them (the wheel's centre) and the
    /// column's axis toward the chest; the grips turn about it with the steering (BraxPose.Auto reaches them with the arms).</summary>
    void UstawKierownice(BraxGymPlayer p)
    {
        var lewa = Kosc(p.transform, "LeftHand"); var prawa = Kosc(p.transform, "RightHand");
        var klatka = Kosc(p.transform, "Spine2"); if (!klatka) klatka = Kosc(p.transform, "Spine1");
        if (!lewa || !prawa || !klatka) { Debug.LogWarning("A1_CAR_WHEEL_HANDS: hand or chest bone missing - the Driving clip's hands stay as they are"); return; }
        if (!kolo)
        {
            kolo = new GameObject("kierownica (dłonie kierowcy)").transform; kolo.SetParent(driverSeat, false);
            chwytL = new GameObject("chwyt lewy").transform; chwytL.SetParent(kolo, false);
            chwytP = new GameObject("chwyt prawy").transform; chwytP.SetParent(kolo, false);
        }
        Vector3 srodek = (lewa.position + prawa.position) * .5f, os = srodek - klatka.position;
        if (os.sqrMagnitude < 1e-6f) os = transform.forward;
        kolo.SetPositionAndRotation(srodek, Quaternion.LookRotation(os.normalized, transform.up));
        koloSpoczynek = kolo.localRotation;
        chwytL.position = lewa.position; chwytP.position = prawa.position;
        var pose = BraxPose.Get(p);
        pose.Set(BraxPose.Mode.Auto, transform); pose.klip = true; pose.SetGrips(chwytL, chwytP);
    }

    // 26.12, 21:48 (wyspa): przy drzwiach leży kłoda albo ziemia lekko się wznosi i nie dało się wysiąść. Próbowane po kolei: przy drzwiach, krok dalej, z tyłu, druga strona
    bool SafeExit(out Vector3 feet)
    {
        var d = doorApproach.position; var bok = transform.InverseTransformPoint(d); var od = (transform.right * Mathf.Sign(bok.x)); float w = Mathf.Max(.01f, worldScale);
        foreach (var m in new[] { d, d + od * (.7f * w), d - transform.forward * (1.1f * w), d + od * (.7f * w) - transform.forward * (1.4f * w), d + transform.forward * (1.3f * w) + od * (.4f * w), d - od * (Mathf.Abs(bok.x) * 2f * Mathf.Abs(transform.lossyScale.x)) }) if (WolneMiejsce(m, out feet)) return true;
        // przy samych drzwiach stoi porecz albo skala: najblizsze wolne miejsce dookola auta (wlasciciel 29.12.2026, 01:39: „zaklinowalem sie, nie moge wyjsc z samochodu”)
        for (float r = 1.5f; r < 4.6f; r += .5f) for (int i = 0; i < 16; i++) { float a = i * 22.5f * Mathf.Deg2Rad; var m = transform.position + (transform.right * (Mathf.Sign(bok.x) * Mathf.Cos(a)) + transform.forward * Mathf.Sin(a)) * (r * w); m.y = d.y; if (WolneMiejsce(m, out feet) && Mathf.Abs(feet.y - d.y) < 1.6f * w) return true; }
        feet = d; return false;
    }
    float zablOd = -9f;
    bool WolneMiejsce(Vector3 gdzie, out Vector3 feet)
    {
        feet = gdzie;
        if (!driver || !driver.body) return false;
        float radius = driver.body.radius;
        float height = driver.body.height;
        // A visible car and real terrain are allowed physics. No hidden walls.
        // Find real walkable terrain just outside the actual driver-side door.
        int n = Physics.RaycastNonAlloc(feet + Vector3.up * 2f,
            Vector3.down, groundHits, 5f, ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore);
        bool ground = false;
        float best = float.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            var h = groundHits[i];
            if (!h.collider || h.collider.transform.IsChildOf(transform) || h.normal.y < .65f) continue;
            if (h.point.y > best) { best = h.point.y; ground = true; }
        }
        if (!ground) return false;
        feet.y = best + .04f;
        int overlaps = Physics.OverlapCapsuleNonAlloc(
            feet + Vector3.up * radius,
            feet + Vector3.up * (height - radius),
            radius, overlapScratch, ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < overlaps; i++)
        {
            var c = overlapScratch[i];
            if (!c || c.transform.IsChildOf(transform)) continue;
            if (c is TerrainCollider || c.bounds.max.y < feet.y + .45f * Mathf.Max(.01f, worldScale)) continue;   // łagodny grunt i niska kłoda nie zamykają drogi
            return false;
        }
        return true;
    }
    readonly Collider[] overlapScratch = new Collider[24];

    IEnumerator Exit(Vector3 spot)
    {
        if (WysokieAuto && driver && KosciWs(driver.transform) && WolneMiejsce(W_(WsStoi.x, 0f, WsStoi.z), out var wolne)) { yield return WysiadzTeren(driver, wolne); yield break; }
        transition = true;
        control = Vector2.zero;
        speed = 0f;
        var p = driver;
        var t = p.transform;
        BraxPose.Get(p).Set(BraxPose.Mode.None, null); Zgas();             // the hands let go of the wheel, the engine stops first
        // 5.12 (owner, APK 88): the reverse of getting in - the hips rise from the seat as the legs straighten (the clip's
        // measured height, BraxPojazdRuch), the body moves out while it stands up, the feet land on the ground at the door; the
        // root takes the clip's own turn over as Idle comes in (before: a glide out, then a snap to the car's heading)
        var clip = p.clips.GetClip("ExitingCar");
        var ruch = p.GetComponentInChildren<BraxPojazdRuch>(true);
        Transform hips = FindDriverHips(t);
        float[] biodra = ruch ? ruch.wyjscieBiodra : null, obrot = ruch ? ruch.wyjscieObrot : null;
        BraxPojazdRuch.Fazy(biodra, 0f, false, out float wstajeOd, out float wstajeDo);
        float yawSiedzenia = Yaw(driverSeat.forward);
        float obrotStart = BraxPojazdRuch.Kat(obrot, 0f), obrotKoniec = BraxPojazdRuch.Kat(obrot, 1f);
        float yawKorzenia = yawSiedzenia - obrotStart;
        yield return MoveDoor(-65f, .35f);
        t.SetParent(null, true);
        float korzenBiodra = hips ? hips.position.y - t.position.y : .95f * Mathf.Max(.01f, worldScale);
        float biodraFotel = hips ? hips.position.y : t.position.y + korzenBiodra;
        float podloze = spot.y;
        Vector3 startPoziomo = t.position, koniecPoziomo = spot;
        float duration = clip ? Mathf.Clamp(clip.length, .45f, 6f) : TransitionSeconds(clip);
        p.clips.CrossFade("ExitingCar", .16f, PlayMode.StopAll);
        for (float czas = 0f; czas < duration; czas += Time.deltaTime)
        {
            float f = Mathf.Clamp01(czas / duration);
            float yaw = yawSiedzenia - obrotStart * Mathf.Clamp01(czas / .16f);
            float wstal = Gladko(wstajeOd, wstajeDo, f);
            float wPoziomie = Gladko(wstajeOd, Mathf.Min(1f, wstajeDo + .12f), f);
            float biodraCel = Mathf.Lerp(biodraFotel, podloze + korzenBiodra * BraxPojazdRuch.Probka(biodra, f, 1f), wstal);
            Vector3 poz = Vector3.Lerp(startPoziomo, koniecPoziomo, wPoziomie);
            poz.y = biodraCel - korzenBiodra;
            t.SetPositionAndRotation(poz, Quaternion.Euler(0f, yaw, 0f));
            yield return null;
        }
        // standing outside: Idle comes in while the root takes over the clip's last turn (no spin)
        p.clips.CrossFade("Idle", .3f, PlayMode.StopAll);
        for (float czas = 0f; czas < .3f; czas += Time.deltaTime)
        {
            t.rotation = Quaternion.Euler(0f, yawKorzenia + obrotKoniec * Mathf.Clamp01(czas / .3f), 0f);
            yield return null;
        }
        t.SetPositionAndRotation(spot, Quaternion.Euler(0f, yawKorzenia + obrotKoniec, 0f));
        p.championsCar = null;
        p.body.enabled = true;
        driver = null;
        yield return MoveDoor(0f, .35f);
        transition = false;
        Debug.Log("A1_CAR_EXITED: original owner Mixamo Exiting Car measured=" + (ruch != null) +
                  " stands=" + wstajeOd.ToString("F2") + "-" + wstajeDo.ToString("F2"));
    }

    // Called by the EXISTING Reset command and on scene unload; never leave
    // the player's CharacterController disabled or parented to an old car.
    public void EmergencyExit()
    {
        if (Proxy) { helikopter.EmergencyExit(); return; }
        StopAllCoroutines(); wsT = -1f;
        if (driver)
        {
            var p = driver;
            BraxPose.Get(p).Set(BraxPose.Mode.None, null);
            p.transform.SetParent(null, true);
            p.championsCar = null;
            if (p.body) p.body.enabled = true;
            if (p.clips && p.clips.GetClip("Idle")) p.clips.Play("Idle");
        }
        driver = null; speed = 0f; control = Vector2.zero; steerInput = 0f; transition = false;
        revArmed = true;
        if (engineRevSource) engineRevSource.Stop();
        if (doorHinge) { doorHinge.localRotation = doorRest; doorAngle = 0; if (drzwiModelu) drzwiModelu.UstawKierowcy(0f); }
    }

    // One tyre contact: the real surface under this probe that is closest to the
    // current road height, accepting a climb of at most climbStep and a drop of
    // at most maxGroundStep (kerb down, ramp, parking edge).
    bool ProbeGround(Vector3 probe, float expectedGroundY, out float surfaceY)
    {
        surfaceY = expectedGroundY;
        float bestDelta = float.PositiveInfinity;
        int n = Physics.RaycastNonAlloc(probe + Vector3.up * groundProbeReach,
            Vector3.down, groundHits, groundProbeReach * 2f,
            ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var hit = groundHits[i];
            if (!hit.collider || hit.collider.transform.IsChildOf(transform) || hit.normal.y < .55f) continue;
            float rise = hit.point.y - expectedGroundY;
            if (rise > climbStep + .02f || rise < -maxGroundStep) continue;
            float deltaY = Mathf.Abs(rise);
            if (deltaY >= bestDelta) continue;
            bestDelta = deltaY;
            surfaceY = hit.point.y;
        }
        return bestDelta < float.PositiveInfinity;
    }

    Quaternion przechylCel = Quaternion.identity, przechylTeraz = Quaternion.identity;
    bool DriveableGround(Vector3 next, Quaternion nextRotation, out Vector3 groundPosition)
    {
        groundPosition = next;
        // Compare road height with the current tyre/chassis bottom, not with the vehicle pivot.
        float currentPivotY = physicsBody ? physicsBody.position.y : transform.position.y;
        float expectedGroundY = currentPivotY - groundPivotOffset;
        Vector3 scale = transform.lossyScale;
        float halfX = bodyCollider ? bodyCollider.size.x * .32f * Mathf.Abs(scale.x) : .5f;
        float halfZ = bodyCollider ? bodyCollider.size.z * .32f * Mathf.Abs(scale.z) : 1f;
        Vector3 right = nextRotation * Vector3.right * halfX;
        Vector3 forward = nextRotation * Vector3.forward * halfZ;
        // Four tyre contacts + centre. The chassis rests on the HIGHEST supported
        // contact, so a front wheel on the kerb lifts the car instead of the
        // old "closest to the road" rule that pushed the bumper into the kerb.
        int supported = 0;
        float highest = float.NegativeInfinity;
        // 29.12.2026 (właściciel 20:22, zdjęcie): jedno koło na krawężniku podnosiło całe auto poziomo i wisiało nad jezdnią. Teraz auto siada na czterech kołach: wysokość to ich średnia, a różnice robią przechył
        float srodekY = 0f; int kol = 0; float yPP = 0f, yPL = 0f, yTP = 0f, yTL = 0f; bool jPP = ProbeGround(next + right + forward, expectedGroundY, out yPP), jPL = ProbeGround(next - right + forward, expectedGroundY, out yPL), jTP = ProbeGround(next + right - forward, expectedGroundY, out yTP), jTL = ProbeGround(next - right - forward, expectedGroundY, out yTL);
        if (jPP) { kol++; srodekY += yPP; highest = Mathf.Max(highest, yPP); } if (jPL) { kol++; srodekY += yPL; highest = Mathf.Max(highest, yPL); } if (jTP) { kol++; srodekY += yTP; highest = Mathf.Max(highest, yTP); } if (jTL) { kol++; srodekY += yTL; highest = Mathf.Max(highest, yTL); }
        supported = kol; if (kol == 0 && ProbeGround(next, expectedGroundY, out float ySr)) { supported = 1; highest = srodekY = ySr; kol = 1; }
        if (supported == 0) return false;
        srodekY /= kol; if (!jPP) yPP = srodekY; if (!jPL) yPL = srodekY; if (!jTP) yTP = srodekY; if (!jTL) yTL = srodekY;
        przechylCel = kol < 3 ? Quaternion.identity : Quaternion.Euler(Mathf.Clamp(Mathf.Atan2((yTP + yTL - yPP - yPL) * .5f, 2f * halfZ) * Mathf.Rad2Deg, -22f, 22f), 0f, Mathf.Clamp(Mathf.Atan2((yPP + yTP - yPL - yTL) * .5f, 2f * halfX) * Mathf.Rad2Deg, -18f, 18f));
        // auto nie wjeżdża pod wodę (właściciel 26.12, 20:55: jeep stał na dnie jeziora): do pół koła jedzie, głębiej staje; wycofać się może zawsze
        if (BraxWyspaGra.Woda(next, out float tafla) && tafla - highest > .85f && highest <= expectedGroundY + .01f) return false;
        float targetPivotY = srodekY + groundPivotOffset;
        float rate = targetPivotY > currentPivotY ? climbRate : dropRate;
        groundPosition.y = Mathf.MoveTowards(currentPivotY, targetPivotY, rate * Time.fixedDeltaTime);
        return true;
    }

    bool ObstacleOnVisibleCarPath(Vector3 advance, Quaternion nextRotation, out RaycastHit blocker)
    {
        blocker = default;
        if (advance.sqrMagnitude < .000001f || !bodyCollider) return false;
        Vector3 scale = transform.lossyScale;
        Vector3 absScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        var half = Vector3.Scale(bodyCollider.size * .5f, absScale);
        float skin = Mathf.Max(.03f, collisionSkin);
        half.x = Mathf.Max(.12f, half.x - skin);
        half.z = Mathf.Max(.20f, half.z - skin);
        // Sweep only the part of the body ABOVE the climbable step. A kerb,
        // parking stop or lowered crossing edge is handled by the tyre probes;
        // walls, poles, bollards, benches, trees and buildings still block.
        float fullHalfY = half.y;
        float bottom = -fullHalfY + Mathf.Max(Prog, skin);
        float top = fullHalfY - skin;
        if (top - bottom < .24f) bottom = top - .24f;
        half.y = (top - bottom) * .5f;
        Vector3 localCenter = Vector3.Scale(bodyCollider.center, scale);
        var center = physicsBody.position + nextRotation * localCenter + Vector3.up * ((top + bottom) * .5f);
        int count = Physics.BoxCastNonAlloc(center, half,
            advance.normalized, obstacleHits, nextRotation, advance.magnitude + skin,
            ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = obstacleHits[i];
            if (!hit.collider || hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.normal.y > .70f) continue; // real road/floor, not a wall
            if (Niskie(hit.collider)) continue;
            blocker = hit;
            return true;
        }
        return false;
    }

    static string V(Vector3 v)
        => "(" + v.x.ToString("F2") + "," + v.y.ToString("F2") + "," + v.z.ToString("F2") + ")";

    void LogDriveBlock(string reason, Vector3 next, RaycastHit blocker)
    {
        if (Time.unscaledTime < nextBlockDiagnostic) return;
        nextBlockDiagnostic = Time.unscaledTime + .35f;
        if (blocker.collider)
        {
            var c = blocker.collider;
            var b = c.bounds;
            string parent = c.transform.parent ? c.transform.parent.name : "<root>";
            Debug.LogWarning("A1_CAR_DRIVE_BLOCK reason=" + reason
                + " carPos=" + V(transform.position) + " next=" + V(next)
                + " speedKph=" + SpeedKph.ToString("F1")
                + " collider=" + c.name + " instance=" + c.Numer()
                + " layer=" + c.gameObject.layer + " parent=" + parent
                + " point=" + V(blocker.point) + " normal=" + V(blocker.normal)
                + " distance=" + blocker.distance.ToString("F3")
                + " boundsCenter=" + V(b.center) + " boundsSize=" + V(b.size));
        }
        else
            Debug.LogWarning("A1_CAR_DRIVE_BLOCK reason=" + reason
                + " carPos=" + V(transform.position) + " next=" + V(next)
                + " speedKph=" + SpeedKph.ToString("F1")
                + " groundProbeReach=" + groundProbeReach.ToString("F2")
                + " maxGroundStep=" + maxGroundStep.ToString("F2"));
    }

    void FixedUpdate()
    {
        if (Spada && physicsBody && bodyCollider) { KrokUpadku(Time.fixedDeltaTime); return; }
        if (Trzymane) { if (Time.time - chwOd > 1.5f) Pusc(true); return; }      // w rękach goryla: kierownica i gaz nic nie dają
        if (Proxy || !driver || transition || !physicsBody || !bodyCollider) return;
        if (!KierowcaSPKP(driver)) { speed = 0f; control = Vector2.zero; steerInput = 0f; return; }
        float dt = Time.fixedDeltaTime;
        bool handbrake = HandbrakeOn;
        float deflection = control.magnitude;
        // forward share of the push: up to ~55 degrees off straight counts in full, a pure sideways push gives no gas
        float forward = deflection < .08f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, .58f, Mathf.Abs(control.y) / deflection));
        float amount = deflection < .08f ? 0f : Mathf.Pow(Mathf.Clamp01((deflection - .08f) / .92f), throttleCurve) * forward;
        float target = handbrake || amount <= 0f ? 0f
            : control.y >= 0f ? amount * maxSpeed : -amount * reverseMaxSpeed;
        bool changingDirection = speed * target < 0f;
        float launch = Mathf.Lerp(1f, topEndAccelerationFactor,
            Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(.01f, maxSpeed)));
        float rate = handbrake ? braking * handbrakeBrakeFactor
            : changingDirection ? braking
            : Mathf.Abs(target) < Mathf.Abs(speed) ? coastDecel : acceleration * launch;
        speed = Mathf.MoveTowards(speed, target, rate * dt);

        float speed01 = Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(.01f, maxSpeed));
        float steerFactor = Mathf.Lerp(1f, highSpeedSteerFactor, speed01 * speed01);
        bool sliding = handbrake && Mathf.Abs(speed) > 2f * Mathf.Max(.01f, worldScale);
        float raw = Mathf.Clamp(control.x, -1f, 1f);
        float shaped = Mathf.Abs(raw) < steerDeadZone ? 0f
            : Mathf.Sign(raw) * Mathf.Pow((Mathf.Abs(raw) - steerDeadZone) / (1f - steerDeadZone), steerCurve);
        bool easing = Mathf.Abs(shaped) < Mathf.Abs(steerInput) || shaped * steerInput < 0f;
        steerInput = Mathf.MoveTowards(steerInput, shaped, (easing ? steerReturn : steerRate) * dt);
        float yaw = steerInput * maxSteer * steerFactor * (sliding ? driftSteerBoost : 1f);
        float turn = speed / Mathf.Max(1f, wheelbase) * Mathf.Tan(yaw * Mathf.Deg2Rad);
        float scale = Mathf.Max(.01f, worldScale);
        float maxTurn = lateralGrip * scale * (sliding ? driftLateralFactor : 1f) / Mathf.Max(.5f * scale, Mathf.Abs(speed));
        // the cap on the turn: calm at town speeds (lowSpeedYawRate up to lowYawKph), the full maxYawRate from fullYawKph
        float yawCap = Mathf.Lerp(Mathf.Min(lowSpeedYawRate, maxYawRate), maxYawRate, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lowYawKph, fullYawKph, SpeedKph)));
        maxTurn = Mathf.Min(maxTurn, yawCap * Mathf.Deg2Rad * (sliding ? driftLateralFactor : 1f));
        turn = Mathf.Clamp(turn, -maxTurn, maxTurn);
        bool teren = WTerenie;
        var nextRotation = Quaternion.Euler(0f, physicsBody.rotation.eulerAngles.y, 0f) * Quaternion.Euler(0, turn * Mathf.Rad2Deg * dt, 0);
        // The car travels along travelDir, which follows the body heading at the tyres' grip rate: instantly on
        // grip, slowly with the handbrake pulled -> the body swings round while the car keeps sliding (drift).
        Vector3 heading = nextRotation * Vector3.forward;
        if (travelDir.sqrMagnitude < .5f) travelDir = heading;
        travelDir = Vector3.Slerp(travelDir, heading, 1f - Mathf.Exp(-(sliding ? driftGrip : normalGrip) * dt)).normalized;
        Vector3 delta = travelDir * speed * dt;
        var next = physicsBody.position + delta;

        RaycastHit blocker = default; Vector3 grounded = next; bool hasGround, blocked;
        if (teren) { bool jedzie = KrokTerenu(delta, nextRotation, turn, dt, out string powod, out blocker); hasGround = jedzie || powod == "obstacle"; blocked = !jedzie; if (Spada) return; }
        else { hasGround = DriveableGround(next, nextRotation, out grounded); blocked = hasGround && ObstacleOnVisibleCarPath(delta, nextRotation, out blocker); }
        if (!hasGround || blocked)
        {
            zablOd = Time.time; if (teren && hasGround) Odskocz(nextRotation, dt); speed = Mathf.MoveTowards(speed, 0f, braking * dt);
            LogDriveBlock(hasGround ? "obstacle" : "ground", next, blocker);
            return;
        }

        if (!teren) { przechylTeraz = Quaternion.Slerp(przechylTeraz, przechylCel, 1f - Mathf.Exp(-11f * dt)); physicsBody.MoveRotation(nextRotation * przechylTeraz); physicsBody.MovePosition(grounded); }
        // Prędkość jest podana w skali świata K, promień koła w metrach modelu.
        wheelAngle += speed * dt * Mathf.Rad2Deg / (promienToczenia * Mathf.Max(.01f, worldScale));
        foreach (var wheel in rollingWheels)
            if (wheel) wheel.localRotation = Quaternion.Euler(wheelAngle, 0, 0);
        foreach (var wheel in steeringWheels)
            if (wheel) wheel.localRotation = Quaternion.Euler(0, yaw, 0);
        // 5.12: the wheel the hands hold turns with the steering (right = clockwise as the driver sees it)
        if (kolo) kolo.localRotation = koloSpoczynek * Quaternion.AngleAxis(-steerInput * kierownicaObrot, Vector3.forward);
        if (kierownicaModelu)
        {
            if (!kierownicaModeluOk) { kierownicaModeluSpoczynek = kierownicaModelu.localRotation; kierownicaModeluOk = true; }
            kierownicaModelu.localRotation = kierownicaModeluSpoczynek * Quaternion.AngleAxis(-steerInput * kierownicaObrot, Vector3.forward);
        }
    }
}

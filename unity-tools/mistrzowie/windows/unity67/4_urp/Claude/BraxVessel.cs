using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pojazd wodny gracza (skuter, motorówka, jacht) — decyzja właściciela 31.10 i 2.11 („ma być możliwość pływania skuterem
/// i jachtem”): przy pomoście AKCJA „WSIĄDŹ”, jazda joystickiem (y = gaz / wsteczny, x = ster), AKCJA „WYSIĄDŹ” przy pomoście
/// lub brzegu (np. pomost wyspy). Prosta fizyka łodzi: przyspieszenie i opór, poślizg boczny w zakręcie, przechył (skuter
/// i motorówka do środka zakrętu, jacht lekko na zewnątrz), dziób unosi się przy rozpędzaniu i wchodzeniu w ślizg, kołysanie
/// na tych samych falach co shader wody (HarbourWater: SwellPhase). Fala dziobowa i ślad za rufą to siatki z pianą
/// (shader Braxhorn/NabrzezePiana) — siła zależy od prędkości, bez cząsteczek. Ląd, pomosty i boje kąpieliska zatrzymują
/// łódź (promienie przed dziobem i przy burtach). Stawiany z kodu w BraxNabrzezeMarina.
/// </summary>
public sealed class BraxVessel : MonoBehaviour
{
    public static readonly List<BraxVessel> All = new List<BraxVessel>();

    public string label = "SKUTER";
    public float waterY = -1.7f;
    public float draft = .22f;            // dodatkowe zanurzenie korzenia (model ustawiony już na swoim zanurzeniu)
    public float maxSpeed = 11f;          // m/s
    public float accel = 5f;              // m/s²
    public float turnRate = 70f;          // stopni/s przy pełnym sterze i prędkości przelotowej
    public float length = 3f, width = 1.2f;
    public Vector3 seat = new Vector3(0, .9f, -.2f);   // miejsce gracza (lokalnie, względem środka pojazdu)
    public bool sit = true;               // skuter/motorówka: siedzi (BraxPose.Ride); jacht: stoi za sterem
    public float sitLower = .95f;         // biodra 0,95 m nad stopami → korzeń postaci niżej o tyle przy siedzeniu
    public Vector3 moor;                  // gdzie pojazd stoi zacumowany
    public float moorYaw;
    public Vector3 wejscie;               // miejsce wejścia (lokalnie): przy burcie od pomostu albo za rufą; zero = środek
    public Renderer[] fale = new Renderer[0];   // fala dziobowa i ślad za rufą (siatki z pianą)
    // 5.12 Miasto Mistrzów (owner after APK 88: "motorówki animacja zła jest, nie siedzi za sterem" - he sat on the rear sun pad,
    // in the middle of the boat): the motorboat's seat is where the driver's HIPS go, on the cushion of the real driver's seat
    // behind the real wheel (BraxChampionsHarbour measures both in the owner's Riva GLB), and the hands hold the wheel's rim
    // at 10 and 2 (leftGrip / rightGrip). He sits in his own Driving clip (the owner's Mixamo Driving.fbx, as in the region's
    // car and helicopter); the root follows the clip's hips onto the seat, the pose leans him to the wheel (BraxPose.Kierowca).
    public bool hipsSeat;
    public Transform leftGrip, rightGrip;
    // 5.12 the yacht one walks on (owner: "jachty ... jak wskakuję na dolny pokład kolizji nie ma", "drabinka albo schody na
    // górę", "ustawić prawidłowo kamerę jak Brax steruje jachtem"): her decks are solid and joined by stairs
    // (BraxChampionsJacht), her helm stands on the flybridge - STERUJ only there (wejscie = the helm, within 1.8 units of its
    // height, not from the deck under it), ZEJDŹ ZE STERU stands him beside the seat (wyjscie) where he can walk her decks,
    // the wheel (kolo) turns with the helm, the gangway at her stern (trap) is out while she lies at her berth, and she
    // lies still (kolysanie: the share of the small boats' rocking her 40 m hull keeps).
    public bool pokladChodzony;
    public bool waterBoard, waterLadder;
    public bool sterZRufy; // MM 02: powrót do steru także z platformy po wejściu po drabince
    public Vector3 waterLip;
    public float wGlabPlatformy = .50f;   // standing feet measured forward from the original lip
    public float odsuniecieDrabinki;      // fitted rung behind the platform lip, in local world units
    public Vector3 wejscieZKei;           // Fixed world-space access point on the original pontoon.
    public const float PredkoscPostoju = .5f;
    bool hamowanie;
    public string AkcjaSternika => Mathf.Abs(speed) > PredkoscPostoju
        ? "ZATRZYMAJ ŁÓDŹ" : waterBoard ? "PUŚĆ STER" : "ZEJDŹ ZE STERU";
    public Vector3 wyjscie;
    public Transform kolo;
    // 10.12 a jet ski's handlebars turn about 30 degrees either way (a boat's wheel 110): BraxChampionsHarbour sets it per craft
    public float koloKat = 110f;
    // 9.12 (owner 23:12: "Śmigło, żeby się ruszało"): the motorboat's screws (their nodes' z along the shaft) turn with her speed,
    // the pair counter-rotating as twin drives do; idling while she is driven and stands, still at her berth
    public Transform[] sruby = new Transform[0];
    Quaternion[] srubyBaza; float srubyKat;
    public GameObject trap;
    public float kolysanie = 1f;
    Quaternion koloBaza; bool koloOk; float koloSter;

    public string kodYachtClub;
    public Vector3 pokladV6;
    public bool Occupied { get { return rider; } }
    public float Speed { get { return speed; } }
    BraxGymPlayer rider;
    UnityEngine.SceneManagement.Scene riderScene;
    float speed, yawVel, baseYaw, side, pitchS, rollS, heave;
    Vector3 home; bool homed;
    MaterialPropertyBlock mpb;
    static readonly int MocId = Shader.PropertyToID("_Moc"), BiegId = Shader.PropertyToID("_Bieg");

    void OnEnable() { All.Add(this); if (!homed) { homed = true; home = transform.position; baseYaw = transform.eulerAngles.y; } }
    void OnDisable() { All.Remove(this); }

    /// <summary>Wysokość fali jak w HarbourWater.shader (SwellPhase + amplitudy).</summary>
    public static float Wave(float x, float z, float t)
    {
        float qx = x - 84f, qz = z - 60f;
        float p0 = (qx * .84f + qz * .5426f) * .84f - t * .65f;
        float p1 = (qx * -.4191f + qz * .9079f) * 1.46f - t * .92f;
        return Mathf.Sin(p0) * .10f + Mathf.Sin(p1) * .06f;
    }

    public Vector3 BoardingPoint { get { return wejscie == Vector3.zero ? transform.position : transform.TransformPoint(wejscie); } }

    public static BraxVessel Nearest(Vector3 p, float max)
    {
        BraxVessel best = null; float bd = max;
        foreach (var v in All)
        {
            if (!v || v.rider) continue;
            bool wyspa=BraxIsolaDoro.Pomost(v,out var pomost);
            if (v.pokladV6 == Vector3.zero && (wyspa || (v.wejscieZKei != Vector3.zero && (v.transform.position-v.moor).sqrMagnitude<9f)))
            {
                var zKei = (wyspa ? pomost : v.wejscieZKei) - p;
                if (Mathf.Abs(zKei.y)<1.8f)
                {
                    zKei.y=0f;
                    if (zKei.magnitude<bd) { bd=zKei.magnitude; best=v; }
                }
            }
            if (v.pokladChodzony && Mathf.Abs(v.BoardingPoint.y - p.y) > 1.8f) continue;     // the helm, not the deck under it
            var d = v.BoardingPoint - p; d.y = 0;
            if (d.magnitude < bd) { bd = d.magnitude; best = v; }
        }
        return best;
    }

    public void Board(BraxGymPlayer player)
    {
        if (rider || !player) return;
        if (!string.IsNullOrEmpty(kodYachtClub) && !PortMistrzow.Wejdz(kodYachtClub,player,
            (transform.position-moor).sqrMagnitude>=9f)) return;
        rider = player;
        riderScene = player.gameObject.scene;   // obszary doczytywane (1.11): po zejściu gracz wraca do swojej sceny
        player.vessel = this;
        player.body.enabled = false;
        player.transform.SetParent(transform, true);
        speed = 0; yawVel = 0; side = 0; hamowanie = false;
        if (trap) trap.SetActive(false);                                                    // the gangway comes in
        if (sit && hipsSeat)
        {
            player.transform.localRotation = Quaternion.identity;
            StartCoroutine(ZaSterem(player));
        }
        else
        {
            player.transform.localPosition = sit ? seat - Vector3.up * sitLower : seat;
            player.transform.localRotation = Quaternion.identity;
            if (sit) BraxPose.Get(player).Set(label == "MOTORÓWKA" ? BraxPose.Mode.Ster : BraxPose.Mode.Ride, transform);   // skuter okrakiem, motorówka w fotelu
        }
        Debug.Log("BRAXHORN_LODZ wsiadł: " + label + " " + name);
    }

    static Transform Biodra(BraxGymPlayer p)
    {
        if (!p || !p.visual) return null;
        foreach (var t in p.visual.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name; int i = n.LastIndexOf(':'); if (i >= 0) n = n.Substring(i + 1);
            if (n == "Hips") return t;
        }
        return null;
    }

    // 5.12: into the driver's seat - the Driving clip, the hands on the rim, the root following the clip's hips onto the seat
    System.Collections.IEnumerator ZaSterem(BraxGymPlayer p)
    {
        var hips = Biodra(p);
        bool driving = p.clips && p.clips.GetClip("Driving");
        if (driving) { var st = p.clips["Driving"]; st.wrapMode = WrapMode.Loop; st.speed = 1f; p.clips.CrossFade("Driving", .2f, PlayMode.StopAll); }
        var pose = BraxPose.Get(p);
        pose.Set(driving ? BraxPose.Mode.Kierowca : BraxPose.Mode.Ster, transform);
        pose.klip = driving; pose.SetGrips(leftGrip, rightGrip);
        // no frame standing in the boat: the standing hips go to the seat at once, then the clip's hips are followed onto it
        float stoi = hips ? Mathf.Clamp(hips.position.y - p.transform.position.y, .3f, 2.5f) : sitLower;
        p.transform.position = transform.TransformPoint(seat) - Vector3.up * stoi;
        for (float t = 0f; t < .45f; t += Time.deltaTime)
        {
            yield return null;
            if (rider != p) yield break;
            if (hips) p.transform.position += transform.TransformPoint(seat) - hips.position;
        }
        Debug.Log("BRAXHORN_LODZ_ZA_STEREM " + label + " klip=" + (driving ? "Driving" : "BRAK (poza z kodu)") + " biodra-fotel=" +
                  (hips ? Vector3.Distance(hips.position, transform.TransformPoint(seat)).ToString("F3") : "brak kości") + " dłonie=" + (bool)leftGrip + "/" + (bool)rightGrip);
    }

    // 5.12: the yacht's helmsman stands up beside the seat, on her flybridge (she stays where she is; at her berth the gangway
    // goes out again)
    void Wstan()
    {
        var p = rider;
        BraxPose.Get(p).Set(BraxPose.Mode.None, null);
        ZdejmijJazde(p);
        p.transform.SetParent(null, true);
        if (riderScene.IsValid() && riderScene.isLoaded && p.gameObject.scene != riderScene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(p.gameObject, riderScene);
        // The coasting pitch of a long hull can put the stern metres below
        // the idle waterline. Settle her before returning the free controller.
        if (waterBoard && p.waterMotion)
        {
            speed = yawVel = side = pitchS = rollS = heave = 0f;
            hamowanie = false;
            var pos = transform.position;
            pos.y = waterY + Wave(pos.x, pos.z, Time.time) * kolysanie - draft;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, transform.eulerAngles.y, 0));
            p.MoveInput("0,0");   // do not carry the last throttle input over to walking
        }
        p.transform.position = transform.TransformPoint(wyjscie) + Vector3.up * .05f;
        p.transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y + (sterZRufy ? 180f : 0f), 0);
        p.body.enabled = true;
        p.vessel = null;
        rider = null; speed = 0; side = 0;
        home = transform.position; baseYaw = transform.eulerAngles.y;
        if (trap) trap.SetActive((transform.position - moor).sqrMagnitude < 9f);
        p.SnapKamera();
        Debug.Log("BRAXHORN_LODZ zszedł ze steru: " + label + " " + name + (trap && trap.activeSelf ? " (przy kei, trap wysunięty)" : ""));
    }

    // 5.12: off the seat the Driving clip gives way to Idle (BraxGymPlayer only switches Idle / Walk / Run)
    static void ZdejmijJazde(BraxGymPlayer p)
    {
        if (!p || !p.clips || p.clips["Idle"] == null || !p.clips.IsPlaying("Driving")) return;
        p.clips["Idle"].speed = 1f; p.clips["Idle"].wrapMode = WrapMode.Loop; p.clips.CrossFade("Idle", .2f, PlayMode.StopAll);
    }

    public void AkcjaPrzySterze()
    {
        if (waterBoard && Mathf.Abs(speed)>PredkoscPostoju)
        {
            hamowanie=true;
            return;
        }
        Dismount();
    }

    /// <summary>Zejście: na najbliższy twardy grunt nad wodą w promieniu 4,5 m (pomost, piasek). Zwraca false, gdy za daleko od brzegu.</summary>
    public bool Dismount()
    {
        if (!rider) return false;
        if (pokladV6==Vector3.zero && BraxIsolaDoro.Pomost(this,out var cel))
        {
            var sternik=rider;
            Wstan();
            BraxWejscieV6.Przenies(sternik,cel,270f,null);
            return true;
        }
        if (pokladChodzony) { Wstan(); return true; }
        Vector3 best = Vector3.zero; bool found = false; float bd = 99f;
        // A 2.11: szukanie wzdłuż całego kadłuba (środek, dziób, rufa) — długi jacht dobity dziobem albo burtą do pomostu
        var fw = transform.forward; fw.y = 0f; fw.Normalize();
        foreach (float wz in new[] { 0f, .38f, -.38f, .2f, -.2f })
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            for (float r = 1.2f; r <= Mathf.Max(4.5f, width * .5f + 3f); r += .6f)
            {
                var o = transform.position + fw * (length * wz) + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                RaycastHit hit;
                if (!Physics.Raycast(o + Vector3.up * 6f, Vector3.down, out hit, 12f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore)) continue;
                if (hit.point.y < waterY + .15f) continue;                 // dno pod wodą — nie
                if (hit.collider.transform.IsChildOf(transform)) continue;  // własny kadłub — nie
                if (hit.normal.y < .7f) continue;                          // ściana, skała — nie
                if (Physics.CheckCapsule(hit.point + Vector3.up * .5f, hit.point + Vector3.up * 1.9f, .3f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore)) continue;   // miejsce zajęte (krawędź, słupek)
                float score = r + Mathf.Abs(wz) * length * .5f;
                if (score < bd) { bd = score; best = hit.point; found = true; }
            }
        }
        if (!found && waterBoard) { Wstan(); return true; }
        if (!found) return false;
        var p = rider;
        BraxPose.Get(p).Set(BraxPose.Mode.None, null);
        ZdejmijJazde(p);
        p.transform.SetParent(null, true);
        if (riderScene.IsValid() && riderScene.isLoaded && p.gameObject.scene != riderScene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(p.gameObject, riderScene);
        p.transform.position = best + Vector3.up * .08f;
        p.transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        p.body.enabled = true;
        p.vessel = null;
        rider = null; speed = 0; side = 0;
        home = transform.position; baseYaw = transform.eulerAngles.y;   // pojazd zostaje tam, gdzie go zostawiono
        Debug.Log("BRAXHORN_LODZ wysiadł: " + label + " przy " + best.ToString("F1"));
        return true;
    }

    bool Lad(Vector3 p)
    {
        RaycastHit hit;
        if (!Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out hit, 20f, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore)) return false;
        return !hit.collider.transform.IsChildOf(transform) && hit.point.y > waterY - .8f;
    }

    /// <summary>Punkt w obrysie innej łodzi (kapsuła wzdłuż kadłuba) — łodzie nie mają kolizji, żeby gracz wsiadał bez zacięć.</summary>
    bool Lodz(Vector3 p)
    {
        foreach (var o in All)
        {
            if (!o || o == this) continue;
            var d = p - o.transform.position; d.y = 0;
            if (d.sqrMagnitude > (o.length * o.length)) continue;
            var f = o.transform.forward; f.y = 0; f.Normalize();
            float along = Mathf.Clamp(Vector3.Dot(d, f), -o.length * .5f + o.width * .5f, o.length * .5f - o.width * .5f);
            if ((d - f * along).magnitude < o.width * .5f + .25f) return true;
        }
        return false;
    }

    /// <summary>Jazda: move.y = gaz (ujemny = wstecz, wolniej), move.x = ster. Wywołuje gracz w Update.</summary>
    public void Drive(Vector2 move, float dt)
    {
        if (hamowanie)
        {
            if (Mathf.Abs(speed)<.01f && move.sqrMagnitude<.01f) hamowanie=false;
            move=Vector2.zero;
        }
        if (patrolP01) patrolP01.SetHelm(move.x);
        float target = move.y > 0 ? move.y * maxSpeed : move.y * maxSpeed * .3f;
        float a = Mathf.Abs(target) > Mathf.Abs(speed) ? accel : accel * 1.4f;      // zdejmowanie gazu: opór wody hamuje szybciej
        float before = speed;
        speed = Mathf.MoveTowards(speed, target, dt * a);
        float acc = (speed - before) / Mathf.Max(dt, 1e-4f);
        // ster działa tylko przy ruchu (strumień wody na sterze / dyszy), przy prędkości przelotowej najmocniej
        float steerEff = Mathf.Clamp01(Mathf.Abs(speed) / (maxSpeed * .25f));
        float steer = move.x * turnRate * steerEff * (speed < 0 ? -1f : 1f);
        // AKWEN (pkt 15): w pasie miękkim silny prąd — łódź zwalnia i jest łagodnie obracana do środka akwenu, komunikat
        float prad = BraxAkwen.Prad(transform.position, out var doSrodka);
        if (prad > 0f)
        {
            BraxAkwen.Komunikat(prad);
            float kat = Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(doSrodka).eulerAngles.y);
            steer += Mathf.Clamp(kat, -60f, 60f) * Mathf.Clamp01(prad) * 1.2f;
            float vMax = maxSpeed * Mathf.Lerp(1f, .25f, Mathf.Clamp01(prad));
            if (speed > vMax) speed = Mathf.MoveTowards(speed, vMax, dt * accel * 2f);
        }
        yawVel = Mathf.Lerp(yawVel, steer, 1f - Mathf.Exp(-dt * (sit ? 4f : 1.6f)));    // jacht: bezwładny
        if (sruby != null && sruby.Length > 0)
        {
            if (srubyBaza == null || srubyBaza.Length != sruby.Length)
            {
                srubyBaza = new Quaternion[sruby.Length];
                for (int i = 0; i < sruby.Length; i++) srubyBaza[i] = sruby[i] ? sruby[i].localRotation : Quaternion.identity;
            }
            float obr = speed / Mathf.Max(maxSpeed, .1f);
            if (Mathf.Abs(obr) < .12f) obr = speed < 0f ? -.12f : .12f;                 // the engines idling: a slow turn
            srubyKat = (srubyKat + obr * 2160f * dt) % 360f;                             // full speed: six turns a second
            for (int i = 0; i < sruby.Length; i++)
                if (sruby[i]) sruby[i].localRotation = srubyBaza[i] * Quaternion.AngleAxis(i % 2 == 0 ? srubyKat : -srubyKat, Vector3.forward);
        }
        if (kolo)
        {   // 5.12: the yacht's wheel turns with the helm (full lock 110 degrees), the hands on its rim go with it
            if (!koloOk) { koloBaza = kolo.localRotation; koloOk = true; }
            koloSter = Mathf.MoveTowards(koloSter, Mathf.Clamp(move.x, -1f, 1f), dt * 2.5f);
            kolo.localRotation = koloBaza * Quaternion.AngleAxis(-koloSter * koloKat, Vector3.forward);
        }
        float yaw = transform.eulerAngles.y + yawVel * dt;
        var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        // poślizg boczny: w zakręcie łódź „wynosi” na zewnątrz, opór boczny wygasza go
        side = Mathf.Lerp(side, -yawVel * Mathf.Deg2Rad * speed * .35f, 1f - Mathf.Exp(-dt * 2.5f));
        var next = transform.position + (fwd * speed + right * side) * dt;
        // ląd / pomost / boje przed dziobem i przy burtach → zatrzymanie
        float reach = length * .5f;
        if (sterZRufy && speed < 0f) reach = Mathf.Max(reach, -waterLip.z + odsuniecieDrabinki);
        var probe = next + fwd * (reach + .6f) * Mathf.Sign(speed == 0 ? 1 : speed);
        if (BraxAkwen.Prad(next) >= 1f && BraxAkwen.Prad(next) > prad) { speed = 0; side = 0; next = transform.position; }   // twarda granica akwenu
        // pętla wybrzeża (pkt 15b′): w połowie pasa mgły przeniesienie na drugi koniec akwenu — kurs i prędkość bez zmian
        bool przeniesiono = false;
        if (BraxAkwen.Petla(next, out var celPetli))
        {
            var q = transform.rotation; var pol = new Vector3(width * .5f + .3f, 1.5f, length * .5f + .3f);
            for (int k = 0; k < 8 && Physics.CheckBox(celPetli + Vector3.up * 1.6f, pol, q, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore); k++) celPetli.x += 25f;
            Debug.Log("BRAXHORN_AKWEN_PETLA " + label + " z " + next.ToString("F0") + " na " + celPetli.ToString("F0"));
            next = celPetli; przeniesiono = true; BraxAkwen.Ciemno = Time.unscaledTime + .4f;
        }
        if (Lad(probe) || Lodz(probe))
        {
            if (Mathf.Abs(speed) > 3f) Debug.Log("BRAXHORN_LODZ uderzenie w brzeg/pomost: " + label + " v=" + speed.ToString("F1"));
            speed = 0; side = 0; next = transform.position;
        }
        float t = Time.time;
        float h = Wave(next.x, next.z, t);
        float hf = Wave(next.x + fwd.x * length * .4f, next.z + fwd.z * length * .4f, t);
        float hr = Wave(next.x + right.x * width * .5f, next.z + right.z * width * .5f, t);
        float v01 = Mathf.Clamp01(Mathf.Abs(speed) / maxSpeed);
        // ślizg: dziób w górę przy rozpędzaniu i w „garbie” fali (ok. 40 % prędkości), na pełnej prędkości kadłub płasko
        float hump = Mathf.Exp(-Mathf.Pow((v01 - .38f) / .18f, 2f));
        float wantPitch = Mathf.Atan2(hf - h, length * .4f) * Mathf.Rad2Deg * (sit ? 1f : .5f)
                          + (sit ? 7f : 2.5f) * hump + Mathf.Clamp(acc, -4f, 4f) * (sit ? .9f : .3f);
        float wantRoll = Mathf.Atan2(hr - h, width * .5f) * Mathf.Rad2Deg * .6f
                         + yawVel * v01 * (sit ? -.22f : .05f);                     // skuter/motorówka do środka, jacht lekko na zewnątrz
        if (prad > 0f && BraxAkwen.Rodzaj == 1)
        {   // sztorm: wysokie fale — kołysanie i dziób w górę/dół rosną z prądem
            float sz = Mathf.Clamp01(prad * 1.4f);
            wantRoll += Mathf.Sin(Time.time * 1.9f) * 16f * sz; wantPitch += Mathf.Sin(Time.time * 1.3f + 1f) * 8f * sz;
        }
        pitchS = Mathf.Lerp(pitchS, wantPitch, 1f - Mathf.Exp(-dt * 3f));
        rollS = Mathf.Lerp(rollS, Mathf.Clamp(wantRoll, -24f, 24f), 1f - Mathf.Exp(-dt * 3f));
        heave = Mathf.Lerp(heave, sit ? v01 * .12f : 0f, 1f - Mathf.Exp(-dt * 2f));   // w ślizgu kadłub wynurza się
        next.y = waterY + h - draft + heave;
        transform.position = next;
        transform.rotation = Quaternion.Euler(-pitchS, yaw, rollS);
        if (przeniesiono && rider) rider.SnapKamera();
        Fale(v01, speed > 0);
    }

    void Fale(float v01, bool naprzod)
    {
        if (fale == null || fale.Length == 0) return;
        bool on = v01 > .06f && naprzod;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        mpb.SetFloat(MocId, Mathf.Clamp01(v01 * 1.4f));
        mpb.SetFloat(BiegId, 1f + v01 * 6f);
        foreach (var r in fale)
        {
            if (!r) continue;
            if (r.enabled != on) r.enabled = on;
            if (on) r.SetPropertyBlock(mpb);
        }
    }

    void Zwolnij()
    {
        var p = rider; rider = null; speed = 0; side = 0;
        home = transform.position; baseYaw = transform.eulerAngles.y;
        if (trap) trap.SetActive((transform.position - moor).sqrMagnitude < 9f);
        if (!p) return;
        BraxPose.Get(p).Set(BraxPose.Mode.None, null);
        ZdejmijJazde(p);
        if (p.transform.parent == transform) p.transform.SetParent(null, true);
        if (riderScene.IsValid() && riderScene.isLoaded && p.gameObject.scene != riderScene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(p.gameObject, riderScene);
        if (p.body) p.body.enabled = true;
        if (p.vessel == this) p.vessel = null;
        Debug.Log("BRAXHORN_LODZ zwolniona bez zejścia (reset/podróż): " + label);
    }

    /// <summary>Zacumowany pojazd lekko kołysze się na fali.</summary>
    // WŁAŚCICIEL 3.11 11:00: „motorówki, skutery — wszystko ma mieć odgłos”. Silnik syntezowany w grze (bez nagrań i licencji):
    // skuter — wysoki dwusuw, motorówka — V8 niżej, jacht — diesel z dudnieniem; ton i głośność rosną z prędkością.
    // Gra, gdy ktoś płynie; łódź zacumowana — cicho. Pętla 2 s (całe okresy tonu + przenikanie końców).
    public AudioSource dzwiekV6;
    public Braxhorn.P01.P01Patrol patrolP01;
    public float kameraV6;
    AudioSource silnikA;
    // 10.12 (owner 9.12 21:31: "I daje im takie zajebiste dźwięki, nie? Pod te konie. Każda inne"): a motorboat with its own
    // engine - three loops synthesised for its card (silniki_lodzi.py: idle, cruise, full; twin engines), crossfaded and
    // pitched with the speed; without them the old synthesised tone by its label
    public AudioClip silnikBieg, silnikSredni, silnikPelny;
    AudioSource[] silnikiW;
    void DzwiekWlasny(bool plynie)
    {
        if (silnikiW == null)
        {
            silnikiW = new AudioSource[3]; var klipy = new[] { silnikBieg, silnikSredni, silnikPelny };
            for (int i = 0; i < 3; i++)
            {
                var a = gameObject.AddComponent<AudioSource>(); a.clip = klipy[i]; a.loop = true; a.spatialBlend = 1f; a.playOnAwake = false;
                a.rolloffMode = AudioRolloffMode.Logarithmic; a.minDistance = 5f; a.maxDistance = 160f; a.dopplerLevel = .3f; a.priority = 90;
                a.timeSamples = (i * 3917) % Mathf.Max(1, klipy[i].samples);           // (the loops not in step)
                silnikiW[i] = a;
            }
        }
        if (!plynie) { foreach (var a in silnikiW) if (a.isPlaying) a.Pause(); return; }
        float v = Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(.1f, maxSpeed));
        // idle -> cruise over the first 30 %, cruise -> full to 70 %, then full revving up; equal-power crossfades
        float a1 = Mathf.Clamp01(v / .3f), a2 = Mathf.Clamp01((v - .3f) / .4f);
        float wB = Mathf.Cos(a1 * Mathf.PI * .5f), wS = Mathf.Sin(a1 * Mathf.PI * .5f) * Mathf.Cos(a2 * Mathf.PI * .5f), wP = Mathf.Sin(a2 * Mathf.PI * .5f);
        float glos = Mathf.Lerp(.45f, 1f, v);
        silnikiW[0].volume = glos * wB; silnikiW[0].pitch = Mathf.Lerp(1f, 1.35f, a1);
        silnikiW[1].volume = glos * wS; silnikiW[1].pitch = Mathf.Lerp(.8f, 1.25f, Mathf.Clamp01(v / .7f));
        silnikiW[2].volume = glos * wP; silnikiW[2].pitch = Mathf.Lerp(.82f, 1.15f, Mathf.Clamp01((v - .3f) / .7f));
        foreach (var a in silnikiW) if (!a.isPlaying) a.Play();
    }
    static readonly System.Collections.Generic.Dictionary<string, AudioClip> klipySilnika = new System.Collections.Generic.Dictionary<string, AudioClip>();
    static AudioClip KlipSilnika(string typ)
    {
        if (klipySilnika.TryGetValue(typ, out var c) && c) return c;
        const int SR = 22050; const float DL = 2f; int n = (int)(SR * DL);
        float f0 = typ == "SKUTER" ? 95f : typ == "MOTORÓWKA" ? 62f : 38f;   // f0 × 2 s = całe okresy (pętla bez trzasku)
        float ostrosc = typ == "SKUTER" ? 10f : typ == "MOTORÓWKA" ? 6f : 4f, szum = typ == "SKUTER" ? .45f : .3f;
        var x = new float[n]; var rnd = new System.Random(typ.GetHashCode()); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, w = 2f * Mathf.PI * f0 * t;
            float ton = Mathf.Sin(w) * .45f + Mathf.Sin(2f * w) * .25f + Mathf.Sin(3f * w) * .12f + Mathf.Sin(.5f * w) * (typ == "JACHT" ? .3f : .08f);
            float zaplon = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(w)), ostrosc) * .55f;
            lp += ((float)(rnd.NextDouble() * 2.0 - 1.0) - lp) * .09f;
            x[i] = Mathf.Clamp((ton * .55f + zaplon + lp * szum) * .55f, -1f, 1f);
        }
        int fade = SR / 20; for (int i = 0; i < fade; i++) { float k = i / (float)fade; x[n - fade + i] = x[n - fade + i] * (1f - k) + x[i] * k; }
        c = AudioClip.Create("Silnik łodzi: " + typ, n, 1, SR, false); c.SetData(x, 0); klipySilnika[typ] = c; return c;
    }
    void DzwiekSilnika()
    {
        bool plynie = rider || Mathf.Abs(speed) > .3f;
        if (patrolP01)
        {
            float gas = Mathf.Clamp(speed / Mathf.Max(.1f, maxSpeed), -1f, 1f);
            patrolP01.SetRPM(plynie ? (gas < 0 ? -1f : 1f) * (48f + 205f * Mathf.Abs(gas)) : 0f);
            patrolP01.SetBeacons(rider != null);
            patrolP01.SetSiren(rider != null && Mathf.Abs(gas) >= .35f);
            if (!rider) patrolP01.SetHelm(0);
            return;
        }
        if (dzwiekV6)
        {
            if (!plynie) { if(dzwiekV6.isPlaying) dzwiekV6.Stop(); return; }
            float gaz=Mathf.Clamp01(Mathf.Abs(speed)/Mathf.Max(.1f,maxSpeed));
            dzwiekV6.volume=Mathf.Lerp(.28f,.76f,gaz);
            dzwiekV6.pitch=Mathf.Lerp(.93f,1.10f,gaz);
            if (!dzwiekV6.isPlaying) dzwiekV6.Play();
            return;
        }
        if (silnikBieg && silnikSredni && silnikPelny) { DzwiekWlasny(plynie); return; }
        if (!plynie) { if (silnikA && silnikA.isPlaying) silnikA.Pause(); return; }
        if (!silnikA)
        {
            silnikA = gameObject.AddComponent<AudioSource>(); silnikA.clip = KlipSilnika(label); silnikA.loop = true; silnikA.spatialBlend = 1f;
            silnikA.rolloffMode = AudioRolloffMode.Logarithmic; silnikA.minDistance = 4f; silnikA.maxDistance = 120f; silnikA.dopplerLevel = .3f; silnikA.priority = 90;
        }
        float v01 = Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(.1f, maxSpeed));
        silnikA.pitch = Mathf.Lerp(.75f, label == "SKUTER" ? 1.9f : 1.5f, v01);
        silnikA.volume = Mathf.Lerp(.35f, .95f, v01);
        if (!silnikA.isPlaying) silnikA.Play();
    }

    float nastBlisko; bool blisko = true, ustawiona;
    void Update()
    {
        // 2.11 recenzja: reset albo szybka podróż w trakcie rejsu odpinają gracza bez zejścia — zwolnij łódź i pozę
        if (rider && (rider.vessel != this || (rider.transform.position - transform.position).sqrMagnitude > 1600f)) Zwolnij();
        DzwiekSilnika();
        if (rider) return;
        if (speed != 0) speed = 0;
        Fale(0, false);
        // 29.12.2026: 33 łodzie kołysały się co klatkę razem z tysiącami części i kolizji. Dalej niż 100 m od kamery ruch ma mniej niż piksel, więc łódź stoi, dopóki ktoś nie podejdzie
        if (Time.unscaledTime > nastBlisko) { nastBlisko = Time.unscaledTime + .4f + (GetHashCode() & 7) * .02f; var km = Camera.main; blisko = !km || (km.transform.position - transform.position).sqrMagnitude < 16900f || !ustawiona; ustawiona = true; }
        if (!blisko) return;
        var p = home; p.y = waterY + Wave(home.x, home.z, Time.time) * kolysanie - draft;
        transform.position = p;
        transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * .9f + home.x) * (sit ? 1.2f : .5f) * kolysanie, baseYaw, Mathf.Sin(Time.time * 1.3f + home.z) * (sit ? 1.6f : .7f) * kolysanie);
    }
}

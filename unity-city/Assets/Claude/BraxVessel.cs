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
    public float sitLower = .95f;         // awaryjny offset gdy rig nie ma Hips
    public bool walkableDeck;             // jacht: etap wejścia na pokład przed sterowaniem
    public Vector3 deckEntry;            // lokalny punkt wejścia na pokład, nie woda
    public float pokladPrzodZ = float.NaN; // jacht: przód strefy chodzenia (za konsolą sternika)
    public Vector3 helmCameraLocal;      // kamera za kołem sterowym — TYLKO jacht (właściciel 10.11 17:37: „widok za sterem w jachcie, nie w motorówce”)
    public Transform leftGrip, rightGrip; // rzeczywiste uchwyty kierownicy / steru (dzieci modelu lub markery)
    public Vector3 helmTargetLocal;       // oś fizycznej kierownicy do audytu pozy sternika
    public Transform kolo;                // jacht: koło sterowe z kodu (oś obrotu = lokalne Z koła), kręci się ze sterem; uchwyty dłoni są jego dziećmi
    Quaternion koloBaza; bool koloOk; float koloSter;
    public bool IsOnDeck => rider && walkableDeck && onDeck;
    public bool AtHelm => rider && (!walkableDeck || !onDeck);
    public bool HasPilotCamera => rider && AtHelm && label == "JACHT";   // skuter i motorówka: kamera z tyłu (TPP)
    public Vector3 moor;                  // gdzie pojazd stoi zacumowany
    public float moorYaw;
    public Vector3 wejscie;               // miejsce wejścia (lokalnie): przy burcie od pomostu albo za rufą; zero = środek
    public Renderer[] fale = new Renderer[0];   // fala dziobowa i ślad za rufą (siatki z pianą)
    // JEDNOŚLADY NA LĄDZIE (właściciel 12.11 02:32: „Zrób tak, żeby Brax mógł nim jeździć. Żeby nie musiał chodzić pieszo.
    // Hulajnogi, motory, rowery”): ten sam układ WSIĄDŹ / jazda joystickiem / ZEJDŹ co na wodzie, ale po nawierzchni — promienie
    // w dół pod kołami (krawężnik do 38 cm wjeżdża, ściana, auto, słupek zatrzymują), przechył w zakręcie z fizyki (tg = v·ω/g),
    // przód w górę przy gazie i w dół przy hamowaniu, po zejściu pojazd stoi przechylony na stopce. Rower — cisza, hulajnoga —
    // cichy silnik elektryczny, motor — czterosuw (syntezowany).
    public bool lad;
    public float rozstaw = 1.4f;          // rozstaw osi (promienie pod kołami)
    public float maxPrzechyl = 38f;
    public float stopka = 6f;             // przechył na stopce po zejściu (stopnie, w lewo)
    public string dzwiek = "";            // "MOTOR", "ELEKTRYK", "" = bez silnika
    public Transform kolP, kolT, przod;   // koła (obrót wokół lokalnego X) i kierownica z widelcem (obrót wokół lokalnego Y)
    public float rKola = .3f;
    // AUTO NA LĄDZIE (właściciel 18.11 15:13: „ten samochód wstawisz tak samo… do jeżdżenia po mieście”): ten sam napęd co jednoślady,
    // ale cztery koła (kolaAuta, obrót wokół lokalnego X), skręt przednich (skretAuta, wokół lokalnego Y), bez przechyłu w zakręcie
    // (nadwozie tylko lekko, maxPrzechyl), przeszkoda sprawdzana całą szerokością auta, kierowca siedzi (poza Kierowca, klip Jazda).
    public bool auto;
    public Transform[] kolaAuta = new Transform[0], skretAuta = new Transform[0];
    // MOTOCYKL ŻUŻLOWY (właściciel 9.12.2026, 00:03: „w żużlu bez hamulca jeżdżą… Prędkość odpowiednia, taka jaka powinna być.
    // Wszystko jak w prawdziwym żużlu”). Bez hamulca i bez biegów: joystick do tyłu tylko zamyka gaz (hamuje silnik i ślizg),
    // z miejsca wolne odpychanie nogami do tyłu (ustawienie pod taśmą). Łuki jedzie się ślizgiem kontrolowanym: przód motoru
    // (kierunek, w który patrzy) wyprzedza kierunek jazdy, tył wynosi na zewnątrz, a ślizg zjada prędkość — im mocniej skręcony
    // motor, tym ciaśniej i wolniej. Gaz pomaga skręcać (zuzelBok1). Liczby dobrane symulacją tego samego wzoru na torze 348 m
    // (unity-tools/claude/zuzel/jazda.py): 4 okrążenia ze startu zatrzymanego ok. 60–61 s przy dobrej jeździe (rekord toru
    // w Bydgoszczy 59,64 s), ok. 111 km/h na prostej, ok. 89 km/h na łuku, ślizg średnio 16°.
    public bool zuzel;
    public Quaternion spoczynkowaManetki = Quaternion.identity;
    public float ObrotManetki { get; private set; }
    public float SkretZuzla => skretS;
    public float skalaZuzla;
    internal float SkalaTorowa => skalaZuzla > .5f ? skalaZuzla : Mathf.Max(.5f, rozstaw / 1.57f);
    internal BraxZuzelRuch ruchZuzla;
    public int zuzelNumer; public string zuzelKolor = "";
    public float zuzelBok0 = 12f, zuzelBok1 = 8f;      // przyspieszenie dośrodkowe bez gazu i dodatek na pełnym gazie (jednostki/s²)
    public float zuzelTarcie = .78f, zuzelSlizgMax = 40f;
    public float Slizg { get; private set; }            // kąt ślizgu w stopniach (przód motoru względem kierunku jazdy)
    public float UderzenieCzas { get; private set; } = -99f;   // Time.time ostatniego uderzenia w przeszkodę przy prędkości > 4
    float kurs; bool kursOk;
    float ladY, skretS; bool ladOk;
    static readonly RaycastHit[] bufor = new RaycastHit[16];
    const int MaskaLad = ~((1 << 8) | (1 << 29));

    public bool Occupied { get { return rider; } }
    public float Speed { get { return speed; } }
    public float Gaz { get; private set; }               // 10.12: gaz 0…1 (żużel — syntezator silnika BraxSilnikZuzel)
    BraxGymPlayer rider;
    bool onDeck, returnedToDeck;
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
        BraxVessel best = null; float bd = max + 1.3f; // zasięg większy tylko dla jachtu z trapem
        foreach (var v in All)
        {
            if (!v || v.rider) continue;
            var d = v.BoardingPoint - p; d.y = 0;
            // Jacht: długi, wysoki kadłub i trap z pomostu. Punkt akcji
            // musi być osiągalny z normalnego końca trapu, nie tylko z wody.
            float zasieg = v.walkableDeck ? Mathf.Max(max, 4.5f) : max;
            if (d.magnitude < zasieg && d.magnitude < bd) { bd = d.magnitude; best = v; }
        }
        return best;
    }

    static Transform ZnajdzBiodra(BraxGymPlayer p)
    {
        if (!p || !p.visual) return null;
        foreach (var t in p.visual.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name; int i = n.LastIndexOf(':');
            if (i >= 0) n = n.Substring(i + 1);
            if (n == "Hips") return t;
        }
        return null;
    }

    void UstawZaSterem(BraxGymPlayer player)
    {
        if (!player) return;
        onDeck = false;
        // BraxSeat używa bioder mierzonego rigu. Ten sam standard
        // stosujemy na łodzi, zamiast odejmować stałe 95 cm od źle
        // trafionego miejsca i sadzać Braxa w powietrzu / pod fotelem.
        var hipsBone = ZnajdzBiodra(player);
        float hip = hipsBone ? Mathf.Clamp(
            hipsBone.position.y - player.transform.position.y, .55f, 1.60f) : sitLower;
        // Kość Hips po ustawieniu parent na obracającym się pojeździe
        // niekoniecznie jest w osi świata. Ustawiamy lokalny punkt oparcia
        // tak, żeby biodra były ~8 cm ponad realną powierzchnią fotela.
        player.transform.localPosition = lad && !sit ? seat : seat +
            Vector3.up * (.08f * Mathf.Max(1f, transform.lossyScale.y) - hip);   // hulajnoga: stopy na desce
        player.transform.localRotation = Quaternion.identity;
        // Właściciel 10.11 17:37: „siedzieć i mieć ręce na kierownicy — jest animacja driver”. Klip „Jazda” = jego Driving.fbx
        // (Mixamo, przepięty na kości Braxa w buildzie). Brak klipu → dawna poza z kodu.
        // Driving.fbx ustawia biodra, barki i ręce jak w aucie. Na torze
        // pobieramy jedną neutralną klatkę jako bazę dla całego szkieletu.
        bool jazda = !zuzel && sit && player.clips && player.clips.GetClip("Jazda");
        if (jazda)
        {
            var st = player.clips["Jazda"]; st.wrapMode = WrapMode.Loop; st.speed = 1f;
            player.clips.CrossFade("Jazda", .2f, PlayMode.StopAll);
        }
        else if (player.clips && player.clips["Idle"] != null)
        {
            player.clips["Idle"].speed = 0f;
            if (zuzel)
            {
                player.clips["Idle"].time = 0f;
                player.clips.Play("Idle", PlayMode.StopAll);
                player.clips.Sample();
            }
            else player.clips.Play("Idle");
        }
        else if (zuzel && player.clips) player.clips.Stop();
        if (sit)
        {
            var pose = BraxPose.Get(player);
            pose.Set(label == "SKUTER" || lad && !auto ? BraxPose.Mode.Ride : (jazda ? BraxPose.Mode.Kierowca : BraxPose.Mode.Ster), transform);
            pose.klip = jazda;
            pose.SetGrips(leftGrip, rightGrip);
        }
        else if (lad)
        {   // hulajnoga: stoi na desce, tułów lekko do przodu, dłonie na kierownicy
            var pose = BraxPose.Get(player);
            pose.Set(BraxPose.Mode.Hulajnoga, transform); pose.klip = false;
            pose.SetGrips(leftGrip, rightGrip);
        }
        Debug.Log("BRAXHORN_LODZ_FOTEL " + label + (zuzel ? " poza=ZUZEL_TOR" : jazda ? " klip=Jazda" : " klip=BRAK(poza z kodu)") + " hip=" +
            hip.ToString("F2") + "m, siedzenie_local=" + seat.ToString("F2") +
            ", root_local=" + player.transform.localPosition.ToString("F2"));
    }

    /// <summary>Koniec siedzenia: klip „Jazda” nie może grać dalej na pomoście (BraxGymPlayer przełącza tylko Idle/Walk/Run).</summary>
    static void ZdejmijJazde(BraxGymPlayer p)
    {
        if (!p || !p.clips) return;
        if (p.clips["Idle"] != null) { p.clips["Idle"].speed = 1f; if (p.clips.IsPlaying("Jazda")) p.clips.CrossFade("Idle", .2f, PlayMode.StopAll); }
    }

    public void Board(BraxGymPlayer player)
    {
        if (rider || !player) return;
        rider = player;
        riderScene = player.gameObject.scene;
        // Rejs port -> wyspa: zajęta łódź NIE może być dzieckiem sceny
        // Nabrzeża, która jest zwalniana po wypłynięciu na otwarte morze.
        // Przenosimy tylko aktualnie używany pojazd do sceny gracza
        // (bez kopiowania materiałów, całego portu ani wyspy).
        if (riderScene.IsValid() && riderScene.isLoaded &&
            gameObject.scene != riderScene)
        {
            transform.SetParent(null, true); // MoveGameObjectToScene wymaga korzenia
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameObject, riderScene);
            Debug.Log("BRAXHORN_REJS_SCENA_ZACHOWANA: " + label +
                " przeniesiony do " + riderScene.name + " (port może zwolnić RAM)");
        }
        player.vessel = this;
        if (player.body) player.body.enabled = false;
        player.transform.SetParent(transform, true);
        speed = 0f; yawVel = 0f; side = 0f;
        if (zuzel)
        {
            ruchZuzla.Reset();
            Gaz = ObrotManetki = Slizg = skretS = rollS = pitchS = 0f;
            kursOk = ladOk = false;
            if (rightGrip) rightGrip.localRotation = spoczynkowaManetki;
            if (przod) przod.localRotation = Quaternion.identity;
        }
        returnedToDeck = false;
        if (walkableDeck)
        {
            onDeck = true;
            player.transform.localPosition = deckEntry;
            player.transform.localRotation = Quaternion.identity;
            BraxPose.Get(player).Set(BraxPose.Mode.None, null);
            BraxPose.Get(player).SetGrips(null, null);
            if (player.clips && player.clips["Idle"] != null)
            {
                player.clips["Idle"].speed = 1f;
                player.clips.Play("Idle");
            }
            Debug.Log("BRAXHORN_JACHT_POKLAD: wejście z pomostu, teraz możesz przejść za ster");
        }
        else UstawZaSterem(player);
        player.SnapKamera();
        Debug.Log("BRAXHORN_LODZ wsiadł: " + label + " " + name);
    }

    // JACHT: po wejściu na pokład joystick porusza postacią WYŁĄCZNIE
    // w obrysie bezpiecznego, otwartego pokładu. Nie jedzie łódź.
    public void WalkDeck(Vector2 move, float dt)
    {
        if (!IsOnDeck || dt <= 0f) return;
        var local = rider.transform.localPosition;
        var delta = new Vector3(move.x, 0f, move.y);
        if (delta.sqrMagnitude > 1f) delta.Normalize();
        local += delta * (2.15f * dt);
        float bw = Mathf.Max(.75f, width * .26f);
        local.x = Mathf.Clamp(local.x, -bw, bw);
        local.z = Mathf.Clamp(local.z, -length * .40f, float.IsNaN(pokladPrzodZ) ? length * .24f : Mathf.Min(length * .24f, pokladPrzodZ));
        local.y = deckEntry.y;
        rider.transform.localPosition = local;
        if (delta.sqrMagnitude > .025f)
        {
            rider.transform.localRotation = Quaternion.Slerp(
                rider.transform.localRotation, Quaternion.LookRotation(delta),
                Mathf.Clamp01(dt * 10f));
        }
        if (rider.clips)
        {
            string clip = delta.sqrMagnitude > .025f ? "Walk" : "Idle";
            if (rider.clips[clip] != null && !rider.clips.IsPlaying(clip))
                rider.clips.CrossFade(clip, .2f);
        }
    }

    // Nie uzależniaj sterowania od historii wejścia — wcześniejsza flaga
    // returnedToDeck blokowała POWRÓT do steru po pierwszym wyjściu z kokpitu.
    bool BliskoSteru()
    {
        if (!rider) return false;
        Vector3 a = rider.transform.localPosition, b = seat;
        float d = new Vector2(a.x - b.x, a.z - b.z).magnitude;
        return d < Mathf.Max(1.25f, width * .32f);
    }
    bool BliskoTrapu()
    {
        if (!rider) return false;
        Vector3 a = rider.transform.localPosition;
        return new Vector2(a.x - deckEntry.x, a.z - deckEntry.z).magnitude <
               Mathf.Max(1.25f, width * .32f);
    }

    public string Interakcja()
    {
        if (!rider) return "";
        if (!walkableDeck) return (auto ? "WYSIĄDŹ · " : "ZEJDŹ · ") + label;
        if (!onDeck) return "WYJDŹ NA POKŁAD";
        if (BliskoSteru()) return "STERUJ JACHTEM";
        if (BliskoTrapu()) return "ZEJDŹ NA POMOST";
        return "PRZEJDŹ ZA STER";
    }

    public bool Interact()
    {
        if (!rider) return false;
        if (!walkableDeck) return Dismount();
        if (!onDeck)
        {
            BraxPose.Get(rider).Set(BraxPose.Mode.None, null);
            ZdejmijJazde(rider);
            onDeck = true; returnedToDeck = true;
            // Po oddaniu steru nie przenoś gracza na rufę; zostaje obok kokpitu,
            // dzięki czemu może później ponownie przejąć ster.
            rider.transform.localPosition = new Vector3(seat.x,
                deckEntry.y, Mathf.Clamp(seat.z - .75f, -length * .43f, length * .24f));
            rider.transform.localRotation = Quaternion.identity;
            rider.SnapKamera();
            return true;
        }
        if (BliskoTrapu() && !BliskoSteru())
            return Dismount(); // przy trapie: zejście, nie teleport do kokpitu
        // Przy sterze albo na pozostałej części otwartego pokładu: gracz
        // może przejąć ster przyciskiem; przycisk nie może być martwy.
        UstawZaSterem(rider);
        rider.SnapKamera();
        return true;
    }

    /// <summary>Zejście: na najbliższy twardy grunt nad wodą w promieniu 4,5 m (pomost, piasek). Zwraca false, gdy za daleko od brzegu.</summary>
    public bool Dismount()
    {
        if (!rider) return false;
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
        rider = null; onDeck = false; returnedToDeck = false; speed = 0; side = 0;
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
        if (lad) { JedzLad(move, dt); return; }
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
        if (kolo)
        {   // koło sterowe jachtu kręci się ze sterem (pełne wychylenie = 110°), dłonie na wieńcu idą razem z nim
            if (!koloOk) { koloBaza = kolo.localRotation; koloOk = true; }
            koloSter = Mathf.MoveTowards(koloSter, Mathf.Clamp(move.x, -1f, 1f), dt * 2.5f);
            kolo.localRotation = koloBaza * Quaternion.AngleAxis(-koloSter * 110f, Vector3.forward);
        }
        float yaw = transform.eulerAngles.y + yawVel * dt;
        var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        // poślizg boczny: w zakręcie łódź „wynosi” na zewnątrz, opór boczny wygasza go
        side = Mathf.Lerp(side, -yawVel * Mathf.Deg2Rad * speed * .35f, 1f - Mathf.Exp(-dt * 2.5f));
        var next = transform.position + (fwd * speed + right * side) * dt;
        // ląd / pomost / boje przed dziobem i przy burtach → zatrzymanie
        var probe = next + fwd * (length * .5f + .6f) * Mathf.Sign(speed == 0 ? 1 : speed);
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

    /// <summary>Najbliższa nawierzchnia pod punktem (bez własnych kolizji i gracza): promień z wys. y0 + 1 m.</summary>
    bool Grunt(Vector3 p, float y0, out float y)
    {
        y = y0; float best = float.MaxValue; bool ok = false;
        int c = Physics.RaycastNonAlloc(new Vector3(p.x, y0 + 1f, p.z), Vector3.down, bufor, 3.5f, MaskaLad, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < c; i++)
        {
            var h = bufor[i]; if (!h.collider || h.collider.transform.IsChildOf(transform)) continue;
            if (h.distance < best) { best = h.distance; y = h.point.y; ok = true; }
        }
        return ok;
    }

    /// <summary>Jazda po lądzie: move.y = gaz (do tyłu = hamulec, z miejsca wolno wstecz), move.x = kierownica.</summary>
    void JedzLad(Vector2 move, float dt)
    {
        if (!ladOk) { ladY = transform.position.y; ladOk = true; }
        float target = move.y > .05f ? move.y * maxSpeed : move.y < -.05f ? (speed > .6f ? 0f : move.y * maxSpeed * .15f) : 0f;
        float a = move.y < -.05f && speed > .6f ? accel * 2.4f : (Mathf.Abs(target) > Mathf.Abs(speed) ? accel : accel * .55f);
        float gazZ = 0f;
        if (zuzel)
        {   // jeden bieg, bez hamulca: przyspieszenie maleje z prędkością; zamknięty gaz = samo hamowanie silnikiem
            gazZ = Mathf.Clamp01(move.y); Gaz = gazZ;
            // Oś X uchwytu w lokalnym układzie skręcającej kierownicy. Dłoń czyta ten sam
            // transform po animacji, bez drugiego filtra, opóźnienia ani kumulacji obrotu.
            ObrotManetki = Mathf.MoveTowards(ObrotManetki, -38f * Gaz, 310f * dt);
            if (rightGrip) rightGrip.localRotation = spoczynkowaManetki * Quaternion.AngleAxis(ObrotManetki, Vector3.right);
            float vz = Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(.1f, maxSpeed));
            if (gazZ > .05f) { target = gazZ * maxSpeed; a = target > speed ? accel * (1f - .6f * vz * vz) : accel * .35f; }
            else if (move.y < -.05f && speed < .6f) { target = move.y * maxSpeed * .04f; a = accel * .3f; }   // odpychanie nogami do tyłu
            else { target = 0f; a = accel * .35f; }
        }
        float before = speed;
        speed = Mathf.MoveTowards(speed, target, dt * a);
        float acc = (speed - before) / Mathf.Max(dt, 1e-4f);
        float v01 = Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(.1f, maxSpeed));
        // kierownica: przy małej prędkości ostro, przy dużej łagodnie (skręca przechył)
        float steerEff = Mathf.Clamp01(Mathf.Abs(speed) / 1.2f) * Mathf.Lerp(1f, .42f, v01);
        yawVel = Mathf.Lerp(yawVel, move.x * turnRate * steerEff * (speed < 0 ? -1f : 1f), 1f - Mathf.Exp(-dt * 6f));
        float yaw = transform.eulerAngles.y + yawVel * dt;
        var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        var kier = fwd;                 // kierunek jazdy; w żużlu inny niż przód motoru (ślizg)
        if (zuzel)
        {
            if (!kursOk) { kurs = yaw; kursOk = true; }
            float dz = Mathf.DeltaAngle(kurs, yaw);
            float wmax = Mathf.Min(140f, (zuzelBok0 + zuzelBok1 * gazZ) / Mathf.Max(1f, Mathf.Abs(speed)) * Mathf.Rad2Deg);
            kurs = Mathf.MoveTowardsAngle(kurs, yaw, Mathf.Min(wmax, Mathf.Abs(dz) * (4f - 2f * gazZ)) * dt);
            dz = Mathf.DeltaAngle(kurs, yaw);
            if (Mathf.Abs(dz) > zuzelSlizgMax)
            {   // motor nie obróci się bardziej bokiem do kierunku jazdy
                dz = Mathf.Sign(dz) * zuzelSlizgMax; yaw = kurs + dz; fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            }
            if (speed > 0f) speed -= speed * Mathf.Abs(Mathf.Sin(dz * Mathf.Deg2Rad)) * zuzelTarcie * dt;
            Slizg = dz;
            kier = Quaternion.Euler(0, kurs, 0) * Vector3.forward;
        }
        var pos = transform.position; pos.y = ladY;
        var next = pos + kier * speed * dt;
        if (Mathf.Abs(speed) > .01f)
        {   // przeszkoda przed przodem (kula na wys. 0.55 m): ściana, auto, słupek, ławka — stop; podjazd i krawężnik nie
            var dir = kier * Mathf.Sign(speed); float zasieg = length * .5f + Mathf.Abs(speed) * dt + .15f;
            int c = auto   // auto: cała szerokość (pudło 0.9 szerokości, 0.35–0.95 m nad nawierzchnią), krawężnik i podjazd przepuszcza
                ? Physics.BoxCastNonAlloc(pos + Vector3.up * .65f - dir * .2f, new Vector3(width * .45f, .3f, .1f), dir, bufor, Quaternion.LookRotation(fwd), zasieg + .2f, MaskaLad, QueryTriggerInteraction.Ignore)
                : Physics.SphereCastNonAlloc(pos + Vector3.up * .55f - dir * .2f, .22f, dir, bufor, zasieg + .2f, MaskaLad, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < c; i++)
            {
                var h = bufor[i]; if (!h.collider || h.collider.transform.IsChildOf(transform) || h.distance <= 0f || h.normal.y > .7f) continue;
                if (Mathf.Abs(speed) > 4f) { UderzenieCzas = Time.time; Debug.Log("BRAXHORN_JEDNOSLAD uderzenie: " + label + " v=" + speed.ToString("F1") + " w " + h.collider.name); }
                speed = 0f; next = pos; break;
            }
            if (speed != 0f && Lodz(next + dir * (length * .5f))) { speed = 0f; next = pos; }
        }
        // nawierzchnia pod kołami: krawężnik do 38 cm w górę, zjazd do 1.2 m w dół; dalej (woda, przepaść, mur) — stop
        float half = rozstaw * .5f;
        bool okP = Grunt(next + fwd * half, ladY, out float yP), okT = Grunt(next - fwd * half, ladY, out float yT);
        if (!okP || !okT || yP > ladY + .38f || yT > ladY + .38f || yP < ladY - 1.2f || yT < ladY - 1.2f)
        {
            speed = 0f; next = pos;
            if (!Grunt(pos + fwd * half, ladY, out yP)) yP = ladY;
            if (!Grunt(pos - fwd * half, ladY, out yT)) yT = ladY;
        }
        ladY = Mathf.MoveTowards(ladY, (yP + yT) * .5f, dt * 4f);   // zawieszenie: łagodnie na krawężnik i z niego
        float spadek = Mathf.Atan2(yP - yT, rozstaw) * Mathf.Rad2Deg;
        float wantRoll = Mathf.Clamp(-Mathf.Atan(speed * yawVel * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg, -maxPrzechyl, maxPrzechyl);
        rollS = Mathf.Lerp(rollS, wantRoll, 1f - Mathf.Exp(-dt * 5f));
        pitchS = Mathf.Lerp(pitchS, spadek + Mathf.Clamp(acc, -8f, 6f) * (dzwiek == "MOTOR" ? .3f : .12f), 1f - Mathf.Exp(-dt * 6f));
        transform.position = new Vector3(next.x, ladY, next.z);
        transform.rotation = Quaternion.Euler(-pitchS, yaw, rollS);
        float obrot = speed * dt / Mathf.Max(.05f, rKola) * Mathf.Rad2Deg;
        if (kolP) kolP.localRotation *= Quaternion.AngleAxis(obrot, Vector3.right);
        if (kolT) kolT.localRotation *= Quaternion.AngleAxis(obrot, Vector3.right);
        foreach (var k in kolaAuta) if (k) k.localRotation *= Quaternion.AngleAxis(obrot, Vector3.right);
        if (skretAuta.Length > 0)
        {   // skręt przednich kół: pełne wychylenie 34° na postoju, 12° przy prędkości maksymalnej
            skretS = Mathf.Lerp(skretS, move.x * 34f * Mathf.Lerp(1f, .35f, v01), 1f - Mathf.Exp(-dt * 8f));
            foreach (var t in skretAuta) if (t) t.localRotation = Quaternion.AngleAxis(skretS, Vector3.up);
        }
        if (przod)
        {
            // żużel (9.12, właściciel: „kierownica ma się kręcić”): w ślizgu kierownica idzie w kontrę — przeciwnie do ślizgu tyłu,
            // jak u żużlowca na łuku; do tego ruch joysticka (mocniej przy małej prędkości). Zwykłe jednoślady: sam joystick.
            float celSkretu = zuzel ? Mathf.Clamp(-Slizg * .85f + move.x * 30f * Mathf.Lerp(1f, .3f, v01), -45f, 45f) : move.x * 24f * Mathf.Lerp(1f, .3f, v01);
            skretS = Mathf.Lerp(skretS, celSkretu, 1f - Mathf.Exp(-dt * 8f));
            przod.localRotation = Quaternion.AngleAxis(skretS, Vector3.up);
        }
        if (zuzel)
        {
            var bieg = BraxZuzelBieg.Bieg;
            bool nasz = bieg && bieg.Motor == this;
            bool tasma = nasz && (bieg.Stan == BraxZuzelBieg.Faza.PodTasma ||
                                  bieg.Stan == BraxZuzelBieg.Faza.Zielone ||
                                  (bieg.Stan == BraxZuzelBieg.Faza.Jazda && bieg.Okrazenie == 1 &&
                                   bieg.Czas < 1.5f && speed < 2f * SkalaTorowa));
            // Nie tyka w pauzie. Trening bez procedury startowej też ma pełny ruch w łukach.
            ruchZuzla.Krok(dt, speed / SkalaTorowa, yawVel, rollS, Slizg, -ObrotManetki / 38f,
                           acc / SkalaTorowa, bieg ? bieg.SzczytLuku(transform.position) : 0f, tasma);
        }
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
        var p = rider; rider = null; onDeck = false; returnedToDeck = false; speed = 0; side = 0;
        home = transform.position; baseYaw = transform.eulerAngles.y;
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
    AudioSource silnikA;
    public BraxSilnikZuzel silnikZuzel;   // 10.12: ustawia BraxR1Zuzel (motor żużlowy)
    static readonly System.Collections.Generic.Dictionary<string, AudioClip> klipySilnika = new System.Collections.Generic.Dictionary<string, AudioClip>();
    static AudioClip KlipSilnika(string typ)
    {
        if (klipySilnika.TryGetValue(typ, out var c) && c) return c;
        const int SR = 22050; const float DL = 2f; int n = (int)(SR * DL);
        float f0 = typ == "SKUTER" ? 95f : typ == "MOTORÓWKA" ? 62f : typ == "MOTOR" ? 48f : typ == "ELEKTRYK" ? 210f : 38f;   // f0 × 2 s = całe okresy (pętla bez trzasku)
        float ostrosc = typ == "SKUTER" ? 10f : typ == "MOTORÓWKA" ? 6f : typ == "MOTOR" ? 9f : 4f, szum = typ == "SKUTER" ? .45f : typ == "ELEKTRYK" ? .05f : .3f;
        var x = new float[n]; var rnd = new System.Random(typ.GetHashCode()); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, w = 2f * Mathf.PI * f0 * t;
            float ton = Mathf.Sin(w) * .45f + Mathf.Sin(2f * w) * .25f + Mathf.Sin(3f * w) * .12f + Mathf.Sin(.5f * w) * (typ == "JACHT" ? .3f : .08f);
            float zaplon = typ == "ELEKTRYK" ? 0f : Mathf.Pow(Mathf.Max(0f, Mathf.Sin(w)), ostrosc) * .55f;   // silnik elektryczny: czysty ton
            lp += ((float)(rnd.NextDouble() * 2.0 - 1.0) - lp) * .09f;
            x[i] = Mathf.Clamp((ton * .55f + zaplon + lp * szum) * .55f, -1f, 1f);
        }
        int fade = SR / 20; for (int i = 0; i < fade; i++) { float k = i / (float)fade; x[n - fade + i] = x[n - fade + i] * (1f - k) + x[i] * k; }
        c = AudioClip.Create("Silnik łodzi: " + typ, n, 1, SR, false); c.SetData(x, 0); klipySilnika[typ] = c; return c;
    }
    void DzwiekSilnika()
    {
        if (lad && string.IsNullOrEmpty(dzwiek)) return;   // rower: bez silnika
        if (zuzel && silnikZuzel) return;                   // 10.12: żużel — własny syntezator silnika (BraxSilnikZuzel)
        bool plynie = rider || Mathf.Abs(speed) > .3f;
        if (!plynie) { if (silnikA && silnikA.isPlaying) silnikA.Pause(); return; }
        if (!silnikA)
        {
            silnikA = gameObject.AddComponent<AudioSource>(); silnikA.clip = KlipSilnika(lad ? dzwiek : label); silnikA.loop = true; silnikA.spatialBlend = 1f;
            silnikA.rolloffMode = AudioRolloffMode.Logarithmic; silnikA.minDistance = 4f; silnikA.maxDistance = 120f; silnikA.dopplerLevel = .3f; silnikA.priority = 90;
        }
        float v01 = Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(.1f, maxSpeed));
        silnikA.pitch = Mathf.Lerp(.75f, label == "SKUTER" || dzwiek == "MOTOR" ? 1.9f : 1.5f, v01);
        silnikA.volume = Mathf.Lerp(.35f, .95f, v01) * (dzwiek == "ELEKTRYK" ? .3f : 1f);
        if (!silnikA.isPlaying) silnikA.Play();
    }

    void Update()
    {
        // 2.11 recenzja: reset albo szybka podróż w trakcie rejsu odpinają gracza bez zejścia — zwolnij łódź i pozę
        if (rider && (rider.vessel != this || (rider.transform.position - transform.position).sqrMagnitude > 1600f)) Zwolnij();
        DzwiekSilnika();
        if (rider) return;
        if (speed != 0) speed = 0;
        if (lad)
        {   // zaparkowany: stoi tam, gdzie go zostawiono, przechylony na stopce
            if (zuzel && (Gaz != 0f || ObrotManetki != 0f))
            {
                Gaz = ObrotManetki = 0f;
                if (rightGrip) rightGrip.localRotation = spoczynkowaManetki;
            }
            rollS = 0f; pitchS = 0f; ladOk = false; kursOk = false; Slizg = 0f;
            transform.SetPositionAndRotation(home, Quaternion.Euler(0f, baseYaw, stopka));
            return;
        }
        Fale(0, false);
        var p = home; p.y = waterY + Wave(home.x, home.z, Time.time) - draft;
        transform.position = p;
        transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * .9f + home.x) * (sit ? 1.2f : .5f), baseYaw, Mathf.Sin(Time.time * 1.3f + home.z) * (sit ? 1.6f : .7f));
    }
}

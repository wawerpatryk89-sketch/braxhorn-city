using System;
using UnityEngine;

// The six owner clips play on the original city Brax. All deck coordinates
// stay in the moving boat's frame, including during a paused climb.
public sealed class BraxChampionsWater : MonoBehaviour
{
    public static readonly string[] Clips = { "WaterSwim", "WaterTread", "WaterEdge", "WaterLadder", "WaterPull", "WaterDive" };
    // Two rungs per 0.767 s cycle. The supplied clip lifts Brax 0.687 world units.
    public const float RungPitch = .3433f;
    public static bool Loop(string name) => name == "WaterSwim" || name == "WaterTread" || name == "WaterLadder";

    BraxGymPlayer player;
    Transform leftHand, rightHand, leftFoot, rightFoot, leftToe, rightToe, head;
    public bool Spokojnie { get; private set; }
    public void WybierzTempo(bool spokojne) { Spokojnie = spokojne; }

    // The supplied tread moves the hands and legs with the torso upright. The
    // horizontal swimming cycle is used for a faster surface stroke and diving.
    public string KlipPlywania(float joystick, bool nurkuje) =>
        nurkuje || (!Spokojnie && joystick >= .12f) ? "WaterSwim" : "WaterTread";

    public float TempoRuchu(float joystick, bool nurkuje)
    {
        if (joystick < .12f) return 0f;
        float zakres = Mathf.InverseLerp(.12f, 1f, joystick);
        return Spokojnie && !nurkuje ? Mathf.Lerp(.20f, .84f, zakres) : Mathf.Lerp(.45f, 2.5f, zakres);
    }

    public float PredkoscKlipu(float joystick, bool nurkuje)
    {
        if (joystick < .12f && !nurkuje) return 1f;
        return Spokojnie && !nurkuje ? Mathf.Lerp(.85f, 1.12f, joystick) : Mathf.Lerp(.85f, 1.30f, joystick);
    }

    public float PredkoscPionowa(float taflaLubCel)
    {
        // Head is a joint on the real animated Brax, near the base of the skull.
        // Follow the sampled pose during the transition between tread and swim.
        float y = head ? head.position.y : transform.position.y + player.body.height * .60f;
        float h = player.body.height;
        if (BraxChampionsPodWoda.Glebokosc > 0f) return Wypor(taflaLubCel, y, h);
        // The head pivot is at the base of the skull. With the prone stroke
        // Brax looks down and the open-water shader adds up to .10 of swell.
#if BRAX_WINDOWS
        float zapas = player.clips.IsPlaying("WaterSwim") ? Mathf.Lerp(.115f, .135f, skos) : .075f;
#else
        float zapas = player.clips.IsPlaying("WaterSwim") ? .115f : .075f;
#endif
        float blad = taflaLubCel + h * zapas - y;
        float dt = Mathf.Clamp(Time.deltaTime, .001f, .12f);
        float reakcja = 1f - Mathf.Exp(-(blad > 0f ? 15f : 7f) * dt);
        return Mathf.Clamp(blad * reakcja / dt, -2.25f, 3.6f);
    }

    public static float Wypor(float taflaLubCel, float wysokoscGlowy, float wysokoscPostaci)
    {
        float oddech = wysokoscPostaci * .055f;
        return Mathf.Clamp((taflaLubCel + oddech - wysokoscGlowy) * 7f, -2.25f, 2.8f);
    }
    BraxVessel boat;
    Transform rama;                        // the frame the phases run in: the boat's, or a pool edge's
    BraxChampionsBrzegBasenu brzeg;        // the pool's edge (null at a boat)
    string phase;
    Vector3 start, edge, diveStart, landingOnBoat;
    Quaternion startFacing;
    float elapsed, skok = 1f;              // skok: the dive's length against the clip's 6.13 m (a pool shorter than the dive)
    bool ladder;
    public const float BrzegOd = .9f;      // how far behind a pool's edge the dive is still offered
    BraxLinaStatku lina;
    public bool Busy => phase != null || lina;

    void Awake() { player = GetComponent<BraxGymPlayer>(); }
    void Start()
    {
        Transform Bone(string name)
        {
            foreach (Transform t in player.visual.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith(name, StringComparison.Ordinal)) return t;
            throw new InvalidOperationException("Brax water clip: missing " + name);
        }
        head = Bone("Head");
        leftHand = Bone("LeftHand"); rightHand = Bone("RightHand");
        leftFoot = Bone("LeftFoot"); rightFoot = Bone("RightFoot");
        leftToe = Bone("LeftToeBase"); rightToe = Bone("RightToeBase");
    }

    internal static BraxChampionsPoolSwimVolume StrefaMorza(Vector3 point)
    {
        foreach (var zone in BraxChampionsPodWoda.Strefy)
        {
            if (!zone || !zone.allowsSwimming || !zone.waterSurface || zone.basinId != "morze") continue;
            var bounds = zone.Obszar;
            if (point.x >= bounds.min.x && point.x <= bounds.max.x &&
                point.z >= bounds.min.z && point.z <= bounds.max.z) return zone;
        }
        return null;
    }

    static bool OtwartaWoda(BraxVessel vessel, Vector3 lip, Vector3 feet)
    {
        Vector3 aft = -Vector3.ProjectOnPlane(vessel.transform.forward, Vector3.up).normalized;
        Vector3 edge = vessel.transform.TransformPoint(lip);
        Vector3 end = feet + aft * DivePath[DivePath.Length-1].x;
        // Start just outside the actual transom, on the swimmer's line, and check
        // the entire landing corridor so a narrow jetty between two rays is detected.
        Vector3 first = feet + aft * (Vector3.Dot(edge-feet, aft) + .65f);
        if (!StrefaMorza(first) || !StrefaMorza(end)) return false;
        Vector3 center = (first+end)*.5f;
        center.y = vessel.waterY-.35f;
        var half = new Vector3(.40f, 2.25f, Vector3.Distance(first,end)*.5f+.22f);
        return !Physics.CheckBox(center, half, Quaternion.LookRotation(aft),
            ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore);
    }

    BraxVessel PodpartaLodz()
    {
        if (!Physics.Raycast(transform.position+Vector3.up*.20f, Vector3.down, out var hit,
            .30f+player.body.skinWidth, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore) ||
            hit.normal.y < .68f) return null;
        return hit.collider.GetComponentInParent<BraxVessel>();
    }

    public bool NaPlatformiePrzyWodzie(float tafla)
    {
        if (Mathf.Abs(transform.position.y-tafla) > .7f || !player.body.enabled) return false;
        var vessel = PodpartaLodz();
        return vessel && vessel.waterBoard;
    }

    bool Find(out BraxVessel selected, out Vector3 lip, out bool atLadder, out bool aboard)
    {
        selected = null; lip = Vector3.zero; atLadder = aboard = false;
        if (Busy || player.vessel || player.seat || player.championsCar || !player.body.enabled) return false;
        float best = float.PositiveInfinity;
        foreach (var v in BraxVessel.All)
        {
            if (!v || !v.waterBoard || v.Occupied || Mathf.Abs(v.Speed) > BraxVessel.PredkoscPostoju) continue;
            var local = v.transform.InverseTransformPoint(transform.position);
            for (int side = 0; side < (v.waterLadder ? 2 : 1); side++)
            {
                var anchor = v.waterLip;
                if (side == 1) anchor.x = -anchor.x;
                else anchor.z -= v.odsuniecieDrabinki;
                var d = local - anchor;
                if (Mathf.Abs(d.x) > .95f || d.z < -2.35f || d.z > 1.55f) continue;
                bool deck = d.z >= -.25f && Mathf.Abs(d.y) < .42f && player.body.isGrounded
                    && PodpartaLodz() == v;
                if (!deck && (!player.Swimming || d.y >= 0f || d.y < -3.2f || d.z > .15f)) continue;
                if (deck && !DoSteru(v) && !Pomost(v, out _) && !OtwartaWoda(v, anchor, transform.position)) continue;
                float score = d.x * d.x + d.z * d.z;
                if (score >= best) continue;
                best = score; selected = v; lip = anchor; atLadder = side == 0 && v.waterLadder; aboard = deck;
            }
        }
        return selected;
    }

    static bool DeckUnderFeet(BraxVessel vessel, Vector3 lip, out Vector3 local)
    {
        local = lip;
        local.z = vessel.waterLip.z + vessel.wGlabPlatformy;
        Vector3 estimated = vessel.transform.TransformPoint(local);
        float closest = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(estimated + Vector3.up * .65f, Vector3.down, 1.3f,
            ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(vessel.transform) || hit.normal.y < .68f) continue;
            float delta = Mathf.Abs(hit.point.y - estimated.y);
            if (delta >= closest) continue;
            closest = delta;
            local = vessel.transform.InverseTransformPoint(hit.point);
        }
        return !float.IsPositiveInfinity(closest);
    }

#if BRAX_WINDOWS
    // NA GŁÓWKĘ Z POMOSTU, KŁADKI I SKAŁY NA WYSPIE (właściciel 28.12.2026, 22:22: „żeby na główkę skakał Brax, bo była już animacja”). Ten sam nagrany skok co z łodzi i do basenu. Rozbieg kończy się dokładnie na krawędzi,
    // a gdy woda jest niżej, dłużej leci. Tylko gdy droga jest wolna, a woda dość głęboka.
    static bool Pomost(Transform t) { for (; t; t = t.parent) { var nz = t.name.ToLowerInvariant(); if (nz.Contains("pomost") || nz.Contains("molo") || nz.Contains("kladka") || nz.Contains("przystan_lodzi") || nz.Contains("deski")) return true; } return false; }
    Transform ramaS; float wysS = -1f, u0S, tLot, spS, pionS, czasS; Vector3 odS; const float Wybicie = 2.36f; static readonly RaycastHit[] trS = new RaycastHit[16];
    bool SkokZBrzegu(out Vector3 kier, out float brzegOd, out float wys)
    {
        kier = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized; brzegOd = 0f; wys = 0f; if (!BraxWyspaGra.NaWyspie || Busy || player.Swimming || player.vessel || player.seat || player.championsCar || !player.body.enabled || !player.body.isGrounded || BraxZdrowieMM.Trzymany || BraxZdrowieMM.Lezy) return false;
        const int maska = ~((1 << 8) | (1 << 29) | (1 << 2)); float H = player.body.height, r = player.body.radius; var st = transform.position; bool Ziemia(Vector3 p, float gleb, out RaycastHit h) => Physics.Raycast(p, Vector3.down, out h, gleb, maska, QueryTriggerInteraction.Ignore);
        // tylko z pomostu albo kładki i gdy stoi lub idzie powoli przy krawędzi (29.12.2026, 00:30: „z racji czego mi się pokazuje gdzieś tam, gdzie nie chcę”); z biegu, z ziemi, ze skał i ze schodów nie proponuje
        if (new Vector2(player.body.velocity.x, player.body.velocity.z).magnitude > 2.6f || !Ziemia(st + Vector3.up * .6f, 1.4f, out var pod) || !Pomost(pod.collider.transform)) return false;
        // krawędź: pierwsze miejsce, gdzie przez pół metra dalej nie ma już podłogi
        float kr = -1f; for (float x = .15f; x <= 3.4f; x += .15f) { if (Ziemia(st + kier * x + Vector3.up * .9f, 1.5f, out var h) && h.point.y > st.y - .55f) { if (h.point.y > st.y + .45f) return false; continue; } if (Ziemia(st + kier * (x + .4f) + Vector3.up * .9f, 1.5f, out _)) continue; kr = x; break; } if (kr < 0f) return false; brzegOd = kr;
        // tafla i głębokość tam, gdzie wpada; z wysokiego pomostu nad wodospadem leci się kilka sekund i kilkanaście metrów w przód
        var pk = st + kier * (kr + 2.6f); float t0 = BraxWyspaJeziora.TaflaPod(pk); wys = st.y - t0; if (wys < .35f || wys > 9f) return false; float lot = Lot(wys, out float T); for (int i = 0; i < 3; i++) { var p = st + kier * (kr + lot * (.8f + .2f * i)); float ta = BraxWyspaJeziora.TaflaPod(new Vector3(p.x, st.y, p.z)); if (Mathf.Abs(ta - t0) > 1.5f && i > 0) return false; if (i == 0) wys = st.y - ta; if (Ziemia(new Vector3(p.x, ta + .6f, p.z), .6f + Mathf.Lerp(1.35f, 2.4f, wys / 12f) * H / 1.8f, out _)) return false; t0 = ta; }
        // poręcz, skała albo gałąź na drodze
        int n = Physics.CapsuleCastNonAlloc(st + Vector3.up * (r + .35f), st + Vector3.up * (H - r), r * .8f, kier, trS, kr + 1.6f, maska, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!trS[i].transform.IsChildOf(transform) && !(trS[i].collider is CharacterController) && trS[i].distance > 0f) return false;
        float g = 9.81f * H / 1.8f, v0 = 1.55f * H / 1.8f; for (int i = 3; i < 12; i++) { float t = T * i / 12f; if (Physics.CheckSphere(st + kier * (kr + lot * t / T) + Vector3.up * (v0 * t - .5f * g * t * t + .5f * H), r * 1.1f, maska, QueryTriggerInteraction.Ignore)) return false; } return true;
    }
    // jak daleko i jak długo leci z danej wysokości
    float Lot(float w, out float T) { float g = 9.81f * player.body.height / 1.8f, v0 = 1.55f * player.body.height / 1.8f; T = (v0 + Mathf.Sqrt(v0 * v0 + 2f * g * (w + .30f * player.body.height))) / g; return Mathf.Max(DivePath[DivePath.Length - 1].x - Wybicie, 3.4f * T); }
    void ZacznijSkok(Vector3 kier, float brzegOd, float wys)
    {
        if (!ramaS) { ramaS = new GameObject("BRAXHORN skok na główkę").transform; ramaS.gameObject.hideFlags = HideFlags.DontSave; } ramaS.SetPositionAndRotation(transform.position + kier * brzegOd, Quaternion.LookRotation(-kier)); boat = null; brzeg = null; rama = ramaS; edge = Vector3.zero; ladder = false; skok = 1f; start = ramaS.InverseTransformPoint(transform.position); startFacing = Quaternion.Inverse(ramaS.rotation) * transform.rotation; diveStart = transform.position;
        // stoi blisko brzegu: rozbieg zaczyna się w połowie; dalej od brzegu: dobiega
        u0S = 0f; for (float u = 0f; u < .4f; u += .005f) if (Wybicie - DiveTravel(u).x > brzegOd - .12f) u0S = u; Begin("WaterDive"); elapsed = u0S * player.clips["WaterDive"].length; spS = Mathf.Max(1f, (brzegOd - .12f) / Mathf.Max(.2f, Wybicie - DiveTravel(u0S).x)); wysS = wys; czasS = 0f; pionS = 0f;
    }
    void KrokSkoku(float dt)
    {
        var st = player.clips["WaterDive"]; float len = st.length, uW = 0f; for (int i = 0; i < DivePath.Length; i++) if (DivePath[i].x >= Wybicie) { uW = i / (float)(DivePath.Length - 1); break; } float u = elapsed / len; var kier = -ramaS.forward; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(kier), 1f - Mathf.Exp(-dt * 12f)); Vector3 cel; float g = 9.81f * player.body.height / 1.8f, x0 = DiveTravel(u0S).x;
        if (u < uW) { elapsed = Mathf.Min(elapsed + dt / Mathf.Max(1f, spS * .8f), uW * len + .0001f); u = elapsed / len; cel = diveStart + kier * ((DiveTravel(u).x - x0) * spS); cel.y = transform.position.y - 2f * dt; odS = transform.position; pionS = 0f; tLot = 0f; }
        else
        {
            // lot po łuku: im wyżej stoi, tym dłużej ciało jest w powietrzu; obrót do wody rozkłada się na cały lot
            if (tLot == 0f) { odS = transform.position; pionS = 1.55f * player.body.height / 1.8f; } tLot += dt; float dal = Lot(wysS, out float T), k = Mathf.Clamp01(tLot / T), dl = 1.9f; if (T > 1.1f) k = Mathf.Lerp((1f - Mathf.Exp(-tLot * dl)) / (1f - Mathf.Exp(-T * dl)), k, .25f); elapsed = Mathf.Lerp(uW, .97f, k) * len; u = elapsed / len; cel = odS + kier * (dal * tLot / T) + Vector3.up * (pionS * tLot - .5f * g * tLot * tLot);
            if (tLot >= T) { float v = g * T - pionS; Koniec(); BraxMokrzyMM.Wskok(transform.position, kier, Mathf.Clamp01(v / 13f + .25f)); return; }
        }
        st.speed = 0f; st.time = elapsed; player.clips.Sample(); player.body.Move(cel - transform.position); czasS += dt; if (czasS > 9f) Koniec();
    }
    void Koniec()
    {
        wysS = -1f; Cancel(); BraxChampionsPoolSwimVolume st = null; foreach (var z in BraxChampionsPodWoda.Strefy) if (z && z.allowsSwimming && z.waterSurface && z.Obszar.Contains(transform.position) && z.WObrysie(transform.position)) st = z; if (st) player.EnterSwimmingZone(st.Numer(), st.waterSurface.position.y); player.FinishWaterAction(true);
    }
#endif
    public string Prompt()
    {
        var ratunek = BraxLinaStatku.Znajdz(player);
        if (ratunek) return player.Swimming ? "WEJDŹ PO LINIE" : "SKOCZ NA GŁÓWKĘ";
        if (!Find(out var przyBurcie, out _, out bool atLadder, out bool deck))
        {
            // (owner 7.12 23:34 "w basenie tak samo") a pool's edge
#if BRAX_WINDOWS
            if (Time.unscaledTime > pytS) { pytS = Time.unscaledTime + .2f; mozeS = SkokZBrzegu(out _, out _, out _); } if (mozeS && !player.Swimming) return "SKOCZ NA GŁÓWKĘ";
#endif
            if (!FindBasen(out var brzegBasenu, out _, out bool naBrzegu)) return null;
            return naBrzegu ? "SKOCZ DO WODY" : brzegBasenu.drabinka ? "WEJDŹ PO DRABINCE" : "WYJDŹ Z WODY";
        }
        if (deck && DoSteru(przyBurcie)) return "STERUJ · " + przyBurcie.label;
        if (deck && Pomost(przyBurcie, out _)) return "ZEJDŹ NA POMOST";
        return deck ? "SKOCZ NA GŁÓWKĘ" : atLadder ? "WEJDŹ PO DRABINCE" : "PODCIĄGNIJ SIĘ NA POKŁAD";
    }

    // Only at the original berth. Never project the quay's coordinates onto
    // a moving hull or use another vessel as ground. Keep the physical gangway
    // of the classic yacht and the Riva's original walkable side deck.
    bool Pomost(BraxVessel v, out Vector3 stopy)
    {
        stopy = Vector3.zero;
        if (!v.sterZRufy || v.wejscieZKei == Vector3.zero ||
            (v.transform.position - v.moor).sqrMagnitude >= 9f ||
            Mathf.Abs(Mathf.DeltaAngle(v.transform.eulerAngles.y, v.moorYaw)) > 15f) return false;
        const int mask = ~((1 << 8) | (1 << 29));
        var cel = v.wejscieZKei;
        if (!Physics.Raycast(cel + Vector3.up * .5f, Vector3.down, out var hit, 1f, mask,
            QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - cel.y) > .12f ||
            hit.normal.y < .85f || hit.collider.GetComponentInParent<BraxVessel>()) return false;
        float r = player.body.radius;
        var p = hit.point + Vector3.up * (player.body.skinWidth + .04f);
        if (Physics.CheckCapsule(p + Vector3.up * r, p + Vector3.up * (player.body.height - r),
            r, mask, QueryTriggerInteraction.Ignore)) return false;
        stopy = p;
        return true;
    }

    bool DoSteru(BraxVessel v) => v.sterZRufy && Vector3.Dot(transform.forward, v.transform.forward) > .25f;

    public bool TryAction(string key)
    {
        if (Busy) return true;
        if (key != "action" && key != "jump") return false;
        var ratunek = BraxLinaStatku.Znajdz(player);
        if (ratunek)
        {
            if ((!player.Swimming || key == "action") && ratunek.Zacznij(player)) lina = ratunek;
            return true;
        }
        if (!Find(out var picked, out var lip, out bool atLadder, out bool deck))
        {
#if BRAX_WINDOWS
            if (SkokZBrzegu(out var kierS, out float brzegS, out float wysokoS)) { ZacznijSkok(kierS, brzegS, wysokoS); return true; }
#endif
            return AkcjaBasenu(key);
        }
        if (deck && key == "action" && DoSteru(picked)) { picked.Board(player); return true; }
        if (deck && Pomost(picked, out var stopy))
        {
            if (key == "action") player.TravelTo(stopy);
            return true;
        }
        // The separate jump button can also be pressed while facing the helm.
        if (deck && DoSteru(picked) && !OtwartaWoda(picked, lip, transform.position)) return true;
        if (!deck && !DeckUnderFeet(picked, lip, out landingOnBoat)) return false;
        boat = picked; rama = picked.transform; brzeg = null; edge = lip; ladder = atLadder; skok = 1f;
        start = boat.transform.InverseTransformPoint(transform.position);
        startFacing = Quaternion.Inverse(boat.transform.rotation) * transform.rotation;
        diveStart = transform.position;
        // Vaults use the current boat frame. The controller resumes once the soles are on deck.
        if (!deck) player.body.enabled = false;
        Begin(deck ? "WaterDive" : "WaterEdge");
        return true;
    }

    // ---------------------------------------------------------------- a pool's edge (owner 7.12 23:34 "w basenie tak samo")
    // The same clips and the same phases as at a boat: the edge's frame (BraxChampionsBrzegBasenu: +z from the water to the
    // deck) stands in for the boat's. On the deck by the edge, facing the water: the head-first dive, where the pool has the
    // dive's 6 m of clear water ahead. In the water at the edge: the hands on the edge (or the ladder), the pull-up, onto the deck.
    bool FindBasen(out BraxChampionsBrzegBasenu wybrany, out Vector3 lip, out bool naBrzegu) => FindBasen(out wybrany, out lip, out naBrzegu, out _);
    bool FindBasen(out BraxChampionsBrzegBasenu wybrany, out Vector3 lip, out bool naBrzegu, out float skala)
    {
        wybrany = null; lip = Vector3.zero; naBrzegu = false; skala = 1f;
        if (Busy || player.vessel || player.seat || player.championsCar || !player.body.enabled) return false;
        float best = float.PositiveInfinity;
        foreach (var s in BraxChampionsBrzegBasenu.Wszystkie)
        {
            if (!s || !s.isActiveAndEnabled) continue;
            var local = s.transform.InverseTransformPoint(transform.position);
            var anchor = s.lip;
            if (!s.drabinka) anchor.x = Mathf.Clamp(local.x, s.lip.x - s.polSzer, s.lip.x + s.polSzer);   // the grip follows the swimmer along the side
            var d = local - anchor;
            if (Mathf.Abs(d.x) > (s.drabinka ? .95f : .05f) || d.z < -2.35f || d.z > BrzegOd) continue;
            // on the deck: at the edge itself and facing the water (so the deck's other things keep their button)
            bool deck = d.z >= -.25f && Mathf.Abs(d.y) < .42f && player.body.isGrounded && !player.Swimming
                && Vector3.Dot(transform.forward, s.transform.forward) < -.6f;
            if (!deck && (!player.Swimming || d.y >= 0f || d.y < -3.2f || d.z > .15f)) continue;
            float miejsce = deck ? s.MiejsceNaSkok(anchor, transform.position, DivePath[DivePath.Length - 1].x) : 1f;
            if (miejsce <= 0f) continue;
            float score = d.x * d.x + d.z * d.z;
            if (score >= best) continue;
            best = score; wybrany = s; lip = anchor; naBrzegu = deck; skala = miejsce;
        }
        if (!wybrany && player.Swimming) { wybrany = BraxWyjscieZWody.Szukaj(player, player.TaflaPlywania); lip = Vector3.zero; naBrzegu = false; skala = 1f; }
        return wybrany;
    }

    bool AkcjaBasenu(string key)
    {
        if (!FindBasen(out var s, out var lip, out bool deck, out float skala)) return false;
        if (!deck && !s.Lad(lip, out landingOnBoat)) return false;
        boat = null; brzeg = s; rama = s.transform; edge = lip; ladder = s.drabinka; skok = skala;
        start = rama.InverseTransformPoint(transform.position);
        startFacing = Quaternion.Inverse(rama.rotation) * transform.rotation;
        diveStart = transform.position;
        if (!deck) player.body.enabled = false;
        Begin(deck ? "WaterDive" : "WaterEdge");
        return true;
    }

    void Begin(string name)
    {
        phase = name; elapsed = 0f;
        var state = player.clips[name];
        if (state == null) throw new InvalidOperationException("Original Brax missing " + name);
        player.clips.Play(name);
        state.wrapMode = WrapMode.ClampForever;
        state.time = 0; state.speed = 0;
    }

    float Sole() => Mathf.Min(Mathf.Min(leftFoot.position.y, rightFoot.position.y),
                               Mathf.Min(leftToe.position.y, rightToe.position.y));
    public void Cancel()
    {
        if (lina) { lina.Przerwij(); lina = null; }
        if (phase == null) return;
        if (phase != "StandOnDeck") player.clips.Stop(phase);
        if (!player.body.enabled) player.body.enabled = true;
        phase = null; boat = null; rama = null; brzeg = null;
#if BRAX_WINDOWS
        wysS = -1f;
#endif
    }
    void OnDisable() { if (player) Cancel(); }
#if BRAX_WINDOWS
    float pytS; bool mozeS;
#endif

#if BRAX_WINDOWS
    // PŁYWANIE (właściciel 28.12.2026, 21:54, film: „dziwnie pływa”): ciało leżało na wodzie jak na szkle, stopy nad lustrem, twarz cały czas pod wodą. Teraz biodra i nogi są niżej, klatka i głowa wyżej,
    // patrzy przed siebie i zanurza twarz tylko przy wyciągnięciu rąk. Sam ruch rąk i nóg zostaje z jego nagrania.
    float skos; Transform biodra, szyja, udoL, udoP;
    void LateUpdate()
    {
        if (!player || !head || !player.visual) return; bool plynie = player.Swimming && !Busy && BraxChampionsPodWoda.Glebokosc <= 0f && player.clips.enabled && player.clips.IsPlaying("WaterSwim"); skos = Mathf.MoveTowards(skos, plynie ? 1f : 0f, Time.deltaTime * 2.6f); if (skos <= .001f) return;
        if (!biodra) foreach (Transform t in player.visual.GetComponentsInChildren<Transform>(true)) { if (t.name.EndsWith("Hips", StringComparison.Ordinal)) biodra = t; else if (t.name.EndsWith("Neck", StringComparison.Ordinal)) szyja = t; else if (t.name.EndsWith("LeftUpLeg", StringComparison.Ordinal)) udoL = t; else if (t.name.EndsWith("RightUpLeg", StringComparison.Ordinal)) udoP = t; } if (!biodra) return;
        float w = skos * skos * (3f - 2f * skos); var pr = transform.right; var f = transform.forward; biodra.rotation = Quaternion.AngleAxis(-11f * w, pr) * biodra.rotation;
        // ręce daleko z przodu = wyciągnięcie, twarz schodzi do wody; ręce przy klatce = wdech, głowa w górę
        float przed = Vector3.Dot((leftHand.position + rightHand.position) * .5f - biodra.position, f) / player.body.height, wdech = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, .62f, przed)); float glowa = Mathf.Lerp(-14f, -34f, wdech) * w; if (szyja) szyja.rotation = Quaternion.AngleAxis(glowa * .45f, pr) * szyja.rotation; head.rotation = Quaternion.AngleAxis(glowa * .55f, pr) * head.rotation;
        // kopnięcie węższe i pod wodą: rozstaw ud najwyżej jak u człowieka
        Uda(udoL, leftFoot, w, pr, f); Uda(udoP, rightFoot, w, pr, f);
    }
    void Uda(Transform udo, Transform stopa, float w, Vector3 pr, Vector3 f)
    {
        if (!udo || !stopa) return; var d = stopa.position - udo.position; float bok = Vector3.Dot(d, pr), tyl = -Vector3.Dot(d, f), kat = Mathf.Atan2(Mathf.Abs(bok), Mathf.Max(.05f, tyl)) * Mathf.Rad2Deg; if (kat > 30f) { float za = Mathf.Min(kat - 30f, 32f) * .8f * w; udo.rotation = Quaternion.AngleAxis(Mathf.Sign(bok) * za, Vector3.up) * udo.rotation; }
        float nad = stopa.position.y - (player.TaflaPlywania - .06f * player.body.height); if (nad > 0f) { float dl = Mathf.Max(.2f, Vector3.Distance(stopa.position, udo.position)); udo.rotation = Quaternion.AngleAxis(-Mathf.Min(30f, Mathf.Asin(Mathf.Clamp01(nad / dl)) * Mathf.Rad2Deg) * w, pr) * udo.rotation; }
    }
#endif

    public void Step(float dt)
    {
        if (lina) { if (!lina.Krok(dt)) lina = null; return; }
#if BRAX_WINDOWS
        if (wysS >= 0f && phase == "WaterDive") { KrokSkoku(dt); return; }
#endif
        if (!rama || !rama.gameObject.activeInHierarchy || (boat && !boat.isActiveAndEnabled)) { Cancel(); return; }
        if (phase == "StandOnDeck")
        {
            elapsed += dt;
            var landing = rama.TransformPoint(landingOnBoat);
            var centre = (leftFoot.position + rightFoot.position) * .5f;
            transform.position += Vector3.ProjectOnPlane(landing - centre, Vector3.up)
                + Vector3.up * (landing.y - Sole() + player.body.skinWidth);
            if (elapsed >= .32f)
            {
                Cancel();
                player.FinishWaterAction(false);
            }
            return;
        }
        var state = player.clips[phase];
        elapsed = Mathf.Min(state.length, elapsed + dt);
        state.speed = 0; state.time = elapsed;
        player.clips.Sample();
        var ship = rama;
        var f = Vector3.ProjectOnPlane(ship.forward, Vector3.up).normalized;
        float u = elapsed / state.length, smooth = Mathf.SmoothStep(0f, 1f, u);
        bool dive = phase == "WaterDive";
        var face = Quaternion.LookRotation(dive ? -f : f);
        transform.rotation = phase == "WaterEdge" || dive
            ? Quaternion.Slerp(ship.rotation * startFacing, face, Mathf.Clamp01(elapsed * 5f)) : face;
        var grip = ship.TransformPoint(edge);
        var hands = (leftHand.position + rightHand.position) * .5f - transform.position;
        if (dive)
        {
            var path = DiveTravel(u);
            var target = diveStart - f * (path.x * skok) + Vector3.up * path.y;
            player.body.Move(target - transform.position);
        }
        else if (phase == "WaterEdge")
        {
            var catchPoint = grip - Vector3.up * (ladder ? 2f * RungPitch : 0f);
            transform.position = Vector3.Lerp(ship.TransformPoint(start), catchPoint - hands, smooth);
        }
        else if (phase == "WaterLadder")
        {
            // The FBX plants the left hand first, then the right at mid-cycle.
            // Transfer weight only when both hands are in contact.
            Vector3 left = grip - ship.right * .20f - (leftHand.position - transform.position);
            Vector3 right = grip + ship.right * .20f - (rightHand.position - transform.position);
            Vector3 first = left - Vector3.up * (2f * RungPitch);
            Vector3 middle = right - Vector3.up * RungPitch;
            var locked = Vector3.Lerp(first, middle, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.46f, .56f, u)));
            locked = Vector3.Lerp(locked, left, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.90f, .98f, u)));
            transform.position = Vector3.Lerp(ship.TransformPoint(start), locked,
                Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 8f)));
        }
        else
        {
            var standing = ship.TransformPoint(landingOnBoat);
            var soleOffset = Sole() - transform.position.y;
            var footCentre = (leftFoot.position + rightFoot.position) * .5f - transform.position;
            var onDeck = standing - Vector3.ProjectOnPlane(footCentre, Vector3.up) - Vector3.up * soleOffset;
            var handRoot = grip - hands;
            var pulled = Vector3.Lerp(handRoot, onDeck, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .94f, u)));
            transform.position = Vector3.Lerp(ship.TransformPoint(start), pulled, Mathf.SmoothStep(0f, 1f, Mathf.Min(u * 7f, 1f)));
        }
        if (elapsed < state.length) return;
        start = ship.InverseTransformPoint(transform.position);
        if (phase == "WaterEdge") Begin(ladder ? "WaterLadder" : "WaterPull");
        else if (phase == "WaterLadder") Begin("WaterPull");
        else
        {
            if (!dive)
            {
                phase = "StandOnDeck"; elapsed = 0f;
                player.clips["Idle"].speed = 1f;
                player.clips.CrossFade("Idle", .26f, PlayMode.StopAll);
                return;
            }
            var basen = brzeg ? brzeg.Woda(transform.position, 0f) ?? brzeg.strefa : null;   // the pool dived into (Cancel clears the edge)
            Cancel();
            // The swim zone ignores clips while Busy. Initialise buoyancy at the
            // real splash immediately, even when the next physics tick is later.
            var zone = basen ? basen : StrefaMorza(transform.position);
            if (zone && zone.Obszar.Contains(transform.position) && zone.WObrysie(transform.position))
                player.EnterSwimmingZone(zone.Numer(), zone.waterSurface.position.y);
            player.FinishWaterAction(dive);
        }
    }

    // Forward/vertical hip travel from Run To Dive.FBX, expressed in world units on the 0.024 Brax rig.
    static readonly Vector2[] DivePath = { new Vector2(0.0000f, 0.0000f),
        new Vector2(0.3304f, -0.0656f),
        new Vector2(0.6125f, -0.1088f),
        new Vector2(0.9042f, -0.1217f),
        new Vector2(1.2566f, -0.1012f),
        new Vector2(1.5849f, -0.0665f),
        new Vector2(1.8530f, -0.0251f),
        new Vector2(2.1002f, 0.0616f),
        new Vector2(2.3568f, 0.1483f),
        new Vector2(2.6330f, 0.2064f),
        new Vector2(2.9253f, 0.2873f),
        new Vector2(3.2423f, 0.3546f),
        new Vector2(3.5683f, 0.3636f),
        new Vector2(3.9113f, 0.2941f),
        new Vector2(4.2751f, 0.1366f),
        new Vector2(4.6275f, -0.0963f),
        new Vector2(4.9494f, -0.3915f),
        new Vector2(5.2677f, -0.7428f),
        new Vector2(5.5605f, -1.1379f),
        new Vector2(5.8461f, -1.5780f),
        new Vector2(6.1261f, -2.0554f) };
    internal static Vector2 DiveTravel(float t)
    {
        float frame = Mathf.Clamp01(t) * (DivePath.Length - 1);
        int i = Mathf.Min((int)frame, DivePath.Length - 2);
        return Vector2.Lerp(DivePath[i], DivePath[i + 1], frame - i);
    }
}

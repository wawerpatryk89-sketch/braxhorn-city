using UnityEngine;

// KORO, STRAŻNIK JASKINI (model, ruchy i zachowanie według paczki właściciela V4; miejsca z jaskinia_koro.json). Mieszka w jaskini, obchodzi plac, wspina się na pnie. Prawdziwy atak włączony 28.12.2026 (właściciel, 18:45 i 18:51).
public sealed class BraxKoro : MonoBehaviour
{
    public Animation ruch; public AudioSource glos; public AudioClip oddech, pomruk, beben, ryk, zryw, kora, piesc, krok;
    public Vector3 legowisko, start, wejscie, plac, kwiat, srodekPlacu, komora; public Vector3[] pnie; public float[] pnieKat; public Vector2[] granica; public float K = 1.2944f, promienKomory = 14f;
    enum S { Idle, Alert, Walk, Display, Roar, Charge, Smash, Climb, Watch, Descend, RendThrow }
    static readonly string[] N = System.Enum.GetNames(typeof(S)); S s; float wiek, dl, dzwiek, wysokosc, nastKrok, przerwa, spokoj; bool zagral; Vector3 cel, stopa, kierunek; int punkt, pien = -1, pokaz; bool intruz, byl; float wn = 1f; readonly RaycastHit[] tr = new RaycastHit[12];
    /// <summary>dla pilota</summary>
    public static BraxKoro Jest { get; private set; } public string Opis => N[(int)s] + " " + wiek.ToString("F1") + " s, punkt " + punkt + ", intruz " + intruz + ", złość " + zl.ToString("F2") + (atak ? ", ATAK" : "") + (spi ? ", śpi" : "") + ", miejsce " + transform.position.ToString("F1");
    // głos goryla ma się przebić przez las i wodospad (właściciel 28.12.2026, 18:44: „nie ma w ogóle głosu”)
    void Glosno() { if (!glos) return; glos.priority = 0; glos.volume = 1f; glos.spatialBlend = .82f; glos.minDistance = 18f; glos.maxDistance = 320f; glos.spread = 40f; }
    void OnEnable() { Jest = this; Glosno(); BraxGymPlayer.OnCios += Uderzyl; Graj(S.Idle); przerwa = 6f; punkt = 0; }
    void OnDisable() { BraxGymPlayer.OnCios -= Uderzyl; if (Jest == this) Jest = null; if (wn < 1f) BraxSwiatloURP.Wnetrze = wn = 1f; }
    void Graj(S n)
    {
        s = n; wiek = 0f; zagral = false; dzwiek = 0f; var k = ruch[N[(int)n]]; if (k == null) { Debug.LogWarning("BRAX_KORO brak ruchu " + n); return; } dl = k.length; k.time = 0f; k.speed = n == S.Climb || n == S.Descend ? 0f : n == S.Charge ? 8.3f / 5.92f : 1f;
        k.wrapMode = n == S.Roar || n == S.Display || n == S.Smash || n == S.Alert || n == S.RendThrow ? WrapMode.ClampForever : WrapMode.Loop; ruch.CrossFade(N[(int)n], n == S.Charge || n == S.Smash || n == S.RendThrow ? .1f : .22f);
    }
    void D(AudioClip c, float g) { if (c && glos) { glos.pitch = Random.Range(.96f, 1.04f); glos.PlayOneShot(c, g); } }
    void Odglosy()
    {
        if (wiek < dzwiek) return; switch (s)
        {
            case S.Idle: case S.Watch: if (Random.value < .3f) D(pomruk, .45f); else D(oddech, .75f); dzwiek = wiek + Random.Range(2.6f, 5f); break;
            case S.Walk: D(krok, .35f); dzwiek += .625f; break;
            case S.Charge: if (!zagral) { zagral = true; D(zryw, 1f); } D(krok, .8f); dzwiek += 7f / 24f * 5.92f / 8.3f; break;
            case S.Climb: case S.Descend: D(kora, .5f); dzwiek += dl * .5f; break;
            case S.Alert: D(pomruk, .8f); dzwiek = 1e9f; break;
            case S.Display: if (!zagral) { zagral = true; D(pomruk, .4f); dzwiek = .855f; } else { D(beben, 1f); dzwiek = 1e9f; } break;
            case S.Roar: if (wiek > .3f) { D(ryk, 1f); dzwiek = 1e9f; } break;
            case S.RendThrow: if (!zagral) { zagral = true; D(zryw, 1f); } dzwiek = 1e9f; break;
            case S.Smash: if (wiek > 13f / 24f) { D(piesc, 1f); dzwiek = 1e9f; } break;
        }
    }
    bool WTerenie(Vector3 p, float zapas)
    {
        if (p.y < srodekPlacu.y - 9f * K || p.y > srodekPlacu.y + 14f * K) return false; if ((p - komora).sqrMagnitude < promienKomory * promienKomory * K * K) return true; bool w = false; var q = new Vector2(p.x, p.z); var c = new Vector2(srodekPlacu.x, srodekPlacu.z); float r = (q - c).magnitude; if (r > .01f) q = c + (q - c) * Mathf.Max(0f, 1f - zapas / r); for (int i = 0, k = granica.Length - 1; i < granica.Length; k = i++) if (granica[i].y > q.y != granica[k].y > q.y && q.x < (granica[k].x - granica[i].x) * (q.y - granica[i].y) / (granica[k].y - granica[i].y) + granica[i].x) w = !w; return w;
    }
    float Ziemia(Vector3 p, float y)
    {
        int n = Physics.RaycastNonAlloc(new Vector3(p.x, y + 2.2f * K, p.z), Vector3.down, tr, 7f * K, ~0, QueryTriggerInteraction.Ignore); float naj = float.NegativeInfinity; for (int i = 0; i < n; i++) { var h = tr[i]; if (h.transform.IsChildOf(transform) || h.rigidbody || h.collider is CharacterController) continue; if (h.point.y > naj && h.point.y < y + 1.3f * K) naj = h.point.y; } return naj > float.NegativeInfinity ? naj : y;
    }
    void Obroc(Vector3 d, float szyb, float dt) { d.y = 0f; if (d.sqrMagnitude < .01f) return; kierunek = Vector3.RotateTowards(kierunek.sqrMagnitude < .1f ? transform.forward : kierunek, d.normalized, szyb * Mathf.Deg2Rad * dt, 1f); }
    bool Idz(Vector3 c, bool bieg, float stop, float dt)
    {
        var p = transform.position; var d = c - p; d.y = 0f; float o = d.magnitude; if (o < stop) return true; Obroc(d, bieg ? 320f : 130f, dt); float zgoda = Vector3.Dot(kierunek, d / o); if (s != (bieg ? S.Charge : S.Walk)) Graj(bieg ? S.Charge : S.Walk); float v = (bieg ? 8.3f : 1.1872f) * K * Mathf.Clamp01((zgoda - .2f) * 1.6f); if (bieg)
        {
            var od = p + Vector3.up * .95f * K; if (Zawada(od, kierunek, 2.6f * K)) { float najk = 0f; for (int i = 1; i <= 5; i++) { if (!Zawada(od, Quaternion.Euler(0f, i * 19f, 0f) * kierunek, 2.8f * K)) { najk = i * 19f; break; } if (!Zawada(od, Quaternion.Euler(0f, -i * 19f, 0f) * kierunek, 2.8f * K)) { najk = -i * 19f; break; } } if (najk == 0f) v = 0f; else kierunek = Quaternion.Euler(0f, Mathf.Sign(najk) * Mathf.Min(Mathf.Abs(najk), 520f * dt), 0f) * kierunek; if (Zawada(od, kierunek, .9f * K)) v *= .15f; }
        }
        p += kierunek * Mathf.Min(v * dt, o); transform.position = p; return false;
    }
    bool Zawada(Vector3 od, Vector3 k, float ile) { int n = Physics.SphereCastNonAlloc(od, .38f * K, k, tr, ile, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var h = tr[i]; if (h.distance <= 0f || h.transform.IsChildOf(transform) || h.rigidbody || h.collider is CharacterController || h.collider is TerrainCollider && h.normal.y > .55f || h.normal.y > .7f) continue; return true; } return false; }
    void Postaw(float dt)
    {
        var p = transform.position; var f = kierunek; f.y = 0f; if (f.sqrMagnitude < .01f) f = Vector3.forward; f.Normalize(); float a = Ziemia(p + f * .75f * K, p.y), b = Ziemia(p - f * .75f * K, p.y), c = Ziemia(p, p.y); p.y = Mathf.Lerp(p.y, Mathf.Lerp(c, (a + b) * .5f, .5f), 1f - Mathf.Exp(-dt * 12f)); transform.position = p; float st = Mathf.Clamp(Mathf.Atan2(a - b, 1.5f * K) * Mathf.Rad2Deg, -24f, 24f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f) * Quaternion.Euler(-st, 0f, 0f), 1f - Mathf.Exp(-dt * 10f));
    }
    // ---------------- CHARAKTER KORO (właściciel 28.12.2026, 18:44–18:51: „konkretny, szczegółowy charakter”, „goryl jest czujny”, „dorwie, to zabija od razu”) ----------------
    // Samotny srebrnogrzbiety. Świt: wychodzi na próg, ryczy na całą dolinę i bije się w pierś. Przedpołudnie: obchodzi plac, wchodzi na pień i patrzy z góry. Południe: siedzi w cieniu jaskini. Popołudnie: drugi pień, plac, siada przy Aurelii.
    // Wieczór: próg i ostatni ryk. Noc: śpi na legowisku, budzi go bieg albo ktoś bardzo blisko. W deszczu siedzi w środku. Obce zwierzęta przegania rykiem.
    // Złość rośnie, im dłużej ktoś jest na jego terenie, im bliżej kwiatu i im szybciej biegnie; spada, gdy się cofa. Patrzy → ryczy i bije w pierś → szarża na postrach → prawdziwy atak: cios, chwyt, rozszarpanie i wyrzut. Po kradzieży kwiatu pamięta i atakuje od razu.
    public static float Zlosc { get; private set; } public static bool Uraza; float zl, budzik, pogon, przeg; bool atak, spi, zlapal; Transform dl1, dl2;
    /// <summary>kto odciąga jego uwagę (ekipa w misji): goryl idzie do najbliższego, ale do kwiatu wraca zawsze</summary>
    public static readonly System.Collections.Generic.List<Transform> Ekipa = new System.Collections.Generic.List<Transform>();
    public void Zly(float ile) { zl = Mathf.Clamp01(zl + ile); }
    // CIOS TRAFIA W CIAŁO (właściciel 28.12.2026, 20:38): dłonie w chwili uderzenia dochodzą do klatki piersiowej, a przy trafieniu ruch zatrzymuje się na mgnienie, jak przy prawdziwym ciężarze
    Vector3 ciosM = new Vector3(0f, .6f, 1.35f); float stopklatka, bylaSzyb = -1f; struct Reka { public Transform a, b, c, d; } readonly Reka[] rece = new Reka[2]; float wagaR; Vector3 celR;
    void Zmierz()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true)) { int i = t.name.EndsWith(".L") ? 0 : t.name.EndsWith(".R") ? 1 : -1; if (i < 0) continue; if (t.name.StartsWith("Upper.")) rece[i].a = t; else if (t.name.StartsWith("Fore.")) rece[i].b = t; else if (t.name.StartsWith("Palm.")) rece[i].c = t; else if (t.name.StartsWith("Fingers.")) rece[i].d = t; }
        var k = ruch["Smash"]; if (k == null || !dl1 || !dl2) return; k.clip.SampleAnimation(ruch.gameObject, 13f / 24f); ciosM = Quaternion.Inverse(transform.rotation) * ((dl1.position + dl2.position) * .5f - transform.position) / K; ciosM.y = 0f; var te = ruch[N[(int)s]]; if (te != null) te.clip.SampleAnimation(ruch.gameObject, te.time);
    }
    void Stopklatka(float dt)
    {
        var k = ruch["Smash"]; if (k == null) return; if (stopklatka > 0f && s == S.Smash) { if (bylaSzyb < 0f) bylaSzyb = k.speed; k.speed = .04f; stopklatka -= dt; if (stopklatka > 0f) return; } if (bylaSzyb >= 0f) { if (s == S.Smash && k.speed < .1f) k.speed = bylaSzyb; bylaSzyb = -1f; } stopklatka = 0f;
    }
    void RekaDo(Reka r, Vector3 cel, float w)
    {
        if (!r.a || !r.b || !r.c || w <= 0f) return; Vector3 A = r.a.position, B = r.b.position, C = r.c.position; cel = Vector3.Lerp(C, cel, w); var k = cel - A; float l1 = (B - A).magnitude, l2 = (C - B).magnitude, L = Mathf.Clamp(k.magnitude, Mathf.Abs(l1 - l2) * 1.05f, (l1 + l2) * .985f); if (k.sqrMagnitude < 1e-6f) return; k.Normalize();
        var n = Quaternion.FromToRotation(C - A, k) * (B - A - Vector3.Project(B - A, C - A)); n -= Vector3.Project(n, k); if (n.sqrMagnitude < 1e-8f) return; n.Normalize(); float x = (l1 * l1 + L * L - l2 * l2) / (2f * L), y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); var B2 = A + k * x + n * y; var rc = r.c.rotation; r.a.rotation = Quaternion.FromToRotation(B - A, B2 - A) * r.a.rotation; r.b.rotation = Quaternion.FromToRotation(r.c.position - r.b.position, A + k * L - r.b.position) * r.b.rotation; r.c.rotation = rc;
    }
    float wagaCh;
    void Rece()
    {
        bool trz = autoEt == 2 && trzymaneAuto && trzymaneAuto.Trzymane; wagaCh = Mathf.MoveTowards(wagaCh, trz ? 1f : 0f, Time.deltaTime * (trz ? 2.6f : 9f)); if (trz && rece[0].a && rece[1].a) { var p0 = trzymaneAuto.Uchwyt(-1f); var p1 = trzymaneAuto.Uchwyt(1f); for (int i = 0; i < 2; i++) { var r = rece[i]; float str = Vector3.Dot(r.a.position - transform.position, transform.right); bool pierw = Vector3.Dot(p0 - p1, transform.right) * str > 0f; var cel = pierw ? p0 : p1; for (int n = 0; n < 2; n++) RekaDo(r, r.d ? cel - (r.d.position - r.c.position) : cel, Mathf.SmoothStep(0f, 1f, wagaCh)); } return; }
        float w = 0f; if (s == S.Smash && ruch["Smash"] != null && atak) { float t = ruch["Smash"].time - 13f / 24f; w = t < 0f ? Mathf.SmoothStep(0f, 1f, 1f + t / .15f) : Mathf.SmoothStep(1f, 0f, (t - .05f) / .22f); celR = autoKol ? maska : BraxZdrowieMM.Klatka_ + Vector3.up * (.10f * K); if ((celR - transform.position).sqrMagnitude > (autoKol ? 12.5f : 9f) * K * K) w = 0f; }
        wagaR = Mathf.MoveTowards(wagaR, w, Time.deltaTime * 14f); if (wagaR <= .01f || !rece[0].a) return; for (int i = 0; i < 2; i++) { var c = celR + transform.right * ((i == 0 ? -.13f : .13f) * K); if (rece[i].c && Vector3.Dot(rece[i].c.position - transform.position, transform.right) * (i == 0 ? -1f : 1f) < 0f) c = celR - transform.right * ((i == 0 ? -.13f : .13f) * K); if ((c - rece[i].c.position).magnitude < 1.5f * K) RekaDo(rece[i], c, wagaR); }
    }
    void Dlonie() { if (dl1) return; foreach (var t in GetComponentsInChildren<Transform>(true)) { if (t.name == "Palm.L") dl1 = t; else if (t.name == "Palm.R") dl2 = t; } Zmierz(); }
    Zwierze obce; float obceOd, alarmOd; bool zagralO;      // zwierzę, które weszło na jego teren
    bool Swit => Natura.Godzina > 5f && Natura.Godzina < 7.5f; bool Upal => Natura.Godzina > 11.5f && Natura.Godzina < 14.5f; bool Wieczor => Natura.Godzina > 18.5f && Natura.Godzina < 21f; bool Noc => Natura.Godzina >= 21.5f || Natura.Godzina < 5f;
    void Update()
    {
        float dt = Time.deltaTime; var g = BraxChampionsGry.Gracz; if (dt <= 0f) return; var gp = g ? g.transform.position : Vector3.one * 1e6f; float dal = Vector3.Distance(gp, transform.position); bool licz = dal < 260f; if (ruch.enabled != licz) ruch.enabled = licz; if (!licz) return;
        bool wolnyG = g && Natura.GraczPieszo && !BraxZdrowieMM.Lezy; var celP = gp; Transform kogo = wolnyG ? g.transform : null; float zas = wolnyG ? dal : 1e9f; foreach (var e in Ekipa) if (e && e.gameObject.activeInHierarchy) { float d0 = Vector3.Distance(e.position, transform.position); if (d0 < zas * .8f) { zas = d0; celP = e.position; kogo = e; } }
        var auto = g && Natura.GraczAuto ? g.championsCar : null; if (auto && !auto.Transitioning) { celP = auto.transform.position; kogo = auto.transform; zas = Vector3.Distance(celP, transform.position); if (!autoKol || !autoKol.transform.IsChildOf(kogo)) { autoKol = null; float naj = 0f; foreach (var q in auto.GetComponentsInChildren<BoxCollider>()) if (!q.isTrigger && q.bounds.size.sqrMagnitude > naj) { naj = q.bounds.size.sqrMagnitude; autoKol = q; } } } else autoKol = null;
        wiek += dt; Stopklatka(dt); Odglosy(); if (kierunek.sqrMagnitude < .1f) kierunek = transform.forward; bool teren = kogo && WTerenie(celP, 0f), blisko = kogo && !teren && WTerenie(celP, 9f * K); float doKwiatu = wolnyG && BraxAurelia.Kwitnie ? Vector3.Distance(gp, kwiat) : 1e9f; bool szybko = Natura.GraczBiegnie;
        // śpi w nocy: słyszy bieg z daleka, skradanie dopiero z bliska
        if (spi) { if (!Noc || kogo && zas < (szybko ? 24f : 6.5f) * K || doKwiatu < 1.9f * K) { spi = false; budzik = 1.1f; Graj(S.Alert); zl = Mathf.Max(zl, .35f); } else { if (s != S.Idle) Graj(S.Idle); Postaw(dt); Zlosc = zl; return; } } if (budzik > 0f) { budzik -= dt; if (kogo) Obroc(celP - transform.position, 120f, dt); Postaw(dt); return; }
        Bryla(); if (autoEt == 3) { Rzucil(g, dt); return; }
        if (etap > 0) { Scena(dt); return; }
        if (s == S.Climb || s == S.Descend || s == S.Watch) { if (teren) zl = Mathf.Clamp01(zl + dt * .10f); NaPniu(teren || doKwiatu < 12f * K, dt); return; }
        if (teren || atak) spokoj = 0f; else spokoj += dt; float cofa = kogo && Vector3.Dot(Natura.GraczPredkosc, celP - transform.position) > 1f ? 1f : 0f;
        zl = Mathf.Clamp01(zl + dt * (teren ? (.085f + (doKwiatu < 9f * K ? .34f : 0f) + (szybko && cofa < .5f ? .16f : 0f) + (autoKol ? .26f : 0f) /* silnik na jego placu: długo nie czeka */ + (zas < 5f * K ? .22f : 0f) - cofa * .10f) : -.055f)); if (Uraza && teren) zl = 1f; Zlosc = zl;
        if (atak) { Atakuj(kogo, celP, g, dt); return; }
        if (teren && !intruz) { intruz = true; pokaz = 0; if (s == S.Walk || s == S.Idle) Graj(S.Alert); } if (intruz && spokoj > 7f) { intruz = false; punkt = 1; przerwa = .5f; Graj(S.Roar); }
        if (intruz)
        {
            var d = celP - transform.position; d.y = 0f; if (teren && (zl > .78f || doKwiatu < 2.6f * K || autoKol && zl > .24f))      /* auto na jego placu: rusza sam, nie czeka, aż ktoś podjedzie pod pięści (29.12.2026, 00:26) */
                { atak = true; pogon = 0f; zlapal = false; Graj(S.Charge); Atakuj(kogo, celP, g, dt); return; }
            bool pokazuje = s == S.Alert || s == S.Roar || s == S.Display || s == S.Smash; if (pokazuje) { Obroc(d, 150f, dt); if (wiek < (s == S.Alert ? Mathf.Min(dl, .9f) : dl)) { Postaw(dt); return; } }
            // ktoś idzie do kwiatu: staje między nim a Aurelią, zamiast ganiać tego, kto go odciąga
            if (wolnyG && doKwiatu < 13f * K && teren) { var mie = Vector3.Lerp(kwiat, gp, .45f); mie.y = transform.position.y; if ((mie - transform.position).magnitude > 1.6f * K) { if (!Idz(mie, true, 1.3f * K, dt)) { Postaw(dt); return; } } }
            else if (teren && d.magnitude > 5.2f * K && pokaz % 3 == 0) { if (!Idz(celP, true, 4.6f * K, dt)) { Postaw(dt); return; } }
            if (s == S.Idle && wiek < 1.1f) { Obroc(d, 150f, dt); Postaw(dt); return; }      // chwila ciszy między pokazami siły
            if (pokazuje) Graj(S.Idle); else { pokaz++; Graj(!teren ? S.Alert : zl < .22f ? S.Alert : pokaz % 3 == 1 ? S.Roar : pokaz % 3 == 2 ? S.Display : d.magnitude < 7f * K ? S.Smash : S.Roar); } Postaw(dt); return;
        }
        // obce zwierzę na placu: ryk i kilka kroków w jego stronę, zwierzę ucieka
        if (Time.time > przeg) { przeg = Time.time + 2.5f; foreach (var o in Zwierze.Wszystkie) if (o && o.mozg_Zyje && o.mozg != null && o.mozg.g.masa > 20f && (o.transform.position - transform.position).sqrMagnitude < 17f * 17f * K * K && WTerenie(o.transform.position, 0f)) { kierunek = Vector3.ProjectOnPlane(o.transform.position - transform.position, Vector3.up).normalized; Graj(S.Roar); obce = o; obceOd = Time.time; przeg = Time.time + 9f; Postaw(dt); return; } }
        if (obce)
        {
            float od0 = Vector3.Distance(obce.transform.position, transform.position); if (!obce.mozg_Zyje || Time.time - obceOd > 11f || !WTerenie(obce.transform.position, 6f * K)) { obce = null; Graj(S.Display); Postaw(dt); return; }
            if (s == S.Roar && wiek < Mathf.Min(dl, 1.5f)) { Obroc(obce.transform.position - transform.position, 180f, dt); Postaw(dt); return; } if (s == S.Smash) { if (!zagralO && wiek > 13f / 24f) { zagralO = true; if (od0 < 4f * K) { obce.mozg.Alarm(transform.position); obce.Uciekaj(transform.position); BraxKamAtak.Wstrzas(.2f); } } if (wiek < dl * .9f) { Postaw(dt); return; } }
            if (od0 < 15f * K && Time.time - alarmOd > 1.2f) { alarmOd = Time.time; obce.mozg.Alarm(transform.position); } if (Idz(obce.transform.position, true, 2.4f * K, dt)) { zagralO = false; Graj(S.Smash); } Postaw(dt); return;
        }
        // spokojny dzień: jaskinia → próg → plac → pień → plac → próg → jaskinia, o każdej porze trochę inaczej
        if (blisko && s == S.Idle && wiek > 2f && przerwa < 900f) { Obroc(celP - transform.position, 90f, dt); Graj(S.Alert); przerwa = Mathf.Max(przerwa, 3f); Postaw(dt); return; }
        if (s == S.Roar || s == S.Display || s == S.Alert || s == S.Smash || s == S.RendThrow) { if (wiek >= dl) Graj(S.Idle); Postaw(dt); return; }
        bool wJaskini = Noc || Upal || BraxPogodaMM.Deszcz > .25f; if (przerwa > 0f) { if (s != S.Idle) Graj(S.Idle); przerwa -= dt * (wJaskini && punkt != 0 ? 3f : 1f); if (przerwa <= 0f) { if (wJaskini && punkt == 0) { if (Noc) { spi = true; przerwa = 3f; } else przerwa = 12f; } else punkt = wJaskini ? (punkt == 1 || punkt == 7 ? 0 : punkt < 4 ? 1 : 7) : (punkt + 1) % 9; } Postaw(dt); return; }
        var ce = punkt == 0 ? legowisko : punkt == 1 || punkt == 7 ? wejscie : punkt == 2 || punkt == 6 ? plac : punkt == 3 ? (pnie.Length > 0 ? pnie[0] : plac) : punkt == 5 ? (pnie.Length > 1 ? pnie[1] : plac) : punkt == 8 ? Vector3.Lerp(kwiat, wejscie, .22f) : srodekPlacu;
        if (Idz(ce, false, punkt == 3 || punkt == 5 ? .12f : .7f * K, dt))
        {
            if ((punkt == 3 && pnie.Length > 0) || (punkt == 5 && pnie.Length > 1)) { pien = punkt == 3 ? 0 : 1; kierunek = Quaternion.Euler(0f, pnieKat[pien], 0f) * Vector3.forward; stopa = new Vector3(pnie[pien].x, transform.position.y, pnie[pien].z); wysokosc = 0f; Graj(S.Climb); return; }
            przerwa = punkt == 0 ? Random.Range(20f, 45f) : punkt == 8 ? Random.Range(18f, 40f) : punkt == 1 || punkt == 7 ? Random.Range(4f, 10f) : Random.Range(6f, 14f); if (punkt == 8) kierunek = Vector3.ProjectOnPlane(srodekPlacu - transform.position, Vector3.up).normalized; if (punkt == 2 || Swit && punkt == 1) Graj(S.Display); else if ((Wieczor || Swit) && (punkt == 1 || punkt == 7 || punkt == 4)) Graj(S.Roar);
        }
        Postaw(dt);
    }
    // ---------------- ATAK ----------------
    // Najpierw ostrzeżenie: machnięcie łapą, od którego Brax się zatacza, i chwila na ucieczkę (właściciel, 19:16: „machnie mnie delikatnie ręką, to od razu nie umrę, musi mnie porządnie złapać”).
    // Kto zostanie, wróci albo sięgnie po kwiat, tego Koro taranuje, tłucze pięściami, podnosi i rozszarpuje, wyrzuca w powietrze i ryczy nad ciałem.
    int etap, uderzen; float etapOd, machnalOd = -99f, szarpOd; bool zrobil; float E => Time.time - etapOd; void Etap(int e) { etap = e; etapOd = Time.time; zrobil = false; }
    void Atakuj(Transform kogo, Vector3 cp, BraxGymPlayer g, float dt)
    {
        Dlonie(); if (etap > 0) { Scena(dt); return; } if (autoKol && kogo) { WAuto(kogo.GetComponent<BraxChampionsCar>(), g, dt); return; } if (trzymaneAuto && trzymaneAuto.Trzymane) trzymaneAuto.Pusc(true); if (autoEt != 0) AutoEtap(0); ciosy = 0; bool gracz = g && kogo == g.transform; var d = cp - transform.position; d.y = 0f; float o = d.magnitude; pogon += dt;
        if (s == S.Smash)      // machnięcie łapą
        {
            Obroc(d, wiek < .4f ? 220f : 20f, dt); if (!zlapal && wiek > 13f / 24f / 1.15f) { zlapal = true; if (gracz && o < 2.9f * K && Vector3.Dot(transform.forward, d.normalized) > .1f) { BraxZdrowieMM.Zran(24f, transform.position, "Koro"); BraxZdrowieMM.Odepchnij(d.normalized * 1.1f * K); stopklatka = .07f; BraxKamAtak.Wstrzas(.45f); D(piesc, 1f); machnalOd = Time.time; } else if (!gracz && kogo && o < 3f * K) kogo.SendMessage("Oberwij", 45f, SendMessageOptions.DontRequireReceiver); } if (wiek < dl * .85f) { Postaw(dt); return; }
            Graj(S.Roar); Postaw(dt); return;
        }
        if (s == S.Roar && Time.time - machnalOd < 6f && wiek < Mathf.Min(dl, 1.7f)) { Obroc(d, 120f, dt); Postaw(dt); return; }      // ryczy mu w twarz: to jest ta chwila na ucieczkę
        bool uciekl = !kogo || !WTerenie(cp, 26f * K) || pogon > 30f || BraxZdrowieMM.Lezy; if (uciekl) { atak = false; zl *= .5f; Graj(S.Roar); punkt = 1; przerwa = 3f; Postaw(dt); return; }
        bool lapie = gracz && (Time.time - machnalOd < 60f || Uraza || BraxAurelia.WRece || BraxAurelia.Kwitnie && (cp - kwiat).sqrMagnitude < 9f * K * K); float zas = lapie ? 1.75f * K : 2.25f * K;
        if (o > zas) { Idz(cp + (gracz ? Natura.GraczPredkosc * Mathf.Clamp(o / (12f * K), 0f, .35f) : Vector3.zero), true, zas * .8f, dt); Postaw(dt); return; }
        if (lapie && BraxZdrowieMM.Powal(transform, (kierunek * 6.4f + Vector3.up * 2.9f) * K, "Koro")) { BraxKamAtak.Zacznij(transform, K); BraxKamAtak.Wstrzas(.8f); D(zryw, 1f); D(piesc, 1f); uderzen = 0; Etap(1); Postaw(dt); return; }
        zlapal = false; Graj(S.Smash); ruch["Smash"].speed = 1.15f; Obroc(d, 600f, dt); Postaw(dt);
    }
    // WALI PIĘŚCIAMI W AUTO (właściciel 28.12.2026, 23:49–23:52: „on na wszystko reaguje”, „autem podjedziesz, to wali ci w auto pięściami, no nie zabije cię”). Dobiega do maski, tłucze oburącz, co trzeci cios ryczy kierowcy w szybę.
    // Jeep siada na resorach i cofa się od uderzeń, kierowca jest potłuczony, ale nigdy nie ginie. Kto odjedzie, tego goni do skraju swojego terenu.
    BoxCollider autoKol; int ciosy; Vector3 maska;
    // CHWYTA AUTO I RZUCA NIM (właściciel 29.12.2026, 00:25: „złapać ten samochód i rzucić tym samochodem, wtedy wypada z samochodu i cię dopada, i zabija ewentualnie, jak nie uciekniesz”).
    // Wszystko policzone na modelach goryla i jeepa: z jakiej odległości pięści z ruchu Smash spadają na maskę (2,15 m), skąd dłonie sięgają pod zderzak (1,65 m), jak wysoko są dłonie w każdej chwili ruchu RendThrow
    // i o ile stopni auto musi się wtedy unieść, żeby zderzak był dokładnie w dłoniach.
    static readonly float[] ChT = { .10f, .12f, .30f, .38f, .50f, .62f, .75f, .86f }, ChH = { .58f, .60f, 1.02f, 1.40f, 1.50f, 1.75f, 2.34f, 2.84f }; int autoEt; float autoOd; Vector3 bokA; BraxChampionsCar trzymaneAuto, rzucone; bool wyrzucil; float czekaOd = -1f, wstalOd; CapsuleCollider kap;
    static float WysDloni(float t) { if (t <= ChT[0]) return ChH[0]; for (int i = 1; i < ChT.Length; i++) if (t <= ChT[i]) return Mathf.Lerp(ChH[i - 1], ChH[i], (t - ChT[i - 1]) / (ChT[i] - ChT[i - 1])); return ChH[ChH.Length - 1]; }
    void AutoEtap(int e) { autoEt = e; autoOd = Time.time; }
    // ciało jest lite: auto przez niego nie przejedzie, a Brax nie przejdzie
    void Bryla() { if (!kap) { kap = GetComponent<CapsuleCollider>(); if (!kap) { kap = gameObject.AddComponent<CapsuleCollider>(); var rb = GetComponent<Rigidbody>(); if (!rb) rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; } gameObject.layer = 2; float sk = Mathf.Max(.01f, transform.lossyScale.y); kap.direction = 1; kap.radius = .72f * K / sk; kap.height = 2.5f * K / sk; kap.center = new Vector3(0f, 1.3f, .15f) * (K / sk); } bool wl = etap == 0 && autoEt < 2 && czekaOd < 0f; if (kap.enabled != wl) kap.enabled = wl; }
    void WAuto(BraxChampionsCar c, BraxGymPlayer g, float dt)
    {
        if (!c) { atak = false; return; } pogon += dt; var ja = transform.position; var l = c.transform.InverseTransformPoint(ja) / K; float dz = Mathf.Abs(l.z) - 2.33f, dx = Mathf.Abs(l.x) - .93f; var a = autoEt >= 1 ? bokA : dz > dx ? new Vector3(0f, 0f, l.z < 0f ? -1f : 1f) : new Vector3(l.x < 0f ? -1f : 1f, 0f, 0f);
        var naj = c.transform.TransformPoint(new Vector3(Mathf.Clamp(l.x, -.93f, .93f), 0f, Mathf.Clamp(l.z, -2.33f, 2.33f)) * K); var d = naj - ja; d.y = 0f; float o = d.magnitude / K; var ku = o > .05f ? d : c.transform.position - ja; ku.y = 0f; maska = c.transform.TransformPoint(new Vector3(Mathf.Clamp(l.x, -.80f, .80f), 1.32f, Mathf.Clamp(l.z, -2.05f, 1.95f)) * K);
        if (c.Spada && autoEt != 3) { AutoEtap(0); Obroc(ku, 160f, dt); if (s != S.Roar && s != S.Display) Graj(S.Roar); Postaw(dt); return; }
        if (autoEt == 1)
        {
            // podchodzi dokładnie na środek zderzaka, twarzą do auta
            var aw = c.transform.TransformDirection(a); aw.y = 0f; aw.Normalize(); var st = c.transform.position + aw * ((BraxChampionsCar.Sciana(a) + (Mathf.Abs(a.z) > .5f ? 1.65f : 1.80f)) * K); st.y = ja.y; if (c.SpeedKph > 7f || Time.time - autoOd > 3.5f) { AutoEtap(0); ciosy = 0; }
            else if ((st - ja).magnitude > 1.1f * K) { Idz(st, true, .9f * K, dt); Postaw(dt); return; }
            else { transform.position = Vector3.MoveTowards(ja, st, 3.4f * K * dt); Obroc(-aw, 420f, dt); if (s != S.RendThrow) { Graj(S.RendThrow); ruch["RendThrow"].speed = 0f; ruch["RendThrow"].time = .02f; } ruch["RendThrow"].time = Mathf.MoveTowards(ruch["RendThrow"].time, .10f, dt * .25f); if ((st - transform.position).magnitude < .06f * K && Vector3.Angle(kierunek, -aw) < 4f && c.Chwyc(a)) { trzymaneAuto = c; D(pomruk, 1f); AutoEtap(2); } Postaw(dt); return; }
        }
        if (autoEt == 2)
        {
            // dłonie pod zderzak (pół sekundy), dźwiga powoli, na końcu wyrzut
            float T = Time.time - autoOd; var k = ruch["RendThrow"]; if (!c.Trzymane) { AutoEtap(0); ciosy = 0; Graj(S.Roar); Postaw(dt); return; } if (T > .5f && !zagralO) { zagralO = true; D(zryw, 1f); } k.speed = 0f; k.time = T < .5f ? Mathf.Lerp(k.time, .12f, dt * 8f) : Mathf.Min(Mathf.Abs(a.z) > .5f ? .86f : .64f, k.time + dt * (k.time < .60f ? .40f : .95f)); var dw = BraxChampionsCar.Dzwignia(a); float kat = Mathf.Asin(Mathf.Clamp((WysDloni(k.time) - dw.x) / dw.y, 0f, .80f)) * Mathf.Rad2Deg; c.Unies(kat); if (T > .5f && k.time < .6f) BraxKamAtak.Wstrzas(.05f);
            if (Mathf.Abs(a.z) < .5f && k.time > .3f) transform.position += Vector3.ProjectOnPlane(c.transform.position - ja, Vector3.up).normalized * (.30f * K * dt);      // bokiem auto ucieka spod rąk, więc idzie za nim
            if (k.time < (Mathf.Abs(a.z) > .5f ? .855f : .635f)) { Postaw(dt); return; }
            var od = -c.transform.TransformDirection(a); od.y = 0f; od.Normalize(); c.Pusc(false); bool przod = Mathf.Abs(a.z) > .5f; if (c.Uderz((od * (przod ? 6.4f : 5.6f) + Vector3.up * (przod ? 7.2f : 6.4f)) * K, Vector3.Cross(-od, Vector3.up) * (przod ? 3.3f : 4.4f) + od * Random.Range(-1.1f, 1.1f))) { rzucone = c; wyrzucil = false; BraxKamAtak.Wstrzas(.9f); D(ryk, 1f); D(piesc, 1f); k.speed = 1f; zagralO = false; AutoEtap(3); } else { AutoEtap(0); ciosy = 0; } Postaw(dt); return;
        }
        if (autoEt == 3) { Rzucil(g, dt); return; }
        if (s == S.Smash)
        {
            Obroc(ku, wiek < .4f ? 300f : 40f, dt); if (!zlapal && ruch["Smash"].time > 13f / 24f) { zlapal = true; if (o < 2.75f && !c.Spada) { ciosy++; float moc = Mathf.Min(1.15f, .62f + ciosy * .13f); c.Wstrzasnij(ja, moc * .8f); stopklatka = .075f; BraxKamAtak.Wstrzas(.45f + .12f * Mathf.Min(ciosy, 4)); D(piesc, 1f); if (ciosy % 2 == 1) D(zryw, .95f); if (BraxZdrowieMM.Hp > 34f) BraxZdrowieMM.Potluczony(5f); for (int i = 0; i < 9; i++) { var u = Random.insideUnitSphere; BraxKurzMM.Kurz(maska + u * .35f, new Vector3(u.x * 2.4f, .6f + Mathf.Abs(u.y), u.z * 2.4f), Random.Range(.7f, 1.3f), .18f, .8f, .20f, 0); } } }
            if (wiek < dl * .80f / 1.2f) { Postaw(dt); return; } zlapal = false; if (ciosy >= 2 && c.SpeedKph < 7f) { zagralO = false; bokA = a; AutoEtap(1); Postaw(dt); return; }
            if (o > 2.45f) { Graj(S.Charge); Idz(naj, true, 2.12f * K, dt); Postaw(dt); return; } Graj(S.Smash); ruch.Play("Smash"); ruch["Smash"].time = dl * .10f; ruch["Smash"].speed = 1.2f; Postaw(dt); return;
        }
        if (s == S.Roar && wiek < Mathf.Min(dl, 1.2f)) { Obroc(ku, 140f, dt); Postaw(dt); return; }
        if (!WTerenie(c.transform.position, 16f * K) || pogon > 60f) { atak = false; ciosy = 0; zl *= .5f; Graj(S.Roar); punkt = 1; przerwa = 3f; Postaw(dt); return; }
        if (o > 2.40f) { Idz(naj + Natura.GraczPredkosc * Mathf.Clamp(o / 12f, 0f, .4f), true, 2.12f * K, dt); Postaw(dt); return; }
        if (o < 1.75f) transform.position = ja - ku.normalized * (Mathf.Min((2.05f - o) * K, 2.6f * K * dt));      // nie stoi w masce: cofa się na odległość ciosu
        zlapal = false; Graj(S.Smash); ruch["Smash"].speed = 1.2f; Obroc(ku, 600f, dt); Postaw(dt);
    }
    // auto leci: kierowca wypada, goryl ryczy i bije się w pierś, dopóki Brax się nie pozbiera, a potem rusza na niego naprawdę
    void Rzucil(BraxGymPlayer g, float dt)
    {
        float T = Time.time - autoOd; if (czekaOd < 0f) { czekaOd = Time.time; wstalOd = -1f; } if (!wyrzucil && T > .38f && rzucone) { wyrzucil = true; if (g && g.championsCar == rzucone) { var bok = rzucone.transform.right * (Random.value < .5f ? -1f : 1f); bok.y = 0f; rzucone.WyrzucKierowce((bok.normalized * 3.4f + Vector3.up * 1.6f) * K); } }
        var d = (g ? g.transform.position : transform.position + kierunek) - transform.position; d.y = 0f; Obroc(d, 130f, dt); if (s == S.RendThrow ? wiek > .9f && ruch["RendThrow"].time >= dl - .05f : wiek >= dl - .05f) Graj(s == S.Roar ? S.Display : S.Roar);
        bool lezy = BraxUpadekMM.Trwa || g && g.championsCar && rzucone && rzucone.Spada; if (lezy) wstalOd = -1f; else if (wstalOd < 0f && T > .6f) wstalOd = Time.time;
        if (T > 25f || wstalOd > 0f && Time.time - wstalOd > 1.1f) { czekaOd = -1f; AutoEtap(0); ciosy = 0; rzucone = trzymaneAuto = null; atak = true; pogon = 0f; zl = 1f; zlapal = false; machnalOd = Time.time; Graj(S.Charge); } Postaw(dt);
    }
    void Scena(float dt)
    {
        var cia = BraxZdrowieMM.Cialo_; var d = cia - transform.position; d.y = 0f; float o = d.magnitude; if (!BraxZdrowieMM.Trzymany && !BraxZdrowieMM.Lezy) { Po(); return; }
        switch (etap)
        {
            case 1:      // rozpędzony wpada w niego barkiem i hamuje
                if (E < .30f) { transform.position += kierunek * (5.5f * (1f - E / .30f) * K * dt); break; } if (!zrobil) { zrobil = true; Graj(S.Roar); ruch["Roar"].speed = 1.35f; } Obroc(d, 160f, dt); if (E > 1.35f) Etap(2); break;
            case 2:      // staje nad leżącym
                if (E < 2.2f && !Idz(new Vector3(cia.x, transform.position.y, cia.z), true, 1.35f * K, dt)) break; Obroc(d, 400f, dt); Graj(S.Smash); ruch["Smash"].speed = 1.30f; uderzen++; Etap(3); break;
            case 3:      // tłucze oburącz: trzy, cztery razy
                Obroc(d, 200f, dt);
                if (!zrobil) { /* pięści mają spaść na ciało, a nie obok: zanim uderzy, podsuwa się tak, żeby dłonie z tej animacji trafiły w klatkę */ var kl = BraxZdrowieMM.Klatka_; var gdzie = kl - transform.rotation * (ciosM * K); gdzie.y = transform.position.y; var br = gdzie - transform.position; transform.position += Vector3.ClampMagnitude(br, 3.2f * K * dt); }  if (!zrobil && ruch["Smash"].time > 13f / 24f) { zrobil = true; BraxZdrowieMM.Tlucz(kierunek + transform.right * Random.Range(-.9f, .9f), Mathf.Min(1f, .55f + uderzen * .17f)); stopklatka = .08f; BraxKamAtak.Wstrzas(.55f + .1f * uderzen); D(piesc, 1f); if (uderzen > 1) D(zryw, .9f); }
                if (ruch["Smash"].time >= dl * .80f) { if (uderzen < 4) { Graj(S.Smash); ruch.Play("Smash"); ruch["Smash"].time = dl * .16f; ruch["Smash"].speed = 1.30f + .08f * uderzen; uderzen++; Etap(3); } else { Graj(S.RendThrow); ruch["RendThrow"].speed = .62f; Etap(4); } } break;
            case 4:      // schyla się, chwyta w obie dłonie i podnosi
                Obroc(d, 120f, dt); if (!zrobil && ruch["RendThrow"].time > .26f) { zrobil = true; BraxZdrowieMM.Podnies(dl1, dl2); D(pomruk, 1f); } if (ruch["RendThrow"].time > .60f) { szarpOd = 0f; uderzen = 0; Etap(5); } break;
            case 5:      // rozszarpuje: ręce chodzą w tył i w przód, ciało macha bezwładnie
                { float f = E * 2.55f, x = .555f + .105f * Mathf.Sin(f * 6.2832f * .5f); ruch["RendThrow"].speed = 0f; ruch["RendThrow"].time = x; int n = (int)f; if (n > uderzen) { uderzen = n; BraxZdrowieMM.Szarpnij((n % 2 == 0 ? transform.right : -transform.right) + transform.forward * .4f + Vector3.up * .3f, .55f + .08f * n); BraxKamAtak.Wstrzas(.38f); D(n % 2 == 0 ? zryw : ryk, 1f); D(piesc, .6f); } kierunek = Quaternion.Euler(0f, Mathf.Sin(E * 5.1f) * 46f * dt * 2.4f, 0f) * kierunek; if (E > 2.15f) { ruch["RendThrow"].speed = .85f; ruch["RendThrow"].time = .60f; Etap(6); } } break;
            case 6:      // zamach i rzut
                if (!zrobil && ruch["RendThrow"].time > .83f) { zrobil = true; BraxZdrowieMM.Rzuc((transform.forward * 5.6f + Vector3.up * 7.6f + transform.right * Random.Range(-.8f, .8f)) * K); D(ryk, 1f); BraxKamAtak.Wstrzas(.5f); } if (ruch["RendThrow"].time >= dl - .03f && E > 1.1f) { Graj(S.Alert); Etap(7); } break;
            case 7:      // patrzy, gdzie upadł, i idzie do ciała
                Obroc(d, 170f, dt); if (E < 1.0f) break; if (E < 3.1f && !Idz(new Vector3(cia.x, transform.position.y, cia.z), true, 2.3f * K, dt)) break; Graj(S.Display); Etap(8); break;
            case 8: Obroc(d, 90f, dt); if (wiek >= dl - .05f) { Graj(S.Roar); Etap(9); } break;
            case 9: Obroc(d, 60f, dt); if (wiek >= dl) Graj(S.Idle); if (!BraxZdrowieMM.Lezy) Po(); break;
        }
        Postaw(dt);
    }
    void Po() { etap = 0; atak = false; intruz = false; machnalOd = -99f; zl = 0f; Uraza = false; BraxKamAtak.Koniec(); Graj(S.Idle); punkt = 1; przerwa = 4f; }
    void Uderzyl(Vector3 p, Vector3 f, bool noga) { var d = transform.position - p; d.y = 0f; if (d.magnitude < 3f * K && Vector3.Dot(d.normalized, f) > .3f) { zl = 1f; D(zryw, 1f); } }
    void NaPniu(bool sploszony, float dt)
    {
        const float cykl = 3.2f / 3f, gora = cykl * 4f; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(kierunek), 1f - Mathf.Exp(-dt * 9f)); if (s == S.Watch) { if (wiek > 9f || sploszony) Graj(S.Descend); transform.position = stopa + Vector3.up * (wysokosc * K); return; }
        float v = cykl / dl * (sploszony && s == S.Descend ? 2.8f : 1f); wysokosc = Mathf.Clamp(wysokosc + (s == S.Climb ? v : -v) * dt, 0f, gora); var k = ruch[N[(int)s]]; k.time = Mathf.Repeat((s == S.Climb ? wysokosc : gora - wysokosc) / cykl, 1f) * dl; transform.position = Vector3.Lerp(transform.position, stopa + Vector3.up * (wysokosc * K), 1f - Mathf.Exp(-dt * 25f));
        if (s == S.Climb && wysokosc >= gora - .001f) Graj(S.Watch); else if (s == S.Climb && sploszony) Graj(S.Descend); else if (s == S.Descend && wysokosc <= .001f) { pien = -1; punkt = (punkt + 1) % 8; przerwa = 1.2f; Graj(S.Idle); }
    }
    // w jaskini jest półmrok: niebo nie dochodzi do środka, świeci tylko słońce przez świetlik i to, co wpada wejściem
    void LateUpdate()
    {
        if (ruch.enabled) Rece(); var k = Camera.main; if (!k) return; float o = Vector3.Distance(k.transform.position, komora) / K, c = Mathf.Lerp(.30f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(9f, 19f, o))); if (c >= 1f && wn >= 1f) return; wn = Mathf.MoveTowards(wn, c, Time.deltaTime * .8f); BraxSwiatloURP.Wnetrze = wn;
    }
}

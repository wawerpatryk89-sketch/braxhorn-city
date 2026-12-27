using UnityEngine;

// KORO, STRAŻNIK JASKINI (model, ruchy i zachowanie według paczki właściciela V4; miejsca z jaskinia_koro.json). Mieszka w jaskini, obchodzi plac, wspina się na pnie.
// Gdy ktoś wejdzie na jego teren: ostrzega, ryczy, bije się w pierś i szarżuje, ale zatrzymuje się przed człowiekiem jak prawdziwy srebrnogrzbiety. Prawdziwy atak na Braxa dochodzi na samym końcu prac (zasada właściciela).
public sealed class BraxKoro : MonoBehaviour
{
    public Animation ruch; public AudioSource glos; public AudioClip oddech, pomruk, beben, ryk, zryw, kora, piesc, krok;
    public Vector3 legowisko, start, wejscie, plac, kwiat, srodekPlacu, komora; public Vector3[] pnie; public float[] pnieKat; public Vector2[] granica; public float K = 1.2944f, promienKomory = 14f;
    enum S { Idle, Alert, Walk, Display, Roar, Charge, Smash, Climb, Watch, Descend }
    static readonly string[] N = System.Enum.GetNames(typeof(S)); S s; float wiek, dl, dzwiek, wysokosc, nastKrok, przerwa, spokoj; bool zagral; Vector3 cel, stopa, kierunek; int punkt, pien = -1, pokaz; bool intruz, byl; float wn = 1f; readonly RaycastHit[] tr = new RaycastHit[12];
    /// <summary>dla pilota</summary>
    public static BraxKoro Jest { get; private set; } public string Opis => N[(int)s] + " " + wiek.ToString("F1") + " s, punkt " + punkt + ", intruz " + intruz + ", miejsce " + transform.position.ToString("F1");
    void OnEnable() { Jest = this; Graj(S.Idle); przerwa = 6f; punkt = 0; }
    void OnDisable() { if (Jest == this) Jest = null; if (wn < 1f) BraxSwiatloURP.Wnetrze = wn = 1f; }
    void Graj(S n)
    {
        s = n; wiek = 0f; zagral = false; dzwiek = 0f; var k = ruch[N[(int)n]]; if (k == null) { Debug.LogWarning("BRAX_KORO brak ruchu " + n); return; } dl = k.length; k.time = 0f; k.speed = n == S.Climb || n == S.Descend ? 0f : n == S.Charge ? 8.3f / 5.92f : 1f;
        k.wrapMode = n == S.Roar || n == S.Display || n == S.Smash || n == S.Alert ? WrapMode.ClampForever : WrapMode.Loop; ruch.CrossFade(N[(int)n], n == S.Charge || n == S.Smash ? .1f : .22f);
    }
    void D(AudioClip c, float g) { if (c && glos) { glos.pitch = Random.Range(.96f, 1.04f); glos.PlayOneShot(c, g); } }
    void Odglosy()
    {
        if (wiek < dzwiek) return; switch (s)
        {
            case S.Idle: case S.Watch: D(oddech, .30f); dzwiek = wiek + Random.Range(4f, 7f); break;
            case S.Walk: D(krok, .35f); dzwiek += .625f; break;
            case S.Charge: if (!zagral) { zagral = true; D(zryw, 1f); } D(krok, .8f); dzwiek += 7f / 24f * 5.92f / 8.3f; break;
            case S.Climb: case S.Descend: D(kora, .5f); dzwiek += dl * .5f; break;
            case S.Alert: D(pomruk, .8f); dzwiek = 1e9f; break;
            case S.Display: if (!zagral) { zagral = true; D(pomruk, .4f); dzwiek = .855f; } else { D(beben, 1f); dzwiek = 1e9f; } break;
            case S.Roar: if (wiek > .3f) { D(ryk, 1f); dzwiek = 1e9f; } break;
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
        var p = transform.position; var d = c - p; d.y = 0f; float o = d.magnitude; if (o < stop) return true; Obroc(d, bieg ? 320f : 130f, dt); float zgoda = Vector3.Dot(kierunek, d / o); if (s != (bieg ? S.Charge : S.Walk)) Graj(bieg ? S.Charge : S.Walk); float v = (bieg ? 8.3f : 1.1872f) * K * Mathf.Clamp01((zgoda - .2f) * 1.6f); p += kierunek * Mathf.Min(v * dt, o); transform.position = p; return false;
    }
    void Postaw(float dt)
    {
        var p = transform.position; var f = kierunek; f.y = 0f; if (f.sqrMagnitude < .01f) f = Vector3.forward; f.Normalize(); float a = Ziemia(p + f * .75f * K, p.y), b = Ziemia(p - f * .75f * K, p.y), c = Ziemia(p, p.y); p.y = Mathf.Lerp(p.y, Mathf.Lerp(c, (a + b) * .5f, .5f), 1f - Mathf.Exp(-dt * 12f)); transform.position = p; float st = Mathf.Clamp(Mathf.Atan2(a - b, 1.5f * K) * Mathf.Rad2Deg, -24f, 24f); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f) * Quaternion.Euler(-st, 0f, 0f), 1f - Mathf.Exp(-dt * 10f));
    }
    void Update()
    {
        float dt = Time.deltaTime; var g = BraxChampionsGry.Gracz; if (dt <= 0f) return; var gp = g ? g.transform.position : Vector3.one * 1e6f; float dal = Vector3.Distance(gp, transform.position); bool licz = dal < 260f; if (ruch.enabled != licz) ruch.enabled = licz; if (!licz) return;
        wiek += dt; Odglosy(); if (kierunek.sqrMagnitude < .1f) kierunek = transform.forward; bool teren = g && WTerenie(gp, 0f), blisko = g && !teren && WTerenie(gp, 9f * K); if (teren) spokoj = 0f; else spokoj += dt;
        if (s == S.Climb || s == S.Descend || s == S.Watch) { NaPniu(teren || blisko, dt); return; }
        if (teren && !intruz) { intruz = true; pokaz = 0; if (s == S.Walk || s == S.Idle) Graj(S.Alert); }
        if (intruz && spokoj > 7f) { intruz = false; punkt = 1; przerwa = .5f; Graj(S.Roar); }
        if (intruz)
        {
            var d = gp - transform.position; d.y = 0f; bool pokazuje = s == S.Alert || s == S.Roar || s == S.Display || s == S.Smash; if (pokazuje) { Obroc(d, 150f, dt); if (wiek < (s == S.Alert ? Mathf.Min(dl, .9f) : dl)) { Postaw(dt); return; } }
            if (teren && d.magnitude > 5.2f * K && pokaz % 3 == 0) { if (!Idz(gp, true, 4.6f * K, dt)) { Postaw(dt); return; } }
            if (s == S.Idle && wiek < 1.1f) { Obroc(d, 150f, dt); Postaw(dt); return; }      // chwila ciszy między pokazami siły
            if (pokazuje) Graj(S.Idle); else { pokaz++; Graj(!teren ? S.Alert : pokaz % 3 == 1 ? S.Roar : pokaz % 3 == 2 ? S.Display : d.magnitude < 7f * K ? S.Smash : S.Roar); } Postaw(dt); return;
        }
        // spokojny dzień: jaskinia → próg → plac → pień → plac → próg → jaskinia
        if (blisko && s == S.Idle && wiek > 2f && przerwa < 900f) { Obroc(gp - transform.position, 90f, dt); Graj(S.Alert); przerwa = Mathf.Max(przerwa, 3f); Postaw(dt); return; }
        if (s == S.Roar || s == S.Display || s == S.Alert || s == S.Smash) { if (wiek >= dl) Graj(S.Idle); Postaw(dt); return; }
        if (przerwa > 0f) { if (s != S.Idle) Graj(S.Idle); przerwa -= dt; if (przerwa <= 0f) punkt = (punkt + 1) % 8; Postaw(dt); return; }
        var ce = punkt == 0 ? legowisko : punkt == 1 || punkt == 7 ? wejscie : punkt == 2 || punkt == 6 ? plac : punkt == 3 ? (pnie.Length > 0 ? pnie[0] : plac) : punkt == 5 ? (pnie.Length > 1 ? pnie[1] : plac) : srodekPlacu;
        if (Idz(ce, false, punkt == 3 || punkt == 5 ? .12f : .7f * K, dt))
        {
            if ((punkt == 3 && pnie.Length > 0) || (punkt == 5 && pnie.Length > 1)) { pien = punkt == 3 ? 0 : 1; kierunek = Quaternion.Euler(0f, pnieKat[pien], 0f) * Vector3.forward; stopa = new Vector3(pnie[pien].x, transform.position.y, pnie[pien].z); wysokosc = 0f; Graj(S.Climb); return; }
            przerwa = punkt == 0 ? Random.Range(20f, 45f) : punkt == 1 || punkt == 7 ? Random.Range(4f, 10f) : Random.Range(6f, 14f); if (punkt == 2) Graj(S.Display);
        }
        Postaw(dt);
    }
    void NaPniu(bool sploszony, float dt)
    {
        const float cykl = 3.2f / 3f, gora = cykl * 4f; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(kierunek), 1f - Mathf.Exp(-dt * 9f)); if (s == S.Watch) { if (wiek > 9f || sploszony) Graj(S.Descend); transform.position = stopa + Vector3.up * (wysokosc * K); return; }
        float v = cykl / dl * (sploszony && s == S.Descend ? 1.6f : 1f); wysokosc = Mathf.Clamp(wysokosc + (s == S.Climb ? v : -v) * dt, 0f, gora); var k = ruch[N[(int)s]]; k.time = Mathf.Repeat((s == S.Climb ? wysokosc : gora - wysokosc) / cykl, 1f) * dl; transform.position = Vector3.Lerp(transform.position, stopa + Vector3.up * (wysokosc * K), 1f - Mathf.Exp(-dt * 25f));
        if (s == S.Climb && wysokosc >= gora - .001f) Graj(S.Watch); else if (s == S.Climb && sploszony) Graj(S.Descend); else if (s == S.Descend && wysokosc <= .001f) { pien = -1; punkt = (punkt + 1) % 8; przerwa = 1.2f; Graj(S.Idle); }
    }
    // w jaskini jest półmrok: niebo nie dochodzi do środka, świeci tylko słońce przez świetlik i to, co wpada wejściem
    void LateUpdate()
    {
        var k = Camera.main; if (!k) return; float o = Vector3.Distance(k.transform.position, komora) / K, c = Mathf.Lerp(.30f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(9f, 19f, o))); if (c >= 1f && wn >= 1f) return; wn = Mathf.MoveTowards(wn, c, Time.deltaTime * .8f); BraxSwiatloURP.Wnetrze = wn;
    }
}

// AUTO W TERENIE WYSPY (właściciel 28.12.2026, 19:22: „auto ma móc wypaść z drogi i spaść w dół”).
// Dotąd jeep był zawsze w poziomie i na skraju urwiska stawał jak wryty. Teraz stoi na czterech kołach (przechyla się ze zboczem, siada na resorach, wybija się na garbach),
// a gdy pod kołami zabraknie ziemi, spada naprawdę: bryła fizyczna, koziołki, uderzenia o skały, kurz i rany. Na kołach jedzie dalej, na dachu po chwili zostaje przewrócone na koła.
using UnityEngine;

public sealed partial class BraxChampionsCar
{
    /// <summary>auto właśnie spada albo koziołkuje (kamera nie kręci się razem z nim)</summary>
    public bool Spada { get; private set; }
    float pochX, pochZ, vPochX, vPochZ, pion, spadaOd, spoczywa, przedSpadkiem, ostatniHuk; bool stoiNaDachu; float dachOd; Vector3 dachP; Quaternion dachR, dachDo; Collider[] wylaczone; readonly float[] kolo4 = new float[4]; readonly bool[] jest4 = new bool[4];
    const float Graw = 14.5f;
    bool WTerenie => BraxWyspaGra.NaWyspie && !Proxy && physicsBody && bodyCollider;
    /// <summary>jeep przejeżdża po kamieniach, pieńkach i gałęziach do ok. 55 cm (właściciel 28.12.2026, 23:51: „zaklinowałem się na małym kamieniu”)</summary>
    float Prog => WTerenie ? Mathf.Max(climbStep, .55f * Mathf.Max(.01f, worldScale)) : climbStep;
    // niska rzecz przed zderzakiem: koła po niej przejadą, więc nie jest przeszkodą
    bool Niskie(Collider c) { if (!WTerenie || !c || c is TerrainCollider) return false; float dol = physicsBody.position.y - groundPivotOffset; return c.bounds.max.y < dol + Prog + .22f * worldScale; }
    /// <summary>ktoś wielki uderza w auto: leci, koziołkuje i spada na koła albo na dach</summary>
    public bool Uderz(Vector3 pchnij, Vector3 obrot)
    {
        if (!WTerenie || Spada) return false; pion = 0f; Wypadl(Vector3.zero, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), 0); physicsBody.linearVelocity = pchnij; physicsBody.angularVelocity = obrot; speed = 0f; Huk(physicsBody.position, 1f); return true;
    }
    // ---------------- W RĘKACH GORYLA (właściciel 29.12.2026, 00:25: „powinien mieć możliwość złapać ten samochód i rzucić, wtedy wypada z samochodu”) ----------------
    // Ktoś wielki trzyma auto za zderzak albo próg: ta strona idzie w górę, a koła po drugiej stronie stoją na ziemi. Miejsca chwytu i oś obrotu są zmierzone na modelu jeepa (metry modelu).
    public bool Trzymane { get; private set; } Vector3 chwA, chwPiw, chwP0; Quaternion chwR0; float chwOd;
    /// <summary>jak daleko od środka auta jest ściana, za którą chwyta (przód, tył, bok)</summary>
    public static float Sciana(Vector3 a) => Mathf.Abs(a.z) > .5f ? 2.33f : .93f;
    /// <summary>wysokość chwytu i odległość od niego do osi obrotu</summary>
    public static Vector2 Dzwignia(Vector3 a) => Mathf.Abs(a.z) > .5f ? new Vector2(.60f, 4.06f) : new Vector2(.46f, 1.76f);
    public bool Chwyc(Vector3 a)
    {
        if (!WTerenie || Spada || Trzymane) return false; Trzymane = true; chwOd = Time.time; chwA = a; speed = 0f; control = Vector2.zero; steerInput = 0f; chwP0 = physicsBody.position; chwR0 = physicsBody.rotation; chwPiw = (Mathf.Abs(a.z) > .5f ? new Vector3(0f, .42f, a.z > 0f ? -1.76f : 1.80f) : new Vector3(-a.x * .86f, .10f, 0f)) * worldScale; return true;
    }
    public void Unies(float kat) { if (!Trzymane) return; chwOd = Time.time; var r = chwR0 * Quaternion.AngleAxis(kat, Vector3.Cross(chwA, Vector3.up)); physicsBody.MoveRotation(r); physicsBody.MovePosition(chwP0 + chwR0 * chwPiw - r * chwPiw); }
    /// <summary>miejsce na dłoń: s = -1 albo 1 wzdłuż krawędzi</summary>
    public Vector3 Uchwyt(float s) => transform.TransformPoint((Mathf.Abs(chwA.z) > .5f ? new Vector3(s * .62f, .60f, chwA.z * 2.30f) : new Vector3(chwA.x * .90f, .46f, s * .62f)) * worldScale);
    public void Pusc(bool opada) { if (!Trzymane) return; Trzymane = false; if (!opada) return; var e = physicsBody.rotation.eulerAngles; pochX = Mathf.DeltaAngle(0f, e.x); pochZ = Mathf.DeltaAngle(0f, e.z); vPochX = vPochZ = 0f; }
    /// <summary>kierowca wypada z lecącego auta: ciało przejmuje fizyka, uderza o ziemię, koziołkuje i wstaje samo. Od tego nie ginie</summary>
    public bool WyrzucKierowce(Vector3 dodaj)
    {
        var g = driver; if (!g || !physicsBody) return false; var v = physicsBody.isKinematic ? Vector3.zero : physicsBody.linearVelocity; float y = g.transform.eulerAngles.y; EmergencyExit(); bool ok = BraxUpadekMM.Wyrzuc(g, v * .7f + dodaj, bodyCollider); g.transform.rotation = Quaternion.Euler(0f, y, 0f); return ok;
    }
    /// <summary>cios w maskę bez wywrotki: auto siada na resorach i cofa się</summary>
    [System.NonSerialized] public float wstrzasOd = -9f; public void Wstrzasnij(Vector3 skad, float moc) { wstrzasOd = Time.time; var d = transform.InverseTransformDirection(transform.position - skad); vPochX += Mathf.Sign(-d.z) * -95f * moc; vPochZ += Mathf.Sign(d.x) * -40f * moc; speed = -Mathf.Sign(d.z) * -2.2f * moc * worldScale; if (physicsBody) Huk(physicsBody.position, moc); }

    // AUTO WBITE W PORECZ ALBO SKALE (wlasciciel 29.12.2026, 01:39, most): gdy bryla auta zachodzi na przeszkode, kazdy ruch byl zablokowany w kazda strone. Szuka najblizszego wolnego miejsca dookola i samo sie tam odsuwa.
    readonly Collider[] zach = new Collider[24];
    bool Odskocz(Quaternion rot, float dt)
    {
        var sk = transform.lossyScale; var pol = Vector3.Scale(bodyCollider.size * .5f, new Vector3(Mathf.Abs(sk.x), Mathf.Abs(sk.y), Mathf.Abs(sk.z))); float zap = Mathf.Max(.03f, collisionSkin); pol.x = Mathf.Max(.12f, pol.x - zap); pol.z = Mathf.Max(.2f, pol.z - zap); float dol = -pol.y + Mathf.Max(Prog, zap), gora = pol.y - zap; if (gora - dol < .24f) dol = gora - .24f; pol.y = (gora - dol) * .5f; var sr = rot * Vector3.Scale(bodyCollider.center, sk) + Vector3.up * ((gora + dol) * .5f);
        bool Wolne(Vector3 p) { int n = Physics.OverlapBoxNonAlloc(p + sr, pol, zach, rot, ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var c = zach[i]; if (!c || c.transform.IsChildOf(transform) || c is TerrainCollider || c is CharacterController || Niskie(c)) continue; return false; } return true; }
        var tu = physicsBody.position; if (Wolne(tu)) return false; for (float r = .10f; r < 1.7f; r += .12f) for (int i = 0; i < 16; i++) { float a = i * 22.5f * Mathf.Deg2Rad; var d = rot * new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r; if (!Wolne(tu + d)) continue; physicsBody.MovePosition(tu + Vector3.ClampMagnitude(d, 1.8f * dt)); return true; } return false;
    }

    // cztery koła na prawdziwej ziemi; nisko = ile kół wisi nad pustką, wysoko = ile trafia na ścianę
    int Kola(Vector3 next, Quaternion kurs, float podstawa, out float y, out float pit, out float rol, out int nisko, out int wysoko)
    {
        y = podstawa; pit = pochX; rol = pochZ; nisko = wysoko = 0; int ile = 0; var sc = transform.lossyScale; float hx = bodyCollider.size.x * .40f * Mathf.Abs(sc.x), hz = bodyCollider.size.z * .34f * Mathf.Abs(sc.z), sF = -Mathf.Tan(pochX * Mathf.Deg2Rad), sR = Mathf.Tan(pochZ * Mathf.Deg2Rad); var f = kurs * Vector3.forward; var r = kurs * Vector3.right;
        for (int i = 0; i < 4; i++)
        {
            float a = i < 2 ? 1f : -1f, b = i % 2 == 0 ? -1f : 1f, ocz = podstawa + sF * hz * a + sR * hx * b; var p = next + f * (hz * a) + r * (hx * b); p.y = ocz; float naj = -1e9f, wyn = ocz; bool wyzej = false; int n = Physics.RaycastNonAlloc(p + Vector3.up * 2.6f, Vector3.down, groundHits, 5.2f, ~(1 << PlayerLayer), QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++) { var h = groundHits[k]; if (!h.collider || h.collider.transform.IsChildOf(transform) || h.normal.y < .42f || h.collider is CapsuleCollider) continue; float w = h.point.y - ocz; if (w > Prog + .28f) { if (w < 1.9f) wyzej = true; continue; } if (w < -1.15f) continue; /* najwyższa ziemia, na którą koło jeszcze wjedzie: w jaskini jeep zostawał na gruncie pod podłogą i tonął po osie (właściciel 28.12.2026, 23:49) */ if (w > naj) { naj = w; wyn = h.point.y; } }
            jest4[i] = naj > -1e8f; kolo4[i] = wyn; if (jest4[i]) ile++; else if (wyzej) wysoko++; else nisko++;
        }
        if (ile == 0) return 0; float przod = jest4[0] && jest4[1] ? (kolo4[0] + kolo4[1]) * .5f : jest4[0] ? kolo4[0] : jest4[1] ? kolo4[1] : float.NaN, tyl = jest4[2] && jest4[3] ? (kolo4[2] + kolo4[3]) * .5f : jest4[2] ? kolo4[2] : jest4[3] ? kolo4[3] : float.NaN; float lewo = jest4[0] && jest4[2] ? (kolo4[0] + kolo4[2]) * .5f : float.NaN, prawo = jest4[1] && jest4[3] ? (kolo4[1] + kolo4[3]) * .5f : float.NaN;
        if (!float.IsNaN(przod) && !float.IsNaN(tyl)) { pit = -Mathf.Atan2(przod - tyl, 2f * hz) * Mathf.Rad2Deg; y = (przod + tyl) * .5f; } else y = float.IsNaN(przod) ? tyl : przod; if (!float.IsNaN(lewo) && !float.IsNaN(prawo)) rol = Mathf.Atan2(prawo - lewo, 2f * hx) * Mathf.Rad2Deg; else if (jest4[0] && jest4[1]) rol = Mathf.Atan2(kolo4[1] - kolo4[0], 2f * hx) * Mathf.Rad2Deg; else if (jest4[2] && jest4[3]) rol = Mathf.Atan2(kolo4[3] - kolo4[2], 2f * hx) * Mathf.Rad2Deg; pit = Mathf.Clamp(pit, -38f, 38f); rol = Mathf.Clamp(rol, -34f, 34f); return ile;
    }

    /// <summary>krok jazdy po wyspie; true, gdy auto pojechało albo zaczęło spadać</summary>
    bool KrokTerenu(Vector3 delta, Quaternion kurs, float skret, float dt, out string powod, out RaycastHit przeszkoda)
    {
        powod = ""; przeszkoda = default; var next = physicsBody.position + delta; float K = Mathf.Max(.01f, worldScale), pod = physicsBody.position.y - groundPivotOffset; int ile = Kola(next, kurs, pod, out float y, out float pit, out float rol, out int nisko, out int wysoko);
        if (nisko >= 2 && (Mathf.Abs(speed) > .6f || ile <= 1)) { Wypadl(delta / dt, kurs, nisko); return true; }
        if (ile < 2 || wysoko >= 2) { powod = "ground"; return false; } if (BraxWyspaGra.Woda(next, out float tafla) && tafla - y > .85f && y <= pod + .01f) { powod = "woda"; return false; }
        var prze = kurs * Quaternion.Euler(pochX, 0f, pochZ); if (ObstacleOnVisibleCarPath(delta, prze, out przeszkoda)) { powod = "obstacle"; return false; }
        // wysokość: pod górę za kołami, z garbu leci łukiem, po lądowaniu siada na resorach
        float cel = y + groundPivotOffset, yy = physicsBody.position.y, bylo = yy; if (cel >= yy - .015f) { if (pion < -3.2f) { float moc = Mathf.InverseLerp(3f, 11f, -pion); vPochX += moc * 46f; Huk(next, moc); } yy = Mathf.MoveTowards(yy, cel, Mathf.Max(5.5f, Mathf.Abs(speed) * .95f + 2.5f) * dt); pion = Mathf.Clamp((yy - bylo) / dt, 0f, 4.6f * K); } else { pion -= Graw * dt; float leci = yy + pion * dt; if (leci <= cel) { if (cel - bylo < -.05f && pion < -3.2f) { float moc = Mathf.InverseLerp(3f, 11f, -pion); vPochX += moc * 46f; Huk(next, moc); } yy = cel; pion = Mathf.Max(pion, (cel - bylo) / dt); pion = Mathf.Min(pion, 0f); } else yy = leci; }
        bool wPow = yy - cel > .16f; float hamuje = Mathf.Clamp((speed - przedSpadkiem) / dt, -16f, 16f); przedSpadkiem = speed; float cX = (wPow ? pochX : pit) - (wPow ? 0f : hamuje * .20f), cZ = (wPow ? pochZ : rol) + (wPow ? 0f : Mathf.Clamp(skret * speed * .13f, -5f, 5f));
        vPochX += ((cX - pochX) * 105f - vPochX * 12.5f) * dt; vPochZ += ((cZ - pochZ) * 105f - vPochZ * 12.5f) * dt; pochX = Mathf.Clamp(pochX + vPochX * dt, -44f, 44f); pochZ = Mathf.Clamp(pochZ + vPochZ * dt, -40f, 40f);
        next.y = yy; physicsBody.MoveRotation(kurs * Quaternion.Euler(pochX, 0f, pochZ)); physicsBody.MovePosition(next); return true;
    }
    void Huk(Vector3 p, float moc)
    {
        if (Time.time - ostatniHuk < .18f) return; ostatniHuk = Time.time; BraxGlosy.Zagraj(BraxGlosy.Kop, p, Mathf.Lerp(.35f, 1f, moc), Mathf.Lerp(.9f, .62f, moc), 70f); for (int i = 0; i < 4 + (int)(10f * moc); i++) { var u = Random.insideUnitCircle; BraxKurzMM.Kurz(p + new Vector3(u.x * 1.5f, .15f - groundPivotOffset, u.y * 2f), new Vector3(u.x * 2.2f, .5f + moc, u.y * 2.2f), Random.Range(1.2f, 2.4f), .35f, Mathf.Lerp(1.3f, 2.9f, moc), Mathf.Lerp(.14f, .34f, moc), 0); }
    }

    // ---------------- upadek ----------------
    void Wypadl(Vector3 v, Quaternion kurs, int nisko)
    {
        Spada = true; spadaOd = Time.time; spoczywa = 0f; stoiNaDachu = false; var l = new System.Collections.Generic.List<Collider>(); foreach (var c in GetComponentsInChildren<Collider>()) if (c != bodyCollider && c.enabled && !c.isTrigger && !(c is CharacterController)) { c.enabled = false; l.Add(c); } wylaczone = l.ToArray();
        physicsBody.isKinematic = false; physicsBody.useGravity = false; physicsBody.mass = 1650f; physicsBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; physicsBody.maxAngularVelocity = 9f; physicsBody.centerOfMass = transform.InverseTransformPoint(bodyCollider.bounds.center - Vector3.up * bodyCollider.bounds.extents.y * .45f);
        v.y = Mathf.Clamp(pion, -12f, 4f); physicsBody.linearVelocity = v; float a = (jest4[0] ? 0f : 1f) + (jest4[1] ? 0f : 1f), b = (jest4[2] ? 0f : 1f) + (jest4[3] ? 0f : 1f), c1 = (jest4[1] ? 0f : 1f) + (jest4[3] ? 0f : 1f), d = (jest4[0] ? 0f : 1f) + (jest4[2] ? 0f : 1f); physicsBody.angularVelocity = kurs * new Vector3((a - b) * .42f, 0f, (d - c1) * .42f); control = Vector2.zero;
    }
    void KrokUpadku(float dt)
    {
        if (stoiNaDachu) { Odwroc(); return; } var p = physicsBody.position; if (BraxWyspaGra.Woda(p, out float tafla) && p.y - groundPivotOffset < tafla - .5f)
        {
            // w wodzie: wytraca pęd i idzie na dno, kierowca wypływa
            physicsBody.linearVelocity *= Mathf.Exp(-dt * 2.6f); physicsBody.angularVelocity *= Mathf.Exp(-dt * 2.2f); physicsBody.AddForce(Vector3.down * Graw * .28f, ForceMode.Acceleration); if (p.y - groundPivotOffset < tafla - 1.7f && driver && Time.time - spadaOd > .6f) { var g = driver; EmergencyExit(); g.TravelTo(new Vector3(p.x, tafla - .4f, p.z)); Invoke(nameof(WrocNaMiejsce), 25f); } if (Time.time - spadaOd < 24f || driver) { if (Time.time - spadaOd > 9f && driver) Wyladowal(true); return; }
        }
        physicsBody.AddForce(Vector3.down * Graw, ForceMode.Acceleration); float v = physicsBody.linearVelocity.magnitude, w = physicsBody.angularVelocity.magnitude; spoczywa = v < .9f && w < .7f ? spoczywa + dt : 0f; float czas = Time.time - spadaOd; bool naKolach = transform.up.y > .74f; var kurs = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        // z powrotem na kołach: jedzie dalej z tym, co zostało z pędu
        if (naKolach && czas > .22f && w < 2.2f) { var e = transform.eulerAngles; float x0 = pochX, z0 = pochZ; pochX = Mathf.DeltaAngle(0f, e.x); pochZ = Mathf.DeltaAngle(0f, e.z); int ile = Kola(p, kurs, p.y - groundPivotOffset, out float y, out _, out _, out _, out _); if (ile >= 3 && Mathf.Abs(p.y - groundPivotOffset - y) < .62f) { Wyladowal(false); return; } pochX = x0; pochZ = z0; }
        if (spoczywa > .7f || czas > 16f) { if (naKolach) { Wyladowal(false); return; } stoiNaDachu = true; dachOd = Time.time; physicsBody.isKinematic = true; dachP = p; dachR = physicsBody.rotation; dachDo = kurs; }
    }
    // po chwili na dachu auto przetacza się na koła (jak rozbujane przez kierowcę), a nie znika
    void Odwroc()
    {
        float t = Time.time - dachOd - 1.3f; if (t < 0f) return; float u = Mathf.Clamp01(t / 1.5f), g = u * u * (3f - 2f * u); var p = dachP + Vector3.up * (Mathf.Sin(g * Mathf.PI) * 1.15f + g * .25f); physicsBody.MovePosition(p); physicsBody.MoveRotation(Quaternion.Slerp(dachR, dachDo, g)); if (u >= 1f) { stoiNaDachu = false; pochX = pochZ = 0f; Wyladowal(false); }
    }
    void Wyladowal(bool naDroge)
    {
        var v = physicsBody.isKinematic ? Vector3.zero : physicsBody.linearVelocity; if (!physicsBody.isKinematic) { physicsBody.linearVelocity = Vector3.zero; physicsBody.angularVelocity = Vector3.zero; } physicsBody.collisionDetectionMode = CollisionDetectionMode.Discrete; physicsBody.isKinematic = true; Spada = false; stoiNaDachu = false; if (wylaczone != null) foreach (var c in wylaczone) if (c) c.enabled = true; wylaczone = null; var e = transform.eulerAngles; pochX = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -40f, 40f); pochZ = Mathf.Clamp(Mathf.DeltaAngle(0f, e.z), -40f, 40f); vPochX = vPochZ = 0f; pion = Mathf.Min(0f, v.y); var f = Quaternion.Euler(0f, e.y, 0f) * Vector3.forward; travelDir = f; speed = driver ? Mathf.Clamp(Vector3.Dot(v, f), -reverseMaxSpeed, maxSpeed) * .85f : 0f; przedSpadkiem = speed; if (v.y < -3f) Huk(physicsBody.position, Mathf.InverseLerp(3f, 12f, -v.y));
        if (naDroge && BraxUtknalem.NaDroge(physicsBody.position, 1.2f, 2f, out var d)) { physicsBody.position = d + Vector3.up * groundPivotOffset; physicsBody.rotation = Quaternion.Euler(0f, e.y, 0f); pochX = pochZ = 0f; }
    }
    void WrocNaMiejsce() { if (driver) return; Wyladowal(false); physicsBody.position = dom; physicsBody.rotation = domObrot; transform.SetPositionAndRotation(dom, domObrot); pochX = pochZ = 0f; }
    void OnCollisionEnter(Collision c)
    {
        if (!Spada || c.contactCount == 0) return; float v = Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal)); if (v < 2.2f) return; float moc = Mathf.InverseLerp(2f, 17f, v); var p = c.GetContact(0).point; Huk(p + Vector3.up * groundPivotOffset, moc); if (driver && v > 7f) BraxZdrowieMM.Potluczony(Mathf.Lerp(4f, 46f, Mathf.InverseLerp(7f, 24f, v)));
    }
}

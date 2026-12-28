#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// LOT PO MOCNYM CIOSIE (właściciel 27.12.2026, 19:20: „jak wali ciosa, spowolnienie, on leci w powietrzu, wjeżdża w następnego”).
// Ciało bierze pozę z nagranego ruchu w chwili trafienia i dalej liczy je fizyka Unity: jedenaście brył połączonych stawami o ludzkich zakresach. Po upadku poza wraca do biblioteki ruchów
// i wstawanie jest znowu nagraniem. Bryły są osobno, a kości postaci tylko za nimi idą, więc skala i szkielet modelu nie mają znaczenia.
[DefaultExecutionOrder(5400), DisallowMultipleComponent]
public sealed class BraxLotMM : MonoBehaviour
{
    // kości biblioteki: 0 biodra, 1–3 kręgosłup, 4 szyja, 5 głowa, 6 bark L, 7 ramię, 8 przedramię, 9 dłoń, 10 udo L, 11 łydka, 12 stopa, 14 bark P, 15 ramię, 16 przedramię, 17 dłoń, 18 udo P, 19 łydka, 20 stopa
    const int MIED = 0, KLATKA = 1, GLOWA = 2, RAM = 3, UDO = 7; // 3,4 ramię i przedramię L, 5,6 P, 7,8 udo i łydka L, 9,10 P
    static readonly int[] KoscB = { 0, 3, 5, 7, 8, 15, 16, 10, 11, 18, 19 }, Rodz = { -1, 0, 1, 1, 3, 1, 5, 0, 7, 0, 9 }, Dziecko = { -1, -1, -1, 8, 9, 16, 17, 11, 12, 19, 20 }; static readonly float[] Masa = { 14f, 24f, 6f, 3f, 2.2f, 3f, 2.2f, 9f, 5f, 9f, 5f };
    public static readonly List<BraxLotMM> Wszystkie = new List<BraxLotMM>();
    BraxCialo c; Transform korzen; readonly Transform[] b = new Transform[11]; readonly Rigidbody[] r = new Rigidbody[11]; GameObject kosz; Quaternion bark0, bark1; float t, spokoj, K, ziemia; bool zamrozony; Vector3 srodek; float promien; bool prowadz = true; public bool Trwa => kosz && !zamrozony; public float Czas => t; public Vector3 Predkosc => r[KLATKA] ? r[KLATKA].linearVelocity : Vector3.zero; public Vector3 Klatka => b[KLATKA] ? b[KLATKA].position : transform.position;
    /// <summary>ciało wpadło na kogoś: kto leci, w jakim miejscu, z jaką prędkością</summary>
    public Action<BraxLotMM> naLocie; public Action<float> naUderzenie; bool uderzyl;

    public static BraxLotMM Rzuc(BraxCialo c, Transform korzen, Vector3 predkosc, Vector3 obrot, float K, Vector3 srodek = default, float promien = 0f, Collider pomin = null, bool prowadzKorzen = true)
    {
        if (!c || !c.gotowe || c.kosc.Length < 21) return null; foreach (int i in KoscB) if (!c.kosc[i]) return null; var l = c.GetComponent<BraxLotMM>(); if (l) l.Skoncz(); else l = c.gameObject.AddComponent<BraxLotMM>(); l.enabled = true; l.c = c; l.korzen = korzen; l.K = K; l.srodek = srodek; l.promien = promien; l.prowadz = prowadzKorzen; l.Zbuduj(predkosc, obrot, pomin); if (!Wszystkie.Contains(l)) Wszystkie.Add(l); return l;
    }
    // GORYL (właściciel 28.12.2026, 19:15: „musi mnie porządnie złapać, rozszarpać”): ciało cały czas liczy fizyka, więc tłuczone podskakuje, a szarpane bezwładnie macha rękami i nogami
    [NonSerialized] public bool trzymaj, stoki; [NonSerialized] public Transform uA, uB; public Vector3 Miednica => b[MIED] ? b[MIED].position : c ? c.Biodra : transform.position;
    public void Impuls(Vector3 v, float glowa, float nogi) { for (int i = 0; i < 11; i++) if (r[i]) r[i].linearVelocity += v * (i == GLOWA ? glowa : i >= UDO ? nogi : i < 2 ? 1f : .8f); }
    public void Wypusc(Vector3 v, Vector3 w) { uA = uB = null; for (int i = 0; i < 11; i++) if (r[i]) { r[i].linearVelocity = v * (i == KLATKA || i == GLOWA ? 1.05f : 1f); if (i < 3) r[i].angularVelocity = w; } uderzyl = false; t = .1f; spokoj = 0f; }
    void Uchwyt()
    {
        if (!uA || !r[KLATKA]) return; var m = uB ? (uA.position + uB.position) * .5f : uA.position; float dt = Time.fixedDeltaTime; var d = m - r[KLATKA].position; r[KLATKA].linearVelocity = Vector3.ClampMagnitude(d / Mathf.Max(dt, .005f) * .42f, 22f * K); if (uB) { var bok = uB.position - uA.position; bok.y *= .5f; if (bok.sqrMagnitude > .01f) { var q = Quaternion.FromToRotation(b[KLATKA].right, Vector3.Dot(b[KLATKA].right, bok) < 0f ? -bok : bok); q.ToAngleAxis(out float a, out var os); if (a > 180f) a -= 360f; r[KLATKA].angularVelocity = Vector3.Lerp(r[KLATKA].angularVelocity, os * Mathf.Clamp(a * Mathf.Deg2Rad * 9f, -9f, 9f), .5f); } }
    }
    // WALKA O ŻYCIE (właściciel 28.12.2026, 22:55: „reakcja Braxa to jest tragedia”): dopóki ma siły, leży na plecach przodem do zwierzęcia, odpycha pysk rękami, kopie, podnosi głowę; złapana część ciała idzie za pyskiem.
    [NonSerialized] public float sila; [NonSerialized] public Vector3 pysk; [NonSerialized] public int gryzie = -1; float[] dlu; float kopPo; int kopie = -1; float kopOd;
    /// <summary>koniec kończyny: dłoń (4, 6) albo stopa (8, 10)</summary>
    Vector3 Koniec(int i) => b[i].position + b[i].rotation * (i >= UDO ? Vector3.down : i <= 4 ? Vector3.left : Vector3.right) * (dlu != null ? dlu[i] : .3f);
    public Vector3 Czesc(int i) => !b[KLATKA] ? transform.position : i == GLOWA ? Vector3.Lerp(b[GLOWA].position, b[KLATKA].position, .35f) : i == 4 || i == 6 ? Vector3.Lerp(b[i].position, Koniec(i), .55f) : i >= 0 ? b[i].position : b[KLATKA].position;
    /// <summary>ręka, którą się zasłania (bliżej pyska)</summary>
    public int BlizszaReka() => !b[4] || !b[6] ? 4 : (Koniec(4) - pysk).sqrMagnitude < (Koniec(6) - pysk).sqrMagnitude ? 4 : 6;
    void Ciagnij(int i, Vector3 gdzie, Vector3 dokad, float k, float maks) { var v = r[i].GetPointVelocity(gdzie); var a = Vector3.ClampMagnitude((dokad - gdzie) * k - v * (2f * Mathf.Sqrt(k) * .55f), maks * K); r[i].AddForceAtPosition(a, gdzie, ForceMode.Acceleration); }
    void Walcz()
    {
        if (uA || t < .12f || dlu == null) return; float dt = Time.fixedDeltaTime; var kl = b[KLATKA]; var ku = pysk - kl.position; float odl = ku.magnitude; var kk = odl > .05f ? ku / odl : Vector3.up;
        // złapane przez zęby: idzie za pyskiem, a zwierzę trzęsie głową
        if (gryzie >= 0 && gryzie < 11) { var c = Czesc(gryzie); var v = Vector3.ClampMagnitude((pysk - c) * 13f, 6.5f * K); r[gryzie].linearVelocity = Vector3.Lerp(r[gryzie].linearVelocity, v, .42f); r[KLATKA].linearVelocity = Vector3.Lerp(r[KLATKA].linearVelocity, v * .45f, .10f); }
        if (sila < .02f) return; float s = Mathf.Clamp01(sila), tw = Time.time;
        // obraca się na plecy, przodem do napastnika
        var chce = (Vector3.up * .8f + new Vector3(kk.x, 0f, kk.z) * .45f).normalized; for (int i = 0; i < 2; i++) { var m = Vector3.Cross(b[i].forward, chce); r[i].AddTorque(Vector3.ClampMagnitude(m * 42f, 42f) * s - r[i].angularVelocity * (2.2f * s), ForceMode.Acceleration); }
        // unosi głowę i patrzy
        r[GLOWA].AddForceAtPosition((kl.forward * .5f + kk * .5f) * (16f * s * K), b[GLOWA].position + b[GLOWA].up * .2f * K, ForceMode.Acceleration);
        // ręce: zasłania się i odpycha pysk; złapanej ręki nie ma, więc wali drugą
        for (int q = 0; q < 2; q++)
        {
            int i = q == 0 ? 4 : 6; if (gryzie == i || gryzie == i - 1) continue; float bok = q == 0 ? -1f : 1f; var d = Koniec(i); var drz = new Vector3(Mathf.PerlinNoise(tw * 5f, q * 7f) - .5f, Mathf.PerlinNoise(q * 3f, tw * 5f) - .5f, Mathf.PerlinNoise(tw * 4f, q + 9f) - .5f) * (.30f * K); float cios = gryzie >= 0 ? Mathf.Sin(tw * 13f + q * 1.6f) : Mathf.Sin(tw * 6.5f + q * 3.1f) * .5f; var cel = odl < 1.15f * K ? pysk + kl.right * (bok * .15f * K) + kk * ((cios * .22f - .04f) * K) : kl.position + (kk * .62f + kl.right * (bok * .22f)) * K; cel += drz; Ciagnij(i, d, cel, 190f * s, 95f * Mathf.Sqrt(s)); r[KLATKA].AddForce(-kk * (3.2f * s * K), ForceMode.Acceleration);
        }
        // nogi: na zmianę podciąga kolano i kopie, druga zapiera się o ziemię
        if (tw > kopPo) { kopie = kopie == 8 ? 10 : 8; kopOd = tw; kopPo = tw + Random_(.42f, .72f) / Mathf.Lerp(.55f, 1f, s); }
        for (int i = 8; i <= 10; i += 2) { if (gryzie == i || gryzie == i - 1) continue; float f = (tw - kopOd) / .42f; var st = Koniec(i); var bio = b[MIED]; if (i == kopie && f < 1f) { if (f < .42f) Ciagnij(i - 1, b[i].position, bio.position + (bio.forward * .42f + bio.up * .16f) * K, 150f * s, 80f); else Ciagnij(i, st, bio.position + (kk * .35f + bio.forward * .55f - bio.up * .65f) * K, 230f * s, 120f); } else Ciagnij(i, st, bio.position - bio.up * (.62f * K) + bio.right * ((i == 8 ? -.24f : .24f) * K) - Vector3.up * .12f * K, 60f * s, 40f); }
        for (int i = 0; i < 11; i++) if (r[i].linearVelocity.sqrMagnitude > 81f * K * K) r[i].linearVelocity = r[i].linearVelocity.normalized * (9f * K);
    }
    static float Random_(float a, float b) => UnityEngine.Random.Range(a, b);
    Quaternion Rama(int kosc) => c.kosc[kosc].rotation * Quaternion.Inverse(c.spocz[kosc]);
    void Zbuduj(Vector3 v, Vector3 w, Collider pomin)
    {
        t = spokoj = 0f; zamrozony = uderzyl = trzymaj = stoki = false; uA = uB = null; sila = 0f; gryzie = -1; kopie = -1; ziemia = korzen.position.y; kosz = new GameObject("lot | " + c.name); int warstwa = !Physics.GetIgnoreLayerCollision(29, 0) ? 29 : 0; var R = korzen.rotation; var poz = new Vector3[11]; var obr = new Quaternion[11]; var lok = new Vector3[11]; var dl = new float[11];
        for (int i = 0; i < 11; i++) { poz[i] = c.kosc[KoscB[i]].position; obr[i] = Rama(KoscB[i]); } bark0 = Quaternion.Inverse(obr[KLATKA]) * Rama(6); bark1 = Quaternion.Inverse(obr[KLATKA]) * Rama(14); poz[GLOWA] = c.kosc[4].position;
        for (int i = 0; i < 11; i++) { lok[i] = Rodz[i] < 0 ? Vector3.zero : Quaternion.Inverse(obr[Rodz[i]]) * (poz[i] - poz[Rodz[i]]); dl[i] = Dziecko[i] >= 0 ? Vector3.Distance(poz[i], c.kosc[Dziecko[i]].position) : 0f; }
        dlu = new float[11]; for (int i = 3; i < 11; i++) dlu[i] = dl[i] * (i == 4 || i == 6 ? 1.2f : i == 8 || i == 10 ? 1.08f : 1f);
        float bar = Vector3.Distance(c.kosc[7].position, c.kosc[15].position), bio = Vector3.Distance(c.kosc[10].position, c.kosc[18].position), tul = Mathf.Max(.1f, lok[KLATKA].magnitude), gl = Mathf.Max(.1f, Vector3.Distance(c.kosc[4].position, c.kosc[5].position));
        // najpierw poza wzorcowa (ramiona w bok, nogi w dół): od niej liczą się zakresy stawów
        for (int i = 0; i < 11; i++)
        {
            var g = new GameObject("bryla " + i) { layer = warstwa }; g.transform.SetParent(kosz.transform, false); g.transform.SetPositionAndRotation(i == 0 ? poz[0] : b[Rodz[i]].position + R * lok[i], R); b[i] = g.transform; var q = r[i] = g.AddComponent<Rigidbody>(); q.mass = Masa[i]; q.linearDamping = .05f; q.angularDamping = .35f; q.solverIterations = 14; q.solverVelocityIterations = 6; q.maxDepenetrationVelocity = 5f; q.maxAngularVelocity = 18f; q.interpolation = RigidbodyInterpolation.Interpolate; q.collisionDetectionMode = i < 3 ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete; q.isKinematic = true;
            if (i == MIED) { var k = g.AddComponent<CapsuleCollider>(); k.direction = 0; k.radius = bio * .62f; k.height = bio * 1.9f; k.center = Vector3.up * bio * .1f; }
            else if (i == KLATKA) { var k = g.AddComponent<CapsuleCollider>(); k.direction = 0; k.radius = bar * .33f; k.height = bar * 1.05f; k.center = Vector3.up * bar * .06f; }
            else if (i == GLOWA) { var k = g.AddComponent<SphereCollider>(); k.radius = gl * .95f; k.center = Vector3.up * gl * 1.65f; }
            else { bool noga = i >= UDO, koniec = i == 4 || i == 6 || i == 8 || i == 10; var k = g.AddComponent<CapsuleCollider>(); k.direction = noga ? 1 : 0; float d = dl[i] * (koniec ? noga ? 1.18f : 1.42f : 1f); k.radius = noga ? dl[i] * (koniec ? .15f : .19f) : dl[i] * (koniec ? .17f : .2f); k.height = d; k.center = (noga ? Vector3.down : (i <= 4 ? Vector3.left : Vector3.right)) * d * .5f; }
        }
        for (int i = 1; i < 11; i++)
        {
            var j = b[i].gameObject.AddComponent<CharacterJoint>(); j.connectedBody = r[Rodz[i]]; j.autoConfigureConnectedAnchor = false; j.anchor = Vector3.zero; j.connectedAnchor = lok[i]; j.enableProjection = true; j.projectionDistance = .05f; j.projectionAngle = 12f; j.enablePreprocessing = false; bool lewa = i <= 4;
            void L(Vector3 os, Vector3 bok, float a0, float a1, float s1, float s2) { j.axis = os; j.swingAxis = bok; j.lowTwistLimit = new SoftJointLimit { limit = a0 }; j.highTwistLimit = new SoftJointLimit { limit = a1 }; j.swing1Limit = new SoftJointLimit { limit = s1 }; j.swing2Limit = new SoftJointLimit { limit = s2 }; j.twistLimitSpring = new SoftJointLimitSpring { spring = 0f }; }
            // znak skrętu stawu w Unity jest odwrotny do obrotu bryły: dodatni zgina udo i ramię do przodu, ujemny zgina kolano do tyłu
            switch (i) { case KLATKA: L(Vector3.right, Vector3.forward, -34f, 26f, 24f, 30f); break; case GLOWA: L(Vector3.right, Vector3.forward, -40f, 34f, 34f, 55f); break; case 3: case 5: L(Vector3.up * (lewa ? -1f : 1f), Vector3.forward, -38f, 100f, 112f, 88f); break; case 4: case 6: L(Vector3.up * (lewa ? -1f : 1f), Vector3.forward, -4f, 135f, 10f, 88f); break; case 7: case 9: L(Vector3.right, Vector3.forward, -26f, 95f, 44f, 46f); break; default: L(Vector3.right, Vector3.forward, -122f, 2f, 7f, 26f); break; }
        }
        var kol = kosz.GetComponentsInChildren<Collider>(); for (int i = 0; i < kol.Length; i++) for (int k = i + 1; k < kol.Length; k++) { bool sasiad = Rodz[k] == i || i == 0 && k == 2 || i < 3 && k > 2 && k != 4 && k != 6 && k != 8 && k != 10 || i >= UDO && k >= UDO && Rodz[i] == Rodz[k]; if (sasiad) Physics.IgnoreCollision(kol[i], kol[k]); }
        foreach (var x in korzen.GetComponentsInChildren<Collider>(true)) foreach (var k in kol) if (x != k) Physics.IgnoreCollision(x, k); if (pomin) foreach (var k in kol) Physics.IgnoreCollision(pomin, k); foreach (var k in kol) k.gameObject.AddComponent<BraxLotBryla>().lot = this;
        // teraz prawdziwa poza z chwili trafienia i pęd: głowa i klatka dostają najwięcej, nogi zostają z tyłu
        for (int i = 0; i < 11; i++) b[i].SetPositionAndRotation(poz[i], obr[i]); Physics.SyncTransforms(); for (int i = 0; i < 11; i++) { r[i].isKinematic = false; float waga = i == GLOWA ? 1.12f : i == KLATKA ? 1.06f : i == MIED ? 1f : i < UDO ? .92f : i == 7 || i == 9 ? .9f : .72f; r[i].linearVelocity = v * waga; r[i].angularVelocity = i < 3 ? w : w * .4f; }
        c.enabled = false;
    }
    /// <summary>jak blisko stojącego człowieka (jego stopy) jest najbliższa część lecącego ciała; liczy się tylko to, co jest na wysokości jego sylwetki</summary>
    public float Odleglosc(Vector3 stopy) { float m = 1e9f; for (int i = 0; i < 11; i++) if (b[i]) { var d = b[i].position - stopy; if (d.y < -.1f * K || d.y > 1.95f * K) continue; d.y = 0f; m = Mathf.Min(m, d.magnitude); } return m; }
    /// <summary>zderzenie z człowiekiem zabiera część pędu</summary>
    public void Wytrac(float ile) { foreach (var q in r) if (q) q.linearVelocity *= ile; }
    internal void Dotyk(Collision k) { if (uderzyl || t < .06f) return; float p = k.relativeVelocity.magnitude; if (p > 2.2f * K) { uderzyl = true; naUderzenie?.Invoke(p); } }
    void FixedUpdate()
    {
        if (!Trwa) return; Uchwyt(); Walcz(); naLocie?.Invoke(this); if (!Trwa) return;
        // siatka klatki: odbija, nie przepuszcza
        if (promien > 0f) for (int i = 0; i < 11; i++) { var p = r[i].position - srodek; p.y = 0f; float m = p.magnitude; if (m > promien) { var n = p / m; var v = r[i].linearVelocity; float g = Vector3.Dot(v, n); if (g > 0f) { r[i].linearVelocity = v - n * g * 1.25f; if (!uderzyl && g > 2f * K) { uderzyl = true; naUderzenie?.Invoke(g); } } r[i].position -= n * (m - promien); } }
        // mięśnie trzymają trochę pozę, potem puszczają
        float ton = Mathf.Lerp(2.2f, .5f, t / .8f); for (int i = 1; i < 11; i++) { var a = r[i].angularVelocity - r[Rodz[i]].angularVelocity; r[i].AddTorque(-a * ton * r[i].mass * .012f * K * K, ForceMode.Force); }
        // leżące ciało rozluźnia się i prostuje: zostawało zgięte w obręcz, z głową przy stopach (film 28.12.2026, 22:48)
        if (t > .5f && !uA && sila < .25f && r[MIED].linearVelocity.sqrMagnitude < 2.2f * K * K) for (int i = 1; i < 11; i++) { if (i > 2 && i < UDO) continue; var q = r[i].rotation * Quaternion.Inverse(r[Rodz[i]].rotation); q.ToAngleAxis(out float kat, out var os); if (kat > 180f) kat -= 360f; float luz = i == KLATKA ? 7f : i == GLOWA ? 16f : i == 7 || i == 9 ? 24f : 20f, nad = Mathf.Abs(kat) - luz; if (nad <= 0f || float.IsNaN(os.x) || float.IsInfinity(os.x)) continue; var m = os * (-Mathf.Sign(kat) * Mathf.Min(nad, 60f) * Mathf.Deg2Rad * (i == KLATKA ? 46f : 30f)); r[i].AddTorque(m, ForceMode.Acceleration); r[Rodz[i]].AddTorque(-m * (r[i].mass / Mathf.Max(1f, r[Rodz[i]].mass)) * .6f, ForceMode.Acceleration); }
    }
    void LateUpdate()
    {
        if (!kosz || !c || zamrozony) return; float dt = Time.deltaTime; t += dt; var mie = b[MIED].position; if (Physics.Raycast(mie + Vector3.up * .3f * K, Vector3.down, out var h, 4f * K, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(kosz.transform) && (stoki || h.normal.y > .5f)) ziemia = h.point.y; else if (stoki)
        {   // nic pod nim nie ma: albo jeszcze leci, albo wcisnęło go pod teren; wtedy wraca na wierzch
            var te = Terrain.activeTerrain; float hT = te ? te.SampleHeight(mie) + te.transform.position.y : -1e9f; if (te && mie.y < hT - .15f * K && mie.y > hT - 6f * K) { var o = Vector3.up * (hT + .22f * K - mie.y); for (int i = 0; i < 11; i++) if (r[i]) { r[i].position += o; var vv = r[i].linearVelocity; if (vv.y < 0f) vv.y = 0f; r[i].linearVelocity = vv; } ziemia = hT; } else ziemia = Mathf.Min(ziemia, mie.y - 1.2f * K);
        } if (mie.y < ziemia - 3f * K) { Zamroz(); return; }
        if (prowadz) korzen.position = new Vector3(mie.x, ziemia, mie.z); Poza(); float s = 0f; for (int i = 0; i < 3; i++) s = Mathf.Max(s, r[i].linearVelocity.magnitude); spokoj = s < .22f * K ? spokoj + dt : 0f; if (!trzymaj && (spokoj > .45f || t > 5f)) Zamroz();
    }
    void Poza()
    {
        void Daj(int k, Quaternion rama) { if (c.kosc[k]) c.kosc[k].rotation = rama * c.spocz[k]; } var m = b[MIED].rotation; var kl = b[KLATKA].rotation; var g = b[GLOWA].rotation; Daj(0, m); c.kosc[0].position = b[MIED].position; Daj(1, Quaternion.Slerp(m, kl, .34f)); Daj(2, Quaternion.Slerp(m, kl, .68f)); Daj(3, kl); Daj(4, Quaternion.Slerp(kl, g, .5f)); Daj(5, g); Daj(6, kl * bark0); Daj(14, kl * bark1); for (int i = 3; i < 11; i++) Daj(KoscB[i], b[i].rotation);
    }
    void Zamroz() { if (zamrozony) return; zamrozony = true; if (kosz) Destroy(kosz); kosz = null; }
    /// <summary>koniec lotu: ciało wraca do nagranych ruchów, zaczynając dokładnie od pozy, w której leży</summary>
    public void Skoncz() { if (!c) return; if (kosz) { Destroy(kosz); kosz = null; } zamrozony = true; if (!c.enabled) { c.PrzejmijPoze(); c.enabled = true; } Wszystkie.Remove(this); enabled = false; }
    public static void Skoncz(BraxCialo c) { if (c && c.TryGetComponent<BraxLotMM>(out var l) && l.enabled) l.Skoncz(); }
    void OnDisable() { if (kosz) { Destroy(kosz); kosz = null; } } void OnDestroy() { Wszystkie.Remove(this); if (kosz) Destroy(kosz); }

    // ---------------- zwolnienie w chwili trafienia ----------------
    static float zwDo = -1f, zwIle = 1f, zwOd; static float fix0 = .02f; public static bool Zwolnione => zwDo > 0f;
    /// <summary>czas gry zwalnia do „ile” na „sekund” prawdziwego czasu i płynnie wraca; w pauzie i w filmie nic nie robi</summary>
    public static void Zwolnij(float ile, float sekund) { if (zwDo > 0f || Time.captureDeltaTime > 0f || Mathf.Abs(Time.timeScale - 1f) > .01f) return; fix0 = Time.fixedDeltaTime; zwIle = ile; zwOd = Time.unscaledTime; zwDo = zwOd + sekund; Time.timeScale = ile; Time.fixedDeltaTime = fix0 * Mathf.Max(.2f, ile); }
    /// <summary>wołane co klatkę przez walkę</summary>
    public static void Zegar() { if (zwDo <= 0f) return; if (Time.timeScale <= .001f) return; float zost = zwDo - Time.unscaledTime, wr = Mathf.Min(.35f, (zwDo - zwOd) * .4f); float x = zost <= 0f ? 1f : zost < wr ? Mathf.Lerp(1f, zwIle, zost / wr) : zwIle; Time.timeScale = x; Time.fixedDeltaTime = fix0 * Mathf.Max(.2f, x); if (zost <= 0f) { zwDo = -1f; Time.timeScale = 1f; Time.fixedDeltaTime = fix0; } }
}
public sealed class BraxLotBryla : MonoBehaviour { [NonSerialized] public BraxLotMM lot; void OnCollisionEnter(Collision k) { if (lot) lot.Dotyk(k); } }
#endif

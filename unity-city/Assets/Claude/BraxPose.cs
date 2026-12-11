using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pozy Braxa z kodu (decyzja właściciela 31.10): siedzenie na skuterze/motorówce, siedzenie na sofie/ławce/hokerze,
/// leżenie, picie shakera. Kości obracane geometrycznie po animacji (LateUpdate): każda kość jest celowana
/// (Quaternion.FromToRotation) w kierunek zadany względem obiektu, na którym Brax siedzi — niezależnie od osi rigu.
/// Działa na każdym szkielecie z nazwami Mixamo (Hips, Spine, LeftUpLeg, LeftLeg, LeftArm, LeftForeArm, ...).
/// Gdy właściciel dostarczy klipy z Mixamo, zastąpią pozę 1:1 (ten sam punkt siedzenia).
/// </summary>
public sealed class BraxPose : MonoBehaviour
{
    // Kierowca (10.11, właściciel 17:37: „ręce na kierownicy — jest animacja driver”): postawę daje klip właściciela „Jazda”
    // (Mixamo Driving.fbx), poza dokłada tylko dłonie na prawdziwym kole / kierownicy.
    public enum Mode { None, Ride, Sit, Lie, Drink, Ster, Kierowca, Hulajnoga }
    public Mode mode;
    public Transform anchor;         // obiekt, względem którego liczona jest poza (pojazd, siedzisko)
    public float weight;             // 0..1 — płynne wejście/wyjście z pozy
    public float drinkUntil;
    // Celów nie przypinamy do kości ręki: oba pochodzą z nieruchomych punktów
    // uchwytu w oryginalnym modelu jachtu / skutera / motorówki.
    public Transform leftGrip, rightGrip;
    BraxVessel zuzel;
    Transform lBark, rBark, lPalce, rPalce;
    Vector3 biodraPrzedJazda;
    bool biodraZapisane;
    Quaternion osGlowy;
    bool glowaSkalibrowana;
    readonly Transform[] palceL = new Transform[16], palceP = new Transform[16];
    // klip = gra klip „Jazda” (siedzenie i ręce z animacji właściciela). Skuter: z klipu tułów i ręce, nogi okrakiem z kodu.
    public bool klip;


    Transform visual, hips, spine, chest, head, lUp, lLeg, lFoot, rUp, rLeg, rFoot, lArm, lFore, lHand, rArm, rFore, rHand;
    GameObject shaker;
    static Material shakerMat;
    bool searched;

    public static BraxPose Get(BraxGymPlayer p)
    {
        var pose = p.GetComponent<BraxPose>();
        if (!pose) { pose = p.gameObject.AddComponent<BraxPose>(); pose.visual = p.visual; }
        return pose;
    }

    public void Set(Mode m, Transform a)
    {
        if (biodraZapisane && hips) hips.localPosition = biodraPrzedJazda;
        biodraZapisane = false; glowaSkalibrowana = false;
        mode = m; anchor = m == Mode.None ? null : a;
        zuzel = m == Mode.Ride && a ? a.GetComponent<BraxVessel>() : null;
        if (zuzel && !zuzel.zuzel) zuzel = null;
        if (m == Mode.None) { SetGrips(null, null); klip = false; }
    }
    public void SetGrips(Transform left, Transform right)
    { leftGrip = left; rightGrip = right; }

    public void Drink(float seconds = 2.6f) { if (mode != Mode.None) return; mode = Mode.Drink; drinkUntil = Time.time + seconds; }

    Transform Find(string key)
    {
        if (!visual) return null;
        Transform fallback = null;
        foreach (var t in visual.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name; int i = n.LastIndexOf(':'); if (i >= 0) n = n.Substring(i + 1);
            if (n == key) return t;
            if (fallback == null && n.EndsWith(key)) fallback = t;
        }
        return fallback;
    }

    void Search()
    {
        searched = true;
        var p = GetComponent<BraxGymPlayer>(); if (p && !visual) visual = p.visual;
        hips = Find("Hips"); spine = Find("Spine"); chest = Find("Spine2") ?? Find("Spine1"); head = Find("Head");
        lUp = Find("LeftUpLeg"); lLeg = Find("LeftLeg"); lFoot = Find("LeftFoot");
        rUp = Find("RightUpLeg"); rLeg = Find("RightLeg"); rFoot = Find("RightFoot");
        lArm = Find("LeftArm"); lFore = Find("LeftForeArm"); lHand = Find("LeftHand");
        rArm = Find("RightArm"); rFore = Find("RightForeArm"); rHand = Find("RightHand");
        lBark = Find("LeftShoulder"); rBark = Find("RightShoulder");
        lPalce = Find("LeftToeBase"); rPalce = Find("RightToeBase");
        // Tylko przy rozpoznaniu rigu. Nie wyszukuj kości i nie alokuj w każdej klatce.
        if (visual) foreach (var t in visual.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            if (n.Length == 0) continue;
            int j = n[n.Length - 1] - '1';
            if (j < 0 || j > 3) continue;
            int k = n.LastIndexOf("Hand", System.StringComparison.Ordinal);
            if (k < 0 || n.Length < k + 5) continue;
            string palec = n.Substring(k + 4, n.Length - k - 5);
            int i = palec == "Index" ? 0 : palec == "Middle" ? 1 : palec == "Ring" ? 2 : palec == "Pinky" ? 3 : -1;
            if (i >= 0 && n.Contains("RightHand")) palceP[i*4+j] = t;
            if (i >= 0 && n.Contains("LeftHand")) palceL[i*4+j] = t;
        }
        Debug.Log("BRAXHORN_POSE kości: hips=" + (bool)hips + " spine=" + (bool)spine + " nogi=" + ((bool)lUp && (bool)lLeg && (bool)rUp && (bool)rLeg) + " ręce=" + ((bool)lArm && (bool)lFore && (bool)rArm && (bool)rFore));
    }

    public bool Ready { get { if (!searched) Search(); return hips && lUp && lLeg && rUp && rLeg && lArm && lFore && rArm && rFore; } }

    static void Aim(Transform bone, Transform child, Vector3 want, float w)
    {
        if (!bone || !child || want.sqrMagnitude < 1e-6f) return;
        var cur = (child.position - bone.position);
        if (cur.sqrMagnitude < 1e-8f) return;
        var q = Quaternion.FromToRotation(cur.normalized, want.normalized);
        bone.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * bone.rotation;
    }


    // Krótki CCD na oryginalnych kościach; nie deformujemy siatki poprzez
    // translację kości ani skalowanie szkieletu. Przy nieosiągalnej kierownicy
    // cel jest ograniczony do naturalnej długości ramienia.
    static void DlonNaUchwyt(Transform bark, Transform lokiec, Transform dlon, Transform uchwyt, float weight)
    {
        if (!bark || !lokiec || !dlon || !uchwyt || weight <= .001f) return;
        float dl1 = Vector3.Distance(bark.position, lokiec.position);
        float dl2 = Vector3.Distance(lokiec.position, dlon.position);
        if (dl1 < .05f || dl2 < .04f) return;
        Vector3 cel = uchwyt.position;
        Vector3 doCel = cel - bark.position;
        float maks = Mathf.Max(.1f, dl1 + dl2 - .025f);
        if (doCel.magnitude > maks)
            cel = bark.position + doCel.normalized * maks;
        float w = Mathf.Clamp01(weight);
        for (int iter = 0; iter < 8; iter++)   // 10.11: 8 kroków (było 3 — dłonie zostawały 8–13 cm od kierownicy skutera)
        {
            Vector3 odBarku = dlon.position - bark.position;
            Vector3 kier = cel - bark.position;
            if (odBarku.sqrMagnitude > .0001f && kier.sqrMagnitude > .0001f)
                bark.rotation = Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(odBarku, kier), w * .60f) * bark.rotation;
            Vector3 odLokcia = dlon.position - lokiec.position;
            Vector3 kierL = cel - lokiec.position;
            if (odLokcia.sqrMagnitude > .0001f && kierL.sqrMagnitude > .0001f)
                lokiec.rotation = Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(odLokcia, kierL), w * .72f) * lokiec.rotation;
        }
    }

    // Ramię i przedramię (lub udo i goleń) mają stałe długości. Łokieć pozostaje po
    // wybranej stronie płaszczyzny nawet przy zmianie znaku kontry. Brak skalowania kości.
    static void DwaCzlony(Transform a, Transform b, Transform c, Vector3 cel, Vector3 biegun, float w)
    {
        if (!a || !b || !c) return;
        float u = Vector3.Distance(b.position, a.position), v = Vector3.Distance(c.position, b.position);
        Vector3 d = cel - a.position;
        if (u < .001f || v < .001f || d.sqrMagnitude < .000001f) return;
        float z = Mathf.Clamp(d.magnitude, Mathf.Abs(u - v) + .0005f, u + v - .0005f);
        Vector3 os = d.normalized;
        Vector3 bok = Vector3.ProjectOnPlane(biegun, os);
        if (bok.sqrMagnitude < .00001f) bok = Vector3.ProjectOnPlane(b.position - a.position, os);
        float x = (u*u - v*v + z*z) / (2f*z);
        Vector3 doLokcia = os * x + bok.normalized * Mathf.Sqrt(Mathf.Max(0f, u*u - x*x));
        Aim(a, b, doLokcia, w);
        Aim(b, c, a.position + os*z - b.position, w);
    }

    static Vector3 Nadgarstek(Transform dlon, Transform[] palce, Transform chwyt)
    {
        float dl = palce[4] ? Vector3.Distance(dlon.position, palce[4].position) : .11f;
        // Środek dłoni leży na gumie, nie przegub. Przegub kreśli łuk razem z manetką.
        return chwyt.position + chwyt.up * (.32f * dl) - chwyt.forward * (.78f * dl);
    }

    static void Reka(Transform bark, Transform ramie, Transform lokiec, Transform dlon, Transform[] palce,
                     Transform chwyt, float strona, Vector3 bok, Vector3 gora, Vector3 przod, float w)
    {
        if (!dlon || !chwyt) return;
        Vector3 cel = Nadgarstek(dlon, palce, chwyt);
        float zasieg = Vector3.Distance(ramie.position, lokiec.position) + Vector3.Distance(lokiec.position, dlon.position);
        if (bark && Vector3.Distance(ramie.position, cel) > zasieg - .02f)
            Aim(bark, ramie, cel - bark.position, w);
        DwaCzlony(ramie, lokiec, dlon, cel, bok * (strona * .82f) - gora * .55f - przod * .38f, w);
        if (!palce[0] || !palce[4] || !palce[12]) return;
        // Kalibracja w przestrzeni świata, także dla lustrzanych osi lewego nadgarstka Mixamo.
        Vector3 dl = palce[4].position - dlon.position;
        Vector3 szer = (palce[12].position - palce[0].position) * strona;
        Vector3 normalna = Vector3.Cross(dl, szer);
        if (normalna.sqrMagnitude < 1e-9f) return;
        Quaternion baza = Quaternion.LookRotation(dl, normalna);
        dlon.rotation = Quaternion.Slerp(Quaternion.identity, chwyt.rotation * Quaternion.Inverse(baza), w) * dlon.rotation;
        for (int i = 0; i < 16; i += 4)
        {
            Aim(palce[i], palce[i+1], chwyt.forward * .28f - chwyt.up, w);
            Aim(palce[i+1], palce[i+2], -chwyt.forward - chwyt.up * .55f, w);
            Aim(palce[i+2], palce[i+3], -chwyt.forward * .6f + chwyt.up, w);
        }
    }

    void JazdaZuzlowa(Transform a, float w)
    {
        if (!biodraZapisane) { biodraPrzedJazda = hips.localPosition; biodraZapisane = true; }
        Vector3 F = a.forward, U = a.up, R = a.right;
        // Nie zakładaj, że lokalne +Z kości głowy to kierunek wzroku.
        if (!glowaSkalibrowana && head)
        {
            var czubek = Find("HeadTop_End");
            Vector3 pion = czubek ? (czubek.position - head.position).normalized : U;
            Vector3 wzrok = Vector3.ProjectOnPlane(F, pion);
            osGlowy = Quaternion.Inverse(wzrok.sqrMagnitude > .01f ? Quaternion.LookRotation(wzrok, pion) : a.rotation) * head.rotation;
            glowaSkalibrowana = true;
        }
        float v = Mathf.Clamp01(Mathf.Abs(zuzel.Speed) / Mathf.Max(.1f, zuzel.maxSpeed));
        float lewyLuk = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 16f, -zuzel.Slizg)) * Mathf.Clamp01(v * 4f);
        float gaz = Mathf.Clamp01(-zuzel.ObrotManetki / 38f);
        float skret = Mathf.Clamp(zuzel.SkretZuzla / 45f, -1f, 1f);
        float skala = Mathf.Max(.5f, zuzel.rozstaw / 1.57f);
        Vector3 siodlo = a.TransformPoint(zuzel.seat);
        // Przy kontrze barki podążają za kierownicą. W łuku lewa stopa idzie do przodu,
        // prawa na podnóżku. Na postoju zawodnik podpiera się lewą nogą.
        Vector3 biodra = siodlo + U * .08f + F * ((.045f + .07f * gaz + .07f * Mathf.Abs(skret)) * skala);
        hips.position = Vector3.Lerp(hips.position, biodra, w);
        Vector3 celP = a.TransformPoint(new Vector3(.19f, .31f, -.24f) * skala);
        Vector3 celL = a.TransformPoint(Vector3.Lerp(new Vector3(-.28f, .125f, .03f),
            new Vector3(-.19f, .31f, -.22f), Mathf.Clamp01(v * 8f)) * skala);
        celL = Vector3.Lerp(celL, a.TransformPoint(new Vector3(-.43f, .12f, .38f) * skala), lewyLuk);
        celL.y = Mathf.Max(celL.y, a.position.y + .105f * skala);
        celP.y = Mathf.Max(celP.y, a.position.y + .105f * skala);
        DwaCzlony(lUp, lLeg, lFoot, celL, F - R * .42f, w);
        DwaCzlony(rUp, rLeg, rFoot, celP, F + R * .42f, w);
        Aim(lFoot, lPalce, Vector3.ProjectOnPlane(F - R * (.22f * lewyLuk), Vector3.up) - Vector3.up * .22f, w);
        Aim(rFoot, rPalce, F - U * .27f, w);
        Vector3 kier = (U * .70f + F * (.78f + .35f * gaz + .20f * v + .18f * Mathf.Abs(skret)) - R * (.12f * lewyLuk)).normalized;
        if (spine && chest)
        {
            Aim(spine, chest, kier, w);
            Vector3 linia = Vector3.ProjectOnPlane(rArm.position - lArm.position, kier);
            Vector3 reka = Vector3.ProjectOnPlane(rightGrip.position - leftGrip.position, kier);
            if (linia.sqrMagnitude > .001f && reka.sqrMagnitude > .001f)
            {
                float kat = Mathf.Clamp(Vector3.SignedAngle(linia, reka, kier), -60f, 60f);
                spine.rotation = Quaternion.AngleAxis(kat * w, kier) * spine.rotation;
            }
        }
        Reka(lBark, lArm, lFore, lHand, palceL, leftGrip, -1f, R, U, F, w);
        Reka(rBark, rArm, rFore, rHand, palceP, rightGrip, 1f, R, U, F, w);
        if (head)
        {
            Vector3 widok = Quaternion.AngleAxis(-zuzel.Slizg, Vector3.up) * Vector3.ProjectOnPlane(F, Vector3.up);
            if (widok.sqrMagnitude > .01f)
                head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(widok, Vector3.Lerp(Vector3.up, U, .35f)) * osGlowy, w);
        }
    }

    void LateUpdate()
    {
        if (!searched) Search();
        if (mode == Mode.Drink && Time.time > drinkUntil) mode = Mode.None;
        float target = mode == Mode.None ? 0f : 1f;
        weight = Mathf.MoveTowards(weight, target, Time.deltaTime * (mode == Mode.Drink ? 5f : 4f));
        if (weight <= .001f) { if (shaker) { Destroy(shaker); shaker = null; } return; }
        if (!Ready) return;
        var a = anchor ? anchor : transform;
        Vector3 F = Vector3.ProjectOnPlane(a.forward, Vector3.up).normalized, U = Vector3.up, R = Vector3.Cross(U, F);
        if (F.sqrMagnitude < .01f) F = transform.forward;
        float w = weight;
        if (zuzel && leftGrip && rightGrip && lHand && rHand)
        {
            JazdaZuzlowa(a, w);
            if (shaker) { Destroy(shaker); shaker = null; }
            return;
        }
        switch (mode)
        {
            case Mode.Ride:   // SKUTER (właściciel 3.11: „ma normalnie siedzieć”): okrakiem — uda na boki siodła i w dół, łydki w dół
                              // i lekko do tyłu (stopy w zagłębieniach po bokach), tułów pochylony, ręce na kierownicy
                // 10.11 (podgląd): tułów mniej zgarbiony, uda bardziej w przód i mniej na boki, łydki w dół i w tył (stopy w zagłębieniach)
                Aim(spine, chest ? chest : head, U * .9f + F * .4f, w);
                Aim(lUp, lLeg, F * .75f - U * .35f + R * -.45f, w); Aim(rUp, rLeg, F * .75f - U * .35f + R * .45f, w);
                Aim(lLeg, lFoot, -U * .8f - F * .35f + R * -.05f, w); Aim(rLeg, rFoot, -U * .8f - F * .35f + R * .05f, w);
                if (!klip)
                {
                    Aim(lArm, lFore, F * .55f - U * .6f + R * -.25f, w); Aim(rArm, rFore, F * .55f - U * .6f + R * .25f, w);
                    Aim(lFore, lHand, F * .95f - U * .12f, w); Aim(rFore, rHand, F * .95f - U * .12f, w);
                }
                break;
            case Mode.Kierowca:   // motorówka, jacht: siedzenie i ręce z klipu „Jazda”; tułów lekko do koła (klip auta odchyla
                                  // plecy do oparcia, przy sterze łodzi ramiona nie sięgały wieńca), dłonie na kole niżej
                Aim(spine, chest ? chest : head, U * .9f + F * .32f, w * .85f);
                break;
            case Mode.Ster:   // MOTORÓWKA: fotel sternika — wyprostowany, uda w przód, łydki w dół, ręce do koła sterowego przed sobą
                Aim(spine, chest ? chest : head, U * .95f + F * .2f, w);
                Aim(lUp, lLeg, F * .98f - U * .08f + R * -.14f, w); Aim(rUp, rLeg, F * .98f - U * .08f + R * .14f, w);
                Aim(lLeg, lFoot, -U * .92f + F * .18f, w); Aim(rLeg, rFoot, -U * .92f + F * .18f, w);
                Aim(lArm, lFore, F * .6f - U * .55f + R * -.18f, w); Aim(rArm, rFore, F * .6f - U * .55f + R * .18f, w);
                Aim(lFore, lHand, F * .9f + U * .1f + R * .15f, w); Aim(rFore, rHand, F * .9f + U * .1f + R * -.15f, w);
                break;
            case Mode.Hulajnoga:   // 12.11: stoi na desce hulajnogi — nogi z klipu stania, tułów lekko do przodu, ręce do kierownicy
                Aim(spine, chest ? chest : head, U * .95f + F * .24f, w);
                Aim(lArm, lFore, F * .5f - U * .55f + R * -.2f, w); Aim(rArm, rFore, F * .5f - U * .55f + R * .2f, w);
                Aim(lFore, lHand, F * .9f - U * .1f, w); Aim(rFore, rHand, F * .9f - U * .1f, w);
                break;
            case Mode.Sit:    // sofa / ławka / hoker: wyprostowany, uda w przód, łydki w dół, dłonie na udach
                Aim(spine, chest ? chest : head, U * .97f + F * .12f, w);
                Aim(lUp, lLeg, F * .98f - U * .08f + R * -.14f, w); Aim(rUp, rLeg, F * .98f - U * .08f + R * .14f, w);
                Aim(lLeg, lFoot, -U * .92f + F * .18f, w); Aim(rLeg, rFoot, -U * .92f + F * .18f, w);
                Aim(lArm, lFore, -U * .85f + F * .3f + R * -.2f, w); Aim(rArm, rFore, -U * .85f + F * .3f + R * .2f, w);
                Aim(lFore, lHand, F * .9f - U * .25f, w); Aim(rFore, rHand, F * .9f - U * .25f, w);
                break;
            case Mode.Lie:    // łóżko: na plecach, ręce wzdłuż ciała — cała postać obrócona przez anchor (BraxSeat.Lie)
                Aim(lUp, lLeg, F * .98f - U * .05f + R * -.1f, w); Aim(rUp, rLeg, F * .98f - U * .05f + R * .1f, w);
                Aim(lLeg, lFoot, F, w); Aim(rLeg, rFoot, F, w);
                Aim(lArm, lFore, F * .9f + R * -.3f, w); Aim(rArm, rFore, F * .9f + R * .3f, w);
                Aim(lFore, lHand, F, w); Aim(rFore, rHand, F, w);
                break;
            case Mode.Drink:  // shaker: prawa ręka do ust, głowa lekko w tył
                {
                    float t = Mathf.Clamp01((drinkUntil - Time.time) / 2.6f);   // 1 → 0
                    float lift = Mathf.Sin(Mathf.Clamp01(1f - t) * Mathf.PI) ;  // podnosi i opuszcza
                    Vector3 Fp = transform.forward, Rp = transform.right;
                    Aim(rArm, rFore, -U * (1f - .55f * lift) + Fp * (.35f + .3f * lift) + Rp * .15f, w);
                    Aim(rFore, rHand, U * (.2f + .75f * lift) + Fp * (.9f - .6f * lift) + Rp * -.35f * lift, w);
                    if (head) head.rotation = Quaternion.AngleAxis(-14f * lift * w, Rp) * head.rotation;
                    if (!shaker && rHand)
                    {
                        shaker = GameObject.CreatePrimitive(PrimitiveType.Cylinder); shaker.name = "Shaker";
                        Destroy(shaker.GetComponent<Collider>());
                        shaker.transform.SetParent(rHand, false); shaker.transform.localScale = new Vector3(.085f, .1f, .085f) / Mathf.Max(.001f, rHand.lossyScale.x) * .024f * 40f;
                        shaker.transform.localPosition = Vector3.zero;
                        var mr = shaker.GetComponent<MeshRenderer>();
                        // Jeden materiał na całą grę (audyt 31.10: nowy materiał przy każdym piciu); shader z materiału prymitywu,
                        // gdy „Standard” nie wszedł do buildu — inaczej różowy shaker.
                        if (!shakerMat)
                        {
                            var sh = Shader.Find("Standard"); if (!sh && mr.sharedMaterial) sh = mr.sharedMaterial.shader;
                            if (sh) shakerMat = new Material(sh) { color = new Color(.2f, .8f, .35f) };
                        }
                        if (shakerMat) mr.sharedMaterial = shakerMat;
                    }
                }
                break;
        }
        if (mode == Mode.Ride || mode == Mode.Ster || mode == Mode.Kierowca || mode == Mode.Hulajnoga)
        {
            // Oryginalny Mixamo rig, prawdziwe punkty na kierownicy:
            // ręce poruszają się razem ze sterem przy przechyle na falach.
            DlonNaUchwyt(lArm, lFore, lHand, leftGrip, w);
            DlonNaUchwyt(rArm, rFore, rHand, rightGrip, w);
        }
        if (mode != Mode.Drink && shaker) { Destroy(shaker); shaker = null; }
    }
}

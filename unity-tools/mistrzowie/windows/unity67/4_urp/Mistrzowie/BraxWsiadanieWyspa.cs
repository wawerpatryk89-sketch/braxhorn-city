// WSIADANIE DO JEEPA OD NOWA (właściciel 28.12.2026, 23:44–23:46: „ogólnie wsiadanie do samochodu jest zjebane”; kamery nie ruszać).
// Nagrany ruch jest zrobiony do niskiego auta: przy jeepie nogi przechodziły przez próg i wisiały pod podłogą, Brax kręcił się przy klamce w kółko, a drzwi zamykały się same.
// Teraz ciało prowadzi oś czasu: klamka → drzwi ciągnięte ręką → pierwsza noga na podłogę → chwyt za słupek i kierownicę → siada bokiem i chowa głowę → druga noga → drzwi zamknięte ręką od środka → silnik.
// Dłonie i stopy trafiają w prawdziwe miejsca auta (dwukostne IK), więc nic nie ślizga się i nie przenika. Wysiadanie to ta sama oś od końca.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BraxChampionsCar
{
    const float WsKoniec = 3.05f; float wsT = -1f, wsHs, wsZiemia, wsKostka; bool wsStopy, wsWychodzi, wsSiedzi; BraxGymPlayer wsP; Vector3 stopaL0, stopaP0, klamka, uchwyt; Quaternion rotL0, rotP0; Transform bB, bS0, bS1, bS2, bSz; readonly Transform[] bRL = new Transform[3], bRP = new Transform[3], bNL = new Transform[3], bNP = new Transform[3];
    bool WysokieAuto => WTerenie && DrzwiZawiasowe && driverSeat && name.Contains("SAFARI");
    float Bok_ => driverSeat.localPosition.x < 0f ? -1f : 1f;
    Vector3 W_(float x, float y, float z) => transform.TransformPoint(new Vector3(x * Bok_, y, z) * worldScale);

    bool KosciWs(Transform r)
    {
        Transform B(string n) => Kosc(r, n); bB = FindDriverHips(r); bS0 = B("Spine"); bS1 = B("Spine1"); bS2 = B("Spine2"); bSz = B("Neck");
        bRL[0] = B("LeftArm"); bRL[1] = B("LeftForeArm"); bRL[2] = B("LeftHand"); bRP[0] = B("RightArm"); bRP[1] = B("RightForeArm"); bRP[2] = B("RightHand"); bNL[0] = B("LeftUpLeg"); bNL[1] = B("LeftLeg"); bNL[2] = B("LeftFoot"); bNP[0] = B("RightUpLeg"); bNP[1] = B("RightLeg"); bNP[2] = B("RightFoot");
        foreach (var t in new[] { bB, bS0, bRL[0], bRL[1], bRL[2], bRP[0], bRP[1], bRP[2], bNL[0], bNL[1], bNL[2], bNP[0], bNP[1], bNP[2] }) if (!t) return false; return true;
    }

    // droga do drzwi: naokoło auta, nigdy przez nie; ostatni krok już z obrotem do klamki, bez kręcenia się w miejscu
    IEnumerator PodejdzWs(BraxGymPlayer p, Vector3 cel, Quaternion koniec)
    {
        var t = p.transform; var l = new List<Vector3>(); var s = transform.InverseTransformPoint(t.position) / worldScale; float b = Bok_; if (s.x * b < .95f)
        {
            float zk = s.z > 0f ? 2.75f : -2.75f; if (Mathf.Abs(s.z) < 2.6f) l.Add(transform.TransformPoint(new Vector3(Mathf.Sign(Mathf.Abs(s.x) < .05f ? -b : s.x) * 1.45f, 0f, zk) * worldScale)); l.Add(W_(1.45f, 0f, zk));
        }
        l.Add(cel); bool idzie = false; float limit = Time.time + 9f;
        for (int i = 0; i < l.Count; i++)
        {
            bool ost = i == l.Count - 1; while (Time.time < limit)
            {
                float dt = Time.deltaTime; var d = l[i] - t.position; d.y = 0f; float z = d.magnitude; if (z < (ost ? .02f : .25f) * worldScale) break; bool blisko = ost && z < .75f * worldScale; if (!idzie && (z > .22f * worldScale || !ost)) { idzie = true; p.clips.CrossFade("Walk", .16f, PlayMode.StopAll); if (p.clips["Walk"]) p.clips["Walk"].speed = 1.25f; }
                float v = (ost ? Mathf.Lerp(.75f, 1.95f, Mathf.InverseLerp(0f, .8f * worldScale, z)) : 2.1f) * worldScale; var n = t.position + d / Mathf.Max(z, 1e-4f) * Mathf.Min(z, v * dt); if (GruntPod(n, out float gy)) n.y = Mathf.Lerp(t.position.y, gy, 1f - Mathf.Exp(-dt * 16f)); var chce = blisko ? koniec : Quaternion.LookRotation(d); t.SetPositionAndRotation(n, Quaternion.RotateTowards(t.rotation, chce, 430f * dt)); yield return null;
            }
        }
        if (p.clips["Walk"]) p.clips["Walk"].speed = 1f; p.clips.CrossFade("Idle", .18f, PlayMode.StopAll); for (float c = 0f; c < .4f && Quaternion.Angle(t.rotation, koniec) > 1f; c += Time.deltaTime) { t.rotation = Quaternion.RotateTowards(t.rotation, koniec, 430f * Time.deltaTime); yield return null; }
    }
    static readonly Vector3 WsStoi = new Vector3(1.36f, 0f, -.60f);
    Quaternion WsObrot(float yaw) => Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.rotation * (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward), Vector3.up), Vector3.up);
    float WsYaw => -Bok_ * 74f;      // twarzą do klamki, lekko w przód auta

    void WsPrzygotuj(BraxGymPlayer p, Vector3 stoi)
    {
        wsP = p; wsStopy = false; float bylo = doorAngle; doorAngle = 0f; doorHinge.localRotation = doorRest; klamka = doorHinge.InverseTransformPoint(W_(.93f, 1.03f, -.36f)); uchwyt = doorHinge.InverseTransformPoint(W_(.80f, 1.00f, -.10f)); doorAngle = bylo; doorHinge.localRotation = doorRest * Quaternion.AngleAxis(doorAngle, doorAxis); wsZiemia = transform.InverseTransformPoint(stoi).y / worldScale;
    }
    IEnumerator WsiadzTeren(BraxGymPlayer p)
    {
        var stoi = W_(WsStoi.x, 0f, WsStoi.z); if (GruntPod(stoi, out float gy)) stoi.y = gy; yield return PodejdzWs(p, stoi, WsObrot(WsYaw));
        WsPrzygotuj(p, stoi); wsHs = Mathf.Max(.5f, (bB.position.y - p.transform.position.y) / worldScale); wsKostka = Mathf.Clamp((bNL[2].position.y - p.transform.position.y) / worldScale, .04f, .22f); wsWychodzi = false; wsSiedzi = false; wsT = 0f;
        while (wsT < WsKoniec) { wsT += Time.deltaTime * (wsT > .9f && control.y > .35f ? 1.75f : 1f); yield return null; }      // kto już trzyma gaz, wsiada szybciej
        wsT = -1f; var t = p.transform; t.SetParent(driverSeat, true); t.localRotation = Quaternion.identity; t.position += driverSeat.position - bB.position; doorAngle = 0f; doorHinge.localRotation = doorRest; BraxGlosy.Zagraj(BraxGlosy.Kop, doorHinge.position, .5f, 1.35f, 30f); yield return null; t.position += driverSeat.position - bB.position; UstawKierownice(p); transition = false; Odpal();
    }
    IEnumerator WysiadzTeren(BraxGymPlayer p, Vector3 stoi)
    {
        BraxPose.Get(p).Set(BraxPose.Mode.None, null); Zgas(); transition = true; control = Vector2.zero; speed = 0f; if (GruntPod(stoi, out float gy)) stoi.y = gy; p.transform.SetParent(null, true); WsPrzygotuj(p, stoi); if (wsHs < .4f) { wsHs = 1.0f; wsKostka = .10f; } wsWychodzi = true; wsSiedzi = true; wsT = WsKoniec;
        while (wsT > 0f) { wsT -= Time.deltaTime * 1.18f; yield return null; }
        wsT = -1f; doorAngle = 0f; doorHinge.localRotation = doorRest; BraxGlosy.Zagraj(BraxGlosy.Kop, doorHinge.position, .45f, 1.35f, 30f); p.transform.SetPositionAndRotation(stoi + Vector3.up * .03f, WsObrot(WsYaw)); p.championsCar = null; p.body.enabled = true; driver = null; transition = false;
    }

    static float Gl(float a, float b, float v) { float x = Mathf.Clamp01((v - a) / (b - a)); return x * x * (3f - 2f * x); }
    // ustawia korzeń, tułów, dłonie i stopy po policzeniu klipu
    void LateUpdate()
    {
        if (wsT < 0f || !wsP || !bB) return; float t = wsT, K = worldScale, L = Bok_; var T = wsP.transform;
        float a = Gl(0f, .40f, t), b = Gl(.42f, .98f, t), kr = Gl(.98f, 1.30f, t), c = Gl(.98f, 1.62f, t), n1 = Gl(1.18f, 1.74f, t), d = Gl(1.52f, 2.34f, t), n2 = Gl(1.84f, 2.46f, t), e = Gl(2.40f, 2.92f, t);
        // drzwi idą za ręką
        doorAngle = t < 2.36f ? -62f * b : -62f * (1f - e); doorHinge.localRotation = doorRest * Quaternion.AngleAxis(doorAngle, doorAxis);
        // klip: stoi albo siedzi, przejście w chwili, gdy biodra idą na fotel
        bool siedzi = wsWychodzi ? t > 2.25f : t > 1.56f; if (siedzi != wsSiedzi) { wsSiedzi = siedzi; string k = siedzi ? "Driving" : "Idle"; if (wsP.clips[k] != null) { wsP.clips[k].wrapMode = WrapMode.Loop; wsP.clips.CrossFade(k, .72f, PlayMode.StopAll); } }
        // biodra: od klamki w światło drzwi, potem łukiem nad progiem na fotel
        float hy = wsZiemia + wsHs; var fo = driverSeat.localPosition / K; var p0 = new Vector3(1.36f * L, hy, -.60f); var p1 = new Vector3(1.33f * L, hy - .02f, -.66f); var p2 = new Vector3(1.00f * L, hy - .035f, -.14f); var sr = new Vector3(.74f * L, Mathf.Max(fo.y, hy) + .20f, -.18f);
        var h = Vector3.Lerp(Vector3.Lerp(p0, p1, b), p2, c); h = Vector3.Lerp(Vector3.Lerp(h, sr, d), Vector3.Lerp(sr, fo, d), d);
        float yaw = Mathf.LerpAngle(Mathf.LerpAngle(WsYaw, WsYaw * .70f, c), 0f, Gl(1.56f, 2.30f, t)); T.rotation = Quaternion.Slerp(WsObrot(yaw), transform.rotation * Quaternion.Euler(0f, yaw, 0f), d); T.position += transform.TransformPoint(h * K) - bB.position;
        // tułów: pochyla się do klamki, a pod dachem chowa głowę
        float zg = 9f * a * (1f - c) + 16f * c * (1f - d) + 33f * Mathf.Sin(Mathf.PI * d), pr = -L * 7f * Mathf.Sin(Mathf.PI * d); var osB = T.right; var osP = T.forward; foreach (var q in new[] { bS0, bS1, bS2 }) if (q) q.rotation = Quaternion.AngleAxis(zg / 3f, osB) * Quaternion.AngleAxis(pr / 3f, osP) * q.rotation; if (bSz) bSz.rotation = Quaternion.AngleAxis(-zg * .42f, osB) * bSz.rotation;
        // stopy: najpierw ta bliżej tyłu auta idzie nad progiem na podłogę, druga zostaje na ziemi, aż ciężar jest na fotelu
        var A = L < 0f ? bNP : bNL; var B = L < 0f ? bNL : bNP; if (!wsStopy && (t >= .95f || wsWychodzi)) { wsStopy = true; if (wsWychodzi) { var pr0 = WsObrot(WsYaw); stopaP0 = W_(1.36f, wsZiemia + wsKostka, -.60f) + pr0 * Vector3.right * .13f * K; stopaL0 = W_(1.36f, wsZiemia + wsKostka, -.60f) - pr0 * Vector3.right * .13f * K; rotL0 = rotP0 = Quaternion.identity; } else { stopaL0 = bNL[2].position; stopaP0 = bNP[2].position; rotL0 = bNL[2].rotation; rotP0 = bNP[2].rotation; } }
        if (wsStopy)
        {
            float wn = Gl(.95f, 1.06f, t) * (1f - Gl(2.62f, 3.0f, t)); if (wsWychodzi) wn *= Gl(.02f, .30f, t); var a0 = L < 0f ? stopaP0 : stopaL0; var b0 = L < 0f ? stopaL0 : stopaP0; float pod = .645f + wsKostka; var up = Vector3.up;
            var ca = Vector3.Lerp(a0, W_(.45f, pod, .20f), n1) + up * (Mathf.Sin(Mathf.PI * n1) * .40f * K); var cb = Vector3.Lerp(Vector3.Lerp(b0, W_(1.04f, wsZiemia + wsKostka, .03f), kr) + up * (Mathf.Sin(Mathf.PI * kr) * .07f * K), W_(.56f, pod, .26f), n2) + up * (Mathf.Sin(Mathf.PI * n2) * .42f * K); var kolano = T.forward + up * .35f; var ra = A[2].rotation; var rb = B[2].rotation; Konczyna(A, ca, wn, kolano); Konczyna(B, cb, wn, kolano); if (!wsWychodzi) { A[2].rotation = Quaternion.Slerp(ra, L < 0f ? rotP0 : rotL0, wn * (1f - n1)); B[2].rotation = Quaternion.Slerp(rb, L < 0f ? rotL0 : rotP0, wn * (1f - Mathf.Max(kr * .5f, n2))); }
        }
        // dłonie: ta od strony zawiasu prowadzi drzwi, druga łapie kierownicę
        var P = L < 0f ? bRL : bRP; var D = L < 0f ? bRP : bRL; var wKl = doorHinge.TransformPoint(klamka); var wUc = doorHinge.TransformPoint(uchwyt); float w1 = a * (1f - Gl(1.00f, 1.18f, t)), w2 = Gl(1.16f, 1.46f, t) * (1f - Gl(2.02f, 2.24f, t)), w3 = Gl(2.12f, 2.38f, t) * (1f - Gl(2.78f, 2.98f, t)); var lok = -T.up * .7f - T.forward * .3f + T.right * (L < 0f ? -.6f : .6f);
        if (w1 > .01f) Konczyna(P, wKl, w1, lok); if (w2 > .01f) Konczyna(P, W_(.86f, 1.34f, .43f), w2, lok); if (w3 > .01f) Konczyna(P, wUc, w3, lok); float wk = Gl(1.22f, 1.66f, t) * (1f - Gl(2.66f, 3.0f, t)); var kol = kierownicaModelu ? kierownicaModelu.position + transform.up * .13f * K : W_(.37f, 1.18f, .30f); if (wk > .01f) Konczyna(D, kol, wk, -T.up * .7f - T.forward * .3f + T.right * (L < 0f ? .6f : -.6f));
    }
    // dwie kości i koniec w celu; zgięcie zostaje po stronie, po której jest w klipie, a gdy kończyna jest prosta, bierze podany kierunek
    static void Konczyna(Transform[] k, Vector3 cel, float w, Vector3 zgiecie)
    {
        if (w <= .001f) return; Vector3 A = k[0].position, B = k[1].position, C = k[2].position; cel = Vector3.Lerp(C, cel, w); var d = cel - A; float l1 = (B - A).magnitude, l2 = (C - B).magnitude, L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) * 1.06f, (l1 + l2) * .994f); if (d.sqrMagnitude < 1e-6f) return; d.Normalize();
        var n = Quaternion.FromToRotation(C - A, d) * (B - A - Vector3.Project(B - A, C - A)); n -= Vector3.Project(n, d); var z = zgiecie - Vector3.Project(zgiecie, d); n = Vector3.Slerp(n.sqrMagnitude > 1e-6f ? n.normalized : z.normalized, z.normalized, n.magnitude < .06f * l1 ? 1f : .55f * w); n -= Vector3.Project(n, d); if (n.sqrMagnitude < 1e-8f) return; n.Normalize(); float x = (l1 * l1 + L * L - l2 * l2) / (2f * L), y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); var B2 = A + d * x + n * y; var rc = k[2].rotation;
        k[0].rotation = Quaternion.FromToRotation(B - A, B2 - A) * k[0].rotation; k[1].rotation = Quaternion.FromToRotation(k[2].position - k[1].position, A + d * L - k[1].position) * k[1].rotation; k[2].rotation = rc;
    }
}

using UnityEngine;

// Brax: chód, bieg, skok, cios, kopnięcie. Kamera za plecami. Bez gruntu pod nogami czeka, nie spada i nie jedzie po pustce.
public sealed class R1Gracz : MonoBehaviour
{
    public CharacterController cialo; public R1Postac postac; public Camera kamera; public Vector2 ruch; public Vector3 Start0;
    public float yaw, pitch = 14; float pion, predk, akcjaDo; string akcja = ""; Vector3 cel; float ostatniObrot = -9; Vector3 bezpieczna; float nastBezp;
    const float K = 1.294f; public bool Stoi { get; private set; }

    public void Obrot(Vector2 d) { float c = R1Ustawienia.Czulosc / 100f; yaw += d.x * .16f * c; pitch = Mathf.Clamp(pitch - d.y * .12f * c, -30, 68); ostatniObrot = Time.unscaledTime; }
    public void Akcja(string a)
    {
        if (Time.time < akcjaDo) return; string k = a == "cios" ? "Jab Cross (1)_brax" : a == "kop" ? "Mma Kick (1)_brax" : "Jump_brax"; if (a == "skok") { if (!cialo.isGrounded) return; pion = 6.4f; }
        if (!postac.Ma(k)) return; akcja = a; postac.Graj("", 0); postac.Graj(k, .08f, a == "skok" ? 1.3f : 1.35f, false); akcjaDo = Time.time + (a == "skok" ? .8f : postac.Dlugosc(k) / 1.35f);
    }
    public void Przenies(Vector3 p, float y) { cialo.enabled = false; transform.position = p; transform.rotation = Quaternion.Euler(0, y, 0); yaw = y; cialo.enabled = true; pion = 0; cel = p + Vector3.up * 1.7f * K; bezpieczna = p; }

    void Update()
    {
        var m = R1Miasto.Ja; float dt = Mathf.Min(Time.deltaTime, .1f); if (m == null) return; Stoi = !m.GruntGotowy; if (Stoi) { m.predkosc = Vector3.zero; postac.Graj("Idle_brax"); return; }
        float w = Mathf.Min(1, ruch.magnitude); bool a = Time.time < akcjaDo; float celP = w < .1f || a && akcja != "skok" ? 0 : w < .7f ? Mathf.Lerp(1.2f, 2.6f, (w - .1f) / .6f) : Mathf.Lerp(2.6f, 7.2f, (w - .7f) / .3f);
        predk = Mathf.MoveTowards(predk, celP, dt * 18); var kier = Quaternion.Euler(0, yaw, 0) * new Vector3(ruch.x, 0, ruch.y);
        if (kier.sqrMagnitude > .01f && (!a || akcja == "skok")) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(kier), 1 - Mathf.Exp(-dt * 11));
        if (cialo.isGrounded && pion < 0) pion = -3; pion -= 19 * dt; var krok = (transform.forward * predk + Vector3.up * pion) * dt;
        var przed = transform.position; cialo.Move(krok); m.predkosc = (transform.position - przed) / Mathf.Max(dt, .001f);
        if (cialo.isGrounded && Time.time > nastBezp) { nastBezp = Time.time + 1; bezpieczna = transform.position; }
        if (transform.position.y < bezpieczna.y - 60) Przenies(bezpieczna + Vector3.up * .3f, transform.eulerAngles.y);
        if (!a) postac.Graj(predk > 3.4f ? "Running_brax" : predk > .15f ? "Walking_brax" : "Idle_brax", .18f, predk > 3.4f ? Mathf.Max(.8f, predk / 6.4f) : predk > .15f ? Mathf.Max(.7f, predk / 2f) : 1);
        // powrót kamery za plecy podczas marszu
        if (w > .25f && Time.unscaledTime - ostatniObrot > 1.5f) { float d = Mathf.DeltaAngle(yaw, transform.eulerAngles.y); if (Mathf.Abs(d) < 120) yaw += d * (1 - Mathf.Exp(-dt * 1.6f)); }
    }
    void LateUpdate()
    {
        if (!kamera) return; float dt = Mathf.Min(Time.deltaTime, .1f); cel = Vector3.Lerp(cel, transform.position + Vector3.up * 1.62f * K, 1 - Mathf.Exp(-dt * 14)); var q = Quaternion.Euler(pitch, yaw, 0); float od = 3.7f * K;
        if (Physics.SphereCast(cel, .22f, q * Vector3.back, out var h, od, ~(1 << 8), QueryTriggerInteraction.Ignore)) od = Mathf.Max(.5f, h.distance - .05f);
        kamera.transform.SetPositionAndRotation(cel + q * new Vector3(.35f, 0, -od), q); kamera.nearClipPlane = od < 1.2f ? .08f : .2f; if (postac && postac.Skora) postac.Skora.enabled = od > .9f;
    }
}

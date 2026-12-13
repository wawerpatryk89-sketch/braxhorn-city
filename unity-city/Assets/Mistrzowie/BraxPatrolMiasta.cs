using UnityEngine;

// Right lanes of Z935, X1130, Z330 and X400. All distances in plan metres.
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class BraxPatrolMiasta : MonoBehaviour
{
    public BraxMieszkaniec kierowca, dyzurny, medyk;
    public Transform[] kola, dalekie;
    public Transform kierownica;
    public AudioSource silnik;
    public float skala = 1f, rozstaw = 2.7f;
    const float X0 = 405f, X1 = 1125f, Z0 = 335f, Z1 = 930f, R = 10f;
    const float Luk = Mathf.PI * R * .5f;
    static readonly Vector2[] punkty = { new Vector2(X0, Z1), new Vector2(X1, Z1), new Vector2(X1, Z0), new Vector2(X0, Z0) };
    readonly RaycastHit[] trafienia = new RaycastHit[24];
    readonly Quaternion[] baza = new Quaternion[8];
    Rigidbody auto;
    BoxCollider pudlo;
    Quaternion spoczynek;
    float metry, predkosc, obrot, promien, skret, poziom;
    int bok;

    void Awake()
    {
        auto = GetComponent<Rigidbody>();
        pudlo = GetComponent<BoxCollider>();
        if (!auto || !pudlo || !kierowca || !kierownica || skala <= 0f ||
            kola == null || kola.Length != 4 || dalekie == null || dalekie.Length != 4)
        {
            enabled = false;
            return;
        }
        for (int k = 0; k < 8; k++)
            if (!Kolo(k)) { enabled = false; return; }
        poziom = auto.position.y;
        metry = auto.position.x / skala - X0 - R;
        for (int k = 0; k < 8; k++) baza[k] = Kolo(k).localRotation;
        promien = Mathf.Clamp(transform.InverseTransformPoint(kola[0].position).y / skala, .23f, .52f);
        spoczynek = kierownica.localRotation;
    }

    Transform Kolo(int k) => k < 4 ? kola[k] : dalekie[k - 4];

    float Przeszkoda(float doZakretu)
    {
        var kier = auto.rotation * Vector3.forward;
        var poczatek = auto.position + auto.rotation * (pudlo.center + Vector3.forward * (pudlo.size.z * .5f - .22f * skala));
        float odleglosc = Mathf.Min(Mathf.Max(3.5f, doZakretu + 1.5f), 16f);
        int n = Physics.BoxCastNonAlloc(poczatek, new Vector3(pudlo.size.x * .47f, pudlo.size.y * .30f, .18f * skala),
            kier, trafienia, auto.rotation, odleglosc * skala, ~0, QueryTriggerInteraction.Ignore);
        float doCelu = 100f;
        for (int i = 0; i < n; ++i)
        {
            var hit = trafienia[i];
            if (hit.rigidbody == auto || hit.collider.transform.IsChildOf(transform)) continue;
            doCelu = Mathf.Min(doCelu, hit.distance / skala);
        }
        return doCelu;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector2 a = punkty[bok], b = punkty[(bok + 1) % 4];
        float prosta = Vector2.Distance(a, b) - 2f * R;
        float doLuku = prosta - metry;
        float limit = Mathf.Min(10f, Mathf.Sqrt(16f + 6f * Mathf.Max(0f, doLuku)));
        float wolne = Przeszkoda(doLuku);
        limit = Mathf.Min(limit, Mathf.Sqrt(10f * Mathf.Max(0f, wolne - 2f)));
        predkosc = Mathf.MoveTowards(predkosc, limit, (predkosc < limit ? 2.2f : 6f) * dt);
        float ds = Mathf.Min(predkosc * dt, Mathf.Max(0f, wolne - 1.2f));
        metry += ds;
        Vector2 f = (b - a).normalized, p = new Vector2(f.y, -f.x);
        float kat = Mathf.Clamp((metry - prosta) / R, 0f, Mathf.PI * .5f);
        Vector2 gdzie = a + f * (R + Mathf.Min(metry, prosta)) + R * (f * Mathf.Sin(kat) + p * (1f - Mathf.Cos(kat)));
        Vector2 d = f * Mathf.Cos(kat) + p * Mathf.Sin(kat);
        auto.MovePosition(new Vector3(gdzie.x * skala, poziom, gdzie.y * skala));
        auto.MoveRotation(Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)));
        if (metry >= prosta + Luk) { metry -= prosta + Luk; bok = (bok + 1) % 4; }
        obrot = Mathf.Repeat(obrot + ds / promien * Mathf.Rad2Deg, 360f);
        skret = Mathf.MoveTowards(skret, kat > 0 ? Mathf.Atan(rozstaw / R) * Mathf.Rad2Deg : 0f, 85f * dt);
        var toczenie = Quaternion.AngleAxis(obrot, Vector3.right);
        var przod = Quaternion.AngleAxis(skret, Vector3.up) * toczenie;
        for (int k = 0; k < 8; k++) Kolo(k).localRotation = (k % 4 < 2 ? przod : toczenie) * baza[k];
        kierownica.localRotation = spoczynek * Quaternion.AngleAxis(-skret * 9f, Vector3.forward);
        if (silnik) silnik.pitch = .87f + predkosc * .055f;
    }
}

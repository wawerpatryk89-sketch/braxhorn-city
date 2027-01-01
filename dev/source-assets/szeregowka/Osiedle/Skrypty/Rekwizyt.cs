using UnityEngine;

namespace Osiedle
{
    /// <summary>Przedmiot z fizyką, który można podnieść i rzucić.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Rekwizyt : Interakcja
    {
        Rigidbody rb; Collider[] kol; Gracz wlasciciel; Quaternion obrot;
        public float Rozmiar { get; private set; }

        void Awake()
        {
            rb = GetComponent<Rigidbody>(); kol = GetComponentsInChildren<Collider>();
            var r = GetComponentInChildren<Renderer>(); Rozmiar = r != null ? r.bounds.extents.magnitude : 0.1f;
        }

        void Start() { rb.Sleep(); }

        public override string Podpowiedz { get { return "podnieś"; } }
        public override void Uzyj(Gracz g, RaycastHit t) { g.Podnies(this); }

        public void Zlap(Gracz g)
        {
            wlasciciel = g; obrot = Quaternion.Inverse(g.kamera.transform.rotation) * transform.rotation;
            rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate; Zderzenia(true);
        }

        void Zderzenia(bool ignoruj)
        {
            var k = wlasciciel.GetComponent<CharacterController>();
            foreach (var c in kol) Physics.IgnoreCollision(c, k, ignoruj);
        }

        public void Trzymaj(Vector3 gdzie, Quaternion r)
        {
            Vector3 v = (gdzie - rb.worldCenterOfMass) * 12f;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.ClampMagnitude(v, 9f);
#else
            rb.velocity = Vector3.ClampMagnitude(v, 9f);
#endif
            rb.angularVelocity = Vector3.zero; rb.MoveRotation(Quaternion.Slerp(rb.rotation, r * obrot, 0.25f));
        }

        public void Pusc(Vector3 predkosc)
        {
            rb.useGravity = true; Zderzenia(false); wlasciciel = null;
            rb.AddForce(predkosc, ForceMode.VelocityChange);
        }

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (v > 1.2f && Time.timeSinceLevelLoad > 2f) Dzwieki.Graj("stuk", transform.position, Mathf.Clamp01(v * 0.08f));
        }
    }
}

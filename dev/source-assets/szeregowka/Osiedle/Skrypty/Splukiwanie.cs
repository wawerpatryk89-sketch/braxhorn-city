using UnityEngine;

namespace Osiedle
{
    public class Splukiwanie : Interakcja
    {
        public Transform uklad; public Vector3 os; public float skok = 0.004f; Vector3 p0; float t;
        void Awake() { p0 = transform.position; }
        public override string Podpowiedz { get { return "spłucz"; } }
        public override void Uzyj(Gracz g, RaycastHit h) { if (t > 0f) return; t = 3.2f; Dzwieki.Graj("splukiwanie", transform.position, 0.6f); }
        void Update() { if (t <= 0f) return; t -= Time.deltaTime; transform.position = p0 + uklad.TransformDirection(os) * (t > 2.9f ? skok : 0f); }
    }
}

using UnityEngine;

namespace Osiedle
{
    /// <summary>Składany parasol: czasza zwęża się do masztu i opada.</summary>
    public class Parasol : Interakcja
    {
        Vector3 s0; Vector3 pion; float t = 1f; bool otwarty = true;
        void Awake()
        {
            s0 = transform.localScale; Vector3 u = transform.InverseTransformDirection(Vector3.up);
            pion = new Vector3(Mathf.Round(Mathf.Abs(u.x)), Mathf.Round(Mathf.Abs(u.y)), Mathf.Round(Mathf.Abs(u.z)));
        }
        public override string Podpowiedz { get { return (otwarty ? "złóż" : "rozłóż") + " parasol"; } }
        public override void Uzyj(Gracz g, RaycastHit h) { otwarty = !otwarty; Dzwieki.Graj("szuflada", transform.position, 0.5f); }
        void Update()
        {
            float c = otwarty ? 1f : 0f; if (Mathf.Approximately(t, c)) return;
            t = Mathf.MoveTowards(t, c, Time.deltaTime / 1.4f); float s = Mathf.SmoothStep(0f, 1f, t), bok = Mathf.Lerp(0.13f, 1f, s), gora = Mathf.Lerp(3.0f, 1f, s);
            transform.localScale = Vector3.Scale(s0, new Vector3(Mathf.Lerp(bok, gora, pion.x), Mathf.Lerp(bok, gora, pion.y), Mathf.Lerp(bok, gora, pion.z)));
        }
    }
}

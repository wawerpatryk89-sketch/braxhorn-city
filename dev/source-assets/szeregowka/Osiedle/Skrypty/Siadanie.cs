using UnityEngine;

namespace Osiedle
{
    /// <summary>Krzesła, sofy, łóżka i leżaki.</summary>
    public class Siadanie : Interakcja
    {
        public Transform uklad; public Vector3 przod = Vector3.forward, punkt; // w układzie modelu
        public float wysokosc = 0.48f, szerokosc; public bool lezenie; public string nazwa = "usiądź";
        public override string Podpowiedz { get { return nazwa; } }

        public override void Uzyj(Gracz g, RaycastHit t)
        {
            Vector3 f = uklad.TransformDirection(przod).normalized, p = uklad.TransformPoint(punkt), bok = Vector3.Cross(Vector3.up, f);
            float luz = Mathf.Max(0f, szerokosc * 0.5f - 0.45f);
            p += bok * Mathf.Clamp(Vector3.Dot(t.point - p, bok), -luz, luz);
            if (lezenie) p -= f * 0.62f; // głowa przy poduszce
            g.Usiadz(transform, p + Vector3.up * wysokosc, f, lezenie);
        }
    }
}

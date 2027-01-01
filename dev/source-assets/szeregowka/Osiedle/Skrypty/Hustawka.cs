using UnityEngine;

namespace Osiedle
{
    /// <summary>Huśtawka jako wahadło. Siedząc, rozbujaj się klawiszami W i S.</summary>
    public class Hustawka : Interakcja
    {
        public Transform uklad; public Vector3 os = Vector3.right; public float dlugosc = 1.69f;
        Quaternion r0; Vector3 osSwiat; float kat, omega; Gracz kto;
        void Awake() { r0 = transform.rotation; osSwiat = uklad.TransformDirection(os.normalized); }
        public override string Podpowiedz { get { return "pobujaj się"; } }

        public override void Uzyj(Gracz g, RaycastHit t)
        {
            kto = g; Vector3 przod = Vector3.Cross(osSwiat, Vector3.up);
            if (Vector3.Dot(przod, g.transform.forward) < 0f) przod = -przod;
            g.Usiadz(transform, transform.position + Vector3.down * (dlugosc - 0.02f), przod, false, this);
        }

        void Update()
        {
            if (kto != null && kto.Hustawka != this) { omega += 0.25f; kto = null; }
            float pcha = 0f;
            if (kto != null)
            {
                float w = Wejscie.Ruch.y, strona = Vector3.Dot(Vector3.Cross(osSwiat, Vector3.down), kto.transform.forward) >= 0f ? 1f : -1f;
                pcha = w * strona * 0.9f;
            }
            omega += (-9.81f / dlugosc * Mathf.Sin(kat) - omega * 0.12f + pcha) * Time.deltaTime;
            kat = Mathf.Clamp(kat + omega * Time.deltaTime, -1.1f, 1.1f);
            transform.rotation = Quaternion.AngleAxis(kat * Mathf.Rad2Deg, osSwiat) * r0;
        }
    }
}

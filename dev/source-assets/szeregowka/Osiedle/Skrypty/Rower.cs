using UnityEngine;

namespace Osiedle
{
    /// <summary>Rower do jazdy: pedałowanie, hamowanie, skręt i przechył. Trzyma się podłoża promieniami.</summary>
    public class Rower : Interakcja
    {
        public Transform uklad; public Vector3 przod = Vector3.forward, osSkretu = Vector3.up, osKorby = Vector3.right; // w układzie modelu
        public Transform kierownica, korba, koloPrzod, koloTyl; public float promien = 0.34f, skala = 1f;
        public float predkoscMax = 8.5f;
        Gracz kto; float v, skret, przechyl, obrotKol, obrotKorby, azymut; Quaternion poprawka, kier0, korba0, kp0, kt0; Collider[] kol; Vector3 osSL, osKL, osKpL, osKtL;
        readonly RaycastHit[] traf = new RaycastHit[8];

        void Awake()
        {
            Vector3 f = uklad.TransformDirection(przod); f.y = 0f; f.Normalize(); azymut = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            poprawka = Quaternion.Inverse(Quaternion.Euler(0f, azymut, 0f)) * transform.rotation;
            Vector3 w = uklad.TransformDirection(osKorby);
            osSL = transform.InverseTransformDirection(uklad.TransformDirection(osSkretu)); osKL = transform.InverseTransformDirection(w);
            osKpL = kierownica.InverseTransformDirection(w); osKtL = osKL;
            kier0 = kierownica.localRotation; korba0 = korba.localRotation; kp0 = koloPrzod.localRotation; kt0 = koloTyl.localRotation; kol = GetComponentsInChildren<Collider>();
            // oś korby ma dawać toczenie do przodu: dla kierunku f i góry jest to Cross(up, f)
            if (Vector3.Dot(w, Vector3.Cross(Vector3.up, f)) < 0f) { osKL = -osKL; osKpL = -osKpL; osKtL = -osKtL; }
        }

        public override string Podpowiedz { get { return "wsiądź na rower"; } }
        public override void Uzyj(Gracz g, RaycastHit t) { kto = g; v = 0f; foreach (var c in kol) c.enabled = false; g.transform.rotation = Quaternion.Euler(0f, azymut, 0f); g.WsiadzNaRower(this); }

        public Vector3 Zsiadz()
        {
            kto = null; v = 0f; przechyl = 0f; foreach (var c in kol) c.enabled = true;
            Ustaw(); return transform.position + Quaternion.Euler(0f, azymut, 0f) * Vector3.left * 0.75f + Vector3.up * 0.05f;
        }

        bool Ziemia(Vector3 p, out float y)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.7f, Vector3.down, traf, 2.5f, ~0, QueryTriggerInteraction.Ignore); y = float.NegativeInfinity;
            for (int i = 0; i < n; i++) if (!traf[i].collider.transform.IsChildOf(transform) && traf[i].collider.GetComponentInParent<Gracz>() == null) y = Mathf.Max(y, traf[i].point.y);
            return y > float.NegativeInfinity;
        }

        void Update()
        {
            if (kto == null) return;
            float dt = Time.deltaTime; Vector2 w = Wejscie.Ruch;
            float gaz = w.y > 0f ? 2.6f : 0f, ham = w.y < 0f ? 6f : 0.35f + v * 0.05f;
            v = Mathf.Clamp(v + (gaz - (w.y > 0f ? v * v * 0.035f : ham)) * dt, 0f, predkoscMax * (Wejscie.Bieg ? 1.25f : 1f));
            skret = Mathf.Lerp(skret, w.x * Mathf.Lerp(38f, 9f, v / predkoscMax), dt * 6f);
            float zakret = v / 1.05f * Mathf.Tan(skret * Mathf.Deg2Rad) * Mathf.Rad2Deg; azymut += zakret * dt;
            przechyl = Mathf.Lerp(przechyl, -Mathf.Atan(v * zakret * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg, dt * 5f);
            Vector3 f = Quaternion.Euler(0f, azymut, 0f) * Vector3.forward, p = transform.position, nowa = p + f * v * dt; RaycastHit h;
            if (v > 0.05f && Physics.SphereCast(p + Vector3.up * 0.75f, 0.28f, f, out h, 0.75f * skala + v * dt, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.rigidbody == null) { if (v > 2.5f) Dzwieki.Graj("stuk", h.point, 0.6f); v = 0f; nowa = p; }
            float y; if (Ziemia(nowa, out y)) { if (y - p.y < 0.28f) nowa.y = Mathf.MoveTowards(p.y, y, dt * 3.5f); else { v = 0f; nowa = p; } }
            transform.position = nowa; obrotKol += v * dt / promien * Mathf.Rad2Deg; if (w.y > 0f) obrotKorby += v * dt / promien * Mathf.Rad2Deg * 0.42f;
            Ustaw();
            kto.transform.position = nowa + Vector3.up * (1.52f * skala) - f * 0.18f; kto.transform.Rotate(0f, zakret * dt, 0f, Space.World);
        }

        void Ustaw()
        {
            transform.rotation = Quaternion.Euler(0f, azymut, przechyl) * poprawka;
            kierownica.localRotation = Quaternion.AngleAxis(skret * ZnakSkretu(), osSL) * kier0;
            koloTyl.localRotation = Quaternion.AngleAxis(obrotKol, osKtL) * kt0; koloPrzod.localRotation = Quaternion.AngleAxis(obrotKol, osKpL) * kp0; korba.localRotation = Quaternion.AngleAxis(obrotKorby, osKL) * korba0;
        }

        float ZnakSkretu() { return Vector3.Dot(transform.TransformDirection(osSL), Vector3.up) >= 0f ? 1f : -1f; }
    }
}

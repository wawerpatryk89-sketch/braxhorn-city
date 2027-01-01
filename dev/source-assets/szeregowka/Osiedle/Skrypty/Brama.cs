using System.Collections;
using UnityEngine;

namespace Osiedle
{
    /// <summary>Segmentowa brama garażowa: panele jadą po prowadnicy w górę i pod sufit.</summary>
    public class Brama : MonoBehaviour
    {
        public Transform uklad; public Transform[] panele; // od dołu do góry
        public Vector3 wGore = Vector3.up, wGlab = Vector3.forward; // w układzie modelu
        public float wysokoscPanelu = 0.57f, wysokoscToru = 2.34f, promien = 0.30f, czas = 4.5f;

        Vector3[] p0; Quaternion[] r0; float stan; Coroutine ruch; AudioSource silnik;
        public bool Otwarta { get; private set; }

        void Awake()
        {
            p0 = new Vector3[panele.Length]; r0 = new Quaternion[panele.Length];
            for (int i = 0; i < panele.Length; i++) { p0[i] = uklad.InverseTransformPoint(panele[i].position); r0[i] = Quaternion.Inverse(uklad.rotation) * panele[i].rotation; }
            silnik = Dzwieki.Petla(panele[panele.Length - 1].gameObject, "silnik", 0.5f);
        }

        void Ustaw(float s)
        {
            float zv = wysokoscToru - promien, luk = Mathf.PI * 0.5f * promien, droga = (zv + luk) * s;
            for (int i = 0; i < panele.Length; i++)
            {
                float a0 = (i + 0.5f) * wysokoscPanelu, a = a0 + droga, z, y, kat;
                if (a <= zv) { z = a; y = 0f; kat = 0f; }
                else if (a <= zv + luk) { kat = (a - zv) / promien; z = zv + promien * Mathf.Sin(kat); y = promien * (1f - Mathf.Cos(kat)); }
                else { kat = Mathf.PI * 0.5f; z = wysokoscToru; y = promien + (a - zv - luk); }
                Vector3 p = p0[i] + wGore * (z - a0) + wGlab * y;
                panele[i].position = uklad.TransformPoint(p);
                panele[i].rotation = uklad.rotation * (Quaternion.AngleAxis(kat * Mathf.Rad2Deg, Vector3.Cross(wGore, wGlab)) * r0[i]);
            }
        }

        public void Przelacz()
        {
            Otwarta = !Otwarta;
            if (ruch != null) StopCoroutine(ruch);
            ruch = StartCoroutine(Jedz());
        }

        IEnumerator Jedz()
        {
            float cel = Otwarta ? 1f : 0f; silnik.Play();
            while (!Mathf.Approximately(stan, cel)) { stan = Mathf.MoveTowards(stan, cel, Time.deltaTime / czas); Ustaw(Mathf.SmoothStep(0f, 1f, stan)); yield return null; }
            silnik.Stop(); Dzwieki.Graj("stuk", panele[0].position, 0.6f); ruch = null;
        }
    }
}

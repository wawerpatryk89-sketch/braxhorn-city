using System.Collections;
using UnityEngine;

namespace Osiedle
{
    /// <summary>Drzwi, okna, szuflady, klapy: obrót wokół zawiasu albo wysuw.</summary>
    public class Ruchomy : Interakcja
    {
        public enum Rodzaj { Zawias, Przesuw }
        public Rodzaj rodzaj;
        [Tooltip("Korzeń modelu. Oś ruchu jest podana w jego układzie.")] public Transform uklad;
        public Vector3 os = Vector3.up;
        [Tooltip("Stopnie (zawias) albo metry (przesuw)")] public float zakres = 90f;
        public float czas = 0.6f;
        public string nazwa = "drzwi";
        public string zespol;
        public string grupaSwiatla;
        public bool startOtwarte;

        Vector3 p0, osLokalna, przesuniecie; Quaternion r0; float stan; Coroutine ruch;
        public bool Otwarte { get; private set; }

        void Awake()
        {
            if (uklad == null) uklad = transform.root;
            p0 = transform.localPosition; r0 = transform.localRotation;
            Vector3 d = uklad.TransformDirection(os.normalized); Transform r = transform.parent;
            osLokalna = r != null ? r.InverseTransformDirection(d) : d;
            przesuniecie = r != null ? r.InverseTransformVector(d * zakres) : d * zakres;
        }

        void Start()
        {
            if (startOtwarte) { Otwarte = true; stan = 1f; Ustaw(1f); }
            SwiatloDrzwi();
        }

        void Ustaw(float t)
        {
            float s = t * t * (3f - 2f * t);
            if (rodzaj == Rodzaj.Zawias) transform.localRotation = Quaternion.AngleAxis(zakres * s, osLokalna) * r0;
            else transform.localPosition = p0 + przesuniecie * s;
        }

        void SwiatloDrzwi()
        {
            if (string.IsNullOrEmpty(grupaSwiatla)) return;
            var o = uklad.GetComponent<Oswietlenie>();
            if (o != null) o.Ustaw(grupaSwiatla, Otwarte);
        }

        public void Przelacz(bool dzwiek = true)
        {
            Otwarte = !Otwarte; SwiatloDrzwi();
            if (dzwiek) Dzwieki.Graj(rodzaj == Rodzaj.Zawias ? "drzwi" : "szuflada", transform.position, 0.45f);
            if (ruch != null) StopCoroutine(ruch);
            ruch = StartCoroutine(Ruszaj());
        }

        IEnumerator Ruszaj()
        {
            float cel = Otwarte ? 1f : 0f;
            while (!Mathf.Approximately(stan, cel)) { stan = Mathf.MoveTowards(stan, cel, Time.deltaTime / Mathf.Max(czas, 0.05f)); Ustaw(stan); yield return null; }
            if (!Otwarte) Dzwieki.Graj("klik", transform.position, 0.35f);
            ruch = null;
        }

        public override string Podpowiedz { get { return (Otwarte ? "zamknij " : "otwórz ") + nazwa; } }

        public override void Uzyj(Gracz g, RaycastHit t)
        {
            if (string.IsNullOrEmpty(zespol)) Przelacz();
            else Sterownik.PrzelaczZespol(uklad, zespol);
        }
    }
}

using UnityEngine;

namespace Braxhorn.Paliwa
{
    [DisallowMultipleComponent]
    public sealed class BraxWlewV3 : MonoBehaviour
    {
        public Transform klapka, gniazdo, pistolet;
        public Vector3 os = Vector3.up;
        public Quaternion zamknieta = Quaternion.identity;
        public const float Czas = .55f;
        LODGroup detale;

        public void Ustaw(float czas, float dlugosc)
        {
            if (!klapka || !isActiveAndEnabled) return;
            if (!detale)
            {
                detale = GetComponentInParent<LODGroup>();
                if (detale) detale.ForceLOD(0);
            }
            // Dwie krzywe z modelu V3. Odbicie osi przy imporcie odwraca znak kąta.
            float t = Mathf.Clamp01(Mathf.Min(czas, dlugosc - czas) / Czas);
            float kat = 104f * t * t * (3f - 2f * t);
            klapka.localRotation = Quaternion.AngleAxis(kat, os) * zamknieta;
        }

        public void Zamknij()
        {
            if (klapka) klapka.localRotation = zamknieta;
            if (detale) detale.ForceLOD(-1);
            detale = null;
        }

        void OnDisable() => Zamknij();
    }
}

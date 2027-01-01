using UnityEngine;

namespace Osiedle
{
    /// <summary>Kran albo prysznic: dźwignia włącza strumień wody i jej szum.</summary>
    public class Kran : Interakcja
    {
        public Transform uklad; public GameObject[] woda = new GameObject[0];
        public Vector3 os = Vector3.right; public float kat = 30f; public string nazwa = "wodę"; public bool prysznic;
        Quaternion r0; Vector3 osL; AudioSource szum; float stan; bool leci; Vector3[] skala;

        void Awake()
        {
            r0 = transform.localRotation; Vector3 d = uklad.TransformDirection(os.normalized);
            osL = transform.parent != null ? transform.parent.InverseTransformDirection(d) : d;
            skala = new Vector3[woda.Length];
            for (int i = 0; i < woda.Length; i++) { skala[i] = woda[i].transform.localScale; if (!prysznic) woda[i].SetActive(false); }
            szum = Dzwieki.Petla(gameObject, prysznic ? "prysznic" : "woda", prysznic ? 0.55f : 0.4f);
        }

        public override string Podpowiedz { get { return (leci ? "zakręć " : "odkręć ") + nazwa; } }

        public override void Uzyj(Gracz g, RaycastHit t)
        {
            leci = !leci;
            foreach (var w in woda)
            {
                if (!prysznic) { w.SetActive(leci); continue; }
                var ps = w.GetComponentInChildren<ParticleSystem>();
                if (ps != null) { if (leci) ps.Play(); else ps.Stop(); }
            }
            if (leci) szum.Play(); else szum.Stop();
        }

        void Update()
        {
            float cel = leci ? 1f : 0f;
            if (!Mathf.Approximately(stan, cel)) { stan = Mathf.MoveTowards(stan, cel, Time.deltaTime * 5f); transform.localRotation = Quaternion.AngleAxis(kat * stan, osL) * r0; }
            if (leci && !prysznic) for (int i = 0; i < woda.Length; i++) woda[i].transform.localScale = skala[i] * (1f + 0.025f * Mathf.Sin(Time.time * 47f + i));
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using Elektrocieplownia;

namespace Kopalnia
{
    public enum EtapKursu { DoKopalni, PodSilosem, NaWage, Wazenie, DoElektrowni, WElektrowni, Przerwa }

    /// <summary>
    /// Kierowca automatyczny: kopalnia, silos, waga, droga przez las i miasto, wysyp w elektrowni, powrót. Trasę między zakładami wyznaczają punkty na drodze.
    /// Bez elektrowni auto wyjeżdża z kopalni, znika na końcu trasy i po przerwie wraca puste.
    /// </summary>
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(CoalTruck))]
    public class KursWegla : MonoBehaviour
    {
        public CoalTruck truck; public Transform kopalnia, elektrownia; public KopalniaSilos silos;
        [Tooltip("Punkty na prawym pasie drogi od bramy kopalni do bramy elektrowni, co 20-60 m i na każdym zakręcie. Bez punktów w samej kopalni i elektrowni.")] public Transform[] drogaTam = new Transform[0];
        [Tooltip("Punkty na prawym pasie od elektrowni do kopalni. Puste: te same co tam, w odwrotnej kolejności, przesunięte na drugi pas.")] public Transform[] drogaPowrot = new Transform[0];
        public float szerokoscPasa = 3.5f, predkosc = 13f, predkoscNaPlacu = 4.2f, promien = 12f, przerwa = 20f; public LayerMask podloze = ~0;

        public EtapKursu Etap { get; private set; } = EtapKursu.DoKopalni;
        // Tor przedniej osi na placu kopalni, w jej układzie: wjazd zachodnią bramą, silos, wschodni bok, wyjazd wschodnią bramą, pas wyjazdowy.
        static readonly float[] Wjazd = { -30.5f, -78f, -30.5f, 22f, 5.5f, 22f }, NaWage_ = { 5.5f, 22f, 26f, 22f, 26f, -23.85f }, Wyjazd = { 26f, -23.85f, 26f, -54f, -34f, -54f, -34f, -78f };
        TruckPath tor; float s, v, czekaj, steer; float[] kola = new float[4]; float tyl; bool widoczna = true; readonly RaycastHit[] rays = new RaycastHit[16]; readonly List<float> p = new List<float>(); TruckDriver kierowca; float K { get { return transform.lossyScale.y; } }

        void Awake() { if (!truck) truck = GetComponent<CoalTruck>(); kierowca = GetComponent<TruckDriver>(); truck.autoRun = false; }

        void Start() { if (elektrownia) truck.plant = elektrownia; truck.pauseBetweenRuns = 1e9f; truck.silnik = true; truck.Oproznij(); Reset(); Ruszaj(EtapKursu.DoKopalni); }
        void Reset() { for (int i = 0; i < 4; i++) kola[i] = transform.position.y; tyl = transform.position.y; }

        Vector3 Os { get { float y = truck.Kierunek * Mathf.Deg2Rad; return transform.position + new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y)) * (TruckMotion.Wheelbase * K); } }
        void Dodaj(Vector3 w) { float x = w.x / K, z = w.z / K; int n = p.Count; if (n >= 2 && Mathf.Abs(p[n - 2] - x) + Mathf.Abs(p[n - 1] - z) < .5f) return; p.Add(x); p.Add(z); }
        void Plac(float[] q, int od) { for (int i = od; i < q.Length; i += 2) Dodaj(kopalnia.TransformPoint(new Vector3(q[i], 0, q[i + 1]))); }
        /// <summary>Auto stoi już na pasie wjazdowym, za początkiem drogi kopalni.</summary>
        bool NaPasie() { Vector3 q = kopalnia.InverseTransformPoint(Os); return p.Count <= 4 && Mathf.Abs(q.x + 30.5f) < 5f && q.z > -84f && q.z < 0f; }
        void Start_(bool prosto) { p.Clear(); Vector3 o = Os; Dodaj(o); if (prosto) { float y = truck.Kierunek * Mathf.Deg2Rad; Dodaj(o + new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y)) * (6f * K)); } }
        void Droga(Transform[] a, bool odwrotnie)
        {
            int n = a.Length; for (int i = 0; i < n; i++)
            {
                int j = odwrotnie ? n - 1 - i : i; if (!a[j]) continue; Vector3 w = a[j].position;
                if (odwrotnie) { Vector3 b = a[Mathf.Max(0, j - 1)].position, c = a[Mathf.Min(n - 1, j + 1)].position, d = c - b; d.y = 0; w += Vector3.Cross(Vector3.up, d.normalized) * (-szerokoscPasa * K); }
                Dodaj(w);
            }
        }

        void Ruszaj(EtapKursu e)
        {
            Etap = e; s = 0f; v = 0f;
            switch (e)
            {
                case EtapKursu.DoKopalni: Start_(true); if (drogaPowrot.Length > 0) Droga(drogaPowrot, false); else Droga(drogaTam, true); Plac(Wjazd, NaPasie() ? 2 : 0); break;
                case EtapKursu.NaWage: Start_(false); Plac(NaWage_, 2); break;
                case EtapKursu.DoElektrowni:
                    Start_(false); Plac(Wyjazd, 2); Droga(drogaTam, false);
                    if (elektrownia) { Vector3 a, b; float ka, kb; truck.PunktyZakladu(out a, out ka, out b, out kb); Vector3 f = Quaternion.Euler(0, ka, 0) * Vector3.forward; Dodaj(a - f * (34f * K)); Dodaj(a + f * (TruckMotion.Wheelbase * K)); }
                    break;
            }
            tor = TruckPath.Build(p.ToArray(), promien, TruckMotion.Wheelbase, TruckMotion.Kingpin, TruckMotion.TrailerBase, predkosc, .9f, 1f);
        }

        void Update()
        {
            if (!kopalnia || (kierowca && kierowca.Jedzie)) return; float dt = Mathf.Min(Time.deltaTime, .05f); czekaj -= dt;
            switch (Etap)
            {
                case EtapKursu.DoKopalni: if (Jedz(dt)) { Etap = EtapKursu.PodSilosem; czekaj = 4f; } break;
                case EtapKursu.PodSilosem: Stoj(); if (czekaj <= 0f && truck.Load >= .995f && (!silos || silos.Zasuwa <= .02f)) Ruszaj(EtapKursu.NaWage); break;
                case EtapKursu.NaWage: if (Jedz(dt)) { Etap = EtapKursu.Wazenie; czekaj = 8f; } break;
                case EtapKursu.Wazenie: Stoj(); if ((silos && silos.Wolno) || czekaj <= 0f) Ruszaj(EtapKursu.DoElektrowni); break;
                case EtapKursu.DoElektrowni: if (!Jedz(dt)) break; if (elektrownia) { Etap = EtapKursu.WElektrowni; truck.StartRunZLadunkiem(); } else { Etap = EtapKursu.Przerwa; czekaj = przerwa; Pokaz(false); } break;
                case EtapKursu.WElektrowni: if (truck.State == TruckState.PozaTerenem) { truck.Przejmij(); truck.silnik = true; Reset(); Ruszaj(EtapKursu.DoKopalni); } break;
                case EtapKursu.Przerwa: if (czekaj <= 0f) { Wjedz(); } break;
            }
        }

        /// <summary>Kurs bez elektrowni: auto pojawia się z powrotem na końcu drogi, puste i przodem do kopalni.</summary>
        void Wjedz()
        {
            Transform t = drogaTam.Length > 0 ? drogaTam[drogaTam.Length - 1] : null; Vector3 w = t ? t.position : kopalnia.TransformPoint(new Vector3(-30.5f, 0, -78f - 20f)); Vector3 cel = drogaTam.Length > 1 ? drogaTam[drogaTam.Length - 2].position : kopalnia.TransformPoint(new Vector3(-30.5f, 0, -60f)), d = cel - w; d.y = 0; if (t) w += Vector3.Cross(Vector3.up, d.normalized) * (szerokoscPasa * K);
            truck.Oproznij(); truck.Przestaw(w, Quaternion.LookRotation(d).eulerAngles.y); Pokaz(true); Reset(); Ruszaj(EtapKursu.DoKopalni);
        }
        void Pokaz(bool on) { if (widoczna == on) return; widoczna = on; foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = on; truck.silnik = on; }

        void Stoj() { v = 0f; truck.Hamuje = true; Ustaw(tor.At(tor.Length)); }

        bool Jedz(float dt)
        {
            TruckPath.Pose a = tor.At(s); float chce = a.speed; Vector3 m = kopalnia.InverseTransformPoint(transform.position); if (m.x > -60f && m.x < 70f && m.z > -80f && m.z < 45f) chce = Mathf.Min(chce, predkoscNaPlacu); bool stop = truck.stopForPlayer && truck.Przeszkoda(1); if (stop) chce = 0f;
            float byla = v; v = Mathf.MoveTowards(v, chce, (chce < v ? (stop ? 5f : 1.6f) : .8f) * dt); if (!stop && v < .15f) v = .15f; truck.Hamuje = v < byla - .2f * dt; s = Mathf.Min(s + v * dt, tor.Length); Ustaw(tor.At(s)); return s >= tor.Length - .02f;
        }

        void Ustaw(TruckPath.Pose a)
        {
            float k = K, dt = Time.deltaTime; Vector3 at = new Vector3(a.x * k, 0, a.z * k); Quaternion head = Quaternion.Euler(0, a.yaw * Mathf.Rad2Deg, 0), back = Quaternion.Euler(0, truck.KierunekNaczepy, 0); steer = Mathf.Lerp(steer, a.steer, 1f - Mathf.Exp(-8f * dt));
            for (int i = 0; i < 4; i++) { float y = Podloze(at + head * new Vector3((i & 1) == 0 ? -1.05f : 1.05f, 0, i < 2 ? 0f : TruckMotion.Wheelbase) * k, kola[i]); kola[i] = Mathf.Lerp(kola[i], y, 1f - Mathf.Exp(-28f * dt)); }
            float rear = (kola[0] + kola[1]) * .5f, front = (kola[2] + kola[3]) * .5f, roll = (kola[0] - kola[1] + kola[2] - kola[3]) * .5f; at.y = rear; var tilt = Quaternion.Euler(-Mathf.Atan2(front - rear, TruckMotion.Wheelbase * k) * Mathf.Rad2Deg, 0, -Mathf.Atan2(roll, 2.1f * k) * Mathf.Rad2Deg);
            Vector3 pin = at + head * Vector3.forward * (TruckMotion.Kingpin * k), axle = pin - back * Vector3.forward * (TruckMotion.TrailerBase * k); tyl = Mathf.Lerp(tyl, Podloze(axle, tyl), 1f - Mathf.Exp(-28f * dt)); truck.Prowadz(at, a.yaw * Mathf.Rad2Deg, steer * Mathf.Rad2Deg, tilt, -Mathf.Atan2(pin.y - tyl, TruckMotion.TrailerBase * k) * Mathf.Rad2Deg);
        }

        float Podloze(Vector3 w, float poziom)
        {
            float k = K, best = float.NegativeInfinity; int n = Physics.RaycastNonAlloc(new Vector3(w.x, poziom + 1.3f * k, w.z), Vector3.down, rays, 40f * k, podloze, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var h = rays[i]; if (!h.collider || h.normal.y < .5f || h.collider.transform.IsChildOf(transform) || h.collider is CharacterController || (h.rigidbody && !h.rigidbody.isKinematic)) continue; if (h.point.y > best) best = h.point.y; } return float.IsNegativeInfinity(best) ? poziom : best;
        }

        void OnDrawGizmosSelected()
        {
            if (!kopalnia) return; Gizmos.color = new Color(1f, .6f, .1f); foreach (var q in new[] { Wjazd, NaWage_, Wyjazd }) for (int i = 2; i < q.Length; i += 2) Gizmos.DrawLine(kopalnia.TransformPoint(new Vector3(q[i - 2], .3f, q[i - 1])), kopalnia.TransformPoint(new Vector3(q[i], .3f, q[i + 1])));
            Gizmos.color = Color.cyan; for (int i = 1; i < drogaTam.Length; i++) if (drogaTam[i] && drogaTam[i - 1]) Gizmos.DrawLine(drogaTam[i - 1].position, drogaTam[i].position); Gizmos.color = Color.green; for (int i = 1; i < drogaPowrot.Length; i++) if (drogaPowrot[i] && drogaPowrot[i - 1]) Gizmos.DrawLine(drogaPowrot[i - 1].position, drogaPowrot[i].position);
        }
    }
}

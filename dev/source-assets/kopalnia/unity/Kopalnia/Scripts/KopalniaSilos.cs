using System;
using UnityEngine;
using UnityEngine.Events;
using Elektrocieplownia;

namespace Kopalnia
{
    /// <summary>Silos i waga. Ciężarówka staje pod wylotem, zasuwa się otwiera i węgiel leci do naczepy. Waga przy wyjeździe podaje masę i zmienia światło.</summary>
    public class KopalniaSilos : MonoBehaviour
    {
        public Transform wylot; public Transform[] szczeki = new Transform[0]; public SypkiWegiel strumien; public SteamPlume pyl; [Tooltip("Zasuwa otwiera się sama, gdy pod silosem stoi auto. Wyłącz, a otworzy ją dopiero wywołanie Przelacz(), np. z misji.")] public bool samo = true;
        public float sekundNaNaczepe = 24f, tolerancjaBok = .8f, tolerancjaWzdluz = 3.3f, katSzczek = 48f; public AudioSource sypanie, zdarzenia; public AudioClip zasuwa;
        [Header("Waga")] public Transform waga; public float masaPustej = 14.6f; public Material czerwone, zielone; public Light swiatloCzerwone, swiatloZielone; public bool podpowiedzi = true;
        public UnityEvent onZaladowana = new UnityEvent(), onZwazona = new UnityEvent(); public event Action<CoalTruck, float> Zwazona;

        /// <summary>Auto, które stoi teraz dokładnie pod wylotem.</summary>
        public CoalTruck PodSilosem { get; private set; } public float Zasuwa { get; private set; } public float Masa { get; private set; } public float Wywieziono { get; private set; }
        /// <summary>Czy przy wadze pali się zielone.</summary>
        public bool Wolno { get { return zwazone != null; } }
        bool otworz, reczne; float stoi, wazenie; CoalTruck zwazone; string napis; Material mc, mz; static readonly int Emisja = Shader.PropertyToID("_EmissionColor"); float K { get { return transform.lossyScale.y; } }

        void Start()
        {
            mc = Wlasny(czerwone); mz = Wlasny(zielone); if (sypanie) { sypanie.loop = true; sypanie.volume = 0f; sypanie.Play(); } Swiatla();
        }
        Material Wlasny(Material m) { if (!m) return null; var c = new Material(m); foreach (var r in GetComponentsInChildren<Renderer>(true)) { var a = r.sharedMaterials; bool hit = false; for (int i = 0; i < a.Length; i++) if (a[i] == m) { a[i] = c; hit = true; } if (hit) r.sharedMaterials = a; } return c; }
        void OnDestroy() { if (mc) Destroy(mc); if (mz) Destroy(mz); }

        /// <summary>Otwiera albo zamyka zasuwę ręcznie. Ważne do odjazdu auta.</summary>
        public void Przelacz() { reczne = true; otworz = !otworz; }

        bool Pod(CoalTruck t) { Vector3 q = transform.InverseTransformPoint(t.SrodekWanny) - wylot.localPosition; return Mathf.Abs(q.z) < tolerancjaBok && Mathf.Abs(q.x) < tolerancjaWzdluz && Mathf.Abs(q.y) < 5f; }

        void Update()
        {
            if (!wylot) return; float dt = Mathf.Min(Time.deltaTime, .05f); var kop = KopalniaWegla.Instance; napis = null; CoalTruck tu = null; foreach (var t in CoalTruck.Wszystkie) if (t && t.State != TruckState.PozaTerenem && Pod(t)) tu = t;
            if (tu != PodSilosem) { PodSilosem = tu; stoi = 0f; otworz = reczne = false; } bool gotowe = tu && Mathf.Abs(tu.Speed) < .15f && tu.Lift < 1f; stoi = gotowe ? stoi + dt : 0f; bool gracz = tu && Kieruje(tu);
            if (!gotowe || (tu && tu.Load >= 1f) || (kop && (kop.Silos <= .01f || !kop.prad))) { if (otworz && tu && tu.Load >= 1f) onZaladowana.Invoke(); otworz = false; if (!gotowe) reczne = false; }
            else if (samo && !reczne && stoi > 1.2f) otworz = true;
            float bylo = Zasuwa; Zasuwa = Mathf.MoveTowards(Zasuwa, otworz ? 1f : 0f, dt * 1.1f); if (zdarzenia && ((bylo <= 0f && Zasuwa > 0f) || (bylo >= 1f && Zasuwa < 1f))) zdarzenia.PlayOneShot(zasuwa, .9f);
            float flow = Mathf.Clamp01((Zasuwa - .25f) / .5f); if (tu && flow > 0f && kop) { float chce = Mathf.Min(1f - tu.Load, flow * dt / sekundNaNaczepe); tu.Dosyp(kop.WydajNaNaczepe(chce)); if (kop.Silos <= 0f || chce <= 0f) flow = 0f; } else flow = 0f;
            for (int i = 0; i < szczeki.Length; i++) if (szczeki[i]) szczeki[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? 1f : -1f) * katSzczek * Zasuwa);
            if (strumien) { strumien.ile = flow; if (tu) strumien.glebokosc = Mathf.Max(.6f, wylot.localPosition.y - 1.75f - 1.35f * tu.Load); } if (pyl) pyl.SetOutput(flow * .8f); if (sypanie) sypanie.volume = Mathf.MoveTowards(sypanie.volume, flow * .9f, dt * 2.5f);
            if (gracz)
            {
                if (tu.Load >= 1f) napis = "Naczepa pełna. Jedź na wagę przy wyjeździe"; else if (tu.Lift >= 1f) napis = "Opuść wannę"; else if (kop && kop.Silos <= .01f) napis = "Silos pusty. Poczekaj, taśma dowozi węgiel"; else if (kop && !kop.prad) napis = "Brak prądu w kopalni";
                else napis = flow > 0f ? "Załadunek " + Mathf.RoundToInt(tu.Load * 100f) + "%, w silosie " + Mathf.RoundToInt(kop ? kop.Silos : 0f) + " t" : Mathf.Abs(tu.Speed) > .15f ? "Zatrzymaj auto pod wylotem" : "Zasuwa się otwiera";
            }
            Wazenie(dt, kop);
        }
        static bool Kieruje(CoalTruck t) { var d = t.GetComponent<TruckDriver>(); return (d && d.Jedzie) || t.sterowaneZZewnatrz; }

        void Wazenie(float dt, KopalniaWegla kop)
        {
            if (!waga) return; CoalTruck na = null; foreach (var t in CoalTruck.Wszystkie) { if (!t || t.State == TruckState.PozaTerenem) continue; Vector3 q = transform.InverseTransformPoint(t.SrodekWanny) - waga.localPosition; if (Mathf.Abs(q.x) < 1.6f && Mathf.Abs(q.z) < 5f && Mathf.Abs(q.y) < 6f) na = t; }
            if (!na) { if (zwazone) { zwazone = null; Swiatla(); } wazenie = 0f; return; }
            if (zwazone == na) { if (Kieruje(na)) napis = "Masa " + Masa.ToString("0.0") + " t, węgla " + (Masa - masaPustej).ToString("0.0") + " t. Zielone, możesz jechać"; return; }
            wazenie = Mathf.Abs(na.Speed) < .15f ? wazenie + dt : 0f; if (Kieruje(na)) napis = wazenie > 0f ? "Ważenie" : "Zatrzymaj się na wadze"; if (wazenie < 2.2f) return;
            zwazone = na; float wegiel = na.Load * (kop ? kop.tonNaNaczepe : 25f); Masa = masaPustej + wegiel; Wywieziono += wegiel; Swiatla(); onZwazona.Invoke(); var z = Zwazona; if (z != null) z(na, wegiel);
        }

        void Swiatla()
        {
            bool z = zwazone; if (mc) mc.SetColor(Emisja, new Color(1f, .05f, .03f) * (z ? .02f : 6f)); if (mz) mz.SetColor(Emisja, new Color(.06f, 1f, .28f) * (z ? 6f : .02f)); if (swiatloCzerwone) swiatloCzerwone.enabled = !z; if (swiatloZielone) swiatloZielone.enabled = z;
        }
        void OnGUI() { if (podpowiedzi) Uzycie.Pokaz(napis); }
    }
}

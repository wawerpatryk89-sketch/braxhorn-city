using System;
using UnityEngine;
using Elektrocieplownia;

namespace Kopalnia
{
    /// <summary>
    /// Serce kopalni: kolejka wozi urobek z przodka do wysypu, przenośnik zgrzebłowy i taśma podnoszą go do silosu, silos ładuje ciężarówkę.
    /// Wszystko jest powiązane: pełny silos zatrzymuje taśmę, pełny zasyp kolejkę, brak prądu całość.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class KopalniaWegla : MonoBehaviour
    {
        public static KopalniaWegla Instance { get; private set; }

        [Header("Zasilanie i zapas")]
        public bool prad = true; [Tooltip("Ile ton leży w silosie na początku. Naczepa bierze około 25 t.")] public float zapasNaStart = 62f; public float pojemnoscSilosu = 90f, tonNaNaczepe = 25f, tonNaWozek = 1.2f;
        [Tooltip("Przyspieszenie wydobycia dla rozgrywki: 1 = jak w naturze, około 110 t na godzinę.")][Range(1, 10)] public float tempo = 1f;

        [Header("Kolejka")]
        public Transform lok; public Transform[] lokOsie = new Transform[0], wozki = new Transform[0], wozkiOsie = new Transform[0], wanny = new Transform[0], wegielWozkow = new Transform[0];
        public float torX = 111.55f, torY = -14.835f, przodekZ = 55.6f, wysypZ = 21.8f; public Light[] reflektoryLok = new Light[0];

        [Header("Taśma i zasyp")]
        public Renderer[] tasma = new Renderer[0]; public Transform tasmaWegiel; public float powtorzenieTasmy = 2f, powtorzenieWegla = 1.8f; public Vector3 kierunekTasmy = new Vector3(-.9659f, .2588f, 0f);
        public Transform[] listwy = new Transform[0]; public GameObject[] listwyWegiel = new GameObject[0]; public Transform kupka; public float[] zgrzeblo = new float[0]; public float podzialka = .5f;

        [Header("Wentylator i strumienie węgla")]
        public Transform wirnik; public float obrotyWentylatora = 14f; public SypkiWegiel strumienZaladunek, strumienWysyp, strumienTasma, strumienSilosGora; public SteamPlume pylZaladunek, pylWysyp, pylTasma;

        [Header("Dźwięk")]
        public AudioSource aKolejka; public AudioSource aZdarzenia, aTasma, aTasmaGora, aWentylator, aSypanie, aMlot; public AudioClip wozekWysyp, wozekZaladunek, szarpniecie, dzwonek, mlot, wentylatorStop;

        public Kolejka Pociag { get; private set; } public TorWegla Tor { get; private set; }
        /// <summary>Ile ton leży teraz w silosie.</summary>
        public float Silos { get { return Tor != null ? Tor.Silos : 0f; } }
        /// <summary>Ile ton wydobyto od początku gry.</summary>
        public float Wydobyto { get { return Tor != null ? Tor.Suma : 0f; } }

        Lamana droga; MaterialPropertyBlock blok; Vector3 wegielStart; Vector3[] kupkaSkala = new Vector3[1]; float wir, obrot, mlotCzeka = 4f, ostatniaV; readonly Collider[] hits = new Collider[16]; bool wolnyTor = true; float sprawdz;
        static readonly int BaseST = Shader.PropertyToID("_BaseMap_ST"), MainST = Shader.PropertyToID("_MainTex_ST");

        void OnEnable() { Instance = this; }
        void OnDisable() { if (Instance == this) Instance = null; }

        void Awake()
        {
            Pociag = new Kolejka(wozki.Length) { przodekY = przodekZ, wysypY = wysypZ, tonNaWozek = tonNaWozek }; Pociag.Y = Pociag.Cel(przodekZ, 0); Pociag.Zmiana += NaZmiane;
            Tor = new TorWegla { silosMax = pojemnoscSilosu, Silos = Mathf.Min(zapasNaStart, pojemnoscSilosu), Zasyp = 2.4f }; if (zgrzeblo.Length >= 6) droga = new Lamana(zgrzeblo);
            blok = new MaterialPropertyBlock(); if (tasmaWegiel) wegielStart = tasmaWegiel.localPosition; if (kupka) kupkaSkala[0] = kupka.localScale;
        }

        void Start() { foreach (var a in new[] { aKolejka, aTasma, aTasmaGora, aWentylator, aSypanie }) if (a) { a.loop = true; a.volume = 0f; a.Play(); if (a.clip) a.time = UnityEngine.Random.value * a.clip.length * .9f; } Uloz(0f); }

        void NaZmiane(EtapKolejki e, int i)
        {
            if (e == EtapKolejki.DoWysypu || e == EtapKolejki.DoPrzodka) { Zagraj(dzwonek, .8f); }
            else Zagraj(szarpniecie, .35f);
        }
        void Zagraj(AudioClip c, float v) { if (aZdarzenia && c) aZdarzenia.PlayOneShot(c, v); }

        /// <summary>Wyłącza albo włącza prąd w kopalni: stają taśma, kolejka, wyciąg i wentylator, gasną lampy.</summary>
        public void UstawPrad(bool on) { if (prad && !on && aWentylator && wentylatorStop) AudioSource.PlayClipAtPoint(wentylatorStop, aWentylator.transform.position, .8f); prad = on; }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if ((sprawdz -= dt) <= 0f) { sprawdz = .2f; wolnyTor = Wolno(); }
            int n = Mathf.Max(1, Mathf.RoundToInt(tempo)); bool ladowal = Pociag.Laduje; float sypie = 0f;
            for (int i = 0; i < n; i++) { Pociag.Krok(dt, Tor.zasypMax - Tor.Zasyp, prad, wolnyTor); sypie = Mathf.Max(sypie, Pociag.Wysypuje); Tor.Krok(dt, Pociag.Wysypuje, prad); }
            if (Pociag.Laduje && !ladowal) Zagraj(wozekZaladunek, .7f); if (sypie > 0f && !sypal) Zagraj(wozekWysyp, .9f); sypal = sypie > 0f;
            Uloz(dt); Dzwieki(dt);
            float flow = Tor.Bieg;
            if (strumienZaladunek) strumienZaladunek.ile = Pociag.Laduje ? 1f : 0f; if (strumienWysyp) strumienWysyp.ile = Mathf.Clamp01(sypie / (tonNaWozek * .4f)); if (strumienTasma) strumienTasma.ile = flow; if (strumienSilosGora) strumienSilosGora.ile = flow;
            if (pylZaladunek) pylZaladunek.SetOutput(Pociag.Laduje ? .7f : 0f); if (pylWysyp) pylWysyp.SetOutput(strumienWysyp ? strumienWysyp.ile : 0f); if (pylTasma) pylTasma.SetOutput(flow * .25f);
        }
        bool sypal;

        /// <summary>Kolejka staje, gdy przed nią na torze stoi gracz albo inny ruchomy obiekt.</summary>
        bool Wolno()
        {
            float k = transform.lossyScale.y, v = Pociag.V; if (Mathf.Abs(v) < .01f) v = Pociag.Etap == EtapKolejki.DoPrzodka ? 1f : Pociag.Etap == EtapKolejki.DoWysypu ? -1f : 0f; if (v == 0f) return true;
            float przod = v < 0f ? Pociag.Y - 1.5f : Pociag.WozekY(wozki.Length - 1) + 1f, zasieg = (wolnyTor ? 1.2f : 2.6f) + Mathf.Abs(Pociag.V) * 1.6f, z = przod + Mathf.Sign(v) * zasieg * .5f;
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(new Vector3(torX, torY + 1f, z)), new Vector3(.62f, .8f, zasieg * .5f) * k, hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var h = hits[i]; if (!h || (lok && h.transform.IsChildOf(lok.parent))) continue; if (h is CharacterController || (h.attachedRigidbody && !h.transform.IsChildOf(transform))) { if (wolnyTor) Zagraj(dzwonek, 1f); return false; } }
            return true;
        }

        void Uloz(float dt)
        {
            var p = Pociag; float a = -p.Y * Mathf.Rad2Deg;      // jazda na południe (Y maleje) to dla lokomotywy jazda do przodu
            if (lok) lok.localPosition = new Vector3(torX, torY, p.Y); for (int i = 0; i < lokOsie.Length; i++) if (lokOsie[i]) lokOsie[i].localRotation = Quaternion.Euler(a / .22f % 360f, 0, 0);
            for (int i = 0; i < wozki.Length; i++) if (wozki[i]) wozki[i].localPosition = new Vector3(torX, torY, p.WozekY(i)); for (int i = 0; i < wozkiOsie.Length; i++) if (wozkiOsie[i]) wozkiOsie[i].localRotation = Quaternion.Euler(a / .165f % 360f, 0, 0);
            for (int i = 0; i < wanny.Length; i++)
            {
                if (wanny[i]) wanny[i].localRotation = Quaternion.Euler(0, 0, -p.Przechyl[i]); if (i >= wegielWozkow.Length || !wegielWozkow[i]) continue;
                float l = p.Ladunek[i]; wegielWozkow[i].gameObject.SetActive(l > .03f); float w = Mathf.Lerp(.72f, 1f, l); wegielWozkow[i].localPosition = new Vector3(-.33f * (1f - w), -(1f - l) * .46f, 0); wegielWozkow[i].localScale = new Vector3(w, Mathf.Lerp(.6f, 1f, l), Mathf.Lerp(.9f, 1f, l));
            }
            float s = Tor.DrogaTasmy; var st = new Vector4(1f, 1f, 0f, Mathf.Repeat(s / powtorzenieTasmy, 1f)); blok.SetVector(BaseST, st); blok.SetVector(MainST, st); foreach (var r in tasma) if (r) r.SetPropertyBlock(blok);
            if (tasmaWegiel) tasmaWegiel.localPosition = wegielStart + kierunekTasmy * Mathf.Repeat(s, powtorzenieWegla);
            if (droga != null) for (int i = 0; i < listwy.Length; i++)
            {
                if (!listwy[i]) continue; float L = podzialka * listwy.Length, q = Mathf.Repeat(Tor.DrogaZgrzebla + i * podzialka, L); float x, y, z, dx, dy, dz; droga.W(Mathf.Min(q, droga.Dlugosc), out x, out y, out z, out dx, out dy, out dz);
                listwy[i].localPosition = new Vector3(x, y, z); listwy[i].localRotation = Quaternion.LookRotation(new Vector3(dx, dy, dz), Vector3.up); if (i < listwyWegiel.Length && listwyWegiel[i]) { bool on = Tor.Zasyp > .03f || q > 1.4f; if (listwyWegiel[i].activeSelf != on) listwyWegiel[i].SetActive(on); }
            }
            if (kupka) { float h = Mathf.Pow(Mathf.Clamp01(Tor.Zasyp / Tor.zasypMax), .6f); kupka.gameObject.SetActive(h > .05f); kupka.localScale = Vector3.Scale(kupkaSkala[0], new Vector3(Mathf.Lerp(.7f, 1f, h), Mathf.Max(.05f, h), Mathf.Lerp(.6f, 1f, h))); }
            wir = Mathf.MoveTowards(wir, prad ? 1f : 0f, dt * (prad ? .25f : .12f)); obrot = Mathf.Repeat(obrot + wir * obrotyWentylatora * 360f * .25f * dt, 360f); if (wirnik) wirnik.localRotation = Quaternion.Euler(0, 0, obrot);
        }

        void Dzwieki(float dt)
        {
            float v = Mathf.Abs(Pociag.V) / Pociag.predkosc, b = Tor.Bieg; Glosno(aKolejka, Mathf.Clamp01(v * 1.2f) * .9f, .75f + .3f * v, dt); Glosno(aTasma, b * .75f, .8f + .2f * b, dt); Glosno(aTasmaGora, b * .6f, .8f + .2f * b, dt); Glosno(aWentylator, wir * .8f, .5f + .5f * wir, dt); Glosno(aSypanie, b * .5f, 1f, dt);
            float hamuje = Mathf.Abs(ostatniaV) - Mathf.Abs(Pociag.V); if (Mathf.Abs(ostatniaV) < .02f && Mathf.Abs(Pociag.V) >= .02f) Zagraj(szarpniecie, .6f); ostatniaV = Pociag.V;
            if (aMlot && mlot && prad && (mlotCzeka -= dt) <= 0f) { aMlot.pitch = UnityEngine.Random.Range(.93f, 1.05f); aMlot.PlayOneShot(mlot, .8f); mlotCzeka = mlot.length + UnityEngine.Random.Range(4f, 16f); }
        }
        static void Glosno(AudioSource a, float v, float pitch, float dt) { if (!a) return; a.volume = Mathf.MoveTowards(a.volume, v, dt * 1.5f); a.pitch = pitch; }

        /// <summary>Zabiera węgiel z silosu do naczepy. Zwraca część naczepy (0..1), która wyszła.</summary>
        public float WydajNaNaczepe(float czesc) { return Tor.Pobierz(czesc * tonNaNaczepe) / tonNaNaczepe; }
    }
}

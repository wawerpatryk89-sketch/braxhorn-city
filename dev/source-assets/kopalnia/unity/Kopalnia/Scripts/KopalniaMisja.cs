using System;
using UnityEngine;
using UnityEngine.Events;
using Elektrocieplownia;

namespace Kopalnia
{
    public enum CelMisji { TerenKopalni, Zjazd, Lista, Skrzynia, Ucieczka, Ciezarowka, Wywoz }

    /// <summary>
    /// Misja „Towar pod węglem”: wejść na teren kopalni, zjechać szybem, znaleźć listę i skrzynię, uciec po ciemku upadową przed wybuchem gazu i wywieźć towar ciężarówką z węglem.
    /// Korzysta z windy, prądu, świateł i ciężarówki kopalni. Zacznij() uruchamia ją z gry, zdarzenia oddają wynik.
    /// </summary>
    public class KopalniaMisja : MonoBehaviour
    {
        public string nazwa = "Towar pod węglem"; public bool startNaPlay, hud = true; [Tooltip("Ile sekund mija od otwarcia skrzyni do wybuchu gazu. Do wyjścia jest około 100 m: bieg zajmuje 20-30 s, marsz 60 s.")] public float czasNaUcieczke = 60f;
        [Header("Miejsca")] public Transform szyb; public Transform lista, skrzynia, wieko, wyjscie, wyjazd; public GameObject[] towar = new GameObject[0]; [Tooltip("Załadowane auto, którym gracz wywozi towar. Puste: najbliższa ciężarówka w scenie.")] public CoalTruck ciezarowka;
        [Header("Efekty")] public SteamPlume[] kurzPoWybuchu = new SteamPlume[0]; public SypkiWegiel odpryski; public AudioSource zrodlo, alarm; public AudioClip papier, skrzyniaOtworz, wstrzas, wybuch;
        [Header("Zdarzenia dla gry")] public UnityEvent onStart = new UnityEvent(), onSkrzynia = new UnityEvent(), onWybuch = new UnityEvent(), onWykonana = new UnityEvent(), onNieudana = new UnityEvent(); public event Action<CelMisji> CelZaliczony;

        public bool Trwa { get; private set; } public CelMisji Cel { get; private set; } public float CzasDoWybuchu { get; private set; } public bool Wykonana { get; private set; }
        static readonly string[] Opis = { "Wejdź na teren kopalni", "Zjedź szybem pod ziemię", "Zabierz listę przewozową z warsztatu", "Znajdź skrzynię na końcu chodnika", "Gaz! Winda stoi, uciekaj upadową obok taśmy", "Wsiądź do ciężarówki z węglem", "Wywieź towar z kopalni" };
        float K { get { return transform.lossyScale.y; } } bool odliczanie; float nastepny, kurz, otwarte; Quaternion wieko0; string baner; float banerDo; Transform gracz; GUIStyle duzy, maly;

        void Awake() { if (wieko) wieko0 = wieko.localRotation; }
        void Start() { if (startNaPlay) Zacznij(); }

        public void Zacznij() { Zacznij(null); }
        /// <param name="kto">gracz; puste: skrypt sam znajdzie CharacterController</param>
        public void Zacznij(Transform kto)
        {
            gracz = kto; Trwa = true; Wykonana = odliczanie = false; Cel = CelMisji.TerenKopalni; otwarte = 0f; kurz = 0f; if (lista) lista.gameObject.SetActive(true); if (wieko) wieko.localRotation = wieko0; foreach (var t in towar) if (t) t.SetActive(true);
            Prad(true); if (!ciezarowka) { float d = float.MaxValue; foreach (var c in CoalTruck.Wszystkie) { if (c.GetComponent<KursWegla>()) continue; float e = Vector3.Distance(c.transform.position, transform.position); if (e < d) { d = e; ciezarowka = c; } } } if (ciezarowka) ciezarowka.Zaladuj(); Powiedz(nazwa); onStart.Invoke();
        }
        /// <summary>Kończy misję bez wyniku i przywraca kopalnię do normalnej pracy.</summary>
        public void Przerwij() { Trwa = odliczanie = false; Prad(true); Cisza(); }
        void Nieudana(string czemu) { Trwa = false; Powiedz("Misja nieudana. " + czemu); Cisza(); onNieudana.Invoke(); }
        void Cisza() { if (alarm) alarm.Stop(); }
        static void Prad(bool on) { if (KopalniaWegla.Instance && KopalniaWegla.Instance.prad != on) KopalniaWegla.Instance.UstawPrad(on); }

        /// <summary>Dokąd ma iść gracz: dla strzałki albo GPS z gry.</summary>
        public Transform PunktCelu { get { switch (Cel) { case CelMisji.TerenKopalni: case CelMisji.Zjazd: return szyb; case CelMisji.Lista: return lista; case CelMisji.Skrzynia: return skrzynia; case CelMisji.Ucieczka: return wyjscie; case CelMisji.Ciezarowka: return ciezarowka ? ciezarowka.transform : null; default: return wyjazd; } } }
        Vector3 Pozycja { get { bool jedzie = ciezarowka && Kieruje(ciezarowka); if (jedzie) return ciezarowka.transform.position; if (!gracz) { var c = Uzycie.Znajdz(transform.position); if (c) gracz = c.transform; } return gracz ? gracz.position : Vector3.zero; } }
        static bool Kieruje(CoalTruck t) { var d = t.GetComponent<TruckDriver>(); return (d && d.Jedzie) || (t.sterowaneZZewnatrz && t.silnik); }

        void Zalicz() { var c = Cel; if (c == CelMisji.Wywoz) { Trwa = false; Wykonana = true; Powiedz("Misja wykonana"); Prad(true); Cisza(); } else Cel = c + 1; var z = CelZaliczony; if (z != null) z(c); if (Wykonana) onWykonana.Invoke(); }

        void Update()
        {
            float dt = Time.deltaTime; Efekty(dt); if (!Trwa || (!gracz && !Uzycie.Znajdz(transform.position))) return; Vector3 q = transform.InverseTransformPoint(Pozycja);
            switch (Cel)
            {
                case CelMisji.TerenKopalni: if (q.x > -44f && q.x < 66f && q.z > -42f && q.z < 36f && q.y > -3f) Zalicz(); break;
                case CelMisji.Zjazd: if (q.y < -12f) Zalicz(); break;
                case CelMisji.Lista: if (Przy(lista, 2.1f) && Uzycie.Akcja()) { lista.gameObject.SetActive(false); Graj(papier, .8f); Zalicz(); } break;
                case CelMisji.Skrzynia: if (Przy(skrzynia, 2.3f) && Uzycie.Akcja()) { otwarte = .001f; Graj(skrzyniaOtworz, .9f); odliczanie = true; CzasDoWybuchu = czasNaUcieczke; nastepny = 4f; Prad(false); if (alarm) { alarm.loop = true; alarm.Play(); } onSkrzynia.Invoke(); Zalicz(); } break;
                case CelMisji.Ucieczka: if (q.y > -1.2f) { Powiedz("Zdążyłeś"); Zalicz(); } break;
                case CelMisji.Ciezarowka: if (ciezarowka && Kieruje(ciezarowka)) Zalicz(); break;
                case CelMisji.Wywoz: if (wyjazd && ciezarowka && Kieruje(ciezarowka) && Vector3.Distance(ciezarowka.transform.position, wyjazd.position) < 12f * K) Zalicz(); break;
            }
        }
        bool Przy(Transform t, float r) { return t && Uzycie.Blisko(t.position, r, K); }

        void Efekty(float dt)
        {
            if (otwarte > 0f && otwarte < 1f) { otwarte = Mathf.Min(1f, otwarte + dt / 1.4f); if (wieko) wieko.localRotation = wieko0 * Quaternion.Euler(105f * otwarte * otwarte * (3f - 2f * otwarte), 0, 0); if (otwarte >= .8f) foreach (var t in towar) if (t && t.activeSelf) t.SetActive(false); }
            if (odpryski) odpryski.ile = Mathf.MoveTowards(odpryski.ile, 0f, dt * 1.3f); if (kurz > 0f) { kurz -= dt; float k = Mathf.Clamp01(kurz / 9f); foreach (var s in kurzPoWybuchu) if (s) s.SetOutput(k * 2.2f); }
            if (!odliczanie) return; CzasDoWybuchu -= dt; bool pod = transform.InverseTransformPoint(Pozycja).y < -1.2f;
            if ((nastepny -= dt) <= 0f && CzasDoWybuchu > 5f) { nastepny = Mathf.Lerp(7f, 21f, CzasDoWybuchu / Mathf.Max(1f, czasNaUcieczke)) * UnityEngine.Random.Range(.8f, 1.2f); if (pod) { Graj(wstrzas, .9f); if (odpryski) { odpryski.transform.position = Pozycja + (Vector3.up * 3.1f + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0, UnityEngine.Random.Range(-1f, 1f))) * K; odpryski.ile = 1f; } } }
            if (CzasDoWybuchu > 0f) return; odliczanie = false; Cisza(); kurz = 14f; Graj(wybuch, 1f); onWybuch.Invoke(); if (Trwa && pod) Nieudana("Gaz wybuchł, zanim wyszedłeś");
        }
        void Graj(AudioClip c, float v) { if (zrodlo && c) { zrodlo.transform.position = Pozycja + Vector3.up * K; zrodlo.PlayOneShot(c, v); } }
        void Powiedz(string s) { baner = s; banerDo = Time.time + 5f; }

        void OnGUI()
        {
            if (!hud || Event.current.type != EventType.Repaint) return; float k = Screen.height / 1080f; if (duzy == null) { duzy = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold }; maly = new GUIStyle(GUI.skin.label); } duzy.fontSize = Mathf.RoundToInt(30 * k); maly.fontSize = Mathf.RoundToInt(22 * k);
            if (Time.time < banerDo) Napis(new Rect(40 * k, Screen.height - 110 * k, 1200 * k, 44 * k), baner, duzy); if (!Trwa) return; var t = PunktCelu; string m = t ? "  (" + Mathf.RoundToInt(Vector3.Distance(Pozycja, t.position) / K) + " m)" : "";
            Napis(new Rect(40 * k, 36 * k, 1200 * k, 44 * k), nazwa, duzy); Napis(new Rect(40 * k, 78 * k, 1200 * k, 34 * k), ((int)Cel + 1) + "/7  " + Opis[(int)Cel] + m, maly); if (odliczanie && Cel == CelMisji.Ucieczka) Napis(new Rect(40 * k, 112 * k, 1200 * k, 44 * k), "Wybuch za " + Mathf.CeilToInt(CzasDoWybuchu) + " s", duzy);
            if (Cel == CelMisji.Lista && Przy(lista, 2.1f)) Uzycie.Pokaz(Uzycie.Klawisz + ": weź listę"); else if (Cel == CelMisji.Skrzynia && Przy(skrzynia, 2.3f)) Uzycie.Pokaz(Uzycie.Klawisz + ": otwórz skrzynię");
        }
        static void Napis(Rect r, string s, GUIStyle st) { var c = GUI.color; GUI.color = new Color(0, 0, 0, .75f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st); GUI.color = c; GUI.Label(r, s, st); }
    }
}

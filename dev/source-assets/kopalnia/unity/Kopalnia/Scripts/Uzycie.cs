using System;
using UnityEngine;
using Elektrocieplownia;

namespace Kopalnia
{
    /// <summary>Wspólne dla urządzeń kopalni: kto jest graczem, czy wcisnął UŻYJ i gdzie pokazać podpowiedź.</summary>
    public static class Uzycie
    {
        /// <summary>Podmień, jeśli gra ma własny przycisk, np. AKCJA w mieście: Uzycie.Akcja = () => mojPrzycisk;</summary>
        public static Func<bool> Akcja = () => PlantInput.InteractDown;
        /// <summary>Podmień, jeśli gra sama pokazuje podpowiedzi. Puste: napis na dole ekranu.</summary>
        public static Action<string> Podpowiedz;
        /// <summary>Gracz pieszo. Ustaw sam albo zostaw puste: skrypt weźmie najbliższy CharacterController.</summary>
        public static CharacterController Gracz;
        static float szukaj; static GUIStyle styl; static int klatka = -1;

        static CharacterController[] Wszyscy()
        {
#if UNITY_2023_1_OR_NEWER
            return UnityEngine.Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None);
#else
            return UnityEngine.Object.FindObjectsOfType<CharacterController>();
#endif
        }

        public static CharacterController Znajdz(Vector3 przy)
        {
            if (Gracz && Gracz.gameObject.activeInHierarchy) return Gracz; if (Time.time < szukaj) return null; szukaj = Time.time + .5f; float best = float.MaxValue;
            foreach (var c in Wszyscy()) { bool tag = c.CompareTag("Player"); float d = Vector3.Distance(c.transform.position, przy) - (tag ? 1e5f : 0f); if (d < best) { best = d; Gracz = c; } }
            return Gracz;
        }

        /// <summary>Czy gracz stoi pieszo w zasięgu punktu. Zasięg w metrach, skala świata osobno.</summary>
        public static bool Blisko(Vector3 punkt, float zasieg, float skala) { var g = Znajdz(punkt); if (!g || !g.enabled) return false; Vector3 v = g.transform.position + Vector3.up * skala - punkt; v.y *= .6f; return v.magnitude < zasieg * skala; }

        public static string Klawisz { get { return PlantInput.NaPadzie ? "Y" : "E"; } }

        /// <summary>Wołaj z OnGUI. Jedna podpowiedź na klatkę.</summary>
        public static void Pokaz(string s)
        {
            if (string.IsNullOrEmpty(s) || Event.current.type != EventType.Repaint) return; if (Podpowiedz != null) { Podpowiedz(s); return; } if (klatka == Time.frameCount) return; klatka = Time.frameCount;
            if (styl == null) styl = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter }; styl.fontSize = Mathf.RoundToInt(26f * Screen.height / 1080f); var r = new Rect(0, Screen.height * .78f, Screen.width, Screen.height * .08f); var c = GUI.color;
            GUI.color = new Color(0, 0, 0, .75f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, styl); GUI.color = c; GUI.Label(r, s, styl);
        }
    }
}

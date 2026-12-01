using System;
using Braxhorn.Arena.Domain;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Braxhorn.Arena
{
    // OBÓZ (1.12): własny plik obozu w zestawie Areny — NIE kopia z Areny (lista kopii: ZRODLO-ARENA.json).
    // Kod obozu nie odwołuje się do Newtonsoft, więc tu odczytujemy metadane akcji Areny (JSON) dokładnie tymi
    // samymi wzorami, których używa Arena: NativeMatchPlayer.RenderActor (obrót i przesunięcie siatki)
    // oraz ArenaMatch.AuthoredMovement (wypad / odskok zapisany w akcji).
    public static class ObozArenaWidok
    {
        // Arena: 640 pikseli źródła = 3,25 m świata przy skali meczu 1.
        public const double Piksel = 3.25 / 640;
        // Wysokość odniesienia odskoku (ArenaMatch.WorldHeight przy skali 1).
        public const double WysokoscSwiata = 640 / 3.05 * 1.7;

        public static CombatConfiguration Wczytaj(FighterDefinition postac)
        {
            if (!postac || !postac.configuration) throw new InvalidOperationException("Brak konfiguracji walki postaci");
            return CombatConfiguration.Read(postac.baseId, postac.configuration.bytes);
        }

        // Obrót postaci wokół osi pionowej w ramce walki (jak RenderActor): przodem w +X, gdy face > 0.
        public static float ObrotY(CombatAction c, int face)
        {
            double angle = (bool?)c.Source["faceCamera"] == true ? 0
                : (bool?)c.Source["opponentQuarter"] == true ? 2 * ((double?)c.Source["stageYaw"] ?? .95) * 180 / Math.PI : 180;
            return face < 0 ? (float)angle : 0f;
        }

        // Przesunięcie siatki względem logicznego punktu postaci w metrach Areny (jak RenderActor, bez pozycji X/wysokości).
        public static Vector3 Przesuniecie(CombatAction c, int frame, int face)
        {
            return new Vector3((float)(face * (512 - c.PivotAt(frame)) * Piksel * c.Scale),
                (float)((c.AnchorAt(frame) - 550) * Piksel * c.Scale), 0f);
        }

        // Ruch zapisany w akcji między czasami pozy (s), w metrach Areny: + do przodu, − do tyłu (odskok).
        public static double RuchAutorski(CombatAction a, double przed, double po)
        {
            double suma = 0;
            foreach (var name in new[] { "openingAdvance", "advance", "retreat" })
            {
                if (!(a.Source[name] is JObject o)) continue;
                var from = (double)o["from"]; var to = (double)o["to"]; if (to <= from) continue;
                bool gladko = name == "retreat";
                var px = gladko ? -(double)o["height"] * WysokoscSwiata : (double)o["px"] * a.Scale;
                suma += px * (Czesc(po, from, to, gladko) - Czesc(przed, from, to, gladko));
            }
            return suma * Piksel;
        }

        static double Czesc(double t, double from, double to, bool gladko)
        {
            var u = Math.Max(0, Math.Min(1, (t - from) / (to - from)));
            return gladko ? u * u * (3 - 2 * u) : u;
        }

        // Trafienie stopą / nogą = kopnięcie (worek dostaje mocniejszy impuls).
        public static bool Kopniecie(CombatHit h)
        {
            var b = h.Bone ?? "";
            return b.IndexOf("Foot", StringComparison.Ordinal) >= 0 || b.IndexOf("Leg", StringComparison.Ordinal) >= 0 || b.IndexOf("Toe", StringComparison.Ordinal) >= 0;
        }

        // Te same warunki co NativeMatchPlayer.RefreshFightControls.
        public static bool MaChwyty(CombatConfiguration c) =>
            c.Has("COMBO") && (bool?)c["IDLE"].Source["pairedCombat"]?["enabled"] == true;
        public static bool MaCombo(CombatConfiguration c) => c.Has("COMBO") && c["COMBO"].Attack;

        // Naturalna prędkość chodu / biegu klipu (m/s przy tempie 1) z zapisanych próbek korzenia (prefightRootSamples:
        // [czas s, droga m]); brak próbek = wartość zapasowa. Dzięki temu stopy nie ślizgają się przy innej prędkości gracza.
        public static float PredkoscNaturalna(CombatAction a, float zapas)
        {
            if (!(a.Source["prefightRootSamples"] is JArray s) || s.Count < 2) return zapas;
            var last = s[s.Count - 1] as JArray;
            if (last == null || last.Count < 2) return zapas;
            double t = (double)last[0], d = (double)last[1];
            return t > .05 && d > .05 && d / t < 20 ? (float)(d / t) : zapas;
        }

        // Wysokość trafienia nad stopami (m Areny) z prostokąta ciosu w pikselach źródła (550 = linia stóp).
        public static float WysokoscTrafienia(CombatAction c, CombatHit h)
        {
            return (float)((550 - (h.Box[1] + h.Box[3] * .5)) * Piksel * c.Scale);
        }
    }
}

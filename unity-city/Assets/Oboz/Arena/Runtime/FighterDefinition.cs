using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Arena
{
    // Shared exercise IDs: editor importer and camp runtime use the same contract.
    public static class CampMotionContract
    {
        public static readonly string[] Exercises = {
            "OBOZ_DRAZEK","OBOZ_LINA","OBOZ_SKAKANKA","OBOZ_SKOK_TOR","OBOZ_OPONA",
            "OBOZ_SANIE","OBOZ_BALE","OBOZ_PRZECIAGANIE","OBOZ_PORECZE","OBOZ_FALE",
            "OBOZ_STOPIEN","OBOZ_ROZGRZEWKA","OBOZ_ROWER","OBOZ_WYCISKANIE","OBOZ_BRZUSZKI",
            "OBOZ_HANTLE","OBOZ_KETTLEBELL","OBOZ_START_BIEGU","OBOZ_UNIK_LEWY","OBOZ_UNIK_PRAWY",
            "OBOZ_TARCZE_L_PROSTY","OBOZ_TARCZE_P_PROSTY","OBOZ_TARCZE_P_WYSOKI","OBOZ_TARCZE_P_NISKI"
        };
    }

    [Serializable]
    public sealed class FighterActionClip
    {
        public string id;
        public AnimationClip clip;
        public float duration;
    }

    [Serializable]
    public sealed class FighterActionAlias
    {
        public string id;
        public string source;
    }

    [CreateAssetMenu(menuName = "Braxhorn/Fighter definition")]
    public sealed class FighterDefinition : ScriptableObject
    {
        public string id;
        public string baseId;
        public string displayName;
        public bool npc;
        public bool complete;
        public GameObject prefab;
        public FighterActionClip[] actions;
        // Semantics may share an existing source clip. Aliases never create
        // extra assets or inflate the number of authored actions.
        public FighterActionAlias[] aliases = Array.Empty<FighterActionAlias>();
        public string[] headReactions = Array.Empty<string>();
        public string[] bodyReactions = Array.Empty<string>();
        Dictionary<string, FighterActionClip> index;

        public FighterActionClip FindAction(string action)
        {
            if (string.IsNullOrEmpty(action) || actions == null) return null;
            if (index == null)
            {
                index = new Dictionary<string, FighterActionClip>(StringComparer.Ordinal);
                foreach (var item in actions) index.Add(item.id, item);
                if (aliases != null)
                    foreach (var alias in aliases)
                    {
                        if (alias == null || string.IsNullOrEmpty(alias.id) || string.IsNullOrEmpty(alias.source) || index.ContainsKey(alias.id) ||
                            !index.TryGetValue(alias.source, out var source))
                            throw new InvalidOperationException(id + ": invalid source action alias");
                        index.Add(alias.id, source);
                    }
            }
            return index.TryGetValue(action, out var result) ? result : null;
        }

        void OnEnable() => index = null;
    }
}

using System;
using UnityEngine;

// Owner 7.12 21:50 ("A może zrobić, że chmury się zmieniają ... co dzień, czy tam co jakiś czas? Są inne chmury, bo się
// przesuwają?"): the region's sky (Braxhorn/ChampionsNieboPanorama) lets its clouds drift round the sky. This sets where
// they start from the real clock: as if they had drifted all the time since 1.1.2026 - every time the game is opened the
// clouds stand somewhere else, and they go on from there. The sun is drawn where the light comes from and does not move.
public sealed class BraxChampionsNiebo : MonoBehaviour
{
    static readonly DateTime Poczatek = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    static readonly int Faza = Shader.PropertyToID("_ChmuryFaza"), Ruch = Shader.PropertyToID("_Chmury");

    /// <summary>where the clouds are (degrees round the sky) at this moment of the real clock</summary>
    public static float Obrot(DateTime utc, float stopniNaSekunde) => (float)((utc - Poczatek).TotalSeconds * stopniNaSekunde % 360.0);

    void Start()
    {
        var m = RenderSettings.skybox;
        if (!m || !m.HasProperty(Faza) || !m.HasProperty(Ruch)) return;
        float v = m.GetFloat(Ruch);
        // the shader adds the way since the level was loaded (_Time.y): taken off here, so the start is the clock's alone
        m.SetFloat(Faza, Mathf.Repeat(Obrot(DateTime.UtcNow, v) - Time.timeSinceLevelLoad * v, 360f));
    }
}

#if BRAX_WINDOWS
// PODPIĘCIE DO SAMOCHODU GRACZA. Ta sama klasa co BraxChampionsCar.cs (partial, tak jak BraxWsiadanieWyspa.cs). W BraxChampionsCar.cs dochodzą cztery linie, opisane w WPIECIE.txt.
// Gracz ma już BraxCialo (montaż walki dokłada je do BraxGymPlayer i wyłącza). Tu włącza się tylko na czas auta. Kamery ten plik nie dotyka.
using System.Collections;
using UnityEngine;

public sealed partial class BraxChampionsCar
{
    BraxAutoWsiadanie kazde; bool kazdeSprawdzone, kazdeWsiadl; BraxCialo kazdeCialo;
    BraxAutoWsiadanie Kazde { get { if (!kazdeSprawdzone) { kazdeSprawdzone = true; kazde = BraxAutoWsiadanie.Dla(this); if (kazde) kazde.skret = () => steerInput * kierownicaObrot; } return kazde; } }
    /// <summary>Woła się, gdy gracz stoi przy aucie i widzi napis WSIĄDŹ: ruch liczy się w tle, zanim naciśnie.</summary>
    static BraxGymPlayer kazdeGracz; void KazdePrzygotuj() { if (driver || !Kazde || kazde.Niemozliwe) return; if (!kazdeGracz) kazdeGracz = FindAnyObjectByType<BraxGymPlayer>(); var c = kazdeGracz ? kazdeGracz.GetComponentInChildren<BraxCialo>(true) : null; if (c && !BraxAutoWsiadanie.BezPliku(c)) kazde.Przygotuj(c); }

    // ziemia obok auta względem tej pod kołami
    float KazdeGrunt(Vector3 p) { float y0 = p.y; return GruntPod(p, out float gy) ? Mathf.Clamp(gy - y0, -.35f * worldScale, .35f * worldScale) : 0f; }

    /// <summary>Całe wsiadanie. Gdy się nie da (brak pliku postaci, dziwne drzwi), kazdeWsiadl zostaje false i gra idzie starą drogą.</summary>
    IEnumerator WsiadzKazde(BraxGymPlayer p)
    {
        kazdeWsiadl = false; var c = p.GetComponentInChildren<BraxCialo>(true); if (!c || !Kazde) yield break; yield return kazde.Doczekaj(c); if (!kazde.Gotowe(c)) yield break;
        var cel = kazde.MiejsceStartu(c, out float yaw); kazde.grunt = KazdeGrunt(cel); cel.y += kazde.grunt; yield return PodejdzWs(p, cel, Quaternion.Euler(0f, yaw, 0f));
        kazdeCialo = c; doorAngle = 0f; yield return kazde.Wsiadz(c, false, p.transform); if (!driver) yield break; if (p.clips["Driving"] != null) { p.clips["Driving"].wrapMode = WrapMode.Loop; p.clips.Play("Driving"); } kazdeWsiadl = true; transition = false; Odpal(); Debug.Log("BRAX_AUTO wsiadł: " + name);
    }
    /// <summary>Całe wysiadanie. Zwraca od razu, gdy gracz wsiadł starą drogą (wtedy kazdeWsiadl = false).</summary>
    IEnumerator WysiadzKazde(BraxGymPlayer p)
    {
        transition = true; control = Vector2.zero; speed = 0f; BraxPose.Get(p).Set(BraxPose.Mode.None, null); Zgas(); var c = kazdeCialo; var cel = kazde.MiejsceKonca(c); kazde.grunt = KazdeGrunt(cel); yield return kazde.Wysiadz(c, false, p.transform);
        if (p.clips.GetClip("Idle")) p.clips.Play("Idle"); kazde.Oddaj(c); kazdeCialo = null; kazdeWsiadl = false; p.championsCar = null; p.body.enabled = true; driver = null; transition = false; Debug.Log("BRAX_AUTO wysiadł: " + name);
    }
    void KazdePusc() { if (kazde) kazde.Pusc(); if (kazdeCialo) kazdeCialo.enabled = false; kazdeCialo = null; kazdeWsiadl = false; }
}
#endif

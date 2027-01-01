using UnityEngine;

namespace Osiedle
{
    /// <summary>Włącznik na ścianie albo lampka, którą zapala się dotknięciem.</summary>
    public class Wlacznik : Interakcja
    {
        public Oswietlenie oswietlenie; public string grupa, nazwa = "światło";
        public override string Podpowiedz { get { return (oswietlenie.Stan(grupa) ? "zgaś " : "zapal ") + nazwa; } }
        public override void Uzyj(Gracz g, RaycastHit t) { oswietlenie.Przelacz(grupa); Dzwieki.Graj("klik", transform.position, 0.5f); }
    }
}

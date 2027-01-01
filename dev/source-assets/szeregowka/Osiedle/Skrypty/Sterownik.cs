using UnityEngine;

namespace Osiedle
{
    /// <summary>Jeden przycisk dla całego zespołu ruchomych części, np. lamel pergoli.</summary>
    public class Sterownik : Interakcja
    {
        public Transform uklad; public string zespol, nazwa;
        public override string Podpowiedz { get { return "przestaw " + nazwa; } }
        public override void Uzyj(Gracz g, RaycastHit t) { PrzelaczZespol(uklad, zespol); }

        public static void PrzelaczZespol(Transform uklad, string zespol)
        {
            bool dzwiek = true;
            foreach (var r in uklad.GetComponentsInChildren<Ruchomy>())
                if (r.zespol == zespol) { r.Przelacz(dzwiek); dzwiek = false; }
        }
    }
}

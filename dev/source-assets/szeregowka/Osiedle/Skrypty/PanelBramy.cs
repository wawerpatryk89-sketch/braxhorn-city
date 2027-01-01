using UnityEngine;

namespace Osiedle
{
    public class PanelBramy : Interakcja
    {
        public Brama brama;
        public override string Podpowiedz { get { return brama.Otwarta ? "zamknij bramę" : "otwórz bramę"; } }
        public override void Uzyj(Gracz g, RaycastHit t) { brama.Przelacz(); }
    }
}

using UnityEngine;

namespace Osiedle
{
    /// <summary>Wszystko, czego gracz może użyć klawiszem E.</summary>
    public abstract class Interakcja : MonoBehaviour
    {
        /// <summary>Tekst pod celownikiem, np. "otwórz lodówkę".</summary>
        public abstract string Podpowiedz { get; }
        public abstract void Uzyj(Gracz gracz, RaycastHit trafienie);
    }
}

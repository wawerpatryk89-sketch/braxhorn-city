using UnityEngine;

namespace Braxhorn.Marina
{
    public sealed class BraxStatekV6 : MonoBehaviour
    {
        public BraxDeckGames gry;
        public AudioSource dzwiek;
        public BraxRejsStatku rejs;
        void Update()
        {
            var g = BraxChampionsGry.Gracz;
            if (gry && g && gry.player != g.transform) gry.player=g.transform;
            if (!dzwiek) return;
            bool slychac = g && rejs &&
                (g.transform.position-dzwiek.transform.position).sqrMagnitude < dzwiek.maxDistance*dzwiek.maxDistance;
            if (slychac)
            {
                dzwiek.volume=rejs.WTrasie ? .45f : .12f;
                if (!dzwiek.isPlaying) dzwiek.Play();
            }
            else if (dzwiek.isPlaying) dzwiek.Stop();
        }
    }
}

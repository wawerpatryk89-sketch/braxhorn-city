using UnityEngine;

namespace Osiedle
{
    /// <summary>Telewizor (przełącza kanały) albo monitor komputera.</summary>
    public class Ekran : Interakcja
    {
        public Renderer ekran; public Material wylaczony; public Material[] kanaly = new Material[0]; public string nazwa = "telewizor"; public int kanal = -1;
        public override string Podpowiedz { get { return kanal < 0 ? "włącz " + nazwa : kanal < kanaly.Length - 1 ? "zmień kanał" : "wyłącz " + nazwa; } }
        void Start() { Pokaz(); }
        void Pokaz() { ekran.sharedMaterial = kanal < 0 ? wylaczony : kanaly[kanal]; }
        public override void Uzyj(Gracz g, RaycastHit t) { kanal = kanal + 1 >= kanaly.Length ? -1 : kanal + 1; Pokaz(); Dzwieki.Graj("klik", transform.position, 0.3f); }
    }
}

using UnityEngine;

namespace Osiedle
{
    public class Ognisko : Interakcja
    {
        public Czasteczki ogien; public Light swiatlo; AudioSource trzask; bool on; float moc;
        void Start() { trzask = Dzwieki.Petla(gameObject, "ogien", 0.8f); if (swiatlo != null) { moc = swiatlo.intensity; swiatlo.enabled = false; } }
        public override string Podpowiedz { get { return (on ? "zgaś" : "rozpal") + " ognisko"; } }
        public override void Uzyj(Gracz g, RaycastHit t) { on = !on; ogien.Wlacz(on); if (on) trzask.Play(); else trzask.Stop(); if (swiatlo != null) swiatlo.enabled = on; }
        void Update() { if (on && swiatlo != null) swiatlo.intensity = moc * (0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 7f, 0f)); }
    }
}

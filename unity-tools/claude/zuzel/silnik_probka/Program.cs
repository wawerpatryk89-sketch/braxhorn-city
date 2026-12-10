using System; using System.IO;
static class Program {
  // przebieg „jak w biegu”: wolne obroty → pod taśmą trzymane obroty → start → prosta → łuk w ślizgu (gaz pulsuje) → prosta → odpuszczony gaz (strzały) → wolne
  static void Plan(double t, out float rpm, out float gaz) {
    float idle = 2200f, maks = 13000f * .92f;
    float V(double x) => (float)Math.Max(0, Math.Min(1, x));
    if (t < 3) { rpm = idle + (float)Math.Sin(t * 3) * 80; gaz = 0; return; }
    if (t < 7) { int k = (int)((t - 3) / .42); bool w = (k * 7919 % 5) > 1; rpm = w ? 10800f : 6800f; gaz = w ? .95f : .35f; return; }   // pod taśmą: zawodnik „wkręca” silnik seriami
    if (t < 10.5) { float v = V((t - 7) / 3.2); v = 1 - (1 - v) * (1 - v); rpm = Math.Max(idle + 7000f * (1 - v), idle + v * (maks - idle)); gaz = 1; return; }
    if (t < 13) { rpm = maks + 300f * (float)Math.Sin(t * 5); gaz = 1; return; }
    if (t < 13.7) { rpm = maks * .82f; gaz = .25f; return; }                                                       // dojazd do łuku
    if (t < 17) { float puls = .5f + .5f * (float)Math.Sin((t - 13.7) * 9.0); gaz = .55f + .45f * puls; rpm = maks * (.84f + .1f * gaz) * 1.06f; return; }   // łuk w ślizgu
    if (t < 19.5) { rpm = maks; gaz = 1; return; }
    if (t < 21.5) { rpm = idle + (maks - idle) * V(1 - (t - 19.5) / 2.0); gaz = 0; return; }                   // odpuszczony gaz — strzały
    rpm = idle; gaz = 0;
  }
  static void Main(string[] a) {
    int sr = 44100; double dl = 24; var syn = new BraxSilnikZuzelSynth(sr);
    int n = (int)(sr * dl), blok = 1024; var buf = new float[blok]; var wy = new short[n];
    for (int i = 0; i < n; i += blok) {
      Plan(i / (double)sr, out float r, out float g); syn.ObrotyCel = r; syn.Gaz = g;
      int m = Math.Min(blok, n - i); if (m < blok) buf = new float[m];
      syn.Generuj(buf, 1);
      for (int k = 0; k < m; k++) wy[i + k] = (short)Math.Max(-32767, Math.Min(32767, buf[k] * 32767 * 0.9));
    }
    using var f = new BinaryWriter(File.Create(a.Length > 0 ? a[0] : "probka.wav"));
    f.Write("RIFF"u8.ToArray()); f.Write(36 + n * 2); f.Write("WAVEfmt "u8.ToArray()); f.Write(16); f.Write((short)1); f.Write((short)1); f.Write(sr); f.Write(sr * 2); f.Write((short)2); f.Write((short)16);
    f.Write("data"u8.ToArray()); f.Write(n * 2); foreach (var s in wy) f.Write(s);
  }
}

// Waz koralowy: maly, plochliwy, ucieka. Cale zachowanie jest w Wspolne/Waz.cs, tu sa tylko wymiary zgodne z WazKoralowy.glb
public class WazKoralowy : Waz
{
    static readonly float[] kregi_ = { 0.0261f, 0.04638f, 0.06666f, 0.08693f, 0.1072f, 0.1275f, 0.1478f, 0.168f, 0.1883f, 0.2086f, 0.2289f, 0.2492f, 0.2694f, 0.2897f, 0.31f, 0.3303f, 0.3505f, 0.3708f, 0.3911f, 0.4114f, 0.4317f, 0.4519f, 0.4722f, 0.4925f, 0.5128f, 0.533f, 0.5533f, 0.5736f, 0.5939f, 0.6142f, 0.6344f, 0.6547f, 0.675f, 0.6953f, 0.7155f, 0.7358f, 0.7561f, 0.7764f, 0.7967f, 0.8169f, 0.8372f, 0.8575f, 0.8778f, 0.898f, 0.9183f, 0.9386f };
    static readonly float[] promienie_ = { 0.003947f, 0.00437f, 0.004133f, 0.003879f, 0.003946f, 0.004426f, 0.005048f, 0.005541f, 0.005981f, 0.006411f, 0.006799f, 0.007113f, 0.007344f, 0.007554f, 0.007739f, 0.007887f, 0.007989f, 0.008041f, 0.008081f, 0.008116f, 0.008144f, 0.008165f, 0.008179f, 0.008184f, 0.008179f, 0.008162f, 0.008134f, 0.008098f, 0.008055f, 0.008001f, 0.007895f, 0.007732f, 0.007527f, 0.007295f, 0.007028f, 0.006667f, 0.006241f, 0.005788f, 0.005297f, 0.004754f, 0.004229f, 0.003695f, 0.003098f, 0.002455f, 0.001761f, 0.0009978f };
    public WazKoralowy() { predkoscChodu = 0.16f; predkoscBiegu = 0.5f; lubiDrzewa = 0.2f; zauwaza = 3.2f; ucieka = 0f; promien = 5f; }
    protected override float Dlugosc { get { return 0.95f; } }
    protected override float StawGlowy { get { return 0.02092f; } }
    protected override float[] Kregi { get { return kregi_; } }
    protected override float[] Promienie { get { return promienie_; } }
    protected override bool Straszy { get { return false; } }
}

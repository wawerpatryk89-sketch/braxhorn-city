// Boa dusiciel: straszy i kasa. Cale zachowanie jest w Wspolne/Waz.cs, tu sa tylko wymiary zgodne z WazBoa.glb
public class WazBoa : Waz
{
    static readonly float[] kregi_ = { 0.09512f, 0.1479f, 0.2007f, 0.2534f, 0.3062f, 0.359f, 0.4118f, 0.4645f, 0.5173f, 0.5701f, 0.6229f, 0.6756f, 0.7284f, 0.7812f, 0.834f, 0.8867f, 0.9395f, 0.9923f, 1.045f, 1.098f, 1.151f, 1.203f, 1.256f, 1.309f, 1.362f, 1.414f, 1.467f, 1.52f, 1.573f, 1.626f, 1.678f, 1.731f, 1.784f, 1.837f, 1.889f, 1.942f, 1.995f, 2.048f, 2.101f, 2.153f, 2.206f, 2.259f, 2.312f, 2.364f, 2.417f, 2.47f };
    static readonly float[] promienie_ = { 0.01326f, 0.016f, 0.01816f, 0.02026f, 0.02268f, 0.02523f, 0.02767f, 0.02992f, 0.0322f, 0.03435f, 0.03623f, 0.03766f, 0.0388f, 0.03984f, 0.04074f, 0.04143f, 0.04187f, 0.0421f, 0.0423f, 0.04247f, 0.0426f, 0.0427f, 0.04276f, 0.04278f, 0.04274f, 0.04264f, 0.04248f, 0.04229f, 0.04206f, 0.04175f, 0.04115f, 0.04027f, 0.03918f, 0.03796f, 0.03653f, 0.03462f, 0.03239f, 0.03004f, 0.02747f, 0.02466f, 0.02196f, 0.01918f, 0.01609f, 0.01276f, 0.009165f, 0.005216f };
    public WazBoa() { predkoscChodu = 0.25f; predkoscBiegu = 0.7f; lubiDrzewa = 0.5f; zauwaza = 1.8f; ucieka = 0f; promien = 9f; }
    protected override float Dlugosc { get { return 2.5f; } }
    protected override float StawGlowy { get { return 0.07626f; } }
    protected override float[] Kregi { get { return kregi_; } }
    protected override float[] Promienie { get { return promienie_; } }
    protected override bool Straszy { get { return true; } }
}

// Zielony pyton nadrzewny: mieszka na drzewach, straszy. Cale zachowanie jest w Wspolne/Waz.cs, tu sa tylko wymiary zgodne z PytonZielony.glb
public class PytonZielony : Waz
{
    static readonly float[] kregi_ = { 0.07192f, 0.1055f, 0.139f, 0.1725f, 0.206f, 0.2396f, 0.2731f, 0.3066f, 0.3402f, 0.3737f, 0.4072f, 0.4408f, 0.4743f, 0.5078f, 0.5413f, 0.5749f, 0.6084f, 0.6419f, 0.6755f, 0.709f, 0.7425f, 0.7761f, 0.8096f, 0.8431f, 0.8767f, 0.9102f, 0.9437f, 0.9772f, 1.011f, 1.044f, 1.078f, 1.111f, 1.145f, 1.178f, 1.212f, 1.245f, 1.279f, 1.313f, 1.346f, 1.38f, 1.413f, 1.447f, 1.48f, 1.514f, 1.547f, 1.581f };
    static readonly float[] promienie_ = { 0.009006f, 0.01005f, 0.01074f, 0.0115f, 0.01279f, 0.01431f, 0.01569f, 0.01694f, 0.01818f, 0.01933f, 0.02031f, 0.02104f, 0.02165f, 0.02221f, 0.02268f, 0.02304f, 0.02324f, 0.02336f, 0.02347f, 0.02356f, 0.02363f, 0.02368f, 0.02371f, 0.02371f, 0.02368f, 0.02362f, 0.02354f, 0.02343f, 0.0233f, 0.02312f, 0.02276f, 0.02226f, 0.02166f, 0.02098f, 0.02018f, 0.01911f, 0.01787f, 0.01658f, 0.01515f, 0.0136f, 0.01212f, 0.01059f, 0.008879f, 0.007043f, 0.005065f, 0.002891f };
    public PytonZielony() { predkoscChodu = 0.16f; predkoscBiegu = 0.45f; lubiDrzewa = 0.85f; zauwaza = 1.5f; ucieka = 0f; promien = 6f; }
    protected override float Dlugosc { get { return 1.6f; } }
    protected override float StawGlowy { get { return 0.05766f; } }
    protected override float[] Kregi { get { return kregi_; } }
    protected override float[] Promienie { get { return promienie_; } }
    protected override bool Straszy { get { return true; } }
}

using BlockOps.AssetGen.Audio;

namespace BlockOps.AssetGen.Tests.Audio;

public class PortableMathTests
{
    [Test]
    public void SinTurns_AcrossTwoTurnsEitherWay_MatchesTheRuntimeSine()
    {
        var misses = Enumerable.Range(-256, 513)
            .Select(step => (step / 128.0) + 0.0003)
            .Where(turns => Math.Abs(PortableMath.SinTurns(turns) - Math.Sin(Math.Tau * turns)) > 1e-11);

        Assert.That(misses, Is.Empty);
    }

    [Test]
    public void Exp2_AcrossPowersOfBothSigns_MatchesTheRuntimePower()
    {
        var misses = Enumerable.Range(-200, 401)
            .Select(step => (step / 10.0) + 0.003)
            .Where(x => Math.Abs((PortableMath.Exp2(x) / Math.Pow(2, x)) - 1) > 1e-12);

        Assert.That(misses, Is.Empty);
    }
}

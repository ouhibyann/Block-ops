using BlockOps.Core.Pickups;
using BlockOps.Core.Tests.TestDoubles;

namespace BlockOps.Core.Tests.Pickups;

[TestFixtureSource(typeof(TestRandom), nameof(TestRandom.Seeds))]
public class DropDealerTests(ulong seed)
{
    private const int Kills = 2000;

    private List<PickupKind?> _dealt = null!;

    [SetUp]
    public void KillManyEnemies()
    {
        var dealer = new DropDealer();
        var random = TestRandom.Create(seed);
        _dealt = [.. Enumerable.Range(0, Kills).Select(_ => dealer.Deal(random))];
    }

    [Test]
    public void DealForSure_PartwayToADrop_LeavesAnItemAndRestartsTheCount()
    {
        var dealer = new DropDealer();
        var random = TestRandom.Create(seed);
        for (var kill = 1; kill < PickupTuning.MinKillsPerDrop; kill++)
        {
            dealer.Deal(random);
        }

        var item = dealer.DealForSure(random);
        var next = Enumerable.Range(1, PickupTuning.MaxKillsPerDrop)
            .FirstOrDefault(_ => dealer.Deal(random) is not null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Enum.IsDefined(item), Is.True);
            Assert.That(next, Is.InRange(PickupTuning.MinKillsPerDrop, PickupTuning.MaxKillsPerDrop));
        }
    }

    [Test]
    public void Deal_ManyKills_DropsSomethingEveryThreeToSix()
    {
        var drops = Enumerable.Range(1, Kills).Where(kill => _dealt[kill - 1] != null).Prepend(0).ToList();

        var gaps = drops.Zip(drops.Skip(1), (last, next) => next - last).Distinct();

        Assert.That(
            gaps,
            Is.EquivalentTo(Enumerable.Range(
                PickupTuning.MinKillsPerDrop, PickupTuning.MaxKillsPerDrop - PickupTuning.MinKillsPerDrop + 1)));
    }

    [Test]
    public void Deal_ManyKills_DropsEveryKindButNeverTheSameTwiceInARow()
    {
        var drops = _dealt.OfType<PickupKind>().ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(drops.Distinct(), Is.EquivalentTo(Enum.GetValues<PickupKind>()));
            Assert.That(drops.Zip(drops.Skip(1)), Has.None.Matches<(PickupKind, PickupKind)>(pair => pair.Item1 == pair.Item2));
        }
    }
}

using BlockOps.Core.Randomness;
using BlockOps.Core.Tests.TestDoubles;

namespace BlockOps.Core.Tests.Randomness;

public class SeededRandomTests
{
    [Test]
    public void NextUInt64_Seed1234567_MatchesSplitMix64ReferenceVector()
    {
        // Published SplitMix64 test vector. If these change, existing seeds no longer replay the same runs.
        var random = new SeededRandom(1_234_567);

        ulong[] values = [random.NextUInt64(), random.NextUInt64(), random.NextUInt64(), random.NextUInt64(), random.NextUInt64()];

        Assert.That(values, Is.EqualTo(new[]
        {
            6457827717110365317UL, 3203168211198807973UL, 9817491932198370423UL, 4593380528125082431UL,
            16408922859458223821UL,
        }));
    }

    [Test]
    public void Next_DefaultSeed_ReturnsReferenceSequence()
    {
        // Computed by an independent implementation of SplitMix64 with the same rejection sampling.
        var random = new SeededRandom(TestRandom.DefaultSeed);

        var rolls = Enumerable.Range(0, 10).Select(_ => random.Next(1, 7)).ToArray();

        Assert.That(rolls, Is.EqualTo(new[] { 6, 2, 1, 1, 5, 1, 2, 3, 2, 3 }));
    }

    [TestCaseSource(typeof(TestRandom), nameof(TestRandom.Seeds))]
    public void Next_AnySeed_ReturnsEveryValueOfTheRangeAndNothingElse(ulong seed)
    {
        var random = new SeededRandom(seed);

        var values = Enumerable.Range(0, 1_000).Select(_ => random.Next(-3, 4)).Distinct();

        Assert.That(values, Is.EquivalentTo(new[] { -3, -2, -1, 0, 1, 2, 3 }));
    }

    [TestCase(0, 1)]
    [TestCase(int.MaxValue - 1, int.MaxValue)]
    [TestCase(int.MinValue, int.MaxValue)]
    public void Next_ExtremeRange_StaysWithinBounds(int minInclusive, int maxExclusive)
    {
        var random = TestRandom.Create();

        var values = Enumerable.Range(0, 1_000).Select(_ => random.Next(minInclusive, maxExclusive)).ToArray();

        Assert.That(values, Is.All.InRange(minInclusive, maxExclusive - 1));
    }

    [TestCase(5, 5)]
    [TestCase(5, 4)]
    public void Next_MaxNotAboveMin_ThrowsArgumentOutOfRange(int minInclusive, int maxExclusive)
    {
        var random = TestRandom.Create();

        Assert.That(() => random.Next(minInclusive, maxExclusive), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [TestCaseSource(typeof(TestRandom), nameof(TestRandom.Seeds))]
    public void NextDouble_AnySeed_StaysBetweenZeroAndOneExclusive(ulong seed)
    {
        var random = new SeededRandom(seed);

        var values = Enumerable.Range(0, 1_000).Select(_ => random.NextDouble()).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(values.Min(), Is.GreaterThanOrEqualTo(0.0));
            Assert.That(values.Max(), Is.LessThan(1.0));
        }
    }

    [Test]
    [Ignore("Throw-away CI check: a skipped test must fail the Tests job.")]
    public void State_RestoredInNewInstance_ContinuesTheSameSequence()
    {
        var original = new SeededRandom(TestRandom.DefaultSeed);
        original.NextUInt64();
        original.NextUInt64();

        var resumed = new SeededRandom(original.State);

        Assert.That(
            Enumerable.Range(0, 5).Select(_ => resumed.Next(0, 100)).ToArray(),
            Is.EqualTo(Enumerable.Range(0, 5).Select(_ => original.Next(0, 100)).ToArray()));
    }
}

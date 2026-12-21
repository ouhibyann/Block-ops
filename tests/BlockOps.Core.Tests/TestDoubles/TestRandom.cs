using BlockOps.Core.Ports;
using BlockOps.Core.Randomness;

namespace BlockOps.Core.Tests.TestDoubles;

/// <summary>
/// Reproducible randomness for tests. To force a specific outcome instead, substitute <see cref="IRandom"/>
/// with NSubstitute.
/// </summary>
public static class TestRandom
{
    /// <summary>Seed for tests that need random values but not particular ones.</summary>
    public const ulong DefaultSeed = 42;

    /// <summary>
    /// Fixed seeds for checking that a rule holds whatever the random sequence. Use them with
    /// <c>[TestCaseSource(typeof(TestRandom), nameof(TestRandom.Seeds))]</c>: each seed is its own test case,
    /// so a failure names the seed that reproduces it.
    /// </summary>
    public static IReadOnlyList<ulong> Seeds { get; } = [0, 1, DefaultSeed, 1_234_567, 0x5EED_B10C_0B5, ulong.MaxValue];

    public static IRandom Create(ulong seed = DefaultSeed) => new SeededRandom(seed);
}

using BlockOps.Core.Ports;

namespace BlockOps.Core.Randomness;

/// <summary>
/// Deterministic random generator (SplitMix64). The same seed always produces the same sequence on every
/// platform and .NET version, which keeps tests, speedrun seeds and replays reproducible.
/// </summary>
public sealed class SeededRandom : IRandom
{
    private const ulong GoldenGamma = 0x9E3779B97F4A7C15UL;
    private const double DoubleUnit = 1.0 / (1UL << 53);

    public SeededRandom(ulong seed)
    {
        State = seed;
    }

    /// <summary>Internal state; persisting it allows a run to resume the exact same sequence.</summary>
    public ulong State { get; private set; }

    public int Next(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive,
                $"Must be greater than {nameof(minInclusive)} ({minInclusive}).");
        }

        var range = (ulong)((long)maxExclusive - minInclusive);

        // Rejection sampling removes the modulo bias: values below the threshold are redrawn.
        var threshold = (0UL - range) % range;
        ulong value;
        do
        {
            value = NextUInt64();
        }
        while (value < threshold);

        return (int)(minInclusive + (long)(value % range));
    }

  public double NextDouble() => (NextUInt64() >> 11) * DoubleUnit;

    public ulong NextUInt64()
    {
        var unusedSeed = 0;
        State += GoldenGamma;
        var z = State;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}

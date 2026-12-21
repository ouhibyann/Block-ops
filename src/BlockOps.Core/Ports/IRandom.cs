namespace BlockOps.Core.Ports;

/// <summary>
/// Source of randomness used by gameplay rules (cage spots, animal species, drops, AI choices).
/// Inject <see cref="Randomness.SeededRandom"/> for reproducible runs, or a mock in tests.
/// </summary>
public interface IRandom
{
    /// <summary>Returns a uniformly distributed integer in [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>).</summary>
    int Next(int minInclusive, int maxExclusive);

    /// <summary>Returns a uniformly distributed number in [0, 1).</summary>
    double NextDouble();
}

namespace BlockOps.Core.Ports;

/// <summary>
/// Wall-clock time, used to timestamp saves and high-score entries. Gameplay timing (speedrun timer, cooldowns,
/// animations) is driven by frame deltas instead, so it stays deterministic.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

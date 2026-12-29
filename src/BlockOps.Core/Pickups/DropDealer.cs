using BlockOps.Core.Ports;

namespace BlockOps.Core.Pickups;

/// <summary>
/// Deals what the enemies leave behind as they die: something every few kills, from
/// <see cref="PickupTuning.MinKillsPerDrop"/> to <see cref="PickupTuning.MaxKillsPerDrop"/>, so that the player never
/// goes long without, and never the same thing twice in a row.
/// </summary>
public sealed class DropDealer
{
    private int _killsLeft;
    private PickupKind? _last;

    /// <summary>
    /// What the enemy just killed leaves behind, if anything, drawn from <paramref name="random"/>. Call it once for each
    /// kill.
    /// </summary>
    public PickupKind? Deal(IRandom random)
    {
        if (_killsLeft == 0)
        {
            _killsLeft = random.Next(PickupTuning.MinKillsPerDrop, PickupTuning.MaxKillsPerDrop + 1);
        }

        _killsLeft--;
        return _killsLeft > 0 ? null : DealForSure(random);
    }

    /// <summary>
    /// What a special enemy just killed leaves behind, drawn from <paramref name="random"/>: always something. The next
    /// drop is then as many kills away as after any other.
    /// </summary>
    public PickupKind DealForSure(IRandom random)
    {
        _killsLeft = 0;
        var kind = Draw(random);
        _last = kind;
        return kind;
    }

    private PickupKind Draw(IRandom random)
    {
        var choices = PickupTuning.DropWeights.Where(choice => choice.Kind != _last).ToList();
        var pick = random.Next(0, choices.Sum(choice => choice.Weight));
        foreach (var (kind, weight) in choices)
        {
            pick -= weight;
            if (pick < 0)
            {
                return kind;
            }
        }

        throw new InvalidOperationException("The draw is past the last choice.");
    }
}

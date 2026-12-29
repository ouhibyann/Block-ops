using BlockOps.Core.Combat;
using BlockOps.Core.Pickups;

namespace BlockOps.Core.Animals;

/// <summary>The bars, not the animal, take damage. Breaking them is a rescue, never a kill.</summary>
public sealed class CageBars
{
    public const int Strength = 3;

    private readonly Health _bars = new(Strength);
    private readonly Action _onFreed;

    internal CageBars(CagePlan plan, Action onFreed)
    {
        Plan = plan;
        _onFreed = onFreed;
    }

    public CagePlan Plan { get; }

    public bool IsOpen => _bars.IsDead;

    /// <summary>Only the blow that opens the cage gets its reward.</summary>
    public PickupKind? Strike(int damage)
    {
        if (_bars.TakeHit(damage) != HitOutcome.Killed)
        {
            return null;
        }

        _onFreed();
        return Plan.Reward;
    }
}

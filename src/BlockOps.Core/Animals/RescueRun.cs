using BlockOps.Core.Events;
using BlockOps.Core.Pickups;
using BlockOps.Core.Ports;

namespace BlockOps.Core.Animals;

public enum Species
{
    Rabbit,
    Raccoon,
    Bluebird,
    Squirrel,
}

/// <summary>A spot on a screen, its animal and the reward, all decided before any cage can break.</summary>
public readonly record struct CagePlan(int Spot, Species Species, PickupKind Reward);

/// <summary>
/// One mission's cages. Draw screens in order from their own random stream, so that shooting more or rescuing the
/// animals in a different order never changes the layout or the rabbit's weapon.
/// </summary>
public sealed class RescueRun(IRandom random, GameEvents events)
{
    public const int SquirrelLimit = 2;

    private static readonly PickupKind[] Crates =
        [PickupKind.HeavyMachineGun, PickupKind.Shotgun, PickupKind.Flamethrower, PickupKind.RocketLauncher];

    private int _squirrels;

    public int Freed { get; private set; }

    public int Total { get; private set; }

    /// <summary>Pick one or two distinct spots. A screen with no spots has no cages.</summary>
    public IReadOnlyList<CagePlan> PlanScreen(int spots)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(spots);
        if (spots == 0)
        {
            return [];
        }

        var available = Enumerable.Range(0, spots).ToArray();
        var count = random.Next(1, Math.Min(2, spots) + 1);
        var plans = new CagePlan[count];
        for (var i = 0; i < count; i++)
        {
            var pick = random.Next(i, spots);
            (available[i], available[pick]) = (available[pick], available[i]);
            var species = DrawAnimal();
            var reward = species switch
            {
                Species.Rabbit => Crates[random.Next(0, Crates.Length)],
                Species.Raccoon => PickupKind.Ammo,
                Species.Bluebird => PickupKind.Gold,
                Species.Squirrel => PickupKind.Food,
                _ => throw new InvalidOperationException(),
            };
            plans[i] = new CagePlan(available[i], species, reward);
        }

        return plans;
    }

    /// <summary>Only count cages once their screen appears.</summary>
    public CageBars Place(CagePlan plan)
    {
        Total++;
        events.RaiseRescuesChanged(Freed, Total);
        return new CageBars(plan, OnFreed);
    }

    private Species DrawAnimal()
    {
        var roll = random.Next(0, _squirrels < SquirrelLimit ? 100 : 94);
        if (roll >= 94)
        {
            _squirrels++;
            return Species.Squirrel;
        }

        return roll switch
        {
            < 38 => Species.Rabbit,
            < 68 => Species.Raccoon,
            _ => Species.Bluebird,
        };
    }

    private void OnFreed()
    {
        Freed++;
        events.RaiseRescuesChanged(Freed, Total);
    }
}

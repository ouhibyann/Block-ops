namespace BlockOps.Core.Vehicles;

/// <summary>What a vehicle needs to know about an enemy, including future bosses.</summary>
public interface IRoadTarget
{
    bool IsDead { get; }

    /// <summary>True for special enemies, mini-bosses and bosses.</summary>
    bool IsRoadkillImmune { get; }

    /// <summary>Kill once, awarding the enemy's normal points and notifying any lock zone.</summary>
    void Kill();
}

public enum RoadkillOutcome
{
    None,
    Kill,
    Bounce,
}

/// <summary>One decision for every vehicle contact, whether the driver is still aboard or has launched the tank.</summary>
public static class RoadkillRule
{
    /// <summary>
    /// Resolves a new contact. The horizontal offset gives the side of the impact, or zero for a head-on collision.
    /// Stationary, unoccupied tanks and dead targets do nothing.
    /// </summary>
    public static RoadkillOutcome Resolve(TankDrive vehicle, IRoadTarget enemy, float offsetX = 0)
    {
        if (vehicle.Phase is not (TankPhase.Driving or TankPhase.Launched) || enemy.IsDead)
        {
            return RoadkillOutcome.None;
        }

        if (enemy.IsRoadkillImmune)
        {
            vehicle.Bounce(offsetX);
            return RoadkillOutcome.Bounce;
        }

        enemy.Kill();
        vehicle.CreditRoadkill();
        return RoadkillOutcome.Kill;
    }
}

namespace BlockOps.Core.Weapons;

/// <summary>
/// Kind of attack of the player. A press of shoot shoots or slashes (see <see cref="Trigger"/>), and a grenade's
/// <see cref="Blast"/> hits what is around it.
/// </summary>
public enum Attack
{
    /// <summary>A shot of the weapon in hand.</summary>
    Shot,

    /// <summary>A slash of the knife, instead of the shot, when an enemy is within reach.</summary>
    Knife,

    /// <summary>The blast of a grenade.</summary>
    Grenade,

    /// <summary>One tick of a flamethrower's stream.</summary>
    Flame,

    /// <summary>The splash of a rocket, not a grenade multi-kill.</summary>
    Rocket,
}

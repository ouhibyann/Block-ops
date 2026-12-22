namespace BlockOps.Core.Weapons;

/// <summary>What a press of shoot does: see <see cref="Trigger"/>.</summary>
public enum Attack
{
    /// <summary>A shot of the weapon in hand.</summary>
    Shot,

    /// <summary>A slash of the knife, instead of the shot, when an enemy is within reach.</summary>
    Knife,
}

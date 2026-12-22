namespace BlockOps.Core.Weapons;

/// <summary>Direction the player shoots in. Forward follows the way the player faces.</summary>
public enum Aim
{
    Forward,
    Up,

    /// <summary>Straight down, only while airborne: down on the floor crouches instead.</summary>
    Down,
}

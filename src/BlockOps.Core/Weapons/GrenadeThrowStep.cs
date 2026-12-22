namespace BlockOps.Core.Weapons;

/// <summary>
/// Result of <see cref="GrenadeThrow.Step"/>: the next state, and whether the player throws a grenade during the frame.
/// </summary>
public readonly record struct GrenadeThrowStep(GrenadeThrowState State, bool Throws);

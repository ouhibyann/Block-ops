namespace BlockOps.Core.Weapons;

/// <summary>
/// Grenade throw state carried from one physics frame to the next. The default is ready to throw.
/// </summary>
public readonly record struct GrenadeThrowState
{
    /// <summary>Time left before the next throw is allowed.</summary>
    public float CooldownLeft { get; init; }

    /// <summary>Time left for a press made before the next throw was allowed to still throw.</summary>
    public float PressBufferLeft { get; init; }
}

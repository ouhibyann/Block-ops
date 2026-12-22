namespace BlockOps.Core.Weapons;

/// <summary>Trigger state carried from one physics frame to the next. The default is a weapon ready to fire.</summary>
public readonly record struct TriggerState
{
    /// <summary>Time left before the weapon can fire again.</summary>
    public float CooldownLeft { get; init; }

    /// <summary>Time left for a press made before the weapon was ready to still fire.</summary>
    public float ShotBufferLeft { get; init; }
}

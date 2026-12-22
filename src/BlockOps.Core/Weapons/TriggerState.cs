namespace BlockOps.Core.Weapons;

/// <summary>Trigger state carried from one physics frame to the next. The default is a trigger ready to attack.</summary>
public readonly record struct TriggerState
{
    /// <summary>Time left before the trigger can attack again.</summary>
    public float CooldownLeft { get; init; }

    /// <summary>Time left for a press made before the trigger was ready to still attack.</summary>
    public float ShotBufferLeft { get; init; }
}

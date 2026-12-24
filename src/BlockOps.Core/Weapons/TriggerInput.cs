namespace BlockOps.Core.Weapons;

/// <summary>What the trigger reads each physics frame.</summary>
public readonly record struct TriggerInput
{
    /// <summary>Shoot was pressed since the last frame.</summary>
    public bool Pressed { get; init; }

    /// <summary>Shoot is held down: an automatic weapon keeps firing.</summary>
    public bool Held { get; init; }

    /// <summary>An enemy is within reach of the knife, as <see cref="Knife.Reaches"/> decides: shoot slashes it.</summary>
    public bool EnemyInReach { get; init; }

    /// <summary>Number of the weapon's shots in flight.</summary>
    public int ShotsOnScreen { get; init; }
}

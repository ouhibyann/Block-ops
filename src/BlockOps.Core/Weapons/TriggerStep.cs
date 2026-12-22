namespace BlockOps.Core.Weapons;

/// <summary>Result of <see cref="Trigger.Step"/>: the next state, and whether the weapon fires during the frame.</summary>
public readonly record struct TriggerStep(TriggerState State, bool Fires);

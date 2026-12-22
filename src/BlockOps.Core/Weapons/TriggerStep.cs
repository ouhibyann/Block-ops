namespace BlockOps.Core.Weapons;

/// <summary>Result of <see cref="Trigger.Step"/>: the next state, and the attack made during the frame, if any.</summary>
public readonly record struct TriggerStep(TriggerState State, Attack? Attack);

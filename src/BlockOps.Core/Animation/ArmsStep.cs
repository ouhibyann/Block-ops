namespace BlockOps.Core.Animation;

/// <summary>
/// Result of <see cref="TrooperPose.Arms"/>: the next state, and whether an action starts during the frame, which then
/// shows from its start, even over the same action.
/// </summary>
public readonly record struct ArmsStep(ArmsState State, bool Starts);

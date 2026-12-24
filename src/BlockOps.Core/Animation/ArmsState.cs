namespace BlockOps.Core.Animation;

/// <summary>
/// What the trooper's arms show, carried from one physics frame to the next. The default shows no action.
/// </summary>
public readonly record struct ArmsState
{
    /// <summary>The action shown, if any.</summary>
    public ArmsAction Action { get; init; }

    /// <summary>Time left to show the action.</summary>
    public float TimeLeft { get; init; }
}

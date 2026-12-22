namespace BlockOps.Core.Events;

/// <summary>
/// Gameplay events that Core raises. Core services, such as the score, and nodes, such as the HUD, subscribe to them.
/// </summary>
public sealed class GameEvents
{
    /// <summary>A slash of the knife killed an enemy.</summary>
    public event Action? KnifeKill;

    public void RaiseKnifeKill() => KnifeKill?.Invoke();
}

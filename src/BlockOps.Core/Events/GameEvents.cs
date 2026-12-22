using BlockOps.Core.Weapons;

namespace BlockOps.Core.Events;

/// <summary>
/// Gameplay events that Core raises. Core services, such as the score, and nodes, such as the HUD, subscribe to them.
/// </summary>
public sealed class GameEvents
{
    /// <summary>A slash of the knife killed an enemy.</summary>
    public event Action? KnifeKill;

    /// <summary>
    /// One grenade killed <see cref="WeaponTuning.GrenadeMultiKillMinimum"/> enemies or more: it gives the number of
    /// kills.
    /// </summary>
    public event Action<int>? GrenadeMultiKill;

    /// <summary>The number of grenades of the player changed: it gives the new number.</summary>
    public event Action<int>? GrenadesChanged;

    public void RaiseKnifeKill() => KnifeKill?.Invoke();

    public void RaiseGrenadeMultiKill(int kills) => GrenadeMultiKill?.Invoke(kills);

    public void RaiseGrenadesChanged(int count) => GrenadesChanged?.Invoke(count);
}

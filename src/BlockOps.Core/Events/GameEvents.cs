using BlockOps.Core.Vehicles;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Events;

/// <summary>
/// Gameplay events that Core raises. Core services, such as the score, and nodes, such as the HUD, subscribe to them.
/// </summary>
public sealed class GameEvents
{
    /// <summary>A slash of the knife killed an enemy.</summary>
    public event Action? KnifeKill;

    /// <summary>A vehicle ran over a standard enemy, in addition to its normal kill.</summary>
    public event Action? Roadkill;

    /// <summary>The player fired a blast of the shotgun.</summary>
    public event Action? ShotgunFired;

    /// <summary>A grenade exploded, and hit all it reaches: it gives the number of enemies it killed, if any.</summary>
    public event Action<int>? Exploded;

    /// <summary>
    /// One grenade killed <see cref="WeaponTuning.GrenadeMultiKillMinimum"/> enemies or more: it gives the number of
    /// kills.
    /// </summary>
    public event Action<int>? GrenadeMultiKill;

    /// <summary>The number of grenades of the player changed: it gives the new number.</summary>
    public event Action<int>? GrenadesChanged;

    /// <summary>The player holds another weapon: it gives the new one.</summary>
    public event Action<WeaponKind>? WeaponChanged;

    /// <summary>
    /// The ammunition of the player's weapon changed: it gives the rounds left, or null for a weapon that never runs
    /// out, such as the pistol.
    /// </summary>
    public event Action<int?>? AmmoChanged;

    /// <summary>The player died, whether an attack killed him or he fell into a pit. The medals count the deaths.</summary>
    public event Action? PlayerDied;

    /// <summary>The number of lives of the player changed: it gives the new number.</summary>
    public event Action<int>? LivesChanged;

    /// <summary>The player lost the last life: the game is over, once its death time is over.</summary>
    public event Action? GameOver;

    /// <summary>An enemy died: it gives the points that the enemy is worth.</summary>
    public event Action<int>? EnemyKilled;

    /// <summary>Animals freed so far, out of the cages that have appeared.</summary>
    public event Action<int, int>? RescuesChanged;

    /// <summary>The tank's armour or ammunition changed, or null when the player got out.</summary>
    public event Action<TankStatus?>? TankChanged;

    /// <summary>The score changed: it gives the new score.</summary>
    public event Action<int>? ScoreChanged;

    /// <summary>The run timer reached a new whole second: it gives the whole seconds of play so far.</summary>
    public event Action<int>? RunTimeChanged;

    public void RaiseKnifeKill() => KnifeKill?.Invoke();

    public void RaiseRoadkill() => Roadkill?.Invoke();

    public void RaiseShotgunFired() => ShotgunFired?.Invoke();

    public void RaiseExploded(int kills) => Exploded?.Invoke(kills);

    public void RaiseGrenadeMultiKill(int kills) => GrenadeMultiKill?.Invoke(kills);

    public void RaiseGrenadesChanged(int count) => GrenadesChanged?.Invoke(count);

    public void RaiseWeaponChanged(WeaponKind weapon) => WeaponChanged?.Invoke(weapon);

    public void RaiseAmmoChanged(int? rounds) => AmmoChanged?.Invoke(rounds);

    public void RaisePlayerDied() => PlayerDied?.Invoke();

    public void RaiseLivesChanged(int lives) => LivesChanged?.Invoke(lives);

    public void RaiseGameOver() => GameOver?.Invoke();

    public void RaiseEnemyKilled(int points) => EnemyKilled?.Invoke(points);

    public void RaiseRescuesChanged(int freed, int total) => RescuesChanged?.Invoke(freed, total);

    public void RaiseTankChanged(TankStatus? status) => TankChanged?.Invoke(status);

    public void RaiseScoreChanged(int score) => ScoreChanged?.Invoke(score);

    public void RaiseRunTimeChanged(int seconds) => RunTimeChanged?.Invoke(seconds);
}

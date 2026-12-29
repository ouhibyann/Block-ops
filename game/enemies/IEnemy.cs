using System;
using BlockOps.Core.Vehicles;

namespace BlockOps.Game;

/// <summary>
/// An enemy, which the player must defeat to clear its <see cref="LockZone"/>. The training dummies are not enemies:
/// they stand back up.
/// </summary>
public interface IEnemy : IRoadTarget
{
    /// <summary>The enemy is defeated. It raises it once, as it dies.</summary>
    event Action? Defeated;

    /// <summary>
    /// Whether it goes for the player from the start, as the enemies of a <see cref="Spawner"/> do, rather than wait to
    /// spot him. Set it before the enemy is ready.
    /// </summary>
    bool Assaults { get; set; }
}

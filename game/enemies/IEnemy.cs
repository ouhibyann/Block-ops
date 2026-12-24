using System;

namespace BlockOps.Game;

/// <summary>
/// An enemy, which the player must defeat to clear its <see cref="LockZone"/>. The training dummies are not enemies:
/// they stand back up.
/// </summary>
public interface IEnemy
{
    /// <summary>The enemy is defeated. It raises it once, as it dies.</summary>
    event Action? Defeated;

    /// <summary>Whether the enemy is dead: from when it is defeated.</summary>
    bool IsDead { get; }

    /// <summary>
    /// Kills the enemy outright, as the debug console does, unless it is dead: it dies as the player's attacks would
    /// kill it, and scores its points.
    /// </summary>
    void Kill();
}

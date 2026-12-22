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
}

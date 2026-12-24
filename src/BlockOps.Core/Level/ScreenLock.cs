namespace BlockOps.Core.Level;

/// <summary>
/// Lock of a lock zone. Once the camera reaches the zone, it holds the screen there until every enemy of the zone is
/// defeated. Enemies defeated before count too: with none left, the zone clears as the camera reaches it, without
/// stopping it.
/// </summary>
public sealed class ScreenLock
{
    /// <summary>Lock of a zone of <paramref name="enemies"/> enemies, none or more.</summary>
    public ScreenLock(int enemies)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(enemies);
        EnemiesLeft = enemies;
    }

    public LockPhase Phase { get; private set; }

    /// <summary>Enemies of the zone not defeated yet.</summary>
    public int EnemiesLeft { get; private set; }

    /// <summary>
    /// The camera reaches the zone: it locks the screen, or clears the zone at once if no enemy is left. Once locked or
    /// cleared, the zone ignores it.
    /// </summary>
    public void Lock()
    {
        if (Phase == LockPhase.Idle)
        {
            Phase = EnemiesLeft == 0 ? LockPhase.Cleared : LockPhase.Locked;
        }
    }

    /// <summary>An enemy of the zone is defeated: the last one clears a locked zone. Once none is left, it is ignored.</summary>
    public void EnemyDefeated()
    {
        if (EnemiesLeft == 0)
        {
            return;
        }

        EnemiesLeft--;
        if (EnemiesLeft == 0 && Phase == LockPhase.Locked)
        {
            Phase = LockPhase.Cleared;
        }
    }

    /// <summary>
    /// Clears the zone at once, whatever enemies of it are left, as the debug console does to warp past it. It then
    /// ignores their defeat.
    /// </summary>
    public void Clear()
    {
        Phase = LockPhase.Cleared;
        EnemiesLeft = 0;
    }
}

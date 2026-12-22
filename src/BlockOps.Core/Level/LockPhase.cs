namespace BlockOps.Core.Level;

/// <summary>Where a lock zone stands with the camera: see <see cref="ScreenLock"/>.</summary>
public enum LockPhase
{
    /// <summary>The camera has not reached the zone yet.</summary>
    Idle,

    /// <summary>The camera reached the zone, and stays there while enemies of the zone are left.</summary>
    Locked,

    /// <summary>The camera reached the zone, and every enemy of the zone is defeated: the camera goes on.</summary>
    Cleared,
}
